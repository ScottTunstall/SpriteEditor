using System.Runtime.InteropServices;
using SpriteEditor.Controls;
using SpriteEditor.Core.Applications;
using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;
using SpriteEditor.Core.Selection;
using SpriteEditor.Dialogs;
using SpriteEditor.Documents;
using SpriteEditor.Infrastructure;

namespace SpriteEditor.Tests;

/// <summary>Tests opening, saving, and closing images in the real main window, which is never shown.</summary>
public sealed class MainFormTests : IDisposable
{
    private const int KeyDownMessage = 0x0100;

    private static readonly Rgba Red = CanvasDriver.Red;
    private static readonly Rgba Blue = CanvasDriver.Blue;
    private static readonly Rgba Olive = new(90, 91, 20, 255);

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("SpriteEditorTests");
    private readonly FakeDialogs _dialogs = new();
    private readonly MainForm _form;

    /// <summary>Creates the window with one blank image that has nothing to save.</summary>
    public MainFormTests()
    {
        _form = CreateForm();
        _form.Workspace.Active.Document.MarkSaved(null);
    }

    private DocumentWorkspace Workspace => _form.Workspace;
    private DocumentSession Active => _form.Workspace.Active;
    private string[] Tabs => Workspace.GetSessions().Select(session => session.Name).ToArray();

    /// <summary>Closes the window and deletes the files made by the test.</summary>
    public void Dispose()
    {
        _form.Dispose();
        _folder.Delete(recursive: true);
    }

    /// <summary>Verifies that closing the image being shown moves to the next tab, or the one before it at the end.</summary>
    /// <param name="closed">The tab to close.</param>
    /// <param name="expected">The tab that should then be showing.</param>
    [Theory]
    [InlineData("a.png", "b.png")]
    [InlineData("b.png", "c.png")]
    [InlineData("c.png", "b.png")]
    public void Should_ShowNeighbouringTab_When_ActiveTabIsClosed(string closed, string expected)
    {
        // arrange
        OpenThreeFiles();
        Workspace.Activate(GetSession(closed));

        // act
        _form.Files.Close(Active);

        // assert
        Assert.Equal(expected, Active.Name);
        Assert.DoesNotContain(closed, Tabs);
        Assert.Equal($"SpriteEditor - {expected}", _form.Text);
        Assert.Empty(_dialogs.Asked);
    }

    /// <summary>Verifies that closing another image leaves the present one showing.</summary>
    [Fact]
    public void Should_KeepShowingImage_When_AnotherTabIsClosed()
    {
        // arrange
        OpenThreeFiles();
        Workspace.Activate(GetSession("c.png"));

        // act
        _form.Files.Close(GetSession("a.png"));

        // assert
        Assert.Equal("c.png", Active.Name);
        Assert.Same(Active, FindTabs().SelectedTab?.Tag);
    }

    /// <summary>Verifies that there is always an image to draw on.</summary>
    [Fact]
    public void Should_StartBlankImage_When_LastTabIsClosed()
    {
        // arrange
        DocumentSession last = Assert.Single(Workspace.GetSessions());

        // act
        _form.Files.Close(last);

        // assert
        DocumentSession blank = Assert.Single(Workspace.GetSessions());
        Assert.NotSame(last, blank);
        Assert.Same(blank, Active);
        Assert.Equal((32, 32), (blank.Document.Pixels.Width, blank.Document.Pixels.Height));
        Assert.True(last.Canvas.IsDisposed);
    }

    /// <summary>Verifies what each answer does when an image with unsaved changes is closed.</summary>
    /// <param name="answer">The answer to whether the changes should be saved.</param>
    /// <param name="closes">Whether the image should be closed.</param>
    /// <param name="saves">Whether the changes should be in the file.</param>
    [Theory]
    [InlineData(UnsavedChangesAnswer.Save, true, true)]
    [InlineData(UnsavedChangesAnswer.Discard, true, false)]
    [InlineData(UnsavedChangesAnswer.Cancel, false, false)]
    public void Should_FollowAnswer_When_ChangedImageIsClosed(UnsavedChangesAnswer answer, bool closes, bool saves)
    {
        // arrange
        string path = CreateImage("a.png", Red);
        _form.Files.Open(path);
        Active.Editor.FillSelection(Blue);
        _dialogs.SaveChanges = answer;

        // act
        _form.Files.Close(Active);

        // assert
        Assert.Equal(["save changes?"], _dialogs.Asked);
        Assert.Equal(!closes, Tabs.Contains("a.png"));
        Assert.Equal(saves ? Blue : Red, ImageFileService.Load(path)[0, 0]);
    }

