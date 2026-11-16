using GitHub.Copilot;
using System.Text.Json;
using System.Security.Cryptography;
using Xunit;

// The pinned public SDK's inference interception and MCP-auth surfaces are experimental.
#pragma warning disable GHCP001

namespace Constellate.Recorder.Ahp.Tests;

[Collection("SDK environment")]
public sealed class CopilotSdkEmptySessionLauncherTests
{
    [Fact]
    public async Task CompletedObservationAfterSynchronousCallerCancellationCannotMintTheSharedBindingProof()
    {
        using var files = new PrivateFiles(); using var caller = new CancellationTokenSource();
        var runtime = new RuntimeDouble { Transform = facts => { caller.Cancel(); return facts; } };
        await using var launcher = new CopilotSdkEmptySessionLauncher(files.Root, _ => runtime);
        var owned = await launcher.CreateAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => owned.ObserveBindingAsync(caller.Token));
        Assert.False(launcher.Status.BindingVerified);
    }
    [Theory]
    [InlineData(false, false)] [InlineData(true, false)]
    [InlineData(false, true)] [InlineData(true, true)]
    public async Task DiagnosticsNeverMintABindingOrRelaxExtraEventRejection(bool extraStartup, bool absentMetadata)
    {
        using var files = new PrivateFiles();
        var runtime = new RuntimeDouble { Transform = facts => facts with
        {
            TotalEvents = extraStartup ? 2 : 1,
            MetadataReported = !absentMetadata,
            MetadataSessionId = absentMetadata ? null : facts.MetadataSessionId,
            MetadataWorkspace = absentMetadata ? null : facts.MetadataWorkspace,
            MetadataGitRoot = absentMetadata ? null : facts.MetadataGitRoot,
            Remote = absentMetadata ? null : facts.Remote
        } };
        await using var launcher = new CopilotSdkEmptySessionLauncher(files.Root, _ => runtime);
        var owned = await launcher.CreateAsync();
        var result = await owned.ObserveDiagnosticsAsync();
        Assert.Equal(extraStartup ? 2 : 1, result.TotalEvents);
        Assert.Equal(1, result.StartEvents);
        Assert.Equal(extraStartup ? 1 : 0, result.OtherEvents);
        Assert.Equal(!absentMetadata, result.MetadataReported);
        Assert.Equal(absentMetadata ? CopilotObservationCheck.NotReported : CopilotObservationCheck.Matches, result.MetadataSessionId);
        Assert.Equal(CopilotObservationCheck.Matches, result.StartSessionId);
        Assert.Equal(!extraStartup, result.StrictBindingAccepted);
        Assert.False(launcher.Status.BindingVerified);
        if (extraStartup) await Assert.ThrowsAsync<InvalidDataException>(() => owned.ObserveBindingAsync());
        else await owned.ObserveBindingAsync();
        Assert.Equal(!extraStartup, launcher.Status.BindingVerified);
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public async Task DiagnosticsAfterDeletionOrDisposalCannotReadSdkState(bool dispose)
    {
        using var files = new PrivateFiles();
        var runtime = new RuntimeDouble();
        var launcher = new CopilotSdkEmptySessionLauncher(files.Root, _ => runtime);
        var owned = await launcher.CreateAsync();
        if (dispose) await launcher.DisposeAsync(); else await owned.CloseAsync();
        if (dispose) await Assert.ThrowsAsync<ObjectDisposedException>(() => owned.ObserveDiagnosticsAsync());
        else await Assert.ThrowsAsync<InvalidOperationException>(() => owned.ObserveDiagnosticsAsync());
        Assert.DoesNotContain("read", runtime.Calls);
        await launcher.DisposeAsync();
    }

    [Fact]
    public async Task DiagnosticsHonorCallerCancellationWithoutSdkCompletionOrBindingAuthority()
    {
        using var files = new PrivateFiles();
        var runtime = new RuntimeDouble { PendingRead = new(TaskCreationOptions.RunContinuationsAsynchronously) };
        await using var launcher = new CopilotSdkEmptySessionLauncher(files.Root, _ => runtime);
        var owned = await launcher.CreateAsync();
        using var caller = new CancellationTokenSource();
        var reading = owned.ObserveDiagnosticsAsync(caller.Token);
        await runtime.ReadStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        caller.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => reading.WaitAsync(TimeSpan.FromSeconds(1)));
        Assert.False(launcher.Status.BindingVerified);
    }

    [Theory]
    [InlineData("repository")]
    [InlineData("template")]
    [InlineData("global-config")]
    public async Task AmbientGitOverridesCannotRedirectOrPopulateTheOwnedRepository(string variant)
    {
        using var files = new PrivateFiles();
        var decoyGit = Path.Combine(files.Root, "decoy-git");
        var decoyWorktree = Path.Combine(files.Root, "decoy-worktree");
        var template = Path.Combine(files.Root, "decoy-template");
        Directory.CreateDirectory(decoyGit); Directory.CreateDirectory(decoyWorktree); Directory.CreateDirectory(template);
        await File.WriteAllTextAsync(Path.Combine(decoyGit, "sentinel"), "untouched owned decoy");
        await File.WriteAllTextAsync(Path.Combine(template, "ambient-template-marker"), "never import ambient files");
        var config = Path.Combine(files.Root, "decoy-global-config");
        await File.WriteAllTextAsync(config, "[init]\n templateDir = \"" + template.Replace('\\', '/') + "\"\n");
        var before = DirectorySnapshot(decoyGit);
        var overrides = new Dictionary<string, string?>
        {
            ["GIT_DIR"] = variant == "repository" ? decoyGit : null,
            ["GIT_WORK_TREE"] = variant == "repository" ? decoyWorktree : null,
            ["GIT_TEMPLATE_DIR"] = variant is "repository" or "template" ? template : null,
            ["GIT_CONFIG_GLOBAL"] = config, ["GIT_CONFIG_NOSYSTEM"] = "1"
        };
        using (new ProcessEnvironment(overrides))
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            var sandbox = await CopilotSdkSandbox.CreateAsync(files.Root, deadline.Token);
            Assert.True(Directory.Exists(Path.Combine(sandbox.Workspace, ".git")));
            Assert.True(File.Exists(Path.Combine(sandbox.Workspace, ".git", "HEAD")));
            Assert.False(File.Exists(Path.Combine(sandbox.Workspace, ".git", "ambient-template-marker")));
        }
        Assert.Equal(before, DirectorySnapshot(decoyGit));
        Assert.Empty(Directory.EnumerateFileSystemEntries(decoyWorktree));
    }

    [Fact]
    public async Task TimedOutSdkShutdownCannotClaimSuccessThroughACompetingCleanupThatLostOwnership()
    {
        var ownerTaken = false;
        var cleanup = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = new List<string>();
        Task ForceStop()
        {
            calls.Add("force"); entered.TrySetResult();
            if (ownerTaken) return Task.CompletedTask; // Pinned SDK: the first cleanup took its connection.
            ownerTaken = true; return cleanup.Task;
        }
        Task Dispose()
        {
            calls.Add("dispose"); entered.TrySetResult();
            if (ownerTaken) return Task.CompletedTask;
            ownerTaken = true; return cleanup.Task;
        }
        var shutdown = new OwnedSdkShutdown(ForceStop, Dispose);
        using var caller = new CancellationTokenSource();
        var waiting = shutdown.WaitAsync(caller.Token);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(1));
        caller.Cancel();
        try { await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting.WaitAsync(TimeSpan.FromSeconds(1))); }
        finally { cleanup.TrySetResult(); }
        await shutdown.WaitAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(1));
        Assert.Equal(["force", "dispose"], calls);
    }

    [Fact]
    public async Task AllSdkShutdownWaitersAwaitTheSameOwningCleanupBeforeNormalDisposal()
    {
        var cleanup = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = new List<string>();
        var shutdown = new OwnedSdkShutdown(() => { calls.Add("force"); return cleanup.Task; },
            () => { calls.Add("dispose"); return Task.CompletedTask; });
        var first = shutdown.WaitAsync(CancellationToken.None);
        var second = shutdown.WaitAsync(CancellationToken.None);
        Assert.Equal(["force"], calls);
        Assert.False(first.IsCompleted);
        Assert.False(second.IsCompleted);
        cleanup.SetResult();
        await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(1));
        Assert.Equal(["force", "dispose"], calls);
    }

    private static string[] DirectorySnapshot(string directory) => Directory.GetFiles(directory, "*", SearchOption.AllDirectories)
        .Order(StringComparer.Ordinal).Select(path => Path.GetRelativePath(directory, path) + ":" + Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)))).ToArray();

    private sealed class ProcessEnvironment : IDisposable
    {
        private readonly Dictionary<string, string?> original;
        internal ProcessEnvironment(Dictionary<string, string?> values)
        {
            original = values.ToDictionary(pair => pair.Key, pair => Environment.GetEnvironmentVariable(pair.Key));
            foreach (var pair in values) Environment.SetEnvironmentVariable(pair.Key, pair.Value);
        }
        public void Dispose() { foreach (var pair in original) Environment.SetEnvironmentVariable(pair.Key, pair.Value); }
    }
    [Fact]
    public async Task OwnsOneFreshGitWorkspaceAndStateAndCreatesOnlyAnExplicitlyEmptySession()
    {
        using var files = new PrivateFiles();
        var runtime = new RuntimeDouble();
        CopilotClientOptions? options = null;
        await using var launcher = new CopilotSdkEmptySessionLauncher(files.Root, value => { options = value; return runtime; });
        var owned = await launcher.CreateAsync();
        Assert.NotNull(options);
        Assert.Equal(CopilotClientMode.Empty, options.Mode);
        Assert.False(options.UseLoggedInUser);
        Assert.IsType<StdioRuntimeConnection>(options.Connection);
        Assert.NotEqual(files.Root, options.BaseDirectory);
        Assert.True(Directory.Exists(options.BaseDirectory));
        Assert.NotEqual(options.BaseDirectory, options.WorkingDirectory);
        Assert.True(File.Exists(Path.Combine(options.WorkingDirectory!, ".git", "HEAD")));
        Assert.Empty(Directory.EnumerateFiles(options.BaseDirectory!));
        var config = Assert.IsType<SessionConfig>(runtime.Config);
        Assert.True(Guid.TryParseExact(config.SessionId, "D", out _));
        Assert.Equal(options.WorkingDirectory, config.WorkingDirectory);
        Assert.Equal(options.BaseDirectory, config.ConfigDirectory);
        Assert.Empty(config.AvailableTools!);
        Assert.Empty(config.Tools!);
        Assert.Empty(config.McpServers!);
        Assert.Empty(config.PluginDirectories!);
        Assert.False(config.EnableConfigDiscovery);
        Assert.True(config.SkipCustomInstructions);
        Assert.False(config.EnableSkills);
        Assert.False(config.EnableFileHooks);
        Assert.False(config.EnableHostGitOperations);
        Assert.False(config.EnableSessionStore);
        Assert.False(config.Memory!.Enabled);
        Assert.False(config.InfiniteSessions!.Enabled);
        Assert.Null(config.Model);
        Assert.Null(config.Provider);
        Assert.Null(config.Hooks);
        Assert.Null(config.OnUserInputRequest);
        Assert.Null(config.OnMcpAuthRequest);
        Assert.NotNull(config.OnPermissionRequest);
        var denial = await config.OnPermissionRequest(null!, null!);
        Assert.IsType<GitHub.Copilot.Rpc.PermissionDecisionUserNotAvailable>(denial);
        Assert.IsType<DenyCopilotInference>(options.RequestHandler);
        var noInference = new InferenceProbe();
        await Assert.ThrowsAsync<IOException>(noInference.HttpAsync);
        await Assert.ThrowsAsync<IOException>(noInference.WebSocketAsync);
        Assert.False(options.Environment!.ContainsKey("GITHUB_TOKEN"));
        Assert.False(options.Environment.ContainsKey("COPILOT_CLI_PATH"));
        Assert.Equal("true", options.Environment["COPILOT_TELEMETRY_DISABLED"]);
        var binding = await owned.ObserveBindingAsync();
        Assert.Equal(config.SessionId, binding.SessionId);
        Assert.Equal(config.WorkingDirectory, binding.WorkingDirectory);
        Assert.Equal("GitHub Copilot", binding.Harness);
        Assert.Null(binding.ModelProvider);
        Assert.DoesNotContain(binding.SessionId, binding.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(binding.WorkingDirectory, binding.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain(binding.SessionId, owned.ToString(), StringComparison.Ordinal);
        await Assert.ThrowsAsync<InvalidOperationException>(() => launcher.CreateAsync());
        await owned.CloseAsync();
        Assert.Equal(["start", "create", "read", "detach", "delete"], runtime.Calls);
        Assert.Equal(config.SessionId, Assert.Single(runtime.Deleted));
        Assert.True(launcher.Status.Acknowledged);
        Assert.True(launcher.Status.BindingVerified);
        Assert.True(launcher.Status.Deleted);
    }

    [Theory]
    [InlineData("metadata-id")]
    [InlineData("metadata-workspace")]
    [InlineData("metadata-git-root")]
    [InlineData("remote")]
    [InlineData("start-id")]
    [InlineData("start-workspace")]
    [InlineData("start-git-root")]
    [InlineData("producer")]
    [InlineData("already-in-use")]
    [InlineData("nonempty")]
    public async Task ConflictingOrUnreportedScopeAndNonemptyHistoryCannotBecomeABindingButAcknowledgedOwnerCanClose(string mismatch)
    {
        using var files = new PrivateFiles();
        var runtime = new RuntimeDouble { Mismatch = mismatch };
        await using var launcher = new CopilotSdkEmptySessionLauncher(files.Root, _ => runtime);
        var owned = await launcher.CreateAsync();
        await Assert.ThrowsAsync<InvalidDataException>(() => owned.ObserveBindingAsync());
        Assert.False(launcher.Status.BindingVerified);
        await owned.CloseAsync();
        Assert.Equal(runtime.Config!.SessionId, Assert.Single(runtime.Deleted));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RejectedOrMismatchedAcknowledgementNeverGrantsReadOrDeleteAuthority(bool differentId)
    {
        using var files = new PrivateFiles();
        var runtime = new RuntimeDouble { DifferentId = differentId, Reject = !differentId };
        var launcher = new CopilotSdkEmptySessionLauncher(files.Root, _ => runtime);
        var error = await Assert.ThrowsAsync<IOException>(() => launcher.CreateAsync());
        Assert.DoesNotContain("private-native-error", error.ToString(), StringComparison.Ordinal);
        await launcher.DisposeAsync();
        Assert.False(launcher.Status.Acknowledged);
        Assert.Empty(runtime.Deleted);
        Assert.DoesNotContain("read", runtime.Calls);
        Assert.DoesNotContain("detach", runtime.Calls);
        Assert.Equal(1, runtime.Calls.Count(x => x == "stop"));
    }

    [Fact]
    public async Task DisposalCancelsTheWaitAndClosesOnlyItsLateMatchingAcknowledgement()
    {
        using var files = new PrivateFiles();
        var runtime = new RuntimeDouble { PendingCreate = new(TaskCreationOptions.RunContinuationsAsynchronously) };
        var launcher = new CopilotSdkEmptySessionLauncher(files.Root, _ => runtime);
        var creating = launcher.CreateAsync();
        await runtime.CreateStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var disposing = launcher.DisposeAsync().AsTask();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => creating.WaitAsync(TimeSpan.FromSeconds(1)));
        runtime.PendingCreate.SetResult(runtime.Config!.SessionId!);
        await disposing.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(launcher.Status.Acknowledged);
        Assert.True(launcher.Status.Deleted);
        Assert.Single(runtime.Deleted);
        Assert.Equal(1, runtime.Calls.Count(x => x == "stop"));
        await launcher.DisposeAsync();
        Assert.Single(runtime.Deleted);
    }

    [Fact]
    public async Task AnUnacknowledgedCancelledWaitRemainsUncertainWithoutAdoptionOrDeletion()
    {
        using var files = new PrivateFiles();
        var runtime = new RuntimeDouble { PendingCreate = new(TaskCreationOptions.RunContinuationsAsynchronously) };
        var launcher = new CopilotSdkEmptySessionLauncher(files.Root, _ => runtime, new()
        { CreationTimeout = TimeSpan.FromSeconds(5), OperationTimeout = TimeSpan.FromSeconds(2), ShutdownTimeout = TimeSpan.FromMilliseconds(75) });
        using var caller = new CancellationTokenSource();
        var creating = launcher.CreateAsync(caller.Token);
        await runtime.CreateStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        caller.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => creating);
        await Assert.ThrowsAsync<InvalidOperationException>(() => launcher.CreateAsync());
        await launcher.DisposeAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(2));
        Assert.True(launcher.Status.WasUncertain);
        Assert.False(launcher.Status.Acknowledged);
        Assert.False(launcher.Status.Deleted);
        Assert.Empty(runtime.Deleted);
    }

    [Fact]
    public async Task ConcurrentCloseAndDisposalAreIdempotentAndDeleteOnlyTheCreatedSession()
    {
        using var files = new PrivateFiles();
        var runtime = new RuntimeDouble { PendingDelete = new(TaskCreationOptions.RunContinuationsAsynchronously) };
        var launcher = new CopilotSdkEmptySessionLauncher(files.Root, _ => runtime);
        var owned = await launcher.CreateAsync();
        var closing = owned.CloseAsync();
        await runtime.DeleteStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var otherClose = owned.CloseAsync();
        var disposal = launcher.DisposeAsync().AsTask();
        runtime.PendingDelete.SetResult();
        await Task.WhenAll(closing, otherClose, disposal, launcher.DisposeAsync().AsTask());
        Assert.Single(runtime.Deleted);
        Assert.Equal(1, runtime.Calls.Count(x => x == "detach"));
        Assert.Equal(1, runtime.Calls.Count(x => x == "stop"));
    }

    [Fact]
    public void PublicFacadeHasNoPromptResumeToolAuthOrCallerChosenSessionApi()
    {
        Assert.Empty(typeof(OwnedCopilotSdkEmptySession).GetConstructors());
        foreach (var type in new[] { typeof(CopilotSdkEmptySessionLauncher), typeof(OwnedCopilotSdkEmptySession) })
            Assert.DoesNotContain(type.GetMethods(), method => new[] { "SendAsync", "SendAndWaitAsync", "ResumeAsync", "DeleteAsync", "AuthenticateAsync" }.Contains(method.Name));
    }

    [Theory]
    [InlineData("valid")]
    [InlineData("provider")]
    [InlineData("extra-user")]
    [InlineData("unknown")]
    [InlineData("duplicate-start")]
    [InlineData("empty")]
    [InlineData("missing-metadata")]
    public void RealSdkDtoMappingRequiresOneStartAndPreservesObservedScopeWithoutReadingTurnText(string variant)
    {
        var metadata = new SessionMetadata { SessionId = "synthetic-session", Context = new()
        { WorkingDirectory = "synthetic-workspace", GitRoot = "synthetic-git-root" } };
        var startJson = """{"type":"session.start","id":"00000000-0000-0000-0000-000000000001","timestamp":"2026-11-16T10:00:00Z","data":{"sessionId":"synthetic-session","producer":"copilot-agent","copilotVersion":"1.0.109","startTime":"2026-11-16T10:00:00Z","version":1,"context":{"cwd":"synthetic-workspace","gitRoot":"synthetic-git-root"}}}""";
        if (variant == "provider") startJson = startJson.Replace("\"producer\":", "\"providerId\":\"reported-model-provider\",\"producer\":", StringComparison.Ordinal);
        var start = SessionEvent.FromJson(startJson);
        Assert.IsType<SessionStartEvent>(start);
        List<SessionEvent> events = variant == "empty" ? [] : [start!];
        if (variant == "extra-user") events.Add(SessionEvent.FromJson("""{"type":"user.message","id":"00000000-0000-0000-0000-000000000002","timestamp":"2026-11-16T10:00:00Z","data":{"content":"synthetic text must not enter facts"}}""")!);
        if (variant == "unknown") events.Add(SessionEvent.FromJson("""{"type":"future.unknown","id":"00000000-0000-0000-0000-000000000002","timestamp":"2026-11-16T10:00:00Z","data":{}}""")!);
        if (variant == "duplicate-start") events.Add(start!);
        var facts = SdkEmptyCopilotRuntime.FromReported(variant == "missing-metadata" ? null : metadata, events);
        Assert.Equal(variant is "valid" or "provider" or "missing-metadata", facts.Empty);
        if (variant is "valid" or "provider")
        {
            Assert.Equal("synthetic-session", facts.MetadataSessionId);
            Assert.Equal("synthetic-session", facts.StartSessionId);
            Assert.Equal("synthetic-workspace", facts.StartWorkspace);
            Assert.Equal("synthetic-git-root", facts.StartGitRoot);
            Assert.Equal("copilot-agent", facts.Producer);
            Assert.Equal(variant == "provider" ? "reported-model-provider" : null, facts.ModelProvider);
        }
        if (variant == "missing-metadata") Assert.Null(facts.MetadataSessionId);
        Assert.DoesNotContain("synthetic text", JsonSerializer.Serialize(facts), StringComparison.Ordinal);
    }

    private sealed class RuntimeDouble : IEmptyCopilotRuntime
    {
        public List<string> Calls { get; } = [];
        public List<string> Deleted { get; } = [];
        public SessionConfig? Config { get; private set; }
        public string? Mismatch { get; init; }
        public bool DifferentId { get; init; }
        public bool Reject { get; init; }
        public TaskCompletionSource<string>? PendingCreate { get; init; }
        public TaskCompletionSource? PendingDelete { get; init; }
        public TaskCompletionSource<EmptyCopilotFacts>? PendingRead { get; init; }
        public Func<EmptyCopilotFacts, EmptyCopilotFacts>? Transform { get; init; }
        public TaskCompletionSource CreateStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource DeleteStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource ReadStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task StartAsync(CancellationToken ct) { Calls.Add("start"); return Task.CompletedTask; }
        public Task<string> CreateAsync(SessionConfig config, CancellationToken ct)
        {
            Calls.Add("create"); Config = config; CreateStarted.SetResult();
            if (PendingCreate is not null) return PendingCreate.Task;
            if (Reject) throw new IOException("private-native-error");
            return Task.FromResult(DifferentId ? "another-session" : config.SessionId!);
        }
        public Task<EmptyCopilotFacts> ReadAsync(string sessionId, CancellationToken ct)
        {
            Calls.Add("read"); ReadStarted.TrySetResult();
            if (PendingRead is not null) return PendingRead.Task;
            var facts = new EmptyCopilotFacts(
                Mismatch == "metadata-id" ? "another-session" : sessionId,
                Mismatch == "metadata-workspace" ? null : Config!.WorkingDirectory,
                Mismatch == "metadata-git-root" ? "another-root" : Config!.WorkingDirectory,
                Mismatch == "remote", Mismatch == "start-id" ? "another-session" : sessionId,
                Mismatch == "start-workspace" ? null : Config!.WorkingDirectory,
                Mismatch == "start-git-root" ? "another-root" : Config!.WorkingDirectory,
                Mismatch == "producer" ? null : "copilot-agent", null,
                Mismatch == "already-in-use", Mismatch == "nonempty" ? 2 : 1, 1, true);
            return Task.FromResult(Transform?.Invoke(facts) ?? facts);
        }
        public Task DetachAsync(CancellationToken ct) { Calls.Add("detach"); return Task.CompletedTask; }
        public Task DeleteAsync(string sessionId, CancellationToken ct)
        { Calls.Add("delete"); Deleted.Add(sessionId); DeleteStarted.SetResult(); return PendingDelete?.Task ?? Task.CompletedTask; }
        public Task StopAsync(CancellationToken ct)
        { Calls.Add("stop"); PendingCreate?.TrySetException(new IOException("Synthetic owned runtime stopped."));
            PendingRead?.TrySetException(new IOException("Synthetic owned runtime stopped.")); return Task.CompletedTask; }
        public Task StartMindBridgeAsync(McpStdioServerConfig config, CancellationToken ct) => throw new NotSupportedException();
        public Task<(bool Running, string[] Tools)> ReadMindBridgeAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task StopMindBridgeAsync(CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class InferenceProbe : DenyCopilotInference
    {
        public Task<HttpResponseMessage> HttpAsync() => SendRequestAsync(new(HttpMethod.Post, "https://example.invalid"), null!);
        public Task<CopilotWebSocketHandler> WebSocketAsync() => OpenWebSocketAsync(null!);
    }

    private sealed class PrivateFiles : IDisposable
    {
        private static string PhysicalTempRoot()
        {
            var path = Path.GetFullPath(Path.GetTempPath());
            var current = new DirectoryInfo(Path.GetPathRoot(path)!);
            foreach (var segment in path[Path.GetPathRoot(path)!.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
            {
                current = new DirectoryInfo(Path.Combine(current.FullName, segment));
                if (current.LinkTarget is not null) current = (DirectoryInfo)current.ResolveLinkTarget(returnFinalTarget: true)!;
            }
            return current.FullName;
        }
        private readonly string temporaryRoot = PhysicalTempRoot();
        public string Root { get; }
        public PrivateFiles() { Root = Path.Combine(temporaryRoot, "constellate-sdk-empty-tests-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(Root); }
        public void Dispose()
        {
            var root = Path.GetFullPath(Root);
            var prefix = temporaryRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar + "constellate-sdk-empty-tests-";
            if (!root.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) throw new IOException("Invalid test cleanup root.");
            Directory.Delete(root, recursive: true);
        }
    }
}

[CollectionDefinition("SDK environment", DisableParallelization = true)]
public sealed class SdkEnvironmentCollection;
