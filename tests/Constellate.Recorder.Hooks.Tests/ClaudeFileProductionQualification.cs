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
        ordinary = args;
        return args is [Entry, "--allow-actual-model", var executable, "--bitdeer-model", Model, "--evidence-root", var root] &&
            Path.IsPathFullyQualified(executable) && Path.IsPathFullyQualified(root) &&
            !executable.Any(char.IsControl) && !root.Any(char.IsControl);
    }
    internal static async Task<int> DispatchAsync(string[] args, Func<string, string?>? readVariable = null)
    {
        if (!TryParseArguments(args, out _)) return 2;
        var executable = args[2]; var root = args[6];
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
            return await RunCoreAsync(root, executable, route, Console.Out, null, setup.Token);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        { await SafeOutputAsync(Console.Out, "production-qualification-unconfirmed"); return 1; }
    }
    internal static Task<int> RunControlledAsync(string root, TextWriter output, CancellationToken ct, bool matchingRelease = true) =>
        RunCoreAsync(root, null, new(ClaudeBitdeerRouteTests.FixtureModel, ClaudeBitdeerRouteTests.FixtureCredential, costCapped: true), output,
            (path, hash) => ClaudeFileSchemaQualification.SaveAsync(path, new
            { PermitModelStart = true, ManifestSHA256 = matchingRelease ? hash : new string('0', 64) }), ct);

    private static async Task<int> RunCoreAsync(string root, string? executable, ClaudeBitdeerRoute route,
        TextWriter output, Func<string, string, Task>? controlledRelease, CancellationToken ct)
    {
        ControlledHandoffFileFixture? fixture = null; ClaudeHandoffRun? run = null; Task<ClaudeHandoffResult>? original = null;
        ClaudeHandoffResult? result = null;
        var qualified = false; var cleanup = false; var fixtureCleanup = false; var released = false;
        var callbacks = 0; int? fileWrittenCount = null, reopenedReceipts = null, supersessions = null;
        bool? publishedBeforeEnd = null; string? runDirectory = null; string? manifestHash = null;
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
                ownerRoot: root, productionResultOnly: executable is null);
            var seed = fixture.Options(async (observation, token) =>
            {
                var saved = await fixture.Service.ObserveFileAsync(fixture.Attempt, observation, token);
                Interlocked.Increment(ref callbacks); return saved;
            }, executable: executable, route: route);
            var options = SelectedOptions(seed);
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
                HostFileObservations = true, FileWrittenProducer = true, PersistRawOutput = false,
                OwnerTimeoutMilliseconds = (long)options.Timeout.TotalMilliseconds, ExecutionOuterTimeoutMilliseconds = 180000,
                NativeOwnLogs = "unchanged; outside the launcher's raw-output guarantee"
            };
            var manifestPath = Path.Combine(root, "prepared-manifest.json");
            var manifestOutput = ClaudeFileSchemaQualification.WithTaskInput(
                ClaudeFileSchemaQualification.WithCostControls(manifest, start), options, launch);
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
            if (reopenedReceipts != 3 || HasRawOutput(runDirectory)) throw Invalid();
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
                await ClaudeFileSchemaQualification.SaveAsync(Path.Combine(root, "production-status.json"), new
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
                });
            }
            catch (Exception error) when (error is not OutOfMemoryException)
            { qualified = false; await SafeOutputAsync(output, "production-status-persistence-unconfirmed"); }
        }
        await SafeOutputAsync(output, qualified ? "production-qualified" : "production-unconfirmed");
        return qualified ? 0 : 1;
    }
    private static ClaudeHandoffOptions SelectedOptions(ClaudeHandoffOptions seed)
    {
        var launch = seed.Launch;
        return new(launch.Executable, launch.Dotnet, launch.BridgeAssembly, launch.PrivateParent, seed.Checkout, seed.TaskId,
            seed.Binding, seed.Handoff, seed.ObserveStarted, seed.ObserveEnded, seed.ReadCanonical, seed.ReadIssuedPacket)
        {
            AllowFileTools = true, FileObservations = seed.FileObservations, BitdeerRoute = seed.BitdeerRoute,
            ObserveBridge = seed.ObserveBridge, ExecutablePrefix = seed.ExecutablePrefix, Timeout = seed.Timeout,
            CaptureByteLimit = seed.CaptureByteLimit, JsonTaskId = true, PersistRawOutput = false
        };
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
