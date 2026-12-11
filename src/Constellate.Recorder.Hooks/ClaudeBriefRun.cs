using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Recorder.Hooks;

public enum ClaudeBriefModel { Sonnet, Haiku }

public sealed class ClaudeBriefOptions(StandardCliOptions launch, string checkout, string brief, ClaudeBriefModel model)
{
    internal StandardCliOptions Launch { get; } = launch;
    internal string Checkout { get; } = checkout;
    internal string Brief { get; } = brief;
    internal ClaudeBriefModel Model { get; } = model;
    [System.Text.Json.Serialization.JsonIgnore]
    public string? FileCaptureAssembly { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public ClaudeBriefSession? Interaction { get; init; }
    public bool RuleReadOnly { get; init; }
    public bool CaptureReplies { get; init; }
    /// <summary>The owner's opt-in to keep Claude Code's own session, and the native session to continue when there is one.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public ClaudeChatRetention? Retention { get; init; }
    /// <summary>
    /// With an <see cref="Interaction"/>: how long the process may wait for a message after its last turn ended before Constellate
    /// stops it, as it stops it at the run's time limit (<see cref="StandardCliOptions.Timeout"/>, then its hard cap). Null: none
    /// but the cap (8 December).
    /// </summary>
    public TimeSpan? IdleLimit { get; init; }

    /// <summary>The longest hard cap an interactive run may have (<see cref="StandardCliOptions.Timeout"/>); other runs keep three minutes.</summary>
    public static TimeSpan LongestInteractiveRun { get; } = TimeSpan.FromHours(12);
    /// <summary>The session's standing text; <paramref name="runsTests"/>: it is offered Bash for its tests (the launch's decision).</summary>
    internal string PolicyFor(bool runsTests) => RuleReadOnly
        ? "Review only the workspace rules available from Constellate. Use the requested rule keys and report what you find."
        : "Work only in the selected checkout, using the offered tools. Before changing files, list workspace rules for task " +
        JsonSerializer.Serialize(Launch.Key) + " and read any applicable rules. The list names each item without its words: to know, " +
        "follow or quote an item's words, read it with read_decision. " + PlanPolicy + " Keep protected configuration and ledger files untouched. " +
        (runsTests ? ClaudeTestCommands.Policy + " " : "") + MemoryPolicy + " Finish with a concise report. Only the human can approve a rule.";

    /// <summary>
    /// What a session that may change files is told about the plan (8 December, the final take): a step it finishes is ticked at
    /// once, so that the Overseer, which reads the ticks, follows the work. Before each step it looks the shared items up again,
    /// so that an item the person approved after it started reaches it as a delivery the ledger records (tool returned), and the
    /// Overseer's next follow-up, which quotes only what the session received, quotes it (problem 6 of the final take: "Practices
    /// you received: none current"). The Overseer's follow-up keeps its fixed words.
    /// </summary>
    internal const string PlanPolicy = "When PLAN.md lists steps as \"- [ ] step\" lines, tick each step (\"- [x]\") in PLAN.md " +
        "as soon as you finish it, before you go on to the next. " + LookUpAgainPolicy;

    /// <summary>The part of <see cref="PlanPolicy"/> that has a session look the shared items up again before each step.</summary>
    internal const string LookUpAgainPolicy = "Before you start each step, look the rules up again: list them with list_decisions " +
        "for the same task, then read with read_decision each item that applies, so that items approved since you started reach you.";

    /// <summary>
    /// A session that may change files and has its hooks may also run the project's tests (8 December, ClaudeTestCommands), once
    /// the launcher has seen its test-command guard answer as it must (<see cref="StandardCliLaunch.RunsTests"/>).
    /// </summary>
    internal bool MayRunTests => !RuleReadOnly && FileCaptureAssembly is not null;

    /// <summary>What a session that may propose is told about what the person states in the chat (W4), and that an item meant for
    /// this task only is proposed with scope task (W5).</summary>
    internal const string MemoryPolicy = "When the person states a rule (a decision about how the project is built, such as its language, a library or its database, is a rule), " +
        "a preference or a way of working, propose it with propose_revision " +
        "under a new key, with its kind (rule, preference or practice), the person's own words as the text and no evidence. " +
        "When the person says it is for this task only, also give scope task. " +
        "It is kept only when the person approves it in Constellate.";

    internal void Validate()
    {
        if (Launch.Harness != StandardCliHarness.ClaudeCode || !Enum.IsDefined(Model) ||
            (Launch.BitdeerRoute is not null && Model != ClaudeBriefModel.Sonnet) ||
            (RuleReadOnly && FileCaptureAssembly is not null) ||
            !Path.IsPathFullyQualified(Checkout) || !Directory.Exists(Checkout) ||
            string.IsNullOrWhiteSpace(Brief) || Brief.Length > ContractLimits.MaxTaskBriefLength ||
            Path.GetExtension(Launch.Executable).ToLowerInvariant() is ".cmd" or ".bat" or ".ps1" ||
            Retention?.ResumeNativeSession is { } native && (Interaction is not { Continued: true } || !ClaudeChatRetention.IsNativeSessionId(native)) ||
            Retention is { FramesBefore: < 0 } or { ResumeNativeSession: null, FramesBefore: not 0 } ||
            IdleLimit is { } idle && (Interaction is null || idle < TimeSpan.FromMilliseconds(100) || idle > LongestInteractiveRun))
            throw new InvalidDataException("The Claude task launch is invalid.");
        _ = new UTF8Encoding(false, true).GetByteCount(Brief);
        StandardCliLaunch.RealPath(Checkout);
        StandardCliLaunch.RealPath(Launch.Executable);
        ClaudeFileCaptureFiles.Separate(Checkout, Launch.PrivateParent);
    }
}

public sealed record ClaudeBriefResult(StandardCliOutcome ProcessOutcome, bool StartRecorded, bool EndRecorded,
    int? ExitCode, string? ReportedModel, bool? ResultSucceeded, decimal? ClientCostUsd, bool CleanupConfirmed)
{
    public int FileVersionsRecorded { get; init; }
    public bool FileCaptureUnconfirmed { get; init; }
    public int? ToolDenialsReported { get; init; }
    public bool? WriteToolOffered { get; init; }
    public bool? MindConnectionReported { get; init; }
    /// <summary>
    /// The session could have run its tests, but its test-command guard did not answer as it must before the launch, so it was
    /// started without Bash (<see cref="ClaudeBriefSession.TestsOff"/>).
    /// </summary>
    public bool TestsOff { get; init; }
    /// <summary>The process reported its native session and the owner's private resume record was written or already existed.</summary>
    public bool NativeSessionKept { get; init; }
    /// <summary>The process exited without a recorded session end, because the chat was kept and the owner did not end it.</summary>
    public bool SessionLeftOpen { get; init; }
    /// <summary>A continued process reported the saved native session in its initialization frame.</summary>
    public bool ResumeConfirmed { get; init; }
    /// <summary>A continued process stopped by itself, or reported another session, before it reported the saved one.</summary>
    public bool ResumeRefused { get; init; }
    public bool ResumeSessionMismatch { get; init; }
    /// <summary>A continued process sent a frame that was not accepted, other than one naming another session, before the saved session was confirmed.</summary>
    public bool ResumeFrameRefused { get; init; }
    /// <summary>A user message, the brief or a follow-up, was written to the input of this process.</summary>
    public bool MessageWritten { get; init; }
    /// <summary>A process was started for this launch.</summary>
    public bool ProcessStarted { get; init; }
    /// <summary>When the exit of this process was observed, if its cleanup was confirmed.</summary>
    public DateTimeOffset? ExitObservedAt { get; init; }
    /// <summary>
    /// When the exit of the process itself was observed and its exit code is known, whether or not its cleanup was confirmed.
    /// Without confirmed cleanup this is not a session end: the ledger takes one only after the process, its streams and its
    /// bridge have settled.
    /// </summary>
    public DateTimeOffset? ProcessExitAt { get; init; }
    /// <summary>
    /// Constellate stopped the process because the run reached a time limit: its hard cap (<see cref="StandardCliOptions.Timeout"/>)
    /// or its idle limit (<see cref="ClaudeBriefOptions.IdleLimit"/>).
    /// </summary>
    public bool TimeLimitReached { get; init; }
    /// <summary>Of <see cref="TimeLimitReached"/>: the limit reached was the idle limit, counted from the end of the last turn.</summary>
    public bool IdleLimitReached { get; init; }
    /// <summary>
    /// Constellate stopped the process while it waited for a message, because its owner released it to start another session
    /// (<see cref="ClaudeBriefSession.TryRelease"/>, 8 December). Not a time limit: a message left without a result is recorded as
    /// ended with its process for the reason <c>stopped</c>.
    /// </summary>
    public bool ReleasedWhileIdle { get; init; }
}

/// <summary>Records one original Claude process and, when requested, its final replies.</summary>
public static class ClaudeBriefRun
{
    public static async Task<string> MeasureFileDigestAsync(string checkout, string artifactPath, CancellationToken ct)
    {
        if (ClaudeFileCaptureFiles.Resolve(checkout, artifactPath) != artifactPath)
            throw new InvalidDataException("The recorded file path is unavailable in the selected checkout.");
        return ClaudeFileCaptureFiles.Digest(await ClaudeFileCaptureFiles.ReadWorkingAsync(Path.Combine(checkout, artifactPath), ct,
            requireUtf8: false).ConfigureAwait(false));
    }

