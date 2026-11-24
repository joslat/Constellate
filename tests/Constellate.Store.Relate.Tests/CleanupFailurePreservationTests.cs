using System.Diagnostics;
using System.Reflection;
using Constellate.Contracts;
using Neo4j.Driver;
using Xunit;

namespace Constellate.Store.Relate.Tests;

public sealed class CleanupFailurePreservationTests
{
    private const string CleanupKey = "Constellate.CleanupFailures/v1";

    [Theory]
    [InlineData(false, "rollback", true)]
    [InlineData(false, "transaction", true)]
    [InlineData(false, "session", true)]
    [InlineData(false, "all", true)]
    [InlineData(true, "rollback", true)]
    [InlineData(true, "transaction", true)]
    [InlineData(true, "session", true)]
    [InlineData(true, "all", true)]
    [InlineData(true, "transaction", false)]
    [InlineData(true, "session", false)]
    [InlineData(true, "all", false)]
    public async Task LedgerFailureRemainsPrimaryWhileEveryOwnedCleanupIsAttempted(bool uncertainCommit, string cleanup, bool operationFails)
    {
        var calls = new List<string>();
        var primary = new IOException("controlled-original-failure");
        var active = false;
        var failing = operationFails;
        var cleanupEnabled = true;
        var cleanupErrors = new Dictionary<string, Exception>
        {
            ["rollback"] = new InvalidOperationException("controlled-cleanup-rollback"),
            ["transaction"] = new InvalidOperationException("controlled-cleanup-transaction"),
            ["session"] = new InvalidOperationException("controlled-cleanup-session")
        };
        bool Fails(string stage) => active && cleanupEnabled && (cleanup == stage || cleanup == "all");
        var cursor = Stub<IResultCursor>((method, _) => method.Name switch
        {
            "FetchAsync" => Task.FromResult(false),
            "GetAsyncEnumerator" => new EmptyRecords(),
            "ConsumeAsync" => Task.FromResult<IResultSummary>(null!),
            _ => throw new InvalidOperationException("Unexpected cursor operation: " + method.Name)
        });
        var transaction = Stub<IAsyncTransaction>((method, _) => method.Name switch
        {
            "RunAsync" => uncertainCommit || !failing ? Task.FromResult(cursor) : Task.FromException<IResultCursor>(primary),
            "CommitAsync" => failing ? Task.FromException(primary) : Task.CompletedTask,
            "RollbackAsync" => CleanupTask("rollback", Fails("rollback")),
            "DisposeAsync" => new ValueTask(CleanupTask("transaction", Fails("transaction"))),
            _ => throw new InvalidOperationException("Unexpected transaction operation: " + method.Name)
        });
        var driver = Stub<IDriver>((method, _) => method.Name switch
        {
            "AsyncSession" => Stub<IAsyncSession>((sessionMethod, _) => sessionMethod.Name switch
            {
                "RunAsync" => Task.FromResult(cursor),
                "BeginTransactionAsync" => Task.FromResult(transaction),
                "DisposeAsync" => new ValueTask(CleanupTask("session", Fails("session"))),
                _ => throw new InvalidOperationException("Unexpected session operation: " + sessionMethod.Name)
            }),
            _ => throw new InvalidOperationException("Unexpected driver operation: " + method.Name)
        });
        await using var store = await RelateMindStore.OpenAsync(driver, new("workspace"));
        calls.Clear(); active = true;

        var error = await Record.ExceptionAsync(async () =>
        {
            if (uncertainCommit) await store.FindStaleAsync("rule", default);
            else await store.ReadDecisionAsync(new("workspace", "session"), "rule", default);
        });

        Assert.Same(operationFails ? primary : cleanupErrors[cleanup == "all" ? "transaction" : cleanup], error);
        Assert.Equal(operationFails ? new[] { "rollback", "transaction", "session" } : new[] { "transaction", "session" }, calls);
        var failures = Assert.IsAssignableFrom<IReadOnlyList<string>>(error!.Data[CleanupKey]);
        var expected = cleanup == "all" ? new[] { "transaction.rollback", "transaction.dispose", "session.dispose" }
            : new[] { cleanup switch { "rollback" => "transaction.rollback", "transaction" => "transaction.dispose", _ => "session.dispose" } };
        Assert.Equal(expected.Where(stage => operationFails || stage != "transaction.rollback"), failures.Select(item => item.Split(':')[0]));
        Assert.All(failures, item => Assert.DoesNotContain("controlled", item, StringComparison.Ordinal));

        // A cleanup failure must still release admission for the next operation.
        failing = false; cleanupEnabled = false; calls.Clear();
        Assert.Empty(await store.FindStaleAsync("rule", default));

        Task CleanupTask(string stage, bool fail)
        {
            if (active) calls.Add(stage);
            return fail ? Task.FromException(cleanupErrors[stage]) : Task.CompletedTask;
        }
    }

