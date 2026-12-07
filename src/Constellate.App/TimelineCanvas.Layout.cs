using System.Globalization;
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
/// stagger to a second row; where there is still no room, the nearest caption counts them ("+2"), and their words stay on
/// hover and in the Inspector. A file's name is written whole or not at all. The rows are planned from the whole record the
/// window holds, so that lanes stay put while the clock moves. Vertical room only: every mark keeps the x of its recorded time.
/// </summary>
public sealed partial class TimelineCanvas
{
    // The axis's tick labels, and a row for "late observation", kept always so that the lanes do not move when the clock and
    // the latest recorded moment differ.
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
    /// <summary>The fewest characters of its own words a shortened caption keeps. A file's name is never shortened.</summary>
    private const int ShortestCaption = 8;
    // A lane's band is drawn faintly behind its marks, inset from its neighbours'.
    private const double BandInset = 2, BandOpacity = 0.7;

    private sealed record WordsBand(TimelineLane Lane, double Top, double LabelTop, double MarkY, double Bottom);
    private sealed record RuleBand(string Key, double Top, double BarY, double Bottom);
    private sealed record RunBand(ObservedGroupNode Group, double Top, double BracketY, double Bottom);
    /// <summary>
    /// A caption placed in its row: the words it writes (its mark's words whole, a shortened form where those words may be
    /// shortened, or none where it writes only its count) and the marks it counts ("+n") for want of room.
    /// </summary>
    private sealed record CaptionPlan(TimelineMark Mark, string Shown, double Size, bool Mono, Rect Bounds, IReadOnlyList<TimelineMark> Counted);
    private sealed record BurstPlan(IReadOnlyList<Bead> Group, double Left, double Right);
    private sealed record BeadPlan(IReadOnlyList<Bead> Beads, IReadOnlyList<BurstPlan> Bursts, int Rows)
    {
        internal static readonly BeadPlan Empty = new([], [], 0);
        internal double Height => Math.Max(Rows == 0 ? 0 : Rows * BeadRowStep - 1, Bursts.Count == 0 ? 0 : BeadHeight + 2 + BurstLabelHeight);
    }
    /// <summary>
    /// The rows a session lane keeps: its caption rows above and below the bar and their pitch, its bead block, its facts row,
    /// and its rows for marks whose time was not reported.
    /// </summary>
    private sealed record LaneRoom(int AboveRows, double AbovePitch, double Beads, bool Facts, int BelowRows, double BelowPitch, int Unknown)
    {
        internal LaneRoom Max(LaneRoom? other) => other is null ? this : new(Math.Max(AboveRows, other.AboveRows), Math.Max(AbovePitch, other.AbovePitch),
            Math.Max(Beads, other.Beads), Facts || other.Facts, Math.Max(BelowRows, other.BelowRows), Math.Max(BelowPitch, other.BelowPitch),
            Math.Max(Unknown, other.Unknown));
    }
    private sealed record SessionBand(TimelineLane Lane, double Top, double BarY, double BeadTop, double FactsY, double BelowTop,
        double UnknownTop, double Bottom, BeadPlan Beads, IReadOnlyList<CaptionPlan> Captions, IReadOnlyList<RunBand> Runs, LaneRoom Room);
    private sealed record TimelinePlan(double AxisBottom, IReadOnlyList<WordsBand> Words, IReadOnlyList<RuleBand> Rules, double Separator,
        IReadOnlyList<SessionBand> Sessions, double Height);

