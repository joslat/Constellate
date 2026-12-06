using System.Globalization;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Neo4j.Driver;

namespace Constellate.Store.Relate;

public sealed partial class RelateMindStore
{
    private async Task<MindFileCandidate?> FileCandidateAsync(IAsyncQueryRunner tx, string id)
    {
        var rows = await Rows(tx, "MATCH (c:SharedMindFileCandidate {workspace:$workspace,id:$id}) RETURN c.source AS source,c.payload AS payload",
            new { workspace = options.Workspace, id });
        if (rows.Count == 0) return null;
        if (rows.Count != 1) throw Integrity();
        // The ID's spelling is not an authority selector. Ambiguous persistent kinds reject.
        var revisions = await Rows(tx, "MATCH (r:Revision {id:$id}) RETURN r", new { id });
        var proposals = await Rows(tx, "MATCH (p:LedgerProposal {revision:$id}) RETURN p", new { id });
        if (revisions.Count != 0 || proposals.Count != 0) throw Conflict();
        var candidate = SharedMindValidation.Parse<MindFileCandidate>(rows[0]["payload"].As<string>());
        if (candidate.Id != id || candidate.SourceId != rows[0]["source"].As<string>()) throw Integrity();
        return candidate;
    }

    private async Task<(SourceData Source, string Key)> FileCandidateSourceAsync(IAsyncQueryRunner tx, MindFileCandidate candidate)
    {
        if (options.Replay || sharedMind is null || candidate.SourceId != sharedMind.Identity.SourceId)
            throw Error(MindStoreError.Forbidden, "File approval requires its selected trusted live source.");
        var source = await BoundPublicationSourceAsync(tx);
        var notes = source.Published.Notes.Where(note => note.Label == "Revision" && note.Identity == candidate.ExpectedHead &&
            SharedMindValidation.NoteId(note) == candidate.NoteIdentity).ToArray();
        var decisions = source.Published.Decisions.Where(decision => decision.Head == candidate.ExpectedHead).ToArray();
        if (notes.Length != 1 || decisions.Length != 1) throw Conflict();
        return (source, decisions[0].Key);
    }

