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
            _timeline.ReducedMotion = _memory.ReducedMotion = _settingsPanel.ReducedMotion = _canvas.ReducedMotion;
            if (_canvas.ReducedMotion) { SettleSurfaces(); StopChatMotion(); }
            SaveSetting(SettingsCatalog.LessMotion, reduced.IsChecked == true ? "on" : "off");
        };
        choices.Children.Add(reduced);
        SetDetailLevel(false);
        ApplySettings();
        return choices;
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
