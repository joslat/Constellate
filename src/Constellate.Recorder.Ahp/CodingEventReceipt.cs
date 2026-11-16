using Constellate.Contracts;

namespace Constellate.Recorder.Ahp;

internal static class CodingEventReceipt
{
    internal static void Require(SceneEvent expected, RecordedEvent actual, ProjectionDisposition projection)
    {
        if (actual?.Receipt is null || actual.Event is null || actual.Metadata is null ||
            actual.Receipt.SourceId != expected.SourceId || actual.Event.SourceId != expected.SourceId ||
            actual.Receipt.Workspace != expected.Workspace || actual.Receipt.Seq <= 0 || actual.Event.Seq != actual.Receipt.Seq ||
            string.IsNullOrWhiteSpace(actual.Receipt.Id) || actual.Metadata.Projection != projection ||
            actual.Event.How != Observed.Observed || SceneEventJson.CanonicalContent(expected, Observed.Observed) !=
            SceneEventJson.CanonicalContent(actual.Event, Observed.Observed))
            throw new IOException("The canonical receipt did not match the exact coding observation.");
    }
}
