using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Automation;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Constellate.Contracts;

namespace Constellate.App;

/// <summary>
/// Who wrote a line of the chat, which sets its side, its tint and its size: the agent on the left; you, and the Overseer that
/// speaks on your behalf, on the right. What is not words (tool calls, files, checks, the resume marker) is a centred row between.
/// </summary>
internal enum ChatVoice { Agent, AgentWorking, You, Overseer, OverseerSuggestion }

public sealed partial class MainWindow
{
    private string? _conversationSession;
    private bool _chooseConversation;
    private long? _conversationClock;
    private long _conversationNavigation;
    private (SceneKind Kind, string Id)? _conversationSelectedRow;
    private Border _conversationFoot = null!;
    private readonly TextBox _conversationInput = new()
    {
        Name = "OwnedFollowUpInput", PlaceholderText = "Message this session", AcceptsReturn = true,
        MinHeight = 58, MaxHeight = 138, MaxLength = ContractLimits.MaxTaskBriefLength, TextWrapping = TextWrapping.Wrap
    };
    private readonly Button _conversationSend = new() { Name = "SendOwnedFollowUp", Content = "Send", HorizontalAlignment = HorizontalAlignment.Right };
    private readonly TextBlock _conversationStatus = new() { Name = "ConversationStatus", FontSize = 11, Foreground = Night.Secondary, TextWrapping = TextWrapping.Wrap };

