using System.Text.Json;
using Constellate.Contracts;
using Constellate.Store.Relate;

namespace Constellate.Mind.Host;

public enum HandoffPhase { Available, Prepared, Authorized, LaunchAdmitted, RecipientStarted, ContextIssued, ReadConfirmed }
public sealed record HandoffStatus(string? Id, HandoffPhase Phase, bool RecipientEnded, bool OwnerClosed);
public sealed record HandoffPacket(string Key, string Id);
public sealed record HandoffContext(JsonElement Handoff, string WorkingDirectory, string ContextSourceId, IReadOnlyList<string> RequiredKeys);

/// <summary>Immutable captured App action. It is not a process-start or recipient-delivery fact.</summary>
public sealed class HandoffAttempt
{
    internal HandoffService Owner { get; }
    internal SceneEvent Request { get; }
    internal HandoffGitStamp Git { get; }
    public string Id => Details.GetProperty("id").GetString()!;
    public JsonElement Details => Request.Payload.GetProperty("Handoff");
    public string SourceSession => Request.Session!;
    public string RecipientSession => Details.GetProperty("to").GetString()!;
    public DateTimeOffset CapturedAt => Request.At;
    internal HandoffAttempt(HandoffService owner, SceneEvent request, HandoffGitStamp git) { Owner = owner; Request = request; Git = git; }
    public override string ToString() => "One captured hand-over action";
}

/// <summary>App-owned authorization and recipient reads. No method that starts/confirms a hand-over is mapped to a transport.</summary>
public sealed partial class HandoffService : IAsyncDisposable
{
    internal const string Owner = "constellate-handover";
    private readonly IMindStore store;
    private readonly string workspace;
    private readonly HandoffConfiguration configuration;
    private readonly SourceRegistration recipient;
    private readonly Dictionary<string, HarnessId> sources;
    private readonly object sync = new();
    private readonly SemaphoreSlim serial = new(1, 1);
    private readonly CancellationTokenSource lifetime = new();
    private readonly List<Task> operations = [];
    private readonly Dictionary<string, Packet> issuedPackets = new(StringComparer.Ordinal);
    private readonly Dictionary<string, FileIntent> fileIntents = new(StringComparer.Ordinal);
    private readonly Dictionary<string, RawIntent> toolIntents = new(StringComparer.Ordinal);
    private readonly Dictionary<string, RawIntent> rootHookIntents = new(StringComparer.Ordinal);
    private sealed record RawIntent(SceneEvent Event, string Canonical)
    {
        public RecordedEvent? Receipt { get; set; }
    }
    private sealed class FileIntent(SceneEvent observed, string canonical, string artifactId, string path)
    {
        public SceneEvent Event { get; } = observed;
        public string Canonical { get; } = canonical;
        public string ArtifactId { get; } = artifactId;
        public string Path { get; } = path;
        public RecordedEvent? Receipt { get; set; }
    }
    private HandoffAttempt? current;
    private RecordedEvent? authorization;
    private SceneEvent? startedEvent;
    private SceneEvent? endedEvent;
    private SceneEvent? contextEvent;
    private SceneEvent? continuationEvent;
    private HandoffContext? context;
    private RecordedEvent? confirmation;
    private bool admitted, started, contextIssued, ended, closed;
    private Task? shutdown;

    internal HandoffService(IMindStore store, string workspace, HandoffConfiguration configuration, IReadOnlyList<SourceRegistration> registrations)
    {
        this.store = store; this.workspace = workspace; this.configuration = configuration;
        configuration.Validate(registrations);
        recipient = registrations.Single(source => source.Owner == configuration.RecipientOwner);
        sources = configuration.SourceSessions.ToDictionary(id => id,
            id => registrations.First(source => source.Session == id && source.CanUseTools).Harness, StringComparer.Ordinal);
    }

    public HandoffStatus Status
    {
        get { lock (sync) return new(current?.Id, confirmation is not null ? HandoffPhase.ReadConfirmed : contextIssued ? HandoffPhase.ContextIssued :
            started ? HandoffPhase.RecipientStarted : admitted ? HandoffPhase.LaunchAdmitted : authorization is not null ? HandoffPhase.Authorized :
            current is not null ? HandoffPhase.Prepared : HandoffPhase.Available, ended, closed); }
    }
    public HandoffContext? IssuedContext { get { lock (sync) return contextIssued ? context : null; } }
    /// <summary>Owner-only exact acknowledged result for native/canonical correlation, not a fresh rule read or transport route.</summary>
    public Task<Packet> ReadIssuedPacketAsync(string packetId, CancellationToken ct = default) => Run(token =>
    {
        if (!issuedPackets.TryGetValue(packetId, out var packet)) throw Forbidden();
        return Task.FromResult(Snapshot(packet));
    }, ct);
    internal bool IsRecipient(SourceRegistration caller) => ReferenceEquals(caller, recipient);

