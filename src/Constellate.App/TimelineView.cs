using System.Globalization;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Constellate.Contracts;

namespace Constellate.App;

public sealed class TimelineView : Grid
{
    private readonly ReplayController controller;
    private readonly TextBlock summary = new() { Foreground = Night.Secondary, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock timing = new() { Foreground = Night.Muted, FontSize = 11, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock legend = new() { Foreground = Night.Secondary, FontSize = 11, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock runLegend = new() { Text = "Bracket: ROOT observation scope · solid: response stop latest · dashed: stop not reported · task outcomes not reported", Foreground = Night.Muted, FontSize = 10, TextWrapping = TextWrapping.Wrap, IsVisible = false };
    private readonly TimelineCanvas canvas;
    private readonly Button deliveries = new() { Name = "TimelineDeliveriesButton", Content = "All deliveries", FontSize = 11 };
    internal bool FullDetails { get => canvas.FullDetails; set => canvas.FullDetails = value; }
    internal bool ReducedMotion { get => canvas.ReducedMotion; set => canvas.ReducedMotion = value; }
    internal IReadOnlyList<string> VisibleNodeIds => canvas.VisibleNodeIds;
    public bool ReplacedDeliveriesOnly { get; private set; }
    public TimelineProjection Projection => TimelineProjection.Create(controller.Document, controller.Scene, ReplacedDeliveriesOnly, controller.HarnessFilter,
        controller.ToolCalls);

    public TimelineView(ReplayController controller, Action? revealInspector = null)
    {
        this.controller = controller;
        RowDefinitions = new RowDefinitions("Auto,*,Auto");
        Margin = new Thickness(24,0,24,8);
        var controls = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), ColumnSpacing = 10, Margin = new Thickness(0,0,0,8) };
        controls.Children.Add(summary);
        var filter = new CheckBox { Name = "ReplacedDeliveriesFilter", Content = "Only replaced deliveries", FontSize = 12 };
        filter.IsCheckedChanged += (_, _) => { ReplacedDeliveriesOnly = filter.IsChecked == true; Refresh(); };
        Grid.SetColumn(filter, 1); controls.Children.Add(filter); Children.Add(controls);
        deliveries.Click += (_, _) => controller.Select(null, InspectorTab.Inspector);
        Grid.SetColumn(deliveries, 2); controls.Children.Add(deliveries);
        canvas = new TimelineCanvas(controller, () => Projection, revealInspector)
        { Name = "TimelineCanvas", MinHeight = 470, Focusable = true, FocusAdorner = null };
        Avalonia.Automation.AutomationProperties.SetName(canvas, "Timeline observations");
        Avalonia.Automation.AutomationProperties.SetHelpText(canvas, "Use Up and Down to choose an observation. Enter opens its details.");
        var scroll = new ScrollViewer { Content = canvas, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
        Grid.SetRow(scroll, 1); Children.Add(scroll);
        var footer = new StackPanel { Spacing = 6, Margin = new Thickness(0,8,0,0) };
        footer.Children.Add(legend);
        footer.Children.Add(timing);
        footer.Children.Add(runLegend);
        Grid.SetRow(footer, 2); Children.Add(footer);
    }

    public void Refresh()
    {
        var model = Projection;
        canvas.PresentObservations(model, controller.View == ReplayView.Timeline, ReplacedDeliveriesOnly);
        var hasTargets = model.From is not null && (model.Rules.Any(rule => rule.Revision.At is not null) ||
            model.Lanes.Any(lane => lane.SessionId is not null || model.Marks.Any(mark =>
                mark.Lane == lane.Id && (lane.Kind != TimelineLaneKind.Words || mark.At is not null))));
        if (!hasTargets && canvas.IsFocused && deliveries.IsEffectivelyVisible) deliveries.Focus(NavigationMethod.Tab);
        canvas.Focusable = hasTargets;
        var sessions = controller.Scene.Sessions.Values.Count(session => controller.HarnessFilter is null || session.Harness == controller.HarnessFilter);
        var scope = controller.HarnessFilter is { } filter ? " · " + HarnessPresentation.Name(filter) : "";
        var packets = model.Marks.Count(mark => mark.Kind == TimelineMarkKind.Delivery);
        summary.Text = $"{sessions} {(sessions == 1 ? "session" : "sessions")} · {packets} recorded {(packets == 1 ? "delivery" : "deliveries")}{scope} · UTC";
        deliveries.Content = controller.HarnessFilter is null ? "All deliveries" : "Harness deliveries";
        legend.Text = "▭ task request   " +
            (model.Marks.Any(mark => mark.Kind == TimelineMarkKind.TaskFinished) ? "▣ task finished   " : "") +
            (model.Marks.Any(mark => mark.Kind == TimelineMarkKind.SessionEndRequest) ? "◈ end requested   " : "") +
            (model.Marks.Any(mark => mark.Kind == TimelineMarkKind.SessionCommand) ? "◆ session command   " : "") +
            (model.Marks.Any(mark => mark.Kind == TimelineMarkKind.TaskArchived) ? "A task archived   " : "") +
            (model.Marks.Any(mark => mark.Kind == TimelineMarkKind.TaskRestored) ? "R task restored   " : "") +
            // A diamond is a rule change: here, a proposal, drawn dashed. A delivery has its own mark.
            "▽ delivery   ○ file observation   □ check   ◎ " + (controller.Document.RecordingContext is null ? "your sentence" : "recorded sentence") +
            "   ● other captured words   ◇ proposal (dashed)" +
            (model.Marks.Any(mark => mark.Kind == TimelineMarkKind.ToolCall)
                ? "   ▬ tool call, to its return · hollow while open · dashed: return not reported · bracket: a burst, with its count" : "");
        timing.Text = model.TimingNote;
        runLegend.IsVisible = model.Runs.Groups.Count > 0;
        canvas.Height = Math.Max(470, 170 + model.Rules.Select(rule => rule.Revision.Key).Distinct().Count() * 45
            + Math.Max(0, model.Lanes.Count(lane => lane.Kind == TimelineLaneKind.Words) - 1) * 45
            + model.Lanes.Count(lane => lane.Kind != TimelineLaneKind.Words) * 80
            + model.Runs.Groups.Sum(RunHeight));
        canvas.InvalidateVisual();
    }

    internal static double RunHeight(ObservedGroupNode group) => 65 + (group.Folded ? 24 : Math.Max(1, group.Members.Count) * 18);
}

public sealed partial class TimelineCanvas(ReplayController controller, Func<TimelineProjection> projection, Action? revealInspector = null) : Control
{
    private readonly record struct HitTarget(Rect Bounds, string Id, ReplaySelectionKind Kind, bool IsMarker = false,
        string? Observation = null, string? Description = null, SceneKind? ObservationKind = null)
    {
        internal (string Id, ReplaySelectionKind Kind, SceneKind? ObservationKind) Identity => (Observation ?? Id, Kind, ObservationKind);
    }
    private readonly List<HitTarget> targets = [];
    private readonly List<HitTarget> captions = [];
    private readonly List<(string Id, ToolCallState? State, Rect Bounds)> toolBeads = [];
    private readonly List<(IReadOnlyList<string> Calls, Rect Bounds, string Label)> toolBursts = [];
    private readonly List<(string Id, Rect Bounds, int Earlier, string Text, int Shown)> wordLabels = [];
    private Func<DateTimeOffset, double>? axis;
    /// <summary>The words labels painted in the last frame: the words each one shows, where, how many earlier words it counts,
    /// and how many characters of its own words fit after the count (the rest is cut, with an ellipsis).</summary>
    internal IReadOnlyList<(string Id, Rect Bounds, int Earlier, string Text, int Shown)> WordLabels => wordLabels;
    /// <summary>The tool-call beads painted in the last frame, with their state and where each was drawn.</summary>
    internal IReadOnlyList<(string Id, ToolCallState? State, Rect Bounds)> ToolBeads => toolBeads;
    /// <summary>The bursts painted in the last frame as one bracket each: the calls it holds, its span and its count.</summary>
    internal IReadOnlyList<(IReadOnlyList<string> Calls, Rect Bounds, string Label)> ToolBursts => toolBursts;
    /// <summary>Where a time sat on the axis of the last frame.</summary>
    internal double? AxisX(DateTimeOffset at) => axis?.Invoke(at);
    private const double Left = 155, Right = 20;
    private bool fullDetails;
    internal bool FullDetails
    {
        get => fullDetails;
        set
        {
            if (fullDetails == value) return;
            fullDetails = value;
            captions.Clear();
            ClearHover();
        }
    }
    private string? hovered;
    private (string Id, ReplaySelectionKind Kind, SceneKind? ObservationKind)? keyboardTarget;
    public IReadOnlyList<string> VisibleNodeIds => targets.Select(item => item.Id).Distinct(StringComparer.Ordinal).ToArray();
    public Point? PositionOf(string id) => targets.Where(item => item.Id == id).Select(item => (Point?)item.Bounds.Center).FirstOrDefault();
    internal Rect? CaptionBounds(string id) => captions.Where(item => item.Id == id).Select(item => (Rect?)item.Bounds).FirstOrDefault();

    protected override AutomationPeer OnCreateAutomationPeer() => new ControlAutomationPeer(this);

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        context.FillRectangle(Night.Ground, new Rect(Bounds.Size));
        targets.Clear();
        captions.Clear();
        toolBeads.Clear();
        toolBursts.Clear();
        wordLabels.Clear();
        axis = null;
        BeginObservationPaint();
        var model = projection();
        if (model.From is null || model.Through is null || Bounds.Width <= Left + Right)
        { Text(context, "No applied observations at this clock position.", 10, 30, Night.Muted); return; }
        var axisWidth = Bounds.Width - Left - Right;
        double X(DateTimeOffset at) => Left + Math.Clamp((at - model.From.Value).TotalSeconds / (model.Through.Value - model.From.Value).TotalSeconds, 0, 1) * axisWidth;
        axis = X;
        var ruleKeys = model.Rules.Select(item => item.Revision.Key).Distinct(StringComparer.Ordinal).ToArray();
        var wordsLanes = model.Lanes.Where(lane => lane.Kind == TimelineLaneKind.Words).ToArray();
        var ruleTop = 115 + Math.Max(0, wordsLanes.Length - 1) * 45;
        var sessionTop = ruleTop + ruleKeys.Length * 45 + 38;
        var totalSeconds = (model.Through.Value - model.From.Value).TotalSeconds;
        var tick = model.AxisTickSeconds;
        var step = totalSeconds <= 6 * tick ? tick : Math.Ceiling(totalSeconds / 6 / tick) * tick;
        for (double second = 0; second <= totalSeconds; second += step)
        {
            var at = model.From.Value.AddSeconds(second);
            var x = X(at);
            context.DrawLine(new Pen(Night.Line, 1, new DashStyle([3,5], 0)), new(x, 30), new(x, Bounds.Height - 12));
            Text(context, tick < 60 ? ReplayTime.Format(at, seconds: true) : ReplayTime.Short(at), x - 18, 6, Night.Muted, 10);
        }
        for (var index = 0; index < wordsLanes.Length; index++)
        {
            var lane = wordsLanes[index];
            var y = 73 + index * 45;
            var isUser = lane.Author == "you";
            using (context.PushOpacity(AppearanceOf(LaneKey(lane))))
                Text(context, lane.Label, 4, y - 7, isUser ? Night.Text : Night.Secondary, 12, Left - 12);
            DrawDepartures(context, lane.Id);
            foreach (var mark in model.Marks.Where(item => item.Lane == lane.Id && item.At is not null))
            {
                var x = X(mark.At!.Value);
                var appearance = AppearanceOf(mark);
                InteractionVisuals.ArrivalGlow(context, new(x, y), 9, appearance);
                using var arrival = context.PushOpacity(appearance);
                if (mark.Kind != TimelineMarkKind.Words)
                {
                    var brush = mark.Kind switch
                    {
                        TimelineMarkKind.SessionEndRequest => Night.Amber,
                        _ => Night.Text
                    };
                    var glyph = new ObservationGlyph(mark, new(x, y), brush);
                    paintedObservations[ObservationKey(mark)] = glyph;
                    DrawObservation(context, glyph);
                    if (controller.LedgerSelection == mark.Id || hovered == mark.Id)
                        InteractionVisuals.Outline(context, new Rect(x - 11, y - 9, 22, 18), controller.LedgerSelection == mark.Id);
                    Target(x, y, mark.Id);
                    continue;
                }
                var word = new ObservationGlyph(mark, new(x, y), isUser ? Night.Text : Night.Secondary, isUser);
                paintedObservations[ObservationKey(mark)] = word;
                DrawObservation(context, word);
                Target(x, y, mark.Id, ReplaySelectionKind.RecordedTurn);
            }
            WordsLabels(context, model.Marks.Where(item => item.Lane == lane.Id && item.Kind == TimelineMarkKind.Words && item.At is not null)
                .Select(item => (item, X(item.At!.Value))).ToArray(), y - 27, Bounds.Width - Right);
        }
        for (var index = 0; index < ruleKeys.Length; index++)
        {
            var key = ruleKeys[index];
            var y = ruleTop + index * 45;
            using (context.PushOpacity(AppearanceOf(RuleLaneKey(key))))
                Text(context, FullDetails ? key : ReplayLabels.Rule(key), 4, y - 3, Night.Secondary, 10, Left - 10, true);
            foreach (var span in model.Rules.Where(item => item.Revision.Key == key))
            {
                var rule = span.Revision;
                var appearance = AppearanceOf(RuleKey(rule));
                if (rule.At is null)
                {
                    using var missingTime = context.PushOpacity(appearance);
                    Text(context, (FullDetails ? rule.Id : ReplayLabels.Rule(rule.Key)) + " · time not reported", Left, y, Night.Muted, 10);
                    continue;
                }
                var x = X(rule.At.Value);
                InteractionVisuals.ArrivalGlow(context, new(x + 5, y + 11), 8, appearance);
                using var arrival = context.PushOpacity(appearance);
                var end = X(span.ReplacedAt ?? model.ObservedThrough ?? rule.At.Value);
                var brush = rule.State == "superseded" ? Night.Muted : Night.Text;
                var dash = rule.Basis == "agent-inferred" ? new DashStyle([4,3], 0) : null;
                var rect = new Rect(x, y, Math.Max(8, end - x), 23);
                context.DrawRectangle(null, new Pen(brush, 1.5, dash), rect, 5, 5);
                if (rect.Width > 100) Text(context, (FullDetails ? rule.Id : ReplayLabels.Rule(rule.Key)) + " · " + MemoryProjection.Basis(rule, controller.Document.RecordingContext is not null), x + 7, y + 4, brush, 10, rect.Width - 12, true);
                targets.Add(new(new Rect(x, y - 3, Math.Max(15, rect.Width), 29), rule.Id, ReplaySelectionKind.LedgerItem));
            }
        }
        context.DrawLine(new Pen(Night.Line, 1), new(0, sessionTop - 21), new(Bounds.Width, sessionTop - 21));
        var sessions = model.Lanes.Where(item => item.Kind != TimelineLaneKind.Words).ToArray();
        double laneY = sessionTop;
        for (var index = 0; index < sessions.Length; index++)
        {
            var lane = sessions[index];
            var y = laneY;
            using (context.PushOpacity(AppearanceOf(LaneKey(lane))))
            {
                Text(context, FullDetails ? lane.Label : lane.Role ?? "Role not reported", 4, y - 4, Night.Text, 13, Left - 12);
                Text(context, FullDetails ? lane.Role ?? "role not reported" : lane.SessionId is { } known && controller.Scene.Sessions.TryGetValue(known, out var observed)
                    ? HarnessPresentation.Name(observed.Harness) : "Harness not reported", 4, y + 16, Night.Muted, 10, Left - 12);
                if (lane.SessionId is { } sourceSession) targets.Add(new(new Rect(0, y - 8, Left - 10, 47), sourceSession, ReplaySelectionKind.LedgerItem,
                    ObservationKind: SceneKind.SessionStarted));
                if (lane.Started is { } started)
                {
                    var identity = lane.SessionId is { } id && controller.Scene.Sessions.TryGetValue(id, out var session)
                        ? HarnessPresentation.Brush(session.Harness) : Night.Muted;
                    var x = X(started);
                    var end = X(lane.Ended ?? model.ObservedThrough ?? started);
                    if (lane.Ended is not null)
                        context.DrawRectangle(Night.Panel, new Pen(identity, 1.5), new Rect(x, y, Math.Max(7, end - x), 21), 4, 4);
                    else
                        context.DrawLine(new Pen(identity, 1.5, new DashStyle([4,4], 0)), new(x, y + 10), new(Math.Max(x + 7, end), y + 10));
                    if (lane.Ended is null) Text(context, "end not reported", 4, y + 34, Night.Muted, 9, Left - 12);
                }
            }
            var laneMarks = model.Marks.Where(item => item.Lane == lane.Id).ToArray();
            var laneIdentity = lane.SessionId is { } laneSession && controller.Scene.Sessions.TryGetValue(laneSession, out var laneNode)
                ? HarnessPresentation.Brush(laneNode.Harness) : Night.Muted;
            var groups = model.Runs.Groups.Where(group => group.RootSession == lane.SessionId).ToArray();
            var lowerRowAvailable = groups.Length == 0 && laneMarks.All(mark => mark.At is not null);
            DrawDepartures(context, lane.Id);
            ToolCallBeads(context, laneMarks.Where(mark => mark.Kind == TimelineMarkKind.ToolCall && mark.At is not null), X, y, laneIdentity,
                model.ObservedThrough, lane.Ended);
            foreach (var mark in laneMarks)
            {
                if (mark.Kind == TimelineMarkKind.ToolCall) continue;
                if (mark.At is null)
                {
                    using var arrival = context.PushOpacity(AppearanceOf(mark));
                    var unknownText = FormatText("◇ " + mark.Label, Night.Amber, 10, Math.Min(axisWidth, 300), false);
                    unknownText.MaxLineCount = 1;
                    context.DrawText(unknownText, new(Left, y + 48));
                    targets.Add(new(new Rect(Left, y + 43, Math.Min(axisWidth, 300), 22), mark.Id, ReplaySelectionKind.LedgerItem,
                        ObservationKind: ConversationObservation(mark.Kind)));
                    continue;
                }
                var x = X(mark.At.Value);
                var markerY = y + (mark.Kind == TimelineMarkKind.Check || mark.IsCommandFact ? 34 : 10);
                var replaced = mark.Kind == TimelineMarkKind.Delivery && mark.Revisions.Any(id => controller.Scene.Rules.GetValueOrDefault(id)?.State == "superseded");
                var brush = mark.Kind is TimelineMarkKind.Proposal or TimelineMarkKind.SessionCommand || replaced ? Night.Amber
                    : mark.Passed is { } passed ? passed ? Night.Green : Night.Red : Night.Text;
                var glyph = new ObservationGlyph(mark, new(x, markerY), brush);
                paintedObservations[ObservationKey(mark)] = glyph;
                var appearance = AppearanceOf(mark);
                InteractionVisuals.ArrivalGlow(context, glyph.Position, 9, appearance);
                using (context.PushOpacity(appearance)) DrawObservation(context, glyph);
                if (mark.Kind == TimelineMarkKind.SessionCommand ? hovered == mark.ObservationSource
                    : controller.LedgerSelection == mark.Id || hovered == mark.Id)
                    InteractionVisuals.Outline(context, new Rect(x - 10, markerY - 10, 20, 20), controller.LedgerSelection == mark.Id);
                if (mark.Kind == TimelineMarkKind.SessionCommand)
                    targets.Add(new(new Rect(x - 10, markerY - 10, 20, 20), mark.Id, ReplaySelectionKind.LedgerItem,
                        IsMarker: true, Observation: mark.ObservationSource, Description: mark.Label));
                else Target(x, markerY, mark.Id, observation: ConversationObservation(mark.Kind));
            }
            foreach (var mark in laneMarks.Where(item => item.At is not null).OrderBy(item => item.Kind == TimelineMarkKind.Check ? 0 : 1)
                .ThenBy(item => item.At).ThenBy(item => item.Id, StringComparer.Ordinal))
            {
                if (mark.Kind == TimelineMarkKind.Delivery || (lowerRowAvailable && mark.Kind is TimelineMarkKind.Artifact or TimelineMarkKind.Check))
                    Caption(context, mark, X(mark.At!.Value), y);
            }
            laneY += 80;
            foreach (var group in groups)
            {
                RunBracket(context, group, laneY - 15, X, model.ObservedThrough);
                laneY += TimelineView.RunHeight(group);
            }
        }
        if (model.Clock is { } clock)
        {
            var x = X(clock);
            context.DrawLine(new Pen(Night.Strong, 1.5), new(x, 30), new(x, Bounds.Height - 8));
            if (clock != model.ObservedThrough) Text(context, "late observation", Math.Min(x + 4, Bounds.Width - 105), 31, Night.Muted, 10, 105);
        }
        if (IsFocused && FocusTarget() is { } focused)
        {
            var armed = focused.Identity;
            if (keyboardTarget != armed)
            {
                keyboardTarget = armed;
                Dispatcher.UIThread.Post(ShowFocusTarget, DispatcherPriority.Loaded);
            }
            InteractionVisuals.Outline(context, focused.Bounds.Inflate(2), selected: true);
        }
    }

    private void RunBracket(DrawingContext context, ObservedGroupNode group, double y, Func<DateTimeOffset, double> xAt, DateTimeOffset? observedThrough)
    {
        using var groupFade = context.PushOpacity(AppearanceOf(RunKey(group.Id)));
        var identity = HarnessPresentation.Brush(group.Harness);
        var x = xAt(group.Attached); var end = xAt(group.Closed ?? observedThrough ?? group.Attached);
        context.DrawLine(new Pen(identity, 1), new(x, y - 10), new(x, y));
        context.DrawLine(new Pen(identity, 1), new(x, y), new(Math.Max(x + 8, end), y));
        if (group.Closed is not null) context.DrawLine(new Pen(identity, 1), new(end, y - 10), new(end, y));
        Text(context, "ROOT observation group · " + (group.Closed is null ? "open" : "closed") + " · " + group.Members.Count + " observed", Left, y + 8, Night.Secondary, 10, Bounds.Width - Left - Right);
        targets.Add(new(new Rect(Left, y - 10, Bounds.Width - Left - Right, 36), group.Id, ReplaySelectionKind.ObservedRun));
        Text(context, "Phase not reported · latest response observations", Left, y + 25, Night.Muted, 9, Bounds.Width - Left - Right);
        if (group.Folded || group.Members.Count == 0)
        {
            Text(context, group.Folded ? group.Counts + " · folded" : "No child starts observed.", Left + 10, y + 46, Night.Secondary, 10, Bounds.Width - Left - Right - 10);
            return;
        }
        for (var i = 0; i < group.Members.Count; i++)
        {
            var member = group.Members[i]; var row = y + 48 + i * 18;
            using var memberFade = context.PushOpacity(AppearanceOf(MemberKey(group.Id, member.Id)));
            var start = xAt(member.LastStarted);
            var stop = xAt(member.LatestIsStart ? group.Closed ?? observedThrough ?? member.LastStarted : member.LastStopped!.Value);
            var pen = new Pen(identity, 2, member.LatestIsStart ? new DashStyle([3,3], 0) : null);
            if (stop >= start) context.DrawLine(pen, new(start, row), new(Math.Max(start + 5, stop), row));
            else context.DrawEllipse(null, new Pen(identity, 1), new(start, row), 3, 3); // Late stop time is a separate fact, not a negative response duration.
            context.DrawEllipse(member.LatestIsStart ? Night.Ground : identity, new Pen(identity, 1), new(stop, row), 3, 3);
            Text(context, member.Role ?? "type not reported", 12, row - 5, Night.Secondary, 9, Left - 24);
            targets.Add(new(new Rect(10, row - 7, Bounds.Width - Right - 10, 16), member.Id, ReplaySelectionKind.ObservedMember));
            if (controller.SelectionKind == ReplaySelectionKind.ObservedMember && controller.Selection == member.Id)
                context.DrawRectangle(null, new Pen(Night.Text, 1), new Rect(Left - 5, row - 6, Bounds.Width - Left - Right + 5, 13), 2, 2);
        }
    }

    private const double WordsLabelMax = 300, WordsLabelMin = 60, WordsLabelGap = 12, WordsLabelReach = 8;
    /// <summary>The characters of its own words a label that counts earlier words keeps readable, before an earlier label gets room.</summary>
    private const int WordsReadable = 24;

    private sealed class WordsLabel(TimelineMark newest, double from, double to, bool endsAtMark, double reach)
    {
        internal TimelineMark Newest { get; } = newest;
        internal double From { get; set; } = from;
        internal double To { get; set; } = to;
        internal bool EndsAtMark { get; } = endsAtMark;
        /// <summary>How far right a label that starts at its mark may widen: the room it was placed in.</summary>
        internal double Reach { get; } = reach;
        internal int Earlier { get; set; }
    }

    /// <summary>
    /// The labels of one words lane, laid out so that no two overlap (the 6 December rehearsal drew words seconds apart over
    /// each other). From the newest words back: a label shows the first line of its words; it ends over its mark where they fit
    /// there, or else takes the side of the mark with more room, and keeps clear of the newer label on its right. Words whose
    /// mark lies under a newer label, or that have no room left for a readable label, are not written over it: the newer label
    /// beside them counts them ("2 earlier · ..."). A newer label has room first: it widens for its count and keeps its first
    /// words readable, and an earlier label beside it shortens, or joins the count when no readable room is left. Each mark
    /// stays at its recorded time; the words of a counted mark are read on hover, the peek, or in the Inspector.
    /// </summary>
    private void WordsLabels(DrawingContext context, IReadOnlyList<(TimelineMark Mark, double X)> marks, double top, double right)
    {
        var ordered = marks.OrderByDescending(item => item.Mark.At).ThenByDescending(item => item.Mark.Id, StringComparer.Ordinal).ToArray();
        var placed = new List<WordsLabel>();
        var limit = right;
        for (var index = 0; index < ordered.Length; index++)
        {
            var (mark, x) = ordered[index];
            var natural = Natural(mark, 0);
            var needed = Math.Min(natural, WordsLabelMin);
            var to = Math.Min(x + WordsLabelReach, limit);
            WordsLabel? label = null;
            if (placed.Count == 0 || to >= x - WordsLabelReach)
            {
                // A label ends over its mark where its words fit there; otherwise it takes the side of the mark with more room.
                var (endFrom, startFrom) = (Math.Max(Left, to - natural), Math.Max(Left, x - WordsLabelReach));
                var startTo = Math.Min(limit, startFrom + natural);
                var (ending, starting) = (to - endFrom, startTo - startFrom);
                var endsAtMark = ending >= natural - 0.5 || ending >= starting;
                var room = endsAtMark ? ending : starting;
                if (room >= needed || placed.Count == 0 && room > 0)
                    label = endsAtMark ? new(mark, endFrom, to, endsAtMark: true, to) : new(mark, startFrom, startTo, endsAtMark: false, limit);
            }
            if (label is not null)
            {
                placed.Add(label);
                limit = label.From - WordsLabelGap;
                continue;
            }
            if (placed.Count == 0) continue;
            var newer = placed[^1];
            newer.Earlier++;
            // A label widens for its count, never narrower than it was: one that ends over its mark to the left, one that starts
            // at its mark to the right, within the room it was placed in. Its count and its first words stay readable; beyond
            // that it does not widen over the next earlier mark, which may still have room for a label of its own.
            var wanted = Natural(newer.Newest, newer.Earlier);
            if (newer.EndsAtMark)
            {
                var readable = Math.Max(Left, newer.To - Readable(newer.Newest, newer.Earlier));
                var floor = index + 1 < ordered.Length ? Math.Max(Left, ordered[index + 1].X + WordsLabelReach + WordsLabelGap) : Left;
                newer.From = Math.Min(newer.From, Math.Max(Math.Min(floor, readable), newer.To - wanted));
            }
            else newer.To = Math.Max(newer.To, Math.Min(newer.Reach, newer.From + wanted));
            limit = newer.From - WordsLabelGap;
        }
        foreach (var label in placed)
        {
            var text = WordsText(label.Newest, label.Earlier);
            var width = label.To - label.From;
            var format = FormatText(text, Night.Secondary, 11, width, mono: false);
            if (label.Earlier > 0) format.SetForegroundBrush(Night.Muted, 0, CountPrefix(label.Earlier).Length);
            var left = label.EndsAtMark ? label.To - format.Width : label.From;
            using (context.PushOpacity(AppearanceOf(label.Newest))) context.DrawText(format, new(left, top));
            wordLabels.Add((label.Newest.Id, new Rect(left, top, format.Width, format.Height), label.Earlier, text, Shown(label.Newest, label.Earlier, width)));
        }
    }

    private static string CountPrefix(int earlier) => earlier.ToString(CultureInfo.InvariantCulture) + " earlier · ";
    private static string WordsText(TimelineMark mark, int earlier) => (earlier > 0 ? CountPrefix(earlier) : "") + FirstLine(mark.Label);
    private static double Natural(TimelineMark mark, int earlier) =>
        Math.Ceiling(FormatText(WordsText(mark, earlier), Night.Secondary, 11, WordsLabelMax, mono: false).Width);
    /// <summary>The width of the count and the first readable words, cut with an ellipsis when the words are longer.</summary>
    private static double Readable(TimelineMark mark, int earlier)
    {
        var words = FirstLine(mark.Label);
        return words.Length <= WordsReadable ? Natural(mark, earlier) : Measure((earlier > 0 ? CountPrefix(earlier) : "") + words[..WordsReadable] + "…");
    }
    /// <summary>How many characters of its words a label of this width shows after its count.</summary>
    private static int Shown(TimelineMark mark, int earlier, double width)
    {
        var (prefix, words) = (earlier > 0 ? CountPrefix(earlier) : "", FirstLine(mark.Label));
        if (Measure(prefix + words) <= width) return words.Length;
        var (low, high) = (0, words.Length);
        while (low < high)
        {
            var middle = (low + high + 1) / 2;
            if (Measure(prefix + words[..middle] + "…") <= width) low = middle;
            else high = middle - 1;
        }
        return low;
    }
    private static double Measure(string text) => Math.Ceiling(FormatText(text, Night.Secondary, 11, 10_000, mono: false).Width);
    private static string FirstLine(string text)
    {
        var end = text.IndexOfAny(['\r', '\n']);
        return end < 0 ? text : text[..end];
    }

    /// <summary>The peek of recorded words: their first lines, up to a short paragraph.</summary>
    private static string Peek(string text)
    {
        var lines = text.Replace("\r", "", StringComparison.Ordinal).Split('\n');
        var peek = string.Join("\n", lines.Take(3));
        if (peek.Length > 280) return peek[..(char.IsHighSurrogate(peek[279]) ? 279 : 280)] + "…";
        return lines.Length > 3 ? peek + " …" : peek;
    }

    private const int BeadRows = 4;
    private const double BeadTop = 22, BeadHeight = 4, BeadRowStep = 5, BeadGap = 2, BeadMinWidth = 6, DashedBeadMinWidth = 14;

    private sealed class Bead(TimelineMark mark, double left, double right)
    {
        internal TimelineMark Mark { get; } = mark;
        internal double Left { get; } = left;
        internal double Right { get; } = right;
        internal int Row { get; set; }
    }

    /// <summary>
    /// The lane's tool calls, one small bead each under the session's bar, at their recorded times: from the call to its own
    /// return frame, filled in the harness colour once returned, hollow while open, dashed when its return was not reported.
    /// A bead starts at its call. Its span never passes the session's recorded end, or the latest recorded moment while the
    /// session has no end; the limit applies to the span, not to the call's recorded start, so a call frame recorded after the
    /// end is drawn at its own time. Near that end a bead keeps its minimum width by reaching back over its call: drawing
    /// geometry, not a recorded time. Beads that would touch stack in up to four rows. A burst denser than that is one bracket
    /// over its recorded span, with its count, within the same limit; no bead is ever moved off its time. Arguments and output
    /// are not recorded.
    /// </summary>
    private void ToolCallBeads(DrawingContext context, IEnumerable<TimelineMark> calls, Func<DateTimeOffset, double> xAt, double laneY,
        IBrush identity, DateTimeOffset? observedThrough, DateTimeOffset? sessionEnd)
    {
        var xLimit = (sessionEnd ?? observedThrough) is { } limit ? xAt(limit) : double.PositiveInfinity;
        var xNow = observedThrough is { } through ? xAt(through) : xLimit;
        var beads = calls.Select(mark =>
        {
            var (left, right) = Span([mark], xAt, xNow, xLimit, mark.CallState is ToolCallState.Returned or ToolCallState.Open ? BeadMinWidth : DashedBeadMinWidth);
            return new Bead(mark, left, right);
        }).OrderBy(bead => bead.Left).ThenBy(bead => bead.Mark.At).ToArray();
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

        void Flush()
        {
            if (group.Count == 0) return;
            if (burst) ToolCallBurst(context, group, xAt, xNow, xLimit, laneY, identity);
            else foreach (var bead in group)
            {
                var rect = new Rect(bead.Left, laneY + BeadTop + bead.Row * BeadRowStep, Math.Max(1, bead.Right - bead.Left), BeadHeight);
                using var arrival = context.PushOpacity(AppearanceOf(bead.Mark));
                if (bead.Mark.CallState == ToolCallState.Returned) context.DrawRectangle(identity, null, rect, 1, 1);
                else if (bead.Mark.CallState == ToolCallState.Open) context.DrawRectangle(Night.Ground, new Pen(Night.Text, 1.2), rect, 1, 1);
                else context.DrawRectangle(Night.Ground, new Pen(Night.Secondary, 1.2, new DashStyle([3, 2], 0)), rect, 1, 1);
                toolBeads.Add((bead.Mark.Id, bead.Mark.CallState, rect));
            }
            group.Clear();
            Array.Fill(rowEnds, double.NegativeInfinity);
            burst = false;
            reach = double.NegativeInfinity;
        }
    }

    /// <summary>
    /// Where calls are drawn on the axis: from the first call to the last recorded return, or to the latest recorded moment for a
    /// call still open, at least <paramref name="minWidth"/> wide while that stays within <paramref name="xLimit"/>, never past it.
    /// </summary>
    private static (double Left, double Right) Span(IReadOnlyCollection<TimelineMark> calls, Func<DateTimeOffset, double> xAt, double xNow,
        double xLimit, double minWidth)
    {
        var start = calls.Min(mark => xAt(mark.At!.Value));
        var until = calls.Max(mark => mark.Until is { } returned ? xAt(returned) : mark.CallState == ToolCallState.Open ? xNow : xAt(mark.At!.Value));
        var right = Math.Min(Math.Max(start, xLimit), Math.Max(until, start + minWidth));
        return (Math.Min(start, right - BeadMinWidth), right);
    }

    private static string BurstText(int count) => count.ToString(CultureInfo.InvariantCulture) + " calls";
    private static FormattedText BurstLabel(int count) => FormatText(BurstText(count), Night.Secondary, 9, 120, mono: false);

    /// <summary>A burst too dense for four rows: one bracket over its recorded span, and how many calls it holds.</summary>
    private void ToolCallBurst(DrawingContext context, IReadOnlyList<Bead> group, Func<DateTimeOffset, double> xAt, double xNow, double xLimit,
        double laneY, IBrush identity)
    {
        var (left, right) = Span(group.Select(bead => bead.Mark).ToArray(), xAt, xNow, xLimit, BeadMinWidth);
        var y = laneY + BeadTop;
        using var arrival = context.PushOpacity(group.Max(bead => AppearanceOf(bead.Mark)));
        var pen = new Pen(identity, 1.2);
        context.DrawLine(pen, new(left, y + BeadHeight + 1), new(left, y));
        context.DrawLine(pen, new(left, y), new(right, y));
        context.DrawLine(pen, new(right, y), new(right, y + BeadHeight + 1));
        context.DrawText(BurstLabel(group.Count), new(left, y + BeadHeight + 2));
        toolBursts.Add((group.Select(bead => bead.Mark.Id).ToArray(), new Rect(left, y, right - left, BeadHeight + 1), BurstText(group.Count)));
    }

    private static SceneKind? ConversationObservation(TimelineMarkKind kind) => kind switch
    {
        TimelineMarkKind.Artifact => SceneKind.FileWritten,
        TimelineMarkKind.Check => SceneKind.CheckRecorded,
        _ => null
    };

    private void Target(double x, double y, string id, ReplaySelectionKind kind = ReplaySelectionKind.LedgerItem, SceneKind? observation = null) =>
        targets.Add(new(new Rect(x - 10, y - 10, 20, 20), id, kind, IsMarker: true, ObservationKind: observation));

    private HitTarget? TargetAt(Point point)
    {
        HitTarget? nearest = null;
        var bestDistance = double.PositiveInfinity;
        for (var index = targets.Count - 1; index >= 0; index--)
        {
            var target = targets[index];
            if (!target.Bounds.Contains(point)) continue;
            // Spans and rows use paint order. Distinct point marks can share the same hit area.
            if (!target.IsMarker) return nearest ?? target;

            var offset = target.Bounds.Center - point;
            var distance = offset.X * offset.X + offset.Y * offset.Y;
            if (distance >= bestDistance) continue;
            nearest = target;
            bestDistance = distance;
        }
        if (nearest is not null) return nearest;
        foreach (var caption in captions)
            if (caption.Bounds.Contains(point)) return caption;
        return null;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var target = TargetAt(e.GetPosition(this));
        var id = target?.Identity.Id;
        if (id == hovered) return;
        hovered = id;
        // Recorded words are read on hover, the peek: the mark keeps its time, and a crowded lane counts them on a newer label.
        ToolTip.SetTip(this, target is { } found ? found.Description ?? (found.Kind == ReplaySelectionKind.RecordedTurn &&
            controller.Scene.Words.TryGetValue(found.Id, out var words) ? Peek(words.Text) + "\n" : "") +
            ReplayLabels.Tip(controller.Scene, found.Id, FullDetails, controller.Document.RecordingContext is not null) : null);
        InvalidateVisual();
    }
    protected override void OnPointerExited(PointerEventArgs e)
    { base.OnPointerExited(e); ClearHover(); }

    private void ClearHover()
    {
        hovered = null;
        ToolTip.SetTip(this, null);
        InvalidateVisual();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsFocusedProperty && IsFocused) ShowFocusTarget();
    }
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (TargetAt(e.GetPosition(this)) is { } target)
        {
            keyboardTarget = target.Identity;
            Inspect(target);
            e.Handled = true;
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.KeyModifiers != KeyModifiers.None || FocusTarget() is not { } focused) return;
        if (e.Key is Key.Enter or Key.Space)
        {
            var scroll = this.FindLogicalAncestorOfType<ScrollViewer>();
            if (scroll is null || (this.TranslatePoint(focused.Bounds.Center, scroll) is { } point && new Rect(scroll.Viewport).Contains(point)))
                Inspect(focused);
            else this.BringIntoView(focused.Bounds);
        }
        else if (e.Key is Key.Up or Key.Down)
        {
            var items = targets.DistinctBy(item => item.Identity).ToArray();
            var index = Array.FindIndex(items, item => item.Identity == focused.Identity);
            focused = items[Math.Clamp(index + (e.Key == Key.Up ? -1 : 1), 0, items.Length - 1)];
            keyboardTarget = focused.Identity;
            DescribeKeyboardTarget(focused);
            this.BringIntoView(focused.Bounds);
            InvalidateVisual();
        }
        else return;
        e.Handled = true;
    }

    private HitTarget? FocusTarget()
    {
        if (targets.Count == 0) return null;
        foreach (var target in targets)
            if (target.Identity == keyboardTarget) return target;
        return targets[0];
    }

    private void ShowFocusTarget()
    {
        if (IsFocused && FocusTarget() is { } target)
        {
            DescribeKeyboardTarget(target);
            this.BringIntoView(target.Bounds);
        }
    }

    private void DescribeKeyboardTarget(HitTarget target) =>
        Avalonia.Automation.AutomationProperties.SetHelpText(this, target.Description is { } label
            ? label + ". Enter opens its session details."
            : "Use Up and Down to choose an observation. Enter opens its details.");

    private void Inspect(HitTarget target)
    {
        // A message mark carries its command's source: with the Conversation chosen it opens at that message (7 December).
        controller.SelectVisual(target.Id, target.Kind, target.ObservationKind, revealInspector, command: target.Observation);
    }
    private static void Diamond(DrawingContext context, Point p, IBrush brush, bool dashed = false) =>
        Polygon(context, brush, dashed, new(p.X, p.Y - 6), new(p.X + 6, p.Y), new(p.X, p.Y + 6), new(p.X - 6, p.Y));

    /// <summary>A delivery: a rule arriving into the session's lane, drawn as a downward arrowhead.</summary>
    private static void Arrowhead(DrawingContext context, Point p, IBrush brush) =>
        Polygon(context, brush, false, new(p.X - 6, p.Y - 5), new(p.X + 6, p.Y - 5), new(p.X, p.Y + 6));

    private static void Polygon(DrawingContext context, IBrush brush, bool dashed, params Point[] points)
    {
        var geometry = new StreamGeometry();
        using (var path = geometry.Open())
        { path.BeginFigure(points[0], true); foreach (var point in points.Skip(1)) path.LineTo(point); path.EndFigure(true); }
        context.DrawGeometry(Night.Ground, new Pen(brush, 1.5, dashed ? new DashStyle([2, 2], 0) : null), geometry);
    }

    private void Caption(DrawingContext context, TimelineMark mark, double x, double laneY)
    {
        var delivery = mark.Kind == TimelineMarkKind.Delivery;
        var check = mark.Kind == TimelineMarkKind.Check;
        var left = Left;
        var right = Bounds.Width - 4;
        if (right - left < 24) return;

        var label = check ? mark.Label : FullDetails ? delivery ? mark.Id : mark.Label
            : ReplayLabels.Item(controller.Scene, mark.Id, controller.Document.RecordingContext is not null);
        var selected = controller.LedgerSelection == mark.Id;
        var text = FormatText(label, selected ? Night.Text : check ? Night.Secondary : Night.Muted,
            check ? 10 : 9, Math.Min(check ? 110 : 160, right - left - 4), mono: !check);
        text.MaxLineCount = 1;
        var width = Math.Min(right - left, Math.Ceiling(text.Width) + 4);
        var y = laneY + (delivery ? -19 : 45);
        const double gap = 4;
        foreach (var start in new[] { x + gap, x - width - gap })
        {
            var bounded = Math.Clamp(start, left, right - width);
            var bounds = new Rect(bounded, y, width, Math.Ceiling(text.Height) + 2);
            if (x < bounds.Left - 16 || x > bounds.Right + 16 ||
                targets.Any(other => other.Bounds.Intersects(bounds)) ||
                captions.Any(other => other.Bounds.Inflate(2).Intersects(bounds))) continue;

            if (selected || hovered == mark.Id) InteractionVisuals.Outline(context, bounds, selected);
            using (context.PushOpacity(AppearanceOf(mark)))
                context.DrawText(text, bounds.Position + new Vector(2, 0));
            captions.Add(new(bounds, mark.Id, ReplaySelectionKind.LedgerItem, ObservationKind: ConversationObservation(mark.Kind)));
            return;
        }
    }

    private readonly record struct ObservationGlyph(TimelineMark Mark, Point Position, IBrush Brush, bool UserWords = false);

    private static void DrawObservation(DrawingContext context, ObservationGlyph glyph)
    {
        var (mark, point, brush, userWords) = glyph;
        if (mark.Kind == TimelineMarkKind.Words)
        {
            if (userWords)
            {
                context.DrawEllipse(Night.Ground, new Pen(brush, 2), point, 7, 7);
                context.DrawEllipse(brush, null, point, 2, 2);
            }
            else context.DrawEllipse(brush, null, point, 5, 5);
        }
        else if (mark.Kind is TimelineMarkKind.Task or TimelineMarkKind.TaskFinished)
            context.DrawRectangle(mark.Kind == TimelineMarkKind.TaskFinished ? brush : Night.Panel, new Pen(brush, 1.5),
                new Rect(point.X - 9, point.Y - 5, 18, 10), 5, 5);
        else if (mark.Kind is TimelineMarkKind.TaskArchived or TimelineMarkKind.TaskRestored)
        {
            context.DrawRectangle(Night.Panel, new Pen(brush, 1.5), new Rect(point.X - 7, point.Y - 7, 14, 14), 3, 3);
            Text(context, mark.Kind == TimelineMarkKind.TaskArchived ? "A" : "R", point.X - 3, point.Y - 7, brush, 10, 12);
        }
        else if (mark.Kind == TimelineMarkKind.Artifact) context.DrawEllipse(Night.Ground, new Pen(Night.Secondary, 1.5), point, 6, 6);
        else if (mark.Kind == TimelineMarkKind.Check)
        {
            context.DrawRectangle(Night.Ground, new Pen(brush, 1.5), new Rect(point.X - 6, point.Y - 6, 12, 12), 2, 2);
            Text(context, mark.Passed == true ? "✓" : "×", point.X - 4, point.Y - 7, brush, 10, 12);
        }
        else if (mark.Kind == TimelineMarkKind.Delivery) Arrowhead(context, point, brush);
        else Diamond(context, point, brush, dashed: mark.Kind == TimelineMarkKind.Proposal);
    }

    private static void Text(DrawingContext context, string value, double x, double y, IBrush brush, double size = 12, double width = 900, bool mono = false)
        => context.DrawText(FormatText(value, brush, size, width, mono), new(x, y));

    private static FormattedText FormatText(string value, IBrush brush, double size, double width, bool mono) =>
        new(value, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(mono ? Night.Mono : Night.Inter), size, brush)
        { MaxTextWidth = Math.Max(1, width), MaxTextHeight = size + 5, Trimming = TextTrimming.CharacterEllipsis };
}
