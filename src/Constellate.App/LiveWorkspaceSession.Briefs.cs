using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

internal sealed record OwnedBriefRequest(WorkspaceTaskAttempt Task, ClaudeBriefModel Model, bool RuleReadOnly = false,
    bool KeepChat = false);
internal sealed record OwnedBriefOutcome(string TaskId, string SessionId, ClaudeBriefResult Facts);

/// <summary>An owned launch that failed before any Claude Code process was started: that much is known, and is said (8 December).</summary>
internal sealed class OwnedProcessNotStartedException(Exception inner) : InvalidOperationException("Claude Code was not started.", inner);

/// <summary>A start refused because the owned process that runs is at work, not idle: nothing was started, saved or stopped.</summary>
internal sealed class OwnedProcessBusyException(OwnedStart start) : InvalidOperationException("Another owned Claude Code process is at work.")
{
    /// <summary>What held the start back, as Start session… says it.</summary>
    internal OwnedStart Start { get; } = start;
    /// <summary>The working session's name on screen ("Coding 1"), when it has one.</summary>
    internal string? Session => Start.Session;
}

/// <summary>What Start session… does now (8 December, the rehearsal's finding 1).</summary>
internal enum OwnedStartState
{
    /// <summary>No owned Claude Code process runs: a new session starts at once.</summary>
    Ready,
    /// <summary>An owned process waits for a message after its last turn: starting first ends it, as its idle limit would.</summary>
    EndsIdle,
    /// <summary>An owned process runs a turn, is starting, or has a message being saved or waiting to be confirmed.</summary>
    Working,
    /// <summary>No session can start here now: not at the live end, a session ending, or a cleanup that was not confirmed.</summary>
    Unavailable
}

/// <summary>
/// What a <see cref="OwnedStartState.Working"/> process is doing that keeps Start session… waiting (8 December, the independent
/// check: the line said "is working" also when no turn ran).
/// </summary>
internal enum OwnedStartWait
{
    None,
    /// <summary>A new session is starting: its ledger session is not open yet, or the idle one released for it has not exited.</summary>
    Starting,
    /// <summary>A turn runs, or a message for it is being saved or sent.</summary>
    Turn,
    /// <summary>A message for it was not confirmed and waits to be confirmed in its chat; no turn runs.</summary>
    Retry,
    /// <summary>Its end request was not confirmed and waits to be confirmed; no turn runs.</summary>
    EndUnconfirmed,
    /// <summary>Its end was sent, or its process is exiting.</summary>
    Ending,
    /// <summary>Its kept chat is resuming: Claude Code has not yet taken it up.</summary>
    Resuming
}

/// <param name="Session">The name on screen ("Coding 1") of the session whose process is idle or at work, when it has one.</param>
/// <param name="KeptChat">That session's chat is kept, so it can be resumed once its process has ended.</param>
/// <param name="SessionId">That session's id, when it has one.</param>
/// <param name="Wait">For <see cref="OwnedStartState.Working"/>: what it is doing.</param>
internal sealed record OwnedStart(OwnedStartState State, string? Session = null, bool KeptChat = false, string? SessionId = null,
    OwnedStartWait Wait = OwnedStartWait.None);

/// <summary>Why an owned process of this run of the app ended, as its owner saw it (8 December, U3's check, item a).</summary>
internal enum OwnedProcessEndKind
{
    /// <summary>Stopped at its idle limit: it waited <see cref="OwnedProcessEnd.Limit"/> for a message after its last turn.</summary>
    IdleLimit,
    /// <summary>Stopped at its hard cap, <see cref="OwnedProcessEnd.Limit"/> after it started.</summary>
    LongestLimit,
    /// <summary>Stopped while idle, so that another session could start.</summary>
    StoppedForAnother,
    /// <summary>Stopped by Constellate otherwise: End Session, or the app closing.</summary>
    Stopped,
    /// <summary>It exited by itself, with <see cref="OwnedProcessEnd.ExitCode"/>.</summary>
    Exited
}

