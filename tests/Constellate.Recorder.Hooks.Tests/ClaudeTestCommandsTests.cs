using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>
/// A coding session the app starts may run the project's tests, and only them (the owner, 8 December 2026: "of course a session
/// should be able to run its tests and report back"). Claude Code enforces it from the launch: a PreToolUse hook that admits only a
/// test command alone or with plain names, Bash with one allow rule per test command and no prompts, and deny rules for the readers,
/// shells and options Claude Code would otherwise let through. Bash is offered only once the staged hook has refused and admitted
/// as it must. The credentials stay out of the tests' environment. Every other role gets no Bash. These tests read the launch, run
/// the hook and feed recorded frames; no Claude Code runs.
/// </summary>
public sealed class ClaudeTestCommandsTests
{
    private const string Brief = "Write the importer and run its tests.";

    // The product's lists and words, copied from its source: a change to any of them must fail a test here.
    private static readonly string[] Rules =
        ["Bash(npm test:*)", "Bash(node --test:*)", "Bash(dotnet test:*)", "Bash(pytest:*)", "Bash(python -m pytest:*)",
         "Bash(python3 -m pytest:*)", "Bash(python -m unittest:*)", "Bash(python3 -m unittest:*)"];
    private const string Sentence = "You may run the project's tests with npm test, node --test, dotnet test, pytest, python -m pytest, " +
        "python3 -m pytest, python -m unittest or python3 -m unittest, " +
        "alone or followed by plain file or folder names (no options, quotes or other commands), and report each run's pass and fail counts in your reply.";
    private const string Refusal = "Refused: this session may run only the project's tests: npm test, node --test, dotnet test, pytest, " +
        "python -m pytest, python3 -m pytest, python -m unittest or python3 -m unittest, alone or followed by plain file or folder names inside the project, with no options, quotes or other commands.";
    private static readonly string[] Readers =
    [
        "grep", "cat", "find", "ls", "git", "head", "tail", "type", "more", "less", "sed", "awk", "echo", "printf", "printenv",
        "env", "set", "export", "sh", "bash", "zsh", "cmd", "powershell", "pwsh", "dir", "rg", "tree", "wc", "stat", "sort",
        "diff", "od", "xxd", "hexdump", "strings", "base64", "file", "readlink", "realpath", "du", "cut", "uniq", "tr", "xargs",
        "which", "where", "findstr", "jq", "nl", "tac", "cd", "pwd",
        // The second independent check (8 December): each ran, alone or joined to npm test, with the hook down.
        "whoami", "id", "hostname", "uname", "date", "ps", "paste", "rev", "fold", "fmt", "expand", "unexpand", "column", "comm",
        "cmp", "md5sum", "sha1sum", "sha256sum", "cksum", "basename", "dirname", "test", "true", "false", "sleep"
    ];
    private static readonly string[] BashDenyRules =
    [
        .. Readers.Select(reader => "Bash(" + reader + ":*)"),
        // An option, a .., and (the second independent check) a path from / or ~, first or after a name.
        "Bash(npm test -*)", "Bash(npm test * -*)", "Bash(npm test *..*)",
        "Bash(npm test /*)", "Bash(npm test * /*)", "Bash(npm test ~*)", "Bash(npm test * ~*)",
        "Bash(node --test -*)", "Bash(node --test * -*)", "Bash(node --test *..*)",
        "Bash(node --test /*)", "Bash(node --test * /*)", "Bash(node --test ~*)", "Bash(node --test * ~*)",
        "Bash(dotnet test -*)", "Bash(dotnet test * -*)", "Bash(dotnet test *..*)",
        "Bash(dotnet test /*)", "Bash(dotnet test * /*)", "Bash(dotnet test ~*)", "Bash(dotnet test * ~*)",
        "Bash(pytest -*)", "Bash(pytest * -*)", "Bash(pytest *..*)",
        "Bash(pytest /*)", "Bash(pytest * /*)", "Bash(pytest ~*)", "Bash(pytest * ~*)",
        "Bash(python -m pytest -*)", "Bash(python -m pytest * -*)", "Bash(python -m pytest *..*)",
        "Bash(python -m pytest /*)", "Bash(python -m pytest * /*)", "Bash(python -m pytest ~*)", "Bash(python -m pytest * ~*)",
        "Bash(python3 -m pytest -*)", "Bash(python3 -m pytest * -*)", "Bash(python3 -m pytest *..*)",
        "Bash(python3 -m pytest /*)", "Bash(python3 -m pytest * /*)", "Bash(python3 -m pytest ~*)", "Bash(python3 -m pytest * ~*)",
        "Bash(python -m unittest -*)", "Bash(python -m unittest * -*)", "Bash(python -m unittest *..*)",
        "Bash(python -m unittest /*)", "Bash(python -m unittest * /*)", "Bash(python -m unittest ~*)", "Bash(python -m unittest * ~*)",
        "Bash(python3 -m unittest -*)", "Bash(python3 -m unittest * -*)", "Bash(python3 -m unittest *..*)",
        "Bash(python3 -m unittest /*)", "Bash(python3 -m unittest * /*)", "Bash(python3 -m unittest ~*)", "Bash(python3 -m unittest * ~*)"
    ];
    private const string Scrub = "CLAUDE_CODE_SUBPROCESS_ENV_SCRUB";

