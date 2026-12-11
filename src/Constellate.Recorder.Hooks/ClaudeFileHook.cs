using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Recorder.Hooks;

/// <summary>Command-hook entry only. Clears inherited credentials at managed entry; not an OS sandbox.</summary>
internal static class ClaudeFileHook
{
    internal static async Task<int> MainAsync(string[] args)
    {
        // No input, config/file inspection, logging or child launch precedes managed-entry clearing.
        try { ClearInheritedEnvironment(); }
        catch (Exception error) when (error is not OutOfMemoryException and not StackOverflowException) { return 0; }
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        ClaudeFileHookConfiguration? config = null;
        var progress = new ClaudeFileHookProgress();
        try
        {
            if (args is not ["claude-file-hook", "--config", _, "--phase", "pre" or "post"]) return 0;
            progress.Phase = args[4];
            config = await ClaudeFileCaptureFiles.ConfigurationAsync(args[2], timeout.Token);
            progress.Stage = "read-input";
            var input = await ReadInputAsync(Console.OpenStandardInput(), timeout.Token);
            await CaptureAsync(config, args[4], input, timeout.Token, progress);
        }
        catch (Exception error) when (error is not OutOfMemoryException and not StackOverflowException)
        {
            // Observation failure never approves/denies or supplies context to the native tool.
            // A fixed local marker makes supported capture fail closed; no raw input/error is logged.
            if (config is not null) await RecordFailureAsync(config, progress, error, timeout.IsCancellationRequested);
        }
        return 0;
    }

    /// <summary>
    /// Fail closed: <c>capture.failed</c>, and why in fixed words only (issue 2, 11 December 2026: a session's 17th file stopped
    /// its recording, and nothing said why): the stage, the exception's type, the phase, the tool, the ordinal and when. Never the
    /// input, a path, file content or the error's message. The first failure is kept. Nothing here throws.
    /// </summary>
    internal static async Task RecordFailureAsync(ClaudeFileHookConfiguration config, ClaudeFileHookProgress progress, Exception error, bool timedOut)
    {
        try
        {
            var path = Path.Combine(config.Directory, "capture.failed");
            if (!Path.Exists(path)) await ClaudeSubagentHookFiles.WriteNewAsync(path, "unconfirmed"u8.ToArray(), CancellationToken.None);
            var reason = Path.Combine(config.Directory, ClaudeFileCaptureFailure.FileName);
            if (!Path.Exists(reason))
                await ClaudeSubagentHookFiles.WriteNewAsync(reason, JsonSerializer.SerializeToUtf8Bytes(new ClaudeFileCaptureFailure(1,
                    DateTimeOffset.UtcNow, progress.Stage, error.GetType().Name, timedOut, progress.Phase, progress.Tool, progress.Ordinal),
                    ClaudeFileCaptureFiles.Json), CancellationToken.None);
        }
        catch (Exception markerError) when (markerError is not OutOfMemoryException and not StackOverflowException) { }
    }
    private static readonly string[] AllowedEnvironment = ["PATH", "SystemRoot", "WINDIR", "TEMP", "TMP", "USERPROFILE", "HOME", "APPDATA",
            "LOCALAPPDATA", "PROGRAMDATA", "DOTNET_ROOT", "DOTNET_ROOT_X64", "COMSPEC", "NUMBER_OF_PROCESSORS", "PROCESSOR_ARCHITECTURE"];
    internal static void ClearInheritedEnvironment()
    {
        foreach (var name in Environment.GetEnvironmentVariables().Keys.Cast<string>().ToArray())
            if (!AllowedEnvironment.Contains(name, StringComparer.OrdinalIgnoreCase)) Environment.SetEnvironmentVariable(name, null);
    }
    private static async Task<JsonElement> ReadInputAsync(Stream input, CancellationToken ct)
    {
        using var copy = new MemoryStream();
        var buffer = new byte[8192];
        int count;
        while ((count = await input.ReadAsync(buffer, ct)) != 0)
        {
            if (copy.Length + count > 8 * ClaudeFileCaptureFiles.MaxVersionBytes) throw ClaudeFileCaptureFiles.Invalid();
            await copy.WriteAsync(buffer.AsMemory(0, count), ct);
        }
        using var document = JsonDocument.Parse(copy.ToArray()); CliJson.RejectDuplicates(document.RootElement);
        return document.RootElement.Clone();
    }
    internal static async Task CaptureAsync(ClaudeFileHookConfiguration config, string phase, JsonElement input, CancellationToken ct,
        ClaudeFileHookProgress? progress = null)
    {
        progress ??= new();
        progress.Stage = "validate";
        var expectedEvent = phase == "pre" ? "PreToolUse" : "PostToolUse";
        if (phase is not ("pre" or "post") || input.GetProperty("hook_event_name").GetString() != expectedEvent ||
            input.TryGetProperty("parent_tool_use_id", out var parent) && parent.ValueKind != JsonValueKind.Null ||
            input.TryGetProperty("agent_id", out var agent) && agent.ValueKind != JsonValueKind.Null ||
            input.TryGetProperty("cwd", out var cwd) && !ClaudeFileCaptureFiles.Same(cwd.GetString()!, config.Checkout)) throw ClaudeFileCaptureFiles.Invalid();
        var session = Text(input, "session_id"); var call = Text(input, "tool_use_id");
        var tool = Text(input, "tool_name");
        if (tool is not ("Write" or "Edit")) throw ClaudeFileCaptureFiles.Invalid();
        progress.Tool = tool;
        var arguments = input.GetProperty("tool_input").Clone();
        CliJson.RejectDuplicates(arguments);
        if (phase == "pre" && tool == "Write")
        {
            var requested = arguments.GetProperty("file_path").GetString();
            if (string.IsNullOrWhiteSpace(requested) || requested.Length > 8192 || requested.Any(char.IsControl))
                throw ClaudeFileCaptureFiles.Invalid();
            var full = Path.GetFullPath(requested, config.Checkout);
            var outside = Path.GetRelativePath(config.Checkout, full);
            if (Path.IsPathFullyQualified(outside) || outside == ".." ||
                outside.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                if (!arguments.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal)
                        .SequenceEqual(new[] { "content", "file_path" }) || arguments.GetProperty("content").ValueKind != JsonValueKind.String)
                    throw ClaudeFileCaptureFiles.Invalid();
                _ = ClaudeFileCaptureFiles.Utf8.GetByteCount(arguments.GetProperty("content").GetString()!);
                // Observation scope only: no outside filesystem access, boundary or native permission decision.
                return;
            }
        }
        var relative = ClaudeFileCaptureFiles.Resolve(config.Checkout, arguments.GetProperty("file_path").GetString()!);
        progress.Stage = "lock";
        await using var gate = await ClaudeFileCaptureFiles.LockAsync(config.Directory, ct);
        progress.Stage = "read-boundaries";
        var rows = await ClaudeFileCaptureFiles.ReadRowsAsync(config, ct);
        progress.Ordinal = rows.Count + 1L;
        progress.Stage = "validate";
        var sameCall = rows.Where(row => row.Value.NativeSession == session && row.Value.Call == call).ToArray();
        var duplicate = sameCall.SingleOrDefault(row => row.Value.Phase == phase);
        if (sameCall.Any(row => row.Value.Tool != tool || row.Value.Path != relative || !JsonElement.DeepEquals(row.Value.Input, arguments)))
            throw ClaudeFileCaptureFiles.Invalid();
        if (duplicate is not null) return; // Never reread a newer file or replace an original boundary.
        if (phase == "post" && !sameCall.Any(row => row.Value.Phase == "pre")) throw ClaudeFileCaptureFiles.Invalid();
        progress.Stage = "limit-boundaries";
        if (rows.Count >= ClaudeFileCaptureFiles.MaxBoundaries) throw ClaudeFileCaptureFiles.Invalid();
        progress.Stage = "limit-versions";
        if (rows.Select(row => (row.Value.NativeSession, row.Value.Call)).Distinct().Count() >= ClaudeFileCaptureFiles.MaxVersions && sameCall.Length == 0)
            throw ClaudeFileCaptureFiles.Invalid();
        progress.Stage = "limit-paths";
        if (rows.Select(row => row.Value.Path).Append(relative).Distinct(Platform.Current.PathComparer).Count() > ClaudeFileCaptureFiles.MaxPaths)
            throw ClaudeFileCaptureFiles.Invalid();
        progress.Stage = "snapshot";
        var path = Path.Combine(config.Checkout, relative.Replace('/', Path.DirectorySeparatorChar));
        var exists = File.Exists(path);
        byte[]? bytes = exists ? await ClaudeFileCaptureFiles.ReadWorkingAsync(path, ct) : null;
        var ordinal = rows.Count + 1L;
        var snapshot = bytes is null ? null : ordinal.ToString("D8") + ".bytes";

