using System.Text.Json;
using Constellate.Contracts;
using Constellate.Mind;
using Neo4j.Driver;

namespace Constellate.Store.Relate;

public sealed partial class RelateMindStore
{
    private async Task<bool> ProjectAsync(IAsyncQueryRunner tx, SceneEvent e, EventContext context, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var p = e.Payload;
        var common = new { workspace = options.Workspace, session = e.Session, at = e.At.ToString("O") };
        if (p.TryGetProperty("handoverProtocol", out _))
        {
            await ProjectHandoffAsync(tx, e);
            return true;
        }
        switch (e.Kind)
        {
            case SceneKind.SettingsChanged:
                // RB1 is canonical workspace setting state, not bootstrap or a story graph entity.
                if (p.TryGetProperty("resetBalanceProtocol", out _)) await RequireWorkspace(tx);
                else await BootstrapAsync(tx, e);
                break;
            case SceneKind.TaskCreated:
                await RequireWorkspace(tx);
                await CreateTaskAsync(tx, p.GetProperty("Task"));
                break;
            case SceneKind.TaskContinued:
                await RequireWorkspace(tx);
                await ProjectTaskContinuationAsync(tx, e);
                break;
            case SceneKind.TaskFinished:
            case SceneKind.SessionEndRequested:
            case SceneKind.TaskArchiveChanged:
                await ProjectTaskLifecycleAsync(tx, e);
                break;
            case SceneKind.SessionCommandRequested:
                await ProjectSessionCommandRequestAsync(tx, e);
                break;
            case SceneKind.SessionCommandObserved:
                await ProjectSessionCommandObservationAsync(tx, e);
                break;
            case SceneKind.SessionStarted:
                await RequireWorkspace(tx);
                await Absent(tx, "MATCH (s:Session {id:$id}) RETURN s", e.Session!);
                var harness = HarnessKey(e.Harness);
                await Require(tx, "MATCH (h:Harness {id:$id}) RETURN h", harness);
                if (p.TryGetProperty("Task", out var task))
                {
                    await RequireActiveTask(tx, Text(task, "id"));
                    await RequireRequestedSessionAsync(tx, e.Session!, Text(task, "id"), context);
                }
                await Run(tx, "MATCH (h:Harness {id:$harness}) CREATE (s:Session {id:$session,started:datetime($at)}) SET s.role=$role CREATE (s)-[:RUN_ON]->(h)",
                    new { common.session, common.at, harness, role = OptionalText(p, "role") });
                if (p.TryGetProperty("Task", out task))
                    await Run(tx, "MATCH (s:Session {id:$session}), (t:Task {id:$task}) CREATE (s)-[:WORKS_ON]->(t)", new { common.session, task = Text(task, "id") });
                break;
            case SceneKind.SessionEnded:
                await RequireSession(tx, e.Session!, e.Harness);
                var ended = (await Rows(tx, "MATCH (s:Session {id:$session}) RETURN s.ended AS ended", common)).Single()["ended"];
                if (ended is not null && Date(ended) != e.At) throw Error(MindStoreError.Conflict, "Session already ended at a different time.");
                await Run(tx, "MATCH (s:Session {id:$session}) SET s.ended=datetime($at)", common);
                break;
            case SceneKind.ArtifactCommitObserved:
                return await ProjectArtifactCommitAsync(tx, e, context, ct);
            case SceneKind.RuleRetentionChanged:
                await ProjectRuleRetentionAsync(tx, p);
                break;
            case SceneKind.PersonalItemOverlaid:
                await ProjectPersonalOverlayAsync(tx, e);
                break;
            case SceneKind.OverseerPermissionChanged:
                await ProjectOverseerPermissionAsync(tx, e);
                break;
            case SceneKind.RuleRetractionChanged:
                return await ProjectRuleRetractionAsync(tx, e, ct);
            case SceneKind.WorktreeObserved:
                await ProjectWorktreeAsync(tx, e, context);
                break;
            case SceneKind.RunStarted:
            case SceneKind.RunMemberStarted:
            case SceneKind.RunMemberEnded:
            case SceneKind.RunEnded:
                await ProjectRunAsync(tx, e, context);
                break;
            case SceneKind.ToolReturned:
            case SceneKind.InputAnswered when p.TryGetProperty("Packet", out _):
                await DeliverAsync(tx, e);
                break;
            case SceneKind.FileWritten:
                await RequireSession(tx, e.Session!, e.Harness);
                var artifacts = p.GetProperty("Artifact");
                foreach (var artifact in artifacts.ValueKind == JsonValueKind.Array ? artifacts.EnumerateArray().ToArray() : [artifacts])
                {
                    var id = Text(artifact, "id");
                    await Absent(tx, "MATCH (a:Artifact {id:$id}) RETURN a", id);
                    await Run(tx, "MATCH (s:Session {id:$session}) CREATE (a:Artifact {id:$id,path:$path,digest:$digest,observedSequence:$sequence}) SET a.commit=$commit CREATE (s)-[:PRODUCED]->(a)",
                        new { common.session, id, path = Text(artifact, "path"), digest = Text(artifact, "digest"), commit = OptionalText(artifact, "commit"), sequence = e.Seq });
                }
                if (p.TryGetProperty("SUPERSEDES", out var oldArtifact))
                {
                    var old = oldArtifact.GetString()!;
                    var id = Text(artifacts.ValueKind == JsonValueKind.Array ? artifacts[0] : artifacts, "id");
                    await Require(tx, "MATCH (a:Artifact {id:$id}) RETURN a", old);
                    if (old == id) throw Error(MindStoreError.Conflict, "Artifact cannot supersede itself.");
                    await Run(tx, "MATCH (a:Artifact {id:$id}), (old:Artifact {id:$old}) CREATE (a)-[:SUPERSEDES]->(old)", new { id, old });
                }
                break;
            case SceneKind.CheckRecorded:
                await RequireWorkspace(tx);
                var check = p.GetProperty("Check");
                var target = Text(p.GetProperty("Artifact"), "id");
                var kind = OptionalText(check, "kind");
                var observedDigest = OptionalText(check, "observedDigest");
                if (kind == Check.FileDigestKind)
                {
                    var artifactRows = await Rows(tx, "MATCH (a:Artifact {id:$id}) RETURN a.digest AS digest", new { id = target });
                    if (artifactRows.Count == 0) throw Error(MindStoreError.NotFound, "Artifact version does not exist.");
                    var expectedDigest = artifactRows.Single()["digest"].As<string?>();
                    if (!SceneEventValidation.IsFullSha256Digest(expectedDigest))
                        throw Error(MindStoreError.InvalidInput, "A file digest check requires an exact recorded artifact digest.");
                    if (check.GetProperty("passed").GetBoolean() != (expectedDigest == observedDigest))
                        throw Error(MindStoreError.Conflict, "File check result does not match the recorded and measured digests.");
                }
                else await Require(tx, "MATCH (a:Artifact {id:$id}) RETURN a", target);
                var existingCheck = await Rows(tx, "MATCH (c:Check {id:$id}) OPTIONAL MATCH (c)-[:CHECKED_AGAINST]->(a:Artifact) RETURN c,a.id AS artifact", new { id = Text(check, "id") });
                if (existingCheck.Count > 0)
                {
                    if (existingCheck.Count != 1 || existingCheck[0]["artifact"].As<string?>() != target || !SameCheck(existingCheck[0]["c"].As<INode>(), check))
                        throw Error(MindStoreError.Conflict, "Check identity already contains different measured evidence.");
                    return false; // A distinct source observation gets its own raw receipt, without duplicate graph effects.
                }
                await Run(tx, "MATCH (a:Artifact {id:$artifact}) CREATE (c:Check {id:$id,passed:$passed,at:datetime($at)}) SET c.faultRow=$faultRow,c.boundary=$boundary,c.rowCount=$rowCount,c.missing=$missing,c.kind=$kind,c.observedDigest=$observedDigest CREATE (c)-[:CHECKED_AGAINST]->(a)",
                    new { artifact = target, id = Text(check, "id"), passed = check.GetProperty("passed").GetBoolean(), common.at,
                        faultRow = check.TryGetProperty("faultRow", out var fault) ? (long?)fault.GetInt32() : null,
                        boundary = OptionalText(check, "boundary"), rowCount = check.TryGetProperty("rowCount", out var count) ? (long?)count.GetInt64() : null, kind, observedDigest,
                        missing = check.TryGetProperty("missing", out var missing) ? missing.EnumerateArray().Select(item => item.GetInt64()).ToArray() : null });
                break;
            case SceneKind.InputNeeded:
                await ProposeEventAsync(tx, e);
                break;
            case SceneKind.InputAnswered:
                return await ApproveEventAsync(tx, e, ct);
            case SceneKind.TurnEnded:
                if (e.Session is not null) await RequireSession(tx, e.Session, e.Harness);
                else await RequireWorkspace(tx);
                await CaptureWordsAsync(tx, p.GetProperty("Interaction"));
                break;
            case SceneKind.FileCaptureStopped:
                // That the session's file recording stopped (issue 2): the event itself, in order, linked to its session.
                await RequireSession(tx, e.Session!, e.Harness);
                break;
            case SceneKind.InterimWordsObserved:
                // What the session's agent wrote while it worked, as written, said by that session; never a rule's words.
                await RequireSession(tx, e.Session!, e.Harness);
                var said = p.GetProperty("Interaction");
                await Absent(tx, "MATCH (i:Interaction {id:$id}) RETURN i", Text(said, "id"));
                await Run(tx, "MATCH (s:Session {id:$session}) CREATE (s)-[:SAID]->(:Interaction {id:$id,author:$author,text:$text,at:datetime($at),interim:true})",
                    new { common.session, id = Text(said, "id"), author = Text(said, "author"), text = Text(said, "text"), at = Text(said, "at") });
                break;
        }
        return true;
    }

