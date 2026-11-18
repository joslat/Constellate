using System.Net;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Xunit;

namespace Constellate.Memory.Tests;

public sealed class OllamaMemoryEmbeddingsTests
{
    private static readonly EmbeddingProfile Profile = new("ollama", "controlled-model", 3, new('a', 64));
    private static readonly Uri Endpoint = new("http://127.0.0.1:11434/");
    private static string Tags => JsonSerializer.Serialize(new { models = new[] { new { name = Profile.Model, digest = Profile.ExpectedDigest } } });

    [Fact]
    public async Task ExactTextsAndExplicitNoTruncationUseOnlyTagsAndEmbedWithValidatedShape()
    {
        var requests = new List<string>();
        using var transport = new Handler(async (request, ct) =>
        {
            requests.Add(request.Method + " " + request.RequestUri!.AbsolutePath);
            Assert.Empty(request.Headers);
            if (request.Method == HttpMethod.Get) return Json(Tags);
            using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(ct));
            Assert.Equal("  λ\r\n🙂  ", body.RootElement.GetProperty("input")[0].GetString());
            Assert.False(body.RootElement.GetProperty("truncate").GetBoolean());
            Assert.Equal(0, body.RootElement.GetProperty("keep_alive").GetInt32());
            Assert.Equal(Profile.Model, body.RootElement.GetProperty("model").GetString());
            return Json("{\"model\":\"controlled-model\",\"embeddings\":[[0.5,0,1]]}");
        });
        using var provider = new OllamaMemoryEmbeddings(Endpoint, Profile, transport, TimeSpan.FromSeconds(1));
        var output = await provider.GenerateAsync(["  λ\r\n🙂  "]);
        Assert.Equal(new[] { .5f, 0, 1 }, Assert.Single(output).Vector.ToArray());
        Assert.Equal(new[] { "GET /api/tags", "POST /api/embed" }, requests);
        Assert.Equal(Profile.Model, provider.GetService<EmbeddingGeneratorMetadata>()!.DefaultModelId);
    }

    [Theory]
    [InlineData("https://127.0.0.1/")]
    [InlineData("http://example.com/")]
    [InlineData("http://name:secret@127.0.0.1/")]
    [InlineData("http://127.0.0.1/path")]
    [InlineData("http://127.0.0.1/?query=value")]
    public void NonLoopbackOrNonOriginConfigurationIsRefused(string endpoint) =>
        Assert.Throws<ArgumentException>(() => new OllamaMemoryEmbeddings(new(endpoint), Profile));

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"model\":\"other\",\"embeddings\":[[1,0,0]]}")]
    [InlineData("{\"model\":\"controlled-model\",\"embeddings\":[]}")]
    [InlineData("{\"model\":\"controlled-model\",\"embeddings\":[[1,0]]}")]
    [InlineData("{\"model\":\"controlled-model\",\"embeddings\":[[1e100,0,0]]}")]
    [InlineData("{\"model\":\"controlled-model\",\"model\":\"controlled-model\",\"embeddings\":[[1,0,0]]}")]
    [InlineData("{\"model\":\"controlled-model\",\"embeddings\":[[\"1\",0,0]]}")]
    public async Task MalformedOrContradictoryEmbeddingResponsesAreUnavailable(string response)
    {
        using var provider = new OllamaMemoryEmbeddings(Endpoint, Profile,
            new Handler((request, _) => Task.FromResult(Json(request.Method == HttpMethod.Get ? Tags : response))), TimeSpan.FromSeconds(1));
        var error = await Assert.ThrowsAsync<MemoryIndexException>(() => provider.GenerateAsync(["query"]));
        Assert.Equal(MemoryFailure.Unavailable, error.Failure);
        Assert.DoesNotContain(response, error.Message);
    }

    [Fact]
    public async Task DigestMismatchRefusesBeforeEmbeddingAndOversizedBodyIsBounded()
    {
        var calls = 0;
        using (var provider = new OllamaMemoryEmbeddings(Endpoint, Profile, new Handler((_, _) =>
        {
            calls++;
            return Task.FromResult(Json(Tags.Replace(new string('a', 64), new string('b', 64), StringComparison.Ordinal)));
        }), TimeSpan.FromSeconds(1)))
            await Assert.ThrowsAsync<MemoryIndexException>(() => provider.GenerateAsync(["query"]));
        Assert.Equal(1, calls);
        using var oversized = new OllamaMemoryEmbeddings(Endpoint, Profile,
            new Handler((_, _) => Task.FromResult(Json(new(' ', 2 * 1024 * 1024 + 1)))), TimeSpan.FromSeconds(1));
        await Assert.ThrowsAsync<MemoryIndexException>(() => oversized.GenerateAsync(["query"]));
    }

    [Fact]
    public async Task CallerCancellationAndInternalDeadlineRemainDifferentAndLateReplyCannotSucceed()
    {
        using var deadline = new OllamaMemoryEmbeddings(Endpoint, Profile, new Handler(async (_, ct) =>
        { await Task.Delay(Timeout.InfiniteTimeSpan, ct); return Json(Tags); }), TimeSpan.FromMilliseconds(30));
        Assert.Equal(MemoryFailure.Unavailable, (await Assert.ThrowsAsync<MemoryIndexException>(() => deadline.GenerateAsync(["query"]))).Failure);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var caller = new CancellationTokenSource();
        using var provider = new OllamaMemoryEmbeddings(Endpoint, Profile, new Handler(async (_, _) =>
        { entered.SetResult(); await release.Task; return Json(Tags); }), TimeSpan.FromSeconds(1));
        var original = provider.GenerateAsync(["query"], cancellationToken: caller.Token);
        await entered.Task;
        caller.Cancel();
        Assert.False(original.IsCompleted);
        release.SetResult();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => original);
    }

    [Fact]
    public async Task InvalidOrOversizedTextAndPerRequestModelChangesDoNotSend()
    {
        var calls = 0;
        using var provider = new OllamaMemoryEmbeddings(Endpoint, Profile, new Handler((_, _) =>
        { calls++; return Task.FromResult(Json(Tags)); }), TimeSpan.FromSeconds(1));
        await Assert.ThrowsAsync<ArgumentException>(() => provider.GenerateAsync([new string('x', 65537)]));
        await Assert.ThrowsAsync<ArgumentException>(() => provider.GenerateAsync(["query"], new() { ModelId = "other" }));
        Assert.Equal(0, calls);
    }

    private static HttpResponseMessage Json(string json) => new(HttpStatusCode.OK) { Content = new StringContent(json) };
    private sealed class Handler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request, cancellationToken);
    }
}
