using Constellate.Contracts;
using Constellate.Memory;

namespace Constellate.App;

public enum StoryMoment { Waiting, Impact, Passing }
public enum InspectorTab { Inspector, Conversation, Memory }
public enum ReplayView { Workspace, Timeline, Memory, Presence }

/// <summary>Selection, clock and harness filter belong to the frame.</summary>
public sealed class ReplayController
{
    public ReplayDocument Document { get; private set; }
    public ReplayScene Scene { get; private set; }
    public string? Selection { get; private set; }
    public ReplaySelectionKind SelectionKind { get; private set; }
    private SceneKind? selectedLedgerObservation;
    internal SceneKind? SelectedLedgerObservation => SelectionKind == ReplaySelectionKind.LedgerItem ? selectedLedgerObservation : null;
    internal (string Session, (SceneKind Kind, string Id)? Row, long Navigation)? ConversationSelection { get; private set; }
    internal string? LedgerSelection => View != ReplayView.Presence && SelectionKind == ReplaySelectionKind.LedgerItem ? Selection : null;
    private string? fileApprovalSource;
    private MemoryTurn? recordedTurn;
    private long navigationVersion;
    internal long NavigationVersion => Interlocked.Read(ref navigationVersion);
    internal bool IsReplayStepping { get; private set; }
    public MemoryTurn? SelectedRecordedTurn => SelectionKind == ReplaySelectionKind.RecordedTurn && recordedTurn is not null
        ? MemorySearchPresentation.Resolve(Document, Scene.Seq, recordedTurn) : null;
    public InspectorTab Tab { get; private set; }

    /// <summary>
    /// The setting "When you click a mark" (7 December): false opens the Inspector, as always; true opens the Conversation at
    /// that mark's row when it has one (a reply, your message, an Overseer message, a file, a check, the session itself). A mark
    /// with no row in the chat, such as a rule revision or a delivery, opens the Inspector either way.
    /// </summary>
    internal bool ClickOpensConversation { get; set; }
    public ReplayView View { get; private set; }
    internal HarnessId? HarnessFilter { get; private set; }
    public bool IsConnected { get; private set; }
    public bool FollowingLive { get; private set; }
    public bool FeedAvailable { get; private set; }
    public bool IsSending { get; private set; }
    public string? ConnectionNotice { get; private set; }
    public string? FeedError { get; private set; }
    public string? ComposerStatus { get; private set; }
    public bool IsReplay => !IsConnected || !FollowingLive;
    public RuleNode? ComposerCandidate => SelectedLedgerObservation is null
        ? Scene.PendingProposals.FirstOrDefault(rule => rule.Id == LedgerSelection) : null;
    public FileCandidateNode? SelectedFileCandidate => SelectionKind == ReplaySelectionKind.FileCandidate && Selection is { } id
        ? Scene.FileCandidates.GetValueOrDefault(id) : null;
    internal ComposerTarget? ComposerTarget => View == ReplayView.Presence ? null : SelectionKind == ReplaySelectionKind.FileCandidate
        ? SelectedFileCandidate is { } file ? new(SelectionKind, file.Id) : null
        : ComposerCandidate is { } proposal ? new(SelectionKind, proposal.Id) : null;
    internal bool CanComposeFileCandidate => View != ReplayView.Presence && SelectedFileCandidate is { IsPending: true, IsCurrentNote: true, Key: { } key } file &&
        fileApprovalSource is not null && file.SourceId == fileApprovalSource && Scene.Heads.GetValueOrDefault(key) == file.Candidate.ExpectedHead;
    public bool CanCompose => View != ReplayView.Presence && IsConnected && FollowingLive && FeedAvailable && !IsSending &&
        (SelectionKind == ReplaySelectionKind.FileCandidate ? CanComposeFileCandidate : ComposerCandidate is not null);
    public string ComposerReason => !IsConnected ? "Replay is read-only. Return to a connected live workspace to answer."
        : !FollowingLive ? "Replay is read-only. Return to Live to answer."
        : !FeedAvailable ? "Ledger connection unavailable. Your draft is kept."
        : View == ReplayView.Presence ? "Presence is read-only. Open the workspace to answer."
        : IsSending ? "Saving your exact sentence…"
        : SelectionKind == ReplaySelectionKind.RecordedTurn ? "Recorded source turns are read-only."
        : SelectionKind is ReplaySelectionKind.ObservedRun or ReplaySelectionKind.ObservedMember ? "Observed sub-agent groups are read-only."
        : SelectionKind == ReplaySelectionKind.FileCandidate ? SelectedFileCandidate is { } file
            ? FileCandidateReason(file) : "This file edit is not available at the current clock position."
        : ComposerCandidate is null ? "Select a pending proposal to answer."
        : "Approve the proposal in your own words. Your exact sentence becomes the " + MemoryProjection.KindName(ComposerCandidate.Kind).ToLowerInvariant() +
            MemoryProjection.ForScope(ComposerCandidate) + ".";

