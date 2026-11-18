using System.Net;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>Controlled native-shaped JSON and fake HTTP only; these cases do not run Claude, Host or Relate.</summary>
public sealed class ClaudeSubagentHookTests
{
    private static readonly DateTimeOffset Attached = DateTimeOffset.Parse("2026-11-18T10:00:00+01:00");
    private static ClaudeSubagentHookBinding Binding() => new(new Uri("http://127.0.0.1:12345/hooks/claude/subagents"),
        "workspace:controlled", "observer:controlled", "session:controlled", "native-root", Attached, "controlled-private-token-only");

    [Theory]
    [InlineData("SubagentStart")]
    [InlineData("SubagentStop")]
    public async Task NativeMetadataIsBoundedAndSanitizedBeforeAnySubmission(string eventName)
    {
        using var fixture = new PrivateFixture(); var observer = new ClaudeSubagentHook(Binding(), fixture.Path);
        await using var input = Native(eventName);
        var invocation = await observer.CaptureAsync(input);
        Assert.Equal("native-root", invocation.NativeRootId); Assert.Equal("native-child", invocation.NativeAgentId);
        Assert.Equal(eventName == "SubagentStart" ? "Explore" : null, invocation.AgentType);
        Assert.NotEqual(default, invocation.ObservedAt);
        var retained = await File.ReadAllTextAsync(Assert.Single(Directory.GetFiles(fixture.Path, "*.pending.json")));
        Assert.DoesNotContain("SECRET-ASSISTANT-WORDS", retained, StringComparison.Ordinal);
        Assert.DoesNotContain("private/transcript", retained, StringComparison.Ordinal);
        Assert.DoesNotContain("cwd", retained, StringComparison.Ordinal); Assert.DoesNotContain("stop_hook_active", retained, StringComparison.Ordinal);
        using var document = JsonDocument.Parse(retained);
        Assert.Equal(eventName == "SubagentStart" ? 6 : 5, document.RootElement.EnumerateObject().Count());
        Assert.Empty(Directory.GetFiles(fixture.Path, "*.receipt.json"));
    }

