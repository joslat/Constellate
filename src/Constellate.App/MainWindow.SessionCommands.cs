using Avalonia.Input;
using Avalonia.Threading;
using Constellate.Contracts;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private readonly Dictionary<string, string> _followUpDrafts = new(StringComparer.Ordinal);
    private Task _sessionCommandAction = Task.CompletedTask;
    private (string Session, string Message)? _sessionCommandStatus;

    private bool RenderOwnedSessionCommands(SessionNode session, bool includeLiveControls = true, bool showHistory = true)
    {
        var scene = _controller.Scene;
        var history = showHistory ? scene.SessionCommands.Values.Where(command => command.Session == session.Id).ToArray() : [];
        var owner = includeLiveControls && !_controller.IsReplay && !BrowsingArchive ? _workspace : null;
        var controls = owner is not null ? owner.OwnedBriefControls(session) : default;
        var status = owner is not null && _sessionCommandStatus is { } current && current.Session == session.Id
            ? current.Message : null;
        if (history.Length == 0 && !controls.Activity.CanInterrupt && !controls.CanRetry &&
            !(showHistory && status is not null))
            return false;
        Section("SESSION COMMANDS");
        foreach (var command in history)
        {
            Detail(SessionCommandPresentation.Request(command, scene) + " · " + ReplayTime.Format(command.At, seconds: true));
            if (command.Text is { } text) Detail(text, name: "RecordedFollowUpText");
            var facts = scene.SessionCommandFacts.Where(fact => fact.Id == command.Id).ToArray();
            if (facts.Length == 0) Detail("Acknowledgement unconfirmed.");
            foreach (var fact in facts) Detail(SessionCommandPresentation.Fact(fact, command.Revision is not null,
                command.ByOverseer), name: "RecordedSessionCommandFact");
            if (command.Revision is { } revision)
            {
                Link("Selected revision", revision);
                if (facts.Any(fact => fact.Fact == SessionCommandEvent.InputEcho))
                    Link("Delivery · sent by you", SessionCommandEvent.RulePacket(command.Id));
            }
            if (command.Overseer is { } grant)
            {
                Link("Earlier recorded packet", grant.EarlierPacket);
                Link("Revision you authorized", grant.Revision);
                var issued = scene.Deliveries.FirstOrDefault(packet => packet.OverseerCommand == command.Id &&
                    packet.Session == session.Id && packet.Revision == grant.Revision);
                if (issued is not null) Link("Exact rule issued during the Overseer turn", issued.Packet);
                else if (!facts.Any(fact => fact.Fact == SessionCommandEvent.DispatchSkipped)) Detail("Exact rule issuance unconfirmed.");
            }
            if (command.OverseerPlan is { } drafted && _controller.Scene.Artifacts.ContainsKey(drafted.Plan))
                Link("Plan version the follow-up was drafted from", drafted.Plan, SceneKind.FileWritten);
            if (command.Text is not null && facts.Any(fact => fact.Fact == SessionCommandEvent.InputEcho) &&
                !facts.Any(fact => fact.Fact is SessionCommandEvent.TurnSucceeded or SessionCommandEvent.TurnFailed or SessionCommandEvent.ProcessEnded))
                Detail("Turn result unconfirmed.");
            if (command.Target is { } target && scene.SessionCommandFacts.LastOrDefault(fact => fact.Id == target &&
                fact.Fact is SessionCommandEvent.TurnSucceeded or SessionCommandEvent.TurnFailed) is { } result)
                Detail("Target turn · " + SessionCommandPresentation.Fact(result.Fact));
            else if (command.Text is null && facts.Any(fact => fact.Fact == SessionCommandEvent.ControlAccepted))
                Detail(command.Target is null && InitialBriefResultRecorded(session.Id)
                    ? "The initial brief has a recorded result." : "Target turn result unconfirmed.");
        }
        if (owner is null) return true;
        if (showHistory && status is not null) Detail(status, name: "OwnedSessionCommandStatus");
        if (controls.CanRetry) AddControl("Confirm original request", "ConfirmOwnedCommand", () => SubmitOwnedCommand(owner, session, null, true));
        else
        {
            if (controls.Activity.CanInterrupt) AddControl("Interrupt turn", "InterruptOwnedSession", () => SubmitOwnedCommand(owner, session, null, false));
        }
        return true;

        void AddControl(string label, string name, Action click)
        {
            var button = ActionButton(label, click);
            button.Name = name;
            button.Tag = session.Id;
            button.IsEnabled = _sessionCommandAction.IsCompleted;
            _details.Children.Add(button);
        }
    }

    private bool InitialBriefResultRecorded(string session) => InitialBriefResult(session).Recorded;

    /// <summary>Whether the result frame of the session's initial brief is recorded, and the subtype Claude reported in it.</summary>
    private (bool Recorded, string? Subtype) InitialBriefResult(string session)
    {
        var initialWindow = _controller.Document.Records.TakeWhile(record => record.Event.Seq <= _controller.Scene.Seq &&
            !(record.Metadata.Projection == ProjectionDisposition.Applied && record.Event.Kind == SceneKind.SessionCommandRequested &&
                record.Event.Payload.GetProperty("Session").GetProperty("id").GetString() == session &&
                record.Event.Payload.GetProperty("Command").GetProperty("action").GetString() == SessionCommandEvent.FollowUp));
        (string Run, string Native, long Ordinal)? initial = null;
        foreach (var record in initialWindow)
        {
            if (record.Metadata.Projection != ProjectionDisposition.RawOnly ||
                record.Event is not { Kind: SceneKind.HarnessObserved, How: Observed.Observed } item || item.Session != session ||
                !item.Payload.TryGetProperty("Cli", out var cli) || !cli.TryGetProperty("nativeSessionId", out var native) ||
                SceneEventValidation.ReadCliSettingLabel(native) is not { } nativeId) continue;
            var run = cli.GetProperty("run").GetString()!;
            var ordinal = cli.GetProperty("ordinal").GetInt64();
            if (item.SourceId != SceneEventValidation.CliFrameSourceId(run, ordinal, item.Kind)) continue;
            var type = cli.GetProperty("type").GetString();
            if (type == "system" && cli.TryGetProperty("subtype", out var subtype) && subtype.GetString() == "init")
                initial ??= (run, nativeId, ordinal);
            if (type == "result" && initial is { } bound && bound.Run == run && bound.Native == nativeId && bound.Ordinal < ordinal)
                return (true, cli.TryGetProperty("subtype", out var reported) && reported.ValueKind == System.Text.Json.JsonValueKind.String
                    ? reported.GetString() : null);
        }
        return (false, null);
    }

    private void OpenFollowUp(LiveWorkspaceSession workspace, SessionNode session)
    {
        if (_windowClosed || !workspace.OwnedBriefControls(session).Activity.CanFollowUp) return;
        OpenConversation(session);
        _conversationInput.Focus(NavigationMethod.Tab);
    }

    /// <returns>The original command, or null when it could not be started.</returns>
    private Task<bool>? SubmitOwnedCommand(LiveWorkspaceSession workspace, SessionNode session, string? text, bool retry,
        RuleNode? rule = null, OverseerRuleRead? overseer = null, bool keepChatFocus = false, OverseerPlanFollowUp? plan = null)
    {
        if (_windowClosed || !_sessionCommandAction.IsCompleted) return null;
        var submitted = retry ? workspace.PendingConversationMessage(session) : text;
        Task<bool> command;
        try { command = workspace.DispatchOwnedCommandAsync(session, text, retry, _windowLifetime.Token, rule, overseer, plan); }
        catch (Exception error) when (error is InvalidOperationException or MindStoreException)
        {
            if (plan is not null || overseer is not null)
                RunLog.Warn("overseer", "send-refused", "The Overseer's message could not be dispatched.", ("session", session.Id),
                    ("error", error.GetType().Name));
            _sessionCommandStatus = (session.Id, "The command is unavailable at this point in the session.");
            Refresh(this, EventArgs.Empty);
            return null;
        }
        // The Overseer's sends: the session, the message's number and the cap. Never the message's words.
        if (plan is not null)
            RunLog.Info("overseer", "send", "The Overseer sent the plan's next step.", ("session", session.Id), ("n", plan.Ordinal),
                ("of", plan.Standing ? plan.Cap : 1), ("standing", plan.Standing), ("grant", plan.Grant is not null));
        else if (overseer is not null)
            RunLog.Info("overseer", "send", "The Overseer sent a rule's words to the session.", ("session", session.Id), ("n", 1), ("of", 1));
        if (!keepChatFocus) _views[_controller.View].Focus(NavigationMethod.Tab);
        if (_chatBoxStatus?.Session == session.Id) _chatBoxStatus = null;
        _sessionCommandStatus = (session.Id, "Confirming the original request…");
        _sessionCommandAction = PresentOwnedCommandAsync(workspace, session, command, submitted);
        Refresh(this, EventArgs.Empty);
        return command;
    }

    private async Task PresentOwnedCommandAsync(LiveWorkspaceSession workspace, SessionNode session, Task<bool> command, string? text)
    {
        var confirmed = false;
        var followUp = false;
        try { followUp = await command.ConfigureAwait(false); confirmed = true; }
        catch (Exception error) when (error is not OutOfMemoryException) { /* Evidence remains visible at its original clock. */ }
        if (!Volatile.Read(ref _windowClosed)) Dispatcher.UIThread.Post(() =>
        {
            if (_windowClosed) return;
            if (confirmed && followUp && text is not null && _followUpDrafts.GetValueOrDefault(session.Id) == text)
                _followUpDrafts.Remove(session.Id);
            _sessionCommandStatus = confirmed ? null : (session.Id, workspace.OwnedBriefControls(session).CanRetry
                ? "The request receipt is unconfirmed. Confirm the original request to continue."
                : "The command outcome is unconfirmed. See the recorded facts above.");
            Refresh(this, EventArgs.Empty);
        });
    }
}
