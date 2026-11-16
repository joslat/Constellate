using Constellate.Contracts;
using GitHub.Copilot;
using System.Text.Json;
using Xunit;

#pragma warning disable GHCP001 // Inspect only the pinned public inference-denial configuration.

namespace Constellate.Recorder.Ahp.Tests;

[Collection("SDK environment")]
public sealed partial class CopilotCodingRunTests
{
    [Fact]
    public async Task SourceQualifiedDiscoveryStartsEmptyThenNarrowsReportedNamesWithoutAliasesOrBuiltins()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime { EnforceFilter = true };
        await using var run = Run(files, runtime); var context = (await CreateRecordingAsync(run, files))[0];
        Assert.All(runtime.Contexts, value => Assert.Empty(value.Config!.AvailableTools!));
        await context.PrepareMindAsync(Launch(files));
        var native = runtime.Contexts[0]; Assert.Equal(2, native.Offers.Count);
        Assert.Equal(["mcp:*", "custom:read_source", "custom:write_source"], native.Offers[0]);
        Assert.Equal(["mcp:native_0", "mcp:native_1", "mcp:native_2", "mcp:native_3", "custom:read_source", "custom:write_source"], native.Offers[1]);
        Assert.Equal(["bridge", "discovery", "initial", "update", "final"], native.PreparationCalls);
        Assert.DoesNotContain(native.Offers.SelectMany(names => names), name => name.StartsWith("builtin:", StringComparison.Ordinal));
        Assert.True(context.Status.Prepared); Assert.False(context.Status.InferenceEnabled);
    }

    [Theory]
    [InlineData("initial-extra")] [InlineData("missing-mind")] [InlineData("wrong-server")]
    [InlineData("duplicate-identity")] [InlineData("ambiguous-name")] [InlineData("invalid-name")]
    [InlineData("wildcard-name")] [InlineData("unicode-name")]
    [InlineData("alias-only")] [InlineData("source-shadow")] [InlineData("metadata-missing")]
    [InlineData("metadata-empty")]
    public async Task SourceQualifiedDiscoveryRejectsEveryIncompleteAmbiguousOrInvalidInitialSet(string failure)
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime { EnforceFilter = true, Failure = failure };
        await using var run = Run(files, runtime); var context = (await CreateRecordingAsync(run, files))[0];
        await Assert.ThrowsAsync<IOException>(() => context.PrepareMindAsync(Launch(files)));
        Assert.Single(runtime.Contexts[0].Offers); Assert.False(context.Status.Prepared);
        Assert.False(context.Status.InferenceEnabled); Assert.Equal(CodingReadinessStage.InitialMetadata, context.Diagnostics.Stage);
        await Assert.ThrowsAsync<InvalidOperationException>(() => context.PrepareMindAsync(Launch(files)));
    }

    [Fact]
    public async Task SourceQualifiedDiscoveryCannotLeaveUnexpectedFinalToolsOrChangedReportedNamesPrepared()
    {
        using var files = new CodingTestFiles();
        foreach (var failure in new[] { "final-extra", "final-missing", "final-wrong-server", "final-duplicate", "final-name-change", "final-invalid-name" })
        {
            var runtime = new Runtime { EnforceFilter = true, Failure = failure };
            await using var run = Run(files, runtime); var context = (await CreateRecordingAsync(run, files))[0];
            await Assert.ThrowsAsync<IOException>(() => context.PrepareMindAsync(Launch(files)));
            Assert.Equal(2, runtime.Contexts[0].Offers.Count); Assert.Equal(CodingReadinessStage.FinalMetadata, context.Diagnostics.Stage);
            Assert.False(context.Status.Prepared); Assert.False(context.Status.InferenceEnabled);
            await Assert.ThrowsAsync<InvalidOperationException>(() => context.PrepareMindAsync(Launch(files)));
        }
    }

    [Theory]
    [InlineData("client-auth")] [InlineData("session-auth")] [InlineData("bridge-start")]
    public async Task SourceQualifiedDiscoveryCannotBeginBeforeAuthenticationAndFixedBridgeVerification(string failure)
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime { EnforceFilter = true, Failure = failure };
        await using var run = Run(files, runtime); var context = (await CreateRecordingAsync(run, files))[0];
        await Assert.ThrowsAsync<IOException>(() => context.PrepareMindAsync(Launch(files)));
        Assert.Empty(runtime.Contexts[0].Offers); Assert.False(context.Status.Prepared);
    }

    [Fact]
    public async Task SourceQualifiedDiscoveryDisposalCannotPublishReadinessAfterACompletedDiscoveryUpdate()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime { EnforceFilter = true };
        var run = Run(files, runtime); var context = (await CreateRecordingAsync(run, files))[0]; Task? disposing = null;
        runtime.Returning = phase => { if (phase == "discovery") disposing = run.DisposeAsync().AsTask(); };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => context.PrepareMindAsync(Launch(files)));
        await disposing!.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.Equal(["bridge", "discovery"], runtime.Contexts[0].PreparationCalls);
        Assert.False(context.Status.Prepared); Assert.True(context.Diagnostics.Lifetime.Deleted); Assert.Equal(1, runtime.Stops);
    }

    [Fact]
    public async Task SourceQualifiedDiscoveryUpdateFailureCannotReadMetadataOrRetry()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime { EnforceFilter = true, Failure = "discovery-failed" };
        await using var run = Run(files, runtime); var context = (await CreateRecordingAsync(run, files))[0];
        await Assert.ThrowsAsync<IOException>(() => context.PrepareMindAsync(Launch(files)));
        Assert.Single(runtime.Contexts[0].Offers); Assert.Equal(["bridge", "discovery"], runtime.Contexts[0].PreparationCalls);
        Assert.Equal("DiscoveryOfferUpdate", context.Diagnostics.Stage.ToString()); Assert.False(context.Status.Prepared);
        await Assert.ThrowsAsync<InvalidOperationException>(() => context.PrepareMindAsync(Launch(files)));
    }

    [Theory]
    [InlineData("discovery")] [InlineData("initial")] [InlineData("update")] [InlineData("final")]
    public async Task SourceQualifiedDiscoveryCancellationCannotAdvanceOrPublishReadiness(string phase)
    {
        using var files = new CodingTestFiles(); using var caller = new CancellationTokenSource();
        var runtime = new Runtime { EnforceFilter = true, Returning = current => { if (current == phase) caller.Cancel(); } };
        await using var run = Run(files, runtime); var context = (await CreateRecordingAsync(run, files))[0];
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => context.PrepareMindAsync(Launch(files), caller.Token));
        var calls = runtime.Contexts[0].PreparationCalls; Assert.Equal(phase, calls.Last());
        Assert.Contains("discovery", calls); Assert.False(context.Status.Prepared);
        Assert.Equal(CodingReadinessOutcome.Cancelled, context.Diagnostics.Outcome);
    }

    [Fact]
    public async Task SourceQualifiedDiscoveryOverflowCannotNarrowOrPrepare()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime { EnforceFilter = true };
        runtime.Returning = phase =>
        {
            if (phase == "discovery")
                for (var i = 0; i < 5; i++) runtime.Contexts[0].Emit(NullData("assistant.turn_start"));
        };
        await using var run = new CopilotCodingRun(files.Root, Sink, _ => runtime, new() { EventQueueCapacity = 4 });
        var contexts = await run.CreateAsync(); var context = contexts[0];
        var sink = new EventSink(files) { PendingRaw = new(TaskCreationOptions.RunContinuationsAsynchronously) };
        await run.StartRecordingAsync(RecordingBindings(files, contexts), sink.Record);
        runtime.Contexts[0].Emit(NullData("assistant.turn_start")); await sink.RawEntered.Task.WaitAsync(TimeSpan.FromSeconds(3));
        try
        {
            await Assert.ThrowsAsync<IOException>(() => context.PrepareMindAsync(Launch(files)));
            Assert.Single(runtime.Contexts[0].Offers); Assert.Equal(["bridge", "discovery"], runtime.Contexts[0].PreparationCalls);
            Assert.True(run.Status.ObservationOverflowed); Assert.True(run.RecordingStatus.Unavailable); Assert.False(context.Status.Prepared);
        }
        finally { sink.PendingRaw.TrySetResult(EventReceipt(sink.Items.Last())); }
    }

    [Fact]
    public async Task SourceQualifiedDiscoveryKeepsReadAndWriteCallbacksUnavailableUntilFinalProof()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime { EnforceFilter = true };
        var probes = new List<Task>();
        runtime.Returning = phase =>
        {
            if (phase is "discovery" or "initial" or "update" or "final")
            {
                var native = runtime.Contexts[0];
                probes.Add(Assert.ThrowsAsync<InvalidOperationException>(() => native.Source!.ReadAsync(CodingSourceFile.ImportBatch,
                    new() { SessionId = native.Config!.SessionId!, ToolName = "read_source", ToolCallId = "read-before-proof" }, default)));
                probes.Add(Assert.ThrowsAsync<InvalidOperationException>(() => native.Source!.WriteAsync(CodingSourceFile.ImportBatch, "not written",
                    new() { SessionId = native.Config!.SessionId!, ToolName = "write_source", ToolCallId = "write-before-proof" }, default)));
            }
        };
        await using var run = Run(files, runtime); var context = (await CreateRecordingAsync(run, files))[0];
        await context.PrepareMindAsync(Launch(files)); await Task.WhenAll(probes);
        Assert.Equal(8, probes.Count); Assert.False(File.Exists(Path.Combine(context.Binding.WorkingDirectory, "ImportBatch.cs")));
        Assert.True(context.Status.Prepared);
    }

    [Fact]
    public async Task SharedSdkStateRootSupportsExactIdDeletionWhileFourPrivateDescriptorsStaySeparate()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime { EnforceFilter = true, EmulateSessionPersistence = true };
        await using var run = new CopilotCodingRun(files.Root, Sink, options => { runtime.BaseDirectory = options.BaseDirectory; return runtime; });
        var contexts = await CreateRecordingAsync(run, files);
        Assert.All(runtime.Contexts, native => Assert.Equal(runtime.BaseDirectory, native.Config!.ConfigDirectory));
        Assert.Equal(4, runtime.Contexts.Select(native => native.Config!.SessionId).Distinct().Count());
        foreach (var context in contexts) await context.PrepareMindAsync(Launch(files, context.Role == CodingRole.Importer ? "" : context.Role.ToString()));
        var descriptors = runtime.Contexts.Select(native => native.Descriptor!).ToArray();
        Assert.Equal(4, descriptors.Select(Path.GetDirectoryName).Distinct().Count());
        Assert.All(descriptors, path => { Assert.True(File.Exists(path)); Assert.NotEqual(runtime.BaseDirectory, Path.GetDirectoryName(path)); });
        Assert.Equal(4, Directory.GetDirectories(Path.Combine(runtime.BaseDirectory!, "session-state")).Length);
        await run.DisposeAsync();
        Assert.All(contexts, context => Assert.True(context.Diagnostics.Lifetime.Deleted));
        Assert.All(descriptors, path => Assert.False(File.Exists(path))); Assert.Equal(1, runtime.Stops);
    }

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
        var context = (await CreateRecordingAsync(run, files))[0];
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
        var run = Run(files, runtime); var context = (await CreateRecordingAsync(run, files))[0];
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
            var context = (await CreateRecordingAsync(run, files))[0];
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
        var tools = MindBridgeProtocol.Tools.Select((name, index) => new CodingToolMetadata("native_" + index, null,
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
        var contexts = await CreateRecordingAsync(run, files); var context = contexts[0];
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
        var context = (await CreateRecordingAsync(run, files))[0]; await context.PrepareMindAsync(Launch(files));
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
        var context = (await CreateRecordingAsync(run, files))[0];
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
        var context = (await CreateRecordingAsync(run, files))[0];
        var ready = await context.PrepareMindAsync(Launch(files));
        Assert.True(ready.Prepared); Assert.True(ready.AuthenticationVerified); Assert.True(ready.OfferVerified);
        Assert.False(ready.InferenceEnabled);
        Assert.Equal(["mcp:native_0", "mcp:native_1", "mcp:native_2", "mcp:native_3", "custom:read_source", "custom:write_source"], runtime.Contexts[0].Offered!);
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
        Assert.IsType<CodingHttpInferenceGate>(captured.RequestHandler);
        Assert.Null(captured.GitHubToken);
        Assert.DoesNotContain(captured.Environment!, entry => entry.Key.Contains("TOKEN", StringComparison.OrdinalIgnoreCase));
        Assert.Empty(captured.BuiltinPluginDirectories!);
        Assert.All(runtime.Contexts, context =>
        {
            var config = context.Config!;
            Assert.Empty(config.CustomAgents!); Assert.Empty(config.AgentDirectories!); Assert.Empty(config.PluginDirectories!);
            Assert.Empty(config.SkillDirectories!); Assert.Empty(config.IncludedBuiltinSkills!); Assert.Empty(config.HookDirectories!);
            Assert.Empty(config.InstructionDirectories!); Assert.Empty(config.AdditionalDirectories!); Assert.Empty(config.AvailableTools!);
            Assert.False(config.EnableConfigDiscovery); Assert.False(config.EnableSkills); Assert.False(config.EnableFileHooks);
            Assert.NotEqual(false, config.CustomAgentsLocalOnly); // The pinned Empty-mode default is true when null.
            Assert.Null(config.Hooks);
        });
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
        await using var run = Run(files, runtime); var context = (await CreateRecordingAsync(run, files))[0];
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => context.PrepareMindAsync(Launch(files), caller.Token));
        Assert.False(context.Status.Prepared);
        Assert.Equal(CodingReadinessOutcome.Cancelled, context.Diagnostics.Outcome);
        await run.DisposeAsync(); Assert.Equal(CodingReadinessOutcome.Cancelled, context.Diagnostics.Outcome);
        Assert.False(context.Status.Prepared);
    }

    private static CopilotCodingRun Run(CodingTestFiles files, Runtime runtime) => new(files.Root, Sink, _ => runtime);
    private static Task<RecordedEvent> Sink(CodingFileObservation value, CancellationToken ct) => Task.FromResult(CodingSourceWorkspaceTests.Receipt(value));
    private static CopilotMindBridgeLaunch Launch(CodingTestFiles files, string suffix = "")
    {
        var dotnet = Path.Combine(files.Root, OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet");
        var host = Path.Combine(files.Root, "Constellate.Mind.Host.dll");
        File.WriteAllText(dotnet, "synthetic never executed"); File.WriteAllText(host, "synthetic never executed");
        return new(dotnet, host, new("http://127.0.0.1:12345/mcp"), "grant" + suffix, "workspace", "registered-session" + suffix, "synthetic-private-bearer" + suffix);
    }
    private sealed class Runtime : ICodingRunRuntime
    {
        internal int Starts, Stops;
        internal string? Failure;
        internal bool EnforceFilter, EmulateSessionPersistence;
        internal string? BaseDirectory;
        internal string? ReportedModel = "gpt-6-luna";
        internal Func<CancellationToken, Task<string?>>? ReadingModel;
        internal Action<string>? Returning;
        internal Func<Context, string, string, Task<string>>? Sending;
        internal TaskCompletionSource<string>? PendingCreate;
        internal TaskCompletionSource Blocked { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource SnapshotEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal TaskCompletionSource AbortEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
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
        internal int Sends, Aborts, ModelReads;
        internal string[]? Offered;
        internal List<string[]> Offers { get; } = [];
        internal List<string> PreparationCalls { get; } = [];
        internal CodingSourceTools? Source;
        internal List<SessionEvent> History { get; } = [];
        internal List<string> LifetimeCalls { get; } = [];
        internal string? Descriptor;
        internal void Emit(SessionEvent value) { History.Add(value); onEvent(value); }
        public Task StartAsync(CancellationToken ct) => Task.CompletedTask;
        public Task<string> CreateAsync(SessionConfig value, CancellationToken ct)
        {
            config = value; value.OnEvent = onEvent; Source = sourceTools(value.SessionId!); value.Tools = [.. Source.Definitions];
            if (parent.EmulateSessionPersistence) Directory.CreateDirectory(Path.Combine(value.ConfigDirectory!, "session-state", value.SessionId!));
            var start = (SessionStartEvent)SessionEvent.FromJson("""{"type":"session.start","id":"00000000-0000-0000-0000-000000000001","timestamp":"2026-11-16T10:00:00Z","data":{"sessionId":"synthetic","producer":"copilot-agent","version":1,"copilotVersion":"1.0.109","startTime":"2026-11-16T10:00:00Z"}}""")!;
            start.Data.SessionId = value.SessionId!; Emit(start);
            if (role == CodingRole.Control && parent.Failure == "pending-control")
            { parent.PendingCreate = new(TaskCreationOptions.RunContinuationsAsynchronously); parent.Blocked.TrySetResult(); return parent.PendingCreate.Task; }
            if (role == CodingRole.Control && parent.Failure == "create-id") return Task.FromResult("not-the-requested-id");
            return Task.FromResult(value.SessionId!);
        }
        public Task<EmptyCopilotFacts> ReadAsync(string sessionId, CancellationToken ct) => Task.FromResult(new EmptyCopilotFacts(
            null, null, null, null, sessionId, config!.WorkingDirectory, null,
            parent.Failure == "proof-control" && role == CodingRole.Control ? "wrong-producer" : "copilot-agent", null, null, 1, 1, false));
        public Task DetachAsync(CancellationToken ct) { LifetimeCalls.Add("detach"); return Task.CompletedTask; }
        public Task DeleteAsync(string sessionId, CancellationToken ct)
        { Assert.Equal(config!.SessionId, sessionId);
            LifetimeCalls.Add("delete");
            if (role == CodingRole.Importer && parent.Failure == "delete-importer") return Task.FromException(new IOException("private-secret-native-delete-error"));
            if (parent.EmulateSessionPersistence && !Directory.Exists(Path.Combine(parent.BaseDirectory!, "session-state", sessionId)))
                return Task.FromException(new IOException("Synthetic SDK delete could not find the exact id at the client state root."));
            Deleted++; return Task.CompletedTask; }
        public Task StopAsync(CancellationToken ct) { BorrowedRuntimeStops++; throw new InvalidOperationException("A borrowed session cannot stop its runtime."); }
        public Task<string> SendControllerAsync(string instruction, string clientTurnId, CancellationToken ct)
        { Sends++; return parent.Sending?.Invoke(this, instruction, clientTurnId) ?? Task.FromResult("submitted"); }
        public Task AbortControllerAsync(CancellationToken ct) { Aborts++; parent.AbortEntered.TrySetResult(); return Task.CompletedTask; }
        public Task StartMindBridgeAsync(McpStdioServerConfig value, CancellationToken ct)
        { PreparationCalls.Add("bridge"); Descriptor = value.Args![3]; return parent.Failure == "bridge-start"
            ? Task.FromException(new IOException("private-secret-native-bridge-error")) : Task.CompletedTask; }
        public Task<(bool Running, string[] Tools)> ReadMindBridgeAsync(CancellationToken ct) => Task.FromResult((true, MindBridgeProtocol.Tools));
        public Task StopMindBridgeAsync(CancellationToken ct) => parent.Failure == "bridge-stop-importer" && role == CodingRole.Importer
            ? Task.FromException(new IOException("synthetic bridge stop failure")) : Task.CompletedTask;
        public Task<IReadOnlyList<CodingNativeObservation>> ReadObservationSnapshotAsync(CancellationToken ct)
        {
            LifetimeCalls.Add("snapshot");
            if (role == CodingRole.Importer) parent.SnapshotEntered.TrySetResult();
            return parent.Failure == "snapshot-importer" && role == CodingRole.Importer
                ? Task.FromException<IReadOnlyList<CodingNativeObservation>>(new IOException("private-secret-snapshot-error"))
                : Task.FromResult<IReadOnlyList<CodingNativeObservation>>(History.Select(value => CodingNativeCapture.Capture(role, value)).ToArray());
        }
        public Task<bool> SessionAuthenticatedAsync(CancellationToken ct)
        { parent.Returning?.Invoke("session"); return Task.FromResult(parent.Failure != "session-auth"); }
        public Task<string?> ReadModelAsync(CancellationToken ct)
        {
            ModelReads++; PreparationCalls.Add("model"); parent.Returning?.Invoke("model");
            return parent.ReadingModel?.Invoke(ct) ?? Task.FromResult(parent.ReportedModel);
        }
        public Task<IReadOnlyList<CodingToolMetadata>?> ReadToolsAsync(CancellationToken ct)
        {
            var discovery = Offered?.Contains("mcp:*", StringComparer.Ordinal) == true;
            var phase = Offered is null || discovery ? "initial" : "final";
            PreparationCalls.Add(phase); parent.Returning?.Invoke(phase);
            if (parent.EnforceFilter && Offered is null) return Task.FromResult<IReadOnlyList<CodingToolMetadata>?>([]);
            if (parent.Failure == "metadata-error") return Task.FromException<IReadOnlyList<CodingToolMetadata>?>(new IOException("private-secret-native-metadata-error"));
            if (parent.Failure == "metadata-missing") return Task.FromResult<IReadOnlyList<CodingToolMetadata>?>(null);
            if (parent.Failure == "metadata-empty") return Task.FromResult<IReadOnlyList<CodingToolMetadata>?>([]);
            var tools = MindBridgeProtocol.Tools.Select((name, index) => new CodingToolMetadata(parent.Failure == "malicious-metadata" ? "private-secret-token-prompt-path" : "native_" + index, "reported-alias_" + index,
                parent.Failure == "wrong-server" ? "wrong" : MindBridgeProtocol.ServerName, name)).ToList();
            tools.AddRange(CodingToolOffer.SourceNames.Select(name => new CodingToolMetadata(name, null, null, null)));
            if (parent.Failure == "missing-mind") tools.RemoveAt(0);
            if (parent.Failure == "ambiguous-name") tools[0] = tools[0] with { Name = "read_source" };
            if (parent.Failure == "duplicate-identity") tools[0] = tools[1] with { Name = "another_name" };
            if (parent.Failure == "invalid-name") tools[0] = tools[0] with { Name = "invalid:name" };
            if (parent.Failure == "wildcard-name") tools[0] = tools[0] with { Name = "*" };
            if (parent.Failure == "unicode-name") tools[0] = tools[0] with { Name = "native_\u00e9" };
            if (parent.Failure == "alias-only") tools[0] = tools[0] with { Name = "", NamespacedName = "valid_alias" };
            if (parent.Failure == "source-shadow") tools[4] = tools[4] with { McpServerName = MindBridgeProtocol.ServerName, McpToolName = "read_source" };
            if (parent.Failure == "initial-extra" || (!discovery && Offered is not null && parent.Failure == "extra-offered")) tools.Add(new("shell", null, null, null));
            if (parent.EnforceFilter && !discovery && Offered is not null)
                tools = tools.Where(tool => Offered.Contains((tool.McpServerName is null ? "custom:" : "mcp:") + tool.Name, StringComparer.Ordinal)).ToList();
            if (!discovery && Offered is not null)
            {
                if (parent.Failure == "final-extra") tools.Add(new("shell", null, null, null));
                if (parent.Failure == "final-missing") tools.RemoveAt(0);
                if (parent.Failure == "final-wrong-server") tools[0] = tools[0] with { McpServerName = "unexpected" };
                if (parent.Failure == "final-duplicate") tools[0] = tools[1] with { Name = "another_name" };
                if (parent.Failure == "final-name-change") tools[0] = tools[0] with { Name = "changed_name" };
                if (parent.Failure == "final-invalid-name") tools[0] = tools[0] with { Name = "invalid:name" };
            }
            return Task.FromResult<IReadOnlyList<CodingToolMetadata>?>(tools);
        }
        public Task<bool> SetOfferAsync(IReadOnlyList<string> names, CancellationToken ct)
        {
            var discovery = names.Contains("mcp:*", StringComparer.Ordinal); var phase = discovery ? "discovery" : "update";
            PreparationCalls.Add(phase); parent.Returning?.Invoke(phase); Offered = names.ToArray(); Offers.Add(Offered);
            return Task.FromResult(parent.Failure != (discovery ? "discovery-failed" : "update-failed"));
        }
    }
}
