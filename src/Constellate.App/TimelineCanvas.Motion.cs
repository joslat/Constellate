using System.Diagnostics;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Media;
using Constellate.Contracts;

namespace Constellate.App;

public sealed partial class TimelineCanvas
{
    private static readonly StyledProperty<double> ObservationEmphasisProperty =
        AvaloniaProperty.Register<TimelineCanvas, double>(nameof(ObservationEmphasis), 1);
    private static readonly TimeSpan ObservationDuration = InteractionVisuals.MarkMotionDuration;
    private readonly record struct ObservationId(string Id, string Lane, TimelineMarkKind? Kind);
    private readonly Dictionary<ObservationId, ObservationGlyph> paintedObservations = [];
    private HashSet<ObservationId> observations = [];
    private readonly Dictionary<ObservationId, long> arrivals = [];
    private readonly Dictionary<ObservationId, (ObservationGlyph Glyph, long At, string? Rows)> departures = [];
    /// <summary>Where each lane's rows were in the last frame: its top, its marks' row and its checks' row.</summary>
    private readonly Dictionary<string, string> laneRows = new(StringComparer.Ordinal);
    private (bool Visible, bool ReplacedOnly, HarnessId? Harness, bool Live) observationScope;
    private TimelineProjection? observationProjection;
    private ReplayScene? observationScene;
    private ReplayScene? paintedScene;
    private Size paintedSize, departureSize;
    private bool reducedMotion;

    static TimelineCanvas() => AffectsRender<TimelineCanvas>(ObservationEmphasisProperty, IsFocusedProperty);

    internal double ObservationEmphasis => GetValue(ObservationEmphasisProperty);
    internal bool ReducedMotion
    {
        get => reducedMotion;
        set
        {
            reducedMotion = value;
            if (value) StopObservationMotion();
        }
    }

    internal void PresentObservations(TimelineProjection model, bool visible, bool replacedOnly)
    {
        var scope = (Visible: visible, ReplacedOnly: replacedOnly, Harness: controller.HarnessFilter,
            Live: controller.FollowingLive && controller.FeedAvailable);
        var sameScope = scope == observationScope;
        if (sameScope && ReferenceEquals(observationScene, controller.Scene)) return;

        var next = visible ? model.Marks.Select(ObservationKey)
            .Concat(model.Rules.Select(rule => RuleKey(rule.Revision)))
            .Concat(model.Rules.Select(rule => RuleLaneKey(rule.Revision.Key)))
            .Concat(model.Lanes.Select(LaneKey))
            .Concat(model.Runs.Groups.Select(group => RunKey(group.Id)))
            .Concat(model.Runs.Groups.SelectMany(group => group.Members.Select(member => MemberKey(group.Id, member.Id))))
            .ToHashSet() : [];
        if (!sameScope || observationScene?.Seq != controller.Scene.Seq || !observations.SetEquals(next))
        {
            targets.Clear();
            captions.Clear();
            ClearHover();
            if (!ReducedMotion && visible && sameScope && (controller.IsReplayStepping ||
                (scope.Live && observationScene is { } prior && IsNewLiveBatch(prior.Seq, controller.Scene.Seq))))
            {
                var appeared = next.Except(observations).ToArray();
                var now = Stopwatch.GetTimestamp();
                foreach (var key in arrivals.Keys.Where(key => !next.Contains(key) ||
                    Stopwatch.GetElapsedTime(arrivals[key], now) >= ObservationDuration).ToArray()) arrivals.Remove(key);
                foreach (var key in appeared) arrivals[key] = now;
                var departed = observations.Except(next).Where(paintedObservations.ContainsKey).ToArray();
                // An old glyph can fade in its last position only while that position still means the same thing.
                if (ReferenceEquals(paintedScene, observationScene) && observationProjection is { } previous &&
                    previous.From == model.From && previous.Through == model.Through &&
                    previous.Lanes.Select(lane => lane.Id).SequenceEqual(model.Lanes.Select(lane => lane.Id)) &&
                    previous.Rules.Select(rule => rule.Revision.Key).Distinct().SequenceEqual(model.Rules.Select(rule => rule.Revision.Key).Distinct()) &&
                    previous.Runs.Groups.Select(RunLayout).SequenceEqual(model.Runs.Groups.Select(RunLayout)) &&
                    (departures.Count == 0 || departureSize == paintedSize))
                {
                    foreach (var key in departures.Keys.Where(key => next.Contains(key) ||
                        Stopwatch.GetElapsedTime(departures[key].At, now) >= ObservationDuration).ToArray()) departures.Remove(key);
                    foreach (var key in departed)
                        departures[key] = (paintedObservations[key], now, laneRows.GetValueOrDefault(key.Lane));
                    departureSize = paintedSize;
                }
                else departures.Clear();
                if (appeared.Length > 0 || (departed.Length > 0 && departures.Count > 0))
                {
                    Transitions = null;
                    SetValue(ObservationEmphasisProperty, 0);
                    Transitions = new Transitions { InteractionVisuals.EaseIn(ObservationEmphasisProperty, ObservationDuration) };
                    SetValue(ObservationEmphasisProperty, 1);
                }
            }
            else StopObservationMotion();
        }
        observations = next;
        observationProjection = model;
        observationScene = controller.Scene;
        observationScope = scope;
    }