    public static async Task<ClaudeBriefResult> ExecuteAsync(ClaudeBriefOptions options, ClaudeEventSink sink, CancellationToken ct)
    {
        var launch = await StandardCliLaunch.PrepareBriefAsync(options, ct).ConfigureAwait(false);
        var binding = options.Launch.Binding;
        var interaction = options.Interaction;
        if (interaction is not null) interaction.TestsOff = launch.TestsOff;
        interaction?.Attach(binding, sink);
        var run = Path.GetFileName(launch.Directory);
        using var runDeadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        runDeadline.CancelAfter(options.Launch.Timeout);
        var runToken = runDeadline.Token;
        // The idle limit: the process is stopped as at the run's time limit once it has waited that long for a message after its
        // last turn ended (8 December). A turn under way is never stopped by it. Its owner may also release it while it is idle,
        // to start another session: it is stopped the same way. Whichever comes first is why it was stopped. The run's own
        // deadline, its cap or its owner's stop, counts too: a release that comes once the cap has stopped the process, while it is
        // still exiting, waits for that exit like any other but is not why it ended (8 December, the independent check).
        const int ByIdleLimit = 1, ByRelease = 2, ByDeadline = 3;
        var stoppedBy = 0;
        using var deadlineCause = runToken.Register(() => Interlocked.CompareExchange(ref stoppedBy, ByDeadline, 0));
        void StopIdle(int cause)
        {
            if (Interlocked.CompareExchange(ref stoppedBy, cause, 0) != 0) return;
            // Off the caller's thread: an owner releases the process under its own lock, and the stop runs the run's own callbacks.
            if (cause == ByRelease) _ = Task.Run(Stop);
            else Stop();
        }
        void Stop()
        {
            try { runDeadline.Cancel(); }
            catch (Exception error) when (error is not OutOfMemoryException) { }
        }
        interaction?.OnRelease(() => StopIdle(ByRelease));
        using var idleWatchStop = new CancellationTokenSource();
        using var observationDeadline = interaction is null ? null : new CancellationTokenSource(options.Launch.Timeout + TimeSpan.FromSeconds(8));
        var observationToken = observationDeadline?.Token ?? runToken;
        await using var files = launch.FileCapture is { } plan ? new ClaudeFileCapture(binding, plan, sink, runToken, proofToken: runToken) : null;
        var fileCalls = new HashSet<string>(StringComparer.Ordinal);
        var captureStopRecorded = false;
        // Recorded calls without a recorded return, by call identity, with the tool's name when it was reported.
        var toolCalls = new Dictionary<string, string?>(StringComparer.Ordinal);
        // Text blocks of the active turn's latest message that may yet be its result. The next frame of the turn, or its result
        // when the words differ from it, shows they were said while working, and they are recorded then, in order.
        var heldWords = new List<(Guid Turn, string Text, long Ordinal, int Block, DateTimeOffset At)>();
        var startRecorded = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var settled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var bridgeBound = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var bridge = CliBridgeObserver.ObserveAsync(new(launch.Directory, run, settled.Task), CancellationToken.None,
            () => bridgeBound.TrySetResult(), TimeSpan.FromSeconds(2));
        var retention = options.Retention;
        var resume = retention?.ResumeNativeSession;
        // A continued process is bound to the saved native session before its first frame. Any other session is refused.
        string? nativeSession = resume;
        var nativeKept = resume is not null;
        var framesBefore = resume is null ? 0 : retention!.FramesBefore;
        var nativeReported = false;
        var resumeMismatch = false;
        var frameRefused = false;
        string? model = null;
        bool? succeeded = null;
        var oneShotResultObserved = false;
        decimal? cost = null;
        int? toolDenials = null;
        bool? writeOffered = null;
        bool? mindConnected = null;
        var consumer = new CliFrameConsumer(AcceptAsync, () => false, () => succeeded.HasValue);
        var owner = new OwnedStandardCliRun(launch, consumer, persistRawOutput: false, interactiveInput: interaction is null
            ? null : (writer, token) => interaction.WriteAsync(writer, options.Brief, token));
        var ownerClosed = false;
        StandardCliResult process;
        // Started with the process's run, and stopped before its owner is disposed.
        var idleWatch = interaction is not null && options.IdleLimit is { } idleLimit
            ? WatchIdleAsync(interaction, idleLimit, () => StopIdle(ByIdleLimit), idleWatchStop.Token)
            : Task.CompletedTask;
        try
        {
            process = await owner.ExecuteAsync(async token =>
            {
                // The ledger session already holds its one start. A continued process adds no second session and no second start.
                if (resume is not null) { startRecorded.TrySetResult(true); return; }
                try
                {
                    await sink(Lifecycle(SceneKind.SessionStarted, DateTimeOffset.UtcNow,
                        new { role = "Coding", Task = new { id = options.Launch.Key } }), token).ConfigureAwait(false);
                    startRecorded.TrySetResult(true);
                }
                finally { startRecorded.TrySetResult(false); }
            }, runToken).ConfigureAwait(false);
        }
        finally
        {
            startRecorded.TrySetResult(false);
            interaction?.Close();
            await idleWatchStop.CancelAsync().ConfigureAwait(false);
            await idleWatch.ConfigureAwait(false);
            try { await owner.DisposeAsync().ConfigureAwait(false); settled.TrySetResult(); ownerClosed = true; }
            catch { settled.TrySetException(new IOException("The Claude task owner did not confirm closure.")); }
        }
        // A process that stopped before its turn's result still wrote the words it held: they were said while it worked.
        try { await RecordHeldWordsAsync(null).ConfigureAwait(false); }
        catch (Exception error) when (error is not OutOfMemoryException) { }

        var bridgeClosed = false;
        try { bridgeClosed = (await bridge.ConfigureAwait(false)).OwnedClosed; }
        catch (Exception error) when (error is not OutOfMemoryException) { }
        if (files is not null) await files.JoinSinksAsync().ConfigureAwait(false);
        var captured = files?.Snapshot();
        var cleanupConfirmed = ownerClosed && process.ChildClosed && process.PipesDrained && (owner.ProcessId is null || bridgeClosed);
        var ended = false;
        var refused = resume is not null && !nativeReported &&
            (resumeMismatch || process.Outcome is StandardCliOutcome.NativeFailure or StandardCliOutcome.InvalidProtocol);
        // A kept chat is closed by its owner, or by Claude Code refusing to continue it. Any other exit leaves it open.
        var leftOpen = retention is not null && nativeKept && !refused && !retention.EndRequested();
        if (!leftOpen && cleanupConfirmed && startRecorded.Task.Result && owner.ExitObservedAt is { } exit && process.ExitCode is { } code)
        {
            try
            {
                await sink(Lifecycle(SceneKind.SessionEnded, exit, new { origin = "owned-cli-exit", exitCode = code }), CancellationToken.None).ConfigureAwait(false);
                ended = true;
            }
            catch (Exception error) when (error is not OutOfMemoryException) { }
        }
        return new(process.Outcome, startRecorded.Task.Result, ended, process.ExitCode, model, succeeded, cost, cleanupConfirmed)
        {
            FileVersionsRecorded = captured?.Versions.Count ?? 0,
            FileCaptureUnconfirmed = captured is { CaptureUnavailable: true } or { UnconfirmedOperations: > 0 },
            ToolDenialsReported = toolDenials, WriteToolOffered = writeOffered, MindConnectionReported = mindConnected, TestsOff = launch.TestsOff,
            NativeSessionKept = retention is not null && nativeKept, SessionLeftOpen = leftOpen,
            ResumeConfirmed = resume is not null && nativeReported, ResumeRefused = refused, ResumeSessionMismatch = resumeMismatch,
            ResumeFrameRefused = refused && !resumeMismatch && frameRefused,
            MessageWritten = interaction?.MessageWritten == true, ProcessStarted = owner.ProcessId is not null,
            TimeLimitReached = process.Outcome == StandardCliOutcome.Cancelled && runDeadline.IsCancellationRequested && !ct.IsCancellationRequested &&
                Volatile.Read(ref stoppedBy) != ByRelease,
            IdleLimitReached = Volatile.Read(ref stoppedBy) == ByIdleLimit && process.Outcome == StandardCliOutcome.Cancelled && !ct.IsCancellationRequested,
            ReleasedWhileIdle = Volatile.Read(ref stoppedBy) == ByRelease && process.Outcome == StandardCliOutcome.Cancelled && !ct.IsCancellationRequested,
            ExitObservedAt = cleanupConfirmed && process.ExitCode is not null ? owner.ExitObservedAt : null,
            ProcessExitAt = process.ChildClosed && process.ExitCode is not null ? owner.ExitObservedAt : null
        };

        static async Task WatchIdleAsync(ClaudeBriefSession conversation, TimeSpan limit, Action reached, CancellationToken stop)
        {
            using var changed = new SemaphoreSlim(0);
            void Wake()
            {
                try { changed.Release(); }
                catch (ObjectDisposedException) { }
            }
            conversation.ActivityChanged += Wake;
            try
            {
                while (true)
                {
                    // Not idle: wait for the next change. Idle: wait for what is left of the limit, or the next change.
                    TimeSpan? left = conversation.IdleFor is { } idle ? limit - idle : null;
                    if (left <= TimeSpan.Zero) { reached(); return; }
                    await changed.WaitAsync(left ?? System.Threading.Timeout.InfiniteTimeSpan, stop).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
            finally { conversation.ActivityChanged -= Wake; }
        }

        SceneEvent Lifecycle(SceneKind kind, DateTimeOffset at, object payload) => new(0, "task-run:" + binding.Session + ":" + kind,
            at, binding.Workspace, binding.Session, HarnessId.ClaudeCode, kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));

        async Task AcceptAsync(ReadOnlyMemory<byte> bytes, long ordinal, DateTimeOffset received)
        {
            try { await AcceptFrameAsync(bytes, ordinal, received).ConfigureAwait(false); }
            catch
            {
                // Kept only to say afterwards why a continued process was not accepted.
                if (!nativeReported) frameRefused = true;
                throw;
            }
        }

        async Task AcceptFrameAsync(ReadOnlyMemory<byte> bytes, long ordinal, DateTimeOffset received)
        {
            // A continued process counts its frames from one again. They are numbered after the session's earlier ones.
            ordinal += framesBefore;
            using var document = JsonDocument.Parse(bytes);
            var item = document.RootElement;
            if (item.ValueKind != JsonValueKind.Object) throw new InvalidDataException("Invalid Claude task frame.");
            var type = Label(item, "type");
            var subtype = Label(item, "subtype");
            if (options.RuleReadOnly && type == "assistant" && item.TryGetProperty("message", out var message) &&
                message.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.Array &&
                content.EnumerateArray().Any(block => block.ValueKind == JsonValueKind.Object && Label(block, "type") == "tool_use" &&
                    Label(block, "name") is not ("mcp__constellate__read_decision" or "EndConversation")))
                throw new InvalidDataException("Claude Code reported a tool outside the rule-only scope.");
            if (interaction is not null && type == "control_response")
            {
                await interaction.ObserveControlAsync(item, bytes, ordinal, received, observationToken).ConfigureAwait(false);
                return;
            }
            if (interaction is not null && type == "user")
                await interaction.ObserveEchoAsync(item, bytes, ordinal, received, observationToken).ConfigureAwait(false);
            if (type is "assistant" or "user")
            {
                // A later frame of the turn: the words held back were not its result.
                await RecordHeldWordsAsync(null).ConfigureAwait(false);
                if (type == "assistant") await ObserveWordsAsync(item, ordinal, received).ConfigureAwait(false);
                await ObserveToolCallsAsync(item, type, bytes, ordinal, received).ConfigureAwait(false);
                if (files is not null) await ObserveFileToolsAsync(files, item, type, ordinal, received).ConfigureAwait(false);
                return;
            }
            if (!(type == "system" && subtype == "init") && type != "result") return;
            CliJson.RejectDuplicates(item);
            if (!await startRecorded.Task.ConfigureAwait(false)) return;
            var session = Label(item, "session_id") ?? throw new InvalidDataException("Missing Claude task session.");
            var cli = new Dictionary<string, object?>
            {
                ["protocol"] = "claude-code-stream-json-v1", ["run"] = run, ["ordinal"] = ordinal, ["receivedAt"] = received,
                ["frameDigest"] = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes.Span)), ["frameBytes"] = bytes.Length,
                ["type"] = type, ["subtype"] = subtype, ["nativeSessionId"] = session
            };
            if (type == "system")
            {
                if (nativeSession is not null && (interaction is null || nativeSession != session))
                {
                    if (resume is not null && !nativeReported) resumeMismatch = true;
                    throw new InvalidDataException("Unexpected Claude task initialization.");
                }
                var reportedModel = Label(item, "model");
                if (item.TryGetProperty("tools", out var tools) && tools.ValueKind == JsonValueKind.Array)
                    writeOffered = tools.EnumerateArray().Any(tool => tool.ValueKind == JsonValueKind.String && tool.GetString() == "Write");
                if (item.TryGetProperty("mcp_servers", out var servers) && servers.ValueKind == JsonValueKind.Array)
                    mindConnected = servers.EnumerateArray().Any(server => server.ValueKind == JsonValueKind.Object &&
                        Label(server, "name") == "constellate" && Label(server, "status") == "connected");
                var ruleReadOnly = options.RuleReadOnly && IsRuleReadOnlyCatalog(tools, servers);
                if (ruleReadOnly)
                {
                    if (item.TryGetProperty("plugins", out var plugins)) CliMindReadProtocol.CheckBundledPluginMetadata(plugins);
                    await bridgeBound.Task.WaitAsync(TimeSpan.FromSeconds(5), observationToken).ConfigureAwait(false);
                }
                var settings = new Dictionary<string, object>();
                if (reportedModel is not null) settings["model"] = reportedModel;
                if (ruleReadOnly) settings["ruleReadOnly"] = true;
                if (settings.Count != 0) cli["settings"] = settings;
                await RecordFrameAsync(cli, ordinal, received).ConfigureAwait(false);
                if (options.RuleReadOnly && !ruleReadOnly)
                    throw new InvalidDataException("Claude Code did not report the restricted rule-read tools.");
                nativeSession = session;
                model = reportedModel ?? model;
                interaction?.ObserveInitialization(session, ruleReadOnly ? SceneEventValidation.CliFrameSourceId(run, ordinal, SceneKind.HarnessObserved) : null);
                if (retention is not null && !nativeReported)
                {
                    await retention.NativeSessionObserved(session, observationToken).ConfigureAwait(false);
                    nativeReported = true;
                    nativeKept = true;
                }
            }
            else
            {
                if (nativeSession != session || interaction is null && oneShotResultObserved) throw new InvalidDataException("Unbound Claude task result.");
                if (interaction is null) oneShotResultObserved = true;
                var result = NativeResult(item, subtype);
                var reply = interaction is not null && options.CaptureReplies && result == true && item.TryGetProperty("result", out var text) &&
                    text.ValueKind == JsonValueKind.String ? text.GetString() : null;
                // The words that are the turn's result are its reply, recorded once, after the words said while it worked.
                await RecordHeldWordsAsync(reply).ConfigureAwait(false);
                var retainNative = interaction?.BeginResult(session) ?? true;
                if (retainNative || result is null) await RecordFrameAsync(cli, ordinal, received).ConfigureAwait(false);
                var hasDenials = item.TryGetProperty("permission_denials", out var denied);
                if (hasDenials && denied.ValueKind == JsonValueKind.Array) toolDenials = denied.GetArrayLength();
                succeeded = result.HasValue ? result.Value && (!hasDenials || toolDenials == 0) : null;
                if (interaction is not null)
                    await interaction.CompleteResultAsync(session, result, bytes, ordinal, received, observationToken, reply).ConfigureAwait(false);
                if (item.TryGetProperty("total_cost_usd", out var total) && total.ValueKind == JsonValueKind.Number &&
                    total.TryGetDecimal(out var amount) && amount >= 0) cost = amount;
            }
        }

