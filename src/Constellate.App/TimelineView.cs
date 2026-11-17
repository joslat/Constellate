using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Constellate.App;

public sealed class TimelineView : Grid
{
    private readonly ReplayController controller;
    private readonly TextBlock summary = new() { Foreground = Night.Secondary, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock timing = new() { Foreground = Night.Muted, FontSize = 11, TextWrapping = TextWrapping.Wrap };
    private readonly TimelineCanvas canvas;
    public bool ReplacedDeliveriesOnly { get; private set; }
    public TimelineProjection Projection => TimelineProjection.Create(controller.Document, controller.Scene, ReplacedDeliveriesOnly);

    public TimelineView(ReplayController controller)
    {
        this.controller = controller;
        RowDefinitions = new RowDefinitions("Auto,*,Auto");
        Margin = new Thickness(24,0,24,8);
        var controls = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), ColumnSpacing = 10, Margin = new Thickness(0,0,0,8) };
        controls.Children.Add(summary);
        var filter = new CheckBox { Name = "ReplacedDeliveriesFilter", Content = "Only replaced deliveries", FontSize = 12 };
        filter.IsCheckedChanged += (_, _) => { ReplacedDeliveriesOnly = filter.IsChecked == true; Refresh(); };
        Grid.SetColumn(filter, 1); controls.Children.Add(filter); Children.Add(controls);
        var deliveries = new Button { Name = "TimelineDeliveriesButton", Content = "All deliveries", FontSize = 11 };
        deliveries.Click += (_, _) => controller.Select(null, InspectorTab.Inspector);
        Grid.SetColumn(deliveries, 2); controls.Children.Add(deliveries);
        canvas = new TimelineCanvas(controller, () => Projection) { Name = "TimelineCanvas", MinHeight = 470 };
        var scroll = new ScrollViewer { Content = canvas, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
        Grid.SetRow(scroll, 1); Children.Add(scroll);
        var footer = new StackPanel { Spacing = 6, Margin = new Thickness(0,8,0,0) };
        footer.Children.Add(new TextBlock { Text = "◇ delivery   ○ file observation   □ check   ◎ user words   ● other captured words   ◇ proposal", Foreground = Night.Secondary, FontSize = 11 });
        footer.Children.Add(timing);
        Grid.SetRow(footer, 2); Children.Add(footer);
    }

    public void Refresh()
    {
        var model = Projection;
        summary.Text = $"{controller.Scene.Sessions.Count} sessions · {model.Marks.Count(mark => mark.Kind == TimelineMarkKind.Delivery)} recorded packets · UTC";
        timing.Text = model.TimingNote;
        canvas.Height = Math.Max(470, 170 + model.Rules.Select(rule => rule.Revision.Key).Distinct().Count() * 45
            + Math.Max(0, model.Lanes.Count(lane => lane.Kind == TimelineLaneKind.Words) - 1) * 45
            + model.Lanes.Count(lane => lane.Kind != TimelineLaneKind.Words) * 80);
        canvas.InvalidateVisual();
    }
}

