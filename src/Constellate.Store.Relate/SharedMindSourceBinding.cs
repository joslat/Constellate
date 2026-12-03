using System.Diagnostics;
using System.Buffers.Binary;
using System.Globalization;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Constellate.Contracts;

namespace Constellate.Store.Relate;

/// <summary>One positively discovered local source. It never changes Git, executes repository code or approves a rule.</summary>
public sealed partial class SharedMindSourceBinding
{
    private readonly GitWorkspaceLocation location;
    private readonly string privateRoot;
    private readonly string binary;
    public MindSourceIdentity Identity { get; }
    [JsonIgnore] public string MindDirectory => Path.Combine(location.Checkout, ".mind");
    public override string ToString() => "SharedMindSourceBinding { Validated = true }";

    private SharedMindSourceBinding(GitWorkspaceLocation location, string privateRoot, string binary, MindSourceIdentity identity)
    { this.location = location; this.privateRoot = privateRoot; this.binary = binary; Identity = identity; }

    public static async Task<SharedMindSourceBinding> OpenAsync(string workspace, string checkout, string privateDirectory,
        string relateBinary, MindSourceIdentity? pinned = null, CancellationToken ct = default)
    {
        SceneEventValidation.Identifier(workspace);
        var location = await GitWorkspaceDiscovery.DiscoverAsync(checkout, ct);
        var root = Path.GetFullPath(privateDirectory);
        GitWorkspaceDiscovery.RequireRealPath(root);
        if (!GitWorkspaceDiscovery.Inside(root, Path.Combine(location.Home, ".relate"))) throw GitWorkspaceDiscovery.Conflict();
        var head = await HeadAsync(location, ct);
        static string PhysicalIdentity(string path) => OperatingSystem.IsWindows() ? Path.GetFullPath(path).ToUpperInvariant() : Path.GetFullPath(path);
        var repository = "repo:" + Hash(Encoding.UTF8.GetBytes(PhysicalIdentity(location.CommonDirectory)));
        var worktree = "worktree:" + Hash(Encoding.UTF8.GetBytes(PhysicalIdentity(location.GitDirectory) + "\0" +
            (location.Branch == "detached" ? "detached:" + head : location.Branch)));
        var source = "mind:" + Hash(Encoding.UTF8.GetBytes(repository + "\0" + worktree));
        if (pinned is not null && (pinned.Workspace != workspace || pinned.SourceId != source || pinned.RepositoryIdentity != repository ||
            pinned.WorktreeIdentity != worktree || pinned.RelativeMindPath != ".mind")) throw GitWorkspaceDiscovery.Conflict();
        var commit = pinned is null ? head : pinned.BaselineCommit;
        if (commit is null && pinned?.BaselineTree is not null) throw GitWorkspaceDiscovery.Conflict();
        var tree = commit is null ? null : await TreeAsync(location.Checkout, commit, ct);
        if (pinned is not null && tree != pinned.BaselineTree) throw GitWorkspaceDiscovery.Conflict();
        GitWorkspaceDiscovery.RequireRealPath(Path.Combine(location.Checkout, ".mind"));
        await RelateProcess.VerifyBinaryAsync(relateBinary, ct);
        ct.ThrowIfCancellationRequested();
        return new(location, root, Path.GetFullPath(relateBinary), new(workspace, source, repository, worktree, ".mind", commit, tree));
    }

    internal Task<SharedMindSourceBinding> WithPinnedAsync(MindSourceIdentity identity, CancellationToken ct) =>
        OpenAsync(Identity.Workspace, location.Checkout, privateRoot, binary, identity, ct);

    internal async Task ValidateInitialHeadAsync(CancellationToken ct)
    {
        var current = await OpenAsync(Identity.Workspace, location.Checkout, privateRoot, binary, ct: ct);
        if (current.Identity != Identity) throw GitWorkspaceDiscovery.Conflict();
    }

