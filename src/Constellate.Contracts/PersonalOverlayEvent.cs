namespace Constellate.Contracts;

/// <summary>
/// The personal overlay (W5): a read-only copy of one of the owner's personal items, written into a workspace's working
/// store by the host when the owner opens the live workspace or keeps an item as personal, and withdrawn when the owner's
/// personal mind no longer holds it. The copy carries the home store's revision id and words exactly. It is never written
/// to <c>.mind/</c>. See docs/contract-decisions-memory-ladder.md.
/// </summary>
public static class PersonalOverlayEvent
{
    public const string Protocol = "personal-overlay-v1";
    public const string Owner = "constellate-personal-mind";
    public const string SourcePrefix = "host:personal-overlay:";
    public const string Copy = "copy";
    public const string Withdraw = "withdraw";
}
