using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

// Controlled engineering for the failed user tasks. Native/human retest remains separate.
public sealed class UsabilityRoundTwoTests
{
    [AvaloniaFact]
    public void ExplanationSeparatesLiteralRuleProposalHistoryAndLatestWithoutGrantingAuthority()
    {
        var controller = new ReplayController(ReplayTests.Story()); var document = controller.Document;
        var window = App.CreateWindow(controller); window.Show(); ShowConnections(window); Settle();
        try
        {
            Assert.Contains("restart can skip", Find<TextBlock>(window, "RuleMeaning").Text, StringComparison.Ordinal);
            Assert.DoesNotContain("changed one rule", Find<TextBlock>(window, "RuleMeaning").Text, StringComparison.Ordinal);
            Assert.Contains("Proposal at the selected time", Find<TextBlock>(window, "RuleTimeCaption").Text, StringComparison.Ordinal);
            Assert.Contains("Return to latest", Find<TextBlock>(window, "RuleTimeCaption").Text, StringComparison.Ordinal);
            Assert.Contains("7 newer recorded events", ToolTip.GetTip(Find<Button>(window, "LiveButton"))?.ToString(), StringComparison.Ordinal);
            Assert.Equal("Latest", Find<Button>(window, "LiveButton").Content);
            Assert.DoesNotContain("10:", Find<TextBlock>(window, "HistoryState").Text, StringComparison.Ordinal);
            Assert.Equal("Importer recovery", window.GetLogicalDescendants().OfType<TextBlock>().Single(row => row.FontSize == 20).Text);
            // The jump buttons name the loop's steps in order, on one line, with the same plain accessible name.
            string[] steps = ["1 Proposal waits", "2 Rule changed", "3 Fix passes"];
            foreach (var (moment, step) in Enum.GetValues<StoryMoment>().Zip(steps))
            {
                var jump = Find<Button>(window, moment + "Moment");
                Assert.Equal(step, Assert.IsType<TextBlock>(jump.Content).Text);
                Assert.Equal(step, Avalonia.Automation.AutomationProperties.GetName(jump));
                Assert.Contains("read-only while viewing history", ToolTip.GetTip(jump) as string, StringComparison.Ordinal);
                Assert.DoesNotContain("TYPE:", ToolTip.GetTip(jump) as string, StringComparison.Ordinal);
            }
            Click(window, "LiveButton");
            Assert.Equal(document.LastSequence, controller.Scene.Seq); Assert.False(controller.FollowingLive); Assert.False(controller.CanCompose);
            Assert.Equal("Latest", Find<Button>(window, "LiveButton").Content);
            Assert.False(Find<Button>(window, "LiveButton").IsEnabled);
            controller.ShowMoment(StoryMoment.Impact); Settle();
            Assert.Equal("You changed one rule. Here is who still holds the old one, and what they made.", Find<TextBlock>(window, "RuleMeaning").Text);
            Assert.Contains("Rule at the selected time", Find<TextBlock>(window, "RuleTimeCaption").Text, StringComparison.Ordinal);
            Assert.Contains(Text(window), row => row.Text == document.At(16).Rules["checkpoint-r2"].Text);
            Assert.Same(document, controller.Document); Assert.False(Find<Button>(window, "SendButton").IsEnabled);
        }
        finally { window.Close(); }
        var pending = new ReplayController(ReplayDocument.FromAuthoredEvents(ReplayTests.Story().Events.Take(14)));
        var latestPending = App.CreateWindow(pending); latestPending.Show(); Settle();
        try
        {
            Assert.False(Find<Button>(latestPending, "LiveButton").IsEnabled);
            Assert.Contains("proposal has not replaced the current rule", Find<TextBlock>(latestPending, "RuleTimeCaption").Text, StringComparison.Ordinal);
            Assert.DoesNotContain("Return to latest", Find<TextBlock>(latestPending, "RuleTimeCaption").Text, StringComparison.Ordinal);
            Assert.Equal("checkpoint-r1", pending.Scene.Heads["import.checkpoint"]); Assert.False(pending.CanCompose);
        }
        finally { latestPending.Close(); }
    }

