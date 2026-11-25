using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Store.Relate;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class CliOutboxRecoveryProcessTests
{
    [Fact]
    public async Task ActualHelperExitAndRealHostStoreReopenRecoverUsingTheSameExternallyRetainedAuthority()
    {
        var root = CliOutboxRecoveryTests.PrivateRun(); var run = Path.Combine(root, "helper-run"); ClaudeSubagentHookFiles.CreateDirectory(run);
        var binary = Environment.GetEnvironmentVariable("CONSTELLATE_RELATE_BINARY") ?? throw new InvalidOperationException("controlled-relate-unavailable");
        var workspace = "c9-controlled:" + Guid.NewGuid().ToString("N"); var session = "c9-controlled-session";
        var observerToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        // These exact registration objects/secret live outside the journal across the controlled Host/Store reopen.
        var registrations = new[] { new SourceRegistration(observerToken, "c9-controlled-observer", session, HarnessId.ClaudeCode, EventCapabilities.Lifecycle) };
        var storePath = Path.Combine(root, "store"); RelateProcess? process = null; RelateMindStore? store = null; MindHost? host = null;
        async Task OpenAsync(int port)
        {
            process = await RelateProcess.StartAsync(new(binary, storePath), CancellationToken.None);
            store = await RelateMindStore.OpenAsync(process.Driver, new(workspace, Bootstrap: new WorkspaceBootstrap("Controlled C9 restart", [], [new(HarnessId.ClaudeCode, "Claude Code")])), CancellationToken.None);
            host = await MindHost.StartAsync(store, new(workspace, registrations, port), CancellationToken.None);
        }
        async Task CloseAsync()
        {
            try { if (host is not null) await host.DisposeAsync(); }
            finally { host = null; try { if (store is not null) await store.DisposeAsync(); } finally { store = null; if (process is not null) await process.DisposeAsync(); process = null; } }
        }
        async Task<IReadOnlyList<RecordedEvent>> ReadAsync(CancellationToken ct)
        { var page = await store!.ReadEventsAsync(0, 1000, ct); Assert.Null(page.NextAfterSeq); return page.Items; }
        async Task<RecordedEvent> SubmitAsync(SceneEvent value, CancellationToken ct)
        {
            using var client = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = false });
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", observerToken);
            using var response = await client.PostAsJsonAsync(new Uri(host!.Address, "events"), value, SceneEventJson.Options, ct);
            response.EnsureSuccessStatusCode(); return await response.Content.ReadFromJsonAsync<RecordedEvent>(SceneEventJson.Options, ct) ?? throw new InvalidDataException();
        }
        try
        {
            await OpenAsync(0); var endpoint = new Uri(host!.Address, "mcp");
            var binding = new StandardCliBinding(endpoint, workspace, session, "c9-controlled-original-grant", new string('t', 64));
            var start = new ProcessStartInfo(StandardCliRunTests.Dotnet()) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var argument in new[] { typeof(SyntheticCliProgram).Assembly.Location, "--c9-outbox-helper", run }) start.ArgumentList.Add(argument);
            start.Environment["CONSTELLATE_C9_HELPER_BINDING"] = JsonSerializer.Serialize(new { Endpoint = endpoint.AbsoluteUri, Workspace = workspace, Session = session, Grant = binding.Grant });
            start.Environment["CONSTELLATE_C9_HELPER_OBSERVER"] = observerToken;
            using var child = Process.Start(start) ?? throw new InvalidOperationException("controlled-helper-unavailable");
            var stdout = child.StandardOutput.ReadToEndAsync(); var stderr = child.StandardError.ReadToEndAsync();
            try { await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(30)); }
            catch { if (!child.HasExited) child.Kill(entireProcessTree: true); await child.WaitForExitAsync(); throw; }
            var output = await stdout; var error = await stderr;
            await File.WriteAllTextAsync(Path.Combine(root, "helper.stdout.log"), output); await File.WriteAllTextAsync(Path.Combine(root, "helper.stderr.log"), error);
            Assert.Equal(0, child.ExitCode); Assert.Equal("C9_DURABLE_PREFIX\n", output.Replace("\r\n", "\n")); Assert.Equal("", error);
            var original = Assert.Single(await ReadAsync(CancellationToken.None)); Assert.Equal(SceneKind.SessionStarted, original.Event.Kind);
            await CloseAsync(); await OpenAsync(endpoint.Port); Assert.Equal(endpoint, new Uri(host!.Address, "mcp"));
            Assert.Equal(original.Receipt, Assert.Single(await ReadAsync(CancellationToken.None)).Receipt);
            IReadOnlyList<RecordedEvent> recovered;
            await using (var recovery = new ClaudeCliOutboxRecovery(run, binding, SubmitAsync, ReadAsync, TimeSpan.FromSeconds(10))) recovered = await recovery.RecoverAsync();
            Assert.Equal(2, recovered.Count); Assert.Equal(original.Receipt, recovered[0].Receipt);
            Assert.Equal(new[] { SceneKind.SessionStarted, SceneKind.SessionEnded }, recovered.Select(item => item.Event.Kind));
            var canonical = await ReadAsync(CancellationToken.None); Assert.Equal(2, canonical.Count);
            var canonicalBytes = canonical.Select(item => SceneEventJson.Serialize(item.Event)).ToArray();
            var sends = 0;
            await using (var again = new ClaudeCliOutboxRecovery(run, binding, (value, ct) => { sends++; return SubmitAsync(value, ct); }, ReadAsync, TimeSpan.FromSeconds(10)))
                Assert.Equal(2, (await again.RecoverAsync()).Count);
            Assert.Equal(0, sends); Assert.Equal(canonicalBytes, (await ReadAsync(CancellationToken.None)).Select(item => SceneEventJson.Serialize(item.Event)));
            await File.WriteAllTextAsync(Path.Combine(root, "observations.json"), JsonSerializer.Serialize(new
            { Controlled = true, ModelOrHarnessStarted = false, HelperExitObserved = child.HasExited, HelperExitCode = child.ExitCode,
                OriginalReceipt = original.Receipt, SameEndpoint = true, SameExternallyRetainedRegistrations = true, RecoveredCount = recovered.Count, RepeatSends = sends }));
            var evidence = Environment.GetEnvironmentVariable("CONSTELLATE_C9_TEST_EVIDENCE");
            if (evidence is not null) await File.WriteAllTextAsync(Path.Combine(evidence, "author-helper-case-path.txt"), root);
        }
        finally { await CloseAsync(); }
    }

    internal static async Task<int> RunHelperAsync(string run)
    {
        try
        {
            using var json = JsonDocument.Parse(Environment.GetEnvironmentVariable("CONSTELLATE_C9_HELPER_BINDING") ?? throw new InvalidDataException());
            var fields = json.RootElement;
            var binding = new StandardCliBinding(new Uri(fields.GetProperty("Endpoint").GetString()!), fields.GetProperty("Workspace").GetString()!,
                fields.GetProperty("Session").GetString()!, fields.GetProperty("Grant").GetString()!, "metadata-comparison-only-not-a-credential");
            using var client = new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false, UseProxy = false });
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Environment.GetEnvironmentVariable("CONSTELLATE_C9_HELPER_OBSERVER"));
            // Intentionally no using/Dispose for this recorder: only the observed process exit releases its OS owner lock.
            var writer = new CliEventRecorder(run, "run:actual-helper", binding, async (value, ct) =>
            {
                using var response = await client.PostAsJsonAsync(new Uri(binding.Endpoint, "/events"), value, SceneEventJson.Options, ct);
                response.EnsureSuccessStatusCode(); _ = await response.Content.ReadFromJsonAsync<RecordedEvent>(SceneEventJson.Options, ct) ?? throw new InvalidDataException();
                throw new IOException("controlled acknowledgement loss after commit");
            }, TimeSpan.FromSeconds(5));
            var first = new SceneEvent(0, "cli:c9-helper:start", DateTimeOffset.UtcNow, binding.Workspace, binding.Session, HarnessId.ClaudeCode,
                SceneKind.SessionStarted, Observed.Observed, JsonSerializer.SerializeToElement(new { role = "controlled helper observation" }));
            try { await writer.RecordAsync(first, ProjectionDisposition.Applied); return 41; } catch (InvalidDataException) { }
            var end = first with { SourceId = "cli:c9-helper:literal-end", At = first.At.AddSeconds(-1), Kind = SceneKind.SessionEnded,
                Payload = JsonSerializer.SerializeToElement(new { }) };
            try { await writer.RecordAsync(end, ProjectionDisposition.Applied); return 42; } catch (InvalidDataException) { }
            await writer.RetainFrameAsync(JsonSerializer.SerializeToUtf8Bytes(new { type = "assistant" }), 1, DateTimeOffset.UtcNow);
            Console.WriteLine("C9_DURABLE_PREFIX");
            Environment.Exit(0); // Controlled abrupt owner exit, not a coding/harness process or a claimed graceful disposal.
            return 0;
        }
        catch { return 43; }
    }
}
