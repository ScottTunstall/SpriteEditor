using SpriteEditor.Core.Palettes;
using SpriteEditor.Dialogs;
using SpriteEditor.Infrastructure;

namespace SpriteEditor;

// Remembers the palette file applied to each recent sprite, and offers it when the sprite is opened again.
public sealed partial class MainForm
{
    private readonly SpritePaletteStore _spritePalettes = new();
    private string? _loadedPalettePath;

    // The palette belongs to the sprite being edited when it was loaded, not to every open sprite.
    private void RememberPalette(SpritePalette? palette)
    {
        _loadedPalettePath = palette?.Path;
        if (ActiveTab is { } tab)
        {
            SetSpritePalette(tab, palette);
        }
    }

    private void SetSpritePalette(DocumentTab tab, SpritePalette? palette)
    {
        tab.Palette = palette;
        if (tab.Document.FilePath is { } spritePath)
        {
            _spritePalettes.Set(spritePath, palette);
        }
    }

    private void OfferRememberedPalette(string spritePath)
    {
        if (ActiveTab is not { } tab || _spritePalettes.Find(spritePath) is not { } palette)
        {
            return;
        }

        tab.Palette = palette;
        if (!IsSettled(palette))
        {
            OfferPalette(tab, Path.GetFileName(spritePath), palette);
        }
    }

    private bool IsSettled(SpritePalette palette) =>
        palette.Choice == PaletteLoadChoice.Never ||
        string.Equals(palette.Path, _loadedPalettePath, StringComparison.OrdinalIgnoreCase);

    private void OfferPalette(DocumentTab tab, string spriteName, SpritePalette palette)
    {
        if (!File.Exists(palette.Path))
        {
            // Say so once; asking about it every time would be no use.
            SetSpritePalette(tab, null);
            ShowPaletteMissing(spriteName, palette.Path);
        }
        else if (palette.Choice == PaletteLoadChoice.Always)
        {
            LoadPalette(palette.Path, palette.Choice);
        }
        else
        {
            AskToLoadPalette(tab, spriteName, palette.Path);
        }
    }

    private void AskToLoadPalette(DocumentTab tab, string spriteName, string palettePath)
    {
        PaletteAnswer answer = PalettePrompt.Show(this, spriteName, palettePath);
        if (answer.Load)
        {
            LoadPalette(palettePath, answer.Choice);
        }
        else
        {
            SetSpritePalette(tab, new SpritePalette(palettePath, answer.Choice));
        }
    }

    private void ShowPaletteMissing(string spriteName, string palettePath) =>
        MessageBox.Show(
            this,
            $"{spriteName} was last used with this palette, but the file can no longer be found:\n\n{palettePath}",
            "Palette not found",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);

    // Only sprites in the recent list are remembered, so clearing that list clears their palettes too.
    private void UpdateRecentFiles()
    {
        _spritePalettes.KeepOnly(_recentFiles.Files);
        RefreshRecentFiles();
    }
}
