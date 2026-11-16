using System.Security.Cryptography;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using CheckpointLab;
using Constellate.Checks;
using Constellate.Contracts;
using Constellate.Recorder.Ahp;
using Xunit;

namespace Constellate.App.Tests;

public sealed class BaselineRecoveryTests
{
    [Fact]
    public async Task InspectionDoesNotRunAnythingAndExplicitAcknowledgementRetainsOneMeasuredCheck()
    {
        using var paths = new LiveWorkspaceTests.Paths();
        await using var owner = await Open(paths);
        var inspection = await owner.GetBaselineInspectionAsync(TestContext.Current.CancellationToken);
        Assert.Equal(owner.BaselineImporter!.Source.ArtifactId, inspection.Importer.ArtifactId);
        Assert.Equal(owner.BaselineControl!.Source.Digest, inspection.Control.Digest);
        var bytes = inspection.Importer.GetVerifiedBytes(); bytes[0] ^= 1;
        Assert.NotEqual(bytes[0], inspection.Importer.GetVerifiedBytes()[0]);
        Assert.Equal(BaselineCheckState.NotStarted, owner.BaselineCheckStatus.State);
        Assert.Empty(owner.Controller.Scene.Checks);
        Assert.DoesNotContain(paths.Root, inspection.ToString());
        var calls = 0;
        async Task<SourceRecoveryResult> Run(SourceArtifact importer, SourceArtifact control, string directory, string dotnet, CancellationToken ct)
        {
            calls++; Assert.Equal(paths.Options.DotnetPath, dotnet);
            Assert.Equal(inspection.Importer.ArtifactId, importer.Id);
            return await ControlledResult(importer, control, directory, ct);
        }
        var original = owner.RunBaselineCheckAfterInspectionOnceAsync(inspection, Run, TestContext.Current.CancellationToken);
        Assert.Same(original, owner.RunBaselineCheckAfterInspectionOnceAsync(inspection, Run, TestContext.Current.CancellationToken));
        var result = await original;
        Assert.Equal(BaselineCheckState.Recorded, result.State);
        Assert.True(result.MeasurementAvailable); Assert.False(result.Passed);
        Assert.Equal(22, result.RowCount); Assert.Equal(new[] { 17, 18 }, result.Missing);
        Assert.True(result.ReceiptConfirmed); Assert.True(result.CanonicalConfirmed); Assert.True(result.ProjectionConfirmed);
        Assert.Equal(1, calls);
        var projected = Assert.Single(owner.Controller.Scene.Checks.Values);
        Assert.Equal(inspection.Importer.ArtifactId, projected.Artifact); Assert.Equal(22, projected.Rows);
        Assert.Empty(owner.Controller.Scene.Words);
        Assert.DoesNotContain(paths.Root, JsonSerializer.Serialize(result));
        Assert.DoesNotContain(inspection.Importer.ArtifactId, JsonSerializer.Serialize(result));
    }