    private async Task ProjectRuleRetentionAsync(IAsyncQueryRunner tx, JsonElement payload)
    {
        var id = Text(payload.GetProperty("Revision"), "id");
        await WorkspaceRuleTextAsync(tx, id);
        await Run(tx, "MATCH (r:Revision {id:$id}) SET r.pinned=$pinned", new { id, pinned = payload.GetProperty("pinned").GetBoolean() });
    }

    private async Task<string?> WorkspaceRuleTextAsync(IAsyncQueryRunner tx, string id)
    {
        var owners = await Rows(tx, """
            MATCH (:Workspace {id:$workspace})-[:HAS_DECISION]->(d:Decision)-[:HEAD]->(:Revision)
                -[:SUPERSEDES*0..]->(r:Revision {id:$id})
            RETURN DISTINCT d.key AS key,r.text AS text
            """, new { workspace = options.Workspace, id });
        if (owners.Count == 0) throw Error(MindStoreError.NotFound, "The revision is absent from the workspace rule history.");
        if (owners.Count != 1) throw Error(MindStoreError.DataIntegrityError, "The revision belongs to more than one workspace rule.");
        return owners[0]["text"].As<string?>();
    }

    private async Task BootstrapAsync(IAsyncQueryRunner tx, SceneEvent e)
    {
        var p = e.Payload;
        if (p.TryGetProperty("Workspace", out var w))
        {
            await Absent(tx, "MATCH (w:Workspace {id:$id}) RETURN w", Text(w, "id"));
            await Run(tx, "CREATE (:Workspace {id:$id,name:$name})", new { id = Text(w, "id"), name = Text(w, "name") });
        }
        await RequireWorkspace(tx);
        if (p.TryGetProperty("Task", out var task)) await CreateTaskAsync(tx, task);
        if (p.TryGetProperty("Harness", out var h))
        {
            if (Text(h, "id") != HarnessKey(e.Harness)) throw Error(MindStoreError.InvalidInput, "Bootstrap harness does not match registered harness.");
            await Absent(tx, "MATCH (h:Harness {id:$id}) RETURN h", Text(h, "id"));
            await Run(tx, "CREATE (:Harness {id:$id,name:$name})", new { id = Text(h, "id"), name = Text(h, "name") });
        }
        if (p.TryGetProperty("Decision", out var d))
        {
            var r = p.GetProperty("Revision");
            var key = Text(d, "key");
            await Absent(tx, "MATCH (d:Decision {key:$id}) RETURN d", key);
            await Absent(tx, "MATCH (r:Revision {id:$id}) RETURN r", Text(r, "id"));
            await Run(tx, "MATCH (w:Workspace {id:$workspace}) CREATE (d:Decision {key:$key,scope:$scope}), (r:Revision {id:$id,text:$text,basis:$basis,state:$state,at:datetime($at)}) CREATE (w)-[:HAS_DECISION]->(d), (d)-[:HEAD]->(r)",
                new { workspace = options.Workspace, key, scope = OptionalText(d, "scope") ?? "workspace", id = Text(r, "id"), text = Text(r, "text"), basis = Text(r, "basis"), state = OptionalText(r, "state") ?? "proposed", at = Text(r, "at") });
        }
    }

