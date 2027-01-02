namespace SpriteEditor.Core.Palettes;

/// <summary>Remembers which palette file was last applied to each sprite file.</summary>
public sealed class SpritePaletteLinks
{
    private readonly Dictionary<string, SpritePalette> _links = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Creates the links, starting with any that were saved earlier.</summary>
    /// <param name="links">The sprite paths, each with its palette.</param>
    public SpritePaletteLinks(IEnumerable<KeyValuePair<string, SpritePalette>> links)
    {
        ArgumentNullException.ThrowIfNull(links);
        foreach ((string sprite, SpritePalette palette) in links)
        {
            _links[sprite] = palette;
        }
    }

    public IReadOnlyDictionary<string, SpritePalette> Links => _links;

    /// <summary>Finds the palette last applied to a sprite.</summary>
    /// <param name="sprite">The path of the sprite.</param>
    /// <returns>The palette, or null if none is remembered.</returns>
    public SpritePalette? Find(string sprite) => _links.GetValueOrDefault(Path.GetFullPath(sprite));

    /// <summary>Remembers the palette applied to a sprite, replacing any earlier one.</summary>
    /// <param name="sprite">The path of the sprite.</param>
    /// <param name="palette">The palette, or null to forget the sprite's palette.</param>
    /// <returns>True if this changed what is remembered.</returns>
    public bool Set(string sprite, SpritePalette? palette)
    {
        string key = Path.GetFullPath(sprite);
        if (palette is null)
        {
            return _links.Remove(key);
        }

        SpritePalette value = palette with { Path = Path.GetFullPath(palette.Path) };
        bool changed = _links.GetValueOrDefault(key) != value;
        _links[key] = value;
        return changed;
    }

    /// <summary>Forgets the palettes of every sprite that is not listed.</summary>
    /// <param name="sprites">The full paths of the sprites to keep.</param>
    /// <returns>True if any sprite was forgotten.</returns>
    public bool KeepOnly(IEnumerable<string> sprites)
    {
        var kept = new HashSet<string>(sprites, StringComparer.OrdinalIgnoreCase);
        string[] forgotten = _links.Keys.Where(sprite => !kept.Contains(sprite)).ToArray();
        Array.ForEach(forgotten, sprite => _links.Remove(sprite));
        return forgotten.Length > 0;
    }
}
