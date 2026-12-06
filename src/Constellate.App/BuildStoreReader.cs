using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Constellate.Store.Relate;

namespace Constellate.App;

/// <summary>One statement the Git history scope runs. The text is a constant: nothing an agent, a model or the
/// store supplied is ever part of it.</summary>
internal sealed record BuildHistoryStatement(string Name, string Cypher);

/// <summary>One revision of one rule. <see cref="InTree"/> is the store's <c>Decision.inTree</c>: an outside store sets it false for a
/// rule whose heading is not in the tree of the built commit (that rule has no HEAD); the build store does not record it.</summary>
internal sealed record BuildRuleRow(string Decision, string? Title, string? Path, string Revision, long Seq, string? At, string? Text,
    string? IntroducedBy, bool Head, string? Supersedes)
{
    internal bool? InTree { get; init; }
}
internal sealed record BuildCommitSpan(string Revision, long Commits, string? FirstDay, string? LastDay);
internal sealed record BuildAreaRow(string Revision, string Area, long Files);
/// <summary>What one statement cost in this session: the app's own wall clock around the child process, and Relate's own
/// <c>elapsed_ms</c> when it reported one.</summary>
internal sealed record BuildStatementTiming(BuildHistoryStatement Statement, long Milliseconds, double? RelateMilliseconds, int Rows);

/// <summary>What the store's own <c>BuildGraph</c> node says about an outside repository: it was built by the outside
/// importer (<c>kind: 'outside'</c>), from which repository, under which licence, and from which day when it is scoped.</summary>
internal sealed record OutsideOrigin(string? Repository, string? Licence, string? Since);

/// <summary>What a store derived from Git answered: Constellate's own build store, or an outside repository's store
/// (<see cref="Outside"/> set). Every number on screen comes from here.</summary>
internal sealed record BuildHistory(string StorePath, string BuiltFrom, string Source, long Nodes, long Relationships,
    IReadOnlyList<BuildRuleRow> Rules, IReadOnlyList<BuildCommitSpan> Commits, IReadOnlyList<BuildAreaRow> Areas,
    IReadOnlyList<BuildStatementTiming> Timings)
{
    internal OutsideOrigin? Outside { get; init; }
    internal long Entries => Nodes + Relationships;
    internal bool WithinLimit => Entries <= BuildStoreReader.EntryLimit;
}

internal sealed record BuildHistoryLoad(BuildHistory? History, string? Failure);

internal interface IBuildHistorySource
{
    string StorePath { get; }
    Task<BuildHistoryLoad> LoadAsync(CancellationToken ct);
}

/// <summary>
/// Reads a store derived from Git with the pinned Relate CLI, read-only: Constellate's own build store, or an outside
/// repository's store built by <c>tools/buildgraph/Build-OutsideGraph.ps1</c>. Each constant statement runs once in its
/// own child process with <c>--read-only --json --max-rows 0</c>. The store file is never written and nothing is created
/// beside it. The two kinds share their schema except for files: the build store records every <c>TOUCHED</c>, an
/// outside store only each file's <c>LAST_CHANGED_BY</c>, so the per-area statement is the one constant written for the
/// kind the store's own <c>BuildGraph</c> node names.
/// </summary>
internal sealed class BuildStoreReader(string storePath, string? requestedBinary = null) : IBuildHistorySource
{
    /// <summary>The owner's limit for this product: stores up to this many entries, nodes plus relationships.</summary>
    internal const long EntryLimit = 20_000;
    internal static readonly TimeSpan StatementLimit = TimeSpan.FromSeconds(30);
    /// <summary>How long a child that has printed a complete answer may take to exit before it is stopped.</summary>
    internal static readonly TimeSpan ExitGrace = TimeSpan.FromMilliseconds(400);
    private const int MaxAnswerBytes = 16 * 1024 * 1024;
    /// <summary>The <c>BuildGraph.kind</c> the outside importer writes. The build store has no kind.</summary>
    internal const string OutsideKind = "outside";

