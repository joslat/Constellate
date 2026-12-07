using System.Text.Json;
using ModelContextProtocol.Protocol;

namespace Constellate.Mind.Host;

internal static class AgentTools
{
    public static readonly Tool[] Definitions =
    [
        Create("read_decision", "Read the current literal rule and record tool returned issuance to this session.",
            """{"key":{"type":"string","minLength":1,"maxLength":256}}""", ["key"], false),
        Create("list_decisions", "List the keys of what a known task's sessions are given: workspace items, the task's own items and " +
            "the person's personal items no local item overrides, each with its kind, scope, state, basis and head revision id. " +
            "It returns no words: call read_decision for each item whose words you need. Records no delivery.",
            """{"task":{"type":"string","minLength":1,"maxLength":256}}""", ["task"], true),
        Create("read_evidence", "Read a measured Check and its exact Artifact version; records no delivery.",
            """{"check":{"type":"string","minLength":1,"maxLength":256}}""", ["check"], true),
        Create("propose_revision", "Propose exact words with Check references. Existing rules await human composer approval; an empty key " +
            "becomes an assumption unless a kind is named or the session was started from the app; then it waits for human composer approval. " +
            "A kind (rule, preference or practice) on a new key keeps that kind. Scope task keeps a new key for this session's own task only.",
            """{"key":{"type":"string","minLength":1,"maxLength":256},"text":{"type":"string","minLength":1,"maxLength":8000},"evidence":{"type":"array","maxItems":64,"items":{"type":"object","properties":{"Check":{"type":"string","minLength":1,"maxLength":256}},"required":["Check"],"additionalProperties":false}},"kind":{"type":"string","enum":["rule","preference","practice"]},"scope":{"type":"string","enum":["workspace","task"]}}""",
            ["key", "text", "evidence"], false)
    ];

    internal static bool IsWorkspaceTaskRead(string name) => name is "list_decisions" or "read_decision";

    /// <summary>What a session started from the app's form may also call, unless it only reviews shared rules (W4).</summary>
    internal static bool IsWorkspaceTaskProposal(string name) => name is "propose_revision" or "read_evidence";

    internal static readonly Tool[] WorkspaceTaskDefinitions = Definitions.Where(tool => IsWorkspaceTaskRead(tool.Name)).ToArray();
    internal static readonly Tool[] RuleReadDefinitions = [Definitions.Single(tool => tool.Name == "read_decision")];

    public static readonly Tool[] HandoffDefinitions =
    [
        Create("read_handover", "Read this recipient's explicitly authorized task goal, exact note and context; records context issuance, not a rule packet.",
            """{"task":{"type":"string","minLength":1,"maxLength":256}}""", ["task"], false),
        Definitions.Single(tool => tool.Name == "read_decision")
    ];

    private static Tool Create(string name, string description, string properties, string[] required, bool readOnly)
    {
        return new Tool
        {
            Name = name, Description = description,
            InputSchema = JsonSerializer.SerializeToElement(new
            {
                type = "object", properties = WireInput.Parse(properties), required, additionalProperties = false
            }),
            Annotations = new ToolAnnotations { ReadOnlyHint = readOnly, DestructiveHint = false, OpenWorldHint = false }
        };
    }
}