    public Task<HandoffAttempt> CaptureAsync(string sourceSession, string exactNote, bool allowDirty = false, CancellationToken ct = default) => Run(async token =>
    {
        if (current is not null) throw Conflict("This owner's captured action is retained; reopen to prepare another.");
        if (!sources.TryGetValue(sourceSession, out var sourceHarness)) throw Forbidden();
        if (!configuration.SourceIsQuiescent(sourceSession)) throw Conflict("The owned source still has work in flight.");
        ArgumentNullException.ThrowIfNull(exactNote);
        var stamp = await HandoffGitStamp.CaptureAsync(configuration.Checkout, allowDirty, token).ConfigureAwait(false);
        var id = "handoff:" + Guid.NewGuid().ToString("N");
        var observed = Event(SceneKind.HandoffRequested, sourceSession, sourceHarness, stamp.ObservedAt, "handoff-request", id,
            new { handoverProtocol = "handover-v1", Handoff = new { id, task = configuration.TaskId, goal = configuration.Goal,
                from = sourceSession, to = recipient.Session, targetHarness = recipient.Harness.ToString(), Git = stamp.ToPayload(), note = exactNote,
                transcript = (object?)null } });
        var attempt = new HandoffAttempt(this, observed, stamp);
        lock (sync) { Publish(token); current = attempt; }
        return attempt;
    }, ct);

    public Task<RecordedEvent> AuthorizeAsync(HandoffAttempt attempt, CancellationToken ct = default) => Run(async token =>
    {
        RequireCurrent(attempt);
        if (authorization is not null) return authorization;
        var saved = await RecordAsync(attempt.Request, EventCapabilities.Handovers, token).ConfigureAwait(false);
        lock (sync) { Publish(token); authorization = saved; }
        return saved;
    }, ct);

    /// <summary>One launch admission after confirmed authorization and fresh Git/source checks. Never starts a process.</summary>
    public Task AdmitLaunchAsync(HandoffAttempt attempt, CancellationToken ct = default) => Run(async token =>
    {
        RequireCurrent(attempt);
        if (authorization is null) throw Forbidden();
        if (admitted) throw Conflict("The original launch admission is already consumed.");
        if (!configuration.SourceIsQuiescent(attempt.SourceSession)) throw Conflict("The owned source still has work in flight.");
        await attempt.Git.RevalidateAsync(token).ConfigureAwait(false);
        if (!configuration.SourceIsQuiescent(attempt.SourceSession)) throw Conflict("The owned source still has work in flight.");
        lock (sync) { Publish(token); admitted = true; }
        return true;
    }, ct);

    /// <summary>Trusted owner callback after positive native process start, before sending the task id.</summary>
    public Task<RecordedEvent> ObserveStartedAsync(HandoffAttempt attempt, DateTimeOffset observedAt, CancellationToken ct = default) => Run(async token =>
    {
        RequireCurrent(attempt);
        if (!admitted || observedAt == default) throw Forbidden();
        if (startedEvent is not null && !startedEvent.At.EqualsExact(observedAt)) throw Conflict("The original start capture is immutable.");
        startedEvent ??= Event(SceneKind.SessionStarted, recipient.Session!, recipient.Harness, observedAt, "handoff-start", attempt.Id,
            new { role = "Handoff recipient", Task = new { id = configuration.TaskId } });
        var saved = await RecordAsync(startedEvent, EventCapabilities.Lifecycle, token).ConfigureAwait(false);
        lock (sync) { Publish(token); started = true; }
        return saved;
    }, ct);

