namespace SpriteEditor.Core.Geometry;

/// <summary>An integer coordinate in image space.</summary>
/// <param name="X">The horizontal coordinate.</param>
/// <param name="Y">The vertical coordinate.</param>
public readonly record struct PixelPoint(int X, int Y)
{
    /// <summary>Gets the point at the origin.</summary>
    public static PixelPoint Zero => new(0, 0);

    /// <summary>Returns a point moved by the given horizontal and vertical distances.</summary>
    /// <param name="deltaX">The distance to move horizontally.</param>
    /// <param name="deltaY">The distance to move vertically.</param>
    /// <returns>The moved point.</returns>
    public PixelPoint Offset(int deltaX, int deltaY) => new(X + deltaX, Y + deltaY);
}
