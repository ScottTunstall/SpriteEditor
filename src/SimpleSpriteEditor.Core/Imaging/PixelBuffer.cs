using SimpleSpriteEditor.Core.Geometry;

namespace SimpleSpriteEditor.Core.Imaging;

/// <summary>A row-major, mutable RGBA pixel buffer.</summary>
public sealed class PixelBuffer
{
    private readonly Rgba[] _pixels;

    public PixelBuffer(int width, int height)
        : this(width, height, Rgba.Transparent)
    {
    }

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

    public Rgba[] ToArray() => (Rgba[])_pixels.Clone();

    public PixelBuffer Clone()
    {
        var clone = new PixelBuffer(Width, Height);
        Array.Copy(_pixels, clone._pixels, _pixels.Length);
        return clone;
    }

    public void CopyFrom(PixelBuffer source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (source.Width != Width || source.Height != Height)
        {
            throw new ArgumentException("Source and destination dimensions must match.", nameof(source));
        }

        Array.Copy(source._pixels, _pixels, _pixels.Length);
    }

    private void Fill(Rgba color) => Array.Fill(_pixels, color);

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