    private async Task CreateTaskAsync(IAsyncQueryRunner tx, JsonElement task)
    {
        var id = Text(task, "id");
        await Absent(tx, "MATCH (t:Task {id:$id}) RETURN t", id);
        await Run(tx, "MATCH (w:Workspace {id:$workspace}) CREATE (t:Task {id:$id,goal:$goal}) CREATE (w)-[:HAS_TASK]->(t)",
            new { workspace = options.Workspace, id, goal = Text(task, "goal") });
    }

    private async Task DeliverAsync(IAsyncQueryRunner tx, SceneEvent e)
    {
        await RequireSession(tx, e.Session!, e.Harness);
        var p = e.Payload;
        var packet = Text(p.GetProperty("Packet"), "id");
        var r = p.GetProperty("Revision");
        var revisions = r.ValueKind == JsonValueKind.Array ? r.EnumerateArray().ToArray() : [r];
        var revisionIds = revisions.Select(revision => Text(revision, "id")).ToArray();
        await RequireDeliveryInputsAsync(tx, packet, revisionIds);
        if (p.TryGetProperty("key", out var key))
        {
            // What this session may be given is decided by the one delivery statement (W5): the workspace's item, its task's
            // own item, or the owner's personal item when no local item uses the key.
            var task = await SessionTaskAsync(tx, e.Session!);
            var head = Delivered(await DeliverableAsync(tx, task)).SingleOrDefault(item => item.Key == key.GetString())?.Revision;
            if (head is null || Text(r, "id") != head.Id) throw Error(MindStoreError.Conflict, "Delivery must issue the current decision head.");
            var linked = OptionalText(p, "OverseerCommand");
            if (e.Harness == HarnessId.ClaudeCode)
            {
                var authorized = await AuthorizedOverseerReadAsync(tx, e.Session!, key.GetString()!, head.Id);
                if (authorized.AwaitingEcho || authorized.Command != linked)
                    throw Error(MindStoreError.Forbidden, "The packet does not match the active Overseer request.");
            }
            if (linked is not null) await BindOverseerPacketAsync(tx, e.Session!, linked, packet);
        }
        await CreateDeliveryAsync(tx, e.Session!, packet, Text(p, "basis"), e.At, revisionIds);
    }

