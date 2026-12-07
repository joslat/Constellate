using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

/// <summary>
/// What Claude Code writes between its tool calls during a turn (docs/contract-decisions-interim-words.md): each text block of a
/// top-level message is recorded as written, in order, before the calls that follow it, when replies are captured. The block
/// that is the turn's result is its reply and is not recorded twice. A sub-agent's words, blank blocks and words outside an
/// active turn are not recorded.
/// </summary>
public sealed class ClaudeBriefWordsTests
{
    private const string Brief = "Read the rule, then write the importer.";
    private const string FollowUp = "Now tick step 2.";
    private const string Reply = "  Steps 1 and 2 are done.\r\nThe importer is written.  ";
    private const string NativeSession = "controlled-native-words";
    private static readonly string[] Said =
    [
        "I'll read the rule first.",
        "  Reading it now 🔎\r\n",
        "Step 1 is done.",
        "Now step 2.",
        "Ticking step 2 in PLAN.md."
    ];
    private const string SubAgentWords = "A sub-agent writes these words.";
    private const string AfterTurn = "Words outside any turn.";

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TheWordsBetweenToolCallsAreRecordedInOrderAndTheReplyOnceOnlyWhenRepliesAreCaptured(bool capture)
    {
        var root = Directory.CreateTempSubdirectory("constellate-words-");
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(40));
        var ct = deadline.Token;
        Task<ClaudeBriefResult>? run = null;
        try
        {
            var binding = StandardCliProtocolTests.Binding();
            var dotnet = StandardCliRunTests.Dotnet();
            var interaction = new ClaudeBriefSession();
            var options = new StandardCliOptions(StandardCliHarness.ClaudeCode, dotnet, dotnet,
                typeof(MindHost).Assembly.Location, Path.Combine(root.FullName, "owned-runs"), "task:controlled", binding)
            {
                ExecutablePrefix = [typeof(SyntheticCliProgram).Assembly.Location, "--synthetic-brief-words", root.FullName, "turns"]
            };
            var events = new List<SceneEvent>();
            run = ClaudeBriefRun.ExecuteAsync(new(options, root.CreateSubdirectory("checkout").FullName, Brief, ClaudeBriefModel.Sonnet)
            { Interaction = interaction, CaptureReplies = capture }, Sink(events), ct);
            while (!interaction.Activity.CanFollowUp) await Task.Delay(10, ct);
            var id = Guid.NewGuid();
            var source = SessionCommandEvent.RequestSource(id);
            await interaction.DispatchAsync(new(new(1, source, DateTimeOffset.UtcNow, binding.Workspace, null, HarnessId.None,
                    SceneKind.SessionCommandRequested, Observed.Observed, JsonSerializer.SerializeToElement(new
                    {
                        Task = new { id = "task:controlled" }, Session = new { id = binding.Session },
                        Command = new { id, action = SessionCommandEvent.FollowUp, text = FollowUp }
                    })),
                new("request-receipt", binding.Workspace, source, 1), new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false))).WaitAsync(ct);
            var result = await run.WaitAsync(ct);
            Assert.Equal(StandardCliOutcome.Completed, result.ProcessOutcome);
            Assert.True(result.ResultSucceeded);

            var recorded = JsonSerializer.Serialize(events);
            Assert.DoesNotContain(SubAgentWords, recorded);
            Assert.DoesNotContain(AfterTurn, recorded);
            var words = events.Where(item => item.Kind == SceneKind.InterimWordsObserved).ToArray();
            var replies = events.Where(item => item.Kind == SceneKind.TurnEnded).ToArray();
            if (!capture)
            {
                Assert.Empty(words);
                Assert.Empty(replies);
                Assert.DoesNotContain(Said[2], recorded);
                return;
            }

            // Every block in the order written; the result's own words only as the reply, once per turn.
            Assert.Equal(Said, words.Select(item => item.Payload.GetProperty("Interaction").GetProperty("text").GetString()));
            Assert.Equal(new[] { Reply, Reply }, replies.Select(item => item.Payload.GetProperty("Interaction").GetProperty("text").GetString()));
            Assert.All(words, item =>
            {
                Assert.True(SceneEventValidation.ValidatePayload(item));
                Assert.True(InterimWordsEvent.IsIdentity(item.SourceId));
                var interaction = item.Payload.GetProperty("Interaction");
                Assert.Equal(item.SourceId, interaction.GetProperty("id").GetString());
                Assert.Equal("claude-code", interaction.GetProperty("author").GetString());
                Assert.Equal(item.At, interaction.GetProperty("at").GetDateTimeOffset());
                Assert.Equal((binding.Session, binding.Workspace, HarnessId.ClaudeCode, Observed.Observed), (item.Session, item.Workspace, item.Harness, item.How));
            });
            Assert.Equal(words.Length, words.Select(item => item.SourceId).Distinct(StringComparer.Ordinal).Count());
            // Two blocks of one message share their frame; the brief's turn and the follow-up's are named apart.
            Assert.Equal(Turn(words[2]), Turn(words[0]));
            Assert.NotEqual(Turn(words[0]), Turn(words[4]));
            Assert.Equal(Turn(replies[0]), Turn(words[0]));
            Assert.Equal(Turn(replies[1]), Turn(words[4]));

