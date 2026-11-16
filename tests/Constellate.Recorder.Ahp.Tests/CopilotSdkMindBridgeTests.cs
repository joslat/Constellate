using GitHub.Copilot;
using System.Text.Json;
using Xunit;

namespace Constellate.Recorder.Ahp.Tests;

[Collection("SDK environment")]
public sealed class CopilotSdkMindBridgeTests
{
    private static readonly string[] Tools = ["read_decision", "list_decisions", "read_evidence", "propose_revision"];
    private const string Secret = "synthetic-private-bearer-do-not-export";

    [Fact]
    public void ClosedWireConfigHasExplicitStdioDiscriminatorAndOnlyApprovedFields()
    {
        var config = new McpStdioServerConfig { Command = "synthetic-dotnet", Args = ["synthetic-host", "bridge", "--connection", "synthetic-descriptor"],
            WorkingDirectory = "synthetic-owned-workspace", Env = new Dictionary<string, string> { ["CONSTELLATE_MIND_BRIDGE_TOKEN"] = Secret }, Tools = [.. Tools] };
        var wire = CopilotClient.ToJsonElementForWire(MindBridgeProtocol.WireConfig(config))!.Value;
        Assert.True(wire.TryGetProperty("type", out var type));
        Assert.Equal("stdio", type.GetString());
        Assert.Equal(new[] { "args", "command", "cwd", "env", "tools", "type" }, wire.EnumerateObject().Select(property => property.Name).Order());
        Assert.Equal(Tools, wire.GetProperty("tools").EnumerateArray().Select(item => item.GetString()));
    }