    [AvaloniaFact]
    public void ResultAndExactUniqueSentenceComeBeforeAuxiliaryControlsAndRemainAnExplicitReadOnlyPath()
    {
        var controller = new ReplayController(ReplayTests.Story()); controller.ShowMoment(StoryMoment.Passing);
        var window = App.CreateWindow(controller); window.Show(); ShowConnections(window); Settle();
        try
        {
            var lead = Find<Border>(window, "SelectedEvidenceFirst"); Assert.True(lead.IsVisible);
            Assert.Same(lead, Assert.IsType<StackPanel>(lead.Parent).Children[0]);
            Assert.Contains(Text(lead), row => row.Text == "SELECTED RESULT · Passed · 24 rows");
            Assert.Contains(Text(lead), row => row.Text == controller.Scene.Words["turn-10-47"].Text);
            Assert.False(Find<Expander>(window, "EnteredResetBalances").IsEffectivelyVisible);
            Assert.Contains(Text(lead), row => row.Text?.Contains("Stop injected at row 17, before its write · recovered. Missing rows: none.", StringComparison.Ordinal) == true);
            Assert.Contains(Text(lead), row => row.Text?.Contains("Full detail shows the recorded audit path", StringComparison.Ordinal) == true);
            Assert.DoesNotContain(Text(window), row => row.IsEffectivelyVisible && (row.Text == "RECORDED PATH TO YOUR SENTENCE" || row.Text == "✓ Passed: 24 rows"));
            var canvas = Find<WorkspaceCanvas>(window, "WorkspaceCanvas");
            Assert.Contains("Failed · 23 rows", canvas.VisibleCheckCaptions); Assert.Contains("Passed · 24 rows", canvas.VisibleCheckCaptions);
            var input = Find<TextBox>(window, "ComposerInput"); input.Text = "  preserved draft é\nexact  ";
            controller.Select("ImportBatch.cs@2"); Click(window, "InspectPassingResult");
            Assert.Equal("r2-17-before", controller.Selection); Assert.False(controller.CanCompose);
            Capture(window, "r2-final-essential-result-headless.png");
            Assert.Equal("Above: what a session was given. Below: what it made.", Find<TextBlock>(window, "WorkspaceFooterNote").Text);
            Assert.StartsWith("Explanation:", Avalonia.Automation.AutomationProperties.GetHelpText(Find<TextBlock>(window, "RuleMeaning")), StringComparison.Ordinal);
            Assert.False(Find<TextBlock>(window, "RuleExplanation").IsEffectivelyVisible);
            var headerHeight = Find<TextBlock>(window, "RuleMeaning").Bounds.Height;
            Click(window, "FullDetail");
            var explanation = Find<TextBlock>(window, "RuleExplanation");
            Assert.True(explanation.IsEffectivelyVisible);
            Assert.Contains("If the position is saved before its row, a restart can skip that row.", explanation.Text, StringComparison.Ordinal);
            Assert.Equal(headerHeight, Find<TextBlock>(window, "RuleMeaning").Bounds.Height);
            Assert.Equal("Above: what a session was given. Below: what it made. Issuance is not proof of model use.", Find<TextBlock>(window, "WorkspaceFooterNote").Text);
            Assert.Equal("You changed one rule. Here is who still holds the old one, and what they made.", Find<TextBlock>(window, "RuleMeaning").Text);
            Assert.StartsWith("Explanation:", ToolTip.GetTip(Find<TextBlock>(window, "RuleMeaning")) as string, StringComparison.Ordinal);
            Assert.Contains(Text(window), row => row.IsEffectivelyVisible && row.Text == "RECORDED PATH TO YOUR SENTENCE");
            Assert.Contains(Text(window), row => row.IsEffectivelyVisible && row.Text == "✓ Passed: 24 rows");
            Assert.Equal("  preserved draft é\nexact  ", input.Text); Assert.Equal("r2-17-before", controller.Selection);
            Capture(window, "r2-final-full-result-headless.png"); Click(window, "EssentialDetail");
            Assert.DoesNotContain(Text(window), row => row.IsEffectivelyVisible && row.Text == "RECORDED PATH TO YOUR SENTENCE");
            controller.SetView(ReplayView.Timeline); Settle(); Capture(window, "r2-final-essential-timeline-headless.png");
            controller.SetView(ReplayView.Memory); Settle(); Capture(window, "r2-final-essential-memory-headless.png");
            controller.SetView(ReplayView.Workspace); Settle();
            Assert.Equal("r2-17-before", controller.Selection); Assert.Equal("  preserved draft é\nexact  ", input.Text);
            Click(window, "InspectResultSentence"); Assert.Equal("turn-10-47", controller.Selection);
            Assert.Equal(ReplaySelectionKind.RecordedTurn, controller.SelectionKind); Assert.False(controller.CanCompose);
            Assert.Equal("  preserved draft é\nexact  ", input.Text);
        }
        finally { window.Close(); }
    }

