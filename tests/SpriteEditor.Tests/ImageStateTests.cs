using SpriteEditor.Controls;
using SpriteEditor.Core.Applications;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;
using SpriteEditor.Documents;
using SpriteEditor.Infrastructure;

namespace SpriteEditor.Tests;

/// <summary>Verifies that each open image has its own settings, which come back when its tab is shown again.</summary>
public sealed class ImageStateTests : IDisposable
{
    private const int KeyDownMessage = 0x0100;
    private const string BrushSize = "How wide the brush is";
    private const string Tolerance = "How different a colour can be";
    private const string Shape = "The shape to draw";
    private const string Filled = "Ticked: draw a solid shape";
    private const string Contiguous = "Ticked: only the connected area";
    private const string FontName = "The font for your text";
    private const string FontSize = "The height of the letters";

    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("SpriteEditorTests");
    private readonly FakeDialogs _dialogs = new();
    private readonly MainForm _form;
    private readonly DocumentSession _first;
    private readonly DocumentSession _second;

    /// <summary>Opens two images and shows the first.</summary>
    public ImageStateTests()
    {
        _form = new MainForm(
            new ImageDocument(8, 8, Rgba.White), new DocumentEditorFactory(), _dialogs, _folder.FullName);
        _first = _form.Workspace.Active;
        _second = _form.Workspace.Add(new ImageDocument(8, 8, Rgba.White));
        _form.Workspace.Activate(_first);
    }

    private ToolOptionsBar Bar => FindControls(_form).OfType<ToolOptionsBar>().Single();
    private PalettePanel Palette =>
        _form.OwnedForms.SelectMany(FindControls).OfType<PalettePanel>().Single();
    private ToolsWindow Tools => _form.OwnedForms.OfType<ToolsWindow>().Single();

    /// <summary>Closes the window and deletes the files made by the test.</summary>
    public void Dispose()
    {
        _form.Dispose();
        _folder.Delete(recursive: true);
    }

    /// <summary>Verifies that the palette and both drawing colours belong to the image.</summary>
    [Fact]
    public void Should_RestorePaletteAndColours_When_SwitchingTabs()
    {
        // arrange
        ColourPalette firstPalette = CanvasDriver.CreatePalette(CanvasDriver.Red, CanvasDriver.Blue);
        ColourPalette secondPalette = CanvasDriver.CreatePalette(Rgba.Black, Rgba.White);
        _form.Palettes.Give(firstPalette);
        _first.Canvas.SetColours(CanvasDriver.Blue, CanvasDriver.Red);

        // act
        _form.Workspace.Activate(_second);
        _form.Palettes.Give(secondPalette);
        _second.Canvas.SetColours(Rgba.White, Rgba.Black);
        _form.Workspace.Activate(_first);
        var first = (Palette.Palette, Palette.PrimaryColour, Palette.SecondaryColour);
        _form.Workspace.Activate(_second);
        var second = (Palette.Palette, Palette.PrimaryColour, Palette.SecondaryColour);

        // assert
        Assert.Equal((firstPalette, CanvasDriver.Blue, CanvasDriver.Red), first);
        Assert.Equal((secondPalette, Rgba.White, Rgba.Black), second);
    }

    /// <summary>Verifies that zooming one image leaves the other as it was.</summary>
    [Fact]
    public void Should_RestoreZoom_When_SwitchingTabs()
    {
        // arrange
        _second.Canvas.SetZoom(2);

        // act
        _first.Canvas.SetZoom(12);
        _form.Workspace.Activate(_second);
        double second = _second.Canvas.Zoom;
        _second.Canvas.SetZoom(4);
        _form.Workspace.Activate(_first);

        // assert
        Assert.Equal((2, 12, 4), (second, _first.Canvas.Zoom, _second.Canvas.Zoom));
    }

