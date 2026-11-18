using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;

namespace Constellate.Recorder.Hooks;

/// <summary>Trusted root observer configuration, separate from its model/MCP and lifecycle credentials.</summary>
public sealed record ClaudeRootStopHookBinding(Uri Endpoint, string NativeRootId, string WorkingDirectory, string Token)
{
    internal void Validate()
    {
        ClaudeSubagentHook.Identifier(NativeRootId);
        if (Token.Length is < 16 or > 8192 || Token.Any(c => char.IsWhiteSpace(c) || char.IsControl(c)) ||
            !Endpoint.IsAbsoluteUri || Endpoint.Scheme != "http" || !IPAddress.TryParse(Endpoint.Host.Trim('[', ']'), out var ip) ||
            !IPAddress.IsLoopback(ip) || Endpoint.AbsolutePath != "/hooks/claude/stop" || Endpoint.UserInfo.Length != 0 ||
            Endpoint.Query.Length != 0 || Endpoint.Fragment.Length != 0) throw ClaudeRootStopHook.Invalid();
        ClaudeRootStopHook.RequireDirectory(WorkingDirectory);
    }
    public override string ToString() => "One private Claude root Stop binding";
}

/// <summary>A single read-only notification request; never records delivery, queues work, retries or reads a rule.</summary>
public sealed class ClaudeRootStopHook
{
    private readonly ClaudeRootStopHookBinding binding;
    public ClaudeRootStopHook(ClaudeRootStopHookBinding binding)
    { ArgumentNullException.ThrowIfNull(binding); binding.Validate(); this.binding = binding; }

    public async Task<string> HandleAsync(Stream nativeStdin, CancellationToken ct = default)
    {
        using var handler = new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = false };
        using var client = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        return await HandleAsync(nativeStdin, client, ct);
    }

    internal async Task<string> HandleAsync(Stream nativeStdin, HttpClient client, CancellationToken ct)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct); deadline.CancelAfter(TimeSpan.FromSeconds(10));
        var bytes = await ClaudeSubagentHook.ReadBoundedAsync(nativeStdin, deadline.Token);
        using var document = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 32 });
        var native = document.RootElement; CliJson.RejectDuplicates(native);
        if (native.ValueKind != JsonValueKind.Object) throw Invalid();
        string[] allowed = ["session_id", "hook_event_name", "cwd", "stop_hook_active", "transcript_path", "last_assistant_message",
            "permission_mode", "background_tasks", "session_crons", "effort", "prompt_id", "scratchpad_dir", "agent_id", "agent_type", "agent_transcript_path"];
        foreach (var field in native.EnumerateObject()) if (!allowed.Contains(field.Name, StringComparer.Ordinal)) throw Invalid();
        if (native.GetProperty("hook_event_name").GetString() != "Stop" || native.GetProperty("session_id").GetString() != binding.NativeRootId) throw Invalid();
        var cwd = native.GetProperty("cwd").GetString() ?? throw Invalid(); RequireDirectory(cwd);
        if (!string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(cwd)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(binding.WorkingDirectory)),
            OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)) throw Invalid();
        var active = native.GetProperty("stop_hook_active");
        if (active.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) throw Invalid();
        using var request = new HttpRequestMessage(HttpMethod.Post, binding.Endpoint)
        {
            Content = new ByteArrayContent(JsonSerializer.SerializeToUtf8Bytes(new
                { nativeRootId = binding.NativeRootId, hook_event_name = "Stop", stop_hook_active = active.GetBoolean() }))
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", binding.Token);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
        if (response.StatusCode != HttpStatusCode.OK) throw Invalid();
        await using var stream = await response.Content.ReadAsStreamAsync(deadline.Token);
        var responseBytes = await ClaudeSubagentHook.ReadBoundedAsync(stream, deadline.Token);
        deadline.Token.ThrowIfCancellationRequested();
        return ValidateResponse(responseBytes, active.GetBoolean());
    }

    private static string ValidateResponse(byte[] bytes, bool recursive)
    {
        using var document = JsonDocument.Parse(bytes); var value = document.RootElement; CliJson.RejectDuplicates(value);
        if (value.ValueKind != JsonValueKind.Object) throw Invalid();
        var fields = value.EnumerateObject().ToArray(); if (fields.Length == 0) return "{}";
        if (recursive || fields.Length != 2 || !value.TryGetProperty("decision", out var decision) || decision.ValueKind != JsonValueKind.String ||
            decision.GetString() != "block" || !value.TryGetProperty("reason", out var reason) || reason.ValueKind != JsonValueKind.String) throw Invalid();
        var text = reason.GetString();
        if (string.IsNullOrWhiteSpace(text) || new UTF8Encoding(false, true).GetByteCount(text) > 8192) throw Invalid();
        return JsonSerializer.Serialize(new { decision = "block", reason = text });
    }
    internal static void RequireDirectory(string path)
    {
        if (!Path.IsPathFullyQualified(path) || path.Any(char.IsControl) || !Directory.Exists(path)) throw Invalid();
        StandardCliLaunch.RealPath(path);
    }
    internal static InvalidDataException Invalid() => new("claude_root_stop_unconfirmed");
}