        // The text blocks of a top-level message of the active turn, exactly as written, when replies are captured. Words that come
        // with a tool call are recorded at once, before the call; a message of words alone is held until the turn shows more.
        async Task ObserveWordsAsync(JsonElement item, long ordinal, DateTimeOffset received)
        {
            if (!options.CaptureReplies || interaction?.WordsTurn is not { } turn || nativeSession is not { } session ||
                Label(item, "session_id") != session ||
                item.TryGetProperty("parent_tool_use_id", out var parent) && parent.ValueKind != JsonValueKind.Null ||
                !await startRecorded.Task.ConfigureAwait(false)) return;
            CliJson.RejectDuplicates(item);
            if (!item.TryGetProperty("message", out var message) || message.ValueKind != JsonValueKind.Object ||
                !message.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array) return;
            var index = -1;
            var calls = false;
            foreach (var block in content.EnumerateArray())
            {
                index++;
                if (block.ValueKind != JsonValueKind.Object) continue;
                var kind = Label(block, "type");
                if (kind == "tool_use") calls = true;
                else if (kind == "text" && block.TryGetProperty("text", out var words) && words.ValueKind == JsonValueKind.String &&
                    words.GetString() is { } text && ClaudeBriefSession.IsRecordableWords(text))
                    heldWords.Add((turn, text, ordinal, index, received));
            }
            if (calls) await RecordHeldWordsAsync(null).ConfigureAwait(false);
        }