    [Theory]
    [InlineData("relative-command")] [InlineData("other-command")] [InlineData("missing-command")]
    [InlineData("relative-host")] [InlineData("other-host")] [InlineData("missing-host")]
    [InlineData("https")] [InlineData("remote")] [InlineData("dns")] [InlineData("query")]
    [InlineData("fragment")] [InlineData("userinfo")] [InlineData("wrong-route")]
    [InlineData("blank-grant")] [InlineData("long-workspace")] [InlineData("control-session")]
    [InlineData("short-token")] [InlineData("space-token")] [InlineData("control-token")]
    public void PrivateLaunchRejectsUnboundedOrArbitraryInputsWithoutExportingSecrets(string invalid)
    {
        using var files = new Files();
        var error = Assert.Throws<ArgumentException>(() => files.Launch(invalid));
        Assert.DoesNotContain(Secret, error.ToString(), StringComparison.Ordinal);
        Assert.Equal("{}", JsonSerializer.Serialize(files.Launch()));
        Assert.DoesNotContain(Secret, files.Launch().ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task OnlySuccessfulBindingObservationAuthorizesAttachment(bool diagnosticsOnly)
    {
        using var files = new Files();
        var runtime = new Runtime();
        await using var launcher = files.Launcher(runtime);
        var owned = await launcher.CreateAsync();
        if (diagnosticsOnly) await owned.ObserveDiagnosticsAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() => owned.AttachMindBridgeAsync(files.Launch()));
        Assert.DoesNotContain("mcp-start", runtime.Calls);
        Assert.False(owned.BridgeStatus.Attempted);
    }

    [Fact]
    public async Task VerifiedOwnedHandleStartsOnlyFixedBridgeAndReturnsOnlyApprovedCatalogueFacts()
    {
        using var files = new Files();
        var runtime = new Runtime();
        await using var launcher = files.Launcher(runtime);
        var owned = await launcher.CreateAsync();
        await owned.ObserveBindingAsync();
        var result = await owned.AttachMindBridgeAsync(files.Launch());
        var config = Assert.IsType<McpStdioServerConfig>(runtime.Bridge);
        Assert.Equal(files.Dotnet, config.Command);
        Assert.Equal(files.Host, config.Args![0]);
        Assert.Equal(["bridge", "--connection"], config.Args.Skip(1).Take(2));
        Assert.Equal(4, config.Args.Count);
        Assert.Equal(runtime.SessionConfig!.WorkingDirectory, config.WorkingDirectory);
        Assert.Equal(Tools.Order(), config.Tools!.Order());
        var credential = Assert.Single(config.Env!);
        Assert.Equal("CONSTELLATE_MIND_BRIDGE_TOKEN", credential.Key);
        Assert.Equal(Secret, credential.Value);
        var descriptor = config.Args[3];
        Assert.Equal(runtime.State, Path.GetDirectoryName(descriptor));
        using var json = JsonDocument.Parse(await File.ReadAllTextAsync(descriptor));
        Assert.Equal(1, json.RootElement.GetProperty("version").GetInt32());
        Assert.Equal("constellate-session-distinct-from-sdk", json.RootElement.GetProperty("session").GetString());
        Assert.Equal("CONSTELLATE_MIND_BRIDGE_TOKEN", json.RootElement.GetProperty("tokenVariable").GetString());
        Assert.False(json.RootElement.TryGetProperty("conversationId", out _));
        Assert.DoesNotContain(Secret, json.RootElement.GetRawText(), StringComparison.Ordinal);
        Assert.Equal(Tools.Order(), result.ToolNames.Order());
        Assert.Equal(4, result.ToolCount); Assert.True(result.Running);
        Assert.DoesNotContain(Secret, JsonSerializer.Serialize(result), StringComparison.Ordinal);
        Assert.True(owned.BridgeStatus.StartAcknowledged); Assert.True(owned.BridgeStatus.CatalogueVerified);
        await Assert.ThrowsAsync<InvalidOperationException>(() => owned.AttachMindBridgeAsync(files.Launch()));
        await Assert.ThrowsAsync<InvalidOperationException>(() => owned.AttachMindBridgeAsync(files.Launch("other-session")));
        await owned.CloseAsync();
        Assert.True(owned.BridgeStatus.StopAcknowledged);
        Assert.True(launcher.Status.Deleted);
        Assert.False(File.Exists(descriptor));
        Assert.Equal(["start", "create", "read", "mcp-start", "mcp-read", "mcp-stop", "detach", "delete"], runtime.Calls);
    }

    [Theory]
    [InlineData("missing")] [InlineData("extra")] [InlineData("duplicate")] [InlineData("not-running")]
    public async Task UnapprovedOrIncompleteCatalogueRejectsWithoutLeakingNativeNames(string invalid)
    {
        using var files = new Files();
        var runtime = new Runtime { Catalogue = invalid };
        await using var launcher = files.Launcher(runtime);
        var owned = await launcher.CreateAsync(); await owned.ObserveBindingAsync();
        var error = await Assert.ThrowsAsync<IOException>(() => owned.AttachMindBridgeAsync(files.Launch()));
        Assert.DoesNotContain("private-native", error.ToString(), StringComparison.Ordinal);
        Assert.False(owned.BridgeStatus.CatalogueVerified);
        await owned.CloseAsync();
        Assert.True(launcher.Status.Deleted);
        Assert.Equal(1, runtime.Calls.Count(x => x == "mcp-start"));
    }

    [Fact]
    public async Task CancelledStartRetainsOriginalCompletionAndCleanupWaitsBeforeStoppingTheOwnedServer()
    {
        using var files = new Files();
        var runtime = new Runtime { PendingStart = new(TaskCreationOptions.RunContinuationsAsynchronously) };
        await using var launcher = files.Launcher(runtime);
        var owned = await launcher.CreateAsync(); await owned.ObserveBindingAsync();
        using var caller = new CancellationTokenSource();
        var attaching = owned.AttachMindBridgeAsync(files.Launch(), caller.Token);
        await runtime.Started.Task.WaitAsync(TimeSpan.FromSeconds(3)); caller.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => attaching);
        Assert.True(owned.BridgeStatus.WasUncertain); Assert.False(owned.BridgeStatus.StartAcknowledged);
        await Assert.ThrowsAsync<InvalidOperationException>(() => owned.AttachMindBridgeAsync(files.Launch()));
        var closing = owned.CloseAsync();
        Assert.DoesNotContain("mcp-stop", runtime.Calls);
        runtime.PendingStart.SetResult();
        await closing.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.True(owned.BridgeStatus.StartAcknowledged); Assert.True(owned.BridgeStatus.StopAcknowledged);
        Assert.True(launcher.Status.Deleted);
    }

