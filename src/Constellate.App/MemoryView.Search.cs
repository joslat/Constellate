using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Constellate.Memory;
using Constellate.Mind.Host;

namespace Constellate.App;

public sealed partial class MemoryView
{
    private readonly TextBox askInput = new() { Name = "AskMemoryInput", PlaceholderText = "Ask the mind · recorded workspace turns" };
    private readonly Button askButton = new() { Name = "AskMemory", Content = "Ask" };
    private readonly Button retryButton = new() { Name = "RetryMemoryIndex", Content = "Retry indexing" };
    private readonly TextBlock searchStatus = Text("Search is off for this workspace.", 11, Night.Muted);
    private readonly StackPanel searchResults = new() { Spacing = 9 };
    private readonly TextBlock askedQuestion = Text("", 11, Night.Secondary);
    private MemorySearchSnapshot? searchSnapshot;
    private HostMemoryStatus? indexStatus;
    private bool searchAllowed;
    private bool actionPending;
    internal event Action<string>? AskRequested;
    internal event Action? RetryRequested;

    private Control CreateSearch()
    {
        var panel = new StackPanel { Name = "MemorySearchPanel", Spacing = 7, Margin = new Thickness(0,12,0,0) };
        var entry = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), ColumnSpacing = 7 };
        entry.Children.Add(askInput); Grid.SetColumn(askButton, 1); entry.Children.Add(askButton);
        Grid.SetColumn(retryButton, 2); entry.Children.Add(retryButton); panel.Children.Add(entry);
        askButton.Click += (_, _) => { if (IsWorkspaceScope && askButton.IsEnabled) AskRequested?.Invoke(askInput.Text ?? ""); };
        askInput.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && IsWorkspaceScope && askButton.IsEnabled) { e.Handled = true; AskRequested?.Invoke(askInput.Text ?? ""); }
        };
        askInput.PropertyChanged += (_, e) => { if (e.Property == TextBox.TextProperty) EnableSearchActions(); };
        retryButton.Click += (_, _) => { if (IsWorkspaceScope && retryButton.IsEnabled) RetryRequested?.Invoke(); };
        searchStatus.Name = "MemorySearchStatus"; panel.Children.Add(searchStatus);
        askedQuestion.Name = "MemoryAskedQuestion"; panel.Children.Add(askedQuestion);
        panel.Children.Add(new ScrollViewer { Name = "MemorySearchResults", Content = searchResults, MaxHeight = 210,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled });
        return panel;
    }

    internal void SetSearch(MemorySearchSnapshot? snapshot, HostMemoryStatus? index, bool allowed, bool pending)
    { searchSnapshot = snapshot; indexStatus = index; searchAllowed = allowed; actionPending = pending; }

    private void EnableSearchActions()
    {
        var pending = actionPending || searchSnapshot?.State == MemorySearchState.Pending;
        var allowed = IsWorkspaceScope && searchAllowed;
        askInput.IsEnabled = allowed;
        askButton.IsEnabled = allowed && !pending && !string.IsNullOrWhiteSpace(askInput.Text);
        retryButton.IsEnabled = allowed && !pending && indexStatus?.Failure is not
            (MemoryFailure.RebuildRequired or MemoryFailure.InvalidSource or MemoryFailure.Conflict);
    }

    private void RefreshSearch()
    {
        EnableSearchActions(); searchResults.Children.Clear(); askedQuestion.IsVisible = false;
        if (!searchAllowed)
        {
            searchStatus.Text = controller.IsReplay ? "Recorded-turn search is unavailable at this clock position."
                : !controller.FeedAvailable ? "Ledger connection unavailable; search is paused."
                : "Search is off or unavailable in this connection.";
            return;
        }
        var snapshot = searchSnapshot!;
        searchStatus.Text = snapshot.State switch
        {
            MemorySearchState.Pending => "Searching recorded turns…",
            MemorySearchState.Completed when snapshot.Matches?.Count == 0 => "No recorded turns matched this question.",
            MemorySearchState.Completed => "Recorded-turn results · workspace scope",
            MemorySearchState.Waiting => "The index or ledger is catching up. Ask again when it is ready.",
            MemorySearchState.Unavailable when snapshot.Failure is MemoryFailure.RebuildRequired or MemoryFailure.InvalidSource or MemoryFailure.Conflict
                => "Search needs repair. Reopen after the recorded index is repaired.",
            MemorySearchState.Unavailable => "Search is unavailable. Your question is kept.",
            MemorySearchState.Cancelled => "Search interrupted. Your question is kept.",
            _ when indexStatus?.State == HostMemoryState.Failed => "Indexing is unavailable; recorded ledger items remain available.",
            _ => "Ask about a recorded turn in this workspace."
        };
        if (snapshot.QueryStatus is { } status)
            searchStatus.Text += " · indexed through event " + status.IndexedThrough +
                (status.ObservedAt is { } at ? " · observed " + at.ToString("HH:mm:ss zzz") : "");
        if (snapshot.State != MemorySearchState.Completed || snapshot.Matches is null) return;
        askedQuestion.Text = "Asked: " + snapshot.Question; askedQuestion.IsVisible = true;
        var hidden = 0;
        foreach (var hit in snapshot.Matches)
        {
            var source = MemorySearchPresentation.Resolve(controller.Document, controller.Scene.Seq, hit.Source);
            if (source is null)
            { searchResults.Children.Add(Text("Recorded source is waiting for the loaded ledger.", 11, Night.Muted)); continue; }
            if (controller.HarnessFilter is { } filter &&
                MemorySearchPresentation.SessionHarness(controller.Scene, source) is { } sourceHarness && sourceHarness != filter)
            { hidden++; continue; }
            var body = new StackPanel { Spacing = 5 };
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            var inspect = new Button { Content = "Show source", Name = "ShowMemorySource" };
            inspect.Click += (_, _) => controller.SelectRecordedTurn(source); buttons.Children.Add(inspect);
            var moment = new Button { Content = "Show recorded moment", Name = "ShowMemoryMoment" };
            moment.Click += (_, _) => { controller.SelectRecordedTurn(source); controller.SetView(ReplayView.Timeline); controller.Seek(source.Sequence); };
            buttons.Children.Add(moment); body.Children.Add(buttons);
            body.Children.Add(new SelectableTextBlock { Text = source.Text, FontSize = 13, Foreground = Night.Text,
                TextWrapping = TextWrapping.Wrap, Name = "MemorySourceWords" });
            body.Children.Add(Text("Author: " + source.Author + " · " + source.InteractionAt.ToString("O") +
                " · " + source.How + " · session " + (source.Session ?? "not reported"), 10, Night.Secondary));
            body.Children.Add(Text(source.InteractionId + " · event " + source.Sequence + " · " + source.SourceId, 10, Night.Muted, true));
            searchResults.Children.Add(new Border { Child = body, Background = Night.Panel, BorderBrush = Night.Strong,
                BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(12) });
        }
        if (hidden > 0)
            searchStatus.Text += $" · {hidden} hidden by the harness filter";
    }
}