    private async Task RequireDeliveryInputsAsync(IAsyncQueryRunner tx, string packet, IReadOnlyList<string> revisions, bool alreadyAdmitted = false)
    {
        await Absent(tx, "MATCH (p:Packet {id:$id}) RETURN p", packet);
        foreach (var id in revisions)
        {
            var row = await Require(tx, "MATCH (r:Revision {id:$id}) RETURN r", id);
            if (!alreadyAdmitted) RequireDeliverable(row["r"].As<INode>());
        }
    }

    private async Task CreateDeliveryAsync(IAsyncQueryRunner tx, string session, string packet, string basis, DateTimeOffset time,
        IReadOnlyList<string> revisions, long? acknowledgedSequence = null)
    {
        await Run(tx, "MATCH (s:Session {id:$session}) CREATE (p:Packet {id:$packet}) SET p.acknowledgedSequence=$acknowledgedSequence CREATE (s)-[:RECEIVED {basis:$basis,at:datetime($at)}]->(p)",
            new { session, packet, basis, at = time.ToString("O"), acknowledgedSequence });
        foreach (var revision in revisions)
            await Run(tx, "MATCH (p:Packet {id:$packet}), (r:Revision {id:$revision}) CREATE (p)-[:INCLUDES]->(r)", new { packet, revision });
    }

