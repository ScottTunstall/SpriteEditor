using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Core.Palettes;

/// <summary>Makes room in a palette for the colors of an image that is being added to another.</summary>
public static class PaletteMerger
{
    /// <summary>Replaces palette entries that neither image uses with the new colors, as far as they fit.</summary>
    /// <param name="palette">The palette to start from.</param>
    /// <param name="image">The image that the palette belongs to.</param>
    /// <param name="added">The image being added.</param>
    /// <returns>A palette of the same size. Entries in use keep their places.</returns>
    public static ColorPalette Merge(ColorPalette palette, IReadOnlyPixelBuffer image, IReadOnlyPixelBuffer added)
    {
        ArgumentNullException.ThrowIfNull(palette);
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(added);
        var missing = new Queue<Rgba>(palette.FindMissingColors(added));
        HashSet<Rgba> needed = [.. image.DistinctColors(), .. added.DistinctColors()];
        PaletteEntry[] entries = palette.Entries.ToArray();
        for (int index = 0; index < entries.Length && missing.Count > 0; index++)
        {
            // Removing each color once it is found means that any repeats of it count as unused.
            if (!needed.Remove(entries[index].Color))
            {
                entries[index] = CreateEntry(missing.Dequeue(), index);
            }
        }

        return new ColorPalette(palette.Name, entries);
    }

    /// <summary>Adds the new colors to the end of the palette, as far as they fit.</summary>
    /// <param name="palette">The palette to start from.</param>
    /// <param name="added">The image being added.</param>
    /// <returns>The longer palette. Existing entries keep their places.</returns>
    public static ColorPalette Extend(ColorPalette palette, IReadOnlyPixelBuffer added)
    {
        ArgumentNullException.ThrowIfNull(palette);
        int count = palette.Entries.Count;
        IEnumerable<PaletteEntry> extra = palette.FindMissingColors(added)
            .Take(ColorPalette.MaximumColors - count)
            .Select((color, index) => CreateEntry(color, count + index));
        return new ColorPalette(palette.Name, palette.Entries.Concat(extra));
    }

    private static PaletteEntry CreateEntry(Rgba color, int index) => new(color, $"Color {index + 1}");
}
