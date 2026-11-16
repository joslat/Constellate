using System.Text;
using Xunit;

namespace Constellate.Store.Relate.Tests;

public sealed class ReadbackCdbOutputTests
{
    private static void Feed(ReadbackCdbOutput output, string text) => output.Accept(Encoding.ASCII.GetBytes(text), stdout: true);
    private const string Event = "CONSTELLATE_DEBUG_READY\nCONSTELLATE_AV_BEGIN\nExceptionCode: c0000005 (Access violation)\n00 relate_windows_amd64+0x123\n01 ntdll!RtlUserThreadStart+0x21\nCONSTELLATE_AV_END\n";

    [Fact]
    public async Task CapturesOnlyExceptionAndCleanBoundedFrames()
    {
        var output = new ReadbackCdbOutput();
        Feed(output, Event);
        Assert.True(output.Ready.Task.IsCompletedSuccessfully);
        Assert.True(await output.Ready.Task);
        Assert.Equal("Native crash capture: attached; exception 0xC0000005\n#00 relate_windows_amd64+0x123\n#01 ntdll!RtlUserThreadStart+0x21", output.Report);
    }

    [Fact]
    public void ArbitraryDebuggerTextAddressesArgumentsRegistersAndPathsNeverAppear()
    {
        var output = new ReadbackCdbOutput();
        Feed(output, "token-before-secret\nCONSTELLATE_DEBUG_READY\nCONSTELLATE_AV_BEGIN\nExceptionCode: c0000005 (Access violation)\nExceptionAddress: 00007ff123456789 (C:\\private\\secret.cs)\nrax=token-register-secret\n00 ntdll!Func(token-argument-secret)\n00 C:\\private\\secret.dll!Func+0x1\n00 ntdll!Good+0x1 C:\\private\\secret.cs:5\n00 ntdll!Good+0x1\nCONSTELLATE_AV_END\ntoken-after-secret\n");
        Assert.Equal("Native crash capture: attached; exception 0xC0000005\n#00 ntdll!Good+0x1", output.Report);
        Assert.DoesNotContain("secret", output.Report, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SplitInputAndCrLfAreHandledWithoutAcceptingEchoedCommands()
    {
        var output = new ReadbackCdbOutput();
        Feed(output, "0:000> .echo CONSTELLATE_DEBUG_READY\n");
        Assert.False(output.Ready.Task.IsCompleted);
        foreach (var character in Event.Replace("\n", "\r\n", StringComparison.Ordinal))
            Feed(output, character.ToString());
        Assert.Contains("exception 0xC0000005", output.Report);
    }

    [Theory]
    [InlineData("CONSTELLATE_DEBUG_READY\nCONSTELLATE_AV_BEGIN\n00 ntdll!Good+0x1\nCONSTELLATE_AV_END\n")]
    [InlineData("CONSTELLATE_DEBUG_READY\nCONSTELLATE_AV_BEGIN\nExceptionCode: c0000005 (Access violation)\n00 00007ff123456789\nCONSTELLATE_AV_END\n")]
    [InlineData("CONSTELLATE_DEBUG_READY\nCONSTELLATE_AV_BEGIN\nExceptionCode: c0000005 (Access violation)\n00 ntdll!Good+0x1\n")]
    [InlineData("CONSTELLATE_DEBUG_READY\nCONSTELLATE_AV_BEGIN\nExceptionCode: c0000005 (Access violation)\n01 ntdll!Good+0x1\nCONSTELLATE_AV_END\n")]
    public void IncompleteOrUnusableCaptureNeverClaimsAStack(string text)
    {
        var output = new ReadbackCdbOutput();
        Feed(output, text);
        Assert.Contains("not reported", output.Report);
        Assert.DoesNotContain("#", output.Report);
    }

    [Fact]
    public void OverflowOfEitherStreamInvalidatesEvenPreviouslyCompleteCapture()
    {
        var output = new ReadbackCdbOutput();
        Feed(output, Event);
        output.Accept(new byte[ReadbackCdbOutput.InputLimit], stdout: false);
        Assert.Equal("Native crash capture: not reported (output-limit).", output.Report);
        Feed(output, Event);
        Assert.Equal("Native crash capture: not reported (output-limit).", output.Report);
    }

    [Fact]
    public void LongLineIsDiscardedAndReportCannotExceedEightKiBOrThirtyTwoFrames()
    {
        var output = new ReadbackCdbOutput();
        Feed(output, new string('X', 2048) + "\nCONSTELLATE_DEBUG_READY\nCONSTELLATE_AV_BEGIN\nExceptionCode: c0000005 (Access violation)\n");
        for (var frame = 0; frame < 40; frame++)
            Feed(output, $"{frame:x2} {new string('m', 64)}!{new string('s', 128)}+0x123456789abcdef0\n");
        Feed(output, "CONSTELLATE_AV_END\n");
        Assert.Equal(32, output.Report.Split('\n').Count(line => line.StartsWith('#')));
        Assert.True(Encoding.UTF8.GetByteCount(output.Report) <= ReadbackCdbOutput.ReportLimit);
    }

    [Fact]
    public async Task EndBeforeReadinessSettlesWithoutLeakingUnknownFailureText()
    {
        var output = new ReadbackCdbOutput();
        Feed(output, "C:\\private\\token-secret\n");
        output.EndOutput();
        Assert.True(output.Ready.Task.IsCompletedSuccessfully);
        Assert.False(await output.Ready.Task);
        Assert.Contains("not reported", output.Report);
    }
}