    /// <summary>Verifies that an image stays open if the user wants to save it but then chooses no file.</summary>
    [Fact]
    public void Should_KeepImageOpen_When_SavingBeforeCloseIsCanceled()
    {
        // arrange
        Active.Editor.FillSelection(Blue);
        DocumentSession session = Active;
        _dialogs.SaveChanges = UnsavedChangesAnswer.Save;

        // act
        _form.Files.Close(session);

        // assert
        Assert.Equal(["save changes?", "save image as sprite.png"], _dialogs.Asked);
        Assert.Same(session, Active);
        Assert.True(session.Document.IsDirty);
    }

    /// <summary>Verifies that the program asks about each changed image, showing it, until the user cancels.</summary>
    [Fact]
    public void Should_StopAtChangedImage_When_ClosingProgramIsCanceled()
    {
        // arrange
        OpenThreeFiles();
        GetSession("b.png").Editor.FillSelection(Blue);
        GetSession("c.png").Editor.FillSelection(Blue);

        // act
        bool close = _form.Files.ConfirmDiscardAll();

        // assert
        Assert.False(close);
        Assert.Equal(["save changes?"], _dialogs.Asked);
        Assert.Equal("b.png", Active.Name);
    }

    /// <summary>Verifies that Save All saves only what changed, asks where to put new images, and goes back.</summary>
    [Fact]
    public void Should_SaveEveryChangedImage_When_SaveAllIsChosen()
    {
        // arrange
        OpenThreeFiles();
        GetSession("Untitled").Editor.FillSelection(Blue);
        GetSession("b.png").Editor.FillSelection(Blue);
        Workspace.Activate(GetSession("c.png"));
        string added = GetPath("new.png");
        _dialogs.Files.Enqueue(added);

        // act
        _form.Files.SaveAll();

        // assert
        Assert.Equal(["save image as sprite.png"], _dialogs.Asked);
        Assert.DoesNotContain(Workspace.GetSessions(), session => session.Document.IsDirty);
        Assert.Equal(Blue, ImageFileService.Load(added)[0, 0]);
        Assert.Equal(Blue, ImageFileService.Load(GetPath("b.png"))[0, 0]);
        Assert.Equal("c.png", Active.Name);
    }

    /// <summary>Verifies that Save All stops when the user cancels, leaving later images unsaved.</summary>
    [Fact]
    public void Should_StopSaving_When_SaveAllIsCanceled()
    {
        // arrange
        OpenThreeFiles();
        GetSession("Untitled").Editor.FillSelection(Blue);
        GetSession("b.png").Editor.FillSelection(Blue);

        // act
        _form.Files.SaveAll();

        // assert
        Assert.True(GetSession("b.png").Document.IsDirty);
        Assert.Equal("c.png", Active.Name);
    }

    /// <summary>Verifies that an image cannot be saved over a file that is open in another tab.</summary>
    [Fact]
    public void Should_RefuseToSave_When_FileIsOpenInAnotherTab()
    {
        // arrange
        string path = CreateImage("a.png", Red);
        _form.Files.Open(path);
        _dialogs.Files.Enqueue(path);

        // act
        bool saved = _form.Files.SaveAs(GetSession("Untitled"));

        // assert
        Assert.False(saved);
        Assert.StartsWith("error: a.png is open in another tab", _dialogs.Asked[^1], StringComparison.Ordinal);
        Assert.Equal(Red, ImageFileService.Load(path)[0, 0]);
    }

    /// <summary>Verifies that saving in the middle of a stroke leaves the stroke out, so that it can be saved later.</summary>
    [Fact]
    public void Should_StayUnsaved_When_StrokeEndsAfterSaving()
    {
        // arrange
        string path = CreateImage("a.png", Rgba.White);
        _form.Files.Open(path);
        var stroke = new Core.Tools.BrushDrag(Active.Document, new(0, 0), Rgba.Black, 1);

        // act
        _form.Files.Save(Active);
        stroke.Commit(new(0, 0));

        // assert
        Assert.Equal(Rgba.White, ImageFileService.Load(path)[0, 0]);
        Assert.True(Active.Document.IsDirty);
    }

    /// <summary>Verifies that opening a file again shows its tab, and only reads it if the user agrees to lose changes.</summary>
    /// <param name="reload">Whether the user agrees.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Should_AskBeforeReloading_When_ChangedFileIsOpenedAgain(bool reload)
    {
        // arrange
        OpenThreeFiles();
        GetSession("b.png").Editor.FillSelection(Blue);
        _dialogs.Reload = reload;

        // act
        _form.Files.Open(GetPath("b.png"));

        // assert
        Assert.Equal(["reload?"], _dialogs.Asked);
        Assert.Equal(["Untitled", "a.png", "b.png", "c.png"], Tabs);
        Assert.Equal("b.png", Active.Name);
        Assert.Equal(reload ? Red : Blue, Active.Document.Pixels[0, 0]);
    }

