using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Constellate.Mind.Host;
using Constellate.Shared;
using Microsoft.Win32.SafeHandles;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class StandardCliQualificationSharingTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData(0x00010000u, true)] // DELETE access held across publication.
    [InlineData(0x40000000u, false)] // GENERIC_WRITE must still prevent observer admission.
    public async Task PublishedIdentityAdmitsDeleteOnlyHolderButRefusesActiveWriter(uint access, bool readable)
    {
        if (!OperatingSystem.IsWindows()) return; // Native Windows sharing semantics only.
        var launch = await StandardCliLaunch.PrepareAsync(new(StandardCliHarness.ClaudeCode,
            StandardCliRunTests.Dotnet(), StandardCliRunTests.Dotnet(), typeof(MindHost).Assembly.Location,
            Path.Combine(StandardCliRunTests.Checkout(), "tests", "Constellate.Recorder.Hooks.Tests", "obj", "standard-cli-private"),
            "qualification.rule", StandardCliProtocolTests.Binding())
        {
            ExecutablePrefix = [typeof(SyntheticCliProgram).Assembly.Location, "--synthetic-cli", "wait", "claude"]
        });
        await using var run = new OwnedStandardCliRun(launch);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var originalRun = run.ExecuteAsync(async ct =>
        {
            entered.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, ct);
        });
        StandardCliQualification.ObservedBridge? observed = null;
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.NotNull(run.ProcessId);
            using var child = Process.GetProcessById(run.ProcessId.Value);
            Assert.False(child.HasExited);
            var identity = new StandardCliQualification.BridgeIdentity(Path.GetFileName(launch.Directory),
                child.Id, CliProcessCreation.Read(child));
            var path = Path.Combine(launch.Directory, "bridge-start.json");
            var pending = path + ".published-pending";
            await StandardCliQualification.WriteNewAsync(pending, identity); // Fully written and closed.
            var originalBytes = await File.ReadAllBytesAsync(pending);
            using var holder = CreateFileW(pending, access, 0x00000005, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (holder.IsInvalid) throw new Win32Exception(Marshal.GetLastWin32Error());
            File.Move(pending, path, overwrite: false); // Keep the original access handle alive across rename.
            Assert.False(File.Exists(pending));
            if (readable)
            {
                try { observed = await StandardCliQualification.ObserveBridgeAsync(launch.Directory, originalRun, CancellationToken.None); }
                catch (IOException error)
                {
                    output.WriteLine($"Observer open failed with Win32 code {error.HResult & 0xffff}; access=0x{access:X8}.");
                    throw;
                }
                Assert.NotNull(observed);
                Assert.Equal(identity, observed.Identity);
                Assert.Equal(child.Id, observed.Process.Id);
                Assert.Equal(identity.CreationStamp, observed.MatchedCreationStamp);
                Assert.False(observed.Process.SafeHandle.IsClosed);
                Assert.False(observed.Process.HasExited);
                Assert.False(observed.OriginalExit.IsCompleted);
            }
            else
            {
                var error = await Assert.ThrowsAsync<IOException>(() =>
                    StandardCliQualification.ObserveBridgeAsync(launch.Directory, originalRun, CancellationToken.None));
                Assert.Equal(32, error.HResult & 0xffff); // ERROR_SHARING_VIOLATION, not a JSON/admission failure.
                output.WriteLine("Active WRITE-access holder remains refused with Win32 code 32.");
            }
            Assert.False(holder.IsClosed);
            holder.Dispose();
            Assert.Equal(originalBytes, await File.ReadAllBytesAsync(path));
        }
        finally
        {
            await run.DisposeAsync(); // Join the original owned child/callback/captures before releasing observation.
            if (observed is not null)
            {
                try
                {
                    var shutdown = await StandardCliQualification.CloseBridgeAsync(observed, launch.Directory);
                    Assert.True(shutdown.IdentityMatched && shutdown.ExitObserved && shutdown.OwnedClosed);
                    Assert.Null(shutdown.DisposalAcknowledged); // The wait fixture did not run a real bridge.
                    Assert.False(shutdown.StopRequested);
                    Assert.True(observed.OriginalExit.IsCompletedSuccessfully);
                }
                finally { observed.Process.Dispose(); }
            }
        }
        var result = await originalRun;
        Assert.True(result.ChildClosed && result.PipesDrained);
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, ExactSpelling = true)]
    private static extern SafeFileHandle CreateFileW(string path, uint access, uint sharing,
        IntPtr securityAttributes, uint creationDisposition, uint flagsAndAttributes, IntPtr template);
}
