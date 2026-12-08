using System.Diagnostics;
using System.Text.Json;

namespace Constellate.Recorder.Hooks;

/// <summary>
/// The PreToolUse hook on a coding session's Bash calls: it lets a call go on to Claude Code's own rules only when its command is
/// one <see cref="ClaudeTestCommands.Admits"/> admits (a test command, alone or with plain names), and refuses every other one,
/// joined commands, options and the commands Claude Code would let through as read-only included. Exit code 2 is Claude Code's
/// "block this call"; anything it cannot read is refused the same way. It records nothing and reads nothing but its input.
/// <para>Claude Code treats a hook that is missing, crashes or times out as a non-blocking error and runs the call anyway (observed
/// with Claude Code 2.1.337, 8 December). So the launcher runs the staged hook before it offers Bash (<see cref="StartsAsync"/>).
/// If it stops answering during a session (it crashes, its file is gone, or it takes over <see cref="TimeoutSeconds"/> seconds),
/// Claude Code's own rules (<see cref="ClaudeTestCommands.DenyRules"/>) still refuse any option, <c>..</c>, a redirection to a file
/// or <c>$(…)</c>, the readers and shells they name alone or joined to a test command, and any path into <c>.mind</c>,
/// <c>.relate</c> or <c>.git</c>. They do not refuse everything this hook does: a test command joined to another command Claude
/// Code counts as read-only, or given a path outside the project, then runs (the second independent check and the fix's own
/// probes, 8 December: <c>npm test &amp;&amp; nproc</c>, <c>node --test $HOME/x.test.js</c>).</para>
/// </summary>
internal static class ClaudeTestCommandHook
{
    internal const string Verb = "claude-test-command-hook";
    private const int MaxInputBytes = 1 << 20;

    /// <summary>How long the hook may take, in seconds: Claude Code's timeout for it, and the launcher's for its check.</summary>
    internal const int TimeoutSeconds = 15;

    /// <summary>The command the check requires the hook to refuse, and the one it requires it to admit.</summary>
    internal const string CheckRefused = "npm test && ls";
    internal const string CheckAdmitted = "npm test";

    internal static async Task<int> MainAsync(string[] args, Stream input, TextWriter error, CancellationToken ct)
    {
        try
        {
            if (args is [Verb] && await ReadCommandAsync(input, ct) is { } command && ClaudeTestCommands.Admits(command)) return 0;
        }
        catch (Exception failure) when (failure is not OutOfMemoryException and not StackOverflowException) { }
        await error.WriteLineAsync(Refusal);
        return 2;
    }

    /// <summary>What the session is told when a call is refused.</summary>
    internal static string Refusal { get; } = "Refused: this session may run only the project's tests: " +
        string.Join(", ", ClaudeTestCommands.Commands.Take(ClaudeTestCommands.Commands.Count - 1)) + " or " + ClaudeTestCommands.Commands[^1] +
        ", alone or followed by plain file or folder names inside the project, with no options, quotes or other commands.";

    /// <summary>
    /// Runs the staged hook as Claude Code will (the same executable, helper and verb, Claude Code's input on its standard input)
    /// with <see cref="CheckRefused"/> and <see cref="CheckAdmitted"/>, and returns true only when it refused the first (exit 2) and
    /// admitted the second (exit 0), each within <see cref="TimeoutSeconds"/>. Any other answer, or none, is false: the session is
    /// then launched without Bash.
    /// </summary>
    internal static async Task<bool> StartsAsync(string dotnet, string helperAssembly, Action<ProcessStartInfo> environment, CancellationToken ct)
    {
        try
        {
            var answers = await Task.WhenAll(RunAsync(CheckRefused), RunAsync(CheckAdmitted)).ConfigureAwait(false);
            return answers is [2, 0];
        }
        catch (Exception error) when (error is not OutOfMemoryException && !ct.IsCancellationRequested) { return false; }

        async Task<int?> RunAsync(string command)
        {
            var start = new ProcessStartInfo(dotnet)
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true,
                RedirectStandardError = true, WorkingDirectory = Path.GetDirectoryName(helperAssembly)!
            };
            start.ArgumentList.Add(helperAssembly);
            start.ArgumentList.Add(Verb);
            environment(start);
            using var child = Process.Start(start) ?? throw new IOException("The test-command guard did not start.");
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
            deadline.CancelAfter(TimeSpan.FromSeconds(TimeoutSeconds));
            try
            {
                var stdout = child.StandardOutput.ReadToEndAsync(deadline.Token);
                var stderr = child.StandardError.ReadToEndAsync(deadline.Token);
                await child.StandardInput.BaseStream.WriteAsync(JsonSerializer.SerializeToUtf8Bytes(new
                {
                    session_id = "constellate-guard-check", hook_event_name = "PreToolUse", tool_name = "Bash",
                    tool_input = new { command, description = "Check the test-command guard" }, tool_use_id = "constellate-guard-check"
                }), deadline.Token).ConfigureAwait(false);
                child.StandardInput.Close();
                await child.WaitForExitAsync(deadline.Token).ConfigureAwait(false);
                await Task.WhenAll(stdout, stderr).ConfigureAwait(false);
                return child.ExitCode;
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return null; }
            finally
            {
                try { if (!child.HasExited) child.Kill(entireProcessTree: true); }
                catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception) { }
            }
        }
    }

    private static async Task<string?> ReadCommandAsync(Stream input, CancellationToken ct)
    {
        using var copy = new MemoryStream();
        var buffer = new byte[8192];
        int count;
        while ((count = await input.ReadAsync(buffer, ct)) != 0)
        {
            if (copy.Length + count > MaxInputBytes) return null;
            await copy.WriteAsync(buffer.AsMemory(0, count), ct);
        }
        using var document = JsonDocument.Parse(copy.ToArray());
        var root = document.RootElement;
        return root.ValueKind == JsonValueKind.Object &&
            root.TryGetProperty("hook_event_name", out var name) && name.ValueKind == JsonValueKind.String && name.GetString() == "PreToolUse" &&
            root.TryGetProperty("tool_name", out var tool) && tool.ValueKind == JsonValueKind.String && tool.GetString() == "Bash" &&
            root.TryGetProperty("tool_input", out var toolInput) && toolInput.ValueKind == JsonValueKind.Object &&
            toolInput.TryGetProperty("command", out var command) && command.ValueKind == JsonValueKind.String ? command.GetString() : null;
    }
}
