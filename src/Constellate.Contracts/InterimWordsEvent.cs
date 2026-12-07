using System.Globalization;

namespace Constellate.Contracts;

/// <summary>
/// The words an agent wrote during an active turn, before the turn's result (7 December 2026; see
/// docs/contract-decisions-interim-words.md). One <see cref="SceneKind.InterimWordsObserved"/> event holds one text block of one
/// message, exactly as written, under an identity made from the turn and the frame and block that carried it, so a retry returns
/// the first receipt and the blocks keep their order. The turn's final result stays the reply (<see cref="SceneKind.TurnEnded"/>).
/// </summary>
public static class InterimWordsEvent
{
    public const string SourcePrefix = "claude-words:";

    /// <summary>"claude-words:&lt;turn&gt;:&lt;frame ordinal&gt;:&lt;block index&gt;", the turn as 32 lowercase hex digits.</summary>
    public static string Identity(Guid turn, long ordinal, int block)
    {
        if (turn == Guid.Empty || ordinal < 1 || block < 0) throw new ArgumentOutOfRangeException(nameof(ordinal), "A recorded frame and block are required.");
        return SourcePrefix + turn.ToString("N") + ":" + ordinal.ToString(CultureInfo.InvariantCulture) + ":" +
            block.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Whether the value is an identity <see cref="Identity"/> makes, character for character.</summary>
    public static bool IsIdentity(string? value)
    {
        if (value is null || !value.StartsWith(SourcePrefix, StringComparison.Ordinal)) return false;
        var parts = value[SourcePrefix.Length..].Split(':');
        return parts.Length == 3 && Guid.TryParseExact(parts[0], "N", out var turn) && turn != Guid.Empty &&
            long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var ordinal) && ordinal >= 1 &&
            int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var block) &&
            Identity(turn, ordinal, block) == value;
    }
}
