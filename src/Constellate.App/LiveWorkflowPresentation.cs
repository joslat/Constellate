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
                var heads = ledger?.Controller.Document.LiveAtFence().Heads;
                return baselineTask is null && heads is not null &&
                    (heads.ContainsKey("import.checkpoint") || heads.ContainsKey("summary.format"));
            }
        }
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
