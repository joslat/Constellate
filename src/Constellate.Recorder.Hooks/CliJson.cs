using System.Text.Json;

namespace Constellate.Recorder.Hooks;

/// <summary>Native/wire JSON is not a SceneEvent; reject duplicate names before selecting any field.</summary>
internal static class CliJson
{
    internal static void RejectDuplicates(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var field in value.EnumerateObject())
            { if (!names.Add(field.Name)) throw new InvalidDataException("cli_json_invalid"); RejectDuplicates(field.Value); }
        }
        else if (value.ValueKind == JsonValueKind.Array)
            foreach (var item in value.EnumerateArray()) RejectDuplicates(item);
    }
}