    /// <summary>Verifies that the tool stays in hand, but draws with the colours of the image being shown.</summary>
    [Fact]
    public void Should_KeepToolButRestoreColours_When_SwitchingTabs()
    {
        // arrange
        _second.Canvas.SetColours(CanvasDriver.Blue, Rgba.White);
        PressShortcut(Keys.P);
        _first.Canvas.SetColours(CanvasDriver.Red, Rgba.Black);

        // act
        _form.Workspace.Activate(_second);
        var second = (_second.Canvas.Tool, Tools.SelectedTool, Palette.PrimaryColour, Palette.SecondaryColour);
        PressShortcut(Keys.E);
        _form.Workspace.Activate(_first);
        var first = (_first.Canvas.Tool, Tools.SelectedTool, Palette.PrimaryColour, Palette.SecondaryColour);

        // assert
        Assert.Equal((EditorTool.Pencil, EditorTool.Pencil, CanvasDriver.Blue, Rgba.White), second);
        Assert.Equal((EditorTool.Eraser, EditorTool.Eraser, CanvasDriver.Red, Rgba.Black), first);
    }

    /// <summary>Verifies that a new image is ready to use with the tool in hand.</summary>
    [Fact]
    public void Should_KeepTool_When_ImageIsAdded()
    {
        // arrange
        PressShortcut(Keys.P);

        // act
        DocumentSession added = _form.Workspace.Add(new ImageDocument(8, 8, Rgba.White));

        // assert
        Assert.Equal((EditorTool.Pencil, EditorTool.Pencil), (added.Canvas.Tool, Tools.SelectedTool));
    }

    /// <summary>Verifies that every setting on the options bar belongs to the image.</summary>
    [Fact]
    public void Should_RestoreEveryToolSetting_When_SwitchingTabs()
    {
        // arrange
        string[] initial = ReadSettings();
        ChangeSettings(size: 7, index: 1, ticked: false, font: "Arial", fontSize: "24", bold: true, align: "Right");
        string[] first = ReadSettings();

        // act
        _form.Workspace.Activate(_second);
        string[] untouched = ReadSettings();
        ChangeSettings(size: 3, index: 1, ticked: false, font: "Courier New", fontSize: "8", bold: false, align: "Centre");
        string[] second = ReadSettings();
        _form.Workspace.Activate(_first);
        string[] firstAgain = ReadSettings();
        _form.Workspace.Activate(_second);
        string[] secondAgain = ReadSettings();

        // assert
        Assert.Equal(initial, untouched);
        Assert.NotEqual(first, second);
        Assert.Equal(first, firstAgain);
        Assert.Equal(second, secondAgain);
    }

    /// <summary>Verifies that Recolour has no settings, because it always does the same thing.</summary>
    [Fact]
    public void Should_ShowNoSettings_When_RecolourIsSelected()
    {
        // act
        PressShortcut(Keys.R);

        // assert
        Assert.Equal(EditorTool.Recolour, _first.Canvas.Tool);
        Assert.DoesNotContain(Bar.Items.Cast<ToolStripItem>(), item => item is not ToolStripSeparator && item.Available);
    }

    /// <summary>Verifies that a number still being typed goes to the image it was typed for.</summary>
    [Fact]
    public void Should_KeepTypedBrushSizeWithImage_When_TabIsSwitchedWhileTyping()
    {
        // arrange
        NumericUpDown box = Find<NumericUpDown>(BrushSize);
        box.Controls.OfType<TextBox>().Single().Text = "9";

        // act
        _form.Workspace.Activate(_second);
        decimal second = box.Value;
        _form.Workspace.Activate(_first);

        // assert
        Assert.Equal((1, 9), (second, box.Value));
        Assert.Equal((9, 1), (_first.Canvas.Options.BrushSize, _second.Canvas.Options.BrushSize));
    }

