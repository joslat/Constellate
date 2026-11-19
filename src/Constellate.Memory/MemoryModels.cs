using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Constellate.Contracts;

namespace Constellate.Memory;

public sealed record EmbeddingProfile([property: JsonRequired] string Provider, [property: JsonRequired] string Model,
    [property: JsonRequired] int Dimensions, [property: JsonRequired] string ExpectedDigest)
{
    public static EmbeddingProfile LocalBgeM3 { get; } = new("ollama", "bge-m3:latest", 1024,
        "7907646426070047a77226ac3e684fbbe8410524f7b4a74d02837e43f2146bab");

    internal void Validate()
    {
        if (string.IsNullOrWhiteSpace(Provider) || string.IsNullOrWhiteSpace(Model) ||
            Dimensions is < 1 or > 8192 || string.IsNullOrWhiteSpace(ExpectedDigest) || ExpectedDigest.Length != 64 || !ExpectedDigest.All(Uri.IsHexDigit))
            throw new ArgumentException("A complete embedding profile is required.");
    }

}

public enum MemoryFailure { InvalidSource, Conflict, RebuildRequired, Unavailable }
public sealed class MemoryIndexException(MemoryFailure failure, string message) : Exception(message)
{
    public MemoryFailure Failure { get; } = failure;
}

public enum IndexDisposition { Indexed, AlreadyIndexed, NotApplicable }
public sealed record IndexResult(IndexDisposition Disposition, string? InteractionId);
public sealed record MemoryTurn([property: JsonRequired] string InteractionId, [property: JsonRequired] string Text,
    [property: JsonRequired] string Author, [property: JsonRequired] DateTimeOffset InteractionAt,
    [property: JsonRequired] string Workspace, [property: JsonRequired] string? Session,
    [property: JsonRequired] string SourceId, [property: JsonRequired] long Sequence,
    [property: JsonRequired] string ReceiptId, [property: JsonRequired] SceneKind Kind,
    [property: JsonRequired] HarnessId Harness, [property: JsonRequired] Observed How,
    [property: JsonRequired] DateTimeOffset EventAt)
{
    /// <summary>Extracts eligible facts; the caller must establish canonical ledger authority.</summary>
    public static MemoryTurn? FromCanonical(RecordedEvent recorded, string workspace) =>
        MemoryMetadata.Source(recorded, workspace);

    /// <summary>Compares the full first capture, including original reported timestamp offsets.</summary>
    public bool HasSameCanonicalSource(MemoryTurn other) => MemoryMetadata.SameCanonicalSource(this, other);
}
public sealed record MemoryMatch(MemoryTurn Source, double Similarity);

internal sealed record MessageProvenance([property: JsonRequired] int Format, [property: JsonRequired] MemoryTurn Source,
    [property: JsonRequired] EmbeddingProfile Profile, [property: JsonRequired] DateTimeOffset IndexedAt);
internal sealed record IndexManifest([property: JsonRequired] int Format, [property: JsonRequired] string Workspace,
    [property: JsonRequired] string Partition, [property: JsonRequired] EmbeddingProfile Profile);

internal static class MemoryVectors
{
    internal static bool Valid(ReadOnlySpan<float> vector, int dimensions)
    {
        if (vector.Length != dimensions) return false;
        foreach (var value in vector) if (!float.IsFinite(value)) return false;
        return true;
    }
}

