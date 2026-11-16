using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Constellate.Contracts;

/// <summary>The shared v1 wire format; serialization does not authenticate a source or grant projection authority.</summary>
public static class SceneEventJson
{
    public static JsonSerializerOptions Options { get; } = CreateOptions();

    public static SceneEvent Deserialize(string json)
    {
        if (Encoding.UTF8.GetByteCount(json) > ContractLimits.MaxIngressBytes)
            throw new MindStoreException(MindStoreError.PayloadTooLarge, "Event exceeds the ingress limit.");

        try
        {
            using var document = JsonDocument.Parse(json);
            RejectDuplicateProperties(document.RootElement);
            var observed = document.RootElement.Deserialize<SceneEvent>(Options)
                ?? throw new JsonException("An event object is required.");
            SceneEventValidation.ValidateEnvelope(observed);
            SceneEventValidation.ValidatePayload(observed);
            return observed;
        }
        catch (JsonException)
        {
            throw new MindStoreException(MindStoreError.InvalidInput, "Event does not match the v1 JSON contract.");
        }
    }

    public static string Serialize(SceneEvent observed)
    {
        SceneEventValidation.ValidateEnvelope(observed);
        SceneEventValidation.ValidatePayload(observed);
        return JsonSerializer.Serialize(observed, Options);
    }

    /// <summary>
    /// Stable logical request content for an already-authorized source. The host supplies normalizedHow.
    /// SourceId is the scoped identity, not content; Seq and all receipt/recovery metadata are excluded.
    /// At compares by instant; payload object order is ignored, arrays/strings/numeric spelling are retained.
    /// </summary>
    public static string CanonicalContent(SceneEvent observed, Observed normalizedHow)
    {
        SceneEventValidation.ValidateEnvelope(observed);
        if (!Enum.IsDefined(normalizedHow))
            throw new MindStoreException(MindStoreError.InvalidInput, "Unknown observation basis.");
        RejectDuplicateProperties(observed.Payload);

        using var bytes = new MemoryStream();
        using (var writer = new Utf8JsonWriter(bytes))
        {
            writer.WriteStartObject();
            writer.WriteString("At", observed.At.ToUniversalTime());
            writer.WriteString("Workspace", observed.Workspace);
            writer.WriteString("Session", observed.Session);
            writer.WriteString("Harness", observed.Harness.ToString());
            writer.WriteString("Kind", observed.Kind.ToString());
            writer.WriteString("How", normalizedHow.ToString());
            writer.WritePropertyName("Payload");
            WriteCanonical(writer, observed.Payload);
            writer.WriteEndObject();
        }
        return Encoding.UTF8.GetString(bytes.ToArray());
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = false,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            TypeInfoResolver = new DefaultJsonTypeInfoResolver()
        };
        options.MakeReadOnly();
        return options;
    }

    private static void WriteCanonical(Utf8JsonWriter writer, JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();
                foreach (var property in value.EnumerateObject().OrderBy(property => property.Name, StringComparer.Ordinal))
                {
                    writer.WritePropertyName(property.Name);
                    WriteCanonical(writer, property.Value);
                }
                writer.WriteEndObject();
                break;
            case JsonValueKind.Array:
                writer.WriteStartArray();
                foreach (var item in value.EnumerateArray()) WriteCanonical(writer, item);
                writer.WriteEndArray();
                break;
            case JsonValueKind.Number:
                writer.WriteRawValue(value.GetRawText());
                break;
            default:
                value.WriteTo(writer);
                break;
        }
    }

    internal static void RejectDuplicateProperties(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Object)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in value.EnumerateObject())
            {
                if (!seen.Add(property.Name))
                    throw new MindStoreException(MindStoreError.InvalidInput, "Duplicate JSON properties are not accepted.");
                RejectDuplicateProperties(property.Value);
            }
        }
        else if (value.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in value.EnumerateArray()) RejectDuplicateProperties(item);
        }
    }
}

/// <summary>Exact enum names only, including explicit metadata wire names; integers and case aliases are rejected.</summary>
public sealed class StrictStringEnumConverter<T> : JsonConverter<T> where T : struct, Enum
{
    private static readonly IReadOnlyDictionary<T, string> Names = Enum.GetValues<T>()
        .ToDictionary(value => value, value => typeof(T).GetField(value.ToString())!
            .GetCustomAttribute<JsonStringEnumMemberNameAttribute>()?.Name ?? value.ToString());

    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String) throw new JsonException("An enum string is required.");
        var text = reader.GetString();
        foreach (var pair in Names)
            if (string.Equals(pair.Value, text, StringComparison.Ordinal)) return pair.Key;
        throw new JsonException("Unknown enum name.");
    }

    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
    {
        if (!Names.TryGetValue(value, out var text)) throw new JsonException("Unknown enum value.");
        writer.WriteStringValue(text);
    }
}
