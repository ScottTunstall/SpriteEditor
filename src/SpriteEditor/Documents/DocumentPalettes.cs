using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;
using SpriteEditor.Dialogs;
using SpriteEditor.Infrastructure;

namespace SpriteEditor.Documents;

/// <summary>Gives each open image a palette: the file it was last used with, or else its own colors.</summary>
public sealed class DocumentPalettes
{
    private readonly DocumentWorkspace _workspace;
    private readonly IEditorDialogs _dialogs;
    private readonly SpritePaletteStore _links;
    private readonly RecentFilesStore _recent;

    /// <summary>Creates the palette commands.</summary>
    /// <param name="workspace">The open images.</param>
    /// <param name="dialogs">The dialogs to ask questions with.</param>
    /// <param name="links">The record of which palette each sprite was last used with.</param>
    /// <param name="recent">The list of recent palette files.</param>
    public DocumentPalettes(
        DocumentWorkspace workspace,
        IEditorDialogs dialogs,
        SpritePaletteStore links,
        RecentFilesStore recent)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(links);
        ArgumentNullException.ThrowIfNull(recent);
        _workspace = workspace;
        _dialogs = dialogs;
        _links = links;
        _recent = recent;
    }

    /// <summary>The palette that the first image starts with.</summary>
    public static ColorPalette Default { get; } = CreateDefault();

    /// <summary>Raised when the active image gets another palette or other drawing colors.</summary>
    public event EventHandler? PaletteChanged;

    /// <summary>Raised when the list of recent palette files changes.</summary>
    public event EventHandler? RecentChanged;

    public IReadOnlyList<string> Recent => _recent.Files;

    private DocumentSession Active => _workspace.Active;

    /// <summary>Asks for a palette file and loads it.</summary>
    public void Load()
    {
        if (_dialogs.ChoosePaletteToOpen() is { } path)
        {
            Load(path);
        }
    }

    /// <summary>Loads a palette file for the active image and remembers it for that image.</summary>
    /// <param name="path">The palette file.</param>
    /// <param name="choice">What to do the next time the image is opened. Loading by hand goes back to asking.</param>
    public void Load(string path, PaletteLoadChoice choice = PaletteLoadChoice.Ask) => _dialogs.Try(() =>
    {
        Apply(ImageFileService.LoadPalette(path));
        _recent.Add(path);
        RecentChanged?.Invoke(this, EventArgs.Empty);
        Remember(new SpritePalette(Path.GetFullPath(path), choice));
    });

    /// <summary>Asks where to save the palette of the active image, and saves it.</summary>
    public void Save()
    {
        ColorPalette palette = Active.Canvas.Palette;
        if (_dialogs.ChoosePaletteToSave() is { } path)
        {
            _dialogs.Try(() => ImageFileService.SavePalette(path, palette));
        }
    }

    /// <summary>Replaces the palette of the active image with the colors the image uses.</summary>
    public void CreateFromImage() =>
        _dialogs.Try(() => UseEdited(PaletteReader.FromPixels(Active.Document.Pixels)));

    /// <summary>Empties the list of recent palette files.</summary>
    public void ClearRecent()
    {
        _recent.Clear();
        RecentChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Chooses a palette for the active image, which has just been opened.</summary>
    /// <param name="spritePath">The file the image was opened from.</param>
    public void ChooseForOpened(string spritePath)
    {
        Active.Palette = _links.Find(spritePath);
        if (Active.Palette is { Choice: not PaletteLoadChoice.Never } palette && !Active.IsPaletteLoaded)
        {
            Offer(Path.GetFileName(spritePath), palette);
        }

        if (!Active.IsPaletteLoaded)
        {
            Give(ChooseOwn(Active.Document.Pixels));
        }
    }

    /// <summary>Chooses a palette with every color of an image, so that they are all available for drawing.</summary>
    /// <param name="pixels">The image.</param>
    /// <returns>The palette in use if it has them all, then the default one, then one made from the image.</returns>
    // The default palette comes first so that a nearly blank image does not end up with only one or two colors.
    public ColorPalette ChooseOwn(IReadOnlyPixelBuffer pixels)
    {
        ColorPalette inUse = Active.Canvas.Palette;
        return inUse.HasAllColors(pixels) ? inUse : Default.ChooseFor(pixels);
    }

    /// <summary>Chooses a palette to paste with, asking if the present one lacks any colors.</summary>
    /// <param name="palette">The present palette.</param>
    /// <param name="image">The image being pasted into.</param>
    /// <param name="pasted">The image being pasted.</param>
    /// <returns>The palette, or null if the user cancels.</returns>
    public ColorPalette? ChooseForPaste(
        ColorPalette palette,
        IReadOnlyPixelBuffer image,
        IReadOnlyPixelBuffer pasted)
    {
        ArgumentNullException.ThrowIfNull(palette);
        return palette.HasAllColors(pasted)
            ? palette
            : _dialogs.ChoosePastePalette(PastePrompt.CreateOptions(palette, image, pasted));
    }

    /// <summary>Gives the active image, which has just been opened, a palette that did not come from a file.</summary>
    /// <param name="palette">The palette.</param>
    public void Give(ColorPalette palette)
    {
        if (ReferenceEquals(palette, Active.Canvas.Palette))
        {
            return;
        }

        // A palette that the user turned down stays remembered, but one being replaced does not.
        if (Active.IsPaletteLoaded)
        {
            Active.Palette = null;
        }

        Active.LoadedPalettePath = null;
        Active.Canvas.SetPalette(palette);

        // The colors chosen for the previous image mean nothing here.
        Active.Canvas.SetColors(Rgba.Black, Rgba.White);
        PaletteChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Gives the active image a changed palette, which no longer matches the file it came from.</summary>
    /// <param name="palette">The palette.</param>
    public void UseEdited(ColorPalette palette)
    {
        if (!ReferenceEquals(palette, Active.Canvas.Palette))
        {
            Apply(palette);
            Remember(null);
        }
    }

    /// <summary>Records the palette of an image under the file it was saved to.</summary>
    /// <param name="session">The saved image.</param>
    public void RememberSaved(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        Link(session, session.Palette);
    }

    /// <summary>Forgets the palettes of every sprite that is not listed.</summary>
    /// <param name="sprites">The full paths of the sprites to keep.</param>
    public void KeepOnly(IEnumerable<string> sprites) => _links.KeepOnly(sprites);

    private void Apply(ColorPalette palette)
    {
        Active.Canvas.SetPalette(palette);
        PaletteChanged?.Invoke(this, EventArgs.Empty);
    }

    // The palette belongs to the sprite being edited when it was loaded, not to every open sprite.
    private void Remember(SpritePalette? palette)
    {
        Active.LoadedPalettePath = palette?.Path;
        Link(Active, palette);
    }

    private void Link(DocumentSession session, SpritePalette? palette)
    {
        session.Palette = palette;
        if (session.Document.FilePath is { } spritePath)
        {
            _links.Set(spritePath, palette);
        }
    }

    private void Offer(string spriteName, SpritePalette palette)
    {
        if (!File.Exists(palette.Path))
        {
            // Say so once; asking about it every time would be no use.
            Link(Active, null);
            _dialogs.ShowPaletteMissing(spriteName, palette.Path);
        }
        else if (palette.Choice == PaletteLoadChoice.Always)
        {
            Load(palette.Path, palette.Choice);
        }
        else
        {
            AskToLoad(spriteName, palette.Path);
        }
    }

    private void AskToLoad(string spriteName, string palettePath)
    {
        PaletteAnswer answer = _dialogs.AskToLoadPalette(spriteName, palettePath);
        if (answer.Load)
        {
            Load(palettePath, answer.Choice);
        }
        else
        {
            Link(Active, new SpritePalette(palettePath, answer.Choice));
        }
    }

    private static ColorPalette CreateDefault()
    {
        Rgba[] colors =
        [
            new(0, 0, 0, 255), new(255, 255, 255, 255), new(128, 128, 128, 255), new(192, 192, 192, 255),
            new(255, 0, 0, 255), new(255, 128, 0, 255), new(255, 255, 0, 255), new(0, 255, 0, 255),
            new(0, 255, 255, 255), new(0, 128, 255, 255), new(0, 0, 255, 255), new(128, 0, 255, 255),
            new(255, 0, 255, 255), new(128, 0, 0, 255), new(128, 64, 0, 255), new(0, 128, 64, 255)
        ];
        return new ColorPalette("Default", colors.Select((color, index) =>
            new PaletteEntry(color, $"Color {index + 1}")));
    }
}
