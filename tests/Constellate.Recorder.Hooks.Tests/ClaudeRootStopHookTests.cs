using System.Net;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>Controlled stdin/private files/fake HTTP only; no native harness, model or ledger.</summary>
public sealed class ClaudeRootStopHookTests
{
    private const string Token = "root-stop-controlled-token";
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RootStopCliForwardsOnlyNormalizedScopeAndRecursionThenPrintsValidatedJson(bool recursive)
    {
        using var fixture = new PrivateFixture(); var config = await Configuration(fixture.Path);
        var calls = 0;
        using var handler = new FakeHandler(async (request, ct) =>
        {
            calls++; Assert.Equal("/hooks/claude/stop", request.RequestUri!.AbsolutePath);
            Assert.Equal(Token, request.Headers.Authorization?.Parameter);
            using var normalized = JsonDocument.Parse(await request.Content!.ReadAsByteArrayAsync(ct));
            Assert.Equal(new[] { "hook_event_name", "nativeRootId", "stop_hook_active" },
                normalized.RootElement.EnumerateObject().Select(item => item.Name).Order(StringComparer.Ordinal).ToArray());
            Assert.Equal("native-root", normalized.RootElement.GetProperty("nativeRootId").GetString());
            Assert.Equal("Stop", normalized.RootElement.GetProperty("hook_event_name").GetString());
            Assert.Equal(recursive, normalized.RootElement.GetProperty("stop_hook_active").GetBoolean());
            return new(HttpStatusCode.OK) { Content = new StringContent("{}") };
        });
        using var client = new HttpClient(handler); using var stdout = new StringWriter(); using var stderr = new StringWriter();
        await using var stdin = Native(fixture.Path, recursive);
        var exit = await Program.RunAsync(["claude-root-stop-hook", "--config", config], stdin, stderr, default, stdout, client);
        Assert.Equal(0, exit); Assert.Equal(1, calls); Assert.Equal("{}" + Environment.NewLine, stdout.ToString()); Assert.Equal("", stderr.ToString());
        Assert.Single(Directory.GetFiles(fixture.Path)); // Config only: Stop creates neither queue nor delivery journal.
    }
    [Theory]
    [InlineData("empty")]
    [InlineData("unicode")]
    [InlineData("utf8-limit")]
    public async Task OnlyValidatedEmptyOrBoundedExactReasonIsReturned(string kind)
    {
        using var fixture = new PrivateFixture(); var reason = kind == "utf8-limit" ? new string('é', 4096) : "  Read café 🌟.\r\nExact whitespace.  ";
        using var handler = new FakeHandler((_, _) => Task.FromResult(Response(kind == "empty" ? "{}" : JsonSerializer.Serialize(new { decision = "block", reason }))));
        using var client = new HttpClient(handler); await using var input = Native(fixture.Path);
        var result = await new ClaudeRootStopHook(Binding(fixture.Path)).HandleAsync(input, client, default);
        using var parsed = JsonDocument.Parse(result);
        if (kind == "empty") Assert.Empty(parsed.RootElement.EnumerateObject());
        else { Assert.Equal("block", parsed.RootElement.GetProperty("decision").GetString()); Assert.Equal(reason, parsed.RootElement.GetProperty("reason").GetString()); }
        Assert.Empty(Directory.GetFiles(fixture.Path));
    }

    [Theory]
    [InlineData("foreign-root")]
    [InlineData("foreign-cwd")]
    [InlineData("relative-cwd")]
    [InlineData("child-stop")]
    [InlineData("recursive-type")]
    [InlineData("duplicate")]
    [InlineData("nested-duplicate")]
    [InlineData("unknown")]
    [InlineData("oversize")]
    [InlineData("invalid-utf8")]
    public async Task InvalidNativeScopeOrShapeCannotSendAnyRequest(string mutation)
    {
        using var fixture = new PrivateFixture(); using var other = new PrivateFixture(); await using var ordinary = Native(fixture.Path);
        var text = Encoding.UTF8.GetString(ordinary.ToArray());
        text = mutation switch
        {
            "foreign-root" => text.Replace("native-root", "foreign-root", StringComparison.Ordinal),
            "foreign-cwd" => text.Replace(JsonSerializer.Serialize(fixture.Path), JsonSerializer.Serialize(other.Path), StringComparison.Ordinal),
            "relative-cwd" => text.Replace(JsonSerializer.Serialize(fixture.Path), "\".\"", StringComparison.Ordinal),
            "child-stop" => text.Replace("\"Stop\"", "\"SubagentStop\"", StringComparison.Ordinal),
            "recursive-type" => text.Replace("\"stop_hook_active\":false", "\"stop_hook_active\":\"false\"", StringComparison.Ordinal),
            "duplicate" => text.Replace("\"session_id\":", "\"session_id\":\"native-root\",\"session_id\":", StringComparison.Ordinal),
            "nested-duplicate" => text.Replace("\"level\":\"controlled-low\"", "\"level\":1,\"level\":2", StringComparison.Ordinal),
            "unknown" => text.Insert(1, "\"workspace\":\"forged\","), _ => text
        };
        var bytes = mutation == "oversize" ? new byte[65_537] : mutation == "invalid-utf8" ? new byte[] { 0xff } : Encoding.UTF8.GetBytes(text);
        var calls = 0; using var handler = new FakeHandler((_, _) => { calls++; return Task.FromResult(Response("{}")); }); using var client = new HttpClient(handler);
        await using var input = new MemoryStream(bytes);
        await Assert.ThrowsAnyAsync<Exception>(() => new ClaudeRootStopHook(Binding(fixture.Path)).HandleAsync(input, client, default));
        Assert.Equal(0, calls); Assert.Empty(Directory.GetFiles(fixture.Path));
    }