    [AvaloniaTheory]
    [InlineData("missing")]
    [InlineData("ambiguous")]
    public void MissingOrAmbiguousProvenanceNeverPicksAHumanSentence(string kind)
    {
        var records = Records();
        if (kind == "missing") records = records.Select(item => item.Event.Kind == SceneKind.ToolReturned
            ? item with { Metadata = item.Metadata with { Projection = ProjectionDisposition.RawOnly } } : item).ToList();
        else records.Add(Extra(records.Single(item => item.Event.Seq == 19).Event, "second-importer-packet", "chat-4"));
        var controller = new ReplayController(ReplayDocument.FromRecordedEvents(records)); controller.Seek(controller.Document.LastSequence);
        controller.Select("r2-17-before", InspectorTab.Inspector);
        var window = App.CreateWindow(controller); window.Show(); ShowConnections(window); Settle();
        try
        {
            var lead = Find<Border>(window, "SelectedEvidenceFirst");
            Assert.Contains(Text(lead), row => row.Text?.Contains("unique path to a human sentence is not reported", StringComparison.Ordinal) == true);
            Assert.DoesNotContain(Text(lead), row => row.Text == controller.Scene.Words["turn-10-47"].Text);
            Assert.DoesNotContain(window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "InspectResultSentence");
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void OneMissingRowIsShownAsARowNumberInWorkspaceAndInspector()
    {
        var controller = new ReplayController(ReplayTests.Story());
        controller.ShowMoment(StoryMoment.Passing);
        var window = App.CreateWindow(controller);
        window.Show(); Settle();
        try
        {
            // Panels appear and go at once, so whether the Inspector is open is read below from a settled window (8 December: on a
            // fast machine it was read while still fading out after Show connections, so it counted as open and was never opened).
            Find<CheckBox>(window, "ReducedMotion").IsChecked = true; Settle();
            Click(window, "ShowConnections");
            var story = Find<ScrollViewer>(window, "WorkspaceStory");
            Assert.Contains(Text(story), row => row.IsEffectivelyVisible &&
                row.Text == "Earlier recorded importer check: Failed · 23 rows. Missing row: 17.");
            Assert.Contains(Text(window), row => row.IsEffectivelyVisible && row.Text == "You changed one rule. Here is who still holds the old one, and what they made.");

            controller.Select("r1-17-before", InspectorTab.Inspector);
            if (!Find<Border>(window, "InspectorPanel").IsEffectivelyVisible) Click(window, "ToggleInspectorRail");
            Settle();
            var lead = Find<Border>(window, "SelectedEvidenceFirst");
            Assert.Contains(Text(lead), row => row.IsEffectivelyVisible &&
                row.Text == "Stop injected at row 17, before its write · row 17 lost. Missing row: 17.");
            Click(window, "FullDetail");
            Assert.Contains(Text(window), row => row.IsEffectivelyVisible && row.Text == "Missing row: 17");
        }
        finally { window.Close(); }
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void ResultActionDoesNotPromiseHumanWordsWhenTheTraceTerminalIsMissingOrAnotherAuthor(bool otherAuthor)
    {
        var controller = new ReplayController(ReplayDocument.FromRecordedEvents(Records())); controller.ShowMoment(StoryMoment.Passing);
        var words = controller.Scene.Words["turn-10-47"];
        if (otherAuthor) controller.Scene.Words[words.Id] = words with { Author = "assistant" };
        else controller.Scene.Words.Remove(words.Id);
        Assert.NotEmpty(controller.Scene.Trace("r2-17-before"));
        var window = App.CreateWindow(controller); window.Show(); ShowConnections(window); Settle();
        try
        {
            Assert.Equal("Passed · 24 rows · inspect result · sentence path unavailable", Find<Button>(window, "InspectPassingResult").Content);
            Assert.Contains(Text(Find<Border>(window, "SelectedEvidenceFirst")), row => row.Text?.Contains("human sentence is not reported", StringComparison.Ordinal) == true);
            Assert.DoesNotContain(window.GetLogicalDescendants().OfType<Button>(), button => button.Name == "InspectResultSentence");
            Assert.Equal("you", controller.Document.At(controller.Scene.Seq).Words[words.Id].Author);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void MixedImportedHistoryKeepsTheActualHumanSentenceAndItsSeparateSourceClaimWarning()
    {
        var controller = new ReplayController(ReplayDocument.FromRecordedEvents(Records())); controller.ShowMoment(StoryMoment.Passing);
        var rule = controller.Scene.Rules["checkpoint-r2"];
        controller.Scene.Rules[rule.Id] = rule with { ImportedOrigins = [new SharedMindOrigin("controlled-source", new string('b', 40), new string('c', 64), "controlled-import", "approved")] };
        var window = App.CreateWindow(controller); window.Show(); ShowConnections(window); Settle();
        try
        {
            var lead = Find<Border>(window, "SelectedEvidenceFirst");
            Assert.Contains(Text(lead), row => row.Text == controller.Scene.Words["turn-10-47"].Text);
            Assert.Contains(Text(lead), row => row.Text == "Imported history is also present; original imported states are source claims.");
            Assert.True(Find<Button>(window, "InspectResultSentence").IsVisible);
            Assert.Equal("Passed · 24 rows · Trace this result to your sentence", Find<Button>(window, "InspectPassingResult").Content);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void EssentialRetainsActualUnconfirmedWarningsWhileAuditCountersStayInFullDetail()
    {
        var records = Records().Select(item => item.Event.Seq == 15 ? item with { Metadata = item.Metadata with { Export = ExportStatus.Pending } }
            : item.Event.Seq == 4 ? item with { Metadata = item.Metadata with { Projection = ProjectionDisposition.RawOnly, Late = true } } : item).ToArray();
        var controller = new ReplayController(ReplayDocument.FromRecordedEvents(records)); controller.ShowMoment(StoryMoment.Passing);
        var window = App.CreateWindow(controller); window.Show(); ShowConnections(window); Settle();
        try
        {
            var source = Find<TextBlock>(window, "SourceContext");
            Assert.Contains("exports remain unconfirmed", source.Text, StringComparison.Ordinal);
            Assert.Contains("do not establish rule facts", source.Text, StringComparison.Ordinal);
            Assert.DoesNotContain("raw-only", source.Text, StringComparison.Ordinal); Assert.DoesNotContain("export pending", source.Text, StringComparison.Ordinal);
            Click(window, "FullDetail"); Assert.Contains("raw-only", source.Text, StringComparison.Ordinal); Assert.Contains("export pending", source.Text, StringComparison.Ordinal);
            Assert.False(controller.CanCompose);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void ObservedOnlyStoreRecordingKeepsOneCaveatInEssentialAndTheRestInFullDetail()
    {
        var records = Records().Select(item => item with { Event = item.Event with { How = Observed.Observed } })
            .Select(item => item.Event.Seq == 15 ? item with { Metadata = item.Metadata with { Export = ExportStatus.Pending } }
                : item.Event.Seq == 4 ? item with { Metadata = item.Metadata with { Projection = ProjectionDisposition.RawOnly } } : item).ToArray();
        var controller = new ReplayController(ReplayDocument.FromRecordedEvents(records)); controller.ShowMoment(StoryMoment.Passing);
        Assert.Equal(ReplayOrigin.StoreRecording, controller.Document.Origin); Assert.Equal(new[] { Observed.Observed }, controller.Scene.Bases);
        var window = App.CreateWindow(controller); window.Show(); Settle();
        try
        {
            // Essential: one caveat line under the header. The others are moved, not deleted.
            var source = Find<TextBlock>(window, "SourceContext");
            Assert.Equal("Recorded, not inferred. What could not be observed is listed in Full detail.", source.Text);
            Assert.False(Find<TextBlock>(window, "HistoryState").IsEffectivelyVisible);
            Assert.DoesNotContain("usage not reported", string.Join("\n", Text(window).Where(row => row.IsEffectivelyVisible).Select(row => row.Text)), StringComparison.Ordinal);
            var control = Assert.Single(Text(window), row => row.IsEffectivelyVisible && row.Text?.StartsWith("Control · ", StringComparison.Ordinal) == true);
            Assert.DoesNotContain("isolation", control.Text, StringComparison.OrdinalIgnoreCase);
            var caveats = Find<TextBlock>(window, "FullDetailCaveats");
            Assert.False(caveats.IsEffectivelyVisible);
            Click(window, "FullDetail");
            Assert.Contains("\nSome exports remain unconfirmed.", source.Text, StringComparison.Ordinal);
            Assert.Contains("\nSome captured events do not establish rule facts.", source.Text, StringComparison.Ordinal);
            Assert.Contains(Text(window), row => row.IsEffectivelyVisible && row.Text?.EndsWith("   ·   usage not reported", StringComparison.Ordinal) == true);
            // The rest are listed in the Inspector at Full detail, as text a screen reader reads.
            Assert.True(caveats.IsEffectivelyVisible);
            var lines = caveats.Text!.Split('\n');
            Assert.Contains(Find<TextBlock>(window, "HistoryState").Text, lines);
            Assert.Contains("Recorded history · read-only. Inspecting does not approve or start work.", lines);
            Assert.Contains(lines, line => line.StartsWith("Checks measure the linked file; rule receipts do not prove model use or causality.", StringComparison.Ordinal));
            Assert.Contains(lines, line => line.StartsWith("Control · ", StringComparison.Ordinal) && line.EndsWith("isolation is not proven.", StringComparison.Ordinal));
            Assert.DoesNotContain("isolation", control.Text, StringComparison.OrdinalIgnoreCase);
            Assert.False(controller.CanCompose);
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void RuleChangePitchShowsOnlyInWorkspaceAndTheExplanationStaysElsewhere()
    {
        var controller = new ReplayController(ReplayTests.Story()); controller.ShowMoment(StoryMoment.Passing);
        var window = App.CreateWindow(controller); window.Show(); ShowConnections(window); Settle();
        try
        {
            var meaning = Find<TextBlock>(window, "RuleMeaning");
            Assert.Equal("You changed one rule. Here is who still holds the old one, and what they made.", meaning.Text);
            foreach (var view in new[] { ReplayView.Timeline, ReplayView.Memory })
            {
                controller.SetView(view); Settle();
                Assert.True(meaning.IsEffectivelyVisible);
                Assert.StartsWith("Explanation:", meaning.Text, StringComparison.Ordinal);
                Assert.Contains("a restart can skip that row", meaning.Text, StringComparison.Ordinal);
                Assert.DoesNotContain(Text(window), row => row.IsEffectivelyVisible && row.Text?.Contains("changed one rule", StringComparison.Ordinal) == true);
                Assert.Null(Avalonia.Automation.AutomationProperties.GetHelpText(meaning));
                Click(window, "FullDetail");
                Assert.StartsWith("Explanation:", meaning.Text, StringComparison.Ordinal);
                Assert.False(Find<TextBlock>(window, "RuleExplanation").IsEffectivelyVisible);
                Click(window, "EssentialDetail");
            }
            controller.SetView(ReplayView.Workspace); Settle();
            Assert.Equal("You changed one rule. Here is who still holds the old one, and what they made.", meaning.Text);
        }
        finally { window.Close(); }
    }

    [AvaloniaTheory]
    [InlineData("ordinary")]
    [InlineData("also-importer")]
    [InlineData("missing")]
    [InlineData("ambiguous")]
    public void ExporterComparisonShowsObservedRulePacketsAndFilesWithoutInventingIsolation(string kind)
    {
        var records = Records();
        if (kind == "also-importer") records.Add(Extra(records.Single(item => item.Event.Seq == 4).Event, "exporter-importer-receipt", "chat-2"));
        if (kind == "ambiguous") records.Add(Extra(records.Single(item => item.Event.Seq == 8).Event, "second-summary-receipt", "chat-1"));
        if (kind == "missing") records = records.Select(item => item.Event.Seq == 8
            ? item with { Metadata = item.Metadata with { Projection = ProjectionDisposition.RawOnly } } : item).ToList();
        var controller = new ReplayController(ReplayDocument.FromRecordedEvents(records)); controller.Seek(controller.Document.LastSequence);
        var window = App.CreateWindow(controller); window.Show(); ShowConnections(window); Settle();
        try
        {
            Click(window, "InspectComparison"); var lead = Find<Border>(window, "SelectedEvidenceFirst");
            Assert.True(lead.IsEffectivelyVisible); Assert.False(controller.CanCompose);
            var summary = ReplayNarrative.For(controller.Scene).ControlSummary;
            Assert.DoesNotContain("unaffected", summary, StringComparison.OrdinalIgnoreCase);
            Assert.Contains(kind == "also-importer" ? "received the summary-format rule and the importer rule" : kind == "missing" ? "delivery is not reported"
                : kind == "ambiguous" ? "several summary-format deliveries" : "isolation is not proven", summary, StringComparison.Ordinal);
            if (kind != "missing")
            {
                Assert.Contains(Text(lead), row => row.Text == controller.Scene.Rules["summary-format-r1"].Text);
                Assert.Contains(Text(lead), row => row.Text == "Associated file · SummaryExport.cs");
                Assert.Contains(lead.GetLogicalDescendants().OfType<Button>(), button => ToolTip.GetTip(button)?.ToString()?.StartsWith("Select to see the evidence for this ", StringComparison.Ordinal) == true);
            }
            Capture(window, "r2-exporter-" + kind + "-controlled-preview.png");
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void EssentialNamesApplyAcrossMemoryAndTimelineWithoutReplacingTheSearchDraft()
    {
        var controller = new ReplayController(ReplayTests.Story()); controller.ShowMoment(StoryMoment.Passing); controller.SetView(ReplayView.Memory);
        var window = App.CreateWindow(controller); window.Width = 1100; window.Height = 791; window.Show(); ShowConnections(window); Settle();
        try
        {
            var memory = Find<MemoryView>(window, "LedgerMemoryView"); var draft = Find<TextBox>(window, "AskMemoryInput"); draft.Text = "  keep question  ";
            Assert.Contains(Text(memory), row => row.Text == "◇ Importer recovery rule");
            var decision = memory.GetLogicalDescendants().OfType<Button>().Single(button => button.Tag as string == "import.checkpoint");
            var words = Assert.Single(Text(decision), row => row.IsEffectivelyVisible && row.Text == controller.Scene.Rules["checkpoint-r2"].Text);
            Assert.True(words.Bounds.Width >= decision.Bounds.Width - decision.Padding.Left - decision.Padding.Right - 4);
            Assert.NotEmpty(words.TextLayout.TextLines); Assert.All(words.TextLayout.TextLines, line => Assert.False(line.HasCollapsed || line.HasOverflowed));
            Assert.DoesNotContain(Text(memory), row => row.IsEffectivelyVisible && row.Text == "RULE AT SELECTED TIME");
            Capture(window, "memory-fix-small-essential-headless.png");
            var before = memory.GetLogicalDescendants().OfType<Button>().ToArray(); Click(window, "FullDetail");
            Assert.Contains(Text(memory), row => row.Text == "◇ import.checkpoint");
            Assert.Contains(Text(memory), row => row.IsEffectivelyVisible && row.Text == "RULE AT SELECTED TIME");
            var tableScroll = decision.GetLogicalAncestors().OfType<ScrollViewer>().First();
            Assert.True(tableScroll.Extent.Width > tableScroll.Viewport.Width);
            var fullWords = Assert.Single(Text(decision), row => row.IsEffectivelyVisible && row.Text == controller.Scene.Rules["checkpoint-r2"].Text);
            Assert.All(fullWords.TextLayout.TextLines, line => Assert.False(line.HasCollapsed || line.HasOverflowed));
            Assert.Equal(before, memory.GetLogicalDescendants().OfType<Button>().ToArray()); Assert.Same(draft, Find<TextBox>(window, "AskMemoryInput"));
            Assert.Equal("  keep question  ", draft.Text); Click(window, "EssentialDetail");
            Capture(window, "r2-memory-essential-controlled-preview.png"); controller.SetView(ReplayView.Timeline); Settle();
            Assert.False(Find<TimelineView>(window, "TimelineView").FullDetails);
            Capture(window, "r2-timeline-essential-controlled-preview.png");
        }
        finally { window.Close(); }
    }

    private static void ShowConnections(Window window)
    {
        // The Workspace opens on the graph; the toggle then offers the summary cards.
        Settle(); Assert.Equal(MainWindow.ShowSummaryLabel, Find<Button>(window, "ShowConnections").Content);
    }

    private static RecordedEvent Extra(SceneEvent original, string packet, string session)
    {
        var payload = JsonNode.Parse(original.Payload.GetRawText())!; payload["Packet"]!["id"] = packet;
        var item = original with { Seq = 22, SourceId = "r2:" + packet, Session = session, Payload = JsonSerializer.SerializeToElement(payload) };
        return new(item, new("receipt-22", item.Workspace, item.SourceId, item.Seq), new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false));
    }
    private static List<RecordedEvent> Records() => ReplayTests.Story().Events.Select(item => new RecordedEvent(item,
        new("receipt-" + item.Seq, item.Workspace, item.SourceId, item.Seq), new(ProjectionDisposition.Applied, ExportStatus.NotApplicable, false))).ToList();
    private static TextBlock[] Text(Control control) => control.GetLogicalDescendants().OfType<TextBlock>().ToArray();
    private static T Find<T>(Control control, string name) where T : Control => Assert.Single(control.GetLogicalDescendants().OfType<T>(), item => item.Name == name);
    private static void Click(Window window, string name) { Find<Button>(window, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
    private static void Settle() { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
    private static void Capture(Window window, string name)
    {
        using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
        var directory = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(directory);
        frame.Save(Path.Combine(directory, name), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }
}
