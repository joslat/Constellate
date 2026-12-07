using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// Sessions you can tell apart: every session started from "Start session…" records the role Coding, so three of them looked
/// the same in the Timeline's lanes, on the Workspace canvas and in the Inspector. Each is named by the order its start was
/// recorded in the workspace ("Coding 1", "Coding 2", "Coding 3"); the recorded role stays Coding, and the checkpoint demo's
/// roles keep their own names.
/// </summary>
public sealed class CodingSessionNumberTests
{
    private const string Workspace = "cooking-lab";

    [AvaloniaFact]
    public void BriefSessionsAreNumberedInTheOrderTheirStartsWereRecordedInEveryViewAndOnReplay()
    {
        // The identifiers sort against the start order, and the demo's roles start between them.
        RecordedEvent[] records =
        [
            Started(1, "zeta", "Importer"),
            Started(2, "session-c", "Coding"),
            Started(3, "control", "Control"),
            Started(4, "session-b", "Coding"),
            Ended(5, "session-c"),
            Started(6, "session-a", "Coding"),
            Started(7, "proposer", "Proposer"),
            Started(8, "fixer", "Fixer"),
            // A second start recorded for a session it already has does not renumber it.
            Started(9, "session-b", "Coding")
        ];
        var controller = new ReplayController(ReplayDocument.Connected(Workspace, records));
        controller.Connect(null);
        var scene = controller.Scene;
        Assert.Equal(("Coding 1", "Coding 2", "Coding 3"), (scene.Sessions["session-c"].Name, scene.Sessions["session-b"].Name, scene.Sessions["session-a"].Name));
        Assert.All(new[] { "session-a", "session-b", "session-c" }, id => Assert.Equal("Coding", scene.Sessions[id].Role));
        Assert.Equal(new[] { "Importer", "Control", "Proposer", "Fixer" },
            new[] { "zeta", "control", "proposer", "fixer" }.Select(id => scene.Sessions[id].Name));

        // Each view names them so: the Timeline's lanes, the Workspace canvas and the Inspector.
        var lanes = TimelineProjection.Create(controller.Document, scene, false, null, controller.ToolCalls).Lanes;
        Assert.Equal(new[] { "Coding 1", "Coding 2", "Coding 3" },
            new[] { "session-c", "session-b", "session-a" }.Select(id => Assert.Single(lanes, lane => lane.SessionId == id).Role));
        var window = App.CreateWindow(controller);
        window.Show(); Settle();
        try
        {
            var canvas = window.GetLogicalDescendants().OfType<WorkspaceCanvas>().Single();
            Assert.Equal("Coding 2", canvas.NodeLabel("session-b"));
            Assert.Equal("Importer", canvas.NodeLabel("zeta"));
            controller.Select("session-a", InspectorTab.Inspector); Settle();
            Assert.Contains(window.GetLogicalDescendants().OfType<TextBlock>(), text => text.Text == "Coding 3" && text.FontWeight == FontWeight.SemiBold);

            // Replayed from the start, each keeps its number at every position, and a later one is not numbered before its start.
            controller.Seek(2); Settle();
            Assert.Equal("Coding 1", Assert.Single(controller.Scene.Sessions.Values, session => session.Role == "Coding").Name);
            controller.Seek(4); Settle();
            Assert.Equal(("Coding 1", "Coding 2"), (controller.Scene.Sessions["session-c"].Name, controller.Scene.Sessions["session-b"].Name));
            controller.Seek(records.Length); Settle();
            Assert.Equal("Coding 3", controller.Scene.Sessions["session-a"].Name);
        }
        finally { window.Close(); }

        // Read again from the same records, as a reopened workspace reads its ledger, the numbers are the same.
        var reopened = new ReplayController(ReplayDocument.Connected(Workspace, records));
        reopened.Connect(null);
        Assert.Equal(new[] { "Coding 1", "Coding 2", "Coding 3" },
            new[] { "session-c", "session-b", "session-a" }.Select(id => reopened.Scene.Sessions[id].Name));
    }

    [Fact]
    public void TheCheckpointDemosSessionsKeepTheirOwnNames()
    {
        var story = new ReplayController(ReplayTests.Story());
        story.Seek(story.Document.LastSequence);
        Assert.NotEmpty(story.Scene.Sessions);
        Assert.All(story.Scene.Sessions.Values, session => Assert.Equal((session.Role, (int?)null), (session.Name, session.Number)));
    }

    private static RecordedEvent Started(long seq, string session, string role) =>
        Recorded(seq, session, SceneKind.SessionStarted, new { role });

    private static RecordedEvent Ended(long seq, string session) => Recorded(seq, session, SceneKind.SessionEnded, new { });

    private static RecordedEvent Recorded(long seq, string session, SceneKind kind, object payload)
    {
        var item = new SceneEvent(seq, "test:number:" + seq, DateTimeOffset.Parse("2026-12-06T21:00:00Z").AddMinutes(seq), Workspace, session,
            HarnessId.ClaudeCode, kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));
        return new(item, new EventReceipt("event:" + seq, Workspace, item.SourceId, seq),
            new EventMetadata(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false));
    }

    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
}