            // In the ledger's order: the words that came with the call before the call; every word of a turn before its reply.
            int At(SceneEvent item) => events.IndexOf(item);
            var read = Assert.Single(events, item => item.Kind == SceneKind.ToolCalled);
            Assert.True(At(words[0]) < At(words[1]) && At(words[1]) < At(read));
            Assert.True(At(read) < At(words[2]) && At(words[3]) < At(replies[0]));
            Assert.True(At(replies[0]) < At(words[4]) && At(words[4]) < At(replies[1]));
        }
        finally
        {
            await deadline.CancelAsync();
            if (run is not null) try { await run; } catch (OperationCanceledException) { }
            root.Delete(recursive: true);
        }

        static string Turn(SceneEvent item) => item.SourceId.Split(':')[1];
    }

    /// <summary>Words held as a possible result when the process stops before the result were still said while it worked.</summary>
    [Fact]
    public async Task WordsHeldWhenTheProcessStopsBeforeItsTurnsResultAreStillRecorded()
    {
        var root = Directory.CreateTempSubdirectory("constellate-words-cut-");
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(40));
        try
        {
            var dotnet = StandardCliRunTests.Dotnet();
            var options = new StandardCliOptions(StandardCliHarness.ClaudeCode, dotnet, dotnet,
                typeof(MindHost).Assembly.Location, Path.Combine(root.FullName, "owned-runs"), "task:controlled", StandardCliProtocolTests.Binding())
            {
                ExecutablePrefix = [typeof(SyntheticCliProgram).Assembly.Location, "--synthetic-brief-words", root.FullName, "cut"]
            };
            var events = new List<SceneEvent>();
            var result = await ClaudeBriefRun.ExecuteAsync(new(options, root.CreateSubdirectory("checkout").FullName, Brief, ClaudeBriefModel.Sonnet)
            { Interaction = new ClaudeBriefSession(), CaptureReplies = true }, Sink(events), deadline.Token);
            Assert.Null(result.ResultSucceeded);
            Assert.DoesNotContain(events, item => item.Kind == SceneKind.TurnEnded);
            Assert.Equal(new[] { Said[0], Said[2] }, events.Where(item => item.Kind == SceneKind.InterimWordsObserved)
                .Select(item => item.Payload.GetProperty("Interaction").GetProperty("text").GetString()));
        }
        finally { root.Delete(recursive: true); }
    }

    private static ClaudeEventSink Sink(List<SceneEvent> events) => (item, _) =>
    {
        var projected = SceneEventValidation.ValidatePayload(item);
        int seq;
        lock (events) { events.Add(item); seq = events.Count; }
        return Task.FromResult(new RecordedEvent(item with { Seq = seq }, new("receipt-" + seq, item.Workspace, item.SourceId, seq),
            new(projected ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly, ExportStatus.NotApplicable, false)));
    };

    /// <summary>The controlled Claude Code child: two turns with words, a call, a sub-agent's words and words after the turn.</summary>
    internal static async Task<int> RunChildAsync(string mode, string[] args)
    {
        Console.InputEncoding = new UTF8Encoding(false);
        Console.OutputEncoding = new UTF8Encoding(false);
        if (!args.Contains("--input-format") || !args.Contains("--replay-user-messages")) return 42;
        var initialization = await ReadAsync();
        if (initialization.GetProperty("request").GetProperty("subtype").GetString() != "initialize") return 43;
        Emit(new { type = "control_response", response = new { request_id = initialization.GetProperty("request_id"), subtype = "success" } });
        var initial = await ReadAsync();
        if (!Matches(initial, Brief, "")) return 44;
        Start(initial);
        Assistant(null, Text(Said[0]));
        if (mode == "cut")
        {
            // The last words of the turn, then the process ends without a result.
            Assistant(null, Text(Said[2]));
            return 0;
        }
        Assistant(null, Text(Said[1]), new { type = "tool_use", id = "toolu_read", name = "Read", input = new { file_path = "rule.md" } });
        Emit(new
        {
            type = "user", session_id = NativeSession, parent_tool_use_id = (string?)null,
            message = new { role = "user", content = new object[] { new { type = "tool_result", tool_use_id = "toolu_read", content = "output" } } }
        });
        Assistant("toolu_task", Text(SubAgentWords));
        Assistant(null, Text(" \r\n "));
        Assistant(null, Text(Said[2]), Text(Said[3]));
        Assistant(null, Text(Reply));
        Result();
        var follow = await ReadAsync();
        if (!Matches(follow, FollowUp, NativeSession)) return 45;
        Start(follow);
        Assistant(null, Text(Said[4]));
        Result();
        Assistant(null, Text(AfterTurn));
        return 0;

        static object Text(string text) => new { type = "text", text };
        static void Assistant(string? parent, params object[] content) => Emit(new
        {
            type = "assistant", session_id = NativeSession, parent_tool_use_id = parent, message = new { role = "assistant", content }
        });
        static void Start(JsonElement value)
        {
            Emit(new { type = "system", subtype = "init", session_id = NativeSession });
            Emit(new { type = "user", isReplay = true, session_id = NativeSession, uuid = value.GetProperty("uuid"), message = value.GetProperty("message") });
        }
        static void Result() => Emit(new { type = "result", subtype = "success", session_id = NativeSession, is_error = false, result = Reply });
        static async Task<JsonElement> ReadAsync()
        {
            using var document = JsonDocument.Parse(await Console.In.ReadLineAsync() ?? throw new EndOfStreamException());
            return document.RootElement.Clone();
        }
        static bool Matches(JsonElement value, string expected, string session) =>
            value.GetProperty("type").GetString() == "user" && value.GetProperty("session_id").GetString() == session &&
            value.GetProperty("message").GetProperty("content")[0].GetProperty("text").GetString() == expected;
        static void Emit(object value) => Console.WriteLine(JsonSerializer.Serialize(value));
    }
}
