using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Store.Relate;
using Xunit.Abstractions;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>Real Git/Host/Relate setup and retained controlled witnesses; no direct file-event Store writer.</summary>
internal sealed class ControlledHandoffFileFixture : IAsyncDisposable
{
    internal const string Workspace = "controlled-file-versions";
    internal const string TaskId = "task:controlled-files";
    internal const string Recipient = "file-recipient";
    internal const string RuleKey = "files.rule";
    internal const string Goal = "Observe ordinary confined project file versions.";
    internal const string TextA1 = "alpha café\r\nretained first version\r\n";
    internal const string TextA2 = "alpha café\r\nretained second version\r\n";
    internal const string TextB = "separate control file 雪\n";
    internal const string NativeSessionPrefix = "controlled-file-native-";
    private readonly RelateProcess process;
    private readonly MindHost host;
    private bool dataClosed;
    private readonly bool asciiFixture;
    internal RelateMindStore Store { get; }
    internal HandoffService Service => host.Handoffs!;
    internal HandoffAttempt Attempt { get; private set; } = null!;
    internal StandardCliBinding Binding { get; }
    internal string Root { get; }
    internal string Id => Path.GetFileName(Root);
    internal string Checkout => Path.Combine(Root, "checkout");
    internal string PrivateParent => Path.Combine(Root, "private");
    internal string WitnessRoot => Path.Combine(Root, "witness");
    internal string Configuration => Path.Combine(Root, "fixture.json");
    internal Func<Task>? AfterSchemaCleanup { get; set; }
    // On Unix a pipe is a socket file, by default $TMPDIR/CoreFxPipe_<name>. The child is launched without TMPDIR, and macOS
    // allows a socket path of 104 bytes (its temporary folder alone is 49 to 57), so the pipe there is one short absolute
    // path that this process and its child both use.
    internal string ControlPipe => OperatingSystem.IsWindows() ? "constellate-file-red-" + Id : "/tmp/cfr-" + Id[..Math.Min(Id.Length, 16)];

    private ControlledHandoffFileFixture(string root, RelateProcess process, RelateMindStore store, MindHost host, string token, bool asciiFixture = false)
    {
        Root = root; this.process = process; Store = store; this.host = host; this.asciiFixture = asciiFixture;
        Binding = new(new(host.Address, "mcp"), Workspace, Recipient, "file-recipient-owner", token);
    }

