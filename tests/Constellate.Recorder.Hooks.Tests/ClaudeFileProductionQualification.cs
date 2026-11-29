using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Recorder.Hooks;
using Xunit.Abstractions;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>Explicit production capture qualification; controlled composition never supplies installed-native evidence.</summary>
internal static class ClaudeFileProductionQualification
{
    private const string Entry = "--qualify-claude-file-production", Model = "zai-org/GLM-5.3";
    internal static bool TryParseArguments(string[] args, out string[] ordinary)
    {
        ordinary = args is [Entry, "--allow-actual-model", _, "--bitdeer-model", _, "--evidence-root", _, "--observe-tools" or "--observe-root-hooks"] ? args[..7] : args;
        return ordinary is [Entry, "--allow-actual-model", var executable, "--bitdeer-model", Model, "--evidence-root", var root] &&
            Path.IsPathFullyQualified(executable) && Path.IsPathFullyQualified(root) &&
            !executable.Any(char.IsControl) && !root.Any(char.IsControl);
    }
    internal static async Task<int> DispatchAsync(string[] args, Func<string, string?>? readVariable = null)
    {
        if (!TryParseArguments(args, out var ordinary)) return 2;
        var executable = ordinary[2]; var root = ordinary[6];
        try
        {
            if (!OperatingSystem.IsWindows() || !File.Exists(executable) || Path.Exists(root) ||
                !Path.GetFileName(executable).Equals("claude.exe", StringComparison.OrdinalIgnoreCase)) return 2;
            StandardCliLaunch.RealPath(executable); StandardCliLaunch.RealPath(root);
            if (await ClaudeFileSchemaQualification.FileHashAsync(executable) != ClaudeFileSchemaQualification.NativeSha256) return 2;
            // Only a valid explicit pinned native opt-in may reach this in-memory runtime lookup.
            var key = (readVariable ?? Environment.GetEnvironmentVariable)("BITDEER_API_KEY");
            if (key is null) return 2;
            var route = new ClaudeBitdeerRoute(Model, key, costCapped: true);
            using var setup = new CancellationTokenSource(TimeSpan.FromMinutes(12));
            return await RunCoreAsync(root, executable, route, Console.Out, null, setup.Token, observeTools: args.Length == 8, observeRootHooks: args.Length == 8 && args[7] == "--observe-root-hooks");
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        { await SafeOutputAsync(Console.Out, "production-qualification-unconfirmed"); return 1; }
    }
    internal static Task<int> RunControlledAsync(string root, TextWriter output, CancellationToken ct, bool matchingRelease = true, bool observeTools = false, bool observeRootHooks = false) =>
        RunCoreAsync(root, null, new(ClaudeBitdeerRouteTests.FixtureModel, ClaudeBitdeerRouteTests.FixtureCredential, costCapped: true), output,
            (path, hash) => ClaudeFileSchemaQualification.SaveAsync(path, new
            { PermitModelStart = true, ManifestSHA256 = matchingRelease ? hash : new string('0', 64) }), ct, observeTools || observeRootHooks, observeRootHooks);

    private static async Task<int> RunCoreAsync(string root, string? executable, ClaudeBitdeerRoute route,
        TextWriter output, Func<string, string, Task>? controlledRelease, CancellationToken ct, bool observeTools, bool observeRootHooks)
    {
        ControlledHandoffFileFixture? fixture = null; ClaudeHandoffRun? run = null; Task<ClaudeHandoffResult>? original = null;
        ClaudeHandoffResult? result = null;
        var qualified = false; var cleanup = false; var fixtureCleanup = false; var released = false;
        var callbacks = 0; int? fileWrittenCount = null, reopenedReceipts = null, supersessions = null;
        bool? publishedBeforeEnd = null, toolReceiptsVerified = null, toolFilesVerified = null;
        int? toolCalls = null, toolReturns = null, reopenedTools = null;
        int? rootNotifications = null, userPrompts = null, stops = null, reopenedRoots = null;
        bool? rootReceiptsVerified = null, rootBytesVerified = null, rootBeforeEndVerified = null;
        string? runDirectory = null; string? manifestHash = null;
        var stage = "prepare-owned-fixture"; string? failureStage = null; string? failureKind = null;
        void Fail(Exception error)
        {
            failureStage ??= stage;
            failureKind ??= error switch
            {
                OperationCanceledException => "cancelled", InvalidDataException => "invalid-data",
                UnauthorizedAccessException => "access", IOException => "io", _ => "operation-failed"
            };
            qualified = false;
        }
        try
        {
            fixture = await ControlledHandoffFileFixture.CreateAsync(ct, new QuietOutput(), asciiFixture: true,
                ownerRoot: root, productionResultOnly: executable is null, toolObservations: observeTools, rootHookObservations: observeRootHooks);
            if (observeRootHooks && executable is null)
            {
                var authored = System.Text.Json.Nodes.JsonNode.Parse(await File.ReadAllBytesAsync(fixture.Configuration, ct))!;
                authored["RootHookScenario"] = "paired";
                await File.WriteAllTextAsync(fixture.Configuration, authored.ToJsonString(), ct);
            }
            var seed = fixture.Options(async (observation, token) =>
            {
                var saved = await fixture.Service.ObserveFileAsync(fixture.Attempt, observation, token);
                Interlocked.Increment(ref callbacks); return saved;
            }, executable: executable, route: route);
            ClaudeEventSink? toolObserver = observeTools ? fixture.ObserveToolAsync : null;
            ClaudeEventSink? rootObserver = observeRootHooks ? fixture.ObserveRootHookAsync : null;
            var options = SelectedOptions(seed, toolObserver, rootObserver);
            var before = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items;
            ClaudeHandoffCorrelation.RequireRequest(options, before);
            stage = "prepare-original-run";
            run = await ClaudeHandoffRun.PrepareAsync(options, ct);
            var launch = run.PreparedLaunch; runDirectory = run.PrivateDirectory;
            if (launch.Directory != runDirectory || launch.FileCapture is not { } plan) throw Invalid();
            await plan.RequireAsync(ct);
            var sealedFiles = new List<(string Relative, string SHA256)>();
            foreach (var relative in new[] { "settings.json", "mcp.json", "connection.json", "file-capture/capture.json" }
                .Concat(plan.Configuration.HelperDigests.Keys.Order(StringComparer.Ordinal).Select(name => "file-capture/helper/" + name)))
                sealedFiles.Add((relative, await ClaudeFileSchemaQualification.FileHashAsync(Path.Combine(runDirectory, relative.Replace('/', Path.DirectorySeparatorChar)))));
            if (observeRootHooks)
            {
                var rootPlan = launch.RootHooks ?? throw Invalid(); await rootPlan.RequireAsync(ct);
                sealedFiles.Add(("root-hook-capture/capture.json", await ClaudeFileSchemaQualification.FileHashAsync(rootPlan.ConfigurationPath)));
            }
            var start = launch.StartInfo(); // Never serialize ProcessStartInfo, credentials or its environment.
            var executableHash = await ClaudeFileSchemaQualification.FileHashAsync(start.FileName);
            if (executable is not null && executableHash != ClaudeFileSchemaQualification.NativeSha256) throw Invalid();
            var fixtureHash = await ClaudeFileSchemaQualification.FileHashAsync(fixture.Configuration);
            var baseline = Path.Combine(fixture.Checkout, "baseline.txt");
            var baselineHash = await ClaudeFileSchemaQualification.FileHashAsync(baseline);
            RequireInitiallyAbsent(fixture.Checkout);
            var manifest = new
            {
                SchemaVersion = 1, Mode = Mode(executable), SyntheticTaskAndDonorSetup = true,
                FixtureScenario = ClaudeFileSchemaQualification.FixtureScenario(schemaOnly: false),
                ConfiguredModel = executable is null ? ClaudeBitdeerRouteTests.FixtureModel : Model,
                Provider = executable is null ? "controlled-no-provider" : "Bitdeer",
                ExecutableSHA256 = executableHash, ExecutablePrefixEmpty = options.ExecutablePrefix.Count == 0,
                Files = sealedFiles.Select(file => new { Path = file.Relative, file.SHA256 }).ToArray(),
                FixtureConfigurationSHA256 = fixtureHash, BaselineSHA256 = baselineHash,
                GoalDigest = ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(ClaudeFileSchemaQualification.TaskInstructions(root, true, schemaOnly: false))),
                HandoffDigest = ClaudeFileCaptureFiles.Digest(JsonSerializer.SerializeToUtf8Bytes(options.Handoff)),
                KnownWorkingFilesInitiallyAbsent = true, WorkingDirectory = launch.WorkspaceDirectory, RunDirectory = runDirectory,
                ArgumentsDigest = ClaudeFileCaptureFiles.Digest(JsonSerializer.SerializeToUtf8Bytes(start.ArgumentList.ToArray())),
                StdinDigest = ClaudeFileCaptureFiles.Digest(ClaudeFileCaptureFiles.Utf8.GetBytes(launch.Stdin)), StdinTaskIdOnly = false,
                HostFileObservations = true, FileWrittenProducer = true, PersistRawOutput = options.PersistRawOutput,
                OwnerTimeoutMilliseconds = (long)options.Timeout.TotalMilliseconds, ExecutionOuterTimeoutMilliseconds = 180000,
                NativeOwnLogs = "unchanged; outside the launcher's raw-output guarantee"
            };
            var manifestPath = Path.Combine(root, "prepared-manifest.json");
            var manifestOutput = ClaudeFileSchemaQualification.WithTaskInput(
                ClaudeFileSchemaQualification.WithCostControls(manifest, start), options, launch);
            if (observeTools)
            {
                var selected = JsonSerializer.SerializeToNode(manifestOutput)!.AsObject();
                selected["ToolRecording"] = JsonSerializer.SerializeToNode(new
                {
                    Enabled = true, HostOwnerOptIn = true, Projection = "raw-only",
                    PrivateFrameJournalSelected = true, PersistRawOutputSelected = true,
                    Reporting = "metadata-and-receipts-only; raw frames and stdout/stderr stay owner-private"
                });
                manifestOutput = selected;
            }
            if (observeRootHooks)
            {
                var selected = JsonSerializer.SerializeToNode(manifestOutput)!.AsObject();
                selected["RootHookRecording"] = JsonSerializer.SerializeToNode(new
                {
                    Enabled = true, HostOwnerOptIn = true, Projection = "raw-only", EventKind = "HarnessObserved",
                    Events = new[] { "UserPromptSubmit", "Stop" }, Configuration = "root-hook-capture/capture.json",
                    ConfigurationSHA256 = sealedFiles.Single(file => file.Relative == "root-hook-capture/capture.json").SHA256,
                    PrivateOriginalStdinSelected = true, ToolRecordingAndPrivateRawPersistenceImplied = true,
                    RootIdentity = "successfully-validated-stream-init",
                    Meaning = "literal notifications; no turn/task completion or native-occurrence-time claim"
                });
                manifestOutput = selected;
            }
            await ClaudeFileSchemaQualification.SaveAsync(manifestPath, manifestOutput);
            manifestHash = await ClaudeFileSchemaQualification.FileHashAsync(manifestPath);
            stage = "await-prepared-release";
            await SafeOutputAsync(output, "production-prepared manifest-sha=" + manifestHash);
            var releasePath = Path.Combine(root, "release.json");
            if (Path.Exists(releasePath)) throw Invalid();
            if (controlledRelease is not null) await controlledRelease(releasePath, manifestHash);
            await ClaudeFileSchemaQualification.AwaitPreparedReleaseAsync(releasePath, manifestHash, ct);
            released = true; stage = "revalidate-exact-original";
            if (await ClaudeFileSchemaQualification.FileHashAsync(manifestPath) != manifestHash ||
                await ClaudeFileSchemaQualification.FileHashAsync(start.FileName) != executableHash ||
                await ClaudeFileSchemaQualification.FileHashAsync(fixture.Configuration) != fixtureHash ||
                await ClaudeFileSchemaQualification.FileHashAsync(baseline) != baselineHash) throw Invalid();
            foreach (var file in sealedFiles)
                if (await ClaudeFileSchemaQualification.FileHashAsync(Path.Combine(runDirectory, file.Relative.Replace('/', Path.DirectorySeparatorChar))) != file.SHA256) throw Invalid();
            await plan.RequireAsync(ct); RequireInitiallyAbsent(fixture.Checkout);
            if (observeRootHooks) await (launch.RootHooks ?? throw Invalid()).RequireFreshAsync(ct);
            using var executionDeadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
            executionDeadline.CancelAfter(TimeSpan.FromMinutes(3));
            stage = "execute-exact-original";
            original = run.ExecuteAsync(executionDeadline.Token);
            result = await original;
            await run.DisposeAsync(); cleanup = true;
            stage = "verify-production-capture";
            var canonical = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items;
            fileWrittenCount = canonical.Count(item => item.Event.Kind == SceneKind.FileWritten && item.Event.Session == ControlledHandoffFileFixture.Recipient);
            if (!result.ReadsCorrelated || !result.StartRecorded || !result.EndRecorded ||
                result.Process is not { Outcome: StandardCliOutcome.Completed, ChildClosed: true, PipesDrained: true } ||
                result.Bridge is not { OwnedClosed: true } || result.Observation is not { } observation ||
                observation.ReportedModel != (executable is null ? "controlled-file-fixture" : Model) ||
                Volatile.Read(ref callbacks) != 3 || fileWrittenCount != 3) throw Invalid();
            await VerifyFilesAsync(fixture, launch, result, canonical, ct);
            supersessions = result.Files!.Versions.Count(version => version.Observation.Event.Payload.TryGetProperty("SUPERSEDES", out _));
            var ended = canonical.Single(item => item.Event.Kind == SceneKind.SessionEnded && item.Event.Session == ControlledHandoffFileFixture.Recipient);
            publishedBeforeEnd = result.Files.Versions.All(version => version.Observation.Recorded.Receipt.Seq < ended.Receipt.Seq);
            if (publishedBeforeEnd is not true || supersessions != 1) throw Invalid();
            if (observeTools)
            {
                stage = "verify-tool-observations";
                var verified = await VerifyToolsAsync(runDirectory, result, canonical, ended.Receipt.Seq, ct);
                toolCalls = verified.Calls; toolReturns = verified.Returns; toolReceiptsVerified = true;
                toolFilesVerified = true;
            }
            if (observeRootHooks)
            {
                stage = "verify-root-hook-observations";
                var verified = await VerifyRootHooksAsync(runDirectory, options, launch, result, canonical, ended.Receipt.Seq, ct);
                rootNotifications = verified.Notifications; userPrompts = verified.Prompts; stops = verified.Stops;
                rootReceiptsVerified = true; rootBytesVerified = true; rootBeforeEndVerified = true;
            }
            stage = "reopen-real-store";
            var revision = observation.Reads.Single().Packet.Includes.Single().Id;
            var reopened = await fixture.ReopenAsync(revision, ct);
            reopenedReceipts = result.Files.Versions.Count(version =>
                reopened.Events.Any(item => item.Receipt == version.Observation.Recorded.Receipt &&
                    item.Event.SourceId == version.Observation.Event.SourceId &&
                    SceneEventJson.Serialize(item.Event) == SceneEventJson.Serialize(version.Observation.Recorded.Event) &&
                    SceneEventJson.CanonicalContent(item.Event, Observed.Observed) == SceneEventJson.CanonicalContent(version.Observation.Event, Observed.Observed) &&
                    item.Metadata.Projection == ProjectionDisposition.Applied) &&
                reopened.Recipients.Any(item => item.Session == ControlledHandoffFileFixture.Recipient && item.Artifact == version.Observation.ArtifactId && item.Revision == revision));
            if (reopenedReceipts != 3) throw Invalid();
            if (observeTools)
            {
                var observations = result.ToolObservations ?? throw Invalid();
                reopenedTools = observations.Count(saved => reopened.Events.Any(item => item.Receipt == saved.Receipt &&
                    item.Metadata.Projection == ProjectionDisposition.RawOnly && SceneEventJson.Serialize(item.Event) == SceneEventJson.Serialize(saved.Event)));
                if (reopenedTools != observations.Count) throw Invalid();
            }
            else if (HasRawOutput(runDirectory)) throw Invalid();
            if (observeRootHooks)
            {
                var observations = result.RootHookObservations ?? throw Invalid();
                reopenedRoots = observations.Count(saved => reopened.Events.Any(item => item.Receipt == saved.Receipt &&
                    item.Metadata.Projection == ProjectionDisposition.RawOnly && SceneEventJson.Serialize(item.Event) == SceneEventJson.Serialize(saved.Event)));
                if (reopenedRoots != observations.Count) throw Invalid();
            }
            qualified = true;
        }
        catch (Exception error) when (error is not OutOfMemoryException) { Fail(error); }
        finally
        {
            stage = "cleanup-original";
            if (original is not null)
                try { result = await original; } catch (Exception error) when (error is not OutOfMemoryException) { Fail(error); }
            if (run is not null)
                try { await run.DisposeAsync(); cleanup = true; } catch (Exception error) when (error is not OutOfMemoryException) { Fail(error); }
            stage = "cleanup-owned-fixture";
            if (fixture is not null)
                try { await fixture.DisposeAsync(); fixtureCleanup = true; } catch (Exception error) when (error is not OutOfMemoryException) { Fail(error); }
        }
        qualified &= cleanup && fixtureCleanup;
        if (fixture is not null)
        {
            try
            {
                object status = new
                {
                    SchemaVersion = 1, Mode = Mode(executable), Qualified = qualified,
                    NativeModelExecuted = executable is null ? (bool?)false : null,
                    NativeCliStarted = executable is not null && result?.StartRecorded == true ? (bool?)true : null,
                    NativeModelActivity = executable is null ? "controlled-no-model" : "not-independently-reported",
                    InstalledNativeProductionPassed = executable is not null && qualified,
                    Prepared = manifestHash is not null, Released = released, ExecutionEntered = original is not null, RunDirectory = runDirectory, ManifestSHA256 = manifestHash,
                    StartRecorded = result?.StartRecorded, EndRecorded = result?.EndRecorded,
                    ReadsCorrelated = result?.ReadsCorrelated, Outcome = result?.Process?.Outcome.ToString(),
                    ChildClosed = result?.Process?.ChildClosed, PipesDrained = result?.Process?.PipesDrained,
                    BridgeOwnedClosed = result?.Bridge?.OwnedClosed, CleanupConfirmed = cleanup, FixtureCleanupConfirmed = fixtureCleanup,
                    HostFileObservations = fileWrittenCount.HasValue ? (bool?)(fileWrittenCount.Value > 0) : null,
                    FileWrittenProducer = fileWrittenCount.HasValue ? (bool?)(fileWrittenCount.Value > 0) : null,
                    FileWrittenCount = fileWrittenCount, VersionCount = result?.Files?.Versions.Count,
                    ReopenedReceipts = reopenedReceipts, SupersessionCount = supersessions, PublishedBeforeSessionEnd = publishedBeforeEnd,
                    RawOutputPersisted = runDirectory is not null ? (bool?)HasRawOutput(runDirectory) : null,
                    FailureStage = failureStage, FailureKind = failureKind, CommitCoverage = "not reported"
                };
                if (observeTools)
                {
                    var selected = JsonSerializer.SerializeToNode(status)!.AsObject();
                    selected["ToolRecording"] = JsonSerializer.SerializeToNode(new
                    {
                        Enabled = true, ToolCalledCount = toolCalls, ToolReturnedCount = toolReturns,
                        CanonicalReceiptsVerified = toolReceiptsVerified, ReopenedReceipts = reopenedTools,
                        PrivateJournalAndRawLogsVerified = toolFilesVerified,
                        Reporting = "metadata-and-receipts-only; raw frames and stdout/stderr stay owner-private"
                    });
                    status = selected;
                }
                if (observeRootHooks)
                {
                    var selected = JsonSerializer.SerializeToNode(status)!.AsObject();
                    selected["RootHookRecording"] = JsonSerializer.SerializeToNode(new
                    {
                        Enabled = true, NotificationCount = rootNotifications, UserPromptSubmitCount = userPrompts, StopCount = stops,
                        CanonicalReceiptsVerified = rootReceiptsVerified, OriginalBytesVerified = rootBytesVerified,
                        BeforeSessionEndVerified = rootBeforeEndVerified, ReopenedReceipts = reopenedRoots,
                        Meaning = "literal notifications; no turn/task completion or native-occurrence-time claim"
                    });
                    status = selected;
                }
                await ClaudeFileSchemaQualification.SaveAsync(Path.Combine(root, "production-status.json"), status);
            }
            catch (Exception error) when (error is not OutOfMemoryException)
            { qualified = false; await SafeOutputAsync(output, "production-status-persistence-unconfirmed"); }
        }
        await SafeOutputAsync(output, qualified ? "production-qualified" : "production-unconfirmed");
        return qualified ? 0 : 1;
    }
    private static ClaudeHandoffOptions SelectedOptions(ClaudeHandoffOptions seed, ClaudeEventSink? toolObserver, ClaudeEventSink? rootObserver)
    {
        var launch = seed.Launch;
        return new(launch.Executable, launch.Dotnet, launch.BridgeAssembly, launch.PrivateParent, seed.Checkout, seed.TaskId,
            seed.Binding, seed.Handoff, seed.ObserveStarted, seed.ObserveEnded, seed.ReadCanonical, seed.ReadIssuedPacket)
        {
            AllowFileTools = true, FileObservations = seed.FileObservations, ToolObservations = toolObserver, BitdeerRoute = seed.BitdeerRoute,
            ObserveBridge = seed.ObserveBridge, ExecutablePrefix = seed.ExecutablePrefix, Timeout = seed.Timeout,
            CaptureByteLimit = seed.CaptureByteLimit, JsonTaskId = true, PersistRawOutput = toolObserver is not null,
            RootHookObservations = rootObserver is null ? null : new(typeof(ClaudeHandoffRun).Assembly.Location, rootObserver)
        };
    }
    private static async Task<(int Notifications, int Prompts, int Stops)> VerifyRootHooksAsync(string directory,
        ClaudeHandoffOptions options, StandardCliLaunch launch, ClaudeHandoffResult result,
        IReadOnlyList<RecordedEvent> canonical, long endedSequence, CancellationToken ct)
    {
        var native = result.Observation?.NativeSession ?? throw Invalid();
        var rows = result.RootHookObservations ?? throw Invalid(); var plan = launch.RootHooks ?? throw Invalid();
        if (rows.Count is < 2 or > 256 || options.RootHookObservations is null || options.ToolObservations is null || !options.PersistRawOutput) throw Invalid();
        await plan.RequireAsync(ct);
        var journal = Path.Combine(directory, "root-hook-observations", "cli-recording");
        ClaudeSubagentHookFiles.RequireFile(Path.Combine(journal, "manifest.json"));
        var prompts = 0; var stops = 0; long previous = 0;
        for (var index = 0; index < rows.Count; index++)
        {
            var row = rows[index];
            if (row.Event.Kind != SceneKind.HarnessObserved || row.Metadata.Projection != ProjectionDisposition.RawOnly ||
                row.Receipt.Seq <= previous || row.Receipt.Seq >= endedSequence ||
                !canonical.Any(stored => stored.Receipt == row.Receipt && stored.Metadata.Projection == ProjectionDisposition.RawOnly &&
                    SceneEventJson.Serialize(stored.Event) == SceneEventJson.Serialize(row.Event))) throw Invalid();
            var hook = row.Event.Payload.GetProperty("Hook"); var ordinal = hook.GetProperty("ordinal").GetInt64();
            if (ordinal != index + 1) throw Invalid();
            var bytes = await ClaudeFileCaptureFiles.ReadPrivateAsync(Path.Combine(journal,
                ordinal.ToString("D20", System.Globalization.CultureInfo.InvariantCulture) + ".frame"), 262144, ct);
            // Reconstruct metadata only from exact private bytes and this run's successfully validated native init.
            // Never print bodies, read the referenced transcript, synthesize prompt IDs or infer a completed turn.
            var original = ClaudeRootHookObservation.Create(bytes, options.Checkout, native, options.Binding,
                Path.GetFileName(directory), ordinal, row.Event.At);
            CliEventRecorder.RequireReceipt(original, row, ProjectionDisposition.RawOnly);
            switch (hook.GetProperty("event").GetString())
            {
                case "UserPromptSubmit": prompts++; break;
                case "Stop": stops++; break;
                default: throw Invalid();
            }
            previous = row.Receipt.Seq;
        }
        await plan.RequireAsync(ct);
        if (prompts < 1 || stops < 1) throw Invalid();
        return (rows.Count, prompts, stops);
    }
    private static async Task<(int Calls, int Returns)> VerifyToolsAsync(string directory, ClaudeHandoffResult result,
        IReadOnlyList<RecordedEvent> canonical, long endedSequence, CancellationToken ct)
    {
        var observed = result.Observation ?? throw Invalid();
        var files = result.Files ?? throw Invalid(); var rows = result.ToolObservations ?? throw Invalid();
        var expected = new Dictionary<string, string>(StringComparer.Ordinal) { [observed.ContextCall] = "mcp__constellate__read_handover" };
        foreach (var read in observed.Reads) expected.Add(read.NativeCall, "mcp__constellate__read_decision");
        foreach (var file in files.Versions) expected.Add(file.NativeCall, file.Tool);
        if (expected.Count != 5 || rows.Count is < 10 or > 12) throw Invalid();
        var calls = new Dictionary<string, RecordedEvent>(StringComparer.Ordinal);
        var returns = new Dictionary<string, RecordedEvent>(StringComparer.Ordinal);
        var journal = Path.Combine(directory, "tool-observations", "cli-recording");
        foreach (var path in new[] { Path.Combine(directory, "stdout.jsonl"), Path.Combine(directory, "stderr.raw"), Path.Combine(journal, "manifest.json") })
            ClaudeSubagentHookFiles.RequireFile(path);
        foreach (var row in rows)
        {
            if (row.Event.Kind is not (SceneKind.ToolCalled or SceneKind.ToolReturned) || row.Metadata.Projection != ProjectionDisposition.RawOnly ||
                row.Receipt.Seq >= endedSequence || row.Event.Session != ControlledHandoffFileFixture.Recipient ||
                !canonical.Any(stored => stored.Receipt == row.Receipt && stored.Metadata.Projection == ProjectionDisposition.RawOnly &&
                    SceneEventJson.Serialize(stored.Event) == SceneEventJson.Serialize(row.Event))) throw Invalid();
            var cli = row.Event.Payload.GetProperty("Cli"); var id = cli.GetProperty("toolCallId").GetString() ?? throw Invalid();
            var tool = cli.GetProperty("toolName").GetString() ?? throw Invalid();
            if (cli.GetProperty("nativeSessionId").GetString() != observed.NativeSession ||
                cli.GetProperty("run").GetString() != Path.GetFileName(directory) ||
                (expected.TryGetValue(id, out var required) ? tool != required : tool != "EndConversation")) throw Invalid();
            var called = row.Event.Kind == SceneKind.ToolCalled;
            if (cli.GetProperty("type").GetString() != (called ? "assistant" : "user") ||
                !(called ? calls : returns).TryAdd(id, row)) throw Invalid();
            var ordinal = cli.GetProperty("ordinal").GetInt64(); var index = cli.GetProperty("blockIndex").GetInt32();
            if (ordinal is < 1 or > 4096 || index < 0) throw Invalid();
            // Inspect the retained original privately. Only fixed booleans/counts leave this verifier.
            var bytes = await ClaudeFileCaptureFiles.ReadPrivateAsync(Path.Combine(journal, ordinal.ToString("D20", System.Globalization.CultureInfo.InvariantCulture) + ".frame"), 262144, ct);
            if (bytes.Length != cli.GetProperty("frameBytes").GetInt32() || ClaudeFileCaptureFiles.Digest(bytes) != cli.GetProperty("frameDigest").GetString()) throw Invalid();
            using var frame = JsonDocument.Parse(ClaudeFileCaptureFiles.Utf8.GetString(bytes)); var value = frame.RootElement;
            CliJson.RejectDuplicates(value);
            if (value.GetProperty("type").GetString() != (called ? "assistant" : "user") ||
                value.GetProperty("session_id").GetString() != observed.NativeSession) throw Invalid();
            var blocks = value.GetProperty("message").GetProperty("content");
            if (blocks.ValueKind != JsonValueKind.Array || index >= blocks.GetArrayLength()) throw Invalid();
            var block = blocks[index];
            if (block.GetProperty("type").GetString() != (called ? "tool_use" : "tool_result") ||
                block.GetProperty(called ? "id" : "tool_use_id").GetString() != id ||
                called && block.GetProperty("name").GetString() != tool ||
                !called && block.TryGetProperty("is_error", out var error) && error.GetBoolean()) throw Invalid();
        }
        foreach (var pair in expected)
            if (!calls.TryGetValue(pair.Key, out var call) || !returns.TryGetValue(pair.Key, out var returned) ||
                returned.Receipt.Seq <= call.Receipt.Seq || returned.Event.Payload.GetProperty("Cli").GetProperty("ordinal").GetInt64() <=
                    call.Event.Payload.GetProperty("Cli").GetProperty("ordinal").GetInt64()) throw Invalid();
        foreach (var pair in returns)
            if (!calls.TryGetValue(pair.Key, out var call) ||
                call.Event.Payload.GetProperty("Cli").GetProperty("toolName").GetString() != pair.Value.Event.Payload.GetProperty("Cli").GetProperty("toolName").GetString() ||
                pair.Value.Receipt.Seq <= call.Receipt.Seq || pair.Value.Event.Payload.GetProperty("Cli").GetProperty("ordinal").GetInt64() <=
                    call.Event.Payload.GetProperty("Cli").GetProperty("ordinal").GetInt64()) throw Invalid();
        if (calls.Values.Count(row => row.Event.Payload.GetProperty("Cli").GetProperty("toolName").GetString() == "EndConversation") > 1) throw Invalid();
        return (calls.Count, returns.Count);
    }
    private static async Task VerifyFilesAsync(ControlledHandoffFileFixture fixture, StandardCliLaunch launch,
        ClaudeHandoffResult result, IReadOnlyList<RecordedEvent> canonical, CancellationToken ct)
    {
        if (result.Files is not { Versions.Count: 3, EnteredOperations: 3, UnconfirmedOperations: 0, CaptureUnavailable: false } files ||
            result.Observation is not { } observed || launch.FileCapture is not { } plan) throw Invalid();
        await plan.RequireAsync(ct);
        if (Path.Exists(Path.Combine(plan.Configuration.Directory, "capture.failed"))) throw Invalid();
        await using var gate = await ClaudeFileCaptureFiles.LockAsync(plan.Configuration.Directory, ct);
        var rows = await ClaudeFileCaptureFiles.ReadRowsAsync(plan.Configuration, ct);
        if (rows.Count != 6 || rows.Any(row => !row.Value.EnvironmentCleared)) throw Invalid();
        var values = ClaudeFileSchemaQualification.FixtureValues(true);
        string[] paths = [ClaudeFileSchemaQualification.PathA, ClaudeFileSchemaQualification.PathA, ClaudeFileSchemaQualification.PathB];
        string[] tools = ["Write", "Edit", "Write"]; string[] postText = [values.A1, values.A2, values.B];
        for (var index = 0; index < 3; index++)
        {
            var version = files.Versions[index]; var source = version.Observation;
            var pre = rows[index * 2].Value; var post = rows[index * 2 + 1].Value;
            if (version.Tool != tools[index] || pre.Phase != "pre" || post.Phase != "post" ||
                pre.NativeSession != observed.NativeSession || post.NativeSession != observed.NativeSession ||
                pre.Call != version.NativeCall || post.Call != version.NativeCall || pre.Tool != tools[index] || post.Tool != tools[index] ||
                pre.Path != paths[index] || post.Path != paths[index] || !JsonElement.DeepEquals(pre.Input, post.Input) ||
                !post.Exists || post.Snapshot is null || pre.Exists != (index == 1)) throw Invalid();
            var actualPath = pre.Input.GetProperty("file_path").GetString() ?? throw Invalid();
            if (ClaudeFileCaptureFiles.Resolve(fixture.Checkout, actualPath) != paths[index]) throw Invalid();
            var expectedInput = index == 1
                ? JsonSerializer.SerializeToElement<object>(new { file_path = actualPath, old_string = values.Old, new_string = values.New, replace_all = false })
                : JsonSerializer.SerializeToElement<object>(new { file_path = actualPath, content = postText[index] });
            if (!JsonElement.DeepEquals(pre.Input, expectedInput)) throw Invalid();
            var expected = ClaudeFileCaptureFiles.Utf8.GetBytes(postText[index]);
            var snapshot = await ClaudeFileCaptureFiles.ReadPrivateAsync(source.SnapshotPath, ClaudeFileCaptureFiles.MaxVersionBytes, ct);
            var boundary = await ClaudeFileCaptureFiles.ReadPrivateAsync(Path.Combine(plan.Configuration.Directory, "boundaries", post.Snapshot), ClaudeFileCaptureFiles.MaxVersionBytes, ct);
            if (!snapshot.AsSpan().SequenceEqual(expected) || !boundary.AsSpan().SequenceEqual(expected) ||
                source.Digest != ClaudeFileCaptureFiles.Digest(expected) || source.Digest != post.Digest) throw Invalid();
            if (index == 1)
            {
                if (pre.Digest != files.Versions[0].Observation.Digest || pre.Snapshot is null ||
                    !source.Event.Payload.TryGetProperty("SUPERSEDES", out var previous) ||
                    previous.GetString() != files.Versions[0].Observation.ArtifactId) throw Invalid();
                var preBytes = await ClaudeFileCaptureFiles.ReadPrivateAsync(Path.Combine(plan.Configuration.Directory, "boundaries", pre.Snapshot), ClaudeFileCaptureFiles.MaxVersionBytes, ct);
                if (!preBytes.AsSpan().SequenceEqual(ClaudeFileCaptureFiles.Utf8.GetBytes(values.A1))) throw Invalid();
            }
            else if (source.Event.Payload.TryGetProperty("SUPERSEDES", out _)) throw Invalid();
            var recorded = canonical.Single(item => item.Receipt == source.Recorded.Receipt);
            if (recorded.Metadata.Projection != ProjectionDisposition.Applied || recorded.Event.Kind != SceneKind.FileWritten ||
                !recorded.Event.SourceId.StartsWith("cli:file:", StringComparison.Ordinal) ||
                recorded.Event.SourceId != source.Event.SourceId ||
                SceneEventJson.Serialize(recorded.Event) != SceneEventJson.Serialize(source.Recorded.Event) ||
                SceneEventJson.CanonicalContent(recorded.Event, Observed.Observed) != SceneEventJson.CanonicalContent(source.Event, Observed.Observed) ||
                source.Event.Payload.GetProperty("Artifact").GetProperty("path").GetString() != paths[index] ||
                source.Event.Payload.GetProperty("Artifact").TryGetProperty("commit", out _)) throw Invalid();
        }
        foreach (var (path, text) in new[] { (ClaudeFileSchemaQualification.PathA, values.A2), (ClaudeFileSchemaQualification.PathB, values.B) })
            if (!(await ClaudeFileCaptureFiles.ReadWorkingAsync(Path.Combine(fixture.Checkout, path.Replace('/', Path.DirectorySeparatorChar)), ct))
                .AsSpan().SequenceEqual(ClaudeFileCaptureFiles.Utf8.GetBytes(text))) throw Invalid();
        await plan.RequireAsync(ct);
        if (Path.Exists(Path.Combine(plan.Configuration.Directory, "capture.failed"))) throw Invalid();
    }
    private static void RequireInitiallyAbsent(string checkout)
    {
        foreach (var relative in new[] { ClaudeFileSchemaQualification.PathA, ClaudeFileSchemaQualification.PathB })
        {
            var path = Path.Combine(checkout, relative.Replace('/', Path.DirectorySeparatorChar));
            _ = ClaudeFileCaptureFiles.Resolve(checkout, path);
            if (Path.Exists(path)) throw Invalid(); // Never overwrite, delete or adopt a newer file.
        }
    }
    private static bool HasRawOutput(string directory) =>
        Path.Exists(Path.Combine(directory, "stdout.jsonl")) || Path.Exists(Path.Combine(directory, "stderr.raw"));
    private static string Mode(string? executable) => executable is null ? "controlled-production-file-capture" : "installed-native-production-file-capture";
    private static InvalidDataException Invalid() => new("claude_file_production_qualification_unconfirmed");
    private static async Task SafeOutputAsync(TextWriter output, string value)
    { try { await output.WriteLineAsync(value); } catch (Exception error) when (error is not OutOfMemoryException) { } }
    private sealed class QuietOutput : ITestOutputHelper
    { public void WriteLine(string message) { } public void WriteLine(string format, params object[] args) { } }
}