        // Every held block except one that is the turn's reply, word for word, in the order the blocks arrived.
        async Task RecordHeldWordsAsync(string? reply)
        {
            if (heldWords.Count == 0) return;
            var held = heldWords.ToArray();
            heldWords.Clear();
            foreach (var words in held)
                if (!string.Equals(words.Text, reply, StringComparison.Ordinal))
                    await interaction!.RecordWordsAsync(words.Turn, words.Text, words.Ordinal, words.Block, words.At, observationToken).ConfigureAwait(false);
        }

        // Each top-level call of the active turn and its return, as the tool's name, the frame's digest and the time. Its
        // arguments and its output are never recorded. A frame the ledger cannot admit is left out, so its calls are not reported.
        async Task ObserveToolCallsAsync(JsonElement item, string type, ReadOnlyMemory<byte> bytes, long ordinal, DateTimeOffset received)
        {
            if (nativeSession is not { } session || Label(item, "session_id") != session ||
                (interaction is null ? oneShotResultObserved : !interaction.HasActiveTurn) ||
                item.TryGetProperty("parent_tool_use_id", out var parent) && parent.ValueKind != JsonValueKind.Null ||
                bytes.Length > ClaudeToolCalls.MaxRecordedFrameBytes || !await startRecorded.Task.ConfigureAwait(false)) return;
            CliJson.RejectDuplicates(item);
            if (!item.TryGetProperty("message", out var message) || message.ValueKind != JsonValueKind.Object ||
                !message.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array) return;
            string? digest = null;
            var index = -1;
            foreach (var block in content.EnumerateArray())
            {
                index++;
                if (block.ValueKind != JsonValueKind.Object) continue;
                var kind = Label(block, "type");
                SceneKind observed;
                string? call, name;
                if (type == "assistant" && kind == "tool_use")
                {
                    call = Label(block, "id");
                    name = Label(block, "name");
                    // A repeated call identity is not a second call.
                    if (call is not null && !toolCalls.TryAdd(call, name)) continue;
                    observed = SceneKind.ToolCalled;
                }
                else if (type == "user" && kind == "tool_result" && Label(block, "tool_use_id") is { } returned && toolCalls.Remove(returned, out name))
                {
                    call = returned;
                    observed = SceneKind.ToolReturned;
                }
                else continue;
                digest ??= "sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes.Span));
                var cli = new Dictionary<string, object?>
                {
                    ["protocol"] = "claude-code-stream-json-v1", ["run"] = run, ["ordinal"] = ordinal, ["receivedAt"] = received,
                    ["frameDigest"] = digest, ["frameBytes"] = bytes.Length, ["type"] = type, ["blockIndex"] = index
                };
                if (call is not null) cli["toolCallId"] = call;
                if (name is not null) cli["toolName"] = name;
                await sink(new(0, SceneEventValidation.CliFrameSourceId(run, ordinal, observed, index), received, binding.Workspace,
                    binding.Session, HarnessId.ClaudeCode, observed, Observed.Observed, JsonSerializer.SerializeToElement(new { Cli = cli })),
                    observationToken).ConfigureAwait(false);
            }
        }