    private async Task<bool> ApproveFileEventAsync(IAsyncQueryRunner tx, SceneEvent e, MindFileCandidate candidate, CancellationToken ct)
    {
        if (options.Replay || e.Session is not null || e.Harness != HarnessId.None) throw Conflict();
        var payload = e.Payload; var revision = payload.GetProperty("Revision"); var interaction = payload.GetProperty("Interaction");
        var id = Text(revision, "id"); var interactionId = Text(interaction, "id"); var key = Text(payload.GetProperty("Decision"), "key");
        var words = (await Require(tx, "MATCH (i:Interaction {id:$id}) RETURN i", interactionId))["i"].As<INode>();
        var provenance = await Rows(tx, "MATCH (e:SceneEvent {workspace:$workspace,interaction:$interaction,composerWords:true}) RETURN e.seq AS seq",
            new { workspace = options.Workspace, interaction = interactionId });
        if (words["author"].As<string>() != "you" || provenance.Count == 0)
            throw Error(MindStoreError.Forbidden, "Approval requires trusted composer-origin words.");
        if (words["text"].As<string>() != Text(revision, "text")) throw Conflict();
        var prior = await Rows(tx, "MATCH (a:LedgerApproval {candidate:$candidate,interaction:$interaction}) RETURN a.snapshot AS snapshot,a.key AS key,a.replaces AS replaces",
            new { candidate = candidate.Id, interaction = interactionId });
        if (prior.Count != 0)
        {
            var approved = SharedMindValidation.Parse<Revision>(prior.Single()["snapshot"].As<string>());
            if (approved.Id != id || approved.Text != Text(revision, "text") || approved.At != e.At || prior[0]["key"].As<string>() != key ||
                payload.TryGetProperty("SUPERSEDES", out var original) && original.GetString() != prior[0]["replaces"].As<string>()) throw Conflict();
            await CaptureWordsAsync(tx, interaction);
            return false;
        }
        var (source, decisionKey) = await FileCandidateSourceAsync(tx, candidate);
        if (decisionKey != key || candidate.State != MindFileCandidateState.Pending || candidate.ResultRevision is not null || candidate.Interaction is not null) throw Conflict();
        var notes = await NotesAsync(tx, candidate.SourceId);
        var note = notes.SingleOrDefault(item => item.NoteIdentity == candidate.NoteIdentity) ?? throw Conflict();
        var observedNotes = source.Observed.Notes.Where(item => SharedMindValidation.NoteId(item) == candidate.NoteIdentity && item.Label == "Revision" && item.Identity == candidate.ExpectedHead).ToArray();
        var observedRevisions = source.Observed.Revisions.Where(item => item.Id == candidate.ExpectedHead).ToArray();
        var digest = SharedMindSourceBinding.Hash(Encoding.UTF8.GetBytes(candidate.ProposedText));
        var expectedId = "mind-file:" + SharedMindValidation.Key(options.Workspace, candidate.SourceId, candidate.NoteIdentity,
            candidate.NoteGeneration.ToString(CultureInfo.InvariantCulture), candidate.ExpectedHead, digest);
        if (candidate.Id != expectedId || candidate.TextDigest != digest || note.Generation != candidate.NoteGeneration || note.ActiveCandidateId != candidate.Id || note.Resolution is not null ||
            observedNotes.Length != 1 || observedNotes[0].ContentDigest != note.ObservedContentDigest || observedRevisions.Length != 1 || observedRevisions[0].Text != candidate.ProposedText) throw Conflict();
        var head = await HeadAsync(tx, key) ?? throw Conflict();
        if (head.Id != candidate.ExpectedHead || id == candidate.Id || id == head.Id ||
            payload.TryGetProperty("SUPERSEDES", out var replaces) && replaces.GetString() != head.Id) throw Conflict();
        await sharedMind!.ValidateAsync(ct);
        if (SharedMindSourceBinding.Digest(await SharedMindSourceBinding.PublicationFilesAsync(sharedMind.MindDirectory, ct)) != source.ObservedDigest) throw Conflict();
        ct.ThrowIfCancellationRequested();
        await Absent(tx, "MATCH (r:Revision {id:$id}) RETURN r", id);
        await CaptureWordsAsync(tx, interaction);
        await Run(tx, "MATCH (d:Decision {key:$key})-[edge:HEAD]->(old:Revision {id:$expected}), (i:Interaction {id:$interaction}) DELETE edge SET old.state='superseded' CREATE (r:Revision {id:$id,text:$text,basis:'user-stated',state:'approved',at:datetime($at)}) CREATE (d)-[:HEAD]->(r),(r)-[:SUPERSEDES]->(old),(r)-[:DERIVED_FROM]->(i)",
            new { key, expected = head.Id, interaction = interactionId, id, text = Text(revision, "text"), at = e.At.ToString("O") });
        var snapshot = new Revision(id, Text(revision, "text"), "user-stated", "approved", e.At, true);
        // A file candidate has no LedgerProposal: the approval is linked to the revision it approved, and to nothing else.
        var approval = await Rows(tx, "MATCH (r:Revision {id:$result}) CREATE (a:LedgerApproval {candidate:$candidate,interaction:$interaction,key:$key,replaces:$replaces,result:$result,words:$words,snapshot:$snapshot,targetKind:'file-candidate'}) CREATE (a)-[:APPROVES]->(r) RETURN a.result AS result",
            new { candidate = candidate.Id, interaction = interactionId, key, replaces = head.Id, result = id, words = snapshot.Text, snapshot = JsonSerializer.Serialize(snapshot) });
        if (approval.Count != 1) throw Integrity();
        await SaveCandidateAsync(tx, candidate with { State = MindFileCandidateState.Resolved, ResultRevision = id, Interaction = interactionId });
        var resolved = note with { ActiveCandidateId = null, Resolution = new(candidate.Id, candidate.NoteGeneration, note.ObservedContentDigest, id, interactionId) };
        await Run(tx, "MATCH (n:SharedMindNote {id:$id}) SET n.payload=$payload",
            new { id = SharedMindValidation.Key(options.Workspace, candidate.SourceId, note.NoteIdentity), payload = SharedMindValidation.Json(resolved) });
        var pending = (await CandidatesAsync(tx, candidate.SourceId)).Any(item => item.State == MindFileCandidateState.Pending);
        await SaveSourceAsync(tx, source with { Version = checked(source.Version + 1), Blocked = pending });
        await BumpLifecycleAsync(tx);
        return true;
    }
}
