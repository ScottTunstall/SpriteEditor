using SpriteEditor.Controls;
using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Tests;

/// <summary>Tests that drawing only ever uses the colours in the palette.</summary>
public sealed class PaletteLimitTests
{
    private static readonly Rgba DarkRed = new(120, 0, 0, 255);
    private static readonly Rgba Sky = new(40, 60, 250, 255);

    /// <summary>Verifies that no tool can place a colour that the palette lacks.</summary>
    /// <param name="tool">The tool to use.</param>
    /// <param name="button">The mouse button to use.</param>
    [Theory]
    [InlineData(EditorTool.Paintbrush, MouseButtons.Left)]
    [InlineData(EditorTool.Paintbrush, MouseButtons.Right)]
    [InlineData(EditorTool.Pencil, MouseButtons.Left)]
    [InlineData(EditorTool.PaintBucket, MouseButtons.Left)]
    [InlineData(EditorTool.Gradient, MouseButtons.Left)]
    [InlineData(EditorTool.Gradient, MouseButtons.Right)]
    [InlineData(EditorTool.Recolour, MouseButtons.Left)]
    [InlineData(EditorTool.Line, MouseButtons.Left)]
    [InlineData(EditorTool.Shapes, MouseButtons.Left)]
    public void Should_PlotOnlyPaletteColours_When_ToolIsDragged(EditorTool tool, MouseButtons button)
    {
        // arrange
        using var driver = new CanvasDriver("........", "........", "........", "........");
        driver.Canvas.SetPalette(CanvasDriver.CreatePalette(Rgba.Black, CanvasDriver.Blue));
        driver.Canvas.SetColours(DarkRed, Sky);
        driver.Canvas.SetTool(tool);

        // act
        driver.Drag([(0, 0), (7, 3)], button);

        // assert
        string changed = string.Concat(driver.Picture).Replace(".", "", StringComparison.Ordinal);
        Assert.NotEmpty(changed);
        Assert.DoesNotContain(changed, pixel => pixel is not ('#' or 'B'));
    }

    /// <summary>Verifies that copies use the closest palette colour, while the original keeps its own.</summary>
    [Fact]
    public void Should_CopyWithClosestColour_When_ClonedColourIsNotInPalette()
    {
        // arrange
        using var driver = new CanvasDriver("R_...");
        driver.Canvas.SetPalette(CanvasDriver.CreatePalette(Rgba.Black, CanvasDriver.Blue));
        driver.Canvas.SetTool(EditorTool.CloneStamp);
        driver.Click(0, 0, held: Keys.Control);

        // act
        driver.Drag([(3, 0), (4, 0)]);

        // assert
        Assert.Equal(["R_.#_"], driver.Picture);
    }

    /// <summary>Verifies that picking a colour that the palette lacks gives the closest one.</summary>
    [Fact]
    public void Should_PickClosestColour_When_PickedColourIsNotInPalette()
    {
        // arrange
        using var driver = new CanvasDriver("w.");
        driver.Canvas.SetPalette(CanvasDriver.CreatePalette(Rgba.White, Rgba.Black));
        driver.Canvas.SetColours(Rgba.Black, Rgba.Black);
        driver.Canvas.SetTool(EditorTool.ColourPicker);

        // act
        driver.Click(0, 0);

        // assert
        Assert.Equal(Rgba.White, driver.Canvas.PrimaryColour);
    }

    /// <summary>Verifies that a new palette changes the drawing colours but not the picture.</summary>
    [Fact]
    public void Should_ChangeDrawingColoursOnly_When_PaletteIsReplaced()
    {
        // arrange
        using var driver = new CanvasDriver("R.");

        // act
        driver.Canvas.SetPalette(CanvasDriver.CreatePalette(DarkRed, Sky));

        // assert
        Assert.Equal((DarkRed, DarkRed), (driver.Canvas.PrimaryColour, driver.Canvas.SecondaryColour));
        Assert.Equal(["R."], driver.Picture);
    }
}