        async Task ObserveFileToolsAsync(ClaudeFileCapture capture, JsonElement item, string type, long ordinal, DateTimeOffset received)
        {
            if (nativeSession is not { } session || Label(item, "session_id") != session ||
                (interaction is null ? oneShotResultObserved : !interaction.HasActiveTurn) ||
                item.TryGetProperty("parent_tool_use_id", out var parent) && parent.ValueKind != JsonValueKind.Null) return;
            CliJson.RejectDuplicates(item);
            if (!item.TryGetProperty("message", out var message) || message.ValueKind != JsonValueKind.Object ||
                !message.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Array) return;
            foreach (var block in content.EnumerateArray())
            {
                if (block.ValueKind != JsonValueKind.Object) continue;
                var kind = Label(block, "type");
                var tool = Label(block, "name");
                if (type == "assistant" && kind == "tool_use" && tool is "Write" or "Edit")
                {
                    var id = Label(block, "id") ?? throw new InvalidDataException("The file tool identity is missing.");
                    if (!fileCalls.Add(id)) throw new InvalidDataException("The file tool identity was repeated.");
                    capture.Start(session, id, tool, block.GetProperty("input"), ordinal);
                }
                else if (type == "user" && kind == "tool_result" && Label(block, "tool_use_id") is { } id && fileCalls.Remove(id) &&
                    (!block.TryGetProperty("is_error", out var error) || error.ValueKind == JsonValueKind.False))
                    await capture.ReturnedAsync(session, id, ordinal, received).ConfigureAwait(false);
            }
            // Said at once, not when the process ends: the window and the Overseer must know that files are no longer recorded.
            // Recorded once, as the session's observation, so the Timeline marks where recording stopped, also on reopen. A record
            // that fails changes nothing else: the window still says it, and when the hook left its marker, a reopen of the workspace
            // records it from the run folder. A recorder stop leaves no marker, so only this record says it.
            if (capture.Stopped is { } stopped && (interaction?.ReportFileCaptureStopped(stopped) ?? true) && !captureStopRecorded)
            {
                captureStopRecorded = true;
                try { await sink(stopped.Observation(run, binding.Workspace, binding.Session!), observationToken).ConfigureAwait(false); }
                catch (Exception error) when (error is not OutOfMemoryException && !observationToken.IsCancellationRequested) { }
            }
        }

