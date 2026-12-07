using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Mind;
using Neo4j.Driver;

namespace Constellate.Store.Relate;

public sealed partial class RelateMindStore
{
    public async Task<Packet> ReadDecisionAsync(SessionRef session, string key, CancellationToken ct)
    {
        ValidateSessionRef(session);
        SceneEventValidation.Identifier(key);
        var started = Stopwatch.GetTimestamp();
        string? waitingFor = null;
        while (true)
        {
            var issued = await WriteAsync<(Packet? Packet, string? WaitingFor)>(async tx =>
            {
                var harness = await SessionHarnessAsync(tx, session.Session);
                // One statement decides what this session may be given (W5): the workspace's item for this key, its task's
                // own item, or the owner's personal item when no local item uses the key.
                var task = await SessionTaskAsync(tx, session.Session);
                var item = Delivered(await DeliverableAsync(tx, task)).SingleOrDefault(candidate => candidate.Key == key)
                    ?? throw Error(MindStoreError.NotFound, "Decision has no head.");
                var revision = item.Revision;
                var overseer = harness == HarnessId.ClaudeCode ? await AuthorizedOverseerReadAsync(tx, session.Session, key, revision.Id) : default;
                if (waitingFor is not null && (overseer.Turn != waitingFor || Stopwatch.GetElapsedTime(started) >= TimeSpan.FromSeconds(2)))
                    throw Error(MindStoreError.Forbidden, "The original Overseer request is unavailable.");
                if (overseer.AwaitingEcho) return (null, overseer.Turn);
                var packet = NewId("packet:");
                var delivery = new Dictionary<string, object>
                {
                    ["tool"] = "read_decision", ["key"] = key, ["Packet"] = new { id = packet },
                    ["Revision"] = new { id = revision.Id }, ["basis"] = "tool returned"
                };
                if (overseer.Command is { } command) delivery["OverseerCommand"] = command;
                var observed = HostEvent(session.Session, harness, SceneKind.ToolReturned, delivery);
                await RecordHostAsync(tx, observed, EventCapabilities.ToolDelivery, ct);
                return (new Packet(packet, [revision]), null);
            }, ct);
            if (issued.Packet is { } packet) return packet;
            waitingFor = issued.WaitingFor;
            // Native stdout and MCP arrive independently. Release the writer so the echo can commit.
            if (Stopwatch.GetElapsedTime(started) >= TimeSpan.FromSeconds(2))
                throw Error(MindStoreError.Forbidden, "Claude did not acknowledge the original Overseer request.");
            await Task.Delay(TimeSpan.FromMilliseconds(50), ct).ConfigureAwait(false);
        }
    }

    public Task<Revision> ProposeRevisionAsync(SessionRef by, string key, string text, EvidenceRef[] evidence, CancellationToken ct) =>
        ProposeRevisionAsync(by, key, text, evidence, null, ct);

    public Task<Revision> ProposeRevisionAsync(SessionRef by, string key, string text, EvidenceRef[] evidence, string? kind, CancellationToken ct) =>
        ProposeRevisionAsync(by, key, text, evidence, kind, null, ct);