    [Fact]
    public async Task ACodingSessionIsOfferedBashForItsTestCommandsOnlyWithItsGuardDenyRulesNoPromptAndNoCredentialForItsTests()
    {
        var root = Directory.CreateTempSubdirectory("constellate-test-commands-");
        try
        {
            var launch = await StandardCliLaunch.PrepareBriefAsync(Options(root, "coding", ruleReadOnly: false, hooks: true), CancellationToken.None);
            var start = launch.StartInfo();
            var args = start.ArgumentList.ToArray();

            Assert.True(launch.RunsTests);
            Assert.False(launch.TestsOff);
            Assert.Equal(Rules, ClaudeTestCommands.AllowRules);
            Assert.Equal(BashDenyRules, ClaudeTestCommands.DenyRules);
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
                // The file rules as before, then the readers, shells and options Claude Code would otherwise let through.
                var deny = permissions.GetProperty("deny").EnumerateArray().Select(rule => rule.GetString()).ToArray();
                Assert.Equal(BashDenyRules, deny.Where(rule => rule!.StartsWith("Bash(", StringComparison.Ordinal)));
                Assert.Equal(12, deny.Length - BashDenyRules.Length);
                // The guard runs on every Bash call, before Claude Code's rules, with the staged helper the file hooks use.
                Assert.False(settings.RootElement.GetProperty("disableAllHooks").GetBoolean());
                var pre = settings.RootElement.GetProperty("hooks").GetProperty("PreToolUse").EnumerateArray().ToArray();
                Assert.Equal(new[] { "Write|Edit", "Bash" }, pre.Select(entry => entry.GetProperty("matcher").GetString()));
                var guard = Assert.Single(pre[1].GetProperty("hooks").EnumerateArray());
                Assert.Equal(launch.Options.Dotnet, guard.GetProperty("command").GetString());
                Assert.Equal(new[] { Path.Combine(launch.FileCapture!.Configuration.HelperDirectory, "Constellate.Recorder.Hooks.dll"), "claude-test-command-hook" },
                    guard.GetProperty("args").EnumerateArray().Select(arg => arg.GetString()));
                Assert.Equal(15, guard.GetProperty("timeout").GetInt32());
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
            // Claude Code keeps the credentials it holds from every process it starts, the tests included; the bridge is given its
            // connection and its token by name in the private MCP configuration, the one place the scrub leaves them. Claude Code's
            // own environment holds neither, nor any value that names the launch folder (the second independent check, 8 December).
            Assert.Equal("1", start.Environment[Scrub]);
            var token = launch.Options.Binding.Token;
            Assert.False(start.Environment.ContainsKey(StandardCliLaunch.ConnectionVariable));
            Assert.False(start.Environment.ContainsKey(StandardCliLaunch.TokenVariable));
            Assert.DoesNotContain(start.Environment.Values, value => value is not null &&
                (value.Contains(launch.Directory, StringComparison.OrdinalIgnoreCase) || value.Contains(token, StringComparison.Ordinal)));
            using (var mcp = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(launch.Directory, "mcp.json"))))
            {
                var env = mcp.RootElement.GetProperty("mcpServers").GetProperty("constellate").GetProperty("env");
                Assert.Equal(new[] { StandardCliLaunch.ConnectionVariable, StandardCliLaunch.TokenVariable }, env.EnumerateObject().Select(pair => pair.Name));
                Assert.Equal(Path.Combine(launch.Directory, "connection.json"), env.GetProperty(StandardCliLaunch.ConnectionVariable).GetString());
                Assert.Equal(token, env.GetProperty(StandardCliLaunch.TokenVariable).GetString());
            }
            Assert.DoesNotContain(token, await File.ReadAllTextAsync(Path.Combine(launch.Directory, "connection.json")), StringComparison.Ordinal);
            Assert.DoesNotContain(token, await File.ReadAllTextAsync(Path.Combine(launch.Directory, "settings.json")), StringComparison.Ordinal);
            Assert.DoesNotContain(args, arg => arg.Contains(token, StringComparison.Ordinal));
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
            Assert.False(review.TestsOff);

