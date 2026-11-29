using System.Collections.ObjectModel;
using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.App;

/// <summary>Later exact committed-byte membership; separate from the artifact's original write-time Commit.</summary>
public sealed record ObservedArtifactCommit(string Artifact, string Repository, string Commit, string Blob,
    long ByteLength, DateTimeOffset ObservedAt, string SourceId, long Sequence);

internal static class ArtifactCommitProjection
{
    internal static IReadOnlyDictionary<string, IReadOnlyList<ObservedArtifactCommit>> Create(ReplayDocument document, ReplayScene scene)
    {
        var origins = new Dictionary<string, (SceneEvent Event, JsonElement Artifact)>(StringComparer.Ordinal);
        var result = new Dictionary<string, List<ObservedArtifactCommit>>(StringComparer.Ordinal);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var record in document.Records.Where(record => record.Event.Seq <= scene.Seq && record.Metadata.Projection == ProjectionDisposition.Applied))
        {
            var observed = record.Event;
            if (!SceneEventValidation.ValidatePayload(observed)) continue;
            if (observed.Kind == SceneKind.FileWritten)
            {
                var artifact = observed.Payload.GetProperty("Artifact");
                foreach (var value in artifact.ValueKind == JsonValueKind.Array ? artifact.EnumerateArray().ToArray() : [artifact])
                    origins.TryAdd(value.GetProperty("id").GetString()!, (observed, value));
                continue;
            }
            if (observed.Kind != SceneKind.ArtifactCommitObserved || observed.How != Observed.Observed) continue;
            var fact = observed.Payload.GetProperty("Artifact"); var git = observed.Payload.GetProperty("Git");
            var id = fact.GetProperty("id").GetString()!;
            if (!scene.Artifacts.TryGetValue(id, out var version) || !origins.TryGetValue(id, out var origin) ||
                observed.Workspace != scene.Workspace || observed.Session != version.Session || origin.Event.Session != observed.Session ||
                origin.Event.Harness != observed.Harness || !scene.Sessions.TryGetValue(version.Session, out var producer) || producer.Harness != observed.Harness ||
                fact.GetProperty("path").GetString() != version.Path || fact.GetProperty("digest").GetString() != version.Digest ||
                origin.Artifact.GetProperty("path").GetString() != version.Path || origin.Artifact.GetProperty("digest").GetString() != version.Digest) continue;
            var repository = git.GetProperty("repository").GetString()!; var commit = git.GetProperty("commit").GetString()!;
            if (!seen.Add(JsonSerializer.Serialize(new[] { id, repository, commit }))) continue;
            if (!result.TryGetValue(id, out var memberships)) result.Add(id, memberships = []);
            memberships.Add(new(id, repository, commit, git.GetProperty("blob").GetString()!, git.GetProperty("byteLength").GetInt64(),
                observed.At, observed.SourceId, observed.Seq));
        }
        return new ReadOnlyDictionary<string, IReadOnlyList<ObservedArtifactCommit>>(result.ToDictionary(pair => pair.Key,
            pair => (IReadOnlyList<ObservedArtifactCommit>)Array.AsReadOnly(pair.Value.ToArray()), StringComparer.Ordinal));
    }
}
