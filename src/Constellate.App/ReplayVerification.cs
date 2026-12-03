using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.App;

public static class ReplayVerification
{
    public static async Task<int> RunAsync(string[] args, TextWriter output, TextWriter errors, CancellationToken ct = default)
    {
        try
        {
            var options = ReplayOptions.Parse(args);
            await using var replay = await ReplaySession.OpenAsync(options, ct);
            var records = await ReplaySession.ReadCanonicalAsync(replay.Store, ct);
            var scene = replay.Document.At(records[^1].Event.Seq);
            var check = scene.Checks.Values.LastOrDefault(item => item.Passed && !item.IsFileDigest);
            var heads = await replay.Store.ListDecisionsAsync(null, ct);
            var stale = await replay.Store.FindStaleAsync("import.checkpoint", ct);
            var evidence = check is null ? null : await replay.Store.ReadEvidenceAsync(check.Id, ct);
            IReadOnlyList<Provenance> provenance = check is null ? [] : await replay.Store.TraceAsync(check.Id, ct);
            var result = new
            {
                Origin = replay.Document.OriginLabel, ObservationBases = scene.Bases,
                Notice = replay.Document.RecordingContext is null
                    ? "Authored recording replayed through Relate. This command did not execute a recovery check or a harness."
                    : "Selected recorded observations replayed through Relate with new replay receipts. Source/bootstrap declarations are not current runtime attestation. This command did not execute a source, recovery check, harness or model.",
                DeclaredRecording = replay.Document.RecordingContext,
                SourceEvents = replay.Document.SourceRecording?.Select(item => new { item.Event.Seq, item.Event.SourceId, item.Event.How, item.Receipt, item.Metadata }),
                EventCount = records.Count,
                Events = records.Select(item => new { item.Event.Seq, item.Event.SourceId, item.Event.How, item.Receipt, item.Metadata }),
                Heads = heads, StaleHolders = stale, Evidence = evidence, Provenance = provenance,
                DataPath = replay.DataDirectory, replay.ProcessId,
                SharedMindExport = "disabled for presentation replay", UiInitialized = Avalonia.Application.Current is not null
            };
            await output.WriteLineAsync(JsonSerializer.Serialize(result, new JsonSerializerOptions(SceneEventJson.Options) { WriteIndented = true }));
            return 0;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            await errors.WriteLineAsync("Replay unavailable: " + error.Message);
            if (error.Data["ReplayDataDirectory"] is string path) await errors.WriteLineAsync("Isolated replay data: " + path);
            return 1;
        }
    }
}
