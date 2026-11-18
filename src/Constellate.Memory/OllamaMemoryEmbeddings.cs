using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.AI;

namespace Constellate.Memory;

/// <summary>Local embeddings only. A reported digest is configuration evidence, not model-use attestation.
/// No generation, extraction, cloud fallback or truncation request is available.</summary>
public sealed class OllamaMemoryEmbeddings : IEmbeddingGenerator<string, Embedding<float>>
{
    private readonly HttpClient client;
    private readonly EmbeddingProfile profile;
    private readonly TimeSpan timeout;
    private readonly TimeProvider clock;
    private readonly EmbeddingGeneratorMetadata metadata;

    public OllamaMemoryEmbeddings(Uri endpoint, EmbeddingProfile? profile = null, TimeSpan? timeout = null)
        : this(endpoint, profile ?? EmbeddingProfile.LocalBgeM3,
            new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false, AutomaticDecompression = DecompressionMethods.None },
            timeout ?? TimeSpan.FromSeconds(60), TimeProvider.System) { }

    // An explicit transport seam for controlled HTTP tests. It must retain the same endpoint restrictions.
    public OllamaMemoryEmbeddings(Uri endpoint, EmbeddingProfile profile, HttpMessageHandler transport,
        TimeSpan timeout, TimeProvider? clock = null)
    {
        if (!endpoint.IsAbsoluteUri || endpoint.Scheme != "http" || !endpoint.IsLoopback ||
            endpoint.UserInfo.Length != 0 || endpoint.AbsolutePath != "/" || endpoint.Query.Length != 0 || endpoint.Fragment.Length != 0)
            throw new ArgumentException("An HTTP loopback origin is required.", nameof(endpoint));
        profile.Validate();
        if (profile.Provider != "ollama" || timeout <= TimeSpan.Zero || timeout > TimeSpan.FromMinutes(2))
            throw new ArgumentException("A bounded Ollama profile is required.");
        this.profile = profile; this.timeout = timeout; this.clock = clock ?? TimeProvider.System;
        client = new(transport, disposeHandler: true) { BaseAddress = endpoint, Timeout = Timeout.InfiniteTimeSpan };
        metadata = new("ollama", endpoint, profile.Model, profile.Dimensions);
    }

    public async Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(IEnumerable<string> values,
        EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default)
    {
        var texts = values.Take(9).ToArray();
        if (texts.Length is < 1 or > 8 || texts.Any(t => string.IsNullOrWhiteSpace(t) ||
            new UTF8Encoding(false, true).GetByteCount(t) > 65536))
            throw new ArgumentException("Provide one to eight bounded nonempty texts.", nameof(values));
        if (options?.Dimensions is { } dimensions && dimensions != profile.Dimensions ||
            options?.ModelId is { } model && model != profile.Model)
            throw new ArgumentException("The embedding profile cannot be overridden per request.", nameof(options));
        using var bounded = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        bounded.CancelAfter(timeout);
        try
        {
            using var inventory = await client.GetAsync("api/tags", HttpCompletionOption.ResponseHeadersRead, bounded.Token).ConfigureAwait(false);
            using var tags = await ReadAsync(inventory, bounded.Token).ConfigureAwait(false);
            var models = tags.RootElement.GetProperty("models");
            if (models.ValueKind != JsonValueKind.Array || models.GetArrayLength() > 256)
                throw new JsonException();
            var matches = models.EnumerateArray().Where(m => m.GetProperty("name").GetString() == profile.Model).ToArray();
            if (matches.Length != 1 || matches[0].GetProperty("digest").GetString() != profile.ExpectedDigest)
                throw new MemoryIndexException(MemoryFailure.Unavailable, "The reported local model identity does not match configuration.");
            bounded.Token.ThrowIfCancellationRequested();
            using var request = new HttpRequestMessage(HttpMethod.Post, "api/embed")
            {
                Content = JsonContent.Create(new { model = profile.Model, input = texts, truncate = false, keep_alive = 0 })
            };
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, bounded.Token).ConfigureAwait(false);
            using var json = await ReadAsync(response, bounded.Token).ConfigureAwait(false);
            if (json.RootElement.GetProperty("model").GetString() != profile.Model) throw new JsonException();
            var arrays = json.RootElement.GetProperty("embeddings");
            if (arrays.ValueKind != JsonValueKind.Array || arrays.GetArrayLength() != texts.Length) throw new JsonException();
            var result = new GeneratedEmbeddings<Embedding<float>>();
            foreach (var array in arrays.EnumerateArray())
            {
                if (array.ValueKind != JsonValueKind.Array || array.GetArrayLength() != profile.Dimensions) throw new JsonException();
                var vector = array.EnumerateArray().Select(v => v.GetSingle()).ToArray();
                if (!MemoryVectors.Valid(vector, profile.Dimensions)) throw new JsonException();
                result.Add(new(vector) { ModelId = profile.Model, CreatedAt = clock.GetUtcNow() });
            }
            bounded.Token.ThrowIfCancellationRequested();
            return result;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        { throw new MemoryIndexException(MemoryFailure.Unavailable, "The local embedding request exceeded its acquisition budget."); }
        catch (Exception error) when (error is JsonException or HttpRequestException or KeyNotFoundException or InvalidOperationException or FormatException)
        { throw new MemoryIndexException(MemoryFailure.Unavailable, "The local embedding response is unavailable or invalid."); }
    }

    private static async Task<JsonDocument> ReadAsync(HttpResponseMessage response, CancellationToken ct)
    {
        response.EnsureSuccessStatusCode();
        const int limit = 2 * 1024 * 1024;
        if (response.Content.Headers.ContentLength is > limit) throw new JsonException();
        await using var stream = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        using var body = new MemoryStream();
        var buffer = new byte[8192];
        while (true)
        {
            var count = await stream.ReadAsync(buffer, ct).ConfigureAwait(false);
            if (count == 0) break;
            if (body.Length + count > limit) throw new JsonException();
            body.Write(buffer, 0, count);
        }
        var document = JsonDocument.Parse(body.GetBuffer().AsMemory(0, checked((int)body.Length)), new() { MaxDepth = 32 });
        try { UniqueProperties(document.RootElement); return document; }
        catch { document.Dispose(); throw; }
    }

    private static void UniqueProperties(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in element.EnumerateObject())
            {
                if (!names.Add(property.Name)) throw new JsonException();
                UniqueProperties(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
            foreach (var value in element.EnumerateArray()) UniqueProperties(value);
    }

    public object? GetService(Type serviceType, object? serviceKey = null) => serviceKey is null && serviceType == typeof(EmbeddingGeneratorMetadata) ? metadata :
        serviceKey is null && serviceType == typeof(OllamaMemoryEmbeddings) ? this : null;
    public void Dispose() => client.Dispose();
}
