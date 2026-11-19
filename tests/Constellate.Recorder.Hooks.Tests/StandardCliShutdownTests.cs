using System.Diagnostics;
using System.Text.Json;
using Constellate.Shared;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class StandardCliShutdownTests
{
    [Fact]
    public async Task AlreadyExitedOriginalClosesUsingItsRetainedAdmissionWithoutReopeningPid()
    {
        var launch = await PrepareAsync("fail");
        using var child = Process.Start(launch.StartInfo())!;
        var stdout = child.StandardOutput.ReadToEndAsync(); var stderr = child.StandardError.ReadToEndAsync();
        var observed = ObserveOwnChild(child, launch.Directory);
        try
        {
            child.StandardInput.Close();
            await observed.OriginalExit.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.True(child.HasExited);
            var shutdown = await StandardCliQualification.CloseBridgeAsync(observed, launch.Directory);
            Assert.True(shutdown.IdentityMatched && shutdown.ExitObserved && shutdown.OwnedClosed);
            Assert.Equal(3, shutdown.ExitCode); Assert.False(shutdown.StopRequested);
            Assert.Null(shutdown.DisposalAcknowledged);
        }
        finally { await JoinAsync(child, stdout, stderr); }
    }

    [Fact]
    public async Task ExactNonzeroExitWithoutAckClosesOwnedProcessWithoutClaimingGracefulDisposal()
    {
        var launch = await PrepareAsync("fail");
        using var child = Process.Start(launch.StartInfo())!;
        var stdout = child.StandardOutput.ReadToEndAsync(); var stderr = child.StandardError.ReadToEndAsync();
        var observed = ObserveOwnChild(child, launch.Directory);
        try
        {
            child.StandardInput.Close();
            var shutdown = await StandardCliQualification.CloseBridgeAsync(observed, launch.Directory);
            Assert.True(shutdown.IdentityMatched && shutdown.ExitObserved && shutdown.OwnedClosed);
            Assert.Equal(3, shutdown.ExitCode);
            Assert.Null(shutdown.DisposalAcknowledged);
            Assert.False(shutdown.StopRequested);
        }
        finally { await JoinAsync(child, stdout, stderr); }
    }

    [Fact]
    public async Task OwnerStopAttemptIsRecordedSeparatelyAndOriginalExitStillJoined()
    {
        var launch = await PrepareAsync("wait");
        using var child = Process.Start(launch.StartInfo())!;
        var stdout = child.StandardOutput.ReadToEndAsync(); var stderr = child.StandardError.ReadToEndAsync();
        var observed = ObserveOwnChild(child, launch.Directory);
        try
        {
            Assert.False(child.HasExited);
            var shutdown = await StandardCliQualification.CloseBridgeAsync(observed, launch.Directory, TimeSpan.FromMilliseconds(50));
            Assert.True(shutdown.StopRequested);
            Assert.True(shutdown.IdentityMatched && shutdown.ExitObserved && shutdown.OwnedClosed);
            Assert.True(child.HasExited);
            Assert.NotNull(shutdown.ExitCode);
            Assert.Null(shutdown.DisposalAcknowledged);
        }
        finally { await JoinAsync(child, stdout, stderr); }
    }

    [Fact]
    public async Task DisposalAckCannotSupplyMissingOriginalOwnership()
    {
        var launch = await PrepareAsync("fail");
        await WriteAckAsync(launch.Directory, new(Path.GetFileName(launch.Directory), 1, "v2:unknown:1"));
        var shutdown = await StandardCliQualification.CloseBridgeAsync(null, launch.Directory);
        Assert.False(shutdown.IdentityMatched || shutdown.ExitObserved || shutdown.OwnedClosed || shutdown.StopRequested);
        Assert.Null(shutdown.ExitCode);
        Assert.Null(shutdown.DisposalAcknowledged);
    }

    [Theory]
    [InlineData("run")]
    [InlineData("pid")]
    [InlineData("creation")]
    public async Task MismatchedOriginalIdentityCannotAdoptOrStopAProcessEvenWithAnAck(string mutation)
    {
        var launch = await PrepareAsync("wait");
        using var child = Process.Start(launch.StartInfo())!;
        var stdout = child.StandardOutput.ReadToEndAsync(); var stderr = child.StandardError.ReadToEndAsync();
        var observed = ObserveOwnChild(child, launch.Directory);
        var mismatch = observed.Identity with
        {
            Run = mutation == "run" ? "unrelated-run" : observed.Identity.Run,
            Pid = mutation == "pid" ? observed.Identity.Pid + 1 : observed.Identity.Pid,
            CreationStamp = mutation == "creation" ? observed.Identity.CreationStamp + "1" : observed.Identity.CreationStamp
        };
        try
        {
            await WriteAckAsync(launch.Directory, mismatch);
            var shutdown = await StandardCliQualification.CloseBridgeAsync(observed with { Identity = mismatch }, launch.Directory);
            Assert.False(shutdown.IdentityMatched || shutdown.ExitObserved || shutdown.OwnedClosed || shutdown.StopRequested);
            Assert.Null(shutdown.ExitCode);
            Assert.Null(shutdown.DisposalAcknowledged);
            Assert.False(child.HasExited);
        }
        finally { await JoinAsync(child, stdout, stderr); }
    }

    [Fact]
    public async Task MismatchedAckCannotEraseOriginalExitOrClaimDisposal()
    {
        var launch = await PrepareAsync("fail");
        using var child = Process.Start(launch.StartInfo())!;
        var stdout = child.StandardOutput.ReadToEndAsync(); var stderr = child.StandardError.ReadToEndAsync();
        var observed = ObserveOwnChild(child, launch.Directory);
        try
        {
            await WriteAckAsync(launch.Directory, observed.Identity with { CreationStamp = observed.Identity.CreationStamp + "1" });
            child.StandardInput.Close();
            var shutdown = await StandardCliQualification.CloseBridgeAsync(observed, launch.Directory);
            Assert.True(shutdown.IdentityMatched && shutdown.ExitObserved && shutdown.OwnedClosed);
            Assert.Equal(3, shutdown.ExitCode);
            Assert.False(shutdown.DisposalAcknowledged);
            Assert.False(shutdown.StopRequested);
        }
        finally { await JoinAsync(child, stdout, stderr); }
    }

    private static StandardCliQualification.ObservedBridge ObserveOwnChild(Process process, string directory)
    {
        _ = process.SafeHandle; // Direct Process.Start ownership, not discovery by name or a later PID snapshot.
        var stamp = CliProcessCreation.Read(process);
        return new(process, new(Path.GetFileName(directory), process.Id, stamp), stamp, process.WaitForExitAsync());
    }

    private static Task WriteAckAsync(string directory, StandardCliQualification.BridgeIdentity identity) =>
        File.WriteAllTextAsync(Path.Combine(directory, "bridge-complete.json"), JsonSerializer.Serialize(new { Identity = identity, Disposed = true }));

    private static async Task JoinAsync(Process process, Task stdout, Task stderr)
    {
        if (!process.HasExited) process.Kill();
        await process.WaitForExitAsync();
        await Task.WhenAll(stdout, stderr);
    }

    private static Task<StandardCliLaunch> PrepareAsync(string mode) => StandardCliLaunch.PrepareAsync(new(StandardCliHarness.Codex,
        StandardCliRunTests.Dotnet(), StandardCliRunTests.Dotnet(), typeof(SyntheticCliProgram).Assembly.Location,
        Path.Combine(StandardCliRunTests.Checkout(), "tests", "Constellate.Recorder.Hooks.Tests", "obj", "standard-cli-shutdown"),
        "qualification.rule", StandardCliProtocolTests.Binding())
    { ExecutablePrefix = [typeof(SyntheticCliProgram).Assembly.Location, "--synthetic-cli", mode, "codex"] });
}
