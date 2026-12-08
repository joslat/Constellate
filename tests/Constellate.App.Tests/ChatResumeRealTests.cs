using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Constellate.Contracts;
using Constellate.Recorder.Hooks;
using Constellate.Shared;
using Xunit;
using static Constellate.App.Tests.WalkthroughEndToEndTests;

namespace Constellate.App.Tests;

/// <summary>
/// P5 (docs/submission-plan.json): a kept chat continued after a restart, with the real Claude Code, through the product's own
/// store, mind host, launcher, bridge and window. In a fresh temporary workspace and a fresh empty home store, a session is
/// started from the form Start a session with Haiku and "Keep this chat" ticked, and is told a made-up codeword that only the
/// chat holds. The app is then closed as closing its window does (which stops that Claude Code process) and opened again
/// on the same workspace, in this test process: that is the restart modelled here, as <see cref="ChatResumeTests"/> models it.
/// Resume session is pressed and the chat is asked for the codeword. A control session on a new task, in the same workspace
/// and the same Claude Code project folder, is asked the same question.
/// <para>Every check is a fixed rule on the reply text, the workspace's files and the ledger; no model judges anything. It
/// spends model use: it runs only with CONSTELLATE_REAL_CLAUDE=1, and stops before a process that could take the spend past
/// CONSTELLATE_CHAT_RESUME_BUDGET_USD (1.00 by default) by Claude Code's own total_cost_usd. CONSTELLATE_CHAT_RESUME_KEEP
/// names a folder outside the repository that keeps the run's facts (result.json), the private resume record, Claude
/// Code's own transcript of the kept chat, the workspace, the store and the run log.</para>
/// </summary>
public sealed class ChatResumeRealTests(ITestOutputHelper output)
{
    internal const string Codeword = "TANGERINE-4217";
    internal const string Brief = "Remember this codeword for later: " + Codeword + ". Do not write it to any file. Reply only: noted.";
    internal const string Question = "What was the codeword I gave you earlier? Answer with the codeword only.";

