using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Constellate.Contracts;

namespace Constellate.Recorder.Hooks;

/// <summary>Trusted observer registration; this is not a child tool connection or approval grant.</summary>
public sealed record ClaudeSubagentHookBinding(Uri Endpoint, string Workspace, string ObserverOwner,
    string RootSession, string NativeRootId, DateTimeOffset ObserverAttachedAt, string Token)
{
    internal void Validate()
    {
        foreach (var value in new[] { Workspace, ObserverOwner, RootSession, NativeRootId }) ClaudeSubagentHook.Identifier(value);
        if (ObserverAttachedAt == default || Token.Length is < 16 or > 8192 || Token.Any(c => char.IsWhiteSpace(c) || char.IsControl(c)) ||
            !Endpoint.IsAbsoluteUri || Endpoint.Scheme != "http" || !IPAddress.TryParse(Endpoint.Host.Trim('[', ']'), out var ip) ||
            !IPAddress.IsLoopback(ip) || Endpoint.AbsolutePath != "/hooks/claude/subagents" || Endpoint.UserInfo.Length != 0 ||
            Endpoint.Query.Length != 0 || Endpoint.Fragment.Length != 0) throw ClaudeSubagentHook.Invalid();
    }
    public override string ToString() => "One private Claude subagent observer binding";
}

