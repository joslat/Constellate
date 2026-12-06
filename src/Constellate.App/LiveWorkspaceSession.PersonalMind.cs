using System.Globalization;
using Constellate.Contracts;

namespace Constellate.App;

internal enum PersonalKeepStatus { Kept, InstanceAdded, AlreadyKept, Unavailable }

/// <summary>How the personal overlay was last brought up to date (W5): copies written and withdrawn, or that it failed. A
/// failure leaves the copies the ledger already holds as they are.</summary>
internal sealed record PersonalOverlayResult(int Copied, int Withdrawn, bool Failed);

/// <summary>
/// The personal mind, as one live workspace reaches it. The home store is outside the workspace: nothing here writes
/// under the repository, its <c>.relate/</c> or its <c>.mind/</c>. Every method is called by the window after an act of
/// the owner. The mind host, a session and a tool have no reference to any of it.
/// </summary>
public sealed partial class LiveWorkspaceSession
{
    internal const string NotYourWords = "Only a rule you approved in your own words can be kept as personal.";
    internal const string NotCurrent = "Only the current revision of a rule can be kept as personal.";
    internal const string NotWorkspaceItem = "An item kept for one task stays with that task; it is not kept as personal.";

    private HomeStore? home;
    private readonly List<Task> personalTasks = [];
    private readonly SemaphoreSlim overlayGate = new(1, 1);
    private PersonalOverlayResult? personalOverlayLast;

    /// <summary>Completes when the personal overlay started by opening this workspace has finished. Never faults.</summary>
    internal Task PersonalOverlaySync { get; private set; } = Task.CompletedTask;
    /// <summary>How the personal overlay was last brought up to date, or null while that is not known.</summary>
    internal PersonalOverlayResult? PersonalOverlayLast => Volatile.Read(ref personalOverlayLast);
    private int homeRegistered; // 0 not finished, 1 recorded, 2 not recorded

    /// <summary>The home store's folder, or null when this workspace was opened without one.</summary>
    internal string? HomeRoot => home?.Root;
    /// <summary>The home folder this workspace was given and does not use, with the reason, or null. The workspace is
    /// open all the same; nothing was created, read or written at that folder.</summary>
    internal (HomeProblem Problem, string Root)? HomeUnusable { get; private set; }
    /// <summary>Completes when the home store has been asked to record this workspace. Never faults.</summary>
    internal Task HomeRegistration { get; private set; } = Task.CompletedTask;
    /// <summary>True once the home store recorded this workspace, false when it could not, null while that is not known.</summary>
    internal bool? HomeRecordedWorkspace => Volatile.Read(ref homeRegistered) switch { 1 => true, 2 => false, _ => null };

    /// <summary>Decides whether the home folder is used. It never throws: a problem with the home folder, the profile
    /// default included, leaves this workspace without a home store and keeps the reason for the window to say.</summary>
    private void ConfigureHome(LiveWorkspaceOptions options, string binary)
    {
        if (options.HomeRoot is not { } root) return;
        // Personal rules stay outside this workspace's repository: a home folder inside this checkout or its Git home,
        // or one that contains them, is not used. Neither is one with a file or a redirected folder on its path.
        var problem = HomeStore.ProblemWith(root, storage.Checkout, storage.Location.Home);
        if (problem is null)
            try { home = new HomeStore(root, binary); return; }
            catch (Exception error) when (error is not OutOfMemoryException) { problem = HomeProblem.NotChecked; }
        HomeUnusable = (problem.Value, root);
    }

    /// <summary>Opening a live workspace is the owner's act that records it in the home store. It runs beside the window
    /// and cannot fail the opening.</summary>
    private void StartHomeRegistration()
    {
        if (home is not { } store) return;
        var facts = PresenceFacts;
        var at = DateTimeOffset.UtcNow;
        HomeRegistration = TrackPersonal(Task.Run(async () =>
        {
            try
            {
                await store.RecordWorkspaceAsync(facts.Workspace, facts.Name, facts.Checkout, at, baselineLifetime.Token).ConfigureAwait(false);
                Volatile.Write(ref homeRegistered, 1);
            }
            catch (Exception error) when (error is not OutOfMemoryException) { Volatile.Write(ref homeRegistered, 2); }
        }));
        // Opening the workspace live is also the owner's act that brings its personal overlay up to date (W5).
        var registration = HomeRegistration;
        PersonalOverlaySync = TrackPersonal(Task.Run(async () =>
        {
            await registration.ConfigureAwait(false);
            await OverlayPersonalMindAsync(store, baselineLifetime.Token).ConfigureAwait(false);
        }));
    }