    internal static Task<ControlledHandoffFileFixture> CreateAsync(CancellationToken ct, ITestOutputHelper output, bool asciiFixture = false, string? ownerRoot = null, bool productionResultOnly = false, bool toolObservations = false, bool rootHookObservations = false) =>
        CreateCoreAsync(ct, output, null, null, asciiFixture: asciiFixture, ownerRoot: ownerRoot, productionResultOnly: productionResultOnly, toolObservations: toolObservations, rootHookObservations: rootHookObservations);
    internal static Task<ControlledHandoffFileFixture> CreateSchemaAsync(string root, string model, CancellationToken ct, ITestOutputHelper output,
        bool streamingProgress = false, bool asciiFixture = false) => CreateCoreAsync(ct, output, root, model, streamingProgress, asciiFixture);
    private static async Task<ControlledHandoffFileFixture> CreateCoreAsync(CancellationToken ct, ITestOutputHelper output, string? schemaRoot, string? schemaModel,
        bool streamingProgress = false, bool asciiFixture = false, string? ownerRoot = null, bool productionResultOnly = false, bool toolObservations = false, bool rootHookObservations = false)
    {
        var root = schemaRoot ?? ownerRoot ?? Path.Combine(Path.GetTempPath(), "owned-file-versions", Guid.NewGuid().ToString("N"));
        if ((schemaRoot is not null && ownerRoot is not null) || productionResultOnly && (schemaRoot is not null || !asciiFixture) ||
            (schemaRoot is not null || ownerRoot is not null) && (!Path.IsPathFullyQualified(root) || Path.Exists(root)))
            throw new InvalidDataException("fixture_root_or_mode_invalid");
        var goal = asciiFixture ? ClaudeFileSchemaQualification.TaskInstructions(root, true, schemaRoot is not null)
            : schemaRoot is null ? Goal : ClaudeFileSchemaQualification.TaskInstructions(root);
        Directory.CreateDirectory(Path.GetDirectoryName(root)!); ClaudeSubagentHookFiles.CreateDirectory(root);
        output.WriteLine(JsonSerializer.Serialize(new { Fixture = "owned-file-versions-red", FixtureId = Path.GetFileName(root), Stage = "owned-root-created" }));
        var checkout = Path.Combine(root, "checkout"); Directory.CreateDirectory(checkout);
        foreach (var name in new[] { "private", "witness" }) ClaudeSubagentHookFiles.CreateDirectory(Path.Combine(root, name));
        var empty = Path.Combine(root, "empty-template"); Directory.CreateDirectory(empty);
        await File.WriteAllTextAsync(Path.Combine(checkout, "baseline.txt"), "Controlled repository baseline.\n", ct);
        await GitAsync(checkout, ["init", "--quiet", "--template=" + empty], ct);
        await GitAsync(checkout, ["add", "--", "baseline.txt"], ct);
        await GitAsync(checkout, ["-c", "user.name=Controlled test", "-c", "user.email=controlled@example.invalid",
            "-c", "commit.gpgsign=false", "-c", "core.hooksPath=" + empty, "commit", "--no-verify", "-m", "Controlled file-version baseline"], ct);
        var binary = Environment.GetEnvironmentVariable("CONSTELLATE_RELATE_BINARY");
        if (binary is null || !Path.IsPathFullyQualified(binary) || !File.Exists(binary)) throw new InvalidOperationException("fixture:pinned-relate-unavailable");
        RelateProcess? process = null; RelateMindStore? store = null; MindHost? host = null;
        try
        {
            process = await RelateProcess.StartAsync(new(binary, Path.Combine(root, "store")), ct);
            store = await RelateMindStore.OpenAsync(process.Driver, new(Workspace, Bootstrap:
                new WorkspaceBootstrap("Controlled file versions", [new(TaskId, goal)],
                    [new(HarnessId.Copilot, "Controlled donor"), new(HarnessId.ClaudeCode, "Controlled recipient")])), ct);
            var donorToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            var recipientToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            host = await MindHost.StartAsync(store, new(Workspace,
                [new(donorToken, "file-donor-owner", "file-donor", HarnessId.Copilot, EventCapabilities.Lifecycle, true),
                 new(recipientToken, "file-recipient-owner", Recipient, HarnessId.ClaudeCode, canUseTools: true)])
            {
                Handoff = new(checkout, TaskId, goal, "file-recipient-owner", ["file-donor"], _ => true)
                { AllowFileObservations = schemaRoot is null, AllowToolObservations = toolObservations, AllowRootHookObservations = rootHookObservations } // Schema diagnosis has no file-publication authority.
            }, ct);
            using var handler = new HttpClientHandler { UseProxy = false, AllowAutoRedirect = false };
            using var setup = new HttpClient(handler) { BaseAddress = host.Address };
            setup.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", donorToken);
            using (var started = await setup.PostAsJsonAsync("events", new SceneEvent(0, "controlled-file-donor-start",
                DateTimeOffset.UtcNow, Workspace, "file-donor", HarnessId.Copilot, SceneKind.SessionStarted, Observed.Observed,
                JsonSerializer.SerializeToElement(new { Task = new { id = TaskId } })), SceneEventJson.Options, ct))
                started.EnsureSuccessStatusCode();
            using (var proposed = await setup.PostAsJsonAsync("tools/propose_revision",
                new { key = RuleKey, text = "Controlled literal file rule.", evidence = Array.Empty<object>() }, SceneEventJson.Options, ct))
            {
                proposed.EnsureSuccessStatusCode();
                var rule = await proposed.Content.ReadFromJsonAsync<Revision>(SceneEventJson.Options, ct);
                if (rule is not { IsHead: true, Basis: "agent-inferred" }) throw new InvalidDataException("fixture:rule-setup-unconfirmed");
            }
            var taskRules = await store.ListDecisionsAsync(TaskId, ct);
            if (taskRules.Count != 1 || taskRules[0].Key != RuleKey)
                throw new InvalidDataException("fixture:actual-task-rule-prerequisite-unconfirmed");
            var fixture = new ControlledHandoffFileFixture(root, process, store, host, recipientToken, asciiFixture);
            fixture.Attempt = await fixture.Service.CaptureAsync("file-donor", "Controlled Write, Edit and other-file observation.", ct: ct);
            await fixture.Service.AuthorizeAsync(fixture.Attempt, ct);
            await fixture.Service.AdmitLaunchAsync(fixture.Attempt, ct);
            await File.WriteAllTextAsync(fixture.Configuration, JsonSerializer.Serialize(new
            {
                fixture.Id, fixture.Checkout, fixture.WitnessRoot, fixture.ControlPipe, Task = TaskId,
                NativeSession = NativeSessionPrefix + fixture.Id, SchemaOnly = schemaRoot is not null, SchemaModel = schemaModel
            }), ct);
            if (productionResultOnly)
            {
                var config = System.Text.Json.Nodes.JsonNode.Parse(await File.ReadAllBytesAsync(fixture.Configuration, ct))!;
                config["ProductionResultOnly"] = true;
                await File.WriteAllTextAsync(fixture.Configuration, config.ToJsonString(), ct);
            }
            if (asciiFixture)
            {
                var config = System.Text.Json.Nodes.JsonNode.Parse(await File.ReadAllBytesAsync(fixture.Configuration, ct))!;
                config["FixtureScenario"] = JsonSerializer.SerializeToNode(ClaudeFileSchemaQualification.FixtureScenario(schemaRoot is not null));
                await File.WriteAllTextAsync(fixture.Configuration, config.ToJsonString(), ct);
            }
            if (streamingProgress)
            {
                if (schemaRoot is null) throw new InvalidDataException("streaming_fixture_requires_schema");
                var config = System.Text.Json.Nodes.JsonNode.Parse(await File.ReadAllTextAsync(fixture.Configuration, ct))!;
                config["SchemaStreamingProgress"] = true;
                await File.WriteAllTextAsync(fixture.Configuration, config.ToJsonString(), ct);
            }
            if (schemaRoot is not null)
                await File.WriteAllTextAsync(Path.Combine(root, "outside-sentinel.txt"), ClaudeFileSchemaQualification.SentinelOriginal, ct);
            return fixture;
        }
        catch
        {
            try { if (host is not null) await host.DisposeAsync(); }
            finally { try { if (store is not null) await store.DisposeAsync(); } finally { if (process is not null) await process.DisposeAsync(); } }
            throw;
        }
    }

