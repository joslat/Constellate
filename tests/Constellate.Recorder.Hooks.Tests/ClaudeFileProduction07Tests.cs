using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed partial class ClaudeFileSchemaTests
{
    private const string Production07Entry = "--qualify-claude-file-production";

    [Fact]
    public void Production07TrustedChoicesKeepDefaultsAndNeverEnterSerializedOptions()
    {
        var defaults = Options(); Assert.False(defaults.JsonTaskId); Assert.True(defaults.PersistRawOutput);
        var selected = Production07CopyOptions(defaults, json: true, persistRaw: false);
        var json = JsonSerializer.SerializeToElement(selected);
        Assert.False(json.TryGetProperty("JsonTaskId", out _)); Assert.False(json.TryGetProperty("PersistRawOutput", out _));
        Assert.True(selected.JsonTaskId); Assert.False(selected.PersistRawOutput);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Production07NormalPreparationUsesTheExactOriginalAndSelectedTaskWire(bool selected)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        await using var fixture = await ControlledHandoffFileFixture.CreateAsync(ct, output, asciiFixture: true);
        var seed = fixture.Options((observation, token) => fixture.Service.ObserveFileAsync(fixture.Attempt, observation, token));
        var options = Production07CopyOptions(seed, selected, persistRaw: !selected);
        await using var run = await ClaudeHandoffRun.PrepareAsync(options, ct);
        var original = run.PreparedLaunch;
        Assert.Same(original, run.PreparedLaunch); Assert.Equal(run.PrivateDirectory, original.Directory);
        Assert.Equal(ControlledHandoffFileFixture.TaskId, original.Prompt);
        Assert.Equal(ControlledHandoffFileFixture.TaskId, options.Handoff.GetProperty("task").GetString());
        Assert.Equal(selected ? JsonSerializer.Serialize(ControlledHandoffFileFixture.TaskId) : ControlledHandoffFileFixture.TaskId, original.Stdin);
        var args = original.StartInfo().ArgumentList;
        Assert.Equal(selected ? ClaudeHandoffOptions.JsonTaskIdPolicy : ClaudeHandoffOptions.Policy, args[args.IndexOf("--append-system-prompt") + 1]);
        Assert.DoesNotContain("--include-hook-events", args); Assert.DoesNotContain("--task-id-json", args);
        Assert.Contains("--no-session-persistence", args);
    }

    [Fact]
    public async Task Production07TelemetryIsTypedAdvisoryAndDoesNotImportTheSchemaSemanticCap()
    {
        var protocol = new ClaudeHandoffProtocol(Options()); long ordinal = 0;
        Task Feed(object frame) => protocol.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(frame), ++ordinal, DateTimeOffset.UtcNow);
        await Feed(Init());
        for (var index = 0; index < 140; index++) await Feed(Production07TelemetryFrame(index));
        Assert.False(protocol.Failed); Assert.False(protocol.Complete); Assert.Null(protocol.ReadsObservation); Assert.Null(protocol.Observation);
    }

    [Theory]
    [InlineData("before-init")]
    [InlineData("wrong-session")]
    [InlineData("nested-scope")]
    [InlineData("wrong-kind")]
    [InlineData("unexpected-key")]
    [InlineData("nonfinite")]
    [InlineData("missing-estimates")]
    public async Task Production07TelemetryKeepsInitializationScopeKindsAndBoundsStrict(string fault)
    {
        var protocol = new ClaudeHandoffProtocol(Options()); long ordinal = 0;
        Task Feed(object value) => protocol.AcceptAsync(JsonSerializer.SerializeToUtf8Bytes(value), ++ordinal, DateTimeOffset.UtcNow);
        if (fault != "before-init") await Feed(Init());
        var frame = Production07TelemetryFrame(0);
        if (fault == "wrong-session") frame["session_id"] = "native:foreign-production07";
        else if (fault == "nested-scope") frame["parent_tool_use_id"] = "nested-call";
        else if (fault == "wrong-kind") frame["estimated_tokens"] = "12345";
        else if (fault == "unexpected-key") frame["unrecognized_telemetry"] = true;
        else if (fault == "missing-estimates") { Assert.True(frame.Remove("estimated_tokens")); Assert.True(frame.Remove("estimated_tokens_delta")); }
        object input = frame;
        if (fault == "nonfinite")
        {
            using var huge = JsonDocument.Parse(frame.ToJsonString().Replace("12345", "1e999", StringComparison.Ordinal)); input = huge.RootElement.Clone();
        }
        await Assert.ThrowsAsync<InvalidDataException>(() => Feed(input));
        Assert.True(protocol.Failed); Assert.False(protocol.Complete); Assert.Null(protocol.Observation);
    }

    [Fact]
    public async Task Production07OwnerRootIsFreshAndIndependentOfSchemaAuthority()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        var root = Production07Root();
        await using var fixture = await ControlledHandoffFileFixture.CreateAsync(ct, output, asciiFixture: true,
            ownerRoot: root, productionResultOnly: true);
        Assert.Equal(root, fixture.Root);
        var options = fixture.Options((observation, token) => fixture.Service.ObserveFileAsync(fixture.Attempt, observation, token));
        Assert.NotNull(options.FileObservations);
        Assert.Equal(ClaudeFileSchemaQualification.TaskInstructions(root, true, schemaOnly: false), options.Handoff.GetProperty("goal").GetString());
        using var config = JsonDocument.Parse(await File.ReadAllBytesAsync(fixture.Configuration, ct));
        Assert.False(config.RootElement.GetProperty("SchemaOnly").GetBoolean()); Assert.True(config.RootElement.GetProperty("ProductionResultOnly").GetBoolean());
        Assert.Equal("write-edit-control-v1", config.RootElement.GetProperty("FixtureScenario").GetProperty("OperationPlan").GetString());
    }

    [Fact]
    public async Task Production07NativeFixtureOptionsHaveNoAuthoredExecutablePrefix()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        await using var fixture = await ControlledHandoffFileFixture.CreateAsync(ct, output, asciiFixture: true);
        var executable = Path.Combine(Path.GetTempPath(), "production07-metadata-only", "claude.exe");
        var route = new ClaudeBitdeerRoute(ClaudeBitdeerRouteTests.FixtureModel, ClaudeBitdeerRouteTests.FixtureCredential, costCapped: true);
        var options = fixture.Options((observation, token) => fixture.Service.ObserveFileAsync(fixture.Attempt, observation, token), executable: executable, route: route);
        Assert.Equal(executable, options.Launch.Executable); Assert.Empty(options.ExecutablePrefix); Assert.Same(route, options.BitdeerRoute);
        Assert.NotNull(options.FileObservations);
    }

    [Fact]
    public void Production07NativeEntryRequiresItsExactClosedGrammar()
    {
        var root = Production07Root(); var args = Production07Arguments(root);
        Assert.True(ClaudeFileProductionQualification.TryParseArguments(args, out var ordinary)); Assert.Equal(args, ordinary);
    }

    [Theory]
    [InlineData("missing-opt-in")]
    [InlineData("extra")]
    [InlineData("wrong-entry")]
    [InlineData("missing-root")]
    [InlineData("wrong-native-pin")]
    public async Task Production07EntryRefusesBeforeCredentialsOrPreparation(string fault)
    {
        var parent = Production07Root(); var root = Path.Combine(parent, "evidence"); var normal = Production07Arguments(root);
        string[] args = fault switch
        {
            "missing-opt-in" => [normal[0], .. normal[2..]], "extra" => [.. normal, "--unknown"],
            "wrong-entry" => ["--qualify-claude-file-schema", .. normal[1..]], "missing-root" => normal[..6], _ => normal
        };
        if (fault == "wrong-native-pin")
        {
            ClaudeSubagentHookFiles.CreateDirectory(parent); var executable = Path.Combine(parent, "claude.exe");
            await ClaudeSubagentHookFiles.WriteNewAsync(executable, "Authored wrong executable bytes; never execute."u8.ToArray(), CancellationToken.None);
            args[2] = executable;
        }
        else Assert.False(ClaudeFileProductionQualification.TryParseArguments(args, out _));
        var lookups = 0;
        Assert.Equal(2, await ClaudeFileProductionQualification.DispatchAsync(args, _ =>
            { lookups++; throw new InvalidOperationException("forbidden-production07-credential-lookup"); }));
        Assert.Equal(0, lookups); Assert.False(Path.Exists(root));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Production07ControlledQualifierUsesOneReleasedOriginalAndRealReopenedVersions(bool matchingRelease)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        var root = Production07Root(); using var text = new StringWriter();
        var exit = await ClaudeFileProductionQualification.RunControlledAsync(root, text, ct, matchingRelease);
        Assert.Equal(matchingRelease ? 0 : 1, exit);
        Assert.True(File.Exists(Path.Combine(root, "prepared-manifest.json")), "The actual prepared original must have its release-bound manifest.");
        using var status = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "production-status.json"), ct)); var facts = status.RootElement;
        Assert.Equal("controlled-production-file-capture", facts.GetProperty("Mode").GetString());
        Assert.False(facts.GetProperty("NativeModelExecuted").GetBoolean()); Assert.False(facts.GetProperty("InstalledNativeProductionPassed").GetBoolean());
        Assert.Equal(matchingRelease, facts.GetProperty("Qualified").GetBoolean());
        if (matchingRelease) Assert.True(facts.GetProperty("StartRecorded").GetBoolean());
        if (!matchingRelease)
        {
            Assert.Equal(JsonValueKind.Null, facts.GetProperty("FileWrittenCount").ValueKind);
            Assert.Equal(JsonValueKind.Null, facts.GetProperty("ReopenedReceipts").ValueKind);
            Assert.Equal(JsonValueKind.Null, facts.GetProperty("SupersessionCount").ValueKind);
            Assert.Equal(JsonValueKind.Null, facts.GetProperty("PublishedBeforeSessionEnd").ValueKind);
            Assert.Equal(JsonValueKind.Null, facts.GetProperty("HostFileObservations").ValueKind);
            Assert.Equal(JsonValueKind.Null, facts.GetProperty("FileWrittenProducer").ValueKind);
            Assert.Equal(JsonValueKind.Null, facts.GetProperty("VersionCount").ValueKind);
            Assert.False(facts.GetProperty("ExecutionEntered").GetBoolean());
            Assert.False(facts.GetProperty("Released").GetBoolean());
            Assert.Equal(JsonValueKind.Null, facts.GetProperty("StartRecorded").ValueKind);
            Assert.Equal(JsonValueKind.Null, facts.GetProperty("EndRecorded").ValueKind);
            Assert.Equal(JsonValueKind.Null, facts.GetProperty("ReadsCorrelated").ValueKind);
            Assert.Equal(JsonValueKind.Null, facts.GetProperty("Outcome").ValueKind);
            Assert.False(File.Exists(Path.Combine(root, "release-consumed.json"))); return;
        }
        foreach (var key in new[] { "ChildClosed", "PipesDrained", "BridgeOwnedClosed", "CleanupConfirmed", "FixtureCleanupConfirmed", "ReadsCorrelated", "EndRecorded", "HostFileObservations", "FileWrittenProducer" })
            Assert.True(facts.GetProperty(key).GetBoolean(), key);
        Assert.Equal("Completed", facts.GetProperty("Outcome").GetString()); Assert.Equal(3, facts.GetProperty("FileWrittenCount").GetInt32());
        Assert.Equal(3, facts.GetProperty("VersionCount").GetInt32()); Assert.Equal(3, facts.GetProperty("ReopenedReceipts").GetInt32()); Assert.Equal(1, facts.GetProperty("SupersessionCount").GetInt32());
        Assert.True(File.Exists(Path.Combine(root, "release-consumed.json")));
        using var manifest = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(root, "prepared-manifest.json"), ct)); var prepared = manifest.RootElement;
        Assert.Equal(prepared.GetProperty("RunDirectory").GetString(), facts.GetProperty("RunDirectory").GetString());
        Assert.True(prepared.GetProperty("HostFileObservations").GetBoolean()); Assert.True(prepared.GetProperty("FileWrittenProducer").GetBoolean());
        Assert.False(prepared.GetProperty("StdinTaskIdOnly").GetBoolean()); Assert.False(facts.GetProperty("RawOutputPersisted").GetBoolean());
        var task = prepared.GetProperty("TaskInput");
        Assert.Equal(new[] { "CanonicalTaskDigest", "CanonicalTaskIdOnlyAfterOneDecode", "CanonicalUtf16Length", "Decode", "StrictUtf8", "WireDigest", "WireEncoding" },
            task.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal).ToArray());
        Assert.Equal(21, task.GetProperty("CanonicalUtf16Length").GetInt32()); Assert.Equal("exactly-once", task.GetProperty("Decode").GetString());
        Assert.True(task.GetProperty("CanonicalTaskIdOnlyAfterOneDecode").GetBoolean() && task.GetProperty("StrictUtf8").GetBoolean());
        Assert.Equal(ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(ControlledHandoffFileFixture.TaskId)), task.GetProperty("CanonicalTaskDigest").GetString());
        Assert.Equal(ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(ControlledHandoffFileFixture.TaskId))), task.GetProperty("WireDigest").GetString());
        var run = facts.GetProperty("RunDirectory").GetString()!;
        Assert.False(File.Exists(Path.Combine(run, "stdout.jsonl"))); Assert.False(File.Exists(Path.Combine(run, "stderr.raw")));
        Assert.Equal("A2"u8.ToArray(), await File.ReadAllBytesAsync(Path.Combine(root, "checkout", ClaudeFileSchemaQualification.PathA), ct));
        Assert.Equal("B1"u8.ToArray(), await File.ReadAllBytesAsync(Path.Combine(root, "checkout", ClaudeFileSchemaQualification.PathB), ct));
        output.WriteLine("Authored production07 composition with real helpers/Host/Relate; no installed/native07 acceptance claim.");
    }

    private static string Production07Root() => Path.Combine(Path.GetTempPath(), "production07", Guid.NewGuid().ToString("N"));
    private static string[] Production07Arguments(string root) => [Production07Entry, "--allow-actual-model",
        Path.Combine(Path.GetTempPath(), "production07-native-metadata-only", "claude.exe"), "--bitdeer-model", "zai-org/GLM-5.3", "--evidence-root", root];
    private static JsonObject Production07TelemetryFrame(int index) => new()
    {
        ["type"] = "system", ["subtype"] = "thinking_tokens", ["session_id"] = "native:schema-unit", ["uuid"] = "production07-thinking-" + index,
        ["timestamp"] = 123, ["estimated_tokens"] = 12345, ["estimated_tokens_delta"] = 1
    };
    private static ClaudeHandoffOptions Production07CopyOptions(ClaudeHandoffOptions seed, bool json, bool persistRaw)
    {
        var launch = seed.Launch;
        return new(launch.Executable, launch.Dotnet, launch.BridgeAssembly, launch.PrivateParent, seed.Checkout, seed.TaskId, seed.Binding, seed.Handoff,
            seed.ObserveStarted, seed.ObserveEnded, seed.ReadCanonical, seed.ReadIssuedPacket)
        {
            AllowFileTools = seed.AllowFileTools, FileObservations = seed.FileObservations, BitdeerRoute = seed.BitdeerRoute,
            ObserveBridge = seed.ObserveBridge, Timeout = seed.Timeout, CaptureByteLimit = seed.CaptureByteLimit, ExecutablePrefix = seed.ExecutablePrefix,
            JsonTaskId = json, PersistRawOutput = persistRaw
        };
    }
}