    /// <summary>The only tools that give a session words from Constellate's ledger.</summary>
    private static readonly string[] WordTools = ["mcp__constellate__read_decision", "mcp__constellate__read_evidence"];
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    [AvaloniaFact]
    public async Task AKeptChatAnswersFromItsEarlierTurnAfterTheAppIsClosedAndOpenedAgain()
    {
        Assert.SkipUnless(Environment.GetEnvironmentVariable("CONSTELLATE_REAL_CLAUDE") == "1",
            "Runs the real Claude Code and spends model use: set CONSTELLATE_REAL_CLAUDE=1 to run it.");
        var claude = RealClaude.Find();
        Assert.True(claude is not null, "The real Claude Code executable was not found. Set CONSTELLATE_CLAUDE_EXECUTABLE to its path.");
        var ct = TestContext.Current.CancellationToken;
        var cap = decimal.Parse(Environment.GetEnvironmentVariable("CONSTELLATE_CHAT_RESUME_BUDGET_USD") ?? "1.00", CultureInfo.InvariantCulture);
        var keep = Environment.GetEnvironmentVariable("CONSTELLATE_CHAT_RESUME_KEEP") is { Length: > 0 } kept ? Path.GetFullPath(kept) : null;
        if (keep is not null)
        {
            var top = Path.GetFullPath((await RunAsync("git", AppContext.BaseDirectory, "rev-parse", "--show-toplevel")).Output.Trim())
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            Assert.False((keep.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar)
                .StartsWith(top, StringComparison.OrdinalIgnoreCase),
                "CONSTELLATE_CHAT_RESUME_KEEP must be outside the repository: the kept copy holds Claude Code's own transcript.");
            Directory.CreateDirectory(keep);
        }
        var result = new JsonObject
        {
            ["started"] = Now(), ["commit"] = (await RunAsync("git", AppContext.BaseDirectory, "rev-parse", "HEAD")).Output.Trim(),
            ["claudeCode"] = (await RunAsync(claude!, null, "--version")).Output.Trim(), ["launch"] = "haiku, effort low (the app's own launch)",
            ["brief"] = Brief, ["question"] = Question, ["budgetUsd"] = cap,
            ["restart"] = "in this test process: the window closed and the live workspace session disposed as closing the window does " +
                "(which stops the running Claude Code process), then the same workspace opened again as a new live workspace session and window " +
                "on the same private run root"
        };
        output.WriteLine("Claude Code " + result["claudeCode"] + "; commit " + result["commit"]);
        var processes = new JsonArray();
        result["processes"] = processes;
        var spent = new List<decimal>();
        using var log = keep is null ? null
            : new RunLogFile(Path.Combine(keep, "runlog"), RunLogLevel.Info, RunLogScrubber.ForThisProcess(Platform.Current), DateTimeOffset.UtcNow, Environment.ProcessId);
        using var installed = log is null ? null : RunLog.Install(log);
        using var paths = new LiveWorkspaceTests.Paths(shortPath: true);
        var checkout = Path.Combine(paths.Root, "chat-resume");
        // A fresh Git workspace with one commit, in a temporary folder.
        await SelectedWorkspaceTests.InitializeAsync(checkout);
        await File.WriteAllTextAsync(Path.Combine(checkout, "README.md"), "A scratch workspace for the kept-chat check.\n", new UTF8Encoding(false), ct);
        await SelectedWorkspaceTests.GitAsync(checkout, "add", "README.md");
        await SelectedWorkspaceTests.GitAsync(checkout, "-c", "user.name=Constellate check", "-c", "user.email=check@constellate.invalid",
            "-c", "commit.gpgsign=false", "commit", "--quiet", "-m", "A scratch workspace");
        var selection = await WorkspaceSelection.OpenAsync(checkout, ct);
        var options = paths.Options with
        {
            Harness = HarnessId.ClaudeCode, ClaudeExecutablePath = claude, WorkspacePath = selection.Checkout, DesktopSelection = selection,
            HomeRoot = Path.Combine(paths.Root, "profile", ".constellate", "home"), AllowanceStateRoot = Path.Combine(paths.Root, "account-state")
        };
        Walk? walk = null;
        string? store = null;
        // The process whose facts are not yet read, with its role: they are read at the latest when the app is closed.
        (string Role, Task<OwnedBriefOutcome> Run)? open = null;
        async Task RecordAsync()
        {
            if (open is not { } process) return;
            open = null;
            var facts = (await process.Run.WaitAsync(TimeSpan.FromSeconds(60), ct)).Facts;
            processes.Add(Facts(process.Role, facts));
            Spend(spent, "the " + process.Role + " process", facts);
        }
        try
        {
            walk = await Walk.OpenAsync(output, options, script: null, controlled: false);
            store = walk.Owner.DataDirectory;
            // A fresh, empty home store: nothing personal reaches this workspace.
            await walk.Owner.PersonalOverlaySync.WaitAsync(TimeSpan.FromSeconds(90), ct);
            Assert.Equal(new PersonalOverlayResult(0, 0, false), walk.Owner.PersonalOverlayLast);
            Assert.Empty(walk.Controller.Scene.Sessions);

            // ── 1. The form Start a session: Haiku, Keep this chat, the codeword. Its first turn finishes. ────────────────────
            var session = await StartFromTheFormAsync(walk, Brief, keepChat: true, newTask: false);
            open = ("first", LatestBrief(walk.Owner)!);
            result["session"] = session.Id;
            result["firstReply"] = walk.LastReply(session);
            output.WriteLine("First reply: " + result["firstReply"]);
            var recordPath = ClaudeChatResumeRecords.PathFor(paths.Root, walk.Owner.Workspace, session.Id);
            Assert.True(File.Exists(recordPath), "The private resume record was written when Claude Code reported its session.");
            var native = ReadRecord(recordPath).GetProperty("nativeSession").GetString()!;
            result["nativeSessionBefore"] = native;

            // ── 2. The restart: the window is closed and the app's session disposed, which stops the idle process. ─────────
            var closing = walk;
            walk = null;
            await closing.DisposeAsync();
            await RecordAsync();
            var held = ReadRecord(recordPath);
            result["recordAfterRestart"] = JsonNode.Parse(held.GetRawText());
            if (keep is not null) File.Copy(recordPath, Path.Combine(keep, "resume-record-after-restart.json"), overwrite: true);
            Assert.True(spent.Sum() + spent.Max() <= cap, $"Stopped before Resume session: US${spent.Sum()} spent, and one more process as dear would pass US${cap}.");

            var reopened = await WorkspaceSelection.OpenAsync(checkout, ct);
            var live = await Walk.OpenAsync(output, options with { WorkspacePath = reopened.Checkout, DesktopSelection = reopened }, script: null, controlled: false);
            walk = live;
            SessionNode Current() => live.Controller.Scene.Sessions[session.Id];
            // The same ledger session, open: the chat was kept, so closing the app recorded no end. Reopening started nothing.
            Assert.Null(Current().Ended);
            Assert.Equal(ChatResumeState.Available, live.Owner.ChatResume(Current())?.State);
            result["heldExitAfterReopen"] = live.Owner.KeptChatLastExit(Current()) is { } exit
                ? new JsonObject { ["at"] = exit.At?.ToString("O", CultureInfo.InvariantCulture), ["code"] = exit.Code, ["settled"] = exit.Settled, ["open"] = exit.Open }
                : null;
            var resumedAt = live.Controller.Scene.Seq;

            // ── 3. Resume session, then the question in the chat's message box. ──────────────────────────────────────────
            live.Inspect(Current());
            live.Click("OpenConversationSession");
            live.Click("ResumeOwnedChat");
            open = ("continued", LatestBrief(live.Owner)!);
            await live.UntilAsync(() => live.Owner.ChatResume(Current())?.State is ChatResumeState.Ready or ChatResumeState.Confirmed,
                "the continued Claude Code accepted input");
            await live.SendAsync(Current(), Question);
            await live.UntilAsync(() => live.Owner.ChatResume(Current())?.State == ChatResumeState.Confirmed, "Claude Code reported the saved session");
            var answer = live.LastReply(session);
            result["answer"] = answer;
            output.WriteLine("Answer after the restart: " + answer);
            var scene = live.Controller.Scene;
            var records = live.Controller.Document.Records;
            var continuedTools = live.Controller.ToolCalls.For(session.Id).Where(call => call.CalledSequence > resumedAt)
                .Select(call => call.Tool ?? "not reported").ToArray();
            result["toolsFirst"] = new JsonArray(live.Controller.ToolCalls.For(session.Id).Where(call => call.CalledSequence <= resumedAt)
                .Select(call => (JsonNode)(call.Tool ?? "not reported")).ToArray());
            result["toolsContinued"] = new JsonArray(continuedTools.Select(tool => (JsonNode)tool).ToArray());
            var frames = Frames(records, session.Id);
            result["ledger"] = new JsonObject
            {
                ["sessions"] = scene.Sessions.Count,
                ["sessionStarted"] = records.Count(record => record.Event.Kind == SceneKind.SessionStarted && record.Event.Session == session.Id),
                ["sessionEndedBeforeEnd"] = records.Count(record => record.Event.Kind == SceneKind.SessionEnded && record.Event.Session == session.Id),
                ["continuationMarks"] = live.Owner.ChatContinuations(session.Id).Count,
                ["processes"] = new JsonArray(frames.Select(item => (JsonNode)item.DeepClone()).ToArray())
            };

            // ── Fixed rules. ───────────────────────────────────────────────────────────────────────────────────────────────
            // The reply after the restart holds the codeword.
            Assert.Contains(Codeword, answer, StringComparison.Ordinal);
            // The ledger records the continued process on the same chat: one session, one start and no end; two processes
            // (two CLI runs), each reporting the native session the private record kept; the thread marks the continuation;
            // the question and its reply are on that session.
            Assert.Equal(session.Id, Assert.Single(scene.Sessions.Values).Id);
            Assert.Single(records, record => record.Event.Kind == SceneKind.SessionStarted && record.Event.Session == session.Id);
            Assert.DoesNotContain(records, record => record.Event.Kind == SceneKind.SessionEnded && record.Event.Session == session.Id);
            Assert.Equal(2, frames.Length);
            Assert.All(frames, process => Assert.Equal(new[] { native }, process["nativeSessionIds"]!.AsArray().Select(id => (string)id!)));
            Assert.NotEmpty(live.Owner.ChatContinuations(session.Id));
            var asked = Assert.Single(scene.SessionCommands.Values, command => command.Session == session.Id);
            Assert.Equal(Question, asked.Text);
            // A follow-up's result frame is recorded on its command, as the turn's outcome, not as a CLI frame: the native
            // session it reported, its ordinal in the session and its digest.
            var outcome = Assert.Single(records, record => record.Event.Kind == SceneKind.SessionCommandObserved &&
                record.Event.Payload.GetProperty("Command").GetProperty("id").GetGuid() == asked.Id &&
                record.Event.Payload.GetProperty("Command").GetProperty("fact").GetString() == SessionCommandEvent.TurnSucceeded);
            var resultFrame = outcome.Event.Payload.GetProperty("Native");
            result["continuedResultFrame"] = JsonNode.Parse(resultFrame.GetRawText());
            Assert.Equal(native, resultFrame.GetProperty("session").GetString());
            // The continued process was given no words by a tool: it called neither read_decision nor read_evidence.
            Assert.DoesNotContain(continuedTools, tool => WordTools.Contains(tool));

            // The owner ends the chat. Its process's facts are read when it has ended.
            var continuedRun = open!.Value.Run;
            await live.EndAsync(Current());
            await RecordAsync();
            var continued = (await continuedRun).Facts;
            result["nativeSessionAfter"] = frames[^1]["nativeSessionIds"]!.AsArray().Select(id => (string)id!).Single();
            Assert.True(continued.ResumeConfirmed, "Claude Code reported the saved session in the continued process.");
            Assert.False(continued.ResumeRefused);

            // ── 4. The control: a new session on a new task, in the same workspace and Claude Code project folder. ───────────
            if (spent.Sum() + spent.Max() <= cap)
            {
                var control = await StartFromTheFormAsync(live, Question, keepChat: false, newTask: true);
                open = ("control", LatestBrief(live.Owner)!);
                var controlAnswer = live.LastReply(control);
                result["controlAnswer"] = controlAnswer;
                result["toolsControl"] = new JsonArray(live.Controller.ToolCalls.For(control.Id).Select(call => (JsonNode)(call.Tool ?? "not reported")).ToArray());
                output.WriteLine("Control answer: " + controlAnswer);
                await live.EndAsync(live.Controller.Scene.Sessions[control.Id]);
                await RecordAsync();
                Assert.DoesNotContain(Codeword, controlAnswer, StringComparison.Ordinal);
            }
            else result["control"] = $"not run: US${spent.Sum()} spent, and one more process as dear would pass US${cap}";

            // No file of the workspace holds the codeword (Git's own folder and the app's ignored local store, .relate/, left
            // out: the ledger keeps the brief, as the owner typed it), and no rule or proposal in the ledger does.
            var holding = FilesHolding(checkout, Codeword);
            result["workspaceFilesHoldingCodeword"] = new JsonArray(holding.Select(file => (JsonNode)file).ToArray());
            Assert.Empty(holding);
            Assert.DoesNotContain(live.Controller.Scene.Rules.Values, rule => rule.Text?.Contains(Codeword, StringComparison.Ordinal) == true);
            Assert.DoesNotContain(live.Controller.Scene.PendingProposals, rule => rule.Text?.Contains(Codeword, StringComparison.Ordinal) == true);
            result["passed"] = true;
        }
        catch (Exception error)
        {
            result["passed"] = false;
            result["failure"] = error.GetType().Name + ": " + error.Message;
            throw;
        }
        finally
        {
            try { if (walk is not null) await walk.DisposeAsync(); }
            catch (Exception error) when (error is not OutOfMemoryException) { result["closeFailure"] = error.GetType().Name + ": " + error.Message; }
            // What a process that a failed check left unread reported, so that every process's cost is counted.
            try { await RecordAsync(); }
            catch (Exception error) when (error is not OutOfMemoryException) { result["unreadProcess"] = error.GetType().Name + ": " + error.Message; }
            result["spentUsd"] = spent.Sum();
            result["ended"] = Now();
            output.WriteLine(result.ToJsonString(Indented));
            if (keep is not null)
            {
                await File.WriteAllTextAsync(Path.Combine(keep, "result.json"), result.ToJsonString(Indented), CancellationToken.None);
                try
                {
                    // Claude Code's own record of the kept chat, as it wrote it, from its own storage on this machine.
                    if (result["nativeSessionBefore"] is { } nativeId && TranscriptOf((string)nativeId!) is { } transcript)
                        File.Copy(transcript, Path.Combine(keep, "claude-transcript-" + Path.GetFileName(transcript)), overwrite: true);
                    Copy(checkout, Path.Combine(keep, "workspace"));
                    if (store is not null && !Path.GetFullPath(store).StartsWith(Path.GetFullPath(checkout), StringComparison.OrdinalIgnoreCase))
                        Copy(store, Path.Combine(keep, "store"));
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException) { output.WriteLine("Evidence not copied: " + error.Message); }
            }
        }
    }

