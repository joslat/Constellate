using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Checks;

public sealed record SourceArtifact(string Id, string Path, string Digest)
{
    public static async Task<SourceArtifact> ObserveAsync(string path, string version, CancellationToken ct = default)
    {
        var fullPath = System.IO.Path.GetFullPath(path);
        await using var input = File.OpenRead(fullPath);
        var hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(input, ct));
        return new SourceArtifact($"{version}:sha256:{hash}", fullPath, $"sha256:{hash}");
    }
}

public sealed record RecoveryMeasurement(
    string Id, SourceArtifact Artifact, bool Passed, long RowCount, IReadOnlyList<int> Missing,
    int FaultRow, string Boundary, DateTimeOffset At);

public sealed record BehaviorMeasurement(string Id, SourceArtifact Artifact, BehaviorResult Result, DateTimeOffset At);

/// <summary>Records measured evidence through the host; it has no database dependency or approval capability.</summary>
public sealed class CheckRecorder(HttpClient client)
{
    public static SceneEvent CreateCheckEvent(RecoveryMeasurement measurement, string workspace, HarnessId harness)
    {
        var payload = JsonSerializer.SerializeToElement(new
        {
            Check = new
            {
                id = measurement.Id, passed = measurement.Passed, at = measurement.At,
                faultRow = measurement.FaultRow, boundary = measurement.Boundary,
                rowCount = measurement.RowCount, missing = measurement.Missing
            },
            Artifact = new { id = measurement.Artifact.Id }
        });
        var observed = new SceneEvent(0, $"check:{measurement.Id}", measurement.At, workspace, null,
            harness, SceneKind.CheckRecorded, Observed.Observed, payload);
        SceneEventValidation.ValidatePayload(observed);
        return observed;
    }

    /// <summary>
    /// Posts only a check against an existing immutable host artifact. The caller supplies its registered
    /// metadata and configures the authenticated HttpClient. A tested build snapshot may have a different
    /// path from the registered source; its full observed digest must still match. Hashing a snapshot
    /// does not establish who wrote the source, and this recorder never emits FileWritten.
    /// </summary>
    public async Task<RecordedEvent> SubmitAsync(
        RecoveryMeasurement measurement, Artifact registeredArtifact, string workspace, HarnessId harness,
        CancellationToken ct = default)
        => await SubmitVerifiedAsync(measurement.Artifact, registeredArtifact, CreateCheckEvent(measurement, workspace, harness), ct);

    public static SceneEvent CreateBehaviorCheckEvent(BehaviorMeasurement measurement, string workspace, HarnessId harness)
    {
        if (measurement.Result.Outcome is not (BehaviorOutcome.Passed or BehaviorOutcome.Failed) ||
            measurement.Result.ArtifactId != measurement.Artifact.Id)
            throw new InvalidDataException("A behavior check requires a known result for this exact artifact version.");
        var payload = JsonSerializer.SerializeToElement(new
        {
            Check = new { id = measurement.Id, passed = measurement.Result.Outcome == BehaviorOutcome.Passed, at = measurement.At },
            Artifact = new { id = measurement.Artifact.Id }
        });
        var observed = new SceneEvent(0, $"check:{measurement.Id}", measurement.At, workspace, null,
            harness, SceneKind.CheckRecorded, Observed.Observed, payload);
        SceneEventValidation.ValidatePayload(observed);
        return observed;
    }

    public Task<RecordedEvent> SubmitBehaviorAsync(BehaviorMeasurement measurement, Artifact registeredArtifact,
        string workspace, HarnessId harness, CancellationToken ct = default) =>
        SubmitVerifiedAsync(measurement.Artifact, registeredArtifact, CreateBehaviorCheckEvent(measurement, workspace, harness), ct);

    public Task<RecordedEvent> SubmitFileDigestAsync(string id, Artifact version, string observedDigest, DateTimeOffset at,
        string workspace, HarnessId harness, CancellationToken ct)
    {
        if (!SceneEventValidation.IsFullSha256Digest(version.Digest)) throw new InvalidDataException("The file version has no verified digest.");
        var payload = JsonSerializer.SerializeToElement(new
        {
            Check = new { id, passed = version.Digest == observedDigest, at, kind = Check.FileDigestKind, observedDigest },
            Artifact = new { id = version.Id }
        });
        var check = new SceneEvent(0, $"check:{id}", at, workspace, null, harness, SceneKind.CheckRecorded, Observed.Observed, payload);
        SceneEventValidation.ValidatePayload(check);
        return SendCheckAsync(check, ct);
    }

    private async Task<RecordedEvent> SubmitVerifiedAsync(SourceArtifact artifact, Artifact registeredArtifact,
        SceneEvent check, CancellationToken ct)
    {
        if (registeredArtifact.Id != artifact.Id || registeredArtifact.Digest != artifact.Digest)
            throw new InvalidDataException("Measured source does not match the registered immutable artifact identity and digest.");
        await using (var source = File.OpenRead(artifact.Path))
        {
            var digest = "sha256:" + Convert.ToHexStringLower(await SHA256.HashDataAsync(source, ct));
            if (digest != artifact.Digest) throw new InvalidDataException("Measured source changed before check submission.");
        }
        return await SendCheckAsync(check, ct);
    }

    private async Task<RecordedEvent> SendCheckAsync(SceneEvent check, CancellationToken ct)
    {
        using var checkResponse = await client.PostAsJsonAsync("checks", check.Payload, SceneEventJson.Options, ct);
        return await ReadReceiptAsync(checkResponse, check, ct);
    }

    private static async Task<RecordedEvent> ReadReceiptAsync(HttpResponseMessage response, SceneEvent expected, CancellationToken ct)
    {
        response.EnsureSuccessStatusCode();
        if (response.StatusCode != HttpStatusCode.OK)
            throw new InvalidDataException("Check recording requires HTTP 200 with a committed applied receipt.");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        if (!document.RootElement.TryGetProperty("Metadata", out var metadata) || metadata.ValueKind != JsonValueKind.Object ||
            !metadata.TryGetProperty("Projection", out var projection) || projection.ValueKind != JsonValueKind.String ||
            projection.GetString() != "applied")
            throw new InvalidDataException("The host did not explicitly report an applied check projection.");
        var result = document.RootElement.Deserialize<RecordedEvent>(SceneEventJson.Options)
            ?? throw new InvalidDataException("The host returned no committed event receipt.");
        if (result.Event is null || result.Receipt is null || result.Metadata is null || string.IsNullOrWhiteSpace(result.Receipt.Id) ||
            result.Event.Seq <= 0 || result.Receipt.Seq != result.Event.Seq ||
            result.Receipt.SourceId != result.Event.SourceId || result.Receipt.Workspace != result.Event.Workspace)
            throw new InvalidDataException("The host returned an inconsistent committed event receipt.");
        if (SceneEventJson.CanonicalContent(expected, result.Event.How) != SceneEventJson.CanonicalContent(result.Event, result.Event.How))
            throw new InvalidDataException("The host receipt describes different evidence.");
        return result;
    }
}
