using SpriteEditor.Controls;
using SpriteEditor.Core.Applications;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Documents;
using SpriteEditor.Infrastructure;

namespace SpriteEditor.Tests;

/// <summary>Verifies that image files open with the zoom and preview settings they had last time.</summary>
public sealed class RememberedViewTests : IDisposable
{
    private static readonly Color Green = Color.FromArgb(40, 110, 50);

    // Zoom, preview zoom, transparency, and background.
    private static readonly (double, double, bool, int) Chosen = (12, 3, false, Green.ToArgb());
    private static readonly (double, double, bool, int) Usual = (1, 1, true, Color.Black.ToArgb());

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("SpriteEditorTests");
    private readonly FakeDialogs _dialogs = new();
    private readonly string _sprite;
    private MainForm _form;

    /// <summary>Creates an image file, and a window with one blank image.</summary>
    public RememberedViewTests()
    {
        _sprite = CreateImage("sprite.png");
        _form = CreateForm();
    }

    private DocumentSession Active => _form.Workspace.Active;
    private string RecordPath => Path.Combine(_folder.FullName, "settings", "sprite-views.json");

    /// <summary>Closes the window and deletes the files made by the test.</summary>
    public void Dispose()
    {
        _form.Dispose();
        _folder.Delete(recursive: true);
    }

    /// <summary>Verifies that closing a tab is enough to remember the view, and that the preview's controls show it.</summary>
    [Fact]
    public void Should_RestoreView_When_FileIsOpenedAgain()
    {
        // arrange
        OpenWithChosenView();
        _form.Files.Close(Active);

        // act
        _form.Files.Open(_sprite);

        // assert
        Assert.Equal(Chosen, Describe(Active));
        ToolStrip bar = FindControls(_form).OfType<PreviewPane>().Single().Controls.OfType<ToolStrip>().Single();
        Assert.False(bar.Items.OfType<ToolStripControlHost>().Select(host => host.Control).OfType<CheckBox>().Single().Checked);
        Assert.Contains("300%", bar.Items.Cast<ToolStripItem>().Select(item => item.Text));
        Assert.Empty(_dialogs.Asked);
    }

    /// <summary>Verifies that closing the program remembers the view of every open image, not only the one showing.</summary>
    [Fact]
    public void Should_RestoreEveryView_When_ProgramIsStartedAgain()
    {
        // arrange
        string other = CreateImage("other.png");
        OpenWithChosenView();
        _form.Files.Open(other);
        Active.Canvas.SetZoom(5);

        // act
        Restart();
        _form.Files.Open(_sprite);
        var first = Describe(Active);
        _form.Files.Open(other);

        // assert
        Assert.Equal(Chosen, first);
        Assert.Equal(5, Active.Canvas.Zoom);
    }

    /// <summary>Verifies that reading a file again, to lose its changes, keeps the view.</summary>
    [Fact]
    public void Should_KeepView_When_FileIsReloaded()
    {
        // arrange
        OpenWithChosenView();
        DocumentSession before = Active;
        before.Editor.FillSelection(CanvasDriver.Blue);
        _dialogs.Reload = true;

        // act
        _form.Files.Open(_sprite);

        // assert
        Assert.NotSame(before, Active);
        Assert.Equal(Chosen, Describe(Active));
    }

    /// <summary>Verifies that an untitled image is remembered under the name it is saved with.</summary>
    [Fact]
    public void Should_RememberView_When_NewImageIsSaved()
    {
        // arrange
        string path = Path.Combine(_folder.FullName, "new.png");
        ChangeView();
        _dialogs.Files.Enqueue(path);

        // act
        _form.Files.Save(Active);

        // assert
        Assert.Equal(12, new SpriteViewStore(RecordPath).Find(path)?.Zoom);
    }

    /// <summary>Verifies that a fitted image is fitted again, instead of getting a zoom meant for another window size.</summary>
    [Fact]
    public void Should_FitAgain_When_ImageWasFitted()
    {
        // arrange
        _form.Files.Open(_sprite);
        Active.Canvas.FitToWindow();
        FindControls(_form).OfType<PreviewPane>().Single().FitToWindow();
        _form.Files.Close(Active);

        // act
        _form.Files.Open(_sprite);

        // assert
        Assert.Equal((true, true), (Active.Canvas.IsFitToWindow, Active.Preview.FitActive));
    }

    /// <summary>Verifies that files stay remembered after they drop off the list of ten recent ones.</summary>
    [Fact]
    public void Should_RestoreView_When_FileIsNoLongerRecent()
    {
        // arrange
        OpenWithChosenView();
        _form.Files.Close(Active);
        foreach (int number in Enumerable.Range(1, 11))
        {
            _form.Files.Open(CreateImage($"{number}.png"));
            _form.Files.Close(Active);
        }

        bool recent = _form.Files.Recent.Contains(_sprite);

        // act
        _form.Files.Open(_sprite);

        // assert
        Assert.False(recent);
        Assert.Equal(Chosen, Describe(Active));
    }

