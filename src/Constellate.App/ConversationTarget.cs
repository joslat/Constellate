using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.App;

/// <summary>
/// Where a clicked item begins in a session's chat (7 December 2026; the owner: "we move to the clicked-selected item ... to
/// show the beginning of that item (or what triggered that item) in the conversation"). Each answer is a row the chat draws:
/// a reply, your message or an Overseer message is its own bubble; a session is its first message, the task brief; a file is
/// the Write or Edit call whose recorded file observation it is, else its own row; a check is its own recorded row, since no
/// record ties a check to a call; a delivery is the one read_decision call open when the host recorded it, or the message it
/// was sent with; a rule revision or a memory item is the one propose_revision call open when the proposal was recorded, else
/// your recorded words that approved it when the chat holds them. Nothing is inferred beyond the recorded order: when no row
/// says it, the answer is null and the chat does not move.
/// </summary>
internal static class ConversationTarget
{
    internal const string ProposeRevision = "propose_revision";
    internal const string ReadDecision = "read_decision";

    internal static (string Session, (SceneKind Kind, string Id)? Row)? Find(ReplayController controller, string id,
        ReplaySelectionKind kind, SceneKind? observation, string? command)
    {
        var scene = controller.Scene;
        // A message you or the Overseer sent, or one of its recorded facts: the message itself.
        if (Command(scene, command) is { } message) return In(scene, message.Session, (SceneKind.SessionCommandRequested, message.Source));
        if (kind == ReplaySelectionKind.RecordedTurn) return Turn(controller, id);
        if (kind != ReplaySelectionKind.LedgerItem) return null;
        // In the order the Inspector reads a selection.
        if (observation is null && scene.Rules.TryGetValue(id, out var rule)) return Proposed(controller, rule) ?? Turn(controller, rule.WordsId);
        if (observation is null && scene.PersonalRevisions.ContainsKey(id)) return null;
        if (observation is null && scene.TaskBriefs.ContainsKey(id))
            return scene.Sessions.Values.Where(session => session.Task == id).OrderBy(session => session.Started).FirstOrDefault() is { } first
                ? In(scene, first.Id, (SceneKind.TaskCreated, id)) : null;
        if (observation is null or SceneKind.CheckRecorded && scene.Checks.TryGetValue(id, out var check))
            return scene.Artifacts.GetValueOrDefault(check.Artifact) is { } checkedFile ? In(scene, checkedFile.Session, (SceneKind.CheckRecorded, check.Id)) : null;
        // Where a session's file recording stopped: the stop's own row, named by its source.
        if (observation == SceneKind.FileCaptureStopped && scene.CaptureStops.FirstOrDefault(stop => stop.Source == command) is { } stopped)
            return In(scene, stopped.Session, (SceneKind.FileCaptureStopped, stopped.Source));
        if (observation is null or SceneKind.SessionStarted && scene.Sessions.TryGetValue(id, out var opened))
            return opened.Task is { } task && scene.TaskBriefs.ContainsKey(task) ? In(scene, opened.Id, (SceneKind.TaskCreated, task)) : (opened.Id, null);
        if (observation is null or SceneKind.FileWritten && scene.Artifacts.TryGetValue(id, out var file))
            return controller.ToolCalls.For(file.Session).FirstOrDefault(call => call.FileSequence == file.ObservationSequence) is { } write
                ? In(scene, file.Session, (SceneKind.ToolCalled, write.Id)) : In(scene, file.Session, (SceneKind.FileWritten, file.Id));
        if (observation is null && scene.Words.ContainsKey(id)) return Turn(controller, id);
        if (observation is null && scene.Deliveries.FirstOrDefault(delivery => delivery.Packet == id) is { } delivery) return Returned(controller, delivery);
        if (controller.ToolCalls.Calls.FirstOrDefault(call => call.Id == id) is { } called) return In(scene, called.Session, (SceneKind.ToolCalled, id));
        if (scene.InterimWords.FirstOrDefault(words => words.Id == id) is { } said) return In(scene, said.Session, (SceneKind.InterimWordsObserved, id));
        return null;
    }

