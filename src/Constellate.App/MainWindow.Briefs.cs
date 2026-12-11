using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Constellate.Contracts;
using Constellate.Recorder.Hooks;

namespace Constellate.App;

/// <summary>
/// The words of Start session… when another owned session runs (8 December, the rehearsal's finding 1): before you press, what
/// starting does to an idle session, and why it cannot start while one is at work.
/// </summary>
internal static class BriefStartPresentation
{
    /// <summary>The Start a session form's line when the session that runs waits for a message: it is ended first.</summary>
    internal static string EndsIdle(OwnedStart start) =>
        "Starting this ends " + Owner(start.Session) + " idle Claude Code; " +
        (start.KeptChat ? "its chat can be resumed later." : "its chat was not kept, so that session ends, and its task can be continued.");

    /// <summary>Why Start session… cannot be pressed while the session that runs is at work, or while one starts.</summary>
    internal static string Working(string? session) => session is null
        ? "A Claude Code session is starting; you can start another when its first turn ends."
        : session + " is working; you can start another session when its turn ends.";

    /// <summary>
    /// Why Start session… cannot be pressed, as true in each state (8 December, the independent check): a turn, a message or an end
    /// request that waits to be confirmed, an end under way, a chat resuming, or a session starting.
    /// </summary>
    internal static string Waiting(OwnedStart start) => start.Session is not { } session ? Working(null) : start.Wait switch
    {
        OwnedStartWait.Retry => session + " has a message that was not confirmed: confirm it in its chat, or end that session, before you start another.",
        OwnedStartWait.EndUnconfirmed => session + "’s end request was not confirmed: confirm it in its Inspector before you start another session.",
        OwnedStartWait.Ending => session + " is ending; you can start another session once its Claude Code has exited.",
        OwnedStartWait.Resuming => session + "’s chat is resuming; you can start another session once Claude Code is ready for it.",
        _ => Working(session)
    };

    /// <summary>A turn runs under the Overseer's Keep going, which sends the next message as soon as it ends.</summary>
    internal static string KeepGoingRuns(string session) =>
        session + " is working, and Keep going sends it the next message when this turn ends. Revoke Keep going on the Overseer’s card, " +
        "and you can start another session then.";

    /// <summary>A turn runs while the Overseer keeps this session going under the workspace permission.</summary>
    internal static string WorkspaceOverseerRuns(string session) =>
        session + " is working, and the Overseer keeps it going under your workspace permission. Stop the Overseer for this session, " +
        "and you can start another session when this turn ends.";

    /// <summary>A start refused at the last moment because the session that ran had begun a turn: nothing was started or stopped.</summary>
    internal static string NotStartedBusy(string why) => "Claude Code was not started: " + why + " Your brief is kept.";

    private static string Owner(string? session) => session is null ? "the other session’s" : session + "’s";
}

public sealed partial class MainWindow
{
    private readonly Button _startBrief;
    private readonly TextBlock _briefWorkbenchStatus;
    private string? _briefDraft;
    // The session the draft was given to: once its start is in the ledger the draft is let go, so the form opens empty for the
    // next session; while its start is pending, or when it did not start, the draft stays (8 December, the independent check).
    private string? _briefDraftFor;
    private string? _briefStatus;
    // The session the last start was asked for: an earlier start that settles later changes neither the status nor the draft.
    private string? _latestBriefRequest;
    // Words typed in the box of a session that never started, kept for the box the Conversation shows next (8 December, item d).
    private string? _carriedDraft;
    // While the Start a session form is open: brings its line about the session that runs up to date.
    private Action? _briefFormRefresh;
    private (string SessionId, long Navigation)? _awaitedBriefSession;
    private Task _briefAction = Task.CompletedTask;