    /// <summary>Verifies that showing another image's settings does not count as the user choosing something.</summary>
    [Fact]
    public void Should_NotReportChoices_When_SwitchingTabs()
    {
        // arrange
        ChangeSettings(size: 7, index: 1, ticked: false, font: "Arial", fontSize: "24", bold: true, align: "Right");
        int reported = 0;
        Bar.OptionsChanged += (_, _) => reported++;
        Bar.ChoiceCompleted += (_, _) => reported++;

        // act
        _form.Workspace.Activate(_second);
        _form.Workspace.Activate(_first);

        // assert
        Assert.Equal(0, reported);
    }

    /// <summary>Verifies that reading a file again keeps the tool and settings in use for it.</summary>
    [Fact]
    public void Should_KeepToolAndSettings_When_FileIsReloaded()
    {
        // arrange
        string path = Path.Combine(_folder.FullName, "sprite.png");
        ImageFileService.Save(path, _first.Document.Pixels);
        _form.Files.Open(path);
        DocumentSession before = _form.Workspace.Active;
        PressShortcut(Keys.E);
        Find<NumericUpDown>(BrushSize).Value = 5;
        before.Editor.FillSelection(CanvasDriver.Red);
        _dialogs.Reload = true;

        // act
        _form.Files.Open(path);

        // assert
        CanvasControl after = _form.Workspace.Active.Canvas;
        Assert.NotSame(before.Canvas, after);
        Assert.Equal((EditorTool.Eraser, 5), (after.Tool, after.Options.BrushSize));
        Assert.Equal(5, Find<NumericUpDown>(BrushSize).Value);
    }

    private void PressShortcut(Keys key)
    {
        CanvasControl canvas = _form.Workspace.Active.Canvas;
        var message = Message.Create(canvas.Handle, KeyDownMessage, (int)key, 0);
        Assert.True(canvas.PreProcessMessage(ref message));
    }

    private void ChangeSettings(int size, int index, bool ticked, string font, string fontSize, bool bold, string align)
    {
        Find<NumericUpDown>(BrushSize).Value = size;
        Find<NumericUpDown>(Tolerance).Value = size * 2;
        Find<ComboBox>(Shape).SelectedIndex = index;
        Find<CheckBox>(Filled).Checked = ticked;
        Find<CheckBox>(Contiguous).Checked = ticked;
        Find<ComboBox>(FontName).SelectedItem = font;
        Find<ComboBox>(FontSize).Text = fontSize;
        FindButton("Bold").Checked = bold;

        // A hidden button ignores clicks, and these are hidden unless the Text tool is active.
        ToolStripButton alignment = FindButton($"Align {align.ToLowerInvariant()}");
        bool visible = alignment.Available;
        alignment.Available = true;
        alignment.PerformClick();
        alignment.Available = visible;
    }

    private string[] ReadSettings() =>
    [
        $"brush {Find<NumericUpDown>(BrushSize).Value}",
        $"tolerance {Find<NumericUpDown>(Tolerance).Value}",
        $"shape {Find<ComboBox>(Shape).SelectedIndex}",
        $"filled {Find<CheckBox>(Filled).Checked}",
        $"contiguous {Find<CheckBox>(Contiguous).Checked}",
        $"font {Find<ComboBox>(FontName).SelectedItem}",
        $"font size {Find<ComboBox>(FontSize).Text}",
        .. Bar.Items.OfType<ToolStripButton>().Select(button => $"{button.ToolTipText} {button.Checked}")
    ];

    private T Find<T>(string description) where T : Control => (T)Bar.Items.OfType<ToolStripControlHost>()
        .Single(host => host.Control.AccessibleDescription?.StartsWith(description, StringComparison.Ordinal) == true)
        .Control;

    private ToolStripButton FindButton(string help) =>
        Bar.Items.OfType<ToolStripButton>().Single(button => button.ToolTipText == help);

    private static IEnumerable<Control> FindControls(Control parent) =>
        parent.Controls.Cast<Control>().SelectMany(control => FindControls(control).Prepend(control));
}
