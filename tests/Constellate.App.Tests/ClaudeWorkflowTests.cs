using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Recorder.Ahp;
using Constellate.Recorder.Hooks;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Xunit;

namespace Constellate.App.Tests;

public sealed class ClaudeWorkflowTests
{
    [Fact]
    public async Task ProductionClaudeStartupPreparesRolesWithoutInventingSdkContextsOrStartingAnySession()
    {
        using var paths = new LiveWorkspaceTests.Paths();
        var accountReads = 0;
        await using var owner = await LiveWorkspaceSession.OpenAsync(Options(paths), action => action(), LiveWorkspaceSession.CreateCodingOwner,
            TestContext.Current.CancellationToken, accountAllowanceReader: (_, _, _) =>
            {
                Interlocked.Increment(ref accountReads);
                throw new InvalidOperationException("Controlled startup fixture forbids account acquisition.");
            });
        Assert.True(owner.Status.Ready); Assert.Equal(HarnessId.ClaudeCode, owner.Harness);
        Assert.Null(owner.Status.Coding); Assert.Null(owner.Status.Recording);
        Assert.Equal(0, owner.Status.Claude!.CanonicalStarts);
        Assert.Empty(owner.Controller.Document.Events); Assert.Empty(owner.Controller.Scene.Sessions);
        Assert.Equal(0, accountReads);
        foreach (var source in new[] { HarnessId.Copilot, HarnessId.ClaudeCode, HarnessId.Codex })
            Assert.Null(owner.AllowanceFor(source).Reading);
        await owner.DisposeAsync();
        Assert.True(owner.Status.CloseConfirmed(true)); Assert.True(owner.Status.Claude.DisposalReturned);
        Assert.Equal(0, accountReads);
    }

