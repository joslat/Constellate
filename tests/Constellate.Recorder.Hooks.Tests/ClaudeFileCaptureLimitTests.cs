using System.Text.Json;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>Authored real-file guard fixtures, not native/model or ledger evidence.</summary>
public sealed class ClaudeFileCaptureLimitTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("calls", 64, 16, false)]
    [InlineData("paths", 16, 16, false)]
    [InlineData("boundaries", 128, 16, true)]
    public async Task ExactRetriesAtCapacityPreserveOriginalsAndRejectTheNextEntry(string edge, int rows, int paths, bool complete)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(1)); var ct = deadline.Token;
        var config = await CreateFixtureAsync(ct);
        await SeedAsync(config, rows, paths, complete, false, ct);
        var before = await ClaudeFileCaptureFiles.ReadRowsAsync(config, ct);
        Assert.Equal(rows, before.Count);
        var newer = "Unrelated later working edit.\r\n"u8.ToArray();
        var working = Path.Combine(config.Checkout, before[0].Value.Path);
        await File.WriteAllBytesAsync(working, newer, ct);
        await ClaudeFileHook.CaptureAsync(config, "pre", Hook(config, before[0].Value), ct);
        if (complete) await ClaudeFileHook.CaptureAsync(config, "post", Hook(config, before[1].Value), ct);
        var afterRetry = await ClaudeFileCaptureFiles.ReadRowsAsync(config, ct);
        ClaudeFileCaptureFiles.RequirePrefix(before, afterRetry);
        Assert.Equal(before.Count, afterRetry.Count);
        Assert.Equal(newer, await File.ReadAllBytesAsync(working, ct));
        var extra = before[0].Value with { Call = "extra-call", Path = edge == "paths" ? "file-extra.txt" : before[0].Value.Path,
            Input = JsonSerializer.SerializeToElement(new { file_path = edge == "paths" ? "file-extra.txt" : before[0].Value.Path, content = "extra" }) };
        await Assert.ThrowsAsync<InvalidDataException>(() => ClaudeFileHook.CaptureAsync(config, "pre", Hook(config, extra), ct));
        var afterFailure = await ClaudeFileCaptureFiles.ReadRowsAsync(config, ct);
        ClaudeFileCaptureFiles.RequirePrefix(before, afterFailure);
        Assert.Equal(before.Count, afterFailure.Count);
        Assert.Equal(newer, await File.ReadAllBytesAsync(working, ct));
        if (complete)
        {
            var extraJson = Path.Combine(config.Directory, "boundaries", "00000129.json");
            await ClaudeSubagentHookFiles.WriteNewAsync(extraJson, "{}"u8.ToArray(), ct);
            await Assert.ThrowsAsync<InvalidDataException>(() => ClaudeFileCaptureFiles.ReadRowsAsync(config, ct));
        }
        output.WriteLine(JsonSerializer.Serialize(new { Fixture = "authored-real-files-limit", Edge = edge,
            AcceptedRows = rows, ExactRetryPreserved = true, ExtraRejected = true, NewerWorkingBytesPreserved = true }));
    }

    [Theory]
    [InlineData(1_048_576, true)]
    [InlineData(1_048_577, false)]
    public async Task WorkingAndPrivateReadsEnforceTheSameOneMiBBoundaryWithoutChangingBytes(int length, bool accepted)
    {
        var config = await CreateFixtureAsync(); var bytes = new byte[length]; Array.Fill(bytes, (byte)'x');
        var working = Path.Combine(config.Checkout, "size.txt");
        var capture = Path.Combine(config.Directory, "size.bytes");
        await File.WriteAllBytesAsync(working, bytes);
        await ClaudeSubagentHookFiles.WriteNewAsync(capture, bytes, default);
        if (accepted)
        {
            Assert.Equal(bytes, await ClaudeFileCaptureFiles.ReadWorkingAsync(working, default));
            Assert.Equal(bytes, await ClaudeFileCaptureFiles.ReadPrivateAsync(capture, ClaudeFileCaptureFiles.MaxVersionBytes));
        }
        else
        {
            await Assert.ThrowsAsync<InvalidDataException>(() => ClaudeFileCaptureFiles.ReadWorkingAsync(working, default));
            await Assert.ThrowsAsync<InvalidDataException>(() => ClaudeFileCaptureFiles.ReadPrivateAsync(capture, ClaudeFileCaptureFiles.MaxVersionBytes));
        }
        Assert.Equal(bytes, await File.ReadAllBytesAsync(working));
        Assert.Equal(bytes, await File.ReadAllBytesAsync(capture));
    }

    [Fact]
    public async Task InvalidUtf8WorkingBytesAreRefusedWithoutCanonicalizingOrReplacingThem()
    {
        var config = await CreateFixtureAsync(); var path = Path.Combine(config.Checkout, "invalid.txt");
        byte[] bytes = [0xff, 0xfe, 0xc3, 0x28]; await File.WriteAllBytesAsync(path, bytes);
        await Assert.ThrowsAsync<System.Text.DecoderFallbackException>(() => ClaudeFileCaptureFiles.ReadWorkingAsync(path, default));
        Assert.Equal(bytes, await File.ReadAllBytesAsync(path));
    }

    [Fact]
    public async Task AggregateBytesAcceptExactLimitAndRefuseOneMoreWithReplayablePaddingCleaned()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2)); var ct = deadline.Token;
        var config = await CreateFixtureAsync(ct); var directory = Path.Combine(config.Directory, "boundaries");
        try
        {
            await SeedAsync(config, 25, 16, false, true, ct);
            var before = await ClaudeFileCaptureFiles.ReadRowsAsync(config, ct);
            Assert.Equal(25, before.Count);
            var total = before.Sum(row => (long)row.Bytes.Length + 1);
            Assert.Equal(ClaudeFileCaptureFiles.MaxCaptureBytes, total);
            var snapshots = before.Select(row => (Path: Path.Combine(directory, row.Value.Snapshot!), row.Value.Digest)).ToArray();
            await using (var append = new FileStream(Path.Combine(directory, before[^1].Name), FileMode.Append, FileAccess.Write, FileShare.None))
                await append.WriteAsync(" "u8.ToArray(), ct); // Still valid JSON and chain; only aggregate bytes change.
            await Assert.ThrowsAsync<InvalidDataException>(() => ClaudeFileCaptureFiles.ReadRowsAsync(config, ct));
            foreach (var snapshot in snapshots)
                Assert.Equal(snapshot.Digest, ClaudeFileCaptureFiles.Digest(await File.ReadAllBytesAsync(snapshot.Path, ct)));
            var witness = new { Fixture = "authored-real-files-aggregate-limit", AcceptedBytes = total,
                RejectedBytes = total + 1, SnapshotDigests = snapshots.Select(row => row.Digest).ToArray(),
                PriorSnapshotsPreserved = true, ReplayableWhitespacePaddingRetained = false };
            await ClaudeSubagentHookFiles.WriteNewAsync(Path.Combine(config.Directory, "aggregate-limit-witness.json"),
                JsonSerializer.SerializeToUtf8Bytes(witness), ct);
            output.WriteLine(JsonSerializer.Serialize(witness));
        }
        finally
        {
            // Delete only this fixture's direct, generated JSON padding files; retain compact witness and snapshots.
            foreach (var path in Directory.GetFiles(directory, "*.json", SearchOption.TopDirectoryOnly))
            {
                Assert.Equal(Path.GetFullPath(directory), Path.GetDirectoryName(Path.GetFullPath(path)));
                Assert.False((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0);
                File.Delete(path);
            }
        }
    }

    private static async Task<ClaudeFileHookConfiguration> CreateFixtureAsync(CancellationToken ct = default)
    {
        var root = ClaudeCaptureTests.PrivateRoot(); var checkout = Path.Combine(root, "checkout"); Directory.CreateDirectory(checkout);
        var capture = Path.Combine(root, "capture"); ClaudeSubagentHookFiles.CreateDirectory(capture);
        ClaudeSubagentHookFiles.CreateDirectory(Path.Combine(capture, "boundaries"));
        await ClaudeSubagentHookFiles.WriteNewAsync(Path.Combine(capture, "capture.lock"), [], ct);
        return new(1, "standard-cli-" + Guid.NewGuid().ToString("N"), checkout, capture, Path.Combine(capture, "helper"), []);
    }
    private static JsonElement Hook(ClaudeFileHookConfiguration config, ClaudeFileBoundary row) => JsonSerializer.SerializeToElement(new
    {
        hook_event_name = row.Phase == "pre" ? "PreToolUse" : "PostToolUse", session_id = row.NativeSession,
        tool_use_id = row.Call, tool_name = row.Tool, cwd = config.Checkout, tool_input = row.Input
    });
    private static async Task SeedAsync(ClaudeFileHookConfiguration config, int count, int paths, bool complete, bool padded, CancellationToken ct)
    {
        string? previous = null; var directory = Path.Combine(config.Directory, "boundaries");
        for (var index = 0; index < count; index++)
        {
            var ordinal = index + 1; var call = complete ? index / 2 : index;
            var path = "file-" + call % paths + ".txt"; var snapshot = ordinal.ToString("D8") + ".bytes";
            byte[] captured = [(byte)('a' + index % 26)];
            var row = new ClaudeFileBoundary(1, config.Run, ordinal, previous,
                complete && index % 2 == 1 ? "post" : "pre", "authored-session", "call-" + call, "Write",
                JsonSerializer.SerializeToElement(new { file_path = path, content = "authored guard metadata" }), path,
                true, snapshot, ClaudeFileCaptureFiles.Digest(captured), true);
            var json = JsonSerializer.SerializeToUtf8Bytes(row, ClaudeFileCaptureFiles.Json);
            if (padded)
            {
                var target = index < 24 ? 8 * ClaudeFileCaptureFiles.MaxVersionBytes - 1024
                    : checked((int)(ClaudeFileCaptureFiles.MaxCaptureBytes - count - 24L * (8 * ClaudeFileCaptureFiles.MaxVersionBytes - 1024)));
                Assert.InRange(json.Length, 1, target);
                var large = new byte[target]; json.CopyTo(large, 0); Array.Fill(large, (byte)' ', json.Length, target - json.Length); json = large;
            }
            await ClaudeSubagentHookFiles.WriteNewAsync(Path.Combine(directory, snapshot), captured, ct);
            await ClaudeSubagentHookFiles.WriteNewAsync(Path.Combine(directory, ordinal.ToString("D8") + ".json"), json, ct);
            previous = ClaudeFileCaptureFiles.Digest(json);
        }
    }
}
