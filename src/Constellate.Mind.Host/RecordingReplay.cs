using System.Text;
using Constellate.Contracts;

namespace Constellate.Mind.Host;

/// <summary>
/// Application-only ingestion into a factory-configured, empty replay store; never an agent tool or route.
/// This restores a read-only presentation replay, not the original operational source/composer authority.
/// For full operational restoration use the separate Relate clone workflow.
/// </summary>
public static class RecordingReplay
{
    private const string SourceOwner = "constellate-recording-replay";
    private const EventCapabilities TrustedReplay = EventCapabilities.All &
        ~(EventCapabilities.ComposerWords | EventCapabilities.RuleRetention | EventCapabilities.TaskCreation | EventCapabilities.TaskLifecycle |
            EventCapabilities.RuleRetraction | EventCapabilities.PersonalOverlay | EventCapabilities.OverseerPermission);

    public static Task<IReadOnlyList<RecordedEvent>> LoadAuthoredAsync(IMindStore store, string workspace,
        IReadOnlyList<SceneEvent> events, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(events);
        return LoadAsync(store, workspace, events.Select(e => new ReplayItem(e, null)).ToArray(), ct);
    }

    /// <summary>
    /// Retains each input's applied/raw-only disposition. Returned receipts and recovery metadata belong
    /// to the replay store. RecordedEvent does not prove composer origin, so replay never grants it.
    /// </summary>
    public static Task<IReadOnlyList<RecordedEvent>> LoadRecordedAsync(IMindStore store, string workspace,
        IReadOnlyList<RecordedEvent> records, CancellationToken ct = default)
        => LoadAsync(store, workspace, RecordedItems(records), ct);

    /// <summary>Checks recorded input without opening or writing a store; confers no replay authority.</summary>
    public static void ValidateRecorded(string workspace, IReadOnlyList<RecordedEvent> records, CancellationToken ct = default)
        => ValidateItems(workspace, RecordedItems(records), ct);

    private static IReadOnlyList<ReplayItem> RecordedItems(IReadOnlyList<RecordedEvent> records)
    {
        ArgumentNullException.ThrowIfNull(records);
        foreach (var record in records)
        {
            if (record is null || record.Event is null || record.Receipt is null || record.Metadata is null ||
                !Enum.IsDefined(record.Metadata.Projection) || !Enum.IsDefined(record.Metadata.Export))
                throw Invalid("Recording contains invalid receipt metadata.");
            ValidateReceipt(record, record.Event, MindStoreError.InvalidInput);
        }
        return records.Select(r => new ReplayItem(r.Event, r.Metadata.Projection)).ToArray();
    }

