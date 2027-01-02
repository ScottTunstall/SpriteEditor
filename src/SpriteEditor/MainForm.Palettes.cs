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
            GivePalette(ChooseOwnPalette(tab.Canvas.Palette, tab.Document.Pixels));
        }
    }

    private static bool IsPaletteLoaded(DocumentTab tab) =>
        tab.Palette is { } palette &&
        string.Equals(palette.Path, tab.LoadedPalettePath, StringComparison.OrdinalIgnoreCase);

    // Without this, the colors already in the image might not be available for drawing. The default palette
    // is used if it has them all, so that a nearly blank image does not end up with only one or two colors.
    private static ColorPalette ChooseOwnPalette(ColorPalette inUse, PixelBuffer pixels) =>
        inUse.HasAllColors(pixels) ? inUse : DefaultPalette.ChooseFor(pixels);

    // Gives the active image, which has just been opened, a palette that did not come from a file.
    private void GivePalette(ColorPalette palette)
    {
        if (ActiveTab is not { } tab || ReferenceEquals(palette, tab.Canvas.Palette))
        {
            return;
        }

        // A palette that the user turned down stays remembered, but one being replaced does not.
        if (IsPaletteLoaded(tab))
        {
            tab.Palette = null;
        }

        tab.LoadedPalettePath = null;
        ApplyPalette(palette);

        // The colors chosen for the previous image mean nothing here.
        tab.Canvas.SetColors(Rgba.Black, Rgba.White);
        ShowPalette(tab.Canvas);
    }

    // The palette no longer matches the file it came from, so the image must not be linked to that file.
    private void UseEditedPalette(ColorPalette palette)
    {
        if (!ReferenceEquals(palette, _canvas.Palette))
        {
            ApplyPalette(palette);
            RememberPalette(null);
        }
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
