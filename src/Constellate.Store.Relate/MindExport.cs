using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Neo4j.Driver;

namespace Constellate.Store.Relate;

public sealed partial class RelateMindStore
{
    private readonly SemaphoreSlim exporter = new(1, 1);

    public async Task RecoverExportsAsync(CancellationToken ct = default)
    {
        var rows = await ReadAsync("MATCH (e:SceneEvent {workspace:$workspace,export:'pending'}) RETURN e ORDER BY e.seq", new { workspace = options.Workspace }, ct);
        foreach (var row in rows) await TryExportAsync(Recorded(row["e"].As<INode>()), ct);
    }

    private async Task TryExportAsync(RecordedEvent recorded, CancellationToken ct)
    {
        if (options.MindDirectory is null || options.RelateBinaryPath is null) return;
        await exporter.WaitAsync(ct);
        try
        {
            var directory = Path.GetFullPath(options.MindDirectory);
            var parent = Path.GetDirectoryName(directory)!;
            var stagingRoot = Path.Combine(parent, ".relate", "mind-exports");
            var state = (await ReadAsync("MATCH (s:ConstellateSchema {id:'constellate-ledger'}) RETURN s.mindHash AS hash,s.exportHash AS target,s.exportBackup AS backup", null, ct)).Single();
            var expected = state["hash"]?.ToString();
            var target = state["target"]?.ToString();
            var backup = state["backup"]?.ToString();
            // A crash between directory renames leaves the original intact in the recorded backup.
            if (!Directory.Exists(directory) && backup is not null && IsInside(backup, stagingRoot) && Directory.Exists(backup))
                Directory.Move(backup, directory);
            var actual = await MindHashAsync(directory, ct);
            if (target is not null && actual == target)
            {
                await CompleteExportAsync(recorded.Event.SourceId, actual, ct);
                return; // Rename committed; only the working-store acknowledgement was interrupted.
            }
            var existingFiles = VaultFiles(directory).ToArray();
            if (existingFiles.Any(path => Path.GetExtension(path) != ".md" && Path.GetRelativePath(directory, path) != ".gitignore")
                || (expected is null && existingFiles.Any(path => Path.GetRelativePath(directory, path) != ".gitignore"))
                || (expected is not null && expected != actual))
            {
                await ExportStatusAsync(recorded.Event.SourceId, "conflict", ct);
                return;
            }
            var data = await ExportSnapshotAsync(ct);
            Directory.CreateDirectory(stagingRoot);
            var stage = Path.Combine(stagingRoot, "stage-" + Guid.NewGuid().ToString("N"));
            if (!await WriteMarkdownAsync(stage, data, ct)) return; // Failed stage never touches the user's vault.
            var ignore = Path.Combine(directory, ".gitignore");
            await File.WriteAllTextAsync(Path.Combine(stage, ".gitignore"), File.Exists(ignore)
                ? await File.ReadAllTextAsync(ignore, ct) : ".cypherlite/\n*.lock\n", new UTF8Encoding(false), ct);
            var stageHash = await MindHashAsync(stage, ct);
            var backupPath = Path.Combine(stagingRoot, "backup-" + Guid.NewGuid().ToString("N"));
            await WriteAsync(async tx =>
            {
                await Run(tx, "MATCH (s:ConstellateSchema {id:'constellate-ledger'}) SET s.exportHash=$hash,s.exportBackup=$backup", new { hash = stageHash, backup = backupPath });
                return true;
            }, ct);
            // Recheck after staging. Preserve any edit made while Relate built the replacement.
            if (actual != await MindHashAsync(directory, ct))
            {
                await ExportStatusAsync(recorded.Event.SourceId, "conflict", ct);
                return;
            }
            ct.ThrowIfCancellationRequested();
            if (Directory.Exists(directory)) Directory.Move(directory, backupPath);
            try { Directory.Move(stage, directory); }
            catch
            {
                if (!Directory.Exists(directory) && Directory.Exists(backupPath)) Directory.Move(backupPath, directory);
                throw;
            }
            await CompleteExportAsync(recorded.Event.SourceId, stageHash, ct);
        }
        catch (IOException) { /* Approval is committed; pending intent and untouched backup permit recovery. */ }
        finally { exporter.Release(); }
    }

    private Task<object> ExportSnapshotAsync(CancellationToken ct) => WriteAsync<object>(async tx =>
    {
        // A single read transaction serialized with ledger writes prevents mixed-head snapshots.
        var revisions = await Rows(tx, "MATCH (r:Revision) WHERE r.state IN ['approved','superseded'] RETURN r.id AS id,r.text AS text,r.basis AS basis,r.state AS state,toString(r.at) AS at ORDER BY id");
        var decisions = await Rows(tx, "MATCH (w:Workspace {id:$workspace})-[:HAS_DECISION]->(d:Decision)-[:HEAD]->(r:Revision) WHERE r.state='approved' RETURN d.key AS key,d.scope AS scope,r.id AS head ORDER BY key", new { workspace = options.Workspace });
        var interactions = await Rows(tx, "MATCH (:Revision)-[:DERIVED_FROM]->(i:Interaction) RETURN DISTINCT i.id AS id,i.author AS author,i.text AS text,toString(i.at) AS at ORDER BY id");
        var supersedes = await Rows(tx, "MATCH (r:Revision)-[:SUPERSEDES]->(old:Revision) RETURN r.id AS newer,old.id AS older");
        var derives = await Rows(tx, "MATCH (r:Revision)-[:DERIVED_FROM]->(i:Interaction) RETURN r.id AS revision,i.id AS interaction");
        object[] Values(IEnumerable<IRecord> rows, string? identity = null) => rows.Select(row =>
        {
            var value = row.Values.ToDictionary(pair => pair.Key, pair => pair.Value);
            if (identity is not null) value["name"] = NoteName(row[identity].As<string>());
            return (object)value;
        }).ToArray();
        return new { revisions = Values(revisions, "id"), decisions = Values(decisions, "key"), interactions = Values(interactions, "id"), supersedes = Values(supersedes), derives = Values(derives) };
    }, ct);

