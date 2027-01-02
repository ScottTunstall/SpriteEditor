using SpriteEditor.Core.Geometry;

namespace SpriteEditor.Core.Tools;

/// <summary>Works out the shape described by a drag.</summary>
internal static class DragGeometry
{
    private const double AngleStep = Math.PI / 12;

    /// <summary>Finds the rectangle between two corners.</summary>
    /// <param name="start">The corner where the drag started.</param>
    /// <param name="end">The corner it has reached.</param>
    /// <param name="modifiers">The keyboard choices. Constrain makes a square as large as the longer side.</param>
    /// <returns>The rectangle, including both corners.</returns>
    internal static PixelRectangle GetRectangle(PixelPoint start, PixelPoint end, DragModifiers modifiers)
    {
        if (!modifiers.HasFlag(DragModifiers.Constrain))
        {
            return PixelRectangle.FromPoints(start, end);
        }

        int deltaX = end.X - start.X;
        int deltaY = end.Y - start.Y;
        int size = Math.Max(Math.Abs(deltaX), Math.Abs(deltaY));
        return PixelRectangle.FromPoints(
            start,
            start.Offset(deltaX < 0 ? -size : size, deltaY < 0 ? -size : size));
    }

    /// <summary>Finds the end of a line.</summary>
    /// <param name="start">The point where the line starts.</param>
    /// <param name="end">The point the drag has reached.</param>
    /// <param name="modifiers">The keyboard choices. Constrain turns the line to the nearest 15 degrees.</param>
    /// <returns>The end of the line.</returns>
    internal static PixelPoint GetLineEnd(PixelPoint start, PixelPoint end, DragModifiers modifiers)
    {
        if (!modifiers.HasFlag(DragModifiers.Constrain))
        {
            return end;
        }

        int deltaX = end.X - start.X;
        int deltaY = end.Y - start.Y;
        double angle = Math.Round(Math.Atan2(deltaY, deltaX) / AngleStep) * AngleStep;
        int length = (int)Math.Round(Math.Sqrt(deltaX * deltaX + deltaY * deltaY));
        return start.Offset((int)Math.Round(Math.Cos(angle) * length), (int)Math.Round(Math.Sin(angle) * length));
    }
}
