using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed partial class ClaudeHandoffTests
{
    [Fact]
    public async Task RootHookObservationsDefaultOffAndTrustedSelectionIsNotSerialized()
    {
        await using var fixture = new Fixture(); var seed = fixture.Options(); Assert.Null(seed.RootHookObservations);
        var selected = RootOptions(seed, (_, _) => throw new InvalidOperationException("unused-root-sink"), files: false);
        Assert.False(JsonSerializer.SerializeToElement(selected).TryGetProperty("RootHookObservations", out _));
        await using var run = await ClaudeHandoffRun.PrepareAsync(seed);
        using var settings = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(run.PrivateDirectory, "settings.json")));
        Assert.True(settings.RootElement.GetProperty("disableAllHooks").GetBoolean()); Assert.False(settings.RootElement.TryGetProperty("hooks", out _));
        Assert.Null(new ClaudeHandoffResult(false, null, null, false, false, null).RootHookObservations);
    }

    [Fact]
    public async Task RootHookObservationsRequirePrivateOriginalRetentionBeforePreparation()
    {
        await using var fixture = new Fixture();
        var options = RootOptions(fixture.Options(), (_, _) => throw new InvalidOperationException("must-not-send-root"), files: false, raw: false);
        Assert.Throws<InvalidDataException>(options.Validate); Assert.False(Directory.Exists(options.Launch.PrivateParent));
    }

    [Theory]
    [InlineData("UserPromptSubmit")]
    [InlineData("Stop")]
    public async Task RootHookObservationsFactoryUsesExactIntakeBytesAndLiteralMetadata(string name)
    {
        await using var fixture = new Fixture(); var at = DateTimeOffset.UtcNow;
        var bytes = ControlledRootHookScenario.Input(name, "native:controlled", fixture.Checkout, name == "Stop" ? null : ControlledRootHookScenario.First, true);
        var observed = ClaudeRootHookObservation.Create(bytes, fixture.Checkout, "native:controlled", fixture.Binding, "root-hook-unit", 1, at);
        Assert.Equal(SceneKind.HarnessObserved, observed.Kind); Assert.Equal(at, observed.At); Assert.Equal(Observed.Observed, observed.How);
        Assert.False(SceneEventValidation.ValidatePayload(observed)); Assert.Equal(new[] { "Hook" }, observed.Payload.EnumerateObject().Select(property => property.Name));
        var hook = observed.Payload.GetProperty("Hook"); Assert.Equal(name, hook.GetProperty("event").GetString());
        Assert.Equal(bytes.Length, hook.GetProperty("frameBytes").GetInt32()); Assert.Equal(ClaudeFileCaptureFiles.Digest(bytes), hook.GetProperty("frameDigest").GetString());
        Assert.Equal(at, hook.GetProperty("receivedAt").GetDateTimeOffset()); Assert.Equal("native:controlled", hook.GetProperty("nativeSessionId").GetString());
        if (name == "Stop") { Assert.True(hook.GetProperty("stopHookActive").GetBoolean()); Assert.False(hook.TryGetProperty("nativePromptId", out var prompt) && prompt.ValueKind != JsonValueKind.Null); }
        else { Assert.Equal(ControlledRootHookScenario.First, hook.GetProperty("nativePromptId").GetString()); Assert.False(hook.TryGetProperty("stopHookActive", out _)); }
        Assert.DoesNotContain("ROOT_PRIVATE", observed.Payload.GetRawText()); Assert.DoesNotContain("transcript", observed.Payload.GetRawText());
    }

    [Theory]
    [InlineData("foreign-session")]
    [InlineData("foreign-cwd")]
    [InlineData("child")]
    [InlineData("duplicate-key")]
    [InlineData("oversize")]
    public async Task RootHookObservationsFactoryRejectsForeignOrMalformedOriginalInput(string fault)
    {
        await using var fixture = new Fixture(); var bytes = ControlledRootHookScenario.Input("UserPromptSubmit", "native:controlled", fixture.Checkout, ControlledRootHookScenario.First, fault: fault);
        Assert.Throws<InvalidDataException>(() => ClaudeRootHookObservation.Create(bytes, fixture.Checkout, "native:controlled", fixture.Binding, "root-hook-unit", 1, DateTimeOffset.UtcNow));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RootHookObservationsOrdinaryRunUsesActualHelpersAndSeparateRawReceipts(bool files)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        await using var fixture = await ControlledHandoffFileFixture.CreateAsync(ct, new ToolQuietOutput(), asciiFixture: true, productionResultOnly: true, rootHookObservations: true);
        await RootScenarioAsync(fixture, "paired", files, ct);
        var seed = fixture.Options((row, token) => fixture.Service.ObserveFileAsync(fixture.Attempt, row, token), observeFiles: files);
        var options = RootOptions(seed, fixture.ObserveRootHookAsync, files);
        ClaudeHandoffResult result;
        await using (var run = await ClaudeHandoffRun.PrepareAsync(options, ct))
        {
            var settings = await RequireRootHandlersAsync(run, files, ct);
            var original = run.ExecuteAsync(ct); Assert.Same(original, run.ExecuteAsync(ct)); result = await original;
            Assert.True(result.ReadsCorrelated); Assert.True(result.Process is { ChildClosed: true, PipesDrained: true }); Assert.True(result.Bridge is { OwnedClosed: true });
            var rows = Assert.IsAssignableFrom<IReadOnlyList<RecordedEvent>>(result.RootHookObservations); Assert.Equal(4, rows.Count);
            await RequireLiteralRootRowsAsync(fixture, run, rows, "paired", ct);
            if (files) Assert.Equal(3, result.Files!.Versions.Count); else Assert.Null(result.Files);
            Assert.Equal(settings.GetProperty("hooks").GetProperty("UserPromptSubmit")[0].GetProperty("hooks")[0].GetProperty("args")[0].GetString(),
                settings.GetProperty("hooks").GetProperty("Stop")[0].GetProperty("hooks")[0].GetProperty("args")[0].GetString());
        }
        var revision = result.Observation!.Reads.Single().Packet.Includes.Single().Id;
        var reopened = await fixture.ReopenAsync(revision, ct);
        foreach (var row in result.RootHookObservations!) Assert.Contains(reopened.Events, saved => saved.Receipt == row.Receipt && saved.Metadata.Projection == ProjectionDisposition.RawOnly);
    }

    [Fact]
    public async Task RootHookObservationsUnpairedMissingIdsAndRepeatedStdinStayLiteral()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        await using var fixture = await ControlledHandoffFileFixture.CreateAsync(ct, new ToolQuietOutput(), asciiFixture: true, productionResultOnly: true, rootHookObservations: true);
        await RootScenarioAsync(fixture, "unpaired", files: false, ct);
        var options = RootOptions(fixture.Options((row, token) => fixture.Service.ObserveFileAsync(fixture.Attempt, row, token), observeFiles: false), fixture.ObserveRootHookAsync, files: false);
        await using var run = await ClaudeHandoffRun.PrepareAsync(options, ct); await RequireRootHandlersAsync(run, false, ct);
        var result = await run.ExecuteAsync(ct); Assert.True(result.ReadsCorrelated);
        var rows = Assert.IsAssignableFrom<IReadOnlyList<RecordedEvent>>(result.RootHookObservations); Assert.Equal(4, rows.Count);
        await RequireLiteralRootRowsAsync(fixture, run, rows, "unpaired", ct);
        Assert.Equal(3, rows.Count(row => row.Event.Payload.GetProperty("Hook").GetProperty("event").GetString() == "Stop"));
        Assert.NotEqual(rows[0].Event.SourceId, rows[3].Event.SourceId);
        Assert.Equal(rows[0].Event.Payload.GetProperty("Hook").GetProperty("frameDigest").GetString(), rows[3].Event.Payload.GetProperty("Hook").GetProperty("frameDigest").GetString());
    }
    [Fact]
    public async Task RootHookObservationsChangedPrivateHelperPreventsNativeStart()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        await using var fixture = await ControlledHandoffFileFixture.CreateAsync(ct, new ToolQuietOutput(), asciiFixture: true, productionResultOnly: true, rootHookObservations: true);
        await RootScenarioAsync(fixture, "paired", false, ct);
        var options = RootOptions(fixture.Options((row, token) => fixture.Service.ObserveFileAsync(fixture.Attempt, row, token), observeFiles: false), fixture.ObserveRootHookAsync, false);
        await using var run = await ClaudeHandoffRun.PrepareAsync(options, ct); var settings = await RequireRootHandlersAsync(run, false, ct);
        var helper = settings.GetProperty("hooks").GetProperty("UserPromptSubmit")[0].GetProperty("hooks")[0].GetProperty("args")[0].GetString()!;
        await File.AppendAllTextAsync(helper, "owned-helper-tamper", ct);
        var result = await run.ExecuteAsync(ct);
        Assert.False(result.StartRecorded); Assert.Null(result.Process); Assert.False(result.ReadsCorrelated);
        Assert.Empty(result.RootHookObservations ?? []);
        Assert.DoesNotContain((await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items, row => row.Event.Session == ControlledHandoffFileFixture.Recipient && row.Event.Kind == SceneKind.SessionStarted);
    }

    [Fact]
    public async Task RootHookObservationsCancellationJoinsTheOriginalPumpAndTrustedSinkBeforeEnd()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        await using var fixture = await ControlledHandoffFileFixture.CreateAsync(ct, new ToolQuietOutput(), asciiFixture: true, productionResultOnly: true, rootHookObservations: true);
        await RootScenarioAsync(fixture, "paired", false, ct);
        var entered = new TaskCompletionSource<SceneEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var confirmed = new TaskCompletionSource<RecordedEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<RecordedEvent> Hold(SceneEvent value, CancellationToken _)
        {
            entered.TrySetResult(value); await release.Task;
            var saved = await fixture.ObserveRootHookAsync(value, CancellationToken.None); confirmed.TrySetResult(saved); return saved;
        }
        var options = RootOptions(fixture.Options((row, token) => fixture.Service.ObserveFileAsync(fixture.Attempt, row, token), observeFiles: false), Hold, false);
        await using var run = await ClaudeHandoffRun.PrepareAsync(options, ct); await RequireRootHandlersAsync(run, false, ct);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var original = run.ExecuteAsync(cancellation.Token); Task close = Task.CompletedTask;
        try
        {
            await entered.Task.WaitAsync(ct); cancellation.Cancel(); close = run.DisposeAsync().AsTask();
            Assert.Throws<ObjectDisposedException>(() => { _ = run.ExecuteAsync(); });
            Assert.False(close.IsCompleted); Assert.False(original.IsCompleted); Assert.False(confirmed.Task.IsCompleted);
            Assert.DoesNotContain((await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items, row => row.Event.Session == ControlledHandoffFileFixture.Recipient && row.Event.Kind == SceneKind.SessionEnded);
            release.TrySetResult(); await close.WaitAsync(ct); var result = await original;
            Assert.True(original.IsCompletedSuccessfully && close.IsCompletedSuccessfully); Assert.True(result.Process is { ChildClosed: true, PipesDrained: true });
            Assert.True(result.Bridge is { OwnedClosed: true }); Assert.True(result.EndRecorded); Assert.False(result.ReadsCorrelated);
            var rows = Assert.IsAssignableFrom<IReadOnlyList<RecordedEvent>>(result.RootHookObservations); Assert.NotEmpty(rows);
            var first = await confirmed.Task; Assert.Contains(rows, row => row.Receipt == first.Receipt && row.Metadata.Projection == ProjectionDisposition.RawOnly);
            Assert.All(rows, row => Assert.Equal(SceneKind.HarnessObserved, row.Event.Kind));
            var frozen = JsonSerializer.Serialize(rows, SceneEventJson.Options); await run.DisposeAsync();
            Assert.Equal(frozen, JsonSerializer.Serialize(result.RootHookObservations, SceneEventJson.Options));
        }
        finally { release.TrySetResult(); await run.DisposeAsync(); await original; }
    }

    [Fact]
    public async Task RootHookObservationsCancellationLetsAnOpenHelperCommitFinishBeforeTheCliTreeStops()
    {
        // 8 Dec full run: cancellation stopped the CLI tree while a later helper had written 00000002.bytes but not
        // 00000002.json; the strict post-sink proof then refused the held, already saved first row and the result was empty.
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        await using var fixture = await ControlledHandoffFileFixture.CreateAsync(ct, new ToolQuietOutput(), asciiFixture: true, productionResultOnly: true, rootHookObservations: true);
        await RootScenarioAsync(fixture, "paired", false, ct, commitGate: true);
        var entered = new TaskCompletionSource<SceneEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<RecordedEvent> Hold(SceneEvent value, CancellationToken _)
        { entered.TrySetResult(value); await release.Task; return await fixture.ObserveRootHookAsync(value, CancellationToken.None); }
        var options = RootOptions(fixture.Options((row, token) => fixture.Service.ObserveFileAsync(fixture.Attempt, row, token), observeFiles: false), Hold, false);
        await using var run = await ClaudeHandoffRun.PrepareAsync(options, ct); await RequireRootHandlersAsync(run, false, ct);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var original = run.ExecuteAsync(cancellation.Token);
        var commitRelease = Path.Combine(fixture.WitnessRoot, "root-commit-release");
        try
        {
            var first = await entered.Task.WaitAsync(ct);
            await File.WriteAllBytesAsync(Path.Combine(fixture.WitnessRoot, "root-commit-start"), [], ct);
            var entry = Path.Combine(fixture.WitnessRoot, "root-commit-entered");
            while (!File.Exists(entry)) await Task.Delay(10, ct);
            // The helper may still hold the file, or not have written the id yet: read until a whole id is there.
            var pid = 0;
            while (true)
            {
                try
                {
                    if (int.TryParse(await File.ReadAllTextAsync(entry, ct), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out pid)) break;
                }
                catch (IOException) { }
                await Task.Delay(10, ct);
            }
            using var cli = System.Diagnostics.Process.GetProcessById(pid);
            cancellation.Cancel();
            await Task.WhenAny(cli.WaitForExitAsync(ct), Task.Delay(TimeSpan.FromSeconds(2), ct));
            var stoppedInsideCommit = cli.HasExited;
            await File.WriteAllBytesAsync(commitRelease, [], ct); await cli.WaitForExitAsync(ct);
            release.TrySetResult(); var result = await original.WaitAsync(ct);
            Assert.True(result.Process is { ChildClosed: true, PipesDrained: true }); Assert.True(result.EndRecorded); Assert.False(result.ReadsCorrelated);
            var rows = Assert.IsAssignableFrom<IReadOnlyList<RecordedEvent>>(result.RootHookObservations); Assert.NotEmpty(rows);
            Assert.False(stoppedInsideCommit, "the CLI tree stopped inside an open helper commit");
            Assert.Equal(2, rows.Count); Assert.Equal(first.SourceId, rows[0].Event.SourceId);
            Assert.All(rows, row => Assert.Equal(ProjectionDisposition.RawOnly, row.Metadata.Projection));
        }
        finally
        {
            release.TrySetResult();
            if (!File.Exists(commitRelease)) await File.WriteAllBytesAsync(commitRelease, [], CancellationToken.None);
            await run.DisposeAsync(); await original;
        }
    }

    [Fact]
    public async Task RootHookObservationsLostReplyReopensTheExactOriginalHookJournalWithoutResend()
    {
        await using var fixture = new Fixture(); var root = Path.Combine(fixture.Root, "root-journal"); ClaudeSubagentHookFiles.CreateDirectory(root);
        var at = DateTimeOffset.UtcNow; var bytes = ControlledRootHookScenario.Input("UserPromptSubmit", "native:controlled", fixture.Checkout, ControlledRootHookScenario.First);
        // Approved contract constructed directly: this specifically exercises the existing journal's new Hook category.
        var observed = new SceneEvent(0, "hook:unit-recovery", at, Fixture.Workspace, fixture.Binding.Session, HarnessId.ClaudeCode,
            SceneKind.HarnessObserved, Observed.Observed, JsonSerializer.SerializeToElement(new { Hook = new
            {
                protocol = "claude-code-root-hook-v1", run = "root-hook-recovery", ordinal = 1, receivedAt = at,
                frameDigest = ClaudeFileCaptureFiles.Digest(bytes), frameBytes = bytes.Length, @event = "UserPromptSubmit",
                nativeSessionId = "native:controlled", nativePromptId = ControlledRootHookScenario.First
            } }));
        Assert.False(SceneEventValidation.ValidatePayload(observed)); var sends = 0; RecordedEvent? committed = null;
        Task<RecordedEvent> Commit(SceneEvent value, CancellationToken _)
        {
            committed ??= new(value with { Seq = 1 }, new("receipt:root-hook", value.Workspace, value.SourceId, 1),
                new(ProjectionDisposition.RawOnly, ExportStatus.NotApplicable, false)); return Task.FromResult(committed);
        }
        var recorder = new CliEventRecorder(root, "root-hook-recovery", fixture.Binding, async (value, token) =>
        { sends++; await Commit(value, token); throw new IOException("authored-lost-reply"); }, TimeSpan.FromSeconds(5));
        try
        {
            await recorder.RetainFrameAsync(bytes, 1, at);
            await Assert.ThrowsAsync<InvalidDataException>(() => recorder.RecordAsync(observed, ProjectionDisposition.RawOnly));
        }
        finally { await recorder.DisposeAsync(); }
        Assert.NotNull(committed); Assert.Equal(1, sends);
        await using var recovered = new ClaudeCliOutboxRecovery(root, fixture.Binding, Commit,
            _ => Task.FromResult<IReadOnlyList<RecordedEvent>>([committed!]), TimeSpan.FromSeconds(5));
        var rows = await recovered.RecoverAsync(); var saved = Assert.Single(rows);
        Assert.Equal(committed!.Receipt, saved.Receipt); Assert.Equal(ProjectionDisposition.RawOnly, saved.Metadata.Projection); Assert.Equal(1, sends);
        Assert.Equal(bytes, await ClaudeFileCaptureFiles.ReadPrivateAsync(Path.Combine(root, "cli-recording", "00000000000000000001.frame"), 262144));
    }

    [Fact]
    public async Task RootHookObservationsLateFailureMarkerDuringOriginalReadIsRefusedBeforePublication()
    {
        await using var fixture = new Fixture(); var called = false;
        var options = RootOptions(fixture.Options(), (_, _) => throw new InvalidOperationException("must-not-publish"), files: false);
        await using var run = await ClaudeHandoffRun.PrepareAsync(options);
        var plan = Assert.IsType<ClaudeRootHookPlan>(run.PreparedLaunch.RootHooks);
        var marker = Path.Combine(plan.Configuration.Directory, "capture.failed");
        await Assert.ThrowsAsync<InvalidDataException>(() => plan.ReadAsync(async () =>
        {
            called = true;
            await ClaudeSubagentHookFiles.WriteNewAsync(marker, "late-owned-marker"u8.ToArray(), CancellationToken.None);
        }));
        Assert.True(called); Assert.Equal("late-owned-marker"u8.ToArray(), await ClaudeFileCaptureFiles.ReadPrivateAsync(marker, 64));
        Assert.Equal(0, fixture.Starts); Assert.Equal(0, fixture.Ends);
    }
    private static ClaudeHandoffOptions RootOptions(ClaudeHandoffOptions seed, ClaudeEventSink sink, bool files, bool raw = true)
    {
        var launch = seed.Launch;
        return new(launch.Executable, launch.Dotnet, launch.BridgeAssembly, launch.PrivateParent, seed.Checkout, seed.TaskId, seed.Binding, seed.Handoff,
            seed.ObserveStarted, seed.ObserveEnded, seed.ReadCanonical, seed.ReadIssuedPacket)
        {
            AllowFileTools = files, FileObservations = files ? seed.FileObservations : null, ToolObservations = seed.ToolObservations,
            RootHookObservations = new(typeof(ClaudeHandoffRun).Assembly.Location, sink), PersistRawOutput = raw, JsonTaskId = seed.ExecutablePrefix.Contains("--c15-file-version-fixture"),
            BitdeerRoute = seed.BitdeerRoute, ObserveBridge = seed.ObserveBridge, Timeout = seed.Timeout,
            CaptureByteLimit = seed.CaptureByteLimit, ExecutablePrefix = seed.ExecutablePrefix
        };
    }
    private static async Task RootScenarioAsync(ControlledHandoffFileFixture fixture, string scenario, bool files, CancellationToken ct, bool commitGate = false)
    {
        var config = JsonNode.Parse(await File.ReadAllBytesAsync(fixture.Configuration, ct))!;
        config["RootHookScenario"] = scenario; config["RootHookReadOnly"] = !files;
        if (commitGate) config["RootHookCommitGate"] = true;
        await File.WriteAllTextAsync(fixture.Configuration, config.ToJsonString(), ct);
    }
    private static async Task<JsonElement> RequireRootHandlersAsync(ClaudeHandoffRun run, bool files, CancellationToken ct)
    {
        using var document = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(run.PrivateDirectory, "settings.json"), ct)); var settings = document.RootElement;
        Assert.False(settings.GetProperty("disableAllHooks").GetBoolean());
        Assert.True(settings.TryGetProperty("hooks", out var hooks) && hooks.TryGetProperty("UserPromptSubmit", out _) && hooks.TryGetProperty("Stop", out _), "actual normal-run settings must install both observer hooks");
        foreach (var name in new[] { "UserPromptSubmit", "Stop" })
        {
            var handler = hooks.GetProperty(name)[0].GetProperty("hooks")[0]; var args = handler.GetProperty("args").EnumerateArray().Select(value => value.GetString()!).ToArray();
            Assert.Contains("claude-root-observation-hook", args); Assert.DoesNotContain("claude-root-stop-hook", args);
            Assert.DoesNotContain("..", Path.GetRelativePath(run.PrivateDirectory, args[0]).Split(Path.DirectorySeparatorChar));
            ClaudeSubagentHookFiles.RequireFile(args[0]);
            Assert.Equal(SHA256.HashData(await File.ReadAllBytesAsync(typeof(ClaudeHandoffRun).Assembly.Location, ct)), SHA256.HashData(await File.ReadAllBytesAsync(args[0], ct)));
        }
        if (files)
        {
            Assert.True(hooks.TryGetProperty("PreToolUse", out _) && hooks.TryGetProperty("PostToolUse", out _));
            Assert.Equal(hooks.GetProperty("PreToolUse")[0].GetProperty("hooks")[0].GetProperty("args")[0].GetString(), hooks.GetProperty("Stop")[0].GetProperty("hooks")[0].GetProperty("args")[0].GetString());
        }
        else { Assert.False(hooks.TryGetProperty("PreToolUse", out _)); Assert.False(hooks.TryGetProperty("PostToolUse", out _)); }
        return settings.Clone();
    }
    private static async Task RequireLiteralRootRowsAsync(ControlledHandoffFileFixture fixture, ClaudeHandoffRun run,
        IReadOnlyList<RecordedEvent> rows, string scenario, CancellationToken ct)
    {
        var native = ControlledHandoffFileFixture.NativeSessionPrefix + fixture.Id;
        var inputs = ControlledRootHookScenario.Inputs(scenario, native, fixture.Checkout);
        var canonical = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items;
        var end = canonical.Single(row => row.Event.Session == ControlledHandoffFileFixture.Recipient && row.Event.Kind == SceneKind.SessionEnded);
        for (var index = 0; index < rows.Count; index++)
        {
            var row = rows[index]; var hook = row.Event.Payload.GetProperty("Hook");
            Assert.Equal(SceneKind.HarnessObserved, row.Event.Kind); Assert.Equal(ProjectionDisposition.RawOnly, row.Metadata.Projection);
            Assert.Equal(new[] { "Hook" }, row.Event.Payload.EnumerateObject().Select(property => property.Name));
            Assert.True(row.Receipt.Seq < end.Receipt.Seq); Assert.Equal(native, hook.GetProperty("nativeSessionId").GetString());
            Assert.Equal(row.Event.At, hook.GetProperty("receivedAt").GetDateTimeOffset()); Assert.Equal(index + 1, hook.GetProperty("ordinal").GetInt64());
            Assert.Equal(inputs[index].Length, hook.GetProperty("frameBytes").GetInt32()); Assert.Equal(ClaudeFileCaptureFiles.Digest(inputs[index]), hook.GetProperty("frameDigest").GetString());
            Assert.DoesNotContain("ROOT_PRIVATE", row.Event.Payload.GetRawText()); Assert.DoesNotContain("transcript", row.Event.Payload.GetRawText());
            Assert.Contains(canonical, actual => actual.Receipt == row.Receipt && SceneEventJson.Serialize(actual.Event) == SceneEventJson.Serialize(row.Event));
            var path = Path.Combine(run.PrivateDirectory, "root-hook-observations", "cli-recording", (index + 1).ToString("D20") + ".frame");
            Assert.Equal(inputs[index], await ClaudeFileCaptureFiles.ReadPrivateAsync(path, 262144, ct));
        }
        Assert.DoesNotContain(canonical, row => row.Event.Kind is SceneKind.TurnStarted or SceneKind.TurnEnded);
        using var helpers = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(fixture.WitnessRoot, "root-helper-exits.json"), ct));
        Assert.Equal(4, helpers.RootElement.GetArrayLength());
        foreach (var helper in helpers.RootElement.EnumerateArray())
        { Assert.True(helper.GetProperty("Pid").GetInt32() > 0); Assert.Equal(0, helper.GetProperty("ExitCode").GetInt32()); Assert.Equal(0, helper.GetProperty("StdoutCharacters").GetInt32()); Assert.Equal(0, helper.GetProperty("StderrCharacters").GetInt32()); }
    }
}
