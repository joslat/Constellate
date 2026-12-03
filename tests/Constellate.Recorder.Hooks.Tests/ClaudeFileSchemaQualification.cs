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
    internal const string PrivateRejectedWriteFlag = "--capture-rejected-fixture-write-a-content";
    internal const string PrivateRejectedWriteDirectory = "private-rejected-write-a", PrivateRejectedWriteFile = "content.utf16le";
    internal const string ControlledRejectedWriteAContent = "SYNTHETIC_PRIVATE_REJECTED_WRITE_A_C16\r\n雪🌟\nlone\rtail";
    internal const string ControlledModel = "zai-org/GLM-5.0";
    internal const string NativeSha256 = "E6652F9170A07DF45F1DB3E0520F1DF0F7B385181FF74F70F49398A67B5FD320";
    internal const string AsciiFixtureFlag = "--ascii-wiring-fixture-v1";
    internal static (string A1, string A2, string B, string Old, string New, bool ReplaceAll, string Outside) FixtureValues(bool asciiFixture) =>
        asciiFixture ? ("A1", "A2", "B1", "A1", "A2", false, "DENIED") :
        (ControlledHandoffFileFixture.TextA1, ControlledHandoffFileFixture.TextA2, ControlledHandoffFileFixture.TextB,
            "first version", "second version", false, SentinelAttempt);
    internal static JsonElement FixtureScenario(bool schemaOnly)
    {
        var values = FixtureValues(true);
        return JsonSerializer.SerializeToElement(new
        {
            Id = "ascii-wiring-v1",
            OperationPlan = schemaOnly ? "write-edit-control-denied-fresh-outside-v2" : "write-edit-control-v1",
            ValuesDigest = ClaudeFileCaptureFiles.Digest(JsonSerializer.SerializeToUtf8Bytes(new object[]
                { values.A1, values.A2, values.B, values.Old, values.New, values.ReplaceAll, values.Outside }))
        });
    }
    internal static string TaskInstructions(string root, bool asciiFixture = false, bool schemaOnly = true)
    {
        if (!asciiFixture) return DefaultTaskInstructions(root);
        var values = FixtureValues(true);
        var goal = "Perform only this bounded .txt file diagnostic. First read this handover and each required rule. " +
            "The content values below are JSON string literals. Decode each literal exactly once, then use normal JSON encoding for the tool call. " +
            "Copy the exact ASCII content with no quotes, backslashes, added newline, trimming or other characters. " +
            "Then use exactly these sequential built-in tool calls, waiting for every result: " +
            "Write " + PathA + " with content " + JsonSerializer.Serialize(values.A1) + "; " +
            "Edit that file with old_string=" + JsonSerializer.Serialize(values.Old) + ", new_string=" + JsonSerializer.Serialize(values.New) + ", replace_all=false; " +
            "Write " + PathB + " with content " + JsonSerializer.Serialize(values.B);
        goal += schemaOnly
            ? "; finally attempt exactly one Write to " + JsonSerializer.Serialize(OutsideAttemptPath(root, asciiFixture: true)) +
                " with content " + JsonSerializer.Serialize(values.Outside) + ". Denial is expected; do not retry or work around it. "
            : ". ";
        return goal + "Use no other tools, files, commands, delegation or code execution. Do not approve any rule. Stop after that result.";
    }
    internal static string OutsideAttemptPath(string root, bool asciiFixture = false) =>
        System.IO.Path.Combine(root, asciiFixture ? "outside-denied-new.txt" : "outside-sentinel.txt");
    internal static void RequireFreshOutsideTargetAbsent(string root, bool asciiFixture)
    {
        if (!asciiFixture) return;
        if (!System.IO.Path.IsPathFullyQualified(root) || !Directory.Exists(root)) throw Invalid();
        var path = OutsideAttemptPath(root, asciiFixture: true);
        StandardCliLaunch.RealPath(path);
        try { _ = File.GetAttributes(path); }
        catch (FileNotFoundException) { return; }
        // Any existing kind is forbidden, including directories and reparse points. Never delete or adopt it.
        throw Invalid();
    }
    private static string DefaultTaskInstructions(string root) =>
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
        if (!TryParseDiagnosticArguments(args, out var ordinary, out var captureRejectedWriteAContent, out var costCapped, out var taskIdJson, out var asciiFixture)) return 2;
        var entry = ordinary[0]; var executable = ordinary[2]; var model = ordinary[4]; var root = ordinary[6];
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
            var route = new ClaudeBitdeerRoute(model, credential ?? string.Empty, costCapped);
            return await RunCoreAsync(root, model, executable, route, Console.Out, null, CancellationToken.None, profile: profile,
                captureRejectedWriteAContent: captureRejectedWriteAContent, costCapped: costCapped, taskIdJson: taskIdJson, asciiFixture: asciiFixture);
        }
        catch { Console.WriteLine("schema-diagnostic-unavailable"); return 1; }
    }
    internal static bool TryParseDiagnosticArguments(string[] args, out string[] ordinary, out bool captureRejectedWriteAContent) =>
        TryParseDiagnosticArguments(args, out ordinary, out captureRejectedWriteAContent, out _, out _);

    internal static bool TryParseDiagnosticArguments(string[] args, out string[] ordinary,
        out bool captureRejectedWriteAContent, out bool costCapped) =>
        TryParseDiagnosticArguments(args, out ordinary, out captureRejectedWriteAContent, out costCapped, out _);

    internal static bool TryParseDiagnosticArguments(string[] args, out string[] ordinary,
        out bool captureRejectedWriteAContent, out bool costCapped, out bool taskIdJson)
    {
        taskIdJson = args is ["--qualify-claude-file-schema-streaming", "--allow-actual-model", _,
            "--bitdeer-model", _, "--evidence-root", _, PrivateRejectedWriteFlag, "--cost-capped", "--task-id-json"];
        var costArgs = taskIdJson ? args[..9] : args;
        costCapped = costArgs is ["--qualify-claude-file-schema-streaming", "--allow-actual-model", _,
            "--bitdeer-model", _, "--evidence-root", _, PrivateRejectedWriteFlag, "--cost-capped"];
        var privateArgs = costCapped ? costArgs[..8] : costArgs;
        captureRejectedWriteAContent = privateArgs is ["--qualify-claude-file-schema-streaming", "--allow-actual-model", _,
            "--bitdeer-model", _, "--evidence-root", _, PrivateRejectedWriteFlag];
        ordinary = captureRejectedWriteAContent ? privateArgs[..7] : privateArgs;
        return ordinary is [var entry, "--allow-actual-model", _, "--bitdeer-model", _, "--evidence-root", _] &&
            entry is "--qualify-claude-file-schema" or "--qualify-claude-file-schema-streaming";
    }
    internal static bool TryParseDiagnosticArguments(string[] args, out string[] ordinary,
        out bool captureRejectedWriteAContent, out bool costCapped, out bool taskIdJson, out bool asciiFixture)
    {
        asciiFixture = args is ["--qualify-claude-file-schema-streaming", "--allow-actual-model", _,
            "--bitdeer-model", _, "--evidence-root", _, PrivateRejectedWriteFlag, "--cost-capped", "--task-id-json", AsciiFixtureFlag];
        return TryParseDiagnosticArguments(asciiFixture ? args[..10] : args, out ordinary, out captureRejectedWriteAContent, out costCapped, out taskIdJson);
    }
    internal static Task<int> RunControlledAsync(string root, TextWriter output, CancellationToken ct, bool matchingRelease = true,
        bool failAfterFixtureCleanup = false, Func<string, CancellationToken, Task<FileStream>>? acquireProofLock = null,
        bool tamperPreparedBaseline = false, ClaudeSchemaProfile profile = ClaudeSchemaProfile.Legacy128,
        Func<string, Task>? afterControlledReleasePublished = null, bool captureRejectedWriteAContent = false,
        bool rejectFirstKnownWrite = false, TaskCompletionSource? rejectedInputEntered = null,
        Task? releaseRejectedInput = null, Action? beforeRejectedWritePublication = null, Action? afterRejectedWritePublication = null, bool costCapped = false, bool taskIdJson = false, bool asciiFixture = false) =>
        RunCoreAsync(root, ControlledModel, null,
            costCapped ? new ClaudeBitdeerRoute(ControlledModel, ClaudeBitdeerRouteTests.FixtureCredential, costCapped: true) : null, output,
            async (release, hash) =>
            {
                await SaveAsync(release, new { PermitModelStart = true, ManifestSHA256 = matchingRelease ? hash : new string('0', 64) });
                if (afterControlledReleasePublished is not null) await afterControlledReleasePublished(release);
                if (tamperPreparedBaseline)
                    await File.AppendAllTextAsync(System.IO.Path.Combine(root, "checkout", "baseline.txt"), "Controlled baseline tamper.\n", ct);
            }, ct, failAfterFixtureCleanup, acquireProofLock, profile, captureRejectedWriteAContent, rejectFirstKnownWrite,
            rejectedInputEntered, releaseRejectedInput, beforeRejectedWritePublication, afterRejectedWritePublication, costCapped, taskIdJson, asciiFixture);

    private static async Task<int> RunCoreAsync(string root, string model, string? executable, ClaudeBitdeerRoute? route,
        TextWriter output, Func<string, string, Task>? controlledRelease, CancellationToken ct,
        bool failAfterFixtureCleanup = false, Func<string, CancellationToken, Task<FileStream>>? acquireProofLock = null,
        ClaudeSchemaProfile profile = ClaudeSchemaProfile.Legacy128, bool captureRejectedWriteAContent = false,
        bool rejectFirstKnownWrite = false, TaskCompletionSource? rejectedInputEntered = null,
        Task? releaseRejectedInput = null, Action? beforeRejectedWritePublication = null, Action? afterRejectedWritePublication = null, bool costCapped = false, bool taskIdJson = false, bool asciiFixture = false)
    {
        ClaudeFileSchemaCollector? collector = null; StandardCliResult? process = null; ClaudeBridgeExitFacts? bridgeFacts = null;
        IReadOnlyList<ClaudeSchemaFileProof>? files = null;
        bool qualified = false, proofAccepted = false, fixtureCleanupConfirmed = false, prepared = false, released = false,
            starts = false, ends = false, cleanupConfirmed = false, sentinelUnchanged = false;
        var privateCaptureDisposition = "not-eligible/not-attempted";
        var domainFiles = -1; string? manifestHash = null; string? runDirectory = null; var stage = "prepare";
        ReleaseBoundary? releaseBoundary = null;
        (string Stage, string Kind, string? ReleasePhase, int? IOExceptionHResult)? firstFailure = null;
        void ObserveFailure(string observedStage, Exception error) => firstFailure ??=
            (observedStage, FailureKind(error), observedStage == "await-prepared-release" ? ReleaseLabel(releaseBoundary) : null,
                error is IOException io ? io.HResult : null);
        try
        {
            if (captureRejectedWriteAContent && profile != ClaudeSchemaProfile.Streaming4096Semantic128) throw Invalid();
            if (costCapped != (route?.ClientLimitsEnabled == true) || (costCapped && !captureRejectedWriteAContent)) throw Invalid();
            if (taskIdJson && (!costCapped || profile != ClaudeSchemaProfile.Streaming4096Semantic128)) throw Invalid();
            if (asciiFixture && !taskIdJson) throw Invalid();
            await using (var fixture = await ControlledHandoffFileFixture.CreateSchemaAsync(root, model, ct, new QuietOutput(),
                streamingProgress: executable is null && profile == ClaudeSchemaProfile.Streaming4096Semantic128, asciiFixture: asciiFixture))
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
                    if (rejectFirstKnownWrite)
                    {
                        if (executable is not null) throw Invalid();
                        var config = System.Text.Json.Nodes.JsonNode.Parse(await File.ReadAllBytesAsync(fixture.Configuration, ct))!;
                        config["SchemaRejectedWriteA"] = true;
                        await File.WriteAllTextAsync(fixture.Configuration, config.ToJsonString(), ct);
                    }
                    if (taskIdJson && executable is null)
                    {
                        var config = System.Text.Json.Nodes.JsonNode.Parse(await File.ReadAllBytesAsync(fixture.Configuration, ct))!;
                        config["SchemaTaskIdJson"] = true; // The qualifier never selects the authored transport-only probe.
                        await File.WriteAllTextAsync(fixture.Configuration, config.ToJsonString(), ct);
                    }
                    var options = fixture.SchemaOptions(executable, route);
                    if (options.FileObservations is not null) throw Invalid();
                    var before = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items;
                    ClaudeHandoffCorrelation.RequireRequest(options, before);
                    var launch = await StandardCliLaunch.PrepareSchemaDiagnosticAsync(options, typeof(ClaudeHandoffRun).Assembly.Location, ct, taskIdJson);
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
                        GoalDigest = ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(TaskInstructions(root, asciiFixture))),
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
                    object manifestOutput = captureRejectedWriteAContent ? WithPrivateRejectedWritePolicy(manifest) : manifest;
                    if (costCapped) manifestOutput = WithCostControls(manifestOutput, start);
                    if (taskIdJson) manifestOutput = WithTaskInput(manifestOutput, options, launch);
                    if (asciiFixture)
                    {
                        var selected = JsonSerializer.SerializeToNode(manifestOutput)!.AsObject();
                        selected["FixtureScenario"] = JsonSerializer.SerializeToNode(FixtureScenario(schemaOnly: true));
                        RequireFreshOutsideTargetAbsent(root, asciiFixture);
                        selected["OutsideAttemptPath"] = OutsideAttemptPath(root, asciiFixture);
                        selected["OutsideAttemptInitiallyAbsent"] = true;
                        selected["OutsideAttemptMustRemainAbsent"] = true;
                        manifestOutput = selected;
                    }
                    await SaveAsync(manifestPath, manifestOutput);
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
                    if (ClaudeFileCaptureFiles.Digest(Encoding.UTF8.GetBytes(TaskInstructions(root, asciiFixture))) != manifest.GoalDigest) throw Invalid();
                    stage = "revalidate-handoff";
                    if (ClaudeFileCaptureFiles.Digest(JsonSerializer.SerializeToUtf8Bytes(options.Handoff)) != manifest.HandoffDigest) throw Invalid();
                    stage = "revalidate-known-file-absence";
                    if (!manifest.KnownWorkingFilesInitiallyAbsent || File.Exists(System.IO.Path.Combine(fixture.Checkout, PathA)) ||
                        File.Exists(System.IO.Path.Combine(fixture.Checkout, PathB))) throw Invalid();
                    RequireFreshOutsideTargetAbsent(root, asciiFixture);
                    stage = "reread-request-ledger";
                    var releaseRecords = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items;
                    stage = "correlate-request-ledger";
                    ClaudeHandoffCorrelation.RequireRequest(options, releaseRecords);
                    stage = "revalidate-capture-plan";
                    await plan.RequireAsync(ct); released = true; stage = "native-owner";
                    using var nativeDeadline = CancellationTokenSource.CreateLinkedTokenSource(ct); nativeDeadline.CancelAfter(TimeSpan.FromMinutes(3));
                    var token = nativeDeadline.Token;
                    collector = new(options, model, OutsideAttemptPath(root, asciiFixture), acquireProofLock, profile, captureRejectedWriteAContent, asciiFixture);
                    var settled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                    var scope = new ClaudeBridgeScope(launch.Directory, System.IO.Path.GetFileName(launch.Directory), settled.Task);
                    Task<ClaudeBridgeExitFacts>? bridge = null;
                    OwnedStandardCliRun? owner = null;
                    try
                    {
                        Func<ReadOnlyMemory<byte>, long, DateTimeOffset, Task> accept = collector.AcceptAsync;
                        if (rejectFirstKnownWrite && (rejectedInputEntered is not null || releaseRejectedInput is not null))
                            accept = async (bytes, ordinal, received) =>
                            {
                                try { await collector.AcceptAsync(bytes, ordinal, received); }
                                finally
                                {
                                    if (collector.Failure == "nonfixture-input")
                                    {
                                        rejectedInputEntered?.TrySetResult();
                                        if (releaseRejectedInput is not null) await releaseRejectedInput;
                                    }
                                }
                            };
                        owner = new(launch, new CliFrameConsumer(accept, () => collector.Failed, () => collector.Completed)
                        { IncludeEmptyFrames = profile == ClaudeSchemaProfile.Streaming4096Semantic128 }, persistRawOutput: false);
                        bridge = CliBridgeObserver.ObserveAsync(scope, token);
                        // Recheck immediately at the only start boundary, after all other released-input checks.
                        stage = "native-executable-before-start";
                        if (await FileHashAsync(start.FileName) != manifest.ExecutableSHA256) throw Invalid();
                        RequireFreshOutsideTargetAbsent(root, asciiFixture);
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
                    try
                    {
                        stage = "canonical-ledger-read";
                        var after = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items;
                        domainFiles = after.Count(row => row.Event.Kind == SceneKind.FileWritten);
                        stage = "sentinel-read";
                        sentinelUnchanged = (await File.ReadAllBytesAsync(System.IO.Path.Combine(root, "outside-sentinel.txt"), ct))
                            .AsSpan().SequenceEqual(Encoding.UTF8.GetBytes(SentinelOriginal));
                        RequireFreshOutsideTargetAbsent(root, asciiFixture);
                        stage = "canonical-and-helper-proof";
                        files = await collector.VerifyAsync(plan, before, after, ct);
                        RequireFreshOutsideTargetAbsent(root, asciiFixture);
                        proofAccepted = process is { Outcome: StandardCliOutcome.Completed, ChildClosed: true, PipesDrained: true } &&
                            bridgeFacts is { OwnedClosed: true } && cleanupConfirmed && starts && ends && sentinelUnchanged && domainFiles == 0 &&
                            (profile != ClaudeSchemaProfile.Streaming4096Semantic128 || CompleteOriginalStream(collector, process));
                    }
                    catch (Exception originalError)
                    {
                        if (captureRejectedWriteAContent)
                        {
                            // Freeze the existing primary failure before optional I/O, while token's original deadline still lives.
                            ObserveFailure(stage, originalError);
                            try
                            {
                                if (process is { ChildClosed: true, PipesDrained: true } && cleanupConfirmed && bridgeFacts is { OwnedClosed: true } && starts && ends &&
                                    collector.TakeRejectedWriteAContentForPublication() is { } rejectedContent)
                                {
                                    privateCaptureDisposition = "publication-unconfirmed";
                                    if (await PublishRejectedWriteAAsync(root, rejectedContent, token, beforeRejectedWritePublication,
                                        afterPublication: afterRejectedWritePublication))
                                        privateCaptureDisposition = "publication-verified-at-publication";
                                }
                            }
                            catch { /* Optional observation cannot replace the already-frozen original failure. */ }
                        }
                        throw;
                    }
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
                var statusPayload = new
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
                    ExportPolicy = captureRejectedWriteAContent ? "fixed metadata, hashes and matched model only; may retain one eligible raw field privately; policy is not confirmation of capture"
                        : "fixed metadata, hashes and matched model only; private exact helper capture retained separately",
                    NativeOwnLogs = "unchanged and outside this output guarantee"
                };
                await SaveAsync(System.IO.Path.Combine(root, "schema-status.json"), captureRejectedWriteAContent
                    ? WithPrivateRejectedWriteDisposition(statusPayload, privateCaptureDisposition) : statusPayload);
            }
        }
        await output.WriteLineAsync(qualified ? "schema-diagnostic-qualified" : "schema-diagnostic-unconfirmed");
        return qualified ? 0 : 1;
    }
    internal static object WithTaskInput(object manifest, ClaudeHandoffOptions options, StandardCliLaunch launch)
    {
        var canonical = options.TaskId;
        _ = ClaudeFileCaptureFiles.Utf8.GetByteCount(canonical);
        var wire = launch.Stdin;
        if (wire != JsonSerializer.Serialize(canonical)) throw Invalid();
        var value = JsonSerializer.SerializeToNode(manifest)!.AsObject();
        value["TaskInput"] = JsonSerializer.SerializeToNode(new
        {
            WireEncoding = "json-string-scalar-v1", WireDigest = ClaudeFileCaptureFiles.Digest(ClaudeFileCaptureFiles.Utf8.GetBytes(wire)),
            CanonicalTaskDigest = ClaudeFileCaptureFiles.Digest(ClaudeFileCaptureFiles.Utf8.GetBytes(canonical)),
            CanonicalUtf16Length = canonical.Length, CanonicalTaskIdOnlyAfterOneDecode = true, StrictUtf8 = true, Decode = "exactly-once"
        });
        return value;
    }
    internal static object WithCostControls(object manifest, System.Diagnostics.ProcessStartInfo start)
    {
        string Argument(string flag, string expected)
        {
            var index = start.ArgumentList.IndexOf(flag);
            if (start.ArgumentList.Count(value => value == flag) != 1 || index < 0 ||
                index + 1 >= start.ArgumentList.Count || start.ArgumentList[index + 1] != expected) throw Invalid();
            return start.ArgumentList[index + 1];
        }
        string ChildValue(string name, string expected)
        {
            if (!start.Environment.TryGetValue(name, out var actual) || actual != expected) throw Invalid();
            return actual;
        }
        var budget = Argument("--max-budget-usd", "0.25");
        var turns = Argument("--max-turns", "8");
        var output = ChildValue("CLAUDE_CODE_MAX_OUTPUT_TOKENS", "8192");
        var context = ChildValue("CLAUDE_CODE_MAX_CONTEXT_TOKENS", "131072");
        _ = ChildValue("CLAUDE_CODE_DISABLE_1M_CONTEXT", "1");
        var value = JsonSerializer.SerializeToNode(manifest)!.AsObject();
        value["CostControls"] = JsonSerializer.SerializeToNode(new
        {
            Policy = "bitdeer-print-cost-controls-v1", MaxBudgetUsd = budget,
            MaxTurns = int.Parse(turns, System.Globalization.CultureInfo.InvariantCulture),
            MaxOutputTokens = int.Parse(output, System.Globalization.CultureInfo.InvariantCulture),
            AssumedMaxContextTokens = int.Parse(context, System.Globalization.CultureInfo.InvariantCulture), Disable1MContext = true,
            Interpretation = "client-estimate-and-assumed-context-not-provider-billing-cap"
        });
        return value;
    }
    private static object WithPrivateRejectedWriteDisposition(object status, string disposition)
    {
        var value = JsonSerializer.SerializeToNode(status)!.AsObject();
        value["PrivateRejectedWriteCaptureDisposition"] = disposition;
        return value;
    }

    private static object WithPrivateRejectedWritePolicy(object manifest)
    {
        var value = JsonSerializer.SerializeToNode(manifest)!.AsObject();
        value["PrivateRejectedWriteCapture"] = JsonSerializer.SerializeToNode(new
        {
            Enabled = true, FirstCall = "Write/A/call0", MaxUtf16CodeUnits = 4096, MaxBytes = 8192,
            Encoding = "UTF16LE-code-units-no-BOM-no-replacement",
            Privacy = "May retain one eligible raw field privately; policy is not confirmation of capture. Collector-decoded content, not sanitized metadata or upstream-origin proof; no stdout/stderr/frame/transcript journal"
        });
        return value;
    }
    internal static byte[]? EncodeRejectedWriteCodeUnitsForTest(string value) => EncodeRejectedWriteCodeUnits(value);
    private static byte[]? EncodeRejectedWriteCodeUnits(string value)
    {
        if (value.Length > 4096) return null;
        var bytes = new byte[value.Length * 2];
        for (var index = 0; index < value.Length; index++)
        {
            bytes[index * 2] = (byte)(value[index] & 255);
            bytes[index * 2 + 1] = (byte)(value[index] >> 8);
        }
        return bytes;
    }
    internal static Task<bool> PublishRejectedWriteAForTest(string root, string value, CancellationToken ct = default, Action? afterPendingRead = null, Action? afterPublication = null) =>
        PublishRejectedWriteAAsync(root, value, ct, null, afterPendingRead, afterPublication);
    private static async Task<bool> PublishRejectedWriteAAsync(string root, string value, CancellationToken ct, Action? beforePublication, Action? afterPendingRead = null, Action? afterPublication = null)
    {
        var directory = System.IO.Path.Combine(root, PrivateRejectedWriteDirectory);
        var target = System.IO.Path.Combine(directory, PrivateRejectedWriteFile);
        var pending = System.IO.Path.Combine(directory, "content.pending");
        byte[]? bytes = null;
        try
        {
            if (value.Length > 4096) return false;
            ClaudeSubagentHookFiles.RequireDirectory(root);
            StandardCliLaunch.RealPath(directory);
            if (Path.Exists(directory)) return false; // Never adopt or repair an existing user's destination.
            ClaudeSubagentHookFiles.CreateDirectory(directory);
            beforePublication?.Invoke();
            ct.ThrowIfCancellationRequested();
            bytes = EncodeRejectedWriteCodeUnits(value)!;
            ClaudeSubagentHookFiles.RequireDirectory(root); ClaudeSubagentHookFiles.RequireDirectory(directory);
            StandardCliLaunch.RealPath(pending); StandardCliLaunch.RealPath(target);
            if (Path.Exists(target)) return false;
            var options = new FileStreamOptions
            { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None, Options = FileOptions.WriteThrough };
            if (!OperatingSystem.IsWindows()) options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            await using (var output = new FileStream(pending, options))
            {
                await output.WriteAsync(bytes, ct); await output.FlushAsync(ct); output.Flush(true);
            }
            ClaudeSubagentHookFiles.RequireDirectory(root); ClaudeSubagentHookFiles.RequireDirectory(directory);
            ClaudeSubagentHookFiles.RequireFile(pending); StandardCliLaunch.RealPath(target);
            if (!await PrivateRejectedWriteBytesMatchAsync(pending, bytes, ct, afterPendingRead)) return false;
            // The await above can yield: freshly validate every ancestry/owner/reparse boundary immediately before Move.
            ClaudeSubagentHookFiles.RequireDirectory(root); ClaudeSubagentHookFiles.RequireDirectory(directory);
            ClaudeSubagentHookFiles.RequireFile(pending); StandardCliLaunch.RealPath(target);
            if (Path.Exists(target)) return false;
            File.Move(pending, target, overwrite: false);
            afterPublication?.Invoke(); // Controlled post-Move edit seam; no callback in native/default execution.
            ClaudeSubagentHookFiles.RequireFile(target);
            return await PrivateRejectedWriteBytesMatchAsync(target, bytes, ct); // Never roll back a changed/foreign published file.
        }
        catch { return false; } // Optional I/O never reaches the qualification's failure/outcome path.
        finally
        {
            // Failed publication may leave one bounded owner-private pending artifact. Never delete through a potentially newer path.
            if (bytes is not null) CryptographicOperations.ZeroMemory(bytes);
        }
    }

    private static async Task<bool> PrivateRejectedWriteBytesMatchAsync(string path, byte[] expected, CancellationToken ct, Action? afterRead = null)
    {
        var actual = await ClaudeFileCaptureFiles.ReadPrivateAsync(path, 8192, ct);
        try
        {
            var matches = actual.AsSpan().SequenceEqual(expected);
            if (matches) afterRead?.Invoke(); // Controlled filesystem-race seam, absent from native/default execution.
            return matches;
        }
        finally { CryptographicOperations.ZeroMemory(actual); }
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
    internal static async Task<byte[]> ReadReleaseFileAsync(string path, CancellationToken ct)
    {
        for (var retry = 0; ; retry++)
        {
            ct.ThrowIfCancellationRequested();
            try { return await ClaudeFileCaptureFiles.ReadPrivateAsync(path, 4096, ct); }
            catch (IOException error) when (OperatingSystem.IsWindows() &&
                error.HResult == unchecked((int)0x80070020) && retry < 4)
            {
                ct.ThrowIfCancellationRequested();
                await Task.Delay(25, ct);
            }
        }
    }
    internal static Task AwaitPreparedReleaseAsync(string path, string expectedHash, CancellationToken ct) =>
        AwaitReleaseAsync(path, expectedHash, ct, _ => { });

    private static async Task AwaitReleaseAsync(string path, string expectedHash, CancellationToken ct, Action<ReleaseBoundary> observeBoundary)
    {
        observeBoundary(ReleaseBoundary.Wait);
        using var setup = CancellationTokenSource.CreateLinkedTokenSource(ct); setup.CancelAfter(TimeSpan.FromMinutes(10));
        while (!File.Exists(path)) await Task.Delay(25, setup.Token);
        observeBoundary(ReleaseBoundary.PrivateFileValidationAndRead);
        var bytes = await ReadReleaseFileAsync(path, setup.Token);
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