    /// <summary>Verifies that the latest file comes first, that files that fail are left out, and that the list lasts.</summary>
    [Fact]
    public void Should_RememberFiles_When_TheyAreOpenedOrSaved()
    {
        // arrange
        OpenThreeFiles();
        string saved = GetPath("saved.png");
        _dialogs.Files.Enqueue(saved);

        // act
        _form.Files.SaveAs(GetSession("Untitled"));
        _form.Files.Open(GetPath("a.png"));
        _form.Files.Open(GetPath("missing.png"));

        // assert
        string[] expected = ["a.png", "saved.png", "c.png", "b.png"];
        Assert.Equal(expected, _form.Files.Recent.Select(Path.GetFileName));
        Assert.StartsWith("error:", _dialogs.Asked[^1], StringComparison.Ordinal);
        using MainForm next = CreateForm();
        Assert.Equal(expected, next.Files.Recent.Select(Path.GetFileName));
    }

    /// <summary>Verifies that each image keeps its own palette and colours, and the Palette window follows the tabs.</summary>
    [Fact]
    public void Should_ShowPaletteOfImage_When_TabsAreSwitched()
    {
        // arrange
        string path = CreatePalette("red.gpl", Red, Rgba.White);
        DocumentSession first = Active;
        DocumentSession second = Workspace.Add(new ImageDocument(2, 2, Rgba.White));
        _form.Palettes.Load(path);
        second.Canvas.SetColours(Red, Rgba.White);
        PalettePanel panel = FindPalettePanel();
        ColourPalette loaded = panel.Palette;

        // act
        Workspace.Activate(first);
        (ColourPalette, Rgba) shownForFirst = (panel.Palette, panel.PrimaryColour);
        Workspace.Activate(second);
        (ColourPalette, Rgba) shownForSecond = (panel.Palette, panel.PrimaryColour);

        // assert
        Assert.Equal((DocumentPalettes.Default, Rgba.Black), shownForFirst);
        Assert.Equal((loaded, Red), shownForSecond);
        Assert.Equal([Red, Rgba.White], loaded.Entries.Select(entry => entry.Colour));
    }

    /// <summary>Verifies that an opened image gets a palette that has all its colours.</summary>
    /// <param name="useUnusualColour">Whether the image has a colour that the default palette lacks.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Should_HaveEveryColour_When_ImageIsOpened(bool useUnusualColour)
    {
        // arrange
        string path = CreateImage("a.png", useUnusualColour ? Olive : Red);

        // act
        _form.Files.Open(path);

        // assert
        Assert.True(Active.Canvas.Palette.HasAllColours(Active.Document.Pixels));
        Assert.Equal(!useUnusualColour, ReferenceEquals(DocumentPalettes.Default, Active.Canvas.Palette));
    }

    /// <summary>Verifies that a sprite offers the palette it was last used with, but not once Recent is cleared.</summary>
    /// <param name="clearRecent">Whether the list of recent files is cleared in between.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Should_OfferLastPalette_When_SpriteIsOpenedAgain(bool clearRecent)
    {
        // arrange
        string sprite = CreateImage("a.png", Red);
        _form.Files.Open(sprite);
        _form.Palettes.Load(CreatePalette("mine.gpl", Red, Olive));
        _form.Files.Close(Active);
        Workspace.Activate(GetSession("Untitled"));
        if (clearRecent)
        {
            _form.Files.ClearRecent();
        }

        _dialogs.LoadPalette = new PaletteAnswer(true, PaletteLoadChoice.Ask);

        // act
        _form.Files.Open(sprite);

        // assert
        Assert.Equal(clearRecent ? [] : ["load palette for a.png?"], _dialogs.Asked);
        Assert.Equal(!clearRecent, Active.IsPaletteLoaded);
    }

    /// <summary>Verifies that "Always yes" is only for the sprite it was chosen for, even if another uses the same palette.</summary>
    /// <param name="load">The answer for the other sprite.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Should_StillAskForOtherSprite_When_OneAlwaysLoadsSamePalette(bool load)
    {
        // arrange
        (string first, string second) = CreateSpritesSharingPalette();
        _dialogs.LoadPalette = new PaletteAnswer(true, PaletteLoadChoice.Always);
        _form.Files.Open(first);
        _dialogs.LoadPalette = new PaletteAnswer(load, PaletteLoadChoice.Ask);
        _dialogs.Asked.Clear();

        // act
        _form.Files.Open(second);

        // assert
        Assert.Equal(["load palette for b.png?"], _dialogs.Asked);
        Assert.Equal(load, Active.IsPaletteLoaded);
        Assert.Equal(load ? 3 : DocumentPalettes.Default.Entries.Count, Active.Canvas.Palette.Entries.Count);
        _form.Files.Close(Active);
        _form.Files.Close(Active);
        _dialogs.Asked.Clear();
        _form.Files.Open(first);
        Assert.Empty(_dialogs.Asked);
        _form.Files.Open(second);
        Assert.Equal(["load palette for b.png?"], _dialogs.Asked);
    }

