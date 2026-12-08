using System.Text.Json;

namespace Constellate.Recorder.Hooks;

/// <summary>
/// The PreToolUse hook on a coding session's Bash calls. Claude Code lets through, with no allow rule, the commands it classes
/// as read-only (<c>ls</c>, <c>cat</c>, <c>grep -r</c>, <c>find</c>, <c>git log</c>, in every permission mode, as observed with
/// Claude Code 2.1.337 on 8 December 2026), and a recursive one reads past the Read deny rules on <c>.mind</c>, <c>.relate</c>
/// and <c>.git</c>. This hook refuses every Bash call whose command does not start with one of
/// <see cref="ClaudeTestCommands.Commands"/>; one that does goes on to Claude Code's own allow rules, which refuse it when
/// anything is joined to it. Exit code 2 is Claude Code's "block this call"; anything it cannot read is refused the same way.
/// It records nothing and reads nothing but its input.
/// </summary>
internal static class ClaudeTestCommandHook
{
    internal const string Verb = "claude-test-command-hook";
    private const int MaxInputBytes = 1 << 20;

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
    internal static string Refusal { get; } = "Refused: this session may run only the project's tests, with " +
        string.Join(", ", ClaudeTestCommands.Commands) + ", and nothing joined to them.";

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