    public string FileCandidateReason(FileCandidateNode file) => !IsConnected || !FollowingLive
        ? "Replay is read-only. Return to Live to review file edits."
        : file.Candidate.State == Constellate.Contracts.MindFileCandidateState.Resolved
            ? "This file edit was approved. Publication is a separate recorded outcome."
        : !file.IsPending || !file.IsCurrentNote ? "This file edit is no longer a current pending observation."
        : file.Key is null ? "The rule for this file edit is not reported."
        : Scene.Heads.GetValueOrDefault(file.Key) != file.Candidate.ExpectedHead ? "The rule changed. Review the current file edit before approving."
        : fileApprovalSource is null ? "File approval is unavailable on this borrowed connection."
        : file.SourceId != fileApprovalSource ? "This source is read-only in the selected workspace."
        : "Approve rule saves your exact sentence as a fresh revision.";
    /// <summary>
    /// Set by a window that launches sessions: whether this app runs the process that reported a call, now. Every other call,
    /// and every call of a window that launches nothing, has no process this app knows to be running.
    /// </summary>
    internal Func<ToolCallNode, bool>? OwnedProcessRunning { get; set; }
    private (ReplayScene Scene, ToolCallProjection Calls)? toolCalls;

    /// <summary>
    /// The scene's tool calls as this window can state them. A call awaiting its return frame is open ("Working") only while this
    /// app runs the process that reported it. A recording, a ledger another app writes, a process that stopped and an earlier run
    /// of this app give no such knowledge, at the live moment or in history: the call's return is not reported.
    /// </summary>
    internal ToolCallProjection ToolCalls
    {
        get
        {
            var scene = Scene;
            var resolved = OwnedProcessRunning is { } running ? scene.ToolCalls.Resolve(running) : scene.ToolCalls;
            // The same calls in the same states keep the same projection, so a refresh that changed nothing changes no drawing.
            if (toolCalls is { } cached && ReferenceEquals(cached.Scene, scene) &&
                (ReferenceEquals(cached.Calls, resolved) || cached.Calls.Calls.SequenceEqual(resolved.Calls))) return cached.Calls;
            toolCalls = (scene, resolved);
            return resolved;
        }
    }

    /// <summary>Another scene's tool calls as this window can state them (see <see cref="ToolCalls"/>).</summary>
    internal ToolCallProjection ToolCallsAt(ReplayScene scene) => OwnedProcessRunning is { } running ? scene.ToolCalls.Resolve(running) : scene.ToolCalls;

    public event EventHandler? Changed;
    internal void MarkNavigation() => Interlocked.Increment(ref navigationVersion);
    private void Navigated() { MarkNavigation(); Changed?.Invoke(this, EventArgs.Empty); }

    public ReplayController(ReplayDocument document)
    {
        Document = document;
        Scene = document.At(0);
        ShowMoment(StoryMoment.Waiting);
    }

    public void Seek(long seq)
    {
        FollowingLive = false;
        Scene = Document.At(Math.Clamp(seq, 0, Document.LastSequence));
        Navigated();
    }

    public void Step(int direction)
    {
        if (direction is not (-1 or 1)) throw new ArgumentOutOfRangeException(nameof(direction));
        var target = direction > 0 ? Document.Events.FirstOrDefault(item => item.Seq > Scene.Seq)?.Seq ?? Document.LastSequence
            : Document.Events.LastOrDefault(item => item.Seq < Scene.Seq)?.Seq ?? 0;
        SeekWithReplayMotion(target);
    }

    internal void SeekWithReplayMotion(long sequence)
    {
        var wasStepping = IsReplayStepping;
        IsReplayStepping = true;
        try { Seek(sequence); }
        finally { IsReplayStepping = wasStepping; }
    }

