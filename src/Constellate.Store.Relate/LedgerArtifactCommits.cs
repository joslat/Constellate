using System.Security.Cryptography;
using System.Text.Json;
using Constellate.Contracts;
using Neo4j.Driver;

namespace Constellate.Store.Relate;

public sealed partial class RelateMindStore
{
    private static string ArtifactCommitId(ArtifactCommitEventBinding binding) => "gitcommit:" + binding.Repository + ":" + binding.Commit;
    private static string ArtifactCommitKey(ArtifactCommitEventBinding binding) => Convert.ToHexStringLower(
        SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new[] { binding.Artifact, binding.Repository, binding.Commit })));
    private static bool ArtifactCommitText(IReadOnlyDictionary<string, object> properties, string name, string expected) =>
        properties.TryGetValue(name, out var value) && value is string text && text == expected;

    private static Task<List<IRecord>> ArtifactCommitMembershipsAsync(IAsyncQueryRunner tx, ArtifactCommitEventBinding binding) =>
        Rows(tx, "MATCH (a:Artifact {id:$artifact})-[membership:OBSERVED_IN]->(g:GitCommit) WHERE g.id=$id OR (g.repository=$repository AND g.oid=$commit) RETURN membership,g",
            new { artifact = binding.Artifact, id = ArtifactCommitId(binding), repository = binding.Repository, commit = binding.Commit });

    private async Task<IRelationship?> ValidateArtifactCommitAccessAsync(IAsyncQueryRunner tx, SceneEvent observed, EventContext context)
    {
        await RequireWorkspace(tx);
        await RequireSession(tx, observed.Session!, observed.Harness); // An ended original producer remains eligible.
        var binding = context.ArtifactCommit!;
        var artifacts = await Rows(tx, "MATCH (a:Artifact {id:$artifact}) OPTIONAL MATCH (producer:Session)-[:PRODUCED]->(a) RETURN a,producer.id AS producer",
            new { artifact = binding.Artifact });
        if (artifacts.Count == 0) throw Error(MindStoreError.NotFound, "Artifact version does not exist.");
        if (artifacts.Count != 1) throw Error(MindStoreError.DataIntegrityError, "Artifact producer is ambiguous.");
        if (artifacts[0]["producer"] is not string producer || producer != observed.Session)
            throw Error(MindStoreError.Forbidden, "Artifact belongs to a different producer.");
        var artifact = artifacts[0]["a"].As<INode>();
        if (!ArtifactCommitText(artifact.Properties, "path", binding.Path) || !ArtifactCommitText(artifact.Properties, "digest", binding.Digest))
            throw Error(MindStoreError.Forbidden, "Artifact version does not match the Git proof.");
        var commits = await Rows(tx, "MATCH (g:GitCommit {id:$id}) RETURN g", new { id = ArtifactCommitId(binding) });
        if (commits.Count > 1) throw Error(MindStoreError.DataIntegrityError, "Git commit identity is ambiguous.");
        if (commits.Count == 1) RequireArtifactCommitNode(commits[0]["g"].As<INode>(), binding);
        // The original applied observation is independent of edge presence: a fresh source cannot repair lost effects.
        var origins = await Rows(tx, "MATCH (e:SceneEvent {workspace:$workspace,artifactCommitKey:$key,owner:'constellate-git',projection:'applied'}) RETURN e",
            new { workspace = options.Workspace, key = ArtifactCommitKey(binding) });
        if (origins.Count > 1) throw Error(MindStoreError.DataIntegrityError, "Artifact membership has multiple original applied observations.");
        var memberships = await ArtifactCommitMembershipsAsync(tx, binding);
        if (memberships.Count > 1) throw Error(MindStoreError.DataIntegrityError, "Artifact membership is ambiguous.");
        if (memberships.Count == 0)
        {
            if (origins.Count != 0) throw Error(MindStoreError.DataIntegrityError, "Applied Git observation lost its membership effect.");
            return null;
        }
        RequireArtifactCommitNode(memberships[0]["g"].As<INode>(), binding);
        var membership = memberships[0]["membership"].As<IRelationship>();
        if (!ArtifactCommitText(membership.Properties, "path", binding.Path) || !ArtifactCommitText(membership.Properties, "digest", binding.Digest) ||
            !ArtifactCommitText(membership.Properties, "blob", binding.Blob) ||
            !membership.Properties.TryGetValue("byteLength", out var size) || size is not long length || length != binding.ByteLength)
            throw Error(MindStoreError.Conflict, "Artifact membership already contains different byte evidence.");
        // Later observations may have different At/SourceId. The edge retains the first applied event's provenance.
        if (!membership.Properties.TryGetValue("sourceId", out var source) || source is not string sourceId ||
            !membership.Properties.TryGetValue("at", out var at) || at is not ZonedDateTime firstAt)
            throw Error(MindStoreError.DataIntegrityError, "Artifact membership lost its first observation.");
        if (origins.Count != 1) throw Error(MindStoreError.DataIntegrityError, "Artifact membership has no original applied observation.");
        var origin = origins[0]["e"].As<INode>();
        var original = Recorded(origin).Event;
        if (!ArtifactCommitText(origin.Properties, "sourceId", original.SourceId) ||
            !ArtifactCommitText(origin.Properties, "content", SceneEventJson.CanonicalContent(original, Observed.Observed)))
            throw Error(MindStoreError.DataIntegrityError, "Artifact membership original record is inconsistent.");
        if (original.Kind != SceneKind.ArtifactCommitObserved || original.How != Observed.Observed ||
            original.Workspace != options.Workspace || original.Session != observed.Session || original.Harness != observed.Harness ||
            original.SourceId != sourceId || !firstAt.ToDateTimeOffset().EqualsExact(original.At))
            throw Error(MindStoreError.DataIntegrityError, "Artifact membership first observation differs from its ledger record.");
        var originalArtifact = original.Payload.GetProperty("Artifact"); var git = original.Payload.GetProperty("Git");
        if (Text(originalArtifact, "id") != binding.Artifact || Text(originalArtifact, "path") != binding.Path || Text(originalArtifact, "digest") != binding.Digest ||
            Text(git, "repository") != binding.Repository || Text(git, "commit") != binding.Commit || Text(git, "blob") != binding.Blob ||
            git.GetProperty("byteLength").GetInt64() != binding.ByteLength)
            throw Error(MindStoreError.DataIntegrityError, "Artifact membership differs from its original immutable proof.");
        return membership;
    }

    private static void RequireArtifactCommitNode(INode node, ArtifactCommitEventBinding binding)
    {
        if (!ArtifactCommitText(node.Properties, "id", ArtifactCommitId(binding)) ||
            !ArtifactCommitText(node.Properties, "repository", binding.Repository) || !ArtifactCommitText(node.Properties, "oid", binding.Commit))
            throw Error(MindStoreError.DataIntegrityError, "Git commit identity contains different immutable facts.");
    }

    private static void RequireArtifactCommitAppliedEffect(IRelationship? membership, SceneEvent observed)
    {
        if (membership is null || !ArtifactCommitText(membership.Properties, "sourceId", observed.SourceId) ||
            !membership.Properties.TryGetValue("at", out var at) || at is not ZonedDateTime actualAt || !actualAt.ToDateTimeOffset().EqualsExact(observed.At))
            throw Error(MindStoreError.DataIntegrityError, "Applied Git observation lost its exact first membership effect.");
    }

    private async Task<bool> ProjectArtifactCommitAsync(IAsyncQueryRunner tx, SceneEvent observed, EventContext context, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var binding = context.ArtifactCommit!;
        // Current access and any existing effect were validated before receipt lookup in this same transaction.
        if ((await ArtifactCommitMembershipsAsync(tx, binding)).Count != 0) return false;
        await Run(tx, "MERGE (g:GitCommit {id:$id}) ON CREATE SET g.repository=$repository,g.oid=$commit",
            new { id = ArtifactCommitId(binding), repository = binding.Repository, commit = binding.Commit });
        await Run(tx, "MATCH (a:Artifact {id:$artifact}),(g:GitCommit {id:$id}) CREATE (a)-[:OBSERVED_IN {path:$path,digest:$digest,blob:$blob,byteLength:$byteLength,at:datetime($at),sourceId:$source}]->(g)",
            new { artifact = binding.Artifact, id = ArtifactCommitId(binding), path = binding.Path, digest = binding.Digest, blob = binding.Blob,
                byteLength = binding.ByteLength, at = observed.At.ToString("O"), source = observed.SourceId });
        return true;
    }
}
