using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// A session can continue the open task (the live walkthrough of 7 December, finding 6). What the screen makes of a recorded
/// ledger: which task is open, and a continuing session's own instruction shown beside its task's brief, at every recorded
/// moment. A recording made before a task could be continued reads as it did. The live path, from the form to the delivery
/// of the task's items, is <see cref="WalkthroughEndToEndTests"/>.
/// </summary>
public sealed class ContinueTaskTests
{
    private static readonly DateTimeOffset Start = DateTimeOffset.UnixEpoch.AddDays(2);
    private const string Workspace = "workspace";
    private const string Cooking = "task:11111111111111111111111111111111";
    private const string Shopping = "task:22222222222222222222222222222222";
    private const string First = "session:11111111111111111111111111111111";
    private const string Second = "session:aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    private const string Third = "session:22222222222222222222222222222222";
    private const string Brief = "Build the cooking page.\nFor this task only: keep the recipes in one JSON file.";
    private const string Instruction = "  Take the steps in PLAN.md.\r\nKeep the exact line.  ";

    /// <summary>The ledger as a store holds it: session 1 on the cooking task, session 2 continuing it, session 3 on a new task.</summary>
    private static RecordedEvent[] Ledger() =>
    [
        Bootstrap(1),
        Human(2, SceneKind.TaskCreated, TaskCreationEvent.Identity(Workspace, Cooking), new { Task = new { id = Cooking, goal = Brief } }),
        Started(3, First, Cooking),
        Ended(4, First),
        Human(5, SceneKind.TaskContinued, TaskContinuationEvent.Identity(Workspace, Second),
            new { Task = new { id = Cooking }, Session = new { id = Second }, instruction = Instruction }),
        Started(6, Second, Cooking),
        Human(7, SceneKind.TaskCreated, TaskCreationEvent.Identity(Workspace, Shopping), new { Task = new { id = Shopping, goal = "Write the shopping list page." } }),
        Started(8, Third, Shopping),
        Human(9, SceneKind.TaskFinished, TaskLifecycleEvent.FinishSourcePrefix + "shopping",
            new { Task = new { id = Shopping }, outcome = "Done.", Evidence = Array.Empty<object>() }),
        Record(10, "checkpoint-importer", HarnessId.Copilot, SceneKind.SessionStarted, "checkpoint-start",
            new { role = "Importer", Task = new { id = "resume-import" } }),
        Human(11, SceneKind.TaskFinished, TaskLifecycleEvent.FinishSourcePrefix + "cooking",
            new { Task = new { id = Cooking }, outcome = "Cooked.", Evidence = Array.Empty<object>() })
    ];

    [Fact]
    public void TheOpenTaskIsTheOwnersTaskWhoseSessionStartedLastWhileItHasNoOutcome()
    {
        var document = ReplayDocument.FromRecordedEvents(Ledger());
        // Nothing is open before a session starts; session 1's task is open, and stays so while session 2 continues it; the new
        // task is open once its session starts, until its outcome; the checkpoint demo's own task is never offered.
        Assert.Equal(new string?[] { null, null, Cooking, Cooking, Cooking, Cooking, Cooking, Shopping, Cooking, Cooking, null },
            Enumerable.Range(1, 11).Select(seq => document.At(seq).OpenTask));
        var scene = document.At(10);
        Assert.Equal("resume-import", scene.Task);
        Assert.Equal((Cooking, Cooking, Shopping), (scene.Sessions[First].Task, scene.Sessions[Second].Task, scene.Sessions[Third].Task));
        // Numbering counts the starts in the workspace, whatever their task.
        Assert.Equal(("Coding 1", "Coding 2", "Coding 3"), (scene.Sessions[First].Name, scene.Sessions[Second].Name, scene.Sessions[Third].Name));
        // Session 2's own instruction is kept exactly, and the task's brief is not replaced.
        var continued = Assert.Single(scene.TaskContinuations);
        Assert.Equal((Second, Cooking, Instruction, 5L), (continued.Key, continued.Value.Task, continued.Value.Instruction, continued.Value.Sequence));
        Assert.Equal(Brief, scene.TaskBriefs[Cooking]);
        // Before it was recorded, it is not there.
        Assert.Empty(document.At(4).TaskContinuations);
    }

    [Fact]
    public void TheWorkspaceHeaderNamesTheOpenTasksBriefWhenNoOtherGoalIsRecorded()
    {
        // Issue 12: a live task's goal is the brief the owner wrote; the header read only the recorded run's declared goal and
        // said "Task goal not reported" beside it.
        // A declared goal, as the recorded run's bootstrap has one, still wins.
        Assert.Equal("Recover the rows", ReplayNarrative.For(ReplayDocument.FromRecordedEvents(Ledger()).At(9)).Summary);
        // A live workspace's bootstrap records the workspace only.
        var ledger = Ledger();
        ledger[0] = ledger[0] with
        {
            Event = ledger[0].Event with { Payload = JsonSerializer.SerializeToElement(new { Workspace = new { id = Workspace, name = "Cooking" } }) }
        };
        var document = ReplayDocument.FromRecordedEvents(ledger);
        Assert.Equal("Task goal not reported", ReplayNarrative.For(document.At(2)).Summary);
        // The open task's brief, its first line.
        Assert.Equal("Build the cooking page.", ReplayNarrative.For(document.At(9)).Summary);
        // With no task open, the brief of the latest session's task.
        Assert.Equal("Write the shopping list page.", ReplayNarrative.For(document.At(11)).Summary);
    }

