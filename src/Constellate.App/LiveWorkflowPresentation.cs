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
                var heads = ledger?.Controller.Document.LiveAtFence().Heads;
                return baselineTask is null && heads is not null &&
                    (heads.ContainsKey("import.checkpoint") || heads.ContainsKey("summary.format"));
            }
        }
    }

    private (ReplayDocument Document, bool Applies)? checkpointDemo;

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
                if (checkpointDemo is { } known && ReferenceEquals(known.Document, document)) return known.Applies;
                var applies = CheckpointDemo.Recorded(document.LiveAtFence());
                checkpointDemo = (document, applies);
                return applies;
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