    [Fact]
    public async Task ClaudeModelAndObserverCredentialsHaveDifferentAuthority()
    {
        using var paths = new LiveWorkspaceTests.Paths(); ControlledClaude? coding = null;
        await using var owner = await Open(paths, value => coding = new(value));
        var scope = coding!.Inputs.Scopes[CodingRole.Importer];
        Assert.False(string.Equals(scope.Secret, scope.ObserverSecret, StringComparison.Ordinal), "Model and observer credentials must be distinct.");
        Assert.Equal(EventCapabilities.None, scope.Registration.Capabilities);
        Assert.True(scope.Registration.CanUseTools); Assert.False(scope.ObserverRegistration!.CanUseTools);
        using var model = Http(coding.Inputs, scope.Secret);
        var started = coding.Start(CodingRole.Importer);
        using var raw = await model.PostAsync("events", Content(started), TestContext.Current.CancellationToken);
        raw.EnsureSuccessStatusCode();
        var receipt = await raw.Content.ReadFromJsonAsync<RecordedEvent>(SceneEventJson.Options, TestContext.Current.CancellationToken);
        Assert.Equal(ProjectionDisposition.RawOnly, receipt!.Metadata.Projection);
        using var observer = Http(coding.Inputs, scope.ObserverSecret);
        using var forbidden = await observer.PostAsJsonAsync("tools/list_decisions", new { task = owner.TaskId }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.True(await owner.RefreshAsync(TestContext.Current.CancellationToken)); Assert.Empty(owner.Controller.Scene.Sessions);
        await Assert.ThrowsAsync<InvalidDataException>(() => coding.Inputs.EventSink(CodingRole.Importer,
            started with { Session = coding.Inputs.Scopes[CodingRole.Control].Session }, TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("bridge")]
    [InlineData("timestamp")]
    [InlineData("drain")]
    [InlineData("missing-return")]
    [InlineData("sdk-close")]
    public async Task ClaimedCliSuccessCannotReplaceMissingPhysicalOrCanonicalEvidence(string fault)
    {
        using var paths = new LiveWorkspaceTests.Paths(); ControlledClaude? coding = null;
        await using var owner = await Open(paths, value => coding = new(value) { Fault = fault });
        Assert.True(owner.Status.Ready); Assert.False(owner.Status.Claude!.WasUncertain);
        var result = await owner.GenerateBaselineOnceAsync(TestContext.Current.CancellationToken);
        Assert.Equal(BaselineGenerationState.Unconfirmed, result.State);
        Assert.Equal(1, coding!.Attempts); Assert.Null(result.Importer); Assert.Null(result.Control);
        Assert.Empty(owner.Controller.Scene.Checks);
        await Assert.ThrowsAsync<InvalidOperationException>(() => owner.GetBaselineInspectionAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task CliBaselineKeepsOriginalSourceReceiptsAndInspectionRejectsChangedBytes()
    {
        using var paths = new LiveWorkspaceTests.Paths(); ControlledClaude? coding = null;
        await using var owner = await Open(paths, value => coding = new(value));
        var result = await owner.GenerateBaselineOnceAsync(TestContext.Current.CancellationToken);
        Assert.Equal(BaselineGenerationState.AwaitingSourceInspection, result.State);
        Assert.Null(result.Importer); Assert.Null(result.Control); Assert.NotNull(result.ImporterCli); Assert.NotNull(result.ControlCli);
        Assert.Equal(2, coding!.SourcePosts); Assert.Equal(2, owner.BaselineSources.Count);
        var canonical = owner.Controller.Document.Records;
        var initial = Assert.Single(canonical, record => record.Event.Kind == SceneKind.InputNeeded &&
            record.Event.Payload.GetProperty("Decision").GetProperty("key").GetString() == "import.checkpoint");
        Assert.Equal(LiveClaudeCodingRun.InitialImporterAssumption, initial.Event.Payload.GetProperty("Revision").GetProperty("text").GetString());
        Assert.Equal("agent-inferred", initial.Event.Payload.GetProperty("Revision").GetProperty("basis").GetString());
        var delivered = Assert.Single(canonical, record => record.Event.Kind == SceneKind.ToolReturned &&
            record.Event.Payload.TryGetProperty("key", out var key) && key.GetString() == "import.checkpoint");
        Assert.Equal(initial.Event.Payload.GetProperty("Revision").GetProperty("id").GetString(), delivered.Event.Payload.GetProperty("Revision").GetProperty("id").GetString());
        Assert.True(initial.Event.Seq < delivered.Event.Seq);
        Assert.Empty(owner.Controller.Scene.Words);
        Assert.Equal("Export a summary of the imported rows.", owner.Controller.Scene.Rules[owner.Controller.Scene.Heads["summary.format"]].Text);
        Assert.Equal(2, canonical.Count(record => record.Event.Kind == SceneKind.FileWritten));
        foreach (var version in owner.BaselineSources)
        {
            var close = canonical.Single(record => record.Event.Session == version.Recorded.Event.Session && record.Event.Kind == SceneKind.SessionEnded);
            Assert.True(close.Event.Seq > version.Recorded.Event.Seq); Assert.True(close.Event.At < version.Recorded.Event.At);
            Assert.Equal("owned-cli-exit", close.Event.Payload.GetProperty("origin").GetString());
        }
        var inspection = await owner.GetBaselineInspectionAsync(TestContext.Current.CancellationToken);
        Assert.Equal(BaselineRecoveryTests.ControlledImporter, Encoding.UTF8.GetString(inspection.Importer.GetVerifiedBytes()));
        await File.AppendAllTextAsync(owner.BaselineImporter!.Source.SnapshotPath, "changed", TestContext.Current.CancellationToken);
        await Assert.ThrowsAsync<InvalidDataException>(() => owner.GetBaselineInspectionAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task LegacyClaudeSeedCannotAuthorizeInspectionControlOrAnotherAttempt()
    {
        using var paths = new LiveWorkspaceTests.Paths(); ControlledClaude? coding = null;
        await using var owner = await Open(paths, value => coding = new(value) { ImporterAssumption = "Save the checkpoint before each row." });
        var original = owner.GenerateBaselineOnceAsync(TestContext.Current.CancellationToken);
        var result = await original;
        Assert.Equal(BaselineGenerationState.Unconfirmed, result.State);
        Assert.Equal(BaselineGenerationState.GeneratingImporter, result.StoppedAt);
        Assert.Equal(BaselineControlAudit.ViolationObserved, result.ControlAudit);
        Assert.NotNull(result.ImporterCli); Assert.Equal(ClaudeCodingState.Closed, result.ImporterCli.State);
        Assert.Equal(1, result.ImporterCli.MindReads); Assert.Equal(1, result.ImporterCli.FileWrites);
        Assert.Null(result.ControlCli); Assert.Empty(owner.BaselineSources); Assert.Empty(owner.Controller.Scene.Checks);
        Assert.Same(original, owner.GenerateBaselineOnceAsync(TestContext.Current.CancellationToken));
        Assert.Equal(1, coding!.Attempts); Assert.Equal(1, coding.SourcePosts);
        await Assert.ThrowsAsync<InvalidOperationException>(() => owner.GetBaselineInspectionAsync(TestContext.Current.CancellationToken));
        await owner.DisposeAsync();
        Assert.True(owner.Status.CloseConfirmed(true)); Assert.True(owner.Status.Claude!.DisposalReturned);
    }

    [Fact]
    public async Task ControlledClaudeCohortRunsInspectedR1AndR2AndTracesExactComposerWords()
    {
        // Harness observations here are deliberately synthetic; the Host, Relate, source builds and checks are real.
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true); ControlledClaude? coding = null;
        await using var owner = await Open(paths, value => coding = new(value));
        Assert.Equal(BaselineGenerationState.AwaitingSourceInspection, (await owner.GenerateBaselineOnceAsync(TestContext.Current.CancellationToken)).State);
        var inspection = await owner.GetBaselineInspectionAsync(TestContext.Current.CancellationToken);
        var failed = await owner.RunBaselineCheckAfterInspectionOnceAsync(inspection, TestContext.Current.CancellationToken);
        Assert.Equal(BaselineCheckState.Recorded, failed.State); Assert.False(failed.Passed); Assert.Equal(23, failed.RowCount);
        Assert.Equal(new[] { 17 }, failed.Missing);
        var proposal = await owner.ProposeBaselineRevisionOnceAsync(TestContext.Current.CancellationToken);
        Assert.Equal(BaselineProposalState.AwaitingHumanReview, proposal.State); Assert.Null(proposal.Proposer); Assert.NotNull(proposal.ProposerCli);
        await Assert.ThrowsAsync<InvalidOperationException>(() => owner.GenerateFixedSourceOnceAsync(TestContext.Current.CancellationToken));
        const string words = "  Save each row and its checkpoint together.\r\nKeep café 🧭 exact.  ";
        Assert.True((await owner.SendAsync(words, TestContext.Current.CancellationToken)).Saved);
        using (var fixer = Http(coding!.Inputs, coding.Inputs.Scopes[CodingRole.Fixer].Secret))
        {
            var ct = TestContext.Current.CancellationToken;
            using var foreign = await fixer.PostAsJsonAsync("tools/read_decision", new { key = "summary.format" }, ct);
            Assert.Equal(HttpStatusCode.Forbidden, foreign.StatusCode);
            using var crossTask = await fixer.PostAsJsonAsync("tools/list_decisions", new { task = "another-task" }, ct);
            Assert.Equal(HttpStatusCode.Forbidden, crossTask.StatusCode);
            using var proposalAttempt = await fixer.PostAsJsonAsync("tools/propose_revision",
                new { key = "import.checkpoint", text = "Untrusted change", evidence = Array.Empty<object>() }, ct);
            Assert.Equal(HttpStatusCode.Forbidden, proposalAttempt.StatusCode);
        }
        var fixedSource = await owner.GenerateFixedSourceOnceAsync(TestContext.Current.CancellationToken);
        Assert.Equal(FixedSourceGenerationState.AwaitingFixedSourceInspection, fixedSource.State);
        Assert.Null(fixedSource.Fixer); Assert.NotNull(fixedSource.FixerCli);
        var fixedInspection = await owner.GetFixedSourceInspectionAsync(TestContext.Current.CancellationToken);
        Assert.Equal(FixedSourceRecoveryTests.FixedImporter, Encoding.UTF8.GetString(fixedInspection.Importer.GetVerifiedBytes()));
        var passed = await owner.RunFixedCheckAfterInspectionOnceAsync(fixedInspection, TestContext.Current.CancellationToken);
        Assert.Equal(BaselineCheckState.Recorded, passed.Recovery.State); Assert.True(passed.Recovery.Passed);
        Assert.Equal(24, passed.Recovery.RowCount); Assert.Empty(passed.Recovery.Missing!);
        Assert.True(passed.TraceConfirmed); Assert.True(passed.StaleConfirmed);
        var trace = Assert.Single(owner.FixedTrace);
        Assert.Equal(words, trace.Words); Assert.Equal("you", trace.SaidBy);
        Assert.Equal(coding!.Inputs.Scopes[CodingRole.Proposer].Session, trace.ProposedBy);
        Assert.Equal(owner.BaselineRecovery!.Recovery.Measurement.Id, trace.Evidence);
        Assert.Equal(3, coding.SourcePosts); Assert.Equal(4, coding.Attempts);
        Assert.All(owner.Controller.Document.Events.Where(item => item.Payload.TryGetProperty("Cli", out _)),
            item => Assert.Equal(HarnessId.ClaudeCode, item.Harness));
        Assert.All(owner.Controller.Document.Events.Where(item => item.Kind == SceneKind.CheckRecorded || item.Payload.TryGetProperty("Interaction", out _)),
            item => Assert.Equal(HarnessId.ClaudeCode, item.Harness));
        Assert.DoesNotContain(owner.Controller.Document.Events, item => item.Payload.TryGetProperty("Native", out _));
        Assert.Contains(owner.FixedRecovery!.Recovery.Measurement.Id, owner.Controller.Scene.Checks.Keys);
    }

    [Theory]
    [InlineData("copilot", false)]
    [InlineData("claude-code", true)]
    public void TrustedLaunchSelectsOnlySupportedHarnessAndNativePath(string harness, bool claude)
    {
        using var paths = new LiveWorkspaceTests.Paths();
        var args = new List<string> { "--verify-live-startup", "--dotnet", paths.Options.DotnetPath, "--harness", harness };
        if (claude) args.AddRange(["--claude-executable", paths.Options.DotnetPath]);
        var result = AppLaunchOptions.Parse(args.ToArray()).Live!;
        Assert.Equal(claude ? HarnessId.ClaudeCode : HarnessId.Copilot, result.Harness);
        Assert.Equal(claude ? paths.Options.DotnetPath : null, result.ClaudeExecutablePath);
        Assert.Throws<ArgumentException>(() => AppLaunchOptions.Parse(["--live", "--dotnet", paths.Options.DotnetPath, "--harness", "codex"]));
        Assert.Throws<ArgumentException>(() => AppLaunchOptions.Parse(["--live", "--dotnet", paths.Options.DotnetPath, "--harness", "claude-code"]));
    }

    private static LiveWorkspaceOptions Options(LiveWorkspaceTests.Paths paths) => paths.Options with
    { Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = paths.Options.DotnetPath };
    private static Task<LiveWorkspaceSession> Open(LiveWorkspaceTests.Paths paths, Func<LiveCodingInputs, ControlledClaude> create) =>
        LiveWorkspaceSession.OpenAsync(Options(paths), action => action(), create, TestContext.Current.CancellationToken);
    private static HttpClient Http(LiveCodingInputs inputs, string secret)
    {
        var client = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = false }) { BaseAddress = inputs.HostAddress };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", secret); return client;
    }
    private static StringContent Content(SceneEvent value) => new(SceneEventJson.Serialize(value), Encoding.UTF8, "application/json");

    internal sealed class ControlledClaude(LiveCodingInputs inputs) : ILiveClaudeCodingRun
    {
        private readonly Dictionary<CodingRole, ClaudeCodingFacts> facts = [];
        private readonly Dictionary<CodingRole, string> runs = [];
        private readonly Dictionary<CodingRole, string> artifacts = [];
        private long ordinal;
        private bool disposed;
        internal LiveCodingInputs Inputs => inputs;
        internal string? Fault { get; init; }
        internal string ImporterAssumption { get; init; } = LiveClaudeCodingRun.InitialImporterAssumption;
        internal int Attempts { get; private set; }
        internal int SourcePosts { get; private set; }
        internal Func<Task>? BeforeDispose { get; set; }
        /// <summary>Awaited while a call is open: after its call frame is recorded and before the tool runs.</summary>
        internal Func<CodingRole, string, Task>? WhileCallOpen { get; init; }
        private readonly HashSet<CodingRole> running = [];
        public bool Prepared { get; private set; }
        public LiveClaudeCodingStatus Status => new(Prepared, Attempts, facts.Count, disposed, Fault is not null && Attempts > 0);
        public ClaudeCodingFacts? Execution(CodingRole role) => facts.GetValueOrDefault(role);
        public Task CreateAsync(CancellationToken ct) => Task.CompletedTask;
        public Task StartRecordingAsync(CancellationToken ct) => Task.CompletedTask;
        public Task PrepareAsync(CancellationToken ct) { Prepared = true; return Task.CompletedTask; }
        internal SceneEvent Start(CodingRole role) => new(0, "synthetic-cli-start-" + role, DateTimeOffset.UtcNow, inputs.Workspace,
            inputs.Scopes[role].Session, HarnessId.ClaudeCode, SceneKind.SessionStarted, Observed.Observed,
            JsonSerializer.SerializeToElement(new { role = role.ToString(), Task = new { id = inputs.TaskId } }));

        /// <summary>The stand-in for the role's process runs from its start until its attempt ends, as the owner's does.</summary>
        public bool ProcessRunning(CodingRole role) { lock (running) return running.Contains(role); }

        public async Task<ClaudeCodingFacts> ExecuteOnceAsync(CodingRole role, string? check, string? artifact, CancellationToken ct)
        {
            lock (running) running.Add(role);
            try { return await RunAsync(role, check, artifact, ct); }
            finally
            {
                lock (running) running.Remove(role);
                inputs.ProcessesChanged?.Invoke();
            }
        }

        private async Task<ClaudeCodingFacts> RunAsync(CodingRole role, string? check, string? artifact, CancellationToken ct)
        {
            Attempts++; runs.Add(role, "standard-cli-" + Guid.NewGuid().ToString("N"));
            await inputs.EventSink(role, Start(role), ct);
            await Native(role, "Read", ct);
            if (role is CodingRole.Importer or CodingRole.Control)
            {
                if (role == CodingRole.Importer) await Tool(role, "list_decisions", new { task = inputs.TaskId }, ct);
                else await Tool(role, "read_decision", new { key = "summary.format" }, ct, notFound: true);
                await Tool(role, "propose_revision", new { key = role == CodingRole.Importer ? "import.checkpoint" : "summary.format",
                    text = role == CodingRole.Importer ? ImporterAssumption : "Export a summary of the imported rows.", evidence = Array.Empty<object>() }, ct);
                await Tool(role, "read_decision", new { key = role == CodingRole.Importer ? "import.checkpoint" : "summary.format" }, ct);
            }
            else
            {
                if (role == CodingRole.Fixer) await Tool(role, "list_decisions", new { task = inputs.TaskId }, ct);
                await Tool(role, "read_decision", new { key = "import.checkpoint" }, ct);
                await Native(role, "Read", ct);
                if (role == CodingRole.Proposer)
                {
                    await Tool(role, "read_evidence", new { check }, ct);
                    await Tool(role, "propose_revision", new { key = "import.checkpoint", text = "Save rows and checkpoints together.", evidence = new[] { new { Check = check } } }, ct);
                }
            }
            if (role != CodingRole.Proposer) await Native(role, "Write", ct);
            var exit = DateTimeOffset.UtcNow;
            if (role != CodingRole.Proposer)
            {
                var bytes = Encoding.UTF8.GetBytes(role == CodingRole.Control ? BaselineRecoveryTests.ControlledExporter
                    : role == CodingRole.Fixer ? FixedSourceRecoveryTests.FixedImporter : BaselineRecoveryTests.ControlledImporter);
                var snapshot = Path.Combine(inputs.ParentDirectory, role + ".cs"); await File.WriteAllBytesAsync(snapshot, bytes, ct);
                var digest = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes)); var id = "synthetic-cli-source-" + role;
                var file = new { id, path = role == CodingRole.Control ? "SummaryExport.cs" : "ImportBatch.cs", digest };
                var payload = role == CodingRole.Fixer ? JsonSerializer.SerializeToElement(new { Artifact = file, SUPERSEDES = artifacts[CodingRole.Importer] })
                    : JsonSerializer.SerializeToElement(new { Artifact = file });
                var value = new SceneEvent(0, "synthetic-cli-file-" + role, DateTimeOffset.UtcNow, inputs.Workspace,
                    inputs.Scopes[role].Session, HarnessId.ClaudeCode, SceneKind.FileWritten, Observed.Observed, payload);
                var receipt = await inputs.EventSink(role, value, ct); SourcePosts++;
                inputs.ConfirmSource(role, new(value, snapshot, digest, id), receipt);
                artifacts.Add(role, id);
            }
            await inputs.EventSink(role, new(0, "synthetic-cli-end-" + role, exit, inputs.Workspace, inputs.Scopes[role].Session,
                HarnessId.ClaudeCode, SceneKind.SessionEnded, Observed.Observed, Fault == "sdk-close"
                    ? JsonSerializer.SerializeToElement(new { origin = "owned-delete-ack" })
                    : JsonSerializer.SerializeToElement(new { origin = "owned-cli-exit", exitCode = 0 })), ct);
            var result = new ClaudeCodingFacts(ClaudeCodingState.Closed, (ClaudeCodingRole)(int)role, StandardCliOutcome.Completed,
                true, true, Fault != "drain", true, true, 1, role == CodingRole.Proposer ? 0 : 1, true, role != CodingRole.Proposer,
                Fault == "bridge" ? null : new(true, true, 0, true, false)) { CliExitObservedAt = Fault == "timestamp" ? null : exit };
            facts.Add(role, result); return result;
        }

        private async Task Tool(CodingRole role, string name, object args, CancellationToken ct, bool notFound = false)
        {
            var call = await NativeStart(role, "mcp__constellate__" + name, ct);
            if (WhileCallOpen is { } open) await open(role, name);
            // The process stops while this call is open: no return, no result and no end are recorded.
            if (Fault == "exit-with-call-open" && name == "read_decision") throw new IOException("The stand-in process stopped with a call open.");
            using var client = Http(inputs, inputs.Scopes[role].Secret);
            await using var transport = new HttpClientTransport(new HttpClientTransportOptions { Endpoint = new Uri(inputs.HostAddress, "mcp") }, client);
            await using var mcp = await McpClient.CreateAsync(transport, cancellationToken: ct);
            var arguments = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(JsonSerializer.Serialize(args))!;
            var result = await mcp.CallToolAsync(name, arguments.ToDictionary(pair => pair.Key, pair => (object?)pair.Value), cancellationToken: ct);
            if (notFound) Assert.True(result.IsError); else Assert.False(result.IsError);
            if (role == CodingRole.Fixer && name == "list_decisions")
            {
                var payload = Assert.Single(result.Content.OfType<TextContentBlock>()).Text;
                var decisions = JsonSerializer.Deserialize<PublicDecision[]>(payload, SceneEventJson.Options);
                Assert.Equal("import.checkpoint", Assert.Single(decisions!).Key);
            }
            if (Fault != "missing-return" || name != "read_decision") await NativeReturn(role, "mcp__constellate__" + name, call, ct);
        }

        private async Task Native(CodingRole role, string name, CancellationToken ct)
        { var call = await NativeStart(role, name, ct); await NativeReturn(role, name, call, ct); }
        private async Task<string> NativeStart(CodingRole role, string name, CancellationToken ct)
        { var id = "synthetic-tool-" + Guid.NewGuid().ToString("N"); await Raw(role, SceneKind.ToolCalled, name, id, ct); return id; }
        private Task NativeReturn(CodingRole role, string name, string call, CancellationToken ct) => Raw(role, SceneKind.ToolReturned, name, call, ct);
        private Task<RecordedEvent> Raw(CodingRole role, SceneKind kind, string name, string call, CancellationToken ct)
        {
            var at = DateTimeOffset.UtcNow; var frame = ++ordinal;
            return inputs.EventSink(role, new(0, "synthetic-cli-raw-" + frame, at, inputs.Workspace, inputs.Scopes[role].Session,
                HarnessId.ClaudeCode, kind, Observed.Observed, JsonSerializer.SerializeToElement(new
                {
                    Cli = new { protocol = "claude-code-stream-json-v1", run = runs[role], ordinal = frame, receivedAt = at,
                        frameDigest = "sha256:" + new string('a', 64), frameBytes = 1, type = kind == SceneKind.ToolCalled ? "assistant" : "user",
                        toolCallId = call, toolName = name, blockIndex = 0 }
                })), ct);
        }
        public async ValueTask DisposeAsync()
        {
            if (BeforeDispose is { } unwind) await unwind().ConfigureAwait(false);
            disposed = true;
        }
    }
}
