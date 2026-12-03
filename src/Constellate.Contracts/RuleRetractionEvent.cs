namespace Constellate.Contracts;

/// <summary>Independent identities for the proposal, approval and acceptance of a reviewed retraction.</summary>
public static class RuleRetractionEvent
{
    public const string Owner = "constellate-rule-retractions";
    public const string Propose = "propose";
    public const string Approve = "approve";
    public const string Activate = "activate";

    public static string Source(Guid id, string action) => "host:rule-retraction:" + id.ToString("D") + ":" + action;
}
