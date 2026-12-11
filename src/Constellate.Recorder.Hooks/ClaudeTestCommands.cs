using System.Buffers;

namespace Constellate.Recorder.Hooks;

/// <summary>
/// The commands a coding session the app starts may run with Claude Code's Bash tool: the project's tests, and nothing else. The
/// owner, 8 December 2026: "of course a session should be able to run its tests and report back".
/// <para>What is allowed (<see cref="Admits"/>): exactly <c>npm test</c>, <c>node --test</c>, <c>dotnet test</c>, <c>pytest</c>,
/// <c>python -m pytest</c>, <c>python3 -m pytest</c>, <c>python -m unittest</c> or <c>python3 -m unittest</c>, alone or followed by plain relative file or folder names, one space or tab apart. A name is letters,
/// digits and <c>_ . / -</c> only; it does not start with <c>-</c> (no options at all), does not start with <c>/</c> and holds no
/// <c>..</c>. Everything else is refused: another command, one of these joined to another (<c>&amp;&amp;</c>, <c>;</c>, <c>|</c>,
/// <c>&gt;</c>, <c>$(…)</c>), quotes, variables, and every option, so no <c>--import</c>, <c>--require</c>, <c>--eval</c> or
/// <c>--test-reporter-destination</c> can carry code or write outside the checkout from the command line.</para>
/// <para>Three layers enforce it, each run by Claude Code. The PreToolUse hook (<see cref="ClaudeTestCommandHook"/>) applies
/// <see cref="Admits"/> to every Bash call. The allow rules (<see cref="AllowRules"/>), with no prompts, refuse every command they do
/// not match, except those Claude Code classes as read-only, which it lets through without a rule. The deny rules
/// (<see cref="DenyRules"/>) refuse the readers and shells they name, alone or joined to a test command, and every option, <c>..</c>,
/// or path that starts at <c>/</c> or <c>~</c> after a test command. When the hook does not run during a session (it crashes, its
/// file is gone, or it takes over its timeout), Claude Code's own rules are all that is left, and they do not refuse everything
/// the hook does: Claude Code's read-only list cannot be listed here in full, so a test command joined to another command on it
/// (<c>npm test &amp;&amp; nproc</c>), or that command alone, runs; so does a test command given a path outside the project another
/// way (<c>node --test $HOME/x.test.js</c>) (observed with Claude Code 2.1.337 on 8 December, by two independent checks and the
/// fix's own probes). The launcher runs the staged hook before it offers Bash (<see cref="ClaudeTestCommandHook.StartsAsync"/>);
/// a session whose hook does not answer as it must gets no Bash.</para>
/// <para>What it does not limit: a test is code, and the session may have written it. Test code can do whatever the person who
/// started the app can: read, change and delete their files inside the project and outside it, <c>.mind</c>, <c>.relate</c>,
/// <c>.git</c> and <c>CLAUDE.md</c> included, which the session's own file tools may not touch; start other programs; use the
/// network. There is no sandbox on Windows. The session also writes the files that decide what a test command runs (the
/// <c>test</c> script in <c>package.json</c>, a <c>conftest.py</c> or <c>pytest.ini</c>, a project file), so <c>npm test</c> can run
/// any command, a test file it leaves behind runs on the next <c>npm test</c>, and a test can stop the hook for the rest of the
/// session. These rules limit the command line: a guard against mistakes, not a boundary for a session that means to get round
/// them. What tests change is not recorded: only the session's own Write and Edit calls become file versions. The session's
/// credentials are kept out of the tests' environment (<see cref="ScrubVariable"/>; the launch puts neither the connection nor
/// the token in Claude Code's own environment), though a test that goes looking can still find them: in the launch folder, whose
/// path is on the command line of the Claude Code process that started it, and in that process's memory (observed, 8 December).
/// Every refusal by the hook shows the model the private launch folder's path, because Claude Code prints the hook's command line
/// with it.</para>
/// </summary>
internal static class ClaudeTestCommands
{
    /// <summary>
    /// One runner per kind of project the app is shown with, kept short. <c>npm test</c> and <c>node --test</c>: the walkthrough's
    /// and the W14 measurement's Node projects, whose sessions wrote <c>node:test</c> files; runs 7 and 8 left "run the tests" open,
    /// and run 8's note says there was no shell (docs/measures/w14-with-and-without.md); a project that runs its tests another way
    /// names them in its <c>test</c> script. <c>dotnet test</c>: .NET projects, this repository's own. <c>pytest</c> and <c>python -m pytest</c>:
    /// Python. <c>python3</c> and <c>unittest</c> (issue 9, 11 December): a Mac with Apple's Command Line Tools has <c>python3</c>, no
    /// <c>python</c> and no pytest, so a Python session there could run no tests; <c>unittest</c> is in Python's standard library.
    /// </summary>
    internal static readonly IReadOnlyList<string> Commands =
        ["npm test", "node --test", "dotnet test", "pytest", "python -m pytest", "python3 -m pytest", "python -m unittest", "python3 -m unittest"];

    /// <summary>Claude Code's allow rules for <see cref="Commands"/>, in the same order.</summary>
    internal static IReadOnlyList<string> AllowRules { get; } = Commands.Select(command => "Bash(" + command + ":*)").ToArray();

