using System.Text;
using System.Text.Json;
using Constellate.Mind.Host;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>
/// A coding session the app starts may run the project's tests, and only them (the owner, 8 December 2026: "of course a session
/// should be able to run its tests and report back"). Claude Code enforces it from the launch: Bash with one allow rule per test
/// command and no prompts, and a PreToolUse hook that refuses every other Bash call, the ones Claude Code would let through as
/// read-only included. Every other role gets no Bash. These tests read the launch and run the hook; no Claude Code runs.
/// </summary>
public sealed class ClaudeTestCommandsTests
{
    private const string Brief = "Write the importer and run its tests.";

    // The product's list and words, copied from its source: a change to either must fail a test here.
    private static readonly string[] Rules =
        ["Bash(npm test:*)", "Bash(node --test:*)", "Bash(dotnet test:*)", "Bash(pytest:*)", "Bash(python -m pytest:*)"];
    private const string Sentence = "You may run the project's tests with npm test, node --test, dotnet test, pytest or python -m pytest, " +
        "and no other command, and report each run's pass and fail counts in your reply.";

    [Fact]
    public async Task ACodingSessionIsOfferedBashForItsTestCommandsOnlyWithItsGuardNoPromptAndIsToldToReportTheCounts()
    {
        var root = Directory.CreateTempSubdirectory("constellate-test-commands-");
        try
        {
            var launch = await StandardCliLaunch.PrepareBriefAsync(Options(root, "coding", ruleReadOnly: false, hooks: true), CancellationToken.None);
            var start = launch.StartInfo();
            var args = start.ArgumentList.ToArray();

            Assert.True(launch.RunsTests);
            Assert.Equal(Rules, ClaudeTestCommands.AllowRules);
            Assert.Equal(Sentence, ClaudeTestCommands.Policy);
            Assert.Equal("Read,Write,Edit,Bash", After(args, "--tools"));
            string[] allowed =
            [
                "Read", "Write", "Edit", .. Rules,
                "mcp__constellate__list_decisions", "mcp__constellate__read_evidence", "mcp__constellate__propose_revision", "mcp__constellate__read_decision"
            ];
            Assert.Equal(allowed, Allowed(args));
            // A bare Bash rule would allow every command. There is none, and nothing else names Bash.
            Assert.DoesNotContain("Bash", args);
            Assert.Equal(Rules.Length + 1, args.Count(arg => arg.Contains("Bash", StringComparison.Ordinal)));
            Assert.DoesNotContain("--disallowedTools", args);
            // What is not allowed is refused by Claude Code itself, without asking anyone.
            Assert.Equal(("manual", "none"), (After(args, "--permission-mode"), After(args, "--permission-prompts")));
            using (var settings = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(launch.Directory, "settings.json"))))
            {
                var permissions = settings.RootElement.GetProperty("permissions");
                Assert.True(permissions.GetProperty("denyInsteadOfPrompting").GetBoolean());
                Assert.False(permissions.TryGetProperty("allow", out _));
                // The guard runs on every Bash call, before Claude Code's rules, with the staged helper the file hooks use.
                Assert.False(settings.RootElement.GetProperty("disableAllHooks").GetBoolean());
                var pre = settings.RootElement.GetProperty("hooks").GetProperty("PreToolUse").EnumerateArray().ToArray();
                Assert.Equal(new[] { "Write|Edit", "Bash" }, pre.Select(entry => entry.GetProperty("matcher").GetString()));
                var guard = Assert.Single(pre[1].GetProperty("hooks").EnumerateArray());
                Assert.Equal(launch.Options.Dotnet, guard.GetProperty("command").GetString());
                Assert.Equal(new[] { Path.Combine(launch.FileCapture!.Configuration.HelperDirectory, "Constellate.Recorder.Hooks.dll"), "claude-test-command-hook" },
                    guard.GetProperty("args").EnumerateArray().Select(arg => arg.GetString()));
                Assert.DoesNotContain(settings.RootElement.GetProperty("hooks").GetProperty("PostToolUse").EnumerateArray(),
                    entry => entry.GetProperty("matcher").GetString()!.Contains("Bash", StringComparison.Ordinal));
            }
            // The standing text says so, once, beside what it said before.
            var policy = After(args, "--append-system-prompt");
            Assert.Equal(2, policy.Split(Sentence).Length);
            Assert.Contains("Keep protected configuration and ledger files untouched. " + Sentence + " When the person states a rule", policy, StringComparison.Ordinal);
            Assert.EndsWith(" Finish with a concise report. Only the human can approve a rule.", policy, StringComparison.Ordinal);
            // What the test runners need from the environment, and nothing that was not set here.
            foreach (var name in new[] { "ComSpec", "ProgramFiles", "ProgramFiles(x86)" })
                Assert.Equal(Environment.GetEnvironmentVariable(name), start.Environment.TryGetValue(name, out var value) ? value : null);
        }
        finally { root.Delete(recursive: true); }
    }

    [Fact]
    public async Task ARuleReviewSessionACodingSessionWithoutItsGuardTheWorkflowsRolesAndTheQualificationGetNoBash()
    {
        var root = Directory.CreateTempSubdirectory("constellate-test-commands-");
        try
        {
            // Review shared rules only: no built-in tool at all, and no word about tests.
            var review = await StandardCliLaunch.PrepareBriefAsync(Options(root, "review", ruleReadOnly: true, hooks: false), CancellationToken.None);
            var args = review.StartInfo().ArgumentList.ToArray();
            Assert.Equal("", After(args, "--tools"));
            Assert.Equal(new[] { "mcp__constellate__read_decision" }, Allowed(args));
            Assert.DoesNotContain(args, arg => arg.Contains("Bash", StringComparison.Ordinal) || arg.Contains("npm test", StringComparison.Ordinal));

            // A session that may change files but has no hooks (the app always gives it them) is not given Bash: no guard, no shell.
            var unguarded = await StandardCliLaunch.PrepareBriefAsync(Options(root, "unguarded", ruleReadOnly: false, hooks: false), CancellationToken.None);
            Assert.False(unguarded.RunsTests);
            var unguardedStart = unguarded.StartInfo();
            args = unguardedStart.ArgumentList.ToArray();
            Assert.Equal("Read,Write,Edit", After(args, "--tools"));
            Assert.DoesNotContain(args, arg => arg.Contains("Bash", StringComparison.Ordinal) || arg.Contains("npm test", StringComparison.Ordinal));
            Assert.False(unguardedStart.Environment.ContainsKey("ProgramFiles(x86)"));

            // A workflow role (the importer) and the plain rule-read qualification.
            var coding = await StandardCliLaunch.PrepareCodingAsync(ClaudeCaptureTests.CodingOptions(new ClaudeCaptureTests.RecordingSink()), CancellationToken.None);
            var plain = await StandardCliLaunch.PrepareAsync(ClaudeCaptureTests.LaunchOptions("plain"), CancellationToken.None);
            foreach (var other in new[] { coding, plain })
            {
                Assert.False(other.RunsTests);
                var otherArgs = other.StartInfo().ArgumentList.ToArray();
                Assert.DoesNotContain(otherArgs, arg => arg.Contains("Bash", StringComparison.Ordinal));
                Assert.DoesNotContain(ClaudeTestCommands.Policy, string.Join("\n", otherArgs), StringComparison.Ordinal);
            }
        }
        finally { root.Delete(recursive: true); }
    }

    [Theory]
    [InlineData("npm test", 0)]
    [InlineData("npm test -- --test-reporter=tap", 0)]
    [InlineData("node --test", 0)]
    [InlineData("node --test test/", 0)]
    [InlineData("dotnet test", 0)]
    [InlineData("dotnet test --filter Name~Import", 0)]
    [InlineData("pytest -q", 0)]
    [InlineData("python -m pytest tests", 0)]
    // Joined to another command: the hook lets it go on, and Claude Code's own allow rule refuses it (as observed, 8 December).
    [InlineData("npm test && echo one > a.txt", 0)]
    // Read-only commands Claude Code would let through by itself, and everything else: refused here.
    [InlineData("ls", 2)]
    [InlineData("cat package.json", 2)]
    [InlineData("grep -r secret .", 2)]
    [InlineData("find . -name \"*.md\"", 2)]
    [InlineData("git log --oneline", 2)]
    [InlineData("git status", 2)]
    [InlineData("echo $HOME", 2)]
    [InlineData("curl -s https://example.com", 2)]
    [InlineData("rm -rf x", 2)]
    [InlineData("npm run test", 2)]
    [InlineData("npm testx", 2)]
    [InlineData("npm  test", 2)]
    [InlineData(" npm test", 2)]
    [InlineData("npm test\nls", 2)]
    [InlineData("", 2)]
    public async Task TheGuardLetsOnlyATestCommandGoOnToClaudeCodesRules(string command, int exit)
    {
        var (code, error) = await Hook([ClaudeTestCommandHook.Verb], Input("PreToolUse", "Bash", command));
        Assert.Equal(exit, code);
        Assert.Equal(exit == 0 ? "" : ClaudeTestCommandHook.Refusal, error.Trim());
        Assert.Equal(exit == 0, ClaudeTestCommands.Admits(command));
    }

    [Fact]
    public async Task TheGuardRefusesWhatItCannotRead()
    {
        Assert.Equal("Refused: this session may run only the project's tests, with npm test, node --test, dotnet test, pytest, python -m pytest, " +
            "and nothing joined to them.", ClaudeTestCommandHook.Refusal);
        foreach (var (args, input) in new (string[], string)[]
        {
            ([ClaudeTestCommandHook.Verb], "not json"),
            ([ClaudeTestCommandHook.Verb], "[]"),
            ([ClaudeTestCommandHook.Verb], Input("PostToolUse", "Bash", "npm test")),
            ([ClaudeTestCommandHook.Verb], Input("PreToolUse", "Write", "npm test")),
            ([ClaudeTestCommandHook.Verb], "{\"hook_event_name\":\"PreToolUse\",\"tool_name\":\"Bash\",\"tool_input\":{\"command\":7}}"),
            ([ClaudeTestCommandHook.Verb, "extra"], Input("PreToolUse", "Bash", "npm test")),
            ([ClaudeTestCommandHook.Verb], Input("PreToolUse", "Bash", "npm test " + new string('x', 1 << 20)))
        })
            Assert.Equal(2, (await Hook(args, input)).Exit);
    }

    private static async Task<(int Exit, string Error)> Hook(string[] args, string input)
    {
        using var stdin = new MemoryStream(Encoding.UTF8.GetBytes(input));
        using var error = new StringWriter();
        var exit = await ClaudeTestCommandHook.MainAsync(args, stdin, error, CancellationToken.None);
        return (exit, error.ToString());
    }

    private static string Input(string hookEvent, string tool, string command) => JsonSerializer.Serialize(new
    {
        session_id = "native", transcript_path = "", cwd = "", hook_event_name = hookEvent, tool_name = tool,
        tool_input = new { command, description = "Run the tests" }, tool_use_id = "toolu_1"
    });

    private static ClaudeBriefOptions Options(DirectoryInfo root, string name, bool ruleReadOnly, bool hooks)
    {
        var dotnet = StandardCliRunTests.Dotnet();
        var launch = new StandardCliOptions(StandardCliHarness.ClaudeCode, dotnet, dotnet, typeof(MindHost).Assembly.Location,
            Path.Combine(root.FullName, "owned-runs-" + name), "task:controlled", StandardCliProtocolTests.Binding());
        var checkout = root.CreateSubdirectory("checkout-" + name).FullName;
        if (hooks) Directory.CreateDirectory(Path.Combine(checkout, ".git"));
        return new(launch, checkout, Brief, ClaudeBriefModel.Sonnet)
        {
            RuleReadOnly = ruleReadOnly, FileCaptureAssembly = hooks ? typeof(ClaudeBriefRun).Assembly.Location : null
        };
    }

    private static string After(string[] args, string name) => args[Array.IndexOf(args, name) + 1];

    private static string[] Allowed(string[] args) =>
        args.SkipWhile(arg => arg != "--allowedTools").Skip(1).TakeWhile(arg => !arg.StartsWith("--", StringComparison.Ordinal)).ToArray();
}
