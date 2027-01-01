namespace SpriteEditor.Core.Geometry;

/// <summary>An integer rectangle with a half-open right and bottom edge.</summary>
public readonly record struct PixelRectangle
{
    /// <summary>Creates a rectangle with the given position and size.</summary>
    /// <param name="x">The horizontal position of the left edge.</param>
    /// <param name="y">The vertical position of the top edge.</param>
    /// <param name="width">The width of the rectangle.</param>
    /// <param name="height">The height of the rectangle.</param>
    public PixelRectangle(int x, int y, int width, int height)
    {
        if (width < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }

        if (height < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height));
        }

        X = x;
        Y = y;
        Width = width;
        Height = height;
    }

    public int X { get; }
    public int Y { get; }
    public int Width { get; }
    public int Height { get; }
    public int Left => X;
    public int Top => Y;
    public int Right => X + Width;
    public int Bottom => Y + Height;
    public bool IsEmpty => Width == 0 || Height == 0;

    /// <summary>Creates the smallest rectangle that contains both points.</summary>
    /// <param name="first">The first point.</param>
    /// <param name="second">The second point.</param>
    /// <returns>A rectangle containing both points.</returns>
    public static PixelRectangle FromPoints(PixelPoint first, PixelPoint second)
    {
        int left = Math.Min(first.X, second.X);
        int top = Math.Min(first.Y, second.Y);
        int right = Math.Max(first.X, second.X);
        int bottom = Math.Max(first.Y, second.Y);
        return new PixelRectangle(left, top, right - left + 1, bottom - top + 1);
    }

    /// <summary>Checks whether the rectangle contains a point.</summary>
    /// <param name="point">The point to check.</param>
    /// <returns>true when the point is inside the rectangle; otherwise, false.</returns>
    public bool Contains(PixelPoint point) =>
        point.X >= Left && point.X < Right && point.Y >= Top && point.Y < Bottom;

    /// <summary>Returns the area shared by this rectangle and another rectangle.</summary>
    /// <param name="other">The rectangle to compare with.</param>
    /// <returns>The shared area, or an empty rectangle when there is no shared area.</returns>
    public PixelRectangle Intersect(PixelRectangle other)
    {
        int left = Math.Max(Left, other.Left);
        int top = Math.Max(Top, other.Top);
        int right = Math.Min(Right, other.Right);
        int bottom = Math.Min(Bottom, other.Bottom);
        return right <= left || bottom <= top
            ? new PixelRectangle(left, top, 0, 0)
            : new PixelRectangle(left, top, right - left, bottom - top);
    }

    /// <summary>Returns a rectangle moved by the given horizontal and vertical distances.</summary>
    /// <param name="deltaX">The distance to move horizontally.</param>
    /// <param name="deltaY">The distance to move vertically.</param>
    /// <returns>The moved rectangle.</returns>
    public PixelRectangle Offset(int deltaX, int deltaY) => new(X + deltaX, Y + deltaY, Width, Height);
}