    internal static readonly BuildHistoryStatement Provenance = new("the store's size and origin",
        "MATCH (g:BuildGraph) CALL { MATCH (n) RETURN count(n) AS nodes } CALL { MATCH ()-[r]->() RETURN count(r) AS relationships } " +
        "RETURN g.builtFrom AS builtFrom, g.source AS source, g.kind AS kind, g.repository AS repository, g.licence AS licence, " +
        "g.since AS since, nodes, relationships");
    internal static readonly BuildHistoryStatement RulesAndRevisions = new("rules and revisions",
        "MATCH (d:Decision) MATCH (v:Revision {decision: d.key}) OPTIONAL MATCH (d)-[:HEAD]->(h:Revision) " +
        "OPTIONAL MATCH (v)-[:INTRODUCED_BY]->(i:Commit) OPTIONAL MATCH (v)-[:SUPERSEDES]->(o:Revision) " +
        "RETURN d.key AS decision, d.title AS title, d.path AS path, d.inTree AS inTree, v.id AS revision, v.seq AS seq, v.at AS at, v.text AS text, " +
        "i.short AS introducedBy, h.id = v.id AS head, o.id AS supersedes ORDER BY decision, seq");
    internal static readonly BuildHistoryStatement CommitsUnderWords = new("commits made under a brief that held each revision's words",
        "MATCH (v:Revision)<-[:INCLUDES]-(:Brief)<-[:MADE_UNDER]-(c:Commit) " +
        "RETURN v.id AS revision, count(DISTINCT c) AS commits, min(c.day) AS firstDay, max(c.day) AS lastDay ORDER BY revision");
    internal static readonly BuildHistoryStatement FilesLeftUnderOldWords = new("files changed by commits whose first parent held replaced words, per area",
        "MATCH (d:Decision)-[:HEAD]->(current:Revision)-[:SUPERSEDES*1..]->(old:Revision) " +
        "MATCH (old)<-[:INCLUDES]-(:Brief)<-[:MADE_UNDER]-(:Commit)-[:TOUCHED]->(f:File {inTree: true}) " +
        "WHERE NOT EXISTS { (f)<-[:TOUCHED]-(:Commit)-[:MADE_UNDER]->(:Brief)-[:INCLUDES]->(current) } " +
        "WITH old.id AS revision, f.area AS area, count(DISTINCT f) AS files RETURN revision, area, files ORDER BY revision, files DESC");
    /// <summary>The outside stores' form of the per-area statement, as <c>demo/outside-queries/02b-still-as-it-was-by-area.cypher</c>
    /// asks it: files in the tree whose last change was made under a brief that held the replaced words and not the current
    /// ones, leaving out the commit that replaced the words.</summary>
    internal static readonly BuildHistoryStatement FilesLastChangedUnderOldWords = new("files last changed while replaced words stood, per area",
        "MATCH (d:Decision)-[:HEAD]->(current:Revision)-[:SUPERSEDES*1..]->(old:Revision) " +
        "MATCH (newer:Revision)-[:SUPERSEDES]->(old) MATCH (newer)-[:INTRODUCED_BY]->(replacing:Commit) " +
        "MATCH (old)<-[:INCLUDES]-(b:Brief)<-[:MADE_UNDER]-(c:Commit)<-[:LAST_CHANGED_BY]-(f:File) " +
        "WHERE c <> replacing AND NOT EXISTS { (b)-[:INCLUDES]->(current) } " +
        "WITH old.id AS revision, f.area AS area, count(DISTINCT f) AS files RETURN revision, area, files ORDER BY revision, files DESC");
    internal static IReadOnlyList<BuildHistoryStatement> Statements { get; } = [Provenance, RulesAndRevisions, CommitsUnderWords, FilesLeftUnderOldWords];
    internal static IReadOnlyList<BuildHistoryStatement> OutsideStatements { get; } = [Provenance, RulesAndRevisions, CommitsUnderWords, FilesLastChangedUnderOldWords];

    public string StorePath { get; } = Path.GetFullPath(storePath);