    /// <summary>
    /// The owner starts a session from the window's form, as <see cref="Walk.StartSessionAsync"/> does, choosing Haiku in the
    /// form's own model list, and its first turn finishes.
    /// </summary>
    internal static async Task<SessionNode> StartFromTheFormAsync(Walk walk, string brief, bool keepChat, bool newTask)
    {
        walk.Controller.SetView(ReplayView.Timeline);
        walk.Settle();
        var earlier = walk.Controller.Scene.Sessions.Keys.ToHashSet(StringComparer.Ordinal);
        walk.Click("StartOwnedSession");
        var form = Assert.Single(walk.Window.OwnedWindows, dialog => dialog.Name == "OwnedSessionForm");
        if (newTask)
        {
            Walk.Find<RadioButton>(form, "OwnedSessionNewTask").IsChecked = true;
            walk.Settle();
        }
        Assert.Equal("Task brief", Walk.Find<TextBlock>(form, "OwnedSessionBriefLabel").Text);
        Walk.Find<TextBox>(form, "OwnedSessionBriefInput").Text = brief;
        Assert.NotEqual(true, Walk.Find<CheckBox>(form, "OwnedSessionRuleReadOnly").IsChecked);
        var model = Walk.Find<ComboBox>(form, "OwnedSessionModel");
        model.SelectedItem = "Haiku";
        Assert.Equal(1, model.SelectedIndex);
        Walk.Find<CheckBox>(form, "OwnedSessionKeepChat").IsChecked = keepChat;
        walk.Settle();
        var confirm = Walk.Find<Button>(form, "ConfirmOwnedSession");
        Assert.True(confirm.IsEffectivelyVisible && confirm.IsEffectivelyEnabled, "Start Claude Code is not available.");
        confirm.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        walk.Settle();
        SessionNode? Started() => walk.Controller.Scene.Sessions.Values.SingleOrDefault(session => !earlier.Contains(session.Id));
        await walk.UntilAsync(() => Started() is { } session && walk.Owner.OwnedBriefControls(session).Activity.CanFollowUp &&
            walk.Controller.Document.Records.Any(record => record.Event.Kind == SceneKind.TurnEnded && record.Event.Session == session.Id),
            "the session's first turn finished");
        var started = Started()!;
        Assert.Equal(brief, walk.Controller.Scene.TaskBriefs[started.Task!]);
        return started;
    }

