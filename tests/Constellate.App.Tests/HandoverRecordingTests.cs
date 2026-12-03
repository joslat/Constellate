using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Recorder.Hooks;
using Xunit;

namespace Constellate.App.Tests;

public sealed partial class HandoverTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HandoverStartPreparesPrivateRecordersWithExistingFileToolConsent(bool fileTools)
    {
        var preparedCount = 0;
        await using var fixture = await Fixture.Open(fileTools: fileTools, prepare: async input =>
        {
            Assert.NotNull(input.Options.ToolObservations);
            Assert.NotNull(input.Options.RootHookObservations);
            Assert.Equal(fileTools, input.Options.FileObservations is not null);
            Assert.Equal(fileTools, input.Options.AllowFileTools);
            Assert.True(input.Options.PersistRawOutput);
            // Stage the real sealed helper/configuration path; preparation must not execute a CLI.
            await using var prepared = await ClaudeHandoffRun.PrepareAsync(input.Options, Ct);
            Assert.True(Directory.Exists(prepared.PrivateDirectory));
            if (!OperatingSystem.IsWindows())
                foreach (var name in new[] { "settings.json", "mcp.json", "connection.json" })
                    Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(Path.Combine(prepared.PrivateDirectory, name)));
            preparedCount++;
        });
        Assert.Equal(0, preparedCount);
        var result = await fixture.Owner.StartHandoverAsync(fixture.Owner.HandoverSourceSessions[0], ExactNote, false, Ct);
        Assert.True(result.Confirmed, result.Message);
        Assert.Equal(1, preparedCount);
        Assert.Equal(1, fixture.Recipient!.Executions);
        Assert.Equal("not reported", result.Recipient!.TaskSuccess);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task HandoverRecordingPersistsThroughOwnedHostWithoutRecipientWriterAuthority(bool fileTools)
    {
        SceneEvent? called = null;
        RecordedEvent? toolReceipt = null;
        await using var fixture = await Fixture.Open(fileTools: fileTools, observeBeforeEnd: async (input, ct) =>
        {
            var at = DateTimeOffset.UtcNow;
            called = new(0, "controlled-app:tool", at, input.Binding.Workspace, input.Binding.Session,
                HarnessId.ClaudeCode, SceneKind.ToolCalled, Observed.Observed,
                JsonSerializer.SerializeToElement(new { Cli = new { protocol = "claude-code-stream-json-v1", run = "controlled-app-run",
                    ordinal = 1, receivedAt = at, frameDigest = "sha256:" + new string('a', 64), frameBytes = 100,
                    type = "assistant", blockIndex = 0, nativeSessionId = "controlled-native-root", toolCallId = "call-one", toolName = "Read" } }));
            var sink = Assert.IsType<ClaudeEventSink>(input.Options.ToolObservations);
            toolReceipt = await sink(called, ct);
            Assert.Equal(ProjectionDisposition.RawOnly, toolReceipt.Metadata.Projection);
            var root = called with { SourceId = "controlled-app:root", Kind = SceneKind.HarnessObserved,
                Payload = JsonSerializer.SerializeToElement(new { Hook = new { protocol = "claude-code-root-hook-v1", run = "controlled-app-run",
                    ordinal = 1, receivedAt = at, frameDigest = "sha256:" + new string('b', 64), frameBytes = 100,
                    @event = "Stop", nativeSessionId = "controlled-native-root", stopHookActive = false } }) };
            Assert.Equal(ProjectionDisposition.RawOnly, (await input.Service.ObserveRootHookAsync(input.Attempt, root, ct)).Metadata.Projection);
            var file = called with { SourceId = "controlled-app:file", Kind = SceneKind.FileWritten,
                Payload = JsonSerializer.SerializeToElement(new { Artifact = new { id = "controlled-app-artifact", path = "notes.md", digest = "sha256:" + new string('c', 64) } }) };
            if (fileTools)
                Assert.Equal(ProjectionDisposition.Applied, (await input.Service.ObserveFileAsync(input.Attempt, file, ct)).Metadata.Projection);
            else
                await Assert.ThrowsAsync<MindStoreException>(() => input.Service.ObserveFileAsync(input.Attempt, file, ct));
            // Enabling owner callbacks must not grant the recipient a transport recording capability.
            using var client = new HttpClient { BaseAddress = input.Address };
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", input.Token);
            using var response = await client.PostAsJsonAsync("events", root, SceneEventJson.Options, ct);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        });
        var result = await fixture.Owner.StartHandoverAsync(fixture.Owner.HandoverSourceSessions[0], ExactNote, false, Ct);
        Assert.True(result.Confirmed, result.Message);
        var records = fixture.Owner.Controller.Document.Records;
        var recordedTool = Assert.Single(records, row => row.Event.SourceId == "controlled-app:tool");
        Assert.Equal(toolReceipt!.Receipt, recordedTool.Receipt);
        Assert.Equal(ProjectionDisposition.RawOnly, Assert.Single(records, row => row.Event.SourceId == "controlled-app:root").Metadata.Projection);
        Assert.Equal(fileTools ? 1 : 0, records.Count(row => row.Event.SourceId == "controlled-app:file"));
        Assert.DoesNotContain(records, row => row.Event.Kind is SceneKind.TurnStarted or SceneKind.TurnEnded);
        Assert.DoesNotContain(records, row => row.Event.Payload.TryGetProperty("Hook", out _) && row.Metadata.Projection != ProjectionDisposition.RawOnly);
        var input = fixture.Recipient!.Input;
        // Exact admitted acknowledgement recovery remains possible; a new post-end fact is refused.
        Assert.Equal(toolReceipt.Receipt, (await input.Options.ToolObservations!(called!, Ct)).Receipt);
        await Assert.ThrowsAsync<MindStoreException>(() => input.Options.ToolObservations!(called! with { SourceId = "controlled-app:late" }, Ct));
    }
}