    [Theory]
    [InlineData("extra")]
    [InlineData("duplicate")]
    [InlineData("allow")]
    [InlineData("empty-reason")]
    [InlineData("number-reason")]
    [InlineData("ascii-oversize")]
    [InlineData("utf8-oversize")]
    [InlineData("body-oversize")]
    [InlineData("array")]
    [InlineData("invalid-json")]
    [InlineData("redirect")]
    [InlineData("status")]
    [InlineData("recursive-block")]
    public async Task InvalidServerResponseProducesOnlyFixedFailureWithNoRetryOrQueue(string mutation)
    {
        using var fixture = new PrivateFixture(); var config = await Configuration(fixture.Path); var calls = 0;
        var body = mutation switch
        {
            "extra" => "{\"decision\":\"block\",\"reason\":\"ok\",\"token\":\"SECRET\"}",
            "duplicate" => "{\"decision\":\"block\",\"reason\":\"ok\",\"reason\":\"second\"}",
            "allow" => "{\"decision\":\"allow\",\"reason\":\"ok\"}",
            "empty-reason" => "{\"decision\":\"block\",\"reason\":\" \"}",
            "number-reason" => "{\"decision\":\"block\",\"reason\":1}",
            "ascii-oversize" => JsonSerializer.Serialize(new { decision = "block", reason = new string('a', 8193) }),
            "utf8-oversize" => JsonSerializer.Serialize(new { decision = "block", reason = new string('é', 4097) }),
            "body-oversize" => new string(' ', 65_537), "array" => "[]", "invalid-json" => "SECRET-BODY",
            "recursive-block" => "{\"decision\":\"block\",\"reason\":\"again\"}", _ => "{}"
        };
        using var handler = new FakeHandler((_, _) => { calls++; return Task.FromResult(Response(body,
            mutation == "redirect" ? HttpStatusCode.Redirect : mutation == "status" ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK)); });
        using var client = new HttpClient(handler); using var stdout = new StringWriter(); using var stderr = new StringWriter();
        await using var input = Native(fixture.Path, mutation == "recursive-block");
        var exit = await Program.RunAsync(["claude-root-stop-hook", "--config", config], input, stderr, default, stdout, client);
        Assert.Equal(1, exit); Assert.Equal(1, calls); Assert.Equal("", stdout.ToString());
        Assert.Equal("claude_root_stop_unconfirmed" + Environment.NewLine, stderr.ToString()); Assert.Single(Directory.GetFiles(fixture.Path));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LostReplyOrCancellationSettlesOriginalRequestWithoutResendOrInventedDelivery(bool cancel)
    {
        using var fixture = new PrivateFixture(); var config = await Configuration(fixture.Path); var calls = 0; var settled = false;
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var handler = new FakeHandler(async (_, ct) =>
        {
            calls++; entered.SetResult();
            try { if (cancel) await Task.Delay(Timeout.InfiniteTimeSpan, ct); throw new HttpRequestException("SECRET-TRANSPORT-DETAILS"); }
            finally { settled = true; }
        });
        using var client = new HttpClient(handler); using var cancellation = new CancellationTokenSource();
        using var stdout = new StringWriter(); using var stderr = new StringWriter(); await using var input = Native(fixture.Path);
        var original = Program.RunAsync(["claude-root-stop-hook", "--config", config], input, stderr, cancellation.Token, stdout, client);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5)); if (cancel) cancellation.Cancel();
        Assert.Equal(1, await original); Assert.True(settled); Assert.True(original.IsCompleted); Assert.Equal(1, calls);
        Assert.Equal("", stdout.ToString()); Assert.Equal("claude_root_stop_unconfirmed" + Environment.NewLine, stderr.ToString());
        Assert.Single(Directory.GetFiles(fixture.Path)); // No delivery journal or resend queue is authored by this adapter.
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CancellationAtCompletedResponseEofCannotAcceptOrPublishValidJson(bool cli)
    {
        using var fixture = new PrivateFixture(); var config = await Configuration(fixture.Path); var calls = 0;
        using var cancellation = new CancellationTokenSource();
        using var responseStream = new CancelAtEofStream("{}"u8.ToArray(), cancellation);
        using var handler = new FakeHandler((_, _) =>
        { calls++; return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(responseStream) }); });
        using var client = new HttpClient(handler); using var stdout = new StringWriter(); using var stderr = new StringWriter();
        await using var input = Native(fixture.Path);
        if (cli)
        {
            var original = Program.RunAsync(["claude-root-stop-hook", "--config", config], input, stderr, cancellation.Token, stdout, client);
            Assert.Equal(1, await original); Assert.True(original.IsCompletedSuccessfully);
            Assert.Equal("", stdout.ToString()); Assert.Equal("claude_root_stop_unconfirmed" + Environment.NewLine, stderr.ToString());
        }
        else await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new ClaudeRootStopHook(Binding(fixture.Path)).HandleAsync(input, client, cancellation.Token));
        Assert.True(responseStream.EofReturned); Assert.True(responseStream.Disposed); Assert.Equal(1, calls);
        Assert.Single(Directory.GetFiles(fixture.Path)); // No resend queue or invented delivery after the original response settles.
    }

    [Fact]
    public async Task PrivateExecOverlayHasOnlyRootStopAndNoObserverCredentialInArgumentsOrEnvironment()
    {
        using var fixture = new PrivateFixture();
        var launch = await ClaudeRootStopHookLaunch.PrepareAsync(fixture.Path, StandardCliRunTests.Dotnet(), typeof(ClaudeRootStopHook).Assembly.Location, Binding(fixture.Path));
        using var settings = JsonDocument.Parse(await File.ReadAllBytesAsync(launch.SettingsPath));
        var hook = Assert.Single(Assert.Single(settings.RootElement.GetProperty("hooks").EnumerateObject()).Value.EnumerateArray());
        Assert.False(hook.TryGetProperty("matcher", out _));
        var handler = Assert.Single(hook.GetProperty("hooks").EnumerateArray());
        Assert.Equal(StandardCliRunTests.Dotnet(), handler.GetProperty("command").GetString());
        Assert.Equal(new[] { typeof(ClaudeRootStopHook).Assembly.Location, "claude-root-stop-hook", "--config", launch.ConfigurationPath },
            handler.GetProperty("args").EnumerateArray().Select(item => item.GetString()).ToArray());
        Assert.False(handler.TryGetProperty("env", out _));
        Assert.Equal(new[] { "--setting-sources", "", "--settings", launch.SettingsPath, "--tools", "" }, launch.IsolationArguments);
        Assert.DoesNotContain("--mcp-config", launch.IsolationArguments); // Trusted controller supplies its separate strict MCP transport.
        Assert.DoesNotContain(Token, await File.ReadAllTextAsync(launch.SettingsPath), StringComparison.Ordinal);
        var reopened = await ClaudeRootStopHookLaunch.OpenAsync(launch.ConfigurationPath, default);
        using var fake = new FakeHandler((_, _) => Task.FromResult(Response("{}"))); using var client = new HttpClient(fake); await using var input = Native(fixture.Path);
        Assert.Equal("{}", await reopened.HandleAsync(input, client, default));
        Assert.Equal(2, Directory.GetFiles(launch.Directory).Length);
        Assert.DoesNotContain(Token, Binding(fixture.Path).ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(fixture.Path, launch.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("version")]
    [InlineData("extra")]
    [InlineData("duplicate")]
    [InlineData("foreign-file-access")]
    public async Task InvalidOrNonprivateConfigurationIsRejectedBeforeHttp(string mutation)
    {
        using var fixture = new PrivateFixture(); var config = await Configuration(fixture.Path);
        var content = await File.ReadAllTextAsync(config);
        if (mutation == "version") await File.WriteAllTextAsync(config, content.Replace("\"Version\":1", "\"Version\":2", StringComparison.Ordinal));
        if (mutation == "extra") await File.WriteAllTextAsync(config, content.Insert(1, "\"unknown\":true,"));
        if (mutation == "duplicate") await File.WriteAllTextAsync(config, content.Insert(1, "\"Version\":1,"));
        if (mutation == "foreign-file-access")
        {
            if (OperatingSystem.IsWindows())
            {
                var acl = new FileInfo(config).GetAccessControl(System.Security.AccessControl.AccessControlSections.Access);
                acl.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(new System.Security.Principal.SecurityIdentifier(
                    System.Security.Principal.WellKnownSidType.WorldSid, null), System.Security.AccessControl.FileSystemRights.Read, System.Security.AccessControl.AccessControlType.Allow));
                new FileInfo(config).SetAccessControl(acl);
            }
            else File.SetUnixFileMode(config, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.OtherRead);
        }
        await Assert.ThrowsAnyAsync<Exception>(() => ClaudeRootStopHookLaunch.OpenAsync(config, default));
    }

    [Theory]
    [InlineData("http://example.com/hooks/claude/stop")]
    [InlineData("https://127.0.0.1/hooks/claude/stop")]
    [InlineData("http://127.0.0.1/events")]
    [InlineData("http://127.0.0.1/hooks/claude/stop?token=bad")]
    public void ObserverRouteMustBeExactLocalHttp(string endpoint)
    {
        using var fixture = new PrivateFixture();
        Assert.Throws<InvalidDataException>(() => new ClaudeRootStopHook(Binding(fixture.Path) with { Endpoint = new Uri(endpoint) }));
    }

    [Theory]
    [InlineData("claude-subagent-hook", "claude_subagent_observation_unconfirmed")]
    [InlineData("claude-subagent-retry", "claude_subagent_observation_unconfirmed")]
    [InlineData("claude-root-stop-hook", "claude_root_stop_unconfirmed")]
    public async Task MalformedCommandKeepsItsOwnFixedErrorAndDoesNotConsumeInput(string command, string expected)
    {
        using var input = new MemoryStream("SECRET-INPUT"u8.ToArray()); using var error = new StringWriter(); using var output = new StringWriter();
        Assert.Equal(1, await Program.RunAsync([command], input, error, default, output));
        Assert.Equal(0, input.Position); Assert.Equal("", output.ToString()); Assert.Equal(expected + Environment.NewLine, error.ToString());
    }
    private static ClaudeRootStopHookBinding Binding(string cwd) => new(new Uri("http://127.0.0.1:12345/hooks/claude/stop"), "native-root", cwd, Token);
    private static HttpResponseMessage Response(string json, HttpStatusCode status = HttpStatusCode.OK) => new(status) { Content = new StringContent(json) };
    private static MemoryStream Native(string cwd, bool recursive = false) => new(JsonSerializer.SerializeToUtf8Bytes(new
    {
        session_id = "native-root", hook_event_name = "Stop", stop_hook_active = recursive, cwd,
        last_assistant_message = "SECRET-ASSISTANT-WORDS", transcript_path = "/PRIVATE-TRANSCRIPT/file.jsonl",
        effort = new { level = "controlled-low" }, background_tasks = Array.Empty<object>(), session_crons = Array.Empty<object>()
    }));
    private static async Task<string> Configuration(string directory)
    {
        var path = Path.Combine(directory, "root-stop.json");
        await ClaudeSubagentHookFiles.WriteNewAsync(path, JsonSerializer.SerializeToUtf8Bytes(new { Version = 1, Binding = new
            { Endpoint = new Uri("http://127.0.0.1:12345/hooks/claude/stop"), NativeRootId = "native-root", WorkingDirectory = directory, Token } }), default);
        return path;
    }
    private sealed class FakeHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    { protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request, cancellationToken); }
    private sealed class CancelAtEofStream(byte[] bytes, CancellationTokenSource cancellation) : MemoryStream(bytes)
    {
        public bool EofReturned { get; private set; }
        public bool Disposed { get; private set; }
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            var count = await base.ReadAsync(buffer, cancellationToken);
            if (count == 0) { EofReturned = true; cancellation.Cancel(); }
            return count; // Completed EOF deliberately returns despite cancellation, as an external stream may.
        }
        protected override void Dispose(bool disposing) { Disposed = true; base.Dispose(disposing); }
    }
    private sealed class PrivateFixture : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(AppContext.BaseDirectory, "root-stop-$-'[controlled]-" + Guid.NewGuid().ToString("N"));
        public PrivateFixture() => ClaudeSubagentHookFiles.CreateDirectory(Path);
        public void Dispose() => Directory.Delete(Path, true);
    }
}
