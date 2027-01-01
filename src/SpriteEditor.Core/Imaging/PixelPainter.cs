using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.Imaging;

/// <summary>Applies hard-edged colors to a buffer while respecting an optional selection.</summary>
public static class PixelPainter
{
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
        PixelRectangle area = GetBrushArea(point, brushSize);
        for (int y = area.Top; y < area.Bottom; y++)
        {
            for (int x = area.Left; x < area.Right; x++)
            {
                SetIfAllowed(buffer, selection, new PixelPoint(x, y), color);
            }
        }
    }

    /// <summary>
    /// Returns the square a brush covers. Odd sizes center on the point; even sizes have no center pixel,
    /// so they extend one pixel further right and down.
    /// </summary>
    public static PixelRectangle GetBrushArea(PixelPoint point, int brushSize)
    {
        ValidateBrushSize(brushSize);
        int offset = (brushSize - 1) / 2;
        return new PixelRectangle(point.X - offset, point.Y - offset, brushSize, brushSize);
    }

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

    public static void DrawLinearGradient(
        PixelBuffer buffer,
        SelectionMask? selection,
        PixelPoint start,
        PixelPoint end,
        Rgba first,
        Rgba second)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        for (int y = 0; y < buffer.Height; y++)
        {
            DrawLinearGradientRow(buffer, selection, start, end, first, second, y);
        }
    }

    private static void DrawLinearGradientRow(
        PixelBuffer buffer,
        SelectionMask? selection,
        PixelPoint start,
        PixelPoint end,
        Rgba first,
        Rgba second,
        int y)
    {
        double deltaX = end.X - start.X;
        double deltaY = end.Y - start.Y;
        double lengthSquared = deltaX * deltaX + deltaY * deltaY;
        for (int x = 0; x < buffer.Width; x++)
        {
            if (IsSelectionAllowed(selection, new PixelPoint(x, y)))
            {
                double amount = GetGradientAmount(x, y, start, deltaX, deltaY, lengthSquared);
                buffer[x, y] = LerpColor(first, second, amount);
            }
        }
    }

    private static Rgba LerpColor(Rgba first, Rgba second, double amount) =>
        new(
            Lerp(first.R, second.R, amount),
            Lerp(first.G, second.G, amount),
            Lerp(first.B, second.B, amount),
            Lerp(first.A, second.A, amount));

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

    public static void DrawShape(
        PixelBuffer buffer,
        PixelRectangle bounds,
        EditorShapeKind shape,
        bool filled,
        Rgba color,
        SelectionMask? selection = null)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        SelectionMask mask = CreateShapeMask(buffer, bounds, shape);
        for (int y = 0; y < buffer.Height; y++)
        {
            DrawShapeRow(buffer, selection, mask, filled, color, y);
        }
    }

    private static void DrawShapeRow(
        PixelBuffer buffer,
        SelectionMask? selection,
        SelectionMask mask,
        bool filled,
        Rgba color,
        int y)
    {
        for (int x = 0; x < buffer.Width; x++)
        {
            if (ShouldDrawShape(mask, filled, x, y))
            {
                SetIfAllowed(buffer, selection, new PixelPoint(x, y), color);
            }
        }
    }

    private static SelectionMask CreateShapeMask(PixelBuffer buffer, PixelRectangle bounds, EditorShapeKind shape) =>
        shape == EditorShapeKind.Rectangle
            ? SelectionTools.FromRectangle(buffer.Width, buffer.Height, bounds)
            : SelectionTools.FromEllipse(buffer.Width, buffer.Height, bounds);

    private static bool ShouldDrawShape(SelectionMask mask, bool filled, int x, int y)
    {
        if (!mask.Contains(new PixelPoint(x, y)))
        {
            return false;
        }

        return filled || IsBoundary(mask, x, y);
    }

    private static byte Lerp(byte first, byte second, double amount) =>
        (byte)Math.Round(first + (second - first) * amount);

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
