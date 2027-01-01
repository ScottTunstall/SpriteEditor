namespace SpriteEditor.Core.Imaging;

/// <summary>A non-premultiplied 8-bit red, green, blue, and alpha value.</summary>
public readonly record struct Rgba(byte R, byte G, byte B, byte A)
{
    public static Rgba Transparent => new(0, 0, 0, 0);
    public static Rgba Black => new(0, 0, 0, 255);
    public static Rgba White => new(255, 255, 255, 255);

    public static Rgba FromArgb(int argb) => new(
        (byte)(argb >> 16),
        (byte)(argb >> 8),
        (byte)argb,
        (byte)(argb >> 24));

    public int ToArgb() =>
        (A << 24) | (R << 16) | (G << 8) | B;

    public Rgba WithAlpha(byte alpha) => this with { A = alpha };

    /// <summary>
    /// Returns the largest channel difference, including alpha. Fully transparent colors look the same,
    /// so they do not differ whatever RGB they carry.
    /// </summary>
    public int Difference(Rgba other) => (A | other.A) == 0 ? 0 : Math.Max(
        Math.Max(Math.Abs(R - other.R), Math.Abs(G - other.G)),
        Math.Max(Math.Abs(B - other.B), Math.Abs(A - other.A)));
}