    private static void ValidateItems(string workspace,
        IReadOnlyList<ReplayItem> items, CancellationToken ct)
    {
        SceneEventValidation.Identifier(workspace);
        ct.ThrowIfCancellationRequested();
        if (items.Count == 0) throw Invalid("A recording cannot be empty.");
        long previous = 0;
        var sources = new HashSet<string>(StringComparer.Ordinal);
        var initializations = new Dictionary<string, OwnedTaskInitialization>(StringComparer.Ordinal);
        // Validate the complete input before the first append. Domain effects still commit per event.
        foreach (var item in items)
        {
            ct.ThrowIfCancellationRequested();
            var observed = item.Event ?? throw Invalid("A recording event is missing.");
            var recognized = SceneEventValidation.ValidatePayload(observed);
            if (observed.Workspace != workspace || observed.Seq <= previous || !sources.Add(observed.SourceId))
                throw Invalid("Recording workspace, positive sequence order or source identity is invalid.");
            if (item.Expected == ProjectionDisposition.Applied && !recognized)
                throw Invalid("The current schema cannot restore an asserted applied projection.");
            if (observed.Session is { } session)
            {
                if (item.Expected == ProjectionDisposition.RawOnly && OwnedTaskInitialization.From(observed) is { } initialized)
                    initializations.TryAdd(session, initialized);
                if (item.Expected == ProjectionDisposition.Applied && observed.Kind == SceneKind.SessionCommandObserved &&
                    (!initializations.TryGetValue(session, out var original) || !original.Precedes(observed)))
                    throw Invalid("A recorded command requires the earlier initialization for its original native session.");
            }
            if (item.Expected == ProjectionDisposition.Applied && IsEnteredResetBalance(item.Event) &&
                !item.Event.SourceId.StartsWith(ContractLimits.HostSourceIdPrefix, StringComparison.Ordinal))
                throw Invalid("An applied entered balance requires its recorded reserved host identity.");
            if (item.Expected == ProjectionDisposition.Applied && IsHandover(item.Event) &&
                !item.Event.SourceId.StartsWith(ContractLimits.HostSourceIdPrefix, StringComparison.Ordinal))
                throw Invalid("An applied hand-over requires its recorded reserved host identity.");
            if (item.Expected == ProjectionDisposition.Applied && (IsRun(item.Event) || item.Event.Kind == SceneKind.WorktreeObserved) && item.Event.How != Observed.Observed)
                throw Invalid("Applied run history requires its observed normalization.");
            if (Encoding.UTF8.GetByteCount(SceneEventJson.Serialize(item.Event)) > ContractLimits.MaxIngressBytes)
                throw new MindStoreException(MindStoreError.PayloadTooLarge, "Recording event exceeds its bound.");
            previous = item.Event.Seq;
        }
    }

    private static async Task<IReadOnlyList<RecordedEvent>> LoadAsync(IMindStore store, string workspace,
        IReadOnlyList<ReplayItem> items, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(store);
        ValidateItems(workspace, items, ct);
        var result = new List<RecordedEvent>(items.Count);
        foreach (var item in items)
        {
            ct.ThrowIfCancellationRequested();
            var observed = item.Event;
            var capability = item.Expected == ProjectionDisposition.RawOnly ? EventCapabilities.HostIdentity : TrustedReplay;
            if (item.Expected != ProjectionDisposition.Applied && observed.Kind == SceneKind.ToolReturned &&
                observed.Payload.TryGetProperty("OverseerCommand", out _)) capability &= ~EventCapabilities.ToolDelivery;
            var context = new EventContext(workspace, observed.Session, observed.Harness, SourceOwner, observed.How, capability);
            // Explicit recorded disposition only. Authored/raw input never acquires the entry role.
            // Bootstrap remains in TrustedReplay; the live store refuses it, so this is no live writer.
            if (item.Expected == ProjectionDisposition.Applied && IsEnteredResetBalance(observed))
                context = context with { SourceOwner = EnteredResetBalanceService.Owner };
            if (item.Expected == ProjectionDisposition.Applied && IsHandover(observed))
                context = context with { SourceOwner = HandoffService.Owner };
            if (item.Expected == ProjectionDisposition.Applied && observed.Kind == SceneKind.RuleRetentionChanged)
                context = context with { SourceOwner = RuleRetentionEvent.Owner, Capabilities = capability | EventCapabilities.RuleRetention };
            if (item.Expected == ProjectionDisposition.Applied && observed.Kind == SceneKind.PersonalItemOverlaid)
                context = context with { SourceOwner = PersonalOverlayEvent.Owner, Capabilities = capability | EventCapabilities.PersonalOverlay };
            if (item.Expected == ProjectionDisposition.Applied && observed.Kind == SceneKind.OverseerPermissionChanged)
                context = context with { SourceOwner = OverseerPermissionEvent.Owner, Capabilities = capability | EventCapabilities.OverseerPermission };
            if (item.Expected == ProjectionDisposition.Applied && observed.Kind == SceneKind.RuleRetractionChanged)
                context = context with { SourceOwner = RuleRetractionEvent.Owner, Capabilities = capability | EventCapabilities.RuleRetraction };
            if (item.Expected == ProjectionDisposition.Applied && observed.Kind is SceneKind.TaskCreated or SceneKind.TaskContinued)
                context = context with { SourceOwner = TaskCreationEvent.Owner, Capabilities = capability | EventCapabilities.TaskCreation };
            if (item.Expected == ProjectionDisposition.Applied && observed.Kind is
                (SceneKind.TaskFinished or SceneKind.SessionEndRequested or SceneKind.TaskArchiveChanged))
                context = context with { SourceOwner = TaskCreationEvent.Owner, Capabilities = capability | EventCapabilities.TaskLifecycle };
            if (item.Expected == ProjectionDisposition.Applied && observed.Kind is
                (SceneKind.SessionCommandRequested or SceneKind.SessionCommandObserved))
                context = context with { SourceOwner = SessionCommandEvent.Owner, Capabilities = capability | EventCapabilities.TaskLifecycle };
            if (item.Expected == ProjectionDisposition.Applied && IsRun(observed))
                context = context with { Run = new(observed.Payload.GetProperty("Run").GetProperty("id").GetString()!,
                    observed.Kind is SceneKind.RunMemberStarted or SceneKind.RunMemberEnded
                        ? observed.Payload.GetProperty("Member").GetProperty("id").GetString() : null) };
            if (item.Expected == ProjectionDisposition.Applied && observed.Kind == SceneKind.WorktreeObserved)
            {
                var checkout = observed.Payload.GetProperty("Worktree");
                context = context with { Worktree = new(checkout.GetProperty("id").GetString()!, checkout.GetProperty("repository").GetString()!,
                    checkout.GetProperty("folder").GetString()!, checkout.GetProperty("branch").GetString(), observed.At) };
            }
            var recorded = await store.RecordAsync(observed, context, ct);
            ValidateReceipt(recorded, observed, MindStoreError.DataIntegrityError);
            if (!recorded.Event.At.EqualsExact(observed.At) ||
                SceneEventJson.CanonicalContent(recorded.Event, recorded.Event.How) != SceneEventJson.CanonicalContent(observed, observed.How) ||
                !Enum.IsDefined(recorded.Metadata.Projection) ||
                !Enum.IsDefined(recorded.Metadata.Export) ||
                (item.Expected is { } expected && recorded.Metadata.Projection != expected))
                throw new MindStoreException(MindStoreError.DataIntegrityError, "Replay changed canonical content or projection disposition.");
            result.Add(recorded);
        }
        return result.AsReadOnly();
    }

