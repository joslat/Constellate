using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Store.Relate;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class StandardCliRunTests
{
    [Theory]
    [InlineData(StandardCliHarness.ClaudeCode)]
    [InlineData(StandardCliHarness.Codex)]
    public async Task LaunchHasOnlyExplicitReadAuthorityAndExistingLoginEnvironment(StandardCliHarness harness)
    {
        var launch = await PrepareAsync(harness, "fail");
        var start = launch.StartInfo(); var args = start.ArgumentList.ToArray();
        Assert.Equal(launch.WorkspaceDirectory, start.WorkingDirectory);
        Assert.False(start.UseShellExecute);
        Assert.True(start.RedirectStandardInput && start.RedirectStandardOutput && start.RedirectStandardError);
        Assert.False(args.Any(value => value.Contains(StandardCliProtocolTests.Binding().Token, StringComparison.Ordinal)), "bearer-in-argv");
        Assert.False(start.Environment.Keys.Any(name => name.StartsWith("OPENAI_API", StringComparison.OrdinalIgnoreCase) || name.StartsWith("ANTHROPIC", StringComparison.OrdinalIgnoreCase) || name.StartsWith("AZURE", StringComparison.OrdinalIgnoreCase)), "provider-override-inherited");
        Assert.DoesNotContain(args, value => value is "--bare" or "--ignore-rules" or "--full-auto" || value.Contains("skip-permissions", StringComparison.Ordinal));
        Assert.True(Directory.Exists(Path.Combine(launch.WorkspaceDirectory, ".git")));
        Assert.Empty(Directory.EnumerateFiles(launch.WorkspaceDirectory));
        var config = await File.ReadAllTextAsync(Path.Combine(launch.Directory, "connection.json"));
        Assert.False(config.Contains(StandardCliProtocolTests.Binding().Token, StringComparison.Ordinal), "bearer-in-config");
        Assert.False(launch.Prompt.Contains("Keep café", StringComparison.Ordinal));
        if (harness == StandardCliHarness.ClaudeCode)
        {
            Assert.Equal("Read decision qualification.rule using the constellate read_decision tool. Use no other tools. Report the received revision identifier.", launch.Prompt);
            Assert.Contains("sonnet", args); Assert.Contains("low", args); Assert.Contains("--restricted", args);
            var deny = Array.IndexOf(args, "--disallowedTools");
            Assert.True(deny >= 0);
            Assert.Equal(new[] { "mcp__constellate__list_decisions", "mcp__constellate__read_evidence", "mcp__constellate__propose_revision" }, args.Skip(deny + 1).Take(3));
        }
        else
        {
            Assert.Contains("gpt-6.1-sol", args); Assert.Contains("model_reasoning_effort=\"low\"", args);
            Assert.Contains("--ignore-user-config", args); Assert.Contains("read-only", args);
            Assert.Contains("mcp_servers.constellate.enabled_tools=[\"read_decision\"]", args);
            // Preserve the normal built-in provider/saved login; even a retry-only table overrides a reserved ID.
            Assert.DoesNotContain(args, value => value.StartsWith("model_provider", StringComparison.Ordinal) ||
                value.StartsWith("openai_base_url", StringComparison.Ordinal) || value.StartsWith("chatgpt_base_url", StringComparison.Ordinal));
            Assert.DoesNotContain(args, value => value is "--profile" or "--provider" or "--api-key" or "--base-url" or "--local" or "--oss");
            // Pinned here, not read from the product: a name added to the launch's list must be added here too, on purpose.
            Assert.All(start.Environment.Keys, name => Assert.Contains(name, new[] { "PATH", "SystemRoot", "WINDIR", "TEMP", "TMP", "TMPDIR",
                "USERPROFILE", "HOME", "USER", "LOGNAME", "APPDATA", "LOCALAPPDATA", "PROGRAMDATA", "CODEX_HOME", "DOTNET_ROOT", "DOTNET_ROOT_X64",
                StandardCliLaunch.ConnectionVariable, StandardCliLaunch.TokenVariable }, StringComparer.OrdinalIgnoreCase));
        }
        if (!OperatingSystem.IsWindows()) Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(launch.Directory));
    }

    [Fact]
    public async Task LaunchKeepsTheNamesMacOsNeedsToFindTheUsersSignIn()
    {
        // Claude Code on macOS finds its sign-in in the login Keychain by user name: without USER it reports "Not logged in".
        var launch = await PrepareAsync(StandardCliHarness.ClaudeCode, "fail");
        var start = launch.StartInfo();
        foreach (var name in new[] { "USER", "LOGNAME", "TMPDIR" })
            if (Environment.GetEnvironmentVariable(name) is { } value) Assert.Equal(value, start.Environment[name]);
        Assert.Contains("USER", StandardCliLaunch.OsEnvironmentNames);
        Assert.DoesNotContain(StandardCliLaunch.OsEnvironmentNames, name => name.Contains("KEY", StringComparison.OrdinalIgnoreCase) || name.Contains("TOKEN", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task LaunchKeepsWhereDotnetIsSoADotnetProgramTheSessionRunsStarts()
    {
        // With .NET in ~/.dotnet (dotnet-install.sh; GitHub's macOS and Linux runners) a .NET program finds it only through DOTNET_ROOT.
        var launch = await PrepareAsync(StandardCliHarness.ClaudeCode, "fail");
        var start = launch.StartInfo();
        foreach (var name in new[] { "DOTNET_ROOT", "DOTNET_ROOT_X64" })
        {
            Assert.Contains(name, StandardCliLaunch.OsEnvironmentNames);
            if (Environment.GetEnvironmentVariable(name) is { } value) Assert.Equal(value, start.Environment[name]);
        }
    }

    [Theory]
    [InlineData("qualification.rule")]
    [InlineData("qualification.\"café\"\\boundary")]
    public async Task CodexControllerHintContainsOnlyTheSerializedRequestedKey(string requestedKey)
    {
        var binding = StandardCliProtocolTests.Binding();
        var launch = await PrepareAsync(StandardCliHarness.Codex, "fail", binding: binding, decisionKey: requestedKey);
        var hint = Assert.Single(launch.Prompt.Split('\n'), line => line.StartsWith('{'));
        using var document = JsonDocument.Parse(hint);
        var property = Assert.Single(document.RootElement.EnumerateObject());
        Assert.Equal("key", property.Name);
        Assert.Equal(requestedKey, property.Value.GetString());
        Assert.False(new[] { binding.Token, binding.Grant, binding.Workspace, binding.Session, binding.Endpoint.AbsoluteUri,
            "Synthetic assumption", "revision:", "packet:" }.Any(value => launch.Prompt.Contains(value, StringComparison.Ordinal)), "controller-hint-sensitive-value");
    }

    [Theory]
    [InlineData("wait", StandardCliOutcome.Cancelled)]
    [InlineData("invalid", StandardCliOutcome.InvalidProtocol)]
    [InlineData("flood", StandardCliOutcome.CaptureLimit)]
    [InlineData("fail", StandardCliOutcome.NativeFailure)]
    public async Task OriginalChildIsJoinedAndPrivateCaptureRemainsBounded(string mode, StandardCliOutcome expected)
    {
        var launch = await PrepareAsync(StandardCliHarness.Codex, mode, TimeSpan.FromSeconds(3), 1024);
        await using var run = new OwnedStandardCliRun(launch);
        var starts = 0;
        var original = run.ExecuteAsync(_ => { Interlocked.Increment(ref starts); Assert.NotNull(run.ProcessId); return Task.CompletedTask; });
        Assert.Same(original, run.ExecuteAsync(_ => throw new InvalidOperationException("must-not-start-twice")));
        var result = await original.WaitAsync(TimeSpan.FromSeconds(20));
        Assert.Equal(expected, result.Outcome);
        Assert.True(result.ChildClosed && result.PipesDrained);
        Assert.True(result.CallOutcomeUncertain);
        Assert.Null(result.Observation);
        Assert.Equal(1, starts);
        Assert.Equal("not reported", result.DescendantCleanup);
        foreach (var file in new[] { "stdout.jsonl", "stderr.raw" })
        {
            var path = Path.Combine(launch.Directory, file);
            ClaudeSubagentHookFiles.RequireFile(path);
            Assert.InRange(new FileInfo(path).Length, 0, 1024);
        }
        await run.DisposeAsync(); await run.DisposeAsync();
        Assert.True(original.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task CancellationDuringObservedStartPreventsPromptAndJoinsOriginalClose()
    {
        var launch = await PrepareAsync(StandardCliHarness.Codex, "wait");
        var run = new OwnedStandardCliRun(launch);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var original = run.ExecuteAsync(async ct => { entered.SetResult(); await Task.Delay(Timeout.InfiniteTimeSpan, ct); });
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var close = run.DisposeAsync().AsTask();
        Assert.Same(close, run.DisposeAsync().AsTask());
        await close.WaitAsync(TimeSpan.FromSeconds(20));
        var result = await original;
        Assert.Equal(StandardCliOutcome.Cancelled, result.Outcome);
        Assert.True(result.ChildClosed && result.PipesDrained);
        Assert.Equal(0, result.StdoutBytes);
        Assert.Throws<ObjectDisposedException>(() => { _ = run.ExecuteAsync(_ => Task.CompletedTask); });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task NoncooperativeStartObservationIsBoundedButFinalCloseRetainsOriginalUntilRelease(bool synchronousEntry)
    {
        var launch = await PrepareAsync(StandardCliHarness.Codex, "wait", TimeSpan.FromMilliseconds(300));
        var run = new OwnedStandardCliRun(launch);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var synchronousRelease = new ManualResetEventSlim();
        var calls = 0;
        var original = run.ExecuteAsync(_ =>
        {
            Interlocked.Increment(ref calls); entered.SetResult();
            if (synchronousEntry) { synchronousRelease.Wait(); return Task.CompletedTask; }
            return release.Task; // Deliberately ignores cancellation; the test still owns and eventually releases it.
        });
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
            var result = await original.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal(StandardCliOutcome.CleanupUncertain, result.Outcome);
            Assert.True(result.ChildClosed && result.PipesDrained);
            Assert.True(result.CallOutcomeUncertain);
            var close = run.DisposeAsync().AsTask();
            Assert.Same(close, run.DisposeAsync().AsTask());
            Assert.False(close.IsCompleted);
            release.SetResult(); synchronousRelease.Set();
            await close.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal(1, calls);
            Assert.True(original.IsCompletedSuccessfully);
        }
        finally { release.TrySetResult(); synchronousRelease.Set(); await run.DisposeAsync(); }
    }

    [Fact]
    public async Task CancellationCallbackReenteringDisposeGetsThePublishedOriginalCloseTask()
    {
        var launch = await PrepareAsync(StandardCliHarness.Codex, "wait");
        var run = new OwnedStandardCliRun(launch);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task? reenteredClose = null; var callbacks = 0;
        var original = run.ExecuteAsync(async ct =>
        {
            using var registration = ct.Register(() => { Interlocked.Increment(ref callbacks); reenteredClose = run.DisposeAsync().AsTask(); });
            entered.SetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, ct);
        });
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
            var close = run.DisposeAsync().AsTask();
            await close.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Same(close, reenteredClose);
            Assert.Equal(1, callbacks);
            Assert.Equal(StandardCliOutcome.Cancelled, (await original).Outcome);
        }
        finally { await run.DisposeAsync(); }
    }

    [Theory]
    [InlineData(StandardCliHarness.ClaudeCode, "qualification.rule")]
    [InlineData(StandardCliHarness.Codex, "qualification.rule")]
    [InlineData(StandardCliHarness.Codex, "qualification.alternate")]
    public async Task SyntheticNativeEventsMatchOneActualBridgeHostPacketAndImmutableCanonicalPrefix(StandardCliHarness harness, string decisionKey)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60)); var ct = timeout.Token;
        await using var fixture = await RealFixture.StartAsync(harness, ct, decisionKey: decisionKey);
        var before = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items;
        Assert.DoesNotContain(before, item => item.Event.Session == "canonical-cli-session");
        var launch = await PrepareAsync(harness, "read", binding: fixture.Binding, decisionKey: decisionKey);
        Assert.False(new[] { fixture.Rule.Text, fixture.Rule.Id, fixture.Binding.Token }.Any(value => launch.Prompt.Contains(value, StringComparison.Ordinal)), "controller-hint-sensitive-value");
        await using var run = new OwnedStandardCliRun(launch);
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var bridge = StandardCliQualification.ObserveBridgeAsync(launch.Directory, finished.Task, ct);
        var result = await run.ExecuteAsync(async token =>
        {
            Assert.NotNull(run.ProcessId);
            using var child = Process.GetProcessById(run.ProcessId.Value);
            Assert.False(child.HasExited);
            await fixture.StartCliSessionAsync(token);
        }, ct);
        finished.SetResult();
        var observedBridge = await bridge;
        using var retainedBridge = observedBridge?.Process;
        Assert.NotNull(observedBridge);
        var shutdown = await StandardCliQualification.CloseBridgeAsync(observedBridge, launch.Directory);
        Assert.True(shutdown.IdentityMatched && shutdown.ExitObserved && shutdown.OwnedClosed, "owned-bridge-close-unconfirmed");
        Assert.Equal(0, shutdown.ExitCode);
        Assert.True(shutdown.DisposalAcknowledged);
        Assert.False(shutdown.StopRequested);
        Assert.Equal(StandardCliOutcome.Completed, result.Outcome);
        Assert.Equal(0, result.ExitCode);
        Assert.True(result.ChildClosed && result.PipesDrained);
        Assert.False(result.CallOutcomeUncertain);
        var observation = Assert.IsType<CliMindReadObservation>(result.Observation);
        Assert.NotEqual(fixture.Binding.Session, observation.NativeSession);
        var after = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items;
        var receipt = CliMindReadCorrelation.Require(observation, fixture.Binding, harness, decisionKey, fixture.Rule, before, after);
        Assert.Equal(before.Count + 2, after.Count);
        Assert.Equal(receipt, Assert.Single(after, item => item.Event.Kind == SceneKind.ToolReturned).Receipt);
        Assert.Equal(fixture.Rule.Text, observation.Packet.Includes.Single().Text);
        Assert.Equal("agent-inferred", observation.Packet.Includes.Single().Basis);
        Assert.Equal("not reported", result.DescendantCleanup); // CLI exit is not independent descendant proof.
    }

    private static Task<StandardCliLaunch> PrepareAsync(StandardCliHarness harness, string mode, TimeSpan? timeout = null,
        int limit = 1_048_576, StandardCliBinding? binding = null, string decisionKey = "qualification.rule") => StandardCliLaunch.PrepareAsync(new(harness, Dotnet(), Dotnet(),
            typeof(MindHost).Assembly.Location, Path.Combine(Checkout(), "tests", "Constellate.Recorder.Hooks.Tests", "obj", "standard-cli-private"),
            decisionKey, binding ?? StandardCliProtocolTests.Binding())
        {
            Timeout = timeout ?? TimeSpan.FromSeconds(25), CaptureByteLimit = limit,
            ExecutablePrefix = [typeof(SyntheticCliProgram).Assembly.Location, "--synthetic-cli", mode, harness == StandardCliHarness.ClaudeCode ? "claude" : "codex"]
        });

    internal static string Dotnet()
    {
        var configured = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH");
        if (configured is not null && Path.IsPathFullyQualified(configured) && File.Exists(configured)) return configured;
        foreach (var directory in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
        {
            var candidate = Path.Combine(directory, OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet");
            if (Path.IsPathFullyQualified(candidate) && File.Exists(candidate)) return candidate;
        }
        throw new InvalidOperationException("synthetic-dotnet-unavailable");
    }

    internal static string Checkout()
    {
        for (var path = new DirectoryInfo(AppContext.BaseDirectory); path is not null; path = path.Parent)
            if (File.Exists(Path.Combine(path.FullName, "Constellate.slnx"))) return path.FullName;
        throw new InvalidOperationException("synthetic-checkout-unavailable");
    }

    internal sealed class RealFixture(RelateProcess process, RelateMindStore store, MindHost host, StandardCliBinding binding,
        Revision rule, string token, HarnessId harness, string? observerToken = null) : IAsyncDisposable
    {
        public RelateMindStore Store { get; } = store;
        public StandardCliBinding Binding { get; } = binding;
        public Revision Rule { get; } = rule;

        public static async Task<RealFixture> StartAsync(StandardCliHarness cli, CancellationToken ct, string? storeDirectory = null, string decisionKey = "qualification.rule", bool coding = false, string? hostSetupRule = null, Evidence? hostSetupEvidence = null)
        {
            if (hostSetupRule is not null && (!coding || cli != StandardCliHarness.ClaudeCode) ||
                hostSetupEvidence is not null && (hostSetupRule is null || hostSetupEvidence.Check.Passed != false)) throw new InvalidDataException("synthetic-setup-scope-invalid");
            var root = Checkout();
            var binary = Environment.GetEnvironmentVariable("CONSTELLATE_RELATE_BINARY");
            for (var search = new DirectoryInfo(root); binary is null && search is not null; search = search.Parent)
            {
                var candidate = Path.Combine(search.FullName, "lab", "09-agentmemory-on-relate", OperatingSystem.IsWindows() ? "relate.exe" : "relate");
                if (File.Exists(candidate)) binary = candidate;
            }
            if (binary is null) throw new InvalidOperationException("synthetic-relate-unavailable");
            var harness = cli == StandardCliHarness.Codex ? HarnessId.Codex : HarnessId.ClaudeCode;
            var workspace = storeDirectory is null ? "synthetic-workspace" : "qualification:" + Guid.NewGuid().ToString("N");
            var session = storeDirectory is null ? "canonical-cli-session" : "cli:" + Guid.NewGuid().ToString("N");
            RelateProcess? process = null; RelateMindStore? store = null; MindHost? host = null;
            try
            {
                process = await RelateProcess.StartAsync(new(binary, storeDirectory ?? Path.Combine(root, "tests", "Constellate.Recorder.Hooks.Tests", "obj", "standard-cli-store", Guid.NewGuid().ToString("N"))), ct);
                store = await RelateMindStore.OpenAsync(process.Driver, new(workspace, Bootstrap:
                    new WorkspaceBootstrap("Synthetic CLI adapter fixture", [new("qualification", "Synthetic native protocol fixture")], [new(harness, harness.ToString())])), ct);
                var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
                var observer = coding ? Convert.ToHexString(RandomNumberGenerator.GetBytes(32)) : null;
                var registrations = new List<SourceRegistration> { new(token, "synthetic-cli-owner", session, harness, coding ? EventCapabilities.None : EventCapabilities.Lifecycle, true) };
                if (observer is not null) registrations.Add(new(observer, "synthetic-cli-observer", session, harness, EventCapabilities.Lifecycle | EventCapabilities.Files, false));
                Revision rule;
                if (hostSetupRule is not null)
                {
                    var setupToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
                    registrations.Add(new(setupToken, "synthetic-qualification-setup", "synthetic-setup", harness, EventCapabilities.Lifecycle |
                        (hostSetupEvidence is null ? EventCapabilities.None : EventCapabilities.Files | EventCapabilities.Checks), true));
                    host = await MindHost.StartAsync(store, new(workspace, registrations), ct);
                    using var handler = new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false };
                    using var setup = new HttpClient(handler) { BaseAddress = host.Address };
                    setup.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", setupToken);
                    using (var started = await setup.PostAsJsonAsync("events", new SceneEvent(0, "synthetic-setup-start", DateTimeOffset.UtcNow, workspace,
                        "synthetic-setup", harness, SceneKind.SessionStarted, Observed.Observed, JsonSerializer.SerializeToElement(new { role = "synthetic-qualification-setup", Task = new { id = "qualification" } })), SceneEventJson.Options, ct))
                        started.EnsureSuccessStatusCode();
                    using var proposed = await setup.PostAsJsonAsync("tools/propose_revision", new { key = decisionKey, text = hostSetupRule, evidence = Array.Empty<object>() }, SceneEventJson.Options, ct);
                    proposed.EnsureSuccessStatusCode();
                    rule = await proposed.Content.ReadFromJsonAsync<Revision>(SceneEventJson.Options, ct) ?? throw new InvalidDataException("synthetic-setup-unavailable");
                    if (rule.Text != hostSetupRule || rule.Basis != "agent-inferred" || rule.State != "proposed" || !rule.IsHead) throw new InvalidDataException("synthetic-setup-unavailable");
                    if (hostSetupEvidence is { } evidence)
                    {
                        using var issued = await setup.PostAsJsonAsync("tools/read_decision", new { key = decisionKey }, SceneEventJson.Options, ct);
                        issued.EnsureSuccessStatusCode();
                        var packet = await issued.Content.ReadFromJsonAsync<Packet>(SceneEventJson.Options, ct) ?? throw new InvalidDataException("synthetic-setup-unavailable");
                        if (packet.Includes.Count != 1 || packet.Includes[0].Id != rule.Id) throw new InvalidDataException("synthetic-setup-unavailable");
                        using var file = await setup.PostAsJsonAsync("events", new SceneEvent(0, "synthetic-setup-file", DateTimeOffset.UtcNow,
                            workspace, "synthetic-setup", harness, SceneKind.FileWritten, Observed.Observed,
                            JsonSerializer.SerializeToElement(new { Artifact = new { id = evidence.Artifact.Id, path = evidence.Artifact.Path, digest = evidence.Artifact.Digest } })), SceneEventJson.Options, ct);
                        file.EnsureSuccessStatusCode();
                        using var check = await setup.PostAsJsonAsync("checks", new
                        {
                            Check = new { id = evidence.Check.Id, passed = evidence.Check.Passed, at = evidence.Check.At, faultRow = evidence.Check.FaultRow,
                                boundary = evidence.Check.Boundary, rowCount = evidence.Check.RowCount, missing = evidence.Check.Missing },
                            Artifact = new { id = evidence.Artifact.Id }
                        }, SceneEventJson.Options, ct);
                        check.EnsureSuccessStatusCode();
                    }
                }
                else
                {
                    await store.RecordAsync(new(0, "synthetic-setup-start", DateTimeOffset.UtcNow, workspace, "synthetic-setup", harness,
                        SceneKind.SessionStarted, Observed.Observed, JsonSerializer.SerializeToElement(new { })),
                        new(workspace, "synthetic-setup", harness, "synthetic-fixture", Observed.Observed, EventCapabilities.Lifecycle), ct);
                    rule = await store.ProposeRevisionAsync(new(workspace, "synthetic-setup"), decisionKey,
                        "Synthetic assumption: keep café 🌟.\r\nFresh value " + Convert.ToHexString(RandomNumberGenerator.GetBytes(24)), [], ct);
                    host = await MindHost.StartAsync(store, new(workspace, registrations), ct);
                }
                return new(process, store, host, new(new(host.Address, "mcp"), workspace, session, "grant:" + Guid.NewGuid().ToString("N"), token), rule, token, harness, observer);
            }
            catch
            {
                try { if (host is not null) await host.DisposeAsync(); }
                finally { try { if (store is not null) await store.DisposeAsync(); } finally { if (process is not null) await process.DisposeAsync(); } }
                throw;
            }
        }

        public async Task StartCliSessionAsync(CancellationToken ct)
        {
            using var client = new HttpClient { BaseAddress = host.Address };
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var response = await client.PostAsJsonAsync("events", new SceneEvent(0, "observed-cli-start", DateTimeOffset.UtcNow, Binding.Workspace,
                Binding.Session, harness, SceneKind.SessionStarted, Observed.Observed, JsonSerializer.SerializeToElement(new { })), SceneEventJson.Options, ct);
            Assert.True(response.StatusCode == HttpStatusCode.OK, "observed-start-rejected");
        }

        public async Task<RecordedEvent> RecordCodingAsync(SceneEvent observation, CancellationToken ct)
        {
            using var client = new HttpClient { BaseAddress = host.Address };
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", observerToken ?? throw new InvalidOperationException());
            using var response = await client.PostAsJsonAsync("events", observation, SceneEventJson.Options, ct);
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<RecordedEvent>(SceneEventJson.Options, ct) ?? throw new InvalidDataException();
        }

        public async ValueTask DisposeAsync()
        { try { await host.DisposeAsync(); } finally { try { await Store.DisposeAsync(); } finally { await process.DisposeAsync(); } } }
    }
}
