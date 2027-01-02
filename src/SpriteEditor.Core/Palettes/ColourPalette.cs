using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Core.Palettes;

/// <summary>An immutable, ordered collection of palette colours.</summary>
public sealed class ColourPalette
{
    public const int MaximumColours = 256;

    private readonly Rgba[] _solidColours;
    private readonly HashSet<Rgba> _availableColours;

    /// <summary>Creates a palette containing the supplied colours.</summary>
    /// <param name="name">The name of the palette.</param>
    /// <param name="entries">The colours to include in the palette.</param>
    public ColourPalette(string? name, IEnumerable<PaletteEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        PaletteEntry[] materialized = entries.ToArray();
        if (materialized.Length == 0)
        {
            throw new ArgumentException("A palette must contain at least one colour.", nameof(entries));
        }

        if (materialized.Length > MaximumColours)
        {
            throw new ArgumentException("A palette cannot contain more than 256 colours.", nameof(entries));
        }

        Name = string.IsNullOrWhiteSpace(name) ? "Palette" : name.Trim();
        Entries = Array.AsReadOnly(materialized);
        _solidColours = materialized.Select(entry => entry.Colour).Where(colour => colour.A > 0).Distinct().ToArray();
        _availableColours = [.. _solidColours, Rgba.Transparent];
    }

    public string Name { get; }
    public IReadOnlyList<PaletteEntry> Entries { get; }

    /// <summary>Finds the palette colour that looks most like another colour.</summary>
    /// <param name="colour">The colour to match.</param>
    /// <returns>The closest colour. Transparent is always available, and is never used in place of a solid colour unless the
    /// palette has no solid colours.</returns>
    public Rgba GetClosest(Rgba colour) =>
        colour.A == 0 || _solidColours.Length == 0
            ? Rgba.Transparent
            : _solidColours.MinBy(candidate => candidate.GetSquaredDistance(colour));

    /// <summary>Copies the palette with one colour changed.</summary>
    /// <param name="index">The position of the colour to change.</param>
    /// <param name="colour">The new colour.</param>
    /// <returns>The changed palette. The other colours keep their places.</returns>
    public ColourPalette WithColour(int index, Rgba colour)
    {
        PaletteEntry[] entries = Entries.ToArray();
        entries[index] = new PaletteEntry(colour, $"#{colour.R:X2}{colour.G:X2}{colour.B:X2}");
        return new ColourPalette(Name, entries);
    }

    /// <summary>Checks whether an image could have been drawn with this palette.</summary>
    /// <param name="pixels">The image to check.</param>
    /// <returns>true when every colour is in the palette or transparent.</returns>
    public bool HasAllColours(IReadOnlyPixelBuffer pixels)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        return pixels.DistinctColours().All(_availableColours.Contains);
    }

    /// <summary>Lists the colours of an image that the palette lacks.</summary>
    /// <param name="pixels">The image to check.</param>
    /// <returns>Each missing colour once, starting with the one that covers the most pixels.</returns>
    public IReadOnlyList<Rgba> FindMissingColours(IReadOnlyPixelBuffer pixels)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        return pixels.ToArray()
            .Where(colour => colour.A > 0 && !_availableColours.Contains(colour))
            .GroupBy(colour => colour)
            .OrderByDescending(group => group.Count())
            .Select(group => group.Key)
            .ToArray();
    }

    /// <summary>Chooses a palette for an image: this one if it has every colour, or else the image's own colours.</summary>
    /// <param name="pixels">The image that needs a palette.</param>
    /// <returns>The palette. An image with too many colours to make a palette from also gets this one.</returns>
    public ColourPalette ChooseFor(IReadOnlyPixelBuffer pixels) =>
        HasAllColours(pixels) || pixels.DistinctColours().Skip(MaximumColours).Any()
            ? this
            : PaletteReader.FromPixels(pixels);

    /// <summary>Copies an image, changing its colours to ones in this palette, in which one colour has just been replaced.</summary>
    /// <param name="pixels">The image to copy.</param>
    /// <param name="replaced">The colour that was replaced.</param>
    /// <param name="replacement">The colour that took its place.</param>
    /// <returns>A new image. The replaced colour becomes its replacement, and others that are missing the closest one.</returns>
    public PixelBuffer Apply(IReadOnlyPixelBuffer pixels, Rgba replaced, Rgba replacement)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        PixelBuffer recoloured = pixels.Clone();
        if (!_availableColours.Contains(replaced))
        {
            PixelPainter.Recolour(recoloured, null, replaced, replacement);
        }

        return Apply(recoloured);
    }

    /// <summary>Copies an image, changing each colour to the closest one in the palette.</summary>
    /// <param name="pixels">The image to copy.</param>
    /// <returns>A new image that uses only palette colours and transparent.</returns>
    public PixelBuffer Apply(IReadOnlyPixelBuffer pixels)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        Dictionary<Rgba, Rgba> closest = pixels.ToArray().Distinct().ToDictionary(colour => colour, GetClosest);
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
