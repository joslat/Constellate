using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

public sealed class OverseerGuidanceTests
{
    [AvaloniaFact]
    public void RecordedGuidanceFollowsTheClockAndDoesNotEnableSending()
    {
        var document = ReplayTests.Story();
        var controller = new ReplayController(document);
        controller.SetView(ReplayView.Timeline);
        controller.Seek(14);
        controller.Select("chat-3", InspectorTab.Inspector);
        var window = App.CreateWindow(controller);
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            Assert.Contains(Titles(), text => text == "Human review pending");
            Assert.DoesNotContain(window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "OverseerPrepareFollowUp");
            controller.Seek(21);
            controller.Select("chat-1", InspectorTab.Inspector);
            Dispatcher.UIThread.RunJobs();
            Assert.Contains(Titles(), text => text == "An approved rule replaced a delivered revision");
            var guidance = Assert.IsType<OverseerGuidance>(OverseerGuidance.At(controller.Scene, controller.Scene.Sessions["chat-1"]));
            Assert.Equal("checkpoint-r2", guidance.Revision);
            Assert.Equal("ctx-import-01", guidance.Packet);
            Assert.Null(guidance.Draft);
            Assert.DoesNotContain(window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "OverseerPrepareFollowUp");
            Assert.Null(OverseerGuidance.At(controller.Scene, controller.Scene.Sessions["chat-2"]));
            Assert.Null(OverseerGuidance.At(controller.Scene, controller.Scene.Sessions["chat-4"]));
            var replaced = document.At(15);
            Assert.Contains("\"import.checkpoint\"", OverseerGuidance.At(replaced, replaced.Sessions["chat-3"])?.Draft, StringComparison.Ordinal);
            var delivered = document.At(16);
            Assert.Null(OverseerGuidance.At(delivered, delivered.Sessions["chat-3"]));
            controller.Seek(14);
            Dispatcher.UIThread.RunJobs();
            Assert.Empty(Titles());
        }
        finally { window.Close(); }

        IEnumerable<string?> Titles() => window.GetLogicalDescendants().OfType<TextBlock>()
            .Where(block => block.Name == "OverseerGuidanceTitle").Select(block => block.Text);
    }

    [Fact]
    public void UnknownAcknowledgementsAndUserStopsTakePriorityOverTheRuleSuggestion()
    {
        var scene = ReplayTests.Story().At(21);
        var session = scene.Sessions["chat-1"];
        var stopped = Guid.NewGuid();
        scene.SessionCommands.Add(stopped, new(stopped, session.Id, SessionCommandEvent.Interrupt, null, null,
            "controlled-interrupt", session.Started));
        var pending = Assert.IsType<OverseerGuidance>(OverseerGuidance.At(scene, session));
        Assert.Equal("Interrupt reply unconfirmed", pending.Title);
        Assert.Null(pending.Draft);
        scene.SessionCommandFacts.Add(new(stopped, SessionCommandEvent.ControlAccepted, "controlled-control", session.Started));
        Assert.Null(OverseerGuidance.At(scene, session));

        var followUp = Guid.NewGuid();
        scene.SessionCommands.Add(followUp, new(followUp, session.Id, SessionCommandEvent.FollowUp, "Review the original work", null,
            "controlled-follow-up", session.Started));
        Assert.Equal("Follow-up acknowledgement unconfirmed", OverseerGuidance.At(scene, session)?.Title);
        Assert.Null(OverseerGuidance.At(scene, session)?.Draft);
        scene.SessionCommandFacts.Add(new(followUp, SessionCommandEvent.InputEcho, "controlled-echo", session.Started));
        Assert.Null(OverseerGuidance.At(scene, session));
        scene.SessionCommandFacts.Add(new(followUp, SessionCommandEvent.TurnFailed, "controlled-result", session.Started));
        Assert.Equal("checkpoint-r2", OverseerGuidance.At(scene, session)?.Revision);

        scene.SessionEndRequests[session.Id] = session.Started;
        Assert.Null(OverseerGuidance.At(scene, session));
    }
}
