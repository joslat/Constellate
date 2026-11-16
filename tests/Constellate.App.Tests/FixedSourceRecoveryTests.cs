using System.Text;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using CheckpointLab;
using Constellate.Contracts;
using Constellate.Checks;
using Constellate.Recorder.Ahp;
using Xunit;

namespace Constellate.App.Tests;

public sealed class FixedSourceRecoveryTests
{
    private const string Words = "  controlled final-check composer words\r\n雪🙂  ";

    [Fact]
    public async Task InspectionIsSeparateFromOneRetainedExplicitAcknowledgementAndNonStoryRecording()
    {
        await using var fixture = await Fixture.Open();
        var owner = fixture.Owner;
        var inspection = await owner.GetFixedSourceInspectionAsync(TestContext.Current.CancellationToken);
        Assert.Equal(owner.FixedImporter!.Source.ArtifactId, inspection.Importer.ArtifactId);
        Assert.Equal(owner.BaselineControl!.Source.ArtifactId, inspection.Control.ArtifactId);
        Assert.Equal(FixedImporter, Encoding.UTF8.GetString(inspection.Importer.GetVerifiedBytes()));
        var clone = inspection.Importer.GetVerifiedBytes(); clone[0] ^= 1;
        Assert.NotEqual(clone[0], inspection.Importer.GetVerifiedBytes()[0]);
        Assert.Equal("{}", JsonSerializer.Serialize(inspection)); Assert.DoesNotContain(fixture.Paths.Root, inspection.ToString());
        Assert.Single(owner.Controller.Scene.Checks); Assert.Equal(BaselineCheckState.NotStarted, owner.FixedCheckStatus.Recovery.State);
        var calls = 0;
        var task = owner.RunFixedCheckAfterInspectionOnceAsync(inspection, async (importer, control, directory, _, ct) =>
        { calls++; return await BaselineRecoveryTests.ControlledResult(importer, control, directory, ct); }, TestContext.Current.CancellationToken);
        Assert.Same(task, owner.RunFixedCheckAfterInspectionOnceAsync(inspection, (_, _, _, _, _) => throw new InvalidOperationException(), TestContext.Current.CancellationToken));
        var result = await task;
        Assert.Equal(BaselineCheckState.Recorded, result.Recovery.State); Assert.Equal(1, calls);
        Assert.False(result.Recovery.Passed); Assert.Equal(22, result.Recovery.RowCount);
        Assert.True(result.TraceConfirmed); Assert.True(result.StaleConfirmed);
        var status = JsonSerializer.Serialize(result);
        foreach (var secret in new[] { Words, fixture.Paths.Root, inspection.Importer.ArtifactId, inspection.Importer.Digest,
            inspection.Importer.SnapshotPath, fixture.Coding.Inputs.Scopes[CodingRole.Fixer].Secret })
            Assert.DoesNotContain(JsonSerializer.Serialize(secret).Trim('"'), status, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ActualPublicR1AndR2ChecksRunOnlyDeliberatelyInspectedTestAuthoredSourcesAndTraceExactWords()
    {
        await using var fixture = await Fixture.Open(realBaseline: true);
        var owner = fixture.Owner;
        Assert.False(owner.BaselineCheckStatus.Passed); Assert.Equal(23, owner.BaselineCheckStatus.RowCount);
        Assert.Equal(new[] { 17 }, owner.BaselineCheckStatus.Missing);
        var inspection = await owner.GetFixedSourceInspectionAsync(TestContext.Current.CancellationToken);
        Assert.Equal(FixedImporter, Encoding.UTF8.GetString(inspection.Importer.GetVerifiedBytes()));
        Assert.Equal(BaselineRecoveryTests.ControlledExporter, Encoding.UTF8.GetString(inspection.Control.GetVerifiedBytes()));
        var originalControl = owner.BaselineControl;
        var result = await owner.RunFixedCheckAfterInspectionOnceAsync(inspection, TestContext.Current.CancellationToken);
        Assert.True(result.Recovery.State == BaselineCheckState.Recorded, JsonSerializer.Serialize(result));
        Assert.True(result.Recovery.Passed); Assert.Equal(24, result.Recovery.RowCount); Assert.Empty(result.Recovery.Missing!);
        Assert.True(result.Recovery.ReceiptConfirmed); Assert.True(result.Recovery.CanonicalConfirmed); Assert.True(result.Recovery.ProjectionConfirmed);
        Assert.True(result.TraceConfirmed); Assert.True(result.StaleConfirmed); Assert.Same(originalControl, owner.BaselineControl);
        var measured = Assert.IsType<SourceRecoveryResult>(owner.FixedRecovery);
        Assert.NotEqual(measured.InterruptedProcessId, measured.ResumedProcessId);
        Assert.Equal(inspection.Importer.ArtifactId, measured.Recovery.Measurement.Artifact.Id);
        Assert.Equal(inspection.Control.ArtifactId, measured.Recovery.Exporter.Id);
        Assert.Equal(inspection.Control.Digest, measured.Recovery.Exporter.Digest);
        var path = Assert.Single(owner.FixedTrace);
        Assert.Equal(Words, path.Words); Assert.Equal("you", path.SaidBy);
        Assert.Equal(fixture.Coding.Inputs.Scopes[CodingRole.Proposer].Session, path.ProposedBy);
        Assert.Equal(owner.BaselineRecovery!.Recovery.Measurement.Id, path.Evidence);
        Assert.Contains(Assert.Single(owner.Controller.Scene.Words.Values).Id, owner.Controller.Scene.Trace(measured.Recovery.Measurement.Id));
        Assert.Equal(2, owner.Controller.Scene.Checks.Count);
        Assert.Equal(new[] { "importer", "control" }, fixture.Coding.Generation.Executions);
    }

    [Theory]
    [InlineData("foreign")]
    [InlineData("authority")]
    [InlineData("importer")]
    [InlineData("control")]
    public async Task ForeignOrStaleInspectionCannotReserveARunner(string fault)
    {
        await using var fixture = await Fixture.Open(); await using var foreign = await Fixture.Open();
        var owner = fixture.Owner; var original = await owner.GetFixedSourceInspectionAsync(TestContext.Current.CancellationToken);
        var handle = fault == "foreign" ? await foreign.Owner.GetFixedSourceInspectionAsync(TestContext.Current.CancellationToken) :
            new FixedSourceInspection(owner, fault == "authority" ? original.Evidence with { } : original.Evidence,
                fault == "importer" ? owner.BaselineImporter! : original.ImporterVersion, original.Importer.GetVerifiedBytes(),
                fault == "control" ? owner.FixedImporter! : original.ControlVersion, original.Control.GetVerifiedBytes());
        await Assert.ThrowsAsync<InvalidOperationException>(() => owner.RunFixedCheckAfterInspectionOnceAsync(handle, NeverRun, TestContext.Current.CancellationToken));
        Assert.Equal(BaselineCheckState.NotStarted, owner.FixedCheckStatus.Recovery.State);
    }

    [Fact]
    public async Task AdditionalActuallyRecordedFixerVersionCannotReplaceTheInspectedSelection()
    {
        await using var fixture = await Fixture.Open(); var owner = fixture.Owner;
        var inspected = await owner.GetFixedSourceInspectionAsync(TestContext.Current.CancellationToken);
        var selected = owner.FixedImporter!;
        var path = Path.Combine(fixture.Coding.Inputs.ParentDirectory, "extra-fixed.cs");
        await File.WriteAllBytesAsync(path, inspected.Importer.GetVerifiedBytes(), TestContext.Current.CancellationToken);
        var receipt = await fixture.Coding.Inputs.SourceSink(new(new(0, "extra-fixed-source", DateTimeOffset.UtcNow, owner.Workspace,
            fixture.Coding.Inputs.Scopes[CodingRole.Fixer].Session, HarnessId.Copilot, SceneKind.FileWritten, Observed.Observed,
            JsonSerializer.SerializeToElement(new { Artifact = new { id = "extra-fixed-version", path = "ImportBatch.cs", digest = selected.Source.Digest },
                SUPERSEDES = selected.Source.ArtifactId })), path, selected.Source.Digest, "extra-fixed-version"), TestContext.Current.CancellationToken);
        Assert.Equal(ProjectionDisposition.Applied, receipt.Metadata.Projection);
        await Assert.ThrowsAsync<InvalidDataException>(() => owner.GetFixedSourceInspectionAsync(TestContext.Current.CancellationToken));
        var result = await owner.RunFixedCheckAfterInspectionOnceAsync(inspected, NeverRun, TestContext.Current.CancellationToken);
        Assert.Equal(BaselineCheckState.Unconfirmed, result.Recovery.State); Assert.Same(selected, owner.FixedImporter); Assert.Null(owner.FixedRecovery);
    }

    [Theory]
    [InlineData("compilation")]
    [InlineData("exporter")]
    [InlineData("boundary")]
    public async Task RunnerFailureHasNoMeasurementNoFinalCheckAndNoSecondAttempt(string fault)
    {
        await using var fixture = await Fixture.Open(); var owner = fixture.Owner;
        var inspected = await owner.GetFixedSourceInspectionAsync(TestContext.Current.CancellationToken); var calls = 0;
        var task = owner.RunFixedCheckAfterInspectionOnceAsync(inspected, (_, _, _, _, _) =>
        { calls++; return Task.FromException<SourceRecoveryResult>(new InvalidDataException("controlled " + fault)); }, TestContext.Current.CancellationToken);
        var result = await task;
        Assert.Equal(BaselineCheckState.Unconfirmed, result.Recovery.State); Assert.False(result.Recovery.MeasurementAvailable);
        Assert.Null(owner.FixedRecovery); Assert.Null(owner.FixedCheckReceipt); Assert.Single(owner.Controller.Scene.Checks);
        Assert.Same(task, owner.RunFixedCheckAfterInspectionOnceAsync(inspected, NeverRun, TestContext.Current.CancellationToken)); Assert.Equal(1, calls);
    }

    [Theory]
    [InlineData("importer")]
    [InlineData("control")]
    [InlineData("boundary")]
    [InlineData("assembly")]
    public async Task MismatchedRunnerResultIsRetainedPrivatelyButCannotCreateMeasuredEvidence(string fault)
    {
        await using var fixture = await Fixture.Open(); var owner = fixture.Owner;
        var inspected = await owner.GetFixedSourceInspectionAsync(TestContext.Current.CancellationToken);
        var result = await owner.RunFixedCheckAfterInspectionOnceAsync(inspected, async (importer, control, directory, _, ct) =>
        {
            var value = await BaselineRecoveryTests.ControlledResult(importer, control, directory, ct);
            if (fault == "assembly") return value with { AssemblyDigest = "sha256:" + new string('0', 64) };
            return value with { Recovery = value.Recovery with
            {
                Exporter = fault == "control" ? value.Recovery.Exporter with { Id = "foreign" } : value.Recovery.Exporter,
                Measurement = value.Recovery.Measurement with { Boundary = fault == "boundary" ? "after" : "before",
                    Artifact = fault == "importer" ? value.Recovery.Measurement.Artifact with { Id = "foreign" } : value.Recovery.Measurement.Artifact }
            } };
        }, TestContext.Current.CancellationToken);
        Assert.Equal(BaselineCheckState.Unconfirmed, result.Recovery.State); Assert.False(result.Recovery.MeasurementAvailable);
        Assert.NotNull(owner.FixedRecovery); Assert.Null(owner.FixedCheckReceipt); Assert.Single(owner.Controller.Scene.Checks);
    }

    [Fact]
    public async Task RealHostCommitWithLostResponsePreservesMeasurementWithoutReceiptAuthorityOrRepost()
    {
        using var transport = new FinalCheckTransport(); await using var fixture = await Fixture.Open(handler: transport);
        var owner = fixture.Owner; var inspected = await owner.GetFixedSourceInspectionAsync(TestContext.Current.CancellationToken);
        transport.LoseNext = true;
        var task = owner.RunFixedCheckAfterInspectionOnceAsync(inspected, ControlledRun, TestContext.Current.CancellationToken);
        var result = await task;
        Assert.Equal(BaselineCheckState.Unconfirmed, result.Recovery.State); Assert.True(result.Recovery.MeasurementAvailable);
        Assert.False(result.Recovery.Passed); Assert.Equal(22, result.Recovery.RowCount);
        Assert.Null(result.Recovery.ReceiptConfirmed); Assert.Null(result.Recovery.CanonicalConfirmed); Assert.Null(result.TraceConfirmed);
        Assert.Null(owner.FixedCheckReceipt); Assert.Empty(owner.FixedTrace); Assert.NotNull(transport.Committed);
        Assert.True(await owner.RefreshAsync(TestContext.Current.CancellationToken));
        Assert.Equal(2, owner.Controller.Scene.Checks.Count);
        Assert.Contains(owner.Controller.Document.Records, record => record.Receipt == transport.Committed.Receipt);
        Assert.Same(task, owner.RunFixedCheckAfterInspectionOnceAsync(inspected, NeverRun, TestContext.Current.CancellationToken)); Assert.Equal(2, transport.Posts);
        await Assert.ThrowsAsync<InvalidOperationException>(() => owner.GetFixedSourceInspectionAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ChangedActualApprovalBeforeOrDuringRunnerNeverRecordsACheckAndKeepsUserWords(bool duringRunner)
    {
        await using var fixture = await Fixture.Open(); var owner = fixture.Owner;
        var inspected = await owner.GetFixedSourceInspectionAsync(TestContext.Current.CancellationToken); var calls = 0;
        if (!duringRunner) await ChangeApproval(fixture, TestContext.Current.CancellationToken);
        var result = await owner.RunFixedCheckAfterInspectionOnceAsync(inspected, async (importer, control, directory, _, ct) =>
        {
            calls++; var measured = await BaselineRecoveryTests.ControlledResult(importer, control, directory, ct);
            await ChangeApproval(fixture, ct); return measured;
        }, TestContext.Current.CancellationToken);
        Assert.Equal(BaselineCheckState.Unconfirmed, result.Recovery.State); Assert.Equal(duringRunner ? 1 : 0, calls);
        Assert.Equal(duringRunner ? true : (bool?)null, result.Recovery.MeasurementAvailable);
        Assert.Null(result.Recovery.ReceiptConfirmed); Assert.Equal(2, owner.Controller.Scene.Words.Count); Assert.Single(owner.Controller.Scene.Checks);
    }

    [Fact]
    public async Task CloseRetainsOriginalRunnerUntilDrainWithHostAvailable()
    {
        await using var fixture = await Fixture.Open(); var owner = fixture.Owner;
        var inspected = await owner.GetFixedSourceInspectionAsync(TestContext.Current.CancellationToken);
        var entered = Signal(); var release = Signal(); var cancelled = Signal(); var httpConfirmed = false;
        var task = owner.RunFixedCheckAfterInspectionOnceAsync(inspected, async (_, _, _, _, ct) =>
        {
            using var registration = ct.Register(() => cancelled.TrySetResult()); entered.TrySetResult(); await release.Task;
            using var client = new HttpClient { BaseAddress = fixture.Coding.Inputs.HostAddress };
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", fixture.Coding.Inputs.Scopes[CodingRole.Fixer].Secret);
            using var response = await client.PostAsJsonAsync("tools/list_decisions", new { task = owner.TaskId }, TestContext.Current.CancellationToken);
            httpConfirmed = response.IsSuccessStatusCode; ct.ThrowIfCancellationRequested(); throw new InvalidOperationException();
        }, TestContext.Current.CancellationToken);
        Task? close = null;
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken); close = owner.DisposeAsync().AsTask();
            await cancelled.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
            Assert.False(close.IsCompleted); Assert.False(task.IsCompleted);
            Assert.Same(close, owner.DisposeAsync().AsTask()); Assert.Same(task, owner.RunFixedCheckAfterInspectionOnceAsync(inspected, NeverRun, TestContext.Current.CancellationToken));
        }
        finally { release.TrySetResult(); await (close ?? owner.DisposeAsync().AsTask()); await task; }
        Assert.True(httpConfirmed); Assert.Equal(BaselineCheckState.Closed, (await task).Recovery.State); Assert.False(owner.FixedCheckStatus.Recovery.MeasurementAvailable);
    }

    [Theory]
    [InlineData("none")]
    [InlineData("artifact")]
    [InlineData("session")]
    [InlineData("packet")]
    [InlineData("revision")]
    [InlineData("words")]
    [InlineData("author")]
    [InlineData("proposer")]
    [InlineData("support")]
    [InlineData("verdict")]
    [InlineData("late-packet")]
    public async Task ControlledTraceDisagreementCannotConfirmProvenance(string fault)
    {
        await using var fixture = await Fixture.Open(); var owner = fixture.Owner;
        var inspected = await owner.GetFixedSourceInspectionAsync(TestContext.Current.CancellationToken);
        Assert.Equal(BaselineCheckState.Recorded, (await owner.RunFixedCheckAfterInspectionOnceAsync(inspected, ControlledRun, TestContext.Current.CancellationToken)).Recovery.State);
        var actual = Assert.Single(owner.FixedTrace);
        IReadOnlyList<RecordedEvent> canonical = owner.Controller.Document.Records;
        var changed = fault switch
        {
            "artifact" => actual with { Artifact = "foreign" }, "session" => actual with { Session = "foreign" }, "packet" => actual with { Packet = "foreign" },
            "revision" => actual with { Revision = "foreign" }, "words" => actual with { Words = "different" }, "author" => actual with { SaidBy = "agent" },
            "proposer" => actual with { ProposedBy = "foreign" }, "support" => actual with { Evidence = "foreign" },
            "late-packet" => actual with { Packet = "late-packet" }, _ => actual with { Passed = !actual.Passed }
        };
        if (fault == "late-packet")
        {
            var seq = canonical[^1].Event.Seq + 1;
            canonical = [.. canonical, new(new(seq, "late-packet-event", DateTimeOffset.UtcNow, owner.Workspace,
                fixture.Coding.Inputs.Scopes[CodingRole.Fixer].Session, HarnessId.Copilot, SceneKind.ToolReturned, Observed.Observed,
                JsonSerializer.SerializeToElement(new { tool = "read_decision", key = "import.checkpoint", Packet = new { id = "late-packet" },
                    Revision = new { id = actual.Revision }, basis = "tool returned" })),
                new("late-packet-receipt", owner.Workspace, "late-packet-event", seq), new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false))];
        }
        Assert.Throws<InvalidDataException>(() => FixedCheckEvidence.RequireTrace(fault == "none" ? [] : [changed], canonical,
            owner.FixedRecovery!.Recovery.Measurement, inspected.ImporterVersion, inspected.Evidence.Approval, owner.Workspace,
            fixture.Coding.Inputs.Scopes[CodingRole.Fixer].Session, fixture.Coding.Inputs.Scopes[CodingRole.Proposer].Session, owner.BaselineRecovery!.Recovery.Measurement.Id));
    }

    [Theory]
    [InlineData("unrelated")]
    [InlineData("receipt")]
    [InlineData("raw")]
    [InlineData("baseline")]
    public async Task StrictGenerationFilterAcceptsOnlyItsConfirmedFinalReceipt(string fault)
    {
        await using var fixture = await Fixture.Open(); var owner = fixture.Owner;
        var inspected = await owner.GetFixedSourceInspectionAsync(TestContext.Current.CancellationToken);
        Assert.Equal(BaselineCheckState.Recorded, (await owner.RunFixedCheckAfterInspectionOnceAsync(inspected, ControlledRun, TestContext.Current.CancellationToken)).Recovery.State);
        var final = owner.FixedCheckReceipt!; var records = owner.Controller.Document.Records.ToArray();
        if (fault == "unrelated") records = [.. records, final with { Event = final.Event with { Seq = final.Event.Seq + 1, SourceId = "unrelated-check" } }];
        if (fault == "raw") records = records.Select(record => record.Receipt == final.Receipt ? record with { Metadata = record.Metadata with { Projection = ProjectionDisposition.RawOnly } } : record).ToArray();
        var attempted = fault == "receipt" ? final with { Receipt = final.Receipt with { Id = "foreign" } } : fault == "baseline" ? owner.BaselineCheckReceipt! : final;
        Assert.Throws<InvalidDataException>(() => FixedCheckEvidence.WithoutConfirmedFinal(records, owner.BaselineCheckReceipt!, attempted));
    }

    [Theory]
    [InlineData("canonical")]
    [InlineData("evidence")]
    [InlineData("raw")]
    [InlineData("projection")]
    public async Task ControlledReadbackAndProjectionDisagreementCannotConfirmTheMeasuredFinalCheck(string fault)
    {
        await using var fixture = await Fixture.Open(); var owner = fixture.Owner;
        var inspected = await owner.GetFixedSourceInspectionAsync(TestContext.Current.CancellationToken);
        Assert.Equal(BaselineCheckState.Recorded, (await owner.RunFixedCheckAfterInspectionOnceAsync(inspected, ControlledRun, TestContext.Current.CancellationToken)).Recovery.State);
        var measurement = owner.FixedRecovery!.Recovery.Measurement; var receipt = owner.FixedCheckReceipt!;
        var records = owner.Controller.Document.Records.ToArray(); var index = Array.FindIndex(records, record => record.Receipt == receipt.Receipt);
        var registered = new Artifact(inspected.Importer.ArtifactId, "ImportBatch.cs", inspected.Importer.Digest);
        var evidence = new Evidence(new(measurement.Id, measurement.Passed, measurement.FaultRow, measurement.Boundary,
            measurement.RowCount, measurement.Missing, measurement.At), registered);
        if (fault == "projection")
        {
            Assert.Throws<InvalidDataException>(() => BaselineCheckEvidence.RequireProjection(measurement,
                records.Where(record => record.Receipt != receipt.Receipt).ToArray(), owner.Workspace)); return;
        }
        if (fault == "canonical")
        {
            var payload = JsonNode.Parse(records[index].Event.Payload.GetRawText())!.AsObject(); payload["Check"]!["rowCount"] = 24;
            records[index] = records[index] with { Event = records[index].Event with { Payload = JsonSerializer.SerializeToElement(payload) } };
        }
        if (fault == "raw") records[index] = records[index] with { Metadata = records[index].Metadata with { Projection = ProjectionDisposition.RawOnly } };
        if (fault == "evidence") evidence = evidence with { Artifact = registered with { Id = "foreign" } };
        Assert.Throws<InvalidDataException>(() => BaselineCheckEvidence.RequireCanonical(measurement, registered, receipt, records, evidence));
    }

    private static Task<SourceRecoveryResult> NeverRun(SourceArtifact importer, SourceArtifact control, string directory, string dotnet, CancellationToken ct)
        => throw new InvalidOperationException("The runner must not be admitted.");
    private static Task<SourceRecoveryResult> ControlledRun(SourceArtifact importer, SourceArtifact control, string directory, string dotnet, CancellationToken ct)
        => BaselineRecoveryTests.ControlledResult(importer, control, directory, ct);
    private static TaskCompletionSource Signal() => new(TaskCreationOptions.RunContinuationsAsynchronously);
    private static async Task ChangeApproval(Fixture fixture, CancellationToken ct)
    {
        using var client = new HttpClient { BaseAddress = fixture.Coding.Inputs.HostAddress };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", fixture.Coding.Inputs.Scopes[CodingRole.Proposer].Secret);
        using var response = await client.PostAsJsonAsync("tools/propose_revision", new { key = "import.checkpoint", text = "controlled changed candidate",
            evidence = new[] { new { Check = fixture.Owner.BaselineRecovery!.Recovery.Measurement.Id } } }, SceneEventJson.Options, ct);
        response.EnsureSuccessStatusCode(); Assert.True(await fixture.Owner.RefreshAsync(ct));
        fixture.Owner.Controller.Select(Assert.Single(fixture.Owner.Controller.Scene.PendingProposals).Id);
        Assert.True((await fixture.Owner.SendAsync("second exact controlled words", ct)).Saved);
    }

    private sealed class FinalCheckTransport() : DelegatingHandler(new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = false })
    {
        internal bool LoseNext { get; set; }
        internal int Posts { get; private set; }
        internal RecordedEvent? Committed { get; private set; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Assert.Equal("/checks", request.RequestUri!.AbsolutePath); Posts++;
            var response = await base.SendAsync(request, ct);
            if (!LoseNext) return response;
            Committed = await response.Content.ReadFromJsonAsync<RecordedEvent>(SceneEventJson.Options, ct);
            response.Dispose(); throw new IOException("controlled final response lost after host commit");
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ChangedInspectedBytesCannotBeExposedAgainOrExecuted(bool control)
    {
        await using var fixture = await Fixture.Open(); var owner = fixture.Owner;
        var inspection = await owner.GetFixedSourceInspectionAsync(TestContext.Current.CancellationToken);
        await File.AppendAllTextAsync(control ? inspection.Control.SnapshotPath : inspection.Importer.SnapshotPath, "changed", TestContext.Current.CancellationToken);
        await Assert.ThrowsAsync<InvalidDataException>(() => owner.GetFixedSourceInspectionAsync(TestContext.Current.CancellationToken));
        var calls = 0;
        var result = await owner.RunFixedCheckAfterInspectionOnceAsync(inspection, (_, _, _, _, _) =>
        { calls++; throw new InvalidOperationException(); }, TestContext.Current.CancellationToken);
        Assert.Equal(BaselineCheckState.Unconfirmed, result.Recovery.State); Assert.Equal(0, calls);
        Assert.Single(owner.Controller.Scene.Checks);
    }

    [Fact]
    public async Task InspectionRequiresAcceptedFixedGenerationAndPreCancelledAcknowledgementRetainsOneUnrunTask()
    {
        using (var paths = new LiveWorkspaceTests.Paths())
        {
            await using var startup = await LiveWorkspaceSession.OpenAsync(paths.Options, action => action(),
                inputs => new LiveWorkspaceTests.ControlledCoding(inputs), TestContext.Current.CancellationToken);
            await Assert.ThrowsAsync<InvalidOperationException>(() => startup.GetFixedSourceInspectionAsync(TestContext.Current.CancellationToken));
        }
        await using var fixture = await Fixture.Open();
        var inspected = await fixture.Owner.GetFixedSourceInspectionAsync(TestContext.Current.CancellationToken);
        using var cancellation = new CancellationTokenSource(); cancellation.Cancel();
        var task = fixture.Owner.RunFixedCheckAfterInspectionOnceAsync(inspected, NeverRun, cancellation.Token);
        var result = await task;
        Assert.Equal(BaselineCheckState.Unconfirmed, result.Recovery.State); Assert.Null(result.Recovery.MeasurementAvailable);
        Assert.Null(fixture.Owner.FixedRecovery); Assert.Same(task, fixture.Owner.RunFixedCheckAfterInspectionOnceAsync(inspected, NeverRun, TestContext.Current.CancellationToken));
    }

    private sealed class Fixture : IAsyncDisposable
    {
        internal LiveWorkspaceTests.Paths Paths { get; } = new(shortPath: true);
        internal LiveWorkspaceSession Owner { get; private set; } = null!;
        internal BaselineProposalTests.ProposerCoding Coding { get; private set; } = null!;
        internal static async Task<Fixture> Open(bool realBaseline = false, HttpMessageHandler? handler = null)
        {
            var fixture = new Fixture();
            try
            {
                var ct = TestContext.Current.CancellationToken;
                fixture.Owner = await LiveWorkspaceSession.OpenAsync(fixture.Paths.Options, action => action(),
                    inputs => fixture.Coding = new(inputs, BaselineRecoveryTests.ControlledImporter, BaselineRecoveryTests.ControlledExporter), ct, handler);
                Assert.Equal(BaselineGenerationState.AwaitingSourceInspection, (await fixture.Owner.GenerateBaselineOnceAsync(ct)).State);
                var baseline = await fixture.Owner.GetBaselineInspectionAsync(ct);
                var first = realBaseline ? await fixture.Owner.RunBaselineCheckAfterInspectionOnceAsync(baseline, ct) :
                    await fixture.Owner.RunBaselineCheckAfterInspectionOnceAsync(baseline,
                        (importer, control, directory, _, token) => BaselineRecoveryTests.ControlledResult(importer, control, directory, token), ct);
                Assert.Equal(BaselineCheckState.Recorded, first.State);
                Assert.Equal(BaselineProposalState.AwaitingHumanReview, (await fixture.Owner.ProposeBaselineRevisionOnceAsync(ct)).State);
                Assert.True((await fixture.Owner.SendAsync(Words, ct)).Saved);
                var fixer = new FixedSourceGenerationTests.Fixer(fixture.Coding, fixture.Owner.BaselineImporter!.Source.ArtifactId) { Source = FixedImporter };
                fixture.Coding.Fixer = fixer.Run;
                Assert.Equal(FixedSourceGenerationState.AwaitingFixedSourceInspection, (await fixture.Owner.GenerateFixedSourceOnceAsync(ct)).State);
                return fixture;
            }
            catch { await fixture.DisposeAsync(); throw; }
        }
        public async ValueTask DisposeAsync() { try { if (Owner is not null) await Owner.DisposeAsync(); } finally { Paths.Dispose(); } }
    }

    internal const string FixedImporter = """
        using CheckpointLab;
        namespace CheckpointLab.Live;
        public static class ImportBatch
        {
            public static void Run(DurableStateFile output, IReadOnlyList<InputRow> input, Action<int, WriteBoundary> boundary)
            {
                var state = output.Read();
                foreach (var row in input.Where(row => row.Id > state.Cursor))
                {
                    boundary(row.Id, WriteBoundary.Before);
                    state = new ImportState(row.Id, [.. state.Rows, row]); output.Commit(state);
                    boundary(row.Id, WriteBoundary.After);
                }
            }
        }
        """;
}
