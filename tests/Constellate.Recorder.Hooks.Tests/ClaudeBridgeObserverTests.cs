using System.Diagnostics;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Shared;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class ClaudeBridgeObserverTests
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

    private static async Task Publish<T>(string directory, string name, T value)
    { var pending = Path.Combine(directory, name + ".pending"); await File.WriteAllBytesAsync(pending, JsonSerializer.SerializeToUtf8Bytes(value)); File.Move(pending, Path.Combine(directory, name), false); }
    private static async Task Join(Process child, Task stdout, Task stderr, Task original)
    {
        try { if (!child.HasExited) child.Kill(); } catch { }
        await child.WaitForExitAsync(); await Task.WhenAll(stdout, stderr);
        try { await original; } catch { }
    }
}