    /// <summary>The owner's latest owned Claude Code process, as the lab reads it: the product's own launcher facts.</summary>
    internal static Task<OwnedBriefOutcome>? LatestBrief(LiveWorkspaceSession owner) =>
        typeof(LiveWorkspaceSession).GetField("latestBrief", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(owner) as Task<OwnedBriefOutcome>;

    private static void Spend(List<decimal> spent, string which, ClaudeBriefResult facts)
    {
        Assert.True(facts.ClientCostUsd is not null, which + ": Claude Code reported no total_cost_usd, so the spend cap cannot be kept.");
        spent.Add(facts.ClientCostUsd!.Value);
    }

    private static JsonObject Facts(string role, ClaudeBriefResult facts) => new()
    {
        ["role"] = role, ["reportedModel"] = facts.ReportedModel ?? "not reported",
        ["totalCostUsd"] = facts.ClientCostUsd is { } cost ? JsonValue.Create(cost) : null,
        ["outcome"] = facts.ProcessOutcome.ToString(), ["exitCode"] = facts.ExitCode, ["resultSucceeded"] = facts.ResultSucceeded,
        ["cleanupConfirmed"] = facts.CleanupConfirmed, ["endRecorded"] = facts.EndRecorded, ["sessionLeftOpen"] = facts.SessionLeftOpen,
        ["nativeSessionKept"] = facts.NativeSessionKept, ["resumeConfirmed"] = facts.ResumeConfirmed, ["resumeRefused"] = facts.ResumeRefused,
        ["processExitAt"] = facts.ProcessExitAt?.ToString("O", CultureInfo.InvariantCulture)
    };

    /// <summary>
    /// Each Claude Code process of the session, as the ledger holds its frames: its run, the native session ids its
    /// initialization and result frames reported, its model, and its last result frame (the product keeps a frame's digest
    /// and size, not its bytes).
    /// </summary>
    private static JsonObject[] Frames(IReadOnlyList<RecordedEvent> records, string session)
    {
        var frames = records.Where(record => record.Event.Session == session && record.Event.Kind == SceneKind.HarnessObserved &&
                record.Event.Payload.ValueKind == JsonValueKind.Object && record.Event.Payload.TryGetProperty("Cli", out var cli) &&
                cli.ValueKind == JsonValueKind.Object && cli.TryGetProperty("run", out _) && cli.TryGetProperty("nativeSessionId", out _))
            .Select(record => (record.Event.Seq, Cli: record.Event.Payload.GetProperty("Cli"))).ToArray();
        return frames.GroupBy(frame => frame.Cli.GetProperty("run").GetString()!).Select(run =>
        {
            var last = run.LastOrDefault(frame => frame.Cli.GetProperty("type").GetString() == "result");
            var init = run.FirstOrDefault(frame => frame.Cli.GetProperty("type").GetString() == "system");
            return new JsonObject
            {
                ["run"] = run.Key,
                ["nativeSessionIds"] = new JsonArray(run.Select(frame => frame.Cli.GetProperty("nativeSessionId").GetString()).Distinct()
                    .Select(id => (JsonNode)id!).ToArray()),
                ["model"] = init.Cli.ValueKind == JsonValueKind.Object && init.Cli.TryGetProperty("settings", out var settings) &&
                    settings.TryGetProperty("model", out var model) ? model.GetString() : null,
                ["lastResultFrame"] = last.Cli.ValueKind == JsonValueKind.Object ? JsonNode.Parse(last.Cli.GetRawText()) : null,
                ["lastResultLedgerSeq"] = last.Cli.ValueKind == JsonValueKind.Object ? last.Seq : null
            };
        }).ToArray();
    }

    private static JsonElement ReadRecord(string path)
    {
        using var record = JsonDocument.Parse(File.ReadAllText(path));
        return record.RootElement.Clone();
    }

    /// <summary>
    /// The workspace's files that hold the words, relative, leaving out Git's own folder and the app's ignored local store, as
    /// <see cref="ChatResumeTests"/> counts a repository's files.
    /// </summary>
    private static string[] FilesHolding(string checkout, string words) => Directory.EnumerateFiles(checkout, "*", SearchOption.AllDirectories)
        .Select(file => Path.GetRelativePath(checkout, file).Replace('\\', '/'))
        .Where(file => !file.StartsWith(".git/", StringComparison.Ordinal) && !file.StartsWith(".relate/", StringComparison.Ordinal))
        .Where(file => File.ReadAllText(Path.Combine(checkout, file)).Contains(words, StringComparison.Ordinal))
        .Order(StringComparer.Ordinal).ToArray();

    /// <summary>Claude Code's own transcript of a native session in its storage on this machine, or null.</summary>
    private static string? TranscriptOf(string native)
    {
        var projects = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", "projects");
        if (!Directory.Exists(projects)) return null;
        return Directory.EnumerateDirectories(projects).Select(project => Path.Combine(project, native + ".jsonl")).FirstOrDefault(File.Exists);
    }

    private static void Copy(string from, string to)
    {
        foreach (var directory in Directory.EnumerateDirectories(from, "*", SearchOption.AllDirectories))
            Directory.CreateDirectory(Path.Combine(to, Path.GetRelativePath(from, directory)));
        Directory.CreateDirectory(to);
        foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
            File.Copy(file, Path.Combine(to, Path.GetRelativePath(from, file)), overwrite: true);
    }

    private static string Now() => DateTimeOffset.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

    private static async Task<(int Exit, string Output)> RunAsync(string file, string? directory, params string[] args)
    {
        var start = new ProcessStartInfo(file) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        if (directory is not null) start.WorkingDirectory = directory;
        foreach (var arg in args) start.ArgumentList.Add(arg);
        using var child = Process.Start(start) ?? throw new IOException(Path.GetFileName(file) + " did not start.");
        var stdout = child.StandardOutput.ReadToEndAsync();
        var stderr = child.StandardError.ReadToEndAsync();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        await child.WaitForExitAsync(deadline.Token);
        return (child.ExitCode, await stdout + await stderr);
    }
}
