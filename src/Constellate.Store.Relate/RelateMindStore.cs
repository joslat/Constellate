using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Neo4j.Driver;

namespace Constellate.Store.Relate;

public sealed record RelateStoreOptions(string Workspace, bool Replay = false,
    string? MindDirectory = null, string? RelateBinaryPath = null, WorkspaceBootstrap? Bootstrap = null,
    SharedMindSourceBinding? SharedMind = null);

/// <summary>One workspace, one host-owned writer. Domain changes and their immutable event commit together.</summary>
public sealed partial class RelateMindStore : IMindStore, IAsyncDisposable
{
    private readonly IDriver driver;
    private readonly RelateStoreOptions options;
    private readonly SemaphoreSlim writer = new(1, 1);
    private SharedMindSourceBinding? sharedMind;

    private RelateMindStore(IDriver driver, RelateStoreOptions options)
    {
        this.driver = driver;
        this.options = options;
        sharedMind = options.SharedMind;
    }

    public static async Task<RelateMindStore> OpenAsync(IDriver driver, RelateStoreOptions options, CancellationToken ct = default)
    {
        SceneEventValidation.Identifier(options.Workspace);
        var store = new RelateMindStore(driver, options);
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        try { await store.InitializeAsync(ct); }
        catch (Exception error) when (error is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            RunLog.Error("store", "open-failed", "The ledger store did not open.", error, ("replay", options.Replay), ("ms", RunLog.Since(started)));
            throw;
        }
        RunLog.Info("store", "opened", "The ledger store is open.", ("schemaVersion", store.schemaFound is { } found ? (object)found : "new"),
            ("schemaNow", SchemaVersion), ("replay", options.Replay), ("sharedMind", options.SharedMind is not null), ("ms", RunLog.Since(started)));
        return store;
    }

    /// <summary>The ledger schema version this store writes (src/Constellate.Contracts/schema.cypher).</summary>
    internal const long SchemaVersion = 2;
    private long? schemaFound;

