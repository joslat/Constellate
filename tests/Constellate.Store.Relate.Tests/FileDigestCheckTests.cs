using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Store.Relate.Tests;

public sealed class FileDigestCheckTests
{
    [Fact]
    public async Task DigestChecksRequireTheExactValidArtifactAndPersistBothOutcomes()
    {
        await using var fixture = await TestStore.StartAsync(bootstrap: true);
        var ct = CancellationToken.None;
        const string workspace = "checkpoint-lab";
        const string session = "digest-controlled";
        var at = DateTimeOffset.UtcNow;
        var expected = "sha256:" + new string('a', 64);
        var other = "sha256:" + new string('b', 64);
        var recorder = new EventContext(workspace, session, HarnessId.Copilot, "controlled-recorder", Observed.Observed,
            EventCapabilities.Lifecycle | EventCapabilities.Files);
        var checker = new EventContext(workspace, null, HarnessId.Copilot, "controlled-checker", Observed.Observed, EventCapabilities.Checks);
        await fixture.Store.RecordAsync(Event("start", session, SceneKind.SessionStarted, new { }), recorder, ct);
        await fixture.Store.RecordAsync(Event("version", session, SceneKind.FileWritten,
            new { Artifact = new { id = "file", path = "proof.txt", digest = expected } }), recorder, ct);
        await fixture.Store.RecordAsync(Event("legacy-version", session, SceneKind.FileWritten,
            new { Artifact = new { id = "legacy", path = "legacy.txt", digest = "unavailable" } }), recorder, ct);

        await Assert.ThrowsAsync<MindStoreException>(() => fixture.Store.RecordAsync(Measure("false-positive", "file", true, other), checker, ct));
        await Assert.ThrowsAsync<MindStoreException>(() => fixture.Store.RecordAsync(Measure("legacy-compare", "legacy", false, other), checker, ct));
        var matching = Measure("match", "file", true, expected);
        var receipt = await fixture.Store.RecordAsync(matching, checker, ct);
        Assert.Equal(receipt.Receipt, (await fixture.Store.RecordAsync(matching, checker, ct)).Receipt);
        await Assert.ThrowsAsync<MindStoreException>(() => fixture.Store.RecordAsync(Measure("match", "file", false, other), checker, ct));
        var mismatch = await fixture.Store.RecordAsync(Measure("mismatch", "file", false, other), checker, ct);
        Assert.Equal(ProjectionDisposition.Applied, mismatch.Metadata.Projection);
        var differentMismatch = Measure("mismatch", "file", false, "sha256:" + new string('c', 64)) with { SourceId = "alternate-mismatch" };
        Assert.Equal(MindStoreError.Conflict, (await Assert.ThrowsAsync<MindStoreException>(() =>
            fixture.Store.RecordAsync(differentMismatch, checker, ct))).Error);
        var legacyAlias = Event("legacy-alias", null, SceneKind.CheckRecorded,
            new { Check = new { id = "mismatch", passed = false, at }, Artifact = new { id = "file" } });
        Assert.Equal(MindStoreError.Conflict, (await Assert.ThrowsAsync<MindStoreException>(() =>
            fixture.Store.RecordAsync(legacyAlias, checker, ct))).Error);
        Assert.Equal((Check.FileDigestKind, expected, true), Read((await fixture.Store.ReadEvidenceAsync("match", ct)).Check));
        var evidence = await fixture.Store.ReadEvidenceAsync("mismatch", ct);
        Assert.Equal((Check.FileDigestKind, other, false), Read(evidence.Check));
        Assert.Equal(expected, evidence.Artifact.Digest);

        static (string?, string?, bool?) Read(Check check) => (check.Kind, check.ObservedDigest, check.Passed);
        SceneEvent Measure(string id, string target, bool passed, string observedDigest) => Event(id, null, SceneKind.CheckRecorded,
            new { Check = new { id, passed, at, kind = Check.FileDigestKind, observedDigest }, Artifact = new { id = target } });
        SceneEvent Event(string id, string? identity, SceneKind kind, object payload) => new(0, id, at, workspace, identity,
            HarnessId.Copilot, kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));
    }
}