    private static void ValidateReceipt(RecordedEvent? recorded, SceneEvent expected, MindStoreError error)
    {
        if (recorded?.Event is null || recorded.Receipt is null || recorded.Metadata is null ||
            string.IsNullOrWhiteSpace(recorded.Receipt.Id) || recorded.Receipt.Id.Length > ContractLimits.MaxIdentifierLength ||
            recorded.Event.Workspace != expected.Workspace || recorded.Event.SourceId != expected.SourceId || recorded.Event.Seq != expected.Seq ||
            recorded.Receipt.Workspace != expected.Workspace || recorded.Receipt.SourceId != expected.SourceId || recorded.Receipt.Seq != expected.Seq)
            throw new MindStoreException(error, "Replay receipt does not identify the requested canonical event.");
    }

    private static bool IsEnteredResetBalance(SceneEvent observed) => observed.Kind == SceneKind.SettingsChanged &&
        observed.Payload.TryGetProperty("resetBalanceProtocol", out _);
    private static bool IsHandover(SceneEvent observed) => observed.Payload.TryGetProperty("handoverProtocol", out _);

    private static MindStoreException Invalid(string message) => new(MindStoreError.InvalidInput, message);
    private static bool IsRun(SceneEvent observed) => observed.Kind is SceneKind.RunStarted or SceneKind.RunMemberStarted or SceneKind.RunMemberEnded or SceneKind.RunEnded;
    private sealed record ReplayItem(SceneEvent Event, ProjectionDisposition? Expected);
}
