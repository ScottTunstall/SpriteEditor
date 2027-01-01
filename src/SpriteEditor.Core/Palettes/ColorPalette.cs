namespace SpriteEditor.Core.Palettes;

/// <summary>An immutable, ordered collection of palette colors.</summary>
public sealed class ColorPalette
{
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
    }

    public string Name { get; }
    public IReadOnlyList<PaletteEntry> Entries { get; }
}