internal sealed record OwnedProcessEnd(OwnedProcessEndKind Kind, TimeSpan Limit = default, int? ExitCode = null);

public sealed partial class LiveWorkspaceSession
{
    private readonly string? briefExecutable;
    private readonly ClaudeBitdeerRoute? briefRoute;
    private readonly Dictionary<string, Task<OwnedBriefOutcome>> briefAttempts = new(StringComparer.Ordinal);
    private Task<OwnedBriefOutcome>? latestBrief;
    private bool briefCleanupUnconfirmed;
    private string? activeBriefTask;
    private string? activeBriefSession;
    private CancellationTokenSource? briefStop;
    private ClaudeBriefSession? activeBriefInteraction;
    private bool activeBriefRuleReadOnly;
    // The session whose idle process Start session… released, while that process ends and the new one waits to start.
    private string? releasedBrief;
    // Why each owned process of this run of the app ended, by session: the last one.
    private readonly Dictionary<string, OwnedProcessEnd> processEnds = new(StringComparer.Ordinal);
    // When and why the file recording of an owned session's current process stopped (issue 2): from then on its files, PLAN.md
    // included, are not in the ledger. The first stop is kept until a new process starts for the session; the run log keeps them all.
    private readonly Dictionary<string, ClaudeFileCaptureStop> captureStops = new(StringComparer.Ordinal);
    internal event Action? OwnedBriefActivityChanged;

    /// <summary>When and why this session's file recording stopped in this run of the app, or null.</summary>
    internal ClaudeFileCaptureStop? FileCaptureStopped(string session) { lock (sync) return captureStops.GetValueOrDefault(session); }

    private void NoteFileCaptureStopped(string session, ClaudeBriefSession interaction)
    {
        if (interaction.FileCaptureStopped is not { } stop) return;
        lock (sync) if (!captureStops.TryAdd(session, stop)) return;
        // Fixed words only, as the hook wrote them: never a path, the input or an error's message.
        RunLog.Warn("capture", "failed", "File recording stopped for a session: files it writes from now on are not in the ledger.",
            ("session", session), ("at", stop.At), ("stage", stop.Stage), ("exception", stop.Exception), ("timedOut", stop.TimedOut),
            ("phase", stop.Phase), ("tool", stop.Tool), ("ordinal", stop.Ordinal));
    }

    internal bool SupportsBriefs => briefExecutable is not null;

    internal Task<byte[]?> ReadOwnedFileSourceAsync(RecordedEvent observation, string artifact, CancellationToken ct) =>
        ClaudeBriefSource.ReadAsync(Path.GetDirectoryName(RunDirectory)!, storage.Checkout, observation, artifact, ct);

    internal string? OwnedBriefLiveStatus
    {
        get
        {
            lock (sync)
            {
                if (latestBrief?.IsCompleted != false) return null;
                if (releasedBrief is { } released)
                    return "Ending " + (ledger?.Controller.Scene.Sessions.GetValueOrDefault(released)?.Name ?? "the idle session") +
                        "’s idle Claude Code, then starting the new session…";
                if (activeBriefSession is null || ledger?.Controller.Scene.Sessions.ContainsKey(activeBriefSession) != true) return null;
                var activity = activeBriefInteraction!.Activity;
                return activity.CanFollowUp ? "Claude Code is ready for a follow-up."
                    : activity.CanInterrupt ? "Claude Code is working on the current turn."
                    : "Claude Code session is open.";
            }
        }
    }
    /// <summary>
    /// Whether this app runs the process that reported this call, now: the process of an owned session or a kept chat this app
    /// started, until its input closes at its exit; or the process of a checkpoint workflow role, until its exit. A continuing
    /// process started after the call was recorded did not report it. Any other session, and any session of an earlier run of
    /// the app, has no process this app knows to be running.
    /// </summary>
    internal bool OwnedProcessRunning(ToolCallNode call)
    {
        lock (sync)
        {
            if (closed) return false;
            foreach (var (role, session) in codingSessions)
                if (session == call.Session) return claudeCoding?.ProcessRunning(role) == true;
            return activeBriefSession == call.Session && latestBrief?.IsCompleted == false && activeBriefInteraction is { Closed: false } &&
                !chatContinuations.Any(item => item.Session == call.Session && item.After >= call.CalledSequence);
        }
    }

