using Constellate.Contracts;

namespace Constellate.App;

internal enum LiveWorkflowAction { None, Start, InspectBaseline, Propose, Fix, InspectFixed }

public sealed partial class LiveWorkspaceSession
{
    // The exact startup input that A successfully initialized, not additional event/model evidence.
    internal string ConfiguredWorkspaceName => PresenceFacts.Name;
    internal string ConfiguredTaskGoal => workspaceBootstrap.Tasks.Single(task => task.Id == TaskId).Goal;

    // Persisted rule heads do not restore the previous owner's verified workflow tasks or source callbacks.
    internal bool CheckpointHistoryOnly
    {
        get
        {
            lock (sync)
            {
                if (baselineTask is not null || ledger?.Controller.Document is not { } document) return false;
                var heads = Latest(document).Scene.Heads;
                return heads.ContainsKey("import.checkpoint") || heads.ContainsKey("summary.format");
            }
        }
    }

    /// <summary>
    /// The checkpoint demo belongs to this workspace where it is configured or recorded: its run began in this window, the
    /// workspace has no session form of its own (the checkpoint loop is the work it was opened for), or the ledger or the shared
    /// mind holds one of its rules (import.checkpoint, summary.format). Elsewhere the workspace is the owner's own and shows
    /// none of the demo's lines: not its task, its subtitle or its Control line. A fresh one still offers the demo on its first
    /// screen, as a choice ("Checkpoint demo · Start checkpoint task"); starting it makes it this window's (7 December).
    /// </summary>
    internal bool CheckpointDemoApplies
    {
        get
        {
            lock (sync)
            {
                if (baselineTask is not null || !SupportsBriefs || ledger?.Controller.Document is not { } document) return true;
                var latest = Latest(document);
                return latest.DemoRecorded ??= CheckpointDemo.Recorded(latest.Scene);
            }
        }
    }

    private sealed class LatestSnapshot(ReplayDocument document, ReplayScene scene)
    {
        internal ReplayDocument Document { get; } = document;
        internal ReplayScene Scene { get; } = scene;
        internal bool? DemoRecorded { get; set; }
    }

    private LatestSnapshot? latestSnapshot;

    /// <summary>
    /// The loaded snapshot through its latest event, projected once per snapshot (under <c>sync</c>). The window reads the two
    /// facts above several times on each redraw, and a whole projection of the ledger on each read cost about as much as the rest
    /// of the redraw on a ledger of a few thousand events (U1, docs/performance.md). On the window's thread, following live, the
    /// scene on screen is that projection already.
    /// </summary>
    private LatestSnapshot Latest(ReplayDocument document)
    {
        if (latestSnapshot is { } known && ReferenceEquals(known.Document, document)) return known;
        var controller = ledger!.Controller;
        var scene = Avalonia.Threading.Dispatcher.UIThread.CheckAccess() && controller.IsConnected && controller.FollowingLive &&
            ReferenceEquals(controller.Document, document) ? controller.Scene : document.LiveAtFence();
        return latestSnapshot = new(document, scene);
    }

    // Presentation hints only. The fixed methods still reconcile fresh canonical evidence before doing work.
    internal LiveWorkflowAction NextWorkflowAction
    {
        get
        {
            lock (sync)
            {
                if (closed || handoverReserved || fixedCheckTask is not null) return LiveWorkflowAction.None;
                if (fixedSourceTask is not null) return fixedSourceTask.IsCompleted && fixedSourceStatus.State == FixedSourceGenerationState.AwaitingFixedSourceInspection
                    ? LiveWorkflowAction.InspectFixed : LiveWorkflowAction.None;
                if (baselineProposalTask is not null)
                {
                    if (!baselineProposalTask.IsCompleted) return LiveWorkflowAction.None;
                    try { RequireObservedFixerApproval(); return LiveWorkflowAction.Fix; }
                    catch (InvalidOperationException) { return LiveWorkflowAction.None; }
                }
                if (baselineCheckTask is not null) return baselineCheckTask.IsCompleted && CanProposeBaseline ? LiveWorkflowAction.Propose : LiveWorkflowAction.None;
                if (baselineTask is not null) return baselineTask.IsCompleted && baselineStatus.State == BaselineGenerationState.AwaitingSourceInspection
                    ? LiveWorkflowAction.InspectBaseline : LiveWorkflowAction.None;
                return CheckpointHistoryOnly ? LiveWorkflowAction.None : LiveWorkflowAction.Start;
            }
        }
    }

    internal bool ProposalReadyForComposer
    {
        get
        {
            lock (sync) return !closed && baselineProposalTask?.IsCompleted == true &&
                baselineProposalStatus.State == BaselineProposalState.AwaitingHumanReview && baselineProposal is not null &&
                ledger!.Controller.ComposerCandidate?.Id == baselineProposal.Event.Payload.GetProperty("Revision").GetProperty("id").GetString();
        }
    }

    internal bool ComposerReadyForSelection
    {
        get
        {
            // A proposal from a session the owner started from the app's form needs no check before it is answered (W4).
            lock (sync) return !closed && (ledger!.Controller.SelectionKind == ReplaySelectionKind.FileCandidate
                ? ledger.Controller.CanComposeFileCandidate || ledger.CanRetryFileAcknowledgement
                : ProposalReadyForComposer || ledger.Controller.ComposerCandidate is { } candidate && ledger.Controller.Scene.ProposedInChat(candidate));
        }
    }
}

/// <summary>The checkpoint demo's facts that decide where its lines belong.</summary>
internal static class CheckpointDemo
{
    /// <summary>The record holds one of the demo's rules, at any time: the importer rule or the Control's summary-format rule.</summary>
    internal static bool Recorded(ReplayScene scene) => scene.Rules.Values.Any(rule => rule.Key is "import.checkpoint" or "summary.format");

    /// <summary>
    /// The workspace's own record holds work: any event but a copy of the owner's personal memory, which the app writes into
    /// every workspace it opens (W5) and which is not activity here.
    /// </summary>
    internal static bool HasActivity(ReplayDocument document) => document.Events.Any(item => item.Kind != SceneKind.PersonalItemOverlaid);
}
