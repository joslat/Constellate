using System.Text;
using System.Text.Json;
using Constellate.Contracts;
using Constellate.Mind.Host;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class ClaudeBriefInteractionTests
{
    private const string Initial = "  Initial brief: résumé 🌟\r\nKeep spacing.  ";
    private const string FollowUp = "  Follow up: second résumé 🌟\r\nKeep spacing.  ";
    private const string Recovery = "One more turn on the same process.";
    private const string NativeReplyText = "  Exact native reply.\r\nSecond line.  ";
    private const string NativeSession = "controlled-native";

    [Fact]
    public async Task UnknownResultStaysUnconfirmedAndOwnedStopClosesTheOriginalInput()
    {
        var root = Directory.CreateTempSubdirectory("constellate-interaction-end-");
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(deadline.Token);
        Task<ClaudeBriefResult>? original = null;
        try
        {
            var dotnet = StandardCliRunTests.Dotnet();
            var interaction = new ClaudeBriefSession();
            var options = new StandardCliOptions(StandardCliHarness.ClaudeCode, dotnet, dotnet,
                typeof(MindHost).Assembly.Location, Path.Combine(root.FullName, "owned-runs"), "task:controlled", StandardCliProtocolTests.Binding())
            {
                ExecutablePrefix = [typeof(SyntheticCliProgram).Assembly.Location, "--synthetic-brief-interactive", root.FullName, "end"]
            };
            var unknownResult = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            original = ClaudeBriefRun.ExecuteAsync(new(options, root.CreateSubdirectory("checkout").FullName, Initial, ClaudeBriefModel.Sonnet)
            { Interaction = interaction }, (item, _) =>
            {
                var projected = SceneEventValidation.ValidatePayload(item);
                if (item.Payload.TryGetProperty("Cli", out var cli) && cli.GetProperty("type").GetString() == "result")
                    unknownResult.TrySetResult();
                return Task.FromResult(new RecordedEvent(item with { Seq = 1 }, new("receipt", item.Workspace, item.SourceId, 1),
                    new(projected ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly, ExportStatus.NotApplicable, false)));
            }, stop.Token);
            await unknownResult.Task.WaitAsync(deadline.Token);
            Assert.False(interaction.Activity.CanFollowUp);
            await stop.CancelAsync();
            var result = await original.WaitAsync(deadline.Token);
            Assert.Equal(StandardCliOutcome.Cancelled, result.ProcessOutcome);
            // Stopped by its owner, not by the run's time limit.
            Assert.False(result.TimeLimitReached);
            Assert.Equal(0, result.ExitCode);
            Assert.Null(result.ResultSucceeded);
            Assert.True(File.Exists(Path.Combine(root.FullName, "eof-observed")));
        }
        finally
        {
            await stop.CancelAsync();
            if (original is not null) await original;
            root.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OwnedInteractionRetainsLateControlOrProvesTheInterruptWasSkipped(bool skip)
    {
        var root = Directory.CreateTempSubdirectory("constellate-interaction-");
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(35));
        var ct = deadline.Token;
        try
        {
            var checkout = root.CreateSubdirectory("checkout").FullName;
            var binding = StandardCliProtocolTests.Binding();
            var dotnet = StandardCliRunTests.Dotnet();
            var interaction = new ClaudeBriefSession();
            var options = new StandardCliOptions(StandardCliHarness.ClaudeCode, dotnet, dotnet,
                typeof(MindHost).Assembly.Location, Path.Combine(root.FullName, "owned-runs"), "task:controlled", binding)
            {
                ExecutablePrefix = [typeof(SyntheticCliProgram).Assembly.Location, "--synthetic-brief-interactive", root.FullName, skip ? "skip" : "late"]
            };
            var resultAtSink = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var releaseResult = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            if (!skip) releaseResult.SetResult();
            var events = new List<SceneEvent>();
            Task<ClaudeBriefResult>? run = null;
            var followUp = Request(Guid.NewGuid(), FollowUp);
            var target = followUp.Event.Payload.GetProperty("Command").GetProperty("id").GetGuid();
            var interrupt = Request(Guid.NewGuid(), target: target);
            try
            {
                run = ClaudeBriefRun.ExecuteAsync(new(options, checkout, Initial, ClaudeBriefModel.Sonnet) { Interaction = interaction, CaptureReplies = true },
                    RecordAsync, ct);
                await UntilAsync(() => interaction.Activity.CanFollowUp, ct);
                await interaction.DispatchAsync(followUp).WaitAsync(ct);
                await Assert.ThrowsAsync<InvalidOperationException>(() => interaction.DispatchAsync(followUp));
                await UntilAsync(() => interaction.Activity is { CanInterrupt: true, ActiveFollowUp: { } active } && active == target, ct);
                Task dispatched;
                if (skip)
                {
                    await File.WriteAllTextAsync(Path.Combine(root.FullName, "finish-turn"), "", ct);
                    await resultAtSink.Task.WaitAsync(ct);
                    // The reader observed the result but its receipt is still in flight.
                    dispatched = interaction.DispatchAsync(interrupt);
                    Assert.False(dispatched.IsCompleted);
                    Assert.False(interaction.Activity.CanFollowUp);
                    releaseResult.SetResult();
                }
                else
                {
                    dispatched = interaction.DispatchAsync(interrupt);
                    await resultAtSink.Task.WaitAsync(ct);
                    Assert.False(interaction.Activity.CanFollowUp);
                    await Assert.ThrowsAsync<InvalidOperationException>(() => interaction.DispatchAsync(Request(Guid.NewGuid(), Recovery)));
                    await File.WriteAllTextAsync(Path.Combine(root.FullName, "send-reply"), "", ct);
                }
                await dispatched.WaitAsync(ct);
                await UntilAsync(() => interaction.Activity.CanFollowUp, ct);
                await interaction.DispatchAsync(Request(Guid.NewGuid(), Recovery)).WaitAsync(ct);
                var closed = await run.WaitAsync(ct);
                Assert.Equal(StandardCliOutcome.Completed, closed.ProcessOutcome);
                Assert.Equal(0, closed.ExitCode);
                Assert.True(closed.ResultSucceeded);
                Assert.False(interaction.Activity.CanFollowUp);
                Assert.Equal(new[] { SessionCommandEvent.InputEcho, skip ? SessionCommandEvent.TurnSucceeded : SessionCommandEvent.TurnFailed,
                        skip ? SessionCommandEvent.DispatchSkipped : SessionCommandEvent.ControlAccepted, SessionCommandEvent.InputEcho, SessionCommandEvent.TurnSucceeded },
                    events.Where(item => item.Kind == SceneKind.SessionCommandObserved)
                        .Select(item => item.Payload.GetProperty("Command").GetProperty("fact").GetString()));
                Assert.Empty(root.EnumerateFiles("stdout.jsonl", SearchOption.AllDirectories));
                var replies = events.Where(item => item.Kind == SceneKind.TurnEnded).ToArray();
                Assert.Equal(skip ? 3 : 2, replies.Length);
                Assert.Equal(replies.Length, replies.Select(item => item.SourceId).ToHashSet(StringComparer.Ordinal).Count);
                Assert.All(replies, item =>
                {
                    var words = item.Payload.GetProperty("Interaction");
                    Assert.Equal(binding.Session, item.Session);
                    Assert.Equal("claude-code", words.GetProperty("author").GetString());
                    Assert.Equal(NativeReplyText, words.GetProperty("text").GetString());
                });
            }
            finally
            {
                await deadline.CancelAsync();
                if (run is not null) await run;
            }

            RecordedEvent Request(Guid id, string? text = null, Guid? target = null)
            {
                var payload = text is null
                    ? JsonSerializer.SerializeToElement(new { id, action = SessionCommandEvent.Interrupt, target })
                    : JsonSerializer.SerializeToElement(new { id, action = SessionCommandEvent.FollowUp, text });
                var source = SessionCommandEvent.RequestSource(id);
                return new(new(1, source, DateTimeOffset.UtcNow, binding.Workspace, null, HarnessId.None,
                        SceneKind.SessionCommandRequested, Observed.Observed, JsonSerializer.SerializeToElement(new
                        { Task = new { id = "task:controlled" }, Session = new { id = binding.Session }, Command = payload })),
                    new("request-receipt", binding.Workspace, source, 1), new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false));
            }

            async Task<RecordedEvent> RecordAsync(SceneEvent item, CancellationToken token)
            {
                var projected = SceneEventValidation.ValidatePayload(item);
                if (item.Kind == SceneKind.SessionCommandObserved && item.Payload.GetProperty("Command") is var command &&
                    command.GetProperty("id").GetGuid() == target &&
                    command.GetProperty("fact").GetString() is SessionCommandEvent.TurnSucceeded or SessionCommandEvent.TurnFailed)
                {
                    resultAtSink.TrySetResult();
                    await releaseResult.Task.WaitAsync(token);
                }
                int seq;
                lock (events) { events.Add(item); seq = events.Count; }
                return new(item with { Seq = seq }, new("receipt-" + seq, item.Workspace, item.SourceId, seq),
                    new(projected ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly, ExportStatus.NotApplicable, false));
            }
        }
        finally { root.Delete(recursive: true); }
    }

    /// <summary>
    /// The run's time limit stops the process while a message it echoed has no result, and a request saved for it was never given
    /// to it (8 December). Once the process has ended, each is recorded as ended with its process, at the exit the owner observed,
    /// with the time limit as the reason; nothing is said of how the turn went, and nothing is recorded twice.
    /// </summary>
    [Fact]
    public async Task MessagesLeftWithoutAResultWhenTheTimeLimitStopsTheProcessAreRecordedAsEndedWithIt()
    {
        var root = Directory.CreateTempSubdirectory("constellate-interaction-limit-");
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(40));
        var ct = deadline.Token;
        try
        {
            var binding = StandardCliProtocolTests.Binding();
            var dotnet = StandardCliRunTests.Dotnet();
            var interaction = new ClaudeBriefSession();
            var options = new StandardCliOptions(StandardCliHarness.ClaudeCode, dotnet, dotnet,
                typeof(MindHost).Assembly.Location, Path.Combine(root.FullName, "owned-runs"), "task:controlled", binding)
            {
                Timeout = TimeSpan.FromSeconds(6),
                ExecutablePrefix = [typeof(SyntheticCliProgram).Assembly.Location, "--synthetic-brief-interactive", root.FullName, "hang"]
            };
            var events = new List<SceneEvent>();
            var followUp = Request(Guid.NewGuid(), FollowUp);
            var sent = followUp.Event.Payload.GetProperty("Command").GetProperty("id").GetGuid();
            var unsent = Request(Guid.NewGuid(), Recovery);
            var saved = unsent.Event.Payload.GetProperty("Command").GetProperty("id").GetGuid();
            var run = ClaudeBriefRun.ExecuteAsync(new(options, root.CreateSubdirectory("checkout").FullName, Initial, ClaudeBriefModel.Sonnet)
                { Interaction = interaction }, RecordAsync, ct);
            await UntilAsync(() => interaction.Activity.CanFollowUp, ct);
            await interaction.DispatchAsync(followUp).WaitAsync(ct);
            await UntilAsync(() => Facts(sent).Contains(SessionCommandEvent.InputEcho), ct);
            // The turn is under way, so the next request is not given to the process; its save had already finished.
            await Assert.ThrowsAsync<InvalidOperationException>(() => interaction.DispatchAsync(unsent));
            interaction.Unsent(unsent);
            Assert.Equal(new[] { (sent, false), (saved, false) }, interaction.Unanswered);
            await Assert.ThrowsAsync<InvalidOperationException>(() => interaction.RecordProcessEndedAsync(DateTimeOffset.UtcNow, null, ct));

            var result = await run.WaitAsync(ct);
            Assert.Equal(StandardCliOutcome.Cancelled, result.ProcessOutcome);
            Assert.True(result.TimeLimitReached);
            // No idle limit was set: the hard cap stopped it.
            Assert.False(result.IdleLimitReached);
            var exited = Assert.IsType<DateTimeOffset>(result.ProcessExitAt);
            var ended = await interaction.RecordProcessEndedAsync(exited, SessionCommandEvent.EndedAtTimeLimit, ct);
            Assert.Equal(new[] { new ClaudeUnansweredCommand(sent, false, true), new ClaudeUnansweredCommand(saved, false, true) }, ended);
            Assert.Empty(interaction.Unanswered);
            Assert.Empty(await interaction.RecordProcessEndedAsync(exited, SessionCommandEvent.EndedAtTimeLimit, ct));

            var recorded = events.Where(item => item.Kind == SceneKind.SessionCommandObserved &&
                item.Payload.GetProperty("Command").GetProperty("fact").GetString() == SessionCommandEvent.ProcessEnded).ToArray();
            Assert.Equal(new[] { sent, saved }, recorded.Select(item => item.Payload.GetProperty("Command").GetProperty("id").GetGuid()));
            Assert.All(recorded, item =>
            {
                Assert.True(SceneEventValidation.ValidatePayload(item));
                Assert.Equal(exited, item.At);
                Assert.Equal(binding.Session, item.Session);
                Assert.Equal(SessionCommandEvent.EndedAtTimeLimit, item.Payload.GetProperty("Ended").GetProperty("reason").GetString());
                Assert.False(item.Payload.TryGetProperty("Native", out _));
            });
            // The echoed message keeps its echo and has no result: none was made up.
            Assert.Equal(new[] { SessionCommandEvent.InputEcho, SessionCommandEvent.ProcessEnded }, Facts(sent));
            Assert.Equal(new[] { SessionCommandEvent.ProcessEnded }, Facts(saved));

            string[] Facts(Guid id)
            {
                lock (events)
                    return events.Where(item => item.Kind == SceneKind.SessionCommandObserved &&
                            item.Payload.GetProperty("Command").GetProperty("id").GetGuid() == id)
                        .Select(item => item.Payload.GetProperty("Command").GetProperty("fact").GetString()!).ToArray();
            }

            RecordedEvent Request(Guid id, string text)
            {
                var source = SessionCommandEvent.RequestSource(id);
                return new(new(1, source, DateTimeOffset.UtcNow, binding.Workspace, null, HarnessId.None,
                        SceneKind.SessionCommandRequested, Observed.Observed, JsonSerializer.SerializeToElement(new
                        {
                            Task = new { id = "task:controlled" }, Session = new { id = binding.Session },
                            Command = new { id, action = SessionCommandEvent.FollowUp, text }
                        })),
                    new("request-receipt", binding.Workspace, source, 1), new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false));
            }

            Task<RecordedEvent> RecordAsync(SceneEvent item, CancellationToken token)
            {
                var projected = SceneEventValidation.ValidatePayload(item);
                int seq;
                lock (events) { events.Add(item); seq = events.Count; }
                return Task.FromResult(new RecordedEvent(item with { Seq = seq }, new("receipt-" + seq, item.Workspace, item.SourceId, seq),
                    new(projected ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly, ExportStatus.NotApplicable, false)));
            }
        }
        finally { root.Delete(recursive: true); }
    }

    /// <summary>
    /// The idle limit (8 December): a process is stopped once it has waited that long for a message after its last turn ended, as
    /// at its time limit; a turn under way longer than the limit is not stopped, and the wait is counted again from that turn's end.
    /// </summary>
    [Fact]
    public async Task TheIdleLimitStopsAProcessOnlyAfterItsLastTurnEndedAndNeverInTheMiddleOfATurn()
    {
        var root = Directory.CreateTempSubdirectory("constellate-interaction-idle-");
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var ct = deadline.Token;
        var idleLimit = TimeSpan.FromSeconds(1.5);
        try
        {
            var binding = StandardCliProtocolTests.Binding();
            var dotnet = StandardCliRunTests.Dotnet();
            var interaction = new ClaudeBriefSession();
            Assert.Null(interaction.IdleFor);
            var options = new StandardCliOptions(StandardCliHarness.ClaudeCode, dotnet, dotnet,
                typeof(MindHost).Assembly.Location, Path.Combine(root.FullName, "owned-runs"), "task:controlled", binding)
            {
                // A cap longer than three minutes is admitted for an interactive brief only.
                Timeout = TimeSpan.FromMinutes(30),
                ExecutablePrefix = [typeof(SyntheticCliProgram).Assembly.Location, "--synthetic-brief-interactive", root.FullName, "idle"]
            };
            var events = new List<(SceneEvent Item, long At)>();
            var followUp = Request(Guid.NewGuid(), FollowUp);
            var sent = followUp.Event.Payload.GetProperty("Command").GetProperty("id").GetGuid();
            var run = ClaudeBriefRun.ExecuteAsync(new(options, root.CreateSubdirectory("checkout").FullName, Initial, ClaudeBriefModel.Sonnet)
                { Interaction = interaction, IdleLimit = idleLimit }, RecordAsync, ct);
            await UntilAsync(() => interaction.Activity.CanFollowUp, ct);
            Assert.NotNull(interaction.IdleFor);
            await interaction.DispatchAsync(followUp).WaitAsync(ct);
            await UntilAsync(() => Facts().Contains(SessionCommandEvent.InputEcho), ct);
            // The turn runs longer than the idle limit: the process is not idle, and it is not stopped.
            Assert.Null(interaction.IdleFor);
            await Task.Delay(idleLimit * 2, ct);
            Assert.False(run.IsCompleted);
            await File.WriteAllTextAsync(Path.Combine(root.FullName, "finish-turn"), "", ct);
            await UntilAsync(() => Facts().Contains(SessionCommandEvent.TurnSucceeded), ct);
            var turnEnded = System.Diagnostics.Stopwatch.GetTimestamp();

            var result = await run.WaitAsync(ct);
            var waited = System.Diagnostics.Stopwatch.GetElapsedTime(turnEnded);
            Assert.Equal(StandardCliOutcome.Cancelled, result.ProcessOutcome);
            Assert.True(result.TimeLimitReached);
            Assert.True(result.IdleLimitReached);
            Assert.True(waited >= idleLimit - TimeSpan.FromMilliseconds(200), "Stopped " + waited + " after the last turn ended.");
            Assert.Equal(0, result.ExitCode);
            Assert.True(File.Exists(Path.Combine(root.FullName, "eof-observed")));
            // Nothing was left without a result, so nothing is recorded as ended with the process.
            Assert.Equal(new[] { SessionCommandEvent.InputEcho, SessionCommandEvent.TurnSucceeded }, Facts());
            Assert.Empty(interaction.Unanswered);
            Assert.Null(interaction.IdleFor);

            string[] Facts()
            {
                lock (events)
                    return events.Where(item => item.Item.Kind == SceneKind.SessionCommandObserved &&
                            item.Item.Payload.GetProperty("Command").GetProperty("id").GetGuid() == sent)
                        .Select(item => item.Item.Payload.GetProperty("Command").GetProperty("fact").GetString()!).ToArray();
            }

            RecordedEvent Request(Guid id, string text)
            {
                var source = SessionCommandEvent.RequestSource(id);
                return new(new(1, source, DateTimeOffset.UtcNow, binding.Workspace, null, HarnessId.None,
                        SceneKind.SessionCommandRequested, Observed.Observed, JsonSerializer.SerializeToElement(new
                        {
                            Task = new { id = "task:controlled" }, Session = new { id = binding.Session },
                            Command = new { id, action = SessionCommandEvent.FollowUp, text }
                        })),
                    new("request-receipt", binding.Workspace, source, 1), new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false));
            }

            Task<RecordedEvent> RecordAsync(SceneEvent item, CancellationToken token)
            {
                var projected = SceneEventValidation.ValidatePayload(item);
                int seq;
                lock (events) { events.Add((item, System.Diagnostics.Stopwatch.GetTimestamp())); seq = events.Count; }
                return Task.FromResult(new RecordedEvent(item with { Seq = seq }, new("receipt-" + seq, item.Workspace, item.SourceId, seq),
                    new(projected ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly, ExportStatus.NotApplicable, false)));
            }
        }
        finally { root.Delete(recursive: true); }
    }

    /// <summary>
    /// Start session… while another session idles (8 December): its owner releases the process only while it waits for a message,
    /// never in the middle of a turn; once released it takes no message, so nothing is written to a process being stopped. It is
    /// stopped as at the idle limit, and its result says it was released, not that it reached a time limit: a message left without
    /// a result is recorded as ended with its process for the reason "stopped".
    /// </summary>
    [Fact]
    public async Task AnIdleProcessIsReleasedOnlyBetweenTurnsAndTakesNoMessageOnceReleased()
    {
        var root = Directory.CreateTempSubdirectory("constellate-interaction-release-");
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var ct = deadline.Token;
        try
        {
            var binding = StandardCliProtocolTests.Binding();
            var dotnet = StandardCliRunTests.Dotnet();
            var interaction = new ClaudeBriefSession();
            // Before its run there is nothing to release.
            Assert.False(interaction.CanRelease);
            Assert.False(interaction.TryRelease());
            var options = new StandardCliOptions(StandardCliHarness.ClaudeCode, dotnet, dotnet,
                typeof(MindHost).Assembly.Location, Path.Combine(root.FullName, "owned-runs"), "task:controlled", binding)
            {
                Timeout = TimeSpan.FromMinutes(30),
                ExecutablePrefix = [typeof(SyntheticCliProgram).Assembly.Location, "--synthetic-brief-interactive", root.FullName, "idle"]
            };
            var events = new List<SceneEvent>();
            var followUp = Request(Guid.NewGuid(), FollowUp);
            var sent = followUp.Event.Payload.GetProperty("Command").GetProperty("id").GetGuid();
            var run = ClaudeBriefRun.ExecuteAsync(new(options, root.CreateSubdirectory("checkout").FullName, Initial, ClaudeBriefModel.Sonnet)
                { Interaction = interaction, IdleLimit = TimeSpan.FromMinutes(10) }, RecordAsync, ct);
            await UntilAsync(() => interaction.Activity.CanFollowUp, ct);
            Assert.True(interaction.CanRelease);

            // A turn under way: the process is not idle, and it is not released.
            await interaction.DispatchAsync(followUp).WaitAsync(ct);
            await UntilAsync(() => Facts(sent).Contains(SessionCommandEvent.InputEcho), ct);
            Assert.False(interaction.CanRelease);
            Assert.False(interaction.TryRelease());
            Assert.False(interaction.Released);
            await Task.Delay(200, ct);
            Assert.False(run.IsCompleted);

            // Its turn ends: now it waits for a message, and it is released.
            await File.WriteAllTextAsync(Path.Combine(root.FullName, "finish-turn"), "", ct);
            await UntilAsync(() => Facts(sent).Contains(SessionCommandEvent.TurnSucceeded) && interaction.Activity.CanFollowUp, ct);
            Assert.True(interaction.TryRelease());
            Assert.True(interaction.Released);
            Assert.True(interaction.TryRelease());
            Assert.False(interaction.Activity.CanFollowUp);
            // A message that comes after the release is refused before anything is written; its owner hands it back as unsent.
            var late = Request(Guid.NewGuid(), Recovery);
            var unsent = late.Event.Payload.GetProperty("Command").GetProperty("id").GetGuid();
            await Assert.ThrowsAsync<InvalidOperationException>(() => interaction.DispatchAsync(late));
            interaction.Unsent(late);

            var result = await run.WaitAsync(ct);
            Assert.Equal(StandardCliOutcome.Cancelled, result.ProcessOutcome);
            Assert.True(result.ReleasedWhileIdle);
            Assert.False(result.TimeLimitReached);
            Assert.False(result.IdleLimitReached);
            Assert.Equal(0, result.ExitCode);
            Assert.True(File.Exists(Path.Combine(root.FullName, "eof-observed")));
            Assert.NotNull(result.ProcessExitAt);
            // The unsent message was never given to the process: it has no echo, and it is concluded only as ended with its process.
            Assert.Equal(new[] { (unsent, false) }, interaction.Unanswered.ToArray());
            var recorded = await interaction.RecordProcessEndedAsync(result.ProcessExitAt!.Value, SessionCommandEvent.EndedStopped, ct);
            Assert.Equal(new[] { new ClaudeUnansweredCommand(unsent, false, true) }, recorded);
            Assert.Equal(new[] { SessionCommandEvent.ProcessEnded }, Facts(unsent));
            lock (events)
                Assert.Equal(SessionCommandEvent.EndedStopped, events.Single(item => item.Kind == SceneKind.SessionCommandObserved &&
                    item.Payload.GetProperty("Command").GetProperty("id").GetGuid() == unsent).Payload.GetProperty("Ended").GetProperty("reason").GetString());
            Assert.Equal(new[] { SessionCommandEvent.InputEcho, SessionCommandEvent.TurnSucceeded }, Facts(sent));
            Assert.False(interaction.CanRelease);

            string[] Facts(Guid id)
            {
                lock (events)
                    return events.Where(item => item.Kind == SceneKind.SessionCommandObserved &&
                            item.Payload.GetProperty("Command").GetProperty("id").GetGuid() == id)
                        .Select(item => item.Payload.GetProperty("Command").GetProperty("fact").GetString()!).ToArray();
            }

            RecordedEvent Request(Guid id, string text)
            {
                var source = SessionCommandEvent.RequestSource(id);
                return new(new(1, source, DateTimeOffset.UtcNow, binding.Workspace, null, HarnessId.None,
                        SceneKind.SessionCommandRequested, Observed.Observed, JsonSerializer.SerializeToElement(new
                        {
                            Task = new { id = "task:controlled" }, Session = new { id = binding.Session },
                            Command = new { id, action = SessionCommandEvent.FollowUp, text }
                        })),
                    new("request-receipt", binding.Workspace, source, 1), new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false));
            }

            Task<RecordedEvent> RecordAsync(SceneEvent item, CancellationToken token)
            {
                var projected = SceneEventValidation.ValidatePayload(item);
                int seq;
                lock (events) { events.Add(item); seq = events.Count; }
                return Task.FromResult(new RecordedEvent(item with { Seq = seq }, new("receipt-" + seq, item.Workspace, item.SourceId, seq),
                    new(projected ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly, ExportStatus.NotApplicable, false)));
            }
        }
        finally { root.Delete(recursive: true); }
    }

    /// <summary>
    /// The independent check of 8 December: a release that comes after the cap has stopped the process, while it is still exiting
    /// and so still seen as waiting for a message, is not why it ended. The release holds (the new session waits for that exit),
    /// and the result says the cap stopped it, so its chat says so, not "stopped so that another session could start".
    /// </summary>
    [Fact]
    public async Task AReleaseAfterTheCapStoppedTheProcessDoesNotChangeWhyItEnded()
    {
        var root = Directory.CreateTempSubdirectory("constellate-interaction-release-cap-");
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var ct = deadline.Token;
        try
        {
            var binding = StandardCliProtocolTests.Binding();
            var dotnet = StandardCliRunTests.Dotnet();
            var interaction = new ClaudeBriefSession();
            var options = new StandardCliOptions(StandardCliHarness.ClaudeCode, dotnet, dotnet,
                typeof(MindHost).Assembly.Location, Path.Combine(root.FullName, "owned-runs"), "task:controlled", binding)
            {
                Timeout = TimeSpan.FromSeconds(8),
                ExecutablePrefix = [typeof(SyntheticCliProgram).Assembly.Location, "--synthetic-brief-interactive", root.FullName, "idle-exit-held"]
            };
            var seq = 0;
            var run = ClaudeBriefRun.ExecuteAsync(new(options, root.CreateSubdirectory("checkout").FullName, Initial, ClaudeBriefModel.Sonnet)
                { Interaction = interaction, IdleLimit = TimeSpan.FromMinutes(10) }, (item, _) =>
                {
                    var next = Interlocked.Increment(ref seq);
                    return Task.FromResult(new RecordedEvent(item with { Seq = next }, new("receipt-" + next, item.Workspace, item.SourceId, next),
                        new(SceneEventValidation.ValidatePayload(item) ? ProjectionDisposition.Applied : ProjectionDisposition.RawOnly,
                            ExportStatus.NotApplicable, false)));
                }, ct);
            await UntilAsync(() => interaction.Activity.CanFollowUp, ct);
            // The cap stops it: its input is closed, and it has not exited yet.
            await UntilAsync(() => File.Exists(Path.Combine(root.FullName, "eof-observed")), ct);
            Assert.False(run.IsCompleted);
            Assert.True(interaction.CanRelease);
            Assert.True(interaction.TryRelease());
            Assert.True(interaction.Released);
            await File.WriteAllTextAsync(Path.Combine(root.FullName, "exit-now"), "", ct);

            var result = await run.WaitAsync(ct);
            Assert.Equal(StandardCliOutcome.Cancelled, result.ProcessOutcome);
            Assert.True(result.TimeLimitReached);
            Assert.False(result.IdleLimitReached);
            Assert.False(result.ReleasedWhileIdle);
        }
        finally { root.Delete(recursive: true); }
    }

    /// <summary>An idle limit needs the conversation it counts on; a cap above three minutes is for an interactive brief only.</summary>
    [Fact]
    public async Task AnIdleLimitNeedsAnInteractionAndALongCapNeedsAnInteractiveBrief()
    {
        var root = Directory.CreateTempSubdirectory("constellate-interaction-limits-");
        try
        {
            var dotnet = StandardCliRunTests.Dotnet();
            var checkout = root.CreateSubdirectory("checkout").FullName;
            StandardCliOptions Launch(TimeSpan timeout) => new(StandardCliHarness.ClaudeCode, dotnet, dotnet,
                typeof(MindHost).Assembly.Location, Path.Combine(root.FullName, "owned-runs"), "task:controlled", StandardCliProtocolTests.Binding())
            { Timeout = timeout };
            Assert.Throws<InvalidDataException>(() => new ClaudeBriefOptions(Launch(TimeSpan.FromMinutes(2)), checkout, Initial, ClaudeBriefModel.Sonnet)
                { IdleLimit = TimeSpan.FromMinutes(15) }.Validate());
            Assert.Throws<InvalidDataException>(() => new ClaudeBriefOptions(Launch(TimeSpan.FromMinutes(2)), checkout, Initial, ClaudeBriefModel.Sonnet)
                { Interaction = new ClaudeBriefSession(), IdleLimit = ClaudeBriefOptions.LongestInteractiveRun + TimeSpan.FromMinutes(1) }.Validate());
            await Assert.ThrowsAsync<InvalidDataException>(() => StandardCliLaunch.PrepareBriefAsync(
                new ClaudeBriefOptions(Launch(TimeSpan.FromMinutes(120)), checkout, Initial, ClaudeBriefModel.Sonnet), CancellationToken.None));
            await Assert.ThrowsAsync<InvalidDataException>(() => StandardCliLaunch.PrepareBriefAsync(
                new ClaudeBriefOptions(Launch(ClaudeBriefOptions.LongestInteractiveRun + TimeSpan.FromMinutes(1)), checkout, Initial, ClaudeBriefModel.Sonnet)
                { Interaction = new ClaudeBriefSession() }, CancellationToken.None));
            var launch = await StandardCliLaunch.PrepareBriefAsync(new ClaudeBriefOptions(Launch(TimeSpan.FromMinutes(120)), checkout, Initial,
                ClaudeBriefModel.Sonnet) { Interaction = new ClaudeBriefSession(), IdleLimit = TimeSpan.FromMinutes(15) }, CancellationToken.None);
            Assert.Equal(TimeSpan.FromMinutes(120), launch.Options.Timeout);
        }
        finally { root.Delete(recursive: true); }
    }

    internal static async Task<int> RunChildAsync(string root, string mode, string[] args)
    {
        Console.InputEncoding = new UTF8Encoding(false);
        if (!args.Contains("--input-format") || !args.Contains("--replay-user-messages")) return 42;
        var initialization = await ReadAsync();
        if (initialization.GetProperty("request").GetProperty("subtype").GetString() != "initialize") return 43;
        Reply(initialization);
        var initial = await ReadAsync();
        if (!Matches(initial, Initial, "")) return 44;
        Start(initial);
        if (mode == "end")
        {
            Emit(new { type = "result", subtype = "unrecognized", session_id = NativeSession });
            if (await Console.In.ReadLineAsync() is not null) return 48;
            await File.WriteAllTextAsync(Path.Combine(root, "eof-observed"), "");
            return 0;
        }
        Result(true);
        if (mode == "idle-exit-held")
        {
            // It waits for a message until its input closes, then exits only when the test says so, or when it is killed.
            while (await Console.In.ReadLineAsync() is not null) { }
            await File.WriteAllTextAsync(Path.Combine(root, "eof-observed"), "");
            await UntilAsync(() => File.Exists(Path.Combine(root, "exit-now")), CancellationToken.None);
            return 0;
        }
        var follow = await ReadAsync();
        if (!Matches(follow, FollowUp, NativeSession)) return 45;
        if (mode == "idle")
        {
            // The turn ends when the test says so; then the process waits for a message until its input closes.
            Start(follow, repeat: false);
            await UntilAsync(() => File.Exists(Path.Combine(root, "finish-turn")), CancellationToken.None);
            Result(true);
            while (await Console.In.ReadLineAsync() is not null) { }
            await File.WriteAllTextAsync(Path.Combine(root, "eof-observed"), "");
            return 0;
        }
        if (mode == "hang")
        {
            // The turn never ends: the process waits until its input closes, as one stopped at its time limit does.
            Start(follow, repeat: false);
            while (await Console.In.ReadLineAsync() is not null) { }
            return 0;
        }
        Start(follow, repeat: mode != "skip");
        if (mode == "skip")
        {
            await UntilAsync(() => File.Exists(Path.Combine(root, "finish-turn")), CancellationToken.None);
            Result(true);
        }
        else
        {
            var interrupt = await ReadAsync();
            if (interrupt.GetProperty("request").GetProperty("subtype").GetString() != "interrupt") return 46;
            Result(false);
            await UntilAsync(() => File.Exists(Path.Combine(root, "send-reply")), CancellationToken.None);
            Reply(interrupt);
        }
        var final = await ReadAsync();
        if (!Matches(final, Recovery, NativeSession)) return 47;
        Start(final, repeat: false);
        Result(true);
        return 0;

        static async Task<JsonElement> ReadAsync()
        {
            using var document = JsonDocument.Parse(await Console.In.ReadLineAsync() ?? throw new EndOfStreamException());
            return document.RootElement.Clone();
        }
        static bool Matches(JsonElement value, string expected, string session) =>
            value.GetProperty("type").GetString() == "user" && value.GetProperty("session_id").GetString() == session &&
            value.GetProperty("message").GetProperty("content")[0].GetProperty("text").GetString() == expected;
        static void Reply(JsonElement value) => Emit(new
        { type = "control_response", response = new { request_id = value.GetProperty("request_id"), subtype = "success" } });
        static void Start(JsonElement value, bool repeat = true)
        {
            if (repeat) Emit(new { type = "system", subtype = "init", session_id = NativeSession });
            Emit(new { type = "user", isReplay = true, session_id = NativeSession, uuid = value.GetProperty("uuid"), message = value.GetProperty("message") });
        }
        static void Result(bool success) => Emit(new
        { type = "result", subtype = success ? "success" : "error_during_execution", session_id = NativeSession, is_error = !success, result = NativeReplyText });
        static void Emit(object value) => Console.WriteLine(JsonSerializer.Serialize(value));
    }

    private static async Task UntilAsync(Func<bool> predicate, CancellationToken ct)
    {
        while (!predicate()) await Task.Delay(10, ct);
    }
}
