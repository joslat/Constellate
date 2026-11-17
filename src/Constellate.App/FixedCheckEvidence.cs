using Constellate.Checks;
using Constellate.Contracts;

namespace Constellate.App;

internal static class FixedCheckEvidence
{
    internal static IReadOnlyList<RecordedEvent> WithoutConfirmedFinal(IReadOnlyList<RecordedEvent> canonical,
        RecordedEvent baseline, RecordedEvent final)
    {
        var checks = canonical.Where(record => record.Event.Kind == SceneKind.CheckRecorded).ToArray();
        if (checks.Length != 2 || baseline.Event.SourceId == final.Event.SourceId ||
            baseline.Event.Payload.GetProperty("Check").GetProperty("id").GetString() == final.Event.Payload.GetProperty("Check").GetProperty("id").GetString() ||
            checks.Count(record => record.Event.SourceId == baseline.Event.SourceId) != 1 || checks.Count(record => record.Event.SourceId == final.Event.SourceId) != 1)
            throw new InvalidDataException("Only the original failed check and exact returned final check are permitted.");
        var recorded = checks.Single(record => record.Event.SourceId == final.Event.SourceId);
        if (recorded.Receipt != final.Receipt) throw new InvalidDataException("The returned final receipt changed.");
        BaselineSourceVersions.RequireReceipt(final.Event with { Seq = 0 }, recorded);
        return Array.AsReadOnly(canonical.Where(record => record.Event.SourceId != final.Event.SourceId).ToArray());
    }

    internal static void RequireTrace(IReadOnlyList<Provenance> paths, IReadOnlyList<RecordedEvent> canonical,
        RecoveryMeasurement measurement, BaselineSourceVersion importer, FixedSourceApproval approval,
        string workspace, string fixer, string proposer, string failedCheck, HarnessId harness = HarnessId.Copilot)
    {
        var packets = canonical.Where(record => record.Event.Workspace == workspace && record.Event.Session == fixer &&
            record.Event.Harness == harness && record.Event.How == Observed.Observed && record.Metadata.Projection == ProjectionDisposition.Applied &&
            record.Event.Kind == SceneKind.ToolReturned && record.Event.Seq < importer.Recorded.Event.Seq &&
            record.Event.Payload.TryGetProperty("tool", out var tool) && tool.GetString() == "read_decision" &&
            record.Event.Payload.GetProperty("key").GetString() == "import.checkpoint" &&
            record.Event.Payload.GetProperty("Revision").GetProperty("id").GetString() == approval.Revision)
            .Select(record => record.Event.Payload.GetProperty("Packet").GetProperty("id").GetString()!).ToHashSet(StringComparer.Ordinal);
        if (paths.Count == 0 || packets.Count == 0 || paths.Any(path => path.Passed != measurement.Passed ||
            path.Artifact != importer.Source.ArtifactId || path.Session != fixer || path.Revision != approval.Revision ||
            path.SaidBy != "you" || path.Words != approval.Words || path.ProposedBy != proposer || path.Evidence != failedCheck || !packets.Contains(path.Packet)) ||
            !packets.SetEquals(paths.Select(path => path.Packet)))
            throw new InvalidDataException("Actual check provenance did not match canonical approved issuance and exact composer words.");
    }
}
