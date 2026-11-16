using Constellate.Contracts;

namespace Constellate.Mind;

/// <summary>Pure rule policy shared by transactional persistence and callers; no transport or storage.</summary>
public static class MindPolicy
{
    public static void ValidateProposal(bool hasHead, int evidenceCount)
    {
        if (evidenceCount < 0 || evidenceCount > ContractLimits.MaxEvidenceReferences || (hasHead && evidenceCount == 0))
            throw new MindStoreException(MindStoreError.InvalidInput, "An existing rule requires bounded Check evidence.");
    }

    public static bool ShouldCreateApprovalRevision(bool everHead, bool everIssued) => everHead || everIssued;

    public static void ValidateText(string? text, int maximum = ContractLimits.MaxRevisionTextLength)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > maximum)
            throw new MindStoreException(MindStoreError.InvalidInput, "Text is blank or exceeds its bound.");
    }

    public static DecisionSummary Summarize(string key, Revision head)
    {
        var end = head.Text.IndexOfAny(['\r', '\n']);
        var line = end < 0 ? head.Text : head.Text[..end];
        var length = Math.Min(line.Length, 160);
        if (length < line.Length && char.IsHighSurrogate(line[length - 1])) length--;
        var summary = line[..length];
        return new(key, head, summary, summary.Length != head.Text.Length);
    }
}
