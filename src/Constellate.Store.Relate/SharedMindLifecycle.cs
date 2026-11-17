using System.Globalization;
using System.Text;
using Constellate.Contracts;
using Neo4j.Driver;

namespace Constellate.Store.Relate;

public sealed partial class RelateMindStore : ISharedMindLifecycle
{
    private sealed record SourceData(MindSourceIdentity Identity, long Version, string PublishedDigest, string ObservedDigest,
        string BaselineDigest, MindGraph Baseline, MindGraph Published, MindGraph Observed, string ImportId, bool Blocked);

    public async Task<MindLoadResult> ReconcileMindAsync(MindSnapshot snapshot, MindSourceContext source, CancellationToken ct)
    {
        if (options.Replay || sharedMind is null || source is null || source.Identity != sharedMind.Identity || source.Identity.Workspace != options.Workspace)
            throw Error(MindStoreError.Forbidden, "Shared-mind lifecycle requires the selected trusted local source.");
        await sharedMind.ValidateAsync(ct);
        snapshot = SharedMindValidation.Snapshot(snapshot, source);
        var request = SharedMindValidation.Json(new { source, snapshot });
        var requestId = "mind-import:" + SharedMindValidation.Key(options.Workspace, source.Identity.SourceId,
            source.ExpectedCheckpointVersion.ToString(CultureInfo.InvariantCulture), snapshot.ObservedDigest);
        return await WriteAsync(async tx =>
        {
            var prior = await Rows(tx, "MATCH (i:SharedMindImport {id:$id}) RETURN i.content AS content,i.result AS result", new { id = requestId });
            if (prior.Count > 1) throw Integrity();
            if (prior.Count == 1)
            {
                if (prior[0]["content"].As<string>() != request) throw Conflict();
                return SharedMindValidation.Parse<MindLoadResult>(prior[0]["result"].As<string>());
            }
            var workspace = await Rows(tx, "MATCH (w:Workspace {id:$id}) RETURN w", new { id = options.Workspace });
            if (workspace.Count != 1) throw Conflict();
            var stored = await SourceAsync(tx, source.Identity.SourceId);
            if ((stored?.Version ?? 0) != source.ExpectedCheckpointVersion) throw Conflict();
            if (stored is not null && (stored.Identity != source.Identity || stored.BaselineDigest != snapshot.BaselineDigest ||
                SharedMindValidation.Json(stored.Baseline) != SharedMindValidation.Json(snapshot.Baseline))) throw Conflict();
            if (stored is not null && stored.ObservedDigest == snapshot.ObservedDigest &&
                SharedMindValidation.Json(stored.Observed) != SharedMindValidation.Json(snapshot.Observed)) throw Conflict();
            var unchanged = stored is not null && stored.ObservedDigest == snapshot.ObservedDigest;
            var imported = new List<string>();
            if (stored is null) imported.AddRange(await EstablishBaselineAsync(tx, snapshot.Baseline, source.Identity, requestId, snapshot.BaselineDigest));
            else await VerifyKnownFactsAsync(tx, stored.Baseline, allowAuthorizedStateChanges: true);
            var published = stored?.Published ?? snapshot.Baseline;
            var notes = await NotesAsync(tx, source.Identity.SourceId);
            var candidates = await CandidatesAsync(tx, source.Identity.SourceId);
            foreach (var candidate in candidates.Where(candidate => candidate.State == MindFileCandidateState.Pending))
            {
                var decision = published.Decisions.SingleOrDefault(item => item.Head == candidate.ExpectedHead);
                if (decision is null || (await HeadAsync(tx, decision.Key))?.Id != candidate.ExpectedHead) throw Conflict();
            }
            if (!unchanged)
            {
                await ReconcileNotesAsync(tx, source.Identity.SourceId, published, snapshot.Observed, notes, candidates);
                var blocked = candidates.Any(candidate => candidate.State == MindFileCandidateState.Pending);
                var version = checked((stored?.Version ?? 0) + 1);
                stored = new(source.Identity, version, stored?.PublishedDigest ?? snapshot.BaselineDigest, snapshot.ObservedDigest,
                    snapshot.BaselineDigest, snapshot.Baseline, published, snapshot.Observed, stored?.ImportId ?? requestId, blocked);
                await SaveSourceAsync(tx, stored);
                await BumpLifecycleAsync(tx);
            }
            var pending = candidates.Where(candidate => candidate.State == MindFileCandidateState.Pending).Select(candidate => candidate.Id).Order(StringComparer.Ordinal).ToArray();
            var result = new MindLoadResult(new(requestId, options.Workspace, source.Identity.SourceId, source.ExpectedCheckpointVersion,
                snapshot.ObservedDigest, stored!.Version, DateTimeOffset.UtcNow),
                pending.Length != 0 ? MindLoadDisposition.PendingReview : imported.Count != 0 ? MindLoadDisposition.Imported : MindLoadDisposition.Unchanged,
                imported.ToArray(), pending);
            await Run(tx, "CREATE (:SharedMindImport {id:$id,workspace:$workspace,source:$source,content:$content,result:$result})",
                new { id = requestId, workspace = options.Workspace, source = source.Identity.SourceId, content = request, result = SharedMindValidation.Json(result) });
            return result;
        }, ct);
    }

