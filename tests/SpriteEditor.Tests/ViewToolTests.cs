using SpriteEditor.Controls;
using SpriteEditor.Core.Geometry;

namespace SpriteEditor.Tests;

/// <summary>Tests the Zoom and Pan tools.</summary>
public sealed class ViewToolTests
{
    /// <summary>Verifies that a left-click moves closer.</summary>
    [Fact]
    public void Should_ZoomIn_When_ZoomIsLeftClicked()
    {
        // arrange
        using var driver = new CanvasDriver("......", "......", "......", "......");
        driver.Canvas.SetTool(EditorTool.Zoom);
        double before = driver.Canvas.Zoom;

        // act
        driver.Click(2, 2);

        // assert
        Assert.True(driver.Canvas.Zoom > before);
    }

    /// <summary>Verifies that a right-click moves further away.</summary>
    [Fact]
    public void Should_ZoomOut_When_ZoomIsRightClicked()
    {
        // arrange
        using var driver = new CanvasDriver("......", "......", "......", "......");
        driver.Canvas.SetTool(EditorTool.Zoom);
        double before = driver.Canvas.Zoom;

        // act
        driver.Click(2, 2, MouseButtons.Right);

        // assert
        Assert.True(driver.Canvas.Zoom < before);
    }

    /// <summary>Verifies that the dragged area ends up in the middle of the canvas.</summary>
    [Fact]
    public void Should_FillCanvasWithArea_When_ZoomIsDraggedAroundIt()
    {
        // arrange
        using var driver = new CanvasDriver("........", "........", "........", "........", "........", "........", "........", "........");
        driver.Canvas.SetTool(EditorTool.Zoom);
        double before = driver.Canvas.Zoom;

        // act
        driver.Drag([(4, 4), (7, 7)]);

        // assert
        Assert.True(driver.Canvas.Zoom > before);
        Assert.InRange(driver.PixelAt(4, 4)!.Value.X, 5, 6);
    }

    /// <summary>Verifies that the picture follows the pointer.</summary>
    [Fact]
    public void Should_SlidePicture_When_PanIsDragged()
    {
        // arrange
        using var driver = new CanvasDriver("......", "......", "......", "......");
        driver.Canvas.SetTool(EditorTool.Pan);

        // act
        driver.Drag([(1, 1), (3, 2)]);

        // assert
        Assert.Equal(new PixelPoint(1, 1), driver.PixelAt(3, 2));
    }

    /// <summary>Verifies that Space pans with any tool.</summary>
    [Fact]
    public void Should_SlidePictureInsteadOfPainting_When_SpaceIsHeldWithPaintbrush()
    {
        // arrange
        using var driver = new CanvasDriver("......", "......", "......", "......");
        driver.Canvas.SetTool(EditorTool.Paintbrush);
        driver.KeyDown(Keys.Space);

        // act
        driver.Drag([(1, 1), (3, 2)]);
        driver.KeyUp(Keys.Space);

        // assert
        Assert.Equal(new PixelPoint(1, 1), driver.PixelAt(3, 2));
        Assert.Equal(["......", "......", "......", "......"], driver.Picture);
    }

    /// <summary>Verifies that the chosen tool comes back after panning.</summary>
    [Fact]
    public void Should_PaintAgain_When_SpaceIsReleased()
    {
        // arrange
        using var driver = new CanvasDriver("...");
        driver.Canvas.SetTool(EditorTool.Paintbrush);
        driver.KeyDown(Keys.Space);

        // act
        driver.KeyUp(Keys.Space);
        driver.Click(1, 0);

        // assert
        Assert.Equal([".#."], driver.Picture);
    }

    /// <summary>Verifies that changing the view is not an edit.</summary>
    /// <param name="tool">The tool to use.</param>
    [Theory]
    [InlineData(EditorTool.Zoom)]
    [InlineData(EditorTool.Pan)]
    public void Should_LeavePictureUnchanged_When_ViewToolIsUsed(EditorTool tool)
    {
        // arrange
        using var driver = new CanvasDriver("#R", ".B");
        driver.Canvas.SetTool(tool);

        // act
        driver.Drag([(0, 0), (1, 1)]);

        // assert
        Assert.Equal(["#R", ".B"], driver.Picture);
        Assert.False(driver.Document.CanUndo);
    }
}
