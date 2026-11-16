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
            selected.Add(One(metadata.Where(tool => IsMind(tool, name))));
        foreach (var name in SourceNames)
            selected.Add(One(metadata.Where(tool => IsSource(tool, name))));
        if (!UniqueNames(selected) || (exact && metadata.Count != 6))
            throw new IOException("The coding tool offer did not match the approved set.");
        return selected.Select(tool => tool.Name).ToArray();
    }
    internal static CodingMetadataDiagnostics Describe(IReadOnlyList<CodingToolMetadata>? metadata)
    {
        if (metadata is null) return CodingMetadataDiagnostics.NotReported;
        var mind = MindBridgeProtocol.Tools.Count(name => metadata.Any(tool => IsMind(tool, name)));
        var source = SourceNames.Count(name => metadata.Any(tool => IsSource(tool, name)));
        var known = metadata.Where(tool => MindBridgeProtocol.Tools.Any(name => IsMind(tool, name)) || SourceNames.Any(name => IsSource(tool, name))).ToArray();
        var uniqueNames = UniqueNames(known);
        return new(true, metadata.Count, mind, source, known.Length, uniqueNames,
            metadata.Count == 6 && mind == 4 && source == 2 && uniqueNames);
    }
    private static bool IsMind(CodingToolMetadata tool, string name) => tool.McpServerName == MindBridgeProtocol.ServerName && tool.McpToolName == name;
    private static bool IsSource(CodingToolMetadata tool, string name) => tool.Name == name && tool.McpServerName is null && tool.McpToolName is null;
    private static bool UniqueNames(IReadOnlyList<CodingToolMetadata> selected) => selected.Count == 6 &&
        selected.All(tool => !string.IsNullOrWhiteSpace(tool.Name) && tool.Name.Length <= 256 && !tool.Name.Any(char.IsControl)) &&
        selected.Select(tool => tool.Name).Distinct(StringComparer.Ordinal).Count() == 6;
    private static CodingToolMetadata One(IEnumerable<CodingToolMetadata> matches)
    {
        var values = matches.Take(2).ToArray();
        return values.Length == 1 ? values[0] : throw new IOException("The coding tool offer is missing or ambiguous.");
    }
}
