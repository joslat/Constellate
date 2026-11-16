using Constellate.Contracts;
using GitHub.Copilot;
using System.Text.Json;
using Xunit;

#pragma warning disable GHCP001 // Inspect only the pinned public inference-denial configuration.

namespace Constellate.Recorder.Ahp.Tests;

[Collection("SDK environment")]
public sealed class CopilotCodingRunTests
{
    [Theory]
    [InlineData("assistant.turn_start")] [InlineData("assistant.turn_end")]
    [InlineData("tool.execution_start")] [InlineData("tool.execution_complete")]
    public void PinnedDtoAcceptsExplicitNullDataWithoutAClientOrRuntime(string type)
    {
        var value = NullData(type);
        Assert.True(value switch
        {
            AssistantTurnStartEvent start => start.Data is null,
            AssistantTurnEndEvent end => end.Data is null,
            ToolExecutionStartEvent start => start.Data is null,
            ToolExecutionCompleteEvent end => end.Data is null,
            _ => false
        });
    }

    [Theory]
    [InlineData("assistant.turn_start")] [InlineData("assistant.turn_end")]
    [InlineData("tool.execution_start")] [InlineData("tool.execution_complete")]
    public async Task NullDataAtTheEarlyEventBoundaryKeepsOnlyKnownScalarsAndMissingCorrelation(string type)
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime();
        await using var run = Run(files, runtime); await run.CreateAsync();
        Assert.Null(Record.Exception(() => runtime.Contexts[0].Emit(NullData(type))));
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        await using var events = run.ReadObservationsAsync(deadline.Token).GetAsyncEnumerator();
        for (var index = 0; index < 5; index++) Assert.True(await events.MoveNextAsync());
        Assert.Equal(type, events.Current.Kind); Assert.Equal(CodingRole.Importer, events.Current.Role);
        Assert.Null(events.Current.TurnId); Assert.Null(events.Current.ToolCallId);
        Assert.Null(events.Current.ToolName); Assert.Null(events.Current.McpServerName); Assert.Null(events.Current.McpToolName);
        Assert.NotNull(events.Current.Id); Assert.NotNull(events.Current.At);
    }

    private static SessionEvent NullData(string type) => SessionEvent.FromJson(JsonSerializer.Serialize(new
    { type, id = "00000000-0000-0000-0000-000000000009", timestamp = "2026-11-16T10:00:00Z", data = (object?)null }))!;

    [Fact]
    public async Task FourFreshAcknowledgedRolesShareOnlyOneOwnedWorkspaceAndRuntime()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime();
        await using var run = Run(files, runtime);
        var contexts = await run.CreateAsync();
        Assert.Equal(Enum.GetValues<CodingRole>(), contexts.Select(context => context.Role));
        Assert.Equal(4, contexts.Select(context => context.Binding.SessionId).Distinct().Count());
        Assert.Single(contexts.Select(context => context.Binding.WorkingDirectory).Distinct());
        Assert.True(Directory.Exists(Path.Combine(contexts[0].Binding.WorkingDirectory, ".git")));
        Assert.All(contexts, context => Assert.True(context.Status.BindingVerified));
        Assert.All(contexts, context => Assert.False(context.Status.Prepared));
        Assert.Equal(1, runtime.Starts);
        await Assert.ThrowsAsync<InvalidOperationException>(() => run.CreateAsync());
        await run.DisposeAsync();
        Assert.Equal(1, runtime.Stops);
        Assert.Equal(4, runtime.Contexts.Sum(context => context.Deleted));
        Assert.All(runtime.Contexts, context => Assert.Equal(0, context.BorrowedRuntimeStops));
    }

    [Theory]
    [InlineData("client-auth")] [InlineData("session-auth")] [InlineData("metadata-missing")]
    [InlineData("missing-mind")] [InlineData("extra-offered")] [InlineData("wrong-server")]
    [InlineData("ambiguous-name")] [InlineData("update-failed")]
    public async Task AuthenticationOrNativeOfferFailureCannotPrepareSourceCapability(string failure)
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime { Failure = failure };
        await using var run = Run(files, runtime);
        var context = (await run.CreateAsync())[0];
        await Assert.ThrowsAsync<IOException>(() => context.PrepareMindAsync(Launch(files)));
        Assert.False(context.Status.Prepared); Assert.False(context.Status.InferenceEnabled);
        await Assert.ThrowsAsync<InvalidOperationException>(() => context.PrepareMindAsync(Launch(files)));
    }

    [Theory]
    [InlineData("client-auth", CodingReadinessStage.ClientAuthentication)]
    [InlineData("session-auth", CodingReadinessStage.SessionAuthentication)]
    [InlineData("bridge-start", CodingReadinessStage.BridgeAttachment)]
    [InlineData("metadata-missing", CodingReadinessStage.InitialMetadata)]
    [InlineData("metadata-error", CodingReadinessStage.InitialMetadata)]
    [InlineData("missing-mind", CodingReadinessStage.InitialMetadata)]
    [InlineData("wrong-server", CodingReadinessStage.InitialMetadata)]
    [InlineData("update-failed", CodingReadinessStage.OfferUpdate)]
    [InlineData("extra-offered", CodingReadinessStage.FinalMetadata)]
    public async Task SafeDiagnosticsRetainTheLastEnteredReadinessStageAfterFailureAndDisposal(string failure, CodingReadinessStage stage)
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime { Failure = failure };
        var run = Run(files, runtime); var context = (await run.CreateAsync())[0];
        await Assert.ThrowsAsync<IOException>(() => context.PrepareMindAsync(Launch(files)));
        await run.DisposeAsync();
        var diagnostic = context.Diagnostics;
        Assert.Equal(stage, diagnostic.Stage); Assert.Equal(CodingReadinessOutcome.Failed, diagnostic.Outcome);
        Assert.True(diagnostic.Lifetime.Acknowledged); Assert.True(diagnostic.Lifetime.Deleted);
        Assert.True(diagnostic.Lifetime.LocalAttachmentDisposed); Assert.False(context.Status.Prepared);
        Assert.Equal(stage >= CodingReadinessStage.BridgeAttachment, diagnostic.Bridge.Attempted);
        Assert.False(context.Status.InferenceEnabled);
    }

    [Fact]
    public async Task SafeDiagnosticsDistinguishAbsentMetadataFromReportedIncompleteAndExtraSets()
    {
        using var files = new CodingTestFiles();
        foreach (var failure in new[] { "metadata-missing", "metadata-empty", "missing-mind", "extra-offered" })
        {
            await using var run = Run(files, new Runtime { Failure = failure });
            var context = (await run.CreateAsync())[0];
            await Assert.ThrowsAsync<IOException>(() => context.PrepareMindAsync(Launch(files)));
            var diagnostic = context.Diagnostics;
            Assert.Equal(failure != "metadata-missing", diagnostic.InitialMetadata.Reported);
            Assert.Equal(failure switch { "metadata-missing" => (int?)null, "metadata-empty" => 0, "missing-mind" => 5, _ => 6 }, diagnostic.InitialMetadata.Count);
            if (failure == "missing-mind")
            { Assert.Equal(3, diagnostic.InitialMetadata.MindIdentities); Assert.Equal(2, diagnostic.InitialMetadata.SourceIdentities); }
            if (failure == "extra-offered")
            { Assert.Equal(7, diagnostic.FinalMetadata.Count); Assert.False(diagnostic.FinalMetadata.ExactApprovedSet); }
        }
    }

    [Fact]
    public void SafeDiagnosticsNameTheSixRowRequirementForFiveValidDistinctKnownNames()
    {
        var tools = MindBridgeProtocol.Tools.Select((name, index) => new CodingToolMetadata("native:" + index, null,
            MindBridgeProtocol.ServerName, name)).Concat(CodingToolOffer.SourceNames.Select(name =>
                new CodingToolMetadata(name, null, null, null))).ToArray();
        var five = tools.Skip(1).ToArray();
        Assert.Equal(5, five.Select(tool => tool.Name).Distinct(StringComparer.Ordinal).Count());
        var diagnostic = CodingToolOffer.Describe(five);
        Assert.Equal(5, diagnostic.KnownRows); Assert.False(diagnostic.ExactApprovedSet);
        var reported = JsonSerializer.SerializeToElement(diagnostic);
        Assert.True(reported.TryGetProperty("SixUniqueValidKnownModelNames", out var sixNames));
        Assert.False(sixNames.GetBoolean());
        Assert.False(reported.TryGetProperty("UniqueKnownModelNames", out _));
        Assert.True(JsonSerializer.SerializeToElement(CodingToolOffer.Describe(tools))
            .GetProperty("SixUniqueValidKnownModelNames").GetBoolean());
    }

    [Fact]
    public async Task SafeDiagnosticsCannotPrepareAnUnattemptedContextAndRetainSuccessfulHistoryAfterDisposal()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime(); var run = Run(files, runtime);
        var contexts = await run.CreateAsync(); var context = contexts[0];
        Assert.Equal(CodingReadinessStage.NotStarted, context.Diagnostics.Stage);
        Assert.Equal(CodingReadinessOutcome.NotStarted, context.Diagnostics.Outcome);
        Assert.Null(context.Diagnostics.InitialMetadata.Count); Assert.False(context.Status.Prepared);
        await context.PrepareMindAsync(Launch(files)); await run.DisposeAsync();
        var diagnostic = context.Diagnostics;
        Assert.Equal(CodingReadinessStage.Complete, diagnostic.Stage); Assert.Equal(CodingReadinessOutcome.Succeeded, diagnostic.Outcome);
        Assert.True(diagnostic.InitialMetadata.ExactApprovedSet); Assert.True(diagnostic.FinalMetadata.ExactApprovedSet);
        Assert.Equal((4, 2, 6), (diagnostic.FinalMetadata.MindIdentities, diagnostic.FinalMetadata.SourceIdentities, diagnostic.FinalMetadata.KnownRows));
        Assert.True(diagnostic.Bridge.StartAcknowledged); Assert.True(diagnostic.Bridge.CatalogueVerified); Assert.True(diagnostic.Bridge.StopAcknowledged);
        Assert.True(diagnostic.Lifetime.Deleted); Assert.False(context.Status.Prepared); Assert.False(context.Status.InferenceEnabled);
        Assert.Equal(CodingReadinessStage.NotStarted, contexts[1].Diagnostics.Stage);
    }

    [Fact]
    public async Task SafeDiagnosticsDoNotEquateRuntimeShutdownWithOwnedDeletionOrDescriptorRemoval()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime { Failure = "delete-importer" }; var run = Run(files, runtime);
        var context = (await run.CreateAsync())[0]; await context.PrepareMindAsync(Launch(files));
        var descriptor = runtime.Contexts[0].Descriptor!; await run.DisposeAsync();
        Assert.True(run.Status.ShutdownReturned); Assert.False(context.Diagnostics.Lifetime.Deleted);
        Assert.True(context.Diagnostics.Lifetime.LocalAttachmentDisposed); Assert.True(context.Diagnostics.Lifetime.WasUncertain);
        Assert.True(context.Diagnostics.Bridge.StopAcknowledged); Assert.True(File.Exists(descriptor));
        Assert.False(context.Status.Prepared);
    }

    [Fact]
    public async Task SafeDiagnosticsSerializeOnlyFixedScalarsEvenWhenNativeMetadataContainsSecretStrings()
    {
        using var files = new CodingTestFiles(); var run = Run(files, new Runtime { Failure = "malicious-metadata" });
        var context = (await run.CreateAsync())[0];
        await Assert.ThrowsAsync<IOException>(() => context.PrepareMindAsync(Launch(files))); await run.DisposeAsync();
        var diagnostic = context.Diagnostics; var json = JsonSerializer.Serialize(diagnostic);
        Assert.DoesNotContain("private-secret", json, StringComparison.Ordinal); Assert.DoesNotContain(files.Root, json, StringComparison.Ordinal);
        Assert.DoesNotContain("private-secret", diagnostic.ToString(), StringComparison.Ordinal);
        void Scalars(JsonElement element)
        {
            if (element.ValueKind == JsonValueKind.Object) foreach (var property in element.EnumerateObject()) Scalars(property.Value);
            else if (element.ValueKind == JsonValueKind.String)
                Assert.Contains(element.GetString(), Enum.GetNames<CodingReadinessStage>().Concat(Enum.GetNames<CodingReadinessOutcome>()));
            else Assert.Contains(element.ValueKind, new[] { JsonValueKind.True, JsonValueKind.False, JsonValueKind.Number, JsonValueKind.Null });
        }
        Scalars(JsonSerializer.SerializeToElement(diagnostic));
    }

    [Fact]
    public async Task NativeModelFacingNamesAreUsedWithoutGuessingPrefixesAndNoSendSurfaceExists()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime();
        await using var run = Run(files, runtime);
        var context = (await run.CreateAsync())[0];
        var ready = await context.PrepareMindAsync(Launch(files));
        Assert.True(ready.Prepared); Assert.True(ready.AuthenticationVerified); Assert.True(ready.OfferVerified);
        Assert.False(ready.InferenceEnabled);
        Assert.Equal(["native:0", "native:1", "native:2", "native:3", "read_source", "write_source"], runtime.Contexts[0].Offered!);
        foreach (var type in new[] { typeof(CopilotCodingRun), typeof(OwnedCodingContext), typeof(OwnedCopilotSdkEmptySession) })
            Assert.DoesNotContain(type.GetMethods(), method => method.Name.Contains("Send", StringComparison.Ordinal) || method.Name.Contains("Login", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ForeignHandleCannotPrepareAContextInAnotherRun()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime();
        await using var first = Run(files, runtime); await using var second = Run(files, new Runtime());
        var context = (await first.CreateAsync())[0]; await second.CreateAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() => second.PrepareAsync(context, Launch(files), default));
    }

    [Fact]
    public async Task ProductionOptionsKeepInferenceDeniedAndExplicitExistingLoginWithoutCredentialInputs()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime(); CopilotClientOptions? captured = null;
        await using var run = new CopilotCodingRun(files.Root, Sink, options => { captured = options; return runtime; });
        await run.CreateAsync();
        Assert.NotNull(captured); Assert.True(captured.UseLoggedInUser); Assert.Equal(CopilotClientMode.Empty, captured.Mode);
        Assert.IsAssignableFrom<DenyCopilotInference>(captured.RequestHandler);
        Assert.Null(captured.GitHubToken);
        Assert.DoesNotContain(captured.Environment!, entry => entry.Key.Contains("TOKEN", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task EarlyNativeEventsAreBoundedAndAvailableWithoutPromptOrTranscriptContent()
    {
        using var files = new CodingTestFiles(); await using var run = Run(files, new Runtime());
        await run.CreateAsync(); using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        await using var events = run.ReadObservationsAsync(deadline.Token).GetAsyncEnumerator();
        foreach (var role in Enum.GetValues<CodingRole>())
        {
            Assert.True(await events.MoveNextAsync()); Assert.Equal(role, events.Current.Role);
            Assert.Equal("session.start", events.Current.Kind); Assert.NotNull(events.Current.Id); Assert.NotNull(events.Current.At);
            Assert.DoesNotContain("synthetic", events.Current.ToString(), StringComparison.Ordinal);
        }
        var message = CopilotCodingRun.ControllerInstruction("application-generated instruction", "opaque-turn");
        Assert.Equal(MessageSource.System, message.Source); Assert.Equal("opaque-turn", message.ClientTurnId);
    }

    [Fact]
    public async Task EventOverflowRefusesTheRunRatherThanSilentlyAuthorizingAnUnrecordedContext()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime();
        await using var run = new CopilotCodingRun(files.Root, Sink, _ => runtime, new() { EventQueueCapacity = 3 });
        await Assert.ThrowsAsync<IOException>(() => run.CreateAsync());
        Assert.True(run.Status.ObservationOverflowed); Assert.False(run.Status.Created);
        await run.DisposeAsync(); Assert.Equal(4, runtime.Contexts.Sum(context => context.Deleted));
    }

    [Theory]
    [InlineData("create-id")] [InlineData("proof-control")]
    public async Task PartialCreationCleansOnlyMatchingAcknowledgementsAndNeverRetriesOrAdopts(string failure)
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime { Failure = failure };
        await using var run = Run(files, runtime);
        await Assert.ThrowsAsync<IOException>(() => run.CreateAsync());
        await run.DisposeAsync();
        Assert.Equal(2, runtime.Contexts.Count); Assert.Equal(failure == "create-id" ? 1 : 2, runtime.Contexts.Sum(context => context.Deleted));
        Assert.Equal(1, runtime.Stops); Assert.True(run.Status.WasUncertain);
    }

    [Fact]
    public async Task DisposalRetainsTheOriginalLateCreateAndClosesOnlyThatMatchingOwnedId()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime { Failure = "pending-control" };
        var run = Run(files, runtime); var creating = run.CreateAsync();
        await runtime.Blocked.Task.WaitAsync(TimeSpan.FromSeconds(3));
        var disposing = run.DisposeAsync().AsTask();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => creating);
        runtime.PendingCreate!.SetResult(runtime.Contexts[1].Config!.SessionId!);
        await disposing.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.Equal(2, runtime.Contexts.Sum(context => context.Deleted)); Assert.Equal(1, runtime.Stops);
    }

    [Theory]
    [InlineData("client")] [InlineData("session")] [InlineData("initial")]
    [InlineData("update")] [InlineData("final")]
    public async Task CompletedAuthOrMetadataTasksCannotMintReadinessAfterSynchronousCancellation(string phase)
    {
        using var files = new CodingTestFiles(); using var caller = new CancellationTokenSource();
        var runtime = new Runtime { Returning = observed => { if (observed == phase) caller.Cancel(); } };
        await using var run = Run(files, runtime); var context = (await run.CreateAsync())[0];
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => context.PrepareMindAsync(Launch(files), caller.Token));
        Assert.False(context.Status.Prepared);
        Assert.Equal(CodingReadinessOutcome.Cancelled, context.Diagnostics.Outcome);
        await run.DisposeAsync(); Assert.Equal(CodingReadinessOutcome.Cancelled, context.Diagnostics.Outcome);
        Assert.False(context.Status.Prepared);
    }

    private static CopilotCodingRun Run(CodingTestFiles files, Runtime runtime) => new(files.Root, Sink, _ => runtime);
    private static Task<RecordedEvent> Sink(CodingFileObservation value, CancellationToken ct) => Task.FromResult(CodingSourceWorkspaceTests.Receipt(value));
    private static CopilotMindBridgeLaunch Launch(CodingTestFiles files)
    {
        var dotnet = Path.Combine(files.Root, OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet");
        var host = Path.Combine(files.Root, "Constellate.Mind.Host.dll");
        File.WriteAllText(dotnet, "synthetic never executed"); File.WriteAllText(host, "synthetic never executed");
        return new(dotnet, host, new("http://127.0.0.1:12345/mcp"), "grant", "workspace", "registered-session", "synthetic-private-bearer");
    }
    private sealed class Runtime : ICodingRunRuntime
    {
        internal int Starts, Stops;
        internal string? Failure;
        internal Action<string>? Returning;
        internal TaskCompletionSource<string>? PendingCreate;
        internal TaskCompletionSource Blocked { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal List<Context> Contexts { get; } = [];
        public Task StartAsync(CancellationToken ct) { Starts++; return Task.CompletedTask; }
        public ICodingContextRuntime Context(CodingRole role, Action<SessionEvent> onEvent, Func<string, CodingSourceTools> sourceTools)
        { var context = new Context(this, role, onEvent, sourceTools); Contexts.Add(context); return context; }
        public Task<bool> ClientAuthenticatedAsync(CancellationToken ct)
        { Returning?.Invoke("client"); return Task.FromResult(Failure != "client-auth"); }
        public Task StopAsync(CancellationToken ct) { Stops++; return Task.CompletedTask; }
    }
    private sealed class Context(Runtime parent, CodingRole role, Action<SessionEvent> onEvent, Func<string, CodingSourceTools> sourceTools) : ICodingContextRuntime
    {
        private SessionConfig? config;
        internal SessionConfig? Config => config;
        internal int Deleted, BorrowedRuntimeStops;
        internal string[]? Offered;
        internal string? Descriptor;
        internal void Emit(SessionEvent value) => onEvent(value);
        public Task StartAsync(CancellationToken ct) => Task.CompletedTask;
        public Task<string> CreateAsync(SessionConfig value, CancellationToken ct)
        {
            config = value; value.OnEvent = onEvent; value.Tools = [.. sourceTools(value.SessionId!).Definitions];
            value.OnEvent(SessionEvent.FromJson("""{"type":"session.start","id":"00000000-0000-0000-0000-000000000001","timestamp":"2026-11-16T10:00:00Z","data":{"sessionId":"synthetic","producer":"copilot-agent","version":1,"copilotVersion":"1.0.109","startTime":"2026-11-16T10:00:00Z"}}""")!);
            if (role == CodingRole.Control && parent.Failure == "pending-control")
            { parent.PendingCreate = new(TaskCreationOptions.RunContinuationsAsynchronously); parent.Blocked.TrySetResult(); return parent.PendingCreate.Task; }
            if (role == CodingRole.Control && parent.Failure == "create-id") return Task.FromResult("not-the-requested-id");
            return Task.FromResult(value.SessionId!);
        }
        public Task<EmptyCopilotFacts> ReadAsync(string sessionId, CancellationToken ct) => Task.FromResult(new EmptyCopilotFacts(
            null, null, null, null, sessionId, config!.WorkingDirectory, null,
            parent.Failure == "proof-control" && role == CodingRole.Control ? "wrong-producer" : "copilot-agent", null, null, 1, 1, false));
        public Task DetachAsync(CancellationToken ct) => Task.CompletedTask;
        public Task DeleteAsync(string sessionId, CancellationToken ct)
        { Assert.Equal(config!.SessionId, sessionId);
            if (role == CodingRole.Importer && parent.Failure == "delete-importer") return Task.FromException(new IOException("private-secret-native-delete-error"));
            Deleted++; return Task.CompletedTask; }
        public Task StopAsync(CancellationToken ct) { BorrowedRuntimeStops++; throw new InvalidOperationException("A borrowed session cannot stop its runtime."); }
        public Task StartMindBridgeAsync(McpStdioServerConfig value, CancellationToken ct)
        { Descriptor = value.Args![3]; return parent.Failure == "bridge-start"
            ? Task.FromException(new IOException("private-secret-native-bridge-error")) : Task.CompletedTask; }
        public Task<(bool Running, string[] Tools)> ReadMindBridgeAsync(CancellationToken ct) => Task.FromResult((true, MindBridgeProtocol.Tools));
        public Task StopMindBridgeAsync(CancellationToken ct) => Task.CompletedTask;
        public Task<bool> SessionAuthenticatedAsync(CancellationToken ct)
        { parent.Returning?.Invoke("session"); return Task.FromResult(parent.Failure != "session-auth"); }
        public Task<IReadOnlyList<CodingToolMetadata>?> ReadToolsAsync(CancellationToken ct)
        {
            parent.Returning?.Invoke(Offered is null ? "initial" : "final");
            if (parent.Failure == "metadata-error") return Task.FromException<IReadOnlyList<CodingToolMetadata>?>(new IOException("private-secret-native-metadata-error"));
            if (parent.Failure == "metadata-missing") return Task.FromResult<IReadOnlyList<CodingToolMetadata>?>(null);
            if (parent.Failure == "metadata-empty") return Task.FromResult<IReadOnlyList<CodingToolMetadata>?>([]);
            var tools = MindBridgeProtocol.Tools.Select((name, index) => new CodingToolMetadata(parent.Failure == "malicious-metadata" ? "private-secret-token-prompt-path" : "native:" + index, "reported-alias:" + index,
                parent.Failure == "wrong-server" ? "wrong" : MindBridgeProtocol.ServerName, name)).ToList();
            tools.AddRange(CodingToolOffer.SourceNames.Select(name => new CodingToolMetadata(name, null, null, null)));
            if (parent.Failure == "missing-mind") tools.RemoveAt(0);
            if (parent.Failure == "ambiguous-name") tools[0] = tools[0] with { Name = "read_source" };
            if (Offered is not null && parent.Failure == "extra-offered") tools.Add(new("shell", null, null, null));
            return Task.FromResult<IReadOnlyList<CodingToolMetadata>?>(tools);
        }
        public Task<bool> SetOfferAsync(IReadOnlyList<string> names, CancellationToken ct)
        { parent.Returning?.Invoke("update"); Offered = names.ToArray(); return Task.FromResult(parent.Failure != "update-failed"); }
    }
}
