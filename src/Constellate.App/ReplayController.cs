namespace Constellate.App;

public enum StoryMoment { Waiting, Impact, Passing }
public enum InspectorTab { Inspector, Conversation, Memory }
public enum ReplayView { Workspace, Timeline, Memory }

/// <summary>Selection and clock belong to the frame, and survive tab changes and clock scrubbing.</summary>
public sealed class ReplayController
{
    public ReplayDocument Document { get; private set; }
    public ReplayScene Scene { get; private set; }
    public string? Selection { get; private set; }
    public InspectorTab Tab { get; private set; }
    public ReplayView View { get; private set; }
    public bool IsConnected { get; private set; }
    public bool FollowingLive { get; private set; }
    public bool FeedAvailable { get; private set; }
    public bool IsSending { get; private set; }
    public string? ConnectionNotice { get; private set; }
    public string? FeedError { get; private set; }
    public string? ComposerStatus { get; private set; }
    public bool IsReplay => !IsConnected || !FollowingLive;
    public RuleNode? ComposerCandidate => Scene.PendingProposals.FirstOrDefault(rule => rule.Id == Selection);
    public bool CanCompose => IsConnected && FollowingLive && FeedAvailable && !IsSending && ComposerCandidate is not null;
    public string ComposerReason => !IsConnected ? "Replay is read-only. Return to a connected live workspace to answer."
        : !FollowingLive ? "Replay is read-only. Return to Live to answer."
        : !FeedAvailable ? "Ledger connection unavailable. Your draft is kept."
        : IsSending ? "Saving your exact sentence…"
        : ComposerCandidate is null ? "Select a pending proposal to answer."
        : "Send your exact sentence to approve this proposal.";
    public event EventHandler? Changed;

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
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Select(string? id, InspectorTab? tab = null)
    {
        Selection = id;
        if (tab is not null) Tab = tab.Value;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void SetTab(InspectorTab tab) { Tab = tab; Changed?.Invoke(this, EventArgs.Empty); }
    public void SetView(ReplayView view)
    {
        if (!Enum.IsDefined(view)) throw new ArgumentOutOfRangeException(nameof(view));
        View = view;
        Changed?.Invoke(this, EventArgs.Empty);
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
            _ => projected.LastOrDefault(item => item.Kind == Constellate.Contracts.SceneKind.CheckRecorded && item.Payload.GetProperty("Check").GetProperty("passed").GetBoolean())
        };
        Scene = Document.At(target?.Seq ?? 0);
        Selection = moment == StoryMoment.Passing ? Scene.Checks.Values.LastOrDefault(check => check.Passed)?.Id
            : Scene.Rules.Values.LastOrDefault(rule => rule.Key == "import.checkpoint")?.Id;
        Tab = moment == StoryMoment.Waiting ? InspectorTab.Conversation : InspectorTab.Inspector;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void ReturnToLive()
    {
        if (!IsConnected) return;
        FollowingLive = true;
        Scene = Document.At(Document.LastSequence);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    internal void Connect(string? notice)
    {
        IsConnected = FeedAvailable = FollowingLive = true;
        ConnectionNotice = notice;
        Scene = Document.At(Document.LastSequence);
    }

    internal void Receive(ReplayDocument document)
    {
        Document = document;
        Scene = document.At(FollowingLive ? document.LastSequence : Scene.Seq);
        FeedAvailable = true;
        FeedError = null;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    internal void FeedUnavailable(string reason)
    {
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