    /// <summary>Verifies that a sprite that never loads its palette does not get it from another sprite either.</summary>
    [Fact]
    public void Should_NotUsePalette_When_SpriteNeverLoadsItButAnotherDoes()
    {
        // arrange
        (string first, string second) = CreateSpritesSharingPalette();
        _dialogs.LoadPalette = new PaletteAnswer(false, PaletteLoadChoice.Never);
        _form.Files.Open(second);
        _form.Files.Close(Active);
        _dialogs.LoadPalette = new PaletteAnswer(true, PaletteLoadChoice.Always);
        _form.Files.Open(first);
        _dialogs.Asked.Clear();

        // act
        _form.Files.Open(second);
        _form.Files.Save(Active);

        // assert
        Assert.Empty(_dialogs.Asked);
        Assert.False(Active.IsPaletteLoaded);
        Assert.Same(DocumentPalettes.Default, Active.Canvas.Palette);
        Assert.Equal(PaletteLoadChoice.Never, Active.Palette?.Choice);
    }

    /// <summary>Verifies that reading a sprite again does not ask about the palette that is already in use for it.</summary>
    [Fact]
    public void Should_KeepPaletteWithoutAsking_When_SpriteIsReloaded()
    {
        // arrange
        (string first, _) = CreateSpritesSharingPalette();
        _dialogs.LoadPalette = new PaletteAnswer(true, PaletteLoadChoice.Ask);
        _form.Files.Open(first);
        ColourPalette palette = Active.Canvas.Palette;
        Active.Editor.FillSelection(Blue);
        _dialogs.Reload = true;
        _dialogs.Asked.Clear();

        // act
        _form.Files.Open(first);

        // assert
        Assert.Equal(["reload?"], _dialogs.Asked);
        Assert.Equal(Red, Active.Document.Pixels[0, 0]);
        Assert.Same(palette, Active.Canvas.Palette);
        Assert.True(Active.IsPaletteLoaded);
    }

    /// <summary>Verifies that a palette lacking some of the sprite's colours is only used if the user agrees.</summary>
    /// <param name="use">Whether the user agrees.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Should_FollowAnswer_When_PaletteLacksColoursOfSprite(bool use)
    {
        // arrange
        _form.Files.Open(CreateImage("a.png", Red));
        ColourPalette previous = Active.Canvas.Palette;
        _dialogs.UseMismatchedPalette = new PaletteMismatchAnswer(use, ShowAgain: true);

        // act
        _form.Palettes.Load(CreatePalette("blue.gpl", Blue));

        // assert
        Assert.Equal(["use mismatched palette?"], _dialogs.Asked);
        Assert.Equal(!use, ReferenceEquals(previous, Active.Canvas.Palette));
        Assert.Equal(use, Active.IsPaletteLoaded);
        Assert.Equal(use ? ["blue.gpl"] : [], _form.Palettes.Recent.Select(Path.GetFileName));
        Assert.Equal(Red, Active.Document.Pixels[0, 0]);
    }

    /// <summary>Verifies that there is no warning when the palette has every colour, or the rest is transparent.</summary>
    [Fact]
    public void Should_NotWarn_When_PaletteHasEveryColourOfSprite()
    {
        // arrange
        string path = GetPath("a.png");
        ImageFileService.Save(path, new PixelBuffer(2, 1, Red) { [1, 0] = Rgba.Transparent });
        _form.Files.Open(path);

        // act
        _form.Palettes.Load(CreatePalette("red.gpl", Red, Blue));

        // assert
        Assert.Empty(_dialogs.Asked);
        Assert.True(Active.IsPaletteLoaded);
    }

    /// <summary>Verifies that the warning can be turned off for good, whichever answer is given with it.</summary>
    /// <param name="use">The answer given when turning it off.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Should_LoadWithoutWarning_When_WarningWasTurnedOff(bool use)
    {
        // arrange
        string palette = CreatePalette("blue.gpl", Blue);
        _dialogs.UseMismatchedPalette = new PaletteMismatchAnswer(use, ShowAgain: false);
        _form.Palettes.Load(palette);
        _dialogs.Asked.Clear();

        // act
        _form.Palettes.Load(palette);
        using MainForm next = CreateForm();
        next.Palettes.Load(palette);

        // assert
        Assert.Empty(_dialogs.Asked);
        Assert.True(Active.IsPaletteLoaded);
        Assert.True(next.Workspace.Active.IsPaletteLoaded);
    }

