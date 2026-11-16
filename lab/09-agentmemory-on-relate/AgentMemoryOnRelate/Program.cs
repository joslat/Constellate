// AgentMemory for .NET, as published, against `relate serve` over Bolt.
// Arguments: <bolt uri> <user> <password>
// Every step runs on its own and reports OK or FAIL, so one gap does not hide the next.
using AgentMemory.Abstractions.Domain;
using AgentMemory.Abstractions.Services;
using AgentMemory.Core;
using AgentMemory.Core.Stubs;
using AgentMemory.Neo4j.Infrastructure;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

var uri = args.Length > 0 ? args[0] : "bolt://127.0.0.1:17688";
var user = args.Length > 1 ? args[1] : "constellate";
var pass = args.Length > 2 ? args[2] : "lab-only";
const int Dim = 16;

var services = new ServiceCollection();
services.AddLogging(b => b.AddSimpleConsole(o => o.SingleLine = true).SetMinimumLevel(LogLevel.Error));
services.AddNeo4jAgentMemory(o => { o.Uri = uri; o.Username = user; o.Password = pass; o.EmbeddingDimensions = Dim; });
services.AddAgentMemoryCore(_ => { });
services.AddSingleton(TimeProvider.System);
services.AddSingleton<IIdGenerator, GuidIdGenerator>();
services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(new HashEmbeddings(Dim));
await using var root = services.BuildServiceProvider();

int ok = 0, failed = 0;
async Task Step(string name, Func<Task<string>> run)
{
    try { var detail = await run(); ok++; Console.WriteLine($"OK    {name}{(detail.Length > 0 ? ": " + detail : "")}"); }
    catch (Exception ex)
    {
        failed++; var e = ex; while (e.InnerException is not null) e = e.InnerException;
        var msg = e.Message.ReplaceLineEndings(" "); Console.WriteLine($"FAIL  {name}: {e.GetType().Name}: {msg[..Math.Min(300, msg.Length)]}");
    }
}

await Step("bootstrap the schema (constraints, indexes, vector indexes, migrations)", async () =>
{
    await root.GetRequiredService<ISchemaBootstrapper>().BootstrapAsync(); return "";
});

await using var scope = root.CreateAsyncScope();
var sp = scope.ServiceProvider;
var now = DateTimeOffset.UtcNow;
var run = Guid.NewGuid().ToString("N")[..8];
string conv = $"conv-{run}", sess = $"sess-{run}", f1 = $"fact-r1-{run}", f2 = $"fact-r2-{run}";
float[] E(string s) => HashEmbeddings.Vector(s, Dim);

IShortTermMemoryService? shortTerm = null; ILongTermMemoryService? longTerm = null;
await Step("resolve the short-term and long-term services", () =>
{
    shortTerm = sp.GetRequiredService<IShortTermMemoryService>(); longTerm = sp.GetRequiredService<ILongTermMemoryService>(); return Task.FromResult("");
});
if (shortTerm is null || longTerm is null) { Console.WriteLine("stopping: services did not resolve"); return 1; }

await Step("add a conversation and two messages", async () =>
{
    await shortTerm.AddConversationAsync(conv, sess, "jose");
    foreach (var (role, text) in new[] { ("user", "The importer must save each row and its checkpoint together."), ("assistant", "Understood. One transaction for the row and the cursor.") })
        await shortTerm.AddMessageAsync(new Message { MessageId = Guid.NewGuid().ToString("N"), ConversationId = conv, SessionId = sess, Role = role, Content = text, TimestampUtc = DateTimeOffset.UtcNow, Embedding = E(text) });
    return "";
});
await Step("read the messages back", async () => $"{(await shortTerm.GetRecentMessagesAsync(sess)).Count} message(s)");
await Step("search messages by vector", async () =>
{
    var hits = await shortTerm.SearchMessagesAsync(sessionId: sess, queryEmbedding: E("save each row and its checkpoint together"), limit: 3);
    return $"{hits.Count} hit(s)";
});

await Step("add an entity", async () =>
{
    await longTerm.AddEntityAsync(new Entity { EntityId = $"ent-{run}", Name = "ImportBatch", Type = "OBJECT", Confidence = 0.95, CreatedAtUtc = now, Embedding = E("ImportBatch importer") }); return "";
});
await Step("add two facts", async () =>
{
    await longTerm.AddFactAsync(new Fact { FactId = f1, Subject = "importer", Predicate = "saves", Object = "the cursor, then the row", Confidence = 0.9, CreatedAtUtc = now, Embedding = E("importer saves the cursor then the row") });
    await longTerm.AddFactAsync(new Fact { FactId = f2, Subject = "importer", Predicate = "saves", Object = "each row and its checkpoint together", Confidence = 0.95, CreatedAtUtc = now, Embedding = E("importer saves each row and its checkpoint together") });
    return "";
});
await Step("supersede the first fact with the second", async () => $"returned {await longTerm.SupersedeFactAsync(f1, f2)}");
await Step("read facts by subject", async () => string.Join(" | ", (await longTerm.GetFactsBySubjectAsync("importer")).Select(f => f.Object)));
await Step("search facts by vector", async () =>
{
    var hits = await longTerm.SearchFactsAsync(E("importer saves each row and its checkpoint together"), 5);
    return hits.Count == 0 ? "0 hits" : $"{hits.Count} hit(s), first: {hits[0].Object}";
});
await Step("add a preference and search it", async () =>
{
    await longTerm.AddPreferenceAsync(new Preference { PreferenceId = $"pref-{run}", Category = "coding", PreferenceText = "Prefers one transaction per unit of work", Confidence = 0.9, CreatedAtUtc = now, Embedding = E("one transaction per unit of work") });
    return $"{(await longTerm.SearchPreferencesAsync(E("one transaction per unit of work"), 3)).Count} hit(s)";
});
await Step("search entities by vector", async () => $"{(await longTerm.SearchEntitiesAsync(E("ImportBatch importer"), 3)).Count} hit(s)");
await Step("assemble recall for a query (the full read path)", async () =>
{
    var recall = sp.GetRequiredService<IMemoryRecall>();
    var result = await recall.RecallAsync(new RecallRequest { SessionId = sess, Query = "how does the importer save its checkpoint?" });
    return result is null ? "null" : result.GetType().Name;
});

Console.WriteLine($"\n{ok} step(s) passed, {failed} failed");
return failed == 0 ? 0 : 2;

sealed class HashEmbeddings(int dim) : IEmbeddingGenerator<string, Embedding<float>>
{
    public static float[] Vector(string text, int dim)
    {
        var v = new float[dim];
        foreach (var word in text.ToLowerInvariant().Split([' ', ',', '.', '?', '!'], StringSplitOptions.RemoveEmptyEntries))
        {
            uint h = 2166136261; foreach (var c in word) { h ^= c; h *= 16777619; }
            v[h % (uint)dim] += 1f;
        }
        var norm = MathF.Sqrt(v.Sum(x => x * x)); if (norm > 0) for (var i = 0; i < dim; i++) v[i] /= norm; else v[0] = 1f;
        return v;
    }
    public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(IEnumerable<string> values, EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default) =>
        Task.FromResult(new GeneratedEmbeddings<Embedding<float>>(values.Select(t => new Embedding<float>(Vector(t, dim)))));
    public object? GetService(Type serviceType, object? serviceKey = null) => serviceType.IsInstanceOfType(this) ? this : null;
    public void Dispose() { }
}
