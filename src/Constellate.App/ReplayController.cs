namespace Constellate.App;

public enum StoryMoment { Waiting, Impact, Passing }
public enum InspectorTab { Inspector, Conversation, Memory }
public enum ReplayView { Workspace, Timeline, Memory }

/// <summary>Selection and clock belong to the frame, and survive tab changes and clock scrubbing.</summary>
public sealed class ReplayController
{
    public ReplayDocument Document { get; }
    public ReplayScene Scene { get; private set; }
    public string? Selection { get; private set; }
    public InspectorTab Tab { get; private set; }
    public ReplayView View { get; private set; }
    public bool IsReplay => true;
    public bool CanCompose => false;
    public string ComposerReason => "Replay is read-only. Return to a connected live workspace to answer.";
    public event EventHandler? Changed;

    public ReplayController(ReplayDocument document)
    {
        Document = document;
        Scene = document.At(document.Events[0].Seq);
        ShowMoment(StoryMoment.Waiting);
    }

    public void Seek(long seq)
    {
        Scene = Document.At(Math.Clamp(seq, 0, Document.Events[^1].Seq));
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
}