    private async Task InitializeAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await using var session = driver.AsyncSession();
        var versions = await Rows(session, "MATCH (s:ConstellateSchema {id:'constellate-ledger'}) RETURN s.version AS version,s.workspace AS workspace");
        if (versions.Count > 1 || versions.Any(row => row["version"].As<long>() is not (1 or 2)))
            throw Error(MindStoreError.DataIntegrityError, "Unsupported ledger schema version; store was not modified.");
        if (versions.Count == 1) schemaFound = versions[0]["version"].As<long>();
        var bindings = await Rows(session, "MATCH (e:SceneEvent) RETURN DISTINCT e.workspace AS workspace");
        if (versions.Concat(bindings).Any(row => row["workspace"] is not null && row["workspace"].As<string>() != options.Workspace))
            throw Error(MindStoreError.Forbidden, "This store is durably bound to a different workspace.");
        if (options.Replay)
        {
            var existing = await Rows(session, "MATCH (n) WHERE NOT n:ConstellateSchema RETURN count(n) AS count");
            if (existing.Single()["count"].As<long>() != 0)
                throw Error(MindStoreError.Conflict, "Replay requires an empty isolated store.");
        }
        var workspaces = await Rows(session, "MATCH (w:Workspace) RETURN w.id AS id");
        if (workspaces.Any(row => row["id"].As<string>() != options.Workspace))
            throw Error(MindStoreError.Forbidden, "This store belongs to a different workspace.");
        if (options.MindDirectory is not null && sharedMind is null)
            throw Error(MindStoreError.Forbidden, "Shared-mind export requires a verified source binding.");
        if (sharedMind is not null)
        {
            if (options.Replay || sharedMind.Identity.Workspace != options.Workspace || options.MindDirectory is null ||
                !GitWorkspaceDiscovery.SamePath(options.MindDirectory, sharedMind.MindDirectory)) throw GitWorkspaceDiscovery.Conflict();
            await sharedMind.ValidateAsync(ct);
            var sources = await Rows(session, "MATCH (s:SharedMindSource {workspace:$workspace,source:$source}) RETURN s.identity AS identity,s.directory AS directory",
                new { workspace = options.Workspace, source = sharedMind.Identity.SourceId });
            if (sources.Count > 1) throw Error(MindStoreError.DataIntegrityError, "Shared-mind source identity is ambiguous.");
            if (sources.Count == 1)
            {
                sharedMind = await sharedMind.WithPinnedAsync(JsonSerializer.Deserialize<MindSourceIdentity>(sources[0]["identity"].As<string>())!, ct);
                if (!GitWorkspaceDiscovery.SamePath(sources[0]["directory"].As<string>(), options.MindDirectory)) throw GitWorkspaceDiscovery.Conflict();
            }
            else await sharedMind.ValidateInitialHeadAsync(ct);
            var pending = await Rows(session, "MATCH (e:SceneEvent {workspace:$workspace}) WHERE e.export IN ['pending','conflict'] RETURN e.exportSource AS source",
                new { workspace = options.Workspace });
            if (pending.Any(row => row["source"] is null || row["source"].As<string>() != sharedMind.Identity.SourceId) || pending.Count != 0 && sources.Count != 1)
                throw Error(MindStoreError.Conflict, "Pending export has no verified original source.");
        }
        var migrating = versions.Count == 1 && versions[0]["version"].As<long>() == 1;
        if (migrating && sharedMind is null) throw Error(MindStoreError.Conflict, "Schema migration requires a verified original source.");
        using var resource = Assembly.GetExecutingAssembly().GetManifestResourceStream("Constellate.Store.Relate.schema.cypher")
            ?? throw new InvalidOperationException("Missing embedded schema.");
        using var reader = new StreamReader(resource);
        var schema = string.Join('\n', (await reader.ReadToEndAsync(ct)).Split('\n').Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)));
        foreach (var statement in schema.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            ct.ThrowIfCancellationRequested();
            await (await session.RunAsync(statement)).ConsumeAsync();
        }
        await Run(session, "MATCH (s:ConstellateSchema {id:'constellate-ledger'}) SET s.workspace=$workspace", new { workspace = options.Workspace });
        if (migrating) await WriteAsync(async tx =>
        {
            await Run(tx, "MATCH (s:ConstellateSchema {id:'constellate-ledger'}) WHERE s.version=1 SET s.version=2,s.lifecycleVersion=coalesce(s.lifecycleVersion,0)");
            return true;
        }, ct);
        if (options.Bootstrap is not null)
        {
            await InitializeWorkspaceAsync(options.Bootstrap, ct);
        }
        if (sharedMind is not null) await RecoverExportsAsync(ct);
    }

    public async Task<RecordedEvent> RecordAsync(SceneEvent observed, EventContext context, CancellationToken ct)
    {
        ValidateContext(observed, context);
        if (!options.Replay && observed.Kind == SceneKind.RuleRetractionChanged &&
            Text(observed.Payload, "action") == RuleRetractionEvent.Activate)
            throw Error(MindStoreError.Forbidden, "Use the verified pull request route for retraction activation.");
        if (!options.Replay && observed.Kind == SceneKind.ToolReturned && observed.Payload.TryGetProperty("OverseerCommand", out _))
            throw Error(MindStoreError.Forbidden, "An Overseer packet requires the original scoped rule lookup.");
        var recorded = await WriteAsync(tx => RecordInTransactionAsync(tx, observed, context, ct), ct);
        if (recorded.Metadata.Export is ExportStatus.Pending or ExportStatus.Conflict) await TryExportAsync(recorded, ct);
        return (await ReadRecordedAsync(recorded.Event.SourceId, ct))!;
    }

    private void ValidateContext(SceneEvent observed, EventContext context)
    {
        _ = SceneEventJson.Serialize(observed); // Includes strict payload and size validation below.
        if (Encoding.UTF8.GetByteCount(SceneEventJson.Serialize(observed)) > ContractLimits.MaxIngressBytes)
            throw Error(MindStoreError.PayloadTooLarge, "Event exceeds the ingress limit.");
        context.ValidateScope(observed);
        if (observed.Workspace != options.Workspace)
            throw Error(MindStoreError.Forbidden, "Event belongs to another workspace.");
        if (options.Replay ? observed.Seq <= 0 : observed.Seq != 0)
            throw Error(MindStoreError.Forbidden, "Sequence does not match the configured ingestion mode.");
        if (!options.Replay && context.Capabilities.HasFlag(EventCapabilities.Bootstrap))
            throw Error(MindStoreError.Forbidden, "Replay bootstrap is unavailable in live mode.");
    }

    private async Task<RecordedEvent> RecordInTransactionAsync(IAsyncQueryRunner tx, SceneEvent observed, EventContext context, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        // Run/member ownership is current authorization, including access to an old receipt.
        if (context.CanProject(observed) && IsRunObservation(observed))
            await ValidateRunAccessAsync(tx, observed, context);
        var worktree = observed.Kind == SceneKind.WorktreeObserved && context.CanProject(observed);
        var hasWorktree = worktree && await ValidateWorktreeAccessAsync(tx, observed, context);
        var artifactCommit = observed.Kind == SceneKind.ArtifactCommitObserved && context.CanProject(observed);
        var membership = artifactCommit ? await ValidateArtifactCommitAccessAsync(tx, observed, context) : null;
        var previous = await Rows(tx, "MATCH (e:SceneEvent {workspace:$workspace,sourceId:$source}) RETURN e", new { workspace = options.Workspace, source = observed.SourceId });
        var content = SceneEventJson.CanonicalContent(observed, context.NormalizedHow);
        if (previous.Count != 0)
        {
            var node = previous.Single()["e"].As<INode>();
            if (node["owner"].As<string>() != context.SourceOwner)
                throw Error(MindStoreError.Forbidden, "Event identity belongs to a different source owner.");
            if (node["projection"].As<string>() == "applied" && !context.CanProject(observed))
                throw Error(MindStoreError.Forbidden, "Current source capabilities cannot access this projected receipt.");
            if (worktree && node["projection"].As<string>() == "applied" && !hasWorktree)
                throw Error(MindStoreError.DataIntegrityError, "Applied checkout observation lost its association.");
            if (options.Replay && node["seq"].As<long>() != observed.Seq)
                throw Error(MindStoreError.Conflict, "Replay identity cannot change its preserved sequence.");
            if (node["content"].As<string>() != content)
                throw Error(MindStoreError.Conflict, "Event identity already contains different content.");
            if (artifactCommit && node["projection"].As<string>() == "applied")
                RequireArtifactCommitAppliedEffect(membership, observed);
            return Recorded(node); // Never upgrade a raw-only retry.
        }
        if (!options.Replay && observed.Kind == SceneKind.CheckRecorded && context.Capabilities.HasFlag(EventCapabilities.Checks | EventCapabilities.HostIdentity))
        {
            var priorChecks = await Rows(tx, "MATCH (e:SceneEvent {workspace:$workspace,checkId:$check,projection:'applied'}) RETURN e",
                new { workspace = options.Workspace, check = Text(observed.Payload.GetProperty("Check"), "id") });
            if (priorChecks.Count > 1) throw Error(MindStoreError.DataIntegrityError, "Check has multiple authoritative event records.");
            if (priorChecks.Count == 1)
            {
                var node = priorChecks[0]["e"].As<INode>();
                var original = Recorded(node);
                if (node["owner"].As<string>() != context.SourceOwner || original.Event.Session != context.Session || original.Event.Harness != context.Harness)
                    throw Error(MindStoreError.Forbidden, "Check receipt belongs to a different registered source scope.");
                if (node["content"].As<string>() != content)
                    throw Error(MindStoreError.Conflict, "Check identity already contains different measured evidence.");
                return original;
            }
        }
        var state = (await Rows(tx, "MATCH (s:ConstellateSchema {id:'constellate-ledger'}) RETURN s.lastSeq AS seq, s.lastAt AS at")).Single();
        var last = state["seq"].As<long>();
        var seq = options.Replay ? observed.Seq : checked(last + 1);
        if (seq <= last) throw Error(MindStoreError.Conflict, "Replay sequence must increase.");
        var canonical = observed with { Seq = seq, How = context.NormalizedHow };
        var applied = context.CanProject(canonical);
        if (applied) applied = await ProjectAsync(tx, canonical, context, ct);
        // An approval of an item kept for one task stays in the working store (W5): it is not exported to .mind/.
        var taskItem = applied && canonical.Kind == SceneKind.InputAnswered && canonical.Payload.TryGetProperty("Decision", out var answered) &&
            (await DecisionScopeAsync(tx, Text(answered, "key")))?.Scope == DecisionScope.Task;
        var export = applied && !taskItem && (canonical.Kind == SceneKind.InputAnswered && canonical.Payload.TryGetProperty("Interaction", out _) ||
            !options.Replay && canonical.Kind == SceneKind.RuleRetractionChanged && Text(canonical.Payload, "action") == RuleRetractionEvent.Approve)
            ? ExportStatus.Pending : ExportStatus.NotApplicable;
        var late = state["at"] is not null && canonical.At < Date(state["at"]);
        var id = "event:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(options.Workspace + "\0" + canonical.SourceId))).ToLowerInvariant();
        var values = new
        {
            workspace = options.Workspace, source = canonical.SourceId, seq,
            json = SceneEventJson.Serialize(canonical), content, owner = context.SourceOwner,
            receipt = id, projection = applied ? "applied" : "raw-only", export = ExportName(export), late,
            exportSource = export == ExportStatus.Pending ? sharedMind?.Identity.SourceId : null,
            at = canonical.At.ToString("O"), composerWords = applied && context.Capabilities.HasFlag(EventCapabilities.ComposerWords),
            interaction = applied && canonical.Kind == SceneKind.TurnEnded && canonical.Payload.TryGetProperty("Interaction", out var words) ? Text(words, "id") : null,
            checkId = applied && canonical.Kind == SceneKind.CheckRecorded ? Text(canonical.Payload.GetProperty("Check"), "id") : null,
            artifactCommitKey = applied && canonical.Kind == SceneKind.ArtifactCommitObserved ? ArtifactCommitKey(context.ArtifactCommit!) : null,
            packetId = applied && canonical.Kind == SceneKind.ToolReturned && canonical.Payload.TryGetProperty("tool", out var tool) && tool.GetString() == "read_decision"
                ? Text(canonical.Payload.GetProperty("Packet"), "id") : null
        };
        await Run(tx, "CREATE (e:SceneEvent {workspace:$workspace,sourceId:$source,seq:$seq,json:$json,content:$content,owner:$owner,receipt:$receipt,projection:$projection,export:$export,late:$late,at:datetime($at),composerWords:$composerWords}) SET e.interaction=$interaction,e.checkId=$checkId,e.artifactCommitKey=$artifactCommitKey,e.exportSource=$exportSource,e.packetId=$packetId", values);
        if (applied) await LinkRecordedAsync(tx, canonical);
        await Run(tx, "MATCH (s:ConstellateSchema {id:'constellate-ledger'}) SET s.lastSeq=$seq, s.lastAt=CASE WHEN s.lastAt IS NULL OR s.lastAt < datetime($at) THEN datetime($at) ELSE s.lastAt END", values);
        return new(canonical, new(id, options.Workspace, canonical.SourceId, seq), new(applied ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly, export, late));
    }

    private async Task<T> WriteAsync<T>(Func<IAsyncQueryRunner, Task<T>> operation, CancellationToken ct)
    {
        await writer.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            IAsyncSession? session = null;
            IAsyncTransaction? tx = null;
            Exception? failure = null;
            var cleanupFailures = new List<(string Stage, Exception Error)>();
            T result = default!;
            try
            {
                session = driver.AsyncSession();
                tx = await session.BeginTransactionAsync().ConfigureAwait(false);
                ct.ThrowIfCancellationRequested();
                result = await operation(tx).ConfigureAwait(false);
                ct.ThrowIfCancellationRequested();
                await tx.CommitAsync().ConfigureAwait(false); // Stable identity retry resolves a lost reply, never an assumed rollback.
            }
            catch (Exception error)
            {
                failure = error;
                if (tx is not null)
                {
                    try { await tx.RollbackAsync().ConfigureAwait(false); }
                    catch (Exception cleanupError) { cleanupFailures.Add(("transaction.rollback", cleanupError)); }
                }
            }
            finally
            {
                if (tx is not null)
                {
                    try { await tx.DisposeAsync().ConfigureAwait(false); }
                    catch (Exception error) { cleanupFailures.Add(("transaction.dispose", error)); }
                }
                if (session is not null)
                {
                    try { await session.DisposeAsync().ConfigureAwait(false); }
                    catch (Exception error) { cleanupFailures.Add(("session.dispose", error)); }
                }
            }
            failure ??= cleanupFailures.FirstOrDefault().Error;
            if (failure is not null)
            {
                CleanupFailures.TryAttach(failure, cleanupFailures);
                ExceptionDispatchInfo.Capture(failure).Throw();
            }
            return result;
        }
        finally { writer.Release(); }
    }

    private async Task<List<IRecord>> ReadAsync(string query, object? parameters, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await using var session = driver.AsyncSession();
        return await Rows(session, query, parameters).WaitAsync(ct);
    }

    private async Task<RecordedEvent?> ReadRecordedAsync(string source, CancellationToken ct)
    {
        var rows = await ReadAsync("MATCH (e:SceneEvent {workspace:$workspace,sourceId:$source}) RETURN e", new { workspace = options.Workspace, source }, ct);
        return rows.Count == 0 ? null : Recorded(rows.Single()["e"].As<INode>());
    }

    private static RecordedEvent Recorded(INode node)
    {
        var observed = SceneEventJson.Deserialize(node["json"].As<string>());
        return new(observed, new(node["receipt"].As<string>(), observed.Workspace, observed.SourceId, observed.Seq),
            new(node["projection"].As<string>() == "applied" ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly,
                node["export"].As<string>() switch { "pending" => ExportStatus.Pending, "succeeded" => ExportStatus.Succeeded, "conflict" => ExportStatus.Conflict, _ => ExportStatus.NotApplicable },
                node["late"].As<bool>()));
    }

    private static string ExportName(ExportStatus status) => status switch
    {
        ExportStatus.Pending => "pending", ExportStatus.Succeeded => "succeeded", ExportStatus.Conflict => "conflict", _ => "not-applicable"
    };
    private static Task<List<IRecord>> Rows(IAsyncQueryRunner runner, string query, object? parameters = null) => RowsCore(runner, query, parameters);
    private static async Task<List<IRecord>> RowsCore(IAsyncQueryRunner runner, string query, object? parameters) =>
        await (await runner.RunAsync(query, parameters ?? new { })).ToListAsync();
    private static async Task Run(IAsyncQueryRunner runner, string query, object? parameters = null) =>
        _ = await (await runner.RunAsync(query, parameters ?? new { })).ConsumeAsync();
    private static DateTimeOffset Date(object value) => value.As<ZonedDateTime>().ToDateTimeOffset();
    private static MindStoreException Error(MindStoreError error, string message) => new(error, message);
    private static string Text(JsonElement value, string name) => value.GetProperty(name).GetString()!;
    private static string? OptionalText(JsonElement value, string name) => value.TryGetProperty(name, out var property) && property.ValueKind != JsonValueKind.Null ? property.GetString() : null;
    private static string NewId(string prefix) => prefix + Guid.NewGuid().ToString("N");
    public ValueTask DisposeAsync() { writer.Dispose(); return ValueTask.CompletedTask; } // Driver belongs to its process/composition owner.
}
