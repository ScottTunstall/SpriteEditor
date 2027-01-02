using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Palettes;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.Imaging;

/// <summary>Applies hard-edged colors to a buffer while respecting an optional selection.</summary>
public static class PixelPainter
{
    /// <summary>Draws a hard-edged line between two points.</summary>
    /// <param name="buffer">The image to draw on.</param>
    /// <param name="start">The point where the line starts.</param>
    /// <param name="end">The point where the line ends.</param>
    /// <param name="color">The color of the line.</param>
    /// <param name="brushSize">The width and height of the brush.</param>
    /// <param name="selection">The optional area where drawing is allowed.</param>
    public static void DrawLine(
        PixelBuffer buffer,
        PixelPoint start,
        PixelPoint end,
        Rgba color,
        int brushSize = 1,
        SelectionMask? selection = null)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        ValidateBrushSize(brushSize);
        foreach (PixelPoint point in Rasterizer.Line(start, end))
        {
            DrawBrush(buffer, selection, point, color, brushSize);
        }
    }

    private static void ValidateBrushSize(int brushSize)
    {
        if (brushSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(brushSize));
        }
    }

    private static void DrawBrush(
        PixelBuffer buffer,
        SelectionMask? selection,
        PixelPoint point,
        Rgba color,
        int brushSize)
    {
        foreach (PixelPoint covered in GetBrushPoints(point, brushSize))
        {
            SetIfAllowed(buffer, selection, covered, color);
        }
    }

    private static IEnumerable<PixelPoint> GetBrushPoints(PixelPoint center, int brushSize)
    {
        PixelRectangle area = GetBrushArea(center, brushSize);
        for (int y = area.Top; y < area.Bottom; y++)
        {
            for (int x = area.Left; x < area.Right; x++)
            {
                yield return new PixelPoint(x, y);
            }
        }
    }

    /// <summary>
    /// Finds the square area covered by a brush at a point. Odd sizes center on the point; even sizes have no
    /// center pixel, so they extend one pixel further right and down.
    /// </summary>
    /// <param name="point">The point where the brush is centered.</param>
    /// <param name="brushSize">The width and height of the brush.</param>
    /// <returns>The area covered by the brush.</returns>
    public static PixelRectangle GetBrushArea(PixelPoint point, int brushSize)
    {
        ValidateBrushSize(brushSize);
        int offset = (brushSize - 1) / 2;
        return new PixelRectangle(point.X - offset, point.Y - offset, brushSize, brushSize);
    }

    /// <summary>Paints along a line with pixels copied from elsewhere.</summary>
    /// <param name="buffer">The image to draw on.</param>
    /// <param name="source">The image to copy from, which may have a different size.</param>
    /// <param name="offset">How far each copied pixel moves.</param>
    /// <param name="start">The point where the line starts.</param>
    /// <param name="end">The point where the line ends.</param>
    /// <param name="brushSize">The width and height of the brush.</param>
    /// <param name="selection">The optional area where drawing is allowed.</param>
    public static void CloneLine(
        PixelBuffer buffer,
        IReadOnlyPixelBuffer source,
        PixelPoint offset,
        PixelPoint start,
        PixelPoint end,
        int brushSize = 1,
        SelectionMask? selection = null)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        ArgumentNullException.ThrowIfNull(source);
        foreach (PixelPoint point in Rasterizer.Line(start, end).SelectMany(center => GetBrushPoints(center, brushSize)))
        {
            PixelPoint copied = point.Offset(-offset.X, -offset.Y);
            if (source.Contains(copied))
            {
                SetIfAllowed(buffer, selection, point, source[copied.X, copied.Y]);
            }
        }
    }

    /// <summary>Fills the allowed area of an image with one color.</summary>
    /// <param name="buffer">The image to fill.</param>
    /// <param name="selection">The optional area to fill, or null to fill the whole image.</param>
    /// <param name="color">The color to use.</param>
    public static void Fill(PixelBuffer buffer, SelectionMask? selection, Rgba color)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        for (int y = 0; y < buffer.Height; y++)
        {
            FillRow(buffer, selection, color, y);
        }
    }

    private static void FillRow(PixelBuffer buffer, SelectionMask? selection, Rgba color, int y)
    {
        for (int x = 0; x < buffer.Width; x++)
        {
            if (IsSelectionAllowed(selection, new PixelPoint(x, y)))
            {
                buffer[x, y] = color;
            }
        }
    }

    private static bool IsSelectionAllowed(SelectionMask? selection, PixelPoint point) =>
        selection is null || selection.Contains(point);

    /// <summary>Changes pixels whose colors are close to a target color.</summary>
    /// <param name="buffer">The image to recolor.</param>
    /// <param name="selection">The optional area where recoloring is allowed.</param>
    /// <param name="target">The color to find.</param>
    /// <param name="replacement">The color to use instead.</param>
    /// <param name="tolerance">How closely a pixel color must match the target color.</param>
    public static void Recolor(
        PixelBuffer buffer,
        SelectionMask? selection,
        Rgba target,
        Rgba replacement,
        int tolerance)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        ValidateTolerance(tolerance);
        for (int y = 0; y < buffer.Height; y++)
        {
            RecolorRow(buffer, selection, target, replacement, tolerance, y);
        }
    }

    private static void RecolorRow(
        PixelBuffer buffer,
        SelectionMask? selection,
        Rgba target,
        Rgba replacement,
        int tolerance,
        int y)
    {
        for (int x = 0; x < buffer.Width; x++)
        {
            PixelPoint point = new(x, y);
            if (ShouldRecolor(buffer, selection, target, tolerance, point))
            {
                buffer[x, y] = replacement;
            }
        }
    }

    private static void ValidateTolerance(int tolerance)
    {
        if (tolerance is < 0 or > 255)
        {
            throw new ArgumentOutOfRangeException(nameof(tolerance));
        }
    }

    private static bool ShouldRecolor(
        PixelBuffer buffer,
        SelectionMask? selection,
        Rgba target,
        int tolerance,
        PixelPoint point) =>
        IsSelectionAllowed(selection, point) && target.Difference(buffer[point.X, point.Y]) <= tolerance;

    /// <summary>Fills an image with a gradient, mixing dots of palette colors where the exact color is missing.</summary>
    /// <param name="buffer">The image to draw on.</param>
    /// <param name="selection">The optional area where drawing is allowed.</param>
    /// <param name="start">The point where the first color begins.</param>
    /// <param name="end">The point where the second color ends.</param>
    /// <param name="first">The color at the starting point.</param>
    /// <param name="second">The color at the ending point.</param>
    /// <param name="palette">The colors that may be used.</param>
    public static void DrawLinearGradient(
        PixelBuffer buffer,
        SelectionMask? selection,
        PixelPoint start,
        PixelPoint end,
        Rgba first,
        Rgba second,
        ColorPalette palette)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        ArgumentNullException.ThrowIfNull(palette);
        var blend = new DitheredBlend(first, second, palette);
        for (int y = 0; y < buffer.Height; y++)
        {
            DrawLinearGradientRow(buffer, selection, start, end, blend, y);
        }
    }

    private static void DrawLinearGradientRow(
        PixelBuffer buffer,
        SelectionMask? selection,
        PixelPoint start,
        PixelPoint end,
        DitheredBlend blend,
        int y)
    {
        double deltaX = end.X - start.X;
        double deltaY = end.Y - start.Y;
        double lengthSquared = deltaX * deltaX + deltaY * deltaY;
        for (int x = 0; x < buffer.Width; x++)
        {
            var point = new PixelPoint(x, y);
            if (IsSelectionAllowed(selection, point))
            {
                double amount = GetGradientAmount(x, y, start, deltaX, deltaY, lengthSquared);
                buffer[x, y] = blend.GetColor(point, amount);
            }
        }
    }

    private static double GetGradientAmount(
        int x,
        int y,
        PixelPoint start,
        double deltaX,
        double deltaY,
        double lengthSquared) =>
        lengthSquared == 0
            ? 0
            : Math.Clamp(((x - start.X) * deltaX + (y - start.Y) * deltaY) / lengthSquared, 0, 1);

    /// <summary>Draws a rectangle or ellipse on an image.</summary>
    /// <param name="buffer">The image to draw on.</param>
    /// <param name="bounds">The area occupied by the shape.</param>
    /// <param name="shape">The kind of shape to draw.</param>
    /// <param name="filled">true to fill the shape; false to draw only its outline.</param>
    /// <param name="color">The color of the shape.</param>
    /// <param name="selection">The optional area where drawing is allowed.</param>
    /// <param name="brushSize">The thickness of the outline, which grows inwards from the edge of the area.</param>
    public static void DrawShape(
        PixelBuffer buffer,
        PixelRectangle bounds,
        EditorShapeKind shape,
        bool filled,
        Rgba color,
        SelectionMask? selection = null,
        int brushSize = 1)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        ValidateBrushSize(brushSize);
        if (!Enum.IsDefined(typeof(EditorShapeKind), shape))
        {
            throw new ArgumentOutOfRangeException(nameof(shape));
        }

        PixelRectangle visible = bounds.Intersect(new PixelRectangle(0, 0, buffer.Width, buffer.Height));
        SelectionMask mask = CreateShapeMask(buffer, visible, shape);

        // The innermost ring of an outline is the edge of this smaller shape; only what is inside that stays empty.
        SelectionMask? inner = filled ? null : CreateShapeMask(buffer, Shrink(visible, brushSize - 1), shape);
        for (int y = 0; y < buffer.Height; y++)
        {
            DrawShapeRow(buffer, selection, mask, inner, color, y);
        }
    }

    private static PixelRectangle Shrink(PixelRectangle bounds, int amount) => new(
        bounds.X + amount,
        bounds.Y + amount,
        Math.Max(0, bounds.Width - 2 * amount),
        Math.Max(0, bounds.Height - 2 * amount));

    private static void DrawShapeRow(
        PixelBuffer buffer,
        SelectionMask? selection,
        SelectionMask mask,
        SelectionMask? inner,
        Rgba color,
        int y)
    {
        for (int x = 0; x < buffer.Width; x++)
        {
            if (ShouldDrawShape(mask, inner, x, y))
            {
                SetIfAllowed(buffer, selection, new PixelPoint(x, y), color);
            }
        }
    }

    private static SelectionMask CreateShapeMask(PixelBuffer buffer, PixelRectangle bounds, EditorShapeKind shape) =>
        shape == EditorShapeKind.Rectangle
            ? SelectionTools.FromRectangle(buffer.Width, buffer.Height, bounds)
            : SelectionTools.FromEllipse(buffer.Width, buffer.Height, bounds);

    private static bool ShouldDrawShape(SelectionMask mask, SelectionMask? inner, int x, int y)
    {
        if (!mask.Contains(new PixelPoint(x, y)))
        {
            return false;
        }

        return inner is null || !inner.Contains(new PixelPoint(x, y)) || IsBoundary(inner, x, y);
    }

    private static bool IsBoundary(SelectionMask mask, int x, int y)
    {
        return !mask.Contains(new PixelPoint(x - 1, y)) ||
               !mask.Contains(new PixelPoint(x + 1, y)) ||
               !mask.Contains(new PixelPoint(x, y - 1)) ||
               !mask.Contains(new PixelPoint(x, y + 1));
    }

    private static void SetIfAllowed(
        PixelBuffer buffer,
        SelectionMask? selection,
        PixelPoint point,
        Rgba color)
    {
        if (!buffer.Contains(point) || (selection is not null && !selection.Contains(point)))
        {
            return;
        }

        buffer[point.X, point.Y] = color;
    }
}
