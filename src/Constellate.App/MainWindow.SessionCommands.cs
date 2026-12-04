using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Constellate.Contracts;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private readonly Dictionary<string, string> _followUpDrafts = new(StringComparer.Ordinal);
    private Task _sessionCommandAction = Task.CompletedTask;
    private (string Session, string Message)? _sessionCommandStatus;

    private bool RenderOwnedSessionCommands(SessionNode session, bool includeLiveControls = true)
    {
        var scene = _controller.Scene;
        var history = scene.SessionCommands.Values.Where(command => command.Session == session.Id).ToArray();
        var owner = includeLiveControls && !_controller.IsReplay && !BrowsingArchive ? _workspace : null;
        var controls = owner is not null ? owner.OwnedBriefControls(session) : default;
        var status = owner is not null && _sessionCommandStatus is { } current && current.Session == session.Id
            ? current.Message : null;
        if (history.Length == 0 && !controls.Activity.CanFollowUp && !controls.Activity.CanInterrupt && !controls.CanRetry && status is null)
            return false;
        Section("SESSION COMMANDS");
        foreach (var command in history)
        {
            Detail(SessionCommandPresentation.Request(command) + " · " + ReplayTime.Format(command.At, seconds: true));
            if (command.Text is { } text) Detail(text, name: "RecordedFollowUpText");
            var facts = scene.SessionCommandFacts.Where(fact => fact.Id == command.Id).ToArray();
            if (facts.Length == 0) Detail("Acknowledgement unconfirmed.");
            foreach (var fact in facts) Detail(SessionCommandPresentation.Fact(fact.Fact, command.Revision is not null,
                command.Overseer is not null), name: "RecordedSessionCommandFact");
            if (command.Revision is { } revision)
            {
                Link("Selected revision", revision);
                if (facts.Any(fact => fact.Fact == SessionCommandEvent.InputEcho))
                    Link("Rule packet · sent by you", SessionCommandEvent.RulePacket(command.Id));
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
            if (command.Text is not null && facts.Any(fact => fact.Fact == SessionCommandEvent.InputEcho) &&
                !facts.Any(fact => fact.Fact is SessionCommandEvent.TurnSucceeded or SessionCommandEvent.TurnFailed))
                Detail("Turn result unconfirmed.");
            if (command.Target is { } target && scene.SessionCommandFacts.LastOrDefault(fact => fact.Id == target &&
                fact.Fact is SessionCommandEvent.TurnSucceeded or SessionCommandEvent.TurnFailed) is { } result)
                Detail("Target turn · " + SessionCommandPresentation.Fact(result.Fact));
            else if (command.Text is null && facts.Any(fact => fact.Fact == SessionCommandEvent.ControlAccepted))
                Detail(command.Target is null && InitialBriefResultRecorded(session.Id)
                    ? "The initial brief has a recorded result." : "Target turn result unconfirmed.");
        }
        if (owner is null) return true;
        if (status is not null) Detail(status, name: "OwnedSessionCommandStatus");
        if (controls.CanRetry) AddControl("Confirm original request", "ConfirmOwnedCommand", () => SubmitOwnedCommand(owner, session, null, true));
        else
        {
            if (controls.Activity.CanFollowUp) AddControl("Follow up…", "FollowUpOwnedSession", () => OpenFollowUp(owner, session));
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

    private bool InitialBriefResultRecorded(string session)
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
                return true;
        }
        return false;
    }

    private async void OpenFollowUp(LiveWorkspaceSession workspace, SessionNode session, string? suggestion = null)
    {
        if (_windowClosed || !workspace.OwnedBriefControls(session).Activity.CanFollowUp) return;
        var existing = _followUpDrafts.GetValueOrDefault(session.Id);
        var input = new TextBox { Name = "OwnedFollowUpInput", Text = string.IsNullOrWhiteSpace(existing) ? suggestion ?? existing : existing,
            PlaceholderText = "Write the next instruction", AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            MinHeight = 112, MaxLength = ContractLimits.MaxTaskBriefLength };
        AutomationProperties.SetName(input, "Follow-up instruction");
        var send = new Button { Name = "SendOwnedFollowUp", Content = "Send follow-up", IsEnabled = !string.IsNullOrWhiteSpace(input.Text) };
        var cancel = new Button { Content = "Cancel" };
        var content = new StackPanel
        {
            Margin = new Thickness(20), Spacing = 10, Children =
            {
                Label("Follow up with Claude Code", 20), input,
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { send, cancel } }
            }
        };
        var showPreview = suggestion is not null && input.Text != suggestion;
        if (showPreview)
        {
            var preview = new TextBlock { Name = "OverseerFollowUpPreview", Text = suggestion, TextWrapping = TextWrapping.Wrap };
            var insert = new Button { Name = "UseOverseerSuggestion", Content = "Replace draft with suggestion" };
            insert.Click += (_, _) => { input.Text = suggestion; input.Focus(NavigationMethod.Tab); };
            content.Children.Insert(1, Label("Overseer suggestion", 12, Night.Secondary));
            content.Children.Insert(2, preview);
            content.Children.Insert(3, insert);
        }
        var dialog = new Window { Title = "Follow up with Claude Code", Width = 500, Height = showPreview ? 430 : 286,
            CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, Content = new ScrollViewer { Content = content } };
        string? submitted = null;
        input.TextChanged += (_, _) =>
        {
            _followUpDrafts[session.Id] = input.Text ?? "";
            send.IsEnabled = !string.IsNullOrWhiteSpace(input.Text);
        };
        dialog.Opened += (_, _) => input.Focus(NavigationMethod.Tab);
        dialog.KeyDown += (_, key) => { if (key.Key == Key.Escape) { key.Handled = true; dialog.Close(); } };
        cancel.Click += (_, _) => dialog.Close();
        send.Click += (_, _) => { submitted = input.Text; dialog.Close(); };
        await dialog.ShowDialog(this);
        if (_windowClosed) return;
        _views[_controller.View].Focus(NavigationMethod.Tab);
        if (!string.IsNullOrWhiteSpace(submitted)) SubmitOwnedCommand(workspace, session, submitted, false);
    }

    private void SubmitOwnedCommand(LiveWorkspaceSession workspace, SessionNode session, string? text, bool retry,
        RuleNode? rule = null, OverseerRuleRead? overseer = null)
    {
        if (_windowClosed || !_sessionCommandAction.IsCompleted) return;
        Task<bool> command;
        try { command = workspace.DispatchOwnedCommandAsync(session, text, retry, _windowLifetime.Token, rule, overseer); }
        catch (Exception error) when (error is InvalidOperationException or MindStoreException)
        {
            _sessionCommandStatus = (session.Id, "The command is unavailable at this point in the session.");
            Refresh(this, EventArgs.Empty);
            return;
        }
        _views[_controller.View].Focus(NavigationMethod.Tab);
        _sessionCommandStatus = (session.Id, "Confirming the original request…");
        _sessionCommandAction = PresentOwnedCommandAsync(workspace, session, command);
        Refresh(this, EventArgs.Empty);
    }

    private async Task PresentOwnedCommandAsync(LiveWorkspaceSession workspace, SessionNode session, Task<bool> command)
    {
        var confirmed = false;
        var followUp = false;
        try { followUp = await command.ConfigureAwait(false); confirmed = true; }
        catch (Exception error) when (error is not OutOfMemoryException) { /* Evidence remains visible at its original clock. */ }
        if (!Volatile.Read(ref _windowClosed)) Dispatcher.UIThread.Post(() =>
        {
            if (_windowClosed) return;
            if (confirmed && followUp) _followUpDrafts.Remove(session.Id);
            _sessionCommandStatus = confirmed ? null : (session.Id, workspace.OwnedBriefControls(session).CanRetry
                ? "The request receipt is unconfirmed. Confirm the original request to continue."
                : "The command outcome is unconfirmed. See the recorded facts above.");
            Refresh(this, EventArgs.Empty);
        });
    }
}
