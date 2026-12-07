using System.Diagnostics;
using Constellate.Shared;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// The app started as a child process of a test. Its run log is off (CONSTELLATE_LOG=off), so a test's child never writes
/// into, or rotates, the real log folder (%LOCALAPPDATA%\Constellate\logs, ~/Library/Logs/Constellate): there the Mac run's
/// summary would read its stop line as a failure (docs/cross-platform/diagnostics.md). Every test that starts the app as a
/// process starts it here (<see cref="RunLogTests.EveryTestThatStartsTheAppAsAProcessStartsItThroughAppChild"/>).
/// </summary>
internal static class AppChild
{
    internal static ProcessStartInfo StartInfo(string dotnet, IEnumerable<string> args)
    {
        var start = new ProcessStartInfo(dotnet)
        { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add(typeof(Program).Assembly.Location);
        foreach (var argument in args) start.ArgumentList.Add(argument);
        start.Environment[RunLog.LevelVariable] = "off";
        return start;
    }

    /// <summary>The files in the real log folder, by name; empty when the folder does not exist.</summary>
    internal static string[] RealLogFolder()
    {
        var folder = Platform.Current.LogFolder;
        return Directory.Exists(folder) ? Directory.GetFiles(folder).Select(file => Path.GetFileName(file)).Order(StringComparer.Ordinal).ToArray() : [];
    }

    /// <summary>The child left no run log of its own in the real folder (its file would end with its process id), and nothing
    /// there was rotated away: only a run that creates a log rotates, so when no new file appeared every old one is still there.</summary>
    internal static void AssertLeftTheRealLogFolderAlone(int processId, string[] before)
    {
        var after = RealLogFolder();
        Assert.DoesNotContain(after, name => name.EndsWith("-" + processId + RunLogFile.Extension, StringComparison.Ordinal));
        if (!after.Except(before, StringComparer.Ordinal).Any()) Assert.Equal(before, after);
    }
}
