using Constellate.Budget;
using Constellate.Contracts;

namespace Constellate.App;

// Startup facts only: supplied configuration is not attachment, account availability or current activity.
internal sealed record PresenceOwnerFacts(string Workspace, string Name, string Checkout, bool SelectedRepository,
    HarnessId CodingHarness, bool ClaudeAccountConfigured, bool CodexAccountConfigured, bool FreshClaudeConfigured);

internal sealed record AllowanceDisplay(bool Valid, bool Future, bool Expired, BudgetGauge? Gauge)
{
    internal static AllowanceDisplay At(AllowanceSnapshot? snapshot, DateTimeOffset now, TimeSpan maxAge)
    {
        var reading = snapshot?.Reading;
        var future = reading is not null && reading.ReadAt > now;
        var expired = reading is not null && now - reading.ReadAt > maxAge;
        return new(snapshot is { Pending: false, Cancelled: false } &&
            reading is { Available: true, FieldPresenceVerified: true } && !future && !expired,
            future, expired, reading is null ? null : BudgetPolicy.Gauge(reading, now, maxAge));
    }
}

internal sealed record PresenceHarness(HarnessId Harness, string Configuration, int Sessions, int Ended,
    AllowanceSnapshot? Account, AllowanceDisplay Allowance);
internal sealed record PresenceWorkspace(string Id, string Name, string? Task, string? Checkout, bool? SelectedRepository,
    IReadOnlyList<HarnessId> Harnesses, int Sessions, int Ended, int PendingProposals, int PendingFiles,
    DateTimeOffset? LastProjectedAt);

/// <summary>One loaded workspace, never a machine-wide inventory or a reader of another store.</summary>
internal sealed record PresenceProjection(PresenceWorkspace Workspace, IReadOnlyList<PresenceHarness> Harnesses,
    IReadOnlyList<EnteredResetBalance> EnteredResets, string Source, long ThroughSequence, bool CurrentAccounts)
{
    internal static readonly HarnessId[] SupportedReaders = [HarnessId.Copilot, HarnessId.ClaudeCode, HarnessId.Codex];

    internal bool HasSamePresentation(PresenceProjection other) =>
        Source == other.Source && ThroughSequence == other.ThroughSequence && CurrentAccounts == other.CurrentAccounts &&
        Workspace.Harnesses.SequenceEqual(other.Workspace.Harnesses) &&
        (Workspace with { Harnesses = other.Workspace.Harnesses }) == other.Workspace &&
        Harnesses.SequenceEqual(other.Harnesses) && EnteredResets.SequenceEqual(other.EnteredResets);

    internal static PresenceProjection Create(ReplayDocument document, ReplayScene scene,
        IReadOnlyDictionary<HarnessId, AllowanceSnapshot>? currentAccounts, PresenceOwnerFacts? owner, DateTimeOffset now) =>
        Create(document, scene, currentAccounts, owner, now, null);

    internal static PresenceProjection Create(ReplayDocument document, ReplayScene scene,
        IReadOnlyDictionary<HarnessId, AllowanceSnapshot>? currentAccounts, PresenceOwnerFacts? owner, DateTimeOffset now, HarnessId? filter)
    {
        if (scene.Workspace != document.Workspace || owner is not null && owner.Workspace != scene.Workspace)
            throw new ArgumentException("Presence requires the loaded workspace's own facts.");
        var sessions = scene.Sessions.Values.ToArray();
        var observedTasks = sessions.Select(s => s.Task).Distinct(StringComparer.Ordinal).ToArray();
        var shown = filter is null ? sessions : sessions.Where(s => s.Harness == filter).ToArray();
        var workspace = new PresenceWorkspace(scene.Workspace, owner?.Name ?? scene.WorkspaceName,
            scene.Task ?? (observedTasks.Length == 1 ? observedTasks[0] : null),
            owner?.Checkout, owner?.SelectedRepository,
            Array.AsReadOnly(shown.Select(s => s.Harness).Distinct().Order().ToArray()), shown.Length,
            shown.Count(s => s.Ended is not null), scene.PendingProposals.Count(),
            scene.FileCandidates.Values.Count(f => f.IsPending && f.IsCurrentNote),
            document.ProjectedEvents.LastOrDefault(e => e.Seq <= scene.Seq)?.At);
        var cards = SupportedReaders.Select(harness =>
        {
            var observed = sessions.Where(s => s.Harness == harness).ToArray();
            var configured = owner?.CodingHarness == harness ? "Coding configured"
                : harness == HarnessId.ClaudeCode && owner?.FreshClaudeConfigured is true ? "Fresh destination configured"
                : "Coding attachment not reported";
            var accountConfigured = harness == HarnessId.ClaudeCode && owner?.ClaudeAccountConfigured is true ||
                harness == HarnessId.Codex && owner?.CodexAccountConfigured is true;
            if (accountConfigured) configured += " · account reader configured";
            var account = currentAccounts?.GetValueOrDefault(harness);
            return new PresenceHarness(harness, configured, observed.Length, observed.Count(s => s.Ended is not null),
                account, AllowanceDisplay.At(account, now, TimeSpan.FromMinutes(5)));
        }).ToArray();
        return new(workspace, Array.AsReadOnly(cards), Array.AsReadOnly(EnteredResetBalances.At(document, scene.Seq).Values.ToArray()),
            document.OriginLabel, scene.Seq, currentAccounts is not null);
    }
}