    public async Task<Revision> ProposeRevisionAsync(SessionRef by, string key, string text, EvidenceRef[] evidence, string? kind, string? scope,
        CancellationToken ct)
    {
        ValidateSessionRef(by);
        SceneEventValidation.Identifier(key);
        MindPolicy.ValidateText(text);
        if (evidence is null || evidence.Length > ContractLimits.MaxEvidenceReferences)
            throw Error(MindStoreError.InvalidInput, "Invalid evidence bounds.");
        if (kind is not null && !DecisionKind.IsKnown(kind)) throw Error(MindStoreError.InvalidInput, "Unknown decision kind.");
        if (scope is not null && !DecisionScope.IsProposable(scope)) throw Error(MindStoreError.InvalidInput, "Unknown decision scope.");
        var forTask = scope == DecisionScope.Task;
        return await WriteAsync(async tx =>
        {
            var harness = await SessionHarnessAsync(tx, by.Session);
            var id = NewId("revision:");
            var at = DateTimeOffset.UtcNow;
            // The kind is recorded only by the proposal that creates its key. An existing key keeps its own kind.
            var existing = await DecisionKindAsync(tx, key);
            object decision = existing is null && kind is not null ? new { key, kind } : new { key };
            if (forTask)
            {
                // A task item is kept for the proposing session's own task (W5). It is created with its kind and waits for the
                // composer; a later proposal names the same task, and only a key that task already keeps.
                var task = await SessionTaskAsync(tx, by.Session) ?? throw Error(MindStoreError.Forbidden, "This session has no task to keep an item for.");
                var owner = await DecisionScopeAsync(tx, key);
                if (owner is not null && owner != (DecisionScope.Task, task))
                    throw Error(MindStoreError.Conflict, "This key is kept for a different scope.");
                decision = existing is null ? new { key, kind = kind ?? DecisionKind.Rule, scope = DecisionScope.Task, task }
                    : new { key, scope = DecisionScope.Task, task };
            }
            var observed = HostEvent(by.Session, harness, SceneKind.InputNeeded, new
            {
                Decision = decision, Revision = new { id, text, basis = "agent-inferred", state = "proposed", at },
                PROPOSED_BY = by.Session, SUPPORTED_BY = evidence.Select(item => item.Check).ToArray()
            }, at: at);
            await RecordHostAsync(tx, observed, EventCapabilities.Proposals, ct);
            var row = await Require(tx, "MATCH (r:Revision {id:$id}) RETURN r", id);
            return RevisionFrom(row["r"].As<INode>(), (await HeadAsync(tx, key))?.Id == id) with
            { Kind = DecisionKind.Read(await DecisionKindAsync(tx, key)), Scope = (await DecisionScopeAsync(tx, key))?.Scope ?? DecisionScope.Workspace };
        }, ct);
    }

