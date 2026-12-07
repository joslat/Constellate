using Avalonia;
using Avalonia.Media;
using Constellate.Contracts;

namespace Constellate.App;

/// <summary>
/// The Timeline's vertical layout (7 December: "some things in the graphic view look good but others look too compressed
/// together, vertically there is sometimes some overlap"). Each lane is a band as tall as what it holds: a words lane has a
/// row for its labels above its marks; a session lane has rows for the captions above its bar (deliveries), the bar and its
/// marks, the tool-call beads and burst counts, the checks and command facts, the captions below (files and checks), and one
/// row for each mark whose time was not reported. No label leaves its band. Where captions of one row would collide they
/// stagger to a second row; where there is still no room, the nearest caption of the same kind counts them ("+2"), and
/// their words stay on hover and in the Inspector. Vertical room only: every mark keeps the x of its recorded time.
/// </summary>
public sealed partial class TimelineCanvas
{
    // The axis's tick labels; a row more for "late observation" where the clock is not the latest recorded moment.
    private const double AxisBand = 30, LateRow = 18;
    // A words lane: its label row, a gap, its marks (a sentence's ring is 7 px with a 2 px pen), and room before the next lane.
    private const double WordsTop = 6, WordsLabelHeight = 16, WordsToMarks = 6, WordsMarkRadius = 9, WordsBottom = 10;
    // A rule lane: the revision bar, 23 px tall, with room above and below.
    private const double RuleTop = 11, RuleBar = 23, RuleBottom = 11;
    // A session lane. The bar is 21 px tall, its marks at its middle; the left column (role, harness, "end not reported")
    // reaches 48 px below the bar's top. A caption row is as tall as its tallest caption, two rows at most on each side of the
    // bar; a caption stays within 16 px of its mark.
    private const double CaptionRows = 2, CaptionGap = 4, CaptionReach = 16, CaptionSpacing = 6;
    private const double SessionTop = 6, BarHeight = 22, FactRadius = 9, UnknownRow = 20, LeftColumn = 50, SessionBottom = 10;
    private const double BurstLabelHeight = 14;
    // A lane's band is drawn faintly behind its marks, inset from its neighbours'.
    private const double BandInset = 2, BandOpacity = 0.7;

    private sealed record WordsBand(TimelineLane Lane, double Top, double LabelTop, double MarkY, double Bottom);
    private sealed record RuleBand(string Key, double Top, double BarY, double Bottom);
    private sealed record RunBand(ObservedGroupNode Group, double Top, double BracketY, double Bottom);
    /// <summary>A caption placed in its row, and the marks of the same kind it counts ("+2") for want of room.</summary>
    private sealed record CaptionPlan(TimelineMark Mark, string Text, double Size, bool Mono, Rect Bounds, IReadOnlyList<TimelineMark> Counted);
    private sealed record BurstPlan(IReadOnlyList<Bead> Group, double Left, double Right);
    private sealed record BeadPlan(IReadOnlyList<Bead> Beads, IReadOnlyList<BurstPlan> Bursts, int Rows)
    {
        internal static readonly BeadPlan Empty = new([], [], 0);
        internal double Height => Math.Max(Rows == 0 ? 0 : Rows * BeadRowStep - 1, Bursts.Count == 0 ? 0 : BeadHeight + 2 + BurstLabelHeight);
    }
    private sealed record SessionBand(TimelineLane Lane, double Top, double BarY, double BeadTop, double FactsY, double BelowTop,
        double UnknownTop, double Bottom, BeadPlan Beads, IReadOnlyList<CaptionPlan> Captions, IReadOnlyList<RunBand> Runs);
    private sealed record TimelinePlan(double AxisBottom, IReadOnlyList<WordsBand> Words, IReadOnlyList<RuleBand> Rules, double Separator,
        IReadOnlyList<SessionBand> Sessions, double Height);

    /// <summary>The bands of the last frame: each lane's top and bottom, words, rules, sessions and observed groups.</summary>
    internal IReadOnlyList<(string Lane, double Top, double Bottom)> LaneBands => laneBands;
    /// <summary>Every text the last frame wrote: the band it belongs to, its words and where.</summary>
    internal IReadOnlyList<(string Lane, string Text, Rect Bounds)> LaidLabels => laidLabels;
    /// <summary>Every mark the last frame drew at a recorded time: its id, its band, its kind, its centre and its extent.</summary>
    internal IReadOnlyList<(string Id, string Lane, TimelineMarkKind Kind, DateTimeOffset At, Point Center, Rect Bounds)> MarkGlyphs => paintedObservations.Values
        .Where(glyph => glyph.Mark.At is not null)
        .Select(glyph => (glyph.Mark.Id, glyph.Mark.Lane, glyph.Mark.Kind, glyph.Mark.At!.Value, glyph.Position, GlyphBounds(glyph))).ToArray();
    private readonly List<(string Lane, double Top, double Bottom)> laneBands = [];
    private readonly List<(string Lane, string Text, Rect Bounds)> laidLabels = [];

