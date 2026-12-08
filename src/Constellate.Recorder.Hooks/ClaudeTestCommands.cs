using System.Buffers;

namespace Constellate.Recorder.Hooks;

/// <summary>
/// The commands a coding session the app starts may run with Claude Code's Bash tool: the project's tests, and nothing else. The
/// owner, 8 December 2026: "of course a session should be able to run its tests and report back".
/// <para>What is allowed (<see cref="Admits"/>): exactly <c>npm test</c>, <c>node --test</c>, <c>dotnet test</c>, <c>pytest</c> or
/// <c>python -m pytest</c>, alone or followed by plain relative file or test names, one space or tab apart. A name is letters,
/// digits and <c>_ . / = -</c> only; it does not start with <c>-</c> (no options at all), does not start with <c>/</c> and holds no
/// <c>..</c>. Everything else is refused: another command, one of these joined to another (<c>&amp;&amp;</c>, <c>;</c>, <c>|</c>,
/// <c>&gt;</c>, <c>$(…)</c>), quotes, variables, and every option, so no <c>--import</c>, <c>--require</c>, <c>--eval</c> or
/// <c>--test-reporter-destination</c> can carry code or write outside the checkout from the command line.</para>
/// <para>Three layers enforce it, each run by Claude Code. The PreToolUse hook (<see cref="ClaudeTestCommandHook"/>) applies
/// <see cref="Admits"/> to every Bash call. The allow rules (<see cref="AllowRules"/>), with no prompts, refuse every command they do
/// not match, except those Claude Code classes as read-only, which it lets through without a rule. The deny rules
/// (<see cref="DenyRules"/>) refuse the common readers and shells among those, and every option or <c>..</c> after a test command;
/// they hold when the hook does not run (observed with Claude Code 2.1.337 on 8 December: with the hook crashing, <c>ls</c>, <c>grep -r</c>,
/// <c>npm test &amp;&amp; ls</c>, <c>npm test | tail</c> and <c>node --test --import …</c> were refused). The launcher runs the
/// staged hook before it offers Bash (<see cref="ClaudeTestCommandHook.StartsAsync"/>); a session whose hook does not answer as
/// it must gets no Bash.</para>
/// <para>What it does not limit: a test runner runs the project's code, which the session may have written. Tests run with the
/// rights of the person who started the app: test code can read their files and use the network, and there is no sandbox on
/// Windows. The credentials the launch holds are kept from it (<see cref="ScrubVariable"/>).</para>
/// </summary>
internal static class ClaudeTestCommands
{
    /// <summary>
    /// One runner per kind of project the app is shown with, kept short. <c>npm test</c> and <c>node --test</c>: the walkthrough's
    /// and the W14 measurement's Node projects, whose sessions wrote <c>node:test</c> files; runs 7 and 8 left "run the tests" open,
    /// and run 8's note says there was no shell (docs/measures/w14-with-and-without.md); a project that runs its tests another way
    /// names them in its <c>test</c> script. <c>dotnet test</c>: .NET projects, this repository's own. <c>pytest</c> and <c>python -m pytest</c>:
    /// Python.
    /// </summary>
    internal static readonly IReadOnlyList<string> Commands = ["npm test", "node --test", "dotnet test", "pytest", "python -m pytest"];

    /// <summary>Claude Code's allow rules for <see cref="Commands"/>, in the same order.</summary>
    internal static IReadOnlyList<string> AllowRules { get; } = Commands.Select(command => "Bash(" + command + ":*)").ToArray();

    /// <summary>
    /// The readers and shells a test session may not run, which Claude Code lets through as read-only without an allow rule (and
    /// which read past the Read deny rules on <c>.mind</c>, <c>.relate</c> and <c>.git</c>), then, for each test command, an option
    /// first or later (<c>npm test -*</c>, <c>npm test * -*</c>) and a <c>..</c> anywhere after it. A deny rule wins over the allow
    /// rules and over Claude Code's read-only list, also for one part of a joined command (observed, 8 December).
    /// </summary>
    internal static IReadOnlyList<string> DenyRules { get; } =
    [
        .. new[]
        {
            "grep", "cat", "find", "ls", "git", "head", "tail", "type", "more", "less", "sed", "awk", "echo", "printf", "printenv",
            "env", "set", "export", "sh", "bash", "zsh", "cmd", "powershell", "pwsh", "dir", "rg", "tree", "wc", "stat", "sort",
            "diff", "od", "xxd", "hexdump", "strings", "base64", "file", "readlink", "realpath", "du", "cut", "uniq", "tr", "xargs",
            "which", "where", "findstr", "jq", "nl", "tac", "cd", "pwd"
        }.Select(reader => "Bash(" + reader + ":*)"),
        .. Commands.SelectMany(command => new[] { "Bash(" + command + " -*)", "Bash(" + command + " * -*)", "Bash(" + command + " *..*)" })
    ];

    /// <summary>
    /// What the test runners need from the environment beyond the launch's own few variables, each passed only when it is set:
    /// npm runs a package's scripts through <c>ComSpec</c>, and the NuGet restore in <c>dotnet test</c> reads
    /// <c>ProgramFiles(x86)</c> (both fail without them on Windows, 8 December); <c>ProgramFiles</c> beside it. Paths only.
    /// </summary>
    internal static readonly IReadOnlyList<string> EnvironmentVariables = ["ComSpec", "ProgramFiles", "ProgramFiles(x86)"];

    /// <summary>
    /// Claude Code's own switch that removes the credentials it holds (the session's mind-host token, a configured route's
    /// <c>ANTHROPIC_AUTH_TOKEN</c>) from the environment of the processes it starts, while it keeps using its own. The mind bridge
    /// is given its token by name in the launch's private MCP configuration instead, which the scrub leaves alone (observed with
    /// Claude Code 2.1.337, 8 December: npm test's child had neither token; the MCP server had its own, and lost it when it was not
    /// named; Claude Code still authenticated to its model endpoint with <c>ANTHROPIC_AUTH_TOKEN</c>). A <c>${…}</c> reference in
    /// the configuration is not enough: under the scrub it expands to nothing.
    /// </summary>
    internal const string ScrubVariable = "CLAUDE_CODE_SUBPROCESS_ENV_SCRUB";

    /// <summary>The one sentence of the session's standing text that tells it so.</summary>
    internal static string Policy { get; } = "You may run the project's tests with " +
        string.Join(", ", Commands.Take(Commands.Count - 1)) + " or " + Commands[^1] +
        ", alone or followed by plain file or test names (no options, quotes or other commands), and report each run's pass and fail counts in your reply.";

    private static readonly SearchValues<char> NameCharacters =
        SearchValues.Create("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789_./=-");

    /// <summary>
    /// A command the hook lets go on to Claude Code's rules: one of <see cref="Commands"/> exactly, alone or followed by plain
    /// names, each after one space or tab. A name holds only <see cref="NameCharacters"/>, does not start with <c>-</c> or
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
