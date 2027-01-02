using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Core.Palettes;

/// <summary>Describes one colour in a palette.</summary>
/// <param name="Colour">The colour value.</param>
/// <param name="Name">The name shown for the colour.</param>
public sealed record PaletteEntry(Rgba Colour, string Name);
