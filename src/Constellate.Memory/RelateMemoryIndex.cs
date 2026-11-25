using System.Text.Json;
using AgentMemory.Abstractions.Domain;
using AgentMemory.Abstractions.Options;
using AgentMemory.Abstractions.Repositories;
using AgentMemory.Abstractions.Services;
using AgentMemory.Neo4j.Infrastructure;
using Constellate.Contracts;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Neo4j.Driver;

namespace Constellate.Memory;

/// <summary>A rebuildable index, used only by the sole workspace Host owner. Does not own driver or embeddings.
/// Canonical inputs must be supplied in order; public event values alone do not establish authority.</summary>
public sealed class RelateMemoryIndex : IAsyncDisposable
{
    private readonly object sync = new();
    private readonly SemaphoreSlim serial = new(1);
    private readonly CancellationTokenSource closed = new();
    private readonly List<Task> operations = [];
    private readonly ServiceProvider services;
    private readonly IMessageRepository messages;
    private readonly EmbeddingProfile profile;
    private readonly IEmbeddingGenerator<string, Embedding<float>> embeddings;
    private readonly TimeProvider clock;
    private readonly string workspace;
    private readonly string partition;
    private Task? disposal;

    private RelateMemoryIndex(ServiceProvider services, string workspace, EmbeddingProfile profile,
        IEmbeddingGenerator<string, Embedding<float>> embeddings, TimeProvider clock)
    {
        this.services = services; this.workspace = workspace; this.profile = profile;
        this.embeddings = embeddings; this.clock = clock;
        partition = MemoryMetadata.Partition(workspace);
        messages = services.GetRequiredService<IMessageRepository>();
    }

    public static async Task<RelateMemoryIndex> OpenAsync(IDriver driver, string workspace, EmbeddingProfile profile,
        IEmbeddingGenerator<string, Embedding<float>> embeddings, CancellationToken ct = default, TimeProvider? clock = null)
    {
        ArgumentNullException.ThrowIfNull(driver); ArgumentNullException.ThrowIfNull(embeddings);
        SceneEventValidation.Identifier(workspace); profile.Validate(); ct.ThrowIfCancellationRequested();
        var registrations = new ServiceCollection();
        registrations.AddSingleton(driver); // externally-created instances are not disposed by this container
        registrations.AddSingleton<INeo4jTransactionRunner>(new BorrowedDriverTransactions(driver));
        registrations.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        registrations.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        registrations.AddSingleton<IOptions<MemoryOptions>>(Options.Create(new MemoryOptions
            { WorkingMemory = new() { Enabled = false } }));
        registrations.AddNeo4jAgentMemory(o => { o.Database = "neo4j"; o.EmbeddingDimensions = profile.Dimensions; });
        var services = registrations.BuildServiceProvider();
        try
        {
            var owner = new RelateMemoryIndex(services, workspace, profile, embeddings, clock ?? TimeProvider.System);
            await owner.InitializeAsync(ct).ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return owner;
        }
        catch { await services.DisposeAsync().ConfigureAwait(false); throw; }
    }

    private async Task InitializeAsync(CancellationToken ct)
    {
        Conversation? existing = null;
        await MemorySchemaStartup.RunAsync(async token =>
            { existing = await InspectCompatibilityAsync(token).ConfigureAwait(false); },
            services.GetRequiredService<ISchemaBootstrapper>().BootstrapAsync, ct).ConfigureAwait(false);
        var conversations = services.GetRequiredService<IConversationRepository>();
        var expected = new IndexManifest(1, workspace, partition, profile);
        if (existing is null)
        {
            var now = clock.GetUtcNow();
            await conversations.UpsertAsync(new Conversation
            {
                ConversationId = partition, SessionId = partition, CreatedAtUtc = now, UpdatedAtUtc = now,
                Metadata = MemoryMetadata.Write(expected)
            }, ct).ConfigureAwait(false);
            var saved = await conversations.GetByIdAsync(partition, ct).ConfigureAwait(false);
            if (saved is null || MemoryMetadata.Read<IndexManifest>(saved.Metadata) != expected)
                throw Rebuild("The workspace index manifest was not confirmed.");
        }
    }

