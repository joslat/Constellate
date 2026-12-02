using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

public sealed class ArtifactCommitProjectionTests
{
    private static readonly string Digest = "sha256:" + new string('d', 64);
    private static readonly string LegacyCommit = new('1', 40);
    private static readonly DateTimeOffset At = new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void AppliedMembershipAppearsOnlyAtItsSelectedFenceWithoutChangingWriteTimeCommit()
    {
        var membership = Membership(4); var document = ReplayDocument.FromRecordedEvents(Baseline().Append(Record(membership)));
        Assert.Empty(document.At(3).ArtifactCommits);
        var scene = document.At(4); var observed = Assert.Single(scene.ArtifactCommits["artifact"]);
        Assert.Equal(membership.SourceId, observed.SourceId); Assert.Equal(membership.At, observed.ObservedAt);
        Assert.Equal(new string('a', 40), observed.Commit); Assert.Equal(new string('b', 40), observed.Blob); Assert.Equal(12, observed.ByteLength);
        Assert.Equal(LegacyCommit, scene.Artifacts["artifact"].Commit); Assert.NotNull(scene.Sessions["producer"].Ended);
        Assert.Equal(observed, Assert.Single(document.LiveAtFence().ArtifactCommits["artifact"]));
    }

    [Fact]
    public void RawOnlyUnmatchedAndWrongProducerFactsCannotCreateAssociationsOrArtifacts()
    {
        var rows = Baseline().ToList();
        rows.Add(Record(Membership(4), ProjectionDisposition.RawOnly));
        rows.Add(Record(Membership(5) with { Session = "foreign" }));
        rows.Add(Record(Membership(6) with { Harness = HarnessId.ClaudeCode }));
        rows.Add(Record(Membership(7, id: "missing")));
        rows.Add(Record(Membership(8, path: "other.txt")));
        rows.Add(Record(Membership(9, digest: "sha256:" + new string('e', 64))));
        var scene = ReplayDocument.FromRecordedEvents(rows).At(9);
        Assert.Empty(scene.ArtifactCommits); Assert.Single(scene.Artifacts); Assert.Single(scene.Sessions);
        Assert.Equal(LegacyCommit, scene.Artifacts["artifact"].Commit);
    }

    [Fact]
    public void DuplicateMembershipKeepsFirstProvenanceAndSeveralCommitsRemainSeparateImmutableSnapshots()
    {
        var rows = Baseline().Concat(new[] { Record(Membership(4)), Record(Membership(5)), Record(Membership(6, commit: new string('e', 40))) });
        var document = ReplayDocument.FromRecordedEvents(rows); var prior = document.At(4); var later = document.At(6);
        Assert.Single(prior.ArtifactCommits["artifact"]); Assert.Equal(2, later.ArtifactCommits["artifact"].Count);
        Assert.Equal("host:membership:4", later.ArtifactCommits["artifact"][0].SourceId);
        Assert.Equal(At.AddSeconds(4), later.ArtifactCommits["artifact"][0].ObservedAt);
        Assert.Equal(LegacyCommit, prior.Artifacts["artifact"].Commit); Assert.Equal(prior.Artifacts["artifact"], later.Artifacts["artifact"]);
    }

    [Fact]
    public void AVersionAppearingAfterTheMembershipCannotRetroactivelyAuthenticateIt()
    {
        var baseline = Baseline().ToArray();
        var fileLater = baseline[1].Event with { Seq = 3, SourceId = "file:later" };
        var scene = ReplayDocument.FromRecordedEvents(new[] { baseline[0], Record(Membership(2)), Record(fileLater) }).At(3);
        Assert.Single(scene.Artifacts); Assert.Empty(scene.ArtifactCommits);
    }

    [Fact]
    public void AuthoredPreviewDoesNotBecomeCanonicalMembershipEvidence()
    {
        var document = ReplayDocument.FromAuthoredEvents(Baseline().Select(row => row.Event).Append(Membership(4)));
        Assert.Equal("Authored design preview", document.OriginLabel);
        Assert.Empty(document.At(4).ArtifactCommits);
    }

