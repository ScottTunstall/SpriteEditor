using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Core.Palettes;

/// <summary>Makes room in a palette for the colours of an image that is being added to another.</summary>
public static class PaletteMerger
{
    /// <summary>Replaces palette entries that neither image uses with the new colours, as far as they fit.</summary>
    /// <param name="palette">The palette to start from.</param>
    /// <param name="image">The image that the palette belongs to.</param>
    /// <param name="added">The image being added.</param>
    /// <returns>A palette of the same size. Entries in use keep their places.</returns>
    public static ColourPalette Merge(ColourPalette palette, IReadOnlyPixelBuffer image, IReadOnlyPixelBuffer added)
    {
        ArgumentNullException.ThrowIfNull(palette);
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(added);
        var missing = new Queue<Rgba>(palette.FindMissingColours(added));
        HashSet<Rgba> needed = [.. image.DistinctColours(), .. added.DistinctColours()];
        PaletteEntry[] entries = palette.Entries.ToArray();
        for (int index = 0; index < entries.Length && missing.Count > 0; index++)
        {
            // Removing each colour once it is found means that any repeats of it count as unused.
            if (!needed.Remove(entries[index].Colour))
            {
                entries[index] = CreateEntry(missing.Dequeue(), index);
            }
        }

        return new ColourPalette(palette.Name, entries);
    }

    /// <summary>Adds the new colours to the end of the palette, as far as they fit.</summary>
    /// <param name="palette">The palette to start from.</param>
    /// <param name="added">The image being added.</param>
    /// <returns>The longer palette. Existing entries keep their places.</returns>
    public static ColourPalette Extend(ColourPalette palette, IReadOnlyPixelBuffer added)
    {
        ArgumentNullException.ThrowIfNull(palette);
        int count = palette.Entries.Count;
        IEnumerable<PaletteEntry> extra = palette.FindMissingColours(added)
            .Take(ColourPalette.MaximumColours - count)
            .Select((colour, index) => CreateEntry(colour, count + index));
        return new ColourPalette(palette.Name, palette.Entries.Concat(extra));
    }

    private static PaletteEntry CreateEntry(Rgba colour, int index) => new(colour, $"Colour {index + 1}");
}
