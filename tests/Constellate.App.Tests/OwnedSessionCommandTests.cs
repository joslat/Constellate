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
    [Fact]
    public void RulePacketAppearsAtTheConfirmedEchoInTimelineAndMemory()
    {
        const string workspace = "rule-command";
        const string session = "session:recipient";
        const string revision = "rule:revision";
        const string words = "  Keep the first line.\r\nKeep the second line.  ";
        var id = Guid.NewGuid();
        var clock = DateTimeOffset.UnixEpoch.AddDays(5);
        RecordedEvent[] recording = [
            Row(1, SceneKind.SettingsChanged, new { Decision = new { key = "delivery" },
                Revision = new { id = revision, text = words, state = "approved", basis = "user-stated", at = clock.AddSeconds(1) } },
                "rule-state"),
            Row(2, SceneKind.SessionStarted, new { role = "Coding" }, "session-start", session),
            Row(3, SceneKind.SessionCommandRequested, new { Task = new { id = "task:recipient" }, Session = new { id = session },
                Command = new { id, action = SessionCommandEvent.FollowUp, text = words, revision } }, SessionCommandEvent.RequestSource(id)),
            File(4, "before"),
            Row(5, SceneKind.SessionCommandObserved, new { Command = new { id, fact = SessionCommandEvent.InputEcho },
                Native = new { session = "native", ordinal = 5, digest = "sha256:" + new string('a', 64) } },
                SessionCommandEvent.ObservationSource(id, SessionCommandEvent.InputEcho), session),
            File(6, "after")
        ];
        var document = ReplayDocument.FromRecordedEvents(recording);

        var before = document.At(4);
        Assert.Empty(before.Deliveries);
        Assert.Equal(words, before.SessionCommands[id].Text);
        Assert.Equal(revision, before.SessionCommands[id].Revision);
        var after = document.At(6);
        var packet = SessionCommandEvent.RulePacket(id);
        Assert.Equal(new DeliveryNode(packet, session, revision, "sent by you", clock.AddSeconds(5)) { AcknowledgedSequence = 5 },
            Assert.Single(after.Deliveries));
        Assert.Contains(TimelineProjection.Create(document, after).Marks,
            mark => mark.Kind == TimelineMarkKind.Delivery && mark.Id == packet);
        var graph = MemoryGraph.At(after, document, MemoryScope.Workspace, null, null);
        var received = Assert.Single(graph.Edges, edge => edge.Type == "RECEIVED");
        Assert.Equal("sent by you", received.Basis);
        Assert.True(received.InputAcknowledged);
        Assert.Contains("Claude acknowledged", MemoryGraph.Describe(received), StringComparison.Ordinal);
        Assert.Equal("after", Assert.Single(MemoryProjection.Associations(after, after.Rules[revision]).Artifacts).Id);
        Assert.Empty(document.At(4).Deliveries);
        var authored = ReplayDocument.FromAuthoredEvents(recording.Select(row => row.Event)).At(6);
        Assert.Empty(authored.SessionCommands);
        Assert.Empty(authored.Deliveries);
        Assert.Empty(ReplayDocument.FromRecordedEvents(recording, ReplayOrigin.AuthoredFixture).At(6).Deliveries);
        var rawEcho = recording[4] with { Metadata = recording[4].Metadata with { Projection = ProjectionDisposition.RawOnly } };
        Assert.Empty(ReplayDocument.FromRecordedEvents([.. recording[..4], rawEcho, recording[5]]).At(6).Deliveries);

        RecordedEvent File(int seq, string id) => Row(seq, SceneKind.FileWritten, new
        {
            Artifact = new { id, path = id + ".txt", digest = "sha256:" + new string('a', 64) }
        }, "file-" + id, session);

        RecordedEvent Row(int seq, SceneKind kind, object payload, string source, string? actor = null) =>
            new(new(seq, source, clock.AddSeconds(seq), workspace, actor,
                    actor is not null || kind == SceneKind.SettingsChanged ? HarnessId.ClaudeCode : HarnessId.None,
                    kind, Observed.Observed, JsonSerializer.SerializeToElement(payload)),
                new("receipt-" + seq, workspace, source, seq), new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false));
    }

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
            Assert.Equal(InspectorTab.Inspector, controller.Tab);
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
            controller.SelectObserved(session, member: true);
            controller.SetTab(InspectorTab.Conversation);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(prompt, Text("RecordedFollowUpText"));
            Assert.False(window.GetLogicalDescendants().OfType<Button>().Single(button => button.Name == "SendOwnedFollowUp").IsEnabled);
            controller.Seek(2);
            Dispatcher.UIThread.RunJobs();
            Assert.DoesNotContain(window.GetLogicalDescendants().OfType<TextBlock>(), text => text.Name == "RecordedFollowUpText");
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
