using System.Text.Json;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

public sealed class OwnedSessionCommandTests
{
    [AvaloniaFact]
    public void TimelineAndInspectorShowSeparateFactsAtTheSelectedClock()
    {
        const string task = "task:controlled";
        const string session = "session:controlled";
        const string prompt = "  Retain the exact follow-up.\r\nKeep both lines.  ";
        const string workspace = "command-replay";
        var followUp = Guid.NewGuid();
        var interrupt = Guid.NewGuid();
        var start = DateTimeOffset.UnixEpoch.AddDays(5);
        var document = ReplayDocument.FromRecordedEvents([
            Row(1, SceneKind.TaskCreated, new { Task = new { id = task, goal = "Starting request" } },
                TaskCreationEvent.Identity(workspace, task), sessionless: true),
            Row(2, SceneKind.SessionStarted, new { role = "Coding", Task = new { id = task } }, "owned-controlled-start"),
            Row(3, SceneKind.SessionCommandRequested, Request(new { id = followUp, action = SessionCommandEvent.FollowUp, text = prompt }),
                SessionCommandEvent.RequestSource(followUp), sessionless: true),
            Fact(4, followUp, SessionCommandEvent.InputEcho),
            Row(5, SceneKind.SessionCommandRequested, Request(new { id = interrupt, action = SessionCommandEvent.Interrupt, target = followUp }),
                SessionCommandEvent.RequestSource(interrupt), sessionless: true),
            Fact(6, followUp, SessionCommandEvent.TurnFailed),
            Fact(7, interrupt, SessionCommandEvent.ControlAccepted)
        ]);
        var controller = new ReplayController(document);
        controller.SetView(ReplayView.Timeline);
        controller.Seek(3);
        controller.Select(session);
        var window = App.CreateWindow(controller);
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(prompt, Text("RecordedFollowUpText"));
            Assert.Empty(controller.Scene.SessionCommandFacts);
            Assert.Single(CurrentMarks());
            controller.Seek(6);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, controller.Scene.SessionCommandFacts.Count);
            Assert.Contains(CurrentMarks(), mark => mark.Label == "Claude reported a failed turn");
            Assert.DoesNotContain(CurrentMarks(), mark => mark.Label == "Claude acknowledged the interrupt");
            controller.Seek(7);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(5, CurrentMarks().Count);
            Assert.Contains(CurrentMarks(), mark => mark.Label == "Claude acknowledged the interrupt");
            Assert.Contains(window.GetLogicalDescendants().OfType<TextBlock>(), text => text.Text == "Target turn · Claude reported a failed turn");
            Assert.DoesNotContain(window.GetLogicalDescendants().OfType<Button>(),
                button => button.Name is "FollowUpOwnedSession" or "InterruptOwnedSession" or "ConfirmOwnedCommand");
            var canvas = Assert.Single(window.GetLogicalDescendants().OfType<TimelineCanvas>());
            using (var frame = window.CaptureRenderedFrame()) Assert.NotNull(frame);
            Assert.True(canvas.Focus(NavigationMethod.Tab));
            var labels = new HashSet<string?>();
            for (var index = 0; index < 8; index++)
            {
                labels.Add(AutomationProperties.GetHelpText(canvas));
                window.KeyPress(Key.Down, RawInputModifiers.None, PhysicalKey.ArrowDown, null);
            }
            Assert.Contains(labels, label => label?.StartsWith("Follow-up requested", StringComparison.Ordinal) == true);
            Assert.Contains(labels, label => label?.StartsWith("Claude acknowledged the interrupt", StringComparison.Ordinal) == true);
            window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
            Assert.Equal(session, controller.Selection);
            Assert.Equal(7, controller.Scene.Seq);
            controller.Seek(2);
            Assert.Empty(CurrentMarks());
        }
        finally { window.Close(); }

        IReadOnlyList<TimelineMark> CurrentMarks() =>
            TimelineProjection.Create(document, controller.Scene).Marks.Where(mark => mark.Kind == TimelineMarkKind.SessionCommand).ToArray();

        string? Text(string name) => Assert.Single(window.GetLogicalDescendants().OfType<TextBlock>(), text => text.Name == name).Text;

        object Request(object command) => new { Task = new { id = task }, Session = new { id = session }, Command = command };

        RecordedEvent Fact(int sequence, Guid id, string fact) => Row(sequence, SceneKind.SessionCommandObserved, new
        {
            Command = new { id, fact },
            Native = new { session = "native-original", ordinal = sequence, digest = "sha256:" + new string('a', 64) }
        }, SessionCommandEvent.ObservationSource(id, fact));

        RecordedEvent Row(int seq, SceneKind kind, object payload, string source, bool sessionless = false) =>
            new(new(seq, source, start.AddSeconds(seq), workspace, sessionless ? null : session,
                    sessionless ? HarnessId.None : HarnessId.ClaudeCode, kind, Observed.Observed, JsonSerializer.SerializeToElement(payload)),
                new("receipt-" + seq, workspace, source, seq), new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false));
    }
}
