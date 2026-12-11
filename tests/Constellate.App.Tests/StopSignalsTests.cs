using System.Runtime.InteropServices;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// SIGTERM and SIGHUP end the app the way closing its window does (the first run on a Mac, 11 December 2026: after SIGTERM the
/// app wrote no stop line and its Relate child kept running). The handler is called directly: no signal is sent to the test run.
/// </summary>
public sealed class StopSignalsTests
{
    [Theory]
    [InlineData(PosixSignal.SIGTERM)]
    [InlineData(PosixSignal.SIGHUP)]
    public void TheFirstStopSignalIsHeldAndCancelsTheRunLikeClosingTheWindow(PosixSignal signal)
    {
        using var cancellation = new CancellationTokenSource();
        using var stop = new StopSignals(cancellation, register: false);
        var context = new PosixSignalContext(signal);

        stop.Handle(context);

        Assert.True(context.Cancel, "the system must not end the process before the app has closed");
        Assert.True(cancellation.IsCancellationRequested);
    }

    [Fact]
    public void ASecondStopSignalIsLeftToTheSystemWhichEndsTheAppAtOnce()
    {
        using var cancellation = new CancellationTokenSource();
        using var stop = new StopSignals(cancellation, register: false);
        stop.Handle(new PosixSignalContext(PosixSignal.SIGTERM));

        var second = new PosixSignalContext(PosixSignal.SIGTERM);
        stop.Handle(second);

        Assert.False(second.Cancel);
    }

    [Fact]
    public void MacOsAndLinuxHandleTermAndHangUpWindowsNeither()
    {
        if (OperatingSystem.IsWindows()) Assert.Empty(StopSignals.Signals);
        else Assert.Equal(new[] { PosixSignal.SIGTERM, PosixSignal.SIGHUP }, StopSignals.Signals);
        using var cancellation = new CancellationTokenSource();
        using (new StopSignals(cancellation)) { } // Registering and releasing them throws on no system.
        Assert.False(cancellation.IsCancellationRequested);
    }
}
