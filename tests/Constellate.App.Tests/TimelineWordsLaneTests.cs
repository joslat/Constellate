using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Constellate.Contracts;
using Xunit;

namespace Constellate.App.Tests;

/// <summary>
/// The Timeline's words lanes ("You" and each recorded author), from the 6 December rehearsal: messages close together in
/// time were drawn on top of each other as one unreadable smear. Each mark stays at its recorded time. No two labels
/// overlap: words too crowded for a label of their own are counted on the newest label beside them, and are read on hover
/// (the peek) or in the Inspector.
/// </summary>
public sealed class TimelineWordsLaneTests
{
    private const string Instruction = "I like code that follows DRY, KISS and SRP, with unit tests for each part and an integration test for the whole page.";
    private const string Overseer = "You stopped with step 5 open. Are you done with the plan? Next: step 5: Integration test for the whole page.\n" +
        "Practices you received:\n- Preference: " + Instruction;
    private const string Reply = "I wrote the plan to `PLAN.md` as five steps and ticked step 1.";

    [AvaloniaFact]
    public void WordsCloseTogetherKeepTheirTimesAndNoTwoOfTheirLabelsOverlap()
    {
        var document = Conversation();
        var controller = new ReplayController(document);
        controller.Seek(document.LastSequence);
        controller.SetView(ReplayView.Timeline);
        var window = App.CreateWindow(controller);
        window.Width = 1440; window.Height = 900;
        window.Show();
        try
        {
            Settle();
            var timeline = window.GetLogicalDescendants().OfType<TimelineCanvas>().Single();
            var words = controller.Scene.Words.Values.ToArray();
            Assert.True(words.Length >= 12);
            var story = Assert.Single(words, item => !item.Id.StartsWith("words-", StringComparison.Ordinal));
            var labels = Laid();

            // The burst at the end is crowded: its earlier words are counted, not drawn over each other.
            Assert.Contains(labels, label => label.Earlier > 0);
            // The newest label has room first. At 1440 pixels the story's own sentence, minutes before the burst, sits under
            // the room the newest label needs for its count and its words: it joins that count rather than squeezing them.
            var you = Assert.Single(labels, label => label.Id == "words-10");
            Assert.Equal(("6 earlier · Thank you. Stop here.", 21), (you.Text, you.Shown));
            Assert.DoesNotContain(labels, label => label.Id == story.Id);

            // A counted mark keeps its words: hovering it reads them (the peek); selecting it opens them in the Inspector.
            var counted = words.First(item => labels.All(label => label.Id != item.Id) && item.Author == "you" && item.Text == Overseer);
            var point = timeline.TranslatePoint(timeline.PositionOf(counted.Id)!.Value, window)!.Value;
            window.MouseMove(point);
            Settle();
            Assert.StartsWith(FirstLine(Overseer), (string)ToolTip.GetTip(timeline)!, StringComparison.Ordinal);
            Capture(window, "timeline-words-lane-1440x900.png");

            // Wider, the story's sentence has room beside the newest label: it keeps a label of its own and is never counted
            // into the burst's, while the newest words stay whole.
            window.Width = 1920;
            Settle();
            labels = Laid();
            Assert.Contains(labels, label => label.Id == story.Id && label.Earlier == 0 && label.Text == FirstLine(story.Text));
            var wide = Assert.Single(labels, label => label.Id == "words-10");
            Assert.Equal(("5 earlier · Thank you. Stop here.", 21), (wide.Text, wide.Shown));

            // The checks every layout keeps, at any width.
            IReadOnlyList<(string Id, Rect Bounds, int Earlier, string Text, int Shown)> Laid()
            {
                var laid = timeline.WordLabels.ToArray();
                // No two labels overlap, in a lane or across lanes.
                for (var first = 0; first < laid.Length; first++)
                    for (var second = first + 1; second < laid.Length; second++)
                        Assert.False(laid[first].Bounds.Intersects(laid[second].Bounds),
                            $"Label '{laid[first].Text}' {laid[first].Bounds} overlaps '{laid[second].Text}' {laid[second].Bounds}.");

                // Each mark is drawn at its own recorded time, labelled or not.
                foreach (var item in words)
                    Assert.Equal(timeline.AxisX(item.At)!.Value, timeline.PositionOf(item.Id)!.Value.X, 3);

                // Every words mark of a lane is labelled or counted on a newer label of that lane: none is lost, none counted twice.
                foreach (var lane in words.GroupBy(item => item.Author))
                {
                    var shown = laid.Where(label => controller.Scene.Words[label.Id].Author == lane.Key).ToArray();
                    Assert.Equal(lane.Count(), shown.Sum(label => 1 + label.Earlier));
                    // The newest words of the lane always have their label, which says how many earlier words it stands for.
                    var newest = lane.OrderBy(item => item.At).ThenBy(item => item.Id, StringComparer.Ordinal).Last();
                    var label = Assert.Single(shown, item => item.Id == newest.Id);
                    Assert.Equal((label.Earlier > 0 ? label.Earlier + " earlier · " : "") + FirstLine(newest.Text), label.Text);
                    // Its count does not eat its words: at least 24 characters of them are readable (all, when shorter).
                    Assert.True(label.Shown >= Math.Min(24, FirstLine(newest.Text).Length),
                        $"Newest label '{label.Text}' shows {label.Shown} characters of its words.");
                }
                return laid;
            }
        }
        finally { window.Close(); }
    }

    private static string FirstLine(string text) => text.Split('\n')[0];

    /// <summary>
    /// The recorded story, then a burst of turns at the end as the rehearsal had them: the person's words (an instruction and
    /// the Overseer's follow-ups sent on their behalf) and Claude's replies, seconds apart.
    /// </summary>
    private static ReplayDocument Conversation()
    {
        var story = ReplayTests.Story().Events;
        var start = story[^1].At.AddSeconds(30);
        var events = story.ToList();
        (string Author, string Text)[] turns =
        [
            ("you", Instruction), ("claude-code", Reply), ("you", Overseer), ("claude-code", "Step 2 is done and ticked in `PLAN.md`."),
            ("you", Overseer), ("claude-code", "Step 3 is done: the queries module and its unit tests."), ("you", Overseer),
            ("claude-code", "Step 4 is done: the page renders the checklist and the results."), ("you", Overseer),
            ("claude-code", "Step 5 is done: the integration test serves the page and checks the listed recipes."),
            ("you", "Thank you. Stop here."), ("claude-code", "Stopped. Every step in `PLAN.md` is ticked.")
        ];
        for (var index = 0; index < turns.Length; index++)
        {
            var at = start.AddSeconds(index * 12);
            var (author, text) = turns[index];
            events.Add(story[^1] with
            {
                Seq = story[^1].Seq + index + 1, SourceId = "test:words-" + index, Session = null, At = at, Kind = SceneKind.TurnEnded,
                Payload = JsonSerializer.SerializeToElement(new { Interaction = new { id = "words-" + index, author, text, at } })
            });
        }
        return ReplayDocument.FromAuthoredEvents(events);
    }

    private static void Capture(Window window, string name)
    {
        Settle();
        using var frame = window.CaptureRenderedFrame(); Assert.NotNull(frame);
        var directory = Path.Combine(AppContext.BaseDirectory, "Rendered"); Directory.CreateDirectory(directory);
        frame.Save(Path.Combine(directory, name), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }

    private static void Settle()
    { for (var pass = 0; pass < 3; pass++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); } }
}
