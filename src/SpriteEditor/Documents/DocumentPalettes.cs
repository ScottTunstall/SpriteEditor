using System.Runtime.CompilerServices;
using SpriteEditor.Controls;
using SpriteEditor.Core.History;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;
using SpriteEditor.Dialogs;
using SpriteEditor.Infrastructure;

namespace SpriteEditor.Documents;

/// <summary>Gives each open image a palette: the file it was last used with, or else its own colours.</summary>
public sealed class DocumentPalettes
{
    private readonly DocumentWorkspace _workspace;
    private readonly IEditorDialogs _dialogs;
    private readonly SpritePaletteStore _links;
    private readonly RecentFilesStore _recent;
    private readonly PreferencesStore _preferences;

    // The files of palettes that were changed, in case the change is undone.
    private readonly ConditionalWeakTable<ColourPalette, SpritePalette> _replacedFiles = [];

    /// <summary>Creates the palette commands.</summary>
    /// <param name="workspace">The open images.</param>
    /// <param name="dialogs">The dialogs to ask questions with.</param>
    /// <param name="links">The record of which palette each sprite was last used with.</param>
    /// <param name="recent">The list of recent palette files.</param>
    /// <param name="preferences">The user's choices, such as whether to be warned.</param>
    public DocumentPalettes(
        DocumentWorkspace workspace,
        IEditorDialogs dialogs,
        SpritePaletteStore links,
        RecentFilesStore recent,
        PreferencesStore preferences)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(links);
        ArgumentNullException.ThrowIfNull(recent);
        ArgumentNullException.ThrowIfNull(preferences);
        _workspace = workspace;
        _dialogs = dialogs;
        _links = links;
        _recent = recent;
        _preferences = preferences;
        _workspace.ActivePaletteSwapReplayed += (_, args) => Swap(args.Swap);
    }

    /// <summary>The palette that the first image starts with.</summary>
    public static ColourPalette Default { get; } = CreateDefault();

    /// <summary>Raised when the active image gets another palette or other drawing colours.</summary>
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

    /// <summary>
    /// Loads a palette file for the active image and remembers it for that image, which goes back to asking when it is
    /// opened. If the palette lacks any of the image's colours, the user is warned and can keep the present palette.
    /// </summary>
    /// <param name="path">The palette file.</param>
    public void Load(string path) => _dialogs.Try(() =>
    {
        ColourPalette palette = ImageFileService.LoadPalette(path);
        if (ConfirmMismatch(palette))
        {
            Use(palette, new SpritePalette(Path.GetFullPath(path)));
        }
    });

    /// <summary>Asks where to save the palette of the active image, and saves it.</summary>
    public void Save()
    {
        ColourPalette palette = Active.Canvas.Palette;
        if (_dialogs.ChoosePaletteToSave() is { } path)
        {
            _dialogs.Try(() => ImageFileService.SavePalette(path, palette));
        }
    }

    /// <summary>Replaces the palette of the active image with the colours the image uses.</summary>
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
    /// <param name="reloaded">Whether the image was already open, so that the palette in use is its own.</param>
    public void ChooseForOpened(string spritePath, bool reloaded)
    {
        Active.Palette = _links.Find(spritePath);
        if (reloaded && Active.IsPaletteLoaded)
        {
            return;
        }

        // The palette in use came from another image. Even if it is the same one, that was an answer for that image only.
        if (!OfferRemembered(Path.GetFileName(spritePath)))
        {
            Give(ChooseInstead(Active.Document.Pixels));
        }
    }

    // An image must not end up with the palette that was just turned down for it because another image is using it.
    private ColourPalette ChooseInstead(IReadOnlyPixelBuffer pixels)
    {
        if (!Active.IsPaletteLoaded)
        {
            return ChooseOwn(pixels);
        }

        Active.LoadedPalettePath = null;
        return Default.ChooseFor(pixels);
    }

    /// <summary>Chooses a palette with every colour of an image, so that they are all available for drawing.</summary>
    /// <param name="pixels">The image.</param>
    /// <returns>The palette in use if it has them all, then the default one, then one made from the image.</returns>
    // The default palette comes first so that a nearly blank image does not end up with only one or two colours.
    public ColourPalette ChooseOwn(IReadOnlyPixelBuffer pixels)
    {
        ColourPalette inUse = Active.Canvas.Palette;
        return inUse.HasAllColours(pixels) ? inUse : Default.ChooseFor(pixels);
    }

    /// <summary>Chooses a palette to paste with, asking if the present one lacks any colours.</summary>
    /// <param name="palette">The present palette.</param>
    /// <param name="image">The image being pasted into.</param>
    /// <param name="pasted">The image being pasted.</param>
    /// <returns>The palette, or null if the user cancels.</returns>
    public ColourPalette? ChooseForPaste(
        ColourPalette palette,
        IReadOnlyPixelBuffer image,
        IReadOnlyPixelBuffer pasted)
    {
        ArgumentNullException.ThrowIfNull(palette);
        return palette.HasAllColours(pasted)
            ? palette
            : _dialogs.ChoosePastePalette(PastePrompt.CreateOptions(palette, image, pasted));
    }

    /// <summary>Gives the active image, which has just been opened, a palette that did not come from a file.</summary>
    /// <param name="palette">The palette.</param>
    public void Give(ColourPalette palette)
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

        // The colours chosen for the previous image mean nothing here.
        Active.Canvas.SetColours(Rgba.Black, Rgba.White);
        PaletteChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Gives the active image a changed palette, which no longer matches the file it came from.</summary>
    /// <param name="palette">The palette.</param>
    public void UseEdited(ColourPalette palette)
    {
        if (!ReferenceEquals(palette, Active.Canvas.Palette))
        {
            Apply(palette);
            Remember(null);
        }
    }

    /// <summary>
    /// Asks for a colour to replace one in the palette of the active image. If that leaves the image with colours that the
    /// palette lacks, the user can have them changed to match.
    /// </summary>
    /// <param name="index">The position of the colour in the palette.</param>
    public void EditColour(int index)
    {
        Rgba old = Active.Canvas.Palette.Entries[index].Colour;
        if (_dialogs.ChooseColour(old) is { } chosen && chosen != old)
        {
            // Text being typed would otherwise be lost when the image is remapped.
            Active.Canvas.FinishText();
            ReplaceColour(index, chosen);
        }
    }

    private void ReplaceColour(int index, Rgba colour)
    {
        ColourPalette palette = Active.Canvas.Palette;
        Rgba old = palette.Entries[index].Colour;
        var swap = new PaletteSwap(palette, palette.WithColour(index, colour));
        bool remap = ShouldRemap(swap.To);
        if (Active is { IsPaletteLoaded: true, Palette: { } file })
        {
            _replacedFiles.AddOrUpdate(palette, file);
        }

        Swap(swap);
        if (remap)
        {
            Active.Document.Execute(transaction =>
            {
                transaction.ReplacePixels(swap.To.Apply(transaction.Pixels, old, colour));
                transaction.IncludePaletteSwap(swap);
            });
        }
    }

    // Someone drawing with a colour that is replaced expects to draw with the one that takes its place.
    private void Swap(PaletteSwap swap)
    {
        CanvasControl canvas = Active.Canvas;
        Rgba primary = swap.Replace(canvas.PrimaryColour);
        Rgba secondary = swap.Replace(canvas.SecondaryColour);
        UseEdited(swap.To);
        if (_replacedFiles.TryGetValue(swap.To, out SpritePalette? file))
        {
            Remember(file);
        }

        canvas.SetColours(primary, secondary);
        PaletteChanged?.Invoke(this, EventArgs.Empty);
    }

    private bool ShouldRemap(ColourPalette palette)
    {
        if (palette.HasAllColours(Active.Document.Pixels))
        {
            return false;
        }

        return _preferences.Remap == RemapChoice.Ask ? AskToRemap() : _preferences.Remap == RemapChoice.Always;
    }

    private bool AskToRemap()
    {
        RemapAnswer answer = _dialogs.AskToRemapSprite();
        if (!answer.AskAgain)
        {
            _preferences.Remap = answer.Remap ? RemapChoice.Always : RemapChoice.Never;
        }

        return answer.Remap;
    }

    /// <summary>Shows the settings, and applies any changes.</summary>
    public void EditSettings()
    {
        var current = new EditorSettings(
            _preferences.WarnAboutPaletteMismatch,
            _preferences.Remap,
            _preferences.RememberViews,
            _links.Links.Where(link => link.Value.Choice != PaletteLoadChoice.Ask).ToDictionary());
        if (_dialogs.EditSettings(current) is { } changed)
        {
            _dialogs.Try(() =>
            {
                _preferences.WarnAboutPaletteMismatch = changed.WarnAboutPaletteMismatch;
                _preferences.Remap = changed.Remap;
                _preferences.RememberViews = changed.RememberViews;
                foreach (string sprite in current.SettledPalettes.Keys.Except(changed.SettledPalettes.Keys))
                {
                    AskAgain(sprite, current.SettledPalettes[sprite]);
                }
            });
        }
    }

    private void AskAgain(string sprite, SpritePalette palette)
    {
        SpritePalette asking = palette with { Choice = PaletteLoadChoice.Ask };
        _links.Set(sprite, asking);

        // An open image would otherwise bring the old choice back the next time it is saved.
        if (_workspace.Find(sprite) is { } open)
        {
            open.Palette = asking;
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

    // The user has already agreed to this palette for this sprite, so there is no warning about its colours.
    private bool LoadRemembered(SpritePalette palette) =>
        _dialogs.Try(() => Use(ImageFileService.LoadPalette(palette.Path), palette));

    private void Use(ColourPalette palette, SpritePalette source)
    {
        Apply(palette);
        _recent.Add(source.Path);
        RecentChanged?.Invoke(this, EventArgs.Empty);
        Remember(source);
    }

    private bool ConfirmMismatch(ColourPalette palette)
    {
        if (!_preferences.WarnAboutPaletteMismatch || palette.HasAllColours(Active.Document.Pixels))
        {
            return true;
        }

        PaletteMismatchAnswer answer = _dialogs.AskToUseMismatchedPalette();
        if (!answer.ShowAgain)
        {
            _preferences.WarnAboutPaletteMismatch = false;
        }

        return answer.Continue;
    }

    private void Apply(ColourPalette palette)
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

    // These return whether the palette was loaded.
    private bool OfferRemembered(string spriteName) =>
        Active.Palette is { } palette && Offer(spriteName, palette);

    private bool Offer(string spriteName, SpritePalette palette)
    {
        if (palette.Choice == PaletteLoadChoice.Never)
        {
            return false;
        }

        if (!File.Exists(palette.Path))
        {
            // Say so once; asking about it every time would be no use.
            Link(Active, null);
            _dialogs.ShowPaletteMissing(spriteName, palette.Path);
            return false;
        }

        return palette.Choice == PaletteLoadChoice.Always ? LoadRemembered(palette) : AskToLoad(spriteName, palette.Path);
    }

    private bool AskToLoad(string spriteName, string palettePath)
    {
        PaletteAnswer answer = _dialogs.AskToLoadPalette(spriteName, palettePath);
        var palette = new SpritePalette(palettePath, answer.Choice);
        if (answer.Load)
        {
            return LoadRemembered(palette);
        }

        Link(Active, palette);
        return false;
    }

    private static ColourPalette CreateDefault()
    {
        Rgba[] colours =
        [
            new(0, 0, 0, 255), new(255, 255, 255, 255), new(128, 128, 128, 255), new(192, 192, 192, 255),
            new(255, 0, 0, 255), new(255, 128, 0, 255), new(255, 255, 0, 255), new(0, 255, 0, 255),
            new(0, 255, 255, 255), new(0, 128, 255, 255), new(0, 0, 255, 255), new(128, 0, 255, 255),
            new(255, 0, 255, 255), new(128, 0, 0, 255), new(128, 64, 0, 255), new(0, 128, 64, 255)
        ];
        return new ColourPalette("Default", colours.Select((colour, index) =>
            new PaletteEntry(colour, $"Colour {index + 1}")));
    }
}