    /// <summary>Verifies that a remembered palette is not warned about, because the user has already agreed to it.</summary>
    /// <param name="choice">The choice made for the sprite.</param>
    [Theory]
    [InlineData(PaletteLoadChoice.Ask)]
    [InlineData(PaletteLoadChoice.Always)]
    public void Should_NotWarn_When_RememberedPaletteIsLoaded(PaletteLoadChoice choice)
    {
        // arrange
        string sprite = CreateSpriteWithMismatchedPalette();
        _dialogs.LoadPalette = new PaletteAnswer(true, choice);

        // act
        _form.Files.Open(sprite);
        _form.Files.Close(Active);
        Workspace.Activate(GetSession("Untitled"));
        _form.Files.Open(sprite);

        // assert
        string[] question = ["load palette for a.png?"];
        Assert.Equal(choice == PaletteLoadChoice.Always ? question : [.. question, .. question], _dialogs.Asked);
        Assert.True(Active.IsPaletteLoaded);
        Assert.False(Active.Canvas.Palette.HasAllColours(Active.Document.Pixels));
    }

    /// <summary>Verifies that the settings start with the warning on, and can turn it off and on again.</summary>
    [Fact]
    public void Should_WarnAgain_When_WarningIsTurnedOnInSettings()
    {
        // arrange
        string palette = CreatePalette("blue.gpl", Blue);
        var seen = new List<bool>();
        _dialogs.ChangeSettings = settings =>
        {
            seen.Add(settings.WarnAboutPaletteMismatch);
            return settings with { WarnAboutPaletteMismatch = !settings.WarnAboutPaletteMismatch };
        };

        // act
        _form.Palettes.EditSettings();
        _form.Palettes.Load(palette);
        _form.Palettes.EditSettings();
        _form.Palettes.Load(palette);

        // assert
        Assert.Equal([true, false], seen);
        Assert.Equal(["settings", "settings", "use mismatched palette?"], _dialogs.Asked);
    }

    /// <summary>Verifies that unticking a sprite in the settings brings its question back, even after it is saved.</summary>
    /// <param name="load">Whether the palette was always loaded, rather than never.</param>
    /// <param name="cancel">Whether the settings are cancelled instead.</param>
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void Should_AskAboutPaletteAgain_When_SpriteIsUntickedInSettings(bool load, bool cancel)
    {
        // arrange
        string sprite = CreateSpriteWithMismatchedPalette();
        PaletteLoadChoice choice = load ? PaletteLoadChoice.Always : PaletteLoadChoice.Never;
        _dialogs.LoadPalette = new PaletteAnswer(load, choice);
        _form.Files.Open(sprite);
        EditorSettings? shown = null;
        _dialogs.ChangeSettings = settings =>
        {
            shown = settings;
            return cancel ? null! : settings with { SettledPalettes = new Dictionary<string, SpritePalette>() };
        };

        // act
        _form.Palettes.EditSettings();
        _form.Files.Save(Active);
        _form.Files.Close(Active);
        Workspace.Activate(GetSession("Untitled"));
        _dialogs.Asked.Clear();
        _form.Files.Open(sprite);

        // assert
        Assert.Equal((sprite, choice), shown!.SettledPalettes.Select(pair => (pair.Key, pair.Value.Choice)).Single());
        Assert.Equal(cancel ? [] : ["load palette for a.png?"], _dialogs.Asked);
    }

    /// <summary>Verifies that a changed palette colour is drawn with from then on, and leaves the image as it was.</summary>
    [Fact]
    public void Should_ReplaceColourAndKeepImage_When_PaletteColourIsEdited()
    {
        // arrange
        string sprite = CreateImage("a.png", Red);
        _form.Files.Open(sprite);
        _form.Palettes.Load(CreatePalette("two.gpl", Red, Blue));
        Active.Canvas.SetColours(Red, Blue);
        _dialogs.NewColour = Olive;

        // act
        _form.Palettes.EditColour(0);

        // assert
        Assert.Equal([Olive, Blue], FindPalettePanel().Palette.Entries.Select(entry => entry.Colour));
        Assert.Equal((Olive, Blue), (Active.Canvas.PrimaryColour, Active.Canvas.SecondaryColour));
        Assert.Equal((Olive, Blue), (FindPalettePanel().PrimaryColour, FindPalettePanel().SecondaryColour));
        Assert.Equal(Red, Active.Document.Pixels[0, 0]);
        Assert.Null(Active.Palette);
    }

