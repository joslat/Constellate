using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

internal sealed record OwnedBriefRequest(WorkspaceTaskAttempt Task, ClaudeBriefModel Model, bool RuleReadOnly = false,
    bool KeepChat = false);
internal sealed record OwnedBriefOutcome(string TaskId, string SessionId, ClaudeBriefResult Facts);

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
    internal event Action? OwnedBriefActivityChanged;

    internal bool SupportsBriefs => briefExecutable is not null;

    internal Task<byte[]?> ReadOwnedFileSourceAsync(RecordedEvent observation, string artifact, CancellationToken ct) =>
        ClaudeBriefSource.ReadAsync(Path.GetDirectoryName(RunDirectory)!, storage.Checkout, observation, artifact, ct);

    internal string? OwnedBriefLiveStatus
    {
        get
        {
            lock (sync)
            {
                if (latestBrief?.IsCompleted != false || activeBriefSession is null ||
                    ledger?.Controller.Scene.Sessions.ContainsKey(activeBriefSession) != true) return null;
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
        if (!CanStartBrief || !Enum.IsDefined(model) || (briefRoute is not null && model != ClaudeBriefModel.Sonnet) ||
            continueTask is not null && OpenTask?.Id != continueTask)
            throw new InvalidOperationException("Starting an owned Claude Code session is unavailable.");
        return new(continueTask is null ? host!.WorkspaceTasks.Capture(text) : host!.WorkspaceTasks.CaptureContinuation(continueTask, text),
            model, ruleReadOnly, keepChat);
    }

    internal Task<OwnedBriefOutcome> StartBriefAsync(OwnedBriefRequest request, CancellationToken ct)
    {
        lock (sync)
        {
            if (briefAttempts.TryGetValue(request.Task.SessionId, out var original)) return original;
            if (!CanStartBrief) throw new InvalidOperationException("An owned task session cannot start at this position.");
            ct.ThrowIfCancellationRequested();
            briefStop?.Dispose();
            var stop = new CancellationTokenSource();
            briefStop = stop;
            activeBriefTask = request.Task.TaskId;
            activeBriefRuleReadOnly = request.RuleReadOnly;
            activeBriefSession = null;
            var interaction = new ClaudeBriefSession();
            activeBriefInteraction = interaction;
            pendingSessionCommand = null;
            pendingEnd = null;
            endDispatched = false;
            resumingChat = null;
            var started = Task.Run(() => RunBriefAsync(request, null, 0, request.Task.Brief, interaction, stop.Token, ct), CancellationToken.None);
            briefAttempts.Add(request.Task.SessionId, started);
            return latestBrief = started;
        }
    }

    /// <summary>
    /// The longest one owned Claude Code process runs: Constellate stops it then, whatever it is doing. A message it was given
    /// and had not answered is recorded as ended with its process (8 December).
    /// </summary>
    internal static readonly TimeSpan OwnedProcessTimeLimit = TimeSpan.FromMinutes(3);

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
        var selection = await WorkspaceSelection.OpenAsync(storage.Checkout, token).ConfigureAwait(false);
        if (!await storage.MatchesAsync(selection, token).ConfigureAwait(false))
            throw new InvalidDataException("The selected workspace identity changed before launch.");
        var task = request?.Task.TaskId ?? resume!.Task;
        var ruleReadOnly = request?.RuleReadOnly ?? resume!.RuleReadOnly;
        var model = request?.Model ?? (resume!.Model == "haiku" ? ClaudeBriefModel.Haiku : ClaudeBriefModel.Sonnet);
        // A continued chat gets a fresh credential on its own ledger session. No task is saved and no session is created.
        using var scope = request is not null
            ? await host!.OpenTaskSessionAsync(request.Task, token, ruleReadOnly: ruleReadOnly).ConfigureAwait(false)
            : host!.ReopenTaskSession(task, resume!.Session, ruleReadOnly);
        if (resume is not null && scope.SessionId != resume.Session)
            throw new InvalidDataException("The kept chat does not belong to this ledger session.");
        if (endedEarlier is { Count: > 0 } && resume?.LastExitAt is { } lastExit)
            foreach (var command in endedEarlier)
            {
                await scope.RecordAsync(ClaudeBriefSession.ProcessEndedObservation(Workspace, scope.SessionId, command, lastExit, null), token)
                    .ConfigureAwait(false);
                RunLog.Info("session", "message-ended-earlier", "A message left without a result by the chat's last process was recorded as ended with it.",
                    ("session", scope.SessionId), ("command", command));
            }
        lock (sync) activeBriefSession = scope.SessionId;
        var binding = new StandardCliBinding(new Uri(host.Address, "mcp"), Workspace, scope.SessionId, scope.GrantId, scope.Token);
        var launch = new StandardCliOptions(StandardCliHarness.ClaudeCode, briefExecutable!, dotnetPath, typeof(MindHost).Assembly.Location,
            Path.Combine(RunDirectory, "owned-briefs"), task, binding)
        { BitdeerRoute = briefRoute, Timeout = OwnedProcessTimeLimit };
        var keepChat = resume is not null || request!.KeepChat;
        var session = scope.SessionId;
        var options = new ClaudeBriefOptions(launch, storage.Checkout, brief, model)
        {
            FileCaptureAssembly = ruleReadOnly ? null : typeof(ClaudeBriefRun).Assembly.Location,
            Interaction = interaction, RuleReadOnly = ruleReadOnly, CaptureReplies = true,
            Retention = !keepChat ? null : new ClaudeChatRetention
            {
                ResumeNativeSession = resume?.NativeSession, FramesBefore = framesBefore,
                NativeSessionObserved = (native, cancel) => ObserveKeptChatAsync(session, task, native, model, ruleReadOnly, resume, cancel),
                // Only End Session cancels this source, and only after the end request has its receipt.
                EndRequested = () => stop.IsCancellationRequested
            }
        };
        interaction.ActivityChanged += OnOwnedBriefActivityChanged;
        // The session's identity, harness, model and shape only: never the brief, a message or a reply.
        var began = System.Diagnostics.Stopwatch.GetTimestamp();
        RunLog.Info("session", "started", resume is null ? "A Claude Code session is starting." : "A kept chat is continuing.",
            ("session", session), ("task", task), ("harness", HarnessId.ClaudeCode), ("model", model), ("ruleReadOnly", ruleReadOnly),
            ("keepChat", keepChat), ("continued", resume is not null));
        ClaudeBriefResult facts;
        try { facts = await ClaudeBriefRun.ExecuteAsync(options, scope.RecordAsync, token).ConfigureAwait(false); }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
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
        finally { interaction.ActivityChanged -= OnOwnedBriefActivityChanged; }
        RunLog.Write(facts.ProcessOutcome == StandardCliOutcome.Completed || facts.ExitCode == 0 ? RunLogLevel.Info : RunLogLevel.Warn,
            "session", "ended", "A Claude Code session's process ended.", null, ("session", session), ("harness", HarnessId.ClaudeCode),
            ("outcome", facts.ProcessOutcome), ("exitCode", facts.ExitCode), ("turns", interaction.TurnsEnded),
            ("endRecorded", facts.EndRecorded), ("leftOpen", facts.SessionLeftOpen), ("cleanupConfirmed", facts.CleanupConfirmed),
            ("ms", RunLog.Since(began)));
        await SettleUnansweredAsync(session, interaction, facts).ConfigureAwait(false);
        if (!facts.CleanupConfirmed) lock (sync) briefCleanupUnconfirmed = true;
        if (keepChat) await SettleKeptChatAsync(session, resume is not null, facts).ConfigureAwait(false);
        return new(task, session, facts);
    }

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
            LogUnanswered(session, item.Command, item.Overseer, reason, item.Recorded, exitObserved: true);
    }

    /// <summary>What the owner saw of why a process ended, in the ledger's closed words, or null when it saw nothing it can name.</summary>
    internal static string? EndReason(ClaudeBriefResult facts) =>
        facts.TimeLimitReached ? SessionCommandEvent.EndedAtTimeLimit
        : facts.ProcessOutcome == StandardCliOutcome.Cancelled ? SessionCommandEvent.EndedStopped
        : facts.ProcessOutcome is StandardCliOutcome.Completed or StandardCliOutcome.NativeFailure ? SessionCommandEvent.EndedExited
        : null;

    private static void LogUnanswered(string session, Guid command, bool overseer, string? reason, bool recorded, bool exitObserved) =>
        RunLog.Warn("session", "message-unanswered", "A message sent to a session ended with no recorded result.", ("session", session),
            ("command", command), ("from", overseer ? "overseer" : "you"), ("reason", reason ?? "not reported"),
            ("exitObserved", exitObserved), ("outcomeRecorded", recorded));

    private void OnOwnedBriefActivityChanged() => OwnedBriefActivityChanged?.Invoke();
}
