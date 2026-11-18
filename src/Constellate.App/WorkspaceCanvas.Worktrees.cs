using Avalonia;
using Avalonia.Media;

namespace Constellate.App;

public sealed partial class WorkspaceCanvas
{
    internal double ContentHeight => controller.Scene.Worktrees.Bands.Count == 0 ? 550 :
        250 + controller.Scene.Worktrees.Bands.Sum(band => Math.Ceiling(band.Roots.Count / 4d) * 350 + 12);
    internal IReadOnlyList<string> VisibleBandCaptions => controller.Scene.Worktrees.Bands.Select(band => band.Caption).ToArray();

    private Dictionary<string, Point> SessionPositions(DrawingContext context, SessionNode[] sessions)
    {
        var positions = new Dictionary<string, Point>(StringComparer.Ordinal);
        var bands = controller.Scene.Worktrees.Bands;
        if (bands.Count == 0)
        {
            for (var i = 0; i < sessions.Length; i++) positions[sessions[i].Id] = new(140 + i * 220, 280);
            Line(context, new(70, 280), new(948, 280), Night.Line, 1.5);
            return positions;
        }
        double top = 220;
        foreach (var band in bands)
        {
            var rows = (int)Math.Ceiling(band.Roots.Count / 4d); var height = rows * 350;
            context.DrawRectangle(Night.Panel, new Pen(Night.Line, 1), new Rect(55, top, 900, height), 8, 8);
            Text(context, band.Caption, 72, top + 12, 12, Night.Secondary, width: 865, singleLine: true);
            Text(context, band.Id is null ? "No applied checkout observation for these roots." :
                "Session-time snapshot · child grouping does not report a child working directory", 72, top + 32, 9, Night.Muted, width: 865, singleLine: true);
            for (var i = 0; i < band.Roots.Count; i++)
            {
                var y = top + 85 + i / 4 * 350;
                positions[band.Roots[i]] = new(140 + i % 4 * 220, y);
                if (i % 4 == 0) Line(context, new(70, y), new(940, y), Night.Line, 1.5);
            }
            top += height + 12;
        }
        return positions;
    }
}