    private void BeginObservationPaint()
    {
        paintedObservations.Clear();
        paintedSize = Bounds.Size;
        paintedScene = controller.Scene;
    }

    private static ObservationId ObservationKey(TimelineMark mark) => new(mark.ObservationSource ?? mark.Id, mark.Lane, mark.Kind);
    private static ObservationId RuleKey(RuleNode rule) => new(rule.Id, "rule", null);
    private static ObservationId RuleLaneKey(string key) => new(key, "rule-lane", null);
    private static ObservationId LaneKey(TimelineLane lane) => new(lane.Id, "lane", null);
    private static ObservationId RunKey(string id) => new(id, "run", null);
    private static ObservationId MemberKey(string group, string id) => new(id, group, null);
    private static (string Id, string Root, double Height) RunLayout(ObservedGroupNode group) =>
        (group.Id, group.RootSession, TimelineView.RunHeight(group));
    private bool IsNewLiveBatch(long before, long after) => after > before &&
        !controller.Document.Records.Any(record => record.Event.Seq > before && record.Event.Seq <= after &&
            record.Metadata.Projection == ProjectionDisposition.Applied && record.Metadata.Late);

    private double AppearanceOf(ObservationId key) => arrivals.TryGetValue(key, out var at) ? InteractionVisuals.MarkOpacity(at) : 1;

    internal double AppearanceOf(TimelineMark mark) => AppearanceOf(ObservationKey(mark));

    /// <summary>A departed glyph fades where it was, while its lane's rows have not moved (a lane's rows follow what it holds).</summary>
    private void DrawDepartures(DrawingContext context, string lane, string rows)
    {
        laneRows[lane] = rows;
        if (departureSize != Bounds.Size) return;
        foreach (var (glyph, at, painted) in departures.Values)
        {
            if (glyph.Mark.Lane != lane || painted != rows) continue;
            var remaining = 1 - Stopwatch.GetElapsedTime(at) / ObservationDuration;
            if (remaining <= 0) continue;
            using var fade = context.PushOpacity(.45 * remaining);
            DrawObservation(context, glyph);
        }
    }

    private void StopObservationMotion()
    {
        Transitions = null;
        SetValue(ObservationEmphasisProperty, 1);
        arrivals.Clear();
        departures.Clear();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        StopObservationMotion();
        observationScene = null;
        paintedScene = null;
        observationProjection = null;
        observations.Clear();
        paintedObservations.Clear();
        base.OnDetachedFromVisualTree(e);
    }
}