    /// <summary>Verifies that clearing the recent files leaves no trace of them here either.</summary>
    [Fact]
    public void Should_ForgetViews_When_RecentFilesAreCleared()
    {
        // arrange
        OpenWithChosenView();
        _form.Files.Close(Active);

        // act
        _form.Files.ClearRecent();
        _form.Files.Open(_sprite);

        // assert
        Assert.Equal(Usual, Describe(Active));
    }

    /// <summary>Verifies that turning this off stops both recording and restoring, including after a restart.</summary>
    [Fact]
    public void Should_NeitherRecordNorRestore_When_TurnedOffInSettings()
    {
        // arrange
        OpenWithChosenView();
        _form.Files.Close(Active);
        string recorded = File.ReadAllText(RecordPath);
        _dialogs.ChangeSettings = settings => settings with { RememberViews = false };
        _form.Palettes.EditSettings();

        // act
        _form.Files.Open(_sprite);
        var opened = Describe(Active);
        Active.Canvas.SetZoom(7);
        _form.Files.Save(Active);
        Restart();
        _form.Files.Open(_sprite);

        // assert
        Assert.Equal(Usual, opened);
        Assert.Equal(Usual, Describe(Active));
        Assert.Equal(recorded, File.ReadAllText(RecordPath));
    }

    /// <summary>Verifies that a damaged record cannot stop an image from opening, or give it an impossible zoom.</summary>
    /// <param name="record">The content of the record, in which PATH stands for the image file.</param>
    /// <param name="zoom">The zoom the image should then have, in both panes.</param>
    [Theory]
    [InlineData("nonsense", 1)]
    [InlineData("[null, {}]", 1)]
    [InlineData("""[{"Path": "PATH", "Zoom": -3, "PreviewZoom": 0, "ShowTransparency": true}]""", 0.05)]
    [InlineData("""[{"Path": "PATH", "Zoom": 9999, "PreviewZoom": 9999, "ShowTransparency": true}]""", 64)]
    public void Should_OpenImage_When_RecordIsDamaged(string record, double zoom)
    {
        // arrange
        Directory.CreateDirectory(Path.GetDirectoryName(RecordPath)!);
        File.WriteAllText(RecordPath, record.Replace("PATH", _sprite.Replace("\\", "\\\\")));
        Restart();

        // act
        _form.Files.Open(_sprite);

        // assert
        Assert.Equal((zoom, zoom, true, Color.Black.ToArgb()), Describe(Active));
        Assert.Empty(_dialogs.Asked);
    }

    /// <summary>Verifies that the oldest entries make way for new ones, so that the record cannot grow without end.</summary>
    [Fact]
    public void Should_DropOldestViews_When_ThereAreTooMany()
    {
        // arrange
        var store = new SpriteViewStore(RecordPath);

        // act
        foreach (int number in Enumerable.Range(1, 501))
        {
            store.Set([new SpriteView(Path.Combine(_folder.FullName, $"{number}.png"), number, false, 1, false, true, 0)]);
        }

        // assert
        var saved = new SpriteViewStore(RecordPath);
        Assert.Null(saved.Find(Path.Combine(_folder.FullName, "1.png")));
        Assert.Equal(2, saved.Find(Path.Combine(_folder.FullName, "2.PNG"))?.Zoom);
        Assert.Equal(501, saved.Find(Path.Combine(_folder.FullName, "501.png"))?.Zoom);
    }

    private static (double, double, bool, int) Describe(DocumentSession session) => (
        session.Canvas.Zoom,
        session.Preview.Zoom,
        session.Preview.ShowTransparency,
        session.Preview.Background.ToArgb());

    private void OpenWithChosenView()
    {
        _form.Files.Open(_sprite);
        ChangeView();
    }

    private void ChangeView()
    {
        Active.Canvas.SetZoom(12);
        Active.Preview.Zoom = 3;
        Active.Preview.ShowTransparency = false;
        Active.Preview.Background = Green;
    }

    // Closes the window as the user would, and opens another one with the same settings.
    private void Restart()
    {
        _form.Workspace.GetSessions().Where(session => session.Document.FilePath is null).ToList()
            .ForEach(session => session.Document.MarkSaved(null));
        _ = _form.Handle;
        _form.Close();
        _form.Dispose();
        _form = CreateForm();
    }

    private MainForm CreateForm() => new(
        new ImageDocument(8, 8, Rgba.White),
        new DocumentEditorFactory(),
        _dialogs,
        Path.Combine(_folder.FullName, "settings"));

    private string CreateImage(string name)
    {
        string path = Path.Combine(_folder.FullName, name);
        ImageFileService.Save(path, new PixelBuffer(4, 4, CanvasDriver.Red));
        return path;
    }

    private static IEnumerable<Control> FindControls(Control parent) =>
        parent.Controls.Cast<Control>().SelectMany(control => FindControls(control).Prepend(control));
}