    /// <summary>No owned process runs, and one can start here now.</summary>
    internal bool CanStartBrief
    {
        get
        {
            lock (sync) return SupportsBriefs && !closed && !briefCleanupUnconfirmed && latestBrief?.IsCompleted != false &&
                briefEnd?.IsCompleted != false &&
                ledger?.Controller is { FollowingLive: true, FeedAvailable: true };
        }
    }

    /// <summary>
    /// What Start session… does now (8 December): it starts a session when no owned process runs, or when the one that runs waits
    /// for a message, after ending that one as its idle limit would. Never while a turn runs, a message for it is being saved or
    /// waits to be confirmed, or a session is starting: never two owned processes at once, and never one ended in the middle of a
    /// turn.
    /// </summary>
    internal OwnedStart BriefStart
    {
        get
        {
            lock (sync)
            {
                if (CanStartBrief) return new(OwnedStartState.Ready);
                if (!SupportsBriefs || closed || briefCleanupUnconfirmed || briefEnd?.IsCompleted == false || keptChatEnd?.IsCompleted == false ||
                    latestBrief?.IsCompleted != false || ledger?.Controller is not { FollowingLive: true, FeedAvailable: true } current)
                    return new(OwnedStartState.Unavailable);
                if (releasedBrief is not null) return new(OwnedStartState.Working, Wait: OwnedStartWait.Starting);
                var session = activeBriefSession is { } id ? current.Scene.Sessions.GetValueOrDefault(id) : null;
                var kept = session is not null && (keptChats.ContainsKey(session.Id) || ownedLaunches.GetValueOrDefault(session.Id)?.KeepChat == true);
                return CanReleaseActiveBrief
                    ? new(OwnedStartState.EndsIdle, session?.Name, kept, session?.Id)
                    : new(OwnedStartState.Working, session?.Name, kept, session?.Id, WaitLocked(session));
            }
        }
    }

    /// <summary>What the owned process that runs is doing, when it cannot be ended for a new session now.</summary>
    private OwnedStartWait WaitLocked(SessionNode? session)
    {
        var interaction = activeBriefInteraction;
        if (session is null || interaction is null) return OwnedStartWait.Starting;
        if (endDispatched || interaction.Closed || interaction.Released) return OwnedStartWait.Ending;
        if (pendingEnd is not null) return OwnedStartWait.EndUnconfirmed;
        // A message being saved or sent is the start of a turn; one whose save was not confirmed waits for the owner.
        if (originalSessionCommand?.IsCompleted == false) return OwnedStartWait.Turn;
        if (pendingSessionCommand is not null) return OwnedStartWait.Retry;
        if (resumingChat == session.Id && !interaction.InputAcknowledged) return OwnedStartWait.Resuming;
        return OwnedStartWait.Turn;
    }

    /// <summary>
    /// This session's process was released so that another session could start: it is ending so, or it ended so and no process
    /// runs for it since (8 December, the independent check: the Overseer's notice says so instead of "could not be sent").
    /// </summary>
    internal bool StoppedForAnother(string session)
    {
        lock (sync)
            return releasedBrief == session || processEnds.GetValueOrDefault(session)?.Kind == OwnedProcessEndKind.StoppedForAnother &&
                !(activeBriefSession == session && latestBrief?.IsCompleted == false);
    }

    /// <summary>Start session… can be pressed: a session starts now, or after the idle process is ended.</summary>
    internal bool CanOfferBrief => BriefStart.State is OwnedStartState.Ready or OwnedStartState.EndsIdle;

