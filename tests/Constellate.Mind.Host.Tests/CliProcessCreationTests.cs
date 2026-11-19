using System.Diagnostics;
using Constellate.Contracts;
using Constellate.Shared;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed class CliProcessCreationTests
{
    private const string Boot = "ca703e9f-3eaa-47e4-a4ba-6919b758b2c2";
    private const string OtherBoot = "78e5b34b-7148-4344-910c-a228563d28c1";

    [Theory]
    [InlineData("simple", "0")]
    [InlineData("worker with spaces", "123456789")]
    [InlineData("worker (job) with ) name", "18446744073709551615")]
    public void LinuxUsesField22AfterTheFinalCommandParenthesisWithoutWallClockConversion(string command, string counter)
    {
        var stamp = CliProcessCreation.Linux(42, Stat(command, counter), Boot + "\n");
        Assert.Equal("v2:linux:" + Boot + ":" + counter, stamp);
        Assert.Equal(stamp, CliProcessCreation.Linux(42, Stat(command, counter), Boot));
        Assert.InRange(stamp.Length, 1, CliBridgeProtocol.MaxCreationStampCharacters);
        Assert.NotEqual(stamp, CliProcessCreation.Linux(42, Stat(command, counter), OtherBoot));
        Assert.NotEqual(stamp, CliProcessCreation.Linux(42, Stat(command, counter == "0" ? "1" : "0"), Boot));
    }

    [Theory]
    [InlineData("wrong-pid")]
    [InlineData("nonpositive-pid")]
    [InlineData("padded-pid")]
    [InlineData("missing-close")]
    [InlineData("missing-separator")]
    [InlineData("short-fields")]
    [InlineData("invalid-state")]
    [InlineData("signed-counter")]
    [InlineData("padded-counter")]
    [InlineData("overflow-counter")]
    [InlineData("invalid-counter")]
    [InlineData("empty-boot")]
    [InlineData("uppercase-boot")]
    [InlineData("padded-boot")]
    [InlineData("extra-newline")]
    [InlineData("oversized-boot")]
    [InlineData("oversized-stat")]
    public void MalformedKernelIdentityCannotBecomeAStamp(string fault)
    {
        var pid = 42; var stat = Stat("worker (job)", "123"); var boot = Boot;
        switch (fault)
        {
            case "wrong-pid": pid = 43; break;
            case "nonpositive-pid": pid = 0; break;
            case "padded-pid": stat = "0" + stat; break;
            case "missing-close": stat = "42 (worker S " + new string('0', 30); break;
            case "missing-separator": stat = stat.Replace(") S", ")S", StringComparison.Ordinal); break;
            case "short-fields": stat = "42 (worker) S 0 0\n"; break;
            case "invalid-state": stat = stat.Replace(") S", ") SS", StringComparison.Ordinal); break;
            case "signed-counter": stat = Stat("worker", "+123"); break;
            case "padded-counter": stat = Stat("worker", "0123"); break;
            case "overflow-counter": stat = Stat("worker", "18446744073709551616"); break;
            case "invalid-counter": stat = Stat("worker", "1e3"); break;
            case "empty-boot": boot = Guid.Empty.ToString("D"); break;
            case "uppercase-boot": boot = Boot.ToUpperInvariant(); break;
            case "padded-boot": boot = " " + Boot; break;
            case "extra-newline": boot = Boot + "\n\n"; break;
            case "oversized-boot": boot = new string('a', 65); break;
            case "oversized-stat": stat = new string('a', 4097); break;
        }
        Assert.Throws<InvalidDataException>(() => CliProcessCreation.Linux(pid, stat, boot));
    }

    [Fact]
    public void SameOriginalHandleMatchesExactlyAndChangedCreationFactsFailClosed()
    {
        using var self = Process.GetCurrentProcess();
        var stamp = CliProcessCreation.Read(self);
        Assert.Equal(stamp, CliProcessCreation.Read(self)); Assert.True(CliProcessCreation.Matches(self, stamp));
        Assert.False(CliProcessCreation.Matches(self, ""));
        Assert.False(CliProcessCreation.Matches(self, new string('x', CliBridgeProtocol.MaxCreationStampCharacters + 1)));
        Assert.False(CliProcessCreation.Matches(self, stamp.Replace("v2:", "v1:", StringComparison.Ordinal)));
        var parts = stamp.Split(':');
        var wrongPlatform = (string[])parts.Clone(); wrongPlatform[1] = "unknown";
        Assert.False(CliProcessCreation.Matches(self, string.Join(':', wrongPlatform)));
        wrongPlatform[1] = OperatingSystem.IsLinux() ? "windows" : "linux";
        Assert.False(CliProcessCreation.Matches(self, string.Join(':', wrongPlatform)));
        if (OperatingSystem.IsLinux())
        {
            Assert.Equal("v2:linux:", stamp[..9]);
            var wrongBoot = (string[])parts.Clone(); wrongBoot[2] = parts[2] == Boot ? OtherBoot : Boot;
            Assert.False(CliProcessCreation.Matches(self, string.Join(':', wrongBoot)));
            var wrongCounter = (string[])parts.Clone(); wrongCounter[3] = parts[3] == "0" ? "1" : "0";
            Assert.False(CliProcessCreation.Matches(self, string.Join(':', wrongCounter)));
        }
        else
        {
            Assert.Equal(OperatingSystem.IsWindows() ? "v2:windows:" : "v2:macos:", string.Join(':', parts[..2]) + ":");
            var wrongTicks = (string[])parts.Clone(); wrongTicks[2] = "1";
            Assert.False(CliProcessCreation.Matches(self, string.Join(':', wrongTicks)));
        }
    }

    private static string Stat(string command, string counter) =>
        "42 (" + command + ") S " + string.Join(' ', Enumerable.Repeat("0", 18)) + " " + counter + " 0\n";
}