    private async Task ProposeEventAsync(IAsyncQueryRunner tx, SceneEvent e)
    {
        await RequireSession(tx, e.Session!, e.Harness);
        var p = e.Payload;
        if (Text(p, "PROPOSED_BY") != e.Session) throw Error(MindStoreError.Forbidden, "Proposal belongs to another session.");
        var decision = p.GetProperty("Decision");
        var key = Text(decision, "key");
        var kind = OptionalText(decision, "kind");
        var revision = p.GetProperty("Revision");
        var id = Text(revision, "id");
        await Absent(tx, "MATCH (r:Revision {id:$id}) RETURN r", id);
        var head = await HeadAsync(tx, key);
        var owner = await DecisionScopeAsync(tx, key);
        var exists = head is not null || owner is not null;
        // A kind is kept only by the proposal that creates its key (W4). Such a proposal, and any later one on a key that
        // still has no head, waits for the composer. Only a first proposal without a kind installs an assumption.
        if (kind is not null && exists) throw Error(MindStoreError.Conflict, "A decision kind is set only by the proposal that creates its key.");
        // A task item (W5) is kept for its proposer's own task. Only that task's sessions propose on its key, and a task
        // item never stands as an assumption: it waits for the composer like every item created with a kind.
        var task = OptionalText(decision, "task");
        if (task is not null && await SessionTaskAsync(tx, e.Session!) != task)
            throw Error(MindStoreError.Forbidden, "A task item is kept for its proposer's own task.");
        if (owner is { Scope: DecisionScope.Task } kept && (task is not null ? kept.Task != task : await SessionTaskAsync(tx, e.Session!) != kept.Task) ||
            task is not null && owner is { Scope: not DecisionScope.Task })
            throw Error(MindStoreError.Conflict, "This key is kept for a different scope.");
        var taskItem = task ?? (owner is { Scope: DecisionScope.Task } existingTask ? existingTask.Task : null);
        var waits = head is null && (kind is not null || exists || taskItem is not null);
        var evidence = EvidenceIds(p);
        MindPolicy.ValidateProposal(head is not null, evidence.Length);
        foreach (var check in evidence) await Require(tx, "MATCH (c:Check {id:$id}) RETURN c", check);
        if (head is null)
        {
            await RequireWorkspace(tx);
            if (OptionalText(revision, "text") is null) throw Error(MindStoreError.InvalidInput, "Initial assumption requires its literal text.");
            if (taskItem is null)
                await Run(tx, "MATCH (w:Workspace {id:$workspace}) MERGE (d:Decision {key:$key}) ON CREATE SET d.scope='workspace', d.kind=$kind MERGE (w)-[:HAS_DECISION]->(d)", new { workspace = options.Workspace, key, kind });
            else if ((await Rows(tx, "MATCH (w:Workspace {id:$workspace})-[:HAS_TASK]->(t:Task {id:$task}) MERGE (d:Decision {key:$key}) ON CREATE SET d.scope='task', d.task=$task, d.kind=$kind MERGE (t)-[:HAS_DECISION]->(d) RETURN d.key AS key",
                    new { workspace = options.Workspace, task = taskItem, key, kind = kind ?? DecisionKind.Rule })).Count != 1)
                throw Error(MindStoreError.NotFound, "The task is not registered in this workspace.");
        }
        await Run(tx, "MATCH (s:Session {id:$session}) CREATE (r:Revision {id:$id,state:'proposed'}) SET r.text=$text,r.basis=$basis,r.at=CASE WHEN $at IS NULL THEN null ELSE datetime($at) END,r.scope=$scope CREATE (r)-[:PROPOSED_BY]->(s)",
            new { session = e.Session, id, text = OptionalText(revision, "text"), basis = OptionalText(revision, "basis"), at = OptionalText(revision, "at"),
                scope = taskItem is null ? null : DecisionScope.Task });
        foreach (var check in evidence)
            await Run(tx, "MATCH (r:Revision {id:$id}), (c:Check {id:$check}) CREATE (r)-[:SUPPORTED_BY]->(c)", new { id, check });
        if (head is null && !waits)
            await Run(tx, "MATCH (d:Decision {key:$key}),(r:Revision {id:$id}) SET r.basis='agent-inferred', r.at=datetime($at) CREATE (d)-[:HEAD]->(r)", new { key, id, at = e.At.ToString("O") });
        // The proposal joins the graph in the statement that writes it: its rule, its candidate and its proposer.
        // A waiting proposal was made against no head, so it keeps no expected head.
        var written = await Rows(tx, "MATCH (d:Decision {key:$key}), (r:Revision {id:$id}), (s:Session {id:$session}) CREATE (p:LedgerProposal {revision:$id,key:$key,expectedHead:$expected}) CREATE (d)-[:HAS_PROPOSAL]->(p), (p)-[:PROPOSES]->(r), (p)-[:MADE_BY]->(s) RETURN p.revision AS revision",
            new { id, key, session = e.Session, expected = waits ? null : head?.Id ?? id });
        if (written.Count != 1) throw Error(MindStoreError.DataIntegrityError, "Proposal lost its rule, candidate or proposer.");
    }