    /// <summary>The owned process runs, waits for a message after its last turn, and nothing is under way for it.</summary>
    private bool CanReleaseActiveBrief =>
        !closed && latestBrief?.IsCompleted == false && releasedBrief is null && activeBriefSession is not null &&
        activeBriefInteraction is { CanRelease: true } && !endDispatched && pendingEnd is null && briefEnd?.IsCompleted != false &&
        pendingSessionCommand is null && originalSessionCommand?.IsCompleted != false;

    /// <summary>Why the session's owned process of this run of the app ended, when it ran in this run and its end was observed.</summary>
    internal OwnedProcessEnd? ProcessEnd(string session)
    {
        lock (sync) return processEnds.GetValueOrDefault(session);
    }

    /// <summary>
    /// The open task a new session can continue, at the live end: its id and its brief. Null when there is none, or when
    /// no session can start here.
    /// </summary>
    internal (string Id, string Brief)? OpenTask
    {
        get
        {
            lock (sync)
                return SupportsBriefs && !closed && ledger?.Controller is { FollowingLive: true } current &&
                    current.Scene.OpenTask is { } task ? (task, current.Scene.TaskBriefs[task]) : null;
        }
    }

    /// <summary>
    /// The owner's request for a new session: on a new task whose brief is <paramref name="text"/>, or, with
    /// <paramref name="continueTask"/>, on the open task, with <paramref name="text"/> as this session's own instruction.
    /// </summary>
    internal OwnedBriefRequest CaptureBrief(string text, ClaudeBriefModel model, bool ruleReadOnly = false, bool keepChat = false,
        string? continueTask = null)
    {
        if (!CanOfferBrief || !Enum.IsDefined(model) || (briefRoute is not null && model != ClaudeBriefModel.Sonnet) ||
            continueTask is not null && OpenTask?.Id != continueTask)
            throw new InvalidOperationException("Starting an owned Claude Code session is unavailable.");
        return new(continueTask is null ? host!.WorkspaceTasks.Capture(text) : host!.WorkspaceTasks.CaptureContinuation(continueTask, text),
            model, ruleReadOnly, keepChat);
    }

    /// <summary>
    /// Starts the owner's session. When the owned process that runs waits for a message, it is first ended as its idle limit would
    /// end it (8 December): a kept chat stays kept and can be resumed, any other session ends with its process. The new process
    /// starts only once that one's exit has been observed and settled, so two owned processes never run at once. A process at work
    /// is never ended: the start is refused with <see cref="OwnedProcessBusyException"/>, and nothing is saved.
    /// </summary>
    internal Task<OwnedBriefOutcome> StartBriefAsync(OwnedBriefRequest request, CancellationToken ct)
    {
        lock (sync)
        {
            if (briefAttempts.TryGetValue(request.Task.SessionId, out var original)) return original;
            var start = BriefStart;
            if (start.State == OwnedStartState.Working) throw new OwnedProcessBusyException(start);
            if (start.State != OwnedStartState.Ready && start.State != OwnedStartState.EndsIdle)
                throw new InvalidOperationException("An owned task session cannot start at this position.");
            ct.ThrowIfCancellationRequested();
            Task<OwnedBriefOutcome>? previous = null;
            if (start.State == OwnedStartState.EndsIdle)
            {
                // Under the same lock that admits a message to it: once released, the process takes none, so no message can reach
                // a process that is being stopped, and a message already under way kept it from being released.
                if (!activeBriefInteraction!.TryRelease())
                    throw new OwnedProcessBusyException(start with { State = OwnedStartState.Working, Wait = OwnedStartWait.Turn });
                previous = latestBrief;
                releasedBrief = activeBriefSession;
                RunLog.Info("session", "release", "An idle Claude Code session is being stopped so that another can start.",
                    ("session", activeBriefSession), ("for", request.Task.SessionId), ("keepChat", start.KeptChat));
            }
            var interaction = new ClaudeBriefSession();
            ownedLaunches[request.Task.SessionId] = new(request.Model, request.RuleReadOnly, request.KeepChat, true);
            startingBrief = (request, System.Diagnostics.Stopwatch.GetTimestamp());
            Task<OwnedBriefOutcome> started;
            if (previous is null)
            {
                var stop = BeginBriefLocked(request, interaction);
                started = Task.Run(() => RunBriefAsync(request, null, 0, request.Task.Brief, interaction, stop, ct), CancellationToken.None);
            }
            else started = Task.Run(async () =>
            {
                // The released process's own run ends first: its exit, what it left without a result and its kept chat are settled.
                try { await previous.ConfigureAwait(false); }
                catch (Exception error) when (error is not OutOfMemoryException) { }
                CancellationToken stop;
                lock (sync)
                {
                    releasedBrief = null;
                    if (closed || briefCleanupUnconfirmed || ct.IsCancellationRequested)
                        throw new OwnedProcessNotStartedException(new InvalidOperationException(briefCleanupUnconfirmed
                            ? "The ended process's cleanup was not confirmed." : "The app is closing."));
                    stop = BeginBriefLocked(request, interaction);
                }
                OnOwnedBriefActivityChanged();
                return await RunBriefAsync(request, null, 0, request.Task.Brief, interaction, stop, ct).ConfigureAwait(false);
            }, CancellationToken.None);
            briefAttempts.Add(request.Task.SessionId, started);
            return latestBrief = started;
        }
    }