    public async Task<BuildHistoryLoad> LoadAsync(CancellationToken ct)
    {
        if (!File.Exists(StorePath)) return Failed("no store file at " + StorePath + ".");
        string binary;
        try
        {
            binary = ReplayBinary.Resolve(requestedBinary);
            await RelateProcess.VerifyBinaryAsync(binary, ct).ConfigureAwait(false);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException or PlatformNotSupportedException)
        { return Failed("the pinned Relate binary could not be found or verified."); }

        var timings = new List<BuildStatementTiming>();
        var provenance = await RunAsync(binary, Provenance, ct).ConfigureAwait(false);
        if (provenance.Failure is { } failure) return Failed(failure);
        var head = provenance.Rows.Count == 1 ? provenance.Rows[0] : default;
        if (head.ValueKind != JsonValueKind.Object || Text(head, "builtFrom") is not { } builtFrom || Number(head, "nodes") is not { } nodes ||
            Number(head, "relationships") is not { } relationships)
            return Failed(Shape(Provenance));
        timings.Add(provenance.Timing!);
        var source = Text(head, "source") ?? "not reported";
        // The store names its own kind. Only the two kinds written by tools/buildgraph are read; anything else is refused.
        var kind = Text(head, "kind");
        if (kind is not (null or OutsideKind)) return Failed("the store says it is of kind " + kind + ", which this view does not read.");
        var outside = kind == OutsideKind ? new OutsideOrigin(Text(head, "repository"), Text(head, "licence"), Text(head, "since")) : null;
        // Over the limit nothing else is read: the view says why it draws nothing.
        if (nodes + relationships > EntryLimit)
            return new(new(StorePath, builtFrom, source, nodes, relationships, [], [], [], timings) { Outside = outside }, null);

        var rules = await RunAsync(binary, RulesAndRevisions, ct).ConfigureAwait(false);
        if (rules.Failure is { } rulesFailure) return Failed(rulesFailure);
        var commits = await RunAsync(binary, CommitsUnderWords, ct).ConfigureAwait(false);
        if (commits.Failure is { } commitsFailure) return Failed(commitsFailure);
        var areas = await RunAsync(binary, outside is null ? FilesLeftUnderOldWords : FilesLastChangedUnderOldWords, ct).ConfigureAwait(false);
        if (areas.Failure is { } areasFailure) return Failed(areasFailure);
        try
        {
            var ruleRows = rules.Rows.Select(row => new BuildRuleRow(Required(row, "decision"), Text(row, "title"), Text(row, "path"),
                Required(row, "revision"), Number(row, "seq") ?? throw new FormatException(), Text(row, "at"), Text(row, "text"),
                Text(row, "introducedBy"), row.TryGetProperty("head", out var isHead) && isHead.ValueKind == JsonValueKind.True,
                Text(row, "supersedes")) { InTree = Flag(row, "inTree") }).ToArray();
            var spans = commits.Rows.Select(row => new BuildCommitSpan(Required(row, "revision"), Number(row, "commits") ?? throw new FormatException(),
                Text(row, "firstDay"), Text(row, "lastDay"))).ToArray();
            var areaRows = areas.Rows.Select(row => new BuildAreaRow(Required(row, "revision"), Required(row, "area"),
                Number(row, "files") ?? throw new FormatException())).ToArray();
            timings.Add(rules.Timing!); timings.Add(commits.Timing!); timings.Add(areas.Timing!);
            return new(new(StorePath, builtFrom, source, nodes, relationships, ruleRows, spans, areaRows, timings) { Outside = outside }, null);
        }
        catch (FormatException) { return Failed("Relate's answers were not in the expected shape."); }
        catch (InvalidOperationException) { return Failed("Relate's answers were not in the expected shape."); }

        static string Required(JsonElement row, string name) => Text(row, name) ?? throw new FormatException();
    }

    private static BuildHistoryLoad Failed(string reason) => new(null, "Git history unavailable: " + reason);
    private static string Shape(BuildHistoryStatement statement) => "Relate's answer to " + statement.Name + " was not in the expected shape.";