    private async Task<bool> ApproveEventAsync(IAsyncQueryRunner tx, SceneEvent e, CancellationToken ct)
    {
        var p = e.Payload;
        var key = Text(p.GetProperty("Decision"), "key");
        var r = p.GetProperty("Revision");
        var id = Text(r, "id");
        var candidateId = p.TryGetProperty("Candidate", out var candidateRef) ? Text(candidateRef, "id") : id;
        var interaction = Text(p.GetProperty("Interaction"), "id");
        var file = await FileCandidateAsync(tx, candidateId);
        if (file is not null) return await ApproveFileEventAsync(tx, e, file, ct);
        if (e.Harness == HarnessId.None) throw Conflict(); // No canonical-only operational-candidate restoration.
        await Require(tx, "MATCH (r:Revision {id:$id}) RETURN r", candidateId);
        var proposals = await Rows(tx, "MATCH (p:LedgerProposal {revision:$id}) RETURN p.key AS key,p.expectedHead AS expected", new { id = candidateId });
        if (proposals.Count != 1 || proposals[0]["key"].As<string>() != key) throw Error(MindStoreError.Conflict, "Approval has no matching proposal.");
        var storedBy = await Rows(tx, "MATCH (r:Revision {id:$id})-[:PROPOSED_BY]->(s:Session) RETURN s.id AS id", new { id = candidateId });
        if (p.TryGetProperty("PROPOSED_BY", out var proposer) && (storedBy.Count != 1 || storedBy[0]["id"].As<string>() != proposer.GetString()))
            throw Error(MindStoreError.Conflict, "Approval proposer differs from the stored proposal.");
        var storedChecks = await Rows(tx, "MATCH (r:Revision {id:$id})-[:SUPPORTED_BY]->(c:Check) RETURN c.id AS id ORDER BY id", new { id = candidateId });
        if (p.TryGetProperty("SUPPORTED_BY", out _) && !storedChecks.Select(row => row["id"].As<string>()).Order(StringComparer.Ordinal).SequenceEqual(EvidenceIds(p).Order(StringComparer.Ordinal)))
            throw Error(MindStoreError.Conflict, "Approval evidence differs from the stored proposal.");
        var priorApproval = await Rows(tx, "MATCH (a:LedgerApproval {candidate:$candidate,interaction:$interaction}) RETURN a.words AS words,a.result AS result,a.key AS key,a.replaces AS replaces,a.snapshot AS snapshot", new { candidate = candidateId, interaction });
        if (priorApproval.Count > 0)
        {
            var committed = JsonSerializer.Deserialize<Revision>(priorApproval[0]["snapshot"].As<string>())!;
            if (priorApproval.Single()["words"].As<string>() != Text(r, "text") || priorApproval[0]["result"].As<string>() != id
                || priorApproval[0]["key"].As<string>() != key || committed.At != r.GetProperty("at").GetDateTimeOffset()
                || (p.TryGetProperty("SUPERSEDES", out var replaces) && replaces.GetString() != priorApproval[0]["replaces"].As<string>()))
                throw Error(MindStoreError.Conflict, "Approval identity already contains a different result.");
            await Require(tx, "MATCH (i:Interaction {id:$id}) RETURN i", interaction);
            await CaptureWordsAsync(tx, p.GetProperty("Interaction"));
            return false;
        }
        var head = await HeadAsync(tx, key);
        // A proposal that waited on a key without a head has no expected head. Its approval installs the first head.
        var expected = proposals[0]["expected"].As<string?>();
        if (expected is null ? head is not null : head is null)
            throw expected is null ? Error(MindStoreError.Conflict, "Decision head changed after proposal.") : Error(MindStoreError.DataIntegrityError, "Decision lost its head.");
        if (head is not null && head.Id != expected) throw Error(MindStoreError.Conflict, "Decision head changed after proposal.");
        if (p.TryGetProperty("SUPERSEDES", out var prior) && prior.GetString() != head?.Id)
            throw Error(MindStoreError.Conflict, "Approval supersession does not match expected head.");
        var issued = await Rows(tx, "MATCH (:Packet)-[:INCLUDES]->(r:Revision {id:$id}) RETURN count(r) AS count", new { id = candidateId });
        var everHead = head?.Id == candidateId || (await Rows(tx, "MATCH (:Revision)-[:SUPERSEDES]->(r:Revision {id:$id}) RETURN count(r) AS count", new { id = candidateId })).Single()["count"].As<long>() > 0;
        var fresh = MindPolicy.ShouldCreateApprovalRevision(everHead, issued.Single()["count"].As<long>() > 0);
        if (fresh != (id != candidateId))
            throw Error(MindStoreError.Conflict, "Approval result identity does not preserve issued revision history.");
        if (fresh)
        {
            await Absent(tx, "MATCH (r:Revision {id:$id}) RETURN r", id);
            await Run(tx, "CREATE (:Revision {id:$id,state:'proposed'})", new { id });
            foreach (var by in storedBy)
                await Run(tx, "MATCH (r:Revision {id:$id}), (s:Session {id:$session}) CREATE (r)-[:PROPOSED_BY]->(s)", new { id, session = by["id"].As<string>() });
            foreach (var evidence in storedChecks)
                await Run(tx, "MATCH (r:Revision {id:$id}), (c:Check {id:$check}) CREATE (r)-[:SUPPORTED_BY]->(c)", new { id, check = evidence["id"].As<string>() });
        }
        await CaptureWordsAsync(tx, p.GetProperty("Interaction"));
        if (head is null)
            await Run(tx, "MATCH (d:Decision {key:$key}), (r:Revision {id:$id}), (i:Interaction {id:$interaction}) WHERE NOT EXISTS { (d)-[:HEAD]->() } SET r.text=$text,r.basis='user-stated',r.state='approved',r.at=datetime($at) CREATE (d)-[:HEAD]->(r), (r)-[:DERIVED_FROM]->(i)",
                new { key, id, interaction, text = Text(r, "text"), at = Text(r, "at") });
        else
            await Run(tx, "MATCH (d:Decision {key:$key})-[edge:HEAD]->(old:Revision), (r:Revision {id:$id}), (i:Interaction {id:$interaction}) DELETE edge SET old.state='superseded',r.text=$text,r.basis='user-stated',r.state='approved',r.at=datetime($at) CREATE (d)-[:HEAD]->(r), (r)-[:SUPERSEDES]->(old), (r)-[:DERIVED_FROM]->(i)",
                new { key, id, interaction, text = Text(r, "text"), at = Text(r, "at") });
        // A task item's revisions stay in the working store, marked with their scope (W5); they never enter .mind/.
        await Run(tx, "MATCH (d:Decision {key:$key})-[:HEAD]->(r:Revision {id:$id}) WHERE d.scope='task' SET r.scope='task'", new { key, id });
        // The approval joins the graph in the statement that writes it: the revision it approved and the proposal it answered.
        var approval = await Rows(tx, "MATCH (r:Revision {id:$result}), (p:LedgerProposal {revision:$candidate}) CREATE (a:LedgerApproval {candidate:$candidate,interaction:$interaction,key:$key,replaces:$replaces,result:$result,words:$words,snapshot:$snapshot}) CREATE (a)-[:APPROVES]->(r), (a)-[:ANSWERS]->(p) RETURN a.result AS result",
            new { candidate = candidateId, interaction, key, replaces = head?.Id, result = id, words = Text(r, "text"), snapshot = JsonSerializer.Serialize(new Revision(id, Text(r, "text"), "user-stated", "approved", e.At, true)) });
        if (approval.Count != 1) throw Error(MindStoreError.DataIntegrityError, "Approval lost its revision or its proposal.");
        return true;
    }

