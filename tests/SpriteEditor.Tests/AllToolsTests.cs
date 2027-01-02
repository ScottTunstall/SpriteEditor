using SpriteEditor.Controls;

namespace SpriteEditor.Tests;

/// <summary>Tests behaviour that every tool, or every drawing tool, shares.</summary>
public sealed class AllToolsTests
{
    public static TheoryData<EditorTool> Tools => new(Enum.GetValues<EditorTool>());

    /// <summary>Verifies that no tool is missing from the catalogue.</summary>
    /// <param name="tool">The tool to check.</param>
    [Theory]
    [MemberData(nameof(Tools))]
    public void Should_HaveNameShortcutAndHelp_When_ToolIsListed(EditorTool tool)
    {
        // arrange
        // The tool comes from the list of every tool.

        // act
        ToolDefinition definition = ToolCatalogue.Get(tool);

        // assert
        Assert.False(string.IsNullOrWhiteSpace(definition.Name));
        Assert.False(string.IsNullOrWhiteSpace(definition.Shortcut));
        Assert.False(string.IsNullOrWhiteSpace(definition.Help));
    }

    /// <summary>Verifies that every tool has a picture for its button.</summary>
    /// <param name="tool">The tool to check.</param>
    [Theory]
    [MemberData(nameof(Tools))]
    public void Should_HaveIcon_When_ToolIsListed(EditorTool tool)
    {
        // arrange
        using var icons = new ToolIconSet();

        // act
        Bitmap icon = icons.GetImage(tool);

        // assert
        Assert.True(icon.Width > 0);
    }

    /// <summary>Verifies that choosing a tool changes the canvas to match.</summary>
    /// <param name="tool">The tool to check.</param>
    [Theory]
    [MemberData(nameof(Tools))]
    public void Should_ShowCursorAndHelp_When_ToolIsChosen(EditorTool tool)
    {
        // arrange
        using var driver = new CanvasDriver("..");

        // act
        driver.Canvas.SetTool(tool);

        // assert
        Assert.Equal(tool, driver.Canvas.Tool);
        Assert.Same(ToolCursors.Get(tool), driver.Canvas.Cursor);
        Assert.StartsWith(ToolCatalogue.Get(tool).Name, driver.Canvas.GetStatusText(), StringComparison.Ordinal);
    }

    /// <summary>Verifies that Esc cancels a drag that has not finished.</summary>
    /// <param name="tool">The tool to use.</param>
    [Theory]
    [InlineData(EditorTool.Paintbrush)]
    [InlineData(EditorTool.Pencil)]
    [InlineData(EditorTool.Eraser)]
    [InlineData(EditorTool.Gradient)]
    [InlineData(EditorTool.Recolour)]
    [InlineData(EditorTool.Line)]
    [InlineData(EditorTool.Shapes)]
    [InlineData(EditorTool.MovePixels)]
    public void Should_LeavePictureUnchanged_When_EscapeIsPressedDuringDrag(EditorTool tool)
    {
        // arrange
        using var driver = new CanvasDriver("#R..", "B...");
        driver.Canvas.SetTool(tool);
        driver.PressMouse([(0, 0), (2, 1)]);

        // act
        driver.Press(Keys.Escape);

        // assert
        Assert.Equal(["#R..", "B..."], driver.Picture);
        Assert.False(driver.Document.CanUndo);
    }

    /// <summary>Verifies that an undo during a drag stays undone, instead of the drag putting the old picture back.</summary>
    /// <param name="tool">The tool to use.</param>
    [Theory]
    [InlineData(EditorTool.Paintbrush)]
    [InlineData(EditorTool.Line)]
    [InlineData(EditorTool.MovePixels)]
    public void Should_GiveUpDrag_When_ImageChangesDuringIt(EditorTool tool)
    {
        // arrange
        using var driver = new CanvasDriver("....");
        driver.Document.Execute(transaction => transaction.Pixels[3, 0] = CanvasDriver.Blue);
        driver.Canvas.SetTool(tool);
        driver.PressMouse([(0, 0), (1, 0)]);

        // act
        driver.Document.Undo();
        driver.ReleaseMouse(2, 0);

        // assert
        Assert.Equal(["...."], driver.Picture);
        Assert.False(driver.Document.CanUndo);
        Assert.True(driver.Document.CanRedo);
    }

    /// <summary>Verifies that a stroke shows on the canvas while the image itself waits for the button's release.</summary>
    [Fact]
    public void Should_ShowStrokeBeforeImageChanges_When_Painting()
    {
        // arrange
        using var driver = new CanvasDriver("....");
        driver.Canvas.SetTool(EditorTool.Pencil);

        // act
        driver.PressMouse([(0, 0), (2, 0)]);
        using Bitmap shown = driver.Capture();
        string[] during = driver.Picture;
        driver.ReleaseMouse(2, 0);

        // assert
        Assert.Equal(Color.Black.ToArgb(), shown.GetPixel(18, 6).ToArgb());
        Assert.Equal(["...."], during);
        Assert.Equal(["###."], driver.Picture);
    }

    /// <summary>Verifies that the brush size is greyed out while shapes are filled.</summary>
    /// <param name="filled">Whether shapes are filled.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Should_AllowBrushSizeOnlyForOutlines_When_ShapesIsChosen(bool filled)
    {
        // arrange
        using var bar = new ToolOptionsBar();
        bar.SetTool(EditorTool.Shapes);
        ToolStripItem brushSize = bar.Items.OfType<ToolStripControlHost>().First(item => item.Control is NumericUpDown);
        CheckBox filledBox = bar.Items.OfType<ToolStripControlHost>().Select(item => item.Control).OfType<CheckBox>()
            .Single(box => box.Text == "Filled");

        // act
        filledBox.Checked = filled;

        // assert
        Assert.Equal(!filled, brushSize.Enabled);
    }
}
