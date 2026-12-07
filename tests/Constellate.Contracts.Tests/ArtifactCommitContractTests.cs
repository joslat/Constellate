using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Contracts.Tests;

public sealed class ArtifactCommitContractTests
{
    private static readonly DateTimeOffset At = new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);
    private const string ArtifactId = "artifact:original-version";
    private static readonly string Digest = "sha256:" + new string('d', 64);
    private static readonly string Repository = "repo:" + new string('c', 64);

    [Fact]
    public void ExactBoundObservedProofSupportsBothObjectFormatsAndBlobSizeBoundaries()
    {
        foreach (var (oidLength, size) in new[] { (40, 0L), (40, 1_048_576L), (64, 0L), (64, 1_048_576L) })
        {
            var item = Event(oidLength, size); var authority = Authority(item);
            Assert.True(SceneEventValidation.ValidatePayload(item)); authority.ValidateScope(item);
            Assert.True(authority.CanProject(item));
            Assert.Equal(1 << 16, (int)EventCapabilities.ArtifactCommits);
            // The memory ladder (W5) added PersonalOverlay as the newest bit; All widens with it.
            Assert.Equal(1 << 21, (int)EventCapabilities.PersonalOverlay);
            // The Overseer's standing permission (7 December) added OverseerPermission as the newest bit.
            Assert.Equal(1 << 22, (int)EventCapabilities.OverseerPermission);
            Assert.Equal((1 << 23) - 1, (int)EventCapabilities.All);
        }
    }

    [Fact]
    public void FlagsCopiedBodiesAndWrongOwnersNeverReplaceTrustedProofAuthority()
    {
        var item = Event(); var authority = Authority(item);
        foreach (var denied in new[]
        {
            authority with { ArtifactCommit = null, Capabilities = EventCapabilities.All },
            authority with { Capabilities = EventCapabilities.None },
            authority with { Capabilities = EventCapabilities.HostIdentity },
            authority with { Capabilities = EventCapabilities.ArtifactCommits },
            authority with { SourceOwner = "agent", Capabilities = EventCapabilities.All },
            authority with { NormalizedHow = Observed.Reported },
            authority with { NormalizedHow = Observed.Inferred }
        }) Assert.False(denied.CanProject(item));
        Assert.False(authority.CanProject(item with { SourceId = "recorder:copied-payload" }));
        Assert.False((authority with { ArtifactCommit = null }).CanProject(SceneEventJson.Deserialize(SceneEventJson.Serialize(item))));
    }

    [Fact]
    public void EachMembershipFieldMustMatchTheTrustedProofExactly()
    {
        var item = Event(); var authority = Authority(item); var binding = authority.ArtifactCommit!;
        foreach (var changed in new[]
        {
            binding with { Artifact = "artifact:other" }, binding with { Path = "other.txt" },
            binding with { Digest = "sha256:" + new string('e', 64) }, binding with { Repository = "repo:" + new string('e', 64) },
            binding with { Commit = new string('e', 40) }, binding with { Blob = new string('e', 40) },
            binding with { ByteLength = binding.ByteLength + 1 }
        })
        {
            var denied = authority with { ArtifactCommit = changed };
            Assert.False(denied.CanProject(item));
            Assert.Equal(MindStoreError.Forbidden, Assert.Throws<MindStoreException>(() => denied.ValidateScope(item)).Error);
        }
    }

    [Fact]
    public void ScopeAndExactLocalObservationTimeCannotDrift()
    {
        var item = Event(); var authority = Authority(item);
        foreach (var changed in new[]
        {
            item with { Workspace = "other-workspace" }, item with { Session = "other-producer" },
            item with { Harness = HarnessId.Codex }, item with { At = At.AddTicks(1) },
            item with { At = At.ToOffset(TimeSpan.FromHours(1)) }
        })
        {
            Assert.False(authority.CanProject(changed));
            Assert.Equal(MindStoreError.Forbidden, Assert.Throws<MindStoreException>(() => authority.ValidateScope(changed)).Error);
        }
        var wrongTime = authority with { ArtifactCommit = authority.ArtifactCommit! with { ObservedAt = At.AddTicks(1) } };
        Assert.Throws<MindStoreException>(() => wrongTime.ValidateScope(item));
    }

    [Fact]
    public void ExplicitGrammarClosesRootArtifactAndGitObjectsAgainstPrivilegedClaims()
    {
        foreach (var (section, field) in new (string?, string)[]
        {
            (null, "approved"), (null, "Decision"), (null, "Revision"), (null, "author"),
            (null, "success"), (null, "nativeCommitTime"), (null, "ArtifactCommit"),
            ("Artifact", "commit"), ("Artifact", "SUPERSEDES"), ("Git", "author"), ("Git", "workingPath")
        }) Reject(Changed(Event(), section, field, true));
        foreach (var missing in new[] { "Artifact", "Git" })
        {
            var node = Node(Event()); node.Remove(missing); Reject(WithPayload(Event(), node));
        }
        Reject(Changed(Event(), null, "artifactCommitProtocol", "artifact-commit-v2"));
        Reject(Changed(Event(), null, "artifactCommitProtocol", null));
        Reject(Changed(Event(), null, "Artifact", new[] { "not-an-object" }));
        Reject(Changed(Event(), null, "Git", "not-an-object"));
    }

    [Fact]
    public void ArtifactIdentityAndCanonicalHashesCannotBeCoerced()
    {
        foreach (var invalid in new object?[] { "", new string('a', 257), null, 1 })
            Reject(Changed(Event(), "Artifact", "id", invalid));
        foreach (var invalid in new object?[] { new string('d', 64), "sha256:" + new string('D', 64), "sha256:" + new string('d', 63), null, 1 })
            Reject(Changed(Event(), "Artifact", "digest", invalid));
        foreach (var invalid in new object?[] { "repo:short", "repo:" + new string('C', 64), "C:/private/repository", null, 1 })
            Reject(Changed(Event(), "Git", "repository", invalid));
        foreach (var field in new[] { "commit", "blob" })
            foreach (var invalid in new object?[] { "HEAD", new string('a', 12), new string('A', 40), new string('g', 40), null, 1 })
                Reject(Changed(Event(), "Git", field, invalid));
        Reject(Changed(Event(), "Git", "blob", new string('b', 64)));
    }

    [Fact]
    public void PathsRejectTraversalAliasesAndUtf8OverflowWithoutNormalization()
    {
        foreach (var path in new[] { "", ".", "..", "../file.txt", "x/../file.txt", "./file.txt", "/file.txt", "C:/file.txt", "x\\file.txt",
            "x//file.txt", "x/", ".git/config", "x/.GiT/config", "line\nbreak", "nul\0byte", new string('a', 8193), new string('é', 4097) })
            Reject(Changed(Event(), "Artifact", "path", path));
        var raw = Event().Payload.GetRawText().Replace("\"file.txt\"", "\"\\uD800\"", StringComparison.Ordinal);
        Reject(Event() with { Payload = JsonDocument.Parse(raw).RootElement.Clone() });
    }

    [Fact]
    public void MaximumUtf8AndLiteralUnicodePathSpellingsRemainDistinct()
    {
        foreach (var path in new[] { new string('a', 8192), new string('é', 4096), "literal/[name].txt", "café.txt", "cafe\u0301.txt" })
        {
            var item = Event(path: path); Assert.True(SceneEventValidation.ValidatePayload(item));
            Assert.True(Authority(item).CanProject(item));
            Assert.Equal(path, SceneEventJson.Deserialize(SceneEventJson.Serialize(item)).Payload.GetProperty("Artifact").GetProperty("path").GetString());
        }
        var composed = Event(path: "café.txt"); var decomposed = Event(path: "cafe\u0301.txt");
        Assert.False(Authority(composed).CanProject(decomposed));
        Assert.NotEqual(SceneEventJson.CanonicalContent(composed, Observed.Observed), SceneEventJson.CanonicalContent(decomposed, Observed.Observed));
    }

    [Fact]
    public void ByteLengthRequiresAnIntegerWithinTheExactBlobBound()
    {
        foreach (var invalid in new object?[] { -1L, 1_048_577L, long.MaxValue, "37", true, null, 1.5 })
            Reject(Changed(Event(), "Git", "byteLength", invalid));
        foreach (var raw in new[] { "1.0", "1e0", "9223372036854775808" })
        {
            var node = Node(Event()); node["Git"]!["byteLength"] = JsonNode.Parse(raw); Reject(WithPayload(Event(), node));
        }
    }

    [Fact]
    public void MembershipNeedsAnActualProducerSessionAndLocalObservationTime()
    {
        Reject(Event() with { Session = null }); Reject(Event() with { At = default });
        Reject(Event() with { Harness = HarnessId.None });
        foreach (var kind in new[] { SceneKind.FileWritten, SceneKind.SessionEnded, SceneKind.InputAnswered, SceneKind.SettingsChanged })
            Reject(Event() with { Kind = kind });
    }

    [Fact]
    public void EventAndContextSerializationNeverRecreateTrustedProofAuthority()
    {
        var item = Event(); var authority = Authority(item);
        var restored = SceneEventJson.Deserialize(SceneEventJson.Serialize(item));
        Assert.Equal(item.SourceId, restored.SourceId); Assert.Equal(item.Payload.GetRawText(), restored.Payload.GetRawText());
        var contextJson = JsonSerializer.Serialize(authority);
        Assert.DoesNotContain("\"ArtifactCommit\"", contextJson, StringComparison.Ordinal);
        var restoredContext = JsonSerializer.Deserialize<EventContext>(contextJson)!;
        Assert.Null(restoredContext.ArtifactCommit); Assert.False(restoredContext.CanProject(restored));
        Assert.False((authority with { ArtifactCommit = null, Capabilities = EventCapabilities.All }).CanProject(restored));
    }

    [Fact]
    public void ExistingFileWrittenGrammarAndOtherAuthoritiesStaySeparate()
    {
        var legacy = Event() with
        {
            SourceId = "recorder:file:original", Kind = SceneKind.FileWritten,
            Payload = JsonSerializer.SerializeToElement(new { Artifact = new { id = ArtifactId, path = "file.txt", digest = Digest, commit = new string('a', 40) } })
        };
        var original = SceneEventJson.Serialize(legacy);
        var fileAuthority = new EventContext(legacy.Workspace, legacy.Session, legacy.Harness, "recorder", Observed.Observed, EventCapabilities.Files);
        Assert.True(SceneEventValidation.ValidatePayload(legacy)); Assert.True(fileAuthority.CanProject(legacy));
        Assert.False(Authority(Event()).CanProject(legacy));
        foreach (var kind in new[] { SceneKind.SessionStarted, SceneKind.SessionEnded })
        {
            var lifecycle = Event() with { Kind = kind, Payload = JsonSerializer.SerializeToElement(new { }) };
            Assert.True(SceneEventValidation.ValidatePayload(lifecycle)); Assert.False(Authority(Event()).CanProject(lifecycle));
        }
        _ = SceneEventJson.Serialize(Event());
        Assert.Equal(original, SceneEventJson.Serialize(legacy));
    }

    [Fact]
    public void SourceRetryIdentityNeverMakesContradictoryMembershipContentEqual()
    {
        var item = Event(); var changed = Changed(item, "Git", "commit", new string('e', 40));
        Assert.Equal(item.SourceId, changed.SourceId);
        Assert.NotEqual(SceneEventJson.CanonicalContent(item, Observed.Observed), SceneEventJson.CanonicalContent(changed, Observed.Observed));
        var restored = SceneEventJson.Deserialize(SceneEventJson.Serialize(item));
        Assert.Equal(SceneEventJson.CanonicalContent(item, Observed.Observed), SceneEventJson.CanonicalContent(restored, Observed.Observed));
        var later = item with { SourceId = "host:git:second", At = At.AddSeconds(1) };
        Assert.NotEqual(SceneEventJson.CanonicalContent(item, Observed.Observed), SceneEventJson.CanonicalContent(later, Observed.Observed));
    }

    private static SceneEvent Event(int oidLength = 40, long byteLength = 37, string path = "file.txt") =>
        new(0, "host:git:first", At, "workspace", "original-producer", HarnessId.ClaudeCode, SceneKind.ArtifactCommitObserved, Observed.Reported,
            JsonSerializer.SerializeToElement(new
            {
                artifactCommitProtocol = "artifact-commit-v1", Artifact = new { id = ArtifactId, path, digest = Digest },
                Git = new { repository = Repository, commit = new string('a', oidLength), blob = new string('b', oidLength), byteLength }
            }));

    private static EventContext Authority(SceneEvent item)
    {
        var artifact = item.Payload.GetProperty("Artifact"); var git = item.Payload.GetProperty("Git");
        return new(item.Workspace, item.Session, item.Harness, "constellate-git", Observed.Observed,
            EventCapabilities.ArtifactCommits | EventCapabilities.HostIdentity)
        {
            ArtifactCommit = new(artifact.GetProperty("id").GetString()!, artifact.GetProperty("path").GetString()!, artifact.GetProperty("digest").GetString()!,
                git.GetProperty("repository").GetString()!, git.GetProperty("commit").GetString()!, git.GetProperty("blob").GetString()!, git.GetProperty("byteLength").GetInt64(), item.At)
        };
    }

    private static JsonObject Node(SceneEvent item) => JsonNode.Parse(item.Payload.GetRawText())!.AsObject();
    private static SceneEvent WithPayload(SceneEvent item, JsonNode node) => item with { Payload = JsonSerializer.SerializeToElement(node) };
    private static SceneEvent Changed(SceneEvent item, string? section, string field, object? value)
    {
        var node = Node(item); var target = section is null ? node : node[section]!.AsObject();
        target[field] = JsonSerializer.SerializeToNode(value); return WithPayload(item, node);
    }
    private static void Reject(SceneEvent item) => Assert.Equal(MindStoreError.InvalidInput,
        Assert.Throws<MindStoreException>(() => SceneEventValidation.ValidatePayload(item)).Error);
}
