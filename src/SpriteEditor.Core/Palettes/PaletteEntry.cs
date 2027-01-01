using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Core.Palettes;

/// <summary>Describes one color in a palette.</summary>
/// <param name="Color">The color value.</param>
/// <param name="Name">The name shown for the color.</param>
public sealed record PaletteEntry(Rgba Color, string Name);
