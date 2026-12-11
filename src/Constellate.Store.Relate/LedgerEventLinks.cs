using System.Text.Json;
using Constellate.Contracts;
using Neo4j.Driver;

namespace Constellate.Store.Relate;

public sealed partial class RelateMindStore
{
    // An applied event is linked to the one node its projection wrote, with RECORDS. A label cannot be a
    // parameter, so there is one fixed statement for each kind of target; the event's kind selects it and
    // the ids are parameters. An absent target matches nothing and the event stays unlinked.
    private const string RecordedEvent = "MATCH (e:SceneEvent {workspace:$workspace,sourceId:$source}), ";
    private const string RecordsSession = RecordedEvent + "(n:Session {id:$id}) CREATE (e)-[:RECORDS]->(n)";
    private const string RecordsPacket = RecordedEvent + "(n:Packet {id:$id}) CREATE (e)-[:RECORDS]->(n)";
    private const string RecordsArtifact = RecordedEvent + "(n:Artifact {id:$id}) CREATE (e)-[:RECORDS]->(n)";
    private const string RecordsCheck = RecordedEvent + "(n:Check {id:$id}) CREATE (e)-[:RECORDS]->(n)";
    private const string RecordsInteraction = RecordedEvent + "(n:Interaction {id:$id}) CREATE (e)-[:RECORDS]->(n)";
    private const string RecordsRevision = RecordedEvent + "(n:Revision {id:$id}) CREATE (e)-[:RECORDS]->(n)";
    private const string RecordsProposal = RecordedEvent + "(n:LedgerProposal {revision:$id}) CREATE (e)-[:RECORDS]->(n)";
    private const string RecordsApproval = RecordedEvent + "(n:LedgerApproval {candidate:$id,interaction:$interaction}) CREATE (e)-[:RECORDS]->(n)";
    private const string RecordsOverseerPermission = RecordedEvent + "(n:OverseerPermission {source:$id}) CREATE (e)-[:RECORDS]->(n)";

    /// <summary>Runs once, in the transaction that creates the applied event. Raw-only events are never linked.</summary>
    private async Task LinkRecordedAsync(IAsyncQueryRunner tx, SceneEvent e)
    {
        var p = e.Payload;
        if (p.TryGetProperty("handoverProtocol", out _)) return;
        switch (e.Kind)
        {
            case SceneKind.SessionStarted:
            case SceneKind.SessionEnded:
            case SceneKind.FileCaptureStopped:
                await Link(RecordsSession, e.Session!);
                break;
            case SceneKind.ToolReturned:
            case SceneKind.InputAnswered when p.TryGetProperty("Packet", out _):
                await Link(RecordsPacket, Text(p.GetProperty("Packet"), "id"));
                break;
            case SceneKind.FileWritten:
                var artifacts = p.GetProperty("Artifact");
                // A write of several versions names several nodes: the event stays unlinked.
                if (artifacts.ValueKind != JsonValueKind.Array) await Link(RecordsArtifact, Text(artifacts, "id"));
                else if (artifacts.GetArrayLength() == 1) await Link(RecordsArtifact, Text(artifacts[0], "id"));
                break;
            case SceneKind.CheckRecorded:
                await Link(RecordsCheck, Text(p.GetProperty("Check"), "id"));
                break;
            case SceneKind.InputNeeded:
                await Link(RecordsProposal, Text(p.GetProperty("Revision"), "id"));
                break;
            case SceneKind.InputAnswered:
                var candidate = p.TryGetProperty("Candidate", out var named) ? Text(named, "id") : Text(p.GetProperty("Revision"), "id");
                await Link(RecordsApproval, candidate, Text(p.GetProperty("Interaction"), "id"));
                break;
            case SceneKind.TurnEnded or SceneKind.InterimWordsObserved:
                await Link(RecordsInteraction, Text(p.GetProperty("Interaction"), "id"));
                break;
            case SceneKind.RuleRetentionChanged:
                await Link(RecordsRevision, Text(p.GetProperty("Revision"), "id"));
                break;
            case SceneKind.OverseerPermissionChanged:
                await Link(RecordsOverseerPermission, e.SourceId);
                break;
        }

        Task Link(string statement, string id, string? interaction = null) =>
            Run(tx, statement, new { workspace = options.Workspace, source = e.SourceId, id, interaction });
    }
}
