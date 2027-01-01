namespace SimpleSpriteEditor.Core.Geometry;

/// <summary>An integer coordinate in image space.</summary>
public readonly record struct PixelPoint(int X, int Y)
{
    public static PixelPoint Zero => new(0, 0);

    public PixelPoint Offset(int deltaX, int deltaY) => new(X + deltaX, Y + deltaY);
}