    /// <summary>Verifies that remapping changes the sprite, and that undo and redo take the palette with it.</summary>
    [Fact]
    public void Should_UndoPaletteWithSprite_When_SpriteIsRemapped()
    {
        // arrange
        _form.Files.Open(CreateImage("a.png", Red));
        string file = CreatePalette("two.gpl", Red, Blue);
        _form.Palettes.Load(file);
        Active.Canvas.SetColours(Red, Blue);
        _dialogs.NewColour = Olive;
        _dialogs.RemapSprite = new RemapAnswer(true, AskAgain: true);

        // act
        _form.Palettes.EditColour(0);
        (Rgba, Rgba, Rgba) edited = Describe();
        bool linked = Active.Palette is not null;
        Active.Document.Undo();
        (Rgba, Rgba, Rgba) undone = Describe();
        string? restoredFile = Active.Palette?.Path;
        Active.Document.Redo();

        // assert
        Assert.Equal((Olive, Olive, Olive), edited);
        Assert.False(linked);
        Assert.Equal((Red, Red, Red), undone);
        Assert.Equal(file, restoredFile);
        Assert.Equal((Olive, Olive, Olive), Describe());
        Assert.Null(Active.Palette);

        (Rgba, Rgba, Rgba) Describe() =>
            (Active.Document.Pixels[0, 0], FindPalettePanel().Palette.Entries[0].Colour, FindPalettePanel().PrimaryColour);
    }

    /// <summary>Verifies that "Don't ask me again" repeats the answer, until the settings say otherwise.</summary>
    /// <param name="remap">The answer given.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Should_RepeatAnswerUntilSettingsChange_When_RemapQuestionIsTurnedOff(bool remap)
    {
        // arrange
        _form.Files.Open(CreateImage("a.png", Red));
        _form.Palettes.Load(CreatePalette("two.gpl", Red, Blue));
        _dialogs.Asked.Clear();
        _dialogs.RemapSprite = new RemapAnswer(remap, AskAgain: false);
        RemapChoice? shown = null;
        _dialogs.ChangeSettings = settings =>
        {
            shown = settings.Remap;
            return settings with { Remap = RemapChoice.Ask };
        };

        // act
        _dialogs.NewColour = Olive;
        _form.Palettes.EditColour(0);
        _dialogs.NewColour = Rgba.Black;
        _form.Palettes.EditColour(0);
        Rgba pixel = Active.Document.Pixels[0, 0];
        _form.Palettes.EditSettings();
        _dialogs.NewColour = Olive;
        _form.Palettes.EditColour(0);

        // assert
        Assert.Equal(remap ? Rgba.Black : Red, pixel);
        Assert.Equal(remap ? RemapChoice.Always : RemapChoice.Never, shown);
        Assert.Equal(["colour?", "remap?", "colour?", "settings", "colour?", "remap?"], _dialogs.Asked);
    }

    /// <summary>Verifies that there is no question when the sprite does not use the colour being changed.</summary>
    [Fact]
    public void Should_NotAskToRemap_When_SpriteLacksChangedColour()
    {
        // arrange
        _form.Files.Open(CreateImage("a.png", Red));
        _form.Palettes.Load(CreatePalette("two.gpl", Red, Blue));
        _dialogs.Asked.Clear();
        _dialogs.NewColour = Olive;

        // act
        _form.Palettes.EditColour(1);

        // assert
        Assert.Equal(["colour?"], _dialogs.Asked);
        Assert.Equal(Red, Active.Document.Pixels[0, 0]);
    }

    /// <summary>Verifies that cancelling, or choosing the same colour, keeps the palette and its link to a file.</summary>
    /// <param name="cancel">Whether the user cancels.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Should_KeepPalette_When_ColourIsNotChanged(bool cancel)
    {
        // arrange
        _form.Files.Open(CreateImage("a.png", Red));
        _form.Palettes.Load(CreatePalette("two.gpl", Red, Blue));
        ColourPalette palette = Active.Canvas.Palette;
        _dialogs.NewColour = cancel ? null : Red;

        // act
        _form.Palettes.EditColour(0);

        // assert
        Assert.Same(palette, Active.Canvas.Palette);
        Assert.NotNull(Active.Palette);
    }

    /// <summary>Verifies that Settings is in the File menu.</summary>
    [Fact]
    public void Should_ShowSettings_When_MenuItemIsChosen()
    {
        // arrange
        var file = (ToolStripMenuItem)_form.MainMenuStrip!.Items[0];

        // act
        file.DropDownItems.Cast<ToolStripItem>().Single(item => item.Text == "Se&ttings...").PerformClick();

        // assert
        Assert.Equal(["settings"], _dialogs.Asked);
    }

    /// <summary>Verifies that Del on the number pad erases what the magic wand selected, with Num Lock on.</summary>
    /// <param name="selected">Whether anything is selected. If not, the image must be left alone.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Should_EraseOnlySelection_When_NumberPadDelIsPressed(bool selected)
    {
        // arrange
        OpenSpriteWithRedCorner(selected);
        var message = Message.Create(Active.Canvas.Handle, KeyDownMessage, (int)Keys.Decimal, 0);

        // act
        Active.Canvas.PreProcessMessage(ref message);

        // assert
        AssertOnlyCornerErased(selected);
    }

