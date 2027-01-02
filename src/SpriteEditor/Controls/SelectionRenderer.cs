using System.Drawing.Drawing2D;
using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Controls;

/// <summary>Draws a selection as paint.net does: a blue tint and a moving black-and-white dashed outline.</summary>
public sealed class SelectionRenderer
{
    private const int DashLength = 4;
    private static readonly Color TintColour = Color.FromArgb(56, 51, 153, 255);

    private SelectionMask? _selection;
    private IReadOnlyList<PixelPoint[]> _outline = [];
    private int _dashOffset;

    /// <summary>Moves the dashes along the outline by one screen pixel.</summary>
    public void Advance() => _dashOffset = (_dashOffset + 1) % (DashLength * 2);

    /// <summary>Draws a translucent highlight over the selected pixels.</summary>
    /// <param name="graphics">The surface to draw on.</param>
    /// <param name="selection">The selection to highlight.</param>
    /// <param name="origin">The screen position of the image's top-left corner.</param>
    /// <param name="zoom">The image magnification.</param>
    public void DrawTint(Graphics graphics, SelectionMask selection, PointF origin, double zoom)
    {
        ArgumentNullException.ThrowIfNull(graphics);
        using var path = new GraphicsPath(FillMode.Alternate);
        foreach (Point[] loop in GetVisibleLoops(graphics, selection, origin, zoom))
        {
            path.AddPolygon(loop);
        }

        GraphicsState state = graphics.Save();
        graphics.SmoothingMode = SmoothingMode.None;
        graphics.PixelOffsetMode = PixelOffsetMode.Half;
        using var brush = new SolidBrush(TintColour);
        graphics.FillPath(brush, path);
        graphics.Restore(state);
    }

    /// <summary>Draws the moving dashed outline around the selected pixels.</summary>
    /// <param name="graphics">The surface to draw on.</param>
    /// <param name="selection">The selection to outline.</param>
    /// <param name="origin">The screen position of the image's top-left corner.</param>
    /// <param name="zoom">The image magnification.</param>
    public void DrawOutline(Graphics graphics, SelectionMask selection, PointF origin, double zoom)
    {
        ArgumentNullException.ThrowIfNull(graphics);
        GraphicsState state = graphics.Save();
        graphics.SmoothingMode = SmoothingMode.None;
        using var dashes = new Pen(Color.Black, 1)
        {
            DashPattern = [DashLength, DashLength],
            DashOffset = -_dashOffset
        };
        foreach (Point[] loop in GetVisibleLoops(graphics, selection, origin, zoom))
        {
            graphics.DrawPolygon(Pens.White, loop);
            graphics.DrawPolygon(dashes, loop);
        }

        graphics.Restore(state);
    }

    private IEnumerable<Point[]> GetVisibleLoops(
        Graphics graphics,
        SelectionMask selection,
        PointF origin,
        double zoom)
    {
        RectangleF visible = graphics.VisibleClipBounds;
        visible.Inflate(1, 1);
        return GetOutline(selection)
            .Select(loop => Array.ConvertAll(loop, corner => ToView(corner, origin, zoom)))
            .Where(loop => visible.IntersectsWith(GetBounds(loop)));
    }

    // Tracing a large selection is slow, so keep the result until the selection changes.
    private IReadOnlyList<PixelPoint[]> GetOutline(SelectionMask selection)
    {
        if (!ReferenceEquals(_selection, selection))
        {
            _outline = SelectionOutline.Trace(selection);
            _selection = selection;
        }

        return _outline;
    }

    private static Point ToView(PixelPoint corner, PointF origin, double zoom) => new(
        (int)Math.Round(origin.X + corner.X * zoom),
        (int)Math.Round(origin.Y + corner.Y * zoom));

    private static RectangleF GetBounds(Point[] loop) => RectangleF.FromLTRB(
        loop.Min(point => point.X),
        loop.Min(point => point.Y),
        loop.Max(point => point.X) + 1,
        loop.Max(point => point.Y) + 1);
}
