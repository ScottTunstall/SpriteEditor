using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;

namespace SpriteEditor.Core.History;

/// <summary>A change of palette that belongs to an edit, and is undone and redone with it.</summary>
/// <param name="From">The palette being replaced.</param>
/// <param name="To">The palette that takes its place.</param>
public sealed record PaletteSwap(ColourPalette From, ColourPalette To)
{
    /// <summary>Gets the change that undoes this one.</summary>
    /// <returns>The opposite change.</returns>
    public PaletteSwap Reverse() => this with { From = To, To = From };

    /// <summary>Finds the colour that takes the place of another one.</summary>
    /// <param name="colour">A colour from the palette being replaced.</param>
    /// <returns>The colour at the same position in the other palette, or the same colour if it is in neither.</returns>
    public Rgba Replace(Rgba colour)
    {
        int index = From.Entries.Select(entry => entry.Colour).ToList().IndexOf(colour);
        return index >= 0 && index < To.Entries.Count ? To.Entries[index].Colour : colour;
    }
}

/// <summary>Carries a change of palette that was undone or redone.</summary>
/// <param name="swap">The change to make now.</param>
public sealed class PaletteSwapEventArgs(PaletteSwap swap) : EventArgs
{
    public PaletteSwap Swap { get; } = swap;
}
