using System.Text.Json;
using Constellate.Contracts;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

/// <summary>What the message box at the foot of the Conversation does for the session shown (8 December, finding 10).</summary>
internal enum ChatBoxKind
{
    /// <summary>No box: not a Claude Code session on a task you wrote, in a live workspace that starts sessions.</summary>
    None,
    /// <summary>Its Claude Code process runs: the message goes to it, as the next turn.</summary>
    Running,
    /// <summary>A process for it is ending: nothing can be sent until it has ended.</summary>
    Ending,
    /// <summary>A kept chat with no process: Resume and send starts Claude Code again on its saved chat and sends the message.</summary>
    Resume,
    /// <summary>No process can take it: Start session and send starts a session on its task with the message as its instruction.</summary>
    StartInTask,
    /// <summary>Nothing can be sent from here, and <see cref="ChatBoxState.Why"/> says why.</summary>
    Unavailable
}

/// <summary>Why the session shown has no process to take a message, or why nothing can be done now.</summary>
internal enum ChatBoxWhy
{
    None,
    /// <summary>Its process ended (or ran in an earlier run of the app).</summary>
    ProcessEnded,
    /// <summary>The owner ended the session.</summary>
    SessionEnded,
    /// <summary>A kept chat that takes no further turn: a message sent to it has no recorded result and its process's exit is not known.</summary>
    ChatHeld,
    /// <summary>Claude Code did not continue the kept chat.</summary>
    ResumeRefused,
    /// <summary>Another owned Claude Code process is open in this app.</summary>
    Busy,
    /// <summary>An owned process's cleanup was not confirmed, so no other starts in this run of the app.</summary>
    CleanupUnconfirmed,
    /// <summary>The live ledger is not available or not followed.</summary>
    NotLive,
    /// <summary>The task has a recorded outcome.</summary>
    TaskFinished,
    /// <summary>The task is archived.</summary>
    TaskArchived
}

/// <summary>How a session started from the message box is launched: as the one it follows was, when that is known.</summary>
/// <param name="Known">The settings are the shown session's own (from this run of the app, its kept chat's private record, or the
/// initialization its process reported to the ledger); false: the Start a session form's defaults.</param>
internal sealed record ChatLaunchSettings(ClaudeBriefModel Model, bool RuleReadOnly, bool KeepChat, bool Known);

/// <param name="CanAct">Pressing the button does what it names now.</param>
/// <param name="Why">Why the session has no process to take the message (for Resume and StartInTask), or why nothing can be
/// done now (when <paramref name="CanAct"/> is false).</param>
/// <param name="Ended">Why its process ended, when it ran in this run of the app and its end was observed (8 December).</param>
internal sealed record ChatBoxState(ChatBoxKind Kind, bool CanAct, ChatBoxWhy Why = ChatBoxWhy.None, ChatBoxWhy Blocker = ChatBoxWhy.None,
    ChatLaunchSettings? Settings = null, OwnedProcessEnd? Ended = null);

/// <summary>A session the owner asked for whose start the ledger does not hold yet: what it will be told, and for how long it has waited.</summary>
/// <param name="Words">The brief of a new task, or this session's own instruction on a task that exists, exactly as typed.</param>
internal sealed record StartingSession(string Session, string Task, string Words, bool Continues, TimeSpan Waited);

public sealed partial class LiveWorkspaceSession
{
    // How each owned session of this run was launched, to start the next one on its task the same way.
    private readonly Dictionary<string, ChatLaunchSettings> ownedLaunches = new(StringComparer.Ordinal);
    private (OwnedBriefRequest Request, long Since)? startingBrief;

    /// <summary>
    /// The session the owner asked for whose start the ledger does not hold yet, while its launch runs: the Conversation shows its
    /// words at once and what it waits for (8 December, finding 11). Null once its start is recorded, or its launch has ended.
    /// </summary>
    internal StartingSession? Starting
    {
        get
        {
            lock (sync)
            {
                if (startingBrief is not { } starting) return null;
                // Once its start is in the ledger, or its launch has ended, it is not starting any more.
                if (closed || latestBrief?.IsCompleted != false || ledger?.Controller.Scene.Sessions.ContainsKey(starting.Request.Task.SessionId) != false)
                {
                    if (closed || latestBrief?.IsCompleted != false || ledger?.Controller.FollowingLive == true) startingBrief = null;
                    return null;
                }
                if (ledger?.Controller.FollowingLive != true) return null;
                var task = starting.Request.Task;
                return new(task.SessionId, task.TaskId, task.Brief, task.Continues, System.Diagnostics.Stopwatch.GetElapsedTime(starting.Since));
            }
        }
    }