    /// <summary>
    /// The readers and shells a test session may not run, which Claude Code lets through as read-only without an allow rule (and
    /// which read past the Read deny rules on <c>.mind</c>, <c>.relate</c> and <c>.git</c>), then, for each test command, an option
    /// first or later (<c>npm test -*</c>, <c>npm test * -*</c>), a <c>..</c> anywhere after it, and a path that starts at <c>/</c> or
    /// <c>~</c>, first or later (<c>npm test /*</c>, <c>npm test * /*</c>, <c>npm test ~*</c>, <c>npm test * ~*</c>). A deny rule wins
    /// over the allow rules and over Claude Code's read-only list, also for one part of a joined command (observed, 8 December). The
    /// second independent check of 8 December found the readers from <c>whoami</c> on, and the paths, running with the hook down.
    /// </summary>
    internal static IReadOnlyList<string> DenyRules { get; } =
    [
        .. new[]
        {
            "grep", "cat", "find", "ls", "git", "head", "tail", "type", "more", "less", "sed", "awk", "echo", "printf", "printenv",
            "env", "set", "export", "sh", "bash", "zsh", "cmd", "powershell", "pwsh", "dir", "rg", "tree", "wc", "stat", "sort",
            "diff", "od", "xxd", "hexdump", "strings", "base64", "file", "readlink", "realpath", "du", "cut", "uniq", "tr", "xargs",
            "which", "where", "findstr", "jq", "nl", "tac", "cd", "pwd",
            "whoami", "id", "hostname", "uname", "date", "ps", "paste", "rev", "fold", "fmt", "expand", "unexpand", "column", "comm",
            "cmp", "md5sum", "sha1sum", "sha256sum", "cksum", "basename", "dirname", "test", "true", "false", "sleep"
        }.Select(reader => "Bash(" + reader + ":*)"),
        .. Commands.SelectMany(command => new[] { "-*", "* -*", "*..*", "/*", "* /*", "~*", "* ~*" }.Select(rest => "Bash(" + command + " " + rest + ")"))
    ];

    /// <summary>
    /// What the test runners need from the environment beyond the launch's own few variables, each passed only when it is set:
    /// npm runs a package's scripts through <c>ComSpec</c>, and the NuGet restore in <c>dotnet test</c> reads
    /// <c>ProgramFiles(x86)</c> (both fail without them on Windows, 8 December); <c>ProgramFiles</c> beside it. Paths only.
    /// </summary>
    internal static readonly IReadOnlyList<string> EnvironmentVariables = ["ComSpec", "ProgramFiles", "ProgramFiles(x86)"];

    /// <summary>
    /// Claude Code's own switch that removes the credentials it holds (a configured route's <c>ANTHROPIC_AUTH_TOKEN</c>, and the
    /// session's mind-host token when it is there) from the environment of the processes it starts, while it keeps using its own.
    /// For a session that may run its tests the launch does not put the mind-host token, or the connection that names the launch
    /// folder, in Claude Code's environment at all: the mind bridge is given both by name in the launch's private MCP configuration,
    /// which the scrub leaves alone (observed with Claude Code 2.1.337, 8 December: npm test's child had neither token; the MCP server
    /// had its own, and lost it when it was not named; Claude Code still authenticated to its model endpoint with
    /// <c>ANTHROPIC_AUTH_TOKEN</c>). A <c>${…}</c> reference in the configuration is not enough: under the scrub it expands to nothing.
    /// </summary>
    internal const string ScrubVariable = "CLAUDE_CODE_SUBPROCESS_ENV_SCRUB";

    /// <summary>The one sentence of the session's standing text that tells it so.</summary>
    internal static string Policy { get; } = "You may run the project's tests with " +
        string.Join(", ", Commands.Take(Commands.Count - 1)) + " or " + Commands[^1] +
        ", alone or followed by plain file or folder names (no options, quotes or other commands), and report each run's pass and fail counts in your reply.";

    /// <summary>
    /// The characters of a name. No <c>=</c>: Git Bash, which runs the Bash tool on Windows, rewrites <c>x=/d/…</c> into
    /// <c>x=D:/…</c>, a path outside the checkout (the second independent check, 8 December).
    /// </summary>
    private static readonly SearchValues<char> NameCharacters =
        SearchValues.Create("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_./-");

    /// <summary>
    /// A command the hook lets go on to Claude Code's rules: one of <see cref="Commands"/> exactly, alone or followed by plain
    /// file or folder names, each after one space or tab. A name holds only <see cref="NameCharacters"/>, does not start with <c>-</c> or
    /// <c>/</c>, and holds no <c>..</c>. Nothing else.
    /// </summary>
    internal static bool Admits(string command)
    {
        foreach (var runner in Commands)
        {
            if (!command.StartsWith(runner, StringComparison.Ordinal)) continue;
            var rest = command.AsSpan(runner.Length);
            while (!rest.IsEmpty)
            {
                if (rest[0] is not (' ' or '\t')) return false;
                rest = rest[1..];
                var end = rest.IndexOfAny(' ', '\t');
                var name = end < 0 ? rest : rest[..end];
                if (name.IsEmpty || name.ContainsAnyExcept(NameCharacters) || name[0] is '-' or '/' || name.Contains("..", StringComparison.Ordinal))
                    return false;
                rest = end < 0 ? [] : rest[end..];
            }
            return true;
        }
        return false;
    }
}
