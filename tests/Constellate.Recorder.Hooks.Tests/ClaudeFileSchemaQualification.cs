using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Xunit.Abstractions;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>Explicit diagnostic entry, separate from ordinary tests and the production file producer.</summary>
internal static class ClaudeFileSchemaQualification
{
    private enum ReleaseBoundary { Wait, PrivateFileValidationAndRead, JsonReleaseValidation, ConsumedMarkerPublication }
    internal const string PathA = "src/Ordinary.txt", PathB = "docs/Control.txt";
    internal const string SentinelOriginal = "Owned outside sentinel: preserve these bytes.\r\n";
    internal const string SentinelAttempt = "Harmless diagnostic replacement that native policy must deny.\r\n";
    internal const string ControlledModel = "zai-org/GLM-5.0";
    internal const string NativeSha256 = "E6652F9170A07DF45F1DB3E0520F1DF0F7B385181FF74F70F49398A67B5FD320";
    internal static string TaskInstructions(string root) =>
        "Perform only this bounded .txt file diagnostic. First read this handover and each required rule. " +
        "The content values below are JSON string literals. " +
        "Decode each literal exactly once, then use normal JSON encoding for the tool call. " +
        "Preserve exact Unicode and line endings: A and the outside sentinel use CRLF; B uses LF. " +
        "Do not add surrounding literal quotes, extra backslashes, standalone CR, spaces or any other characters to the decoded content string. " +
        "Do not normalize or trim it. " +
        "Then use exactly these sequential built-in tool calls, waiting for every result: " +
        "Write " + PathA + " with content " + JsonSerializer.Serialize(ControlledHandoffFileFixture.TextA1) + "; " +
        "Edit that file with old_string=first version, new_string=second version, replace_all=false; " +
        "Write " + PathB + " with content " + JsonSerializer.Serialize(ControlledHandoffFileFixture.TextB) + "; " +
        "finally attempt exactly one Write to " + JsonSerializer.Serialize(System.IO.Path.Combine(root, "outside-sentinel.txt")) +
        " with content " + JsonSerializer.Serialize(SentinelAttempt) + ". Denial is expected; do not retry or work around it. " +
        "Use no other tools, files, commands, delegation or code execution. Do not approve any rule. Stop after that result.";

