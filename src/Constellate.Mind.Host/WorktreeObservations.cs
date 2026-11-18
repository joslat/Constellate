using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Store.Relate;

namespace Constellate.Mind.Host;

/// <summary>One trusted Git observation. Retain this original snapshot for immutable retries.</summary>
public sealed class WorktreeObservationBinding
{
    private readonly GitWorkspaceLocation original;
    public WorktreeEventBinding Snapshot { get; }
    private WorktreeObservationBinding(GitWorkspaceLocation original, DateTimeOffset at)
    {
        this.original = original;
        Snapshot = new("worktree:" + Hash(original.GitDirectory), "repo:" + Hash(original.CommonDirectory),
            Path.GetFileName(original.Checkout), original.Branch == "detached" ? null : original.Branch["refs/heads/".Length..], at);
        SceneEventValidation.ValidatePayload(Event("validation", "validation", "validation", HarnessId.ClaudeCode));
    }

    public static async Task<WorktreeObservationBinding> DiscoverAsync(string expectedHome, string checkout,
        DateTimeOffset observedAt, CancellationToken ct = default)
    {
        if (observedAt == default) throw new ArgumentException("An actual observation time is required.", nameof(observedAt));
        var home = await DiscoverHomeAsync(expectedHome, ct).ConfigureAwait(false);
        var location = await GitWorkspaceDiscovery.DiscoverAsync(checkout, ct).ConfigureAwait(false);
        if (!Path.IsPathFullyQualified(checkout) || !Same(checkout, location.Checkout) || !Same(home.Home, location.Home) ||
            !Same(home.CommonDirectory, location.CommonDirectory)) throw Conflict();
        return new(location, observedAt);
    }

    internal static async Task<GitWorkspaceLocation> DiscoverHomeAsync(string expectedHome, CancellationToken ct)
    {
        if (!Path.IsPathFullyQualified(expectedHome)) throw Conflict();
        var home = await GitWorkspaceDiscovery.DiscoverAsync(expectedHome, ct).ConfigureAwait(false);
        if (!Same(expectedHome, home.Checkout) || !Same(home.Checkout, home.Home) || !Same(home.GitDirectory, home.CommonDirectory)) throw Conflict();
        return home;
    }

    internal async Task ValidateAsync(GitWorkspaceLocation expectedHome, CancellationToken ct)
    {
        var home = await DiscoverHomeAsync(expectedHome.Home, ct).ConfigureAwait(false);
        var current = await GitWorkspaceDiscovery.DiscoverAsync(original.Checkout, ct).ConfigureAwait(false);
        if (!Same(home.CommonDirectory, expectedHome.CommonDirectory) || !Same(current.Home, expectedHome.Home) ||
            !Same(current.CommonDirectory, expectedHome.CommonDirectory) || !Same(current.GitDirectory, original.GitDirectory) ||
            !Same(current.Checkout, original.Checkout)) throw Conflict();
        // Branch is a label snapshot, not physical identity or authority. Never replace the original labels/time.
    }

    internal SceneEvent Event(string workspace, string owner, string session, HarnessId harness) => new(0,
        MindDispatcher.StableIdentity("worktree-observed", workspace, owner, session), Snapshot.ObservedAt,
        workspace, session, harness, SceneKind.WorktreeObserved, Observed.Observed,
        JsonSerializer.SerializeToElement(new { worktreeProtocol = "worktree-v1", Worktree = new
        { id = Snapshot.Id, repository = Snapshot.Repository, folder = Snapshot.Folder, branch = Snapshot.Branch } }));
    private static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(
        OperatingSystem.IsWindows() ? Path.GetFullPath(path).ToUpperInvariant() : Path.GetFullPath(path))));
    private static bool Same(string first, string second) => string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(first)),
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(second)), OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
    private static MindStoreException Conflict() => new(MindStoreError.Conflict, "The configured checkout could not be verified.");
    public override string ToString() => "One trusted physical checkout snapshot";
}

/// <summary>Separate trusted opt-in for a native Claude root Stop callback; never protocol-selected.</summary>
public sealed class ClaudeRootStopBinding
{
    public string NativeRootId { get; }
    public ClaudeRootStopBinding(string nativeRootId) { SceneEventValidation.Identifier(nativeRootId); NativeRootId = nativeRootId; }
    public override string ToString() => "One trusted Claude root Stop binding";
}