    /// <summary>
    /// Brings this workspace's personal overlay up to date with the home store (W5). First it reports to the home store how many
    /// of this workspace's sessions were given each personal item, then it reads the personal items. For each key the latest
    /// kept item is the one copied: its home revision id and words, exactly. A key the home store no longer holds is withdrawn.
    /// The host records each copy and withdrawal; the copies are never written to <c>.mind/</c>. Never throws: a failure is kept
    /// in <see cref="PersonalOverlayLast"/> and the copies already in the ledger stay as they are.
    /// </summary>
    private async Task OverlayPersonalMindAsync(HomeStore homeStore, CancellationToken ct)
    {
        await overlayGate.WaitAsync(ct).ConfigureAwait(false);
        var copied = 0; var withdrawn = 0;
        try
        {
            var state = await store!.ReadPersonalOverlayAsync(ct).ConfigureAwait(false);
            var snapshot = await homeStore.SyncAsync(new(Workspace, PresenceFacts.Name, state.SessionsGiven, DateTimeOffset.UtcNow), ct).ConfigureAwait(false);
            var wanted = snapshot.Items.Where(item => item.Current is not null)
                .GroupBy(item => item.Key!, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.OrderBy(item => item.Current!.PromotedAt, StringComparer.Ordinal)
                    .ThenBy(item => item.Id, StringComparer.Ordinal).Last(), StringComparer.Ordinal);
            var heads = state.Copies.ToDictionary(copy => copy.Key, copy => copy.Head, StringComparer.Ordinal);
            foreach (var (key, item) in wanted.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            {
                var current = item.Current!;
                if (heads.GetValueOrDefault(key) == current.Id) continue;
                var keptAt = DateTimeOffset.TryParse(current.PromotedAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var at)
                    ? at : DateTimeOffset.UtcNow;
                await host!.PersonalOverlay.SaveAsync(host.PersonalOverlay.CaptureCopy(key, item.Kind, item.Id, current.Id, current.Words, keptAt), ct)
                    .ConfigureAwait(false);
                copied++;
            }
            foreach (var (key, head) in heads.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            {
                if (head is null || wanted.ContainsKey(key)) continue;
                await host!.PersonalOverlay.SaveAsync(host.PersonalOverlay.CaptureWithdrawal(key), ct).ConfigureAwait(false);
                withdrawn++;
            }
            if (copied + withdrawn > 0) await ledger!.RefreshAsync(ct).ConfigureAwait(false);
            Volatile.Write(ref personalOverlayLast, new PersonalOverlayResult(copied, withdrawn, false));
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            if (error is OperationCanceledException && ct.IsCancellationRequested) return;
            Volatile.Write(ref personalOverlayLast, new PersonalOverlayResult(copied, withdrawn, true));
        }
        finally { overlayGate.Release(); }
    }

    /// <summary>Why the selected rule's current revision cannot be kept as a personal rule, or null when it can.
    /// It can when it is the rule's current revision, approved, and its words are the owner's own sentence.</summary>
    internal static string? PersonalIneligibility(ReplayScene scene, RuleNode? revision)
    {
        if (revision is null || !scene.Heads.TryGetValue(revision.Key, out var head) || head != revision.Id) return NotCurrent;
        if (revision.Scope != DecisionScope.Workspace) return NotWorkspaceItem;
        return revision.State == "approved" && revision.Basis == "user-stated" && revision.ImportedOrigins is not { Count: > 0 } &&
            !string.IsNullOrWhiteSpace(revision.Text) ? null : NotYourWords;
    }

    /// <summary>True when this revision's retraction was reviewed and merged, which the app shows as "Retracted for future
    /// delivery". Such a rule can still be kept as personal; the confirmation says that it is retracted here.</summary>
    internal static bool RetractedForFutureDelivery(ReplayScene scene, string revision) => scene.RuleRetractionFor(revision)?.Review is not null;

    /// <summary>The owner confirmed "Keep as a personal rule…" for this revision. The words are read here, from the
    /// current ledger, must be the words the confirmation showed, and travel to the home store unchanged.</summary>
    internal Task<PersonalKeepStatus> KeepAsPersonalRuleAsync(string revision, string shownWords, CancellationToken ct = default)
    {
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            ct.ThrowIfCancellationRequested();
            if (home is not { } store) throw new InvalidOperationException("This workspace was opened without a home store.");
            if (!Controller.IsConnected || !Controller.FollowingLive || !Controller.FeedAvailable ||
                !Controller.Scene.Rules.TryGetValue(revision, out var rule) || PersonalIneligibility(Controller.Scene, rule) is not null ||
                !string.Equals(rule.Text, shownWords, StringComparison.Ordinal))
                throw new InvalidOperationException("Select a current rule you approved in your own words in the live workspace.");
            var request = new PersonalPromotionRequest(Workspace, PresenceFacts.Name, rule.Key, rule.Id, rule.Text!, DateTimeOffset.UtcNow)
                { Kind = rule.Kind };
            return TrackPersonal(Task.Run(async () =>
            {
                using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
                try
                {
                    var status = await store.PromoteAsync(request, cancellation.Token).ConfigureAwait(false) switch
                    {
                        PersonalPromotion.Kept => PersonalKeepStatus.Kept,
                        PersonalPromotion.InstanceAdded => PersonalKeepStatus.InstanceAdded,
                        _ => PersonalKeepStatus.AlreadyKept
                    };
                    // Keeping an item as personal also copies it into this workspace's overlay (W5). Here a workspace item
                    // uses its key, so the copy is overridden: it is recorded, and not delivered.
                    if (status != PersonalKeepStatus.AlreadyKept) await OverlayPersonalMindAsync(store, cancellation.Token).ConfigureAwait(false);
                    return status;
                }
                catch (OperationCanceledException) when (cancellation.IsCancellationRequested) { throw; }
                catch (Exception error) when (error is not OutOfMemoryException) { return PersonalKeepStatus.Unavailable; }
            }));
        }
    }

    /// <summary>Reads the home store for the Personal scope. A store that does not exist is not created.</summary>
    internal Task<HomeSnapshot> ReadPersonalMindAsync(CancellationToken ct = default)
    {
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (home is not { } store) throw new InvalidOperationException("This workspace was opened without a home store.");
            var registration = HomeRegistration;
            return TrackPersonal(Task.Run(async () =>
            {
                using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
                await registration.WaitAsync(cancellation.Token).ConfigureAwait(false);
                return await store.ReadAsync(cancellation.Token).ConfigureAwait(false);
            }));
        }
    }

    /// <summary>The owner confirmed removing this personal rule. Its item and instance references are deleted from the home store.</summary>
    internal Task<bool> RemovePersonalRuleAsync(string item, CancellationToken ct = default)
    {
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            if (home is not { } store) throw new InvalidOperationException("This workspace was opened without a home store.");
            return TrackPersonal(Task.Run(async () =>
            {
                using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, baselineLifetime.Token);
                var removed = await store.RemoveAsync(item, cancellation.Token).ConfigureAwait(false);
                // A key the personal mind no longer holds is withdrawn from this workspace's overlay (W5), also when another
                // window had already removed it.
                await OverlayPersonalMindAsync(store, cancellation.Token).ConfigureAwait(false);
                return removed;
            }));
        }
    }

    private T TrackPersonal<T>(T work) where T : Task
    {
        lock (personalTasks)
        {
            personalTasks.RemoveAll(task => task.IsCompleted);
            personalTasks.Add(work);
        }
        return work;
    }

    private Task[] PersonalTasks() { lock (personalTasks) return personalTasks.ToArray(); }
}
