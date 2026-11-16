using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Recorder.Ahp;
using ModelContextProtocol.Client;
using Xunit;

namespace Constellate.App.Tests;

public sealed class BaselineProposalTests
{
    [Fact]
    public async Task StartupCannotAdmitAProposerAttemptWithoutARecordedFailedBaseline()
    {
        using var paths = new LiveWorkspaceTests.Paths();
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options, action => action(),
            inputs => new BaselineGenerationTests.BaselineCoding(inputs), TestContext.Current.CancellationToken);
        await Assert.ThrowsAsync<InvalidOperationException>(() => owner.ProposeBaselineRevisionOnceAsync(TestContext.Current.CancellationToken));
        Assert.Equal(BaselineProposalState.NotStarted, owner.BaselineProposalStatus.State);
        Assert.Empty(owner.Controller.Scene.PendingProposals);
    }

    [Fact]
    public async Task OriginalProposerUsesRecordedNonStoryFailureAndStopsAtExactPendingComposerCandidate()
    {
        await using var fixture = await Case.Open();
        var owner = fixture.Owner; var coding = fixture.Coding;
        var task = owner.ProposeBaselineRevisionOnceAsync(TestContext.Current.CancellationToken);
        Assert.Same(task, owner.ProposeBaselineRevisionOnceAsync(TestContext.Current.CancellationToken));
        var status = await task;
        Assert.True(status.State == BaselineProposalState.AwaitingHumanReview, JsonSerializer.Serialize(status) + coding.AttemptError);
        Assert.Equal(1, coding.Attempts);
        Assert.Equal(owner.BaselineRecovery!.Recovery.Measurement.Id, coding.ExpectedCheck);
        Assert.Equal(owner.BaselineImporter!.Source.ArtifactId, coding.ExpectedArtifact);
        Assert.Equal(22, owner.BaselineCheckStatus.RowCount);
        var pending = Assert.Single(owner.Controller.Scene.PendingProposals);
        Assert.Equal(coding.Inputs.Scopes[CodingRole.Proposer].Session, pending.Proposer);
        Assert.Equal(coding.ExpectedCheck, pending.Evidence);
        Assert.Equal(pending.Id, owner.Controller.ComposerCandidate?.Id); Assert.True(owner.Controller.CanCompose);
        Assert.Equal("Save the checkpoint before each row.", owner.Controller.Scene.Rules[owner.Controller.Scene.Heads["import.checkpoint"]].Text);
        Assert.Single(owner.Controller.Scene.Checks);
        Assert.DoesNotContain(owner.Controller.Document.Events, item => item.Payload.TryGetProperty("Interaction", out _));
        Assert.Equal(new[] { "importer", "control" }, coding.Generation.Executions);
        var json = JsonSerializer.Serialize(status);
        foreach (var secret in new[] { fixture.Paths.Root, pending.Id, pending.Text!, coding.ExpectedCheck!, coding.ExpectedArtifact!, coding.Inputs.Scopes[CodingRole.Proposer].Secret })
            Assert.DoesNotContain(secret, json, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(CodingEvidenceReadState.NotReported)]
    [InlineData(CodingEvidenceReadState.AwaitingCompletion)]
    [InlineData(CodingEvidenceReadState.AwaitingProposal)]
    [InlineData(CodingEvidenceReadState.Unavailable)]
    public async Task EveryUnconfirmedNativeEvidenceStateRetainsTheAttemptWithoutAdoptingItsProposal(CodingEvidenceReadState? state)
    {
        await using var fixture = await Case.Open(); fixture.Coding.Proof = state;
        var task = fixture.Owner.ProposeBaselineRevisionOnceAsync(TestContext.Current.CancellationToken);
        Assert.Equal(BaselineProposalState.Unconfirmed, (await task).State);
        Assert.Same(task, fixture.Owner.ProposeBaselineRevisionOnceAsync(TestContext.Current.CancellationToken));
        Assert.Equal(1, fixture.Coding.Attempts);
        Assert.Null(fixture.Coding.AttemptError);
    }

    [Theory]
    [InlineData("http-evidence")]
    [InlineData("wrong-scope")]
    [InlineData("overflow")]
    [InlineData("wrong-key")]
    [InlineData("missing-support")]
    [InlineData("duplicate-proposal")]
    [InlineData("no-decision")]
    [InlineData("foreign-packet")]
    [InlineData("no-source")]
    [InlineData("write-source")]
    [InlineData("unknown-tool")]
    [InlineData("missing-close")]
    [InlineData("late-source")]
    [InlineData("uncertain")]
    [InlineData("throw")]
    public async Task MissingOrContradictoryObservedEvidenceCannotAdoptACandidate(string fault)
    {
        await using var fixture = await Case.Open(); fixture.Coding.Fault = fault;
        var original = fixture.Owner.ProposeBaselineRevisionOnceAsync(TestContext.Current.CancellationToken);
        Assert.Equal(BaselineProposalState.Unconfirmed, (await original).State);
        Assert.Same(original, fixture.Owner.ProposeBaselineRevisionOnceAsync(TestContext.Current.CancellationToken));
        Assert.Equal(1, fixture.Coding.Attempts);
        if (fault != "throw") Assert.Null(fixture.Coding.AttemptError);
        Assert.DoesNotContain(fixture.Owner.Controller.Document.Events, item => item.Payload.TryGetProperty("Interaction", out _));
    }

    [Fact]
    public async Task AnUncertainReturnPreservesTheRealPendingProposalWithoutResendingOrClaimingAdoption()
    {
        await using var fixture = await Case.Open(); fixture.Coding.Fault = "throw-after-proposal";
        var task = fixture.Owner.ProposeBaselineRevisionOnceAsync(TestContext.Current.CancellationToken);
        var status = await task;
        Assert.Equal(BaselineProposalState.Unconfirmed, status.State);
        Assert.Null(status.Proposer); Assert.Null(status.CanonicalConfirmed);
        Assert.True(await fixture.Owner.RefreshAsync(TestContext.Current.CancellationToken));
        Assert.Single(fixture.Owner.Controller.Scene.PendingProposals);
        Assert.Same(task, fixture.Owner.ProposeBaselineRevisionOnceAsync(TestContext.Current.CancellationToken)); Assert.Equal(1, fixture.Coding.Attempts);
    }

    [Fact]
    public async Task PriorCanonicalProposerActivityCannotBeAdoptedAsAnUntouchedOriginalContext()
    {
        await using var fixture = await Case.Open();
        await fixture.Coding.Native("read_source", false, TestContext.Current.CancellationToken);
        Assert.Equal(BaselineProposalState.Unconfirmed, (await fixture.Owner.ProposeBaselineRevisionOnceAsync(TestContext.Current.CancellationToken)).State);
        Assert.Equal(0, fixture.Coding.Attempts);
    }

    [Fact]
    public async Task ChangedRetainedBytesFailBeforeOriginalExecutionAndCannotBeRetriedAfterRepair()
    {
        await using var fixture = await Case.Open();
        var path = fixture.Owner.BaselineControl!.Source.SnapshotPath;
        var bytes = await File.ReadAllBytesAsync(path, TestContext.Current.CancellationToken);
        await File.AppendAllTextAsync(path, "changed", TestContext.Current.CancellationToken);
        var task = fixture.Owner.ProposeBaselineRevisionOnceAsync(TestContext.Current.CancellationToken);
        Assert.Equal(BaselineProposalState.Unconfirmed, (await task).State); Assert.Equal(0, fixture.Coding.Attempts);
        await File.WriteAllBytesAsync(path, bytes, TestContext.Current.CancellationToken);
        Assert.Same(task, fixture.Owner.ProposeBaselineRevisionOnceAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task SourceChangeDuringExecutionCannotBeAdoptedAfterAValidProposal()
    {
        await using var fixture = await Case.Open();
        fixture.Coding.BeforeReturn = ct => File.AppendAllTextAsync(fixture.Owner.BaselineImporter!.Source.SnapshotPath, "changed", ct);
        Assert.Equal(BaselineProposalState.Unconfirmed, (await fixture.Owner.ProposeBaselineRevisionOnceAsync(TestContext.Current.CancellationToken)).State);
        Assert.Equal(1, fixture.Coding.Attempts);
    }

    [Fact]
    public async Task ARealConcurrentComposerSentenceIsKeptAndInvalidatesProposalAdoption()
    {
        await using var fixture = await Case.Open();
        const string words = "controlled exact human composer test sentence";
        fixture.Coding.BeforeReturn = async ct =>
        {
            Assert.True(await fixture.Owner.RefreshAsync(ct));
            fixture.Owner.Controller.Select(Assert.Single(fixture.Owner.Controller.Scene.PendingProposals).Id);
            Assert.True((await fixture.Owner.SendAsync(words, ct)).Saved);
        };
        Assert.Equal(BaselineProposalState.Unconfirmed, (await fixture.Owner.ProposeBaselineRevisionOnceAsync(TestContext.Current.CancellationToken)).State);
        Assert.Null(fixture.Coding.AttemptError);
        Assert.Equal(words, Assert.Single(fixture.Owner.Controller.Scene.Words.Values).Text);
        Assert.Equal(words, fixture.Owner.Controller.Scene.Rules[fixture.Owner.Controller.Scene.Heads["import.checkpoint"]].Text);
        Assert.Equal(1, fixture.Coding.Attempts);
    }

    [Theory]
    [InlineData("passing-check")]
    [InlineData("already-started")]
    public async Task InvalidAdmissionDoesNotReserveOrSendAnAttempt(string mode)
    {
        await using var fixture = await Case.Open(passed: mode == "passing-check");
        if (mode == "already-started") fixture.Coding.ProposerExecution = new(CodingExecutionState.Unconfirmed, false, false, false, false, false, false, false, false, true);
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Owner.ProposeBaselineRevisionOnceAsync(TestContext.Current.CancellationToken));
        Assert.Equal(BaselineProposalState.NotStarted, fixture.Owner.BaselineProposalStatus.State); Assert.Equal(0, fixture.Coding.Attempts);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("old-only")]
    [InlineData("unavailable")]
    [InlineData("overflow")]
    [InlineData("workspace")]
    [InlineData("session")]
    [InlineData("requested-check")]
    [InlineData("returned-check")]
    [InlineData("artifact")]
    [InlineData("verdict")]
    [InlineData("contradiction")]
    public void HostSnapshotJoinRejectsMissingConflictingOrUncoveredFacts(string mode)
    {
        var valid = new EvidenceReadObservation(1, "workspace", "proposer", "check", "check", "artifact", false, DateTimeOffset.UtcNow);
        var before = new EvidenceReadSnapshot(true, false, []);
        var changed = mode switch
        {
            "workspace" => valid with { Workspace = "foreign" }, "session" => valid with { Session = "foreign" },
            "requested-check" => valid with { RequestedCheckId = "foreign" }, "returned-check" => valid with { ReturnedCheckId = "foreign" },
            "artifact" => valid with { ArtifactId = "foreign" }, "verdict" => valid with { Passed = true }, _ => valid
        };
        var after = new EvidenceReadSnapshot(mode != "unavailable", mode == "overflow", mode == "missing" ? [] : [changed]);
        if (mode == "old-only") before = after;
        if (mode == "contradiction") after = after with { Items = [valid, valid with { Ordinal = 2, ArtifactId = "foreign" }] };
        Assert.Throws<InvalidDataException>(() => BaselineProposalEvidence.RequireHostReads(before, after, "workspace", "proposer", "check", "artifact"));
    }

    [Fact]
    public async Task CancellationAndCloseRetainTheOriginalAttemptAndKeepHttpAliveUntilItsDrain()
    {
        await using var fixture = await Case.Open();
        fixture.Coding.Hold = true;
        using var cancellation = new CancellationTokenSource();
        var task = fixture.Owner.ProposeBaselineRevisionOnceAsync(cancellation.Token);
        await fixture.Coding.Entered.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        cancellation.Cancel();
        var close = fixture.Owner.DisposeAsync().AsTask();
        try
        {
            await fixture.Coding.Closing.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            Assert.False(close.IsCompleted); Assert.False(task.IsCompleted);
            Assert.Same(close, fixture.Owner.DisposeAsync().AsTask());
            Assert.Same(task, fixture.Owner.ProposeBaselineRevisionOnceAsync(TestContext.Current.CancellationToken));
        }
        finally { fixture.Coding.Release.TrySetResult(); }
        await close.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        Assert.Equal(BaselineProposalState.Closed, (await task).State);
        Assert.True(fixture.Coding.DrainHttpConfirmed); Assert.Equal(1, fixture.Coding.Attempts); Assert.Equal(1, fixture.Coding.Generation.Closes);
    }

    internal sealed class Case : IAsyncDisposable
    {
        internal LiveWorkspaceTests.Paths Paths { get; } = new();
        internal LiveWorkspaceSession Owner { get; private set; } = null!;
        internal ProposerCoding Coding { get; private set; } = null!;
        internal static async Task<Case> Open(bool passed = false, Action<Action>? dispatch = null)
        {
            var fixture = new Case();
            try
            {
                fixture.Owner = await LiveWorkspaceSession.OpenAsync(fixture.Paths.Options, dispatch ?? (action => action()),
                    inputs => fixture.Coding = new(inputs), TestContext.Current.CancellationToken);
                Assert.Equal(BaselineGenerationState.AwaitingSourceInspection, (await fixture.Owner.GenerateBaselineOnceAsync(TestContext.Current.CancellationToken)).State);
                var inspection = await fixture.Owner.GetBaselineInspectionAsync(TestContext.Current.CancellationToken);
                Assert.Equal(BaselineCheckState.Recorded, (await fixture.Owner.RunBaselineCheckAfterInspectionOnceAsync(inspection,
                    async (importer, control, directory, _, ct) =>
                    {
                        var result = await BaselineRecoveryTests.ControlledResult(importer, control, directory, ct);
                        return passed ? result with { Recovery = result.Recovery with { Measurement = result.Recovery.Measurement with { Passed = true, RowCount = 24, Missing = [] } } } : result;
                    }, TestContext.Current.CancellationToken)).State);
                return fixture;
            }
            catch { await fixture.DisposeAsync(); throw; }
        }
        public async ValueTask DisposeAsync() { try { if (Owner is not null) await Owner.DisposeAsync(); } finally { Paths.Dispose(); } }
    }

    internal sealed class ProposerCoding(LiveCodingInputs inputs, string? importerSource = null, string? controlSource = null) : ILiveCodingRun
    {
        internal LiveCodingInputs Inputs { get; } = inputs;
        internal BaselineGenerationTests.BaselineCoding Generation { get; } = new(inputs) { ImporterSource = importerSource, ControlSource = controlSource };
        internal string? Fault { get; set; }
        internal CodingEvidenceReadState? Proof { get; set; } = CodingEvidenceReadState.ConfirmedBeforeProposal;
        internal Func<CancellationToken, Task>? BeforeReturn { get; set; }
        internal bool Hold { get; set; }
        internal TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource Closing { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal bool DrainHttpConfirmed { get; private set; }
        internal int Attempts { get; private set; }
        internal string? ExpectedCheck { get; private set; }
        internal string? ExpectedArtifact { get; private set; }
        internal Exception? AttemptError { get; private set; }
        public CodingExecutionFacts? ProposerExecution { get; set; }
        internal Func<CancellationToken, Task<CodingExecutionFacts>>? Fixer { get; set; }
        public CodingExecutionFacts? FixerExecution { get; set; }
        public async Task<CodingExecutionFacts> ExecuteFixerOnceAsync(CancellationToken ct) => FixerExecution = await (Fixer?.Invoke(ct) ?? throw new NotSupportedException());
        public CodingExecutionFacts? ImporterExecution => Generation.ImporterExecution;
        public CodingExecutionFacts? ControlExecution => Generation.ControlExecution;
        public bool Prepared => Generation.Prepared;
        public CodingRunStatus Status => Generation.Status;
        public CodingRecordingStatus RecordingStatus => Generation.RecordingStatus;
        public Task CreateAsync(CancellationToken ct) => Generation.CreateAsync(ct);
        public Task StartRecordingAsync(CancellationToken ct) => Generation.StartRecordingAsync(ct);
        public Task PrepareAsync(CancellationToken ct) => Generation.PrepareAsync(ct);
        public Task<CodingExecutionFacts> ExecuteImporterOnceAsync(CancellationToken ct) => Generation.ExecuteImporterOnceAsync(ct);
        public Task<CodingExecutionFacts> ExecuteControlOnceAsync(CancellationToken ct) => Generation.ExecuteControlOnceAsync(ct);
        public async Task<CodingExecutionFacts> ExecuteProposerOnceAsync(string check, string artifact, CancellationToken ct)
        {
            try { return await AttemptAsync(check, artifact, ct); }
            catch (Exception error) { AttemptError = error; throw; }
        }
        private async Task<CodingExecutionFacts> AttemptAsync(string check, string artifact, CancellationToken ct)
        {
            Attempts++; ExpectedCheck = check; ExpectedArtifact = artifact; Entered.TrySetResult();
            if (Hold)
            {
                await Release.Task;
                using var http = Http(CodingRole.Proposer);
                using var response = await http.PostAsJsonAsync("tools/list_decisions", new { task = Inputs.TaskId }, TestContext.Current.CancellationToken);
                DrainHttpConfirmed = response.IsSuccessStatusCode;
                ct.ThrowIfCancellationRequested();
            }
            if (Fault == "throw") throw new IOException("private provider message");
            using var client = Http(Fault == "wrong-scope" ? CodingRole.Control : CodingRole.Proposer);
            await using var transport = new HttpClientTransport(new HttpClientTransportOptions { Endpoint = new Uri(Inputs.HostAddress, "mcp") }, client);
            await using var mcp = await McpClient.CreateAsync(transport, cancellationToken: ct);
            async Task Call(string name, object args)
            {
                await Native(name, true, ct);
                var arguments = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(JsonSerializer.Serialize(args))!;
                var result = await mcp.CallToolAsync(name, arguments.ToDictionary(pair => pair.Key, pair => (object?)pair.Value), cancellationToken: ct);
                if (name == "propose_revision" && Fault == "missing-support") { Assert.True(result.IsError); return; }
                Assert.False(result.IsError, JsonSerializer.Serialize(result));
            }
            if (Fault != "no-decision") await Call("read_decision", new { key = Fault == "foreign-packet" ? "summary.format" : "import.checkpoint" });
            if (Fault == "http-evidence")
            {
                await Native("read_evidence", true, ct);
                using var response = await client.PostAsJsonAsync("tools/read_evidence", new { check }, ct); response.EnsureSuccessStatusCode();
            }
            else for (var index = 0; index < (Fault == "overflow" ? 129 : 1); index++) await Call("read_evidence", new { check });
            if (Fault != "no-source") await Native("read_source", false, ct);
            if (Fault == "write-source") await Native("write_source", false, ct);
            if (Fault == "unknown-tool") await Native("shell", false, ct);
            for (var index = 0; index < (Fault == "duplicate-proposal" ? 2 : 1); index++)
                await Call("propose_revision", new { key = Fault == "wrong-key" ? "summary.format" : "import.checkpoint",
                    text = "controlled proposed explanation", evidence = Fault == "missing-support" ? Array.Empty<object>() : [new { Check = check }] });
            if (Fault == "late-source") await Native("read_source", false, ct);
            if (BeforeReturn is not null) await BeforeReturn(ct);
            if (Fault != "missing-close")
            {
                await Inputs.EventSink(CodingRole.Proposer, new(0, "controlled-proposer-close", DateTimeOffset.UtcNow, Inputs.Workspace,
                    Inputs.Scopes[CodingRole.Proposer].Session, HarnessId.Copilot, SceneKind.SessionEnded, Observed.Observed,
                    JsonSerializer.SerializeToElement(new { origin = "owned-delete-ack" })), ct);
                Generation.ClosedRoles.Add(CodingRole.Proposer);
            }
            if (Fault == "throw-after-proposal") throw new IOException("controlled lost original execution result");
            return ProposerExecution = new(CodingExecutionState.Closed, true, true, true, true, false, true, true, true, Fault == "uncertain") { EvidenceRead = Proof };
        }
        private HttpClient Http(CodingRole role)
        {
            var client = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = false }) { BaseAddress = Inputs.HostAddress };
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Inputs.Scopes[role].Secret); return client;
        }
        internal async Task Native(string tool, bool mind, CancellationToken ct)
        {
            var scope = Inputs.Scopes[CodingRole.Proposer];
            await Inputs.EventSink(CodingRole.Proposer, new(0, "proposer-native:" + Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow,
                Inputs.Workspace, scope.Session, HarnessId.Copilot, SceneKind.ToolCalled, Observed.Observed,
                JsonSerializer.SerializeToElement(new { Native = new { eventId = Guid.NewGuid(), nativeSessionId = "controlled-proposer",
                    kind = "tool.execution_start", toolName = tool, mcpServerName = mind ? "constellate-private-mind" : null, mcpToolName = mind ? tool : null } })), ct);
        }
        public async ValueTask DisposeAsync() { Closing.TrySetResult(); await Generation.DisposeAsync(); }
    }
}
