using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Core.Palettes;

/// <summary>An immutable, ordered collection of palette colors.</summary>
public sealed class ColorPalette
{
    private readonly Rgba[] _solidColors;

    /// <summary>Creates a palette containing the supplied colors.</summary>
    /// <param name="name">The name of the palette.</param>
    /// <param name="entries">The colors to include in the palette.</param>
    public ColorPalette(string? name, IEnumerable<PaletteEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        PaletteEntry[] materialized = entries.ToArray();
        if (materialized.Length == 0)
        {
            throw new ArgumentException("A palette must contain at least one color.", nameof(entries));
        }

        if (materialized.Length > 256)
        {
            throw new ArgumentException("A palette cannot contain more than 256 colors.", nameof(entries));
        }

        Name = string.IsNullOrWhiteSpace(name) ? "Palette" : name.Trim();
        Entries = Array.AsReadOnly(materialized);
        _solidColors = materialized.Select(entry => entry.Color).Where(color => color.A > 0).Distinct().ToArray();
    }

    public string Name { get; }
    public IReadOnlyList<PaletteEntry> Entries { get; }

    /// <summary>Finds the palette color that looks most like another color.</summary>
    /// <param name="color">The color to match.</param>
    /// <returns>The closest color. Transparent is always available, and is never used in place of a solid color unless the
    /// palette has no solid colors.</returns>
    public Rgba GetClosest(Rgba color) =>
        color.A == 0 || _solidColors.Length == 0
            ? Rgba.Transparent
            : _solidColors.MinBy(candidate => candidate.GetSquaredDistance(color));

    /// <summary>Copies an image, changing each color to the closest one in the palette.</summary>
    /// <param name="pixels">The image to copy.</param>
    /// <returns>A new image that uses only palette colors and transparent.</returns>
    public PixelBuffer Apply(PixelBuffer pixels)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        Dictionary<Rgba, Rgba> closest = pixels.ToArray().Distinct().ToDictionary(color => color, GetClosest);
        var result = new PixelBuffer(pixels.Width, pixels.Height);
        for (int y = 0; y < pixels.Height; y++)
        {
            for (int x = 0; x < pixels.Width; x++)
            {
                result[x, y] = closest[pixels[x, y]];
            }
        }

        return result;
    }
}
