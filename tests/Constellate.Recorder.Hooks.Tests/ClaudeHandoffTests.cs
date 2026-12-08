using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Constellate.Contracts;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed partial class ClaudeHandoffTests
{
    [Fact]
    public async Task PrepareUsesSelectedCheckoutTaskOnlyAndNoFixtureOrRepositoryInitialization()
    {
        await using var fixture = new Fixture(); var options = fixture.Options();
        var launch = await StandardCliLaunch.PrepareRecipientAsync(options, default);
        Assert.Equal(fixture.Checkout, launch.WorkspaceDirectory); Assert.Equal(Fixture.TaskId, launch.Stdin); Assert.Equal(Fixture.TaskId, launch.Prompt);
        Assert.False(Directory.Exists(Path.Combine(fixture.Checkout, ".git"))); Assert.Empty(Directory.EnumerateFileSystemEntries(fixture.Checkout));
        var args = launch.StartInfo().ArgumentList.ToArray();
        Assert.Equal(ClaudeHandoffOptions.Policy, args[Array.IndexOf(args, "--append-system-prompt") + 1]);
        Assert.DoesNotContain(ClaudeCodingOptions.FixerPolicy, args); Assert.DoesNotContain("FixtureApi.md", string.Join(" ", args));
        Assert.Contains("mcp__constellate__read_handover", args); Assert.Contains("mcp__constellate__read_decision", args);
        Assert.Equal("", args[Array.IndexOf(args, "--tools") + 1]); Assert.Contains("sonnet", args); Assert.Contains("low", args);
        Assert.DoesNotContain(fixture.Binding.Token, string.Join(" ", args));
        using var connection = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(launch.Directory, "mcp.json")));
        Assert.Contains("bridge-owned", connection.RootElement.GetRawText());
        var editable = await StandardCliLaunch.PrepareRecipientAsync(fixture.Options(fileTools: true), default);
        Assert.Equal("Read,Write,Edit", editable.StartInfo().ArgumentList.SkipWhile(value => value != "--tools").Skip(1).First());
        // A hand-over recipient gets no Bash, with or without file tools: only a coding session may run its tests (8 December).
        Assert.DoesNotContain(args.Concat(editable.StartInfo().ArgumentList), arg => arg.Contains("Bash", StringComparison.Ordinal));
        var settings = await File.ReadAllTextAsync(Path.Combine(editable.Directory, "settings.json"));
        Assert.Contains("blockWritesOutsideWorkingDirectories", settings); Assert.Contains("./.git/**", settings); Assert.Contains("./.relate/**", settings);
        Assert.Equal(0, fixture.Starts); Assert.Equal(0, fixture.Ends);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RecipientPreservesExplicitBitdeerRouteAndEveryTaskOnlyPolicy(bool fileTools)
    {
        await using var fixture = new Fixture();
        var route = new ClaudeBitdeerRoute(ClaudeBitdeerRouteTests.FixtureModel, ClaudeBitdeerRouteTests.FixtureCredential);
        var options = fixture.Options(fileTools: fileTools, bitdeerRoute: route);
        Assert.Same(route, options.Launch.BitdeerRoute); Assert.Same(route, options.Launch.BitdeerRoute);
        var routed = await StandardCliLaunch.PrepareRecipientAsync(options, default);
        var plain = await StandardCliLaunch.PrepareRecipientAsync(fixture.Options(fileTools: fileTools), default);
        Assert.Equal(plain.StartInfo().ArgumentList.Select(a => a.Replace(plain.Directory, "<private>", StringComparison.Ordinal)),
            routed.StartInfo().ArgumentList.Select(a => a.Replace(routed.Directory, "<private>", StringComparison.Ordinal)));
        Assert.Equal(Fixture.TaskId, routed.Prompt); Assert.Equal(Fixture.TaskId, routed.Stdin);
        Assert.True(routed.StartInfo().Environment["ANTHROPIC_AUTH_TOKEN"] == ClaudeBitdeerRouteTests.FixtureCredential, "recipient-route-not-propagated");
        Assert.All(new[] { "ANTHROPIC_DEFAULT_OPUS_MODEL", "ANTHROPIC_DEFAULT_SONNET_MODEL", "ANTHROPIC_DEFAULT_HAIKU_MODEL" },
            name => Assert.Equal(ClaudeBitdeerRouteTests.FixtureModel, routed.StartInfo().Environment[name]));
        Assert.DoesNotContain(ClaudeBitdeerRouteTests.FixtureCredential, JsonSerializer.Serialize(options));
        Assert.DoesNotContain(ClaudeBitdeerRouteTests.FixtureCredential, options.ToString());
        Assert.False(JsonSerializer.SerializeToElement(options).TryGetProperty(nameof(options.BitdeerRoute), out _));
        Assert.Equal(0, fixture.Starts); Assert.Equal(0, fixture.Ends);
    }

    [Fact]
    public async Task NativeContextAndCurrentRuleCorrelateWithoutAssistantTextOrHeadAtFinishAssumptions()
    {
        await using var fixture = new Fixture(); var options = fixture.Options(); var protocol = new ClaudeHandoffProtocol(options);
        await Feed(protocol, fixture.Frames()); Assert.NotNull(protocol.Observation);
        var before = fixture.Snapshot(); fixture.Start(DateTimeOffset.UtcNow);
        // A later independent canonical rule observation cannot replace the exact issued packet oracle.
        var laterAt = DateTimeOffset.UtcNow;
        fixture.Add(SceneKind.SettingsChanged, "source", HarnessId.Copilot, new { Workspace = new { id = Fixture.Workspace, name = "Controlled" },
            Task = new { id = Fixture.TaskId, goal = "Controlled goal" }, Decision = new { key = "rule:a" },
            Revision = new { id = "revision:later", text = "Later current head", basis = "agent-inferred", state = "proposed", at = laterAt } }, at: laterAt);
        await ClaudeHandoffCorrelation.RequireAsync(options, protocol.Observation!, before, fixture.Snapshot(), (_, _) => Task.FromResult(fixture.Packet), default);
        Assert.Equal(fixture.Packet.Includes[0].Text, protocol.Observation!.Reads[0].Packet.Includes[0].Text);
    }

    [Theory]
    [InlineData("task")]
    [InlineData("goal")]
    [InlineData("note")]
    [InlineData("git")]
    [InlineData("directory")]
    [InlineData("duplicate-keys")]
    [InlineData("foreign-key")]
    [InlineData("rule-before-context")]
    [InlineData("missing-rule")]
    [InlineData("missing-native-session")]
    [InlineData("unoffered-tool")]
    [InlineData("nested-session")]
    [InlineData("duplicate-call")]
    [InlineData("error")]
    [InlineData("wrapped-error")]
    [InlineData("prose-only")]
    public async Task NativeClaimsMissingFactsAndWrongScopeNeverBecomeComplete(string fault)
    {
        await using var fixture = new Fixture(); var frames = fixture.Frames().Select(frame => JsonNode.Parse(frame)).ToArray();
        var context = frames[2]!["message"]!["content"]![0]!["content"]!;
        switch (fault)
        {
            case "task": frames[1]!["message"]!["content"]![0]!["input"]!["task"] = "other-task"; break;
            case "goal": context["Handoff"]!["goal"] = "Other goal"; break;
            case "note": context["Handoff"]!["note"] = "Changed note"; break;
            case "git": context["Handoff"]!["Git"]!["commit"] = new string('b', 40); break;
            case "directory": context["WorkingDirectory"] = fixture.Root; break;
            case "duplicate-keys": context["RequiredKeys"] = new JsonArray("rule:a", "rule:a"); break;
            case "foreign-key": frames[3]!["message"]!["content"]![0]!["input"]!["key"] = "rule:other"; break;
            case "rule-before-context": (frames[1], frames[3]) = (frames[3], frames[1]); break;
            case "missing-rule": frames = frames.Where((_, index) => index is not (3 or 4)).ToArray(); break;
            case "missing-native-session": frames[0]!.AsObject().Remove("session_id"); break;
            case "unoffered-tool": frames[1]!["message"]!["content"]![0]!["name"] = "Bash"; break;
            case "nested-session": frames[1]!["parent_tool_use_id"] = "unrelated-parent"; break;
            case "duplicate-call": frames[3]!["message"]!["content"]![0]!["id"] = "native-context"; break;
            case "error": frames[2]!["message"]!["content"]![0]!["is_error"] = true; break;
            case "wrapped-error": frames[2]!["message"]!["content"]![0]!["content"] = new JsonObject { ["isError"] = true, ["structuredContent"] = context.DeepClone() }; break;
            default: frames = [frames[0], JsonNode.Parse(JsonSerializer.Serialize(new { type = "assistant", session_id = "native:controlled", message = new { content = new[] { new { type = "text", text = "I received every rule." } } } })), frames[^1]]; break;
        }
        var protocol = new ClaudeHandoffProtocol(fixture.Options());
        await Assert.ThrowsAsync<InvalidDataException>(() => Feed(protocol, frames.Select(frame => frame!.ToJsonString())));
        Assert.True(protocol.Failed); Assert.False(protocol.Complete); Assert.Null(protocol.Observation);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task KnownMcpTextAndStructuredWrappersKeepExactResults(bool structured)
    {
        await using var fixture = new Fixture(); var frames = fixture.Frames().Select(frame => JsonNode.Parse(frame)).ToArray();
        foreach (var index in new[] { 2, 4 })
        {
            var block = frames[index]!["message"]!["content"]![0]!; var content = block["content"]!;
            block["content"] = structured ? new JsonObject { ["isError"] = false, ["structuredContent"] = content.DeepClone() } :
                new JsonArray(new JsonObject { ["type"] = "text", ["text"] = content.ToJsonString() });
        }
        var protocol = new ClaudeHandoffProtocol(fixture.Options()); await Feed(protocol, frames.Select(frame => frame!.ToJsonString()));
        Assert.True(protocol.Complete);
        Assert.True(JsonElement.DeepEquals(JsonSerializer.SerializeToElement(fixture.Packet, SceneEventJson.Options),
            JsonSerializer.SerializeToElement(protocol.Observation!.Reads[0].Packet, SceneEventJson.Options)));
    }

    [Fact]
    public async Task EmptyContextHasNoInventedPacketOrOracleRead()
    {
        await using var fixture = new Fixture(empty: true); var options = fixture.Options(); var protocol = new ClaudeHandoffProtocol(options);
        await Feed(protocol, fixture.Frames()); var before = fixture.Snapshot(); fixture.Start(DateTimeOffset.UtcNow);
        await ClaudeHandoffCorrelation.RequireAsync(options, protocol.Observation!, before, fixture.Snapshot(), (_, _) => throw new InvalidOperationException("empty-scope-oracle-called"), default);
        Assert.Empty(protocol.Observation!.RequiredKeys); Assert.Empty(protocol.Observation.Reads);
    }

    [Theory]
    [InlineData("src/file.cs", true)]
    [InlineData("../outside.txt", false)]
    [InlineData(".git/config", false)]
    [InlineData(".relate/private.txt", false)]
    public async Task ConfiguredFileToolsStayContainedWithoutClaimingArtifactCapture(string path, bool allowed)
    {
        await using var fixture = new Fixture(); var options = fixture.Options(fileTools: true);
        var frames = fixture.Frames(fileTools: true).ToList(); var final = frames[^1]; frames.RemoveAt(frames.Count - 1);
        frames.Add(JsonSerializer.Serialize(new { type = "assistant", session_id = "native:controlled", message = new { content = new[] {
            new { type = "tool_use", id = "file-call", name = "Write", input = new { file_path = path, content = "controlled text" } } } } }));
        frames.Add(JsonSerializer.Serialize(new { type = "user", session_id = "native:controlled", message = new { content = new[] {
            new { type = "tool_result", tool_use_id = "file-call", content = "controlled native acknowledgement", is_error = false } } } })); frames.Add(final);
        var protocol = new ClaudeHandoffProtocol(options);
        if (allowed) { await Feed(protocol, frames); Assert.True(protocol.Complete); Assert.Single(protocol.Observation!.Reads); }
        else { await Assert.ThrowsAsync<InvalidDataException>(() => Feed(protocol, frames)); Assert.False(protocol.Complete); }
        Assert.Empty(Directory.EnumerateFileSystemEntries(fixture.Checkout)); // Only controlled frames, no claimed physical write.
    }

    [Theory]
    [InlineData("raw-context")]
    [InlineData("wrong-recipient")]
    [InlineData("wrong-receipt")]
    [InlineData("wrong-key")]
    [InlineData("altered-text")]
    [InlineData("prefix")]
    [InlineData("missing-context")]
    public async Task CorrelationRequiresCanonicalOwnershipAndFullExactIssuedPacket(string fault)
    {
        await using var fixture = new Fixture(); var options = fixture.Options(); var protocol = new ClaudeHandoffProtocol(options);
        await Feed(protocol, fixture.Frames()); var before = fixture.Snapshot(); fixture.Start(DateTimeOffset.UtcNow);
        await ClaudeHandoffCorrelation.RequireAsync(options, protocol.Observation!, before, fixture.Snapshot(), (_, _) => Task.FromResult(fixture.Packet), default);
        var after = fixture.Snapshot().ToArray(); var oracle = fixture.Packet;
        if (fault == "raw-context") after[3] = after[3] with { Metadata = after[3].Metadata with { Projection = ProjectionDisposition.RawOnly } };
        if (fault == "wrong-recipient") after[4] = after[4] with { Event = after[4].Event with { Session = "other" } };
        if (fault == "wrong-receipt") after[4] = after[4] with { Receipt = after[4].Receipt with { SourceId = "other" } };
        if (fault == "wrong-key")
        { var payload = JsonNode.Parse(after[4].Event.Payload.GetRawText())!; payload["key"] = "rule:other"; after[4] = after[4] with { Event = after[4].Event with { Payload = JsonSerializer.SerializeToElement(payload) } }; }
        if (fault == "altered-text") oracle = oracle with { Includes = [oracle.Includes[0] with { Text = "Altered text with the same ids" }] };
        if (fault == "prefix") after[1] = after[1] with { Event = after[1].Event with { At = after[1].Event.At.AddMinutes(1) } };
        if (fault == "missing-context") after = after.Where((_, index) => index != 3).ToArray();
        await Assert.ThrowsAsync<InvalidDataException>(() => ClaudeHandoffCorrelation.RequireAsync(options, protocol.Observation!, before, after, (_, _) => Task.FromResult(oracle), default));
    }

    [Fact]
    public async Task ControlledChildGetsExactTaskBytesAndOneRetainedRunThenSettlesBeforeSuccess()
    {
        await using var fixture = new Fixture(); var script = await fixture.Script();
        await using var run = await ClaudeHandoffRun.PrepareAsync(fixture.Options(script: script));
        Assert.Equal(0, fixture.Starts); var original = run.ExecuteAsync(); Assert.Same(original, run.ExecuteAsync());
        var result = await original.WaitAsync(TimeSpan.FromSeconds(20));
        Assert.True(result.ReadsCorrelated, $"process={result.Process?.Outcome};exit={result.Process?.ExitCode};start={result.StartRecorded};end={result.EndRecorded};bridge={result.Bridge?.OwnedClosed}");
        Assert.NotNull(result.Observation); Assert.Equal(1, fixture.Starts); Assert.Equal(1, fixture.Ends);
        Assert.True(result.Process!.ChildClosed && result.Process.PipesDrained); Assert.Equal(0, result.Process.ExitCode);
        Assert.Equal("not reported", result.TaskSuccess); Assert.Equal("not reported", result.FileCapture);
        Assert.DoesNotContain(fixture.Snapshot(), record => record.Event.Kind == SceneKind.SessionContinued);
        await run.DisposeAsync(); Assert.Throws<ObjectDisposedException>(() => { _ = run.ExecuteAsync(); });
    }

    [Fact]
    public async Task CancellationDuringIgnoredStartWaitsOriginalCallbackAndPreventsTaskInput()
    {
        await using var fixture = new Fixture(); var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var options = fixture.Options(script: "wait", started: async (at, _) => { entered.TrySetResult(); await release.Task; return fixture.Start(at, seed: false); });
        await using var run = await ClaudeHandoffRun.PrepareAsync(options); var original = run.ExecuteAsync(); Task close = Task.CompletedTask;
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10)); close = run.DisposeAsync().AsTask(); Assert.False(close.IsCompleted);
            release.TrySetResult(); await close.WaitAsync(TimeSpan.FromSeconds(20)); var result = await original;
            Assert.False(result.ReadsCorrelated); Assert.Null(result.Observation); Assert.Equal(0, result.Process!.StdoutBytes);
            Assert.True(result.Process.ChildClosed && result.Process.PipesDrained); Assert.Equal(1, fixture.Starts);
        }
        finally { release.TrySetResult(); await close; }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LateCanonicalOrIssuedOracleSuccessAfterCancellationCannotPublishCorrelation(bool atOracle)
    {
        await using var fixture = new Fixture(); var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); var reads = 0;
        var script = await fixture.Script();
        var options = fixture.Options(script: script,
            canonical: async _ => { if (!atOracle && ++reads > 1) { entered.TrySetResult(); await release.Task; } return fixture.Snapshot(); },
            oracle: async (_, _) => { if (atOracle) { entered.TrySetResult(); await release.Task; } return fixture.Packet; });
        using var cancellation = new CancellationTokenSource(); await using var run = await ClaudeHandoffRun.PrepareAsync(options);
        var original = run.ExecuteAsync(cancellation.Token); Task close = Task.CompletedTask;
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(15)); cancellation.Cancel(); close = run.DisposeAsync().AsTask(); Assert.False(close.IsCompleted);
            release.TrySetResult(); await close.WaitAsync(TimeSpan.FromSeconds(20)); Assert.False((await original).ReadsCorrelated); Assert.Null((await original).Observation);
        }
        finally { release.TrySetResult(); await close; }
    }

    private static async Task Feed(ClaudeHandoffProtocol protocol, IEnumerable<string> frames)
    { long ordinal = 0; foreach (var frame in frames) await protocol.AcceptAsync(Encoding.UTF8.GetBytes(frame), ++ordinal, DateTimeOffset.UtcNow); }

    private sealed class Fixture : IAsyncDisposable
    {
        internal const string Workspace = "controlled-handoff";
        internal const string TaskId = "task:雪-opaque";
        private readonly string parent = Path.Combine(AppContext.BaseDirectory, "C21Fixtures");
        internal string Root { get; }
        internal string Checkout => Path.Combine(Root, "checkout");
        internal StandardCliBinding Binding { get; } = new(new("http://127.0.0.1:12345/mcp"), Workspace, "recipient", "recipient-owner", new string('t', 32));
        internal JsonElement Handoff { get; }
        internal Packet Packet { get; } = new("packet:controlled", [new("revision:issued", "Exact issued current rule café.", "agent-inferred", "proposed", DateTimeOffset.UnixEpoch, true)]);
        private readonly List<RecordedEvent> records = [];
        private readonly bool empty;
        internal int Starts; internal int Ends;
        internal Fixture(bool empty = false)
        {
            this.empty = empty;
            Root = Path.Combine(parent, Guid.NewGuid().ToString("N")); Directory.CreateDirectory(Checkout);
            Handoff = JsonSerializer.SerializeToElement(new { id = "handoff:controlled", task = TaskId, goal = "Controlled goal", from = "source", to = "recipient", targetHarness = "ClaudeCode",
                Git = new { repository = "repo:controlled", folder = "checkout", branch = "main", commit = new string('a', 40), dirty = false, dirtyOverride = false }, note = "  Context/rule receipt only.\r\n雪  ", transcript = (object?)null });
            Add(SceneKind.SessionStarted, "source", HarnessId.Copilot, new { Task = new { id = TaskId } });
            Add(SceneKind.HandoffRequested, "source", HarnessId.Copilot, new { handoverProtocol = "handover-v1", Handoff });
        }
        internal ClaudeHandoffOptions Options(bool fileTools = false, string? script = null,
            Func<DateTimeOffset, CancellationToken, Task<RecordedEvent>>? started = null,
            Func<CancellationToken, Task<IReadOnlyList<RecordedEvent>>>? canonical = null,
            Func<string, CancellationToken, Task<Packet>>? oracle = null, ClaudeBitdeerRoute? bitdeerRoute = null) => new(StandardCliRunTests.Dotnet(), StandardCliRunTests.Dotnet(),
            typeof(SyntheticCliProgram).Assembly.Location, Path.Combine(Root, "private"), Checkout, TaskId, Binding, Handoff,
            started ?? ((at, _) => Task.FromResult(Start(at))),
            (at, _) => { Ends++; return Task.FromResult(Add(SceneKind.SessionEnded, "recipient", HarnessId.ClaudeCode, new { }, at)); },
            canonical ?? (_ => Task.FromResult(Snapshot())), oracle ?? ((_, _) => Task.FromResult(Packet)))
            { AllowFileTools = fileTools, BitdeerRoute = bitdeerRoute, Timeout = TimeSpan.FromSeconds(5), ExecutablePrefix = [typeof(SyntheticCliProgram).Assembly.Location,
                "--synthetic-handoff", script ?? "wait", Convert.ToBase64String(Encoding.UTF8.GetBytes(TaskId))],
                ObserveBridge = async (scope, _) => { await scope.CliSettled; return new(true, true, 0, true, false); } };
        internal RecordedEvent Start(DateTimeOffset at, bool seed = true)
        { Starts++; var result = Add(SceneKind.SessionStarted, "recipient", HarnessId.ClaudeCode, new { Task = new { id = TaskId } }, at); if (seed) SeedReads(); return result; }
        internal void SeedReads()
        {
            Add(SceneKind.ToolReturned, "recipient", HarnessId.ClaudeCode, new { handoverProtocol = "handover-v1", tool = "read_handover", Handoff = new { id = "handoff:controlled" }, requiredKeys = empty ? [] : new[] { "rule:a" }, basis = "tool returned" }, source: "host:context");
            if (!empty) Add(SceneKind.ToolReturned, "recipient", HarnessId.ClaudeCode, new { tool = "read_decision", key = "rule:a", Packet = new { id = Packet.Id }, Revision = new { id = Packet.Includes[0].Id }, basis = "tool returned" });
        }
        internal RecordedEvent Add(SceneKind kind, string session, HarnessId harness, object payload, DateTimeOffset? at = null, string? source = null)
        {
            lock (records)
            {
                var item = new SceneEvent(records.Count + 1, source ?? "host:controlled:" + (records.Count + 1), at ?? DateTimeOffset.UtcNow, Workspace, session, harness, kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));
                var record = new RecordedEvent(item, new("receipt:" + item.Seq, Workspace, item.SourceId, item.Seq), new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false)); records.Add(record); return record;
            }
        }
        internal IReadOnlyList<RecordedEvent> Snapshot() { lock (records) return records.ToArray(); }
        internal IEnumerable<string> Frames(bool fileTools = false)
        {
            var values = new List<object>
            {
                new { type = "system", subtype = "init", session_id = "native:controlled", model = "controlled-model", plugins = Array.Empty<string>(), tools = new[] { "mcp__constellate__read_handover", "mcp__constellate__read_decision", "EndConversation" }.Concat(fileTools ? new[] { "Read", "Write", "Edit" } : []), mcp_servers = new[] { new { name = "constellate", status = "connected" } } },
                Use("native-context", "read_handover", new { task = TaskId }), Return("native-context", new { Handoff, WorkingDirectory = Checkout, ContextSourceId = "host:context", RequiredKeys = empty ? [] : new[] { "rule:a" } })
            };
            if (!empty) { values.Add(Use("native-rule", "read_decision", new { key = "rule:a" })); values.Add(Return("native-rule", Packet)); }
            values.Add(new { type = "result", subtype = "success", session_id = "native:controlled", is_error = false });
            return values.Select(value => JsonSerializer.Serialize(value));
        }
        internal async Task<string> Script() { var path = Path.Combine(Root, "frames.jsonl"); await File.WriteAllLinesAsync(path, Frames()); return path; }
        private static object Use(string id, string method, object input) => new { type = "assistant", session_id = "native:controlled", message = new { content = new[] { new { type = "tool_use", id, name = "mcp__constellate__" + method, input } } } };
        private static object Return(string id, object content) => new { type = "user", session_id = "native:controlled", message = new { content = new[] { new { type = "tool_result", tool_use_id = id, content, is_error = false } } } };
        public ValueTask DisposeAsync()
        {
            var full = Path.GetFullPath(Root);
            if (Path.GetDirectoryName(full) != Path.GetFullPath(parent) || !Guid.TryParseExact(Path.GetFileName(full), "N", out _)) throw new IOException("controlled_fixture_cleanup_boundary");
            Directory.Delete(full, true); return ValueTask.CompletedTask;
        }
    }
}