    /// <summary>The bands of the last frame: each lane's top and bottom, words, rules, sessions and observed groups.</summary>
    internal IReadOnlyList<(string Lane, double Top, double Bottom)> LaneBands => laneBands;
    /// <summary>Every text the last frame wrote: the band it belongs to, its words and where.</summary>
    internal IReadOnlyList<(string Lane, string Text, Rect Bounds)> LaidLabels => laidLabels;
    /// <summary>
    /// Every caption the last frame wrote: its band, its mark, the words it wrote of that mark's own (all, a shortened form, or
    /// none), the marks it counts and what its hover reads.
    /// </summary>
    internal IReadOnlyList<(string Lane, TimelineMark Mark, string Shown, IReadOnlyList<TimelineMark> Counted, string? Description)> LaidCaptions => laidCaptions;
    /// <summary>Every mark the last frame drew at a recorded time: its id, its band, its kind, its centre and its extent.</summary>
    internal IReadOnlyList<(string Id, string Lane, TimelineMarkKind Kind, DateTimeOffset At, Point Center, Rect Bounds)> MarkGlyphs => paintedObservations.Values
        .Where(glyph => glyph.Mark.At is not null)
        .Select(glyph => (glyph.Mark.Id, glyph.Mark.Lane, glyph.Mark.Kind, glyph.Mark.At!.Value, glyph.Position, GlyphBounds(glyph))).ToArray();
    private readonly List<(string Lane, double Top, double Bottom)> laneBands = [];
    private readonly List<(string Lane, string Text, Rect Bounds)> laidLabels = [];
    private readonly List<(string Lane, TimelineMark Mark, string Shown, IReadOnlyList<TimelineMark> Counted, string? Description)> laidCaptions = [];

    private static Rect GlyphBounds(ObservationGlyph glyph) => glyph.Mark.Kind switch
    {
        TimelineMarkKind.Words => new Rect(glyph.Position, glyph.Position).Inflate(glyph.UserWords ? 8 : 5),
        TimelineMarkKind.Task or TimelineMarkKind.TaskFinished => new Rect(glyph.Position.X - 10, glyph.Position.Y - 6, 20, 12),
        _ => new Rect(glyph.Position, glyph.Position).Inflate(7)
    };

