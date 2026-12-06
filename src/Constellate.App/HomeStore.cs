using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Constellate.Store.Relate;
using Neo4j.Driver;

namespace Constellate.App;

/// <summary>One statement the app runs against the home store. The text is a constant; every value travels as a parameter.</summary>
internal sealed record HomeStatement(string Name, string Cypher);

/// <summary>A reference a personal rule keeps to where its words came from: one revision of one rule in one workspace,
/// with the words as they were when the owner promoted it.</summary>
internal sealed record PersonalInstance(string Id, string Workspace, string? WorkspaceName, string Key, string Revision, string Words, string? PromotedAt);

/// <summary>A sentence the owner chose to keep. Its words are those of its latest promotion; earlier words stay on its instances.</summary>
internal sealed record PersonalItem(string Id, string Words, string? PromotedAt, IReadOnlyList<PersonalInstance> Instances)
{
    /// <summary>The kind it was kept with (W5): a rule, a preference or a practice. An item kept before kinds were stored is a rule.</summary>
    internal string Kind { get; init; } = Constellate.Contracts.DecisionKind.Rule;
    /// <summary>What the workspaces that overlaid this item recorded about it: how many of their sessions were given it.</summary>
    internal IReadOnlyList<PersonalGiven> Given { get; init; } = [];
    /// <summary>The rule key its words came from: the key of its latest promotion.</summary>
    internal string? Key => Current?.Key;
    /// <summary>The promotion whose words are the item's words: its id is the revision id a workspace's copy carries.</summary>
    internal PersonalInstance? Current => Instances.LastOrDefault(instance => string.Equals(instance.Words, Words, StringComparison.Ordinal));
}

/// <summary>What one workspace recorded, when it last brought its personal overlay up to date, about one personal item: how
/// many of its sessions had been given it. A count at that time, not a live one.</summary>
internal sealed record PersonalGiven(string Workspace, string? WorkspaceName, long Sessions, string? RecordedAt);

/// <summary>A workspace the owner opened live while this home was in use. The folder path is private to the home store.</summary>
internal sealed record HomeWorkspace(string Id, string? Name, string? Path, string? LastOpenedAt);

/// <summary>What the home store answered. <see cref="Exists"/> is false when there is no store to read: its folder does
/// not exist, or exists and holds nothing (<see cref="EmptyFolder"/>). Nothing is created or opened to find that out.</summary>
internal sealed record HomeSnapshot(string Root, bool Exists, IReadOnlyList<PersonalItem> Items, IReadOnlyList<HomeWorkspace> Workspaces)
{
    internal int Instances => Items.Sum(item => item.Instances.Count);
    /// <summary>True when the folder exists and holds no entry, so there is no store in it.</summary>
    internal bool EmptyFolder { get; init; }
}

/// <summary>Why a folder is not used as the home store of a workspace. Found by looking at paths and folder attributes only.</summary>
internal enum HomeProblem { NotAbsolute, InsideWorkspace, ContainsWorkspace, FileInTheWay, Redirected, NotChecked }

internal enum PersonalPromotion { Kept, InstanceAdded, AlreadyKept }

/// <summary>What the owner confirmed: the sentence word for word, and the workspace, rule and revision it came from.</summary>
internal sealed record PersonalPromotionRequest(string Workspace, string WorkspaceName, string Key, string Revision, string Words, DateTimeOffset At)
{
    /// <summary>The kind of the rule it came from (W5).</summary>
    internal string Kind { get; init; } = Constellate.Contracts.DecisionKind.Rule;
}

