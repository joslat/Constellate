using Constellate.Contracts;
using Constellate.Memory;

namespace Constellate.App;

public static class MemorySearchPresentation
{
    public static MemoryTurn? Find(ReplayDocument document, long through, string interactionId) =>
        Sources(document, through).FirstOrDefault(source => source.InteractionId == interactionId);

    internal static HarnessId? SessionHarness(ReplayScene scene, MemoryTurn? source) =>
        source is { Session: not null, Author: not "you", Harness: not HarnessId.None }
        && HarnessPresentation.IncludesSession(scene, source.Harness, source.Session) ? source.Harness : null;

    internal static HashSet<string> WordsOutsideHarness(ReplayDocument document, ReplayScene scene, HarnessId harness) =>
        Sources(document, scene.Seq).DistinctBy(source => source.InteractionId)
            .Where(source => SessionHarness(scene, source) is { } owner && owner != harness &&
                scene.Words.TryGetValue(source.InteractionId, out var words) && words.Author == source.Author &&
                words.Text == source.Text && words.At.EqualsExact(source.InteractionAt))
            .Select(source => source.InteractionId).ToHashSet(StringComparer.Ordinal);

    internal static IEnumerable<MemoryTurn> Sources(ReplayDocument document, long through)
    {
        foreach (var record in document.Records)
        {
            if (record.Event.Seq > through) yield break;
            MemoryTurn? source;
            try { source = MemoryTurn.FromCanonical(record, document.Workspace); }
            catch (Exception error) when (error is MemoryIndexException or MindStoreException) { yield break; }
            if (source is not null) yield return source;
        }
    }
    /// <summary>Only the loaded canonical FIRST source at/before this clock may supply a displayed quote.</summary>
    public static MemoryTurn? Resolve(ReplayDocument document, long through, MemoryTurn quote)
    {
        if (quote.Workspace != document.Workspace || quote.Sequence > through) return null;
        var source = Find(document, through, quote.InteractionId);
        return source?.HasSameCanonicalSource(quote) == true ? source : null;
    }
}