    [Fact]
    public async Task StopEffortObjectIsIgnoredWithoutLeakingNativeMetadataIntoTheImmutableInvocation()
    {
        using var fixture = new PrivateFixture(); var observer = new ClaudeSubagentHook(Binding(), fixture.Path);
        await using var input = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(new
        {
            session_id = "native-root", hook_event_name = "SubagentStop", agent_id = "native-child", agent_type = "",
            effort = new { level = "controlled-low", source = "CONTROLLED-EFFORT-NOT-RETAINED" },
            transcript_path = "/PRIVATE-TRANSCRIPT-NOT-RETAINED/main.jsonl", agent_transcript_path = "/PRIVATE-TRANSCRIPT-NOT-RETAINED/child.jsonl",
            last_assistant_message = "CONTROLLED-ASSISTANT-WORDS-NOT-RETAINED"
        }));
        var invocation = await observer.CaptureAsync(input);
        Assert.Equal("SubagentStop", invocation.Event); Assert.Equal("native-child", invocation.NativeAgentId); Assert.Null(invocation.AgentType);
        var retained = await File.ReadAllTextAsync(Assert.Single(Directory.GetFiles(fixture.Path, "*.pending.json")));
        using var document = JsonDocument.Parse(retained);
        Assert.Equal(new[] { "event", "invocationId", "nativeAgentId", "nativeRootId", "observedAt" },
            document.RootElement.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal).ToArray());
        Assert.Equal(invocation.InvocationId, document.RootElement.GetProperty("invocationId").GetString());
        Assert.DoesNotContain("effort", retained, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("controlled-low", retained, StringComparison.Ordinal);
        Assert.DoesNotContain("PRIVATE-TRANSCRIPT", retained, StringComparison.Ordinal);
        Assert.DoesNotContain("ASSISTANT-WORDS", retained, StringComparison.Ordinal);
        Assert.Empty(Directory.GetFiles(fixture.Path, "*.receipt.json"));
    }
    [Fact]
    public async Task DocumentedEmptyInternalStopTypeIsRetainedWithoutInventingRoleOrMembership()
    {
        using var fixture = new PrivateFixture(); var observer = new ClaudeSubagentHook(Binding(), fixture.Path);
        await using var ordinary = Native("SubagentStop");
        await using var input = new MemoryStream(Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(ordinary.ToArray())
            .Replace("\"agent_type\":\"Explore\"", "\"agent_type\":\"\"", StringComparison.Ordinal)));
        var invocation = await observer.CaptureAsync(input);
        Assert.Equal("SubagentStop", invocation.Event); Assert.Null(invocation.AgentType);
        var retained = await File.ReadAllTextAsync(Assert.Single(Directory.GetFiles(fixture.Path, "*.pending.json")));
        Assert.DoesNotContain("agentType", retained, StringComparison.Ordinal); Assert.DoesNotContain("RunMemberStarted", retained, StringComparison.Ordinal);
        Assert.Empty(Directory.GetFiles(fixture.Path, "*.receipt.json")); // Host must reject an unknown member; capture grants none.
    }
    [Theory]
    [InlineData("foreign-root")]
    [InlineData("event")]
    [InlineData("empty-agent")]
    [InlineData("long-agent")]
    [InlineData("control-agent")]
    [InlineData("nonliteral-type")]
    [InlineData("duplicate")]
    [InlineData("nested-duplicate")]
    [InlineData("unknown-field")]
    [InlineData("array")]
    [InlineData("invalid-utf8")]
    [InlineData("oversized")]
    public async Task MalformedOrUnboundNativeInputCreatesNoOutboxAuthority(string mutation)
    {
        using var fixture = new PrivateFixture(); var observer = new ClaudeSubagentHook(Binding(), fixture.Path);
        using var ordinary = Native("SubagentStart"); var text = Encoding.UTF8.GetString(ordinary.ToArray());
        var changed = mutation switch
        {
            "foreign-root" => text.Replace("native-root", "foreign-root", StringComparison.Ordinal),
            "event" => text.Replace("SubagentStart", "SessionStart", StringComparison.Ordinal),
            "empty-agent" => text.Replace("native-child", "", StringComparison.Ordinal),
            "long-agent" => text.Replace("native-child", new string('a', 257), StringComparison.Ordinal),
            "control-agent" => text.Replace("native-child", "native\\u0000child", StringComparison.Ordinal),
            "nonliteral-type" => text.Replace("\"Explore\"", "{}", StringComparison.Ordinal),
            "duplicate" => text.Replace("\"session_id\":", "\"session_id\":\"native-root\",\"session_id\":", StringComparison.Ordinal),
            "nested-duplicate" => text.Replace("\"SECRET-ASSISTANT-WORDS\"", "{\"x\":1,\"x\":2}", StringComparison.Ordinal),
            "unknown-field" => text.Replace("\"cwd\":", "\"capabilities\":1,\"cwd\":", StringComparison.Ordinal),
            "array" => "[]", _ => text
        };
        var bytes = mutation == "invalid-utf8" ? new byte[] { 0xff } : mutation == "oversized" ? new byte[65_537] : Encoding.UTF8.GetBytes(changed);
        await using var input = new MemoryStream(bytes);
        await Assert.ThrowsAnyAsync<Exception>(() => observer.CaptureAsync(input));
        Assert.Empty(Directory.GetFiles(fixture.Path));
    }

    [Fact]
    public async Task IdenticalLaterNotificationsHaveDifferentDurableInvocationIdentities()
    {
        using var fixture = new PrivateFixture(); var observer = new ClaudeSubagentHook(Binding(), fixture.Path);
        await using var firstInput = Native("SubagentStart"); await using var secondInput = Native("SubagentStart");
        var first = await observer.CaptureAsync(firstInput); var second = await observer.CaptureAsync(secondInput);
        Assert.NotEqual(first.InvocationId, second.InvocationId); Assert.Equal(first.NativeAgentId, second.NativeAgentId);
        Assert.Equal(2, Directory.GetFiles(fixture.Path, "*.pending.json").Length);
    }

    [Fact]
    public async Task UncertainTransportRetainsOriginalBodyAndRestartRetryUsesSameInvocationAndReceipt()
    {
        using var fixture = new PrivateFixture(); var binding = Binding(); var observer = new ClaudeSubagentHook(binding, fixture.Path);
        await using var input = Native("SubagentStart"); var invocation = await observer.CaptureAsync(input);
        var bodies = new List<byte[]>();
        using var handler = new FakeHandler(async (request, ct) =>
        {
            Assert.Equal(binding.Endpoint, request.RequestUri); Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            Assert.Equal(binding.Token, request.Headers.Authorization?.Parameter);
            var bytes = await request.Content!.ReadAsByteArrayAsync(ct); bodies.Add(bytes);
            Assert.Equal(bytes, await File.ReadAllBytesAsync(Path.Combine(fixture.Path, invocation.InvocationId + ".pending.json"), ct));
            if (bodies.Count == 1) throw new HttpRequestException("synthetic uncertain completion");
            return Reply(Receipt(binding, invocation));
        });
        using var client = new HttpClient(handler);
        await Assert.ThrowsAsync<HttpRequestException>(() => observer.SubmitAsync(invocation.InvocationId, client, default));
        Assert.Empty(Directory.GetFiles(fixture.Path, "*.receipt.json"));
        var reopened = new ClaudeSubagentHook(binding, fixture.Path);
        var receipt = await reopened.SubmitAsync(invocation.InvocationId, client, default);
        var retained = await reopened.SubmitAsync(invocation.InvocationId, client, default);
        Assert.Equal(2, bodies.Count); Assert.Equal(bodies[0], bodies[1]);
        Assert.Equal(receipt.Observation.Receipt, retained.Observation.Receipt);
        Assert.Single(Directory.GetFiles(fixture.Path, "*.pending.json")); Assert.Single(Directory.GetFiles(fixture.Path, "*.receipt.json"));
    }

    [Fact]
    public async Task CancellationPreservesPendingRequestAndJoinsTheOriginalSend()
    {
        using var fixture = new PrivateFixture(); var observer = new ClaudeSubagentHook(Binding(), fixture.Path);
        await using var input = Native("SubagentStop"); var invocation = await observer.CaptureAsync(input);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); var ended = false;
        using var handler = new FakeHandler(async (_, ct) =>
        {
            entered.SetResult();
            try { await Task.Delay(Timeout.InfiniteTimeSpan, ct); throw new InvalidOperationException(); }
            finally { ended = true; }
        });
        using var client = new HttpClient(handler); using var cancellation = new CancellationTokenSource();
        var original = observer.SubmitAsync(invocation.InvocationId, client, cancellation.Token);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5)); cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => original);
        Assert.True(ended); Assert.True(original.IsCompleted); Assert.Single(Directory.GetFiles(fixture.Path, "*.pending.json"));
        Assert.Empty(Directory.GetFiles(fixture.Path, "*.receipt.json"));
    }

    [Theory]
    [InlineData("workspace")]
    [InlineData("owner-source")]
    [InlineData("group")]
    [InlineData("member")]
    [InlineData("role")]
    [InlineData("raw-only")]
    [InlineData("wrong-kind")]
    [InlineData("duplicate")]
    [InlineData("extra-words")]
    [InlineData("status")]
    public async Task WrongOrUnconfirmedCanonicalReceiptsDoNotConfirmThePendingInvocation(string mutation)
    {
        using var fixture = new PrivateFixture(); var binding = Binding(); var observer = new ClaudeSubagentHook(binding, fixture.Path);
        await using var input = Native("SubagentStart"); var invocation = await observer.CaptureAsync(input);
        var receipt = Receipt(binding, invocation); var text = JsonSerializer.Serialize(receipt, SceneEventJson.Options);
        text = mutation switch
        {
            "workspace" => text.Replace(binding.Workspace, "workspace:foreign", StringComparison.Ordinal),
            "owner-source" => text.Replace("host:subagent-hook:", "host:foreign:", StringComparison.Ordinal),
            "group" => text.Replace("host:subagent-group:", "host:foreign-group:", StringComparison.Ordinal),
            "member" => text.Replace("host:subagent-member:", "host:foreign-member:", StringComparison.Ordinal),
            "role" => text.Replace("Explore", "UnreportedReplacement", StringComparison.Ordinal),
            "raw-only" => text.Replace("applied", "raw-only", StringComparison.Ordinal),
            "wrong-kind" => text.Replace("RunMemberStarted", "RunMemberEnded", StringComparison.Ordinal),
            "duplicate" => text.Replace("\"Seq\":2", "\"Seq\":2,\"Seq\":2", StringComparison.Ordinal),
            "extra-words" => text.Insert(1, "\"assistant_words\":\"SECRET\","), _ => text
        };
        using var handler = new FakeHandler((_, _) => Task.FromResult(new HttpResponseMessage(mutation == "status" ? HttpStatusCode.Found : HttpStatusCode.OK)
            { Content = new StringContent(text) }));
        using var client = new HttpClient(handler);
        await Assert.ThrowsAnyAsync<Exception>(() => observer.SubmitAsync(invocation.InvocationId, client, default));
        Assert.Single(Directory.GetFiles(fixture.Path, "*.pending.json")); Assert.Empty(Directory.GetFiles(fixture.Path, "*.receipt.json"));
    }

    [Fact]
    public async Task OptInOverlayUsesExecArgumentsPrivateConfigAndEmptyMcpWithoutExposingMindTools()
    {
        using var fixture = new PrivateFixture(); var binding = Binding();
        var launch = await ClaudeSubagentHookLaunch.PrepareAsync(fixture.Path, StandardCliRunTests.Dotnet(),
            typeof(ClaudeSubagentHook).Assembly.Location, binding);
        using var settings = JsonDocument.Parse(await File.ReadAllTextAsync(launch.SettingsPath));
        var hooks = settings.RootElement.GetProperty("hooks"); Assert.Equal(2, hooks.EnumerateObject().Count());
        foreach (var name in new[] { "SubagentStart", "SubagentStop" })
        {
            var entry = Assert.Single(Assert.Single(hooks.GetProperty(name).EnumerateArray()).GetProperty("hooks").EnumerateArray());
            Assert.Equal(StandardCliRunTests.Dotnet(), entry.GetProperty("command").GetString());
            Assert.Equal(new[] { typeof(ClaudeSubagentHook).Assembly.Location, "claude-subagent-hook", "--config", launch.ConfigurationPath },
                entry.GetProperty("args").EnumerateArray().Select(item => item.GetString()).ToArray());
            Assert.False(entry.TryGetProperty("env", out _)); Assert.False(entry.TryGetProperty("prompt", out _));
        }
        Assert.False(settings.RootElement.GetProperty("disableAllHooks").GetBoolean());
        Assert.DoesNotContain(binding.Token, await File.ReadAllTextAsync(launch.SettingsPath), StringComparison.Ordinal);
        Assert.Equal("{\"mcpServers\":{}}", await File.ReadAllTextAsync(launch.McpConfigurationPath));
        Assert.Equal(new[] { "--setting-sources", "", "--settings", launch.SettingsPath, "--strict-mcp-config", "--mcp-config", launch.McpConfigurationPath, "--tools", "Agent" }, launch.IsolationArguments);
        Assert.DoesNotContain("--allowedTools", launch.IsolationArguments); // Prompt policy cannot replace availability confinement.
        var reopened = await ClaudeSubagentHookLaunch.OpenAsync(launch.ConfigurationPath, default);
        await using var input = Native("SubagentStart"); await reopened.CaptureAsync(input);
        Assert.Single(Directory.GetFiles(Path.Combine(launch.Directory, "outbox"), "*.pending.json"));

    }

    [Fact]
    public async Task InvalidCliArgumentsCannotReadStdinOrProduceHookInstructions()
    {
        using var input = new MemoryStream("SECRET-ASSISTANT-WORDS"u8.ToArray()); using var error = new StringWriter();
        var result = await Program.RunAsync(["claude-subagent-hook"], input, error, default);
        Assert.Equal(1, result); Assert.Equal(0, input.Position);
        Assert.Equal("claude_subagent_observation_unconfirmed" + Environment.NewLine, error.ToString());
    }

    [Theory]
    [InlineData("https://127.0.0.1/hooks/claude/subagents")]
    [InlineData("http://example.com/hooks/claude/subagents")]
    [InlineData("http://127.0.0.1/events")]
    [InlineData("http://127.0.0.1/hooks/claude/subagents?token=bad")]
    public void ObserverBindingRejectsNonlocalOrWrongRoutes(string endpoint)
    {
        using var fixture = new PrivateFixture(); var binding = Binding() with { Endpoint = new Uri(endpoint) };
        Assert.Throws<InvalidDataException>(() => new ClaudeSubagentHook(binding, fixture.Path));
    }

    [Fact]
    public async Task ModifiedNativeRootInPendingMetadataIsRejectedBeforeHttp()
    {
        using var fixture = new PrivateFixture(); var observer = new ClaudeSubagentHook(Binding(), fixture.Path);
        await using var input = Native("SubagentStart"); var invocation = await observer.CaptureAsync(input);
        var path = Assert.Single(Directory.GetFiles(fixture.Path, "*.pending.json"));
        var bytes = await File.ReadAllTextAsync(path); await File.WriteAllTextAsync(path, bytes.Replace("native-root", "foreign-root", StringComparison.Ordinal));
        var calls = 0;
        using var handler = new FakeHandler((_, _) => { calls++; throw new InvalidOperationException(); }); using var client = new HttpClient(handler);
        await Assert.ThrowsAsync<InvalidDataException>(() => observer.SubmitAsync(invocation.InvocationId, client, default));
        Assert.Equal(0, calls); Assert.Empty(Directory.GetFiles(fixture.Path, "*.receipt.json"));
    }

    [Fact]
    public void ForeignAccessInOwnedPrivateChildCannotBeUsedAsAnObserverOutbox()
    {
        using var fixture = new PrivateFixture(); var path = Path.Combine(fixture.Path, "nonprivate-child");
        ClaudeSubagentHookFiles.CreateDirectory(path);
        if (OperatingSystem.IsWindows())
        {
            var acl = new DirectoryInfo(path).GetAccessControl(System.Security.AccessControl.AccessControlSections.Access);
            var foreign = new System.Security.Principal.SecurityIdentifier(System.Security.Principal.WellKnownSidType.WorldSid, null);
            acl.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(foreign, System.Security.AccessControl.FileSystemRights.Read,
                System.Security.AccessControl.AccessControlType.Allow));
            new DirectoryInfo(path).SetAccessControl(acl);
            var installed = new DirectoryInfo(path).GetAccessControl(System.Security.AccessControl.AccessControlSections.Access);
            var hasForeign = false;
            foreach (System.Security.AccessControl.FileSystemAccessRule rule in installed.GetAccessRules(true, true, typeof(System.Security.Principal.SecurityIdentifier)))
                if (rule.IdentityReference == foreign) hasForeign = true;
            Assert.True(hasForeign);
        }
        else File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.OtherRead);
        Assert.Throws<InvalidDataException>(() => new ClaudeSubagentHook(Binding(), path));
        ClaudeSubagentHookFiles.RequireDirectory(fixture.Path);
    }
    [Theory]
    [InlineData("${CLAUDE_PROJECT_DIR}")]
    [InlineData("bad\ncommand")]
    public async Task HookCommandPathExpansionOrControlCharactersAreRejectedBeforeWritingConfig(string suffix)
    {
        using var fixture = new PrivateFixture();
        await Assert.ThrowsAsync<InvalidDataException>(() => ClaudeSubagentHookLaunch.PrepareAsync(fixture.Path,
            StandardCliRunTests.Dotnet() + suffix, typeof(ClaudeSubagentHook).Assembly.Location, Binding()));
        Assert.Empty(Directory.GetFileSystemEntries(fixture.Path));
    }
    private static MemoryStream Native(string eventName) => new(JsonSerializer.SerializeToUtf8Bytes(new
    {
        session_id = "native-root", hook_event_name = eventName, agent_id = "native-child", agent_type = "Explore",
        transcript_path = "/private/transcript/main.jsonl", agent_transcript_path = "/private/transcript/child.jsonl",
        cwd = "/private/workspace", last_assistant_message = "SECRET-ASSISTANT-WORDS", stop_hook_active = false
    }));

    private static ClaudeSubagentHookReceipt Receipt(ClaudeSubagentHookBinding binding, ClaudeSubagentHookInvocation invocation)
    {
        var scope = new[] { binding.Workspace, binding.ObserverOwner, binding.RootSession };
        var groupId = "host:subagent-group:" + ClaudeSubagentHook.Hash([.. scope, binding.NativeRootId]);
        var member = new Dictionary<string, string> { ["id"] = "host:subagent-member:" + ClaudeSubagentHook.Hash([.. scope, binding.NativeRootId, invocation.NativeAgentId]) };
        if (invocation.AgentType is not null) member["role"] = invocation.AgentType;
        SceneEvent Event(long seq, string source, SceneKind kind, DateTimeOffset at, JsonElement payload) =>
            new(seq, source, at, binding.Workspace, binding.RootSession, HarnessId.ClaudeCode, kind, Observed.Observed, payload);
        var group = Event(1, "host:subagent-attached:" + ClaudeSubagentHook.Hash(scope), SceneKind.RunStarted, binding.ObserverAttachedAt,
            JsonSerializer.SerializeToElement(new { runProtocol = "observed-subagents-v1", Run = new { id = groupId, origin = "derived-session-group" } }));
        var observation = Event(2, "host:subagent-hook:" + ClaudeSubagentHook.Hash([.. scope, invocation.InvocationId]),
            invocation.Event == "SubagentStart" ? SceneKind.RunMemberStarted : SceneKind.RunMemberEnded, invocation.ObservedAt,
            JsonSerializer.SerializeToElement(new { runProtocol = "observed-subagents-v1", Run = new { id = groupId }, Member = member }));
        static RecordedEvent Record(SceneEvent observed) => new(observed, new("receipt:" + observed.Seq, observed.Workspace, observed.SourceId, observed.Seq),
            new(ProjectionDisposition.Applied, ExportStatus.Succeeded, false));
        return new(Record(group), Record(observation));
    }
    private static HttpResponseMessage Reply(ClaudeSubagentHookReceipt receipt) => new(HttpStatusCode.OK)
        { Content = new ByteArrayContent(JsonSerializer.SerializeToUtf8Bytes(receipt, SceneEventJson.Options)) };
    private sealed class FakeHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    { protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request, cancellationToken); }
    private sealed class PrivateFixture : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(AppContext.BaseDirectory, "hook-observer-$-'[controlled]-" + Guid.NewGuid().ToString("N"));
        public PrivateFixture() => ClaudeSubagentHookFiles.CreateDirectory(Path);
        public void Dispose() => Directory.Delete(Path, recursive: true);
    }
}
