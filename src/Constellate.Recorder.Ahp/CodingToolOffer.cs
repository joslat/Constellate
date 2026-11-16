namespace Constellate.Recorder.Ahp;

internal sealed record CodingToolMetadata(string Name, string? NamespacedName, string? McpServerName, string? McpToolName);

internal static class CodingToolOffer
{
    internal static readonly string[] SourceNames = ["read_source", "write_source"];
    internal static string[] Select(IReadOnlyList<CodingToolMetadata>? metadata, bool exact)
    {
        if (metadata is null) throw new IOException("The coding tool metadata was not reported.");
        var selected = new List<CodingToolMetadata>();
        foreach (var name in MindBridgeProtocol.Tools)
            selected.Add(One(metadata.Where(tool => tool.McpServerName == MindBridgeProtocol.ServerName && tool.McpToolName == name)));
        foreach (var name in SourceNames)
            selected.Add(One(metadata.Where(tool => tool.Name == name && tool.McpServerName is null && tool.McpToolName is null)));
        if (selected.Any(tool => string.IsNullOrWhiteSpace(tool.Name) || tool.Name.Length > 256 || tool.Name.Any(char.IsControl)) ||
            selected.Select(tool => tool.Name).Distinct(StringComparer.Ordinal).Count() != 6 || (exact && metadata.Count != 6))
            throw new IOException("The coding tool offer did not match the approved set.");
        return selected.Select(tool => tool.Name).ToArray();
    }
    private static CodingToolMetadata One(IEnumerable<CodingToolMetadata> matches)
    {
        var values = matches.Take(2).ToArray();
        return values.Length == 1 ? values[0] : throw new IOException("The coding tool offer is missing or ambiguous.");
    }
}
