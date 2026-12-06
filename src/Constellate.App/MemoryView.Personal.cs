using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Constellate.App;

/// <summary>
/// The Personal scope and the one control that promotes. The scope shows what the home store holds: the owner's personal
/// rules with their instances, and the workspaces this home has seen. It is not the workspace ledger and does not move
/// with the clock. The window supplies the state and performs every act; this view only asks.
/// </summary>
public sealed partial class MemoryView
{
    private PersonalMindState personal = PersonalMindState.Recording;
    private HomeSnapshot? presentedPersonal;
    private string? keepPersonalTarget;
    private readonly StackPanel personalPanel = new() { Name = "PersonalMindPanel", Spacing = 6, IsVisible = false };
    private readonly TextBlock personalProvenance = new() { Name = "PersonalMindProvenance", FontSize = 12, Foreground = Night.Text,
        TextWrapping = TextWrapping.Wrap, IsVisible = false };
    private readonly TextBlock personalStatus = new() { Name = "PersonalMindStatus", FontSize = 12, Foreground = Night.Secondary,
        TextWrapping = TextWrapping.Wrap, IsVisible = false };
    private readonly TextBlock personalNotice = new() { Name = "PersonalMindNotice", FontSize = 11, Foreground = Night.Text,
        TextWrapping = TextWrapping.Wrap, IsVisible = false };
    private readonly TextBlock personalLimits = new() { Name = "PersonalMindNotInThisVersion", FontSize = 11, Foreground = Night.Muted,
        TextWrapping = TextWrapping.Wrap, Text = PersonalMindWords.NotInThisVersion };
    private readonly TextBlock personalRecords = new() { Name = "PersonalMindRecordsWorkspaces", FontSize = 11, Foreground = Night.Secondary,
        TextWrapping = TextWrapping.Wrap, Text = PersonalMindWords.RecordsWorkspaces };
    private readonly Button personalReadAgain = new() { Name = "PersonalMindReadAgain", Content = PersonalMindWords.ReadAgain, FontSize = 11,
        VerticalAlignment = VerticalAlignment.Top };
    private readonly Button keepPersonal = new() { Name = "KeepPersonalRule", Content = PersonalMindWords.Keep, IsVisible = false, FontSize = 12 };
    private readonly TextBlock keepPersonalLine = new() { Name = "KeepPersonalRuleLine", FontSize = 11, Foreground = Night.Secondary,
        TextWrapping = TextWrapping.Wrap, IsVisible = false };

    /// <summary>Raised when the Personal scope is shown and the home store has not been read for this window.</summary>
    internal event Action? PersonalReadRequested;
    /// <summary>Raised when the owner presses "Keep as a personal rule…" for the selected rule's current revision.</summary>
    internal event Action<string>? KeepPersonalRequested;
    /// <summary>Raised when the owner presses "Remove…" on a personal rule.</summary>
    internal event Action<PersonalItem>? RemovePersonalRequested;

    internal bool IsPersonalScope => memoryScope == MemoryScope.Personal;
    /// <summary>True when the Personal scope shows a home store, so the page around the view is not describing the workspace ledger.</summary>
    internal bool ShowsPersonalMind => IsPersonalScope && personal.Availability == PersonalAvailability.Home;

    internal void SetPersonalMind(PersonalMindState state) => personal = state;

