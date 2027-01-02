using SpriteEditor.Core.Geometry;

namespace SpriteEditor.Core.Imaging;

/// <summary>Pixels that can be looked at but not changed.</summary>
public interface IReadOnlyPixelBuffer
{
    int Width { get; }
    int Height { get; }
    int Length { get; }
    Rgba this[int x, int y] { get; }
    ReadOnlySpan<Rgba> Span { get; }

    /// <summary>Checks whether a point is inside the buffer.</summary>
    /// <param name="point">The point to check.</param>
    /// <returns>true when the point is inside the buffer; otherwise, false.</returns>
    bool Contains(PixelPoint point);

    /// <summary>Returns a copy of the pixels in row order.</summary>
    /// <returns>A new array containing the pixel values.</returns>
    Rgba[] ToArray();

    /// <summary>Lists each color once, in the order the colors first appear.</summary>
    /// <returns>The colors used. Fully transparent pixels look the same, so they count as one color.</returns>
    IEnumerable<Rgba> DistinctColors();

    /// <summary>Creates an independent copy that can be changed.</summary>
    /// <returns>A copy with the same dimensions and pixels.</returns>
    PixelBuffer Clone();
}