    private async Task<bool> WriteMarkdownAsync(string stage, object data, CancellationToken ct)
    {
        await RelateProcess.VerifyBinaryAsync(options.RelateBinaryPath!, ct);
        var parameterFile = Path.Combine(Path.GetTempPath(), "constellate-export-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            await File.WriteAllTextAsync(parameterFile, JsonSerializer.Serialize(data), new UTF8Encoding(false), ct);
            var start = new ProcessStartInfo(Path.GetFullPath(options.RelateBinaryPath!))
            {
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true
            };
            foreach (var arg in new[] { "query", "--database", stage, "--snapshot-format", "markdown", "--markdown-body-properties", "Revision=text;Interaction=text", "--fetch-params", "data=" + parameterFile, "--jsonl", "--no-agent-mode" }) start.ArgumentList.Add(arg);
            using var child = Process.Start(start) ?? throw new IOException("Could not start mind export.");
            var output = child.StandardOutput.ReadToEndAsync(ct);
            var errors = child.StandardError.ReadToEndAsync(ct);
            try
            {
                // Fixed executable text; exact user words and identifiers travel only as fetched parameters.
                await child.StandardInput.WriteAsync("""
                    UNWIND $data.revisions AS row CREATE (:Revision {name:row.name,id:row.id,text:row.text,basis:row.basis,state:row.state,at:datetime(row.at)});
                    UNWIND $data.interactions AS row CREATE (:Interaction {name:row.name,id:row.id,author:row.author,text:row.text,at:datetime(row.at)});
                    UNWIND $data.decisions AS row CREATE (:Decision {name:row.name,key:row.key,scope:row.scope});
                    UNWIND $data.decisions AS row MATCH (d:Decision {key:row.key}), (r:Revision {id:row.head}) CREATE (d)-[:HEAD]->(r);
                    UNWIND $data.supersedes AS row MATCH (r:Revision {id:row.newer}), (old:Revision {id:row.older}) CREATE (r)-[:SUPERSEDES]->(old);
                    UNWIND $data.derives AS row MATCH (r:Revision {id:row.revision}), (i:Interaction {id:row.interaction}) CREATE (r)-[:DERIVED_FROM]->(i);
                    """);
                child.StandardInput.Close();
                await child.WaitForExitAsync(ct);
                await output; await errors;
                return child.ExitCode == 0;
            }
            finally { if (!child.HasExited) { child.Kill(entireProcessTree: true); await child.WaitForExitAsync(); } }
        }
        finally { if (File.Exists(parameterFile)) File.Delete(parameterFile); }
    }

    private Task<bool> CompleteExportAsync(string source, string hash, CancellationToken ct) => WriteAsync(async tx =>
    {
        await Run(tx, "MATCH (s:ConstellateSchema {id:'constellate-ledger'}) SET s.mindHash=$hash REMOVE s.exportHash,s.exportBackup", new { hash });
        await Run(tx, "MATCH (e:SceneEvent {workspace:$workspace,sourceId:$source}) SET e.export='succeeded'", new { workspace = options.Workspace, source });
        return true;
    }, ct);

    private Task<bool> ExportStatusAsync(string source, string status, CancellationToken ct) => WriteAsync(async tx =>
    {
        await Run(tx, "MATCH (e:SceneEvent {workspace:$workspace,sourceId:$source}) SET e.export=$status", new { workspace = options.Workspace, source, status });
        return true;
    }, ct);

    private static bool IsInside(string path, string parent) =>
        Path.GetFullPath(path).StartsWith(Path.GetFullPath(parent) + Path.DirectorySeparatorChar, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
    private static string NoteName(string identity)
    {
        var readable = new string(identity.Take(24).Select(character => char.IsAsciiLetterOrDigit(character) || character is '.' or '_' or '-'
            ? char.ToLowerInvariant(character) : '_').ToArray());
        // name controls a portable filename; id/key retains the exact logical identity. The full hash
        // distinguishes Windows case/sanitization aliases without relying on Relate's filename rewrite.
        return "n-" + readable + "-" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
    }
    private static IEnumerable<string> VaultFiles(string directory)
    {
        if (!Directory.Exists(directory)) yield break;
        if (File.GetAttributes(directory).HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Mind export does not replace linked directories.");
        foreach (var entry in Directory.EnumerateFileSystemEntries(directory))
        {
            if (Path.GetFileName(entry).StartsWith(".cypherlite", StringComparison.Ordinal)) continue;
            var attributes = File.GetAttributes(entry);
            if (attributes.HasFlag(FileAttributes.ReparsePoint)) throw new IOException("Mind export does not replace linked files.");
            if (attributes.HasFlag(FileAttributes.Directory))
            {
                foreach (var file in VaultFiles(entry)) yield return file;
            }
            else yield return entry;
        }
    }
    private static async Task<string> MindHashAsync(string directory, CancellationToken ct)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var file in VaultFiles(directory)
            .OrderBy(path => Path.GetRelativePath(directory, path), StringComparer.Ordinal))
        {
            hash.AppendData(Encoding.UTF8.GetBytes(Path.GetRelativePath(directory, file).Replace('\\', '/') + "\0"));
            hash.AppendData(await File.ReadAllBytesAsync(file, ct));
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }
}
