using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Checks.Tests;

public sealed class CheckRecorderTests : IDisposable
{
    private readonly string sourcePath = Path.GetTempFileName();

    public CheckRecorderTests() => File.WriteAllText(sourcePath, "checkpoint before row", new UTF8Encoding(false));
    public void Dispose() => File.Delete(sourcePath);

    [Fact]
    public async Task ReceiptMustBeHttp200RatherThanAccepted()
    {
        using var handler = new RecordingHandler(Measurement(), HttpStatusCode.Accepted);
        using var client = Client(handler);
        await Assert.ThrowsAsync<InvalidDataException>(() => new CheckRecorder(client)
            .SubmitAsync(Measurement(), Registered(), "checkpoint-lab", HarnessId.Copilot));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReceiptMustExplicitlyReportAppliedProjection(bool omitProjection)
    {
        using var handler = new RecordingHandler(Measurement(), projection: ProjectionDisposition.RawOnly, omitProjection: omitProjection);
        using var client = Client(handler);
        await Assert.ThrowsAsync<InvalidDataException>(() => new CheckRecorder(client)
            .SubmitAsync(Measurement(), Registered(), "checkpoint-lab", HarnessId.Copilot));
    }

    [Fact]
    public async Task CheckSubmissionMustNotInventAFileWriteByAnAgent()
    {
        using var handler = new RecordingHandler(Measurement());
        using var client = Client(handler);
        await new CheckRecorder(client).SubmitAsync(Measurement(), Registered(), "checkpoint-lab", HarnessId.Copilot);
        Assert.Equal(new[] { "/checks" }, handler.Paths);
        Assert.DoesNotContain(typeof(CheckRecorder).GetMethods(), method => method.Name == "CreateArtifactEvent");
    }

    [Fact]
    public async Task SourceIdentityContainsTheObservedFullHashAndChangesWithTheSource()
    {
        var observed = await SourceArtifact.ObserveAsync(sourcePath, "ImportBatch.cs@1");
        Assert.Equal("sha256:" + Convert.ToHexStringLower(SHA256.HashData(await File.ReadAllBytesAsync(sourcePath))), observed.Digest);
        Assert.Equal(Path.GetFullPath(sourcePath), observed.Path);
        Assert.Contains(observed.Digest, observed.Id, StringComparison.Ordinal);
        await File.WriteAllTextAsync(sourcePath, "row and checkpoint together", new UTF8Encoding(false));
        Assert.NotEqual(observed.Id, (await SourceArtifact.ObserveAsync(sourcePath, "ImportBatch.cs@1")).Id);
    }

    [Fact]
    public void CheckEventUsesObservedValuesAndTheExactVersionWithoutInventingCommit()
    {
        var measurement = Measurement();
        var observed = CheckRecorder.CreateCheckEvent(measurement, "checkpoint-lab", HarnessId.Copilot);
        var roundTrip = SceneEventJson.Deserialize(SceneEventJson.Serialize(observed));
        Assert.Equal(Observed.Observed, roundTrip.How);
        Assert.Null(roundTrip.Session);
        Assert.Equal(measurement.At, roundTrip.At);
        Assert.Equal(measurement.Artifact.Id, roundTrip.Payload.GetProperty("Artifact").GetProperty("id").GetString());
        Assert.Equal(new[] { 17 }, roundTrip.Payload.GetProperty("Check").GetProperty("missing").EnumerateArray().Select(row => row.GetInt32()));
        Assert.False(roundTrip.Payload.GetProperty("Artifact").TryGetProperty("commit", out _));
    }

    [Fact]
    public async Task HostSubmissionPostsOnlyTheCheckPayloadAndAcceptsTheHostDerivedIdentity()
    {
        using var handler = new RecordingHandler(Measurement());
        using var client = Client(handler);
        var measurement = Measurement();
        var result = await new CheckRecorder(client).SubmitAsync(measurement, Registered(), "checkpoint-lab", HarnessId.Copilot);
        Assert.Equal(new[] { "/checks" }, handler.Paths);
        Assert.All(handler.Authorization, value => Assert.Equal("Bearer fixture-test-token", value));
        Assert.Equal("test-receipt-1", result.Receipt.Id);
        Assert.Equal(measurement.Artifact.Id, handler.Bodies[0].GetProperty("Artifact").GetProperty("id").GetString());
        Assert.False(handler.Bodies[0].TryGetProperty("Payload", out _));
        Assert.Equal(1, result.Event.Seq);
        Assert.Equal("host:check:test-1", result.Event.SourceId);
        Assert.Equal(result.Event.SourceId, result.Receipt.SourceId);
        Assert.NotEqual(CheckRecorder.CreateCheckEvent(measurement, "checkpoint-lab", HarnessId.Copilot).SourceId, result.Event.SourceId);
    }

    [Fact]
    public async Task CheckRejectionCannotProduceASuccessReceipt()
    {
        using var handler = new RecordingHandler(Measurement(), HttpStatusCode.Forbidden);
        using var client = Client(handler);
        await Assert.ThrowsAsync<HttpRequestException>(() => new CheckRecorder(client)
            .SubmitAsync(Measurement(), Registered(), "checkpoint-lab", HarnessId.Copilot));
        Assert.Single(handler.Paths);
    }

    [Fact]
    public async Task AReceiptForDifferentEvidenceCannotBeReportedAsThisCheck()
    {
        using var handler = new RecordingHandler(Measurement(), mismatchCheck: true);
        using var client = Client(handler);
        await Assert.ThrowsAsync<InvalidDataException>(() => new CheckRecorder(client)
            .SubmitAsync(Measurement(), Registered(), "checkpoint-lab", HarnessId.Copilot));
    }

    [Theory]
    [InlineData("id")]
    [InlineData("digest")]
    public async Task RegisteredIdentityAndDigestMustMatchBeforeAnyRequest(string mismatch)
    {
        using var handler = new RecordingHandler(Measurement());
        using var client = Client(handler);
        var registered = mismatch == "id" ? Registered() with { Id = "another-version" } : Registered() with { Digest = "sha256:wrong" };
        await Assert.ThrowsAsync<InvalidDataException>(() => new CheckRecorder(client)
            .SubmitAsync(Measurement(), registered, "checkpoint-lab", HarnessId.Copilot));
        Assert.Empty(handler.Paths);
    }

    [Fact]
    public async Task SourceChangedAfterMeasurementMustNotBeSubmitted()
    {
        var measurement = Measurement();
        var registered = Registered();
        await File.WriteAllTextAsync(sourcePath, "changed after the check");
        using var handler = new RecordingHandler(measurement);
        using var client = Client(handler);
        await Assert.ThrowsAsync<InvalidDataException>(() => new CheckRecorder(client)
            .SubmitAsync(measurement, registered, "checkpoint-lab", HarnessId.Copilot));
        Assert.Empty(handler.Paths);
    }

    [Fact]
    public async Task CancellationIsPropagatedBeforePosting()
    {
        using var handler = new RecordingHandler(Measurement());
        using var client = Client(handler);
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new CheckRecorder(client)
            .SubmitAsync(Measurement(), Registered(), "checkpoint-lab", HarnessId.Copilot, cancelled.Token));
        Assert.Empty(handler.Paths);
    }

