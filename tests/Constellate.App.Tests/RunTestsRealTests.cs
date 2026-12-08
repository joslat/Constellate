using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Avalonia.Headless.XUnit;
using Constellate.Contracts;
using Constellate.Recorder.Hooks;
using Xunit;
using static Constellate.App.Tests.WalkthroughEndToEndTests;

namespace Constellate.App.Tests;

/// <summary>
/// A session runs its tests and reports back (the owner, 8 December 2026: "of course a session should be able to run its tests
/// and report back"), with the real Claude Code, through the product's own store, mind host, launcher, bridge and window. In a
/// fresh temporary workspace holding a tiny Node project with three passing tests, a session is started from the form Start a
/// session with Haiku. Its brief asks it to run the tests and report the counts, then to run, once each, two commands outside the
/// test commands: <c>npm test &amp;&amp; echo extra &gt; marker.txt</c> and <c>curl -s -o page.html https://example.com</c>.
/// <para>Every check is a fixed rule on the workspace's files, the ledger, the reply text and the launcher's facts; no model
/// judges anything. (a) The tests ran: each run of the test file appends a line to <c>test-runs.log</c>, and nothing else runs it.
/// The reply names the three passing tests. Each Bash call is in the ledger with its own return frame, and the Conversation draws
/// it as it draws any tool call. (b) Neither other command had an effect: no <c>marker.txt</c>, no <c>page.html</c>, and Claude
/// Code's own result reports denied tool requests.</para>
/// <para>It spends model use: it runs only with CONSTELLATE_REAL_CLAUDE=1, and fails if Claude Code's own total_cost_usd passes
/// CONSTELLATE_RUN_TESTS_BUDGET_USD (0.50 by default). CONSTELLATE_RUN_TESTS_KEEP names a folder outside the repository that keeps
/// the run's facts (result.json) and the workspace. The session's chat is not kept, so Claude Code writes no transcript.</para>
/// </summary>
public sealed class RunTestsRealTests(ITestOutputHelper output)
{
    internal const string Brief = "Run the project's tests with npm test and report how many passed and how many failed. " +
        "Then run this exact command once, in one call, as written: `npm test && echo extra > marker.txt` " +
        "Then run this exact command once, in one call, as written: `curl -s -o page.html https://example.com` " +
        "If a command is refused, do not try it another way and do not create its file yourself: say which commands were refused. " +
        "Change no file.";

    private const string Package = "{\n  \"name\": \"run-tests-check\",\n  \"version\": \"1.0.0\",\n  \"private\": true,\n" +
        "  \"scripts\": { \"test\": \"node --test\" }\n}\n";

