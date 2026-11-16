using System.Globalization;

namespace CheckpointLab;

/// <summary>Independent control; it knows nothing about cursors or recovery rules.</summary>
public static class SummaryExport
{
    public static string Export(IEnumerable<InputRow> rows)
    {
        var ordered = rows.OrderBy(row => row.Id).ToArray();
        return string.Create(CultureInfo.InvariantCulture,
            $"rows={ordered.Length}; first={(ordered.Length == 0 ? "none" : ordered[0].Id.ToString(CultureInfo.InvariantCulture))}; last={(ordered.Length == 0 ? "none" : ordered[^1].Id.ToString(CultureInfo.InvariantCulture))}");
    }
}
