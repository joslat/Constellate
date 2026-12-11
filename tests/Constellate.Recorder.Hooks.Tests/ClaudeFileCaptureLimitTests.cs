using System.Text.Json;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>Authored real-file guard fixtures, not native/model or ledger evidence.</summary>
public sealed class ClaudeFileCaptureLimitTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData("calls", ClaudeFileCaptureFiles.MaxVersions, 16, false)]
    // Every version a new path: all are kept up to the version limit, which comes before the path limit.
    [InlineData("paths", ClaudeFileCaptureFiles.MaxVersions, ClaudeFileCaptureFiles.MaxVersions, false)]
    [InlineData("boundaries", ClaudeFileCaptureFiles.MaxBoundaries, 16, true)]
    public async Task ExactRetriesAtCapacityPreserveOriginalsAndRejectTheNextEntry(string edge, int rows, int paths, bool complete)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(5)); var ct = deadline.Token;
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
        var progress = new ClaudeFileHookProgress { Phase = "pre" };
        var refused = await Assert.ThrowsAsync<InvalidDataException>(() => ClaudeFileHook.CaptureAsync(config, "pre", Hook(config, extra), ct, progress));
        // Each limit names itself, and the record of why holds fixed words only (issue 2).
        Assert.Equal(edge == "boundaries" ? "limit-boundaries" : "limit-versions", progress.Stage);
        await ClaudeFileHook.RecordFailureAsync(config, progress, refused, timedOut: false);
        Assert.True(File.Exists(Path.Combine(config.Directory, "capture.failed")));
        var record = await ClaudeFileCaptureFailure.ReadAsync(config.Directory, ct);
        Assert.NotNull(record);
        Assert.Equal((progress.Stage, "InvalidDataException", false, "pre", "Write", (long?)(rows + 1)),
            (record.Stage, record.Exception, record.TimedOut, record.Phase, record.Tool, record.Ordinal));
        var written = await File.ReadAllTextAsync(Path.Combine(config.Directory, ClaudeFileCaptureFailure.FileName), ct);
        Assert.DoesNotContain("file-", written); Assert.DoesNotContain("content", written);
        Assert.DoesNotContain(config.Checkout, written); Assert.DoesNotContain(JsonSerializer.Serialize(config.Checkout).Trim('"'), written);
        Assert.DoesNotContain("checkout", written, StringComparison.OrdinalIgnoreCase);
        var afterFailure = await ClaudeFileCaptureFiles.ReadRowsAsync(config, ct);
        ClaudeFileCaptureFiles.RequirePrefix(before, afterFailure);
        Assert.Equal(before.Count, afterFailure.Count);
        Assert.Equal(newer, await File.ReadAllBytesAsync(working, ct));
        if (complete)
        {
            var extraJson = Path.Combine(config.Directory, "boundaries", (ClaudeFileCaptureFiles.MaxBoundaries + 1).ToString("D8") + ".json");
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

    [Fact]
    public async Task OnlyARecordTheHookWritesIsReadAndTheFirstFailureIsKept()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(1)); var ct = deadline.Token;
        var config = await CreateFixtureAsync(ct);
        Assert.Null(await ClaudeFileCaptureFailure.ReadAsync(config.Directory, ct));
        var first = new ClaudeFileHookProgress { Stage = "limit-paths", Phase = "pre", Tool = "Write", Ordinal = 33 };
        await ClaudeFileHook.RecordFailureAsync(config, first, new InvalidDataException("a message that is never written"), timedOut: false);
        await ClaudeFileHook.RecordFailureAsync(config, new ClaudeFileHookProgress { Stage = "lock" }, new TimeoutException(), timedOut: true);
        var kept = await ClaudeFileCaptureFailure.ReadAsync(config.Directory, ct);
        Assert.Equal(("limit-paths", "InvalidDataException", 33L), (kept!.Stage, kept.Exception, kept.Ordinal));
        Assert.DoesNotContain("never written", await File.ReadAllTextAsync(Path.Combine(config.Directory, ClaudeFileCaptureFailure.FileName), ct));
        var path = Path.Combine(config.Directory, ClaudeFileCaptureFailure.FileName);
        foreach (var tampered in new[]
        {
            "{\"Version\":1,\"At\":\"2026-12-11T00:34:39Z\",\"Stage\":\"somewhere\",\"Exception\":\"X\",\"TimedOut\":false,\"Phase\":null,\"Tool\":null,\"Ordinal\":null}",
            "{\"Version\":1,\"At\":\"2026-12-11T00:34:39Z\",\"Stage\":\"lock\",\"Exception\":\"has spaces in it\",\"TimedOut\":false,\"Phase\":null,\"Tool\":null,\"Ordinal\":null}",
            "{\"Version\":1,\"At\":\"2026-12-11T00:34:39Z\",\"Stage\":\"lock\",\"Exception\":\"X\",\"TimedOut\":false,\"Phase\":null,\"Tool\":null,\"Ordinal\":null,\"Path\":\"src/a.js\"}",
            "{\"Version\":1,\"At\":\"2026-12-11T00:34:39Z\",\"Stage\":\"lock\",\"Exception\":null,\"TimedOut\":false,\"Phase\":null,\"Tool\":null,\"Ordinal\":null}",
            "not json", new string('x', 4096)
        })
        {
            File.Delete(path);
            await ClaudeSubagentHookFiles.WriteNewAsync(path, System.Text.Encoding.UTF8.GetBytes(tampered), ct);
            Assert.Null(await ClaudeFileCaptureFailure.ReadAsync(config.Directory, ct));
        }
    }

    [Fact]
    public void WhyIsSaidInPlainWordsForEachLimit()
    {
        ClaudeFileCaptureStop Stop(string stage, bool timedOut = false) => new(DateTimeOffset.UnixEpoch, stage, "X", timedOut, "pre", "Write", 1);
        Assert.Equal("the session wrote more files than recording keeps (" + ClaudeFileCaptureFiles.MaxPaths + ")", Stop("limit-paths").Why);
        Assert.Equal("the session saved files more often than recording keeps (" + ClaudeFileCaptureFiles.MaxVersions + " times)", Stop("limit-versions").Why);
        Assert.Equal("the session's files grew larger than recording keeps", Stop("limit-bytes").Why);
        Assert.Equal("the file hook ran out of time", Stop("lock", timedOut: true).Why);
        Assert.Equal("the file hook could not record a change", Stop("snapshot").Why);
        Assert.Equal("the recorder could not keep a change", Stop("recorder").Why);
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
