using System.Net;
using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Checks.Tests;

public sealed class BehaviorRecorderTests : IDisposable
{
    private readonly string path = Path.GetTempFileName();
    public void Dispose() => File.Delete(path);
    private async Task<BehaviorMeasurement> MeasurementAsync(BehaviorOutcome outcome = BehaviorOutcome.Passed)
    {
        await File.WriteAllTextAsync(path, "The observed source bytes.");
        var artifact = await SourceArtifact.ObserveAsync(path, "importer@2");
        return new("behavior:rule-issued-before-write", artifact,
            new("rule-issued-before-write", outcome, ["host:read", "written:artifact"], "Synthetic recorder test", artifact.Id), DateTimeOffset.UtcNow);
    }

    [Theory]
    [InlineData(BehaviorOutcome.Passed, true)]
    [InlineData(BehaviorOutcome.Failed, false)]
    public async Task BehaviorEventsRecordOnlyMeasuredFieldsAndExactTarget(BehaviorOutcome outcome, bool expected)
    {
        var measurement = await MeasurementAsync(outcome);
        var observed = CheckRecorder.CreateBehaviorCheckEvent(measurement, "workspace", HarnessId.Copilot);
        var check = observed.Payload.GetProperty("Check");
        Assert.Equal(expected, check.GetProperty("passed").GetBoolean());
        Assert.Equal(new[] { "id", "passed", "at" }, check.EnumerateObject().Select(item => item.Name));
        Assert.Equal(measurement.Artifact.Id, observed.Payload.GetProperty("Artifact").GetProperty("id").GetString());
        Assert.Equal(Observed.Observed, observed.How);
        Assert.True(SceneEventValidation.ValidatePayload(observed));
    }

    [Fact]
    public async Task UnknownOrMismatchedBehaviorCannotBeRecordedAsFalse()
    {
        var measurement = await MeasurementAsync(BehaviorOutcome.NotReported);
        Assert.Throws<InvalidDataException>(() => CheckRecorder.CreateBehaviorCheckEvent(measurement, "workspace", HarnessId.Copilot));
        Assert.Throws<InvalidDataException>(() => CheckRecorder.CreateBehaviorCheckEvent(
            measurement with { Result = measurement.Result with { Outcome = BehaviorOutcome.Passed, ArtifactId = "different-version" } }, "workspace", HarnessId.Copilot));
    }

    [Theory]
    [InlineData(ProjectionDisposition.Applied, true)]
    [InlineData(ProjectionDisposition.RawOnly, false)]
    public async Task BehaviorSubmissionSharesRealReceiptVerificationWithoutInventingWrites(ProjectionDisposition projection, bool accepted)
    {
        var measurement = await MeasurementAsync();
        using var handler = new BehaviorHandler(measurement, projection);
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://localhost/") };
        var submission = new CheckRecorder(client).SubmitBehaviorAsync(measurement,
            new(measurement.Artifact.Id, measurement.Artifact.Path, measurement.Artifact.Digest), "workspace", HarnessId.Copilot);
        if (accepted) Assert.Equal("host:check:behavior", (await submission).Event.SourceId);
        else await Assert.ThrowsAsync<InvalidDataException>(() => submission);
        Assert.Equal(new[] { "/checks" }, handler.Paths);
    }

    [Fact]
    public async Task ChangedTargetBytesAreRejectedBeforePostingBehavior()
    {
        var measurement = await MeasurementAsync();
        await File.WriteAllTextAsync(path, "Changed after evaluation.");
        using var handler = new BehaviorHandler(measurement, ProjectionDisposition.Applied);
        using var client = new HttpClient(handler) { BaseAddress = new Uri("http://localhost/") };
        await Assert.ThrowsAsync<InvalidDataException>(() => new CheckRecorder(client).SubmitBehaviorAsync(measurement,
            new(measurement.Artifact.Id, measurement.Artifact.Path, measurement.Artifact.Digest), "workspace", HarnessId.Copilot));
        Assert.Empty(handler.Paths);
    }

    private sealed class BehaviorHandler(BehaviorMeasurement measurement, ProjectionDisposition projection) : HttpMessageHandler
    {
        public List<string> Paths { get; } = [];
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Paths.Add(request.RequestUri!.AbsolutePath);
            var item = CheckRecorder.CreateBehaviorCheckEvent(measurement, "workspace", HarnessId.Copilot)
                with { Seq = 1, SourceId = "host:check:behavior" };
            var record = new RecordedEvent(item, new("receipt", "workspace", item.SourceId, 1),
                new(projection, ExportStatus.NotApplicable, false));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                { Content = new StringContent(JsonSerializer.Serialize(record, SceneEventJson.Options)) });
        }
    }
}
