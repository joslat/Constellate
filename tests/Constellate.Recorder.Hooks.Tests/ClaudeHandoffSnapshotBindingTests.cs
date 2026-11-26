using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class ClaudeHandoffSnapshotBindingTests(ITestOutputHelper output)
{
    [Fact]
    public async Task SemanticsReadMustMatchTheImmutableBoundaryDigest()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        await using var fixture = await ControlledHandoffFileFixture.CreateAsync(ct, output);
        const string reported = "Different literal native content.\r\n";
        var config = JsonNode.Parse(await File.ReadAllTextAsync(fixture.Configuration, ct))!.AsObject();
        config["OnlyFirstWrite"] = true; config["ReportedFirstWrite"] = reported;
        await File.WriteAllTextAsync(fixture.Configuration, config.ToJsonString(), ct);
        var callbacks = 0; var actualReads = 0; string? actualSnapshot = null;
        var expectedCaptured = Encoding.UTF8.GetBytes(ControlledHandoffFileFixture.TextA1);
        var intervening = Encoding.UTF8.GetBytes(reported);
        var options = fixture.Options(async (observation, token) =>
        {
            Interlocked.Increment(ref callbacks);
            return await fixture.Service.ObserveFileAsync(fixture.Attempt, observation, token);
        }, readSemanticsSnapshot: async (path, token) =>
        {
            var original = await ClaudeFileCaptureFiles.ReadPrivateAsync(path, ClaudeFileCaptureFiles.MaxVersionBytes, token);
            Assert.Equal(expectedCaptured, original);
            actualSnapshot = path;
            try
            {
                // The original helper captured A. Physically substitute B for precisely the semantics read.
                await File.WriteAllBytesAsync(path, intervening, token);
                var actual = await ClaudeFileCaptureFiles.ReadPrivateAsync(path, ClaudeFileCaptureFiles.MaxVersionBytes, token);
                Assert.Equal(intervening, actual);
                Interlocked.Increment(ref actualReads);
                await File.WriteAllBytesAsync(Path.Combine(fixture.WitnessRoot, "intervening-semantics.bin"), actual, token);
                return actual;
            }
            finally { await File.WriteAllBytesAsync(path, original, CancellationToken.None); }
        });
        await using var held = await ControlledHandoffFileRun.StartAsync(fixture, options, ct);
        await held.WaitReadyAsync(ct);
        await held.ReleaseAsync();
        var result = await held.Original.WaitAsync(ct);
        Assert.True(result.ReadsCorrelated);
        Assert.True(result.Process!.ChildClosed && result.Process.PipesDrained);
        Assert.Equal(1, Volatile.Read(ref actualReads));
        Assert.NotNull(actualSnapshot);
        Assert.Equal(expectedCaptured, await File.ReadAllBytesAsync(actualSnapshot!, ct));
        Assert.Equal(expectedCaptured, await File.ReadAllBytesAsync(Path.Combine(fixture.Checkout, "src", "Ordinary.cs"), ct));
        output.WriteLine(JsonSerializer.Serialize(new { Stage = "semantics-snapshot-reread", ActualPhysicalRead = true,
            CapturedAndRestoredDigest = ClaudeFileCaptureFiles.Digest(expectedCaptured),
            InterveningReadDigest = ClaudeFileCaptureFiles.Digest(intervening),
            HostCallbacks = Volatile.Read(ref callbacks), CaptureUnavailable = result.Files!.CaptureUnavailable }));
        Assert.Equal(0, Volatile.Read(ref callbacks));
        Assert.True(result.Files.CaptureUnavailable);
        Assert.Empty(result.Files.Versions);
        Assert.DoesNotContain((await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items,
            row => row.Event.Kind == SceneKind.FileWritten);
    }
}