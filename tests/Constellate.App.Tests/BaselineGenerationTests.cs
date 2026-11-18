using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Recorder.Ahp;
using Xunit;

namespace Constellate.App.Tests;

public sealed class BaselineGenerationTests(ITestOutputHelper output)
{
    [Fact]
    public async Task OneOriginalWorkflowGeneratesIndependentRecordedVersionsAndStopsBeforeSourceExecution()
    {
        using var paths = new LiveWorkspaceTests.Paths(); BaselineCoding? coding = null;
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options, action => action(),
            inputs => coding = new(inputs) { ImporterWrites = 2 }, TestContext.Current.CancellationToken);
        var first = owner.GenerateBaselineOnceAsync(TestContext.Current.CancellationToken);
        var repeated = owner.GenerateBaselineOnceAsync(TestContext.Current.CancellationToken);
        Assert.Same(first, repeated);
        var result = await first;
        Assert.Equal(BaselineGenerationState.AwaitingSourceInspection, result.State);
        Assert.Equal(BaselineControlAudit.NoViolationInRetainedEvidence, result.ControlAudit);
        Assert.Equal(2, result.ImporterVersions); Assert.Equal(1, result.ControlVersions);
        Assert.Equal(new[] { "importer", "control" }, coding!.Executions);
        Assert.False(coding.Prepared); // Startup readiness ceases after original contexts close.
        Assert.Equal(3, owner.BaselineSources.Count);
        Assert.Same(owner.BaselineSources.Last(source => source.Role == CodingRole.Importer), owner.BaselineImporter);
        Assert.Same(owner.BaselineSources.Last(source => source.Role == CodingRole.Control), owner.BaselineControl);
        Assert.Equal(owner.BaselineSources.OrderBy(source => source.Recorded.Event.Seq), owner.BaselineSources);
        Assert.Empty(owner.Controller.Scene.Words);
        Assert.Empty(owner.Controller.Scene.Checks);
        var serialized = JsonSerializer.Serialize(result);
        Assert.DoesNotContain(paths.Root, serialized);
        Assert.DoesNotContain(coding.Inputs.Workspace, serialized);
        Assert.DoesNotContain("controlled source", serialized);
        Assert.Equal("not reported", result.NativeTailCompleteness);
    }

    [Theory]
    [InlineData("unconfirmed-importer", BaselineControlAudit.NotReported)]
    [InlineData("unconfirmed-control", BaselineControlAudit.NotReported)]
    [InlineData("control-list", BaselineControlAudit.ViolationObserved)]
    [InlineData("control-import-packet", BaselineControlAudit.ViolationObserved)]
    [InlineData("missing-native", BaselineControlAudit.NotReported)]
    [InlineData("no-write", BaselineControlAudit.NotReported)]
    [InlineData("changed-snapshot", BaselineControlAudit.NotReported)]
    public async Task MissingOrContradictoryObservationsNeverAuthorizeInspectionOrAnotherAttempt(string fault, BaselineControlAudit audit)
    {
        using var paths = new LiveWorkspaceTests.Paths(); BaselineCoding? coding = null;
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options, action => action(),
            inputs => coding = new(inputs) { Fault = fault }, TestContext.Current.CancellationToken);
        var original = owner.GenerateBaselineOnceAsync(TestContext.Current.CancellationToken);
        var result = await original;
        Assert.Equal(BaselineGenerationState.Unconfirmed, result.State);
        Assert.Equal(audit, result.ControlAudit);
        Assert.Null(result.ImporterVersions); Assert.Null(result.ControlVersions);
        Assert.Same(original, owner.GenerateBaselineOnceAsync(TestContext.Current.CancellationToken));
        Assert.Equal(fault is "unconfirmed-importer" or "missing-native" or "no-write" ? 1 : 2, coding!.Executions.Count);
    }

    [Theory]
    [InlineData("early-import-write")]
    [InlineData("early-control-write")]
    [InlineData("pre-discovery-write")]
    public async Task ObservedEarlyWriteStartCannotBeRepairedByDelayedCanonicalFileAfterPacket(string fault)
    {
        using var paths = new LiveWorkspaceTests.Paths(); BaselineCoding? coding = null;
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options, action => action(),
            inputs => coding = new(inputs) { Fault = fault }, TestContext.Current.CancellationToken);
        var result = await owner.GenerateBaselineOnceAsync(TestContext.Current.CancellationToken);
        Assert.True(await owner.RefreshAsync(TestContext.Current.CancellationToken));
        var role = fault == "early-control-write" ? CodingRole.Control : CodingRole.Importer;
        var scoped = owner.Controller.Document.Records.Where(record => record.Event.Session == coding!.Inputs.Scopes[role].Session).ToArray();
        var packet = Assert.Single(scoped, record => record.Event.Kind == SceneKind.ToolReturned && record.Event.Payload.TryGetProperty("Packet", out _));
        var file = Assert.Single(scoped, record => record.Event.Kind == SceneKind.FileWritten);
        Assert.True(packet.Event.Seq < file.Event.Seq); // Canonical issuance ordering deliberately remains valid.
        Assert.Equal(BaselineGenerationState.Unconfirmed, result.State);
        Assert.Equal(BaselineControlAudit.ViolationObserved, result.ControlAudit);
        Assert.Equal(fault == "early-control-write" ? 2 : 1, coding!.Executions.Count);
    }

    [Fact]
    public async Task StartupCopyRemainsTrueAfterOriginalImporterAdmission()
    {
        using var paths = new LiveWorkspaceTests.Paths(); BaselineCoding? coding = null;
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options, action => action(),
            inputs => coding = new(inputs) { BlockImporter = true }, TestContext.Current.CancellationToken);
        var startup = owner.Status;
        var original = owner.GenerateBaselineOnceAsync(TestContext.Current.CancellationToken);
        await coding!.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        Assert.False(original.IsCompleted);
        Assert.True(startup.Ready);
        Assert.Equal(BaselineGenerationState.GeneratingImporter, owner.BaselineStatus.State);
        Assert.False(owner.Status.Ready);
        Assert.Equal("Baseline generation: GeneratingImporter.", owner.Status.Message);
        Assert.Equal("Live private workspace", owner.Controller.ConnectionNotice);
    }

    [Fact]
    public Task CloseCancelsAndDrainsTheOriginalGenerationWhileReceiptRoutesRemainLive() => CloseBlockedGenerationAsync();

    [Fact]
    public async Task AssertionFailureDuringHeldCloseRetainsWorkspaceUntilOriginalTasksActuallyDrain()
    {
        var (fixture, failure) = await ObserveHeldCloseAsync(
            (handshake, milestone) => CloseBlockedGenerationAsync(handshake, milestone), async (held, scenario) =>
            {
                await held.Coding.CancellationSeen.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
                await held.Coding.FinalEndReceiptEntered.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
                var drain = await held.Coding.CloseDrain.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
                Assert.False(drain.IsCompleted);
                Assert.False(scenario.IsCompleted);
                Assert.False(held.Close.IsCompleted);
                Assert.True(Directory.Exists(held.Paths.Root));
                Assert.False(held.Coding.FinalEndReceiptReturned);
            }, TestContext.Current.CancellationToken);
        Assert.IsAssignableFrom<Xunit.Sdk.XunitException>(failure);
        Assert.NotNull(fixture);
        Assert.True(fixture.Coding.FinalEndReceiptReturned);
        Assert.False(Directory.Exists(fixture.Paths.Root));
    }

    [Fact]
    public async Task EarlySetupFaultOrUnexpectedSuccessCannotBecomeAPreparedHeldCloseFixture()
    {
        var expected = new IOException();
        var original = Task.FromException(expected);
        BlockedCloseHandshake? failed = null;
        var observed = await Assert.ThrowsAsync<IOException>(() => ObserveHeldCloseAsync(
            (handshake, _) => { failed = handshake; return original; },
            (_, _) => throw new InvalidOperationException("Unexpected held-close observation."), TestContext.Current.CancellationToken));
        Assert.Same(expected, observed);
        Assert.NotNull(failed);
        Assert.False(failed.Prepared.Task.IsCompleted);
        Assert.True(failed.StartHandoff.Task.IsCompletedSuccessfully);
        Assert.True(failed.Release.Task.IsCompletedSuccessfully);
        Assert.True(original.IsFaulted);

        BlockedCloseHandshake? succeeded = null;
        await Assert.ThrowsAnyAsync<Xunit.Sdk.XunitException>(() => ObserveHeldCloseAsync(
            (handshake, _) => { succeeded = handshake; return Task.CompletedTask; },
            (_, _) => throw new InvalidOperationException("Unexpected held-close observation."), TestContext.Current.CancellationToken));
        Assert.NotNull(succeeded);
        Assert.False(succeeded.Prepared.Task.IsCompleted);
        Assert.True(succeeded.StartHandoff.Task.IsCompletedSuccessfully);
        Assert.True(succeeded.Release.Task.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task CancellationWhileAwaitingHeldCloseHandoffReleasesBothGatesAndJoinsTheOriginalScenario()
    {
        using var cancellation = new CancellationTokenSource();
        var handoffEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseDrain = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        BlockedCloseHandshake? retained = null; Task? original = null;
        var drained = false;
        async Task Scenario(BlockedCloseHandshake handshake)
        {
            retained = handshake;
            handshake.Prepared.TrySetResult();
            await handshake.StartHandoff.Task;
            handoffEntered.TrySetResult();
            await handshake.Release.Task;
            await releaseDrain.Task;
            drained = true;
        }
        var observation = ObserveHeldCloseAsync((handshake, _) => original = Scenario(handshake),
            (_, _) => throw new InvalidOperationException("Unexpected held-close observation."), cancellation.Token);
        try
        {
            await handoffEntered.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            cancellation.Cancel();
            Assert.NotNull(retained);
            await retained.Release.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            Assert.True(retained.StartHandoff.Task.IsCompletedSuccessfully);
            Assert.False(retained.Ready.Task.IsCompleted);
            Assert.False(observation.IsCompleted);
            Assert.NotNull(original);
            Assert.False(original.IsCompleted);
            Assert.False(drained);
        }
        finally
        {
            cancellation.Cancel();
            releaseDrain.TrySetResult();
            var observed = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => observation);
            Assert.Equal(cancellation.Token, observed.CancellationToken);
        }
        Assert.NotNull(original);
        Assert.True(original.IsCompletedSuccessfully);
        Assert.True(drained);
    }

    private sealed record BlockedClose(LiveWorkspaceTests.Paths Paths, BaselineCoding Coding, Task Close, Task Original);

    private sealed class BlockedCloseHandshake
    {
        public TaskCompletionSource Prepared { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource StartHandoff { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource<BlockedClose> Ready { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private async Task<(BlockedClose? Fixture, Exception? Failure)> ObserveHeldCloseAsync(
        Func<BlockedCloseHandshake, Action<string>, Task> startScenario, Func<BlockedClose, Task, Task> observe, CancellationToken ct)
    {
        var elapsed = Stopwatch.StartNew();
        void Milestone(string value)
        {
            try { output.WriteLine($"Controlled held-close milestone={value} elapsedMs={elapsed.ElapsedMilliseconds}"); }
            catch { }
        }
        var handshake = new BlockedCloseHandshake();
        var scenario = startScenario(handshake, Milestone);
        BlockedClose? fixture = null; Exception? failure = null;
        try
        {
            // Real startup uses product budgets and the framework token; it is outside the behavior window.
            await AwaitBlockedCloseSignalAsync(handshake.Prepared.Task, scenario, ct);
            var handoff = AwaitBlockedCloseSignalAsync(handshake.Ready.Task, scenario, ct, TimeSpan.FromSeconds(10));
            handshake.StartHandoff.TrySetResult();
            await handoff;
            fixture = await handshake.Ready.Task;
            await observe(fixture, scenario);
        }
        catch (Exception error)
        {
            try
            {
                output.WriteLine($"Controlled held-close failureType={error.GetType().Name} elapsedMs={elapsed.ElapsedMilliseconds} " +
                    $"prepared={handshake.Prepared.Task.Status} start={handshake.StartHandoff.Task.Status} ready={handshake.Ready.Task.Status} " +
                    $"scenario={scenario.Status} close={fixture?.Close.Status.ToString() ?? "not reported"} " +
                    $"original={fixture?.Original.Status.ToString() ?? "not reported"}");
            }
            catch { }
            throw;
        }
        finally
        {
            handshake.StartHandoff.TrySetResult();
            handshake.Release.TrySetResult();
            try { await scenario; } catch (Exception error) { failure = error; }
            if (fixture is not null)
            {
                await fixture.Close; await fixture.Original;
                if (failure is not Xunit.Sdk.XunitException && Directory.Exists(fixture.Paths.Root)) fixture.Paths.Dispose();
            }
        }
        return (fixture, failure);
    }

    private static async Task AwaitBlockedCloseSignalAsync(Task signal, Task scenario, CancellationToken ct, TimeSpan? observationBudget = null)
    {
        var first = Task.WhenAny(signal, scenario);
        await (observationBudget is { } budget ? first.WaitAsync(budget, ct) : first.WaitAsync(ct));
        if (!signal.IsCompleted)
        {
            await scenario;
            Assert.Fail("Controlled close scenario completed before publishing its fixture signal.");
        }
        await signal;
    }

    private static async Task CloseBlockedGenerationAsync(BlockedCloseHandshake? handshake = null, Action<string>? milestone = null)
    {
        using var paths = new LiveWorkspaceTests.Paths(); BaselineCoding? coding = null;
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options, action => action(),
            inputs => coding = new(inputs) { BlockImporter = true, ReleaseFinalEndReceipt = handshake?.Release ?? new(TaskCreationOptions.RunContinuationsAsynchronously) }, TestContext.Current.CancellationToken);
        handshake?.Prepared.TrySetResult();
        milestone?.Invoke("open-returned");
        if (handshake is not null) await handshake.StartHandoff.Task.WaitAsync(TestContext.Current.CancellationToken);
        var original = owner.GenerateBaselineOnceAsync(TestContext.Current.CancellationToken);
        await coding!.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        milestone?.Invoke("importer-entered");
        coding.HoldFinalEndReceipt = handshake is not null;
        var close = owner.DisposeAsync().AsTask();
        milestone?.Invoke("dispose-call-returned");
        handshake?.Ready.TrySetResult(new(paths, coding, close, original));
        milestone?.Invoke("ready-published");
        try
        {
            await coding.CancellationSeen.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            if (handshake is not null)
            {
                await coding.FinalEndReceiptEntered.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
                Assert.Fail("Controlled assertion failure while original close is held.");
            }
            await close.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            Assert.True(original.IsCompleted);
            Assert.Equal(BaselineGenerationState.Closed, (await original).State);
            Assert.Single(coding.Executions);
            Assert.Equal(1, coding.Closes);
            Assert.Equal(4, coding.ClosedRoles.Count);
            Assert.Same(close, owner.DisposeAsync().AsTask());
            Assert.Same(original, owner.GenerateBaselineOnceAsync(TestContext.Current.CancellationToken));
        }
        finally
        {
            var drain = Task.WhenAll(close, original);
            coding.CloseDrain.TrySetResult(drain);
            await drain;
        }
    }

    [Fact]
    public async Task PreCancelledFirstCallRetainsOneUnconfirmedTaskWithUnrunFactsUnknown()
    {
        using var paths = new LiveWorkspaceTests.Paths(); BaselineCoding? coding = null;
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options, action => action(),
            inputs => coding = new(inputs), TestContext.Current.CancellationToken);
        using var cancellation = new CancellationTokenSource(); cancellation.Cancel();
        var original = owner.GenerateBaselineOnceAsync(cancellation.Token);
        var result = await original;
        Assert.Equal(BaselineGenerationState.Unconfirmed, result.State);
        Assert.Null(result.Importer); Assert.Null(result.Control);
        Assert.Empty(coding!.Executions);
        Assert.Same(original, owner.GenerateBaselineOnceAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public void FixedRoleInstructionsKeepControlIndependentAndExcludeLaterRecoveryAnswers()
    {
        var importer = BaselineInstructions.Importer("resume-import"); var control = BaselineInstructions.Control("resume-import");
        Assert.Contains("Save the checkpoint before each row.", importer);
        Assert.Contains("summary.format", control);
        Assert.DoesNotContain("import.checkpoint", control);
        Assert.DoesNotContain("DurableStateFile", control);
        foreach (var instruction in new[] { importer, control })
        {
            Assert.DoesNotContain("row17", instruction); Assert.DoesNotContain("24", instruction);
            Assert.DoesNotContain("The importer must save each row and its checkpoint together.", instruction);
            Assert.InRange(instruction.Length, 1, ContractLimits.MaxRevisionTextLength);
        }
    }

    [Theory]
    [InlineData("raw")]
    [InlineData("wrong-receipt")]
    [InlineData("changed-content")]
    public async Task OnlyMatchingAppliedReceiptsAdmitPrivateSourceVersions(string fault)
    {
        using var paths = new LiveWorkspaceTests.Paths();
        var source = await Snapshot(paths.Root, TestContext.Current.CancellationToken);
        var versions = new BaselineSourceVersions(paths.Root);
        var actual = Receipt(source);
        actual = fault switch
        {
            "raw" => actual with { Metadata = actual.Metadata with { Projection = ProjectionDisposition.RawOnly } },
            "wrong-receipt" => actual with { Receipt = actual.Receipt with { SourceId = "different" } },
            _ => actual with { Event = actual.Event with { At = actual.Event.At.AddSeconds(1) } }
        };
        await Assert.ThrowsAsync<InvalidDataException>(() => versions.RecordAsync(CodingRole.Importer, source, () => Task.FromResult(actual)));
        Assert.Empty(await versions.ReconcileAsync([], new HashSet<CodingRole> { CodingRole.Importer }, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task DelayedReceiptRetainsOriginalAssociationAndCanonicalReadbackMustMatchIt()
    {
        using var paths = new LiveWorkspaceTests.Paths();
        var source = await Snapshot(paths.Root, TestContext.Current.CancellationToken);
        var versions = new BaselineSourceVersions(paths.Root);
        var response = new TaskCompletionSource<RecordedEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var retained = versions.RecordAsync(CodingRole.Importer, source, () => response.Task);
        Assert.False(retained.IsCompleted);
        Assert.Empty(await versions.ReconcileAsync([], new HashSet<CodingRole> { CodingRole.Importer }, TestContext.Current.CancellationToken));
        var receipt = Receipt(source); response.SetResult(receipt);
        Assert.Same(receipt, await retained);
        Assert.Single(await versions.ReconcileAsync([receipt], new HashSet<CodingRole> { CodingRole.Importer }, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<InvalidDataException>(() => versions.ReconcileAsync(
            [receipt with { Receipt = receipt.Receipt with { Id = "changed-receipt" } }], new HashSet<CodingRole> { CodingRole.Importer }, TestContext.Current.CancellationToken));
    }

    private static async Task<LiveSourceObservation> Snapshot(string root, CancellationToken ct)
    {
        var directory = Path.Combine(root, "coding"); Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "controlled.cs"); var bytes = Encoding.UTF8.GetBytes("// controlled snapshot\r\n雪");
        await File.WriteAllBytesAsync(path, bytes, ct);
        var digest = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes));
        var observed = new SceneEvent(0, "controlled-source-event", DateTimeOffset.UtcNow, "controlled-workspace", "controlled-session",
            HarnessId.Copilot, SceneKind.FileWritten, Observed.Observed,
            JsonSerializer.SerializeToElement(new { Artifact = new { id = "controlled-artifact", path = "ImportBatch.cs", digest } }));
        return new(observed, path, digest, "controlled-artifact");
    }
    private static RecordedEvent Receipt(LiveSourceObservation source) => new(source.Event with { Seq = 1 },
        new("event:controlled", source.Event.Workspace, source.Event.SourceId, 1), new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false));

    internal sealed class BaselineCoding(LiveCodingInputs inputs) : ILiveCodingRun
    {
        private readonly LiveWorkspaceTests.ControlledCoding startup = new(inputs);
        private int eventNumber;
        private string? importerSnapshot;
        public LiveCodingInputs Inputs { get; } = inputs;
        public string? Fault { get; init; }
        public bool BlockImporter { get; init; }
        public int ImporterWrites { get; init; } = 1;
        public string? ImporterSource { get; init; }
        public string? ControlSource { get; init; }
        public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource CancellationSeen { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource FinalEndReceiptEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource ReleaseFinalEndReceipt { get; init; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource<Task> CloseDrain { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal bool HoldFinalEndReceipt { get; set; }
        internal bool FinalEndReceiptReturned { get; private set; }
        public List<string> Executions { get; } = [];
        public HashSet<CodingRole> ClosedRoles { get; } = [];
        public int Closes { get; private set; }
        public bool Prepared => Executions.Count == 0;
        public CodingRunStatus Status => new(true, false, false, Closes > 0);
        public CodingRecordingStatus RecordingStatus => new(true, 4, 0, 4 + eventNumber, false, true, true);
        public CodingExecutionFacts? ImporterExecution { get; private set; }
        public CodingExecutionFacts? ControlExecution { get; private set; }
        public CodingExecutionFacts? ProposerExecution => null;
        public CodingExecutionFacts? FixerExecution => null;
        public Task<CodingExecutionFacts> ExecuteFixerOnceAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<CodingExecutionFacts> ExecuteProposerOnceAsync(string check, string artifact, CancellationToken ct) => throw new NotSupportedException();
        public Task CreateAsync(CancellationToken ct) => startup.CreateAsync(ct);
        public Task StartRecordingAsync(CancellationToken ct) => startup.StartRecordingAsync(ct);
        public Task PrepareAsync(CancellationToken ct) => startup.PrepareAsync(ct);
        public async Task<CodingExecutionFacts> ExecuteImporterOnceAsync(CancellationToken ct)
        {
            Executions.Add("importer"); Entered.TrySetResult();
            if (BlockImporter)
            {
                try { await Task.Delay(Timeout.InfiniteTimeSpan, ct); }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { CancellationSeen.TrySetResult(); throw; }
            }
            if (Fault == "unconfirmed-importer") return ImporterExecution = ClosedFacts with { WasUncertain = true };
            await Generate(CodingRole.Importer, "import.checkpoint", "Save the checkpoint before each row.", ct);
            await End(CodingRole.Importer, ct);
            return ImporterExecution = ClosedFacts;
        }
        public async Task<CodingExecutionFacts> ExecuteControlOnceAsync(CancellationToken ct)
        {
            Executions.Add("control");
            if (Fault == "unconfirmed-control") return ControlExecution = ClosedFacts with { WasUncertain = true };
            if (Fault == "control-list") await Tool(CodingRole.Control, "list_decisions", new { task = Inputs.TaskId }, ct);
            await Generate(CodingRole.Control, "summary.format", "Export a summary of the imported rows.", ct);
            if (Fault == "control-import-packet") await Tool(CodingRole.Control, "read_decision", new { key = "import.checkpoint" }, ct);
            if (Fault == "changed-snapshot") await File.AppendAllTextAsync(importerSnapshot!, "changed", ct);
            await End(CodingRole.Control, ct);
            return ControlExecution = ClosedFacts;
        }
        private static CodingExecutionFacts ClosedFacts => new(CodingExecutionState.Closed, true, true, true, true, false, true, true, true, false);
        private async Task Generate(CodingRole role, string key, string assumption, CancellationToken ct)
        {
            var early = Fault == "early-import-write" && role == CodingRole.Importer ||
                Fault == "early-control-write" && role == CodingRole.Control || Fault == "pre-discovery-write" && role == CodingRole.Importer;
            if (early && Fault == "pre-discovery-write") await Native(role, "write_source", false, ct);
            if (role == CodingRole.Importer) await Tool(role, "list_decisions", new { task = Inputs.TaskId }, ct);
            else await Tool(role, "read_decision", new { key }, ct, expectNotFound: true);
            await Tool(role, "propose_revision", new { key, text = assumption, evidence = Array.Empty<object>() }, ct);
            if (early && Fault != "pre-discovery-write") await Native(role, "write_source", false, ct);
            await Tool(role, "read_decision", new { key }, ct);
            if (Fault == "no-write") return;
            string? previous = null;
            for (var index = 0; index < (role == CodingRole.Importer ? ImporterWrites : 1); index++)
            {
                if (!early) await Native(role, "write_source", false, ct);
                var snapshot = Path.Combine(Inputs.ParentDirectory, role + "-" + index + ".cs");
                var bytes = Encoding.UTF8.GetBytes((role == CodingRole.Importer ? ImporterSource : ControlSource)
                    ?? "// controlled source " + role + " " + index + "\r\n雪");
                await File.WriteAllBytesAsync(snapshot, bytes, ct);
                if (role == CodingRole.Importer) importerSnapshot = snapshot;
                var digest = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes));
                var id = "controlled-artifact-" + role + "-" + index;
                var artifact = new { id, path = role == CodingRole.Importer ? "ImportBatch.cs" : "SummaryExport.cs", digest };
                var payload = previous is null ? JsonSerializer.SerializeToElement(new { Artifact = artifact })
                    : JsonSerializer.SerializeToElement(new { Artifact = artifact, SUPERSEDES = previous });
                var observed = new SceneEvent(0, "controlled-source-" + role + "-" + index, DateTimeOffset.UtcNow, Inputs.Workspace,
                    Inputs.Scopes[role].Session, HarnessId.Copilot, SceneKind.FileWritten, Observed.Observed, payload);
                await Inputs.SourceSink(new(observed, snapshot, digest, id), ct); previous = id;
            }
        }
        private async Task Tool(CodingRole role, string name, object arguments, CancellationToken ct, bool expectNotFound = false)
        {
            if (Fault != "missing-native") await Native(role, name, true, ct);
            using var client = new HttpClient { BaseAddress = Inputs.HostAddress };
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Inputs.Scopes[role].Secret);
            using var response = await client.PostAsJsonAsync("tools/" + name, arguments, SceneEventJson.Options, ct);
            if (expectNotFound) Assert.Equal(System.Net.HttpStatusCode.NotFound, response.StatusCode);
            else response.EnsureSuccessStatusCode();
        }
        private async Task Native(CodingRole role, string name, bool mind, CancellationToken ct)
        {
            var observed = new SceneEvent(0, "controlled-native-" + Interlocked.Increment(ref eventNumber), DateTimeOffset.UtcNow,
                Inputs.Workspace, Inputs.Scopes[role].Session, HarnessId.Copilot, SceneKind.ToolCalled, Observed.Observed,
                JsonSerializer.SerializeToElement(new { Native = new { eventId = Guid.NewGuid(), nativeSessionId = "controlled-" + role,
                    kind = "tool.execution_start", toolName = name, mcpServerName = mind ? "constellate-private-mind" : null, mcpToolName = mind ? name : null } }));
            await Inputs.EventSink(role, observed, ct);
        }
        private async Task End(CodingRole role, CancellationToken ct)
        {
            if (!ClosedRoles.Add(role)) return;
            if (HoldFinalEndReceipt && role == CodingRole.Fixer)
            {
                FinalEndReceiptEntered.TrySetResult();
                await ReleaseFinalEndReceipt.Task;
            }
            var start = startup.Start(role);
            await Inputs.EventSink(role, start with { SourceId = "controlled-close-" + role, Kind = SceneKind.SessionEnded,
                Payload = JsonSerializer.SerializeToElement(new { origin = "owned-delete-ack" }) }, ct);
            if (role == CodingRole.Fixer) FinalEndReceiptReturned = true;
        }
        public async ValueTask DisposeAsync()
        {
            Closes++;
            foreach (var role in Enum.GetValues<CodingRole>()) await End(role, CancellationToken.None);
        }
    }
}
