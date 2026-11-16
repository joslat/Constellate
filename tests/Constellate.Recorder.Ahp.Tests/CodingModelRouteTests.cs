using GitHub.Copilot;
using System.Text.Json;
using Xunit;

#pragma warning disable GHCP001 // Inspect pinned configuration only; no client/runtime is constructed.

namespace Constellate.Recorder.Ahp.Tests;

public sealed partial class CopilotCodingRunTests
{
    [Fact]
    public async Task CodingModelRouteDefaultPreservesPreparationWithoutAnyModelReadback()
    {
        using var files = new CodingTestFiles();
        var runtime = new Runtime { ReadingModel = _ => throw new InvalidOperationException("A default route must not read a model.") };
        await using var run = Run(files, runtime); var context = (await CreateRecordingAsync(run, files))[0];
        await context.PrepareMindAsync(Launch(files));
        Assert.Equal(CodingModelRoute.Default, new CodingRunLimits().ModelRoute);
        Assert.All(runtime.Contexts, native => { Assert.Null(native.Config!.Model); Assert.Equal(0, native.ModelReads); });
        Assert.Equal(["bridge", "discovery", "initial", "update", "final"], runtime.Contexts[0].PreparationCalls);
        Assert.True(context.Status.Prepared); Assert.False(context.Status.InferenceEnabled);
    }

    [Theory]
    [InlineData(CodingModelRoute.Default, null)]
    [InlineData(CodingModelRoute.Gpt6Luna, "gpt-6-luna")]
    public void CodingModelRouteMapsOnlyTheOptInWithoutChangingEmptyOrCapabilityConfiguration(CodingModelRoute route, string? expected)
    {
        var config = new SessionConfig { AvailableTools = [], Capi = new() { EnableWebSocketResponses = false } };
        var tools = config.AvailableTools; var capi = config.Capi;
        SdkCodingRunRuntime.ConfigureModel(config, route);
        Assert.Equal(expected, config.Model); Assert.Same(tools, config.AvailableTools); Assert.Same(capi, config.Capi);
        Assert.False(config.Capi.EnableWebSocketResponses); Assert.Null(config.ModelCapabilities); Assert.Null(config.Provider);
        // The shared empty-launcher factory stays untouched regardless of the coding opt-in.
        using var files = new CodingTestFiles();
        var empty = SdkEmptyCopilotRuntime.SessionOptions("original", new(files.Root, files.Root));
        Assert.Null(empty.Model); Assert.Null(empty.ModelCapabilities);
    }