    private async Task<Conversation?> InspectCompatibilityAsync(CancellationToken ct)
    {
        var runner = services.GetRequiredService<INeo4jTransactionRunner>();
        // Inspect before library bootstrap can create schema. No schema migration or destructive model switch.
        await runner.ReadAsync(async tx =>
        {
            var cursor = await tx.RunAsync("SHOW VECTOR INDEXES YIELD name, options RETURN name, options['indexConfig']['vector.dimensions'] AS dimensions").ConfigureAwait(false);
            foreach (var row in await cursor.ToListAsync().ConfigureAwait(false))
                if (row["dimensions"] is null || row["dimensions"].As<long>() != profile.Dimensions)
                    throw Rebuild("Existing vector indexes require an explicit compatible rebuild.");
            cursor = await tx.RunAsync("MATCH (m:Message) WHERE m.embedding IS NOT NULL RETURN m.metadata AS metadata LIMIT 10001").ConfigureAwait(false);
            var rows = await cursor.ToListAsync().ConfigureAwait(false);
            if (rows.Count > 10000) throw Rebuild("Existing memory exceeds the bounded profile inspection.");
            foreach (var row in rows)
            {
                var metadata = DecodeMetadata(row["metadata"]);
                var provenance = MemoryMetadata.Read<MessageProvenance>(metadata);
                if (provenance.Format != 1 || provenance.Profile != profile)
                    throw Rebuild("Existing message embeddings have an incompatible or unreported profile.");
            }
            return true;
        }, ct).ConfigureAwait(false);

        var conversations = services.GetRequiredService<IConversationRepository>();
        var existing = await conversations.GetByIdAsync(partition, ct).ConfigureAwait(false);
        var expected = new IndexManifest(1, workspace, partition, profile);
        if (existing is not null)
        {
            if (existing.SessionId != partition || MemoryMetadata.Read<IndexManifest>(existing.Metadata) != expected)
                throw Rebuild("The workspace index manifest needs an explicit rebuild or repair.");
        }
        else if ((await messages.GetAllBySessionAsync(partition, ct).ConfigureAwait(false)).Count != 0)
            throw Rebuild("The workspace manifest is missing while messages survive.");

        return existing;
    }

    public Task<IndexResult> IndexAsync(RecordedEvent source, CancellationToken ct = default)
    {
        var snapshot = source with { Event = source.Event with { Payload = source.Event.Payload.Clone() } };
        return RunAsync(token => IndexCoreAsync(snapshot, token), ct);
    }

    /// <summary>Restores missing messages under the unchanged profile. Supply canonical pages in order.
    /// Existing messages are checked and skipped. Does not delete rows or change embedding profiles.</summary>
    public Task<IReadOnlyList<IndexResult>> RepairAsync(IReadOnlyList<RecordedEvent> canonical, CancellationToken ct = default)
    {
        var snapshot = canonical.Select(e => e with { Event = e.Event with { Payload = e.Event.Payload.Clone() } }).ToArray();
        return RunAsync<IReadOnlyList<IndexResult>>(async token =>
        {
            var result = new List<IndexResult>();
            long previous = 0;
            foreach (var e in snapshot)
            {
                if (e.Event.Seq <= previous) throw new MemoryIndexException(MemoryFailure.InvalidSource, "Repair requires canonical sequence order.");
                previous = e.Event.Seq;
                result.Add(await IndexCoreAsync(e, token).ConfigureAwait(false));
            }
            return result;
        }, ct);
    }

    private async Task<IndexResult> IndexCoreAsync(RecordedEvent recorded, CancellationToken ct)
    {
        var source = MemoryMetadata.Source(recorded, workspace);
        if (source is null) return new(IndexDisposition.NotApplicable, null);
        var existing = await messages.GetByIdAsync(source.InteractionId, ct).ConfigureAwait(false);
        if (existing is not null)
        {
            var original = ValidateMessage(existing);
            if (!MemoryMetadata.SameInteraction(original, source) || source.Sequence < original.Sequence ||
                source.Sequence == original.Sequence && !MemoryMetadata.SameCanonicalSource(source, original))
                throw new MemoryIndexException(MemoryFailure.Conflict, "The Interaction identity has conflicting source content or ordering.");
            return new(IndexDisposition.AlreadyIndexed, source.InteractionId);
        }
        var vector = await EmbedAsync(source.Text, ct).ConfigureAwait(false);
        await messages.AddAsync(new Message
        {
            MessageId = source.InteractionId, ConversationId = partition, SessionId = partition,
            Role = source.Author, Content = source.Text, TimestampUtc = source.InteractionAt,
            Embedding = vector, Metadata = MemoryMetadata.Write(new MessageProvenance(1, source, profile, clock.GetUtcNow()))
        }, ct).ConfigureAwait(false);
        var confirmed = await messages.GetByIdAsync(source.InteractionId, ct).ConfigureAwait(false);
        if (confirmed is null || ValidateMessage(confirmed) != source)
            throw new MemoryIndexException(MemoryFailure.Unavailable, "The indexed Interaction was not confirmed.");
        return new(IndexDisposition.Indexed, source.InteractionId);
    }

