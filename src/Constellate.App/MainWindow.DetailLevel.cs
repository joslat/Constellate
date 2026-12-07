using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.LogicalTree;

namespace Constellate.App;

public sealed partial class MainWindow
{
    private bool _fullDetails;
    private readonly ToggleButton _essentialDetail = new() { Name = "EssentialDetail", Content = new TextBlock { Text = "Essential" }, IsChecked = true };
    private readonly ToggleButton _fullDetail = new() { Name = "FullDetail", Content = new TextBlock { Text = "Full detail" }, IsChecked = false };
    private readonly CheckBox _reducedMotion = new() { Name = "ReducedMotion", Content = "Less motion", FontSize = 10, Margin = new Thickness(5,0,0,0) };
    // "When you click a mark" (7 December): the Inspector, or the Conversation at that turn. The same setting as in Settings.
    private readonly ToggleButton _clickInspector = new() { Name = "ClickOpensInspector", Content = new TextBlock { Text = "Inspector" }, IsChecked = true };
    private readonly ToggleButton _clickChat = new() { Name = "ClickOpensChat", Content = new TextBlock { Text = "Chat" }, IsChecked = false };

    private Control DetailChoices()
    {
        var choices = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5, Margin = new Thickness(12,3) };
        var reduced = _reducedMotion;
        foreach (var button in new[] { _essentialDetail, _fullDetail })
        {
            button.Padding = new Thickness(8,4); button.MinHeight = 26; button.FontSize = 11;
            choices.Children.Add(button);
        }
        Avalonia.Automation.AutomationProperties.SetName(_essentialDetail, "Essential");
        Avalonia.Automation.AutomationProperties.SetName(_fullDetail, "Full detail");
        ToolTip.SetTip(choices, "Presentation only. Every event is retained. Essential keeps warnings, exact words and approval controls visible; Full detail adds identifiers, audit notes and the limits of what the record proves.");
        _essentialDetail.Click += (_, _) => { SetDetailLevel(false); SaveSetting(SettingsCatalog.StartDetail, SettingsCatalog.Essential); };
        _fullDetail.Click += (_, _) => { SetDetailLevel(true); SaveSetting(SettingsCatalog.StartDetail, SettingsCatalog.Full); };
        reduced.IsCheckedChanged += (_, _) =>
        {
            _canvas.ReducedMotion = reduced.IsChecked == true;
            _timeline.ReducedMotion = _memory.ReducedMotion = _canvas.ReducedMotion;
            if (_canvas.ReducedMotion) SettleSurfaces();
            SaveSetting(SettingsCatalog.LessMotion, reduced.IsChecked == true ? "on" : "off");
        };
        choices.Children.Add(reduced);

        var clicks = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3, Margin = new Thickness(10,0,0,0) };
        clicks.Children.Add(new TextBlock { Text = "Click opens:", FontSize = 10, Foreground = Night.Secondary, VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0,0,2,0) });
        foreach (var (button, name) in new[] { (_clickInspector, "Click opens the Inspector"), (_clickChat, "Click opens the Conversation at that turn") })
        {
            button.Padding = new Thickness(7,3); button.MinHeight = 24; button.FontSize = 10;
            Avalonia.Automation.AutomationProperties.SetName(button, name);
            clicks.Children.Add(button);
        }
        ToolTip.SetTip(clicks, "When you click a mark in the picture: open the Inspector, or open the Conversation at that turn. " +
            "A mark with no row in the chat, such as a rule revision or a delivery, opens the Inspector either way. Also in Settings.");
        _clickInspector.Click += (_, _) => { SetClickOpens(false); SaveSetting(SettingsCatalog.ClickOpens, SettingsCatalog.Inspector); };
        _clickChat.Click += (_, _) => { SetClickOpens(true); SaveSetting(SettingsCatalog.ClickOpens, SettingsCatalog.Conversation); };
        choices.Children.Add(clicks);
        SetDetailLevel(false);
        ApplySettings();
        return choices;
    }

    private void SetClickOpens(bool conversation)
    {
        _controller.ClickOpensConversation = conversation;
        foreach (var (button, selected) in new[] { (_clickInspector, !conversation), (_clickChat, conversation) })
        {
            button.IsChecked = selected;
            button.Background = selected ? Night.Text : Night.Raised;
            button.Foreground = selected ? Night.Ground : Night.Text;
            ((TextBlock)button.Content!).Foreground = button.Foreground;
            button.BorderBrush = selected ? Night.Text : Night.Line;
        }
    }

    private void SetDetailLevel(bool full)
    {
        _fullDetails = full;
        _essentialDetail.IsChecked = !full; _fullDetail.IsChecked = full;
        foreach (var (button, selected) in new[] { (_essentialDetail, !full), (_fullDetail, full) })
        {
            button.Background = selected ? Night.Text : Night.Raised;
            button.Foreground = selected ? Night.Ground : Night.Text;
            ((TextBlock)button.Content!).Foreground = button.Foreground;
            button.BorderBrush = selected ? Night.Text : Night.Line;
        }
        // Do not refresh/reparent the sidebar: drafts, focus and open budget controls belong to their existing controls.
        foreach (var control in _details.GetLogicalDescendants().Concat(_fileSource.GetLogicalDescendants()).OfType<Control>()
            .Where(control => control.Classes.Contains("full-detail")))
            control.IsVisible = full;
        foreach (var button in _details.GetLogicalDescendants().Concat(_selectionLead.GetLogicalDescendants()).OfType<Button>())
            if (button.Tag is string id) ToolTip.SetTip(button, ReplayLabels.Tip(_controller.Scene, id, full, PackagedRecording));
        _canvas.FullDetails = full;
        _timeline.FullDetails = full; _memory.FullDetails = full;
        RefreshComprehension();
    }

    private void FullDetail(string text) => Detail(text, literal: true, fullOnly: true);
}