    /// <summary>The state of a new owned process, set as it starts; returns the token that End Session cancels.</summary>
    private CancellationToken BeginBriefLocked(OwnedBriefRequest request, ClaudeBriefSession interaction)
    {
        briefStop?.Dispose();
        var stop = new CancellationTokenSource();
        briefStop = stop;
        activeBriefTask = request.Task.TaskId;
        activeBriefRuleReadOnly = request.RuleReadOnly;
        activeBriefSession = null;
        activeBriefInteraction = interaction;
        pendingSessionCommand = null;
        pendingEnd = null;
        endDispatched = false;
        resumingChat = null;
        return stop.Token;
    }

    /// <summary>
    /// The limits of one owned Claude Code process, from the Sessions settings (8 December; before, every process was stopped
    /// three minutes after it started, however active it was): it is stopped once it has waited <c>Idle</c> for a message after
    /// its last turn ended, and <c>Cap</c> after it started, whatever it is doing. Either is its time limit: a message it was
    /// given and had not answered is recorded as ended with its process, for the reason <c>time-limit</c>.
    /// </summary>
    internal static (TimeSpan Idle, TimeSpan Cap) OwnedProcessLimits(AppSettings settings) =>
        (TimeSpan.FromMinutes(settings.Number(SettingsCatalog.SessionIdleMinutes)),
            TimeSpan.FromMinutes(settings.Number(SettingsCatalog.SessionLongestMinutes)));