    internal async Task ValidateAsync(CancellationToken ct)
    {
        var current = await WithPinnedAsync(Identity, ct);
        if (!GitWorkspaceDiscovery.SamePath(current.MindDirectory, MindDirectory)) throw GitWorkspaceDiscovery.Conflict();
    }

    public async Task<MindSnapshot> CaptureAsync(CancellationToken ct = default)
    {
        await ValidateAsync(ct);
        var budget = new MaterializationBudget();
        var baseline = await BaselineFilesAsync(budget, ct);
        var observed = await WorkingFilesAsync(budget, ct);
        var baselineGraph = await ReadGraphAsync(baseline, ct);
        var observedGraph = await ReadGraphAsync(observed, ct);
        if (baselineGraph.Decisions.Count + baselineGraph.Revisions.Count + baselineGraph.Interactions.Count +
            observedGraph.Decisions.Count + observedGraph.Revisions.Count + observedGraph.Interactions.Count > SharedMindLimits.MaxNodes ||
            baselineGraph.Decisions.Count + baselineGraph.Supersedes.Count + baselineGraph.Derivations.Count +
            observedGraph.Decisions.Count + observedGraph.Supersedes.Count + observedGraph.Derivations.Count > SharedMindLimits.MaxEdges)
            throw GitWorkspaceDiscovery.Conflict();
        await ValidateAsync(ct);
        // Recheck protected working bytes after both native readbacks; callers never receive a mixed materialization.
        var check = await WorkingFilesAsync(new MaterializationBudget(), ct);
        if (Digest(check) != Digest(observed)) throw GitWorkspaceDiscovery.Conflict();
        ct.ThrowIfCancellationRequested();
        return SharedMindValidation.Snapshot(new(Digest(baseline), baselineGraph, Digest(observed), observedGraph), new(Identity, 0));
    }

    private static async Task<string?> HeadAsync(GitWorkspaceLocation location, CancellationToken ct)
    {
        var head = await GitWorkspaceDiscovery.GitAsync(location.Checkout, ["rev-parse", "--verify", "--quiet", "HEAD^{commit}"], ct);
        if (head.Exit == 0) return Oid(GitWorkspaceDiscovery.Text(head.Bytes).TrimEnd('\r', '\n'));
        if (location.Branch == "detached") throw GitWorkspaceDiscovery.Conflict();
        var refs = await GitWorkspaceDiscovery.GitAsync(location.Checkout, ["for-each-ref", "--format=%(objectname)", location.Branch], ct);
        if (refs.Exit != 0 || refs.Bytes.Length != 0) throw GitWorkspaceDiscovery.Conflict();
        return null; // A successful exact-ref enumeration verifies an unborn branch; an arbitrary Git error does not.
    }

    private static async Task<string?> TreeAsync(string checkout, string commit, CancellationToken ct)
    {
        Oid(commit);
        var type = await GitWorkspaceDiscovery.GitAsync(checkout, ["cat-file", "-t", commit], ct);
        if (type.Exit != 0 || GitWorkspaceDiscovery.Text(type.Bytes).TrimEnd('\r', '\n') != "commit") throw GitWorkspaceDiscovery.Conflict();
        var result = await GitWorkspaceDiscovery.GitAsync(checkout, ["ls-tree", "-z", commit, "--", ".mind"], ct);
        if (result.Exit != 0) throw GitWorkspaceDiscovery.Conflict();
        if (result.Bytes.Length == 0) return null;
        var row = GitWorkspaceDiscovery.Text(result.Bytes);
        var fields = row.TrimEnd('\0').Split([' ', '\t']);
        if (fields.Length != 4 || fields[0] != "040000" || fields[1] != "tree" || fields[3] != ".mind" || !row.EndsWith('\0'))
            throw GitWorkspaceDiscovery.Conflict();
        return Oid(fields[2]);
    }

