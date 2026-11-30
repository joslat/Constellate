using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Media;

namespace Constellate.App;

public sealed partial class WorkspaceCanvas
{
    internal static readonly StyledProperty<double> SelectionEmphasisProperty =
        AvaloniaProperty.Register<WorkspaceCanvas, double>("SelectionEmphasis", 1);
    private ReplayScene? _selectionScene;
    private (string? Id, ReplaySelectionKind Kind) _presentedSelection;
    private bool _reducedMotion;
    static WorkspaceCanvas() => AffectsRender<WorkspaceCanvas>(SelectionEmphasisProperty);
    internal double SelectionEmphasis => GetValue(SelectionEmphasisProperty);
    private IBrush SelectionBrush => new SolidColorBrush(((ISolidColorBrush)Night.Text).Color, SelectionEmphasis);
    internal bool ReducedMotion
    {
        get => _reducedMotion;
        set { _reducedMotion = value; if (value) StopSelectionMotion(); }
    }

    internal void PresentSelection()
    {
        var sameScene = ReferenceEquals(_selectionScene, controller.Scene);
        var selection = (controller.Selection, controller.SelectionKind);
        var changed = selection != _presentedSelection;
        _selectionScene = controller.Scene; _presentedSelection = selection;
        // A new clock/feed snapshot is data, never a fresh animation. Only selection within the
        // same visible scene gets a short emphasis transition; waiting has no animation or timer.
        if (!sameScene || controller.View != ReplayView.Workspace) { StopSelectionMotion(); return; }
        if (!changed || ReducedMotion) return;
        StopSelectionMotion();
        SetValue(SelectionEmphasisProperty, 0.55);
        Transitions = new Transitions { new DoubleTransition { Property = SelectionEmphasisProperty,
            Duration = TimeSpan.FromMilliseconds(180), Easing = new CubicEaseOut() } };
        SetValue(SelectionEmphasisProperty, 1);
    }

    private void StopSelectionMotion() { Transitions = null; SetValue(SelectionEmphasisProperty, 1); }
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        StopSelectionMotion(); _selectionScene = null;
        base.OnDetachedFromVisualTree(e);
    }
}
