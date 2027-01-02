using SpriteEditor.Controls;

namespace SpriteEditor.Tests;

/// <summary>Tests behavior that every tool, or every drawing tool, shares.</summary>
public sealed class AllToolsTests
{
    public static TheoryData<EditorTool> Tools => new(Enum.GetValues<EditorTool>());

    /// <summary>Verifies that no tool is missing from the catalog.</summary>
    /// <param name="tool">The tool to check.</param>
    [Theory]
    [MemberData(nameof(Tools))]
    public void Should_HaveNameShortcutAndHelp_When_ToolIsListed(EditorTool tool)
    {
        // arrange
        // The tool comes from the list of every tool.

        // act
        ToolDefinition definition = ToolCatalog.Get(tool);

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
        Assert.StartsWith(ToolCatalog.Get(tool).Name, driver.Canvas.GetStatusText(), StringComparison.Ordinal);
    }

    /// <summary>Verifies that Esc cancels a drag that has not finished.</summary>
    /// <param name="tool">The tool to use.</param>
    [Theory]
    [InlineData(EditorTool.Paintbrush)]
    [InlineData(EditorTool.Pencil)]
    [InlineData(EditorTool.Eraser)]
    [InlineData(EditorTool.Gradient)]
    [InlineData(EditorTool.Recolor)]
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
