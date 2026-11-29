using System.Text.Json;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed partial class ClaudeFileSchemaTests
{
    [Fact]
    public async Task ReleaseReadTransientExclusiveLockReturnsExactBytesAfterUnlock()
    {
        if (!OperatingSystem.IsWindows()) return; // Native Windows sharing-violation recovery only.
        var (path, expected) = await CreateReleaseReadCaseAsync();
        using var cancellation = new CancellationTokenSource();
        using var blocker = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
        var original = ClaudeFileSchemaQualification.ReadReleaseFileAsync(path, cancellation.Token);
        try
        {
            Assert.False(original.IsCompleted, "The real exclusive handle must leave the original async reader pending.");
            blocker.Dispose();
            Assert.Equal(expected, await original);
            Assert.True(original.IsCompletedSuccessfully);
        }
        finally
        {
            cancellation.Cancel(); blocker.Dispose();
            try { await original; }
            catch (IOException) { } // Observe a baseline sharing failure without replacing the assertion.
            catch (OperationCanceledException) { }
        }
    }

    [Fact]
    public async Task ReleaseReadCancellationWhileExclusiveLockHeldStopsTheOriginalRead()
    {
        if (!OperatingSystem.IsWindows()) return; // Native Windows sharing-violation recovery only.
        var (path, _) = await CreateReleaseReadCaseAsync();
        using var cancellation = new CancellationTokenSource();
        using var blocker = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
        var original = ClaudeFileSchemaQualification.ReadReleaseFileAsync(path, cancellation.Token);
        try
        {
            Assert.False(original.IsCompleted, "Cancellation must exercise a real busy-file read, not a completed failure.");
            cancellation.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => original);
            Assert.True(cancellation.IsCancellationRequested);
        }
        finally
        {
            cancellation.Cancel(); blocker.Dispose();
            try { await original; }
            catch (IOException) { } // Observe a baseline sharing failure without replacing the assertion.
            catch (OperationCanceledException) { }
        }
    }

    private static async Task<(string Path, byte[] Bytes)> CreateReleaseReadCaseAsync()
    {
        var root = Path.Combine(Path.GetTempPath(), "schema-release-read-sharing", Guid.NewGuid().ToString("N"));
        ClaudeSubagentHookFiles.CreateDirectory(root);
        var path = Path.Combine(root, "release.json");
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new { PermitModelStart = true, ManifestSHA256 = new string('A', 64) });
        await ClaudeSubagentHookFiles.WriteNewAsync(path, bytes, CancellationToken.None);
        return (path, bytes);
    }
}