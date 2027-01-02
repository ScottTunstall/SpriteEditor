namespace SpriteEditor.Core.Imaging;

/// <summary>An 8-bit red, green, and blue colour that is either solid or fully transparent, never in between.</summary>
/// <param name="R">The red channel.</param>
/// <param name="G">The green channel.</param>
/// <param name="B">The blue channel.</param>
/// <param name="A">The alpha channel. Values below 128 become 0, fully transparent; the rest become 255, solid.</param>
public readonly record struct Rgba(byte R, byte G, byte B, byte A)
{
    // Every colour passes through here, so no file, paste, or tool can bring in a partly transparent pixel.
    public byte A { get; init => field = ToSolidOrTransparent(value); } = ToSolidOrTransparent(A);

    public static Rgba Transparent => new(0, 0, 0, 0);
    public static Rgba Black => new(0, 0, 0, 255);
    public static Rgba White => new(255, 255, 255, 255);

    /// <summary>Creates a colour from a 32-bit integer that uses the Windows colour format.</summary>
    /// <param name="argb">The colour value to convert.</param>
    /// <returns>The converted colour.</returns>
    public static Rgba FromArgb(int argb) => new(
        (byte)(argb >> 16),
        (byte)(argb >> 8),
        (byte)argb,
        (byte)(argb >> 24));

    /// <summary>Converts the colour to a 32-bit integer that uses the Windows colour format.</summary>
    /// <returns>The converted colour value.</returns>
    public int ToArgb() =>
        (A << 24) | (R << 16) | (G << 8) | B;

    private static byte ToSolidOrTransparent(byte alpha) => alpha < 128 ? byte.MinValue : byte.MaxValue;

    /// <summary>Returns a solid or fully transparent copy of the colour.</summary>
    /// <param name="alpha">The new alpha value. Values below 128 make the colour transparent; the rest make it solid.</param>
    /// <returns>The colour with the new alpha value.</returns>
    public Rgba WithAlpha(byte alpha) => this with { A = alpha };

    /// <summary>
    /// Measures how different two colours are by finding the largest difference between their colour channels.
    /// Fully transparent colours are treated as the same colour, regardless of their hidden colour values.
    /// </summary>
    /// <param name="other">The colour to compare with.</param>
    /// <returns>The largest channel difference, from zero to 255.</returns>
    public int Difference(Rgba other) => (A | other.A) == 0 ? 0 : Math.Max(
        Math.Max(Math.Abs(R - other.R), Math.Abs(G - other.G)),
        Math.Max(Math.Abs(B - other.B), Math.Abs(A - other.A)));

    /// <summary>Measures how far apart two colours are, for finding the closest of several.</summary>
    /// <param name="other">The colour to compare with.</param>
    /// <returns>The square of the distance between the red, green, and blue channels.</returns>
    internal int GetSquaredDistance(Rgba other)
    {
        int red = R - other.R;
        int green = G - other.G;
        int blue = B - other.B;
        return red * red + green * green + blue * blue;
    }
}
