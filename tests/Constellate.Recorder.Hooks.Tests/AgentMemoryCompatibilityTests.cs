using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Constellate.Store.Relate;
using Xunit;
using Xunit.Abstractions;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>Synthetic protocol input against the unchanged published helper and a real A/B host; no harness or model.</summary>
public sealed class AgentMemoryCompatibilityTests(ITestOutputHelper output)
{
    [Fact]
    [Trait("Category", "AgentMemoryCompatibility")]
    public async Task PublishedHelperReadsAndCapturesThroughTheRealHostWithoutStartingAHarness()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var ct = timeout.Token;
        await using var fixture = await SpikeFixture.StartAsync(ct);
        const string rawSession = "synthetic-copilot-session";
        var copilotSession = "copilot:" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(rawSession)));
        await fixture.StartSessionAsync(copilotSession, fixture.CopilotToken, "copilot-start", ct);
        await fixture.StartSessionAsync("synthetic-pair", fixture.PairToken, "pair-start", ct);

        var copilotConfig = await fixture.ConfigAsync("copilotCli", fixture.CopilotToken, "copilot", ct);
        var sessionStart = new { hook_event_name = "SessionStart", session_id = rawSession, cwd = fixture.Checkout };
        var empty = await fixture.InvokeAsync(copilotConfig, sessionStart, ct: ct);
        Assert.True(!empty.TryGetProperty("systemMessage", out _), "Published helper rejected the empty profile preflight.");
        Assert.True(!empty.TryGetProperty("additionalContext", out _), "An empty profile invented context.");

        using var copilot = fixture.Client(fixture.CopilotToken);
        var candidate = await PostAsync<Revision>(copilot, "tools/propose_revision", new
        { key = "import.checkpoint", text = "Synthetic assumption for compatibility only.", evidence = Array.Empty<object>() }, ct);
        const string rule = "Retain every imported row during recovery.";
        await fixture.Host.Composer.ApproveAsync(candidate.Id, "synthetic-human-words", rule, DateTimeOffset.UtcNow, ct);
        var profile = await fixture.InvokeAsync(copilotConfig, sessionStart, ct: ct);
        Assert.True(profile.TryGetProperty("additionalContext", out var context) && context.GetString()!.Contains(rule, StringComparison.Ordinal),
            "Published Copilot helper did not render the host's literal approved profile.");
        Assert.True((await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items.All(item => item.Event.Kind != SceneKind.ToolReturned),
            "Profile must not invent a packet delivery.");

        var prompt = new { sessionId = rawSession, cwd = fixture.Checkout, prompt = "Synthetic compatibility query", transformedPrompt = "Synthetic transformed fixture text" };
        var recalled = await fixture.InvokeAsync(copilotConfig, prompt, "userPromptTransformed", ct);
        Assert.True(recalled.TryGetProperty("modifiedTransformedPrompt", out var transformed) && transformed.GetString()!.Contains(rule, StringComparison.Ordinal),
            "Published Copilot helper did not render recall context.");
        var delivery = Assert.Single((await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items, item => item.Event.Kind == SceneKind.ToolReturned);
        Assert.Equal(copilotSession, delivery.Event.Session);
        Assert.Equal("recall", delivery.Event.Payload.GetProperty("tool").GetString());
        Assert.Equal("hook returned", delivery.Event.Payload.GetProperty("basis").GetString());
        Assert.Equal(ProjectionDisposition.Applied, delivery.Metadata.Projection);

        var refused = await fixture.InvokeAsync(copilotConfig, prompt with { sessionId = "different-synthetic-session" }, "userPromptTransformed", ct);
        Assert.True(refused.TryGetProperty("systemMessage", out _), "A different hook session was not refused safely.");
        Assert.Single((await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items, item => item.Event.Kind == SceneKind.ToolReturned);

        // The packaged Copilot adapter is read-only: completion does not invent a correlated remember call.
        var beforeCompletion = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items.Count;
        await fixture.InvokeAsync(copilotConfig, new { hook_event_name = "Stop", session_id = rawSession,
            prompt_id = "copilot-turn", last_assistant_message = "Synthetic completion", cwd = fixture.Checkout }, ct: ct);
        Assert.Equal(beforeCompletion, (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items.Count);

        // Exercise the same helper's paired-turn wire using synthetic Claude-shaped input, not a live Claude session.
        var pairedConfig = await fixture.ConfigAsync("claude", fixture.PairToken, "paired", ct);
        var captured = await fixture.InvokeAsync(pairedConfig, new { hook_event_name = "UserPromptSubmit", session_id = "synthetic-pair",
            prompt_id = "pair-turn", prompt = "Synthetic paired turn", cwd = fixture.Checkout }, ct: ct);
        var captureSkipped = captured.TryGetProperty("systemMessage", out var captureNotice) &&
            captureNotice.GetString()!.StartsWith("Memory hook skipped:", StringComparison.Ordinal);
        output.WriteLine($"Synthetic paired capture: genericFailure={captureSkipped}; pendingStateFiles={fixture.PairedStateFileCount}; privateStateHasRedirectedAncestor={fixture.PrivateStateHasRedirectedAncestor}. No helper text/path printed.");
        Assert.True(!captureSkipped && fixture.PairedStateFileCount == 1,
            "Published paired helper did not persist its synthetic capture; see structural state diagnostics.");
        var completed = await fixture.InvokeAsync(pairedConfig, new { hook_event_name = "Stop", session_id = "synthetic-pair",
            prompt_id = "pair-turn", last_assistant_message = "Synthetic paired reply", cwd = fixture.Checkout }, ct: ct);
        Assert.True(completed.TryGetProperty("systemMessage", out var notice) && notice.GetString()!.Contains("queued", StringComparison.Ordinal),
            "Published paired helper did not accept the remember job response.");
        var remembered = Assert.Single((await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items, item => item.Event.SourceId.StartsWith("host:remember:", StringComparison.Ordinal));
        Assert.Equal(ProjectionDisposition.RawOnly, remembered.Metadata.Projection);
        Assert.Equal(Observed.Reported, remembered.Event.How);
        Assert.Equal("synthetic-pair", remembered.Event.Session);
        using var pairClient = fixture.Client(fixture.PairToken);
        using var retried = await pairClient.PostAsJsonAsync("projects/checkpoint-lab/remember", remembered.Event.Payload, ct);
        Assert.Equal(HttpStatusCode.Accepted, retried.StatusCode);
        var retry = await retried.Content.ReadFromJsonAsync<JsonElement>(ct);
        Assert.True(Guid.TryParseExact(retry.GetProperty("jobId").GetString(), "N", out _), "Host remember response is not a GUID-N capture receipt.");
        Assert.Equal(remembered.Receipt, Assert.Single((await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items, item => item.Event.SourceId == remembered.Event.SourceId).Receipt);
        output.WriteLine("AgentMemory.McpHost 2.3.1 unchanged helper: Copilot profile/recall PASS; wrong-session rejection PASS; Copilot automatic remember UNSUPPORTED; synthetic paired remember/real-store retry PASS. No model, transcript or credential output.");

    }

    [Theory]
    [InlineData("ascii")]
    [InlineData("unicode")]
    [InlineData("combined")]
    [Trait("Category", "AgentMemoryCompatibility")]
    public async Task HostIssuedRevisionsMatchWholeRulesRetainedByThePublishedHelper(string scenario)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var ct = timeout.Token;
        await using var fixture = await SpikeFixture.StartAsync(ct);
        const string rawSession = "synthetic-copilot-session";
        var session = "copilot:" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(rawSession)));
        await fixture.StartSessionAsync(session, fixture.CopilotToken, "budget-start", ct);
        var inputs = scenario switch
        {
            "ascii" => new[] { (Key: "a-large", Text: new string('x', 7000), Include: false),
                (Key: "z-small", Text: "Small complete rule remains usable.", Include: true) },
            "unicode" => [("a-unicode", string.Concat(Enumerable.Repeat("é🌟", 400)), false),
                ("z-small", "Keep café 🌟 intact.\r\nSecond exact line.", true)],
            _ => [("a-first", new string('a', 3500), true), ("b-second", new string('b', 3500), false),
                ("z-small", "A later complete rule remains usable.", true)]
        };
        var all = new List<(string Key, Revision Revision, bool Include)>();
        foreach (var input in inputs) all.Add((input.Key, await fixture.SeedRuleAsync(input.Key, input.Text, ct), input.Include));
        var included = all.Where(item => item.Include).ToArray();
        var expected = string.Concat(included.Select(item => $"[{item.Key} | {item.Revision.Id} | {item.Revision.Basis}]\n{item.Revision.Text}\n"));
        var config = await fixture.ConfigAsync("copilotCli", fixture.CopilotToken, "budget", ct);
        using var client = fixture.Client(fixture.CopilotToken);
        var profile = await PostAsync<JsonElement>(client, "projects/checkpoint-lab/profile", new { }, ct);
        ResponseWithinHelperBudget(profile);
        var profileReply = await fixture.InvokeAsync(config, new { hook_event_name = "SessionStart", session_id = rawSession,
            cwd = fixture.Checkout }, ct: ct);
        var profileRetained = RetainedText(profileReply, transformedBase: null);
        Assert.True(profileRetained == expected, "Profile did not retain exactly the selected whole literal rules.");

        var recallBody = new { session, query = "Synthetic budget query" };
        var recallWire = await PostAsync<JsonElement>(client, "projects/checkpoint-lab/recall", recallBody, ct);
        ResponseWithinHelperBudget(recallWire);
        var lastSeq = (await fixture.Store.ReadEventsAsync(0, 1000, ct)).Items.Max(item => item.Event.Seq);
        const string transformedBase = "Synthetic budget fixture";
        var recallReply = await fixture.InvokeAsync(config, new { sessionId = rawSession, cwd = fixture.Checkout,
            prompt = "Synthetic budget query", transformedPrompt = transformedBase }, "userPromptTransformed", ct);
        var recallRetained = RetainedText(recallReply, transformedBase);
        Assert.True(recallRetained == expected, "Recall did not retain exactly the selected whole literal rules.");
        var issued = Assert.Single((await fixture.Store.ReadEventsAsync(lastSeq, 1000, ct)).Items,
            item => item.Event.Kind == SceneKind.ToolReturned);
        Assert.Equal(session, issued.Event.Session);
        Assert.Equal("recall", issued.Event.Payload.GetProperty("tool").GetString());
        Assert.Equal("hook returned", issued.Event.Payload.GetProperty("basis").GetString());
        Assert.Equal(ProjectionDisposition.Applied, issued.Metadata.Projection);
        var issuedIds = issued.Event.Payload.GetProperty("Revision").EnumerateArray().Select(item => item.GetProperty("id").GetString()).ToArray();
        var retainedIds = all.Where(item => recallRetained.Contains(
            $"[{item.Key} | {item.Revision.Id} | {item.Revision.Basis}]\n{item.Revision.Text}\n", StringComparison.Ordinal))
            .Select(item => item.Revision.Id).ToArray();
        Assert.Equal(included.Select(item => item.Revision.Id), issuedIds);
        Assert.Equal(retainedIds, issuedIds);
        output.WriteLine($"Published helper acceptance: scenario={scenario}; complete rules retained={retainedIds.Length}; host-issued IDs match retained IDs=True; oversized items skipped=True; later small rule usable=True; default-STJ full responses<=5904 UTF-16 characters and64KiB=True. No captured text printed.");
    }

    private static void ResponseWithinHelperBudget(JsonElement response)
    {
        // Decode strings and reconstruct the object, as the packaged recall renderer does; a
        // JsonElement may retain the HTTP encoder's less-escaped representation of Unicode.
        var defaultJson = response.TryGetProperty("profile", out var profile)
            ? JsonSerializer.Serialize(new { profile = new { text = profile.GetProperty("text").GetString() } })
            : JsonSerializer.Serialize(new { context = new { workingMemory = response.GetProperty("context").GetProperty("workingMemory").GetString() } });
        Assert.InRange(defaultJson.Length, 1, 5904);
        Assert.InRange(Encoding.UTF8.GetByteCount(response.GetRawText()), 1, ContractLimits.MaxIngressBytes);
    }

    private static string RetainedText(JsonElement reply, string? transformedBase)
    {
        Assert.True(!reply.TryGetProperty("systemMessage", out _), "Published helper returned a failure notice.");
        var field = transformedBase is null ? "additionalContext" : "modifiedTransformedPrompt";
        Assert.True(reply.TryGetProperty(field, out var rendered), "Published helper omitted selected context.");
        var context = rendered.GetString()!;
        if (transformedBase is not null)
        {
            var start = transformedBase + "\n\n<agent-memory-context>\n";
            const string end = "\n</agent-memory-context>";
            Assert.True(context.StartsWith(start, StringComparison.Ordinal) && context.EndsWith(end, StringComparison.Ordinal),
                "Native transformed text or helper framing was changed.");
            context = context[start.Length..^end.Length];
        }
        Assert.InRange(context.Length, 1, 5999);
        const string profileMarker = "\nprofile: ";
        var marker = context.IndexOf(profileMarker, StringComparison.Ordinal);
        Assert.True(marker >= 0, "Helper context has no rendered profile block.");
        using var document = JsonDocument.Parse(context[(marker + profileMarker.Length)..]);
        return document.RootElement.GetProperty("text").GetString()!;
    }

    private static async Task<T> PostAsync<T>(HttpClient client, string path, object value, CancellationToken ct)
    {
        using var response = await client.PostAsJsonAsync(path, value, SceneEventJson.Options, ct);
        Assert.True(response.StatusCode == HttpStatusCode.OK, "Real host fixture request was not accepted.");
        return (await response.Content.ReadFromJsonAsync<T>(SceneEventJson.Options, ct))!;
    }

    private sealed class SpikeFixture(string checkout, string runDirectory, string privateDirectory,
        RelateProcess process, RelateMindStore store, MindHost host, string helper, string copilotToken, string pairToken) : IAsyncDisposable
    {
        public string Checkout { get; } = checkout;
        public RelateMindStore Store { get; } = store;
        public MindHost Host { get; } = host;
        public string CopilotToken { get; } = copilotToken;
        public string PairToken { get; } = pairToken;
        private readonly Dictionary<string, string> credentials = new(StringComparer.Ordinal);

        public static async Task<SpikeFixture> StartAsync(CancellationToken ct)
        {
            var root = new DirectoryInfo(AppContext.BaseDirectory);
            while (root is not null && !File.Exists(Path.Combine(root.FullName, "Constellate.slnx"))) root = root.Parent;
            if (root is null) throw new InvalidOperationException("Cannot locate the test checkout.");
            var binary = Environment.GetEnvironmentVariable("CONSTELLATE_RELATE_BINARY");
            for (var search = root; binary is null && search is not null; search = search.Parent)
            {
                var candidate = Path.Combine(search.FullName, "lab", "09-agentmemory-on-relate", OperatingSystem.IsWindows() ? "relate.exe" : "relate");
                if (File.Exists(candidate)) binary = candidate;
            }
            if (binary is null) throw new InvalidOperationException("Set CONSTELLATE_RELATE_BINARY to the pinned Relate binary.");
            var packageRoot = typeof(AgentMemoryCompatibilityTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                .Single(item => item.Key == "HookHelperPackageRoot").Value!;
            var helper = Directory.EnumerateFiles(Path.Combine(packageRoot, "tools"), "AgentMemory.McpHost.dll", SearchOption.AllDirectories).Single();
            var run = Path.Combine(root.FullName, "tests", "Constellate.Recorder.Hooks.Tests", "obj", "helper-spike", Guid.NewGuid().ToString("N"));
            var privateDirectory = Path.Combine(PhysicalTemporaryRoot(), "constellate-helper-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(privateDirectory);
            RelateProcess? process = null;
            RelateMindStore? store = null;
            try
            {
                process = await RelateProcess.StartAsync(new(binary, Path.Combine(run, "store")), ct);
                store = await RelateMindStore.OpenAsync(process.Driver, new("checkpoint-lab", Bootstrap:
                    new WorkspaceBootstrap("Synthetic helper compatibility fixture", [new("compatibility", "Synthetic helper protocol preflight")],
                        [new(HarnessId.Copilot, "GitHub Copilot")])), ct);
                var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
                var pairToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
                var session = "copilot:" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes("synthetic-copilot-session")));
                var host = await MindHost.StartAsync(store, new("checkpoint-lab",
                [
                    new SourceRegistration(token, "synthetic-copilot-helper", session, HarnessId.Copilot, EventCapabilities.Lifecycle, true),
                    new SourceRegistration(pairToken, "synthetic-paired-helper", "synthetic-pair", HarnessId.Copilot, EventCapabilities.Lifecycle, true)
                ]), ct);
                return new(root.FullName, run, privateDirectory, process, store, host, helper, token, pairToken);
            }
            catch
            {
                try { if (store is not null) await store.DisposeAsync(); }
                finally
                {
                    try { if (process is not null) await process.DisposeAsync(); }
                    finally { DeletePrivateDirectory(privateDirectory); }
                }
                throw;
            }
        }

        public HttpClient Client(string token)
        {
            var client = new HttpClient { BaseAddress = Host.Address };
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return client;
        }

        public int PairedStateFileCount => Directory.Exists(Path.Combine(privateDirectory, "paired-state"))
            ? Directory.EnumerateFiles(Path.Combine(privateDirectory, "paired-state"), "turn-*.json").Count() : 0;

        public bool PrivateStateHasRedirectedAncestor
        {
            get
            {
                for (var directory = new DirectoryInfo(privateDirectory); directory is not null; directory = directory.Parent)
                    if ((directory.Attributes & FileAttributes.ReparsePoint) != 0) return true;
                return false;
            }
        }

        public async Task StartSessionAsync(string session, string token, string id, CancellationToken ct)
        {
            using var client = Client(token);
            await PostAsync<RecordedEvent>(client, "events", new SceneEvent(0, id, DateTimeOffset.UtcNow, "checkpoint-lab", session,
                HarnessId.Copilot, SceneKind.SessionStarted, Observed.Observed, JsonSerializer.SerializeToElement(new { })), ct);
        }

        public async Task<Revision> SeedRuleAsync(string key, string words, CancellationToken ct)
        {
            using var client = Client(CopilotToken);
            var candidate = await PostAsync<Revision>(client, "tools/propose_revision", new
                { key, text = "Synthetic compatibility assumption", evidence = Array.Empty<object>() }, ct);
            return await Host.Composer.ApproveAsync(candidate.Id, "words-" + key, words, DateTimeOffset.UtcNow, ct);
        }

        public async Task<string> ConfigAsync(string harness, string token, string name, CancellationToken ct)
        {
            var variable = "CONSTELLATE_SYNTHETIC_HELPER_" + name.ToUpperInvariant();
            credentials[variable] = token;
            var path = Path.Combine(privateDirectory, name + ".json");
            await File.WriteAllTextAsync(path, JsonSerializer.Serialize(new
            {
                harness, project = "checkpoint-lab", tokenVariable = variable, repositoryRoot = Checkout,
                stateDirectory = Path.Combine(privateDirectory, name + "-state"), serviceUrl = Host.Address.AbsoluteUri,
                timeoutMilliseconds = 10000, secretVariables = Array.Empty<string>()
            }), ct);
            return path;
        }

        public async Task<JsonElement> InvokeAsync(string config, object input, string? hookEvent = null, CancellationToken ct = default)
        {
            var start = new ProcessStartInfo(Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet")
            {
                UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Checkout,
                RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true
            };
            start.ArgumentList.Add(helper); start.ArgumentList.Add("--coding-hook"); start.ArgumentList.Add(config);
            if (hookEvent is not null) { start.ArgumentList.Add("--event"); start.ArgumentList.Add(hookEvent); }
            start.Environment.Clear();
            foreach (var name in new[] { "PATH", "SystemRoot", "TEMP", "TMP", "USERPROFILE", "HOME", "DOTNET_ROOT" })
                if (Environment.GetEnvironmentVariable(name) is { } value) start.Environment[name] = value;
            foreach (var credential in credentials) start.Environment[credential.Key] = credential.Value;
            using var child = Process.Start(start) ?? throw new IOException("Cannot start the published helper.");
            var stdout = child.StandardOutput.ReadToEndAsync(ct);
            var stderr = child.StandardError.ReadToEndAsync(ct);
            try
            {
                await child.StandardInput.WriteAsync(JsonSerializer.Serialize(input).AsMemory(), ct);
                child.StandardInput.Close();
                await child.WaitForExitAsync(ct);
                Assert.True(child.ExitCode == 0, "Published helper exited unsuccessfully; output withheld for privacy.");
                _ = await stderr;
                using var document = JsonDocument.Parse(await stdout);
                return document.RootElement.Clone();
            }
            finally
            {
                if (!child.HasExited) { child.Kill(entireProcessTree: true); await child.WaitForExitAsync(CancellationToken.None); }
            }
        }

        public async ValueTask DisposeAsync()
        {
            try { await Host.DisposeAsync(); }
            finally
            {
                try { await Store.DisposeAsync(); }
                finally
                {
                    try { await process.DisposeAsync(); }
                    finally { DeletePrivateDirectory(privateDirectory); }
                }
            }
            // The isolated Relate directory stays under ignored obj for diagnosis, never under a reference checkout.
            _ = runDirectory;
        }

        private static void DeletePrivateDirectory(string directory)
        {
            var temporaryRoot = PhysicalTemporaryRoot().TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            var target = Path.GetFullPath(directory);
            if (target.StartsWith(temporaryRoot + "constellate-helper-", StringComparison.OrdinalIgnoreCase) && Directory.Exists(target))
                Directory.Delete(target, recursive: true);
        }

        private static string PhysicalTemporaryRoot()
        {
            // The unchanged helper rejects every symlink ancestor of writable state. On macOS
            // /var is a link to /private/var, so Path.GetFullPath(temp) alone is insufficient.
            var path = Path.GetFullPath(Path.GetTempPath());
            var resolved = Path.GetPathRoot(path)!;
            foreach (var segment in path[resolved.Length..].Split(
                [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries))
            {
                var directory = new DirectoryInfo(Path.Combine(resolved, segment));
                resolved = (directory.Attributes & FileAttributes.ReparsePoint) != 0
                    ? directory.ResolveLinkTarget(returnFinalTarget: true)?.FullName
                        ?? throw new IOException("Cannot resolve the private helper state's temporary root.")
                    : directory.FullName;
            }
            return resolved;
        }
    }
}
