namespace Constellate.Recorder.Hooks;

/// <summary>
/// The commands a coding session the app starts may run with Claude Code's Bash tool: the project's tests, and nothing else. The
/// owner, 8 December 2026: "of course a session should be able to run its tests and report back".
/// <para>Claude Code enforces it, in two layers it runs itself. Its permission rules: Bash is offered with one allow rule per
/// command below (<c>Bash(npm test:*)</c>), with <c>--permission-prompts none</c> and <c>denyInsteadOfPrompting</c>, so a command
/// that needs a rule it does not match is refused without a prompt; that refuses one of these joined to another
/// (<c>npm test &amp;&amp; …</c>, <c>; …</c>, <c>| …</c>, <c>&gt; file</c>, <c>$(…)</c>) and every other command that writes, deletes,
/// fetches or runs code. Its PreToolUse hook (<see cref="ClaudeTestCommandHook"/>): Claude Code lets the commands it classes as
/// read-only through without a rule, so the hook refuses every Bash call that does not start with one of these. A rule review
/// session, the workflow's roles and a hand-over recipient get no Bash; a coding session gets it only with that hook.</para>
/// <para>What it does not limit: a test runner runs the project's code, which the session may have written or changed. The rules
/// limit the command, not what the tests do; they run with the rights of the person who started the app.</para>
/// </summary>
internal static class ClaudeTestCommands
{
    /// <summary>
    /// One runner per kind of project the app is shown with, kept short. <c>npm test</c> and <c>node --test</c>: the walkthrough's
    /// and the W14 measurement's Node projects, whose sessions wrote <c>node:test</c> files and left "run the tests" open for want of
    /// a shell (docs/measures/w14-with-and-without.md, runs 7 and 8); a project that runs its tests another way names them in its
    /// <c>test</c> script. <c>dotnet test</c>: .NET projects, this repository's own. <c>pytest</c> and <c>python -m pytest</c>:
    /// Python. Each is a prefix: arguments after it are allowed (<c>node --test test/</c>), another command after it is not.
    /// </summary>
    internal static readonly IReadOnlyList<string> Commands = ["npm test", "node --test", "dotnet test", "pytest", "python -m pytest"];

    /// <summary>Claude Code's allow rules for <see cref="Commands"/>, in the same order.</summary>
    internal static IReadOnlyList<string> AllowRules { get; } = Commands.Select(command => "Bash(" + command + ":*)").ToArray();

    /// <summary>
    /// What the test runners need from the environment beyond the launch's own few variables, each passed only when it is set:
    /// npm runs a package's scripts through <c>ComSpec</c>, and the NuGet restore in <c>dotnet test</c> reads
    /// <c>ProgramFiles(x86)</c> (both fail without them on Windows, 8 December); <c>ProgramFiles</c> beside it. Paths only.
    /// </summary>
    internal static readonly IReadOnlyList<string> EnvironmentVariables = ["ComSpec", "ProgramFiles", "ProgramFiles(x86)"];

    /// <summary>The one sentence of the session's standing text that tells it so.</summary>
    internal static string Policy { get; } = "You may run the project's tests with " +
        string.Join(", ", Commands.Take(Commands.Count - 1)) + " or " + Commands[^1] +
        ", and no other command, and report each run's pass and fail counts in your reply.";

    /// <summary>A command the hook lets go on to Claude Code's allow rules: one of <see cref="Commands"/>, alone or with arguments.</summary>
    internal static bool Admits(string command) => !command.Any(char.IsControl) &&
        Commands.Any(allowed => command == allowed || command.StartsWith(allowed + " ", StringComparison.Ordinal));
}