internal static class MemoryMetadata
{
    internal const string Key = "constellate.memory.v1";
    internal const string Prefix = "constellate-memory-v1-";
    internal static string Partition(string workspace) => Prefix +
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(workspace))).ToLowerInvariant();

    internal static IReadOnlyDictionary<string, object> Write<T>(T value) =>
        new Dictionary<string, object> { [Key] = JsonSerializer.Serialize(value) };

    internal static T Read<T>(IReadOnlyDictionary<string, object> metadata)
    {
        try
        {
            if (!metadata.TryGetValue(Key, out var raw)) throw new JsonException();
            var json = raw is string text ? text : raw is JsonElement { ValueKind: JsonValueKind.String } element
                ? element.GetString() : null;
            return json is null ? throw new JsonException() :
                JsonSerializer.Deserialize<T>(json) ?? throw new JsonException();
        }
        catch (Exception error) when (error is JsonException or NotSupportedException)
        {
            throw new MemoryIndexException(MemoryFailure.RebuildRequired, "Memory metadata needs explicit repair.");
        }
    }

    internal static MemoryTurn? Source(RecordedEvent recorded, string workspace)
    {
        var e = recorded.Event;
        if (e.Workspace != workspace || recorded.Receipt.Workspace != workspace || e.Seq <= 0 ||
            recorded.Receipt.Seq != e.Seq || recorded.Receipt.SourceId != e.SourceId ||
            string.IsNullOrWhiteSpace(recorded.Receipt.Id))
            throw new MemoryIndexException(MemoryFailure.InvalidSource, "A matching canonical workspace receipt is required.");
        if (recorded.Metadata.Projection != ProjectionDisposition.Applied ||
            e.Kind is not (SceneKind.TurnEnded or SceneKind.InputAnswered)) return null;
        try
        {
            if (!SceneEventValidation.ValidatePayload(e))
                throw new MemoryIndexException(MemoryFailure.InvalidSource, "The event has no recognized Interaction projection.");
            if (!e.Payload.TryGetProperty("Interaction", out var interaction)) return null;
            // A normal approval can carry only an existing Interaction reference. It is not a new turn capture.
            if (e.Kind == SceneKind.InputAnswered && !interaction.TryGetProperty("text", out _)) return null;
            var source = new MemoryTurn(interaction.GetProperty("id").GetString()!, interaction.GetProperty("text").GetString()!,
                interaction.GetProperty("author").GetString()!, interaction.GetProperty("at").GetDateTimeOffset(),
                workspace, e.Session, e.SourceId, e.Seq, recorded.Receipt.Id, e.Kind, e.Harness, e.How, e.At);
            ValidateTurn(source);
            return source;
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or MindStoreException or KeyNotFoundException or FormatException or ArgumentException)
        {
            throw new MemoryIndexException(MemoryFailure.InvalidSource, "The canonical Interaction is invalid.");
        }
    }

    internal static bool SameInteraction(MemoryTurn a, MemoryTurn b) => a.Workspace == b.Workspace &&
        a.InteractionId == b.InteractionId && a.Text == b.Text && a.Author == b.Author && a.InteractionAt == b.InteractionAt;

    internal static bool SameCanonicalSource(MemoryTurn a, MemoryTurn b) => a == b &&
        a.InteractionAt.EqualsExact(b.InteractionAt) && a.EventAt.EqualsExact(b.EventAt);

    internal static void ValidateTurn(MemoryTurn source)
    {
        if (source.Kind is not (SceneKind.TurnEnded or SceneKind.InputAnswered) || source.Sequence <= 0 ||
            source.EventAt == default || source.InteractionAt == default ||
            source.Kind == SceneKind.TurnEnded && source.EventAt != source.InteractionAt ||
            source.Kind == SceneKind.InputAnswered && source.EventAt < source.InteractionAt)
            throw new MemoryIndexException(MemoryFailure.InvalidSource, "Required canonical Interaction facts are missing.");
        SceneEventValidation.Identifier(source.ReceiptId);
        var shape = new SceneEvent(source.Sequence, source.SourceId, source.InteractionAt, source.Workspace,
            source.Session, source.Harness, SceneKind.TurnEnded, source.How,
            JsonSerializer.SerializeToElement(new { Interaction = new { id = source.InteractionId,
                author = source.Author, text = source.Text, at = source.InteractionAt } }));
        if (!SceneEventValidation.ValidatePayload(shape))
            throw new MemoryIndexException(MemoryFailure.InvalidSource, "Required canonical Interaction facts are missing.");
    }
}
