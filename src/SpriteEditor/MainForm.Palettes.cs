using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;
using SpriteEditor.Dialogs;
using SpriteEditor.Infrastructure;

namespace SpriteEditor;

// Gives each opened sprite a palette: the file it was last used with, or else its own colors.
public sealed partial class MainForm
{
    private static readonly ColorPalette DefaultPalette = CreateDefaultPalette();
    private readonly SpritePaletteStore _spritePalettes = new();

    // The palette belongs to the sprite being edited when it was loaded, not to every open sprite.
    private void RememberPalette(SpritePalette? palette)
    {
        if (ActiveTab is { } tab)
        {
            tab.LoadedPalettePath = palette?.Path;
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

    private SpritePalette? GetPaletteInUse() =>
        ActiveTab?.LoadedPalettePath is { } path ? new SpritePalette(path) : null;

    private void ChoosePalette(DocumentTab tab, string spritePath)
    {
        tab.Palette = _spritePalettes.Find(spritePath);
        if (tab.Palette is { Choice: not PaletteLoadChoice.Never } palette && !IsPaletteLoaded(tab))
        {
            OfferPalette(tab, Path.GetFileName(spritePath), palette);
        }

        if (!IsPaletteLoaded(tab))
        {
            UseOwnColors(tab);
        }
    }

    private static bool IsPaletteLoaded(DocumentTab tab) =>
        tab.Palette is { } palette &&
        string.Equals(palette.Path, tab.LoadedPalettePath, StringComparison.OrdinalIgnoreCase);

    // Without this, the colors already in the image might not be available for drawing. The default palette
    // is used if it has them all, so that a nearly blank image does not end up with only one or two colors.
    private void UseOwnColors(DocumentTab tab)
    {
        if (tab.Canvas.Palette.HasAllColors(tab.Document.Pixels))
        {
            return;
        }

        // A palette that the user turned down stays remembered, but one being replaced does not.
        if (IsPaletteLoaded(tab))
        {
            tab.Palette = null;
        }

        tab.LoadedPalettePath = null;
        ApplyPalette(DefaultPalette.ChooseFor(tab.Document.Pixels));

        // The colors chosen for the previous image mean nothing here.
        tab.Canvas.SetColors(Rgba.Black, Rgba.White);
        ShowPalette(tab.Canvas);
    }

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