    private Border BuildConversationComposer()
    {
        AutomationProperties.SetName(_conversationInput, "Message this session");
        _conversationInput.TextChanged += (_, _) =>
        {
            if (_conversationSession is { } id) _followUpDrafts[id] = _conversationInput.Text ?? "";
            RefreshConversationSend();
        };
        _conversationInput.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.None && _conversationSend.IsEnabled)
            {
                e.Handled = true;
                SendConversationMessage();
            }
        };
        _conversationSend.Click += (_, _) => SendConversationMessage();
        return Surface(new StackPanel { Margin = new Thickness(16,10), Spacing = 8, Children =
            { BuildConversationAlert(), _conversationInput, _conversationStatus, _conversationSend } }, Night.Panel, new Thickness(0,1,0,0));
    }

    /// <summary>
    /// Opens the session's Conversation: at its top, or, given a row (the turn selected in the Timeline, the Workspace, Memory
    /// or the Inspector), with that row marked selected and scrolled into view.
    /// </summary>
    private void OpenConversation(SessionNode session, (SceneKind Kind, string Id)? at = null)
    {
        _conversationSession = session.Id;
        _chooseConversation = false;
        _conversationSelectedRow = null;
        RevealInspector();
        _detailsScroll.Transitions = null;
        _detailsScroll.Offset = default;
        if (at is { } row) _controller.OpenConversationAt(session.Id, row);
        else
        {
            _controller.SetTab(InspectorTab.Conversation);
            _detailsScroll.Offset = default;
        }
        _tabs[InspectorTab.Conversation].Focus(NavigationMethod.Tab);
    }

    private void RenderConversation()
    {
        if (_controller.View == ReplayView.Presence) Section("PRESENCE · READ-ONLY");
        // A clicked item with no row in this chat: the chat stays where it is and says so, quietly, at its top (7 December).
        if (_controller.ConversationMissing is { } missing)
        {
            Detail("No row in this chat for " + TraceLabel(missing) + "; it is in the Inspector", name: "ConversationNoRow");
            var line = (TextBlock)_details.Children[^1];
            line.FontSize = 11;
            line.Foreground = Night.Muted;
        }
        var scene = _controller.Scene;
        var jump = _controller.ConversationSelection is { } selection && selection.Navigation == _controller.NavigationVersion &&
            selection.Navigation != _conversationNavigation;
        if (jump && _controller.ConversationSelection is { } target)
        {
            _conversationNavigation = target.Navigation;
            _conversationSession = target.Session;
            _conversationSelectedRow = target.Row;
            _chooseConversation = false;
            // A row reached by a click is outlined and glows when the chat gets there.
            _chatGlowOnArrival = true;
            _chatOutlineHeld = _windowOpened && !_canvas.ReducedMotion;
        }
        var followHistory = _controller.IsReplay && _conversationClock is { } prior && prior != scene.Seq && !jump;
        _conversationClock = scene.Seq;
        var available = scene.Sessions.Values.OrderByDescending(item => item.Started).ToArray();
        // A live window's session whose start the ledger does not hold yet (8 December, finding 11).
        var starting = !_controller.IsReplay && !BrowsingArchive ? _workspace?.Starting : null;
        if (_conversationSession is null && !_chooseConversation)
        {
            // With none chosen, a live window shows the newest live session rather than a list (8 December, finding 11): the one
            // whose process runs, the one starting, else the newest with no recorded end.
            var live = _workspace is not null && !_controller.IsReplay && !BrowsingArchive;
            _conversationSession = available.FirstOrDefault(item => item.Id == _controller.LedgerSelection)?.Id ??
                available.FirstOrDefault(item => _workspace?.OwnsActiveConversation(item) == true)?.Id ??
                starting?.Session ??
                (live ? available.FirstOrDefault(item => item.Ended is null)?.Id : null) ??
                (available.Length == 1 ? available[0].Id : null);
        }
        // Words typed for a session that never started go to the box of the live session shown now (8 December, item d).
        if (_carriedDraft is { } carried && !_controller.IsReplay && _conversationSession is { } chosen && scene.Sessions.ContainsKey(chosen))
        {
            _carriedDraft = null;
            MergeDraft(chosen, carried, say: true);
        }
        if (_chooseConversation || _conversationSession is null)
        {
            DetailTitle("Choose a session");
            if (available.Length == 0) Detail("Sessions appear here when they start or when you load a recording.");
            foreach (var option in available)
                _details.Children.Add(ActionButton(ConversationLabel(option), () => OpenConversation(option)));
            return;
        }

        var switchThread = ActionButton("Switch session…", () =>
        {
            _chooseConversation = true;
            Refresh(this, EventArgs.Empty);
            _tabs[InspectorTab.Conversation].Focus(NavigationMethod.Tab);
        });
        switchThread.Name = "SwitchConversationSession";
        if (!scene.Sessions.TryGetValue(_conversationSession, out var session) && starting is not null && starting.Session == _conversationSession)
        {
            RenderStartingConversation(starting, switchThread);
            return;
        }
        if (session is null)
        {
            Detail("This session has not appeared at the selected time.");
            _details.Children.Add(switchThread);
            if (followHistory)
            {
                _conversationSelectedRow = null;
                ScrollConversation();
            }
            return;
        }
        Detail(ConversationLabel(session), name: "ConversationSessionLabel");
        if (_controller.IsReplay) Detail("Read-only at this point in history.");
        _details.Children.Add(switchThread);

        // Each row with what it shows (its signature): a row whose signature is unchanged is kept from the last drawing.
        var lines = new List<(long Sequence, (SceneKind Kind, string Id) Key, string? Signature, Func<Control> Render)>();
        var ownsSession = _workspace?.OwnsActiveConversation(session) == true;
        // The person's own app (8 December): a window on a live workspace of this machine speaks of the messages sent there as
        // yours, and of the Overseer's as sent on your behalf, whether or not the session's process still runs and at any
        // selected time. Only a window without a workspace, a recording, speaks of a recorded author and an operator.
        var yours = _workspace is not null;
        var userAuthor = yours ? "You" : "Recorded author";
        var commands = scene.SessionCommands.Values.Where(command => command.Session == session.Id && command.Text is not null)
            .ToDictionary(command => command.Source, StringComparer.Ordinal);
        var hue = HarnessPresentation.Brush(session.Harness);
        if (session.Task is { } task && scene.TaskBriefs.TryGetValue(task, out var brief))
            lines.Add((0, (SceneKind.TaskCreated, task), Signature("brief", brief), () => Bubble("Task brief", brief, "ConversationBrief")));
        // A session that continued the task was told its own instruction; the task's brief above stays as written.
        if (scene.TaskContinuations.GetValueOrDefault(session.Id) is { } continued && continued.Task == session.Task)
            lines.Add((continued.Sequence, (SceneKind.TaskContinued, session.Id), Signature("instruction", userAuthor, continued.Instruction),
                () => Bubble(userAuthor + " · instruction for this session", continued.Instruction, "ConversationInstruction")));
        var turns = MemorySearchPresentation.Sources(_controller.Document, scene.Seq)
            .Where(turn => turn.Session == session.Id && turn.Kind == SceneKind.TurnEnded).ToArray();
        var replyIds = turns.Select(turn => turn.InteractionId).ToHashSet(StringComparer.Ordinal);
        foreach (var turn in turns)
        {
            var author = turn.Author == "claude-code" ? "Claude Code" : turn.Author == "you" ? userAuthor : turn.Author;
            var voice = turn.Author == "you" ? ChatVoice.You : ChatVoice.Agent;
            lines.Add((turn.Sequence, (SceneKind.TurnEnded, turn.InteractionId), Signature("reply", author, voice.ToString(), session.Harness.ToString(), turn.Text),
                () => Bubble(author, turn.Text, "ConversationReply", voice: voice, hue: hue)));
        }
        // What the agent wrote while it worked, between its tool calls, as recorded. A recording made before these words were
        // recorded has none, and none is shown.
        foreach (var said in scene.InterimWords.Where(words => words.Session == session.Id))
        {
            var author = (said.Author == "claude-code" ? "Claude Code" : said.Author) + " · while working";
            lines.Add((said.Sequence, (SceneKind.InterimWordsObserved, said.Id), Signature("interim", author, session.Harness.ToString(), said.Text),
                () => Bubble(author, said.Text, "ConversationInterim", voice: ChatVoice.AgentWorking, hue: hue)));
        }
        foreach (var item in _controller.Document.ProjectedEvents.TakeWhile(item => item.Seq <= scene.Seq))
        {
            if (commands.TryGetValue(item.SourceId, out var command))
            {
                var facts = scene.SessionCommandFacts.Where(fact => fact.Id == command.Id).ToArray();
                var status = facts.LastOrDefault(fact => fact.Fact is SessionCommandEvent.TurnSucceeded or SessionCommandEvent.TurnFailed)?.Fact;
                var echoed = facts.Any(fact => fact.Fact == SessionCommandEvent.InputEcho);
                var skipped = facts.Any(fact => fact.Fact == SessionCommandEvent.DispatchSkipped);
                // Its process ended with no result recorded for it (8 December): said plainly, with what was seen of why.
                var ended = facts.FirstOrDefault(fact => fact.Fact == SessionCommandEvent.ProcessEnded);
                var author = !command.ByOverseer ? userAuthor : echoed ?
                    yours ? "Overseer · sent on your behalf" : "Overseer · sent on the operator’s behalf" : "Overseer";
                // Sent with no click under the owner's workspace permission (7 December): which one, and its place among the
                // messages the Overseer sent this session by itself up to this one; never a count out of a limit (8 December).
                if (echoed && command.OverseerPlan is { Grant: not null })
                    author += (yours ? " · under your workspace permission · message " : " · under the workspace permission · message ") +
                        SessionCommandPresentation.ForSession(command, scene);
                var caption = skipped ? "Request skipped before dispatch" : status is not null ? SessionCommandPresentation.Fact(status) :
                    ended is not null ? (echoed ? "Delivered · " : "") + SessionCommandPresentation.NoReply(ended.Reason) :
                    echoed ? "Delivered · reply pending" : "Requested · delivery unconfirmed";
                if (status is not null && !replyIds.Contains("claude-reply:" + command.Id.ToString("N"))) caption += " · reply text unavailable";
                var voice = command.ByOverseer ? ChatVoice.Overseer : ChatVoice.You;
                lines.Add((item.Seq, (SceneKind.SessionCommandRequested, command.Source), Signature("command", author, caption, voice.ToString(), command.Text!),
                    () => Bubble(author, command.Text!, "RecordedFollowUpText", caption, voice)));
            }
            if (item.Kind == SceneKind.CheckRecorded && item.Payload.TryGetProperty("Check", out var checkPayload) &&
                checkPayload.TryGetProperty("id", out var checkId) && checkId.GetString() is { } key && scene.Checks.GetValueOrDefault(key) is { } check &&
                scene.Artifacts.GetValueOrDefault(check.Artifact)?.Session == session.Id)
                lines.Add((item.Seq, (SceneKind.CheckRecorded, check.Id), LinkSignature(ReplayLabels.Result(check), check.Id),
                    () => SystemRow(Link(ReplayLabels.Result(check), check.Id, SceneKind.CheckRecorded))));
        }
        foreach (var file in scene.Artifacts.Values.Where(file => file.Session == session.Id))
            lines.Add((file.ObservationSequence, (SceneKind.FileWritten, file.Id), LinkSignature(file.Path, file.Id),
                () => SystemRow(Link(file.Path, file.Id, SceneKind.FileWritten))));
        // Each recorded tool call folded to one line, in the order the calls were made, as far as this window knows its process runs.
        foreach (var call in _controller.ToolCalls.For(session.Id))
            lines.Add((call.CalledSequence, (SceneKind.ToolCalled, call.Id), Signature("tool", call.State.ToString(), ToolCallPresentation.Line(call),
                ToolCallPresentation.Tip(call), (ownsSession && !_controller.IsReplay).ToString()), () => ToolCallRow(call, ownsSession)));
        // Where recording stopped (issue 2), in the warning colour; it opens the session in the Inspector. It is placed by its time:
        // after the last of the session's own events at or before it, so a stop recorded late, on reopen, is not read as a later
        // process's. Added after the tool calls, so it follows a row placed at the same event.
        foreach (var stop in scene.CaptureStops.Where(stop => stop.Session == session.Id))
        {
            var said = RecordedCaptureStopLine(stop.Stop);
            var place = _controller.Document.ProjectedEvents.TakeWhile(item => item.Seq <= scene.Seq)
                .Where(item => item.Session == session.Id && item.Seq < stop.Sequence && item.At <= stop.Stop.At)
                .Select(item => item.Seq).DefaultIfEmpty(stop.Sequence).Max();
            lines.Add((place, (SceneKind.FileCaptureStopped, stop.Source), LinkSignature(said, stop.Source), () =>
            {
                var row = SystemRow(Link(said, session.Id, SceneKind.FileCaptureStopped));
                // A class, not a name: the row is styled once it is made, and a styled element's name cannot be set.
                row.Classes.Add(CaptureStopRowClass);
                row.Foreground = Night.Amber;
                return row;
            }));
        }
        // Added last, so that it follows every row the ledger had recorded when Claude Code was started again.
        if (!_controller.IsReplay && _workspace is { } resumeOwner)
            foreach (var after in resumeOwner.ChatContinuations(session.Id))
                lines.Add((after, (SceneKind.SessionContinued, "chat-continuation:" + after), Signature("resume"), ConversationResumeMarker));
        var ordered = lines.OrderBy(item => item.Sequence).ToArray();
        var previousRow = _conversationSelectedRow;
        if (followHistory) _conversationSelectedRow = ordered.Length > 0 ? ordered[^1].Key : null;
        var clicked = _controller.ConversationSelection;
        var drawn = new Dictionary<(SceneKind Kind, string Id), ChatRowControls>();
        foreach (var line in ordered)
        {
            // An unchanged row is the same control as before, put back; with hundreds of rows, drawing every row again on each live
            // event was most of a redraw (U1, docs/performance.md). A row that carried the selection is drawn again, as before.
            if (line.Signature is null || !_chatRows.TryGetValue(line.Key, out var kept) || kept.Signature != line.Signature || kept.Emphasized ||
                kept.Controls.Any(control => control.Parent is not null))
            {
                var first = _details.Children.Count;
                var made = line.Render();
                kept = new(line.Signature, _details.Children.Skip(first).ToArray(), made);
            }
            else foreach (var control in kept.Controls) _details.Children.Add(control);
            // The row a click went to stands for the clicked item (a file's call, a session's brief, a message's mark) and carries
            // its selection outline while that item stays selected (7 December).
            if (line.Key == _conversationSelectedRow)
            {
                EmphasizeConversationRow(kept.Row, selected: line.Key.Id == _controller.Selection ||
                    clicked?.Row == line.Key && clicked?.Item is { } item && item == _controller.Selection, outline: !_chatOutlineHeld);
                kept.Emphasized = true;
            }
            if (line.Signature is not null) drawn[line.Key] = kept;
        }
        _chatRows = drawn;
        RefreshChatGlow();
        if (jump || followHistory && previousRow != _conversationSelectedRow) ScrollConversation();
        // A refresh while the chat is on its way to a row (a live window's new events) draws the rows again and leaves the outline
        // and the glow to the end of that scroll, which shows them once; with no scroll to wait for, the outline shows now.
        else if (!ChatMoving) { _chatGlowOnArrival = false; ShowChatOutline(); }
        if (lines.Count == 0) Detail("No messages were recorded for this session at this time.");

        var suggestion = OverseerGuidance.At(scene, session)?.Draft;
        if (!_controller.IsReplay && !BrowsingArchive && _workspace?.OwnedBriefControls(session).Activity.CanFollowUp == true && suggestion is not null)
        {
            // Not a message: nothing was sent. It is drawn as a ghost, unfilled; only what was sent is drawn as a message.
            Bubble("Overseer · suggested reply · not sent yet", suggestion, "OverseerFollowUpPreview", voice: ChatVoice.OverseerSuggestion);
            var draft = _followUpDrafts.GetValueOrDefault(session.Id);
            var use = ActionButton(string.IsNullOrWhiteSpace(draft) ? "Use suggestion" : "Replace draft with suggestion", () =>
            {
                _conversationInput.Text = suggestion;
                Refresh(this, EventArgs.Empty);
                _conversationInput.Focus(NavigationMethod.Tab);
            });
            use.Name = "UseOverseerSuggestion";
            use.IsEnabled = draft != suggestion;
            _details.Children.Add(use);
            Link("Review Overseer permissions in Inspector", session.Id);
        }
        RenderConversationClosed(session);
        RenderChatResume(session);
        RenderOwnedSessionCommands(session, includeLiveControls: true, showHistory: false);
    }

    /// <summary>The chat's rows as last drawn, by row, with what each showed, to be kept while unchanged.</summary>
    private Dictionary<(SceneKind Kind, string Id), ChatRowControls> _chatRows = [];

    private sealed class ChatRowControls(string? signature, Control[] controls, Control row)
    {
        internal string? Signature { get; } = signature;
        /// <summary>What the row put in the chat: its frame, and a note under it for an open call.</summary>
        internal Control[] Controls { get; } = controls;
        /// <summary>The control that carries the selection outline.</summary>
        internal Control Row { get; } = row;
        /// <summary>It carried the outline, the accent line or the glow: drawn again next time, never kept.</summary>
        internal bool Emphasized { get; set; }
    }

    private static string Signature(params string[] parts) => string.Join('\u0001', parts);

    /// <summary>A link row shows its words and its tooltip; in the archive it may also lead to the Timeline, so it is not kept there.</summary>
    private string? LinkSignature(string text, string target) => BrowsingArchive ? null
        : Signature("link", text, target, ReplayLabels.Tip(_controller.Scene, target, _fullDetails, PackagedRecording));

    private static string ConversationLabel(SessionNode session) =>
        HarnessPresentation.Name(session.Harness) + " · " + (session.Name ?? "Session") + " · " + ReplayTime.Format(session.Started);

    /// <summary>
    /// One message of the chat, in the tints of the design preview the owner approved. The agent's sit on the left, at most 85 % of
    /// the width, with a stripe of its harness's hue; what it wrote while it worked is smaller and quieter, at most 70 %. Yours and
    /// the Overseer's sit on the right; the Overseer's in its violet tint with a violet dashed line and a violet caption, since it
    /// speaks for you. The Overseer's suggested reply, not sent, is a ghost: no fill, the dashed line at reduced strength. Body text
    /// and captions keep WCAG AA contrast on every tint. The returned border carries the row's selection outline; its wrapper only
    /// places it.
    /// </summary>
    private Border Bubble(string author, string words, string name, string? status = null, ChatVoice voice = ChatVoice.You, IBrush? hue = null)
    {
        var working = voice == ChatVoice.AgentWorking;
        var left = voice is ChatVoice.Agent or ChatVoice.AgentWorking;
        var overseer = voice is ChatVoice.Overseer or ChatVoice.OverseerSuggestion;
        var ghost = voice == ChatVoice.OverseerSuggestion;
        var caption = Label(author, working ? 11 : 12, overseer ? Night.OverseerLine : Night.Secondary);
        caption.TextWrapping = TextWrapping.Wrap;
        var message = new StackPanel { Spacing = working ? 2 : 4, Margin = working ? new Thickness(10,5,10,6) : new Thickness(11,7,11,8), Children = { caption } };
        // The words, with the little Markdown a chat shows styled (8 December): the same for every author, and plain words as before.
        message.Children.Add(ChatMarkdown.Render(words, name, working || ghost ? Night.Secondary : Night.Text, working ? 12 : null, working ? 17 : 20));
        if (status is not null) message.Children.Add(Label(status, 10, Night.Secondary));
        var tint = new Border
        {
            Name = "ChatBubbleTint", Child = message, CornerRadius = left ? new CornerRadius(10,10,10,3) : new CornerRadius(10,10,3,10),
            Background = voice switch
            {
                ChatVoice.Agent => Night.AgentBubble, ChatVoice.AgentWorking => Night.AgentWorkingBubble,
                ChatVoice.Overseer => Night.OverseerBubble, ChatVoice.OverseerSuggestion => Brushes.Transparent, _ => Night.YouBubble
            }
        };
        if (left)
        {
            tint.BorderThickness = new Thickness(3,0,0,0);
            tint.BorderBrush = hue ?? Night.Muted;
            if (working) tint.BorderBrush = new SolidColorBrush(((ISolidColorBrush)tint.BorderBrush).Color, 0.55);
        }
        Control face = tint;
        // The ghost's line at six tenths keeps 3:1 against the panel, so the unsent reply is still seen as a shape.
        if (overseer)
            face = new Panel { Children = { tint, new Rectangle
            {
                Name = "OverseerDashes", Stroke = Night.OverseerLine, StrokeThickness = 1, StrokeDashArray = new AvaloniaList<double> { 3, 3 },
                Opacity = ghost ? 0.6 : 1, RadiusX = 9, RadiusY = 9, IsHitTestVisible = false
            } } };
        var bubble = new Border
        {
            Child = face, BorderThickness = new Thickness(1), BorderBrush = Brushes.Transparent, CornerRadius = new CornerRadius(12),
            HorizontalAlignment = left ? HorizontalAlignment.Left : HorizontalAlignment.Right
        };
        bubble.Classes.Add(left ? "chat-agent" : "chat-you");
        bubble.Classes.Add("chat-" + voice.ToString().ToLowerInvariant());
        // Copy text (7 December): the words exactly as recorded. The Overseer's unsent suggestion is not a recorded message.
        if (!ghost) bubble.ContextMenu = CopyTextMenu(words);
        // Fifteen in a hundred of the width stays free on the far side, so the sides read at a glance, and thirty beside what the
        // agent wrote while it worked. The row itself stays a plain border holding the message, as the chat's rows always were.
        var place = new Grid
        {
            ColumnDefinitions = working ? new ColumnDefinitions("7*,3*") : left ? new ColumnDefinitions("17*,3*") : new ColumnDefinitions("3*,17*")
        };
        Grid.SetColumn(bubble, left ? 0 : 1);
        place.Children.Add(bubble);
        _details.Children.Add(new Border { Name = "ChatRow", Child = place });
        return bubble;
    }

    /// <summary>"Copy text" on a chat bubble: puts its recorded words on the clipboard, exactly, with nothing added.</summary>
    private ContextMenu CopyTextMenu(string words)
    {
        var copy = new MenuItem { Name = "CopyChatText", Header = "Copy text" };
        copy.Click += (_, _) => _ = CopyChatTextAsync(words);
        return new ContextMenu { Items = { copy } };
    }

    /// <summary>The copy's task, for a test to wait on.</summary>
    internal Task ChatCopy { get; private set; } = Task.CompletedTask;

    private Task CopyChatTextAsync(string words)
    {
        if (Clipboard is not { } clipboard) return Task.CompletedTask;
        return ChatCopy = CopyAsync();

        async Task CopyAsync()
        {
            try { await clipboard.SetTextAsync(words); }
            // A clipboard another program holds leaves the words where they are; nothing else changes.
            catch (Exception error) when (error is not OutOfMemoryException) { }
        }
    }

    /// <summary>The class of the chat's row where a session's file recording stopped (issue 2).</summary>
    internal const string CaptureStopRowClass = "chat-capture-stop";

    /// <summary>A row that is not words (a file, a check), centred between the bubbles and quieter than them.</summary>
    private static Button SystemRow(Button row)
    {
        row.Classes.Add("chat-system");
        row.HorizontalContentAlignment = HorizontalAlignment.Center;
        row.Foreground = Night.Secondary;
        if (row.Content is TextBlock text) { text.TextAlignment = TextAlignment.Center; text.FontSize = 12; }
        return row;
    }

    /// <summary>
    /// The row the chat is at. When it is the selected item it carries the visual language's selection, the same 2-pixel
    /// outline in the text colour with rounded corners that marks a selection on the Timeline and the Workspace; otherwise
    /// (the latest row while the replay clock moves) it keeps the accent line. While the chat scrolls to a clicked row, the outline
    /// waits (<paramref name="outline"/> false) and appears when the scroll ends (7 December).
    /// </summary>
    private static void EmphasizeConversationRow(Control row, bool selected, bool outline = true)
    {
        row.Classes.Add("conversation-current");
        if (selected) row.Classes.Add("conversation-selected");
        var shown = selected && outline;
        var brush = shown ? Night.Text : Night.Copilot;
        if (row is Border bubble)
        {
            bubble.BorderBrush = brush;
            // A chat bubble keeps its own rounder corners under the outline.
            if (shown) { bubble.BorderThickness = new Thickness(2); bubble.CornerRadius = new CornerRadius(Math.Max(6, bubble.CornerRadius.TopLeft)); }
        }
        else if (row is Button link)
        {
            link.Classes.Remove("quiet");
            link.BorderBrush = brush;
            if (shown) { link.BorderThickness = new Thickness(2); link.CornerRadius = new CornerRadius(6); }
        }
    }

    private void ScrollConversation()
    {
        _chatScrollPending = true;
        _detailsScroll.LayoutUpdated -= ScrollConversationAfterLayout;
        _detailsScroll.LayoutUpdated += ScrollConversationAfterLayout;
    }

    private void ScrollConversationAfterLayout(object? sender, EventArgs e)
    {
        _detailsScroll.LayoutUpdated -= ScrollConversationAfterLayout;
        Dispatcher.UIThread.Post(ApplyConversationScroll, DispatcherPriority.Background);
    }

    private void ApplyConversationScroll()
    {
        _chatScrollPending = false;
        var glow = _chatGlowOnArrival;
        _chatGlowOnArrival = false;
        if (_windowClosed || _chooseConversation || _controller.Tab != InspectorTab.Conversation || !_detailsScroll.IsEffectivelyVisible)
        {
            ShowChatOutline();
            return;
        }
        // A bubble sits in the wrapper that places it on its side, so the marked row is looked for below the panel's own rows.
        var row = ChatRow();
        _detailsScroll.Transitions = null;
        if (row is null)
        {
            StopChatMotion();
            _detailsScroll.ScrollToHome();
            return;
        }
        // The row's top ends about a quarter of the way down the chat.
        var top = (row.TranslatePoint(default, _detailsRoot)?.Y ?? 0) + _detailsRoot.Margin.Top;
        var destination = Math.Clamp(top - _detailsScroll.Viewport.Height * ChatRowPlace, 0, Math.Max(0, _detailsScroll.ScrollBarMaximum.Y));
        glow &= row.Classes.Contains("conversation-selected");
        if (!_windowOpened || _canvas.ReducedMotion)
        {
            // Less motion: the chat jumps to the row, with no scroll and no glow; the outline still shows.
            StopChatMotion();
            _detailsScroll.Offset = new Vector(0, destination);
            return;
        }
        MoveChatTo(destination, glow ? ChatGlowColor(row) : null);
    }

    /// <summary>
    /// The message box at the foot of the Conversation, for the session shown in a live window (8 December, finding 10): while its
    /// Claude Code process runs, the message goes to it; when that process has ended, the box stays, says so, and its button names
    /// the one thing it does (Resume and send, or Start session and send). The words stay in the box until a turn takes them.
    /// </summary>
    private void RefreshConversationComposer()
    {
        var scene = _controller.Scene;
        var session = _conversationSession is { } id ? scene.Sessions.GetValueOrDefault(id) : null;
        var shown = _controller.Tab == InspectorTab.Conversation && !_chooseConversation && !_controller.IsReplay && !BrowsingArchive;
        var starting = shown && session is null && _workspace?.Starting is { } pending && pending.Session == _conversationSession ? pending : null;
        var face = shown ? ChatBoxFace(session, starting) : null;
        _conversationFoot.IsVisible = face is not null;
        if (face is { } visible && _conversationSession is { } key)
        {
            var draft = _followUpDrafts.GetValueOrDefault(key, "");
            if (_conversationInput.Text != draft) _conversationInput.Text = draft;
            _conversationSend.Content = visible.Button;
            _conversationStatus.Text = visible.Status;
        }
        RefreshConversationSend();
        RefreshOverseerAlert();
    }

    private void RefreshConversationSend() => _conversationSend.IsEnabled = _conversationFoot?.IsVisible == true &&
        !_windowClosed && _sessionCommandAction.IsCompleted && !string.IsNullOrWhiteSpace(_conversationInput.Text) &&
        _conversationSession is { } id && _controller.Scene.Sessions.TryGetValue(id, out var session) &&
        _workspace is { } owner && ChatBoxCanSend(owner, session);

    private void SendConversationMessage()
    {
        if (!_conversationSend.IsEnabled || _workspace is not { } owner || _conversationSession is not { } id ||
            !_controller.Scene.Sessions.TryGetValue(id, out var session) || _conversationInput.Text is not { } message) return;
        // Your own message answers the Overseer's alert for this session, as Take over does (8 December).
        if (_overseerAlerts.GetValueOrDefault(id) is { } alert) alert.Shown = false;
        switch (owner.ChatBox(session).Kind)
        {
            case ChatBoxKind.Running: SubmitOwnedCommand(owner, session, message, retry: false, keepChatFocus: true); break;
            case ChatBoxKind.Resume: ResumeAndSend(owner, session, message); break;
            case ChatBoxKind.StartInTask: StartFromChat(owner, session, message); break;
        }
    }
}