    [AvaloniaFact]
    public void ASessionsOwnInstructionIsShownBesideItsTasksBriefInTheInspectorAndTheConversation()
    {
        var controller = new ReplayController(ReplayDocument.FromRecordedEvents(Ledger()));
        controller.SetView(ReplayView.Timeline);
        controller.Seek(5);
        var window = App.CreateWindow(controller);
        window.Show();
        try
        {
            // Recorded, not yet started: the owner's words are shown, and the start is said to be not reported.
            Assert.Equal(Instruction, Text(window, "UnstartedSessionInstruction"));
            controller.Seek(6);
            Assert.Null(Text(window, "UnstartedSessionInstruction"));
            controller.Seek(8);
            Assert.Equal((Brief, Instruction), Shown(window, controller, Second));
            Assert.StartsWith("Continues this task. Recorded ", Text(window, "OwnedSessionContinues"));
            Assert.Equal((Brief, (string?)null), Shown(window, controller, First));
            // At the moment session 2 started, the same; before, no session 2 and no instruction.
            controller.Seek(6);
            Assert.Equal((Brief, Instruction), Shown(window, controller, Second));
            controller.Seek(4);
            Assert.False(controller.Scene.Sessions.ContainsKey(Second));
            Assert.Empty(controller.Scene.TaskContinuations);
        }
        finally { window.Close(); }
    }

    /// <summary>
    /// A store written before a task could be continued holds no continuation and every owned session is its task's first. It
    /// reads as it did: each session shows its task's brief and no instruction of its own, and its unfinished task is open.
    /// </summary>
    [AvaloniaFact]
    public void ARecordingMadeBeforeATaskCouldBeContinuedReadsAsItDidAndOffersItsOpenTask()
    {
        var older = Ledger().Where(record => record.Event.Seq <= 4 || record.Event.Seq is 7 or 8).ToArray();
        var document = ReplayDocument.FromRecordedEvents(older);
        var scene = document.At(document.LastSequence);
        Assert.Empty(scene.TaskContinuations);
        Assert.Equal(Shopping, scene.OpenTask);
        Assert.Equal(("Coding 1", "Coding 2"), (scene.Sessions[First].Name, scene.Sessions[Third].Name));
        var controller = new ReplayController(document);
        controller.SetView(ReplayView.Timeline);
        controller.Seek(document.LastSequence);
        var window = App.CreateWindow(controller);
        window.Show();
        try
        {
            Assert.Equal((Brief, (string?)null), Shown(window, controller, First));
            Assert.Equal(("Write the shopping list page.", (string?)null), Shown(window, controller, Third));
        }
        finally { window.Close(); }
    }

    /// <summary>The session's task brief and own instruction, as the Inspector shows them; the Conversation must show the same.</summary>
    private static (string? Brief, string? Instruction) Shown(Window window, ReplayController controller, string session)
    {
        controller.SetView(ReplayView.Timeline);
        controller.Select(session, InspectorTab.Inspector);
        var inspector = (Text(window, "OwnedSessionBrief"), Text(window, "OwnedSessionInstruction"));
        var open = window.GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "OpenConversationSession");
        open.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(InspectorTab.Conversation, controller.Tab);
        var conversation = (Bubble(window, "ConversationBrief"), Bubble(window, "ConversationInstruction"));
        Assert.Equal(inspector, conversation);
        if (inspector.Item2 is not null)
            Assert.Equal("Recorded author · instruction for this session", Author(window, "ConversationInstruction"));
        controller.SetTab(InspectorTab.Inspector);
        Dispatcher.UIThread.RunJobs();
        return inspector;
    }

    private static string? Text(Window window, string name)
    {
        Dispatcher.UIThread.RunJobs();
        return window.GetLogicalDescendants().OfType<TextBlock>().SingleOrDefault(block => block.Name == name)?.Text;
    }

    private static string? Bubble(Window window, string name) => Text(window, name);

    private static string? Author(Window window, string name) =>
        ((Panel)window.GetLogicalDescendants().OfType<TextBlock>().Single(block => block.Name == name).Parent!).Children.OfType<TextBlock>().First().Text;

    private static RecordedEvent Bootstrap(long seq) => Record(seq, null, HarnessId.Copilot, SceneKind.SettingsChanged, "bootstrap",
        new { Workspace = new { id = Workspace, name = "Cooking" }, Task = new { id = "resume-import", goal = "Recover the rows" } });

    private static RecordedEvent Started(long seq, string session, string task) =>
        Record(seq, session, HarnessId.ClaudeCode, SceneKind.SessionStarted, $"task-run:{session}:{SceneKind.SessionStarted}",
            new { role = "Coding", Task = new { id = task } });

    private static RecordedEvent Ended(long seq, string session) =>
        Record(seq, session, HarnessId.ClaudeCode, SceneKind.SessionEnded, $"task-run:{session}:{SceneKind.SessionEnded}",
            new { origin = "owned-cli-exit", exitCode = 0 });

    private static RecordedEvent Human(long seq, SceneKind kind, string source, object payload) =>
        Record(seq, null, HarnessId.None, kind, source, payload);

    private static RecordedEvent Record(long seq, string? session, HarnessId harness, SceneKind kind, string source, object payload)
    {
        var item = new SceneEvent(seq, source, Start.AddSeconds(seq), Workspace, session, harness, kind, Observed.Observed,
            JsonSerializer.SerializeToElement(payload));
        Assert.True(SceneEventValidation.ValidatePayload(item));
        return new(item, new("receipt:" + seq, Workspace, source, seq), new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false));
    }
}