        var boundary = new ClaudeFileBoundary(1, config.Run, ordinal, rows.LastOrDefault()?.Digest,
            phase, session, call, tool, arguments, relative, exists, snapshot,
            bytes is null ? null : ClaudeFileCaptureFiles.Digest(bytes),
            Environment.GetEnvironmentVariables().Keys.Cast<string>().All(name => AllowedEnvironment.Contains(name, StringComparer.OrdinalIgnoreCase)));
        var recordBytes = JsonSerializer.SerializeToUtf8Bytes(boundary, ClaudeFileCaptureFiles.Json);
        var retainedBytes = rows.Sum(row => (long)row.Bytes.Length + (row.Value.Exists ? new FileInfo(Path.Combine(config.Directory, "boundaries", row.Value.Snapshot!)).Length : 0));
        progress.Stage = "limit-bytes";
        if (retainedBytes + recordBytes.Length + (bytes?.Length ?? 0) > ClaudeFileCaptureFiles.MaxCaptureBytes) throw ClaudeFileCaptureFiles.Invalid();
        progress.Stage = "boundary-write";
        if (snapshot is not null)
            await ClaudeSubagentHookFiles.WriteNewAsync(Path.Combine(config.Directory, "boundaries", snapshot), bytes!, ct);
        await ClaudeSubagentHookFiles.WriteNewAsync(Path.Combine(config.Directory, "boundaries", ordinal.ToString("D8") + ".json"), recordBytes, ct);
    }
    private static string Text(JsonElement value, string key)
    {
        var text = value.GetProperty(key).GetString();
        if (string.IsNullOrEmpty(text) || text.Length > 512 || text.Any(char.IsControl)) throw ClaudeFileCaptureFiles.Invalid();
        return text;
    }
}