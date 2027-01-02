using System.Text.Json.Serialization;

namespace SpriteEditor.Core.Palettes;

/// <summary>What to do about a sprite's remembered palette when the sprite is opened.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<PaletteLoadChoice>))]
public enum PaletteLoadChoice
{
    Ask,
    Always,
    Never
}

/// <summary>The palette file last applied to a sprite.</summary>
/// <param name="Path">The path of the palette file.</param>
/// <param name="Choice">Whether to load it, or ask, when the sprite is opened.</param>
public sealed record SpritePalette(string Path, PaletteLoadChoice Choice = PaletteLoadChoice.Ask);
