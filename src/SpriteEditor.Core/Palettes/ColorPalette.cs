using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Core.Palettes;

/// <summary>An immutable, ordered collection of palette colors.</summary>
public sealed class ColorPalette
{
    public const int MaximumColors = 256;

    private readonly Rgba[] _solidColors;
    private readonly HashSet<Rgba> _availableColors;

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

        if (materialized.Length > MaximumColors)
        {
            throw new ArgumentException("A palette cannot contain more than 256 colors.", nameof(entries));
        }

        Name = string.IsNullOrWhiteSpace(name) ? "Palette" : name.Trim();
        Entries = Array.AsReadOnly(materialized);
        _solidColors = materialized.Select(entry => entry.Color).Where(color => color.A > 0).Distinct().ToArray();
        _availableColors = [.. _solidColors, Rgba.Transparent];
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

    /// <summary>Checks whether an image could have been drawn with this palette.</summary>
    /// <param name="pixels">The image to check.</param>
    /// <returns>true when every color is in the palette or transparent.</returns>
    public bool HasAllColors(IReadOnlyPixelBuffer pixels)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        return pixels.DistinctColors().All(_availableColors.Contains);
    }

    /// <summary>Lists the colors of an image that the palette lacks.</summary>
    /// <param name="pixels">The image to check.</param>
    /// <returns>Each missing color once, starting with the one that covers the most pixels.</returns>
    public IReadOnlyList<Rgba> FindMissingColors(IReadOnlyPixelBuffer pixels)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        return pixels.ToArray()
            .Where(color => color.A > 0 && !_availableColors.Contains(color))
            .GroupBy(color => color)
            .OrderByDescending(group => group.Count())
            .Select(group => group.Key)
            .ToArray();
    }

    /// <summary>Chooses a palette for an image: this one if it has every color, or else the image's own colors.</summary>
    /// <param name="pixels">The image that needs a palette.</param>
    /// <returns>The palette. An image with too many colors to make a palette from also gets this one.</returns>
    public ColorPalette ChooseFor(IReadOnlyPixelBuffer pixels) =>
        HasAllColors(pixels) || pixels.DistinctColors().Skip(MaximumColors).Any()
            ? this
            : PaletteReader.FromPixels(pixels);

    /// <summary>Copies an image, changing each color to the closest one in the palette.</summary>
    /// <param name="pixels">The image to copy.</param>
    /// <returns>A new image that uses only palette colors and transparent.</returns>
    public PixelBuffer Apply(IReadOnlyPixelBuffer pixels)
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