/// <summary>Only sanitized native metadata is durable. Identity denotes an invocation, not its payload hash.</summary>
public sealed record ClaudeSubagentHookInvocation(
    [property: JsonPropertyName("invocationId")] string InvocationId,
    [property: JsonPropertyName("nativeRootId")] string NativeRootId,
    [property: JsonPropertyName("event")] string Event,
    [property: JsonPropertyName("nativeAgentId")] string NativeAgentId,
    [property: JsonPropertyName("observedAt")] DateTimeOffset ObservedAt,
    [property: JsonPropertyName("agentType"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? AgentType);

public sealed record ClaudeSubagentHookReceipt(
    [property: JsonPropertyName("group")] RecordedEvent Group,
    [property: JsonPropertyName("observation")] RecordedEvent Observation);

/// <summary>One bounded opt-in metadata outbox. Failed/uncertain sends retain their original immutable request.</summary>
public sealed class ClaudeSubagentHook
{
    internal const int ByteLimit = 65_536;
    private readonly ClaudeSubagentHookBinding binding;
    private readonly string directory;

    public ClaudeSubagentHook(ClaudeSubagentHookBinding binding, string outboxDirectory)
    {
        ArgumentNullException.ThrowIfNull(binding); binding.Validate();
        ClaudeSubagentHookFiles.RequireDirectory(outboxDirectory);
        this.binding = binding; directory = Path.GetFullPath(outboxDirectory);
    }

    public async Task<ClaudeSubagentHookInvocation> CaptureAsync(Stream nativeStdin, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(nativeStdin);
        var bytes = await ReadBoundedAsync(nativeStdin, ct);
        var invocation = Parse(bytes, binding.NativeRootId, DateTimeOffset.UtcNow, Guid.NewGuid().ToString("N"));
        await ClaudeSubagentHookFiles.WriteNewAsync(Pending(invocation.InvocationId), JsonSerializer.SerializeToUtf8Bytes(invocation, SceneEventJson.Options), ct);
        return invocation;
    }

    public async Task<ClaudeSubagentHookReceipt> SubmitAsync(string invocationId, CancellationToken ct = default)
    {
        using var handler = new SocketsHttpHandler { AllowAutoRedirect = false };
        using var client = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        return await SubmitAsync(invocationId, client, ct);
    }

    internal async Task<ClaudeSubagentHookReceipt> SubmitAsync(string invocationId, HttpClient client, CancellationToken ct)
    {
        RequireInvocationId(invocationId);
        var bytes = await ClaudeSubagentHookFiles.ReadAsync(Pending(invocationId), ct);
        var invocation = Deserialize<ClaudeSubagentHookInvocation>(bytes);
        Validate(invocation);
        if (invocation.InvocationId != invocationId || invocation.NativeRootId != binding.NativeRootId) throw Invalid();
        var receiptPath = Path.Combine(directory, invocationId + ".receipt.json");
        if (File.Exists(receiptPath))
        {
            var retained = Deserialize<ClaudeSubagentHookReceipt>(await ClaudeSubagentHookFiles.ReadAsync(receiptPath, ct));
            RequireReceipt(invocation, retained); return retained;
        }
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct); deadline.CancelAfter(TimeSpan.FromSeconds(10));
        using var request = new HttpRequestMessage(HttpMethod.Post, binding.Endpoint) { Content = new ByteArrayContent(bytes) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", binding.Token);
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, deadline.Token);
        if (response.StatusCode != HttpStatusCode.OK) throw Invalid();
        await using var stream = await response.Content.ReadAsStreamAsync(deadline.Token);
        var receiptBytes = await ReadBoundedAsync(stream, deadline.Token);
        var receipt = Deserialize<ClaudeSubagentHookReceipt>(receiptBytes); RequireReceipt(invocation, receipt);
        // Save only validated canonical metadata; native text and transport errors never enter this outbox.
        try { await ClaudeSubagentHookFiles.WriteNewAsync(receiptPath, JsonSerializer.SerializeToUtf8Bytes(receipt, SceneEventJson.Options), ct); }
        catch (IOException) when (File.Exists(receiptPath))
        {
            var retained = Deserialize<ClaudeSubagentHookReceipt>(await ClaudeSubagentHookFiles.ReadAsync(receiptPath, ct));
            RequireReceipt(invocation, retained);
            if (retained.Group.Receipt != receipt.Group.Receipt || retained.Observation.Receipt != receipt.Observation.Receipt) throw Invalid();
        }
        return receipt;
    }

    internal static ClaudeSubagentHookInvocation Parse(byte[] bytes, string expectedNativeRoot, DateTimeOffset observedAt, string invocationId)
    {
        if (bytes.Length is < 1 or > ByteLimit || observedAt == default) throw Invalid();
        using var document = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 32 });
        var root = document.RootElement; CliJson.RejectDuplicates(root);
        if (root.ValueKind != JsonValueKind.Object) throw Invalid();
        // These native extras may contain private paths/assistant words. Do not retain or traverse their files.
        string[] allowed = ["session_id", "hook_event_name", "agent_id", "agent_type", "transcript_path", "cwd", "permission_mode",
            "agent_transcript_path", "last_assistant_message", "stop_hook_active", "background_tasks", "session_crons", "prompt_id", "scratchpad_dir", "effort"];
        foreach (var property in root.EnumerateObject()) if (!allowed.Contains(property.Name, StringComparer.Ordinal)) throw Invalid();
        string Field(string name) => root.GetProperty(name).GetString() ?? throw Invalid();
        var nativeRoot = Field("session_id"); var eventName = Field("hook_event_name"); var agent = Field("agent_id");
        var type = root.TryGetProperty("agent_type", out var reported) ? reported.GetString() : null;
        // Claude documents an empty type for some internal Stop notifications; Stop never carries role.
        if (eventName == "SubagentStop" && type == "") type = null;
        var invocation = new ClaudeSubagentHookInvocation(invocationId, nativeRoot, eventName, agent, observedAt, eventName == "SubagentStart" ? type : null);
        if (type is not null) Identifier(type);
        Validate(invocation);
        if (nativeRoot != expectedNativeRoot) throw Invalid();
        return invocation;
    }

    private void RequireReceipt(ClaudeSubagentHookInvocation invocation, ClaudeSubagentHookReceipt receipt)
    {
        if (receipt?.Group is null || receipt.Observation is null) throw Invalid();
        var scope = new[] { binding.Workspace, binding.ObserverOwner, binding.RootSession };
        var group = "host:subagent-group:" + Hash([.. scope, binding.NativeRootId]);
        var member = "host:subagent-member:" + Hash([.. scope, binding.NativeRootId, invocation.NativeAgentId]);
        var groupEvent = new SceneEvent(0, "host:subagent-attached:" + Hash(scope), binding.ObserverAttachedAt,
            binding.Workspace, binding.RootSession, HarnessId.ClaudeCode, SceneKind.RunStarted, Observed.Observed,
            JsonSerializer.SerializeToElement(new { runProtocol = "observed-subagents-v1", Run = new { id = group, origin = "derived-session-group" } }));
        var memberValue = new Dictionary<string, string> { ["id"] = member };
        if (invocation.AgentType is not null) memberValue["role"] = invocation.AgentType;
        var observation = new SceneEvent(0, "host:subagent-hook:" + Hash([.. scope, invocation.InvocationId]), invocation.ObservedAt,
            binding.Workspace, binding.RootSession, HarnessId.ClaudeCode, invocation.Event == "SubagentStart" ? SceneKind.RunMemberStarted : SceneKind.RunMemberEnded,
            Observed.Observed, JsonSerializer.SerializeToElement(new { runProtocol = "observed-subagents-v1", Run = new { id = group }, Member = memberValue }));
        CliEventRecorder.RequireReceipt(groupEvent, receipt.Group, ProjectionDisposition.Applied);
        CliEventRecorder.RequireReceipt(observation, receipt.Observation, ProjectionDisposition.Applied);
        if (receipt.Group.Event.Seq >= receipt.Observation.Event.Seq) throw Invalid();
    }

    private static void Validate(ClaudeSubagentHookInvocation invocation)
    {
        RequireInvocationId(invocation.InvocationId); Identifier(invocation.NativeRootId); Identifier(invocation.NativeAgentId);
        if (invocation.Event is not ("SubagentStart" or "SubagentStop") || invocation.ObservedAt == default ||
            invocation.Event == "SubagentStop" && invocation.AgentType is not null) throw Invalid();
        if (invocation.AgentType is not null) Identifier(invocation.AgentType);
    }

    internal static void Identifier(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > ContractLimits.MaxIdentifierLength || value.Any(char.IsControl)) throw Invalid();
    }
    private static void RequireInvocationId(string value)
    {
        if (!Guid.TryParseExact(value, "N", out var id) || id.ToString("N") != value) throw Invalid();
    }
    private string Pending(string id) { RequireInvocationId(id); return Path.Combine(directory, id + ".pending.json"); }
    internal static string Hash(params string[] parts) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(
        string.Concat(parts.Select(part => Encoding.UTF8.GetByteCount(part).ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" + part)))));
    internal static T Deserialize<T>(byte[] bytes)
    {
        using var document = JsonDocument.Parse(bytes); CliJson.RejectDuplicates(document.RootElement);
        return document.RootElement.Deserialize<T>(SceneEventJson.Options) ?? throw Invalid();
    }
    internal static async Task<byte[]> ReadBoundedAsync(Stream stream, CancellationToken ct)
    {
        using var result = new MemoryStream(); var buffer = new byte[4096]; int count;
        while ((count = await stream.ReadAsync(buffer, ct)) != 0)
        { if (result.Length + count > ByteLimit) throw Invalid(); result.Write(buffer, 0, count); }
        if (result.Length == 0) throw Invalid(); return result.ToArray();
    }
    internal static InvalidDataException Invalid() => new("claude_subagent_observation_unconfirmed");
}
