namespace SimpleSpriteEditor.Core.Geometry;

/// <summary>An integer rectangle with a half-open right and bottom edge.</summary>
public readonly record struct PixelRectangle
{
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

    public static PixelRectangle FromPoints(PixelPoint first, PixelPoint second)
    {
        int left = Math.Min(first.X, second.X);
        int top = Math.Min(first.Y, second.Y);
        int right = Math.Max(first.X, second.X);
        int bottom = Math.Max(first.Y, second.Y);
        return new PixelRectangle(left, top, right - left + 1, bottom - top + 1);
    }

    public bool Contains(PixelPoint point) =>
        point.X >= Left && point.X < Right && point.Y >= Top && point.Y < Bottom;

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

    public PixelRectangle Offset(int deltaX, int deltaY) => new(X + deltaX, Y + deltaY, Width, Height);
}