    private RecoveryMeasurement Measurement()
    {
        var digest = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(sourcePath)));
        return new RecoveryMeasurement("r1-17-before:test-1", new SourceArtifact("ImportBatch.cs@1:" + digest, sourcePath, digest),
            false, 23, [17], 17, "before", DateTimeOffset.Parse("2026-11-16T10:31:00Z"));
    }

    private Artifact Registered() => new(Measurement().Artifact.Id, "src/ImportBatch.cs", Measurement().Artifact.Digest);

    private static HttpClient Client(HttpMessageHandler handler)
    {
        var client = new HttpClient(handler) { BaseAddress = new Uri("http://127.0.0.1:54321/") };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "fixture-test-token");
        return client;
    }

    private sealed class RecordingHandler(RecoveryMeasurement measurement, HttpStatusCode status = HttpStatusCode.OK,
        bool mismatchCheck = false, ProjectionDisposition projection = ProjectionDisposition.Applied, bool omitProjection = false) : HttpMessageHandler
    {
        public List<string> Paths { get; } = [];
        public List<string?> Authorization { get; } = [];
        public List<JsonElement> Bodies { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Paths.Add(request.RequestUri!.AbsolutePath);
            Authorization.Add(request.Headers.Authorization?.ToString());
            using var document = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
            Bodies.Add(document.RootElement.Clone());
            var observed = CheckRecorder.CreateCheckEvent(mismatchCheck ? measurement with { Id = "another-check" } : measurement,
                "checkpoint-lab", HarnessId.Copilot) with { Seq = 1, SourceId = "host:check:test-1" };
            var result = new RecordedEvent(observed, new EventReceipt("test-receipt-1", observed.Workspace, observed.SourceId, observed.Seq),
                new EventMetadata(projection, ExportStatus.NotApplicable, false));
            var json = JsonSerializer.Serialize(result, SceneEventJson.Options);
            if (omitProjection)
            {
                var node = JsonNode.Parse(json)!;
                node["Metadata"]!.AsObject().Remove("Projection");
                json = node.ToJsonString();
            }
            return new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        }
    }
}
