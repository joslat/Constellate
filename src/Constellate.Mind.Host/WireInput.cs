using System.Text.Json;
using Constellate.Contracts;
using Constellate.Mind;

namespace Constellate.Mind.Host;

internal static class WireInput
{
    public static void Object(JsonElement value, params string[] fields)
    {
        if (value.ValueKind != JsonValueKind.Object) Invalid();
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in value.EnumerateObject())
            if (!names.Add(property.Name) || !fields.Contains(property.Name, StringComparer.Ordinal)) Invalid();
    }

    public static string Text(JsonElement value, string name, int maximum = ContractLimits.MaxIdentifierLength)
    {
        if (!value.TryGetProperty(name, out var member) || member.ValueKind != JsonValueKind.String) Invalid();
        var text = member.GetString();
        MindPolicy.ValidateText(text, maximum);
        return text!;
    }

    public static JsonElement Parse(string text)
    {
        try
        {
            using var parsed = JsonDocument.Parse(text);
            DuplicateCheck(parsed.RootElement);
            return parsed.RootElement.Clone();
        }
        catch (JsonException) { throw new MindStoreException(MindStoreError.InvalidInput, "Malformed JSON input."); }
    }

    private static void DuplicateCheck(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var member in value.EnumerateObject())
            {
                if (!names.Add(member.Name)) Invalid();
                DuplicateCheck(member.Value);
            }
        }
        else if (value.ValueKind == JsonValueKind.Array)
            foreach (var item in value.EnumerateArray()) DuplicateCheck(item);
    }

    public static void Invalid() => throw new MindStoreException(MindStoreError.InvalidInput, "Input does not match the declared schema.");
}