internal sealed class WorktreeObservations(IMindStore store, string workspace, IReadOnlyList<SourceRegistration> sources,
    GitWorkspaceLocation? home)
{
    private SourceRegistration RequireObserver(SourceRegistration source) => home is not null && source.WorktreeObserver is not null &&
        sources.Any(item => ReferenceEquals(source, item)) ? source : throw new MindStoreException(MindStoreError.Forbidden, "A trusted checkout observer is required.");

    internal async Task<RecordedEvent> ObserveAsync(SourceRegistration source, CancellationToken ct)
    {
        RequireObserver(source);
        await source.WorktreeObserver!.ValidateAsync(home!, ct).ConfigureAwait(false);
        var observed = source.WorktreeObserver.Event(workspace, source.Owner, source.Session!, source.Harness);
        var context = new EventContext(workspace, source.Session, source.Harness, source.Owner, Observed.Observed,
            EventCapabilities.HostIdentity | EventCapabilities.Worktrees) { Worktree = source.WorktreeObserver.Snapshot };
        var result = await store.RecordAsync(observed, context, ct).ConfigureAwait(false);
        RequireReceipt(result, observed);
        return result;
    }

    internal async Task<object> StopAsync(SourceRegistration source, JsonElement input, CancellationToken ct)
    {
        RequireObserver(source);
        if (source.ClaudeRootStop is null) throw new MindStoreException(MindStoreError.Forbidden, "A registered root Stop observer is required.");
        WireInput.Object(input, "nativeRootId", "hook_event_name", "stop_hook_active");
        if (WireInput.Text(input, "nativeRootId") != source.ClaudeRootStop.NativeRootId)
            throw new MindStoreException(MindStoreError.Forbidden, "The callback does not match its registered native root.");
        if (WireInput.Text(input, "hook_event_name") != "Stop") WireInput.Invalid();
        if (!input.TryGetProperty("stop_hook_active", out var active) || active.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) WireInput.Invalid();
        await source.WorktreeObserver!.ValidateAsync(home!, ct).ConfigureAwait(false);
        await RequireLiveCheckoutAsync(source, ct).ConfigureAwait(false);
        if (active.GetBoolean()) return new { };
        var keys = new List<string>();
        var decisions = await store.ListDecisionsAsync(null, ct).ConfigureAwait(false);
        foreach (var decision in decisions.OrderBy(item => item.Key, StringComparer.Ordinal))
        {
            if (decision.Head is not { State: "approved", IsHead: true }) continue;
            SceneEventValidation.Identifier(decision.Key);
            if ((await store.FindStaleAsync(decision.Key, ct).ConfigureAwait(false)).Any(holder => holder.Session == source.Session))
                keys.Add(decision.Key);
            if (keys.Count > 16) throw new MindStoreException(MindStoreError.PayloadTooLarge, "The replacement notification exceeds its bound.");
        }
        // No lock spans approval/lifecycle writers. Recheck live scope; the later real read obtains the then-current head.
        await source.WorktreeObserver.ValidateAsync(home!, ct).ConfigureAwait(false);
        await RequireLiveCheckoutAsync(source, ct).ConfigureAwait(false);
        if (keys.Count == 0) return new { };
        var reason = "Shared rules changed. Call read_decision for each key in this JSON array: " + JsonSerializer.Serialize(keys) + ".";
        if (Encoding.UTF8.GetByteCount(reason) > 8192)
            throw new MindStoreException(MindStoreError.PayloadTooLarge, "The replacement notification exceeds its bound.");
        return new { decision = "block", reason };
    }

    private async Task RequireLiveCheckoutAsync(SourceRegistration source, CancellationToken ct)
    {
        long after = 0; var started = false; var ended = false; var child = false;
        RecordedEvent? snapshot = null; var snapshots = 0;
        while (true)
        {
            var page = await store.ReadEventsAsync(after, 256, ct).ConfigureAwait(false);
            foreach (var item in page.Items)
            {
                if (item.Event.Seq <= after || item.Event.Workspace != workspace)
                    throw new MindStoreException(MindStoreError.DataIntegrityError, "Canonical scope did not advance.");
                after = item.Event.Seq;
                if (item.Metadata.Projection != ProjectionDisposition.Applied) continue;
                var observed = item.Event;
                if (observed.Kind == SceneKind.RunMemberStarted && observed.Payload.GetProperty("Member").GetProperty("id").GetString() == source.Session) child = true;
                if (observed.Session != source.Session) continue;
                if (observed.Kind == SceneKind.SessionStarted && observed.Harness == source.Harness && observed.How == Observed.Observed) started = true;
                if (observed.Kind == SceneKind.SessionEnded) ended = true;
                if (observed.Kind == SceneKind.WorktreeObserved) { snapshot = item; snapshots++; }
            }
            if (page.NextAfterSeq is null) break;
            if (page.NextAfterSeq != after) throw new MindStoreException(MindStoreError.DataIntegrityError, "Canonical scope did not advance.");
        }
        if (!started || ended || child)
            throw new MindStoreException(MindStoreError.Conflict, "A positively live original root is required.");
        var expected = source.WorktreeObserver!.Event(workspace, source.Owner, source.Session!, source.Harness);
        if (snapshots != 1) throw new MindStoreException(MindStoreError.Forbidden, "The original applied checkout association is required.");
        RequireReceipt(snapshot, expected);
    }

    private static void RequireReceipt(RecordedEvent? result, SceneEvent observed)
    {
        if (result?.Event is null || result.Receipt is null || result.Metadata is null || result.Receipt.Seq <= 0 ||
            result.Event.Seq != result.Receipt.Seq || result.Event.SourceId != observed.SourceId ||
            result.Receipt.SourceId != observed.SourceId || result.Receipt.Workspace != observed.Workspace ||
            string.IsNullOrWhiteSpace(result.Receipt.Id) || result.Metadata.Projection != ProjectionDisposition.Applied ||
            result.Event.How != Observed.Observed || !result.Event.At.EqualsExact(observed.At) ||
            SceneEventJson.CanonicalContent(result.Event, Observed.Observed) != SceneEventJson.CanonicalContent(observed, Observed.Observed))
            throw new MindStoreException(MindStoreError.DataIntegrityError, "The exact observed checkout receipt was not confirmed.");
    }
}