    [Fact]
    public async Task ProcessCancellationRemainsPrimaryWhenStopAndReapFailAndEveryCleanupStageIsAttempted()
    {
        var calls = new List<string>();
        Process? owned = null;
        using var canceled = new CancellationTokenSource();
        canceled.CancelAfter(TimeSpan.FromMilliseconds(500));
        OperationCanceledException? original = null;
        try
        {
            var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => GitWorkspaceDiscovery.ProcessAsync(
                WaitingChild(), null, 4096, TimeSpan.FromSeconds(10), canceled.Token, cleanup: new(
                    HasExited: child => { owned = Process.GetProcessById(child.Id); calls.Add("inspect"); return false; },
                    Stop: child => { calls.Add("stop"); throw new IOException("controlled-stop-error"); },
                    Reap: child => { calls.Add("reap"); return Task.FromException(new IOException("controlled-reap-error")); })));
            original = error;
            Assert.True(error.CancellationToken.IsCancellationRequested);
            Assert.Equal(new[] { "inspect", "stop", "reap" }, calls);
            var failures = Assert.IsAssignableFrom<IReadOnlyList<string>>(error.Data[CleanupKey]);
            Assert.Equal(new[] { "process.stop", "process.reap" }, failures.Select(item => item.Split(':')[0]));
            var observation = Assert.IsType<LocalProcessFailureObservation>(LocalProcessFailureObservation.TryRead(error));
            Assert.False(observation.CleanupJoined);
            Assert.DoesNotContain(failures, value => value.Contains("controlled", StringComparison.Ordinal));
        }
        finally
        {
            // Injected stop failures intentionally leave the real owned child for this fixture to settle.
            if (owned is not null)
            {
                try { if (!owned.HasExited) owned.Kill(entireProcessTree: true); }
                finally { await owned.WaitForExitAsync(); owned.Dispose(); }
            }
        }
        Assert.NotNull(original);
    }

    [Fact]
    public async Task SuccessfulProcessCannotPublishSuccessWhenItsCleanupFails()
    {
        var primary = new IOException("controlled-reap-error");
        var start = new ProcessStartInfo(Path.Combine(new DirectoryInfo(System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory())
            .Parent!.Parent!.Parent!.FullName, OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet"))
        { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add("--version");
        var error = await Assert.ThrowsAsync<IOException>(() => GitWorkspaceDiscovery.ProcessAsync(start, null, 4096,
            TimeSpan.FromSeconds(10), default, cleanup: new(child => child.HasExited,
                child => child.Kill(entireProcessTree: true), _ => Task.FromException(primary))));
        Assert.Same(primary, error);
        Assert.Equal("process.reap:System.IO.IOException", Assert.Single(Assert.IsAssignableFrom<IReadOnlyList<string>>(error.Data[CleanupKey])));
    }

    private static ProcessStartInfo WaitingChild()
    {
        var start = new ProcessStartInfo(OperatingSystem.IsWindows()
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "ping.exe") : "/bin/sleep")
        { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var arg in OperatingSystem.IsWindows() ? new[] { "-n", "30", "127.0.0.1" } : new[] { "30" })
            start.ArgumentList.Add(arg);
        return start;
    }

    private static T Stub<T>(Func<MethodInfo, object?[]?, object?> invoke) where T : class
    {
        var proxy = DispatchProxy.Create<T, DriverProxy>();
        ((DriverProxy)(object)proxy).Handler = invoke;
        return proxy;
    }

    public class DriverProxy : DispatchProxy
    {
        public Func<MethodInfo, object?[]?, object?> Handler { get; set; } = null!;
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => Handler(targetMethod!, args);
    }

    private sealed class EmptyRecords : IAsyncEnumerator<IRecord>
    {
        public IRecord Current => throw new InvalidOperationException("The controlled cursor is empty.");
        public ValueTask<bool> MoveNextAsync() => ValueTask.FromResult(false);
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
