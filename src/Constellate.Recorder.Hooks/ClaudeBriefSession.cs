using System.Security.Cryptography;
using System.Text.Json;
using System.Threading.Channels;
using Constellate.Contracts;

namespace Constellate.Recorder.Hooks;

public readonly record struct ClaudeBriefActivity(bool CanFollowUp, bool CanInterrupt, Guid? ActiveFollowUp);

/// <summary>A command of this process that had no concluding fact when the process ended: whether the Overseer sent it, and
/// whether the ledger took the observation that the process ended first.</summary>
public readonly record struct ClaudeUnansweredCommand(Guid Command, bool Overseer, bool Recorded);

/// <summary>One stream-JSON conversation attached to one original process and its confirmed receipts.</summary>
public sealed class ClaudeBriefSession
{
    private sealed record Turn(Guid? CommandId, Guid WireId, string Text)
    {
        public bool NativeStarted { get; set; }
        public bool EchoRecorded { get; set; }
        public bool ResultSeen { get; set; }
        public TaskCompletionSource ResultRecorded { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private sealed record Dispatch(Guid Id, string? Text, Guid? Target)
    {
        public TaskCompletionSource Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private readonly object gate = new();
    private readonly Guid initializeId = Guid.NewGuid();
    private readonly TaskCompletionSource initialized = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Channel<Dispatch> commands = Channel.CreateUnbounded<Dispatch>(new() { SingleReader = true });
    private readonly HashSet<Guid> admitted = [];
    // Every command this process was given, or saved for it and never given, in order, and those whose concluding fact
    // (a result, a control reply, a skip) the ledger took. Kept to say what was left without one when the process ended.
    private readonly List<(Guid Id, bool Overseer)> requested = [];
    private readonly HashSet<Guid> concluded = [];
    private StandardCliBinding? binding;
    private ClaudeEventSink? sink;
    private string? nativeSession;
    private string? ruleReadInitialization;
    private Turn? turn;
    private Turn? settled;
    private Dispatch? queued;
    private Dispatch? interrupt;
    private bool resultUnconfirmed;
    private bool closed;
    private bool continued;
    private volatile bool messageWritten;
    private int turnsEnded;
    // When this process last became idle (its last turn ended and no message is queued or under way), as a Stopwatch
    // timestamp; null while a turn runs, before the first turn ends and once the input is closed (8 December).
    private long? idleSince;
    // How the run stops this process when its owner releases it while it is idle, and whether it was released (8 December).
    private Action? release;
    private bool released;

    public event Action? ActivityChanged;

    private ClaudeFileCaptureStop? fileCaptureStopped;

    /// <summary>
    /// When and why this process's file recording stopped, once it has (issue 2): files it writes from then on are not in the
    /// ledger, so its PLAN.md as recorded may be older than the one on disk. Said with <see cref="ActivityChanged"/>.
    /// </summary>
    public ClaudeFileCaptureStop? FileCaptureStopped => Volatile.Read(ref fileCaptureStopped);

    /// <returns>True the first time, when it is said; false when this process's stop was already said.</returns>
    internal bool ReportFileCaptureStopped(ClaudeFileCaptureStop stop)
    {
        if (Interlocked.CompareExchange(ref fileCaptureStopped, stop, null) is not null) return false;
        ActivityChanged?.Invoke();
        return true;
    }

    /// <summary>How many turns of this process reported their result, for the run log's turn count.</summary>
    public int TurnsEnded => Volatile.Read(ref turnsEnded);

    /// <summary>
    /// The conversation of a process that continues a saved native session. It sends no brief: the first input is the
    /// owner's next message, and it is accepted once Claude Code has acknowledged the input channel.
    /// </summary>
    public static ClaudeBriefSession Continue(string savedNativeSession)
    {
        if (!ClaudeChatRetention.IsNativeSessionId(savedNativeSession))
            throw new ArgumentException("A saved native session id is required.", nameof(savedNativeSession));
        return new() { continued = true, nativeSession = savedNativeSession };
    }

    public bool Continued => continued;

    private volatile bool testsOff;

    /// <summary>
    /// Set by the launch before the process starts: the session could have run its tests, but its test-command guard did not
    /// answer as it must, so it was started without Bash. The chat says so while it runs.
    /// </summary>
    public bool TestsOff
    {
        get => testsOff;
        internal set => testsOff = value;
    }

    /// <summary>A launch attached this conversation to its process's binding: the launch was prepared and its process was about to start.</summary>
    public bool Attached
    {
        get { lock (gate) return binding is not null; }
    }

    /// <summary>Claude Code acknowledged the input channel of this process.</summary>
    public bool InputAcknowledged => initialized.Task.IsCompletedSuccessfully;

    /// <summary>A user message, the brief or a follow-up, was written to the input of this process.</summary>
    public bool MessageWritten => messageWritten;

    /// <summary>The process this conversation was attached to has ended, or its owner gave it up: its input is closed.</summary>
    public bool Closed
    {
        get { lock (gate) return closed; }
    }

    public string? RuleReadInitialization
    {
        get { lock (gate) return closed ? null : ruleReadInitialization; }
    }

    public ClaudeBriefActivity Activity
    {
        get
        {
            lock (gate) return new(
                !closed && !released && !resultUnconfirmed && queued is null && interrupt is null && turn is null && settled is not null,
                !closed && !released && queued is null && interrupt is null && turn is { NativeStarted: true, ResultSeen: false },
                turn?.CommandId);
        }
    }

    /// <summary>Its owner released this process while it was idle (<see cref="TryRelease"/>): it is ending and takes no message.</summary>
    public bool Released
    {
        get { lock (gate) return released; }
    }

    /// <summary><see cref="TryRelease"/> would release this process now: its run has started and it waits for a message.</summary>
    public bool CanRelease
    {
        get { lock (gate) return !released && release is not null && IdleLocked; }
    }

    /// <summary>
    /// Ends this process while it waits for a message, as its idle limit would, so that its owner can start another (8 December).
    /// Only an idle process is released: its last turn has ended and no message is queued, under way or being interrupted. From
    /// then on it takes no message: a request given to it after this is refused, never written to its input, so nothing is ever
    /// sent to a process that is being stopped. True when the process is ending by this release, now or earlier; false while a
    /// turn runs, before its first turn ends, before its run started or after its input closed.
    /// </summary>
    public bool TryRelease()
    {
        Action stop;
        lock (gate)
        {
            if (released) return true;
            if (!IdleLocked || release is null) return false;
            released = true;
            stop = release;
        }
        stop();
        ActivityChanged?.Invoke();
        return true;
    }

    /// <summary>The run's way to stop this process, given once its run has a deadline to cancel.</summary>
    internal void OnRelease(Action stop)
    {
        lock (gate)
        {
            if (release is not null) throw new InvalidOperationException("The interaction already has a release.");
            release = stop;
        }
    }

    /// <summary>
    /// How long this process has waited for a message since its last turn ended, or null while a turn is under way, a message is
    /// queued, no turn has ended yet, or its input is closed. A continued chat waits from the moment Claude Code acknowledged its
    /// input. The owner's idle limit is counted from here (8 December).
    /// </summary>
    public TimeSpan? IdleFor
    {
        get { lock (gate) return IdleLocked && idleSince is { } since ? System.Diagnostics.Stopwatch.GetElapsedTime(since) : null; }
    }

    private bool IdleLocked => !closed && turn is null && queued is null && interrupt is null && settled is not null;

    /// <summary>Notes when the process became idle, then tells the owner that its activity changed.</summary>
    private void Changed()
    {
        lock (gate) idleSince = IdleLocked ? idleSince ?? System.Diagnostics.Stopwatch.GetTimestamp() : null;
        ActivityChanged?.Invoke();
    }

    internal bool HasActiveTurn
    {
        get { lock (gate) return !closed && turn is { ResultSeen: false, NativeStarted: true }; }
    }

    /// <summary>
    /// The active turn whose words may be recorded while it works: the brief's turn, or a follow-up whose input echo was recorded,
    /// as for its reply. Null between turns.
    /// </summary>
    internal Guid? WordsTurn
    {
        get
        {
            lock (gate) return !closed && turn is { ResultSeen: false, NativeStarted: true } active &&
                (active.CommandId is null || active.EchoRecorded) ? active.WireId : null;
        }
    }

    /// <summary>One text block the agent wrote during <paramref name="wireTurn"/>, as written, at the time its frame arrived.</summary>
    internal Task<RecordedEvent> RecordWordsAsync(Guid wireTurn, string text, long ordinal, int block, DateTimeOffset at, CancellationToken ct)
    {
        var identity = InterimWordsEvent.Identity(wireTurn, ordinal, block);
        var payload = JsonSerializer.SerializeToElement(new { Interaction = new { id = identity, author = "claude-code", text, at } });
        return sink!(new(0, identity, at, binding!.Workspace, binding.Session, HarnessId.ClaudeCode,
            SceneKind.InterimWordsObserved, Observed.Observed, payload), ct);
    }

    /// <summary>The same bounds as a recorded reply: nonblank, at most a rule's length, without a NUL character.</summary>
    internal static bool IsRecordableWords([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? text) => !string.IsNullOrWhiteSpace(text) &&
        text.Length <= ContractLimits.MaxRevisionTextLength && !text.Contains('\0');

    internal void Attach(StandardCliBinding original, ClaudeEventSink record)
    {
        lock (gate)
        {
            if (closed || binding is not null) throw new InvalidOperationException("The interaction already has an owner.");
            binding = original;
            sink = record;
        }
    }

    public Task DispatchAsync(RecordedEvent receipt)
    {
        var original = ConfirmedCommand(receipt);
        var payload = original.Payload;
        var command = payload.GetProperty("Command");
        var id = command.GetProperty("id").GetGuid();
        var followUp = command.GetProperty("action").GetString() == SessionCommandEvent.FollowUp;
        var target = followUp || command.GetProperty("target").ValueKind == JsonValueKind.Null
            ? null : (Guid?)command.GetProperty("target").GetGuid();
        var dispatch = new Dispatch(id, followUp ? command.GetProperty("text").GetString() : null, target);
        lock (gate)
        {
            // A released process is ending: the request is refused here, before anything is written to its input.
            if (closed || released || binding is null || original.Workspace != binding.Workspace ||
                payload.GetProperty("Session").GetProperty("id").GetString() != binding.Session)
                throw new InvalidOperationException("The request has no original live process.");
            if (command.TryGetProperty("Overseer", out var grant) &&
                (ruleReadInitialization is null || grant.GetProperty("initialization").GetString() != ruleReadInitialization))
                throw new InvalidOperationException("The Overseer request needs the original verified rule-only process.");
            if (admitted.Contains(id)) throw new InvalidOperationException("This command was already admitted.");
            if (queued is not null || interrupt is not null || (followUp
                ? turn is not null || settled is null || resultUnconfirmed
                : !IsTarget(turn, target) && !IsTarget(settled, target)))
                throw new InvalidOperationException("The command is unavailable at the current turn.");
            admitted.Add(id);
            requested.Add((id, IsOverseer(command)));
            queued = dispatch;
            if (!commands.Writer.TryWrite(dispatch)) throw new InvalidOperationException("The original input has closed.");
        }
        Changed();
        return dispatch.Completion.Task;
    }

    public Task SkipOverseerAsync(RecordedEvent receipt, CancellationToken ct)
    {
        var original = ConfirmedCommand(receipt);
        var command = original.Payload.GetProperty("Command");
        var id = command.GetProperty("id").GetGuid();
        lock (gate)
        {
            ct.ThrowIfCancellationRequested();
            if (closed || binding is null || original.Workspace != binding.Workspace ||
                original.Payload.GetProperty("Session").GetProperty("id").GetString() != binding.Session ||
                !command.TryGetProperty("Overseer", out var scope) || ruleReadInitialization is null ||
                scope.GetProperty("initialization").GetString() != ruleReadInitialization || !admitted.Add(id))
                throw new InvalidOperationException("The original unspent Overseer dispatch is unavailable.");
            requested.Add((id, true));
        }
        return RecordAsync(id, SessionCommandEvent.DispatchSkipped, null, DateTimeOffset.UtcNow, ct);
    }

    /// <summary>
    /// A request the ledger holds for this process that was never given to it: its save finished as the process ended, or its
    /// dispatch was refused. When the process ends it is one of the commands left without a result.
    /// </summary>
    public void Unsent(RecordedEvent receipt)
    {
        var original = ConfirmedCommand(receipt);
        var command = original.Payload.GetProperty("Command");
        var id = command.GetProperty("id").GetGuid();
        lock (gate)
        {
            if (binding is null || original.Workspace != binding.Workspace ||
                original.Payload.GetProperty("Session").GetProperty("id").GetString() != binding.Session)
                throw new InvalidOperationException("The request does not belong to this process.");
            if (!requested.Any(item => item.Id == id)) requested.Add((id, IsOverseer(command)));
        }
    }

    /// <summary>The commands of this process that have no concluding fact in the ledger, as far as this process knows.</summary>
    public IReadOnlyList<(Guid Command, bool Overseer)> Unanswered
    {
        get { lock (gate) return requested.Where(item => !concluded.Contains(item.Id)).ToArray(); }
    }

    /// <summary>
    /// Once the process has ended, records for each command left without a concluding fact that the process ended first, at
    /// <paramref name="at"/>, the time its exit was observed, with what the owner saw of why. A command the ledger refuses
    /// it for is returned as not recorded. The outcome of the turn is never stated: only that its process ended.
    /// </summary>
    public async Task<IReadOnlyList<ClaudeUnansweredCommand>> RecordProcessEndedAsync(DateTimeOffset at, string? reason, CancellationToken ct)
    {
        (Guid Id, bool Overseer)[] open;
        lock (gate)
        {
            if (!closed || binding is null) throw new InvalidOperationException("The process has not ended.");
            open = requested.Where(item => !concluded.Contains(item.Id)).ToArray();
        }
        var outcomes = new List<ClaudeUnansweredCommand>();
        foreach (var (id, overseer) in open)
        {
            var recorded = false;
            try
            {
                await sink!(ProcessEndedObservation(binding!.Workspace, binding.Session, id, at, reason), ct).ConfigureAwait(false);
                lock (gate) concluded.Add(id);
                recorded = true;
            }
            catch (Exception error) when (error is not OutOfMemoryException) { }
            outcomes.Add(new(id, overseer, recorded));
        }
        return outcomes;
    }

    /// <summary>The owner's observation that the process <paramref name="command"/> was sent to ended with no result recorded for it.</summary>
    public static SceneEvent ProcessEndedObservation(string workspace, string session, Guid command, DateTimeOffset at, string? reason)
    {
        var identity = new { id = command, fact = SessionCommandEvent.ProcessEnded };
        var payload = reason is null ? JsonSerializer.SerializeToElement(new { Command = identity })
            : JsonSerializer.SerializeToElement(new { Command = identity, Ended = new { reason } });
        return new(0, SessionCommandEvent.ObservationSource(command, SessionCommandEvent.ProcessEnded), at, workspace, session,
            HarnessId.ClaudeCode, SceneKind.SessionCommandObserved, Observed.Observed, payload);
    }

    private static bool IsOverseer(JsonElement command) =>
        command.TryGetProperty("Overseer", out _) || command.TryGetProperty("OverseerPlan", out _);

    private static SceneEvent ConfirmedCommand(RecordedEvent receipt)
    {
        var original = receipt.Event;
        if (original.Kind != SceneKind.SessionCommandRequested || original.Seq <= 0 ||
            receipt.Receipt.Seq != original.Seq || receipt.Receipt.SourceId != original.SourceId ||
            receipt.Receipt.Workspace != original.Workspace ||
            receipt.Metadata is not { Projection: ProjectionDisposition.Applied, Export: ExportStatus.NotApplicable } ||
            !SceneEventValidation.ValidatePayload(original))
            throw new InvalidDataException("A confirmed session command request is required.");
        return original;
    }

    internal async Task WriteAsync(StreamWriter writer, string brief, CancellationToken ct)
    {
        writer.NewLine = "\n";
        writer.AutoFlush = true;
        await writer.WriteLineAsync(ControlLine(initializeId, new
        {
            subtype = "initialize", hooks = new { }, sdkMcpServers = Array.Empty<string>()
        }).AsMemory(), ct);
        await initialized.Task.WaitAsync(ct);
        if (!continued)
        {
            Task initial;
            lock (gate)
            {
                ct.ThrowIfCancellationRequested();
                turn = new(null, Guid.NewGuid(), brief);
                initial = writer.WriteLineAsync(UserLine(turn, "").AsMemory(), ct);
            }
            await initial;
            messageWritten = true;
        }
        await foreach (var dispatch in commands.Reader.ReadAllAsync(ct).ConfigureAwait(false))
        {
            try
            {
                await WriteCommandAsync(writer, dispatch, ct).ConfigureAwait(false);
            }
            catch (Exception error)
            {
                dispatch.Completion.TrySetException(error);
                throw;
            }
            finally
            {
                lock (gate) queued = null;
                Changed();
            }
            dispatch.Completion.TrySetResult();
        }
    }

    private async Task WriteCommandAsync(StreamWriter writer, Dispatch dispatch, CancellationToken ct)
    {
        var control = dispatch.Text is null ? ControlLine(dispatch.Id, new { subtype = "interrupt" }) : null;
        Task? write = null;
        Turn? skipped = null;
        lock (gate)
        {
            ct.ThrowIfCancellationRequested();
            if (closed) throw new InvalidOperationException("The original input has closed.");
            if (dispatch.Text is { } text)
            {
                if (turn is not null || settled is null || nativeSession is null || interrupt is not null || resultUnconfirmed)
                    throw new InvalidOperationException("A follow-up requires an idle original turn.");
                turn = new(dispatch.Id, dispatch.Id, text);
                write = writer.WriteLineAsync(UserLine(turn, nativeSession).AsMemory(), ct);
            }
            else if (turn is { NativeStarted: true, ResultSeen: false } active && active.CommandId == dispatch.Target)
            {
                interrupt = dispatch;
                // Serialize the last target check with entry to the original pipe write.
                write = writer.WriteLineAsync(control.AsMemory(), ct);
            }
            else
            {
                var finished = turn is { ResultSeen: true } ? turn : settled;
                if (!IsTarget(finished, dispatch.Target))
                    throw new InvalidOperationException("The interrupt target is no longer identifiable.");
                skipped = finished;
            }
        }
        if (write is not null)
        {
            await write.ConfigureAwait(false);
            if (dispatch.Text is not null) messageWritten = true;
        }
        else
        {
            await skipped!.ResultRecorded.Task.WaitAsync(ct).ConfigureAwait(false);
            await RecordAsync(dispatch.Id, SessionCommandEvent.DispatchSkipped, null, DateTimeOffset.UtcNow, ct).ConfigureAwait(false);
        }
    }

    internal void ObserveInitialization(string session, string? ruleReadSource = null)
    {
        lock (gate)
        {
            if (turn is null && !continued || nativeSession is not null && session != nativeSession)
                throw new InvalidDataException("The native initialization does not identify the active turn.");
            nativeSession = session;
            ruleReadInitialization ??= ruleReadSource;
            if (turn is not null) turn.NativeStarted = true;
        }
        Changed();
    }

    internal async Task ObserveControlAsync(JsonElement response, ReadOnlyMemory<byte> bytes, long ordinal, DateTimeOffset at, CancellationToken ct)
    {
        CliJson.RejectDuplicates(response);
        if (!response.TryGetProperty("response", out var reply) || reply.ValueKind != JsonValueKind.Object ||
            !TryId(reply, "request_id", out var id) ||
            !reply.TryGetProperty("subtype", out var type) || type.ValueKind != JsonValueKind.String)
            throw new InvalidDataException("The Claude control response is invalid.");
        var accepted = type.GetString() == "success";
        if (!accepted && type.GetString() != "error")
            throw new InvalidDataException("The Claude control response is unrecognized.");
        if (id == initializeId)
        {
            if (!accepted || !initialized.TrySetResult())
                throw new InvalidDataException("The Claude input initialization was not confirmed once.");
            if (!continued) return;
            // No brief precedes the owner's next message here. This placeholder is never an interrupt target.
            var before = new Turn(null, Guid.Empty, "");
            before.ResultRecorded.TrySetResult();
            lock (gate) settled = before;
            Changed();
            return;
        }
        string session;
        lock (gate)
        {
            if (interrupt?.Id != id) return;
            session = nativeSession ?? throw new InvalidDataException("The interrupt has no bound native session.");
            if (response.TryGetProperty("session_id", out var reported) &&
                (reported.ValueKind != JsonValueKind.String || reported.GetString() != session))
                throw new InvalidDataException("The interrupt response belongs to another native session.");
        }
        await RecordAsync(id, accepted ? SessionCommandEvent.ControlAccepted : SessionCommandEvent.ControlRejected,
            Frame(session, ordinal, bytes), at, ct).ConfigureAwait(false);
        lock (gate) interrupt = null;
        Changed();
    }

    internal async Task ObserveEchoAsync(JsonElement item, ReadOnlyMemory<byte> bytes, long ordinal, DateTimeOffset at, CancellationToken ct)
    {
        if (!item.TryGetProperty("isReplay", out var replay) || replay.ValueKind != JsonValueKind.True) return;
        CliJson.RejectDuplicates(item);
        Turn active;
        string session;
        lock (gate)
        {
            active = turn ?? throw new InvalidDataException("Claude echoed input without an active turn.");
            session = nativeSession ?? throw new InvalidDataException("Claude echoed input without its initialized session.");
            if (active.ResultSeen || active.EchoRecorded || !TryId(item, "uuid", out var uuid) || uuid != active.WireId ||
                !item.TryGetProperty("session_id", out var reported) || reported.GetString() != session ||
                !item.TryGetProperty("message", out var message) || !ExactEcho(message, active.Text))
                throw new InvalidDataException("The Claude input echo does not match the original turn.");
        }
        if (active.CommandId is { } id)
            await RecordAsync(id, SessionCommandEvent.InputEcho, Frame(session, ordinal, bytes), at, ct).ConfigureAwait(false);
        lock (gate) { active.EchoRecorded = true; active.NativeStarted = true; }
        Changed();
    }

    internal bool BeginResult(string session)
    {
        bool first;
        lock (gate)
        {
            if (nativeSession != session || turn is not { NativeStarted: true, ResultSeen: false } active)
                throw new InvalidDataException("The Claude result does not identify the active turn.");
            active.ResultSeen = true;
            turnsEnded++;
            first = active.CommandId is null || !active.EchoRecorded;
        }
        Changed();
        return first;
    }

    internal async Task CompleteResultAsync(string session, bool? succeeded, ReadOnlyMemory<byte> bytes, long ordinal, DateTimeOffset at,
        CancellationToken ct, string? reply = null)
    {
        Turn active;
        lock (gate) active = turn ?? throw new InvalidDataException("The active Claude result is missing.");
        if (active.CommandId is { } id && active.EchoRecorded && succeeded.HasValue)
            await RecordAsync(id, succeeded.Value ? SessionCommandEvent.TurnSucceeded : SessionCommandEvent.TurnFailed,
                Frame(session, ordinal, bytes), at, ct).ConfigureAwait(false);
        if ((active.CommandId is null || active.EchoRecorded) && succeeded == true && IsRecordableWords(reply))
        {
            var identity = "claude-reply:" + active.WireId.ToString("N");
            var payload = JsonSerializer.SerializeToElement(new { Interaction = new { id = identity, author = "claude-code", text = reply, at } });
            await sink!(new(0, identity, at, binding!.Workspace, binding.Session, HarnessId.ClaudeCode,
                SceneKind.TurnEnded, Observed.Observed, payload), ct).ConfigureAwait(false);
        }
        lock (gate)
        {
            settled = active;
            turn = null;
            if (succeeded is null || active.CommandId.HasValue && !active.EchoRecorded)
            {
                resultUnconfirmed = true;
                active.ResultRecorded.TrySetCanceled();
            }
            else active.ResultRecorded.TrySetResult();
        }
        Changed();
    }

    internal void Close()
    {
        lock (gate)
        {
            closed = true;
            commands.Writer.TryComplete();
            queued?.Completion.TrySetCanceled();
        }
        Changed();
    }

    private async Task<RecordedEvent> RecordAsync(Guid id, string fact, object? native, DateTimeOffset at, CancellationToken ct)
    {
        var command = new { id, fact };
        var payload = native is null ? JsonSerializer.SerializeToElement(new { Command = command }) :
            JsonSerializer.SerializeToElement(new { Command = command, Native = native });
        var saved = await sink!(new(0, SessionCommandEvent.ObservationSource(id, fact), at, binding!.Workspace, binding.Session,
            HarnessId.ClaudeCode, SceneKind.SessionCommandObserved, Observed.Observed, payload), ct).ConfigureAwait(false);
        // A result, a control reply or a skip concludes its command; an echo does not.
        if (fact != SessionCommandEvent.InputEcho) lock (gate) concluded.Add(id);
        return saved;
    }

    private static bool IsTarget(Turn? candidate, Guid? target) => candidate is { NativeStarted: true } && candidate.CommandId == target;
    private static object Frame(string session, long ordinal, ReadOnlyMemory<byte> bytes) =>
        new { session, ordinal, digest = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes.Span)) };
    private static string ControlLine(Guid id, object request) => JsonSerializer.Serialize(new { type = "control_request", request_id = id, request });
    private static string UserLine(Turn input, string session) => JsonSerializer.Serialize(new
    {
        type = "user", uuid = input.WireId, session_id = session, parent_tool_use_id = (string?)null,
        message = new { role = "user", content = new[] { new { type = "text", text = input.Text } } }
    });
    private static bool TryId(JsonElement item, string field, out Guid id)
    {
        id = default;
        return item.TryGetProperty(field, out var value) && value.ValueKind == JsonValueKind.String && value.TryGetGuid(out id);
    }

    private static bool ExactEcho(JsonElement message, string expected)
    {
        if (message.ValueKind != JsonValueKind.Object || !message.TryGetProperty("role", out var role) || role.GetString() != "user" ||
            !message.TryGetProperty("content", out var content)) return false;
        if (content.ValueKind == JsonValueKind.String) return content.GetString() == expected;
        return content.ValueKind == JsonValueKind.Array && content.GetArrayLength() == 1 &&
            content[0].TryGetProperty("type", out var type) && type.GetString() == "text" &&
            content[0].TryGetProperty("text", out var text) && text.GetString() == expected;
    }
}