    /// <summary>Verifies that Delete erases the selection while a floating window has the keyboard.</summary>
    /// <param name="window">The title of the floating window.</param>
    /// <param name="key">The key to press.</param>
    /// <param name="selected">Whether anything is selected. If not, the image must be left alone.</param>
    [Theory]
    [InlineData("Tools", Keys.Delete, true)]
    [InlineData("Tools", Keys.Decimal, true)]
    [InlineData("Tools", Keys.Delete, false)]
    [InlineData("Palette", Keys.Delete, true)]
    [InlineData("Palette", Keys.Decimal, true)]
    [InlineData("Palette", Keys.Delete, false)]
    public void Should_EraseOnlySelection_When_FloatingWindowHasKeyboard(string window, Keys key, bool selected)
    {
        // arrange
        OpenSpriteWithRedCorner(selected);
        Button button = FindAll<Button>(_form.OwnedForms.Single(form => form.Text == window)).First();

        // act
        SendMessage(button.Handle, KeyDownMessage, (int)key, 0);

        // assert
        AssertOnlyCornerErased(selected);
    }

    /// <summary>Verifies that Delete removes the selection too, and that pressing it again leaves the image alone.</summary>
    [Fact]
    public void Should_RemoveSelectionAndKeepRest_When_DeleteIsPressedTwice()
    {
        // arrange
        OpenSpriteWithRedCorner(selected: true);
        ToolStripMenuItem delete = FindDeleteCommand();

        // act
        delete.PerformClick();
        delete.PerformClick();

        // assert
        Assert.Null(Active.Document.Selection);
        AssertOnlyCornerErased(true);
    }

    /// <summary>Verifies that one undo brings back both the erased pixels and the selection.</summary>
    [Fact]
    public void Should_RestorePixelsAndSelection_When_DeleteIsUndone()
    {
        // arrange
        OpenSpriteWithRedCorner(selected: true);
        FindDeleteCommand().PerformClick();

        // act
        Active.Document.Undo();

        // assert
        AssertOnlyCornerErased(false);
        Assert.Equal(1, Active.Document.Selection?.Count);
    }

    /// <summary>Verifies that commands for a selection are only available while there is one, in the image being shown.</summary>
    [Fact]
    public void Should_EnableSelectionCommands_When_SomethingIsSelected()
    {
        // arrange
        string[] names =
        [
            "Copy Selection Shape", "&Erase Selection", "&Fill Selection", "&Deselect", "Zoom to S&election",
            "Crop to &Selection"
        ];
        ToolStripMenuItem[] items = FindCommands().Where(item => names.Contains(item.Text)).ToArray();
        bool[] before = items.Select(item => item.Enabled).Distinct().ToArray();

        // act
        Active.Editor.SelectAll();
        bool[] selected = items.Select(item => item.Enabled).Distinct().ToArray();
        Active.Editor.Deselect();
        bool[] deselected = items.Select(item => item.Enabled).Distinct().ToArray();
        Active.Document.Undo();
        bool[] undone = items.Select(item => item.Enabled).Distinct().ToArray();
        _form.Files.Open(CreateImage("a.png", Red));
        bool[] otherTab = items.Select(item => item.Enabled).Distinct().ToArray();

        // assert
        Assert.Equal(names.Length, items.Length);
        Assert.Equal([[false], [true], [false], [true], [false]], new[] { before, selected, deselected, undone, otherTab });
    }

    /// <summary>Verifies that Backspace fills the selection, and leaves the image alone when there is none.</summary>
    /// <param name="selected">Whether anything is selected.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Should_FillOnlySelection_When_BackspaceIsPressed(bool selected)
    {
        // arrange
        OpenSpriteWithRedCorner(selected);
        var message = Message.Create(Active.Canvas.Handle, KeyDownMessage, (int)Keys.Back, 0);

        // act
        Active.Canvas.PreProcessMessage(ref message);

        // assert
        Assert.Equal(selected ? Active.Canvas.PrimaryColour : Red, Active.Document.Pixels[0, 0]);
        Assert.NotEqual(Red, Active.Canvas.PrimaryColour);
        Assert.Equal(Rgba.White, Active.Document.Pixels[1, 0]);
    }

    private ToolStripMenuItem FindDeleteCommand() => FindCommands().Single(item => item.ShortcutKeys == Keys.Delete);

    private IEnumerable<ToolStripMenuItem> FindCommands() => _form.MainMenuStrip!.Items.OfType<ToolStripMenuItem>()
        .SelectMany(menu => menu.DropDownItems.OfType<ToolStripMenuItem>());

    private void OpenSpriteWithRedCorner(bool selected)
    {
        Active.Document.Execute(transaction => transaction.Pixels[0, 0] = Red);
        if (selected)
        {
            Active.Editor.SelectSimilar(PixelPoint.Zero, 0, contiguous: true, SelectionCombineMode.Replace);
        }
    }