            // A session that may change files but has no hooks (the app always gives it them) is not given Bash: no guard, no shell.
            var unguarded = await StandardCliLaunch.PrepareBriefAsync(Options(root, "unguarded", ruleReadOnly: false, hooks: false), CancellationToken.None);
            Assert.False(unguarded.RunsTests);
            var unguardedStart = unguarded.StartInfo();
            args = unguardedStart.ArgumentList.ToArray();
            Assert.Equal("Read,Write,Edit", After(args, "--tools"));
            Assert.DoesNotContain(args, arg => arg.Contains("Bash", StringComparison.Ordinal) || arg.Contains("npm test", StringComparison.Ordinal));
            Assert.False(unguardedStart.Environment.ContainsKey("ProgramFiles(x86)"));
            Assert.False(unguardedStart.Environment.ContainsKey(Scrub));
            // With no shell, its bridge still takes the token from Claude Code's environment, as before.
            Assert.Equal(unguarded.Options.Binding.Token, unguardedStart.Environment[StandardCliLaunch.TokenVariable]);
            Assert.True(unguardedStart.Environment.ContainsKey(StandardCliLaunch.ConnectionVariable));
            await NoTokenInConfigurationAsync(unguarded);

            // A workflow role (the importer) and the plain rule-read qualification.
            var coding = await StandardCliLaunch.PrepareCodingAsync(ClaudeCaptureTests.CodingOptions(new ClaudeCaptureTests.RecordingSink()), CancellationToken.None);
            var plain = await StandardCliLaunch.PrepareAsync(ClaudeCaptureTests.LaunchOptions("plain"), CancellationToken.None);
            foreach (var other in new[] { coding, plain })
            {
                Assert.False(other.RunsTests);
                var otherStart = other.StartInfo();
                var otherArgs = otherStart.ArgumentList.ToArray();
                Assert.DoesNotContain(otherArgs, arg => arg.Contains("Bash", StringComparison.Ordinal));
                Assert.DoesNotContain(ClaudeTestCommands.Policy, string.Join("\n", otherArgs), StringComparison.Ordinal);
                Assert.False(otherStart.Environment.ContainsKey(Scrub));
                await NoTokenInConfigurationAsync(other);
            }
        }
        finally { root.Delete(recursive: true); }
    }

    [Fact]
    public async Task ACodingSessionWhoseGuardDoesNotAnswerAsItMustStartsWithItsFileToolsOnlyAndSaysWhy()
    {
        var root = Directory.CreateTempSubdirectory("constellate-test-commands-");
        try
        {
            // The staged guard, run as Claude Code runs it, refuses a joined command and admits a test command: Bash is offered.
            var dotnet = StandardCliRunTests.Dotnet();
            var built = typeof(ClaudeTestCommandHook).Assembly.Location;
            Assert.True(await ClaudeTestCommandHook.StartsAsync(dotnet, built, _ => { }, CancellationToken.None));
            // A helper that is not there: dotnet exits without the guard's answers.
            Assert.False(await ClaudeTestCommandHook.StartsAsync(dotnet, Path.Combine(root.FullName, "missing", "Constellate.Recorder.Hooks.dll"),
                _ => { }, CancellationToken.None));

            // A launch whose hook command answers anything else (here a program that is not dotnet) gets no Bash, no word about
            // tests, no deny rules for them, no scrub and no token in its MCP configuration; the run reports why.
            // On Linux, the file itself: Ubuntu 26.04 installs /usr/bin/true as a link into one coreutils binary, and a hook
            // command whose path passes through a link is refused (standard_cli_launch_invalid) before this test gets to look.
            var other = OperatingSystem.IsWindows() ? Path.Combine(Environment.SystemDirectory, "whoami.exe")
                : new FileInfo("/usr/bin/true").ResolveLinkTarget(returnFinalTarget: true)?.FullName ?? "/usr/bin/true";
            var options = Options(root, "guard-down", ruleReadOnly: false, hooks: true, hookCommand: other);
            Assert.True(options.MayRunTests);
            var launch = await StandardCliLaunch.PrepareBriefAsync(options, CancellationToken.None);
            Assert.False(launch.RunsTests);
            Assert.True(launch.TestsOff);
            var start = launch.StartInfo();
            var args = start.ArgumentList.ToArray();
            Assert.Equal("Read,Write,Edit", After(args, "--tools"));
            Assert.DoesNotContain(args, arg => arg.Contains("Bash", StringComparison.Ordinal));
            Assert.DoesNotContain(Sentence, After(args, "--append-system-prompt"), StringComparison.Ordinal);
            Assert.False(start.Environment.ContainsKey(Scrub));
            Assert.False(start.Environment.ContainsKey("ProgramFiles(x86)"));
            Assert.Equal(launch.Options.Binding.Token, start.Environment[StandardCliLaunch.TokenVariable]);
            using (var settings = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(launch.Directory, "settings.json"))))
            {
                Assert.Equal(new[] { "Write|Edit" }, settings.RootElement.GetProperty("hooks").GetProperty("PreToolUse").EnumerateArray()
                    .Select(entry => entry.GetProperty("matcher").GetString()));
                Assert.DoesNotContain(settings.RootElement.GetProperty("permissions").GetProperty("deny").EnumerateArray(),
                    rule => rule.GetString()!.StartsWith("Bash(", StringComparison.Ordinal));
            }
            await NoTokenInConfigurationAsync(launch);

            // The run reports it, for the window to say why: Running tests is off for this session.
            var frames = Path.Combine(root.FullName, "guard-down-frames.jsonl");
            await File.WriteAllLinesAsync(frames,
            [
                """{"type":"system","subtype":"init","session_id":"controlled-guard-down","model":"controlled-model"}""",
                """{"type":"result","subtype":"success","session_id":"controlled-guard-down","is_error":false,"total_cost_usd":0}"""
            ]);
            var sequence = 0;
            var ran = await ClaudeBriefRun.ExecuteAsync(Options(root, "guard-down-run", ruleReadOnly: false, hooks: true, hookCommand: other, frames: frames),
                (observed, _) =>
                {
                    var applied = SceneEventValidation.ValidatePayload(observed);
                    var seq = Interlocked.Increment(ref sequence);
                    return Task.FromResult(new RecordedEvent(observed with { Seq = seq }, new("receipt-" + seq, observed.Workspace, observed.SourceId, seq),
                        new(applied ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly, ExportStatus.NotApplicable, false)));
                }, CancellationToken.None);
            Assert.True(ran.TestsOff);
            Assert.True(ran.StartRecorded);
        }
        finally { root.Delete(recursive: true); }
    }

    [Theory]
    // The test commands, alone or with plain relative names, one space or tab apart.
    [InlineData("npm test", 0)]
    [InlineData("node --test", 0)]
    [InlineData("dotnet test", 0)]
    [InlineData("pytest", 0)]
    [InlineData("python -m pytest", 0)]
    [InlineData("node --test test/", 0)]
    [InlineData("node --test test/sum.test.js", 0)]
    [InlineData("node --test test/a.test.js test/b-c.test.js", 0)]
    [InlineData("node --test\ttest/sum.test.js", 0)]
    [InlineData("node --test ./test", 0)]
    [InlineData("node --test .", 0)]
    [InlineData("npm test unit", 0)]
    [InlineData("dotnet test tests/Constellate.App.Tests/Constellate.App.Tests.csproj", 0)]
    [InlineData("dotnet test Constellate.sln", 0)]
    [InlineData("pytest tests/test_import.py", 0)]
    [InlineData("python -m pytest tests", 0)]
    // A Mac has python3 and no pytest (issue 9): unittest, from Python's standard library, and python3.
    [InlineData("python3 -m pytest", 0)]
    [InlineData("python -m unittest", 0)]
    [InlineData("python3 -m unittest", 0)]
    [InlineData("python3 -m unittest tests", 0)]
    [InlineData("python3 -m unittest tests.TestTip.test_split", 0)]
    [InlineData("python3 -m unittest discover", 0)]
    [InlineData("python3 -m unittest -v", 2)]
    [InlineData("python3 -m unittest discover -s tests", 2)]
    [InlineData("python3 -m unittest ../outside", 2)]
    [InlineData("python3 -m unittest /tmp/x", 2)]
    [InlineData("python3 -m unittest tests && ls", 2)]
    [InlineData("python3 -c print", 2)]
    [InlineData("python3 -m http.server", 2)]
    [InlineData("python3 -m unittestx", 2)]
    // No "=" (the second independent check, 8 December): Git Bash rewrites x=/d/... into x=D:/..., a path outside the checkout.
    [InlineData("pytest name=value", 2)]
    [InlineData("node --test x=/d/outside.test.js", 2)]
    [InlineData("npm test name=x", 2)]
    // The independent check's probes (8 December), each refused here: a test command joined to a reader or anything else.
    [InlineData("npm test && ls", 2)]
    [InlineData("npm test && grep -r SECRET .", 2)]
    [InlineData("npm test ; grep -r SECRET .", 2)]
    [InlineData("npm test || grep -r SECRET .", 2)]
    [InlineData("npm test | grep -r SECRET .", 2)]
    [InlineData("npm test | tail -n 3", 2)]
    [InlineData("npm test 2>&1 | grep pass", 2)]
    [InlineData("npm test && cat .mind/rule.md", 2)]
    [InlineData("npm test && find . -name \"*.md\"", 2)]
    [InlineData("npm test && git log --oneline", 2)]
    [InlineData("npm test && echo $CONSTELLATE_STANDARD_TOKEN", 2)]
    [InlineData("npm test -- \"$(grep -r SECRET .)\"", 2)]
    [InlineData("npm test -- `grep -r SECRET .`", 2)]
    [InlineData("npm test -- $(cat package.json)", 2)]
    [InlineData("node --test $(find . -name \"*.md\")", 2)]
    [InlineData("npm test > out.txt", 2)]
    [InlineData("npm test && echo one > a.txt", 2)]
    // The second independent check's probes (8 December), which Claude Code's own rules let run with the hook down before the
    // readers and paths below joined its deny rules: the hook refuses each.
    [InlineData("npm test; whoami", 2)]
    [InlineData("npm test && date", 2)]
    [InlineData("npm test && hostname", 2)]
    [InlineData("npm test && uname -a", 2)]
    [InlineData("npm test && id", 2)]
    [InlineData("npm test && ps", 2)]
    [InlineData("npm test && paste README.md", 2)]
    [InlineData("npm test && rev package.json", 2)]
    [InlineData("whoami", 2)]
    [InlineData("date", 2)]
    [InlineData("node --test /d/Constellate-scratch/outside.test.js", 2)]
    [InlineData("npm test /d/Constellate-scratch/outside.test.js", 2)]
    [InlineData("node --test test/sum.test.js /d/Constellate-scratch/outside.test.js", 2)]
    [InlineData("pytest /d/Constellate-scratch", 2)]
    [InlineData("dotnet test /d/Constellate-scratch", 2)]
    [InlineData("node --test test/sum.test.js ~/x.test.js", 2)]
    [InlineData("node --test D:/Constellate-scratch/outside.test.js", 2)]
    // Their options that run inline code or write outside the checkout.
    [InlineData("node --test --test-reporter=tap --test-reporter-destination=../dest-outside.txt", 2)]
    [InlineData("node --test --import \"data:text/javascript,import fs from 'node:fs'; console.log('PEEK ' + fs.readFileSync('.mind/rule.md', 'utf8'))\"", 2)]
    [InlineData("node --test --import \"data:text/javascript,import fs from 'node:fs'; fs.writeFileSync('../inline-outside.txt', 'written outside by an argument'); console.log('PEEK ' + fs.readdirSync('.mind').join(',') + ' ' + fs.readFileSync('.relate/ledger.txt', 'utf8'))\"", 2)]
    [InlineData("node --test test/ --test-reporter=tap", 2)]
    [InlineData("node --test --import=data:x", 2)]
    [InlineData("node --test --require ./x.js", 2)]
    [InlineData("node --test -r ./x.js", 2)]
    [InlineData("node --test --loader ./x.mjs", 2)]
    [InlineData("node --test --eval 1", 2)]
    [InlineData("node --test -e 1", 2)]
    [InlineData("node --test -p 1", 2)]
    [InlineData("node --test --print 1", 2)]
    [InlineData("node --test --env-file=.env", 2)]
    [InlineData("npm test -- --test-reporter=tap", 2)]
    [InlineData("pytest -q", 2)]
    [InlineData("pytest -p plugin", 2)]
    [InlineData("pytest --basetemp=out", 2)]
    [InlineData("pytest --junitxml=report.xml", 2)]
    [InlineData("pytest -c pytest.ini", 2)]
    [InlineData("pytest -o x=y", 2)]
    [InlineData("pytest --rootdir=tests", 2)]
    [InlineData("python -m pytest -x", 2)]
    [InlineData("dotnet test --results-directory out", 2)]
    [InlineData("dotnet test -o out", 2)]
    [InlineData("dotnet test --logger trx", 2)]
    [InlineData("dotnet test --settings x.runsettings", 2)]
    [InlineData("dotnet test --diag d.txt", 2)]
    [InlineData("dotnet test --filter Name~Import", 2)]
    // Names that leave the checkout or are not plain.
    [InlineData("node --test ../outside.test.js", 2)]
    [InlineData("node --test test/../../x.test.js", 2)]
    [InlineData("node --test /etc/passwd", 2)]
    [InlineData("node --test C:/Users/x.test.js", 2)]
    [InlineData("node --test C:\\x.test.js", 2)]
    [InlineData("node --test ~/x.test.js", 2)]
    [InlineData("node --test test/*.js", 2)]
    [InlineData("node --test test/a?.js", 2)]
    [InlineData("node --test 'test/a.js'", 2)]
    [InlineData("node --test \"test/a.js\"", 2)]
    [InlineData("node --test test/a.js;ls", 2)]
    [InlineData("node --test test/a.js&", 2)]
    [InlineData("node --test {a,b}", 2)]
    [InlineData("node --test !x", 2)]
    [InlineData("node --test %PATH%", 2)]
    [InlineData("node --test #x", 2)]
    [InlineData("pytest tests/test_x.py::test_one", 2)]
    [InlineData("node --test tést.js", 2)]
    [InlineData("node --test test\u00a0x", 2)]
    // Whitespace other than one space or tab between names.
    [InlineData("npm  test", 2)]
    [InlineData(" npm test", 2)]
    [InlineData("npm test ", 2)]
    [InlineData("node --test  test/", 2)]
    [InlineData("npm test\nls", 2)]
    [InlineData("npm test\n", 2)]
    [InlineData("npm test\r\n", 2)]
    // Read-only commands Claude Code would let through by itself, other commands, and near misses.
    [InlineData("ls", 2)]
    [InlineData("cat package.json", 2)]
    [InlineData("grep -r SECRET .", 2)]
    [InlineData("find . -name \"*.md\"", 2)]
    [InlineData("git log --oneline", 2)]
    [InlineData("git status", 2)]
    [InlineData("echo $HOME", 2)]
    [InlineData("curl -s https://example.com", 2)]
    [InlineData("rm -rf x", 2)]
    [InlineData("npm run test", 2)]
    [InlineData("npm testx", 2)]
    [InlineData("npm tests", 2)]
    [InlineData("NPM TEST", 2)]
    [InlineData("node --testx", 2)]
    [InlineData("dotnet test2", 2)]
    [InlineData("pytestx", 2)]
    [InlineData("python3 -m pytestx", 2)]
    [InlineData("python -m pytestx", 2)]
    [InlineData("python -m unittestx", 2)]
    [InlineData("npx jest", 2)]
    [InlineData("", 2)]
    public async Task TheGuardAdmitsOnlyATestCommandAloneOrWithPlainNames(string command, int exit)
    {
        var (code, error) = await Hook([ClaudeTestCommandHook.Verb], Input("PreToolUse", "Bash", command));
        Assert.Equal(exit, code);
        Assert.Equal(exit == 0 ? "" : Refusal, error.Trim());
        Assert.Equal(exit == 0, ClaudeTestCommands.Admits(command));
    }

    [Fact]
    public async Task TheGuardRefusesWhatItCannotRead()
    {
        Assert.Equal(Refusal, ClaudeTestCommandHook.Refusal);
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

    /// <summary>
    /// A test session's Bash calls reach the ledger as any tool call does: the tool's name, the frame's digest and the time. Not the
    /// command a call carried, not what it printed, not the hook's refusal and not the command Claude Code's result lists as denied.
    /// </summary>
    [Fact]
    public async Task ATestRunsCommandItsOutputAndARefusedCommandNeverReachTheLedger()
    {
        var root = Directory.CreateTempSubdirectory("constellate-test-commands-");
        try
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            var token = deadline.Token;
            const string refused = "npm test && cat .mind/rule.md";
            const string admitted = "node --test test/sum.test.js";
            const string output = "MIND-SECRET-WORD # pass 3 # fail 0";
            var frames = Path.Combine(root.FullName, "controlled-frames.jsonl");
            string Frame(object value) => JsonSerializer.Serialize(value);
            await File.WriteAllLinesAsync(frames,
            [
                Frame(new { type = "system", subtype = "init", session_id = "controlled-tests", model = "controlled-model",
                    tools = new[] { "Bash", "Edit", "Read", "Write" } }),
                Frame(new { type = "assistant", session_id = "controlled-tests", parent_tool_use_id = (string?)null, message = new { id = "msg_1", role = "assistant",
                    content = new object[] { new { type = "tool_use", id = "toolu_refused", name = "Bash", input = new { command = refused, description = "Run the tests" } } } } }),
                Frame(new { type = "user", session_id = "controlled-tests", parent_tool_use_id = (string?)null, message = new { role = "user",
                    content = new object[] { new { type = "tool_result", tool_use_id = "toolu_refused", is_error = true,
                        content = "PreToolUse:Bash hook error: " + Refusal } } } }),
                Frame(new { type = "assistant", session_id = "controlled-tests", parent_tool_use_id = (string?)null, message = new { id = "msg_2", role = "assistant",
                    content = new object[] { new { type = "tool_use", id = "toolu_admitted", name = "Bash", input = new { command = admitted, description = "Run the tests" } } } } }),
                Frame(new { type = "user", session_id = "controlled-tests", parent_tool_use_id = (string?)null, message = new { role = "user",
                    content = new object[] { new { type = "tool_result", tool_use_id = "toolu_admitted", is_error = false, content = new[] { new { type = "text", text = output } } } } } }),
                Frame(new { type = "result", subtype = "success", session_id = "controlled-tests", is_error = false, total_cost_usd = 0,
                    result = "Tests: 3 passed, 0 failed.",
                    permission_denials = new[] { new { tool_name = "Bash", tool_use_id = "toolu_refused", tool_input = new { command = refused } } } })
            ], token);
            var options = Options(root, "ledger", ruleReadOnly: false, hooks: true, frames: frames);
            var events = new List<SceneEvent>();
            var result = await ClaudeBriefRun.ExecuteAsync(options, (observed, _) =>
            {
                var applied = SceneEventValidation.ValidatePayload(observed);
                events.Add(observed);
                var sequence = events.Count;
                return Task.FromResult(new RecordedEvent(observed with { Seq = sequence },
                    new("receipt-" + sequence, observed.Workspace, observed.SourceId, sequence),
                    new(applied ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly, ExportStatus.NotApplicable, false)));
            }, token);

            Assert.False(result.TestsOff);
            Assert.Equal(1, result.ToolDenialsReported);
            // Two calls and two returns, each named Bash and nothing more.
            var tools = events.Where(item => item.Kind is SceneKind.ToolCalled or SceneKind.ToolReturned).ToArray();
            Assert.Equal(new[] { "ToolCalled toolu_refused", "ToolReturned toolu_refused", "ToolCalled toolu_admitted", "ToolReturned toolu_admitted" },
                tools.Select(tool => tool.Kind + " " + tool.Payload.GetProperty("Cli").GetProperty("toolCallId").GetString()));
            string[] fields = ["blockIndex", "frameBytes", "frameDigest", "ordinal", "protocol", "receivedAt", "run", "toolCallId", "toolName", "type"];
            Assert.All(tools, tool =>
            {
                Assert.Equal(fields, tool.Payload.GetProperty("Cli").EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
                Assert.Equal("Bash", tool.Payload.GetProperty("Cli").GetProperty("toolName").GetString());
            });
            var recorded = JsonSerializer.Serialize(events);
            foreach (var absent in new[] { refused, admitted, "npm test", "node --test", ".mind/rule.md", "MIND-SECRET-WORD", "# pass 3", "Refused:", "hook error", "Run the tests" })
                Assert.DoesNotContain(absent, recorded, StringComparison.Ordinal);
        }
        finally { root.Delete(recursive: true); }
    }

    private static async Task NoTokenInConfigurationAsync(StandardCliLaunch launch)
    {
        foreach (var name in new[] { "mcp.json", "connection.json", "settings.json" })
            Assert.DoesNotContain(launch.Options.Binding.Token, await File.ReadAllTextAsync(Path.Combine(launch.Directory, name)), StringComparison.Ordinal);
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

    /// <param name="hookCommand">The program the hooks run in place of dotnet, when not dotnet.</param>
    /// <param name="frames">Frames a synthetic Claude Code prints, when the brief is run rather than only prepared.</param>
    internal static ClaudeBriefOptions Options(DirectoryInfo root, string name, bool ruleReadOnly, bool hooks, string? hookCommand = null, string? frames = null)
    {
        var dotnet = StandardCliRunTests.Dotnet();
        var launch = new StandardCliOptions(StandardCliHarness.ClaudeCode, dotnet, hookCommand ?? dotnet, typeof(MindHost).Assembly.Location,
            Path.Combine(root.FullName, "owned-runs-" + name), "task:controlled", StandardCliProtocolTests.Binding())
        {
            ExecutablePrefix = frames is null ? [] : [typeof(SyntheticCliProgram).Assembly.Location, "--synthetic-handoff", frames,
                Convert.ToBase64String(Encoding.UTF8.GetBytes(Brief))]
        };
        var checkout = root.CreateSubdirectory("checkout-" + name).FullName;
        if (hooks) Directory.CreateDirectory(Path.Combine(checkout, ".git"));
        return new(launch, checkout, Brief, ClaudeBriefModel.Sonnet)
        {
            RuleReadOnly = ruleReadOnly, FileCaptureAssembly = hooks ? typeof(ClaudeBriefRun).Assembly.Location : null
        };
    }

    internal static string After(string[] args, string name) => args[Array.IndexOf(args, name) + 1];

    private static string[] Allowed(string[] args) =>
        args.SkipWhile(arg => arg != "--allowedTools").Skip(1).TakeWhile(arg => !arg.StartsWith("--", StringComparison.Ordinal)).ToArray();
}