    /// <summary>Trusted owner callback for an actually observed exit; absence of this fact stays unreported.</summary>
    public Task<RecordedEvent> ObserveEndedAsync(HandoffAttempt attempt, DateTimeOffset observedAt, CancellationToken ct = default) => Run(async token =>
    {
        RequireCurrent(attempt);
        if (!started || observedAt == default) throw Forbidden();
        if (endedEvent is not null && !endedEvent.At.EqualsExact(observedAt)) throw Conflict("The original exit capture is immutable.");
        endedEvent ??= Event(SceneKind.SessionEnded, recipient.Session!, recipient.Harness, observedAt, "handoff-end", attempt.Id, new { });
        var saved = await RecordAsync(endedEvent, EventCapabilities.Lifecycle, token).ConfigureAwait(false);
        lock (sync) { Publish(token); ended = true; }
        return saved;
    }, ct);

    /// <summary>Owner-only literal file observations. New intents require a live recipient; exact admitted retries retain their authority after exit.</summary>
    public Task<RecordedEvent> ObserveFileAsync(HandoffAttempt attempt, SceneEvent observed, CancellationToken ct = default)
    {
        lock (sync) Publish(ct);
        if (!configuration.AllowFileObservations) throw Forbidden();
        var path = ValidateFileObservation(observed);
        // Freeze caller-owned JSON before queuing: the caller may dispose its document during another operation.
        var captured = observed with { Payload = observed.Payload.Clone() };
        var canonical = SceneEventJson.CanonicalContent(captured, Observed.Observed);
        var artifact = captured.Payload.GetProperty("Artifact");
        var artifactId = artifact.GetProperty("id").GetString()!;
        return Run(async token =>
        {
            RequireCurrent(attempt);
            if (authorization is null || !admitted || !started) throw Forbidden();
            if (fileIntents.TryGetValue(captured.SourceId, out var intent))
            {
                if (!intent.Event.At.EqualsExact(captured.At) || intent.Canonical != canonical)
                    throw Conflict("The admitted file observation is immutable.");
                if (intent.Receipt is not null) return intent.Receipt;
            }
            else
            {
                // End admission, even with a lost/failed append, closes admission of all new file facts.
                if (endedEvent is not null || fileIntents.Count >= 64) throw Forbidden();
                if (fileIntents.Values.Any(item => item.ArtifactId == artifactId))
                    throw Conflict("An artifact id already identifies another admitted observation.");
                if (!fileIntents.Values.Any(item => SameFilePath(item.Path, path)) &&
                    fileIntents.Values.Select(item => item.Path).Distinct(FilePathComparer).Count() >= 16) throw Forbidden();
                if (captured.Payload.TryGetProperty("SUPERSEDES", out var previous))
                {
                    var predecessor = fileIntents.Values.SingleOrDefault(item => item.ArtifactId == previous.GetString());
                    if (predecessor?.Receipt is null || !SameFilePath(predecessor.Path, path))
                        throw Forbidden();
                }
                intent = new(captured, canonical, artifactId, path);
                // This is Host admission, not merely a client outbox entry. Retain before the first append.
                lock (sync) { Publish(token); fileIntents.Add(captured.SourceId, intent); }
            }
            var saved = await RecordAsync(intent.Event, EventCapabilities.Files, token).ConfigureAwait(false);
            lock (sync) { Publish(token); intent.Receipt = saved; StartGitWatchingLocked(); }
            return saved;
        }, ct);
    }

