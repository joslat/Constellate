using System.Diagnostics;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Shared;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed class OwnedBridgeProducerTests
{
    [Fact]
    public async Task ProducerPublishesCompletePrivateIdentityBeforeServingAndAcknowledgesOnlyNormalReturn()
    {
        await using var run = await Run.CreateAsync();
        var entered = false;
        await OwnedStdioBridge.RunCoreAsync(run.Connection, async (path, _) =>
        {
            entered = true;
            Assert.Equal(run.Connection, path);
            var identity = await ReadAsync<CliBridgeIdentity>(run.PathFor(CliBridgeProtocol.StartFile));
            using var self = Process.GetCurrentProcess();
            Assert.Equal(Path.GetFileName(run.Directory), identity.Run);
            Assert.Equal(self.Id, identity.Pid);
            Assert.Equal(CliProcessCreation.Read(self), identity.CreationStamp);
            Assert.False(File.Exists(run.PathFor(CliBridgeProtocol.CompletionFile)));
            Assert.Empty(Directory.GetFiles(run.Directory, "*.pending"));
        }, CancellationToken.None);
        Assert.True(entered);
        Assert.False(File.Exists(run.PathFor(BridgeFailureState.FileName)));
        var start = await ReadAsync<CliBridgeIdentity>(run.PathFor(CliBridgeProtocol.StartFile));
        var completion = await ReadAsync<CliBridgeCompletion>(run.PathFor(CliBridgeProtocol.CompletionFile));
        Assert.Equal(start, completion.Identity);
        Assert.True(completion.Disposed);
        Assert.Empty(Directory.GetFiles(run.Directory, "*.pending"));
        foreach (var name in new[] { CliBridgeProtocol.StartFile, CliBridgeProtocol.CompletionFile })
        {
            var path = run.PathFor(name);
            Assert.InRange(new FileInfo(path).Length, 1, CliBridgeProtocol.MaxSignalBytes);
            Assert.DoesNotContain("synthetic-descriptor-value", await File.ReadAllTextAsync(path), StringComparison.Ordinal);
            using var document = JsonDocument.Parse(await File.ReadAllBytesAsync(path));
            var signalIdentity = name == CliBridgeProtocol.StartFile ? document.RootElement : document.RootElement.GetProperty("Identity");
            Assert.Equal(start.CreationStamp, signalIdentity.GetProperty("CreationStamp").GetString());
            Assert.False(signalIdentity.TryGetProperty("CreationTicks", out _));
            if (OperatingSystem.IsWindows())
            {
                using var current = WindowsIdentity.GetCurrent();
                var rules = new FileInfo(path).GetAccessControl(AccessControlSections.Access)
                    .GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>().ToArray();
                Assert.True(rules.Length == 1 && rules[0].IdentityReference.Equals(current.User), "bridge_signal_not_private");
            }
        }
    }

    [Fact]
    public async Task ServingFailureRetainsOriginalErrorAndNeverAcknowledgesDisposal()
    {
        await using var run = await Run.CreateAsync();
        var original = new IOException("synthetic-secret https://private.invalid/ controlled-serve-fault");
        var error = await Record.ExceptionAsync(() => OwnedStdioBridge.RunCoreAsync(run.Connection,
            (_, _) => Task.FromException(original), CancellationToken.None));
        Assert.Same(original, error);
        var start = await ReadAsync<CliBridgeIdentity>(run.PathFor(CliBridgeProtocol.StartFile));
        var completion = await ReadAsync<CliBridgeCompletion>(run.PathFor(CliBridgeProtocol.CompletionFile));
        Assert.Equal(start, completion.Identity);
        Assert.False(completion.Disposed);
        Assert.Equal("{\"Phase\":\"downstream-or-lifecycle\",\"Category\":\"io\"}",
            await File.ReadAllTextAsync(run.PathFor(BridgeFailureState.FileName)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DiagnosticConflictPreservesPriorEvidenceAndTheOriginalError(bool directory)
    {
        await using var run = await Run.CreateAsync();
        var path = run.PathFor(BridgeFailureState.FileName);
        if (directory) System.IO.Directory.CreateDirectory(path);
        else await File.WriteAllTextAsync(path, "prior diagnostic bytes");
        var original = new IOException("synthetic-private-fault");
        Assert.Same(original, await Record.ExceptionAsync(() => OwnedStdioBridge.RunCoreAsync(run.Connection,
            (_, _) => Task.FromException(original), CancellationToken.None)));
        if (directory) Assert.True(System.IO.Directory.Exists(path));
        else Assert.Equal("prior diagnostic bytes", await File.ReadAllTextAsync(path));
        Assert.False((await ReadAsync<CliBridgeCompletion>(run.PathFor(CliBridgeProtocol.CompletionFile))).Disposed);
        Assert.Empty(System.IO.Directory.GetFiles(run.Directory, "*.pending"));
    }

    [Fact]
    public async Task CleanupReplacementCannotBeMisreportedAsTheEarlierOperation()
    {
        await using var run = await Run.CreateAsync();
        var failure = new BridgeFailureState();
        var operation = new InvalidDataException("synthetic-private-operation");
        var cleanup = new IOException("synthetic-private-cleanup");
        Assert.Same(cleanup, await Record.ExceptionAsync(() => OwnedStdioBridge.RunCoreAsync(run.Connection,
            (_, _) =>
            {
                using var resource = new FailingCleanup(cleanup);
                failure.Observe(BridgeFailurePhase.Catalogue, operation);
                throw operation;
            }, CancellationToken.None, failure)));
        Assert.Equal("{\"Phase\":\"downstream-or-lifecycle\",\"Category\":\"io\"}",
            await File.ReadAllTextAsync(run.PathFor(BridgeFailureState.FileName)));
        Assert.False((await ReadAsync<CliBridgeCompletion>(run.PathFor(CliBridgeProtocol.CompletionFile))).Disposed);
    }

    private sealed class FailingCleanup(Exception error) : IDisposable
    {
        public void Dispose() => throw error;
    }

    [Theory]
    [InlineData(CliBridgeProtocol.StartFile)]
    [InlineData(CliBridgeProtocol.CompletionFile)]
    [InlineData("bridge-owner.lock")]
    public async Task StaleSignalsOrAttemptMarkerAreNeverOverwrittenOrAdopted(string name)
    {
        await using var run = await Run.CreateAsync();
        var path = run.PathFor(name); const string before = "owned prior bytes";
        await File.WriteAllTextAsync(path, before);
        var called = false;
        var error = await Record.ExceptionAsync(() => OwnedStdioBridge.RunCoreAsync(run.Connection,
            (_, _) => { called = true; return Task.CompletedTask; }, CancellationToken.None));
        if (name == "bridge-owner.lock") Assert.IsAssignableFrom<IOException>(error);
        else Assert.IsType<InvalidDataException>(error);
        Assert.False(called);
        Assert.Equal(before, await File.ReadAllTextAsync(path));
    }

    [Fact]
    public async Task ConcurrentSecondInvocationCannotServeOrChangeTheFirstIdentity()
    {
        await using var run = await Run.CreateAsync();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = OwnedStdioBridge.RunCoreAsync(run.Connection, async (_, _) => { entered.SetResult(); await release.Task; }, CancellationToken.None);
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
            var before = await File.ReadAllBytesAsync(run.PathFor(CliBridgeProtocol.StartFile));
            await Assert.ThrowsAsync<InvalidDataException>(() => OwnedStdioBridge.RunCoreAsync(run.Connection,
                (_, _) => throw new InvalidOperationException("peer_must_not_serve"), CancellationToken.None));
            Assert.Equal(before, await File.ReadAllBytesAsync(run.PathFor(CliBridgeProtocol.StartFile)));
        }
        finally { release.TrySetResult(); await first; }
    }

    [Fact]
    public async Task CompletionConflictRetainsLaterBytesAndCannotBecomeSuccess()
    {
        await using var run = await Run.CreateAsync();
        const string later = "unapproved later marker";
        await Assert.ThrowsAnyAsync<IOException>(() => OwnedStdioBridge.RunCoreAsync(run.Connection, async (_, _) =>
            await File.WriteAllTextAsync(run.PathFor(CliBridgeProtocol.CompletionFile), later), CancellationToken.None));
        Assert.Equal(later, await File.ReadAllTextAsync(run.PathFor(CliBridgeProtocol.CompletionFile)));
    }

    [Theory]
    [InlineData("missing-ignore")]
    [InlineData("non-private")]
    [InlineData("wrong-leaf")]
    [InlineData("wrong-run")]
    public async Task UnownedOrChangedRunShapeIsRefusedBeforeMetadata(string mutation)
    {
        await using var run = await Run.CreateAsync();
        var connection = run.Connection;
        switch (mutation)
        {
            case "missing-ignore": File.Delete(run.PathFor(".gitignore")); break;
            case "wrong-leaf": connection = run.PathFor("other.json"); await File.WriteAllTextAsync(connection, "{}"); break;
            case "wrong-run":
                connection = Path.Combine(run.Repository.Root, "connection.json"); await File.WriteAllTextAsync(connection, "{}"); break;
            case "non-private":
                if (OperatingSystem.IsWindows())
                {
                    var security = new DirectoryInfo(run.Directory).GetAccessControl(AccessControlSections.Access);
                    security.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.WorldSid, null),
                        FileSystemRights.ReadAndExecute, AccessControlType.Allow));
                    new DirectoryInfo(run.Directory).SetAccessControl(security);
                }
                else File.SetUnixFileMode(run.Directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead);
                break;
        }
        var called = false;
        var error = await Record.ExceptionAsync(() => OwnedStdioBridge.RunCoreAsync(connection,
            (_, _) => { called = true; return Task.CompletedTask; }, CancellationToken.None));
        if (mutation == "missing-ignore") Assert.IsAssignableFrom<IOException>(error);
        else Assert.IsType<InvalidDataException>(error);
        Assert.False(called);
        Assert.False(File.Exists(run.PathFor(CliBridgeProtocol.StartFile)));
        Assert.False(File.Exists(run.PathFor(CliBridgeProtocol.CompletionFile)));
        Assert.False(File.Exists(run.PathFor(BridgeFailureState.FileName)));
    }

    [Fact]
    public async Task RedirectedRunCannotPublishIntoItsOwnedDecoy()
    {
        if (!OperatingSystem.IsWindows()) return;
        await using var run = await Run.CreateAsync();
        var alias = Path.Combine(run.Repository.Root, CliBridgeProtocol.RunPrefix + Guid.NewGuid().ToString("N"));
        await run.Repository.JunctionAsync(alias, run.Directory);
        try
        {
            await Assert.ThrowsAsync<InvalidDataException>(() => OwnedStdioBridge.RunCoreAsync(Path.Combine(alias, "connection.json"),
                (_, _) => throw new InvalidOperationException("redirect_must_not_serve"), CancellationToken.None));
            Assert.False(File.Exists(run.PathFor(CliBridgeProtocol.StartFile)));
        }
        finally { System.IO.Directory.Delete(alias); } // Only the positively owned junction, never its target.
    }

    private static async Task<T> ReadAsync<T>(string path) =>
        JsonSerializer.Deserialize<T>(await File.ReadAllBytesAsync(path), SceneEventJson.Options)!;

    private sealed class Run(WorkspaceInitializationTests.Repository repository, string directory) : IAsyncDisposable
    {
        internal WorkspaceInitializationTests.Repository Repository { get; } = repository;
        internal string Directory { get; } = directory;
        internal string Connection => PathFor("connection.json");
        internal string PathFor(string name) => Path.Combine(Directory, name);
        internal static async Task<Run> CreateAsync()
        {
            var repository = await WorkspaceInitializationTests.Repository.CreateAsync();
            try
            {
                var directory = Path.Combine(repository.Root, CliBridgeProtocol.RunPrefix + Guid.NewGuid().ToString("N"));
                if (OperatingSystem.IsWindows())
                {
                    using var current = WindowsIdentity.GetCurrent();
                    var security = new DirectorySecurity(); security.SetAccessRuleProtection(true, false);
                    security.AddAccessRule(new FileSystemAccessRule(current.User!, FileSystemRights.FullControl,
                        InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
                    new DirectoryInfo(directory).Create(security);
                }
                else System.IO.Directory.CreateDirectory(directory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                var run = new Run(repository, directory);
                await File.WriteAllTextAsync(run.PathFor(".gitignore"), "*\n");
                await File.WriteAllTextAsync(run.Connection, "{\"fixture\":\"synthetic-descriptor-value\"}");
                return run;
            }
            catch { await repository.DisposeAsync(); throw; }
        }
        public ValueTask DisposeAsync() => Repository.DisposeAsync();
    }
}