    public Task<SharedMindState> ReadSharedMindStateAsync(CancellationToken ct) => WriteAsync(async tx =>
    {
        var state = (await Rows(tx, "MATCH (s:ConstellateSchema {id:'constellate-ledger'}) RETURN s.lifecycleVersion AS version,s.lastSeq AS seq")).Single();
        var rows = await Rows(tx, "MATCH (s:SharedMindSource {workspace:$workspace}) RETURN s.payload AS payload ORDER BY s.source", new { workspace = options.Workspace });
        if (rows.Count > SharedMindLimits.MaxNodes) throw Integrity();
        var sources = new List<MindSourceCheckpoint>(); var claims = new List<ImportedMindClaims>(); var candidates = new List<MindFileCandidate>();
        foreach (var row in rows)
        {
            var source = SharedMindValidation.Parse<SourceData>(row["payload"].As<string>());
            var notes = await NotesAsync(tx, source.Identity.SourceId);
            sources.Add(new(source.Identity, source.Version, source.PublishedDigest, source.ObservedDigest, notes, source.Blocked));
            if (source.Baseline.Revisions.Count != 0) claims.Add(new(source.Identity.SourceId, source.ImportId, source.BaselineDigest, source.Baseline));
            candidates.AddRange((await CandidatesAsync(tx, source.Identity.SourceId)).Where(candidate => candidate.State == MindFileCandidateState.Pending ||
                candidate.State == MindFileCandidateState.Resolved && notes.Any(note => note.Resolution?.CandidateId == candidate.Id)));
        }
        if (sources.Sum(source => source.Notes.Count) + candidates.Count > SharedMindLimits.MaxNodes) throw Integrity();
        var snapshot = new SharedMindState(state["version"].As<long>(), state["seq"].As<long>(), sources.ToArray(), claims.ToArray(), candidates.ToArray());
        if (Encoding.UTF8.GetByteCount(SharedMindValidation.Json(snapshot)) > SharedMindLimits.MaxMaterializedBytes) throw Integrity();
        return snapshot;
    }, ct);

