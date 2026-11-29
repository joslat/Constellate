using System.Text;
using System.Text.Json;

namespace Constellate.Contracts;

public static partial class SceneEventValidation
{
    private static bool ArtifactCommitObservation(SceneEvent observed)
    {
        try
        {
            if (observed.Kind != SceneKind.ArtifactCommitObserved)
                Invalid("Git membership has its own observation kind.");
            RequireSession(observed);
            if (observed.At == default) Invalid("Git membership requires its local observation time.");
            var payload = observed.Payload;
            Object(payload, ["artifactCommitProtocol", "Artifact", "Git"]);
            OneOf(payload, "artifactCommitProtocol", "artifact-commit-v1");
            var artifact = payload.GetProperty("Artifact");
            Object(artifact, ["id", "path", "digest"]);
            Identifier(artifact, "id");
            ArtifactCommitPath(artifact);
            _ = ArtifactCommitHash(artifact, "digest", "sha256:", 64);
            var git = payload.GetProperty("Git");
            Object(git, ["repository", "commit", "blob", "byteLength"]);
            _ = ArtifactCommitHash(git, "repository", "repo:", 64);
            var commit = ArtifactCommitHash(git, "commit", "", 40, 64);
            var blob = ArtifactCommitHash(git, "blob", "", 40, 64);
            if (commit.Length != blob.Length) Invalid("Git object identities must use the same object format.");
            Integer(git.GetProperty("byteLength"), 0, 1_048_576);
            return true;
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException)
        {
            Invalid("Git membership contains invalid text.");
            return false;
        }
    }

    private static void ArtifactCommitPath(JsonElement artifact)
    {
        Text(artifact, "path", 8192);
        var path = artifact.GetProperty("path").GetString()!;
        if (new UTF8Encoding(false, true).GetByteCount(path) > 8192 || path.Any(char.IsControl) ||
            path.Contains('\\') || path.Contains(':') || path.Split('/').Any(segment =>
                segment.Length == 0 || segment is "." or ".." || segment.Equals(".git", StringComparison.OrdinalIgnoreCase)))
            Invalid("An artifact commit path must be a bounded literal repository-relative UTF8 path.");
    }

    private static string ArtifactCommitHash(JsonElement value, string name, string prefix, int firstLength, int secondLength = -1)
    {
        Text(value, name, prefix.Length + Math.Max(firstLength, secondLength));
        var text = value.GetProperty(name).GetString()!;
        var length = text.Length - prefix.Length;
        if (!text.StartsWith(prefix, StringComparison.Ordinal) || length != firstLength && length != secondLength ||
            text.Skip(prefix.Length).Any(character => character is not (>= '0' and <= '9' or >= 'a' and <= 'f')))
            Invalid("A Git membership identity must use its full canonical lowercase hash.");
        return text;
    }
}