    /// <summary>What the message box can do for this session now. Read on the UI thread, at the live end of the ledger.</summary>
    internal ChatBoxState ChatBox(SessionNode session)
    {
        lock (sync)
        {
            if (closed || !SupportsBriefs || session.Harness != HarnessId.ClaudeCode ||
                ledger?.Controller is not { FollowingLive: true, View: not ReplayView.Presence } current ||
                session.Task is not { } task || !current.Scene.TaskBriefs.ContainsKey(task) ||
                current.Scene.Sessions.GetValueOrDefault(session.Id)?.Task != task)
                return new(ChatBoxKind.None, false);
            if (CanTargetActiveBrief(session) && activeBriefInteraction is { Closed: false }) return new(ChatBoxKind.Running, true);
            // A process of this session still runs, and is ending: never a second one for it.
            if (activeBriefSession == session.Id && latestBrief?.IsCompleted == false)
                return new(ChatBoxKind.Ending, false, ChatBoxWhy.None, ChatBoxWhy.ProcessEnded);
            var blocker = StartBlocker(current);
            var resume = ChatResume(session);
            var ended = processEnds.GetValueOrDefault(session.Id);
            if (resume is { State: ChatResumeState.Available })
                return new(ChatBoxKind.Resume, blocker == ChatBoxWhy.None && CanResumeChat(session), ChatBoxWhy.ProcessEnded,
                    blocker == ChatBoxWhy.None && !CanResumeChat(session) ? ChatBoxWhy.Busy : blocker, Ended: ended);
            var why = current.Scene.SessionEndRequests.ContainsKey(session.Id) ? ChatBoxWhy.SessionEnded
                : resume?.State == ChatResumeState.Blocked ? ChatBoxWhy.ChatHeld
                : resume?.State == ChatResumeState.Refused ? ChatBoxWhy.ResumeRefused
                : ChatBoxWhy.ProcessEnded;
            if (current.Scene.TaskCompletions.ContainsKey(task)) return new(ChatBoxKind.Unavailable, false, why, ChatBoxWhy.TaskFinished, Ended: ended);
            if (current.Scene.IsArchivedTask(task)) return new(ChatBoxKind.Unavailable, false, why, ChatBoxWhy.TaskArchived, Ended: ended);
            return new(ChatBoxKind.StartInTask, blocker == ChatBoxWhy.None, why, blocker, LaunchSettings(session, current.Document.Records), ended);
        }
    }

    /// <summary>
    /// The session's process runs in this app and was started without Bash: it could have run its tests, but its test-command guard
    /// did not answer as it must before the launch (8 December).
    /// </summary>
    internal bool TestsOff(SessionNode session)
    {
        lock (sync) return CanTargetActiveBrief(session) && activeBriefInteraction is { TestsOff: true };
    }

    /// <summary>Why no owned process can start now, or None.</summary>
    private ChatBoxWhy StartBlocker(ReplayController current) =>
        briefCleanupUnconfirmed ? ChatBoxWhy.CleanupUnconfirmed
        : latestBrief?.IsCompleted == false || briefEnd?.IsCompleted == false || keptChatEnd?.IsCompleted == false ? ChatBoxWhy.Busy
        : current is not { FollowingLive: true, FeedAvailable: true } ? ChatBoxWhy.NotLive
        : CanStartBrief ? ChatBoxWhy.None : ChatBoxWhy.NotLive;

    /// <summary>
    /// How a new session on this session's task is launched: as this one was, when this run of the app started it, its kept chat's
    /// record says, or its process's recorded initialization shows (the rule-only tools and the model it reported); otherwise with
    /// the Start a session form's defaults (Sonnet, file tools, the chat not kept). A configured route offers its one model.
    /// </summary>
    private ChatLaunchSettings LaunchSettings(SessionNode session, IReadOnlyList<RecordedEvent> records)
    {
        var settings = ownedLaunches.GetValueOrDefault(session.Id) ??
            (keptChats.GetValueOrDefault(session.Id) is { } record
                ? new(record.Model == "haiku" ? ClaudeBriefModel.Haiku : ClaudeBriefModel.Sonnet, record.RuleReadOnly, true, true)
                : ObservedLaunch(records, session.Id) ?? new(ClaudeBriefModel.Sonnet, false, false, false));
        return briefRoute is null ? settings : settings with { Model = ClaudeBriefModel.Sonnet };
    }

    /// <summary>What the first recorded initialization of the session's process showed: whether its tools were the rule-only ones,
    /// and whether the model it reported is a Haiku model. Its chat was not kept, or its record would say so.</summary>
    private static ChatLaunchSettings? ObservedLaunch(IReadOnlyList<RecordedEvent> records, string session)
    {
        foreach (var record in records)
        {
            var item = record.Event;
            if (item.Session != session || item.Kind != SceneKind.HarnessObserved || item.Payload.ValueKind != JsonValueKind.Object ||
                !item.Payload.TryGetProperty("Cli", out var cli) || cli.ValueKind != JsonValueKind.Object ||
                !cli.TryGetProperty("type", out var type) || type.ValueKind != JsonValueKind.String || type.GetString() != "system" ||
                !cli.TryGetProperty("subtype", out var subtype) || subtype.ValueKind != JsonValueKind.String || subtype.GetString() != "init")
                continue;
            var settings = cli.TryGetProperty("settings", out var held) && held.ValueKind == JsonValueKind.Object ? held : default;
            var ruleReadOnly = settings.ValueKind == JsonValueKind.Object && settings.TryGetProperty("ruleReadOnly", out var only) &&
                only.ValueKind == JsonValueKind.True;
            var haiku = settings.ValueKind == JsonValueKind.Object && settings.TryGetProperty("model", out var model) &&
                model.ValueKind == JsonValueKind.String && model.GetString()!.Contains("haiku", StringComparison.OrdinalIgnoreCase);
            return new(haiku ? ClaudeBriefModel.Haiku : ClaudeBriefModel.Sonnet, ruleReadOnly, false, true);
        }
        return null;
    }

    /// <summary>
    /// The owner's message from the box of a session no process can take: a new session on its task, with the message as that
    /// session's instruction, launched as the shown session was (<see cref="LaunchSettings"/>). Trusted human action only.
    /// </summary>
    internal OwnedBriefRequest CaptureChatSession(SessionNode session, string text)
    {
        lock (sync)
        {
            if (ChatBox(session) is not { Kind: ChatBoxKind.StartInTask, CanAct: true, Settings: { } settings })
                throw new InvalidOperationException("A new session cannot start on this session's task now.");
            return new(host!.WorkspaceTasks.CaptureContinuation(session.Task!, text), settings.Model, settings.RuleReadOnly, settings.KeepChat);
        }
    }
}