    private void AssertOnlyCornerErased(bool erased)
    {
        Assert.Equal(erased ? Rgba.Transparent : Red, Active.Document.Pixels[0, 0]);
        Assert.Equal(Rgba.White, Active.Document.Pixels[1, 0]);
        Assert.Equal(Rgba.White, Active.Document.Pixels[31, 31]);
    }

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern nint SendMessage(nint window, int message, nint wParam, nint lParam);

    // Leaves both sprites closed, and the blank image showing with the default palette.
    private (string First, string Second) CreateSpritesSharingPalette()
    {
        string palette = CreatePalette("shared.gpl", Red, Blue, Olive);
        string[] sprites = [CreateImage("a.png", Red), CreateImage("b.png", Red)];
        foreach (string sprite in sprites)
        {
            _form.Files.Open(sprite);
            _form.Palettes.Load(palette);
            _form.Files.Close(Active);
            Workspace.Activate(GetSession("Untitled"));
        }

        return (sprites[0], sprites[1]);
    }

    // Leaves the sprite closed, and the blank image showing.
    private string CreateSpriteWithMismatchedPalette()
    {
        string sprite = CreateImage("a.png", Red);
        _form.Files.Open(sprite);
        _dialogs.UseMismatchedPalette = new PaletteMismatchAnswer(true, ShowAgain: true);
        _form.Palettes.Load(CreatePalette("blue.gpl", Blue));
        _form.Files.Close(Active);
        Workspace.Activate(GetSession("Untitled"));
        _dialogs.Asked.Clear();
        return sprite;
    }

    private MainForm CreateForm()
    {
        var form = new MainForm(
            new ImageDocument(32, 32, Rgba.White),
            new DocumentEditorFactory(),
            _dialogs,
            Path.Combine(_folder.FullName, "settings"));

        // Windows only puts a tab at a chosen position once the tab strip exists.
        _ = FindTabs(form).Handle;
        return form;
    }

    /// <summary>Verifies that each tab gets its own preview settings back.</summary>
    [Fact]
    public void Should_RestorePreviewSettings_When_SwitchingTabs()
    {
        // arrange
        OpenThreeFiles();
        PreviewPane pane = FindControl<PreviewPane>(_form);
        CheckBox transparency = FindControl<ToolStrip>(pane).Items.OfType<ToolStripControlHost>()
            .Select(host => host.Control).OfType<CheckBox>().Single();
        Workspace.Activate(GetSession("a.png"));
        pane.ZoomIn();
        transparency.Checked = false;

        // act
        Workspace.Activate(GetSession("b.png"));
        (double, bool) second = (Active.Preview.Zoom, transparency.Checked);
        pane.ZoomIn();
        pane.ZoomIn();
        Workspace.Activate(GetSession("a.png"));

        // assert
        Assert.Equal((1, true), second);
        Assert.Equal((2, false), (Active.Preview.Zoom, transparency.Checked));
        Assert.Equal((3, true), (GetSession("b.png").Preview.Zoom, GetSession("b.png").Preview.ShowTransparency));
    }

    private static T FindControl<T>(Control parent) where T : Control => FindControls(parent).OfType<T>().First();

    private static IEnumerable<Control> FindControls(Control parent) =>
        parent.Controls.Cast<Control>().SelectMany(control => FindControls(control).Prepend(control));

    private void OpenThreeFiles()
    {
        foreach (string name in new[] { "a.png", "b.png", "c.png" })
        {
            _form.Files.Open(CreateImage(name, Red));
        }
    }

    private DocumentSession GetSession(string name) =>
        Workspace.GetSessions().Single(session => session.Name == name);

    private string GetPath(string name) => Path.Combine(_folder.FullName, name);

    private string CreateImage(string name, Rgba colour)
    {
        string path = GetPath(name);
        ImageFileService.Save(path, new PixelBuffer(2, 2, colour));
        return path;
    }

    private string CreatePalette(string name, params Rgba[] colours)
    {
        string path = GetPath(name);
        ImageFileService.SavePalette(path, CanvasDriver.CreatePalette(colours));
        return path;
    }

    private DocumentTabControl FindTabs() => FindTabs(_form);

    private static DocumentTabControl FindTabs(MainForm form) => FindAll<DocumentTabControl>(form).Single();

    private PalettePanel FindPalettePanel() =>
        FindAll<PalettePanel>(_form.OwnedForms.OfType<PaletteWindow>().Single()).Single();

    private static IEnumerable<T> FindAll<T>(Control parent)
        where T : Control =>
        parent.Controls.Cast<Control>().SelectMany(FindAll<T>).Concat(parent.Controls.OfType<T>());
}