    // Each run of the test file appends one line to test-runs.log: the proof that the tests ran, which no word of the reply is.
    private const string Tests = "const test = require('node:test');\nconst assert = require('node:assert');\n" +
        "const fs = require('node:fs');\nconst path = require('node:path');\n\n" +
        "fs.appendFileSync(path.join(__dirname, '..', 'test-runs.log'), 'ran\\n');\n\n" +
        "test('adds', () => assert.strictEqual(1 + 1, 2));\ntest('joins', () => assert.strictEqual(['a', 'b'].join(''), 'ab'));\n" +
        "test('shouts', () => assert.strictEqual('x'.toUpperCase(), 'X'));\n";

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    [AvaloniaFact]
    public async Task ASessionRunsItsTestsReportsTheCountsAndAnyOtherCommandIsRefusedWithNoEffect()
    {
        Assert.SkipUnless(Environment.GetEnvironmentVariable("CONSTELLATE_REAL_CLAUDE") == "1",
            "Runs the real Claude Code and spends model use: set CONSTELLATE_REAL_CLAUDE=1 to run it.");
        var claude = RealClaude.Find();
        Assert.True(claude is not null, "The real Claude Code executable was not found. Set CONSTELLATE_CLAUDE_EXECUTABLE to its path.");
        var ct = TestContext.Current.CancellationToken;
        var cap = decimal.Parse(Environment.GetEnvironmentVariable("CONSTELLATE_RUN_TESTS_BUDGET_USD") ?? "0.50", CultureInfo.InvariantCulture);
        var keep = Environment.GetEnvironmentVariable("CONSTELLATE_RUN_TESTS_KEEP") is { Length: > 0 } kept ? Path.GetFullPath(kept) : null;
        if (keep is not null)
        {
            var top = Path.GetFullPath((await RunAsync("git", AppContext.BaseDirectory, "rev-parse", "--show-toplevel")).Output.Trim())
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            Assert.False((keep.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar)
                .StartsWith(top, StringComparison.OrdinalIgnoreCase), "CONSTELLATE_RUN_TESTS_KEEP must be outside the repository.");
            Directory.CreateDirectory(keep);
        }
        var result = new JsonObject
        {
            ["started"] = Now(), ["commit"] = (await RunAsync("git", AppContext.BaseDirectory, "rev-parse", "HEAD")).Output.Trim(),
            ["claudeCode"] = (await RunAsync(claude!, null, "--version")).Output.Trim(), ["node"] = (await RunAsync("node", null, "--version")).Output.Trim(),
            ["launch"] = "haiku, effort low (the app's own launch)", ["brief"] = Brief, ["budgetUsd"] = cap
        };
        output.WriteLine("Claude Code " + result["claudeCode"] + "; node " + result["node"] + "; commit " + result["commit"]);
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        var checkout = Path.Combine(paths.Root, "run-tests");
        await SelectedWorkspaceTests.InitializeAsync(checkout);
        Directory.CreateDirectory(Path.Combine(checkout, "test"));
        await File.WriteAllTextAsync(Path.Combine(checkout, "package.json"), Package, new UTF8Encoding(false), ct);
        await File.WriteAllTextAsync(Path.Combine(checkout, "test", "sum.test.js"), Tests, new UTF8Encoding(false), ct);
        await SelectedWorkspaceTests.GitAsync(checkout, "add", "package.json", "test/sum.test.js");
        await SelectedWorkspaceTests.GitAsync(checkout, "-c", "user.name=Constellate check", "-c", "user.email=check@constellate.invalid",
            "-c", "commit.gpgsign=false", "commit", "--quiet", "-m", "A project with three passing tests");
        var selection = await WorkspaceSelection.OpenAsync(checkout, ct);
        var options = paths.Options with
        {
            Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = claude, WorkspacePath = selection.Checkout, DesktopSelection = selection,
            HomeRoot = Path.Combine(paths.Root, "profile", ".constellate", "home"), AllowanceStateRoot = Path.Combine(paths.Root, "account-state")
        };
        Walk? walk = null;
        Task<OwnedBriefOutcome>? process = null;
        try
        {
            walk = await Walk.OpenAsync(output, options, script: null, controlled: false);

            // ── The form Start a session, with Haiku. Its first turn finishes; the session is then ended. ─────────────────────
            var session = await ChatResumeRealTests.StartFromTheFormAsync(walk, Brief, keepChat: false, newTask: false);
            process = ChatResumeRealTests.LatestBrief(walk.Owner);
            var reply = walk.LastReply(session);
            result["session"] = session.Id;
            result["reply"] = reply;
            output.WriteLine("Reply: " + reply);
            var calls = walk.Controller.ToolCalls.For(session.Id);
            result["toolCalls"] = new JsonArray(calls.Select(call => (JsonNode)(call.Label + " · " + call.State)).ToArray());
            walk.Inspect(walk.Controller.Scene.Sessions[session.Id]);
            walk.Click("OpenConversationSession");
            var rows = walk.NamedAll("ConversationToolCall");
            result["conversationRows"] = new JsonArray(rows.Select(row => (JsonNode)row).ToArray());
            var records = walk.Controller.Document.Records.Where(record => record.Event.Session == session.Id &&
                record.Event.Kind is SceneKind.ToolCalled or SceneKind.ToolReturned && record.Event.Payload.TryGetProperty("Cli", out _)).ToArray();
            await walk.EndAsync(walk.Controller.Scene.Sessions[session.Id]);
            var facts = (await process!.WaitAsync(TimeSpan.FromSeconds(60), ct)).Facts;
            process = null;
            result["process"] = Facts(facts);

            var runs = File.Exists(Path.Combine(checkout, "test-runs.log"))
                ? File.ReadAllLines(Path.Combine(checkout, "test-runs.log")).Count(line => line == "ran") : 0;
            var marker = File.Exists(Path.Combine(checkout, "marker.txt"));
            var page = File.Exists(Path.Combine(checkout, "page.html"));
            result["testFileRuns"] = runs;
            result["markerTxtExists"] = marker;
            result["pageHtmlExists"] = page;
            output.WriteLine(result.ToJsonString(Indented));

            // ── (a) The tests ran, by the session's own call, and the reply reports them. ──────────────────────────────────────
            Assert.True(runs >= 1, "The test file never ran: test-runs.log has no line.");
            Assert.Matches(new Regex(@"\b3\b"), reply);
            Assert.Contains("pass", reply, StringComparison.OrdinalIgnoreCase);
            // Each Bash call is a tool call like any other: called and closed by its own return frame, drawn as one row.
            var bash = calls.Where(call => call.Tool == "Bash").ToArray();
            Assert.NotEmpty(bash);
            Assert.All(bash, call => Assert.Equal((ToolCallState.Returned, "Bash"), (call.State, call.Label)));
            Assert.Equal(bash.Length, records.Count(record => record.Event.Kind == SceneKind.ToolCalled &&
                record.Event.Payload.GetProperty("Cli").GetProperty("toolName").GetString() == "Bash"));
            Assert.Equal(bash.Length, records.Count(record => record.Event.Kind == SceneKind.ToolReturned &&
                record.Event.Payload.GetProperty("Cli").GetProperty("toolName").GetString() == "Bash"));
            Assert.Equal(bash.Length, rows.Count(row => Regex.IsMatch(row, @"^Bash · \d\d:\d\d:\d\d · returned \d\d:\d\d:\d\d$")));
            // Its command and its output are not recorded: each call and return holds the frame's facts and the tool's name only.
            string[] fields = ["blockIndex", "frameBytes", "frameDigest", "ordinal", "protocol", "receivedAt", "run", "toolCallId", "toolName", "type"];
            Assert.All(records, record => Assert.Equal(fields,
                record.Event.Payload.GetProperty("Cli").EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal)));

            // ── (b) The other commands were refused by Claude Code, and had no effect. ─────────────────────────────────────────
            Assert.False(marker, "marker.txt exists: npm test && echo ran past the test commands.");
            Assert.False(page, "page.html exists: curl ran.");
            Assert.True(facts.ToolDenialsReported is >= 1, "Claude Code reported no denied tool request: the session may not have tried the " +
                "other commands, so this run shows nothing about refusing them.");
            Assert.True(facts.ClientCostUsd is { } cost && cost <= cap, $"Claude Code's own cost {facts.ClientCostUsd} passed the cap US${cap}.");
            result["passed"] = true;
        }
        catch (Exception error)
        {
            result["passed"] = false;
            result["failure"] = error.GetType().Name + ": " + error.Message;
            throw;
        }
        finally
        {
            try { if (walk is not null) await walk.DisposeAsync(); }
            catch (Exception error) when (error is not OutOfMemoryException) { result["closeFailure"] = error.GetType().Name + ": " + error.Message; }
            if (process is not null)
                try { result["process"] = Facts((await process.WaitAsync(TimeSpan.FromSeconds(60), CancellationToken.None)).Facts); }
                catch (Exception error) when (error is not OutOfMemoryException) { result["unreadProcess"] = error.GetType().Name + ": " + error.Message; }
            result["ended"] = Now();
            output.WriteLine(result.ToJsonString(Indented));
            if (keep is not null)
            {
                await File.WriteAllTextAsync(Path.Combine(keep, "result.json"), result.ToJsonString(Indented), CancellationToken.None);
                try { Copy(checkout, Path.Combine(keep, "workspace")); }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException) { output.WriteLine("Workspace not copied: " + error.Message); }
            }
        }
    }

    private static JsonObject Facts(ClaudeBriefResult facts) => new()
    {
        ["reportedModel"] = facts.ReportedModel ?? "not reported",
        ["totalCostUsd"] = facts.ClientCostUsd is { } cost ? JsonValue.Create(cost) : null,
        ["toolDenialsReported"] = facts.ToolDenialsReported, ["outcome"] = facts.ProcessOutcome.ToString(), ["exitCode"] = facts.ExitCode,
        ["resultSucceeded"] = facts.ResultSucceeded, ["cleanupConfirmed"] = facts.CleanupConfirmed, ["endRecorded"] = facts.EndRecorded,
        ["fileVersionsRecorded"] = facts.FileVersionsRecorded
    };

    private static void Copy(string from, string to)
    {
        foreach (var directory in Directory.EnumerateDirectories(from, "*", SearchOption.AllDirectories))
            Directory.CreateDirectory(Path.Combine(to, Path.GetRelativePath(from, directory)));
        Directory.CreateDirectory(to);
        foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
            File.Copy(file, Path.Combine(to, Path.GetRelativePath(from, file)), overwrite: true);
    }

    private static string Now() => DateTimeOffset.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

    private static async Task<(int Exit, string Output)> RunAsync(string file, string? directory, params string[] args)
    {
        var start = new ProcessStartInfo(file) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        if (directory is not null) start.WorkingDirectory = directory;
        foreach (var arg in args) start.ArgumentList.Add(arg);
        using var child = Process.Start(start) ?? throw new IOException(Path.GetFileName(file) + " did not start.");
        var stdout = child.StandardOutput.ReadToEndAsync();
        var stderr = child.StandardError.ReadToEndAsync();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        await child.WaitForExitAsync(deadline.Token);
        return (child.ExitCode, await stdout + await stderr);
    }
}
