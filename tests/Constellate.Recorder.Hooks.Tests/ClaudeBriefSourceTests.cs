using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class ClaudeBriefSourceTests
{
    [Theory]
    [InlineData("historic source\n")]
    [InlineData("")]
    public async Task ReadbackUsesOnlyTheCanonicalFileVersionAndRetainedSnapshot(string original)
    {
        var root = Directory.CreateTempSubdirectory("constellate-brief-source-");
        try
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            var ct = deadline.Token;
            var checkout = root.CreateSubdirectory("checkout").FullName;
            var path = Path.Combine(checkout, "example.cs");
            var runName = "standard-cli-" + Guid.NewGuid().ToString("N");
            var run = root.CreateSubdirectory($"run-{Guid.NewGuid():N}/owned-briefs/{runName}").FullName;
            var journal = Path.Combine(run, "cli-recording");
            var capture = Path.Combine(run, "file-capture");
            var helper = Path.Combine(capture, "helper");
            var bounds = Path.Combine(capture, "boundaries");
            foreach (var directory in new[] { journal, capture, helper, bounds })
                ClaudeSubagentHookFiles.CreateDirectory(directory);
            var hashes = await ClaudeHookHelper.StageAsync(typeof(ClaudeBriefRun).Assembly.Location, helper, null, ct);
            var config = new ClaudeFileHookConfiguration(1, runName, checkout, capture, helper, hashes);
            var configPath = Path.Combine(capture, "capture.json");
            await ClaudeSubagentHookFiles.WriteNewAsync(configPath,
                JsonSerializer.SerializeToUtf8Bytes(config), ct);
            await ClaudeSubagentHookFiles.WriteNewAsync(Path.Combine(capture, "capture.lock"), [], ct);
            const string workspace = "fixture-workspace";
            const string session = "fixture-session";
            const string native = "fixture-native";
            const string call = "fixture-write";
            await ClaudeSubagentHookFiles.WriteNewAsync(Path.Combine(journal, "manifest.json"),
                JsonSerializer.SerializeToUtf8Bytes(new CliOutboxManifest(1, run, runName, "http://127.0.0.1/mcp", workspace, session, "fixture"),
                    SceneEventJson.Options), ct);
            var input = new { file_path = path, content = original };
            await CaptureAsync("pre", "PreToolUse");
            await File.WriteAllTextAsync(path, original, ct);
            await CaptureAsync("post", "PostToolUse");
            await File.WriteAllTextAsync(path, "newer checkout bytes", ct);
            var expected = Encoding.UTF8.GetBytes(original);
            var digest = ClaudeFileCaptureFiles.Digest(expected);
            var key = CliEventRecorder.Hash(runName + "\0" + native + "\0" + call);
            var id = $"claude:{key}:{digest}";
            var source = "cli:file:" + key;
            var observed = new SceneEvent(2, source, DateTimeOffset.UtcNow, workspace, session, HarnessId.ClaudeCode,
                SceneKind.FileWritten, Observed.Observed, JsonSerializer.SerializeToElement(new { Artifact = new { id, path = "example.cs", digest } }));
            var receipt = new EventReceipt("fixture-receipt", workspace, source, 2);
            var row = new RecordedEvent(observed, receipt, new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false));

            Assert.Equal(expected, await ClaudeBriefSource.ReadAsync(root.FullName, checkout, row, id, ct));
            File.Delete(path);
            Assert.Equal(expected, await ClaudeBriefSource.ReadAsync(root.FullName, checkout, row, id, ct));
            Assert.Null(await ClaudeBriefSource.ReadAsync(root.FullName, checkout, row with { Receipt = receipt with { Seq = 3 } }, id, ct));
            Assert.Null(await ClaudeBriefSource.ReadAsync(root.FullName, checkout,
                row with { Metadata = row.Metadata with { Projection = ProjectionDisposition.RawOnly } }, id, ct));
            Assert.Null(await ClaudeBriefSource.ReadAsync(root.FullName, checkout, row, "different-artifact", ct));
            Assert.Null(await ClaudeBriefSource.ReadAsync(root.FullName, checkout,
                row with { Event = observed with { Session = "other-session" } }, id, ct));
            var malformed = JsonSerializer.SerializeToElement(new { Artifact = new { id, digest = 5 } });
            Assert.Null(await ClaudeBriefSource.ReadAsync(root.FullName, checkout,
                row with { Event = observed with { Payload = malformed } }, id, ct));
            await File.WriteAllTextAsync(Path.Combine(bounds, "00000002.bytes"), "tampered snapshot", ct);
            Assert.Null(await ClaudeBriefSource.ReadAsync(root.FullName, checkout, row, id, ct));

            async Task CaptureAsync(string phase, string hookEvent)
            {
                var start = new ProcessStartInfo(StandardCliRunTests.Dotnet())
                {
                    WorkingDirectory = checkout, UseShellExecute = false, CreateNoWindow = true,
                    RedirectStandardInput = true
                };
                foreach (var arg in new[] { Path.Combine(helper, "Constellate.Recorder.Hooks.dll"),
                             "claude-file-hook", "--config", configPath, "--phase", phase })
                    start.ArgumentList.Add(arg);
                using var process = Process.Start(start) ?? throw new IOException("Could not start the staged fixture hook.");
                try
                {
                    await process.StandardInput.WriteLineAsync(JsonSerializer.Serialize(new
                    {
                        hook_event_name = hookEvent, cwd = checkout, session_id = native, tool_use_id = call,
                        tool_name = "Write", tool_input = input
                    }));
                    process.StandardInput.Close();
                    await process.WaitForExitAsync(ct);
                    Assert.Equal(0, process.ExitCode);
                }
                finally { if (!process.HasExited) process.Kill(entireProcessTree: true); }
            }
        }
        finally { root.Delete(recursive: true); }
    }
}