    [Fact]
    public async Task DisposalCancelsAttachWaitButDrainsThatExactLateStartAndCleansOnlyOnce()
    {
        using var files = new Files();
        var runtime = new Runtime { PendingStart = new(TaskCreationOptions.RunContinuationsAsynchronously) };
        var launcher = files.Launcher(runtime);
        var owned = await launcher.CreateAsync(); await owned.ObserveBindingAsync();
        var attaching = owned.AttachMindBridgeAsync(files.Launch());
        await runtime.Started.Task.WaitAsync(TimeSpan.FromSeconds(3));
        var disposing = launcher.DisposeAsync().AsTask();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => attaching);
        runtime.PendingStart.SetResult();
        await disposing.WaitAsync(TimeSpan.FromSeconds(3));
        await launcher.DisposeAsync();
        Assert.Equal(1, runtime.Calls.Count(x => x == "mcp-start"));
        Assert.Equal(1, runtime.Calls.Count(x => x == "mcp-stop"));
        Assert.Equal(1, runtime.Calls.Count(x => x == "delete"));
        Assert.True(owned.BridgeStatus.StopAcknowledged);
    }

    [Fact]
    public async Task CancelledStopCannotReportStoppedOrDeletedUntilItsRetainedOwnerCompletes()
    {
        using var files = new Files();
        var runtime = new Runtime { PendingStop = new(TaskCreationOptions.RunContinuationsAsynchronously) };
        var launcher = files.Launcher(runtime);
        var owned = await launcher.CreateAsync(); await owned.ObserveBindingAsync();
        await owned.AttachMindBridgeAsync(files.Launch());
        using var caller = new CancellationTokenSource();
        var closing = owned.CloseAsync(caller.Token);
        await runtime.Stopping.Task.WaitAsync(TimeSpan.FromSeconds(3)); caller.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => closing);
        Assert.False(owned.BridgeStatus.StopAcknowledged); Assert.False(launcher.Status.Deleted);
        var disposal = launcher.DisposeAsync().AsTask();
        runtime.PendingStop.SetResult();
        await disposal.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.True(owned.BridgeStatus.StopAcknowledged); Assert.True(launcher.Status.Deleted);
        Assert.Equal(1, runtime.Calls.Count(x => x == "mcp-stop"));
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task NativeStartOrStopErrorsStaySanitizedAndNeverPreventOwnedSessionCleanup(bool stopError)
    {
        using var files = new Files();
        var runtime = new Runtime { FailStart = !stopError, FailStop = stopError };
        await using var launcher = files.Launcher(runtime);
        var owned = await launcher.CreateAsync(); await owned.ObserveBindingAsync();
        if (stopError) await owned.AttachMindBridgeAsync(files.Launch());
        else
        {
            var error = await Assert.ThrowsAsync<IOException>(() => owned.AttachMindBridgeAsync(files.Launch()));
            Assert.DoesNotContain("private-native", error.ToString(), StringComparison.Ordinal);
        }
        await owned.CloseAsync();
        Assert.True(launcher.Status.Deleted); Assert.True(owned.BridgeStatus.WasUncertain);
        Assert.Equal(!stopError, owned.BridgeStatus.StopAcknowledged);
    }

    [Fact]
    public async Task ExistingOwnedDescriptorIsNeverOverwrittenOrUsedToAdoptAConnection()
    {
        using var files = new Files(); var runtime = new Runtime();
        await using var launcher = files.Launcher(runtime);
        var owned = await launcher.CreateAsync(); await owned.ObserveBindingAsync();
        var descriptor = Path.Combine(runtime.State!, "mind-bridge.connection.json");
        await File.WriteAllTextAsync(descriptor, "owned synthetic collision sentinel");
        await Assert.ThrowsAsync<IOException>(() => owned.AttachMindBridgeAsync(files.Launch()));
        Assert.DoesNotContain("mcp-start", runtime.Calls);
        Assert.Equal("owned synthetic collision sentinel", await File.ReadAllTextAsync(descriptor));
        await Assert.ThrowsAsync<InvalidOperationException>(() => owned.AttachMindBridgeAsync(files.Launch("other-session")));
    }

    [Fact]
    public async Task LaunchFilesAreRevalidatedInsideTheOwnedOperationBeforeAnyMcpStart()
    {
        using var files = new Files(); var runtime = new Runtime();
        var launch = files.Launch();
        await using var launcher = files.Launcher(runtime);
        var owned = await launcher.CreateAsync(); await owned.ObserveBindingAsync();
        File.Delete(files.Host); // Only this test's dummy, never-executed file.
        await Assert.ThrowsAsync<IOException>(() => owned.AttachMindBridgeAsync(launch));
        Assert.DoesNotContain("mcp-start", runtime.Calls);
    }

    [Fact]
    public async Task DefaultCallerTokenStillHasAnOperationDeadlineAndLateCatalogueCannotGrantVerification()
    {
        using var files = new Files();
        var runtime = new Runtime { PendingCatalogue = new(TaskCreationOptions.RunContinuationsAsynchronously) };
        await using var launcher = files.Launcher(runtime, new() { OperationTimeout = TimeSpan.FromMilliseconds(500) });
        var owned = await launcher.CreateAsync(); await owned.ObserveBindingAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => owned.AttachMindBridgeAsync(files.Launch()).WaitAsync(TimeSpan.FromSeconds(3)));
        Assert.True(owned.BridgeStatus.WasUncertain);
        Assert.False(owned.BridgeStatus.CatalogueVerified);
        await owned.CloseAsync();
        runtime.PendingCatalogue.SetResult((true, Tools));
        Assert.False(owned.BridgeStatus.CatalogueVerified);
        Assert.True(launcher.Status.Deleted);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task SynchronouslyCancelledCompletedStartOrCatalogueCannotAdvanceOrPublishVerification(bool duringCatalogue)
    {
        using var files = new Files();
        using var caller = new CancellationTokenSource();
        var runtime = new Runtime { StartReturning = duringCatalogue ? null : caller.Cancel,
            CatalogueReturning = duringCatalogue ? caller.Cancel : null };
        await using var launcher = files.Launcher(runtime);
        var owned = await launcher.CreateAsync(); await owned.ObserveBindingAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => owned.AttachMindBridgeAsync(files.Launch(), caller.Token));
        Assert.Equal(duringCatalogue ? 1 : 0, runtime.Calls.Count(call => call == "mcp-read"));
        Assert.False(owned.BridgeStatus.CatalogueVerified);
        Assert.True(owned.BridgeStatus.StartAcknowledged);
        Assert.True(owned.BridgeStatus.WasUncertain);
        await Assert.ThrowsAsync<InvalidOperationException>(() => owned.AttachMindBridgeAsync(files.Launch()));
        await owned.CloseAsync();
        Assert.True(owned.BridgeStatus.StopAcknowledged);
        Assert.True(launcher.Status.Deleted);
        Assert.Equal(1, runtime.Calls.Count(call => call == "mcp-start"));
        Assert.Equal(1, runtime.Calls.Count(call => call == "mcp-stop"));
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task DeletedOrDisposedSessionCannotLaunchThePrivateBridge(bool dispose)
    {
        using var files = new Files(); var runtime = new Runtime();
        var launcher = files.Launcher(runtime);
        var owned = await launcher.CreateAsync(); await owned.ObserveBindingAsync();
        if (dispose) await launcher.DisposeAsync(); else await owned.CloseAsync();
        if (dispose) await Assert.ThrowsAsync<ObjectDisposedException>(() => owned.AttachMindBridgeAsync(files.Launch()));
        else await Assert.ThrowsAsync<InvalidOperationException>(() => owned.AttachMindBridgeAsync(files.Launch()));
        Assert.DoesNotContain("mcp-start", runtime.Calls);
        await launcher.DisposeAsync();
    }

    private sealed class Runtime : IEmptyCopilotRuntime
    {
        internal List<string> Calls { get; } = [];
        internal SessionConfig? SessionConfig;
        internal string? State;
        internal McpStdioServerConfig? Bridge;
        internal string? Catalogue;
        internal bool FailStart, FailStop;
        internal Action? StartReturning, CatalogueReturning;
        internal TaskCompletionSource? PendingStart, PendingStop;
        internal TaskCompletionSource<(bool Running, string[] Tools)>? PendingCatalogue;
        internal TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource Stopping { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task StartAsync(CancellationToken ct) { Calls.Add("start"); return Task.CompletedTask; }
        public Task<string> CreateAsync(SessionConfig config, CancellationToken ct)
        { Calls.Add("create"); SessionConfig = config; return Task.FromResult(config.SessionId!); }
        public Task<EmptyCopilotFacts> ReadAsync(string sessionId, CancellationToken ct)
        { Calls.Add("read"); return Task.FromResult(new EmptyCopilotFacts(null, null, null, null,
            sessionId, SessionConfig!.WorkingDirectory, null, "copilot-agent", null, null, 1, 1, false)); }
        public Task StartMindBridgeAsync(McpStdioServerConfig config, CancellationToken ct)
        { Assert.False(ct.CanBeCanceled); Calls.Add("mcp-start"); Bridge = config; Started.TrySetResult(); StartReturning?.Invoke();
            return FailStart ? Task.FromException(new IOException("private-native-start-secret")) : PendingStart?.Task ?? Task.CompletedTask; }
        public Task<(bool Running, string[] Tools)> ReadMindBridgeAsync(CancellationToken ct)
        { Calls.Add("mcp-read"); CatalogueReturning?.Invoke(); if (PendingCatalogue is not null) return PendingCatalogue.Task;
            var tools = Catalogue switch
            { "missing" => Tools[..3], "extra" => [.. Tools, "private-native-extra-tool"],
                "duplicate" => [.. Tools[..3], Tools[0]], _ => Tools };
            return Task.FromResult((Catalogue != "not-running", tools)); }
        public Task StopMindBridgeAsync(CancellationToken ct)
        { Assert.False(ct.CanBeCanceled); Calls.Add("mcp-stop"); Stopping.TrySetResult();
            return FailStop ? Task.FromException(new IOException("private-native-stop-secret")) : PendingStop?.Task ?? Task.CompletedTask; }
        public Task DetachAsync(CancellationToken ct) { Calls.Add("detach"); return Task.CompletedTask; }
        public Task DeleteAsync(string sessionId, CancellationToken ct) { Calls.Add("delete"); return Task.CompletedTask; }
        public Task StopAsync(CancellationToken ct) { Calls.Add("stop");
            PendingStart?.TrySetException(new IOException("synthetic shutdown")); PendingStop?.TrySetException(new IOException("synthetic shutdown"));
            return Task.CompletedTask; }
    }

    private sealed class Files : IDisposable
    {
        private readonly string temporaryRoot;
        internal string Root { get; }
        internal string Dotnet { get; }
        internal string Host { get; }
        internal Files()
        {
            var temp = Path.GetFullPath(Path.GetTempPath());
            var current = new DirectoryInfo(Path.GetPathRoot(temp)!);
            foreach (var segment in temp[Path.GetPathRoot(temp)!.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
            { current = new(Path.Combine(current.FullName, segment));
                if (current.LinkTarget is not null) current = (DirectoryInfo)current.ResolveLinkTarget(true)!; }
            temporaryRoot = current.FullName;
            Root = Path.Combine(temporaryRoot, "constellate-bridge-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Root);
            Dotnet = Path.Combine(Root, OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet");
            Host = Path.Combine(Root, "Constellate.Mind.Host.dll");
            File.WriteAllText(Dotnet, "synthetic file, never executed"); File.WriteAllText(Host, "synthetic file, never executed");
        }
        internal CopilotSdkEmptySessionLauncher Launcher(Runtime runtime, CopilotEmptySessionLimits? limits = null) => new(Root,
            options => { runtime.State = options.BaseDirectory; return runtime; }, limits);
        internal CopilotMindBridgeLaunch Launch(string? invalid = null) => new(
            invalid switch { "relative-command" => "dotnet", "other-command" => Host, "missing-command" => Path.Combine(Root, "missing", Path.GetFileName(Dotnet)), _ => Dotnet },
            invalid switch { "relative-host" => "Constellate.Mind.Host.dll", "other-host" => Dotnet, "missing-host" => Path.Combine(Root, "missing", "Constellate.Mind.Host.dll"), _ => Host },
            new Uri(invalid switch { "https" => "https://127.0.0.1:12345/mcp", "remote" => "http://192.0.2.1:12345/mcp",
                "dns" => "http://localhost:12345/mcp", "query" => "http://127.0.0.1:12345/mcp?x=1", "fragment" => "http://127.0.0.1:12345/mcp#x",
                "userinfo" => "http://user@127.0.0.1:12345/mcp", "wrong-route" => "http://127.0.0.1:12345/events", _ => "http://127.0.0.1:12345/mcp" }),
            invalid == "blank-grant" ? " " : "private-fixed-grant",
            invalid == "long-workspace" ? new('w', 257) : "private-workspace",
            invalid switch { "control-session" => "session\n", "other-session" => "another-constellate-registration", _ => "constellate-session-distinct-from-sdk" },
            invalid switch { "short-token" => "short", "space-token" => Secret + " ", "control-token" => Secret + '\0', _ => Secret });
        public void Dispose()
        {
            var root = Path.GetFullPath(Root);
            if (!root.StartsWith(temporaryRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar + "constellate-bridge-tests-", StringComparison.Ordinal))
                throw new IOException("Invalid synthetic cleanup root.");
            Directory.Delete(root, true);
        }
    }
}