    private async Task<IReadOnlyList<string>> EstablishBaselineAsync(IAsyncQueryRunner tx, MindGraph baseline, MindSourceIdentity source, string importId, string digest)
    {
        var count = (await Rows(tx, "MATCH (n) WHERE n:Decision OR n:Revision OR n:Interaction RETURN count(n) AS count")).Single()["count"].As<long>();
        if (count != 0)
        {
            await VerifyKnownFactsAsync(tx, baseline, allowAuthorizedStateChanges: false);
            foreach (var decision in baseline.Decisions)
                if ((await HeadAsync(tx, decision.Key))?.Id != decision.Head) throw Conflict();
            return [];
        }
        if (baseline.Revisions.Count != 0 && (source.BaselineCommit is null || source.BaselineTree is null)) throw Conflict();
        foreach (var revision in baseline.Revisions)
        {
            var origin = new SharedMindOrigin(source.SourceId, source.BaselineCommit!, digest, importId, revision.State);
            await Run(tx, "CREATE (:Revision {id:$id,text:$text,basis:$basis,state:$state,at:datetime($at),origin:$origin})",
                new { id = revision.Id, text = revision.Text, basis = revision.Basis, state = revision.State, at = revision.At.ToString("O"), origin = SharedMindValidation.Json(origin) });
        }
        foreach (var interaction in baseline.Interactions)
            await Run(tx, "CREATE (:Interaction {id:$id,author:$author,text:$text,at:datetime($at)})",
                new { id = interaction.Id, author = interaction.Author, text = interaction.Text, at = interaction.At.ToString("O") });
        foreach (var decision in baseline.Decisions)
            await Run(tx, "MATCH (w:Workspace {id:$workspace}),(r:Revision {id:$head}) CREATE (d:Decision {key:$key,scope:$scope}) CREATE (w)-[:HAS_DECISION]->(d),(d)-[:HEAD]->(r)",
                new { workspace = options.Workspace, head = decision.Head, key = decision.Key, scope = decision.Scope });
        foreach (var edge in baseline.Supersedes)
            await Run(tx, "MATCH (r:Revision {id:$newer}),(o:Revision {id:$older}) CREATE (r)-[:SUPERSEDES]->(o)", new { newer = edge.Newer, older = edge.Older });
        foreach (var edge in baseline.Derivations)
            await Run(tx, "MATCH (r:Revision {id:$revision}),(i:Interaction {id:$interaction}) CREATE (r)-[:DERIVED_FROM]->(i)", new { revision = edge.Revision, interaction = edge.Interaction });
        return baseline.Revisions.Select(revision => revision.Id).ToArray();
    }

    private async Task VerifyKnownFactsAsync(IAsyncQueryRunner tx, MindGraph graph, bool allowAuthorizedStateChanges)
    {
        foreach (var revision in graph.Revisions)
        {
            var rows = await Rows(tx, "MATCH (r:Revision {id:$id}) RETURN r", new { id = revision.Id });
            if (rows.Count != 1) throw Conflict();
            var node = rows[0]["r"].As<INode>();
            if (node["text"].As<string>() != revision.Text || node["basis"].As<string>() != revision.Basis || !Date(node["at"]).EqualsExact(revision.At)) throw Conflict();
            if (node["state"].As<string>() != revision.State)
            {
                if (!allowAuthorizedStateChanges || revision.State != "approved" || node["state"].As<string>() != "superseded" ||
                    (await Rows(tx, "MATCH (a:LedgerApproval {replaces:$id}) RETURN a", new { id = revision.Id })).Count == 0) throw Conflict();
            }
            var older = await Rows(tx, "MATCH (:Revision {id:$id})-[:SUPERSEDES]->(o:Revision) RETURN o.id AS id ORDER BY id", new { id = revision.Id });
            if (!older.Select(row => row["id"].As<string>()).SequenceEqual(graph.Supersedes.Where(edge => edge.Newer == revision.Id).Select(edge => edge.Older).Order(StringComparer.Ordinal))) throw Conflict();
            var words = await Rows(tx, "MATCH (:Revision {id:$id})-[:DERIVED_FROM]->(i:Interaction) RETURN i.id AS id ORDER BY id", new { id = revision.Id });
            if (!words.Select(row => row["id"].As<string>()).SequenceEqual(graph.Derivations.Where(edge => edge.Revision == revision.Id).Select(edge => edge.Interaction).Order(StringComparer.Ordinal))) throw Conflict();
        }
        foreach (var interaction in graph.Interactions)
        {
            var rows = await Rows(tx, "MATCH (i:Interaction {id:$id}) RETURN i", new { id = interaction.Id });
            if (rows.Count != 1) throw Conflict(); var node = rows[0]["i"].As<INode>();
            if (node["author"].As<string>() != interaction.Author || node["text"].As<string>() != interaction.Text || !Date(node["at"]).EqualsExact(interaction.At)) throw Conflict();
        }
        foreach (var decision in graph.Decisions)
        {
            var rows = await Rows(tx, "MATCH (:Workspace {id:$workspace})-[:HAS_DECISION]->(d:Decision {key:$key}) RETURN d.scope AS scope", new { workspace = options.Workspace, key = decision.Key });
            if (rows.Count != 1 || rows[0]["scope"].As<string>() != decision.Scope) throw Conflict();
        }
    }