    private async Task<Dictionary<string, byte[]>> BaselineFilesAsync(MaterializationBudget budget, CancellationToken ct)
    {
        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        if (Identity.BaselineTree is null) return files;
        var result = await GitWorkspaceDiscovery.GitAsync(location.Checkout, ["ls-tree", "-r", "-z", Identity.BaselineTree], ct, SharedMindLimits.MaxMaterializedBytes);
        if (result.Exit != 0) throw GitWorkspaceDiscovery.Conflict();
        foreach (var entry in GitWorkspaceDiscovery.Text(result.Bytes).Split('\0', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = entry.IndexOf('\t'); if (separator < 0) throw GitWorkspaceDiscovery.Conflict();
            var header = entry[..separator].Split(' '); var path = entry[(separator + 1)..];
            if (header.Length != 3 || header[0] is not ("100644" or "100755") || header[1] != "blob") throw GitWorkspaceDiscovery.Conflict();
            if (EngineFile(path)) continue;
            RequireNotePath(path);
            var size = await GitWorkspaceDiscovery.GitAsync(location.Checkout, ["cat-file", "-s", Oid(header[2])], ct);
            if (size.Exit != 0 || !long.TryParse(GitWorkspaceDiscovery.Text(size.Bytes).Trim(), CultureInfo.InvariantCulture, out var length)) throw GitWorkspaceDiscovery.Conflict();
            budget.Add(length);
            var blob = await GitWorkspaceDiscovery.GitAsync(location.Checkout, ["cat-file", "blob", header[2]], ct, SharedMindLimits.MaxMaterializedBytes);
            if (blob.Exit != 0 || blob.Bytes.LongLength != length || !files.TryAdd(path, blob.Bytes)) throw GitWorkspaceDiscovery.Conflict();
            _ = GitWorkspaceDiscovery.Text(blob.Bytes);
        }
        RequirePortablePaths(files.Keys);
        return files;
    }

    private Task<Dictionary<string, byte[]>> WorkingFilesAsync(MaterializationBudget budget, CancellationToken ct) => ReadFilesAsync(MindDirectory, budget, ct);

    internal static Task<Dictionary<string, byte[]>> PublicationFilesAsync(string directory, CancellationToken ct) =>
        ReadFilesAsync(directory, new MaterializationBudget(), ct);
    internal async Task<MindGraph> PublicationGraphAsync(Dictionary<string, byte[]> files, CancellationToken ct) =>
        SharedMindValidation.Graph(await ReadGraphAsync(files, ct), requireWordLinks: true);

    private static async Task<Dictionary<string, byte[]>> ReadFilesAsync(string root, MaterializationBudget budget, CancellationToken ct)
    {
        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        GitWorkspaceDiscovery.RequireRealPath(root);
        if (!Directory.Exists(root)) return files;
        async Task Visit(string directory)
        {
            foreach (var path in Directory.EnumerateFileSystemEntries(directory))
            {
                ct.ThrowIfCancellationRequested();
                var relative = Path.GetRelativePath(root, path).Replace('\\', '/');
                GitWorkspaceDiscovery.RequireRealPath(path);
                if (EngineFile(relative)) continue;
                if (relative.Length > 1024) throw GitWorkspaceDiscovery.Conflict();
                if (Directory.Exists(path)) { await Visit(path); continue; }
                RequireNotePath(relative);
                await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
                if (stream.Length > budget.Remaining) throw GitWorkspaceDiscovery.Conflict();
                var bytes = await GitWorkspaceDiscovery.BoundedBytesAsync(stream, budget.Remaining, ct);
                budget.Add(bytes.Length); _ = GitWorkspaceDiscovery.Text(bytes);
                if (!files.TryAdd(relative, bytes)) throw GitWorkspaceDiscovery.Conflict();
            }
        }
        await Visit(root); RequirePortablePaths(files.Keys); return files;
    }

    private async Task<MindGraph> ReadGraphAsync(Dictionary<string, byte[]> files, CancellationToken ct)
    {
        if (files.All(file => file.Key == ".gitignore")) return new([], [], [], [], [], []);
        GitWorkspaceDiscovery.RequireRealPath(privateRoot);
        Directory.CreateDirectory(privateRoot);
        var stage = Path.Combine(privateRoot, "read-" + Guid.NewGuid().ToString("N"));
        CreatePrivate(stage);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(stage, ".gitignore"), "*\n", new UTF8Encoding(false), ct);
            ProcessStartInfo Start(bool readOnly)
            {
                var start = new ProcessStartInfo(binary) { UseShellExecute = false, CreateNoWindow = true,
                    RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };
                foreach (var key in start.Environment.Keys.Where(key => key.StartsWith("RELATE_", StringComparison.OrdinalIgnoreCase)).ToArray()) start.Environment.Remove(key);
                start.Environment["DO_NOT_TRACK"] = "1";
                foreach (var arg in new[] { "query", "--database", stage, "--snapshot-format", "markdown", "--markdown-body-properties", "Revision=text;Interaction=text;Retraction=reason",
                    "--jsonl", "--no-agent-mode", "--max-rows", "0" }) start.ArgumentList.Add(arg);
                if (readOnly) start.ArgumentList.Add("--read-only");
                return start;
            }
            var initialized = await GitWorkspaceDiscovery.ProcessAsync(Start(readOnly: false), "RETURN 1 AS initialized;", 4096, TimeSpan.FromSeconds(20), ct);
            if (initialized.Exit != 0) throw new MindStoreException(MindStoreError.Conflict, "Private shared-mind engine initialization failed.");
            if ((await ReadFilesAsync(stage, new MaterializationBudget(), ct)).Any(file => file.Key != ".gitignore")) throw GitWorkspaceDiscovery.Conflict();
            foreach (var file in files)
            {
                var path = Path.Combine(stage, file.Key.Replace('/', Path.DirectorySeparatorChar));
                if (!GitWorkspaceDiscovery.Inside(path, stage)) throw GitWorkspaceDiscovery.Conflict();
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                await File.WriteAllBytesAsync(path, file.Value, ct);
            }
            var protectedCopy = await ReadFilesAsync(stage, new MaterializationBudget(), ct);
            const string query = """
                MATCH (n) RETURN labels(n) AS labels,keys(n) AS fields,n.name AS name,n.id AS id,n.key AS key,n.scope AS scope,n.text AS text,n.basis AS basis,n.state AS state,toString(n.at) AS at,n.author AS author,n.reason AS reason;
                MATCH (a)-[r]->(b) RETURN labels(a) AS fromLabels,coalesce(a.key,a.id) AS source,type(r) AS type,labels(b) AS toLabels,coalesce(b.key,b.id) AS target;
                """;
            var result = await GitWorkspaceDiscovery.ProcessAsync(Start(readOnly: true), query, SharedMindLimits.MaxMaterializedBytes, TimeSpan.FromSeconds(20), ct);
            if (result.Exit != 0) throw new MindStoreException(MindStoreError.Conflict, "Private shared-mind read-only query failed.");
            if (Digest(await ReadFilesAsync(stage, new MaterializationBudget(), ct)) != Digest(protectedCopy))
                throw new MindStoreException(MindStoreError.Conflict, "Private shared-mind read changed protected source bytes.");
            return ReadRows(result.Bytes, files);
        }
        finally
        {
            if (!GitWorkspaceDiscovery.SamePath(Path.GetDirectoryName(stage)!, privateRoot) || !Path.GetFileName(stage).StartsWith("read-", StringComparison.Ordinal))
                throw GitWorkspaceDiscovery.Conflict();
            GitWorkspaceDiscovery.RequireRealPath(stage);
            foreach (var entry in Directory.EnumerateFileSystemEntries(stage, "*", SearchOption.AllDirectories)) GitWorkspaceDiscovery.RequireRealPath(entry);
            Directory.Delete(stage, recursive: true);
        }
    }

    private static MindGraph ReadRows(byte[] bytes, Dictionary<string, byte[]> files)
    {
        var decisions = new Dictionary<string, (string Scope, string? Head)>(StringComparer.Ordinal);
        var retractions = new Dictionary<string, (Guid Id, string Reason, DateTimeOffset At, string? Revision)>(StringComparer.Ordinal);
        var revisions = new List<MindRevisionClaim>(); var interactions = new List<MindInteractionClaim>();
        var supersedes = new List<MindSupersedes>(); var derives = new List<MindDerivation>(); var notes = new List<MindNoteClaim>();
        var rows = GitWorkspaceDiscovery.Text(bytes).Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => JsonDocument.Parse(line)).ToArray();
        try
        {
            static string Value(JsonElement row, string name) => row.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()! : throw new MindStoreException(MindStoreError.InvalidInput, name switch
                {
                    "name" => "Shared-mind note projection name was not reported.",
                    "id" or "key" => "Shared-mind logical identity was not reported.",
                    "text" => "Shared-mind literal text was not reported.",
                    _ => "A required shared-mind field was not reported."
                });
            static string Label(JsonElement row, string field)
            {
                var labels = row.GetProperty(field).EnumerateArray().Select(item => item.GetString()).ToArray();
                return labels.Length == 1 && labels[0] is "Decision" or "Revision" or "Interaction" or "Retraction"
                    ? labels[0]! : throw GitWorkspaceDiscovery.Conflict();
            }
            foreach (var document in rows.Where(row => row.RootElement.TryGetProperty("labels", out _)))
            {
                var row = document.RootElement; var label = Label(row, "labels");
                var allowed = label switch
                {
                    "Decision" => new[] { "name", "key", "scope" },
                    "Revision" => ["name", "id", "text", "basis", "state", "at"],
                    "Retraction" => ["name", "id", "reason", "at"],
                    _ => ["name", "id", "author", "text", "at"]
                };
                if (row.GetProperty("fields").EnumerateArray().Any(field => !allowed.Contains(field.GetString(), StringComparer.Ordinal))) throw GitWorkspaceDiscovery.Conflict();
                var identity = Value(row, label == "Decision" ? "key" : "id"); var name = Value(row, "name");
                var path = label + "/" + name + ".md";
                if (!files.TryGetValue(path, out var content)) throw GitWorkspaceDiscovery.Conflict();
                notes.Add(new(label, identity, path, Hash(content)));
                if (label == "Decision") { if (!decisions.TryAdd(identity, (Value(row, "scope"), null))) throw GitWorkspaceDiscovery.Conflict(); }
                else if (label == "Revision") revisions.Add(new(identity, Value(row, "text"), Value(row, "basis"), Value(row, "state"), ParseTimestamp(Value(row, "at"))));
                else if (label == "Retraction")
                {
                    if (!Guid.TryParseExact(identity, "D", out var id) || id == Guid.Empty || identity != id.ToString("D") ||
                        !retractions.TryAdd(identity, (id, Value(row, "reason"), ParseTimestamp(Value(row, "at")), null)))
                        throw GitWorkspaceDiscovery.Conflict();
                }
                else interactions.Add(new(identity, Value(row, "author"), Value(row, "text"), ParseTimestamp(Value(row, "at"))));
            }
            foreach (var document in rows.Where(row => row.RootElement.TryGetProperty("fromLabels", out _)))
            {
                var row = document.RootElement; var from = Label(row, "fromLabels"); var to = Label(row, "toLabels");
                var source = Value(row, "source"); var target = Value(row, "target"); var type = Value(row, "type");
                if (from == "Decision" && to == "Revision" && type == "HEAD")
                {
                    if (!decisions.TryGetValue(source, out var decision) || decision.Head is not null) throw GitWorkspaceDiscovery.Conflict();
                    decisions[source] = (decision.Scope, target);
                }
                else if (from == "Revision" && to == "Revision" && type == "SUPERSEDES") supersedes.Add(new(source, target));
                else if (from == "Revision" && to == "Interaction" && type == "DERIVED_FROM") derives.Add(new(source, target));
                else if (from == "Retraction" && to == "Revision" && type == "RETRACTS")
                {
                    if (!retractions.TryGetValue(source, out var claim) || claim.Revision is not null) throw GitWorkspaceDiscovery.Conflict();
                    retractions[source] = (claim.Id, claim.Reason, claim.At, target);
                }
                else throw GitWorkspaceDiscovery.Conflict();
            }
            if (notes.Count != files.Count(file => file.Key != ".gitignore")) throw GitWorkspaceDiscovery.Conflict();
            return new(decisions.Select(pair => new MindDecisionClaim(pair.Key, pair.Value.Scope, pair.Value.Head ?? throw GitWorkspaceDiscovery.Conflict())).ToArray(),
                revisions, interactions, supersedes, derives, notes)
            {
                Retractions = retractions.Count == 0 ? null : retractions.Values.Select(claim =>
                    new MindRetractionClaim(claim.Id, claim.Revision ?? throw GitWorkspaceDiscovery.Conflict(), claim.Reason, claim.At)).ToArray()
            };
        }
        finally { foreach (var row in rows) row.Dispose(); }
    }

    internal static void CreatePrivate(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            var security = new DirectorySecurity(); security.SetAccessRuleProtection(true, false);
            security.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            new DirectoryInfo(path).Create(security);
        }
        else Directory.CreateDirectory(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    }
    private static bool EngineFile(string path)
    {
        var name = path.Split('/')[^1];
        return path == ".cypherlite" || path.StartsWith(".cypherlite/", StringComparison.Ordinal) ||
            path is ".cypherlite.lock" or ".cypherlite.writer" ||
            name.Equals("index.md", StringComparison.OrdinalIgnoreCase) || name.Equals("log.md", StringComparison.OrdinalIgnoreCase);
    }
    internal static void RequireNotePath(string path)
    {
        if (path.Length > 1024 || path.Any(char.IsControl) || path.IndexOfAny(['\\', ':', '*', '?', '"', '<', '>', '|']) >= 0 || Path.IsPathRooted(path) ||
            path.Split('/').Any(part => part is "" or "." or ".." || part.EndsWith(' ') || part.EndsWith('.')) ||
            path != ".gitignore" && !path.EndsWith(".md", StringComparison.Ordinal)) throw GitWorkspaceDiscovery.Conflict();
    }
    private static void RequirePortablePaths(IEnumerable<string> paths)
    {
        var unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (paths.Any(path => !unique.Add(path))) throw GitWorkspaceDiscovery.Conflict();
    }
    private static string Oid(string value) => value.Length is 40 or 64 && value.All(char.IsAsciiHexDigit) ? value : throw GitWorkspaceDiscovery.Conflict();
    internal static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    internal static DateTimeOffset ParseTimestamp(string reported)
    {
        var normalized = reported.EndsWith('Z') ? reported[..^1] + "+00:00" : reported;
        if (!DateTimeOffset.TryParseExact(normalized, ["yyyy-MM-dd'T'HH:mm:sszzz", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz"],
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var timestamp))
            throw new MindStoreException(MindStoreError.InvalidInput, "Shared-mind timestamp is invalid or has unsupported precision.");
        return timestamp;
    }
    internal static string Digest(IReadOnlyDictionary<string, byte[]> files)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData("Constellate.SharedMind.SourceDigest/v1\0"u8);
        var length = new byte[sizeof(long)];
        void Frame(long value) { BinaryPrimitives.WriteInt64LittleEndian(length, value); hash.AppendData(length); }
        Frame(files.Count);
        foreach (var file in files.OrderBy(file => file.Key, StringComparer.Ordinal))
        {
            var path = Encoding.UTF8.GetBytes(file.Key);
            Frame(path.LongLength); hash.AppendData(path);
            Frame(file.Value.LongLength); hash.AppendData(file.Value);
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }
    private sealed class MaterializationBudget
    {
        private long bytes; private int files;
        internal int Remaining => checked((int)(SharedMindLimits.MaxMaterializedBytes - bytes));
        internal void Add(long length)
        { if (length < 0 || length > SharedMindLimits.MaxMaterializedBytes - bytes || ++files > SharedMindLimits.MaxFiles) throw GitWorkspaceDiscovery.Conflict(); bytes += length; }
    }
}