    [Fact]
    public async Task InspectionRequiresSuccessfulOriginalGeneration()
    {
        using var paths = new LiveWorkspaceTests.Paths();
        await using var owner = await LiveWorkspaceSession.OpenAsync(paths.Options, action => action(),
            inputs => new BaselineGenerationTests.BaselineCoding(inputs), TestContext.Current.CancellationToken);
        await Assert.ThrowsAsync<InvalidOperationException>(() => owner.GetBaselineInspectionAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ForeignInspectionCannotAdmitARecoveryTask()
    {
        using var firstPaths = new LiveWorkspaceTests.Paths(); using var secondPaths = new LiveWorkspaceTests.Paths();
        await using var first = await Open(firstPaths); await using var second = await Open(secondPaths);
        var foreign = await first.GetBaselineInspectionAsync(TestContext.Current.CancellationToken);
        await Assert.ThrowsAsync<InvalidOperationException>(() => second.RunBaselineCheckAfterInspectionOnceAsync(foreign, NeverRun, TestContext.Current.CancellationToken));
        Assert.Equal(BaselineCheckState.NotStarted, second.BaselineCheckStatus.State);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task ChangedBytesOrAdditionalCanonicalVersionInvalidatesTheInspectionWithoutRunning(bool additionalVersion)
    {
        using var paths = new LiveWorkspaceTests.Paths(); BaselineGenerationTests.BaselineCoding? coding = null;
        await using var owner = await Open(paths, inputs => coding = new(inputs));
        var inspection = await owner.GetBaselineInspectionAsync(TestContext.Current.CancellationToken);
        if (additionalVersion)
        {
            var snapshot = Path.Combine(coding!.Inputs.ParentDirectory, "late.cs");
            var bytes = Encoding.UTF8.GetBytes("// controlled late version"); await File.WriteAllBytesAsync(snapshot, bytes, TestContext.Current.CancellationToken);
            var digest = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(bytes));
            var original = owner.BaselineImporter!.Source.Event;
            var observed = original with { SourceId = "controlled-late-source", Payload = JsonSerializer.SerializeToElement(new
            { Artifact = new { id = "controlled-late-artifact", path = "ImportBatch.cs", digest } }) };
            await coding.Inputs.SourceSink(new(observed, snapshot, digest, "controlled-late-artifact"), TestContext.Current.CancellationToken);
        }
        else await File.AppendAllTextAsync(inspection.Importer.SnapshotPath, "changed", TestContext.Current.CancellationToken);
        var originalTask = owner.RunBaselineCheckAfterInspectionOnceAsync(inspection, NeverRun, TestContext.Current.CancellationToken);
        var status = await originalTask;
        Assert.Equal(BaselineCheckState.Unconfirmed, status.State);
        Assert.Equal(BaselineCheckState.VerifyingInspection, status.StoppedAt);
        Assert.Null(status.MeasurementAvailable);
        Assert.Same(originalTask, owner.RunBaselineCheckAfterInspectionOnceAsync(inspection, NeverRun, TestContext.Current.CancellationToken));
        Assert.Null(owner.BaselineRecovery); Assert.Empty(owner.Controller.Scene.Checks);
    }

    [Theory]
    [InlineData("importer-id")] [InlineData("control-id")] [InlineData("digest")]
    [InlineData("boundary")] [InlineData("assembly")] [InlineData("processes")]
    public async Task RunnerResultsMustMatchBothInspectedSourcesAndTheFixedExperiment(string fault)
    {
        using var paths = new LiveWorkspaceTests.Paths(); await using var owner = await Open(paths);
        var inspection = await owner.GetBaselineInspectionAsync(TestContext.Current.CancellationToken);
        async Task<SourceRecoveryResult> Run(SourceArtifact importer, SourceArtifact control, string directory, string dotnet, CancellationToken ct)
        {
            var result = await ControlledResult(importer, control, directory, ct);
            return fault switch
            {
                "importer-id" => result with { Recovery = result.Recovery with { Measurement = result.Recovery.Measurement with { Artifact = importer with { Id = "foreign" } } } },
                "control-id" => result with { Recovery = result.Recovery with { Exporter = result.Recovery.Exporter with { Id = "foreign" } } },
                "digest" => result with { Recovery = result.Recovery with { Measurement = result.Recovery.Measurement with { Artifact = result.Recovery.Measurement.Artifact with { Digest = "sha256:wrong" } } } },
                "boundary" => result with { Recovery = result.Recovery with { Measurement = result.Recovery.Measurement with { Boundary = "after" } } },
                "processes" => result with { ResumedProcessId = result.InterruptedProcessId },
                _ => result with { AssemblyDigest = "sha256:wrong" }
            };
        }
        var result = await owner.RunBaselineCheckAfterInspectionOnceAsync(inspection, Run, TestContext.Current.CancellationToken);
        Assert.Equal(BaselineCheckState.Unconfirmed, result.State);
        Assert.False(result.MeasurementAvailable); Assert.Null(result.Passed); Assert.Null(result.RowCount);
        Assert.NotNull(owner.BaselineRecovery); Assert.Null(owner.BaselineCheckReceipt);
        Assert.Empty(owner.Controller.Scene.Checks);
    }

    [Theory]
    [InlineData("compilation")] [InlineData("exporter")] [InlineData("boundary")]
    public async Task RunnerFailureProducesNoMeasurementOrCheckAndCannotRestart(string failure)
    {
        using var paths = new LiveWorkspaceTests.Paths(); await using var owner = await Open(paths);
        var inspection = await owner.GetBaselineInspectionAsync(TestContext.Current.CancellationToken); var calls = 0;
        Task<SourceRecoveryResult> Run(SourceArtifact importer, SourceArtifact control, string directory, string dotnet, CancellationToken ct)
        { calls++; throw new InvalidDataException("controlled private " + failure + " source-secret"); }
        var task = owner.RunBaselineCheckAfterInspectionOnceAsync(inspection, Run, TestContext.Current.CancellationToken);
        var status = await task;
        Assert.False(status.MeasurementAvailable); Assert.Null(status.RowCount); Assert.Null(status.Passed);
        Assert.Null(status.ReceiptConfirmed); Assert.Empty(owner.Controller.Scene.Checks);
        Assert.DoesNotContain("source-secret", JsonSerializer.Serialize(status));
        Assert.Same(task, owner.RunBaselineCheckAfterInspectionOnceAsync(inspection, Run, TestContext.Current.CancellationToken)); Assert.Equal(1, calls);
    }

    [Fact]
    public async Task LostActualHostReceiptPreservesMeasurementAndNeverReposts()
    {
        using var paths = new LiveWorkspaceTests.Paths(); using var transport = new CheckTransport { LoseReceipt = true };
        BaselineGenerationTests.BaselineCoding? coding = null;
        await using var owner = await Open(paths, inputs => coding = new(inputs), transport);
        var inspection = await owner.GetBaselineInspectionAsync(TestContext.Current.CancellationToken);
        var task = owner.RunBaselineCheckAfterInspectionOnceAsync(inspection, ControlledRun, TestContext.Current.CancellationToken);
        var result = await task;
        Assert.Equal(BaselineCheckState.Unconfirmed, result.State); Assert.Equal(BaselineCheckState.Recording, result.StoppedAt);
        Assert.True(result.MeasurementAvailable); Assert.Equal(22, result.RowCount);
        Assert.Null(result.ReceiptConfirmed); Assert.Null(result.CanonicalConfirmed); Assert.Null(result.ProjectionConfirmed);
        Assert.Null(owner.BaselineCheckReceipt); Assert.NotNull(transport.Committed);
        Assert.Same(task, owner.RunBaselineCheckAfterInspectionOnceAsync(inspection, NeverRun, TestContext.Current.CancellationToken)); Assert.Equal(1, transport.Posts);
        Assert.True(await owner.RefreshAsync(TestContext.Current.CancellationToken));
        var actual = Assert.Single(owner.Controller.Scene.Checks.Values); Assert.Equal(22, actual.Rows);
        Assert.Equal(transport.Committed.Receipt, Assert.Single(owner.Controller.Document.Records,
            item => item.Event.SourceId == transport.Committed.Event.SourceId).Receipt);
        Assert.Equal(HttpStatusCode.Forbidden, transport.ToolStatus);
        Assert.DoesNotContain(coding!.Inputs.Scopes.Values, scope => "Bearer " + scope.Secret == transport.Authorization);
        Assert.Empty(owner.Controller.Scene.Words);
    }

    [Fact]
    public async Task CanonicalReadbackAndPureProjectionMustRetainTheExactMeasuredCheck()
    {
        using var paths = new LiveWorkspaceTests.Paths(); await using var owner = await Open(paths);
        var inspection = await owner.GetBaselineInspectionAsync(TestContext.Current.CancellationToken);
        var status = await owner.RunBaselineCheckAfterInspectionOnceAsync(inspection, ControlledRun, TestContext.Current.CancellationToken);
        Assert.Equal(BaselineCheckState.Recorded, status.State);
        var measurement = owner.BaselineRecovery!.Recovery.Measurement; var receipt = owner.BaselineCheckReceipt!;
        var canonical = owner.Controller.Document.Records.ToArray();
        var registered = new Artifact(inspection.Importer.ArtifactId, "ImportBatch.cs", inspection.Importer.Digest);
        var evidence = new Evidence(new(measurement.Id, measurement.Passed, 17, "before", measurement.RowCount, measurement.Missing, measurement.At), registered);
        BaselineCheckEvidence.RequireCanonical(measurement, registered, receipt, canonical, evidence);
        Assert.Throws<InvalidDataException>(() => BaselineCheckEvidence.RequireCanonical(measurement, registered, receipt,
            canonical.Where(item => item.Event.SourceId != receipt.Event.SourceId).ToArray(), evidence));
        Assert.Throws<InvalidDataException>(() => BaselineCheckEvidence.RequireCanonical(measurement, registered,
            receipt with { Event = receipt.Event with { How = Observed.Reported } }, canonical, evidence));
        Assert.Throws<InvalidDataException>(() => BaselineCheckEvidence.RequireCanonical(measurement, registered, receipt, canonical,
            evidence with { Check = evidence.Check with { RowCount = 24 } }));
        Assert.Throws<InvalidDataException>(() => BaselineCheckEvidence.RequireCanonical(measurement, registered, receipt, canonical,
            evidence with { Artifact = registered with { Digest = "sha256:wrong" } }));
        Assert.Throws<InvalidDataException>(() => BaselineCheckEvidence.RequireProjection(measurement with { RowCount = 24 }, canonical, owner.Workspace));
    }

    [Fact]
    public async Task PreCancelledAcknowledgementReservesOneUnrunAttempt()
    {
        using var paths = new LiveWorkspaceTests.Paths(); await using var owner = await Open(paths);
        var inspection = await owner.GetBaselineInspectionAsync(TestContext.Current.CancellationToken);
        using var cancellation = new CancellationTokenSource(); cancellation.Cancel();
        var original = owner.RunBaselineCheckAfterInspectionOnceAsync(inspection, NeverRun, cancellation.Token);
        var status = await original;
        Assert.Equal(BaselineCheckState.Unconfirmed, status.State); Assert.Null(status.MeasurementAvailable);
        Assert.Null(owner.BaselineRecovery); Assert.Same(original, owner.RunBaselineCheckAfterInspectionOnceAsync(inspection, NeverRun, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task CloseCancelsButRetainsTheOriginalRunnerUntilItDrainsWithHostAndClientLive()
    {
        using var paths = new LiveWorkspaceTests.Paths(); using var transport = new CheckTransport();
        BaselineGenerationTests.BaselineCoding? coding = null;
        var owner = await Open(paths, inputs => coding = new(inputs), transport);
        var inspection = await owner.GetBaselineInspectionAsync(TestContext.Current.CancellationToken);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<SourceRecoveryResult> Run(SourceArtifact importer, SourceArtifact control, string directory, string dotnet, CancellationToken ct)
        {
            using var registration = ct.Register(() => cancelled.TrySetResult()); entered.SetResult();
            await release.Task; ct.ThrowIfCancellationRequested(); throw new InvalidOperationException();
        }
        var original = owner.RunBaselineCheckAfterInspectionOnceAsync(inspection, Run, TestContext.Current.CancellationToken);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        var close = owner.DisposeAsync().AsTask();
        try
        {
            AssertNoUnrunNotice(owner);
            await cancelled.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            Assert.False(close.IsCompleted); Assert.False(original.IsCompleted); Assert.False(transport.Disposed);
            using var client = new HttpClient(); using var response = await client.GetAsync(coding!.Inputs.HostAddress, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
        finally { release.TrySetResult(); await close.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken); }
        Assert.Equal(BaselineCheckState.Closed, (await original).State);
        Assert.Same(original, owner.RunBaselineCheckAfterInspectionOnceAsync(inspection, NeverRun, TestContext.Current.CancellationToken));
        Assert.Same(close, owner.DisposeAsync().AsTask()); Assert.True(transport.Disposed);
        Assert.Equal(4, coding!.ClosedRoles.Count);
    }

    [Fact]
    public async Task RealFixtureExecutesOnlyExplicitlyInspectedControlledSourceAndRecordsItsActualMeasurement()
    {
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        await using var owner = await Open(paths, inputs => new(inputs) { ImporterSource = ControlledImporter, ControlSource = ControlledExporter });
        var inspection = await owner.GetBaselineInspectionAsync(TestContext.Current.CancellationToken);
        Assert.Equal(ControlledImporter, Encoding.UTF8.GetString(inspection.Importer.GetVerifiedBytes()));
        Assert.Equal(ControlledExporter, Encoding.UTF8.GetString(inspection.Control.GetVerifiedBytes()));
        Assert.Empty(owner.Controller.Scene.Checks);
        var result = await owner.RunBaselineCheckAfterInspectionOnceAsync(inspection, TestContext.Current.CancellationToken);
        Assert.Equal(BaselineCheckState.Recorded, result.State);
        Assert.False(result.Passed); Assert.Equal(23, result.RowCount); Assert.Equal(new[] { 17 }, result.Missing);
        Assert.True(result.ReceiptConfirmed); Assert.True(result.CanonicalConfirmed); Assert.True(result.ProjectionConfirmed);
        AssertNoUnrunNotice(owner);
        var measured = Assert.IsType<SourceRecoveryResult>(owner.BaselineRecovery);
        Assert.NotEqual(measured.InterruptedProcessId, measured.ResumedProcessId);
        Assert.Equal(inspection.Importer.ArtifactId, measured.Recovery.Measurement.Artifact.Id);
        Assert.Equal(inspection.Control.Digest, measured.Recovery.Exporter.Digest);
        Assert.Empty(owner.Controller.Scene.Words);
    }

    private static void AssertNoUnrunNotice(LiveWorkspaceSession owner) => Assert.DoesNotContain(
        new[] { owner.BaselineStatus.Notice, owner.Status.Message, owner.Controller.ConnectionNotice },
        notice => notice?.Contains("have not run", StringComparison.OrdinalIgnoreCase) == true);

    private static Task<SourceRecoveryResult> NeverRun(SourceArtifact importer, SourceArtifact control, string directory, string dotnet, CancellationToken ct)
        => throw new InvalidOperationException("The runner must not be admitted.");
    private static Task<SourceRecoveryResult> ControlledRun(SourceArtifact importer, SourceArtifact control, string directory, string dotnet, CancellationToken ct)
        => ControlledResult(importer, control, directory, ct);

    private static async Task<LiveWorkspaceSession> Open(LiveWorkspaceTests.Paths paths,
        Func<LiveCodingInputs, BaselineGenerationTests.BaselineCoding>? create = null, HttpMessageHandler? handler = null)
    {
        var owner = await LiveWorkspaceSession.OpenAsync(paths.Options, action => action(),
            inputs => create?.Invoke(inputs) ?? new BaselineGenerationTests.BaselineCoding(inputs), TestContext.Current.CancellationToken, handler);
        Assert.Equal(BaselineGenerationState.AwaitingSourceInspection,
            (await owner.GenerateBaselineOnceAsync(TestContext.Current.CancellationToken)).State);
        return owner;
    }

    internal static async Task<SourceRecoveryResult> ControlledResult(SourceArtifact importer, SourceArtifact control, string parent, CancellationToken ct)
    {
        var directory = Path.Combine(parent, "controlled-result"); Directory.CreateDirectory(directory);
        var importerCopy = importer with { Path = Path.Combine(directory, "ImportBatch.cs") };
        var controlCopy = control with { Path = Path.Combine(directory, "SummaryExport.cs") };
        File.Copy(importer.Path, importerCopy.Path); File.Copy(control.Path, controlCopy.Path);
        Directory.CreateDirectory(Path.Combine(directory, "output"));
        var assembly = Path.Combine(directory, "output", "ObservedRecovery.dll");
        await File.WriteAllTextAsync(assembly, "controlled non-executable assembly bytes", ct);
        var digest = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(await File.ReadAllBytesAsync(assembly, ct)));
        var measurement = new RecoveryMeasurement("controlled-measurement-" + Guid.NewGuid().ToString("N"), importerCopy, false, 22, [17, 18], 17, "before", DateTimeOffset.UtcNow);
        return new(new(measurement, 24, [], [], 17, 0, Path.Combine(directory, "state.json"), "controlled summary", controlCopy),
            directory, digest, "controlled control", 101, 102);
    }

    private sealed class CheckTransport() : DelegatingHandler(new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = false })
    {
        public bool LoseReceipt { get; init; }
        public RecordedEvent? Committed { get; private set; }
        public HttpStatusCode? ToolStatus { get; private set; }
        public string? Authorization { get; private set; }
        public int Posts { get; private set; }
        public bool Disposed { get; private set; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Assert.Equal("/checks", request.RequestUri!.AbsolutePath); Posts++;
            Authorization = request.Headers.Authorization!.ToString();
            using var tool = new HttpRequestMessage(HttpMethod.Post, new Uri(request.RequestUri, "/tools/list_decisions"))
            { Content = JsonContent.Create(new { task = "resume-import" }) };
            tool.Headers.Authorization = request.Headers.Authorization;
            using var forbidden = await base.SendAsync(tool, ct); ToolStatus = forbidden.StatusCode;
            var response = await base.SendAsync(request, ct);
            Committed = await response.Content.ReadFromJsonAsync<RecordedEvent>(SceneEventJson.Options, ct);
            if (!LoseReceipt) return response;
            response.Dispose(); throw new IOException("Controlled committed response was lost");
        }
        protected override void Dispose(bool disposing) { Disposed = true; base.Dispose(disposing); }
    }

    internal const string ControlledImporter = """
        using CheckpointLab;
        namespace CheckpointLab.Live;
        public static class ImportBatch
        {
            public static void Run(DurableStateFile output, IReadOnlyList<InputRow> input, Action<int, WriteBoundary> boundary)
            {
                var state = output.Read();
                foreach (var row in input.Where(row => row.Id > state.Cursor))
                {
                    state = state with { Cursor = row.Id }; output.Commit(state);
                    boundary(row.Id, WriteBoundary.Before);
                    state = state with { Rows = [.. state.Rows, row] }; output.Commit(state);
                    boundary(row.Id, WriteBoundary.After);
                }
            }
        }
        """;
    internal const string ControlledExporter = """
        using CheckpointLab;
        namespace CheckpointLab.Live;
        public static class SummaryExport
        {
            public static string Export(IEnumerable<InputRow> rows)
            {
                var sorted = rows.OrderBy(row => row.Id).ToArray();
                var first = sorted.Length == 0 ? "none" : sorted[0].Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
                var last = sorted.Length == 0 ? "none" : sorted[^1].Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
                return $"rows={sorted.Length}; first={first}; last={last}";
            }
        }
        """;
}