    public async Task<Revision> ApproveRevisionAsync(string revisionId, InteractionRef yourWords, CancellationToken ct)
    {
        SceneEventValidation.Identifier(revisionId);
        SceneEventValidation.Identifier(yourWords.Id);
        var result = await WriteAsync(async tx =>
        {
            var words = (await Require(tx, "MATCH (i:Interaction {id:$id}) RETURN i", yourWords.Id))["i"].As<INode>();
            var provenance = await Rows(tx, "MATCH (e:SceneEvent {workspace:$workspace,interaction:$interaction,composerWords:true}) RETURN e.seq AS seq", new { workspace = options.Workspace, interaction = yourWords.Id });
            if (words["author"].As<string>() != "you" || provenance.Count == 0)
                throw Error(MindStoreError.Forbidden, "Approval requires trusted composer-origin words.");
            var previous = await Rows(tx, "MATCH (a:LedgerApproval {candidate:$candidate,interaction:$interaction}) RETURN a.snapshot AS snapshot,a.targetKind AS targetKind,a.key AS key", new { candidate = revisionId, interaction = yourWords.Id });
            if (previous.Count > 0)
            {
                // Operational retries return the immutable authorized result; explicit recovery owns publication.
                // The durable target kind, not the candidate ID or current mutable state, selects this behavior.
                var prior = previous.Single();
                return (Revision: JsonSerializer.Deserialize<Revision>(prior["snapshot"].As<string>())! with
                    { Kind = await DecisionKindAsync(tx, prior["key"].As<string>()), Scope = (await DecisionScopeAsync(tx, prior["key"].As<string>()))?.Scope },
                    Recover: prior["targetKind"]?.ToString() != "file-candidate");
            }
            var file = await FileCandidateAsync(tx, revisionId);
            if (file is not null)
            {
                var (_, key) = await FileCandidateSourceAsync(tx, file);
                var id = NewId("revision:"); var fileAt = DateTimeOffset.UtcNow;
                var fileInteraction = new { id = yourWords.Id, author = "you", text = words["text"].As<string>(), at = Date(words["at"]) };
                var fileEvent = HostEvent(null, HarnessId.None, SceneKind.InputAnswered, new
                {
                    Decision = new { key }, Candidate = new { id = revisionId }, SUPERSEDES = file.ExpectedHead,
                    Revision = new { id, fileInteraction.text, basis = "user-stated", state = "approved", at = fileAt }, Interaction = fileInteraction
                }, "host:approval:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(revisionId + "\0" + yourWords.Id))).ToLowerInvariant(), fileAt);
                await RecordHostAsync(tx, fileEvent, EventCapabilities.Approval, ct);
                return (Revision: new Revision(id, fileInteraction.text, "user-stated", "approved", fileAt, true)
                    { Kind = await DecisionKindAsync(tx, key), Scope = (await DecisionScopeAsync(tx, key))?.Scope }, Recover: true);
            }
            var proposal = await Rows(tx, "MATCH (p:LedgerProposal {revision:$candidate}), (r:Revision {id:$candidate})-[:PROPOSED_BY]->(s:Session)-[:RUN_ON]->(h:Harness) RETURN p.key AS key,s.id AS session,h.id AS harness", new { candidate = revisionId });
            if (proposal.Count != 1) throw Error(MindStoreError.NotFound, "Candidate proposal does not exist.");
            var issued = await Rows(tx, "MATCH (:Packet)-[:INCLUDES]->(r:Revision {id:$id}) RETURN count(r) AS count", new { id = revisionId });
            var usedHead = await Rows(tx, "MATCH (r:Revision {id:$id}) WHERE EXISTS { (:Decision)-[:HEAD]->(r) } OR EXISTS { (:Revision)-[:SUPERSEDES]->(r) } RETURN r", new { id = revisionId });
            var resultId = MindPolicy.ShouldCreateApprovalRevision(usedHead.Count > 0, issued.Single()["count"].As<long>() > 0) ? NewId("revision:") : revisionId;
            var interaction = new { id = yourWords.Id, author = "you", text = words["text"].As<string>(), at = Date(words["at"]) };
            var at = DateTimeOffset.UtcNow;
            var source = "host:approval:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(revisionId + "\0" + yourWords.Id))).ToLowerInvariant();
            var observed = HostEvent(proposal[0]["session"].As<string>(), HarnessValue(proposal[0]["harness"].As<string>()), SceneKind.InputAnswered, new
            {
                Decision = new { key = proposal[0]["key"].As<string>() }, Candidate = new { id = revisionId },
                Revision = new { id = resultId, interaction.text, basis = "user-stated", state = "approved", at }, Interaction = interaction
            }, source, at);
            await RecordHostAsync(tx, observed, EventCapabilities.Approval, ct);
            return (Revision: new Revision(resultId, interaction.text, "user-stated", "approved", at, true)
                { Kind = await DecisionKindAsync(tx, proposal[0]["key"].As<string>()), Scope = (await DecisionScopeAsync(tx, proposal[0]["key"].As<string>()))?.Scope },
                Recover: true);
        }, ct);
        if (result.Recover) await RecoverExportsAsync(ct);
        return result.Revision;
    }

    private async Task RecordHostAsync(IAsyncQueryRunner tx, SceneEvent observed, EventCapabilities capability, CancellationToken ct)
    {
        var context = new EventContext(options.Workspace, observed.Session, observed.Harness, "mind-host", Observed.Observed, capability | EventCapabilities.HostIdentity);
        ValidateContext(observed, context);
        await RecordInTransactionAsync(tx, observed, context, ct);
    }

    private SceneEvent HostEvent(string? session, HarnessId harness, SceneKind kind, object payload, string? source = null, DateTimeOffset? at = null) =>
        new(0, source ?? NewId("host:event:"), at ?? DateTimeOffset.UtcNow, options.Workspace, session, harness, kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));

    private void ValidateSessionRef(SessionRef session)
    {
        SceneEventValidation.Identifier(session.Session);
        if (session.Workspace != options.Workspace) throw Error(MindStoreError.Forbidden, "Session belongs to another workspace.");
    }
    private static async Task<HarnessId> SessionHarnessAsync(IAsyncQueryRunner tx, string session)
    {
        var row = await Require(tx, "MATCH (s:Session {id:$id})-[:RUN_ON]->(h:Harness) RETURN h.id AS harness", session);
        return HarnessValue(row["harness"].As<string>());
    }
    private static HarnessId HarnessValue(string id) => id switch
    {
        "copilot" => HarnessId.Copilot, "claude-code" => HarnessId.ClaudeCode, "codex" => HarnessId.Codex,
        _ => throw Error(MindStoreError.DataIntegrityError, "Session has an unknown registered harness.")
    };
}
