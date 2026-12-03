using Avalonia;
using Avalonia.Animation;
using Avalonia.Media;
using Constellate.Contracts;

namespace Constellate.App;

public sealed partial class TimelineCanvas
{
    private static readonly StyledProperty<double> ObservationEmphasisProperty =
        AvaloniaProperty.Register<TimelineCanvas, double>(nameof(ObservationEmphasis), 1);
    private readonly record struct ObservationId(string Id, string Lane, TimelineMarkKind Kind);
    private readonly Dictionary<ObservationId, ObservationGlyph> paintedObservations = [];
    private HashSet<ObservationId> observations = [];
    private HashSet<ObservationId> arrivals = [];
    private ObservationGlyph[] departures = [];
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

        var next = visible ? model.Marks.Where(mark => mark.At is not null && mark.Kind != TimelineMarkKind.Words)
            .Select(ObservationKey).ToHashSet() : [];
        if (!sameScope || observationScene?.Seq != controller.Scene.Seq || !observations.SetEquals(next))
        {
            targets.Clear();
            captions.Clear();
            ClearHover();
            StopObservationMotion();
            if (!ReducedMotion && visible && sameScope && (controller.IsReplayStepping ||
                (scope.Live && observationScene is { } prior && IsNewLiveBatch(prior.Seq, controller.Scene.Seq))))
            {
                arrivals = next.Except(observations).ToHashSet();
                // An old glyph can fade in its last position only while that position still means the same thing.
                if (ReferenceEquals(paintedScene, observationScene) && observationProjection is { } previous &&
                    previous.From == model.From && previous.Through == model.Through &&
                    previous.Lanes.Select(lane => lane.Id).SequenceEqual(model.Lanes.Select(lane => lane.Id)) &&
                    previous.Rules.Select(rule => rule.Revision.Key).Distinct().SequenceEqual(model.Rules.Select(rule => rule.Revision.Key).Distinct()) &&
                    previous.Runs.Groups.SequenceEqual(model.Runs.Groups))
                {
                    departures = observations.Except(next).Where(paintedObservations.ContainsKey).Select(id => paintedObservations[id]).ToArray();
                    departureSize = paintedSize;
                }
                if (arrivals.Count > 0 || departures.Length > 0)
                {
                    SetValue(ObservationEmphasisProperty, 0);
                    Transitions = new Transitions { InteractionVisuals.EaseIn(ObservationEmphasisProperty) };
                    SetValue(ObservationEmphasisProperty, 1);
                }
            }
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
    private bool IsNewLiveBatch(long before, long after) => after > before &&
        !controller.Document.Records.Any(record => record.Event.Seq > before && record.Event.Seq <= after &&
            record.Metadata.Projection == ProjectionDisposition.Applied && record.Metadata.Late);

    private double AppearanceOf(TimelineMark mark, double progress) =>
        progress < 1 && arrivals.Contains(ObservationKey(mark)) ? 0.65 + 0.35 * progress : 1;

    private void DrawDepartures(DrawingContext context, string lane, double progress)
    {
        if (progress >= 1 || departureSize != Bounds.Size) { departures = []; return; }
        if (departures.Length == 0) return;
        using var opacity = context.PushOpacity(0.45 * (1 - progress));
        foreach (var glyph in departures)
            if (glyph.Mark.Lane == lane) DrawObservation(context, glyph);
    }

    private void StopObservationMotion()
    {
        Transitions = null;
        SetValue(ObservationEmphasisProperty, 1);
        arrivals.Clear();
        departures = [];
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