    private async void OpenBriefForm()
    {
        if (_workspace is not { CanOfferBrief: true } workspace || _actionPending || _windowClosed) return;
        LetGoStartedBriefDraft();
        var input = new TextBox { Name = "OwnedSessionBriefInput", Text = _briefDraft, AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap, MinHeight = 120, MaxLength = ContractLimits.MaxTaskBriefLength,
            PlaceholderText = "Describe the work for this checkout" };
        AutomationProperties.SetName(input, "Task brief");
        // Where the session goes: on the open task, so that what was kept for that task reaches it, or on a new task. The open
        // task is the one whose session started last and that has no outcome; continuing it is the default when there is one.
        var open = workspace.OpenTask;
        var continueTask = new RadioButton { Name = "OwnedSessionContinueTask", GroupName = "OwnedSessionPlace", IsChecked = open is not null,
            IsEnabled = open is not null, Content = open is { } task ? "Continue: " + ReplayLabels.TaskBrief(task.Brief) : "Continue: no open task" };
        AutomationProperties.SetName(continueTask, open is { } named ? "Continue the open task: " + ReplayLabels.TaskBrief(named.Brief) : "Continue: no open task");
        var newTask = new RadioButton { Name = "OwnedSessionNewTask", GroupName = "OwnedSessionPlace", Content = "New task", IsChecked = open is null };
        AutomationProperties.SetName(newTask, "New task");
        var briefLabel = Label("Task brief", 12);
        briefLabel.Name = "OwnedSessionBriefLabel";
        var placeNote = Label("", 11, Night.Secondary);
        placeNote.Name = "OwnedSessionPlaceNote";
        placeNote.TextWrapping = TextWrapping.Wrap;
        void ShowPlace()
        {
            var continuing = continueTask.IsChecked == true;
            briefLabel.Text = continuing ? "Instruction for this session" : "Task brief";
            AutomationProperties.SetName(input, briefLabel.Text);
            input.PlaceholderText = continuing ? "What this session should do on the task" : "Describe the work for this checkout";
            placeNote.Text = continuing ? "The task's brief stays as written. This session is told your instruction and is given what was kept for this task."
                : "A new task, with this brief. What was kept for another task does not reach it.";
        }
        ShowPlace();
        continueTask.IsCheckedChanged += (_, _) => ShowPlace();
        newTask.IsCheckedChanged += (_, _) => ShowPlace();
        var model = new ComboBox { Name = "OwnedSessionModel", SelectedIndex = 0, HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = workspace.UsesClaudeBitdeerRoute ? new[] { "Configured Bitdeer model" } : ["Sonnet", "Haiku"] };
        AutomationProperties.SetName(model, "Model");
        var ruleReview = new CheckBox { Name = "OwnedSessionRuleReadOnly", Content = "Review shared rules only" };
        // Without it, the session may also run the project's tests, and only them (8 December, ClaudeTestCommands).
        ToolTip.SetTip(ruleReview, "Claude can look up shared rules by key. File tools and running tests are disabled.");
        // Off unless the owner asks: only then does Claude Code keep its own session for this chat.
        var keepChat = new CheckBox { Name = "OwnedSessionKeepChat", Content = ChatResumePresentation.OptIn, IsChecked = false };
        var keepChatNote = Label(ChatResumePresentation.OptInNote, 11, Night.Secondary);
        keepChatNote.Name = "OwnedSessionKeepChatNote";
        keepChatNote.TextWrapping = TextWrapping.Wrap;
        var status = Label("", 11, Night.Secondary);
        status.TextWrapping = TextWrapping.Wrap;
        // Before you press (8 December): what starting does to the session that runs, or why it cannot start now.
        var releaseNote = Label("", 11, Night.Amber);
        releaseNote.Name = "OwnedSessionReleaseNote";
        releaseNote.TextWrapping = TextWrapping.Wrap;
        var send = new Button { Name = "ConfirmOwnedSession", Content = "Start Claude Code", IsEnabled = !string.IsNullOrWhiteSpace(input.Text) };
        void ShowRelease()
        {
            var start = workspace.BriefStart;
            releaseNote.Text = start.State switch
            {
                OwnedStartState.EndsIdle => BriefStartPresentation.EndsIdle(start),
                OwnedStartState.Working => StartWaitLine(start),
                _ => ""
            };
            releaseNote.IsVisible = releaseNote.Text.Length > 0;
            send.IsEnabled = !string.IsNullOrWhiteSpace(input.Text) && start.State != OwnedStartState.Working;
        }
        var cancel = new Button { Name = "CancelOwnedSession", Content = "Cancel" };
        var toolbar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { send, cancel } };
        var label = Label(workspace.PresenceFacts.Checkout, 11, Night.Secondary);
        label.TextWrapping = TextWrapping.Wrap;
        var pane = new StackPanel { Spacing = 9, Margin = new Thickness(26, 26, 26, 9), Children =
        {
            Label("Start a session", 22), Label("Claude Code · " + workspace.ConfiguredWorkspaceName, 14), label,
            Label("Where the session goes", 12), continueTask, newTask, placeNote,
            Label("Model", 12), model, ruleReview, keepChat, keepChatNote, briefLabel, input, status, releaseNote
        } };
        // Send and Cancel stay in sight below what scrolls: on a 1920 x 1080 Mac screen at scale 1 they were cut off at the bottom
        // edge (11 December 2026). The form is no taller than the screen's working area.
        toolbar.Margin = new Thickness(26, 9, 26, 22);
        DockPanel.SetDock(toolbar, Dock.Bottom);
        var dialog = new Window { Name = "OwnedSessionForm", Title = "Start a session", Width = 540, Height = 700,
            CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new DockPanel { LastChildFill = true, Children = { toolbar, new ScrollViewer { Content = pane } } } };
        dialog.Opened += (_, _) =>
        {
            if (dialog.Screens.ScreenFromWindow(dialog) is not { } screen || screen.Scaling <= 0) return;
            var fits = screen.WorkingArea.Height / screen.Scaling - 40;
            if (fits >= 320 && dialog.Height > fits) dialog.Height = fits;
        };
        OwnedBriefRequest? submitted = null;
        // Words typed here are the owner's new draft, given to no session yet.
        input.TextChanged += (_, _) => { _briefDraft = input.Text; _briefDraftFor = null; ShowRelease(); };
        ShowRelease();
        _briefFormRefresh = ShowRelease;
        dialog.Closed += (_, _) => { if (_briefFormRefresh == ShowRelease) _briefFormRefresh = null; };
        dialog.Opened += (_, _) => input.Focus(NavigationMethod.Tab);
        dialog.KeyDown += (_, key) => { if (key.Key == Key.Escape) { key.Handled = true; dialog.Close(); } };
        cancel.Click += (_, _) => dialog.Close();
        send.Click += (_, _) =>
        {
            ShowRelease();
            if (_windowClosed || _actionPending || string.IsNullOrWhiteSpace(input.Text)) return;
            if (!workspace.CanOfferBrief)
            {
                if (workspace.BriefStart.State != OwnedStartState.Working) status.Text = "A session cannot start here now.";
                return;
            }
            var continuing = continueTask.IsChecked == true ? open?.Id : null;
            if (continueTask.IsChecked == true && (continuing is null || workspace.OpenTask?.Id != continuing))
            {
                status.Text = "The open task has changed. Close this form and start the session again.";
                return;
            }
            try { submitted = workspace.CaptureBrief(input.Text, model.SelectedIndex == 1 ? ClaudeBriefModel.Haiku : ClaudeBriefModel.Sonnet,
                ruleReview.IsChecked == true, keepChat.IsChecked == true, continuing); }
            catch (MindStoreException) { status.Text = continuing is null ? "Enter a valid task brief." : "Enter a valid instruction."; return; }
            dialog.Close();
        };
        FitDialog(dialog);
        await dialog.ShowDialog(this);
        if (_windowClosed) return;
        if (submitted is not { } request)
        {
            _startBrief.Focus(NavigationMethod.Tab);
            return;
        }
        BeginBrief(workspace, request);
    }

    /// <summary>The form's brief was taken: the window follows the session being started, and the draft waits for its start.</summary>
    private void BeginBrief(LiveWorkspaceSession workspace, OwnedBriefRequest request)
    {
        _latestBriefRequest = request.Task.SessionId;
        _briefDraftFor = request.Task.SessionId;
        _briefStatus = request.Task.Continues ? "Saving this session's instruction and starting Claude Code…" : "Saving the brief and starting Claude Code…";
        // The Conversation follows the session being started: its brief at once, and what it waits for (8 December, finding 11).
        _conversationSession = request.Task.SessionId;
        _chooseConversation = false;
        _conversationSelectedRow = null;
        _controller.SetView(ReplayView.Timeline);
        _views[ReplayView.Timeline].Focus(NavigationMethod.Tab);
        _awaitedBriefSession = (request.Task.SessionId, _controller.NavigationVersion);
        _briefAction = PresentBriefAsync(workspace, request);
        Refresh(this, EventArgs.Empty);
    }

    /// <param name="chatFrom">The session whose message box started this one, when it did: its words go back to that box if the
    /// session never starts.</param>
    private async Task PresentBriefAsync(LiveWorkspaceSession workspace, OwnedBriefRequest request, string? chatFrom = null)
    {
        ClaudeBriefResult? facts = null;
        var notStarted = false;
        OwnedProcessBusyException? busy = null;
        try { facts = (await workspace.StartBriefAsync(request, _windowLifetime.Token).ConfigureAwait(false)).Facts; }
        catch (OwnedProcessNotStartedException) { notStarted = true; }
        // The session that ran began a turn before this start: nothing was started, saved or stopped (8 December).
        catch (OwnedProcessBusyException error) { busy = error; notStarted = true; }
        catch (Exception error) when (error is not OutOfMemoryException) { /* The retained history carries the observed start and exit. */ }
        if (!Volatile.Read(ref _windowClosed)) Dispatcher.UIThread.Post(() =>
        {
            if (_windowClosed) return;
            var neverStarted = !_controller.Scene.Sessions.ContainsKey(request.Task.SessionId);
            if (chatFrom is not null) ChatStartSettled(request.Task.SessionId, notStarted);
            // A session that never started is not left chosen in the Conversation: it shows the newest live one again.
            else if (_conversationSession == request.Task.SessionId && neverStarted && _controller.FollowingLive) _conversationSession = null;
            // Words typed in its box while it was starting go to the box the Conversation shows now (8 December, item d).
            if (neverStarted && _followUpDrafts.Remove(request.Task.SessionId, out var typed) && !string.IsNullOrWhiteSpace(typed))
                CarryDraft(typed, chatFrom is null);
            // A brief whose session never started stays the owner's draft, for the form to open with.
            if (neverStarted && facts?.StartRecorded != true && _briefDraftFor == request.Task.SessionId) _briefDraftFor = null;
            // A start that settles after a later one was asked for leaves the later one's status and brief alone.
            if (_latestBriefRequest is { } latest && latest != request.Task.SessionId)
            {
                Refresh(this, EventArgs.Empty);
                return;
            }
            _briefStatus = facts switch
            {
                null when busy is not null => BriefStartPresentation.NotStartedBusy(StartWaitLine(busy.Start)),
                null when notStarted => "Claude Code was not started.",
                null => "Session start or exit is unconfirmed. Check Timeline for recorded evidence.",
                { CleanupConfirmed: false } => "Claude Code cleanup is unconfirmed.",
                { StartRecorded: false } => request.Task.Continues ? "Instruction saved. Session start is unconfirmed." : "Brief saved. Session start is unconfirmed.",
                { SessionLeftOpen: true } => "Claude Code process exited. The chat is kept.",
                { EndRecorded: true, ExitCode: { } exit } => $"Claude Code process exited with code {exit}.",
                { EndRecorded: true } => "Claude Code process exited.",
                _ => "Claude Code started. Process exit is unconfirmed."
            };
            if (facts?.FileCaptureUnconfirmed == true) _briefStatus += " File evidence is incomplete.";
            if (facts?.ToolDenialsReported is > 0) _briefStatus += " Claude Code reported denied tool requests.";
            if (facts?.TestsOff == true) _briefStatus += " " + ChatBoxPresentation.TestsOff;
            // Only the draft given to this session: words typed in the form since then are the owner's next brief.
            if (facts?.StartRecorded == true && _briefDraftFor == request.Task.SessionId) (_briefDraft, _briefDraftFor) = (null, null);
            Refresh(this, EventArgs.Empty);
        });
    }

    /// <summary>
    /// Lets the form's draft go once the session it was given to is in the ledger (8 December, the independent check): before, it
    /// was let go only when that session's process ended, so with Start session… offered while a session idles, the form opened
    /// with the last session's brief, ready to start it again. A start that is pending, or that did not happen, keeps the draft.
    /// </summary>
    private void LetGoStartedBriefDraft()
    {
        if (_briefDraftFor is { } requested && _controller.Scene.Sessions.ContainsKey(requested)) (_briefDraft, _briefDraftFor) = (null, null);
    }

    /// <summary>
    /// The line beside Start session… while it waits (8 December, the independent check): what the session that runs is doing, and,
    /// while the Overseer keeps it going, which a new turn follows at once, that taking the Overseer's permission back frees it.
    /// </summary>
    private string StartWaitLine(OwnedStart start)
    {
        if (start is { Wait: OwnedStartWait.Turn, SessionId: { } id, Session: { } name })
        {
            if (_overseerPlanGrant is { } grant && grant.Session == id && SentUnder(grant) < grant.Cap)
                return BriefStartPresentation.KeepGoingRuns(name);
            if (WorkspaceGrantInForce() is { } standing && !_controller.Scene.OverseerStopped(id, standing.Source) &&
                _workspaceRuns.GetValueOrDefault((id, standing.Source)) is { Ended: null } && SentUnderGrant(id, standing.Source) > 0 &&
                SentByOverseer(id) < CapOf(standing))
                return BriefStartPresentation.WorkspaceOverseerRuns(name);
        }
        return BriefStartPresentation.Waiting(start);
    }

    private void OnOwnedBriefActivityChanged()
    {
        if (!Volatile.Read(ref _windowClosed)) Dispatcher.UIThread.Post(() =>
        {
            if (!_windowClosed) Refresh(this, EventArgs.Empty);
        });
    }

    private void RefreshOwnedBrief(ReplayScene scene)
    {
        _startBrief.IsVisible = _workspace?.SupportsBriefs == true && !BrowsingArchive &&
            _controller.View is ReplayView.Workspace or ReplayView.Timeline;
        LetGoStartedBriefDraft();
        // Enabled whenever no turn runs (8 December): an idle session is ended first, and the form says so before you press.
        var start = _workspace?.BriefStart;
        _startBrief.IsEnabled = !_actionPending && start?.State is OwnedStartState.Ready or OwnedStartState.EndsIdle;
        var live = _workspace?.OwnedBriefLiveStatus;
        // While it cannot be pressed, the line near the button says why.
        var why = start is { State: OwnedStartState.Working } working && (working.Session is not null || live is null)
            ? StartWaitLine(working) : null;
        ToolTip.SetTip(_startBrief, why);
        _briefWorkbenchStatus.IsVisible = _startBrief.IsVisible && !_controller.IsReplay && (why is not null || _briefStatus is not null);
        _briefWorkbenchStatus.Text = why ?? live ?? _briefStatus;
        _briefFormRefresh?.Invoke();
        if (_awaitedBriefSession is not { } awaited) return;
        if (awaited.Navigation != _controller.NavigationVersion || !_controller.FollowingLive ||
            _controller.HarnessFilter is { } harness && harness != HarnessId.ClaudeCode)
        { _awaitedBriefSession = null; return; }
        if (scene.Sessions.GetValueOrDefault(awaited.SessionId) is not { } session) return;
        _awaitedBriefSession = null;
        Dispatcher.UIThread.Post(() =>
        {
            if (_windowClosed || awaited.Navigation != _controller.NavigationVersion || !_controller.FollowingLive) return;
            if (!_briefAction.IsCompleted) _briefStatus = "Claude Code started. Follow its session in Timeline.";
            RevealInspector();
            // With the Conversation showing, it stays, on the new session (the tab you are on decides, 7 December); otherwise the
            // Inspector opens on it, as before.
            _controller.Select(session.Id, _controller.Tab == InspectorTab.Conversation && _conversationSession == session.Id
                ? InspectorTab.Conversation : InspectorTab.Inspector);
        });
    }

    private void RenderOwnedBriefDetails()
    {
        var scene = _controller.Scene;
        var nothingSelected = _controller.View == ReplayView.Timeline && (_controller.Selection is null || !scene.Sessions.ContainsKey(_controller.Selection)) &&
            (_controller.LedgerSelection is not { } selected || !scene.TaskBriefs.ContainsKey(selected));
        if (nothingSelected && scene.TaskBriefs.LastOrDefault() is { Key: { } task, Value: { } brief } && !scene.Sessions.Values.Any(session => session.Task == task))
        {
            Section("TASK BRIEF");
            Detail(brief, name: "UnstartedTaskBrief");
            Detail("Brief saved. Session start not reported.");
            OpenTaskMemoryAction(task);
            RenderTaskCompletion(task);
        }
        // A session requested on the open task whose start has not been recorded: the owner's words are, the start is not.
        if (nothingSelected && scene.TaskContinuations.LastOrDefault() is { Key: { } requested, Value: { } continued } &&
            !scene.Sessions.ContainsKey(requested) && scene.TaskBriefs.TryGetValue(continued.Task, out var continuedBrief))
        {
            Section("INSTRUCTION FOR THIS SESSION");
            Detail(continued.Instruction, name: "UnstartedSessionInstruction");
            Detail("Continues “" + ReplayLabels.TaskBrief(continuedBrief) + "”. Instruction saved. Session start not reported.");
        }
    }

    private void RenderTaskRequest(string task, string brief)
    {
        DetailTitle("Task request");
        FullDetail(task);
        var created = _controller.Document.ProjectedEvents.TakeWhile(item => item.Seq <= _controller.Scene.Seq)
            .FirstOrDefault(item => item.Kind == SceneKind.TaskCreated && item.Payload.GetProperty("Task").GetProperty("id").GetString() == task);
        if (created is not null) Detail("Recorded " + ReplayTime.Format(created.At, seconds: true));
        Detail(brief, name: "RecordedTaskBrief");
        var sessions = _controller.Scene.Sessions.Values.Where(session => session.Task == task &&
            (_controller.HarnessFilter is null || session.Harness == _controller.HarnessFilter)).ToArray();
        if (sessions.Length == 0) Detail("No session shown for this task at the selected time and harness filter.");
        foreach (var session in sessions)
            Link(HarnessPresentation.Name(session.Harness) + " · " + ReplayTime.Format(session.Started, seconds: true), session.Id);
        RenderTaskCompletion(task);
        if (_controller.View != ReplayView.Memory) OpenTaskMemoryAction(task);
    }

    private void OpenTaskMemoryAction(string task)
    {
        var open = ActionButton("Explore task in Memory", () =>
        {
            if (!_controller.Scene.TaskBriefs.ContainsKey(task)) return;
            _memory.ChooseRecordedTask(task);
            _controller.Select(task, InspectorTab.Inspector);
            _controller.SetView(ReplayView.Memory);
            _views[ReplayView.Memory].Focus(NavigationMethod.Tab);
        });
        open.Name = "OpenTaskInMemory";
        _details.Children.Add(open);
    }
}
