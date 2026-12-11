using System.Globalization;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// Issue 5 (11 December 2026): every file of a session sits at one place on the Workspace canvas, and the names of a session that
/// wrote several were drawn one over another into an unreadable word. One is named there, the others counted beside it.
/// </summary>
public sealed class WorkspaceFileNamesTests
{
    [AvaloniaFact]
    public void ASessionThatWroteSeveralFilesIsNamedOnceWithTheOthersCountedAndASelectedFileIsTheOneNamed()
    {
        var story = ReplayTests.Story();
        var events = story.Events.ToList();
        var last = events[^1];
        string[] notes = ["notes-one.txt", "notes-two.txt", "notes-three.txt"];
        for (var i = 0; i < notes.Length; i++)
            events.Add(new SceneEvent(last.Seq + 1 + i, "notes-" + i.ToString(CultureInfo.InvariantCulture), last.At.AddSeconds(10 + i),
                last.Workspace, "chat-4", HarnessId.Copilot, SceneKind.FileWritten, Observed.Inferred, JsonSerializer.SerializeToElement(new
                {
                    Artifact = new { id = notes[i] + "@1", path = "notes/" + notes[i], digest = "sha256:" + (i + 1).ToString("x4", CultureInfo.InvariantCulture) }
                })));
        // A second version of the last note: the same file, so it is not counted as another.
        events.Add(new SceneEvent(last.Seq + 1 + notes.Length, "notes-again", last.At.AddSeconds(20), last.Workspace, "chat-4", HarnessId.Copilot,
            SceneKind.FileWritten, Observed.Inferred, JsonSerializer.SerializeToElement(new
            {
                Artifact = new { id = "notes-three.txt@2", path = "notes/notes-three.txt", digest = "sha256:00ff" },
                SUPERSEDES = "notes-three.txt@1"
            })));
        var controller = new ReplayController(ReplayDocument.FromAuthoredEvents(events));
        controller.Seek(controller.Document.LastSequence);
        var window = App.CreateWindow(controller);
        window.Height = 1200;
        window.Show();
        Settle();
        try
        {
            var canvas = Assert.Single(window.GetLogicalDescendants().OfType<WorkspaceCanvas>(), item => item.Name == "WorkspaceCanvas");
            // chat-4 wrote ImportBatch.cs@2, then three notes, the last one twice: the latest is named, with the three other files
            // counted (files, not versions). One name a session.
            Assert.Contains("notes-three.txt +3", canvas.VisibleFileLabels);
            Assert.DoesNotContain(canvas.VisibleFileLabels, label => label.StartsWith("notes-one", StringComparison.Ordinal) ||
                label.StartsWith("notes-two", StringComparison.Ordinal) || label.StartsWith("ImportBatch.cs +", StringComparison.Ordinal));
            Assert.Equal(controller.Scene.Artifacts.Values.Select(file => file.Session).Distinct().Count(), canvas.VisibleFileLabels.Count);
            // The latest file's ring is the one a click finds, as before.
            Assert.Equal("notes-three.txt@2", canvas.NodeAt(canvas.PositionOf("notes-three.txt@2")!.Value));

            // Selected anywhere in the window, an earlier file of the session is the one named there.
            controller.Select("ImportBatch.cs@2");
            Settle();
            Assert.Contains("ImportBatch.cs +3", canvas.VisibleFileLabels);
            Assert.DoesNotContain("notes-three.txt +3", canvas.VisibleFileLabels);
        }
        finally { window.Close(); }
    }

    private static void Settle()
    {
        for (var i = 0; i < 3; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    }
}
