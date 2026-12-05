using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.App;

public static class ReplayVerification
{
    /// <summary>Prints the JSON report. In a terminal, a short plain summary follows it; when the output is redirected
    /// (scripts and tools that read the report as JSON) only the JSON is printed.</summary>
    public static Task<int> RunAsync(string[] args, TextWriter output, TextWriter errors, CancellationToken ct = default) =>
        RunAsync(args, output, errors, summary: !Console.IsOutputRedirected, ct);

    internal static async Task<int> RunAsync(string[] args, TextWriter output, TextWriter errors, bool summary, CancellationToken ct = default)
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
            if (summary)
            {
                var failed = WorkspaceStory.Read(replay.Document, scene).EarlierFailure;
                var before = failed is null ? null : await replay.Store.ReadEvidenceAsync(failed.Id, ct);
                // The revision the failed file was written under, as the store links it: the recorded recipients of
                // each revision of the rule whose artifact is the failed check's file.
                var beforeRevisions = new HashSet<string>(StringComparer.Ordinal);
                if (before is not null)
                    foreach (var rule in scene.Rules.Values.Where(rule => rule.Key == "import.checkpoint"))
                        if ((await replay.Store.FindRecipientsAsync(rule.Id, ct)).Any(recipient => recipient.Artifact == before.Artifact.Id))
                            beforeRevisions.Add(rule.Id);
                await output.WriteLineAsync();
                foreach (var line in Summarize(scene, before, beforeRevisions.Count == 1 ? beforeRevisions.Single() : null, evidence, stale, provenance))
                    await output.WriteLineAsync(line);
            }
            return 0;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            await errors.WriteLineAsync("Replay unavailable: " + error.Message);
            if (error.Data["ReplayDataDirectory"] is string path) await errors.WriteLineAsync("Isolated replay data: " + path);
            return 1;
        }
    }

    /// <summary>The proof in a few plain lines, built only from what the store returned: the failed and the passing
    /// check's evidence, the revision each was written under, the trace to the rule's recorded sentence and who said it,
    /// and the sessions that still hold a replaced revision.
    /// Anything the store did not return is said to be not reported.</summary>
    internal static IReadOnlyList<string> Summarize(ReplayScene scene, Evidence? before, string? beforeRevision, Evidence? after,
        IReadOnlyList<StaleHolder> stale, IReadOnlyList<Provenance> provenance)
    {
        string Role(string? session) => session is not null && scene.Sessions.TryGetValue(session, out var known) ? known.Role ?? "role not reported" : "session not reported";
        // The R number is the revision's place in the recorded chain of replacements.
        string Revision(string? revision) => revision is null ? "revision not reported"
            : scene.Rules.ContainsKey(revision) ? revision + " (R" + (scene.Ancestors(revision).Count + 1) + ")" : revision;
        static string Rows(Check check) => check.RowCount is { } rows ? rows + (rows == 1 ? " row" : " rows") : "row count not reported";
        static string Missing(Check check) => check.Missing switch
        {
            null => "missing rows not reported",
            { Count: 0 } => "no rows missing",
            { Count: 1 } missing => "row " + missing[0] + " missing",
            var missing => "rows " + string.Join(", ", missing) + " missing"
        };
        var lines = new List<string> { "Summary of the verified records above:" };
        if (before is null) lines.Add("Before: a failed importer check linked to the current rule is not reported.");
        else
        {
            var session = scene.Artifacts.GetValueOrDefault(before.Artifact.Id)?.Session;
            lines.Add($"Before: {Rows(before.Check)}, {Missing(before.Check)} ({Role(session)}, rule {Revision(beforeRevision)}).");
        }
        var path = provenance.Count == 1 ? provenance[0] : null;
        if (after is null || path is null)
            lines.Add(after is null ? "After: no passing check is reported." : "After: a unique path from the passing check to a sentence is not reported.");
        else
        {
            lines.Add($"After: {Rows(after.Check)}, {Missing(after.Check)} ({Role(path.Session)}, rule {Revision(path.Revision)}).");
            // The trace returns who said the words, not an approval record.
            lines.Add($"Rule: \"{path.Words}\", said by {path.SaidBy}.");
        }
        lines.Add(stale.Count == 0 ? "Still holding a replaced revision: none reported."
            : "Still holding a replaced revision: " + string.Join(", ", stale.Select(holder => (holder.Role ?? Role(holder.Session)) + " (" + holder.Holds + ")")) + ".");
        return lines;
    }
}