    private static async Task CaptureWordsAsync(IAsyncQueryRunner tx, JsonElement i)
    {
        var id = Text(i, "id");
        var existing = await Rows(tx, "MATCH (i:Interaction {id:$id}) RETURN i", new { id });
        if (existing.Count != 0)
        {
            var node = existing.Single()["i"].As<INode>();
            if (node["text"].As<string>() != Text(i, "text") || node["author"].As<string>() != Text(i, "author") || Date(node["at"]) != DateTimeOffset.Parse(Text(i, "at"), System.Globalization.CultureInfo.InvariantCulture))
                throw Error(MindStoreError.Conflict, "Interaction already contains different words.");
            return;
        }
        await Run(tx, "CREATE (:Interaction {id:$id,author:$author,text:$text,at:datetime($at)})", new { id, author = Text(i, "author"), text = Text(i, "text"), at = Text(i, "at") });
    }

    private async Task RequireWorkspace(IAsyncQueryRunner tx) =>
        _ = await Require(tx, "MATCH (w:Workspace {id:$id}) RETURN w", options.Workspace);
    private async Task RequireActiveTask(IAsyncQueryRunner tx, string id)
    {
        var task = await Require(tx, "MATCH (w:Workspace {id:$workspace})-[:HAS_TASK]->(t:Task {id:$id}) RETURN t.archived AS archived",
            id, options.Workspace);
        if (task["archived"] is true) throw Error(MindStoreError.Conflict, "Restore the task before attaching another session.");
    }
    private static async Task RequireSession(IAsyncQueryRunner tx, string id, HarnessId harness)
    {
        var rows = await Rows(tx, "MATCH (s:Session {id:$id})-[:RUN_ON]->(h:Harness) RETURN h.id AS harness", new { id });
        if (rows.Count == 0) throw Error(MindStoreError.NotFound, "Session was not registered in this workspace.");
        if (rows.Count != 1 || rows[0]["harness"].As<string>() != HarnessKey(harness)) throw Error(MindStoreError.Forbidden, "Session harness differs from its registration.");
    }
    private static async Task<IRecord> Require(IAsyncQueryRunner tx, string query, string id, string? workspace = null)
    {
        var rows = await Rows(tx, query, new { id, workspace });
        if (rows.Count == 0) throw Error(MindStoreError.NotFound, "Referenced ledger identity does not exist.");
        if (rows.Count != 1) throw Error(MindStoreError.DataIntegrityError, "Referenced identity is ambiguous.");
        return rows[0];
    }
    private static async Task Absent(IAsyncQueryRunner tx, string query, string id)
    {
        if ((await Rows(tx, query, new { id })).Count != 0) throw Error(MindStoreError.Conflict, "Ledger identity already exists.");
    }
    private static string[] EvidenceIds(JsonElement payload)
    {
        if (!payload.TryGetProperty("SUPPORTED_BY", out var checks)) return [];
        return checks.ValueKind == JsonValueKind.Array ? checks.EnumerateArray().Select(item => item.GetString()!).Distinct(StringComparer.Ordinal).ToArray() : [checks.GetString()!];
    }
    private static bool SameCheck(INode stored, JsonElement supplied)
    {
        if (stored.Properties.Count != supplied.EnumerateObject().Count()) return false;
        foreach (var field in supplied.EnumerateObject())
        {
            if (!stored.Properties.TryGetValue(field.Name, out var value)) return false;
            var equal = field.Name == "at" ? Date(value) == field.Value.GetDateTimeOffset() : field.Value.ValueKind switch
            {
                JsonValueKind.String => value.As<string>() == field.Value.GetString(),
                JsonValueKind.True or JsonValueKind.False => value.As<bool>() == field.Value.GetBoolean(),
                JsonValueKind.Number => value.As<long>() == field.Value.GetInt64(),
                JsonValueKind.Array => value.As<List<long>>().SequenceEqual(field.Value.EnumerateArray().Select(item => item.GetInt64())),
                _ => false
            };
            if (!equal) return false;
        }
        return true;
    }
    private static string HarnessKey(HarnessId harness) => harness switch
    {
        HarnessId.Copilot => "copilot", HarnessId.ClaudeCode => "claude-code", HarnessId.Codex => "codex", _ => throw Error(MindStoreError.InvalidInput, "Unknown harness.")
    };
    private static Revision RevisionFrom(INode r, bool head = false) => new(r["id"].As<string>(), r["text"].As<string>(), r["basis"].As<string>(), r["state"].As<string>(), Date(r["at"]), head,
        r.Properties.TryGetValue("origin", out var origin) ? SharedMindValidation.Parse<SharedMindOrigin>(origin.As<string>()) : null);
    private async Task<Revision?> HeadAsync(IAsyncQueryRunner tx, string key)
    {
        // The workspace's item for this key, or an item kept for one of its tasks (W5): keys are unique in the store.
        var rows = await Rows(tx, """
            MATCH (d:Decision {key:$key})-[:HEAD]->(r:Revision)
            WHERE EXISTS { (:Workspace {id:$workspace})-[:HAS_DECISION]->(d) } OR EXISTS { (:Workspace {id:$workspace})-[:HAS_TASK]->(:Task)-[:HAS_DECISION]->(d) }
            RETURN r,d.kind AS kind,d.scope AS scope
            """, new { workspace = options.Workspace, key });
        if (rows.Count > 1) throw Error(MindStoreError.DataIntegrityError, "Decision has multiple heads.");
        return rows.Count == 0 ? null : RevisionFrom(rows[0]["r"].As<INode>(), true) with
        { Kind = DecisionKind.Read(rows[0]["kind"].As<string?>()), Scope = DecisionScope.Read(rows[0]["scope"].As<string?>()) };
    }

    /// <summary>The scope of an existing decision, and its task when it is kept for one (W5); null when the key is new.</summary>
    private static async Task<(string Scope, string? Task)?> DecisionScopeAsync(IAsyncQueryRunner tx, string key)
    {
        var rows = await Rows(tx, "MATCH (d:Decision {key:$key}) RETURN d.scope AS scope,d.task AS task", new { key });
        if (rows.Count > 1) throw Error(MindStoreError.DataIntegrityError, "Decision key is ambiguous.");
        return rows.Count == 0 ? null : (DecisionScope.Read(rows[0]["scope"].As<string?>()), rows[0]["task"].As<string?>());
    }

    /// <summary>The stored kind of an existing decision of this workspace, a rule when it has none, or null when the key is new.</summary>
    private async Task<string?> DecisionKindAsync(IAsyncQueryRunner tx, string key)
    {
        var rows = await Rows(tx, "MATCH (d:Decision {key:$key}) RETURN d.kind AS kind", new { key });
        if (rows.Count > 1) throw Error(MindStoreError.DataIntegrityError, "Decision key is ambiguous.");
        return rows.Count == 0 ? null : DecisionKind.Read(rows[0]["kind"].As<string?>());
    }
}