    /// <summary>
    /// The Timeline's height for a width: what <see cref="Plan(TimelineProjection, double)"/> lays out, for the scroll viewer to
    /// scroll. Before the first observation of a record, the height its whole record needs.
    /// </summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : Bounds.Width;
        var model = projection();
        measuredHeight = width <= Left + Right ? 0 : model.From is null || model.Through is null ? Reserve(width)?.Height ?? 0 : Plan(model, width).Height;
        return new Size(double.IsFinite(availableSize.Width) ? availableSize.Width : 0, measuredHeight);
    }
    private double measuredHeight;
    private (double Width, double Height)? remeasured;
    private (TimelineProjection Whole, double Width, bool FullDetails, TimelinePlan Plan)? reserved;

    /// <summary>
    /// The plan of the clock's projection, in the rows the whole record of this window needs: where the clock is earlier than the
    /// latest observed moment, every lane keeps the rows of its whole record (empty rows included), so that no lane moves while
    /// scrubbing or in replay. Marks after the clock are not drawn. A lane only grows where the clock's frame needs more room
    /// than the whole record's.
    /// </summary>
    private TimelinePlan Plan(TimelineProjection model, double width) => Plan(model, width, controller.Scene, Reserve(width));

    private TimelinePlan? Reserve(double width)
    {
        if (whole?.Invoke() is not { } latest || latest.Projection.From is null || latest.Projection.Through is null) return null;
        if (reserved is { } cached && ReferenceEquals(cached.Whole, latest.Projection) && cached.Width == width && cached.FullDetails == FullDetails)
            return cached.Plan;
        var plan = Plan(latest.Projection, width, latest.Scene, null);
        reserved = (latest.Projection, width, FullDetails, plan);
        return plan;
    }

    /// <summary>The ids of a reserve, in its order, then those only the clock's frame holds.</summary>
    private static IEnumerable<string> InOrder(IEnumerable<string>? reserve, IEnumerable<string> current)
    {
        var order = reserve?.ToList() ?? [];
        var known = order.ToHashSet(StringComparer.Ordinal);
        return order.Concat(current.Where(known.Add));
    }

    private TimelinePlan Plan(TimelineProjection model, double width, ReplayScene scene, TimelinePlan? reserve)
    {
        var axisWidth = width - Left - Right;
        var span = (model.Through!.Value - model.From!.Value).TotalSeconds;
        double X(DateTimeOffset at) => Left + Math.Clamp((at - model.From.Value).TotalSeconds / span, 0, 1) * axisWidth;
        var y = AxisBand + LateRow;
        var axisBottom = y;
        var words = new List<WordsBand>();
        var wordsLanes = model.Lanes.Where(lane => lane.Kind == TimelineLaneKind.Words).ToArray();
        var wordsById = wordsLanes.ToDictionary(lane => lane.Id, StringComparer.Ordinal);
        foreach (var id in InOrder(reserve?.Words.Select(band => band.Lane.Id), wordsLanes.Select(lane => lane.Id)))
        {
            var labelTop = y + WordsTop;
            var markY = labelTop + WordsLabelHeight + WordsToMarks + WordsMarkRadius;
            var bottom = markY + WordsMarkRadius + WordsBottom;
            // A lane of a later moment keeps its room; nothing of it is drawn.
            if (wordsById.TryGetValue(id, out var lane)) words.Add(new(lane, y, labelTop, markY, bottom));
            y = bottom;
        }
        var rules = new List<RuleBand>();
        var ruleKeys = model.Rules.Select(item => item.Revision.Key).ToHashSet(StringComparer.Ordinal);
        foreach (var key in InOrder(reserve?.Rules.Select(band => band.Key), model.Rules.Select(item => item.Revision.Key)))
        {
            var bottom = y + RuleTop + RuleBar + RuleBottom;
            if (ruleKeys.Contains(key)) rules.Add(new(key, y, y + RuleTop, bottom));
            y = bottom;
        }
        var separator = y + 8;
        y = separator + 8;
        var sessions = new List<SessionBand>();
        var sessionLanes = model.Lanes.Where(item => item.Kind != TimelineLaneKind.Words).ToArray();
        var sessionsById = sessionLanes.ToDictionary(lane => lane.Id, StringComparer.Ordinal);
        var held = reserve?.Sessions.ToDictionary(band => band.Lane.Id, StringComparer.Ordinal);
        foreach (var id in InOrder(reserve?.Sessions.Select(band => band.Lane.Id), sessionLanes.Select(lane => lane.Id)))
        {
            var kept = held?.GetValueOrDefault(id);
            // A lane of a later moment keeps its room, its observed groups' included; nothing of it is drawn.
            if (!sessionsById.TryGetValue(id, out var lane))
            {
                y += kept!.Bottom - kept.Top + kept.Runs.Sum(run => run.Bottom - run.Top);
                continue;
            }
            var marks = model.Marks.Where(item => item.Lane == lane.Id).ToArray();
            var timed = marks.Where(mark => mark.At is not null).ToArray();
            var right = width - 4;
            var deliveries = timed.Where(mark => mark.Kind == TimelineMarkKind.Delivery).ToArray();
            var named = timed.Where(mark => mark.Kind is TimelineMarkKind.Artifact or TimelineMarkKind.Check).ToArray();
            // The clock's captions use the rows the whole record keeps; at least one where it has any.
            var above = PlaceCaptions(deliveries.OrderBy(mark => mark.At).ThenBy(mark => mark.Id, StringComparer.Ordinal).Select(mark => (mark, X(mark.At!.Value))),
                right, kept is null ? (int)CaptionRows : Math.Max(kept.Room.AboveRows, deliveries.Length > 0 ? 1 : 0), scene);
            var below = PlaceCaptions(named.OrderBy(mark => mark.Kind == TimelineMarkKind.Check ? 0 : 1).ThenBy(mark => mark.At).ThenBy(mark => mark.Id, StringComparer.Ordinal)
                .Select(mark => (mark, X(mark.At!.Value))), right, kept is null ? (int)CaptionRows : Math.Max(kept.Room.BelowRows, named.Length > 0 ? 1 : 0), scene);
            var xLimit = (lane.Ended ?? model.ObservedThrough) is { } limit ? X(limit) : double.PositiveInfinity;
            var xNow = model.ObservedThrough is { } through ? X(through) : xLimit;
            var beads = PlanBeads(marks.Where(mark => mark.Kind == TimelineMarkKind.ToolCall && mark.At is not null), X, xNow, xLimit);
            var room = new LaneRoom(above.Count == 0 ? 0 : above.Max(item => item.Row) + 1, above.Count == 0 ? 0 : above.Max(item => item.Plan.Bounds.Height),
                beads.Height, timed.Any(IsFact), below.Count == 0 ? 0 : below.Max(item => item.Row) + 1,
                below.Count == 0 ? 0 : below.Max(item => item.Plan.Bounds.Height),
                marks.Count(mark => mark.At is null && mark.Kind != TimelineMarkKind.ToolCall)).Max(kept?.Room);
            var barY = y + SessionTop + room.AboveRows * room.AbovePitch + (room.AboveRows > 0 ? CaptionGap : 0);
            var cursor = barY + BarHeight;
            var beadTop = cursor + 2;
            if (room.Beads > 0) cursor = beadTop + room.Beads + 2;
            var factsY = cursor + FactRadius;
            if (room.Facts) cursor = factsY + FactRadius;
            var belowTop = cursor + 2;
            if (room.BelowRows > 0) cursor = belowTop + room.BelowRows * room.BelowPitch;
            var unknownTop = cursor + 2;
            if (room.Unknown > 0) cursor = unknownTop + room.Unknown * UnknownRow;
            var bottom = Math.Max(cursor, barY + LeftColumn) + SessionBottom;
            var captions = above.Select(item => item.Plan with { Bounds = item.Plan.Bounds.WithY(barY - CaptionGap - (item.Row + 1) * room.AbovePitch) })
                .Concat(below.Select(item => item.Plan with { Bounds = item.Plan.Bounds.WithY(belowTop + item.Row * room.BelowPitch) })).ToArray();
            var runs = new List<RunBand>();
            var runTop = bottom;
            var groups = model.Runs.Groups.Where(group => group.RootSession == lane.SessionId).ToArray();
            var groupsById = groups.ToDictionary(group => group.Id, StringComparer.Ordinal);
            var keptRuns = kept?.Runs.ToDictionary(run => run.Group.Id, run => run.Bottom - run.Top, StringComparer.Ordinal);
            foreach (var groupId in InOrder(kept?.Runs.Select(run => run.Group.Id), groups.Select(group => group.Id)))
            {
                var group = groupsById.GetValueOrDefault(groupId);
                var height = Math.Max(keptRuns?.GetValueOrDefault(groupId) ?? 0, group is null ? 0 : TimelineView.RunHeight(group));
                if (group is not null) runs.Add(new(group, runTop, runTop + 10, runTop + height));
                runTop += height;
            }
            sessions.Add(new(lane, y, barY, beadTop, factsY, belowTop, unknownTop, bottom, beads, captions, runs, room));
            y = runTop;
        }
        return new(axisBottom, words, rules, separator, sessions, y + 12);
    }

    /// <summary>Checks and the facts of a session command sit on their own row under the bar and the calls.</summary>
    private static bool IsFact(TimelineMark mark) => mark.Kind == TimelineMarkKind.Check || mark.IsCommandFact;

    private sealed class PlacedCaption(TimelineMark mark, string words, double size, bool mono, bool whole, double x, double height)
    {
        internal TimelineMark Mark { get; } = mark;
        /// <summary>Its mark's words, as the mark names them.</summary>
        internal string Words { get; } = words;
        internal double Size { get; } = size;
        internal bool Mono { get; } = mono;
        /// <summary>A file's name: written whole or not at all.</summary>
        internal bool Whole { get; } = whole;
        internal double X { get; } = x;
        internal double Height { get; } = height;
        /// <summary>What it writes of its words: all of them, a shortened form, or none where it writes only its count.</summary>
        internal string Shown { get; set; } = words;
        internal double Left { get; set; }
        internal double Width { get; set; }
        internal int Row { get; set; }
        internal List<TimelineMark> Counted { get; } = [];
        internal CaptionPlan Plan => new(Mark, Shown, Size, Mono, new Rect(Left, 0, Width, Height), Counted.ToArray());
    }

    /// <summary>
    /// One band of captions, in order: each beside its mark, right of it first, in the row nearest the bar first, its words
    /// whole. Words equal to a neighbour's within a caption's width are counted on it ("Delivery +1"). A caption with no room
    /// in any row is counted on the nearest placed caption of its kind, or else of any kind; where none is placed, a small
    /// count is written beside its mark. A caption that counts others widens for its count, away from its mark; where its row
    /// has no room it moves to another row or side; words that may be shortened (never a file's name) are shortened there,
    /// keeping at least <see cref="ShortestCaption"/> characters; otherwise it and what it counts are counted on the nearest
    /// other caption. Nothing is dropped: each counted mark is named on its caption's hover and keeps its own hover and the
    /// Inspector. The rows are numbered from the bar outward.
    /// </summary>
    private IReadOnlyList<(CaptionPlan Plan, int Row)> PlaceCaptions(IEnumerable<(TimelineMark Mark, double X)> marks, double right, int rows, ReplayScene scene)
    {
        var placed = new List<PlacedCaption>();
        var room = right - Left;
        if (room < 24 || rows <= 0) return [];
        var homeless = new List<(IReadOnlyList<TimelineMark> Marks, double X)>();
        foreach (var (mark, x) in marks)
        {
            var (words, size, mono, maxWidth, whole) = CaptionText(mark, right, scene);
            var shown = whole ? CaptionWords(words, size, mono) <= room - 4 ? words : null : Shorten(words, size, mono, maxWidth);
            var caption = new PlacedCaption(mark, words, size, mono, whole, x, CaptionHeight(words, size, mono)) { Shown = shown ?? "" };
            var width = CaptionWidth(caption.Shown, 0, size, mono);
            if (shown is not null && placed.FirstOrDefault(other => other.Mark.Kind == mark.Kind && other.Words == words && Math.Abs(other.X - x) <= width) is { } twin)
            {
                twin.Counted.Add(mark);
                continue;
            }
            if (shown is not null && Fit(caption, width)) placed.Add(caption);
            else Fold([mark], x, mark.Kind);
        }
        // Each fold removes a caption, and a count of its own is written only where none is placed: this ends.
        while (true)
        {
            if (homeless.Count > 0)
            {
                var (orphans, x) = homeless[0];
                homeless.RemoveAt(0);
                if (placed.Count > 0) { Fold(orphans, x, orphans[0].Kind); continue; }
                var first = orphans[0];
                var (words, size, mono, _, whole) = CaptionText(first, right, scene);
                var count = new PlacedCaption(first, words, size, mono, whole, x, CaptionHeight(words, size, mono)) { Shown = "" };
                count.Counted.AddRange(orphans);
                // No caption is placed in this band, so its first row has room for the count beside the mark.
                var countWidth = CaptionWidth("", count.Counted.Count, size, mono);
                if (!Fit(count, countWidth)) (count.Row, count.Left, count.Width) = (0, Math.Clamp(x + CaptionGap, Left, Math.Max(Left, right - countWidth)), countWidth);
                placed.Add(count);
                continue;
            }
            var narrow = placed.OrderBy(item => item.Row).ThenBy(item => item.Left).FirstOrDefault(item => item.Width < Needed(item) - 0.5);
            if (narrow is null) break;
            var needed = Needed(narrow);
            if (Widen(narrow, needed) || Fit(narrow, needed) || ShortenInPlace(narrow)) continue;
            placed.Remove(narrow);
            Fold(narrow.Shown.Length > 0 ? [narrow.Mark, .. narrow.Counted] : narrow.Counted.ToArray(), narrow.X, narrow.Mark.Kind);
        }
        return placed.Select(item => (item.Plan, item.Row)).ToArray();

        double Needed(PlacedCaption caption) => CaptionWidth(caption.Shown, caption.Counted.Count, caption.Size, caption.Mono);

        bool Collides(PlacedCaption caption, int row, double left, double width) => placed.Any(other => other != caption && other.Row == row &&
            other.Left - CaptionSpacing < left + width && left < other.Left + other.Width + CaptionSpacing);

        // Beside its mark, right of it first, in the row nearest the bar first.
        bool Fit(PlacedCaption caption, double width)
        {
            if (width > room) return false;
            for (var row = 0; row < rows; row++)
                foreach (var start in new[] { caption.X + CaptionGap, caption.X - width - CaptionGap })
                {
                    var left = Math.Clamp(start, Left, right - width);
                    if (caption.X < left - CaptionReach || caption.X > left + width + CaptionReach || Collides(caption, row, left, width)) continue;
                    (caption.Row, caption.Left, caption.Width) = (row, left, width);
                    return true;
                }
            return false;
        }

        // How wide a caption can grow where it is, away from its mark, before its row's neighbours or the edge.
        (double Left, double Width) Widest(PlacedCaption caption)
        {
            var others = placed.Where(other => other != caption && other.Row == caption.Row).ToArray();
            if (caption.Left >= caption.X - 0.5)
            {
                var limit = others.Where(other => other.Left >= caption.Left).Select(other => other.Left - CaptionSpacing).DefaultIfEmpty(right).Min();
                return (caption.Left, Math.Max(caption.Width, Math.Min(right, limit) - caption.Left));
            }
            var end = caption.Left + caption.Width;
            var floor = others.Where(other => other.Left + other.Width <= end).Select(other => other.Left + other.Width + CaptionSpacing).DefaultIfEmpty(Left).Max();
            var from = Math.Min(caption.Left, Math.Max(Left, floor));
            return (from, end - from);
        }

        // A caption right of its mark keeps its left edge; one left of its mark keeps its right edge, by the mark.
        bool Widen(PlacedCaption caption, double width)
        {
            if (Widest(caption).Width < width - 0.5) return false;
            if (caption.Left < caption.X - 0.5) caption.Left += caption.Width - width;
            caption.Width = width;
            return true;
        }

        // Words that may be shortened keep at least ShortestCaption characters before the count; a file's name never shortens.
        bool ShortenInPlace(PlacedCaption caption)
        {
            if (caption.Whole || caption.Shown.Length == 0) return false;
            var (_, widest) = Widest(caption);
            var shorter = Shorten(caption.Words, caption.Size, caption.Mono, widest - CaptionWidth("", caption.Counted.Count, caption.Size, caption.Mono) - 4);
            if (shorter is null) return false;
            caption.Shown = shorter;
            return Widen(caption, Needed(caption));
        }

        void Fold(IReadOnlyList<TimelineMark> folded, double x, TimelineMarkKind kind)
        {
            var nearest = placed.Where(other => other.Mark.Kind == kind).MinBy(other => Math.Abs(other.X - x)) ?? placed.MinBy(other => Math.Abs(other.X - x));
            if (nearest is not null) nearest.Counted.AddRange(folded);
            else homeless.Add((folded, x));
        }
    }

    /// <summary>A caption's words, size and font, the widest it writes them, and whether they are a file's name (written whole or not at all).</summary>
    private (string Label, double Size, bool Mono, double MaxWidth, bool Whole) CaptionText(TimelineMark mark, double right, ReplayScene scene)
    {
        var delivery = mark.Kind == TimelineMarkKind.Delivery;
        var check = mark.Kind == TimelineMarkKind.Check;
        var label = check ? mark.Label : FullDetails ? delivery ? mark.Id : mark.Label
            : ReplayLabels.Item(scene, mark.Id, controller.Document.RecordingContext is not null);
        return (label, check ? 10 : 9, !check, Math.Min(check ? 110 : 160, right - Left - 4), mark.Kind == TimelineMarkKind.Artifact && !FullDetails);
    }

    private static double CaptionWords(string text, double size, bool mono) =>
        text.Length == 0 ? 0 : Math.Ceiling(FormatText(text, Night.Muted, size, 100_000, mono).Width);

    /// <summary>A caption's width: its words, then its count after a gap, with 2 px each side.</summary>
    private static double CaptionWidth(string shown, int count, double size, bool mono) => 4 + CaptionWords(shown, size, mono) +
        (count == 0 ? 0 : (shown.Length > 0 ? 4 : 0) + CaptionWords(CountText(count), size, mono));

    private static double CaptionHeight(string words, double size, bool mono) =>
        Math.Ceiling(FormatText(words.Length > 0 ? words : "+1", Night.Muted, size, 100_000, mono).Height) + 2;

    /// <summary>Words that fit a width: whole, or shortened with an ellipsis keeping at least <see cref="ShortestCaption"/> characters; null where they cannot.</summary>
    private static string? Shorten(string words, double size, bool mono, double width)
    {
        if (CaptionWords(words, size, mono) <= width) return words;
        var (low, high) = (0, words.Length - 1);
        while (low < high)
        {
            var middle = (low + high + 1) / 2;
            if (CaptionWords(words[..middle] + "…", size, mono) <= width) low = middle;
            else high = middle - 1;
        }
        if (low > 0 && char.IsHighSurrogate(words[low - 1])) low--;
        return low >= ShortestCaption ? words[..low] + "…" : null;
    }

    private static string CountText(int count) => "+" + count.ToString(CultureInfo.InvariantCulture);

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