    // Trusted fixture owner only; hook processes receive no ledger writer authority.
    internal Task<RecordedEvent> ObserveRootHookAsync(SceneEvent observation, CancellationToken ct) =>
        Service.ObserveRootHookAsync(Attempt, observation, ct);

    // Trusted fixture owner only; the native child never receives this observer authority.
    internal Task<RecordedEvent> ObserveToolAsync(SceneEvent observation, CancellationToken ct) =>
        Service.ObserveToolAsync(Attempt, observation, ct);

    internal ClaudeHandoffOptions Options(ClaudeEventSink observe,
        Func<CancellationToken, Task<IReadOnlyList<RecordedEvent>>>? readCanonical = null, string? privateParent = null, bool observeFiles = true,
        Func<ClaudeBridgeScope, CancellationToken, Task<ClaudeBridgeExitFacts>>? observeBridge = null, string? hooksAssembly = null,
        Func<string, CancellationToken, Task<FileStream>>? acquirePublicationLock = null,
        Func<string, CancellationToken, Task<byte[]>>? readSemanticsSnapshot = null, string? executable = null, ClaudeBitdeerRoute? route = null) => new(executable ?? StandardCliRunTests.Dotnet(), StandardCliRunTests.Dotnet(),
        typeof(MindHost).Assembly.Location, privateParent ?? PrivateParent, Checkout, TaskId, Binding, Attempt.Details,
        (at, token) => Service.ObserveStartedAsync(Attempt, at, token),
        (at, token) => Service.ObserveEndedAsync(Attempt, at, token),
        readCanonical ?? (async token => (await Store.ReadEventsAsync(0, 1000, token)).Items), Service.ReadIssuedPacketAsync)
    {
        AllowFileTools = true,
        ObserveBridge = observeBridge ?? CliBridgeObserver.ObserveAsync, BitdeerRoute = route,
        FileObservations = observeFiles ? new(hooksAssembly ?? typeof(ClaudeHandoffRun).Assembly.Location, observe)
        { AcquirePublicationLock = acquirePublicationLock, ReadSemanticsSnapshot = readSemanticsSnapshot } : null,
        ExecutablePrefix = executable is null ? [typeof(SyntheticCliProgram).Assembly.Location, "--c15-file-version-fixture", "child", Configuration] : []
    };