    [AvaloniaFact]
    public async Task Synthetic1024MembershipInspectorKeepsCoreLinksFirstAndPagesEveryCommitWithBoundedControls()
    {
        // Synthetic presentation stress data, explicitly labelled as an authored preview; no Git/ledger/native evidence.
        var records = Baseline().ToList();
        records.Add(Record(Event(4, SceneKind.CheckRecorded, new { Check = new { id = "artifact-check", passed = true, at = At.AddSeconds(4).ToString("O") }, Artifact = new { id = "artifact" } })));
        for (var index = 1; index <= 1024; index++)
            records.Add(Record(Membership(index + 4, commit: index.ToString("x40", System.Globalization.CultureInfo.InvariantCulture))));
        var controller = new ReplayController(ReplayDocument.FromRecordedEvents(records, ReplayOrigin.AuthoredFixture));
        controller.Seek(records[^1].Event.Seq); controller.Select("artifact", InspectorTab.Inspector);
        var window = new MainWindow(controller); window.Show(); Tick();
        void Tick() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
        string[] Texts() => window.GetLogicalDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible).Select(text => text.Text ?? "").ToArray();
        Button Page(string name) => window.GetLogicalDescendants().OfType<Button>().Single(button => button.Name == name);
        try
        {
            Page("FullDetail").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Tick();
            var status = window.GetLogicalDescendants().OfType<TextBlock>().Single(text => text.Name == "ArtifactCommitPageStatus");
            var details = Assert.IsAssignableFrom<Panel>(status.Parent);
            Assert.True(details.GetLogicalDescendants().OfType<Control>().Count() < 100);
            var labels = Texts(); Assert.Equal(3, labels.Count(text => text.StartsWith("Observed in commit: ", StringComparison.Ordinal)));
            var firstCommit = details.Children.OfType<TextBlock>().First(text => text.IsEffectivelyVisible && text.Text?.StartsWith("Observed in commit: ", StringComparison.Ordinal) == true);
            var firstCommitIndex = details.Children.IndexOf(firstCommit);
            foreach (var target in new[] { "producer", "artifact-check" })
            {
                var link = Assert.Single(details.Children.OfType<Button>(), button => button.IsEffectivelyVisible && Equals(button.Tag, target));
                Assert.InRange(details.Children.IndexOf(link), 0, firstCommitIndex - 1);
            }
            Assert.Contains(labels, text => text.Contains("1024 · showing 1–3", StringComparison.Ordinal));
            Assert.False(Page("PreviousArtifactCommits").IsEnabled);
            Page("NextArtifactCommits").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Tick();
            Assert.Contains(Texts(), text => text == "Observed in commit: " + 4.ToString("x40", System.Globalization.CultureInfo.InvariantCulture));
            Page("LatestArtifactCommits").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Tick();
            Assert.Contains(Texts(), text => text == "Observed in commit: " + 1024.ToString("x40", System.Globalization.CultureInfo.InvariantCulture));
            Assert.Single(Texts(), text => text.StartsWith("Observed in commit: ", StringComparison.Ordinal));
            Assert.False(Page("NextArtifactCommits").IsEnabled);
            Page("FirstArtifactCommits").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Tick();
            Assert.Contains(Texts(), text => text == "Observed in commit: " + 1.ToString("x40", System.Globalization.CultureInfo.InvariantCulture));
            Assert.Equal(1024, controller.Scene.ArtifactCommits["artifact"].Count); Assert.Equal(LegacyCommit, controller.Scene.Artifacts["artifact"].Commit);
            Assert.Equal("Authored design preview", controller.Document.OriginLabel);
        }
        finally { window.Close(); Tick(); await window.ConnectionShutdown; }
    }
    private static IEnumerable<RecordedEvent> Baseline()
    {
        yield return Record(Event(1, SceneKind.SessionStarted, new { }));
        yield return Record(Event(2, SceneKind.FileWritten, new { Artifact = new { id = "artifact", path = "file.txt", digest = Digest, commit = LegacyCommit } }));
        yield return Record(Event(3, SceneKind.SessionEnded, new { }));
    }
    private static SceneEvent Membership(long seq, string id = "artifact", string path = "file.txt", string? digest = null, string? commit = null) =>
        Event(seq, SceneKind.ArtifactCommitObserved, new { artifactCommitProtocol = "artifact-commit-v1",
            Artifact = new { id, path, digest = digest ?? Digest }, Git = new { repository = "repo:" + new string('c', 64),
                commit = commit ?? new string('a', 40), blob = new string('b', 40), byteLength = 12 } }) with { SourceId = "host:membership:" + seq };
    private static SceneEvent Event(long seq, SceneKind kind, object payload) => new(seq, "event:" + seq, At.AddSeconds(seq),
        "workspace", "producer", HarnessId.Copilot, kind, Observed.Observed, JsonSerializer.SerializeToElement(payload));
    private static RecordedEvent Record(SceneEvent e, ProjectionDisposition projection = ProjectionDisposition.Applied) =>
        new(e, new("receipt:" + e.SourceId, e.Workspace, e.SourceId, e.Seq), new(projection, ExportStatus.NotApplicable, false));
}
