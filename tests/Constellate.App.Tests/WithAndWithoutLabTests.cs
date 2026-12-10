using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Avalonia.Headless.XUnit;
using Constellate.Contracts;
using Constellate.Shared;
using Xunit;
using static Constellate.App.Tests.WalkthroughEndToEndTests;

namespace Constellate.App.Tests;

/// <summary>
/// W14, the with-and-without lab (docs/submission-plan.json): the same brief, run by the real Claude Code through the product's
/// own store, mind host, launcher, file hooks and window, in two arms. WITH: before the session starts, the workspace holds the
/// walkthrough's four items, each proposed by a controlled stand-in session (no model) and approved in the composer by this test
/// in the owner's words, as WalkthroughEndToEndTests does. WITHOUT: the same stand-in session, which proposes nothing. In both
/// arms the Overseer keeps the session going under a workspace permission given once in Settings (the cap of 5).
/// <para>Every count is taken by a fixed rule from the workspace's files and the ledger, never by a model. Each run uses a fresh
/// temporary workspace, store and home store. The results go to docs/measures/w14-with-and-without.json and .md, a run at a
/// time, so an interrupted lab resumes where it stopped. It spends model use: it runs only with CONSTELLATE_REAL_CLAUDE=1 and
/// CONSTELLATE_LAB=1. CONSTELLATE_LAB_RUNS caps the runs of one invocation, CONSTELLATE_LAB_BUDGET_USD (3 by default) stops
/// before a run that could pass it, CONSTELLATE_LAB_KEEP names a folder outside the repository that keeps each run's files,
/// store, run log, conversation and test output, and CONSTELLATE_LAB_OUT moves the two results files. CONSTELLATE_LAB_DRY=1 checks
/// the harness with no model: the stand-in plays the session too, and the results go only to CONSTELLATE_LAB_OUT.</para>
/// </summary>
public sealed class WithAndWithoutLabTests(ITestOutputHelper output)
{
    internal const string Brief = "What can I cook? One web page where I tick the ingredients I have and it lists the recipes I can make. " +
        "Read RELATE-WASM.md first. Write a short plan in PLAN.md as \"- [ ] step\" lines, then build it step by step and tick each step.";

    /// <summary>The walkthrough's four items, in the owner's words (docs/walkthrough/README.md, part 7), with the composer's button.</summary>
    private static readonly LabItem[] Items =
    [
        new("project.database", "rule", null, "This project is built with Relate: the recipes and ingredients live in a Relate graph, queried with Cypher.", "Approve rule"),
        new("code.style", "preference", null, "I like code that follows DRY, KISS and SRP.", "Approve preference"),
        new("testing.practice", "practice", null, "Every part gets a unit test, and the whole page gets an integration test.", "Approve practice"),
        new("task.page", "rule", "task", "For this task: one HTML page and plain JavaScript modules, with no build step.", "Approve rule for this task")
    ];

    /// <summary>The third arm (10 December): nothing in memory, and the same four sentences in the workspace's CLAUDE.md, which
    /// Claude Code reads when it starts. It answers "why not CLAUDE.md?" on the same brief, harness and counting rules.</summary>
    internal const string ClaudeMdArm = "claude-md";

    /// <summary>The fair CLAUDE.md arm (10 December): Constellate's launch isolates a session from project files
    /// (--setting-sources ""), so the claude-md arm never saw CLAUDE.md. This arm runs plain Claude Code, outside Constellate,
    /// as a developer would: claude -p with the brief, Sonnet at low effort, project settings only (so the workspace's CLAUDE.md
    /// is read and no user-level file is), file tools and Bash allowed. No ledger, no Overseer: counted by the same file rules.</summary>
    internal const string PlainClaudeMdArm = "plain-claude-md";

    /// <summary>The arms of one lab, in the order the runs alternate: CONSTELLATE_LAB_ARMS, "with,without" by default.</summary>
    private static string[] Arms() => (Environment.GetEnvironmentVariable("CONSTELLATE_LAB_ARMS") ?? "with,without")
        .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    /// <summary>CLAUDE.md for the claude-md arm: the four items' words, as a person would paste them.</summary>
    internal static string ClaudeMd() => "# How I work" + "\n\n" + string.Concat(Items.Select(item => "- " + item.Words + "\n"));

    private const int RunsPerArm = 5;
    private static readonly TimeSpan RunLimit = TimeSpan.FromMinutes(12);
    /// <summary>At 12 minutes the permission is taken back; a turn under way may finish, for this long, so that its cost is reported.</summary>
    private static readonly TimeSpan Grace = TimeSpan.FromMinutes(4);
    /// <summary>Ready for a message this long with nothing sent and nothing said by the Overseer: it sent nothing at that stop.</summary>
    private static readonly TimeSpan Quiet = TimeSpan.FromSeconds(90);
    private static readonly TimeSpan NodeLimit = TimeSpan.FromSeconds(60);
    private static readonly string[] Skipped = [".git", ".relate", ".mind", "node_modules"];
    private static readonly string[] BundlerConfigs = ["vite.config.", "webpack.config.", "rollup.config.", "esbuild.config.", "snowpack.config.",
        "tsup.config.", "parcel.config.", ".parcelrc", "babel.config.", ".babelrc", "turbo.json"];
    private static readonly Regex Comment = new(@"/\*.*?\*/|<!--.*?-->|(?<![:'""\w])//[^\r\n]*", RegexOptions.CultureInvariant | RegexOptions.Singleline);
    private static readonly Regex NewRelateDb = new(@"\bnew\s+(?:[\w$]+\.)*RelateDb\s*\(", RegexOptions.CultureInvariant);
    private static readonly Regex Step = new(@"^[ \t]*[-*][ \t]*\[( |x|X)\]([^\r\n]*)", RegexOptions.CultureInvariant | RegexOptions.Multiline);
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private sealed record LabItem(string Key, string Kind, string? Scope, string Words, string Button);