    private async Task ReconcileNotesAsync(IAsyncQueryRunner tx, string source, MindGraph known, MindGraph observed,
        List<MindNoteCheckpoint> checkpoints, List<MindFileCandidate> candidates)
    {
        // Text is the sole permitted semantic difference. Source history and every relationship stay immutable.
        var normalized = observed with
        {
            Revisions = observed.Revisions.Select(revision => known.Revisions.SingleOrDefault(prior => prior.Id == revision.Id) is { } prior ? revision with { Text = prior.Text } : revision).ToArray(),
            Notes = observed.Notes.Select(note => known.Notes.SingleOrDefault(prior => prior.Label == note.Label && prior.Identity == note.Identity) is { } prior ? note with { ContentDigest = prior.ContentDigest } : note).ToArray()
        };
        if (SharedMindValidation.Json(normalized) != SharedMindValidation.Json(known)) throw Conflict();
        foreach (var note in observed.Notes)
        {
            var knownNote = known.Notes.Single(item => item.Label == note.Label && item.Identity == note.Identity);
            var noteId = SharedMindValidation.NoteId(note);
            var index = checkpoints.FindIndex(item => item.NoteIdentity == noteId);
            var previous = index < 0 ? null : checkpoints[index];
            var changed = previous is not null && previous.ObservedContentDigest != note.ContentDigest;
            var generation = changed ? checked(previous!.Generation + 1) : previous?.Generation ?? 0;
            var oldCandidate = previous?.ActiveCandidateId is { } active ? candidates.Single(candidate => candidate.Id == active) : null;
            string? candidateId = null;
            if (note.ContentDigest != knownNote.ContentDigest)
            {
                if (previous?.Resolution is not null && !changed) { continue; }
                if (previous?.Resolution is not null || note.Label != "Revision") throw Conflict();
                var original = known.Revisions.Single(revision => revision.Id == note.Identity);
                var proposal = observed.Revisions.Single(revision => revision.Id == note.Identity);
                if (proposal.Text == original.Text) throw Conflict();
                var decision = known.Decisions.SingleOrDefault(item => item.Head == note.Identity);
                if (decision is null || (await HeadAsync(tx, decision.Key))?.Id != decision.Head) throw Conflict();
                candidateId = "mind-file:" + SharedMindValidation.Key(options.Workspace, source, noteId, generation.ToString(CultureInfo.InvariantCulture), decision.Head,
                    SharedMindSourceBinding.Hash(Encoding.UTF8.GetBytes(proposal.Text)));
                if (oldCandidate is null || oldCandidate.Id != candidateId)
                {
                    var candidate = new MindFileCandidate(candidateId, source, noteId, generation, decision.Head, proposal.Text,
                        SharedMindSourceBinding.Hash(Encoding.UTF8.GetBytes(proposal.Text)), MindFileCandidateState.Pending, null, null);
                    var collision = candidates.SingleOrDefault(item => item.Id == candidateId);
                    if (collision is not null) throw Conflict();
                    candidates.Add(candidate);
                    await Run(tx, "CREATE (:SharedMindFileCandidate {id:$id,workspace:$workspace,source:$source,payload:$payload})",
                        new { id = candidate.Id, workspace = options.Workspace, source, payload = SharedMindValidation.Json(candidate) });
                }
            }
            else if (note.Label == "Revision" && observed.Revisions.Single(revision => revision.Id == note.Identity).Text != known.Revisions.Single(revision => revision.Id == note.Identity).Text)
                throw Conflict(); // Same note digest cannot assert different words.
            if (oldCandidate is not null && oldCandidate.Id != candidateId)
            {
                var retired = oldCandidate with { State = candidateId is null ? MindFileCandidateState.Retired : MindFileCandidateState.Superseded };
                candidates[candidates.IndexOf(oldCandidate)] = retired;
                await SaveCandidateAsync(tx, retired);
            }
            var checkpoint = new MindNoteCheckpoint(noteId, generation, note.ContentDigest, knownNote.ContentDigest, candidateId, previous?.Resolution);
            if (index < 0) checkpoints.Add(checkpoint); else checkpoints[index] = checkpoint;
            await Run(tx, "MERGE (n:SharedMindNote {id:$id}) SET n.workspace=$workspace,n.source=$source,n.payload=$payload",
                new { id = SharedMindValidation.Key(options.Workspace, source, noteId), workspace = options.Workspace, source, payload = SharedMindValidation.Json(checkpoint) });
        }
    }