    public void Select(string? id, InspectorTab? tab = null) => SelectLedger(id, tab);

    internal void SelectLedger(string? id, InspectorTab? tab, SceneKind? observation = null)
    {
        Selection = id;
        SelectionKind = ReplaySelectionKind.LedgerItem;
        selectedLedgerObservation = observation;
        if (tab is not null) Tab = tab.Value;
        Navigated();
    }

    /// <param name="command">The source of a session command mark (a message you or the Overseer sent, or one of its recorded
    /// facts), whose row in the chat is the message itself.</param>
    internal void SelectVisual(string id, ReplaySelectionKind kind, SceneKind? observation, Action? revealDetails = null, string? command = null)
    {
        if (kind is ReplaySelectionKind.ObservedRun or ReplaySelectionKind.ObservedMember)
        {
            SelectObserved(id, kind == ReplaySelectionKind.ObservedMember);
            return;
        }
        if ((Tab == InspectorTab.Conversation || ClickOpensConversation) && CommandRow(command) is { } message &&
            Scene.Sessions.ContainsKey(message.Session))
        {
            revealDetails?.Invoke();
            recordedTurn = null;
            Selection = id;
            SelectionKind = kind;
            selectedLedgerObservation = observation;
            ConversationSelection = (message.Session, (SceneKind.SessionCommandRequested, message.Source), NavigationVersion + 1);
            Tab = InspectorTab.Conversation;
            Navigated();
            return;
        }
        if (Tab == InspectorTab.Conversation || ClickOpensConversation)
        {
            var turn = kind == ReplaySelectionKind.RecordedTurn ? MemorySearchPresentation.Find(Document, Scene.Seq, id) : null;
            var session = observation switch
            {
                SceneKind.SessionStarted => id,
                SceneKind.FileWritten => Scene.Artifacts.GetValueOrDefault(id)?.Session,
                SceneKind.CheckRecorded when Scene.Checks.GetValueOrDefault(id) is { } check => Scene.Artifacts.GetValueOrDefault(check.Artifact)?.Session,
                _ when turn is { Kind: SceneKind.TurnEnded } => turn.Session,
                _ => null
            };
            if (session is not null && Scene.Sessions.ContainsKey(session))
            {
                var rowKind = kind == ReplaySelectionKind.RecordedTurn ? SceneKind.TurnEnded : observation;
                revealDetails?.Invoke();
                recordedTurn = turn;
                Selection = id;
                SelectionKind = kind;
                selectedLedgerObservation = observation;
                ConversationSelection = (session, rowKind is { } row && row != SceneKind.SessionStarted ? (row, id) : null, NavigationVersion + 1);
                Tab = InspectorTab.Conversation;
                Navigated();
                return;
            }
        }
        if (observation == SceneKind.FileWritten) revealDetails?.Invoke();
        if (kind == ReplaySelectionKind.RecordedTurn) SelectWords(id);
        else SelectLedger(id, InspectorTab.Inspector, observation);
    }

    /// <summary>The message a session command mark stands for: its request, or the request one of its recorded facts belongs to.</summary>
    private SessionCommandRequest? CommandRow(string? source)
    {
        if (source is null) return null;
        var request = Scene.SessionCommands.Values.FirstOrDefault(command => command.Source == source);
        if (request is null && Scene.SessionCommandFacts.FirstOrDefault(fact => fact.Source == source) is { } fact)
            request = Scene.SessionCommands.GetValueOrDefault(fact.Id);
        return request is { Text: not null } ? request : null;
    }

    public void SelectFileCandidate(string id, InspectorTab? tab = null)
    {
        Selection = id;
        SelectionKind = ReplaySelectionKind.FileCandidate;
        if (tab is not null) Tab = tab.Value;
        Navigated();
    }

    public void SelectRecordedTurn(MemoryTurn source)
    {
        var loaded = MemorySearchPresentation.Resolve(Document, Scene.Seq, source)
            ?? throw new InvalidOperationException("The recorded source is not available at this clock position.");
        recordedTurn = loaded; Selection = loaded.InteractionId; SelectionKind = ReplaySelectionKind.RecordedTurn;
        Tab = InspectorTab.Inspector; Navigated();
    }

