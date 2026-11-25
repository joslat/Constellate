using Neo4j.Driver;
using Xunit;

namespace Constellate.Memory.Tests;

public sealed class MemorySchemaStartupTests
{
    private static TransientException Outdated() => new("Neo.TransientError.Transaction.Outdated", "Controlled rejection.");

    [Fact]
    public async Task OneRejectedBootstrapRechecksCompatibilityBeforeRetryAndBeforePublication()
    {
        var steps = new List<string>();
        var attempts = 0;
        await MemorySchemaStartup.RunAsync(_ => { steps.Add("inspect"); return Task.CompletedTask; },
            _ => { steps.Add("bootstrap"); return ++attempts == 1 ? Task.FromException(Outdated()) : Task.CompletedTask; }, default);
        Assert.Equal(new[] { "inspect", "bootstrap", "inspect", "bootstrap", "inspect" }, steps);
    }

    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(2)]
    public async Task UncertainIoOtherTransientAndWrongExceptionTypeAreNeverReplayed(int kind)
    {
        Exception failure = kind switch
        {
            0 => new IOException("Controlled uncertain acknowledgement."),
            1 => new TransientException("Neo.TransientError.Transaction.DeadlockDetected", "Controlled different code."),
            _ => new ClientException("Neo.TransientError.Transaction.Outdated", "Controlled wrong type.")
        };
        var attempts = 0;
        var observed = await Record.ExceptionAsync(() => MemorySchemaStartup.RunAsync(_ => Task.CompletedTask,
            _ => { attempts++; return Task.FromException(failure); }, default));
        Assert.Same(failure, observed);
        Assert.Equal(1, attempts);
    }

    [Fact]
    public async Task SecondRejectionEscapesAfterExactlyTwoAttempts()
    {
        var terminal = Outdated(); var attempts = 0; var inspections = 0;
        var observed = await Record.ExceptionAsync(() => MemorySchemaStartup.RunAsync(
            _ => { inspections++; return Task.CompletedTask; },
            _ => { attempts++; return Task.FromException(terminal); }, default));
        Assert.Same(terminal, observed);
        Assert.Equal(2, attempts); Assert.Equal(2, inspections);
    }

    [Fact]
    public async Task CancellationAfterRejectionPreventsRetry()
    {
        using var cancellation = new CancellationTokenSource();
        var attempts = 0; var inspections = 0;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => MemorySchemaStartup.RunAsync(
            _ => { inspections++; return Task.CompletedTask; },
            _ => { attempts++; cancellation.Cancel(); return Task.FromException(Outdated()); }, cancellation.Token));
        Assert.Equal(1, attempts); Assert.Equal(1, inspections);
    }

    [Theory]
    [InlineData(1)] [InlineData(2)] [InlineData(3)]
    public async Task IncompatibleProfileStopsInitialAttemptRetryOrFinalPublication(int failInspection)
    {
        var failure = new MemoryIndexException(MemoryFailure.RebuildRequired, "Controlled newer incompatible profile.");
        var inspections = 0; var attempts = 0;
        var observed = await Record.ExceptionAsync(() => MemorySchemaStartup.RunAsync(
            _ => ++inspections == failInspection ? Task.FromException(failure) : Task.CompletedTask,
            _ => { attempts++; return failInspection > 1 && attempts == 1 ? Task.FromException(Outdated()) : Task.CompletedTask; }, default));
        Assert.Same(failure, observed);
        Assert.Equal(failInspection, inspections);
        Assert.Equal(failInspection == 1 ? 0 : failInspection - 1, attempts);
    }

    [Fact]
    public async Task CancellationDuringCompatibilityInspectionPreventsSchemaWork()
    {
        using var cancellation = new CancellationTokenSource();
        var attempts = 0;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => MemorySchemaStartup.RunAsync(
            _ => { cancellation.Cancel(); return Task.CompletedTask; },
            _ => { attempts++; return Task.CompletedTask; }, cancellation.Token));
        Assert.Equal(0, attempts);
    }
}