    /// <summary>
    /// One owned process: a first one for a saved task request, or one that continues a kept chat on its ledger session. A
    /// continuing process first records, for <paramref name="endedEarlier"/>, that the chat's last process ended before their
    /// results were recorded, at the exit the private record holds.
    /// </summary>
    private async Task<OwnedBriefOutcome> RunBriefAsync(OwnedBriefRequest? request, ClaudeChatResumeRecord? resume, long framesBefore,
        string brief, ClaudeBriefSession interaction, CancellationToken stop, CancellationToken ct, IReadOnlyList<Guid>? endedEarlier = null)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct, stop, baselineLifetime.Token);
        var token = cancellation.Token;
        var task = request?.Task.TaskId ?? resume!.Task;
        var ruleReadOnly = request?.RuleReadOnly ?? resume!.RuleReadOnly;
        var model = request?.Model ?? (resume!.Model == "haiku" ? ClaudeBriefModel.Haiku : ClaudeBriefModel.Sonnet);
        WorkspaceTaskSession? opened = null;
        try
        {
            var selection = await WorkspaceSelection.OpenAsync(storage.Checkout, token).ConfigureAwait(false);
            if (!await storage.MatchesAsync(selection, token).ConfigureAwait(false))
                throw new InvalidDataException("The selected workspace identity changed before launch.");
            // A continued chat gets a fresh credential on its own ledger session. No task is saved and no session is created.
            if (request is null) await AwaitEarlierCaptureStopsAsync().ConfigureAwait(false);
            opened = request is not null
                ? await host!.OpenTaskSessionAsync(request.Task, token, ruleReadOnly: ruleReadOnly).ConfigureAwait(false)
                : host!.ReopenTaskSession(task, resume!.Session, ruleReadOnly);
            if (resume is not null && opened.SessionId != resume.Session)
                throw new InvalidDataException("The kept chat does not belong to this ledger session.");
            if (endedEarlier is { Count: > 0 } && resume?.LastExitAt is { } lastExit)
                await RecordEndedEarlierAsync(opened, endedEarlier, lastExit, token).ConfigureAwait(false);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            opened?.Dispose();
            // Nothing was launched: Claude Code was not started, and the window says so (8 December).
            if (error is OperationCanceledException && token.IsCancellationRequested) throw;
            RunLog.Warn("session", "not-started", "Claude Code was not started.", ("session", request?.Task.SessionId ?? resume!.Session),
                ("continued", resume is not null), ("error", error.GetType().Name));
            throw new OwnedProcessNotStartedException(error);
        }
        using var scope = opened!;
        lock (sync) activeBriefSession = scope.SessionId;
        var binding = new StandardCliBinding(new Uri(host.Address, "mcp"), Workspace, scope.SessionId, scope.GrantId, scope.Token);
        var limits = OwnedProcessLimits(AppSettings.Current);
        var launch = new StandardCliOptions(StandardCliHarness.ClaudeCode, briefExecutable!, dotnetPath, typeof(MindHost).Assembly.Location,
            Path.Combine(RunDirectory, "owned-briefs"), task, binding)
        { BitdeerRoute = briefRoute, Timeout = limits.Cap };
        var keepChat = resume is not null || request!.KeepChat;
        var session = scope.SessionId;
        var options = new ClaudeBriefOptions(launch, storage.Checkout, brief, model)
        {
            FileCaptureAssembly = ruleReadOnly ? null : typeof(ClaudeBriefRun).Assembly.Location,
            Interaction = interaction, RuleReadOnly = ruleReadOnly, CaptureReplies = true, IdleLimit = limits.Idle,
            Retention = !keepChat ? null : new ClaudeChatRetention
            {
                ResumeNativeSession = resume?.NativeSession, FramesBefore = framesBefore,
                NativeSessionObserved = (native, cancel) => ObserveKeptChatAsync(session, task, native, model, ruleReadOnly, resume, cancel),
                // Only End Session cancels this source, and only after the end request has its receipt.
                EndRequested = () => stop.IsCancellationRequested
            }
        };
        // A new process for this session records its files afresh: a stop of an earlier process no longer holds (issue 2).
        lock (sync) captureStops.Remove(session);
        void OnActivity()
        {
            NoteFileCaptureStopped(session, interaction);
            OnOwnedBriefActivityChanged();
        }
        interaction.ActivityChanged += OnActivity;
        // The session's identity, harness, model and shape only: never the brief, a message or a reply.
        var began = System.Diagnostics.Stopwatch.GetTimestamp();
        RunLog.Info("session", "started", resume is null ? "A Claude Code session is starting." : "A kept chat is continuing.",
            ("session", session), ("task", task), ("harness", HarnessId.ClaudeCode), ("model", model), ("ruleReadOnly", ruleReadOnly),
            ("keepChat", keepChat), ("continued", resume is not null), ("idleMinutes", limits.Idle.TotalMinutes),
            ("longestMinutes", limits.Cap.TotalMinutes));
        ClaudeBriefResult facts;
        try { facts = await ClaudeBriefRun.ExecuteAsync(options, scope.RecordAsync, token).ConfigureAwait(false); }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            // A launch refused before its conversation was attached never started a process.
            if (!interaction.Attached && error is not OperationCanceledException)
            {
                RunLog.Warn("session", "not-started", "Claude Code was not started.", ("session", session), ("error", error.GetType().Name));
                throw new OwnedProcessNotStartedException(error);
            }
            if (error is OperationCanceledException && token.IsCancellationRequested)
                RunLog.Info("session", "ended", "The session was stopped before its process reported an end.", ("session", session),
                    ("harness", HarnessId.ClaudeCode), ("turns", interaction.TurnsEnded), ("ms", RunLog.Since(began)));
            else RunLog.Error("session", "failed", "The session's process failed.", error, ("session", session),
                ("harness", HarnessId.ClaudeCode), ("turns", interaction.TurnsEnded), ("ms", RunLog.Since(began)));
            // No exit was observed here, so nothing is recorded for a message left without a result. The log says so.
            foreach (var (command, overseer) in interaction.Unanswered)
                LogUnanswered(session, command, overseer, null, recorded: false, exitObserved: false);
            throw;
        }
        finally { interaction.ActivityChanged -= OnActivity; }
        RunLog.Write(facts.ProcessOutcome == StandardCliOutcome.Completed || facts.ExitCode == 0 ? RunLogLevel.Info : RunLogLevel.Warn,
            "session", "ended", "A Claude Code session's process ended.", null, ("session", session), ("harness", HarnessId.ClaudeCode),
            ("outcome", facts.ProcessOutcome), ("exitCode", facts.ExitCode), ("turns", interaction.TurnsEnded),
            ("endRecorded", facts.EndRecorded), ("leftOpen", facts.SessionLeftOpen), ("cleanupConfirmed", facts.CleanupConfirmed),
            ("timeLimit", facts.IdleLimitReached ? "idle" : facts.TimeLimitReached ? "longest" : "none"),
            ("stoppedForAnother", facts.ReleasedWhileIdle), ("testsOff", facts.TestsOff), ("ms", RunLog.Since(began)));
        if (ObservedEnd(facts, limits) is { } observed) lock (sync) processEnds[session] = observed;
        await SettleUnansweredAsync(session, interaction, facts).ConfigureAwait(false);
        if (!facts.CleanupConfirmed) lock (sync) briefCleanupUnconfirmed = true;
        if (keepChat) await SettleKeptChatAsync(session, resume is not null, facts).ConfigureAwait(false);
        return new(task, session, facts);
    }

    /// <summary>
    /// Records, at the exit the private record holds, that the chat's last process ended before these messages had a result. A
    /// message already concluded is done, not a failure (8 December): one this app recorded as ended with its process in the moment
    /// before the window's scene took it, or one whose concluding fact the store already holds (the same fact with what was seen
    /// then, or a late result), which the store refuses as a conflict.
    /// </summary>
    private async Task RecordEndedEarlierAsync(WorkspaceTaskSession scope, IReadOnlyList<Guid> commands, DateTimeOffset exited, CancellationToken ct)
    {
        foreach (var command in commands)
        {
            lock (sync) if (processEndedCommands.Contains(command)) continue;
            try
            {
                await scope.RecordAsync(ClaudeBriefSession.ProcessEndedObservation(Workspace, scope.SessionId, command, exited, null), ct)
                    .ConfigureAwait(false);
            }
            catch (MindStoreException error) when (error.Error == MindStoreError.Conflict)
            {
                lock (sync) processEndedCommands.Add(command);
                RunLog.Info("session", "message-ended-earlier", "A message left without a result by the chat's last process was already concluded.",
                    ("session", scope.SessionId), ("command", command), ("recorded", false));
                continue;
            }
            lock (sync) processEndedCommands.Add(command);
            RunLog.Info("session", "message-ended-earlier", "A message left without a result by the chat's last process was recorded as ended with it.",
                ("session", scope.SessionId), ("command", command), ("recorded", true));
        }
    }

    /// <summary>The commands this app recorded as ended with their process, or found already concluded, in this run.</summary>
    private readonly HashSet<Guid> processEndedCommands = [];

    /// <summary>
    /// The messages the ended process left without a result, yours or the Overseer's: each is recorded as ended with its process,
    /// at the exit the owner observed and with what it saw of why, so that the chat can go on in a new turn (8 December). Without
    /// an observed exit nothing is recorded: the process may still be running. Each is a warning in the run log, with the session
    /// and the reason, never the words.
    /// </summary>
    private async Task SettleUnansweredAsync(string session, ClaudeBriefSession interaction, ClaudeBriefResult facts)
    {
        Task? saving;
        lock (sync) saving = originalSessionCommand;
        // A request whose save was under way as the process ended is one of them once its save has settled.
        if (saving is { IsCompleted: false })
            try { await saving.WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false); }
            catch (Exception error) when (error is not OutOfMemoryException) { }
        var reason = EndReason(facts);
        if (facts.ProcessExitAt is not { } exited || !interaction.Closed)
        {
            foreach (var (command, overseer) in interaction.Unanswered)
                LogUnanswered(session, command, overseer, reason, recorded: false, exitObserved: false);
            return;
        }
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        foreach (var item in await interaction.RecordProcessEndedAsync(exited, reason, limit.Token).ConfigureAwait(false))
        {
            if (item.Recorded) lock (sync) processEndedCommands.Add(item.Command);
            LogUnanswered(session, item.Command, item.Overseer, reason, item.Recorded, exitObserved: true);
        }
    }

    /// <summary>
    /// What the owner saw of why a process ended, in the ledger's closed words, or null when it saw nothing it can name. A process
    /// released while idle so that another session could start was stopped by Constellate: <c>stopped</c>, not a time limit.
    /// </summary>
    internal static string? EndReason(ClaudeBriefResult facts) =>
        facts.TimeLimitReached && !facts.ReleasedWhileIdle ? SessionCommandEvent.EndedAtTimeLimit
        : facts.ProcessOutcome == StandardCliOutcome.Cancelled ? SessionCommandEvent.EndedStopped
        : facts.ProcessOutcome is StandardCliOutcome.Completed or StandardCliOutcome.NativeFailure ? SessionCommandEvent.EndedExited
        : null;

    /// <summary>Why the process ended, for the chat to say (8 December), with the limit it reached; null when nothing was seen.</summary>
    internal static OwnedProcessEnd? ObservedEnd(ClaudeBriefResult facts, (TimeSpan Idle, TimeSpan Cap) limits) =>
        !facts.ProcessStarted ? null
        : facts.ReleasedWhileIdle ? new(OwnedProcessEndKind.StoppedForAnother)
        : facts.IdleLimitReached ? new(OwnedProcessEndKind.IdleLimit, limits.Idle)
        : facts.TimeLimitReached ? new(OwnedProcessEndKind.LongestLimit, limits.Cap)
        : facts.ProcessOutcome == StandardCliOutcome.Cancelled ? new(OwnedProcessEndKind.Stopped)
        : facts.ProcessOutcome is StandardCliOutcome.Completed or StandardCliOutcome.NativeFailure
            ? new(OwnedProcessEndKind.Exited, ExitCode: facts.ExitCode)
        : null;

    private static void LogUnanswered(string session, Guid command, bool overseer, string? reason, bool recorded, bool exitObserved) =>
        RunLog.Warn("session", "message-unanswered", "A message sent to a session ended with no recorded result.", ("session", session),
            ("command", command), ("from", overseer ? "overseer" : "you"), ("reason", reason ?? "not reported"),
            ("exitObserved", exitObserved), ("outcomeRecorded", recorded));

    private void OnOwnedBriefActivityChanged() => OwnedBriefActivityChanged?.Invoke();
}