    private static (string Session, (SceneKind Kind, string Id)? Row)? In(ReplayScene scene, string session, (SceneKind Kind, string Id) row) =>
        scene.Sessions.ContainsKey(session) ? (session, row) : null;

    private static SessionCommandRequest? Command(ReplayScene scene, string? source)
    {
        if (source is null) return null;
        var request = scene.SessionCommands.Values.FirstOrDefault(command => command.Source == source);
        if (request is null && scene.SessionCommandFacts.FirstOrDefault(fact => fact.Source == source) is { } fact)
            request = scene.SessionCommands.GetValueOrDefault(fact.Id);
        return request is { Text: not null } ? request : null;
    }

    /// <summary>A reply, or your recorded words, when the chat draws them: a turn that ended in a session of this scene.</summary>
    private static (string Session, (SceneKind Kind, string Id)? Row)? Turn(ReplayController controller, string? id) =>
        id is not null && MemorySearchPresentation.Find(controller.Document, controller.Scene.Seq, id) is { Kind: SceneKind.TurnEnded, Session: { } session }
            ? In(controller.Scene, session, (SceneKind.TurnEnded, id)) : null;

    /// <summary>The one propose_revision call of the proposing session whose call frame came before the proposal's record and
    /// whose return frame, if any, after it.</summary>
    private static (string Session, (SceneKind Kind, string Id)? Row)? Proposed(ReplayController controller, RuleNode rule)
    {
        if (rule.Proposer is not { } proposer) return null;
        var recorded = Recorded(controller, item => item.Kind == SceneKind.InputNeeded && Identity(item.Payload, "Revision") == rule.Id);
        return recorded is { } at && Open(controller, proposer, ProposeRevision, at) is { } call ? In(controller.Scene, proposer, (SceneKind.ToolCalled, call.Id)) : null;
    }

    /// <summary>The read_decision call open when the host recorded the delivery; else the message it was sent with.</summary>
    private static (string Session, (SceneKind Kind, string Id)? Row)? Returned(ReplayController controller, DeliveryNode delivery)
    {
        var scene = controller.Scene;
        var recorded = Recorded(controller, item => item.Kind is SceneKind.ToolReturned or SceneKind.InputAnswered &&
            item.Session == delivery.Session && Identity(item.Payload, "Packet") == delivery.Packet);
        if (recorded is { } at && Open(controller, delivery.Session, ReadDecision, at) is { } call)
            return In(scene, delivery.Session, (SceneKind.ToolCalled, call.Id));
        var sentWith = delivery.OverseerCommand is { } overseer ? scene.SessionCommands.GetValueOrDefault(overseer)
            : scene.SessionCommands.Values.FirstOrDefault(command => SessionCommandEvent.RulePacket(command.Id) == delivery.Packet);
        return sentWith is { Text: not null } ? In(scene, sentWith.Session, (SceneKind.SessionCommandRequested, sentWith.Source)) : null;
    }

    private static long? Recorded(ReplayController controller, Func<SceneEvent, bool> match) =>
        controller.Document.ProjectedEvents.TakeWhile(item => item.Seq <= controller.Scene.Seq).FirstOrDefault(match)?.Seq;

    /// <summary>The single call of this tool in the session that was open at <paramref name="sequence"/>, or null for none or several.</summary>
    private static ToolCallNode? Open(ReplayController controller, string session, string tool, long sequence)
    {
        var open = controller.ToolCalls.For(session).Where(call => ToolCallProjection.Label(call.Tool, null) == tool &&
            call.CalledSequence < sequence && (call.ReturnedSequence ?? long.MaxValue) > sequence).Take(2).ToArray();
        return open.Length == 1 ? open[0] : null;
    }

    private static string? Identity(JsonElement payload, string name) =>
        payload.ValueKind == JsonValueKind.Object && payload.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Object &&
        value.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String ? id.GetString() : null;
}