    /// <summary>Words navigation never grants a colliding ledger item's composer authority.</summary>
    public void SelectWords(string id)
    {
        recordedTurn = MemorySearchPresentation.Find(Document, Scene.Seq, id);
        Selection = id; SelectionKind = ReplaySelectionKind.RecordedTurn;
        Tab = InspectorTab.Inspector; Navigated();
    }

    internal void SelectObserved(string id, bool member = false)
    {
        Selection = id; SelectionKind = member ? ReplaySelectionKind.ObservedMember : ReplaySelectionKind.ObservedRun;
        Tab = InspectorTab.Inspector; Navigated();
    }

    public void SetTab(InspectorTab tab) { Tab = tab; Navigated(); }

    /// <summary>
    /// Opens a session's Conversation at one of its rows (a turn, a file, a check), as selecting that row in a view with the
    /// Conversation open does: the row is marked selected and scrolled into view. The selection itself is unchanged.
    /// </summary>
    internal void OpenConversationAt(string session, (SceneKind Kind, string Id) row)
    {
        Tab = InspectorTab.Conversation;
        ConversationSelection = (session, row, NavigationVersion + 1);
        Navigated();
    }

    internal void SetHarnessFilter(HarnessId? filter)
    {
        if (HarnessFilter == filter) return;
        HarnessFilter = filter;
        Navigated();
    }

    public void SetView(ReplayView view)
    {
        if (!Enum.IsDefined(view)) throw new ArgumentOutOfRangeException(nameof(view));
        View = view;
        Navigated();
    }

    public void ShowMoment(StoryMoment moment)
    {
        FollowingLive = false;
        var projected = Document.ProjectedEvents.ToArray();
        var target = moment switch
        {
            StoryMoment.Waiting => projected.FirstOrDefault(item => item.Kind == Constellate.Contracts.SceneKind.InputNeeded &&
                item.Payload.TryGetProperty("Revision", out var candidate) &&
                Document.At(item.Seq).PendingProposals.Any(rule => rule.Id == candidate.GetProperty("id").GetString())),
            StoryMoment.Impact => projected.LastOrDefault(item => item.Kind == Constellate.Contracts.SceneKind.InputAnswered &&
                (item.Payload.TryGetProperty("Decision", out _) || item.Payload.TryGetProperty("Packet", out _))),
            _ => projected.LastOrDefault(item =>
            {
                if (item.Kind != SceneKind.CheckRecorded) return false;
                var check = item.Payload.GetProperty("Check");
                return !check.TryGetProperty("kind", out _) && check.GetProperty("passed").GetBoolean();
            })
        };
        Scene = Document.At(target?.Seq ?? 0);
        Selection = moment == StoryMoment.Passing ? Scene.Checks.Values.LastOrDefault(check => !check.IsFileDigest && check.Passed)?.Id
            : Scene.Rules.Values.LastOrDefault(rule => rule.Key == "import.checkpoint")?.Id;
        SelectionKind = ReplaySelectionKind.LedgerItem;
        selectedLedgerObservation = null;
        Tab = InspectorTab.Inspector;
        Navigated();
    }

    public void ReturnToLive()
    {
        if (!IsConnected) return;
        FollowingLive = true;
        Scene = Document.LiveAtFence();
        Navigated();
    }

    internal void ReturnToLiveWorkspace()
    {
        if (!IsConnected) return;
        View = ReplayView.Workspace;
        Selection = null;
        SelectionKind = ReplaySelectionKind.LedgerItem;
        selectedLedgerObservation = null;
        Tab = InspectorTab.Inspector;
        ReturnToLive();
    }

    internal void Connect(string? notice, string? selectedFileSource = null)
    {
        fileApprovalSource = selectedFileSource;
        IsConnected = FeedAvailable = FollowingLive = true;
        ConnectionNotice = notice;
        Scene = Document.LiveAtFence();
    }

    internal void Receive(ReplayDocument document)
    {
        if (FeedAvailable && Document.HasSameConnectedSnapshot(document)) return;
        Document = document;
        Scene = FollowingLive ? document.LiveAtFence() : document.At(Scene.Seq);
        FeedAvailable = true;
        FeedError = null;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    internal void FeedUnavailable(string reason)
    {
        if (!FeedAvailable && FeedError == reason) return;
        FeedAvailable = false;
        FeedError = reason;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    internal void ComposerState(bool sending, string? status)
    {
        IsSending = sending;
        ComposerStatus = status;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
