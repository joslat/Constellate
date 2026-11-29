using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Xunit.Abstractions;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Shared;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class ClaudeBridgeObserverTests(ITestOutputHelper diagnostics)
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CreationMatchedOriginalExitIsIndependentOfNormalDisposalAck(bool ack)
    {
        var launch = await StandardCliLaunch.PrepareAsync(ClaudeCaptureTests.LaunchOptions("fail"));
        using var child = Process.Start(launch.StartInfo())!;
        var stdout = child.StandardOutput.ReadToEndAsync(); var stderr = child.StandardError.ReadToEndAsync();
        var identity = new CliBridgeIdentity(Path.GetFileName(launch.Directory), child.Id, CliProcessCreation.Read(child));
        var bound = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var settled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await Publish(launch.Directory, CliBridgeProtocol.StartFile, identity);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var original = CliBridgeObserver.ObserveAsync(new(launch.Directory, identity.Run, settled.Task), timeout.Token, () => bound.SetResult(), TimeSpan.FromSeconds(2));
        try
        {
            await bound.Task.WaitAsync(TimeSpan.FromSeconds(5));
            if (ack) await Publish(launch.Directory, CliBridgeProtocol.CompletionFile, new CliBridgeCompletion(identity, true));
            settled.SetResult(); child.StandardInput.Close();
            var facts = await original.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.True(facts.IdentityMatched && facts.ExitObserved && facts.OwnedClosed);
            Assert.Equal(3, facts.ExitCode); Assert.False(facts.StopRequested);
            Assert.Equal(ack ? true : (bool?)null, facts.DisposalAcknowledged);
        }
        finally { child.StandardInput.Close(); await Join(child, stdout, stderr, original); }
    }

    [Fact]
    public async Task StopAttemptFollowsCliSettlementAndStillJoinsTheSameOriginalExit()
    {
        var launch = await StandardCliLaunch.PrepareAsync(ClaudeCaptureTests.LaunchOptions("wait"));
        using var child = Process.Start(launch.StartInfo())!;
        var stdout = child.StandardOutput.ReadToEndAsync(); var stderr = child.StandardError.ReadToEndAsync();
        var identity = new CliBridgeIdentity(Path.GetFileName(launch.Directory), child.Id, CliProcessCreation.Read(child));
        await Publish(launch.Directory, CliBridgeProtocol.StartFile, identity);
        var settled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var bound = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var original = CliBridgeObserver.ObserveAsync(new(launch.Directory, identity.Run, settled.Task), CancellationToken.None, () => bound.SetResult(), TimeSpan.FromMilliseconds(20));
        try
        {
            await bound.Task.WaitAsync(TimeSpan.FromSeconds(5)); Assert.False(original.IsCompleted); Assert.False(child.HasExited);
            settled.SetResult(); var facts = await original.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.True(facts.StopRequested && facts.OwnedClosed); Assert.True(child.HasExited); Assert.NotNull(facts.ExitCode); Assert.Null(facts.DisposalAcknowledged);
        }
        finally { settled.TrySetResult(); await Join(child, stdout, stderr, original); }
    }

    [Fact]
    public async Task BoundCallerCancellationStillReturnsObservedClosureAfterOriginalCliSettlement()
    {
        var launch = await StandardCliLaunch.PrepareAsync(ClaudeCaptureTests.LaunchOptions("wait"));
        using var child = Process.Start(launch.StartInfo())!;
        var stdout = child.StandardOutput.ReadToEndAsync(); var stderr = child.StandardError.ReadToEndAsync();
        var originalExit = child.WaitForExitAsync();
        var identity = new CliBridgeIdentity(Path.GetFileName(launch.Directory), child.Id, CliProcessCreation.Read(child));
        await Publish(launch.Directory, CliBridgeProtocol.StartFile, identity);
        var settled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var bound = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var cancellation = new CancellationTokenSource();
        var original = CliBridgeObserver.ObserveAsync(new(launch.Directory, identity.Run, settled.Task), cancellation.Token,
            () => bound.TrySetResult(), TimeSpan.FromMilliseconds(20));
        try
        {
            await bound.Task.WaitAsync(TimeSpan.FromSeconds(5)); cancellation.Cancel();
            Assert.False(settled.Task.IsCompleted); Assert.False(original.IsCompleted);
            Assert.False(child.HasExited); Assert.False(originalExit.IsCompleted);
            settled.TrySetResult();
            var facts = await original.WaitAsync(TimeSpan.FromSeconds(10));
            await originalExit;
            Assert.True(originalExit.IsCompletedSuccessfully && child.HasExited);
            Assert.True(facts.IdentityMatched && facts.ExitObserved && facts.OwnedClosed);
            Assert.True(facts.StopRequested); Assert.Equal(child.ExitCode, facts.ExitCode);
            Assert.Null(facts.DisposalAcknowledged); // No completion signal was published.
        }
        finally
        {
            settled.TrySetResult(); child.StandardInput.Close();
            await Join(child, stdout, stderr, original); await originalExit;
        }
    }
    [Theory]
    [InlineData("run")]
    [InlineData("pid")]
    [InlineData("creation")]
    [InlineData("version")]
    [InlineData("platform")]
    [InlineData("empty")]
    [InlineData("oversized")]
    [InlineData("legacy")]
    [InlineData("stamp-type")]
    [InlineData("duplicate")]
    [InlineData("extra")]
    [InlineData("completion-identity")]
    public async Task InvalidFinalSignalNeverInventsOwnershipOrAcknowledgement(string mutation)
    {
        var launch = await StandardCliLaunch.PrepareAsync(ClaudeCaptureTests.LaunchOptions("wait"));
        using var child = Process.Start(launch.StartInfo())!;
        var stdout = child.StandardOutput.ReadToEndAsync(); var stderr = child.StandardError.ReadToEndAsync();
        var identity = new CliBridgeIdentity(Path.GetFileName(launch.Directory), child.Id, CliProcessCreation.Read(child));
        var value = identity with { Run = mutation == "run" ? "standard-cli-" + Guid.NewGuid().ToString("N") : identity.Run,
            Pid = mutation == "pid" ? int.MaxValue : identity.Pid,
            CreationStamp = mutation switch
            {
                "creation" => identity.CreationStamp + "1",
                "version" => identity.CreationStamp.Replace("v2:", "v1:", StringComparison.Ordinal),
                "platform" => "v2:unknown:1",
                "empty" => "",
                "oversized" => new string('x', CliBridgeProtocol.MaxCreationStampCharacters + 1),
                _ => identity.CreationStamp
            } };
        var json = JsonSerializer.Serialize(value);
        if (mutation == "legacy") json = JsonSerializer.Serialize(new { identity.Run, identity.Pid, CreationTicks = 1L });
        if (mutation == "stamp-type") json = JsonSerializer.Serialize(new { identity.Run, identity.Pid, CreationStamp = 1 });
        if (mutation == "duplicate") json = json.Insert(1, "\"Pid\":1,");
        if (mutation == "extra") json = json.Insert(1, "\"unknown\":true,");
        await File.WriteAllTextAsync(Path.Combine(launch.Directory, CliBridgeProtocol.StartFile), json);
        if (mutation == "completion-identity") await Publish(launch.Directory, CliBridgeProtocol.CompletionFile, new CliBridgeCompletion(identity with { CreationStamp = identity.CreationStamp + "1" }, true));
        var original = CliBridgeObserver.ObserveAsync(new(launch.Directory, identity.Run, Task.CompletedTask), CancellationToken.None, null, TimeSpan.FromMilliseconds(20));
        try
        {
            await Assert.ThrowsAsync<InvalidDataException>(() => original.WaitAsync(TimeSpan.FromSeconds(10)));
            if (mutation != "completion-identity") Assert.False(child.HasExited); // Malformed identity grants no stop ownership.
        }
        finally { await Join(child, stdout, stderr, original); }
    }

    [Fact]
    public async Task CompletionWithoutObservedStartCannotAdoptAProcess()
    {
        var launch = await StandardCliLaunch.PrepareAsync(ClaudeCaptureTests.LaunchOptions("fail"));
        await Publish(launch.Directory, CliBridgeProtocol.CompletionFile, new CliBridgeCompletion(new(Path.GetFileName(launch.Directory), 1, "v2:unknown:1"), true));
        var facts = await CliBridgeObserver.ObserveAsync(new(launch.Directory, Path.GetFileName(launch.Directory), Task.CompletedTask), CancellationToken.None);
        Assert.False(facts.IdentityMatched || facts.ExitObserved || facts.StopRequested); Assert.Null(facts.ExitCode); Assert.Null(facts.DisposalAcknowledged);
    }


    [Theory]
    [InlineData(false, 0x00010000u, true)]
    [InlineData(false, 0x40000000u, false)]
    [InlineData(true, 0x00010000u, true)]
    [InlineData(true, 0x40000000u, false)]
    public async Task PublishedSignalsAdmitDeleteOnlyHandlesButRefuseWriters(bool completionSignal, uint access, bool readable)
    {
        if (!OperatingSystem.IsWindows()) return;
        var launch = await StandardCliLaunch.PrepareAsync(ClaudeCaptureTests.LaunchOptions("fail"));
        using var child = Process.Start(launch.StartInfo())!;
        var stdout = child.StandardOutput.ReadToEndAsync(); var stderr = child.StandardError.ReadToEndAsync();
        var originalChildExit = child.WaitForExitAsync();
        var identity = new CliBridgeIdentity(Path.GetFileName(launch.Directory), child.Id, CliProcessCreation.Read(child));
        var bound = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var settled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        Task<ClaudeBridgeExitFacts>? original = null; var bindings = 0;
        try
        {
            if (completionSignal)
            {
                await Publish(launch.Directory, CliBridgeProtocol.StartFile, identity);
                original = Observe();
                await Task.WhenAny(bound.Task, original).WaitAsync(TimeSpan.FromSeconds(5));
                if (original.IsCompleted) await original; // Surface a real observer failure rather than a gate timeout.
                await bound.Task;
            }
            var name = completionSignal ? CliBridgeProtocol.CompletionFile : CliBridgeProtocol.StartFile;
            var pendingName = name + ".held-pending";
            object signal = completionSignal ? new CliBridgeCompletion(identity, true) : identity;
            await Publish(launch.Directory, pendingName, signal); // Complete pending bytes, writer already closed.
            var pending = Path.Combine(launch.Directory, pendingName);
            var path = Path.Combine(launch.Directory, name);
            var bytes = await File.ReadAllBytesAsync(pending);
            using var holder = CreateFileW(pending, access, 0x00000005, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (holder.IsInvalid) throw new Win32Exception(Marshal.GetLastWin32Error());
            File.Move(pending, path, overwrite: false);
            Assert.False(File.Exists(pending));
            original ??= Observe();

            if (!completionSignal && !readable)
            {
                var error = await Assert.ThrowsAsync<IOException>(() => original.WaitAsync(TimeSpan.FromSeconds(5)));
                Assert.Equal(32, error.HResult & 0xffff);
                Assert.Equal(0, bindings);
                Assert.False(bound.Task.IsCompleted);
                Assert.False(child.HasExited); // A write-locked identity granted no stop ownership.
            }
            else
            {
                await Task.WhenAny(bound.Task, original).WaitAsync(TimeSpan.FromSeconds(5));
                if (original.IsCompleted) await original;
                await bound.Task;
                Assert.Equal(1, bindings);
                Assert.False(settled.Task.IsCompleted);
                Assert.False(original.IsCompleted);
                Assert.False(child.HasExited);
                Assert.False(originalChildExit.IsCompleted);
                if (!completionSignal)
                    await Publish(launch.Directory, CliBridgeProtocol.CompletionFile, new CliBridgeCompletion(identity, true));
                settled.SetResult();
                child.StandardInput.Close();
                if (readable)
                {
                    var facts = await original.WaitAsync(TimeSpan.FromSeconds(10));
                    Assert.True(facts.IdentityMatched && facts.ExitObserved && facts.OwnedClosed);
                    Assert.Equal(3, facts.ExitCode);
                    Assert.True(facts.DisposalAcknowledged);
                    Assert.False(facts.StopRequested);
                }
                else
                {
                    var error = await Assert.ThrowsAsync<IOException>(() => original.WaitAsync(TimeSpan.FromSeconds(10)));
                    Assert.Equal(32, error.HResult & 0xffff); // Completion refusal does not erase the already-bound identity.
                }
                await originalChildExit; // Join this original wait too; distinct completion callbacks may be scheduled separately.
                Assert.True(originalChildExit.IsCompletedSuccessfully);
                Assert.True(child.HasExited); Assert.Equal(3, child.ExitCode);
            }
            Assert.False(holder.IsClosed);
            holder.Dispose();
            Assert.Equal(bytes, await File.ReadAllBytesAsync(path));
        }
        catch (IOException error)
        {
            diagnostics.WriteLine($"Published signal read failed: completion={completionSignal}, access=0x{access:X8}, Win32={error.HResult & 0xffff}.");
            throw;
        }
        finally
        {
            settled.TrySetResult(); child.StandardInput.Close();
            await Join(child, stdout, stderr, original ?? Task.CompletedTask);
        }

        Task<ClaudeBridgeExitFacts> Observe() => CliBridgeObserver.ObserveAsync(
            new(launch.Directory, identity.Run, settled.Task), timeout.Token,
            () => { Interlocked.Increment(ref bindings); bound.TrySetResult(); }, TimeSpan.FromSeconds(2));
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, ExactSpelling = true)]
    private static extern SafeFileHandle CreateFileW(string path, uint access, uint sharing,
        IntPtr securityAttributes, uint creationDisposition, uint flagsAndAttributes, IntPtr template);

    private static async Task Publish<T>(string directory, string name, T value)
    { var pending = Path.Combine(directory, name + ".pending"); await File.WriteAllBytesAsync(pending, JsonSerializer.SerializeToUtf8Bytes(value)); File.Move(pending, Path.Combine(directory, name), false); }
    private static async Task Join(Process child, Task stdout, Task stderr, Task original)
    {
        try { if (!child.HasExited) child.Kill(); } catch { }
        await child.WaitForExitAsync(); await Task.WhenAll(stdout, stderr);
        try { await original; } catch { }
    }
}