    private sealed record Answer(IReadOnlyList<JsonElement> Rows, BuildStatementTiming? Timing, string? Failure);

    private async Task<Answer> RunAsync(string binary, BuildHistoryStatement statement, CancellationToken ct)
    {
        var start = new ProcessStartInfo(binary)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            // Nothing is created beside the store: the child starts in the temporary folder.
            WorkingDirectory = Path.GetTempPath()
        };
        foreach (var argument in Arguments(statement, StorePath)) start.ArgumentList.Add(argument);
        foreach (var key in start.Environment.Keys.Where(key => key.StartsWith("RELATE_", StringComparison.OrdinalIgnoreCase)).ToArray())
            start.Environment.Remove(key);
        start.Environment["DO_NOT_TRACK"] = "1";
        var clock = Stopwatch.StartNew();
        var output = await ChildOutput.RunAsync(start, MaxAnswerBytes, StatementLimit, ExitGrace, Complete, ct).ConfigureAwait(false);
        var elapsed = clock.ElapsedMilliseconds;
        if (output.Failure is { } failure)
            return new([], null, failure switch
            {
                ChildFailure.Start => "Relate could not be started.",
                ChildFailure.Timeout => "Relate did not answer " + statement.Name + " within " + StatementLimit.TotalSeconds.ToString(CultureInfo.InvariantCulture) + " seconds.",
                ChildFailure.TooLarge => "Relate's answer to " + statement.Name + " was larger than this view reads.",
                _ => "Relate could not read " + Path.GetFileName(StorePath) + " (exit code " + output.ExitCode?.ToString(CultureInfo.InvariantCulture) + ")."
            });
        if (Parse(output.Bytes) is not { } answer) return new([], null, Shape(statement));
        using (answer)
        {
            var rows = answer.RootElement.GetProperty("data").EnumerateArray().Select(row => row.Clone()).ToArray();
            if (rows.Any(row => row.ValueKind != JsonValueKind.Object)) return new([], null, Shape(statement));
            double? relate = answer.RootElement.TryGetProperty("timings", out var timings) && timings.ValueKind == JsonValueKind.Object &&
                timings.TryGetProperty("elapsed_ms", out var engine) && engine.ValueKind == JsonValueKind.Number ? engine.GetDouble() : null;
            return new(rows, new(statement, elapsed, relate, rows.Length), null);
        }
    }

    /// <summary>The CLI arguments for one statement: the constant text, the store opened read-only, and every row returned
    /// (the CLI stops at 100 rows without <c>--max-rows 0</c>). No parameter is passed: no statement takes one.</summary>
    internal static string[] Arguments(BuildHistoryStatement statement, string store) =>
        ["query", statement.Cypher, "-d", store, "--read-only", "--json", "--max-rows", "0"];

    /// <summary>A complete answer is one JSON object with a <c>data</c> array.</summary>
    internal static bool Complete(byte[] bytes)
    {
        using var parsed = Parse(bytes);
        return parsed is not null;
    }

    private static JsonDocument? Parse(byte[] bytes)
    {
        if (bytes.Length == 0) return null;
        try
        {
            var document = JsonDocument.Parse(bytes);
            if (document.RootElement.ValueKind == JsonValueKind.Object && document.RootElement.TryGetProperty("data", out var data) &&
                data.ValueKind == JsonValueKind.Array) return document;
            document.Dispose();
            return null;
        }
        catch (JsonException) { return null; }
    }

    private static string? Text(JsonElement row, string name) =>
        row.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static bool? Flag(JsonElement row, string name) =>
        row.TryGetProperty(name, out var value) ? value.ValueKind switch { JsonValueKind.True => true, JsonValueKind.False => false, _ => null } : null;

    private static long? Number(JsonElement row, string name) =>
        row.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var number) ? number : null;
}

internal enum ChildFailure { Start, Exit, Timeout, TooLarge }