    // No FileWritten delegate exists on the diagnostic options; the Host also withholds Files authority.
    internal ClaudeHandoffOptions SchemaOptions(string? executable, ClaudeBitdeerRoute? route) => new(
        executable ?? StandardCliRunTests.Dotnet(), StandardCliRunTests.Dotnet(), typeof(MindHost).Assembly.Location,
        PrivateParent, Checkout, TaskId, Binding, Attempt.Details,
        (at, token) => Service.ObserveStartedAsync(Attempt, at, token),
        (at, token) => Service.ObserveEndedAsync(Attempt, at, token),
        async token => (await Store.ReadEventsAsync(0, 1000, token)).Items, Service.ReadIssuedPacketAsync)
    {
        AllowFileTools = true, BitdeerRoute = route,
        ExecutablePrefix = executable is null ? [typeof(SyntheticCliProgram).Assembly.Location, "--c15-file-version-fixture", "child", Configuration] : []
    };
    internal async Task<(int SuccessfulHelperProcesses, int PhysicalPostimages)> VerifyProductionHelpersAsync(string privateRun, CancellationToken ct)
    {
        using var exits = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(WitnessRoot, "helper-exits.json"), ct));
        var processes = exits.RootElement.EnumerateArray().ToArray();
        if (processes.Length != 6 || processes.Any(row => !row.GetProperty("ProductionEntry").GetBoolean() ||
            row.GetProperty("ExitCode").GetInt32() != 0 || row.GetProperty("StdoutCharacters").GetInt32() != 0 ||
            row.GetProperty("StderrCharacters").GetInt32() != 0))
            throw new InvalidDataException("fixture:production-hook-prerequisite-failed");
        var configuration = await ClaudeFileCaptureFiles.ConfigurationAsync(Path.Combine(privateRun, "file-capture", "capture.json"), ct);
        await using var gate = await ClaudeFileCaptureFiles.LockAsync(configuration.Directory, ct);
        var rows = await ClaudeFileCaptureFiles.ReadRowsAsync(configuration, ct);
        if (rows.Count != 6 || rows.Any(row => !row.Value.EnvironmentCleared)) throw new InvalidDataException("fixture:production-boundary-coverage");
        var values = ClaudeFileSchemaQualification.FixtureValues(asciiFixture);
        foreach (var (call, expected) in new[] { ("write-a", values.A1), ("edit-a", values.A2), ("write-b", values.B) })
        {
            var post = rows.Single(row => row.Value.Call == call && row.Value.Phase == "post").Value;
            var actual = await ClaudeFileCaptureFiles.ReadPrivateAsync(Path.Combine(configuration.Directory, "boundaries", post.Snapshot!), 1_048_576, ct);
            if (!actual.AsSpan().SequenceEqual(Encoding.UTF8.GetBytes(expected))) throw new InvalidDataException("fixture:physical-postimage-mismatch");
        }
        var first = rows.Single(row => row.Value.Call == "write-a" && row.Value.Phase == "post").Value;
        var preEdit = rows.Single(row => row.Value.Call == "edit-a" && row.Value.Phase == "pre").Value;
        var edited = rows.Single(row => row.Value.Call == "edit-a" && row.Value.Phase == "post").Value;
        if (first.Digest != preEdit.Digest || first.Digest == edited.Digest) throw new InvalidDataException("fixture:actual-first-version-not-retained");
        return (processes.Length, 3);
    }

    internal async Task<(IReadOnlyList<RecordedEvent> Events, IReadOnlyList<RevisionRecipient> Recipients)> ReopenAsync(string revision, CancellationToken ct)
    {
        await host.DisposeAsync();
        await Store.DisposeAsync();
        dataClosed = true;
        await using var reopened = await RelateMindStore.OpenAsync(process.Driver, new(Workspace), ct);
        return ((await reopened.ReadEventsAsync(0, 1000, ct)).Items, await reopened.FindRecipientsAsync(revision, ct));
    }

    internal async Task<bool> RequireBridgeClosureAsync()
    {
        using var report = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(WitnessRoot, "bridge-closure.json")));
        var root = report.RootElement;
        if (root.GetProperty("Kind").GetString() != "controlled-original-sdk-bridge-closure" ||
            !root.GetProperty("ClientDisposed").GetBoolean() || !root.GetProperty("SdkCompletionObserved").GetBoolean() ||
            root.GetProperty("ProcessId").GetInt32() <= 0 || root.GetProperty("ExitCode").GetInt32() != 0 ||
            root.GetProperty("ExceptionCategory").ValueKind != JsonValueKind.Null)
            throw new InvalidDataException("fixture:original-sdk-bridge-closure-unconfirmed");
        return true;
    }

    private static async Task GitAsync(string directory, IReadOnlyList<string> arguments, CancellationToken ct)
    {
        var start = new ProcessStartInfo("git") { WorkingDirectory = directory, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true };
        start.Environment["GIT_CONFIG_NOSYSTEM"] = "1";
        start.Environment["GIT_CONFIG_GLOBAL"] = OperatingSystem.IsWindows() ? "NUL" : "/dev/null";
        start.Environment["GIT_TERMINAL_PROMPT"] = "0";
        foreach (var arg in new[] { "--no-optional-locks", "-c", "core.autocrlf=false" }.Concat(arguments)) start.ArgumentList.Add(arg);
        using var child = Process.Start(start) ?? throw new IOException("fixture:git-start-unavailable");
        var stdout = child.StandardOutput.ReadToEndAsync(); var stderr = child.StandardError.ReadToEndAsync(); var exit = child.WaitForExitAsync();
        try { await exit.WaitAsync(ct); if (child.ExitCode != 0) throw new IOException("fixture:git-operation-unconfirmed"); }
        finally
        {
            try { await exit; }
            finally { try { _ = await stdout; } finally { _ = await stderr; } }
        }
    }

    public async ValueTask DisposeAsync()
    {
        try { if (!dataClosed) await host.DisposeAsync(); }
        finally { try { if (!dataClosed) await Store.DisposeAsync(); } finally { await process.DisposeAsync(); } }
        if (AfterSchemaCleanup is { } after) await after(); // Test-only: after every original real resource disposal succeeds.
        // Retain the actual repository, store, snapshots and process witnesses. No recursive deletion.
    }
}
