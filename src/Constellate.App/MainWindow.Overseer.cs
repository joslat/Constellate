using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Constellate.Contracts;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private (string Session, long Navigation, OverseerRuleRead Scope)? _overseerGrant;

    private void RenderOverseerGuidance(SessionNode session)
    {
        if (OverseerGuidance.At(_controller.Scene, session) is not { } guidance) return;
        Section(_controller.IsReplay ? "OVERSEER GUIDANCE · SELECTED TIME" : "OVERSEER");
        Detail(guidance.Title, name: "OverseerGuidanceTitle");
        Detail(guidance.Detail);
        if (guidance.Packet is { } packet) Link("Earlier recorded packet", packet);
        if (guidance.Revision is { } revision) Link(guidance.Packet is null ? "Inspect recorded proposal" : "Approved revision at this time", revision);
        if (!_controller.IsReplay && !BrowsingArchive && _workspace is { } workspace && workspace.SelectOverseerRuleRead(session) is { } scope)
        {
            if (_overseerGrant is { } pending && pending.Session == session.Id)
            {
                Detail("One rule check authorized. Waiting for this session to be ready.", name: "OverseerPendingGrant");
                AddOverseerControl("Revoke permission", "OverseerRevoke", () =>
                {
                    _overseerGrant = null;
                    Refresh(this, EventArgs.Empty);
                });
            }
            else AddOverseerControl("Allow one Overseer rule check…", "OverseerAllowRuleRead", () => OpenOverseerGrant(workspace, session, scope));
        }
        if (guidance.Draft is not null && !_controller.IsReplay && !BrowsingArchive &&
            _workspace is { } owner && owner.OwnedBriefControls(session).Activity.CanFollowUp)
        {
            var button = ActionButton("Review Overseer suggestion in Conversation", () => OpenFollowUp(owner, session));
            button.Name = "OverseerPrepareFollowUp";
            button.Tag = session.Id;
            _details.Children.Add(button);
        }

        void AddOverseerControl(string label, string name, Action click)
        {
            var button = ActionButton(label, click);
            button.Name = name;
            button.Tag = session.Id;
            button.IsEnabled = _sessionCommandAction.IsCompleted;
            _details.Children.Add(button);
        }
    }

    private async void OpenOverseerGrant(LiveWorkspaceSession workspace, SessionNode session, OverseerRuleRead scope)
    {
        if (_windowClosed || BrowsingArchive || workspace.SelectOverseerRuleRead(session) != scope) return;
        var navigation = _controller.NavigationVersion;
        var original = FocusManager?.GetFocusedElement() as Button;
        var allow = new Button { Content = "Allow one rule check", Name = "ConfirmOverseerGrant" };
        var cancel = new Button { Content = "Cancel" };
        var request = new TextBlock { Text = scope.Prompt, TextWrapping = TextWrapping.Wrap };
        var content = new StackPanel
        {
            Margin = new Thickness(20), Spacing = 10, Children =
            {
                Label("Allow one Overseer rule check", 22),
                Label(ReplayLabels.Rule(scope.Key), 14),
                Label("Approved revision " + scope.Revision, 12, Night.Secondary),
                Label("Earlier packet " + scope.EarlierPacket, 12, Night.Secondary),
                new TextBlock { Text = "When Claude is ready, Overseer sends this read-only follow-up on the existing session. " +
                    "It uses this session’s model and allowance. You can revoke permission while it waits.", TextWrapping = TextWrapping.Wrap },
                request,
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { allow, cancel } }
            }
        };
        var dialog = new Window { Name = "OverseerGrantForm", Title = "Allow one Overseer rule check", Width = 560, Height = 350,
            CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, Content = new ScrollViewer { Content = content } };
        var confirmed = false;
        dialog.Opened += (_, _) => cancel.Focus(NavigationMethod.Tab);
        dialog.KeyDown += (_, key) => { if (key.Key == Key.Escape) { key.Handled = true; dialog.Close(); } };
        cancel.Click += (_, _) => dialog.Close();
        allow.Click += (_, _) => { confirmed = true; dialog.Close(); };
        await dialog.ShowDialog(this);
        if (_windowClosed) return;
        if (!confirmed || navigation != _controller.NavigationVersion || workspace.SelectOverseerRuleRead(session) != scope)
        {
            if (original is null || !UsableKeyboardFocus(original) || !original.Focus(NavigationMethod.Tab))
                _tabs[InspectorTab.Inspector].Focus(NavigationMethod.Tab);
            return;
        }
        _overseerGrant = (session.Id, navigation, scope);
        Refresh(this, EventArgs.Empty);
    }

    private void AdvanceOverseerGrant()
    {
        if (_overseerGrant is not { } grant) return;
        if (_windowClosed || BrowsingArchive || grant.Navigation != _controller.NavigationVersion ||
            !_controller.Scene.Sessions.TryGetValue(grant.Session, out var session) || _workspace is not { } workspace ||
            workspace.SelectOverseerRuleRead(session) != grant.Scope)
        {
            _overseerGrant = null;
            return;
        }
        if (!_sessionCommandAction.IsCompleted || !workspace.OwnedBriefControls(session).Activity.CanFollowUp) return;
        _overseerGrant = null;
        Dispatcher.UIThread.Post(() =>
        {
            if (!_windowClosed && !BrowsingArchive && grant.Navigation == _controller.NavigationVersion &&
                workspace.SelectOverseerRuleRead(session) == grant.Scope)
                SubmitOwnedCommand(workspace, session, grant.Scope.Prompt, retry: false, overseer: grant.Scope);
        });
    }
}