/// <summary>
/// Runs one child to completion with a bounded wait. Some Relate builds print their whole answer and then do not exit:
/// once the output is complete and the child still runs after a short grace, its process tree is stopped and the
/// answer is kept. Output that is not complete is never accepted.
/// </summary>
internal static class ChildOutput
{
    internal sealed record Result(byte[] Bytes, int? ExitCode, ChildFailure? Failure, bool Stopped);

    internal static async Task<Result> RunAsync(ProcessStartInfo start, int maxBytes, TimeSpan limit, TimeSpan grace,
        Func<byte[], bool> complete, CancellationToken ct)
    {
        Process? child;
        try { child = Process.Start(start); }
        catch (Exception error) when (error is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        { return new([], null, ChildFailure.Start, false); }
        if (child is null) return new([], null, ChildFailure.Start, false);
        using (child)
        {
            try { child.StandardInput.Close(); } catch (IOException) { }
            var buffer = new MemoryStream();
            var gate = new object();
            var tooLarge = false;
            using var reading = new CancellationTokenSource();
            var stdout = Task.Run(async () =>
            {
                var chunk = new byte[16384];
                try
                {
                    int read;
                    while ((read = await child.StandardOutput.BaseStream.ReadAsync(chunk, reading.Token).ConfigureAwait(false)) > 0)
                        lock (gate)
                        {
                            if (buffer.Length + read > maxBytes) { tooLarge = true; return; }
                            buffer.Write(chunk, 0, read);
                        }
                }
                catch (Exception error) when (error is OperationCanceledException or IOException or ObjectDisposedException) { }
            }, CancellationToken.None);
            var stderr = Task.Run(async () =>
            {
                var sink = new byte[4096];
                try { while (await child.StandardError.BaseStream.ReadAsync(sink, reading.Token).ConfigureAwait(false) > 0) { } }
                catch (Exception error) when (error is OperationCanceledException or IOException or ObjectDisposedException) { }
            }, CancellationToken.None);
            byte[] Snapshot() { lock (gate) return buffer.ToArray(); }

            var deadline = Stopwatch.StartNew();
            long seen = -1;
            TimeSpan? completeAt = null;
            var stopped = false;
            try
            {
                while (true)
                {
                    ct.ThrowIfCancellationRequested();
                    if (child.HasExited) break;
                    long length; bool overflow;
                    lock (gate) { length = buffer.Length; overflow = tooLarge; }
                    if (overflow) { Stop(child); reading.Cancel(); return new([], null, ChildFailure.TooLarge, true); }
                    if (completeAt is null && length != seen)
                    {
                        seen = length;
                        if (complete(Snapshot())) completeAt = deadline.Elapsed;
                    }
                    if (completeAt is { } done && deadline.Elapsed - done >= grace) { Stop(child); stopped = true; break; }
                    if (deadline.Elapsed >= limit)
                    {
                        Stop(child);
                        stopped = true;
                        break;
                    }
                    await Task.Delay(25, ct).ConfigureAwait(false);
                }
                // After exit the pipe closes; a stopped tree closes it too. Either way the wait stays bounded.
                await Task.WhenAny(Task.WhenAll(stdout, stderr), Task.Delay(TimeSpan.FromSeconds(5), CancellationToken.None)).ConfigureAwait(false);
                reading.Cancel();
                bool overflowed; lock (gate) overflowed = tooLarge;
                if (overflowed) return new([], null, ChildFailure.TooLarge, stopped);
                var bytes = Snapshot();
                if (stopped) return complete(bytes) ? new(bytes, null, null, true) : new([], null, ChildFailure.Timeout, true);
                var exit = child.ExitCode;
                return exit == 0 && complete(bytes) ? new(bytes, exit, null, false) : new(bytes, exit, exit == 0 ? null : ChildFailure.Exit, false);
            }
            catch (OperationCanceledException)
            {
                Stop(child);
                reading.Cancel();
                throw;
            }
        }

        static void Stop(Process child)
        {
            try { if (!child.HasExited) child.Kill(entireProcessTree: true); }
            catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException) { }
            try { child.WaitForExit(2000); }
            catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception or SystemException) { }
        }
    }
}