    public Task<IReadOnlyList<MemoryMatch>> SearchAsync(string query, int limit = 10, CancellationToken ct = default) =>
        RunAsync<IReadOnlyList<MemoryMatch>>(async token =>
        {
            if (limit is < 1 or > 32) throw new ArgumentOutOfRangeException(nameof(limit));
            var vector = await EmbedAsync(query, token).ConfigureAwait(false);
            var results = await messages.SearchByVectorAsync(vector, partition, limit, cancellationToken: token).ConfigureAwait(false);
            return results.Select(hit =>
            {
                if (!double.IsFinite(hit.Score)) throw Rebuild("The search returned an invalid similarity.");
                return new MemoryMatch(ValidateMessage(hit.Message), hit.Score);
            }).ToArray();
        }, ct);

    private MemoryTurn ValidateMessage(Message message)
    {
        var metadata = MemoryMetadata.Read<MessageProvenance>(message.Metadata);
        var source = metadata.Source;
        if (metadata.Format != 1 || metadata.Profile != profile || metadata.IndexedAt == default || source is null ||
            source.Workspace != workspace || message.SessionId != partition || message.ConversationId != partition ||
            message.MessageId != source.InteractionId || message.Content != source.Text ||
            message.Role != source.Author || message.TimestampUtc != source.InteractionAt || source.Sequence <= 0 ||
            !MemoryVectors.Valid(message.Embedding, profile.Dimensions) ||
            message.InvalidatedAtUtc is not null)
            throw Rebuild("A stored message conflicts with its durable provenance or embedding profile.");
        try { MemoryMetadata.ValidateTurn(source); }
        catch (Exception error) when (error is MindStoreException or MemoryIndexException or ArgumentException)
        { throw Rebuild("A stored message has incomplete canonical provenance."); }
        return source;
    }

    private async Task<float[]> EmbedAsync(string text, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(text) || System.Text.Encoding.UTF8.GetByteCount(text) > 65536)
            throw new ArgumentException("Memory text must be nonempty and at most 65536 UTF-8 bytes.", nameof(text));
        GeneratedEmbeddings<Embedding<float>> result;
        try { result = await embeddings.GenerateAsync([text], cancellationToken: ct).ConfigureAwait(false); }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (MemoryIndexException) { throw; }
        catch (Exception) { throw new MemoryIndexException(MemoryFailure.Unavailable, "The configured embedding source is unavailable."); }
        ct.ThrowIfCancellationRequested();
        if (result.Count != 1 || !MemoryVectors.Valid(result[0].Vector.Span, profile.Dimensions) ||
            result[0].ModelId is { } model && model != profile.Model)
            throw new MemoryIndexException(MemoryFailure.Unavailable, "The embedding response does not match the configured profile.");
        return result[0].Vector.ToArray();
    }

    private Task<T> RunAsync<T>(Func<CancellationToken, Task<T>> work, CancellationToken caller)
    {
        lock (sync)
        {
            ObjectDisposedException.ThrowIf(disposal is not null, this);
            var admitted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var original = Task.Run(async () =>
            {
                await admitted.Task.ConfigureAwait(false);
                using var linked = CancellationTokenSource.CreateLinkedTokenSource(caller, closed.Token);
                await serial.WaitAsync(linked.Token).ConfigureAwait(false);
                try
                {
                    var result = await work(linked.Token).ConfigureAwait(false);
                    lock (sync) { linked.Token.ThrowIfCancellationRequested(); return result; }
                }
                catch { linked.Token.ThrowIfCancellationRequested(); throw; }
                finally { serial.Release(); }
            });
            operations.RemoveAll(t => t.IsCompleted);
            operations.Add(original);
            admitted.SetResult();
            return original;
        }
    }

    public ValueTask DisposeAsync()
    {
        lock (sync)
        {
            if (disposal is null)
            {
                var originals = operations.ToArray();
                var published = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                disposal = Task.Run(async () =>
                {
                    await published.Task.ConfigureAwait(false);
                    var cancellationFailed = false;
                    try { closed.Cancel(); }
                    catch (AggregateException) { cancellationFailed = true; }
                    try
                    {
                        try { await Task.WhenAll(originals).ConfigureAwait(false); }
                        catch { /* Results remain on the original caller tasks. */ }
                        await services.DisposeAsync().ConfigureAwait(false);
                    }
                    finally { serial.Dispose(); closed.Dispose(); }
                    if (cancellationFailed)
                        throw new MemoryIndexException(MemoryFailure.Unavailable, "Memory closed after a cancellation callback failed; original work was joined.");
                });
                published.SetResult();
            }
            return new(disposal);
        }
    }

    private static IReadOnlyDictionary<string, object> DecodeMetadata(object? value)
    {
        try { return JsonSerializer.Deserialize<Dictionary<string, object>>(value?.As<string>() ?? "") ?? throw new JsonException(); }
        catch (JsonException) { throw Rebuild("Existing memory has missing or invalid durable metadata."); }
    }
    private static MemoryIndexException Rebuild(string message) => new(MemoryFailure.RebuildRequired, message);
}
