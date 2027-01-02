using SpriteEditor.Core.Palettes;

namespace SpriteEditor.Infrastructure;

/// <summary>Keeps the per-user record of which palette file was last applied to each recent sprite.</summary>
public sealed class SpritePaletteStore
{
    private readonly string _path;
    private readonly SpritePaletteLinks _links;

    /// <summary>Creates the record and loads its saved entries.</summary>
    /// <param name="path">The location of the record.</param>
    public SpritePaletteStore(string path)
    {
        _path = path;
        _links = new SpritePaletteLinks(SettingsFile.Load<Dictionary<string, SpritePalette>>(_path));
    }

    /// <summary>The remembered palettes, by the full path of the sprite.</summary>
    public IReadOnlyDictionary<string, SpritePalette> Links => _links.Links;

    /// <summary>Finds the palette last applied to a sprite.</summary>
    /// <param name="sprite">The path of the sprite.</param>
    /// <returns>The palette, or null if none is remembered.</returns>
    public SpritePalette? Find(string sprite) => _links.Find(sprite);

    /// <summary>Remembers the palette applied to a sprite.</summary>
    /// <param name="sprite">The path of the sprite.</param>
    /// <param name="palette">The palette, or null to forget the sprite's palette.</param>
    public void Set(string sprite, SpritePalette? palette) => SaveIf(_links.Set(sprite, palette));

    /// <summary>Forgets the palettes of every sprite that is not listed.</summary>
    /// <param name="sprites">The full paths of the sprites to keep.</param>
    public void KeepOnly(IEnumerable<string> sprites) => SaveIf(_links.KeepOnly(sprites));

    private void SaveIf(bool changed)
    {
        if (changed)
        {
            SettingsFile.Save(_path, _links.Links);
        }
    }
}