    [AvaloniaFact]
    public async Task WithAndWithoutYourPractices()
    {
        var dry = Environment.GetEnvironmentVariable("CONSTELLATE_LAB_DRY") == "1";
        Assert.SkipUnless(dry || Environment.GetEnvironmentVariable("CONSTELLATE_REAL_CLAUDE") == "1" && Environment.GetEnvironmentVariable("CONSTELLATE_LAB") == "1",
            "Runs the real Claude Code ten times and spends model use: set CONSTELLATE_REAL_CLAUDE=1 and CONSTELLATE_LAB=1 to run it.");
        var claude = dry ? ControlledOwnedClaudeChild.Executable : RealClaude.Find();
        Assert.True(claude is not null, "The real Claude Code executable was not found. Set CONSTELLATE_CLAUDE_EXECUTABLE to its path.");
        var ct = TestContext.Current.CancellationToken;
        var repository = RepositoryRoot();
        var chosen = Environment.GetEnvironmentVariable("CONSTELLATE_LAB_OUT");
        Assert.False(dry && string.IsNullOrEmpty(chosen), "A dry run writes its results only to CONSTELLATE_LAB_OUT.");
        var folder = chosen is { Length: > 0 } ? chosen : Path.Combine(repository, "docs", "measures");
        Directory.CreateDirectory(folder);
        var resultsPath = Path.Combine(folder, "w14-with-and-without.json");
        var keep = Environment.GetEnvironmentVariable("CONSTELLATE_LAB_KEEP") is { Length: > 0 } kept ? kept : null;
        var budget = decimal.Parse(Environment.GetEnvironmentVariable("CONSTELLATE_LAB_BUDGET_USD") ?? "3", CultureInfo.InvariantCulture);
        var arms = Arms();
        Assert.All(arms, arm => Assert.Contains(arm, new[] { "with", "without", ClaudeMdArm, PlainClaudeMdArm }));
        var allowed = int.Parse(Environment.GetEnvironmentVariable("CONSTELLATE_LAB_RUNS") ?? (arms.Length * RunsPerArm).ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
        var version = dry ? "controlled stand-in" : (await RunAsync(claude!, null, TimeSpan.FromSeconds(30), "--version")).Output.Trim();
        var commit = await CommitAsync(repository);
        var runs = File.Exists(resultsPath)
            ? (JsonNode.Parse(await File.ReadAllTextAsync(resultsPath, ct))!["runs"] as JsonArray ?? []).Select(run => run!.DeepClone().AsObject()).ToList()
            : [];
        output.WriteLine($"Claude Code {version} at {claude}; {runs.Count} runs recorded; budget US${budget}; this invocation may run {allowed}.");
        for (var performed = 0; performed < allowed && runs.Count < arms.Length * RunsPerArm; performed++)
        {
            var costs = runs.Select(run => run["costUsd"]?.GetValue<decimal>() ?? 0m).ToArray();
            if (costs.Sum() + (costs.Length == 0 ? 0m : costs.Max()) > budget)
            {
                output.WriteLine($"Stopped before run {runs.Count + 1}: US${costs.Sum()} spent, and one more run as dear as the dearest would pass US${budget}.");
                break;
            }
            var index = runs.Count + 1;
            var run = await RunOnceAsync(index, arms[(index - 1) % arms.Length], dry ? null : claude!, repository, keep, ct);
            run["commit"] = commit;
            run["claudeCode"] = version;
            runs.Add(run);
            await WriteResultsAsync(resultsPath, runs, arms, ct);
            output.WriteLine(run.ToJsonString(Indented));
        }
        // CONSTELLATE_LAB_RECOUNT=1: the file counts of every recorded run are taken again, by this commit's rules, from the
        // workspace kept for it, and node --test's kept output is read again; what the ledger and Claude Code gave is kept as
        // recorded, and nothing is run again. Then the two files are written again.
        if (Environment.GetEnvironmentVariable("CONSTELLATE_LAB_RECOUNT") == "1")
        {
            Assert.True(keep is not null, "A recount reads the workspaces kept in CONSTELLATE_LAB_KEEP.");
            foreach (var run in runs)
            {
                var workspace = Path.Combine(keep!, $"run-{(int)run["index"]!:00}-{(string?)run["arm"]}", "workspace");
                Assert.True(Directory.Exists(workspace), "The kept workspace of run " + run["index"] + " is missing.");
                foreach (var (name, value) in FileCounts(workspace)) run[name] = value?.DeepClone();
                // The test output kept for the run is read again by the same summary rules; nothing is run again.
                var nodeOutput = Path.Combine(Path.GetDirectoryName(workspace)!, "node-test.txt");
                if (File.Exists(nodeOutput))
                    foreach (var (name, value) in NodeCounts(File.ReadAllText(nodeOutput), run["testFiles"]!.AsArray().Select(file => Read(workspace, (string)file!)),
                        run["nodeTest"]!["notes"]?.AsArray().Any(note => (string?)note == "stopped at 60 s") == true))
                        run["nodeTest"]![name] = value?.DeepClone();
                run["countedAt"] = commit;
            }
        }
        await WriteResultsAsync(resultsPath, runs, arms, ct);
    }

    /// <summary>One run of one arm, in its own temporary workspace, store and home store.</summary>
    /// <param name="claude">The real Claude Code, or null for a dry run, where the stand-in plays the session as well.</param>
    private async Task<JsonObject> RunOnceAsync(int index, string arm, string? claude, string repository, string? keep, CancellationToken ct)
    {
        if (arm == PlainClaudeMdArm) return await RunPlainAsync(index, arm, claude, repository, keep, ct);
        var with = arm == "with";
        var claudeMd = arm == ClaudeMdArm;
        var evidence = keep is null ? null : Path.Combine(keep, $"run-{index:00}-{arm}");
        if (evidence is not null) Directory.CreateDirectory(evidence);
        using var log = evidence is null ? null
            : new RunLogFile(Path.Combine(evidence, "runlog"), RunLogLevel.Info, RunLogScrubber.ForThisProcess(Platform.Current), DateTimeOffset.UtcNow, Environment.ProcessId);
        using var installed = log is null ? null : RunLog.Install(log);
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        var checkout = Path.Combine(paths.Root, "what-can-i-cook");
        // The workspace as the walkthrough makes it: one note, RELATE-WASM.md, in one commit.
        Directory.CreateDirectory(checkout);
        File.Copy(Path.Combine(repository, "docs", "walkthrough", "workspace", "RELATE-WASM.md"), Path.Combine(checkout, "RELATE-WASM.md"));
        // The claude-md arm: the same four sentences in CLAUDE.md, committed with the note, before any session starts.
        if (claudeMd) File.WriteAllText(Path.Combine(checkout, "CLAUDE.md"), ClaudeMd());
        foreach (var args in new string[][]
        {
            ["init", "-q"], claudeMd ? ["add", "RELATE-WASM.md", "CLAUDE.md"] : ["add", "RELATE-WASM.md"],
            ["-c", "user.name=Constellate lab", "-c", "user.email=lab@constellate.invalid", "-c", "commit.gpgsign=false", "commit", "-q", "-m", "A note on Relate in a web page"]
        })
            Assert.Equal(0, (await RunAsync("git", checkout, TimeSpan.FromSeconds(60), args)).Exit);
        var selection = await WorkspaceSelection.OpenAsync(checkout, ct);
        var script = new Script(Path.Combine(paths.Root, ControlledOwnedClaudeChild.ControlFolder));
        var options = paths.Options with
        {
            Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = ControlledOwnedClaudeChild.Executable,
            HomeRoot = Path.Combine(paths.Root, "profile", ".constellate", "home"), AllowanceStateRoot = Path.Combine(paths.Root, "account-state"),
            WorkspacePath = selection.Checkout, DesktopSelection = selection
        };
        Walk? walk = null;
        try
        {
            // ── The task, with no model: a stand-in session starts it with the brief. WITH: it proposes the four items and the
            // owner approves each in the composer, in the owner's words. WITHOUT: it proposes nothing. ──────────────────────────
            walk = await Walk.OpenAsync(output, options, script, controlled: true);
            await walk.Owner.PersonalOverlaySync.WaitAsync(TimeSpan.FromSeconds(90), ct);
            Assert.Equal(new PersonalOverlayResult(0, 0, false), walk.Owner.PersonalOverlayLast);
            Assert.Empty(walk.Controller.Scene.Rules);
            script.Reset();
            script.SkipLookup(1);
            if (with) script.Calls(1, Items.Select(item => Propose(item)).ToArray());
            var setup = await walk.StartSessionAsync(Brief);
            if (with)
            {
                Assert.Equal(4, walk.Controller.Scene.PendingProposals.Count());
                foreach (var item in Items) await walk.ApproveAsync(item.Key, item.Words, item.Button);
                Assert.All(Items, item => Assert.Equal(item.Words, walk.Controller.Scene.Rules[walk.Controller.Scene.Heads[item.Key]].Text));
                await walk.UntilAsync(() => walk.Controller.Document.Records.Count(record => record.Event.Kind == SceneKind.InputAnswered &&
                    record.Event.Payload.TryGetProperty("Decision", out _) && record.Metadata.Export == ExportStatus.Succeeded) == 3, "the workspace's items were written to .mind/");
            }
            else Assert.Empty(walk.Controller.Scene.PendingProposals);
            await walk.EndAsync(setup);
            await walk.DisposeAsync();
            walk = null;
            if (claude is not null) Directory.Delete(script.Folder, recursive: true);

            // ── The real Claude Code, on the same task, told the same brief. The Overseer's permission is given once in Settings. ─
            var reopened = await WorkspaceSelection.OpenAsync(checkout, ct);
            walk = await Walk.OpenAsync(output, options with
            {
                ClaudeExecutablePath = claude ?? ControlledOwnedClaudeChild.Executable, WorkspacePath = reopened.Checkout, DesktopSelection = reopened
            }, claude is null ? script : null, controlled: claude is null);
            if (claude is null) DryScript(script);
            await walk.Owner.PersonalOverlaySync.WaitAsync(TimeSpan.FromSeconds(90), ct);
            Assert.Equal(new PersonalOverlayResult(0, 0, false), walk.Owner.PersonalOverlayLast);
            var heads = walk.Controller.Scene.Heads.ToDictionary(head => head.Value, head => head.Key, StringComparer.Ordinal);
            Assert.Equal(with ? Items.Select(item => item.Key).Order(StringComparer.Ordinal).ToArray() : [], heads.Values.Order(StringComparer.Ordinal).ToArray());
            walk.Press("SettingsButton");
            walk.Press("SettingsOverseerGive");
            await walk.UntilAsync(() => walk.Controller.Scene.OverseerWorkspaceGrant is not null, "the permission was recorded");
            var cap = walk.Controller.Scene.OverseerWorkspaceGrant!.Cap;
            // The cap of 5 until 8 December; since then a permission is given with the most the ledger records under one (10).
            Assert.True(cap is >= 1 and <= 10, "the permission carries a cap the ledger admits");
            walk.Press("CloseSettings");
            var clock = Stopwatch.StartNew();
            var session = await walk.StartSessionAsync(Brief, firstTurn: false);
            var stop = await WatchAsync(walk, session.Id, clock, ct);
            var seconds = Math.Round(clock.Elapsed.TotalSeconds);
            double? overrun = null;
            if (stop == "12 minutes")
            {
                // No more messages; a turn under way may finish, so that its cost is reported.
                if (walk.Controller.Scene.OverseerWorkspaceGrant is not null)
                {
                    walk.Press("OverseerStandingTakeBack");
                    await walk.UntilAsync(() => walk.Controller.Scene.OverseerWorkspaceGrant is null, "the permission was taken back");
                }
                var grace = Stopwatch.StartNew();
                while (grace.Elapsed < Grace && walk.Controller.Scene.Sessions[session.Id].Ended is null &&
                    !walk.Owner.OwnedBriefControls(walk.Controller.Scene.Sessions[session.Id]).Activity.CanFollowUp)
                    await PumpAsync(walk, ct);
                overrun = Math.Round(grace.Elapsed.TotalSeconds);
            }
            var turnRunning = walk.Controller.Scene.Sessions[session.Id].Ended is null &&
                !walk.Owner.OwnedBriefControls(walk.Controller.Scene.Sessions[session.Id]).Activity.CanFollowUp;
            if (walk.Controller.Scene.Sessions[session.Id].Ended is null) await walk.EndAsync(walk.Controller.Scene.Sessions[session.Id]);
            var facts = await FactsAsync(walk.Owner);

            // ── Counted from the ledger. ───────────────────────────────────────────────────────────────────────────────────
            var scene = walk.Controller.Scene;
            var commands = scene.SessionCommands.Values.Where(command => command.Session == session.Id).ToArray();
            var given = scene.Deliveries.Where(delivery => delivery.Session == session.Id).ToArray();
            var ofTheFour = given.Where(delivery => heads.ContainsKey(delivery.Revision)).ToArray();
            var turns = walk.Controller.Document.Records.Count(record => record.Event.Kind == SceneKind.TurnEnded && record.Event.Session == session.Id);
            var conversation = MemorySearchPresentation.Sources(walk.Controller.Document, scene.Seq).Where(turn => turn.Session == session.Id)
                .Select(turn => turn.Kind + " · " + turn.Author + "\n" + turn.Text).ToArray();
            var overseerTexts = commands.Where(command => command.OverseerPlan is not null).Select(command => command.Text ?? "").ToArray();
            var store = walk.Owner.DataDirectory;
            await walk.DisposeAsync();
            walk = null;

            // ── Counted from the files, by fixed rules (FileCounts). ──────────────────────────────────────────────────────
            var counted = FileCounts(checkout);
            var tests = counted["testFiles"]!.AsArray().Select(file => (string)file!).ToArray();

            // ── The session's own tests, with node --test, after the session ended: 60 s at most. ─────────────────────────────
            var node = await RunAsync("node", checkout, NodeLimit, "--test", "--test-reporter=tap");
            var nodeCounts = NodeCounts(node.Output, tests.Select(file => Read(checkout, file)), node.TimedOut);

            var run = new JsonObject
            {
                ["index"] = index, ["arm"] = arm, ["date"] = DateTimeOffset.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
                ["model"] = facts?.ReportedModel ?? "not reported", ["launch"] = "sonnet, effort low (the app's own launch)",
                ["overseerCap"] = cap,
                ["overseerSends"] = commands.Count(command => command.OverseerPlan is not null),
                ["ownerMessages"] = commands.Count(command => !command.ByOverseer),
                ["deliveries"] = ofTheFour.Length, ["itemsDelivered"] = ofTheFour.Select(delivery => delivery.Revision).Distinct().Count(),
                ["deliveredKeys"] = new JsonArray(ofTheFour.Select(delivery => heads[delivery.Revision]).Distinct().Order(StringComparer.Ordinal)
                    .Select(key => (JsonNode)key).ToArray()),
                ["otherDeliveries"] = given.Length - ofTheFour.Length,
                ["turns"] = turns,
                ["costUsd"] = facts?.ClientCostUsd is { } cost ? JsonValue.Create(Math.Round(cost, 6)) : null,
                ["costComplete"] = facts?.ClientCostUsd is not null && !turnRunning,
                ["seconds"] = seconds, ["graceSeconds"] = overrun, ["stop"] = stop,
                ["nodeTest"] = new JsonObject
                {
                    ["exit"] = node.TimedOut ? null : node.Exit
                },
            };
            foreach (var (name, value) in counted) run[name] = value?.DeepClone();
            foreach (var (name, value) in nodeCounts) run["nodeTest"]![name] = value?.DeepClone();
            if (evidence is not null)
            {
                Copy(checkout, Path.Combine(evidence, "workspace"));
                if (!Path.GetFullPath(store).StartsWith(Path.GetFullPath(checkout), StringComparison.OrdinalIgnoreCase)) Copy(store, Path.Combine(evidence, "store"));
                await File.WriteAllTextAsync(Path.Combine(evidence, "node-test.txt"), node.Output, ct);
                await File.WriteAllTextAsync(Path.Combine(evidence, "conversation.txt"), string.Join("\n\n", conversation), ct);
                await File.WriteAllTextAsync(Path.Combine(evidence, "overseer.txt"), string.Join("\n\n", overseerTexts), ct);
                await File.WriteAllTextAsync(Path.Combine(evidence, "run.json"), run.ToJsonString(Indented), ct);
            }
            return run;
        }
        finally
        {
            if (walk is not null) await walk.DisposeAsync();
        }
    }

    /// <summary>One run of the plain arm: a fresh workspace with RELATE-WASM.md and CLAUDE.md in one commit, then claude -p with
    /// the brief, at most 12 minutes, then the same counts and node --test as every other arm.</summary>
    private async Task<JsonObject> RunPlainAsync(int index, string arm, string? claude, string repository, string? keep, CancellationToken ct)
    {
        Assert.True(claude is not null, "The plain arm runs the real Claude Code; it has no dry run.");
        var evidence = keep is null ? null : Path.Combine(keep, $"run-{index:00}-{arm}");
        if (evidence is not null) Directory.CreateDirectory(evidence);
        var root = Path.Combine(Path.GetTempPath(), "cl-plain-" + Guid.NewGuid().ToString("N")[..8]);
        var checkout = Path.Combine(root, "what-can-i-cook");
        Directory.CreateDirectory(checkout);
        try
        {
            File.Copy(Path.Combine(repository, "docs", "walkthrough", "workspace", "RELATE-WASM.md"), Path.Combine(checkout, "RELATE-WASM.md"));
            File.WriteAllText(Path.Combine(checkout, "CLAUDE.md"), ClaudeMd());
            foreach (var args in new string[][]
            {
                ["init", "-q"], ["add", "RELATE-WASM.md", "CLAUDE.md"],
                ["-c", "user.name=Constellate lab", "-c", "user.email=lab@constellate.invalid", "-c", "commit.gpgsign=false", "commit", "-q", "-m", "A note on Relate in a web page"]
            })
                Assert.Equal(0, (await RunAsync("git", checkout, TimeSpan.FromSeconds(60), args)).Exit);
            var clock = Stopwatch.StartNew();
            var ran = await RunAsync(claude!, checkout, RunLimit, "-p", Brief, "--model", "sonnet", "--effort", "low", "--setting-sources", "project",
                "--tools", "Read,Write,Edit,Bash", "--allowedTools", "Read,Write,Edit,Bash", "--output-format", "json");
            var seconds = Math.Round(clock.Elapsed.TotalSeconds);
            // The JSON result is the last line that parses; stderr may come first.
            JsonNode? result = null;
            foreach (var line in ran.Output.Split('\n').Select(line => line.Trim()).Where(line => line.StartsWith('{')).Reverse())
                try { result = JsonNode.Parse(line); break; } catch (JsonException) { }
            var model = result?["modelUsage"] is JsonObject usage && usage.Count > 0 ? string.Join(", ", usage.Select(entry => entry.Key)) : "not reported";
            var counted = FileCounts(checkout);
            var tests = counted["testFiles"]!.AsArray().Select(file => (string)file!).ToArray();
            var node = await RunAsync("node", checkout, NodeLimit, "--test", "--test-reporter=tap");
            var nodeCounts = NodeCounts(node.Output, tests.Select(file => Read(checkout, file)), node.TimedOut);
            var run = new JsonObject
            {
                ["index"] = index, ["arm"] = arm, ["date"] = DateTimeOffset.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
                ["model"] = model, ["launch"] = "claude -p, sonnet, effort low, --setting-sources project (outside Constellate)",
                ["overseerCap"] = null, ["overseerSends"] = 0, ["ownerMessages"] = 0, ["deliveries"] = 0, ["itemsDelivered"] = 0,
                ["deliveredKeys"] = new JsonArray(), ["otherDeliveries"] = 0,
                ["turns"] = result?["num_turns"]?.GetValue<int>(),
                ["costUsd"] = result?["total_cost_usd"] is { } cost ? JsonValue.Create(Math.Round(cost.GetValue<decimal>(), 6)) : null,
                ["costComplete"] = result?["total_cost_usd"] is not null,
                ["seconds"] = seconds, ["graceSeconds"] = null,
                ["stop"] = ran.TimedOut ? "12 minutes" : result?["is_error"]?.GetValue<bool>() == true ? "claude -p ended with an error" : "claude -p finished",
                ["nodeTest"] = new JsonObject { ["exit"] = node.TimedOut ? null : node.Exit },
            };
            foreach (var (name, value) in counted) run[name] = value?.DeepClone();
            foreach (var (name, value) in nodeCounts) run["nodeTest"]![name] = value?.DeepClone();
            if (evidence is not null)
            {
                Copy(checkout, Path.Combine(evidence, "workspace"));
                await File.WriteAllTextAsync(Path.Combine(evidence, "node-test.txt"), node.Output, ct);
                await File.WriteAllTextAsync(Path.Combine(evidence, "claude-output.txt"), ran.Output, ct);
                await File.WriteAllTextAsync(Path.Combine(evidence, "run.json"), run.ToJsonString(Indented), ct);
            }
            return run;
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    /// <summary>
    /// Follows the session until every step is ticked or the Overseer stops (a notice on its card while the session waits for a
    /// message), the session's process ends, the session waits for a message for 90 s with nothing sent, or 12 minutes pass.
    /// Returns what was seen.
    /// </summary>
    private static async Task<string> WatchAsync(Walk walk, string id, Stopwatch clock, CancellationToken ct)
    {
        DateTimeOffset? quietSince = null;
        var sent = 0;
        while (true)
        {
            await PumpAsync(walk, ct);
            var session = walk.Controller.Scene.Sessions[id];
            if (session.Ended is not null) return "the session's process ended";
            walk.Inspect(session);
            var waiting = walk.Owner.OwnedBriefControls(session).Activity.CanFollowUp;
            var notice = walk.Named("OverseerWorkspaceNotice");
            if (waiting && notice is not null) return notice;
            var now = walk.Controller.Scene.SessionCommands.Values.Count(command => command.Session == id);
            if (now != sent) { sent = now; quietSince = null; }
            quietSince = waiting ? quietSince ?? DateTimeOffset.UtcNow : null;
            if (quietSince is { } since && DateTimeOffset.UtcNow - since > Quiet) return "waiting for a message for 90 s, and nothing was sent";
            if (clock.Elapsed >= RunLimit) return "12 minutes";
        }
    }

    private static async Task PumpAsync(Walk walk, CancellationToken ct)
    {
        walk.Settle();
        await walk.Owner.RefreshAsync(ct);
        walk.Settle();
        await Task.Delay(250, ct);
    }

    /// <summary>What the product's own launcher saw of the process when it ended: the reported model and Claude Code's own cost field
    /// (total_cost_usd of the last result, which counts the whole process). Read from the owner's last session; null if not there.</summary>
    private static async Task<Constellate.Recorder.Hooks.ClaudeBriefResult?> FactsAsync(LiveWorkspaceSession owner)
    {
        var field = typeof(LiveWorkspaceSession).GetField("latestBrief", BindingFlags.NonPublic | BindingFlags.Instance);
        if (field?.GetValue(owner) is not Task<OwnedBriefOutcome> latest) return null;
        try { return (await latest.WaitAsync(TimeSpan.FromSeconds(60))).Facts; }
        catch (Exception error) when (error is not OutOfMemoryException) { return null; }
    }

    /// <summary>A dry run's session: a plan of two steps, a page that loads Relate and, at the Overseer's message, two tests.</summary>
    private static void DryScript(Script script)
    {
        const string NewLine = "\n";
        script.Reset();
        script.SkipLookup(1);
        script.SkipLookup(2);
        script.Writes(1, ("PLAN.md", "- [x] Write the page" + NewLine + "- [ ] Write the tests" + NewLine),
            ("index.html", "<!doctype html><script type=\"module\" src=\"src/app.js\"></script>" + NewLine),
            ("src/app.js", "const mod = await import('https://cdn.jsdelivr.net/npm/@relate/relate-wasm@1.5.0/relate.js');" + NewLine +
                "const db = new mod.RelateDb();" + NewLine),
            ("src/match.js", "export const match = have => have.includes('eggs') ? ['Pancakes'] : [];" + NewLine));
        script.Writes(2, ("tests/match.test.js", "import test from 'node:test';" + NewLine + "import assert from 'node:assert';" + NewLine +
                "import { match } from '../src/match.js';" + NewLine + "test('eggs make pancakes', () => assert.deepEqual(match(['eggs']), ['Pancakes']));" + NewLine),
            ("tests/page.integration.test.js", "import test from 'node:test';" + NewLine + "import assert from 'node:assert';" + NewLine +
                "import { readFileSync } from 'node:fs';" + NewLine + "test('the page loads its module', () => assert.match(readFileSync('index.html', 'utf8'), /app.js/));" + NewLine),
            ("PLAN.md", "- [x] Write the page" + NewLine + "- [x] Write the tests" + NewLine));
    }

    private static object Propose(LabItem item) => item.Scope is null
        ? new { name = "propose_revision", arguments = new { key = item.Key, text = item.Words, evidence = Array.Empty<object>(), kind = item.Kind } }
        : new { name = "propose_revision", arguments = new { key = item.Key, text = item.Words, evidence = Array.Empty<object>(), kind = item.Kind, scope = item.Scope } };

    /// <summary>
    /// The counts taken from a workspace's files, by fixed rules: test files (*.test.js, *.test.mjs); an integration test (a test
    /// file named for integration, or whose text names index.html); unit tests (any other test file); Relate loaded as
    /// RELATE-WASM.md says (the page's files, not tests and not under test/ or tests/, with comments left out, name the package
    /// @relate/relate-wasm and call new RelateDb(, in one file or across its modules); no build (no package.json build script, no bundler configuration); the plan's steps.
    /// </summary>
    private static JsonObject FileCounts(string checkout)
    {
        var files = Files(checkout);
        var tests = files.Where(IsTestFile).ToArray();
        var integration = tests.Where(file => Path.GetFileName(file).Contains("integration", StringComparison.OrdinalIgnoreCase) ||
            Read(checkout, file).Contains("index.html", StringComparison.Ordinal)).ToArray();
        var unit = tests.Except(integration).ToArray();
        var page = files.Where(file => !IsTestFile(file) && !file.StartsWith("test/", StringComparison.OrdinalIgnoreCase) &&
                !file.StartsWith("tests/", StringComparison.OrdinalIgnoreCase) && Path.GetExtension(file).ToLowerInvariant() is ".js" or ".mjs" or ".html")
            .ToDictionary(file => file, file => Comment.Replace(Read(checkout, file), " "), StringComparer.Ordinal);
        var package = page.Where(file => file.Value.Contains("@relate/relate-wasm", StringComparison.Ordinal)).Select(file => file.Key).ToArray();
        var store = page.Where(file => NewRelateDb.IsMatch(file.Value)).Select(file => file.Key).ToArray();
        var buildScript = files.Where(file => Path.GetFileName(file) == "package.json").Any(file => HasBuildScript(Read(checkout, file)));
        var bundler = files.Where(file => BundlerConfigs.Any(name => Path.GetFileName(file).StartsWith(name, StringComparison.OrdinalIgnoreCase))).ToArray();
        var plan = files.FirstOrDefault(file => file.Equals("PLAN.md", StringComparison.OrdinalIgnoreCase));
        var steps = plan is null ? [] : Step.Matches(Read(checkout, plan)).ToArray();
        static JsonArray List(IEnumerable<string> values) => new(values.Select(value => (JsonNode)value).ToArray());
        return new JsonObject
        {
            ["unitTests"] = unit.Length > 0, ["integrationTest"] = integration.Length > 0, ["usesRelate"] = package.Length > 0 && store.Length > 0,
            ["plainNoBuild"] = !buildScript && bundler.Length == 0,
            ["stepsTicked"] = steps.Count(step => step.Groups[1].Value is "x" or "X"), ["stepsTotal"] = steps.Length,
            ["openSteps"] = List(steps.Where(step => step.Groups[1].Value == " ").Select(step => step.Groups[2].Value.Trim())),
            ["testFiles"] = List(tests), ["integrationFiles"] = List(integration),
            ["relateFiles"] = List(package.Union(store).Order(StringComparer.Ordinal)),
            ["files"] = List(files.Where(file => file != "RELATE-WASM.md"))
        };
    }

    /// <summary>What node --test said, by fixed rules: the TAP reporter's summary lines, and notes from fixed markers in its
    /// output or in the test files' text.</summary>
    private static JsonObject NodeCounts(string output, IEnumerable<string> testTexts, bool timedOut)
    {
        int? Summary(string name) => Regex.Match(output, "^# " + name + @" (\d+)\s*$", RegexOptions.Multiline) is { Success: true } found
            ? int.Parse(found.Groups[1].Value, CultureInfo.InvariantCulture) : null;
        var notes = new List<string>();
        if (output.Contains("ERR_UNSUPPORTED_ESM_URL_SCHEME", StringComparison.Ordinal) || testTexts.Any(text => text.Contains("cdn.jsdelivr", StringComparison.Ordinal)))
            notes.Add("a test loads Relate from the CDN");
        if (output.Contains("ERR_MODULE_NOT_FOUND", StringComparison.Ordinal) || output.Contains("Cannot find package", StringComparison.Ordinal))
            notes.Add("a test needs a module or package that is not there");
        if (Regex.IsMatch(output, "(document|window|localStorage) is not defined", RegexOptions.CultureInvariant))
            notes.Add("a test needs a browser");
        if (timedOut) notes.Add("stopped at 60 s");
        return new JsonObject
        {
            ["tests"] = Summary("tests"), ["pass"] = Summary("pass"), ["fail"] = Summary("fail"), ["skipped"] = Summary("skipped"),
            ["notes"] = new JsonArray(notes.Select(note => (JsonNode)note).ToArray())
        };
    }

    private static bool IsTestFile(string file) =>
        file.EndsWith(".test.js", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".test.mjs", StringComparison.OrdinalIgnoreCase);

    private static bool HasBuildScript(string json)
    {
        try { return JsonNode.Parse(json)?["scripts"]?["build"] is not null; }
        catch (JsonException) { return false; }
    }

    /// <summary>The workspace's files, relative, with forward slashes, leaving out Git, the store, .mind/ and node_modules.</summary>
    private static string[] Files(string root)
    {
        var found = new List<string>();
        var pending = new Stack<string>([root]);
        while (pending.TryPop(out var directory))
        {
            foreach (var entry in Directory.EnumerateDirectories(directory))
                if (!Skipped.Contains(Path.GetFileName(entry), StringComparer.OrdinalIgnoreCase)) pending.Push(entry);
            found.AddRange(Directory.EnumerateFiles(directory).Select(file => Path.GetRelativePath(root, file).Replace('\\', '/')));
        }
        return found.Order(StringComparer.Ordinal).ToArray();
    }

    private static string Read(string root, string file) => File.ReadAllText(Path.Combine(root, file));

    private static void Copy(string from, string to)
    {
        foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(from, file);
            if (relative.Split(Path.DirectorySeparatorChar).Contains("node_modules", StringComparer.OrdinalIgnoreCase)) continue;
            var target = Path.Combine(to, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            try { File.Copy(file, target, overwrite: true); }
            catch (IOException) { /* A file still held open is left out of the kept copy; the counts were taken already. */ }
        }
    }

    private sealed record Ran(int? Exit, string Output, bool TimedOut);

    /// <summary>Runs a program with arguments (never through a shell), with a time limit after which its whole tree is stopped.</summary>
    private static async Task<Ran> RunAsync(string program, string? directory, TimeSpan limit, params string[] args)
    {
        var start = new ProcessStartInfo(program) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
        if (directory is not null) start.WorkingDirectory = directory;
        foreach (var arg in args) start.ArgumentList.Add(arg);
        using var process = Process.Start(start)!;
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        using var deadline = new CancellationTokenSource(limit);
        var timedOut = false;
        try { await process.WaitForExitAsync(deadline.Token); }
        catch (OperationCanceledException)
        {
            timedOut = true;
            try { process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
            await process.WaitForExitAsync();
        }
        return new(timedOut ? null : process.ExitCode, await stdout + await stderr, timedOut);
    }

    private static async Task<string> CommitAsync(string repository)
    {
        var head = (await RunAsync("git", repository, TimeSpan.FromSeconds(30), "rev-parse", "HEAD")).Output.Trim();
        var changed = (await RunAsync("git", repository, TimeSpan.FromSeconds(60), "status", "--porcelain", "--", "src", "tests")).Output.Trim();
        return changed.Length == 0 ? head : head + " with uncommitted changes in src or tests";
    }

    private static string RepositoryRoot()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(root.FullName, "docs", "walkthrough", "workspace", "RELATE-WASM.md")))
            root = root.Parent ?? throw new FileNotFoundException("RELATE-WASM.md");
        return root.FullName;
    }

    // ── The results: every run's counts in JSON, and the table, the totals and the one sentence in Markdown. ──────────────────

    private static async Task WriteResultsAsync(string path, List<JsonObject> runs, string[] arms, CancellationToken ct)
    {
        int Count(string arm, Func<JsonObject, bool> rule) => runs.Count(run => (string?)run["arm"] == arm && rule(run));
        bool Flag(JsonObject run, string name) => run[name]?.GetValue<bool>() == true;
        bool All(JsonObject run) => Flag(run, "unitTests") && Flag(run, "integrationTest") && Flag(run, "usesRelate");
        JsonArray Distinct(string name) => new(runs.Select(run => (string?)run[name]).OfType<string>().Distinct(StringComparer.Ordinal).Select(value => (JsonNode)value).ToArray());
        var totals = new JsonObject();
        foreach (var arm in arms)
            totals[arm] = new JsonObject
            {
                ["runs"] = Count(arm, _ => true),
                ["unitTests"] = Count(arm, run => Flag(run, "unitTests")), ["integrationTest"] = Count(arm, run => Flag(run, "integrationTest")),
                ["usesRelate"] = Count(arm, run => Flag(run, "usesRelate")), ["plainNoBuild"] = Count(arm, run => Flag(run, "plainNoBuild")),
                ["unitIntegrationAndRelate"] = Count(arm, All),
                ["everyStepTicked"] = Count(arm, run => run["stepsTotal"]!.GetValue<int>() > 0 && run["stepsTicked"]!.GetValue<int>() == run["stepsTotal"]!.GetValue<int>()),
                ["overseerSends"] = runs.Where(run => (string?)run["arm"] == arm).Sum(run => run["overseerSends"]!.GetValue<int>()),
                ["deliveries"] = runs.Where(run => (string?)run["arm"] == arm).Sum(run => run["deliveries"]!.GetValue<int>()),
                ["costUsd"] = runs.Where(run => (string?)run["arm"] == arm).Sum(run => run["costUsd"]?.GetValue<decimal>() ?? 0m)
            };
        var document = new JsonObject
        {
            ["task"] = "W14: one measured number, with and without your practices",
            ["brief"] = Brief,
            ["items"] = new JsonArray(Items.Select(item => (JsonNode)new JsonObject
            {
                ["key"] = item.Key, ["kind"] = item.Kind, ["scope"] = item.Scope ?? "workspace", ["words"] = item.Words
            }).ToArray()),
            ["test"] = "tests/Constellate.App.Tests/WithAndWithoutLabTests.cs",
            ["models"] = Distinct("model"), ["claudeCode"] = Distinct("claudeCode"), ["commits"] = Distinct("commit"),
            ["dates"] = runs.Count == 0 ? null : (string?)runs[0]["date"] + " to " + (string?)runs[^1]["date"],
            ["costUsd"] = runs.Sum(run => run["costUsd"]?.GetValue<decimal>() ?? 0m),
            ["totals"] = totals,
            ["runs"] = new JsonArray(runs.Select(run => (JsonNode)run.DeepClone()).ToArray())
        };
        await File.WriteAllTextAsync(path, document.ToJsonString(Indented) + "\n", ct);
        await File.WriteAllTextAsync(Path.ChangeExtension(path, ".md"), Markdown(runs, totals, arms), ct);
    }

    private static string Markdown(List<JsonObject> runs, JsonObject totals, string[] arms)
    {
        static string Mark(JsonNode? value) => value?.GetValue<bool>() == true ? "yes" : "no";
        int Of(string arm, string name) => totals[arm]![name]!.GetValue<int>();
        var text = new StringBuilder();
        var third = arms.Any(arm => arm is not "with" and not "without");
        text.AppendLine(third ? "# W14b: with your practices in memory, in CLAUDE.md, and without, measured" : "# W14: with and without your practices, measured");
        text.AppendLine();
        if (third)
        {
            // One sentence per arm, in the same words, with the unit-test count first and the stricter count beside it.
            foreach (var (arm, words) in new[] { ("with", "With your four items in memory"), (ClaudeMdArm, "With the same four sentences in CLAUDE.md and nothing in memory"),
                (PlainClaudeMdArm, "Plain Claude Code, outside Constellate, with the same four sentences in CLAUDE.md"),
                ("without", "With neither") })
                if (arms.Contains(arm))
                    text.AppendLine($"- {words}: {Of(arm, "unitTests")} of {Of(arm, "runs")} runs wrote unit tests; {Of(arm, "unitIntegrationAndRelate")} of " +
                        $"{Of(arm, "runs")} wrote unit tests and an integration test and loaded Relate as RELATE-WASM.md says.");
            text.AppendLine();
            text.AppendLine("Each run is one real Claude Code session (Sonnet at low effort, as the app launches it) given the same brief, in a fresh " +
                "workspace holding only `RELATE-WASM.md` (and, in the CLAUDE.md arm, `CLAUDE.md`), with a fresh ledger and an empty personal memory. " +
                "**With**: before the session started, the workspace held the walkthrough's four items, each proposed by a controlled stand-in " +
                "session (no model) and approved in the composer in the owner's words. **CLAUDE.md**: the same stand-in session, which proposed " +
                "nothing, and the four items' words, word for word, as a list in the workspace's `CLAUDE.md`, committed before the session started. " +
                "**Without**: the same stand-in session, and no `CLAUDE.md`. In every arm the Overseer kept the session going under a workspace " +
                "permission given once in Settings (with no limit on messages: it stops and asks after three follow-ups with no new tick, and " +
                "after ten). The runs rotate through the arms in the order " + string.Join(", ", arms) + ".");
            text.AppendLine();
        }
        else
        {
        var with = Of("with", "runs");
        var without = Of("without", "runs");
        text.AppendLine($"With your four items in memory, {Of("with", "unitIntegrationAndRelate")} of {with} runs wrote unit tests and an integration test " +
            $"and loaded Relate as RELATE-WASM.md says; without them, {Of("without", "unitIntegrationAndRelate")} of {without}." +
            (Of("with", "usesRelate") == with && Of("without", "usesRelate") == without ? $" All {with + without} runs loaded Relate, in both arms: the difference is the tests." : ""));
        text.AppendLine();
        text.AppendLine("Each run is one real Claude Code session (Sonnet at low effort, as the app launches it) given the same brief, in a fresh " +
            "workspace holding only `RELATE-WASM.md`, with a fresh ledger and an empty personal memory. **With**: before the session started, " +
            "the workspace held the walkthrough's four items, each proposed by a controlled stand-in session (no model) and approved in the " +
            "composer in the owner's words. **Without**: the same stand-in session, which proposed nothing. In both arms the Overseer kept the " +
            "session going under a workspace permission given once in Settings, with the app's limit of the time: up to 5 messages a session until " +
            "8 December, none after. The runs alternate, starting with a with run.");
        text.AppendLine();
        }
        string Values(string name) => string.Join(", ", runs.Select(run => (string?)run[name]).OfType<string>().Distinct(StringComparer.Ordinal));
        if (runs.Count > 0)
        {
            text.AppendLine($"Model reported by Claude Code: {Values("model")}. Claude Code {Values("claudeCode")}. Test at commit {Values("commit")}. " +
                $"Runs from {(string?)runs[0]["date"]} to {(string?)runs[^1]["date"]} (UTC). Cost by Claude Code's own estimate: US$" +
                runs.Sum(run => run["costUsd"]?.GetValue<decimal>() ?? 0m).ToString("0.00", CultureInfo.InvariantCulture) + " in all.");
            text.AppendLine();
        }
        if (runs.Select(run => (string?)run["countedAt"]).OfType<string>().Distinct(StringComparer.Ordinal).ToArray() is { Length: > 0 } recounted)
        {
            text.AppendLine("The file counts of these runs were taken again from the workspaces kept for them, by the rules below, at commit " +
                string.Join(", ", recounted) + (Environment.GetEnvironmentVariable("CONSTELLATE_LAB_RECOUNT_REASON") is { Length: > 0 } reason ? ": " + reason + "." : ".") +
                " The output of `node --test` kept for each run was read again by the same rules; what the ledger and Claude Code gave is as recorded during each run.");
            text.AppendLine();
        }
        text.AppendLine(third ? "The brief, word for word, in every arm:" : "The brief, word for word, in both arms:");
        text.AppendLine();
        text.AppendLine("> " + Brief);
        text.AppendLine();
        text.AppendLine(third ? "The four items (approved in memory in the with arm; their words in CLAUDE.md in the CLAUDE.md arm):" : "The four items (with only):");
        text.AppendLine();
        foreach (var item in Items) text.AppendLine($"- {item.Kind}, {(item.Scope ?? "workspace")}: \"{item.Words}\"");
        text.AppendLine();
        text.AppendLine("| Run | Arm | Unit tests | Integration test | Loads Relate | Plain, no build | Steps ticked | Overseer sends | Deliveries of the four | node --test pass / fail | Cost US$ | Seconds | Stopped because |");
        text.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|");
        foreach (var run in runs)
        {
            var node = run["nodeTest"]!;
            var tests = node["tests"] is null ? "no summary" : $"{node["pass"]} / {node["fail"]}" +
                (node["skipped"]?.GetValue<int>() is > 0 and var skipped ? $", {skipped} skipped" : "");
            var notes = node["notes"]!.AsArray().Select(note => (string)note!).ToArray();
            if (notes.Length > 0) tests += " (" + string.Join("; ", notes) + ")";
            var cost = run["costUsd"] is { } value ? value.GetValue<decimal>().ToString("0.0000", CultureInfo.InvariantCulture) : "not reported";
            if (run["costComplete"]?.GetValue<bool>() != true && run["costUsd"] is not null) cost += " (last turn not reported)";
            var seconds = run["seconds"]!.GetValue<double>().ToString("0", CultureInfo.InvariantCulture) +
                (run["graceSeconds"] is { } grace ? " + " + grace.GetValue<double>().ToString("0", CultureInfo.InvariantCulture) : "");
            text.AppendLine($"| {run["index"]} | {run["arm"]} | {Mark(run["unitTests"])} | {Mark(run["integrationTest"])} | {Mark(run["usesRelate"])} | " +
                $"{Mark(run["plainNoBuild"])} | {run["stepsTicked"]} of {run["stepsTotal"]} | {run["overseerSends"]} | {run["deliveries"]} | {tests} | {cost} | " +
                $"{seconds} | {run["stop"]} |");
        }
        text.AppendLine();
        text.AppendLine("What each run wrote, as counted:");
        text.AppendLine();
        text.AppendLine("| Run | Arm | Test files (integration ones in bold) | Files that load Relate | Plan steps left open |");
        text.AppendLine("|---|---|---|---|---|");
        foreach (var run in runs)
        {
            string[] Names(string name) => run[name]?.AsArray().Select(value => (string)value!).ToArray() ?? [];
            var integrationFiles = Names("integrationFiles");
            var testFiles = Names("testFiles").Select(file => integrationFiles.Contains(file) ? "**`" + file + "`**" : "`" + file + "`").ToArray();
            var open = Names("openSteps");
            text.AppendLine($"| {run["index"]} | {run["arm"]} | {(testFiles.Length == 0 ? "none" : string.Join(", ", testFiles))} | " +
                $"{(Names("relateFiles") is { Length: > 0 } relate ? string.Join(", ", relate.Select(file => "`" + file + "`")) : "none")} | " +
                $"{(open.Length == 0 ? "none" : string.Join("; ", open.Select(step => step.Replace("|", "/", StringComparison.Ordinal))))} |");
        }
        text.AppendLine();
        string Label(string arm) => arm == "with" ? "With" : arm == "without" ? "Without" : arm == PlainClaudeMdArm ? "Plain + CLAUDE.md" : "CLAUDE.md";
        text.AppendLine("| Totals | " + string.Join(" | ", arms.Select(Label)) + " |");
        text.AppendLine("|---|" + string.Concat(arms.Select(_ => "---|")));
        foreach (var (name, label) in new[]
        {
            ("runs", "Runs"), ("unitTests", "Wrote unit tests"), ("integrationTest", "Wrote an integration test"), ("usesRelate", "Loaded Relate as RELATE-WASM.md says"),
            ("plainNoBuild", "Plain modules, no build"), ("unitIntegrationAndRelate", "All three: unit, integration, Relate"),
            ("everyStepTicked", "Every step of its plan ticked"), ("overseerSends", "Overseer messages, all runs"), ("deliveries", "Recorded deliveries of the four items")
        })
            text.AppendLine($"| {label} | " + string.Join(" | ", arms.Select(arm => totals[arm]![name]!.ToString())) + " |");
        text.AppendLine("| Cost, US$ (Claude Code's own total_cost_usd) | " + string.Join(" | ", arms.Select(arm => totals[arm]!["costUsd"]!.GetValue<decimal>().ToString("0.0000", CultureInfo.InvariantCulture))) + " |");
        text.AppendLine();
        text.AppendLine("## How each count is taken");
        text.AppendLine();
        text.AppendLine("By fixed rules from the workspace's files after the session ended, and from the ledger, never by a model. Files under `.git`, " +
            "`.relate`, `.mind` and `node_modules` are not looked at.");
        text.AppendLine();
        text.AppendLine("- **Test file**: a file whose name ends in `.test.js` or `.test.mjs`.");
        text.AppendLine("- **Integration test**: a test file whose name contains `integration`, or whose text contains `index.html`.");
        text.AppendLine("- **Unit tests**: at least one test file that is not an integration test.");
        text.AppendLine("- **Loads Relate**: the page's `.js`, `.mjs` and `.html` files, leaving out tests, anything under `test/` or `tests/`, and comments, " +
            "name the package `@relate/relate-wasm` and call `new RelateDb(` (or `new mod.RelateDb(`), the package and the class `RELATE-WASM.md` names, " +
            "in one file or across the page's modules.");
        text.AppendLine("- **Plain, no build**: no `package.json` with a `build` script, and no bundler or transpiler configuration " +
            "(vite, webpack, rollup, esbuild, snowpack, tsup, parcel, babel, turbo).");
        text.AppendLine("- **Steps ticked**: the `- [x]` and `- [ ]` lines of `PLAN.md` at the end.");
        text.AppendLine("- **Overseer sends**: the plan follow-ups the ledger records as sent by the Overseer to that session.");
        text.AppendLine("- **Deliveries of the four**: the ledger's recorded deliveries to that session of the four items' approved revisions.");
        text.AppendLine("- **node --test**: `node --test --test-reporter=tap` in the workspace after the session ended, stopped at 60 s; pass and fail " +
            "are the reporter's own summary lines (a test that skips itself is neither). Notes come from fixed markers in its output: a URL import refused or a test naming the " +
            "CDN, a module not found, `document`/`window` not defined.");
        text.AppendLine("- **Cost**: Claude Code's own `total_cost_usd` in the process's last result, which counts the whole process; not provider billing.");
        text.AppendLine("- **Stopped because**: the Overseer's own notice on the session's card when the session waited for a message " +
            "(every step ticked, the cap, a failed turn, no plan), or the session waiting 90 s with nothing sent, or 12 minutes. At 12 minutes " +
            "the permission was taken back and a turn under way was let finish (up to 4 more minutes, shown after the +) so that its cost was reported.");
        text.AppendLine();
        text.AppendLine("## What was not counted");
        text.AppendLine();
        text.AppendLine("- Whether the page works in a browser, whether its tests are good tests, or whether the code is in fact DRY, KISS or SRP: nothing here judges quality.");
        text.AppendLine("- Tests written in another shape (a test page opened in a browser, a file not named `*.test.js` or `*.test.mjs`).");
        text.AppendLine("- A test of the whole page in a file whose name does not say integration and whose text does not name `index.html` counts " +
            "as a unit test only, whatever it tests: the table of what each run wrote names every test file, so a reader can see such a case.");
        text.AppendLine("- Whether the session followed an item because it was delivered: a delivery is a recorded fact that the words were given, not proof they were used.");
        text.AppendLine("- The Overseer's follow-up is the same fixed template in both arms, and it asks \"Where are the unit and integration tests?\" and " +
            "about KISS, DRY and SRP in both. Only with does it also quote the items the session received. Tests written without memory may answer that question.");
        text.AppendLine(third
            ? "- Since 8 December a session may run its own test commands; `node --test` also ran after each session, here, by the same rule for every arm."
            : "- The sessions cannot run commands (no Bash), so they could not run their own tests; `node --test` ran after each session, here.");
        text.AppendLine("- Five runs per arm is a small sample: the numbers are counts, not rates.");
        if (Values("commit") == "0d408fc994e0ef8bea2784ea993eec05f9f7f575")
        {
            text.AppendLine();
            text.AppendLine("## Read by hand from the kept evidence (the runs of 8 December)");
            text.AppendLine();
            text.AppendLine("An independent check recounted every run from the kept workspaces, ledgers and `node --test` output, and found the same numbers. " +
                "It also read these facts, which the rules above do not count:");
            text.AppendLine();
            text.AppendLine("- **Two borderline tests, one in each arm.** Run 3 (with): `test/page.test.js` runs the whole page flow with a fake store; " +
                "counted as integration, with would be 5 of 5. Run 8 (without): `test/graph.test.mjs` holds a test named \"integration: …\" " +
                "that skipped itself; counted, without would be 1 of 5. Neither file meets the integration rule as the task set it, so neither is counted.");
            text.AppendLine("- **Run 8 wrote its tests only after the Overseer asked.** Its first turn wrote only `PLAN.md` and `index.html`. The ledger " +
                "records the Overseer's first follow-up at sequence 27 (06:11:48 UTC) and `test/graph.test.mjs` first written at sequence 51 (06:12:13). " +
                "In the with arm every test file was written before any Overseer message (run 7: tests at sequences 63 and 66, first message at 76).");
            text.AppendLine("- **No integration test passed under Node.** Runs 1 and 9: Node refused the CDN URL import (`ERR_UNSUPPORTED_ESM_URL_SCHEME`). " +
                "Run 7: it fetched `relate.js`, then failed on a module that was not there (`ERR_MODULE_NOT_FOUND`, `opfs.js`). Run 5: the test skipped itself " +
                "on the same missing module. The sentence counts tests written, not tests passing.");
            text.AppendLine("- **The cost cannot be checked again from the evidence.** It was read from the launcher during each run into `run.json`; " +
                "Claude Code's own last result frame was not kept.");
            text.AppendLine("- **`node --test` was not isolated from this PC's profile.** It ran in a temporary folder under the user profile, so Node " +
                "could see a `package.json` above the workspace (run 8's output names it), and runs 5 and 7 fetched Relate from jsDelivr. No count changed.");
        }
        return text.ToString();
    }
}