/// <summary>
/// The home store: a Relate directory store in the owner's profile folder that holds the personal mind and the list of
/// workspaces. The app is its only writer. It is opened for one operation and closed again, under a lease file beside
/// the store, so several workspace windows and several app processes can share it. Every statement below is a constant
/// with parameters. Nothing here is reachable from the mind host, a session or a tool.
/// </summary>
internal sealed class HomeStore
{
    internal const long SchemaVersion = 1;
    internal const string SchemaId = "constellate-home";
    internal static readonly TimeSpan LeaseWait = TimeSpan.FromSeconds(20);
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Gates = new(
        OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

    internal static readonly HomeStatement ReadSchema = new("read the schema version",
        "MATCH (s:ConstellateSchema {id:$schema}) RETURN s.version AS version");
    internal static readonly HomeStatement CreateSchema = new("create the schema version node",
        "MERGE (s:ConstellateSchema {id:$schema}) ON CREATE SET s.version=$version, s.createdAt=$at");
    internal static readonly HomeStatement RecordWorkspace = new("record an opened workspace",
        "MERGE (w:Workspace {id:$workspace}) ON CREATE SET w.firstOpenedAt=$at SET w.name=$name, w.path=$path, w.lastOpenedAt=$at");
    internal static readonly HomeStatement FindInstance = new("find a promoted revision",
        "MATCH (i:Instance {id:$instance}) RETURN i.id AS id");
    internal static readonly HomeStatement FindItem = new("find a personal rule",
        "MATCH (p:PersonalItem {id:$item}) RETURN p.id AS id");
    internal static readonly HomeStatement KeepItem = new("keep a personal rule's words",
        "MERGE (p:PersonalItem {id:$item}) ON CREATE SET p.firstPromotedAt=$at SET p.words=$words, p.promotedAt=$at, p.kind=$kind");
    internal static readonly HomeStatement KeepInstance = new("keep a reference to the promoted revision",
        "MATCH (p:PersonalItem {id:$item}) MERGE (w:Workspace {id:$workspace}) ON CREATE SET w.name=$name " +
        "CREATE (i:Instance {id:$instance, key:$key, revision:$revision, words:$words, promotedAt:$at}) " +
        "CREATE (p)-[:HAS_INSTANCE]->(i) CREATE (i)-[:FROM_WORKSPACE]->(w)");
    internal static readonly HomeStatement RemoveInstances = new("remove a personal rule's instance references",
        "MATCH (p:PersonalItem {id:$item})-[:HAS_INSTANCE]->(i:Instance) DETACH DELETE i");
    internal static readonly HomeStatement RemoveItem = new("remove a personal rule",
        "MATCH (p:PersonalItem {id:$item}) DETACH DELETE p");
    internal static readonly HomeStatement ReadItems = new("read personal rules and their instances",
        "MATCH (p:PersonalItem) OPTIONAL MATCH (p)-[:HAS_INSTANCE]->(i:Instance)-[:FROM_WORKSPACE]->(w:Workspace) " +
        "RETURN p.id AS item, p.words AS words, p.promotedAt AS promotedAt, p.kind AS kind, i.id AS instance, i.key AS key, i.revision AS revision, " +
        "i.words AS instanceWords, i.promotedAt AS instanceAt, w.id AS workspace, w.name AS workspaceName");
    internal static readonly HomeStatement RecordGiven = new("record how many of a workspace's sessions were given a personal rule",
        "MATCH (p:PersonalItem {id:$item}) MERGE (w:Workspace {id:$workspace}) ON CREATE SET w.name=$name " +
        "MERGE (p)-[g:GIVEN_IN]->(w) SET g.sessions=$sessions, g.recordedAt=$at");
    internal static readonly HomeStatement ReadGiven = new("read what workspaces recorded about their sessions given a personal rule",
        "MATCH (p:PersonalItem)-[g:GIVEN_IN]->(w:Workspace) RETURN p.id AS item, w.id AS workspace, w.name AS name, g.sessions AS sessions, g.recordedAt AS at");
    internal static readonly HomeStatement ReadWorkspaces = new("read the workspaces this home has seen",
        "MATCH (w:Workspace) RETURN w.id AS id, w.name AS name, w.path AS path, w.lastOpenedAt AS lastOpenedAt");

    /// <summary>Every statement that writes the home store. No other text is ever sent to it with a write clause.</summary>
    internal static IReadOnlyList<HomeStatement> WritingStatements { get; } =
        [CreateSchema, RecordWorkspace, KeepItem, KeepInstance, RemoveInstances, RemoveItem, RecordGiven];
    internal static IReadOnlyList<HomeStatement> ReadingStatements { get; } = [ReadSchema, FindInstance, FindItem, ReadItems, ReadWorkspaces, ReadGiven];

    private readonly string? requestedBinary;

    internal HomeStore(string root, string? requestedBinary = null)
    {
        if (!Path.IsPathFullyQualified(root)) throw new ArgumentException("The home store requires an absolute folder.");
        Root = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        this.requestedBinary = requestedBinary;
    }

    /// <summary>The store's folder. By default <c>.constellate/home</c> in the profile folder.</summary>
    internal string Root { get; }
    internal string LeasePath => Root + ".lease";

    internal static string DefaultRoot() => DefaultRoot(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
    internal static string DefaultRoot(string profile) => Path.Combine(profile, ".constellate", "home");

    /// <summary>True when <paramref name="path"/> is <paramref name="folder"/> or lies under it.</summary>
    internal static bool IsWithin(string path, string folder)
    {
        var comparison = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var inner = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var outer = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return inner.Equals(outer, comparison) || inner.StartsWith(outer + Path.DirectorySeparatorChar, comparison);
    }

    /// <summary>Why <paramref name="root"/> is not used as the home store of the workspace at <paramref name="checkout"/>,
    /// or null when it can be. It must be an absolute folder outside the workspace's checkout and Git home, must not
    /// contain them, and must have no file and no redirected folder on its path. Nothing is created, opened or thrown.</summary>
    internal static HomeProblem? ProblemWith(string root, string checkout, string gitHome)
    {
        try
        {
            if (!Path.IsPathFullyQualified(root)) return HomeProblem.NotAbsolute;
            if (IsWithin(root, checkout) || IsWithin(root, gitHome)) return HomeProblem.InsideWorkspace;
            if (IsWithin(checkout, root) || IsWithin(gitHome, root)) return HomeProblem.ContainsWorkspace;
            for (var directory = new DirectoryInfo(Path.GetFullPath(root)); directory is not null; directory = directory.Parent)
            {
                if (!directory.Exists)
                {
                    if (File.Exists(directory.FullName)) return HomeProblem.FileInTheWay;
                    continue;
                }
                if ((directory.Attributes & FileAttributes.ReparsePoint) != 0) return HomeProblem.Redirected;
            }
            return null;
        }
        catch (Exception error) when (error is not OutOfMemoryException) { return HomeProblem.NotChecked; }
    }

    internal static string ItemId(string workspace, string key) => "personal:" + Digest(workspace + "\0" + key);
    internal static string InstanceId(string workspace, string key, string revision) => "instance:" + Digest(workspace + "\0" + key + "\0" + revision);
    private static string Digest(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)))[..32].ToLowerInvariant();
    private static string Stamp(DateTimeOffset at) => at.ToUniversalTime().ToString("O", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Records that the owner opened this workspace live. Creates the store on first use.</summary>
    internal Task RecordWorkspaceAsync(string workspace, string name, string path, DateTimeOffset at, CancellationToken ct) =>
        UseAsync(create: true, async driver =>
        {
            await WriteAsync(driver, async tx =>
            {
                await Run(tx, RecordWorkspace, new { workspace, name, path, at = Stamp(at) }).ConfigureAwait(false);
                return true;
            }).ConfigureAwait(false);
            return true;
        }, ct);

    /// <summary>Keeps the owner's sentence. The same revision is kept once; a later revision of the same rule from the
    /// same workspace adds an instance and becomes the item's words, and the earlier instance keeps the earlier words.</summary>
    internal Task<PersonalPromotion> PromoteAsync(PersonalPromotionRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.Words)) throw new ArgumentException("A personal rule needs its words.");
        var item = ItemId(request.Workspace, request.Key);
        var instance = InstanceId(request.Workspace, request.Key, request.Revision);
        var at = Stamp(request.At);
        return UseAsync(create: true, driver => WriteAsync(driver, async tx =>
        {
            if ((await Rows(tx, FindInstance, new { instance }).ConfigureAwait(false)).Count != 0) return PersonalPromotion.AlreadyKept;
            var known = (await Rows(tx, FindItem, new { item }).ConfigureAwait(false)).Count != 0;
            await Run(tx, KeepItem, new { item, words = request.Words, at, kind = request.Kind }).ConfigureAwait(false);
            await Run(tx, KeepInstance, new
            {
                item, instance, workspace = request.Workspace, name = request.WorkspaceName, key = request.Key,
                revision = request.Revision, words = request.Words, at
            }).ConfigureAwait(false);
            return known ? PersonalPromotion.InstanceAdded : PersonalPromotion.Kept;
        }), ct);
    }

    /// <summary>Deletes a personal rule and its instance references. Returns false when the store holds no such rule.</summary>
    internal Task<bool> RemoveAsync(string item, CancellationToken ct) =>
        UseAsync(create: false, driver => WriteAsync(driver, async tx =>
        {
            if ((await Rows(tx, FindItem, new { item }).ConfigureAwait(false)).Count == 0) return false;
            await Run(tx, RemoveInstances, new { item }).ConfigureAwait(false);
            await Run(tx, RemoveItem, new { item }).ConfigureAwait(false);
            return true;
        }), ct);

    /// <summary>Reads what the store holds. A store that does not exist is not created: a missing folder and an empty
    /// folder are left exactly as they are, with no lease taken and no Relate process started.</summary>
    internal Task<HomeSnapshot> ReadAsync(CancellationToken ct) => SyncAsync(null, ct);

    /// <summary>What one workspace reports when it brings its personal overlay up to date (W5): for each personal item, how many
    /// of its sessions have been given it so far. Only items the store holds are recorded.</summary>
    internal sealed record GivenReport(string Workspace, string WorkspaceName, IReadOnlyDictionary<string, long> Sessions, DateTimeOffset At);

    /// <summary>Records what this workspace reports, then reads what the store holds, in one use of the store. With no report
    /// it only reads. A store that does not exist is neither created nor written.</summary>
    internal async Task<HomeSnapshot> SyncAsync(GivenReport? report, CancellationToken ct)
    {
        var read = await UseAsync(create: false, async driver =>
        {
            if (report is { Sessions.Count: > 0 })
                await WriteAsync(driver, async tx =>
                {
                    foreach (var (item, sessions) in report.Sessions.OrderBy(pair => pair.Key, StringComparer.Ordinal))
                        await Run(tx, RecordGiven, new { item, workspace = report.Workspace, name = report.WorkspaceName, sessions, at = Stamp(report.At) })
                            .ConfigureAwait(false);
                    return true;
                }).ConfigureAwait(false);
            await using var session = driver.AsyncSession();
            var itemRows = await Rows(session, ReadItems, new { }).ConfigureAwait(false);
            var workspaceRows = await Rows(session, ReadWorkspaces, new { }).ConfigureAwait(false);
            var givenRows = await Rows(session, ReadGiven, new { }).ConfigureAwait(false);
            var given = givenRows.GroupBy(row => row["item"].As<string>(), StringComparer.Ordinal).ToDictionary(group => group.Key,
                group => (IReadOnlyList<PersonalGiven>)group.Select(row => new PersonalGiven(row["workspace"].As<string>(), row["name"]?.As<string>(),
                        row["sessions"].As<long>(), row["at"]?.As<string>()))
                    .OrderBy(entry => entry.WorkspaceName, StringComparer.Ordinal).ThenBy(entry => entry.Workspace, StringComparer.Ordinal).ToArray(),
                StringComparer.Ordinal);
            var items = itemRows.GroupBy(row => row["item"].As<string>(), StringComparer.Ordinal).Select(group =>
            {
                var first = group.First();
                var instances = group.Where(row => row["instance"] is not null).Select(row => new PersonalInstance(
                        row["instance"].As<string>(), row["workspace"].As<string>(), row["workspaceName"]?.As<string>(), row["key"].As<string>(),
                        row["revision"].As<string>(), row["instanceWords"].As<string>(), row["instanceAt"]?.As<string>()))
                    .OrderBy(instance => instance.PromotedAt, StringComparer.Ordinal).ThenBy(instance => instance.Id, StringComparer.Ordinal).ToArray();
                return new PersonalItem(group.Key, first["words"].As<string>(), first["promotedAt"]?.As<string>(), instances)
                {
                    Kind = first["kind"]?.As<string>() ?? Constellate.Contracts.DecisionKind.Rule,
                    Given = given.GetValueOrDefault(group.Key) ?? []
                };
            }).OrderBy(item => item.PromotedAt, StringComparer.Ordinal).ThenBy(item => item.Id, StringComparer.Ordinal).ToArray();
            var workspaces = workspaceRows.Select(row => new HomeWorkspace(row["id"].As<string>(), row["name"]?.As<string>(),
                    row["path"]?.As<string>(), row["lastOpenedAt"]?.As<string>()))
                .OrderByDescending(workspace => workspace.LastOpenedAt, StringComparer.Ordinal).ThenBy(workspace => workspace.Id, StringComparer.Ordinal).ToArray();
            return new HomeSnapshot(Root, true, items, workspaces);
        }, ct).ConfigureAwait(false);
        return read ?? new HomeSnapshot(Root, false, [], []) { EmptyFolder = Directory.Exists(Root) };
    }

    private async Task<T?> UseAsync<T>(bool create, Func<IDriver, Task<T>> operation, CancellationToken ct)
    {
        var gate = Gates.GetOrAdd(Root, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            LiveWorkspaceOptions.RequireRealDirectory(Root, allowMissing: true);
            if (!Directory.Exists(Root))
            {
                if (!create) return default;
                if (OperatingSystem.IsWindows()) Directory.CreateDirectory(Root);
                else Directory.CreateDirectory(Root, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                LiveWorkspaceOptions.RequireRealDirectory(Root);
            }
            // A folder that holds nothing holds no store. Reading or removing must not start Relate in it, which would
            // write Relate's own files there, and must not create the lease beside it.
            else if (!create && !Directory.EnumerateFileSystemEntries(Root).Any()) return default;
            var binary = ReplayBinary.Resolve(requestedBinary);
            await using var lease = await AcquireLeaseAsync(ct).ConfigureAwait(false);
            await using var process = await RelateProcess.StartAsync(new(binary, Root), ct).ConfigureAwait(false);
            await EnsureSchemaAsync(process.Driver, create).ConfigureAwait(false);
            ct.ThrowIfCancellationRequested();
            return await operation(process.Driver).ConfigureAwait(false);
        }
        finally { gate.Release(); }
    }

    private async Task<FileStream> AcquireLeaseAsync(CancellationToken ct)
    {
        var deadline = DateTimeOffset.UtcNow + LeaseWait;
        while (true)
        {
            ct.ThrowIfCancellationRequested();
            try { return new FileStream(LeasePath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException) when (DateTimeOffset.UtcNow < deadline) { }
            await Task.Delay(100, ct).ConfigureAwait(false);
        }
    }

    private static async Task EnsureSchemaAsync(IDriver driver, bool create)
    {
        await using var session = driver.AsyncSession();
        var versions = await Rows(session, ReadSchema, new { schema = SchemaId }).ConfigureAwait(false);
        if (versions.Count > 1 || versions.Any(row => row["version"].As<long>() != SchemaVersion))
            throw new InvalidDataException("Unsupported home store schema version; the store was not modified.");
        if (versions.Count == 1) return;
        if (!create) throw new InvalidDataException("The home store has no schema version; the store was not modified.");
        await WriteAsync(driver, async tx =>
        {
            await Run(tx, CreateSchema, new { schema = SchemaId, version = SchemaVersion, at = Stamp(DateTimeOffset.UtcNow) }).ConfigureAwait(false);
            return true;
        }).ConfigureAwait(false);
    }

    private static async Task<T> WriteAsync<T>(IDriver driver, Func<IAsyncQueryRunner, Task<T>> operation)
    {
        await using var session = driver.AsyncSession();
        var tx = await session.BeginTransactionAsync().ConfigureAwait(false);
        try
        {
            var result = await operation(tx).ConfigureAwait(false);
            await tx.CommitAsync().ConfigureAwait(false);
            return result;
        }
        catch
        {
            try { await tx.RollbackAsync().ConfigureAwait(false); }
            catch (Exception error) when (error is not OutOfMemoryException) { /* The original failure is the one reported. */ }
            throw;
        }
        finally { await tx.DisposeAsync().ConfigureAwait(false); }
    }

    private static async Task<List<IRecord>> Rows(IAsyncQueryRunner runner, HomeStatement statement, object parameters) =>
        await (await runner.RunAsync(statement.Cypher, parameters).ConfigureAwait(false)).ToListAsync().ConfigureAwait(false);

    private static async Task Run(IAsyncQueryRunner runner, HomeStatement statement, object parameters) =>
        _ = await (await runner.RunAsync(statement.Cypher, parameters).ConfigureAwait(false)).ConsumeAsync().ConfigureAwait(false);
}