        Task<RecordedEvent> RecordFrameAsync(Dictionary<string, object?> cli, long ordinal, DateTimeOffset received) => sink(new(0,
            SceneEventValidation.CliFrameSourceId(run, ordinal, SceneKind.HarnessObserved), received, binding.Workspace, binding.Session,
            HarnessId.ClaudeCode, SceneKind.HarnessObserved, Observed.Observed, JsonSerializer.SerializeToElement(new { Cli = cli })), observationToken);
    }

    internal static bool IsRuleReadOnlyCatalog(JsonElement tools, JsonElement servers)
    {
        if (tools.ValueKind != JsonValueKind.Array || tools.GetArrayLength() is < 1 or > 2 ||
            servers.ValueKind != JsonValueKind.Array || servers.GetArrayLength() != 1 || servers[0].ValueKind != JsonValueKind.Object ||
            Label(servers[0], "name") != "constellate" || Label(servers[0], "status") != "connected") return false;
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var tool in tools.EnumerateArray())
            if (tool.ValueKind != JsonValueKind.String || tool.GetString() is not ("mcp__constellate__read_decision" or "EndConversation") ||
                !names.Add(tool.GetString()!)) return false;
        return names.Contains("mcp__constellate__read_decision");
    }

    private static bool? NativeResult(JsonElement result, string? subtype)
    {
        if (!result.TryGetProperty("is_error", out var error)) return null;
        return (subtype, error.ValueKind) switch
        {
            ("success", JsonValueKind.False) => true,
            ("error_during_execution" or "error_max_turns" or "error_max_budget_usd" or "error_max_structured_output_retries",
                JsonValueKind.True) => false,
            _ => null
        };
    }

    private static string? Label(JsonElement item, string name) => item.TryGetProperty(name, out var value)
        ? SceneEventValidation.ReadCliSettingLabel(value) : null;
}
