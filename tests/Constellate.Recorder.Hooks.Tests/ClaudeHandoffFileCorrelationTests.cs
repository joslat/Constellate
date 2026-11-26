using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class ClaudeHandoffFileCorrelationTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("foreign-run", 0, true, 2, 1, 2)]
    [InlineData("foreign-session", 0, true, 2, 1, 2)]
    [InlineData("foreign-call", 0, true, 2, 1, 2)]
    [InlineData("foreign-path", 0, true, 2, 1, 2)]
    [InlineData("helper-child", 0, true, 0, 0, 2)]
    [InlineData("helper-agent", 0, true, 0, 0, 2)]
    [InlineData("native-child", 0, false, 2, 1, 2)]
    [InlineData("candidate-only", 0, true, 2, 1, 2)]
    [InlineData("missing-call", 0, false, 2, 1, 2)]
    [InlineData("missing-result", 0, false, 2, 1, 2)]
    [InlineData("failed-result", 0, false, 2, 1, 2)]
    [InlineData("exact-native-duplicate", 0, false, 2, 1, 2)]
    [InlineData("changed-native-duplicate", 0, false, 2, 1, 2)]
    [InlineData("changed-candidate-duplicate", 0, true, 2, 1, 3)]
    [InlineData("same-path-overlap", 0, true, 4, 2, 4)]
    [InlineData("newline-mismatch", 0, true, 2, 1, 2)]
    [InlineData("unsupported-edit", 0, true, 2, 2, 2)]
    [InlineData("ambiguous-edit", 0, true, 2, 2, 2)]
    [InlineData("duplicate-input-field", 0, false, 0, 0, 2)]
    [InlineData("malformed-input", 0, false, 0, 0, 2)]
    [InlineData("exact-candidate-duplicate", 1, true, 2, 1, 4)]
    [InlineData("newer-user-edit", 1, true, 2, 1, 4)]
    [InlineData("newer-user-edit-between-versions", 2, true, 4, 3, 4)]
    [InlineData("distinct-path-interleaving", 2, true, 4, 2, 4)]
    public async Task IndependentCandidatesRequireExactOriginalNativeScopeAndSuccessfulUnambiguousSemantics(
        string scenario, int expectedFiles, bool protocolCompletes, int expectedBoundaries, int expectedSnapshots, int expectedHelpers)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        await using var fixture = await ControlledHandoffFileFixture.CreateAsync(ct, output);
        var config = JsonNode.Parse(await File.ReadAllTextAsync(fixture.Configuration, ct))!.AsObject();
        config["CaptureScenario"] = scenario;
        await File.WriteAllTextAsync(fixture.Configuration, config.ToJsonString(), ct);
        var callbacks = 0;
        var options = fixture.Options(async (observation, token) =>
        {
            Interlocked.Increment(ref callbacks);
            return await fixture.Service.ObserveFileAsync(fixture.Attempt, observation, token);
        });
        await using var held = await ControlledHandoffFileRun.StartAsync(fixture, options, ct);
        if (protocolCompletes)
        {
            await held.WaitReadyAsync(ct);
            Assert.False(held.Original.IsCompleted);
            await held.ReleaseAsync();
        }
        // Deliberately invalid native frames must stop the actual child; waiting for its later ready
        // message would replace the requirement with a fixture timing race. Keep and join the original.
        var result = await held.Original.WaitAsync(ct);
        await held.DisposeAsync();
        Assert.NotNull(result.Process);
        Assert.True(result.Process.ChildClosed && result.Process.PipesDrained);
        Assert.NotNull(result.Bridge);
        Assert.True(result.Bridge.OwnedClosed);
        Assert.True(result.StartRecorded && result.EndRecorded);
        Assert.Equal(protocolCompletes, result.ReadsCorrelated);
        Assert.Equal(protocolCompletes ? StandardCliOutcome.Completed : StandardCliOutcome.InvalidProtocol, result.Process.Outcome);
        if (protocolCompletes) Assert.True(await fixture.RequireBridgeClosureAsync());

        // These receipts are written before any intentionally invalid native file frame.
        // The negative is therefore supported by actual completed EXEC helpers and physical files,
        // not an early setup failure or an unconfigured capture mode.
        using var witness = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(fixture.WitnessRoot, "scenario-prerequisites.json"), ct));
        var prerequisites = witness.RootElement;
        Assert.Equal(scenario, prerequisites.GetProperty("Scenario").GetString());
        var helpers = prerequisites.GetProperty("ActualHelpers").EnumerateArray().ToArray();
        Assert.Equal(expectedHelpers, helpers.Length);
        Assert.All(helpers, helper =>
        {
            Assert.True(helper.GetProperty("ProductionEntry").GetBoolean());
            Assert.True(helper.GetProperty("Pid").GetInt32() > 0);
            Assert.NotEqual(default, helper.GetProperty("BirthUtc").GetDateTime());
            Assert.Equal(0, helper.GetProperty("ExitCode").GetInt32());
            Assert.Equal(0, helper.GetProperty("StdoutCharacters").GetInt32());
            Assert.Equal(0, helper.GetProperty("StderrCharacters").GetInt32());
        });
        Assert.Equal(expectedBoundaries, prerequisites.GetProperty("BoundaryRecords").GetInt32());
        Assert.Equal(expectedSnapshots, prerequisites.GetProperty("PhysicalSnapshots").GetInt32());
        var working = prerequisites.GetProperty("WorkingFiles").EnumerateArray().ToArray();
        Assert.NotEmpty(working);
        foreach (var file in working)
        {
            var relative = file.GetProperty("Path").GetString()!;
            Assert.Contains(relative, new[] { "src/Scenario.txt", "docs/Other.txt" });
            var actual = await File.ReadAllBytesAsync(Path.Combine(fixture.Checkout, relative.Replace('/', Path.DirectorySeparatorChar)), ct);
            Assert.Equal(file.GetProperty("Digest").GetString(), ClaudeFileCaptureFiles.Digest(actual));
        }
        var canonical = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items;
        foreach (var required in new[] { "read_handover", "read_decision" })
            Assert.Contains(canonical, row => row.Event.Session == ControlledHandoffFileFixture.Recipient &&
                row.Event.Kind == SceneKind.ToolReturned && row.Event.Payload.TryGetProperty("tool", out var tool) && tool.GetString() == required);
        var files = canonical.Where(row => row.Event.Kind == SceneKind.FileWritten).ToArray();
        Assert.Equal(expectedFiles, Volatile.Read(ref callbacks));
        Assert.Equal(expectedFiles, files.Length);
        Assert.NotNull(result.Files);
        Assert.Equal(expectedFiles, result.Files.Versions.Count);
        if (expectedFiles == 0)
        {
            Assert.Empty(files);
            Assert.Empty(result.Files.Versions);
        }
        else
        {
            Assert.False(result.Files.CaptureUnavailable);
            Assert.Equal(0, result.Files.UnconfirmedOperations);
            foreach (var version in result.Files.Versions)
            {
                var actual = Assert.Single(files, row => row.Event.SourceId == version.Observation.Event.SourceId);
                Assert.Equal(version.Observation.Recorded.Receipt, actual.Receipt);
                Assert.Equal(ProjectionDisposition.Applied, actual.Metadata.Projection);
                Assert.False(actual.Event.Payload.TryGetProperty("SUPERSEDES", out _));
                Assert.False(actual.Event.Payload.GetProperty("Artifact").TryGetProperty("commit", out _));
                var expected = Encoding.UTF8.GetBytes(version.NativeCall switch
                {
                    "scenario-other" => ControlledHandoffFileFixture.TextB,
                    "scenario-after-user" => ControlledHandoffFileFixture.TextA2,
                    _ => ControlledHandoffFileFixture.TextA1
                });
                Assert.Equal(expected, await File.ReadAllBytesAsync(version.Observation.SnapshotPath, ct));
                Assert.Equal(ClaudeFileCaptureFiles.Digest(expected), version.Observation.Digest);
            }
            var current = await File.ReadAllBytesAsync(Path.Combine(fixture.Checkout, "src", "Scenario.txt"), ct);
            Assert.Equal(Encoding.UTF8.GetBytes(scenario switch
            {
                "newer-user-edit" => "Newer independent user bytes.\r\n",
                "newer-user-edit-between-versions" => ControlledHandoffFileFixture.TextA2,
                _ => ControlledHandoffFileFixture.TextA1
            }), current);
            if (scenario == "newer-user-edit-between-versions")
            {
                var first = Assert.Single(result.Files.Versions, version => version.NativeCall == "scenario-write");
                var afterUser = Assert.Single(result.Files.Versions, version => version.NativeCall == "scenario-after-user");
                Assert.NotNull(afterUser.PreimagePath);
                var userBytes = Encoding.UTF8.GetBytes("Newer independent user bytes.\r\n");
                Assert.Equal(userBytes, await File.ReadAllBytesAsync(afterUser.PreimagePath, ct));
                Assert.NotEqual(first.Observation.Digest, ClaudeFileCaptureFiles.Digest(userBytes));
                Assert.NotEqual(first.Observation.Digest, afterUser.Observation.Digest);
            }
            if (scenario == "newer-user-edit")
                Assert.NotEqual(ClaudeFileCaptureFiles.Digest(current), Assert.Single(result.Files.Versions).Observation.Digest);
            if (scenario == "distinct-path-interleaving")
                Assert.Equal(Encoding.UTF8.GetBytes(ControlledHandoffFileFixture.TextB),
                    await File.ReadAllBytesAsync(Path.Combine(fixture.Checkout, "docs", "Other.txt"), ct));
        }
        if (scenario == "candidate-only")
        {
            Assert.Equal(0, result.Files.EnteredOperations);
            Assert.Equal(0, result.Files.UnconfirmedOperations);
            Assert.Equal("not reported", result.FileCapture);
            Assert.Contains("not complete filesystem history", result.Files.Completeness, StringComparison.Ordinal);
        }
        output.WriteLine(JsonSerializer.Serialize(new
        {
            Stage = "production-file-correlation-matrix", Scenario = scenario, ActualProductionHelpers = helpers.Length,
            BoundaryRecords = expectedBoundaries, PhysicalSnapshots = expectedSnapshots, CanonicalMindReadsObserved = true,
            HostCallbacks = Volatile.Read(ref callbacks), ExactCanonicalFiles = files.Length,
            OriginalChildClosed = result.Process.ChildClosed, OriginalPipesDrained = result.Process.PipesDrained,
            OwnedBridgeClosed = result.Bridge.OwnedClosed, CurrentUserBytesPreserved = scenario == "newer-user-edit" ? true : (bool?)null,
            Scope = "controlled original child + production EXEC helpers + actual HandoffRun/Host/Relate; not installed-native/model acceptance"
        }));
    }
}
