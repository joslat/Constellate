using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class ClaudeFileHookIsolationTests(ITestOutputHelper output)
{
    [Fact]
    public async Task ActualManagedHookClearsSyntheticInheritedSecretsAndNeverPersistsThemInOwnedFiles()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        await using var fixture = await ControlledHandoffFileFixture.CreateAsync(ct, output);
        var options = fixture.Options((observation, token) => fixture.Service.ObserveFileAsync(fixture.Attempt, observation, token));
        var launch = await StandardCliLaunch.PrepareRecipientAsync(options, ct);
        var plan = launch.FileCapture!;
        var markers = new Dictionary<string, string>
        {
            [StandardCliLaunch.ConnectionVariable] = "synthetic-connection-" + Guid.NewGuid().ToString("N"),
            [StandardCliLaunch.TokenVariable] = "synthetic-token-" + Guid.NewGuid().ToString("N"),
            ["ANTHROPIC_AUTH_TOKEN"] = "synthetic-provider-" + Guid.NewGuid().ToString("N"),
            ["ANTHROPIC_API_KEY"] = "synthetic-api-" + Guid.NewGuid().ToString("N"),
            ["OPENAI_API_KEY"] = "synthetic-other-" + Guid.NewGuid().ToString("N"),
            ["CONTROLLED_UNKNOWN_SECRET"] = "synthetic-unknown-" + Guid.NewGuid().ToString("N")
        };
        using var settings = JsonDocument.Parse(await File.ReadAllBytesAsync(Path.Combine(launch.Directory, "settings.json"), ct));
        var input = new { file_path = "src/Environment.txt", content = "Known test text only.\r\n" };
        var pre = await InvokeHelperAsync("PreToolUse", "pre");
        Directory.CreateDirectory(Path.Combine(fixture.Checkout, "src"));
        await File.WriteAllBytesAsync(Path.Combine(fixture.Checkout, "src", "Environment.txt"), Encoding.UTF8.GetBytes(input.content), ct);
        var post = await InvokeHelperAsync("PostToolUse", "post");
        var config = await ClaudeFileCaptureFiles.ConfigurationAsync(plan.ConfigurationPath, ct);
        IReadOnlyList<ClaudeFileBoundaryRow> rows;
        await using (var gate = await ClaudeFileCaptureFiles.LockAsync(config.Directory, ct))
            rows = await ClaudeFileCaptureFiles.ReadRowsAsync(config, ct);
        Assert.Equal(2, rows.Count);
        Assert.All(rows, row => Assert.True(row.Value.EnvironmentCleared));
        Assert.DoesNotContain((await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items, row => row.Event.Kind == SceneKind.FileWritten);
        long scanned = 0;
        foreach (var file in Directory.GetFiles(launch.Directory, "*", SearchOption.AllDirectories))
        {
            var bytes = await File.ReadAllBytesAsync(file, ct); scanned += bytes.Length;
            foreach (var marker in markers.Values)
                Assert.True(bytes.AsSpan().IndexOf(Encoding.UTF8.GetBytes(marker)) < 0, "Synthetic secret marker persisted in owned output");
        }
        output.WriteLine(JsonSerializer.Serialize(new { Stage = "managed-hook-clearing",
            ActualHelperProcesses = 2, PreExit = pre.Exit, PostExit = post.Exit, ManagedEntryCleared = true,
            OwnedBytesScanned = scanned, MarkerValuesOrEnvironmentDumped = false, IndependentHarnessLogsClaimed = false }));

        async Task<(int Pid, int Exit)> InvokeHelperAsync(string hookEvent, string phase)
        {
            var handler = settings.RootElement.GetProperty("hooks").GetProperty(hookEvent)[0].GetProperty("hooks")[0];
            var start = new ProcessStartInfo(handler.GetProperty("command").GetString()!)
            {
                WorkingDirectory = fixture.Checkout, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true
            };
            foreach (var arg in handler.GetProperty("args").EnumerateArray()) start.ArgumentList.Add(arg.GetString()!);
            foreach (var marker in markers) start.Environment[marker.Key] = marker.Value;
            using var child = Process.Start(start) ?? throw new IOException("fixture:managed-hook-start-unavailable");
            var exited = child.WaitForExitAsync(); var stdout = child.StandardOutput.ReadToEndAsync(); var stderr = child.StandardError.ReadToEndAsync();
            string capturedOut = ""; string capturedError = "";
            try
            {
                await child.StandardInput.BaseStream.WriteAsync(JsonSerializer.SerializeToUtf8Bytes(new
                {
                    hook_event_name = hookEvent, session_id = "native:environment", tool_use_id = "environment-call",
                    tool_name = "Write", cwd = fixture.Checkout, tool_input = input
                }), ct);
                await child.StandardInput.BaseStream.FlushAsync(ct); child.StandardInput.Close();
                await exited.WaitAsync(ct);
            }
            finally
            {
                try { child.StandardInput.Close(); }
                finally { try { await exited; } finally { try { capturedOut = await stdout; } finally { capturedError = await stderr; } } }
            }
            Assert.Equal(0, child.ExitCode);
            Assert.True(capturedOut.Length == 0, "Managed hook produced unexpected stdout");
            Assert.True(capturedError.Length == 0, "Managed hook produced unexpected stderr");
            return (child.Id, child.ExitCode);
        }
    }

    [Theory]
    [SymbolicLinkInlineData("private-root")]
    [SymbolicLinkInlineData("helper-assembly")]
    public async Task ActualRedirectedPrivateRootOrHelperIsRejectedBeforeLaunch(string target)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3)); var ct = deadline.Token;
        await using var fixture = await ControlledHandoffFileFixture.CreateAsync(ct, output);
        var alias = Path.Combine(fixture.Root, target == "private-root" ? "redirected-private" : "redirected-helper.dll");
        if (target == "private-root") Directory.CreateSymbolicLink(alias, fixture.PrivateParent);
        else File.CreateSymbolicLink(alias, typeof(ClaudeHandoffRun).Assembly.Location);
        Assert.True((File.GetAttributes(alias) & FileAttributes.ReparsePoint) != 0); // Real prerequisite; no skip/fake link.
        var options = fixture.Options((observation, token) => fixture.Service.ObserveFileAsync(fixture.Attempt, observation, token),
            privateParent: target == "private-root" ? alias : null,
            hooksAssembly: target == "helper-assembly" ? alias : null);
        await Assert.ThrowsAnyAsync<InvalidDataException>(() => ClaudeHandoffRun.PrepareAsync(options, ct));
        Assert.True((File.GetAttributes(alias) & FileAttributes.ReparsePoint) != 0);
        Assert.False(fixture.Service.Status.RecipientEnded);
        output.WriteLine(JsonSerializer.Serialize(new { Stage = "real-reparse-refused", Target = target,
            ActualLinkRetained = true, NativeModelStarted = false }));
    }
}