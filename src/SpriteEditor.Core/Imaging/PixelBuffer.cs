using SpriteEditor.Core.Geometry;

namespace SpriteEditor.Core.Imaging;

/// <summary>A row-major, mutable RGBA pixel buffer.</summary>
public sealed class PixelBuffer : IReadOnlyPixelBuffer
{
    private readonly Rgba[] _pixels;

    /// <summary>Creates an empty pixel buffer with transparent pixels.</summary>
    /// <param name="width">The number of pixels across the buffer.</param>
    /// <param name="height">The number of pixels down the buffer.</param>
    public PixelBuffer(int width, int height)
        : this(width, height, Rgba.Transparent)
    {
    }

    /// <summary>Creates a pixel buffer and fills it with one colour.</summary>
    /// <param name="width">The number of pixels across the buffer.</param>
    /// <param name="height">The number of pixels down the buffer.</param>
    /// <param name="fill">The colour used to fill the buffer.</param>
    public PixelBuffer(int width, int height, Rgba fill)
    {
        if (width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Image width must be positive.");
        }

        if (height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height), "Image height must be positive.");
        }

        Width = width;
        Height = height;
        _pixels = new Rgba[checked(width * height)];
        Fill(fill);
    }

    public int Width { get; }
    public int Height { get; }
    public int Length => _pixels.Length;

    public Rgba this[int x, int y]
    {
        get => _pixels[GetIndex(x, y)];
        set => _pixels[GetIndex(x, y)] = value;
    }

    public ReadOnlySpan<Rgba> Span => _pixels;

    /// <summary>Returns a copy of the pixels in row order.</summary>
    /// <returns>A new array containing the pixel values.</returns>
    public Rgba[] ToArray() => (Rgba[])_pixels.Clone();

    /// <summary>Lists each colour once, in the order the colours first appear.</summary>
    /// <returns>The colours used. Fully transparent pixels look the same, so they count as one colour.</returns>
    public IEnumerable<Rgba> DistinctColours() =>
        _pixels.Select(colour => colour.A == 0 ? Rgba.Transparent : colour).Distinct();

    /// <summary>Creates an independent copy of the buffer.</summary>
    /// <returns>A copy with the same dimensions and pixels.</returns>
    public PixelBuffer Clone()
    {
        var clone = new PixelBuffer(Width, Height);
        Array.Copy(_pixels, clone._pixels, _pixels.Length);
        return clone;
    }

    /// <summary>Replaces the pixels in this buffer with pixels from another buffer.</summary>
    /// <param name="source">The buffer to copy pixels from.</param>
    public void CopyFrom(PixelBuffer source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (source.Width != Width || source.Height != Height)
        {
            throw new ArgumentException("Source and destination dimensions must match.", nameof(source));
        }

        Array.Copy(source._pixels, _pixels, _pixels.Length);
    }

    private void Fill(Rgba colour) => Array.Fill(_pixels, colour);

    /// <summary>Checks whether a point is inside the buffer.</summary>
    /// <param name="point">The point to check.</param>
    /// <returns>true when the point is inside the buffer; otherwise, false.</returns>
    public bool Contains(PixelPoint point) =>
        point.X >= 0 && point.X < Width && point.Y >= 0 && point.Y < Height;

    private int GetIndex(int x, int y)
    {
        ValidateCoordinate(x, Width, nameof(x));
        ValidateCoordinate(y, Height, nameof(y));
        return y * Width + x;
    }

    private static void ValidateCoordinate(int value, int maximum, string parameterName)
    {
        if (value < 0 || value >= maximum)
        {
            throw new ArgumentOutOfRangeException(parameterName);
        }
    }
}