    /// <summary>Trusted owner literal root-hook metadata, never turn completion or recipient transport authority.</summary>
    public Task<RecordedEvent> ObserveRootHookAsync(HandoffAttempt attempt, SceneEvent observed, CancellationToken ct = default)
    {
        lock (sync) Publish(ct);
        if (!configuration.AllowRootHookObservations) throw Forbidden();
        SceneEventValidation.ValidateEnvelope(observed);
        if (observed.Seq != 0 || observed.At == default || observed.Kind != SceneKind.HarnessObserved ||
            observed.How != Observed.Observed || observed.Workspace != workspace || observed.Session != recipient.Session ||
            observed.Harness != recipient.Harness || observed.SourceId.StartsWith(ContractLimits.HostSourceIdPrefix, StringComparison.Ordinal))
            throw Forbidden();
        if (SceneEventValidation.ValidatePayload(observed) || !observed.Payload.TryGetProperty("Hook", out _)) throw Forbidden();
        return ObserveRawAsync(attempt, observed, rootHookIntents, 256, ct);
    }
    /// <summary>Trusted owner raw tool observations; recipient transport authority is unchanged.</summary>
    public Task<RecordedEvent> ObserveToolAsync(HandoffAttempt attempt, SceneEvent observed, CancellationToken ct = default)
    {
        lock (sync) Publish(ct);
        if (!configuration.AllowToolObservations) throw Forbidden();
        SceneEventValidation.ValidateEnvelope(observed);
        if (observed.Seq != 0 || observed.At == default || observed.Kind is not (SceneKind.ToolCalled or SceneKind.ToolReturned) ||
            observed.How != Observed.Observed || observed.Workspace != workspace || observed.Session != recipient.Session ||
            observed.Harness != recipient.Harness || observed.SourceId.StartsWith(ContractLimits.HostSourceIdPrefix, StringComparison.Ordinal))
            throw Forbidden();
        if (SceneEventValidation.ValidatePayload(observed) || !observed.Payload.TryGetProperty("Cli", out var cli)) throw Forbidden();
        if (!cli.TryGetProperty("toolCallId", out var call) || call.ValueKind != JsonValueKind.String ||
            !cli.TryGetProperty("toolName", out var tool) || tool.ValueKind != JsonValueKind.String ||
            !cli.TryGetProperty("blockIndex", out var block) || !block.TryGetInt32(out var index) || index < 0 ||
            cli.TryGetProperty("parentToolUseId", out var parent) && parent.ValueKind != JsonValueKind.Null ||
            cli.GetProperty("type").GetString() != (observed.Kind == SceneKind.ToolCalled ? "assistant" : "user")) throw Forbidden();
        // The existing512-call limit permits1024 literal call/return observations.
        return ObserveRawAsync(attempt, observed, toolIntents, 1024, ct);
    }

