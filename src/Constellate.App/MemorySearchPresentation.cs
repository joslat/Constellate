using Constellate.Memory;

namespace Constellate.App;

public static class MemorySearchPresentation
{
    public static MemoryTurn? Find(ReplayDocument document, long through, string interactionId)
    {
        try
        {
            foreach (var record in document.Records)
            {
                if (record.Event.Seq > through) break;
                if (MemoryTurn.FromCanonical(record, document.Workspace) is { } source && source.InteractionId == interactionId)
                    return source;
            }
        }
        catch (Exception error) when (error is MemoryIndexException or Constellate.Contracts.MindStoreException) { }
        return null;
    }
    /// <summary>Only the loaded canonical FIRST source at/before this clock may supply a displayed quote.</summary>
    public static MemoryTurn? Resolve(ReplayDocument document, long through, MemoryTurn quote)
    {
        if (quote.Workspace != document.Workspace || quote.Sequence > through) return null;
        var source = Find(document, through, quote.InteractionId);
        return source?.HasSameCanonicalSource(quote) == true ? source : null;
    }
}
