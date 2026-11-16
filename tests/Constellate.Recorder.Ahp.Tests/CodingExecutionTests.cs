using GitHub.Copilot;
using Xunit;

#pragma warning disable GHCP001 // Pinned parent-tool ancestry must not be discarded by the root gate.

namespace Constellate.Recorder.Ahp.Tests;

public sealed partial class CopilotCodingRunTests
{
    [Fact]
    public async Task ExecutionNativeErrorDiagnosticsRetainEarlyFirstErrorWithoutRepairByLaterAckResponseOrIdle()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime(); var run = Run(files, runtime);
        try
        {
            var contexts = await run.CreateAsync(); var sink = new EventSink(files);
            await run.StartRecordingAsync(RecordingBindings(files, contexts), sink.Record); await contexts[0].PrepareMindAsync(Launch(files));
            runtime.Sending = (context, _, turn) =>
            {
                var first = NativeObservation("session.error", Guid.NewGuid(), """{"errorType":"quota","errorCode":"billing_not_configured","statusCode":403,"message":"private-secret-message","stack":"private-secret-stack","providerErrorType":"private-secret-provider","originatingMessageId":"submitted"}""");
                first.Timestamp = DateTimeOffset.UtcNow; context.Emit(first); context.Emit(first);
                var second = NativeObservation("session.error", Guid.NewGuid(), """{"errorType":"authentication","message":"private-secret-second"}""");
                second.Timestamp = DateTimeOffset.UtcNow; context.Emit(second); EmitExecution(context, turn);
                return Task.FromResult("submitted");
            };
            await Assert.ThrowsAsync<IOException>(() => run.ExecuteOnceAsync(contexts[0], "application instruction"));
            await Assert.ThrowsAsync<InvalidOperationException>(() => run.ExecuteOnceAsync(contexts[1], "next"));
            await run.DisposeAsync();
            var facts = contexts[0].ExecutionStatus; Assert.Equal(CodingExecutionState.Unconfirmed, facts.State);
            Assert.True(facts.SendAcknowledged); Assert.True(facts.MessageCorrelated); Assert.True(facts.ResponseCorrelated); Assert.True(facts.IdleObserved);
            Assert.Equal(2, facts.NativeErrorCount); var error = Assert.IsType<CodingSessionErrorFacts>(facts.FirstNativeError);
            Assert.True(error.DataReported); Assert.Equal(CodingSessionErrorType.Quota, error.ErrorType);
            Assert.Equal(CodingSessionErrorCode.BillingNotConfigured, error.ErrorCode); Assert.Equal(403, error.StatusCode); Assert.True(error.SubmittedMessageMatches);
            Assert.DoesNotContain("private-secret", System.Text.Json.JsonSerializer.Serialize(facts), StringComparison.Ordinal);
            foreach (var item in sink.Items) Assert.DoesNotContain("private-secret", item.Payload.GetRawText(), StringComparison.Ordinal);
            var nativeErrors = sink.Items.Where(item => item.Kind == Constellate.Contracts.SceneKind.HarnessObserved && item.Payload.GetProperty("Native").GetProperty("kind").GetString() == "session.error").ToArray();
            Assert.Equal(2, nativeErrors.Length);
            Assert.All(nativeErrors, item =>
            {
                var native = item.Payload.GetProperty("Native");
                Assert.False(native.TryGetProperty("errorType", out _));
                Assert.False(native.TryGetProperty("Error", out _));
                Assert.False(native.TryGetProperty("FirstNativeError", out _));
            });
            Assert.Equal("submitted", nativeErrors[0].Payload.GetProperty("Native").GetProperty("originatingMessageId").GetString());
            Assert.Null(nativeErrors[1].Payload.GetProperty("Native").GetProperty("originatingMessageId").GetString());
            var assistant = Assert.Single(sink.Items, item => item.Kind == Constellate.Contracts.SceneKind.HarnessObserved &&
                item.Payload.GetProperty("Native").GetProperty("kind").GetString() == "assistant.message");
            Assert.Equal("submitted", assistant.Payload.GetProperty("Native").GetProperty("originatingMessageId").GetString());
        }
        finally { await run.DisposeAsync(); }
    }

    [Theory]
    [InlineData("prepared")] [InlineData("read_source")] [InlineData("write_source")] [InlineData("alias")]
    public async Task ExecutionPermissionNamesUseOnlyActualPreparedMindNamesAndExcludeCustomSources(string spelling)
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime(); CodingHttpInferenceGate? gate = null;
        var run = new CopilotCodingRun(files.Root, Sink, options => { gate = Assert.IsType<CodingHttpInferenceGate>(options.RequestHandler); return runtime; });
        try
        {
            var contexts = await CreateRecordingAsync(run, files); await contexts[0].PrepareMindAsync(Launch(files));
            var reported = await runtime.Contexts[0].ReadToolsAsync(default);
            var metadata = reported!.Single(tool => tool.McpToolName == "read_decision");
            var permissionName = spelling switch { "prepared" => metadata.Name, "alias" => metadata.NamespacedName!, _ => spelling };
            var allowed = spelling == "prepared";
            runtime.Sending = (context, _, turn) =>
            {
                Assert.Equal(allowed, gate!.Permit(new PermissionRequestMcp { ServerName = MindBridgeProtocol.ServerName, ToolName = permissionName,
                    ToolTitle = "private-secret-title", ToolCallId = "call", ReadOnly = true }, new() { SessionId = context.Config!.SessionId! }));
                var complete = NativeObservation("tool.execution_complete", Guid.NewGuid(), """{"toolCallId":"call","success":true}""");
                complete.Timestamp = DateTimeOffset.UtcNow; context.Emit(complete);
                EmitExecution(context, turn); return Task.FromResult("submitted");
            };
            if (!allowed) await Assert.ThrowsAsync<IOException>(() => run.ExecuteOnceAsync(contexts[0], "instruction"));
            else Assert.Equal(CodingExecutionState.Closed, (await run.ExecuteOnceAsync(contexts[0], "instruction")).State);
            await run.DisposeAsync();
            var inference = contexts[0].ExecutionStatus.Inference; var facts = Assert.IsType<CodingMcpPermissionFacts>(inference.LastMcpPermission);
            Assert.Equal(allowed ? CodingMcpDenialReason.None : CodingMcpDenialReason.ToolMismatch, facts.Reason); Assert.True(facts.ServerMatches);
            Assert.Equal(0, facts.RawToolMatches); Assert.Equal(allowed ? 1 : 0, facts.PreparedModelNameMatches);
            Assert.Equal(1, inference.McpRequests); Assert.Equal(allowed ? 1 : 0, inference.McpAllowed); Assert.Equal(allowed ? 0 : 1, inference.McpDenied);
            Assert.DoesNotContain(permissionName, System.Text.Json.JsonSerializer.Serialize(facts), StringComparison.Ordinal);
            Assert.DoesNotContain("private-secret", facts.ToString(), StringComparison.Ordinal);
        }
        finally { await run.DisposeAsync(); }
    }

    [Fact]
    public async Task ExecutionUnscopedPermissionDenialsStayOnTheRunAndNeverAttachToThePreviousRole()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime(); CodingHttpInferenceGate? gate = null;
        await using var run = new CopilotCodingRun(files.Root, Sink, options => { gate = Assert.IsType<CodingHttpInferenceGate>(options.RequestHandler); return runtime; });
        var contexts = await CreateRecordingAsync(run, files); await contexts[0].PrepareMindAsync(Launch(files));
        runtime.Sending = (context, _, turn) =>
        {
            Assert.True(gate!.Permit(new PermissionRequestMcp { ServerName = MindBridgeProtocol.ServerName, ToolName = "read_decision",
                ToolTitle = "display", ToolCallId = "call", ReadOnly = true }, new() { SessionId = context.Config!.SessionId! }));
            var complete = NativeObservation("tool.execution_complete", Guid.NewGuid(), """{"toolCallId":"call","success":true}""");
            complete.Timestamp = DateTimeOffset.UtcNow; context.Emit(complete); EmitExecution(context, turn); return Task.FromResult("submitted");
        };
        await run.ExecuteOnceAsync(contexts[0], "instruction"); var original = contexts[0].ExecutionStatus.Inference;
        Assert.Equal(1, original.McpRequests); Assert.Equal(1, original.McpAllowed);
        Assert.False(gate!.Permit(new PermissionRequestMcp { ServerName = MindBridgeProtocol.ServerName, ToolName = "read_decision",
            ToolTitle = "display", ToolCallId = "late", ReadOnly = true }, new() { SessionId = "unscoped" }));
        await run.DisposeAsync(); Assert.Equal(1, run.Status.UnscopedPermissionDenials);
        Assert.Equal(original, contexts[0].ExecutionStatus.Inference); Assert.Null(contexts[1].ExecutionStatus.Inference.LastMcpPermission);
    }

    [Fact]
    public async Task ExecutionDeleteAcknowledgementCannotRepairUncertainBridgeStopOrAdmitNextRole()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime(); await using var run = Run(files, runtime);
        var contexts = await CreateRecordingAsync(run, files); await contexts[0].PrepareMindAsync(Launch(files));
        runtime.Failure = "bridge-stop-importer";
        runtime.Sending = (context, _, turn) => { EmitExecution(context, turn); return Task.FromResult("submitted"); };
        await Assert.ThrowsAsync<IOException>(() => run.ExecuteOnceAsync(contexts[0], "instruction"));
        Assert.True(contexts[0].Diagnostics.Lifetime.Deleted); Assert.True(contexts[0].Diagnostics.Lifetime.WasUncertain);
        Assert.True(contexts[0].ExecutionStatus.SessionDeleted); Assert.Equal(CodingExecutionState.Unconfirmed, contexts[0].ExecutionStatus.State);
        await Assert.ThrowsAsync<InvalidOperationException>(() => run.ExecuteOnceAsync(contexts[1], "next"));
        Assert.Equal(0, runtime.Contexts[1].Sends);
    }

    [Theory]
    [InlineData("session.error")] [InlineData("abort")] [InlineData("session.shutdown")]
    public async Task ExecutionNativeFailureBeforeQuiescenceCannotBecomeHealthyFromLaterIdle(string kind)
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime(); await using var run = Run(files, runtime);
        var contexts = await CreateRecordingAsync(run, files); await contexts[0].PrepareMindAsync(Launch(files));
        var failure = NativeObservation(kind, Guid.NewGuid(), "null");
        runtime.Sending = (context, _, turn) =>
        {
            failure.Timestamp = DateTimeOffset.UtcNow; context.Emit(failure); EmitExecution(context, turn); return Task.FromResult("submitted");
        };
        await Assert.ThrowsAsync<IOException>(() => run.ExecuteOnceAsync(contexts[0], "instruction"));
        Assert.Equal(CodingExecutionState.Unconfirmed, contexts[0].ExecutionStatus.State);
        Assert.False(contexts[0].Status.InferenceEnabled); Assert.Equal(1, runtime.Contexts[0].Sends);
        await Assert.ThrowsAsync<InvalidOperationException>(() => run.ExecuteOnceAsync(contexts[1], "next"));
    }

    [Fact]
    public async Task ExecutionSynchronousCancellationCannotPublishCompletedSendAsHealthy()
    {
        using var files = new CodingTestFiles(); using var caller = new CancellationTokenSource(); var runtime = new Runtime(); await using var run = Run(files, runtime);
        var contexts = await CreateRecordingAsync(run, files); await contexts[0].PrepareMindAsync(Launch(files));
        runtime.Sending = (context, _, turn) => { EmitExecution(context, turn); caller.Cancel(); return Task.FromResult("submitted"); };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run.ExecuteOnceAsync(contexts[0], "instruction", caller.Token));
        var facts = contexts[0].ExecutionStatus;
        Assert.Equal(CodingExecutionState.Unconfirmed, facts.State); Assert.True(facts.SendAcknowledged); Assert.True(facts.AbortAcknowledged);
        Assert.True(facts.SessionDeleted); Assert.False(contexts[0].Status.InferenceEnabled); Assert.Equal(1, runtime.Contexts[0].Sends);
        await Assert.ThrowsAsync<InvalidOperationException>(() => run.ExecuteOnceAsync(contexts[1], "next"));
    }

    [Fact]
    public async Task ExecutionDisposeRevokesTheActiveAttemptAndRetainsOriginalAbortAndSend()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime(); var run = Run(files, runtime);
        var contexts = await CreateRecordingAsync(run, files); await contexts[0].PrepareMindAsync(Launch(files));
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var send = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        runtime.Sending = (context, _, turn) => { EmitExecution(context, turn); entered.SetResult(); return send.Task; };
        var execution = run.ExecuteOnceAsync(contexts[0], "instruction");
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(3)); var disposal = run.DisposeAsync().AsTask();
        await runtime.AbortEntered.Task.WaitAsync(TimeSpan.FromSeconds(3)); Assert.False(disposal.IsCompleted);
        Assert.False(contexts[0].Status.InferenceEnabled); send.SetResult("submitted");
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => execution); await disposal;
        Assert.Equal(1, runtime.Contexts[0].Sends); Assert.Equal(1, runtime.Contexts[0].Aborts);
        Assert.All(runtime.Contexts, context => Assert.Equal(1, context.Deleted)); Assert.Equal(1, runtime.Stops);
    }

    [Fact]
    public async Task ExecutionRevocationRejectsQueuedWritesButLetsTheAcceptedImmutableWriteFinish()
    {
        using var files = new CodingTestFiles(); using var caller = new CancellationTokenSource(); var runtime = new Runtime();
        var receipt = new TaskCompletionSource<Constellate.Contracts.RecordedEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        var writing = new TaskCompletionSource<CodingFileObservation>(TaskCreationOptions.RunContinuationsAsynchronously); var posts = 0;
        await using var run = new CopilotCodingRun(files.Root, (value, _) => { posts++; writing.TrySetResult(value); return receipt.Task; }, _ => runtime);
        var contexts = await CreateRecordingAsync(run, files); await contexts[0].PrepareMindAsync(Launch(files));
        runtime.Sending = async (context, _, turn) =>
        {
            await context.Source!.WriteAsync(CodingSourceFile.ImportBatch, "accepted bytes", new() { SessionId = context.Config!.SessionId!, ToolName = "write_source", ToolCallId = "first" }, default);
            EmitExecution(context, turn); return "submitted";
        };
        var executing = run.ExecuteOnceAsync(contexts[0], "instruction", caller.Token);
        var observed = await writing.Task.WaitAsync(TimeSpan.FromSeconds(3));
        var queued = runtime.Contexts[0].Source!.WriteAsync(CodingSourceFile.ImportBatch, "queued bytes", new()
        { SessionId = runtime.Contexts[0].Config!.SessionId!, ToolName = "write_source", ToolCallId = "second" }, default);
        caller.Cancel(); await runtime.AbortEntered.Task.WaitAsync(TimeSpan.FromSeconds(3));
        receipt.SetResult(CodingSourceWorkspaceTests.Receipt(observed));
        await Assert.ThrowsAsync<InvalidOperationException>(() => queued);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => executing);
        Assert.Equal(1, posts); Assert.Equal("accepted bytes", await File.ReadAllTextAsync(Path.Combine(contexts[0].Binding.WorkingDirectory, "ImportBatch.cs")));
        Assert.True(contexts[0].ExecutionStatus.SourceDrained); Assert.True(contexts[0].ExecutionStatus.SessionDeleted);
    }

    [Fact]
    public async Task ExecutionHealthyCloseAllowsTheLaterControlWithoutStoppingTheSharedSourceWorkspace()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime(); await using var run = Run(files, runtime);
        var contexts = await CreateRecordingAsync(run, files);
        await contexts[0].PrepareMindAsync(Launch(files)); await contexts[1].PrepareMindAsync(Launch(files, "Control"));
        runtime.Sending = async (context, _, turn) =>
        {
            var file = context == runtime.Contexts[0] ? CodingSourceFile.ImportBatch : CodingSourceFile.SummaryExport;
            await context.Source!.WriteAsync(file, "exact source bytes", new() { SessionId = context.Config!.SessionId!, ToolName = "write_source", ToolCallId = Guid.NewGuid().ToString() }, default);
            EmitExecution(context, turn); return "submitted";
        };
        Assert.True((await run.ExecuteOnceAsync(contexts[0], "importer instruction")).SessionDeleted);
        Assert.True((await run.ExecuteOnceAsync(contexts[1], "control instruction")).SessionDeleted);
        Assert.True(File.Exists(Path.Combine(contexts[0].Binding.WorkingDirectory, "ImportBatch.cs")));
        Assert.True(File.Exists(Path.Combine(contexts[0].Binding.WorkingDirectory, "SummaryExport.cs")));
        Assert.Equal(0, runtime.Stops);
    }

    [Theory]
    [InlineData("old-idle")] [InlineData("early-idle")] [InlineData("child-response")]
    [InlineData("wrong-origin")] [InlineData("wrong-user")] [InlineData("wrong-turn")] [InlineData("parent-response")]
    public async Task ExecutionCannotUseUnrelatedOrOldObservationsAsCurrentQuiescence(string invalid)
    {
        using var files = new CodingTestFiles(); using var caller = new CancellationTokenSource(); var runtime = new Runtime(); await using var run = Run(files, runtime);
        var contexts = await CreateRecordingAsync(run, files); await contexts[0].PrepareMindAsync(Launch(files));
        var emitted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        runtime.Sending = (context, _, turn) => { EmitExecution(context, turn, invalid); emitted.SetResult(); return Task.FromResult("submitted"); };
        var executing = run.ExecuteOnceAsync(contexts[0], "instruction", caller.Token);
        await emitted.Task.WaitAsync(TimeSpan.FromSeconds(3)); Assert.False(executing.IsCompleted); caller.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => executing);
        Assert.True(contexts[0].ExecutionStatus.WasUncertain); Assert.Equal(1, runtime.Contexts[0].Sends); Assert.Equal(1, runtime.Contexts[0].Aborts);
        if (invalid == "parent-response") Assert.False(contexts[0].ExecutionStatus.ResponseCorrelated);
        await Assert.ThrowsAsync<InvalidOperationException>(() => run.ExecuteOnceAsync(contexts[1], "next context"));
    }

    [Fact]
    public async Task ExecutionCancellationRetainsLateSendAcknowledgementWithoutRetryOrNewAuthority()
    {
        using var files = new CodingTestFiles(); using var caller = new CancellationTokenSource(); var runtime = new Runtime(); await using var run = Run(files, runtime);
        var contexts = await CreateRecordingAsync(run, files); await contexts[0].PrepareMindAsync(Launch(files));
        var send = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        runtime.Sending = (context, _, turn) => { EmitExecution(context, turn); entered.SetResult(); return send.Task; };
        var executing = run.ExecuteOnceAsync(contexts[0], "instruction", caller.Token);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(3)); caller.Cancel(); await runtime.AbortEntered.Task.WaitAsync(TimeSpan.FromSeconds(3));
        Assert.False(contexts[0].Status.InferenceEnabled); Assert.Equal(1, runtime.Contexts[0].Sends);
        send.SetResult("submitted"); await Assert.ThrowsAnyAsync<OperationCanceledException>(() => executing);
        Assert.True(contexts[0].ExecutionStatus.SendAcknowledged); Assert.True(contexts[0].ExecutionStatus.WasUncertain);
        await Assert.ThrowsAsync<InvalidOperationException>(() => run.ExecuteOnceAsync(contexts[0], "retry"));
    }
    [Fact]
    public async Task ExecutionRetainsEarlyExactCorrelationsThenClosesOnlyTheOriginalContext()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime(); await using var run = Run(files, runtime);
        var contexts = await CreateRecordingAsync(run, files); await contexts[0].PrepareMindAsync(Launch(files));
        runtime.Sending = (context, _, turn) => { EmitExecution(context, turn); return Task.FromResult("submitted"); };
        var result = await run.ExecuteOnceAsync(contexts[0], "system application instruction");
        Assert.Equal(CodingExecutionState.Closed, result.State); Assert.True(result.MessageCorrelated); Assert.True(result.ResponseCorrelated);
        Assert.True(result.IdleObserved); Assert.True(result.SourceDrained); Assert.True(result.RecordingConfirmed); Assert.True(result.SessionDeleted);
        Assert.Equal(1, runtime.Contexts[0].Sends); Assert.Equal(1, runtime.Contexts[0].Deleted);
        Assert.All(runtime.Contexts.Skip(1), context => Assert.Equal(0, context.Deleted));
        await Assert.ThrowsAsync<InvalidOperationException>(() => run.ExecuteOnceAsync(contexts[0], "retry"));
    }

    private static void EmitExecution(Context context, string clientTurn, string? invalid = null)
    {
        var user = NativeObservation("user.message", Guid.NewGuid(), System.Text.Json.JsonSerializer.Serialize(new
        { content = "private application instruction", messageId = invalid == "wrong-user" ? "other" : "submitted", clientTurnId = invalid == "wrong-turn" ? "other" : clientTurn, source = "system", turnId = "native-turn" }));
        user.Timestamp = DateTimeOffset.UtcNow; context.Emit(user);
        var idle = NativeObservation("session.idle", Guid.NewGuid(), "{}"); idle.Timestamp = DateTimeOffset.UtcNow;
        if (invalid == "early-idle") context.Emit(idle);
        var assistant = NativeObservation("assistant.message", Guid.NewGuid(), """{"content":"private assistant content","messageId":"assistant","originatingMessageId":"submitted","turnId":"native-turn"}""");
        if (invalid == "child-response") assistant.AgentId = "child";
        if (invalid == "parent-response") ((AssistantMessageEvent)assistant).Data.ParentToolCallId = "parent-only";
        if (invalid == "wrong-origin") ((AssistantMessageEvent)assistant).Data.OriginatingMessageId = "other";
        assistant.Timestamp = DateTimeOffset.UtcNow; context.Emit(assistant);
        idle.Timestamp = invalid == "old-idle" ? DateTimeOffset.UtcNow.AddMinutes(-1) : DateTimeOffset.UtcNow;
        if (invalid != "early-idle") context.Emit(idle);
    }
    [Fact]
    public async Task ExecutionRequiresOriginalPreparedRecordingContextAndCannotBeRetried()
    {
        using var files = new CodingTestFiles(); await using var run = Run(files, new Runtime()); var contexts = await run.CreateAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() => run.ExecuteOnceAsync(contexts[0], "application instruction"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => run.ExecuteOnceAsync(contexts[0], "changed retry"));
    }

    [Fact]
    public async Task ExecutionHttpOnlySettingDoesNotChangeThePermanentEmptyLauncherSurface()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime(); await using var run = Run(files, runtime); await run.CreateAsync();
        Assert.All(runtime.Contexts, context => { Assert.NotNull(context.Config!.Capi); Assert.False(context.Config.Capi.EnableWebSocketResponses); });
        foreach (var type in new[] { typeof(CopilotSdkEmptySessionLauncher), typeof(OwnedCopilotSdkEmptySession) })
            Assert.DoesNotContain(type.GetMethods(), method => method.Name.Contains("Execute", StringComparison.Ordinal) || method.Name.Contains("Send", StringComparison.Ordinal));
    }
}