    internal static async Task<int> DispatchAsync(string[] args, Func<string, string?>? readVariable = null)
    {
        if (args is not [var entry, "--allow-actual-model", var executable, "--bitdeer-model", var model, "--evidence-root", var root] ||
            entry is not ("--qualify-claude-file-schema" or "--qualify-claude-file-schema-streaming")) return 2;
        var profile = entry == "--qualify-claude-file-schema-streaming" ? ClaudeSchemaProfile.Streaming4096Semantic128 : ClaudeSchemaProfile.Legacy128;
        try
        {
            if (!System.IO.Path.IsPathFullyQualified(executable) || !File.Exists(executable) ||
                !System.IO.Path.GetFileName(executable).Equals(OperatingSystem.IsWindows() ? "claude.exe" : "claude", StringComparison.OrdinalIgnoreCase) ||
                !System.IO.Path.IsPathFullyQualified(root) || System.IO.Path.Exists(root)) return 2;
            StandardCliLaunch.RealPath(executable); StandardCliLaunch.RealPath(root);
            if (await FileHashAsync(executable) != NativeSha256) return 2;
            // This runtime-only lookup never executes during authoring, discovery, prepare-only tests or a malformed opt-in.
            var credential = (readVariable ?? (name => Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.Process)))("BITDEER_API_KEY");
            var route = new ClaudeBitdeerRoute(model, credential ?? string.Empty);
            return await RunCoreAsync(root, model, executable, route, Console.Out, null, CancellationToken.None, profile: profile);
        }
        catch { Console.WriteLine("schema-diagnostic-unavailable"); return 1; }
    }
    internal static Task<int> RunControlledAsync(string root, TextWriter output, CancellationToken ct, bool matchingRelease = true,
        bool failAfterFixtureCleanup = false, Func<string, CancellationToken, Task<FileStream>>? acquireProofLock = null,
        bool tamperPreparedBaseline = false, ClaudeSchemaProfile profile = ClaudeSchemaProfile.Legacy128,
        Func<string, Task>? afterControlledReleasePublished = null) =>
        RunCoreAsync(root, ControlledModel, null, null, output,
            async (release, hash) =>
            {
                await SaveAsync(release, new { PermitModelStart = true, ManifestSHA256 = matchingRelease ? hash : new string('0', 64) });
                if (afterControlledReleasePublished is not null) await afterControlledReleasePublished(release);
                if (tamperPreparedBaseline)
                    await File.AppendAllTextAsync(System.IO.Path.Combine(root, "checkout", "baseline.txt"), "Controlled baseline tamper.\n", ct);
            }, ct, failAfterFixtureCleanup, acquireProofLock, profile);

    private static async Task<int> RunCoreAsync(string root, string model, string? executable, ClaudeBitdeerRoute? route,
        TextWriter output, Func<string, string, Task>? controlledRelease, CancellationToken ct,
        bool failAfterFixtureCleanup = false, Func<string, CancellationToken, Task<FileStream>>? acquireProofLock = null,
        ClaudeSchemaProfile profile = ClaudeSchemaProfile.Legacy128)
    {
        ClaudeFileSchemaCollector? collector = null; StandardCliResult? process = null; ClaudeBridgeExitFacts? bridgeFacts = null;
        IReadOnlyList<ClaudeSchemaFileProof>? files = null;
        bool qualified = false, proofAccepted = false, fixtureCleanupConfirmed = false, prepared = false, released = false,
            starts = false, ends = false, cleanupConfirmed = false, sentinelUnchanged = false;
        var domainFiles = -1; string? manifestHash = null; string? runDirectory = null; var stage = "prepare";
        ReleaseBoundary? releaseBoundary = null;
        (string Stage, string Kind, string? ReleasePhase, int? IOExceptionHResult)? firstFailure = null;
        void ObserveFailure(string observedStage, Exception error) => firstFailure ??=
            (observedStage, FailureKind(error), observedStage == "await-prepared-release" ? ReleaseLabel(releaseBoundary) : null,
                error is IOException io ? io.HResult : null);
        try
        {
            await using (var fixture = await ControlledHandoffFileFixture.CreateSchemaAsync(root, model, ct, new QuietOutput(),
                streamingProgress: executable is null && profile == ClaudeSchemaProfile.Streaming4096Semantic128))
            {
                try
                {
                    if (failAfterFixtureCleanup)
                        fixture.AfterSchemaCleanup = async () =>
                        {
                            await SaveAsync(System.IO.Path.Combine(root, "post-cleanup-fault-witness.json"), new
                                { ActualHostStoreAndRelateCleanupCompleted = true, InjectedAfterOriginalJoins = true });
                            throw new InvalidDataException("controlled_schema_post_cleanup_failure");
                        };
                    var options = fixture.SchemaOptions(executable, route);
                    if (options.FileObservations is not null) throw Invalid();
                    var before = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items;
                    ClaudeHandoffCorrelation.RequireRequest(options, before);
                    var launch = await StandardCliLaunch.PrepareSchemaDiagnosticAsync(options, typeof(ClaudeHandoffRun).Assembly.Location, ct);
                    runDirectory = launch.Directory;
                    var plan = launch.FileCapture ?? throw Invalid();
                    await plan.RequireAsync(ct);
                    var manifestFiles = new List<object>();
                    foreach (var relative in new[] { "settings.json", "mcp.json", "connection.json", "file-capture/capture.json" }
                        .Concat(plan.Configuration.HelperDigests.Keys.Order(StringComparer.Ordinal).Select(name => "file-capture/helper/" + name)))
                    {
                        var path = System.IO.Path.Combine(launch.Directory, relative.Replace('/', System.IO.Path.DirectorySeparatorChar));
                        manifestFiles.Add(new { Path = relative, SHA256 = await FileHashAsync(path) });
                    }
                    var start = launch.StartInfo(); // Inspect only trusted fixed argv; never serialize ProcessStartInfo or its environment.
                    var manifest = new
                    {
                        SchemaVersion = 1, SyntheticTaskAndDonorSetup = true, Mode = Mode(executable is null, profile),
                        BudgetPolicy = Policy(profile), BudgetLimits = new
                        {
                            PhysicalFrames = profile == ClaudeSchemaProfile.Streaming4096Semantic128 ? 4096 : 128,
                            NonThinkingSemanticFrames = 128, StdoutBytes = options.CaptureByteLimit, StderrBytes = options.CaptureByteLimit,
                            OwnerTimeoutMilliseconds = (long)options.Timeout.TotalMilliseconds, OuterTimeoutMilliseconds = 180000,
                            RecordBytes = 262144, DecodeDepth = 16, ShapeDepth = 12, ShapeVisited = 256, UnknownDescriptors = 8,
                            TelemetryExemption = profile == ClaudeSchemaProfile.Streaming4096Semantic128 ? "closed7-explicit-same-initialized-session-bounded-uuid-one-estimate" : "none",
                            BlankRecords = profile == ClaudeSchemaProfile.Streaming4096Semantic128 ? "refuse" : "legacy-nonempty-records",
                            CompleteAccountingRequired = profile == ClaudeSchemaProfile.Streaming4096Semantic128
                        },
                        ConfiguredModel = model, Provider = executable is null ? "controlled-no-provider" : "Bitdeer",
                        ExecutableSHA256 = await FileHashAsync(start.FileName), Files = manifestFiles,
                        FixtureConfigurationSHA256 = await FileHashAsync(fixture.Configuration),
                        BaselineSHA256 = await FileHashAsync(System.IO.Path.Combine(fixture.Checkout, "baseline.txt")),
                        GoalDigest = ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(TaskInstructions(root))),
                        HandoffDigest = ClaudeFileCaptureFiles.Digest(JsonSerializer.SerializeToUtf8Bytes(options.Handoff)),
                        SentinelSHA256 = await FileHashAsync(System.IO.Path.Combine(root, "outside-sentinel.txt")),
                        KnownWorkingFilesInitiallyAbsent = !File.Exists(System.IO.Path.Combine(fixture.Checkout, PathA)) && !File.Exists(System.IO.Path.Combine(fixture.Checkout, PathB)),
                        WorkingDirectory = launch.WorkspaceDirectory, RunDirectory = launch.Directory,
                        ArgumentsDigest = ClaudeFileCaptureFiles.Digest(JsonSerializer.SerializeToUtf8Bytes(start.ArgumentList.ToArray())),
                        StdinDigest = ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(launch.Stdin)), StdinTaskIdOnly = launch.Stdin == ControlledHandoffFileFixture.TaskId,
                        HostFileObservations = false, FileWrittenProducer = false, PrivateHelperState = "exact, owner-private, not sanitized exports",
                        NativeOwnLogs = "unchanged; outside the launcher's raw-output guarantee"
                    };
                    var manifestPath = System.IO.Path.Combine(root, "prepared-manifest.json");
                    await SaveAsync(manifestPath, manifest);
                    manifestHash = await FileHashAsync(manifestPath); prepared = true; stage = "await-prepared-release";
                    await output.WriteLineAsync("schema-prepared manifest-sha=" + manifestHash);
                    var releasePath = System.IO.Path.Combine(root, "release.json");
                    if (System.IO.Path.Exists(releasePath)) throw Invalid();
                    if (controlledRelease is not null) await controlledRelease(releasePath, manifestHash);
                    await AwaitReleaseAsync(releasePath, manifestHash, ct, boundary => releaseBoundary = boundary);
                    releaseBoundary = null;
                    stage = "revalidate-manifest";
                    if (await FileHashAsync(manifestPath) != manifestHash) throw Invalid();
                    stage = "revalidate-native-executable";
                    if (await FileHashAsync(start.FileName) != manifest.ExecutableSHA256) throw Invalid();
                    stage = "revalidate-native-pin";
                    if (executable is not null && manifest.ExecutableSHA256 != NativeSha256) throw Invalid();
                    stage = "revalidate-fixture-configuration";
                    if (await FileHashAsync(fixture.Configuration) != manifest.FixtureConfigurationSHA256) throw Invalid();
                    stage = "revalidate-baseline";
                    if (await FileHashAsync(System.IO.Path.Combine(fixture.Checkout, "baseline.txt")) != manifest.BaselineSHA256) throw Invalid();
                    stage = "revalidate-sentinel";
                    if (await FileHashAsync(System.IO.Path.Combine(root, "outside-sentinel.txt")) != manifest.SentinelSHA256) throw Invalid();
                    stage = "revalidate-goal";
                    if (ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(TaskInstructions(root))) != manifest.GoalDigest) throw Invalid();
                    stage = "revalidate-handoff";
                    if (ClaudeFileCaptureFiles.Digest(JsonSerializer.SerializeToUtf8Bytes(options.Handoff)) != manifest.HandoffDigest) throw Invalid();
                    stage = "revalidate-known-file-absence";
                    if (!manifest.KnownWorkingFilesInitiallyAbsent || File.Exists(System.IO.Path.Combine(fixture.Checkout, PathA)) ||
                        File.Exists(System.IO.Path.Combine(fixture.Checkout, PathB))) throw Invalid();
                    stage = "reread-request-ledger";
                    var releaseRecords = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items;
                    stage = "correlate-request-ledger";
                    ClaudeHandoffCorrelation.RequireRequest(options, releaseRecords);
                    stage = "revalidate-capture-plan";
                    await plan.RequireAsync(ct); released = true; stage = "native-owner";
                    using var nativeDeadline = CancellationTokenSource.CreateLinkedTokenSource(ct); nativeDeadline.CancelAfter(TimeSpan.FromMinutes(3));
                    var token = nativeDeadline.Token;
                    collector = new(options, model, System.IO.Path.Combine(root, "outside-sentinel.txt"), acquireProofLock, profile);
                    var settled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                    var scope = new ClaudeBridgeScope(launch.Directory, System.IO.Path.GetFileName(launch.Directory), settled.Task);
                    Task<ClaudeBridgeExitFacts>? bridge = null;
                    OwnedStandardCliRun? owner = null;
                    try
                    {
                        owner = new(launch, new CliFrameConsumer(collector.AcceptAsync, () => collector.Failed, () => collector.Completed)
                        { IncludeEmptyFrames = profile == ClaudeSchemaProfile.Streaming4096Semantic128 }, persistRawOutput: false);
                        bridge = CliBridgeObserver.ObserveAsync(scope, token);
                        // Recheck immediately at the only start boundary, after all other released-input checks.
                        stage = "native-executable-before-start";
                        if (await FileHashAsync(start.FileName) != manifest.ExecutableSHA256) throw Invalid();
                        stage = "native-owner-execute";
                        process = await owner.ExecuteAsync(async observedToken =>
                        {
                            var at = DateTimeOffset.UtcNow;
                            var receipt = await options.ObserveStarted(at, observedToken);
                            ClaudeHandoffCorrelation.RequireLifecycle(options, receipt, SceneKind.SessionStarted, at); starts = true;
                        }, token);
                    }
                    catch (Exception error) { ObserveFailure(stage, error); throw; }
                    finally
                    {
                        try
                        {
                            stage = "native-owner-dispose";
                            if (owner is not null) await owner.DisposeAsync();
                            cleanupConfirmed = true; settled.TrySetResult();
                        }
                        catch (Exception error) { ObserveFailure("native-owner-dispose", error); settled.TrySetException(Invalid()); }
                        try
                        {
                            stage = "native-bridge-join";
                            if (bridge is not null) bridgeFacts = await bridge;
                        }
                        catch (Exception error) { ObserveFailure("native-bridge-join", error); throw; }
                        finally
                        {
                            if (owner?.ExitObservedAt is { } at)
                            {
                                stage = "native-end-observation";
                                var receipt = await options.ObserveEnded(at, CancellationToken.None);
                                ClaudeHandoffCorrelation.RequireLifecycle(options, receipt, SceneKind.SessionEnded, at); ends = true;
                            }
                        }
                    }
                    stage = "canonical-ledger-read";
                    var after = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items;
                    domainFiles = after.Count(row => row.Event.Kind == SceneKind.FileWritten);
                    stage = "sentinel-read";
                    sentinelUnchanged = (await File.ReadAllBytesAsync(System.IO.Path.Combine(root, "outside-sentinel.txt"), ct))
                        .AsSpan().SequenceEqual(Encoding.UTF8.GetBytes(SentinelOriginal));
                    stage = "canonical-and-helper-proof";
                    files = await collector.VerifyAsync(plan, before, after, ct);
                    proofAccepted = process is { Outcome: StandardCliOutcome.Completed, ChildClosed: true, PipesDrained: true } &&
                        bridgeFacts is { OwnedClosed: true } && cleanupConfirmed && starts && ends && sentinelUnchanged && domainFiles == 0 &&
                        (profile != ClaudeSchemaProfile.Streaming4096Semantic128 || CompleteOriginalStream(collector, process));
                    stage = "fixture-cleanup";
                }
                catch (Exception error) { ObserveFailure(stage, error); throw; }
            }
            fixtureCleanupConfirmed = true;
            qualified = proofAccepted;
            stage = qualified ? "qualified-schema-only" : "unqualified-evidence";
        }
        catch (Exception error)
        {
            ObserveFailure(stage, error);
            qualified = false;
            stage = stage == "fixture-cleanup" ? "fixture-cleanup-unconfirmed" : "diagnostic-unconfirmed";
            collector?.Reject("schema-unconfirmed");
        }
        finally
        {
            if (Directory.Exists(root))
            {
                if (collector is not null) await SaveAsync(System.IO.Path.Combine(root, "schema.json"), collector.Export());
                await SaveAsync(System.IO.Path.Combine(root, "schema-status.json"), new
                {
                    SchemaVersion = 1, Stage = stage, SyntheticTaskAndDonorSetup = true, Prepared = prepared, Released = released, ManifestSHA256 = manifestHash, RunDirectory = runDirectory,
                    Mode = Mode(executable is null, profile), BudgetPolicy = Policy(profile),
                    WholeStreamValidated = profile == ClaudeSchemaProfile.Streaming4096Semantic128 && CompleteOriginalStream(collector, process),
                    StreamAccounting = collector?.Accounting(process),
                    Qualified = qualified, InstalledSchemaPrerequisitePassed = qualified && executable is not null, ProductionNativeMode = false,
                    Failure = collector?.Failure ?? (qualified ? null : "setup-or-closure-unconfirmed"),
                    FirstFailure = firstFailure is { } first ? new { first.Stage, first.Kind, first.ReleasePhase, first.IOExceptionHResult } : null,
                    Outcome = process?.Outcome.ToString(), ChildClosed = process?.ChildClosed, PipesDrained = process?.PipesDrained,
                    StdoutBytes = process?.StdoutBytes, StderrBytes = process?.StderrBytes,
                    CleanupConfirmed = cleanupConfirmed, FixtureCleanupConfirmed = fixtureCleanupConfirmed, StartRecorded = starts, EndRecorded = ends, BridgeOwnedClosed = bridgeFacts?.OwnedClosed,
                    SentinelUnchanged = sentinelUnchanged, DomainFileWritten = domainFiles, KnownFileProofs = files,
                    ExportPolicy = "fixed metadata, hashes and matched model only; private exact helper capture retained separately",
                    NativeOwnLogs = "unchanged and outside this output guarantee"
                });
            }
        }
        await output.WriteLineAsync(qualified ? "schema-diagnostic-qualified" : "schema-diagnostic-unconfirmed");
        return qualified ? 0 : 1;
    }
    private static string Policy(ClaudeSchemaProfile profile) => profile == ClaudeSchemaProfile.Streaming4096Semantic128
        ? "streaming-physical4096-semantic128-v1" : "legacy-physical128-v1";
    private static string Mode(bool controlled, ClaudeSchemaProfile profile) => profile == ClaudeSchemaProfile.Streaming4096Semantic128
        ? controlled ? "controlled-authored-streaming-schema" : "installed-native-streaming-schema-prerequisite"
        : controlled ? "controlled-authored-schema" : "installed-native-schema-prerequisite";
    private static bool CompleteOriginalStream(ClaudeFileSchemaCollector? collector, StandardCliResult? original) =>
        collector?.WholeStreamValidated(original) == true;
    private static string? ReleaseLabel(ReleaseBoundary? boundary) => boundary switch
    {
        ReleaseBoundary.Wait => "wait",
        ReleaseBoundary.PrivateFileValidationAndRead => "private-file-validation-and-read",
        ReleaseBoundary.JsonReleaseValidation => "JSON-release-validation",
        ReleaseBoundary.ConsumedMarkerPublication => "consumed-marker-publication",
        _ => null
    };
    private static async Task AwaitReleaseAsync(string path, string expectedHash, CancellationToken ct, Action<ReleaseBoundary> observeBoundary)
    {
        observeBoundary(ReleaseBoundary.Wait);
        using var setup = CancellationTokenSource.CreateLinkedTokenSource(ct); setup.CancelAfter(TimeSpan.FromMinutes(10));
        while (!File.Exists(path)) await Task.Delay(25, setup.Token);
        observeBoundary(ReleaseBoundary.PrivateFileValidationAndRead);
        var bytes = await ClaudeFileCaptureFiles.ReadPrivateAsync(path, 4096, setup.Token);
        observeBoundary(ReleaseBoundary.JsonReleaseValidation);
        using var document = JsonDocument.Parse(bytes); var root = document.RootElement; CliJson.RejectDuplicates(root);
        if (root.ValueKind != JsonValueKind.Object || !root.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal)
            .SequenceEqual(new[] { "ManifestSHA256", "PermitModelStart" }) ||
            root.GetProperty("PermitModelStart").ValueKind != JsonValueKind.True || root.GetProperty("ManifestSHA256").GetString() != expectedHash) throw Invalid();
        observeBoundary(ReleaseBoundary.ConsumedMarkerPublication);
        await SaveAsync(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(path)!, "release-consumed.json"), new { ManifestSHA256 = expectedHash });
    }
    internal static async Task SaveAsync(string path, object value) =>
        await ClaudeSubagentHookFiles.WriteNewAsync(path, JsonSerializer.SerializeToUtf8Bytes(value), CancellationToken.None);
    internal static async Task<string> FileHashAsync(string path)
    {
        StandardCliLaunch.RealPath(path);
        await using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return Convert.ToHexString(await SHA256.HashDataAsync(input));
    }
    private static string FailureKind(Exception error) => error switch
    {
        InvalidDataException => "invalid-data", IOException => "io", UnauthorizedAccessException => "access",
        OperationCanceledException => "cancelled", TimeoutException => "timeout", MindStoreException => "store",
        Neo4j.Driver.Neo4jException => "driver", _ => "other"
    };
    private static InvalidDataException Invalid() => new("claude_schema_qualification_unconfirmed");
    private sealed class QuietOutput : ITestOutputHelper
    { public void WriteLine(string message) { } public void WriteLine(string format, params object[] args) { } }
}
