using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;

namespace SpriteEditor.Core.History;

/// <summary>A change of palette that belongs to an edit, and is undone and redone with it.</summary>
/// <param name="From">The palette being replaced.</param>
/// <param name="To">The palette that takes its place.</param>
public sealed record PaletteSwap(ColorPalette From, ColorPalette To)
{
    /// <summary>Gets the change that undoes this one.</summary>
    /// <returns>The opposite change.</returns>
    public PaletteSwap Reverse() => this with { From = To, To = From };

    /// <summary>Finds the color that takes the place of another one.</summary>
    /// <param name="color">A color from the palette being replaced.</param>
    /// <returns>The color at the same position in the other palette, or the same color if it is in neither.</returns>
    public Rgba Replace(Rgba color)
    {
        int index = From.Entries.Select(entry => entry.Color).ToList().IndexOf(color);
        return index >= 0 && index < To.Entries.Count ? To.Entries[index].Color : color;
    }
}

/// <summary>Carries a change of palette that was undone or redone.</summary>
/// <param name="swap">The change to make now.</param>
public sealed class PaletteSwapEventArgs(PaletteSwap swap) : EventArgs
{
    public PaletteSwap Swap { get; } = swap;
}