public sealed class TimelineCanvas(ReplayController controller, Func<TimelineProjection> projection) : Control
{
    private readonly List<(Rect Bounds, string Id)> targets = [];
    private const double Left = 155, Right = 20;
    public IReadOnlyList<string> VisibleNodeIds => targets.Select(item => item.Id).Distinct(StringComparer.Ordinal).ToArray();
    public Point? PositionOf(string id) => targets.Where(item => item.Id == id).Select(item => (Point?)item.Bounds.Center).FirstOrDefault();

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        context.FillRectangle(Night.Ground, new Rect(Bounds.Size));
        targets.Clear();
        var model = projection();
        if (model.From is null || model.Through is null || Bounds.Width <= Left + Right)
        { Text(context, "No applied observations at this clock position.", 10, 30, Night.Muted); return; }
        var axisWidth = Bounds.Width - Left - Right;
        double X(DateTimeOffset at) => Left + Math.Clamp((at - model.From.Value).TotalSeconds / (model.Through.Value - model.From.Value).TotalSeconds, 0, 1) * axisWidth;
        var ruleKeys = model.Rules.Select(item => item.Revision.Key).Distinct(StringComparer.Ordinal).ToArray();
        var wordsLanes = model.Lanes.Where(lane => lane.Kind == TimelineLaneKind.Words).ToArray();
        var ruleTop = 115 + Math.Max(0, wordsLanes.Length - 1) * 45;
        var sessionTop = ruleTop + ruleKeys.Length * 45 + 38;
        var totalMinutes = (model.Through.Value - model.From.Value).TotalMinutes;
        var step = totalMinutes <= 60 ? 10 : Math.Ceiling(totalMinutes / 6 / 10) * 10;
        for (double minute = 0; minute <= totalMinutes; minute += step)
        {
            var at = model.From.Value.AddMinutes(minute);
            var x = X(at);
            context.DrawLine(new Pen(Night.Line, 1, new DashStyle([3,5], 0)), new(x, 30), new(x, Bounds.Height - 12));
            Text(context, ReplayTime.Short(at), x - 18, 6, Night.Muted, 10);
        }
        for (var index = 0; index < wordsLanes.Length; index++)
        {
            var lane = wordsLanes[index];
            var y = 73 + index * 45;
            var isUser = lane.Author == "you";
            Text(context, lane.Label, 4, y - 7, isUser ? Night.Text : Night.Secondary, 12, Left - 12);
            foreach (var mark in model.Marks.Where(item => item.Kind == TimelineMarkKind.Words && item.Lane == lane.Id && item.At is not null))
            {
                var x = X(mark.At!.Value);
                if (isUser)
                {
                    context.DrawEllipse(Night.Ground, new Pen(Night.Text, 2), new(x, y), 7, 7);
                    context.DrawEllipse(Night.Text, null, new(x, y), 2, 2);
                }
                else context.DrawEllipse(Night.Secondary, null, new(x, y), 5, 5);
                Text(context, mark.Label, Math.Max(Left, x - 345), y - 27, Night.Secondary, 11, 345);
                Target(x, y, mark.Id);
            }
        }
        for (var index = 0; index < ruleKeys.Length; index++)
        {
            var key = ruleKeys[index];
            var y = ruleTop + index * 45;
            Text(context, key, 4, y - 3, Night.Secondary, 10, Left - 10, true);
            foreach (var span in model.Rules.Where(item => item.Revision.Key == key))
            {
                var rule = span.Revision;
                if (rule.At is null) { Text(context, rule.Id + " · time not reported", Left, y, Night.Muted, 10); continue; }
                var x = X(rule.At.Value);
                var end = X(span.ReplacedAt ?? model.ObservedThrough ?? rule.At.Value);
                var brush = rule.State == "superseded" ? Night.Muted : Night.Text;
                var dash = rule.Basis == "agent-inferred" ? new DashStyle([4,3], 0) : null;
                var rect = new Rect(x, y, Math.Max(8, end - x), 23);
                context.DrawRectangle(null, new Pen(brush, 1.5, dash), rect, 5, 5);
                if (rect.Width > 100) Text(context, rule.Id + " · " + MemoryProjection.Basis(rule), x + 7, y + 4, brush, 10, rect.Width - 12, true);
                targets.Add((new Rect(x, y - 3, Math.Max(15, rect.Width), 29), rule.Id));
            }
        }
        context.DrawLine(new Pen(Night.Line, 1), new(0, sessionTop - 21), new(Bounds.Width, sessionTop - 21));
        var sessions = model.Lanes.Where(item => item.Kind != TimelineLaneKind.Words).ToArray();
        for (var index = 0; index < sessions.Length; index++)
        {
            var lane = sessions[index];
            var y = sessionTop + index * 80;
            Text(context, lane.Label, 4, y - 4, Night.Text, 13, Left - 12);
            Text(context, lane.Role ?? "role not reported", 4, y + 16, Night.Muted, 10, Left - 12);
            if (lane.SessionId is { } sourceSession) targets.Add((new Rect(0, y - 8, Left - 10, 47), sourceSession));
            if (lane.Started is { } started)
            {
                var identity = lane.SessionId is { } id && controller.Scene.Sessions.TryGetValue(id, out var session)
                    ? HarnessPresentation.Brush(session.Harness, controller.Scene) : Night.Muted;
                var x = X(started);
                var end = X(lane.Ended ?? model.ObservedThrough ?? started);
                if (lane.Ended is not null)
                    context.DrawRectangle(Night.Panel, new Pen(identity, 1.5), new Rect(x, y, Math.Max(7, end - x), 21), 4, 4);
                else
                    context.DrawLine(new Pen(identity, 1.5, new DashStyle([4,4], 0)), new(x, y + 10), new(Math.Max(x + 7, end), y + 10));
                if (lane.Ended is null) Text(context, "end not reported", 4, y + 34, Night.Muted, 9, Left - 12);
            }
            var laneMarks = model.Marks.Where(item => item.Lane == lane.Id).ToArray();
            foreach (var mark in laneMarks)
            {
                if (mark.At is null)
                {
                    Text(context, "◇ " + mark.Label, Left, y + 48, Night.Amber, 10, axisWidth);
                    targets.Add((new Rect(Left, y + 43, Math.Min(axisWidth, 300), 22), mark.Id));
                    continue;
                }
                var x = X(mark.At.Value);
                var markerY = y + (mark.Kind == TimelineMarkKind.Check ? 34 : 10);
                var replaced = mark.Kind == TimelineMarkKind.Delivery && mark.Revisions.Any(id => controller.Scene.Rules.GetValueOrDefault(id)?.State == "superseded");
                var brush = mark.Kind == TimelineMarkKind.Proposal || replaced ? Night.Amber
                    : mark.Passed is { } passed ? passed ? Night.Green : Night.Red : Night.Text;
                if (mark.Kind == TimelineMarkKind.Artifact) context.DrawEllipse(Night.Ground, new Pen(Night.Secondary, 1.5), new(x, markerY), 6, 6);
                else if (mark.Kind == TimelineMarkKind.Check)
                {
                    context.DrawRectangle(Night.Ground, new Pen(brush, 1.5), new Rect(x - 6, markerY - 6, 12, 12), 2, 2);
                    Text(context, mark.Passed == true ? "✓" : "×", x - 4, markerY - 7, brush, 10, 12);
                    Text(context, mark.Label, Math.Min(x + 12, Bounds.Width - 105), y + 51, Night.Secondary, 10, 110);
                }
                else Diamond(context, new(x, markerY), brush);
                if (controller.LedgerSelection == mark.Id) context.DrawEllipse(null, new Pen(Night.Text, 1), new(x, markerY), 11, 11);
                if (mark.Kind is TimelineMarkKind.Artifact or TimelineMarkKind.Delivery)
                {
                    var labelY = mark.Kind == TimelineMarkKind.Artifact ? y + 27 : y - 19;
                    var labelX = Math.Min(x, Bounds.Width - 160);
                    Text(context, mark.Kind == TimelineMarkKind.Delivery ? mark.Id : mark.Label, labelX, labelY, Night.Muted, 9, 160, true);
                }
                Target(x, markerY, mark.Id);
            }
        }
        if (model.Clock is { } clock)
        {
            var x = X(clock);
            context.DrawLine(new Pen(Night.Strong, 1.5), new(x, 30), new(x, Bounds.Height - 8));
            if (clock != model.ObservedThrough) Text(context, "late observation", Math.Min(x + 4, Bounds.Width - 105), 31, Night.Muted, 10, 105);
        }
    }

    private void Target(double x, double y, string id) => targets.Add((new Rect(x - 10, y - 10, 20, 20), id));
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var point = e.GetPosition(this);
        if (targets.LastOrDefault(item => item.Bounds.Contains(point)).Id is { } id)
        { controller.Select(id, InspectorTab.Inspector); e.Handled = true; }
    }
    private static void Diamond(DrawingContext context, Point p, IBrush brush)
    {
        var geometry = new StreamGeometry();
        using (var path = geometry.Open())
        { path.BeginFigure(new(p.X, p.Y - 6), true); path.LineTo(new(p.X + 6, p.Y)); path.LineTo(new(p.X, p.Y + 6)); path.LineTo(new(p.X - 6, p.Y)); path.EndFigure(true); }
        context.DrawGeometry(Night.Ground, new Pen(brush, 1.5), geometry);
    }
    private static void Text(DrawingContext context, string value, double x, double y, IBrush brush, double size = 12, double width = 900, bool mono = false)
    {
        var text = new FormattedText(value, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(mono ? Night.Mono : Night.Inter), size, brush)
        { MaxTextWidth = Math.Max(1, width), MaxTextHeight = size + 5, Trimming = TextTrimming.CharacterEllipsis };
        context.DrawText(text, new(x, y));
    }
}