    private Task<RecordedEvent> ObserveRawAsync(HandoffAttempt attempt, SceneEvent observed,
        Dictionary<string, RawIntent> intents, int capacity, CancellationToken ct)
    {
        var captured = observed with { Payload = observed.Payload.Clone() };
        var canonical = SceneEventJson.CanonicalContent(captured, Observed.Observed);
        return Run(async token =>
        {
            RequireCurrent(attempt);
            if (authorization is null || !admitted || !started) throw Forbidden();
            if (intents.TryGetValue(captured.SourceId, out var intent))
            {
                if (!intent.Event.At.EqualsExact(captured.At) || intent.Canonical != canonical)
                    throw Conflict("The admitted raw observation is immutable.");
                if (intent.Receipt is not null) return intent.Receipt;
            }
            else
            {
                if (endedEvent is not null || intents.Count >= capacity) throw Forbidden();
                intent = new(captured, canonical);
                lock (sync) { Publish(token); intents.Add(captured.SourceId, intent); }
            }
            var saved = await RecordAsync(intent.Event, EventCapabilities.None, token, ProjectionDisposition.RawOnly).ConfigureAwait(false);
            lock (sync) { Publish(token); intent.Receipt = saved; }
            return saved;
        }, ct);
    }
    private static StringComparer FilePathComparer => OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
    private static bool SameFilePath(string left, string right) => FilePathComparer.Equals(left, right);
    private string ValidateFileObservation(SceneEvent observed)
    {
        SceneEventValidation.ValidateEnvelope(observed);
        if (observed.Seq != 0 || observed.At == default || observed.Kind != SceneKind.FileWritten ||
            observed.How != Observed.Observed || observed.Workspace != workspace || observed.Session != recipient.Session ||
            observed.Harness != recipient.Harness || observed.SourceId.StartsWith(ContractLimits.HostSourceIdPrefix, StringComparison.Ordinal))
            throw Forbidden();
        if (!SceneEventValidation.ValidatePayload(observed)) throw Forbidden();
        var artifact = observed.Payload.GetProperty("Artifact");
        if (artifact.ValueKind != JsonValueKind.Object) throw Forbidden();
        var digest = artifact.GetProperty("digest").GetString()!;
        if (digest.Length != 71 || !digest.StartsWith("sha256:", StringComparison.Ordinal) ||
            digest.Skip(7).Any(value => value is not (>= '0' and <= '9' or >= 'a' and <= 'f'))) throw Forbidden();
        if (artifact.TryGetProperty("commit", out var commit))
        {
            var value = commit.GetString()!;
            if (value.Length is not (40 or 64) || value.Any(ch => ch is not (>= '0' and <= '9' or >= 'a' and <= 'f')))
                throw Forbidden();
        }
        var path = artifact.GetProperty("path").GetString()!;
        var parts = path.Split('/');
        if (path.Any(char.IsControl) || path.Contains('\\') || path.Contains(':') || Path.IsPathRooted(path) ||
            parts.Any(part => part is "" or "." or ".." ||
                new[] { ".git", ".relate", ".mind", ".claude", ".codex", "AGENTS.md", "CLAUDE.md" }.Contains(part, StringComparer.OrdinalIgnoreCase) ||
                OperatingSystem.IsWindows() && (part.EndsWith(' ') || part.EndsWith('.')))) throw Forbidden();
        // This boundary checks grammar/confinement only. The recorder validates actual immutable bytes;
        // rereading a later working file here would misattribute newer user edits to the earlier call.
        var full = Path.GetFullPath(path, configuration.Checkout);
        var relative = Path.GetRelativePath(configuration.Checkout, full);
        if (Path.IsPathFullyQualified(relative) || relative is "." or ".." || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw Forbidden();
        return full;
    }
    internal Task<object> CallAsync(SourceRegistration caller, string name, JsonElement arguments, CancellationToken ct) => Run<object>(async token =>
    {
        if (!IsRecipient(caller) || authorization is null || !started || ended) throw Forbidden();
        if (name == "read_handover")
        {
            WireInput.Object(arguments, "task");
            if (WireInput.Text(arguments, "task") != configuration.TaskId) throw Forbidden();
            if (context is null)
            {
                var decisions = await store.ListDecisionsAsync(configuration.TaskId, token).ConfigureAwait(false);
                var keys = decisions.Select(decision => decision.Key).Order(StringComparer.Ordinal).ToArray();
                if (keys.Length > ContractLimits.MaxPacketRevisions || keys.Distinct(StringComparer.Ordinal).Count() != keys.Length)
                    throw Conflict("The task rule scope cannot be represented by one bounded context.");
                contextEvent = Event(SceneKind.ToolReturned, recipient.Session!, recipient.Harness, DateTimeOffset.UtcNow, "handoff-context", current!.Id,
                    new { handoverProtocol = "handover-v1", tool = "read_handover", Handoff = new { id = current.Id }, requiredKeys = keys, basis = "tool returned" });
                context = new(current.Details, current.Git.Checkout, contextEvent.SourceId, Array.AsReadOnly(keys));
            }
            await RecordAsync(contextEvent!, EventCapabilities.Handovers, token).ConfigureAwait(false);
            lock (sync) { Publish(token); contextIssued = true; }
            return context!;
        }
        if (name != "read_decision") throw Forbidden();
        WireInput.Object(arguments, "key"); var key = WireInput.Text(arguments, "key");
        if (!contextIssued || !context!.RequiredKeys.Contains(key, StringComparer.Ordinal)) throw Forbidden();
        var packet = Snapshot(await store.ReadDecisionAsync(new(workspace, recipient.Session!), key, token).ConfigureAwait(false));
        lock (sync)
        {
            Publish(token);
            if (issuedPackets.TryGetValue(packet.Id, out var prior) && JsonSerializer.Serialize(prior, SceneEventJson.Options) != JsonSerializer.Serialize(packet, SceneEventJson.Options))
                throw new MindStoreException(MindStoreError.DataIntegrityError, "A packet id cannot identify different issued results.");
            issuedPackets[packet.Id] = packet;
        }
        return Snapshot(packet);
    }, ct);

    /// <summary>Only the trusted owner supplies results already correlated with native context and canonical packets. No protocol route.</summary>
    public Task<RecordedEvent> ConfirmNativeReadsAsync(HandoffAttempt attempt, string observedContextSourceId,
        IReadOnlyList<HandoffPacket> observedPackets, CancellationToken ct = default)
    {
        var packets = observedPackets.Select(packet => new HandoffPacket(packet.Key, packet.Id)).OrderBy(packet => packet.Key, StringComparer.Ordinal).ToArray();
        return Run(async token =>
        {
            RequireCurrent(attempt);
            if (!started || !contextIssued || observedContextSourceId != context!.ContextSourceId ||
                !packets.Select(packet => packet.Key).SequenceEqual(context.RequiredKeys, StringComparer.Ordinal)) throw Forbidden();
            var payload = new { handoverProtocol = "handover-v1", Handoff = new { id = attempt.Id }, Context = new { sourceId = observedContextSourceId },
                Packets = packets.Select(packet => new { key = packet.Key, id = packet.Id }).ToArray(), basis = "tool returned" };
            var candidate = Event(SceneKind.SessionContinued, recipient.Session!, recipient.Harness, DateTimeOffset.UtcNow,
                "handoff-continued", attempt.Id, payload);
            if (continuationEvent is not null && continuationEvent.Payload.GetRawText() != candidate.Payload.GetRawText())
                throw Conflict("The original native receipt capture is immutable.");
            continuationEvent ??= candidate;
            if (confirmation is not null) return confirmation;
            var saved = await RecordAsync(continuationEvent, EventCapabilities.Handovers, token).ConfigureAwait(false);
            lock (sync) { Publish(token); confirmation = saved; }
            return saved;
        }, ct);
    }

    private SceneEvent Event(SceneKind kind, string session, HarnessId harness, DateTimeOffset at, string identityKind, string id, object payload)
    {
        var observed = new SceneEvent(0, MindDispatcher.StableIdentity(identityKind, workspace, id), at, workspace, session, harness,
            kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));
        SceneEventValidation.ValidatePayload(observed); return observed;
    }
    private async Task<RecordedEvent> RecordAsync(SceneEvent observed, EventCapabilities capability, CancellationToken ct, ProjectionDisposition projection = ProjectionDisposition.Applied)
    {
        var saved = await store.RecordAsync(observed, new(workspace, observed.Session, observed.Harness, Owner, Observed.Observed,
            capability | EventCapabilities.HostIdentity), ct).ConfigureAwait(false);
        if (saved.Metadata.Projection != projection || saved.Metadata.Export != ExportStatus.NotApplicable ||
            string.IsNullOrWhiteSpace(saved.Receipt.Id) || saved.Receipt.Id.Length > ContractLimits.MaxIdentifierLength ||
            saved.Receipt.Workspace != workspace || saved.Receipt.SourceId != observed.SourceId || saved.Receipt.Seq != saved.Event.Seq ||
            saved.Event.Seq <= 0 || saved.Event.SourceId != observed.SourceId || !saved.Event.At.EqualsExact(observed.At) ||
            SceneEventJson.CanonicalContent(saved.Event, saved.Event.How) != SceneEventJson.CanonicalContent(observed, observed.How))
            throw new MindStoreException(MindStoreError.DataIntegrityError, "The hand-over receipt does not match its captured fact.");
        return saved;
    }
    private void RequireCurrent(HandoffAttempt attempt)
    { if (!ReferenceEquals(attempt.Owner, this) || !ReferenceEquals(attempt, current)) throw Forbidden(); }
    private void Publish(CancellationToken ct)
    { ct.ThrowIfCancellationRequested(); ObjectDisposedException.ThrowIf(closed, this); }
    private static Packet Snapshot(Packet packet) => new(packet.Id, Array.AsReadOnly(packet.Includes.ToArray()));
    private Task<T> Run<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct)
    {
        lock (sync)
        {
            Publish(ct);
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var original = Task.Run(async () =>
            {
                await gate.Task.ConfigureAwait(false);
                using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, lifetime.Token);
                await serial.WaitAsync(linked.Token).ConfigureAwait(false);
                try
                {
                    var result = await operation(linked.Token).ConfigureAwait(false);
                    lock (sync) { Publish(linked.Token); return result; }
                }
                finally { serial.Release(); }
            });
            operations.RemoveAll(task => task.IsCompleted);
            operations.Add(original); gate.SetResult(); return original;
        }
    }
    public ValueTask DisposeAsync()
    {
        lock (sync)
        {
            if (shutdown is not null) return new(shutdown);
            closed = true; var originals = operations.ToArray();
            shutdown = Task.Run(async () =>
            {
                try { await lifetime.CancelAsync().ConfigureAwait(false); }
                finally
                {
                    try { await Task.WhenAll(originals).ConfigureAwait(false); }
                    catch (Exception error) when (error is not OutOfMemoryException) { /* Original operation outcomes stay with their callers. */ }
                    finally { lifetime.Dispose(); serial.Dispose(); }
                }
            });
            return new(shutdown);
        }
    }
    private static MindStoreException Forbidden() => new(MindStoreError.Forbidden, "Hand-over is unavailable in this scope or state.");
    private static MindStoreException Conflict(string message) => new(MindStoreError.Conflict, message);
}