    [Theory]
    [InlineData(-1)] [InlineData(2)] [InlineData(int.MaxValue)]
    public void CodingModelRouteRejectsUndefinedValuesBeforeRuntimeFactoryOrOwnedState(int value)
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime(); var factories = 0;
        var before = Directory.GetFileSystemEntries(files.Root);
        Assert.Throws<ArgumentOutOfRangeException>(() => new CopilotCodingRun(files.Root, Sink,
            _ => { factories++; return runtime; }, new() { ModelRoute = (CodingModelRoute)value }));
        Assert.Equal(0, factories); Assert.Equal(0, runtime.Starts); Assert.Empty(runtime.Contexts);
        Assert.Equal(before, Directory.GetFileSystemEntries(files.Root));
    }

    [Fact]
    public async Task CodingModelRouteMatchingReadbackPrecedesTheExistingExactOfferAndNeverEnablesInference()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime { EnforceFilter = true };
        await using var run = Routed(files, runtime); var context = (await CreateRecordingAsync(run, files))[0];
        await context.PrepareMindAsync(Launch(files));
        Assert.Equal(1, runtime.Contexts[0].ModelReads);
        Assert.All(runtime.Contexts.Skip(1), native => Assert.Equal(0, native.ModelReads));
        Assert.Equal(["model", "bridge", "discovery", "initial", "update", "final"], runtime.Contexts[0].PreparationCalls);
        Assert.True(context.Status.Prepared); Assert.False(context.Status.InferenceEnabled);
        Assert.Equal(CodingReadinessOutcome.Succeeded, context.Diagnostics.Outcome);
        Assert.True(context.Diagnostics.FinalMetadata.ExactApprovedSet); Assert.Equal(0, runtime.Contexts[0].Sends);
    }

    [Theory]
    [InlineData(null)] [InlineData("")] [InlineData(" ")]
    [InlineData("GPT-6-Luna")] [InlineData("another-model")] [InlineData("gpt-6-luna\n")]
    public async Task CodingModelRouteMissingOrDifferentReadbackCannotPrepareSendOrRetry(string? model)
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime { ReportedModel = model };
        await using var run = Routed(files, runtime); var context = (await CreateRecordingAsync(run, files))[0];
        await Assert.ThrowsAsync<IOException>(() => context.PrepareMindAsync(Launch(files)));
        Assert.Equal(1, runtime.Contexts[0].ModelReads); Assert.Empty(runtime.Contexts[0].Offers);
        Assert.Equal("ModelReadback", context.Diagnostics.Stage.ToString()); Assert.False(context.Status.Prepared);
        Assert.False(context.Status.InferenceEnabled); Assert.Equal(0, runtime.Contexts[0].Sends);
        await Assert.ThrowsAsync<InvalidOperationException>(() => context.PrepareMindAsync(Launch(files)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => run.ExecuteOnceAsync(context, "must not send"));
        await run.DisposeAsync(); Assert.True(context.Diagnostics.Lifetime.Deleted); Assert.Equal(1, runtime.Stops);
    }

    [Fact]
    public async Task CodingModelRouteCompletedReadbackCannotAdvanceAfterSynchronousCancellation()
    {
        using var files = new CodingTestFiles(); using var caller = new CancellationTokenSource();
        var runtime = new Runtime { Returning = phase => { if (phase == "model") caller.Cancel(); } };
        await using var run = Routed(files, runtime); var context = (await CreateRecordingAsync(run, files))[0];
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => context.PrepareMindAsync(Launch(files), caller.Token));
        Assert.Equal(["model"], runtime.Contexts[0].PreparationCalls);
        Assert.False(context.Status.Prepared); Assert.False(context.Status.InferenceEnabled);
        Assert.Equal(CodingReadinessOutcome.Cancelled, context.Diagnostics.Outcome);
        await run.DisposeAsync(); Assert.True(context.Diagnostics.Lifetime.Deleted);
    }

    [Fact]
    public async Task CodingModelRouteReadFailureIsPrivateAndCannotBeRepairedByAnotherPrepare()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime
        { ReadingModel = _ => Task.FromException<string?>(new IOException("private-model-token-path")) };
        await using var run = Routed(files, runtime); var context = (await CreateRecordingAsync(run, files))[0];
        await Assert.ThrowsAsync<IOException>(() => context.PrepareMindAsync(Launch(files)));
        Assert.DoesNotContain("private-model-token-path", JsonSerializer.Serialize(context.Diagnostics), StringComparison.Ordinal);
        Assert.False(context.Status.Prepared); Assert.Empty(runtime.Contexts[0].Offers);
        await Assert.ThrowsAsync<InvalidOperationException>(() => context.PrepareMindAsync(Launch(files)));
        Assert.Equal(1, runtime.Contexts[0].ModelReads);
    }

    [Fact]
    public async Task CodingModelRouteDisposalAfterCompletedReadbackCannotPublishOrStartTheBridge()
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime();
        var run = Routed(files, runtime); var contexts = await CreateRecordingAsync(run, files); Task? closing = null;
        runtime.Returning = phase => { if (phase == "model") closing = run.DisposeAsync().AsTask(); };
        try
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => contexts[0].PrepareMindAsync(Launch(files)));
            await closing!.WaitAsync(TimeSpan.FromSeconds(3));
            Assert.Equal(["model"], runtime.Contexts[0].PreparationCalls);
            Assert.False(contexts[0].Status.Prepared); Assert.False(contexts[0].Status.InferenceEnabled);
            Assert.All(contexts, context => Assert.True(context.Diagnostics.Lifetime.Deleted)); Assert.Equal(1, runtime.Stops);
        }
        finally { await run.DisposeAsync(); }
    }

    [Fact]
    public async Task CodingModelRouteCancellationOfTheOriginalPendingReadCannotPrepare()
    {
        using var files = new CodingTestFiles(); using var caller = new CancellationTokenSource();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<string?>? originalRead = null;
        async Task<string?> Read(CancellationToken ct)
        {
            entered.TrySetResult(); await Task.Delay(Timeout.InfiniteTimeSpan, ct); return "gpt-6-luna";
        }
        var runtime = new Runtime { ReadingModel = ct => originalRead = Read(ct) };
        await using var run = Routed(files, runtime); var context = (await CreateRecordingAsync(run, files))[0];
        var preparing = context.PrepareMindAsync(Launch(files), caller.Token);
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(3)); caller.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => preparing);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => originalRead!);
            Assert.Equal(["model"], runtime.Contexts[0].PreparationCalls);
            Assert.False(context.Status.Prepared); Assert.False(context.Status.InferenceEnabled);
        }
        finally
        {
            caller.Cancel();
            try { await Task.WhenAll(preparing, originalRead ?? Task.FromResult<string?>(null)); }
            catch (OperationCanceledException) { }
            finally { await run.DisposeAsync(); }
        }
    }

    [Theory]
    [InlineData("client-auth", 0)] [InlineData("session-auth", 0)]
    [InlineData("initial-extra", 1)] [InlineData("bridge-start", 1)]
    public async Task CodingModelRouteCannotReplaceAuthenticationBridgeOrExactOfferProof(string failure, int reads)
    {
        using var files = new CodingTestFiles(); var runtime = new Runtime { EnforceFilter = true, Failure = failure };
        await using var run = Routed(files, runtime); var context = (await CreateRecordingAsync(run, files))[0];
        await Assert.ThrowsAsync<IOException>(() => context.PrepareMindAsync(Launch(files)));
        Assert.Equal(reads, runtime.Contexts[0].ModelReads); Assert.False(context.Status.Prepared);
        Assert.False(context.Status.InferenceEnabled); Assert.Equal(0, runtime.Contexts[0].Sends);
    }

    private static CopilotCodingRun Routed(CodingTestFiles files, Runtime runtime) =>
        new(files.Root, Sink, _ => runtime, new() { ModelRoute = CodingModelRoute.Gpt6Luna });
}