    private static Rect GlyphBounds(ObservationGlyph glyph) => glyph.Mark.Kind switch
    {
        TimelineMarkKind.Words => new Rect(glyph.Position, glyph.Position).Inflate(glyph.UserWords ? 8 : 5),
        TimelineMarkKind.Task or TimelineMarkKind.TaskFinished => new Rect(glyph.Position.X - 10, glyph.Position.Y - 6, 20, 12),
        _ => new Rect(glyph.Position, glyph.Position).Inflate(7)
    };

    /// <summary>The Timeline's height for a width: what <see cref="Plan"/> lays out, for the scroll viewer to scroll.</summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : Bounds.Width;
        var model = projection();
        measuredHeight = model.From is null || model.Through is null || width <= Left + Right ? 0 : Plan(model, width).Height;
        return new Size(double.IsFinite(availableSize.Width) ? availableSize.Width : 0, measuredHeight);
    }
    private double measuredHeight;
    private (double Width, double Height)? remeasured;

    private TimelinePlan Plan(TimelineProjection model, double width)
    {
        var axisWidth = width - Left - Right;
        var span = (model.Through!.Value - model.From!.Value).TotalSeconds;
        double X(DateTimeOffset at) => Left + Math.Clamp((at - model.From.Value).TotalSeconds / span, 0, 1) * axisWidth;
        var y = AxisBand + (model.Clock is { } clock && clock != model.ObservedThrough ? LateRow : 0);
        var axisBottom = y;
        var words = new List<WordsBand>();
        foreach (var lane in model.Lanes.Where(lane => lane.Kind == TimelineLaneKind.Words))
        {
            var labelTop = y + WordsTop;
            var markY = labelTop + WordsLabelHeight + WordsToMarks + WordsMarkRadius;
            var bottom = markY + WordsMarkRadius + WordsBottom;
            words.Add(new(lane, y, labelTop, markY, bottom));
            y = bottom;
        }
        var rules = new List<RuleBand>();
        foreach (var key in model.Rules.Select(item => item.Revision.Key).Distinct(StringComparer.Ordinal))
        {
            var bottom = y + RuleTop + RuleBar + RuleBottom;
            rules.Add(new(key, y, y + RuleTop, bottom));
            y = bottom;
        }
        var separator = y + 8;
        y = separator + 8;
        var sessions = new List<SessionBand>();
        foreach (var lane in model.Lanes.Where(item => item.Kind != TimelineLaneKind.Words))
        {
            var marks = model.Marks.Where(item => item.Lane == lane.Id).ToArray();
            var timed = marks.Where(mark => mark.At is not null).ToArray();
            var right = width - 4;
            var above = PlaceCaptions(timed.Where(mark => mark.Kind == TimelineMarkKind.Delivery)
                .OrderBy(mark => mark.At).ThenBy(mark => mark.Id, StringComparer.Ordinal).Select(mark => (mark, X(mark.At!.Value))), right);
            var below = PlaceCaptions(timed.Where(mark => mark.Kind is TimelineMarkKind.Artifact or TimelineMarkKind.Check)
                .OrderBy(mark => mark.Kind == TimelineMarkKind.Check ? 0 : 1).ThenBy(mark => mark.At).ThenBy(mark => mark.Id, StringComparer.Ordinal)
                .Select(mark => (mark, X(mark.At!.Value))), right);
            var aboveRows = above.Count == 0 ? 0 : above.Max(item => item.Row) + 1;
            var belowRows = below.Count == 0 ? 0 : below.Max(item => item.Row) + 1;
            var abovePitch = above.Count == 0 ? 0 : above.Max(item => item.Plan.Bounds.Height);
            var belowPitch = below.Count == 0 ? 0 : below.Max(item => item.Plan.Bounds.Height);
            var barY = y + SessionTop + aboveRows * abovePitch + (aboveRows > 0 ? CaptionGap : 0);
            var cursor = barY + BarHeight;
            var xLimit = (lane.Ended ?? model.ObservedThrough) is { } limit ? X(limit) : double.PositiveInfinity;
            var xNow = model.ObservedThrough is { } through ? X(through) : xLimit;
            var beads = PlanBeads(marks.Where(mark => mark.Kind == TimelineMarkKind.ToolCall && mark.At is not null), X, xNow, xLimit);
            var beadTop = cursor + 2;
            if (beads.Rows > 0 || beads.Bursts.Count > 0) cursor = beadTop + beads.Height + 2;
            var factsY = cursor + FactRadius;
            if (timed.Any(IsFact)) cursor = factsY + FactRadius;
            var belowTop = cursor + 2;
            if (belowRows > 0) cursor = belowTop + belowRows * belowPitch;
            var unknownTop = cursor + 2;
            var unknown = marks.Count(mark => mark.At is null && mark.Kind != TimelineMarkKind.ToolCall);
            if (unknown > 0) cursor = unknownTop + unknown * UnknownRow;
            var bottom = Math.Max(cursor, barY + LeftColumn) + SessionBottom;
            var captions = above.Select(item => item.Plan with { Bounds = item.Plan.Bounds.WithY(barY - CaptionGap - (item.Row + 1) * abovePitch) })
                .Concat(below.Select(item => item.Plan with { Bounds = item.Plan.Bounds.WithY(belowTop + item.Row * belowPitch) })).ToArray();
            var runs = new List<RunBand>();
            var runTop = bottom;
            foreach (var group in model.Runs.Groups.Where(group => group.RootSession == lane.SessionId))
            {
                var height = TimelineView.RunHeight(group);
                runs.Add(new(group, runTop, runTop + 10, runTop + height));
                runTop += height;
            }
            sessions.Add(new(lane, y, barY, beadTop, factsY, belowTop, unknownTop, bottom, beads, captions, runs));
            y = runTop;
        }
        return new(axisBottom, words, rules, separator, sessions, y + 12);
    }

    /// <summary>Checks and the facts of a session command sit on their own row under the bar and the calls.</summary>
    private static bool IsFact(TimelineMark mark) => mark.Kind == TimelineMarkKind.Check || mark.IsCommandFact;

    private sealed class PlacedCaption(TimelineMark mark, string text, double size, bool mono, double x, double left, double width, double height, int row)
    {
        internal TimelineMark Mark { get; } = mark;
        internal string Text { get; } = text;
        internal double X { get; } = x;
        internal double Left { get; set; } = left;
        internal double Width { get; set; } = width;
        /// <summary>The width its words take untrimmed, within the caption's maximum.</summary>
        internal double Natural { get; init; } = width;
        internal int Row { get; } = row;
        internal List<TimelineMark> Counted { get; } = [];
        internal CaptionPlan Plan => new(Mark, Text, size, mono, new Rect(Left, 0, Width, height), Counted);
    }

    /// <summary>
    /// One band of captions, in order: each beside its mark, right of it first, in the row nearest the bar first. Words equal to
    /// a neighbour's within a caption's width are counted on it ("Delivery +1"); a caption with no room in either row is counted
    /// on the nearest caption of its kind. The rows are numbered from the bar outward.
    /// </summary>
    private IReadOnlyList<(CaptionPlan Plan, int Row)> PlaceCaptions(IEnumerable<(TimelineMark Mark, double X)> marks, double right)
    {
        var placed = new List<PlacedCaption>();
        if (right - Left < 24) return [];
        foreach (var (mark, x) in marks)
        {
            var (label, size, mono, maxWidth) = CaptionText(mark, right);
            var format = FormatText(label, Night.Muted, size, maxWidth, mono);
            format.MaxLineCount = 1;
            var width = Math.Min(right - Left, Math.Ceiling(format.Width) + 4);
            var height = Math.Ceiling(format.Height) + 2;
            if (placed.FirstOrDefault(other => other.Mark.Kind == mark.Kind && other.Text == label && Math.Abs(other.X - x) <= width) is { } twin)
            {
                twin.Counted.Add(mark);
                continue;
            }
            var done = false;
            for (var row = 0; row < CaptionRows && !done; row++)
                foreach (var start in new[] { x + CaptionGap, x - width - CaptionGap })
                {
                    var left = Math.Clamp(start, Left, right - width);
                    if (x < left - CaptionReach || x > left + width + CaptionReach ||
                        placed.Any(other => other.Row == row && other.Left - CaptionSpacing < left + width && left < other.Left + other.Width + CaptionSpacing))
                        continue;
                    placed.Add(new(mark, label, size, mono, x, left, width, height, row) { Natural = width });
                    done = true;
                    break;
                }
            if (!done && placed.Where(other => other.Mark.Kind == mark.Kind).MinBy(other => Math.Abs(other.X - x)) is { } nearest)
                nearest.Counted.Add(mark);
        }
        // A caption that counts others widens for its count, away from its mark, as far as its row has room; otherwise its
        // words are shortened with an ellipsis before the count.
        foreach (var caption in placed.Where(item => item.Counted.Count > 0))
        {
            var count = FormatText(CountText(caption.Counted.Count), Night.Muted, caption.Plan.Size, 60, caption.Plan.Mono).Width;
            var wanted = caption.Natural + count + 4;
            if (wanted <= caption.Width) continue;
            var row = placed.Where(other => other != caption && other.Row == caption.Row).ToArray();
            if (caption.Left >= caption.X - 0.5)
            {
                var limit = row.Where(other => other.Left >= caption.Left).Select(other => other.Left - CaptionSpacing).DefaultIfEmpty(right).Min();
                caption.Width = Math.Max(caption.Width, Math.Min(wanted, Math.Min(right, limit) - caption.Left));
            }
            else
            {
                var end = caption.Left + caption.Width;
                var limit = row.Where(other => other.Left + other.Width <= end).Select(other => other.Left + other.Width + CaptionSpacing).DefaultIfEmpty(Left).Max();
                caption.Left = Math.Min(caption.Left, Math.Max(Math.Max(Left, limit), end - wanted));
                caption.Width = end - caption.Left;
            }
        }
        return placed.Select(item => (item.Plan, item.Row)).ToArray();
    }

    private (string Label, double Size, bool Mono, double MaxWidth) CaptionText(TimelineMark mark, double right)
    {
        var delivery = mark.Kind == TimelineMarkKind.Delivery;
        var check = mark.Kind == TimelineMarkKind.Check;
        var label = check ? mark.Label : FullDetails ? delivery ? mark.Id : mark.Label
            : ReplayLabels.Item(controller.Scene, mark.Id, controller.Document.RecordingContext is not null);
        return (label, check ? 10 : 9, !check, Math.Min(check ? 110 : 160, right - Left - 4));
    }

    private static string CountText(int count) => "+" + count.ToString(System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// A lane's tool calls as beads and bursts (see <see cref="ToolCallBeads"/>): beads that would touch stack in up to four
    /// rows; a burst denser than that is one bracket with its count. Only the drawing rows are decided here, never a time.
    /// </summary>
    private static BeadPlan PlanBeads(IEnumerable<TimelineMark> calls, Func<DateTimeOffset, double> xAt, double xNow, double xLimit)
    {
        var beads = calls.Select(mark =>
        {
            var (left, right) = Span([mark], xAt, xNow, xLimit, mark.CallState is ToolCallState.Returned or ToolCallState.Open ? BeadMinWidth : DashedBeadMinWidth);
            return new Bead(mark, left, right);
        }).OrderBy(bead => bead.Left).ThenBy(bead => bead.Mark.At).ToArray();
        if (beads.Length == 0) return BeadPlan.Empty;
        var single = new List<Bead>();
        var bursts = new List<BurstPlan>();
        var group = new List<Bead>();
        var rowEnds = new double[BeadRows];
        Array.Fill(rowEnds, double.NegativeInfinity);
        var burst = false;
        var reach = double.NegativeInfinity;
        foreach (var bead in beads)
        {
            if (group.Count > 0 && bead.Left > reach + BeadGap) Flush();
            group.Add(bead);
            var row = Array.FindIndex(rowEnds, end => end + BeadGap <= bead.Left);
            if (row < 0) burst = true;
            else { rowEnds[row] = bead.Right; bead.Row = row; }
            reach = Math.Max(reach, bead.Right);
            // A burst's count is written under its bracket: a later bead that would reach it joins the burst.
            if (burst) reach = Math.Max(reach, group.Min(item => item.Left) + BurstLabel(group.Count).Width + BeadGap);
        }
        Flush();
        return new(single, bursts, single.Count == 0 ? 0 : single.Max(bead => bead.Row) + 1);

        void Flush()
        {
            if (group.Count == 0) return;
            if (burst)
            {
                var (left, right) = Span(group.Select(bead => bead.Mark).ToArray(), xAt, xNow, xLimit, BeadMinWidth);
                bursts.Add(new(group.ToArray(), left, right));
            }
            else single.AddRange(group);
            group.Clear();
            Array.Fill(rowEnds, double.NegativeInfinity);
            burst = false;
            reach = double.NegativeInfinity;
        }
    }
}
