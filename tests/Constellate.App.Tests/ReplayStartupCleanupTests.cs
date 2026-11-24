using Xunit;

namespace Constellate.App.Tests;

public sealed class ReplayStartupCleanupTests
{
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task CleanupFailuresRetainThePrimaryStartupFailureAndAttemptBothOwnedResources(bool failStore, bool failProcess)
    {
        var primary = new InvalidDataException("Controlled import failure");
        primary.Data["ReplayDataDirectory"] = "controlled-owned-run";
        primary.Data["ReplayProcessId"] = 123;
        var storeError = failStore ? new IOException("Controlled store cleanup failure") : null;
        var processError = failProcess ? new IOException("Controlled child cleanup failure") : null;
        var store = new CleanupResource(storeError);
        var process = new CleanupResource(processError);

        var failure = await Record.ExceptionAsync(async () =>
        {
            try { throw primary; }
            catch
            {
                await ReplaySession.CleanupFailedStartupAsync(primary, store, process);
                throw;
            }
        });

        Assert.True(store.Attempted); Assert.True(process.Attempted);
        Assert.Same(primary, failure);
        Assert.Equal("controlled-owned-run", failure!.Data["ReplayDataDirectory"]);
        Assert.Equal(123, failure.Data["ReplayProcessId"]);
        Assert.Equal(false, failure.Data["ReplayCleanupConfirmed"]);
        Assert.Same(storeError, failure.Data["ReplayStoreCleanupFailure"]);
        Assert.Same(processError, failure.Data["ReplayProcessCleanupFailure"]);
    }

    private sealed class CleanupResource(Exception? failure) : IAsyncDisposable
    {
        public bool Attempted { get; private set; }
        public ValueTask DisposeAsync()
        {
            Attempted = true;
            return failure is null ? ValueTask.CompletedTask : ValueTask.FromException(failure);
        }
    }
}
