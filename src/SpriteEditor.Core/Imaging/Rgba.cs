namespace SpriteEditor.Core.Imaging;

/// <summary>A non-premultiplied 8-bit red, green, blue, and alpha value.</summary>
/// <param name="R">The red channel.</param>
/// <param name="G">The green channel.</param>
/// <param name="B">The blue channel.</param>
/// <param name="A">The alpha channel, where zero is fully transparent.</param>
public readonly record struct Rgba(byte R, byte G, byte B, byte A)
{
    public static Rgba Transparent => new(0, 0, 0, 0);
    public static Rgba Black => new(0, 0, 0, 255);
    public static Rgba White => new(255, 255, 255, 255);

    /// <summary>Creates a color from a 32-bit integer that uses the Windows color format.</summary>
    /// <param name="argb">The color value to convert.</param>
    /// <returns>The converted color.</returns>
    public static Rgba FromArgb(int argb) => new(
        (byte)(argb >> 16),
        (byte)(argb >> 8),
        (byte)argb,
        (byte)(argb >> 24));

    /// <summary>Converts the color to a 32-bit integer that uses the Windows color format.</summary>
    /// <returns>The converted color value.</returns>
    public int ToArgb() =>
        (A << 24) | (R << 16) | (G << 8) | B;

    /// <summary>Returns a copy of the color with a different level of transparency.</summary>
    /// <param name="alpha">The new alpha value, where zero is fully transparent.</param>
    /// <returns>The color with the new alpha value.</returns>
    public Rgba WithAlpha(byte alpha) => this with { A = alpha };

    /// <summary>
    /// Measures how different two colors are by finding the largest difference between their color channels.
    /// Fully transparent colors are treated as the same color, regardless of their hidden color values.
    /// </summary>
    /// <param name="other">The color to compare with.</param>
    /// <returns>The largest channel difference, from zero to 255.</returns>
    public int Difference(Rgba other) => (A | other.A) == 0 ? 0 : Math.Max(
        Math.Max(Math.Abs(R - other.R), Math.Abs(G - other.G)),
        Math.Max(Math.Abs(B - other.B), Math.Abs(A - other.A)));
}