    private Control CreatePersonalPanel()
    {
        AutomationProperties.SetName(personalProvenance, "Personal mind provenance");
        AutomationProperties.SetName(personalReadAgain, "Read the home store again");
        personalReadAgain.Click += (_, _) =>
        {
            if (!ShowsPersonalMind || !personalReadAgain.IsEnabled) return;
            PersonalReadRequested?.Invoke();
            Refresh();
        };
        var first = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 10, Children = { personalProvenance, personalReadAgain } };
        Grid.SetColumn(personalReadAgain, 1);
        personalPanel.Children.Add(first);
        personalPanel.Children.Add(personalStatus);
        personalPanel.Children.Add(personalNotice);
        personalPanel.Children.Add(personalRecords);
        personalPanel.Children.Add(personalLimits);
        return personalPanel;
    }

    /// <summary>Places the promotion control and its line beside the retention control of the Workspace rule browser.</summary>
    private void AddPersonalPromotion(Grid filters)
    {
        filters.ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto,Auto");
        filters.RowDefinitions = new RowDefinitions("Auto,Auto,Auto");
        ToolTip.SetTip(keepPersonal, PersonalMindWords.KeepTip);
        keepPersonal.Click += (_, _) =>
        {
            if (IsWorkspaceList && keepPersonal.IsEnabled && keepPersonalTarget is { } revision) KeepPersonalRequested?.Invoke(revision);
        };
        Grid.SetColumn(keepPersonal, 3); filters.Children.Add(keepPersonal);
        Grid.SetRow(keepPersonalLine, 2); Grid.SetColumnSpan(keepPersonalLine, 4); filters.Children.Add(keepPersonalLine);
    }

    /// <summary>The control is offered only in a live workspace with a home store, for the selected rule's current revision
    /// when it is approved and its words are the owner's own. Otherwise it is absent and a short line says why. In a
    /// recording, and in a workspace opened without a home store, that line is shown at Full detail. When the home
    /// folder was found unusable, the control stands disabled beside the sentence that says why, at every detail.</summary>
    private void PresentPersonalPromotion(MemoryDecision? decision)
    {
        keepPersonalTarget = null;
        string? line = null;
        var offer = false; var fullDetailOnly = false; var unusable = false;
        if (decision is not null && IsWorkspaceList)
        {
            if (personal.Availability == PersonalAvailability.Recording) { line = PersonalMindWords.RecordingReason; fullDetailOnly = true; }
            else if (personal.Availability == PersonalAvailability.NoHome) { line = PersonalMindWords.NoHomeReason; fullDetailOnly = true; }
            else if (personal.Availability == PersonalAvailability.Unusable) { line = personal.Reason; unusable = true; }
            else if (!personal.Live) line = PersonalMindWords.NotLiveReason;
            else if (LiveWorkspaceSession.PersonalIneligibility(controller.Scene, decision.Head) is { } reason) line = reason;
            else
            {
                offer = true;
                keepPersonalTarget = decision.Head!.Id;
                line = personal.KeepNotice is { } notice && notice.Revision == decision.Head.Id ? notice.Text : null;
            }
        }
        var enabled = offer && !personal.Busy;
        if (!enabled && keepPersonal.IsFocused && controller.View == ReplayView.Memory) showReplacedControl.Focus(NavigationMethod.Tab);
        keepPersonal.IsVisible = offer || unusable;
        keepPersonal.IsEnabled = enabled;
        keepPersonalLine.Text = line;
        ToolTip.SetTip(keepPersonalLine, unusable && personal.Root is { } given ? PersonalMindWords.GivenFolderTip(given) : null);
        keepPersonalLine.Foreground = offer ? Night.Text : Night.Secondary;
        if (line is not null && fullDetailOnly) DetailLayout(keepPersonalLine, true);
        else keepPersonalLine.IsVisible = line is not null;
    }

    /// <summary>The lines above the Personal scope, in every layout: what this is and where it is kept, its state, and
    /// what this version does not do. Asks the window to read the home store the first time the scope is shown.</summary>
    private void PresentPersonalPanel()
    {
        personalPanel.IsVisible = ShowsPersonalMind;
        if (!ShowsPersonalMind) return;
        if (personal is { Snapshot: null, Loading: false, Failure: null }) PersonalReadRequested?.Invoke();
        var snapshot = personal.Snapshot;
        // Counts are written only for a store that answered. A missing or empty folder is said in words, not as zeros.
        var answered = snapshot is { Exists: true };
        personalProvenance.IsVisible = answered;
        personalProvenance.Text = answered ? PersonalMindWords.Provenance(snapshot!) : null;
        ToolTip.SetTip(personalProvenance, answered ? PersonalMindWords.FolderTip(snapshot!.Root) : null);
        var status = personal.Loading && snapshot is null ? PersonalMindWords.Reading
            : personal.Failure is { } failure ? failure
            : snapshot is { Exists: false } ? PersonalMindWords.NoStore(snapshot)
            : snapshot is { Items.Count: 0 } ? PersonalMindWords.Empty + " " + PersonalMindWords.HowToKeep : null;
        ToolTip.SetTip(personalStatus, snapshot is { Exists: false } && personal.Failure is null ? PersonalMindWords.FolderTip(snapshot.Root) : null);
        if (personal.WorkspaceRecorded == false) status = (status is null ? "" : status + " ") + PersonalMindWords.WorkspaceNotRecorded;
        personalStatus.Text = status; personalStatus.IsVisible = status is not null;
        personalNotice.Text = personal.Notice; personalNotice.IsVisible = personal.Notice is not null;
        personalReadAgain.IsEnabled = !personal.Loading && !personal.Busy;
    }

    private string PersonalGraphEmptyText() => personal.Availability switch
    {
        PersonalAvailability.Recording => PersonalMindWords.NotInRecordingGraph,
        PersonalAvailability.NoHome => PersonalMindWords.NoHomeGraph,
        PersonalAvailability.Unusable => personal.Reason ?? PersonalMindWords.NoHomeGraph,
        _ => personal.Snapshot is { Exists: false } ? PersonalMindWords.NoStoreGraph
            : personal.Snapshot is not null ? PersonalMindWords.Empty : personal.Failure ?? PersonalMindWords.Reading
    };

    /// <summary>The Personal scope's list: each personal rule with its instances, then the workspaces this home has seen.</summary>
    private void RenderPersonalScope(Control? focusedControl)
    {
        scopeTarget.IsVisible = false;
        if (personal.Availability != PersonalAvailability.Home)
        {
            content.Children.Add(Text(PersonalMindWords.Unavailable, 14, Night.Text));
            var why = Text(personal.Availability switch
            {
                PersonalAvailability.Recording => PersonalMindWords.NotInRecording,
                PersonalAvailability.Unusable => personal.Reason ?? PersonalMindWords.NoHome,
                _ => PersonalMindWords.NoHome
            }, 12, Night.Secondary);
            why.Name = "PersonalMindUnavailableReason";
            if (personal is { Availability: PersonalAvailability.Unusable, Root: { } given }) ToolTip.SetTip(why, PersonalMindWords.GivenFolderTip(given));
            content.Children.Add(why);
            return;
        }
        // A folder with no store has nothing to list: the line above says so, and no heading stands over nothing.
        if (personal.Snapshot is not { Exists: true } snapshot) return;
        var focusedItem = focusedControl is Button { Name: "RemovePersonalRule", Tag: PersonalItem focused } ? focused.Id : null;
        Button? replacement = null;
        if (snapshot.Items.Count > 0) content.Children.Add(Text(PersonalMindWords.RulesHeading, 11, Night.Muted));
        foreach (var item in snapshot.Items)
        {
            var card = new StackPanel { Spacing = 6 };
            var words = new SelectableTextBlock { Name = "PersonalRuleWords", Text = item.Words, Foreground = Night.Text, FontSize = 13,
                TextWrapping = TextWrapping.Wrap };
            AutomationProperties.SetName(words, "Personal rule, word for word");
            card.Children.Add(words);
            foreach (var instance in item.Instances.Reverse())
            {
                var from = Text(PersonalMindWords.From(instance), 11, Night.Secondary);
                from.Name = "PersonalRuleInstance";
                card.Children.Add(from);
                if (!string.Equals(instance.Words, item.Words, StringComparison.Ordinal))
                    card.Children.Add(new SelectableTextBlock { Name = "PersonalRuleEarlierWords", Text = "Earlier words · " + instance.Words,
                        Foreground = Night.Secondary, FontSize = 12, TextWrapping = TextWrapping.Wrap });
            }
            AddPersonalGiven(card, item);
            var remove = new Button { Name = "RemovePersonalRule", Content = PersonalMindWords.Remove, Tag = item, FontSize = 11,
                IsEnabled = !personal.Busy, HorizontalAlignment = HorizontalAlignment.Left };
            ToolTip.SetTip(remove, PersonalMindWords.RemoveTip);
            remove.Click += (_, _) => { if (ShowsPersonalMind && !personal.Busy) RemovePersonalRequested?.Invoke(item); };
            card.Children.Add(remove);
            if (item.Id == focusedItem) replacement = remove;
            content.Children.Add(new Border { Name = "PersonalRule", Child = card, Background = Night.Panel, BorderBrush = Night.Strong,
                BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(12) });
        }
        var heading = Text(PersonalMindWords.WorkspacesHeading, 15, Night.Text);
        heading.Name = "HomeWorkspacesHeading";
        content.Children.Add(heading);
        if (snapshot.Workspaces.Count == 0) content.Children.Add(Text(PersonalMindWords.NoWorkspaces, 12, Night.Secondary));
        foreach (var workspace in snapshot.Workspaces)
        {
            var row = Text(PersonalMindWords.Workspace(workspace), 12, Night.Secondary);
            row.Name = "HomeWorkspace";
            if (workspace.Path is { } folder) ToolTip.SetTip(row, PersonalMindWords.StoredFolderTip(folder));
            content.Children.Add(row);
        }
        var focus = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement();
        if (controller.View == ReplayView.Memory && focusedItem is not null && focus is null or TopLevel)
            (replacement ?? (Control)scopeChoice).Focus(NavigationMethod.Tab);
    }
}