    private async Task<SourceData?> SourceAsync(IAsyncQueryRunner tx, string source)
    {
        var rows = await Rows(tx, "MATCH (s:SharedMindSource {workspace:$workspace,source:$source}) RETURN s.payload AS payload", new { workspace = options.Workspace, source });
        return rows.Count switch { 0 => null, 1 => SharedMindValidation.Parse<SourceData>(rows[0]["payload"].As<string>()), _ => throw Integrity() };
    }
    private async Task<List<MindNoteCheckpoint>> NotesAsync(IAsyncQueryRunner tx, string source) =>
        (await Rows(tx, "MATCH (n:SharedMindNote {workspace:$workspace,source:$source}) RETURN n.payload AS payload ORDER BY n.id", new { workspace = options.Workspace, source }))
        .Select(row => SharedMindValidation.Parse<MindNoteCheckpoint>(row["payload"].As<string>())).ToList();
    private async Task<List<MindFileCandidate>> CandidatesAsync(IAsyncQueryRunner tx, string source) =>
        (await Rows(tx, "MATCH (c:SharedMindFileCandidate {workspace:$workspace,source:$source}) RETURN c.payload AS payload ORDER BY c.id", new { workspace = options.Workspace, source }))
        .Select(row => SharedMindValidation.Parse<MindFileCandidate>(row["payload"].As<string>())).ToList();
    private Task SaveSourceAsync(IAsyncQueryRunner tx, SourceData source) => Run(tx,
        "MERGE (s:SharedMindSource {id:$id}) SET s.workspace=$workspace,s.source=$source,s.identity=$identity,s.directory=$directory,s.payload=$payload",
        new { id = SharedMindValidation.Key(options.Workspace, source.Identity.SourceId), workspace = options.Workspace, source = source.Identity.SourceId,
            identity = SharedMindValidation.Json(source.Identity), directory = sharedMind!.MindDirectory, payload = SharedMindValidation.Json(source) });
    private Task SaveCandidateAsync(IAsyncQueryRunner tx, MindFileCandidate candidate) => Run(tx,
        "MATCH (c:SharedMindFileCandidate {id:$id}) SET c.payload=$payload", new { id = candidate.Id, payload = SharedMindValidation.Json(candidate) });
    private static Task BumpLifecycleAsync(IAsyncQueryRunner tx) => Run(tx,
        "MATCH (s:ConstellateSchema {id:'constellate-ledger'}) SET s.lifecycleVersion=s.lifecycleVersion+1");
    private static MindStoreException Conflict() => new(MindStoreError.Conflict, "Shared-mind source conflicts with its pinned or current facts.");
    private static MindStoreException Integrity() => new(MindStoreError.DataIntegrityError, "Shared-mind lifecycle state is unavailable or inconsistent.");
}
