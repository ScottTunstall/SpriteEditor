using SpriteEditor.Controls;
using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Tests;

/// <summary>Tests the Paintbrush, Pencil, Eraser, and Colour Picker.</summary>
public sealed class PaintingToolTests
{
    /// <summary>Verifies that the left button paints every pixel along a drag.</summary>
    [Fact]
    public void Should_PaintWithPrimaryColour_When_PaintbrushIsDraggedWithLeftButton()
    {
        // arrange
        using var driver = new CanvasDriver("......", "......", "......", "......");
        driver.Canvas.SetTool(EditorTool.Paintbrush);

        // act
        driver.Drag([(1, 1), (4, 1)]);

        // assert
        Assert.Equal(["......", ".####.", "......", "......"], driver.Picture);
    }

    /// <summary>Verifies that the right button paints with the secondary colour.</summary>
    [Fact]
    public void Should_PaintWithSecondaryColour_When_PaintbrushIsUsedWithRightButton()
    {
        // arrange
        using var driver = new CanvasDriver("......", "......", "......", "......");
        driver.Canvas.SetTool(EditorTool.Paintbrush);

        // act
        driver.Click(2, 1, MouseButtons.Right);

        // assert
        Assert.Equal(["......", "..R...", "......", "......"], driver.Picture);
    }

    /// <summary>Verifies that the brush size sets the width of the paint.</summary>
    [Fact]
    public void Should_PaintWiderArea_When_PaintbrushSizeIsIncreased()
    {
        // arrange
        using var driver = new CanvasDriver("......", "......", "......", "......");
        driver.Options.BrushSize = 3;
        driver.Canvas.SetTool(EditorTool.Paintbrush);

        // act
        driver.Click(2, 1);

        // assert
        Assert.Equal([".###..", ".###..", ".###..", "......"], driver.Picture);
    }

    /// <summary>Verifies that painting stays inside the selection.</summary>
    [Fact]
    public void Should_PaintOnlyInsideSelection_When_PaintbrushCrossesItsEdge()
    {
        // arrange
        using var driver = new CanvasDriver("......", "......", "......", "......");
        driver.SelectArea(2, 0, 2, 4);
        driver.Canvas.SetTool(EditorTool.Paintbrush);

        // act
        driver.Drag([(0, 1), (5, 1)]);

        // assert
        Assert.Equal(["......", "..##..", "......", "......"], driver.Picture);
    }

    /// <summary>Verifies that one drag is one undoable action.</summary>
    [Fact]
    public void Should_UndoWholeStroke_When_PaintbrushWasDraggedThroughSeveralPoints()
    {
        // arrange
        using var driver = new CanvasDriver("......", "......", "......", "......");
        driver.Canvas.SetTool(EditorTool.Paintbrush);
        driver.Drag([(0, 0), (3, 0), (3, 3)]);

        // act
        driver.Document.Undo();

        // assert
        Assert.Equal(["......", "......", "......", "......"], driver.Picture);
        Assert.False(driver.Document.CanUndo);
    }

    /// <summary>Verifies that the pencil ignores the brush size.</summary>
    [Fact]
    public void Should_DrawOnePixelWideLine_When_PencilIsDraggedWithLargeBrushSize()
    {
        // arrange
        using var driver = new CanvasDriver("......", "......", "......", "......");
        driver.Options.BrushSize = 5;
        driver.Canvas.SetTool(EditorTool.Pencil);

        // act
        driver.Drag([(1, 2), (3, 2)]);

        // assert
        Assert.Equal(["......", "......", ".###..", "......"], driver.Picture);
    }

    /// <summary>Verifies that the right button draws with the secondary colour.</summary>
    [Fact]
    public void Should_DrawWithSecondaryColour_When_PencilIsUsedWithRightButton()
    {
        // arrange
        using var driver = new CanvasDriver("......", "......", "......", "......");
        driver.Canvas.SetTool(EditorTool.Pencil);

        // act
        driver.Click(0, 3, MouseButtons.Right);

        // assert
        Assert.Equal(["......", "......", "......", "R....."], driver.Picture);
    }

    /// <summary>Verifies that the eraser clears pixels with either button.</summary>
    [Fact]
    public void Should_MakePixelsTransparent_When_EraserIsDragged()
    {
        // arrange
        using var driver = new CanvasDriver("####", "####");
        driver.Canvas.SetTool(EditorTool.Eraser);

        // act
        driver.Drag([(0, 0), (1, 0)]);
        driver.Click(3, 1, MouseButtons.Right);

        // assert
        Assert.Equal(["__##", "###_"], driver.Picture);
    }

    /// <summary>Verifies that the brush size also applies to the eraser.</summary>
    [Fact]
    public void Should_EraseWiderArea_When_EraserSizeIsIncreased()
    {
        // arrange
        using var driver = new CanvasDriver("####", "####");
        driver.Options.BrushSize = 2;
        driver.Canvas.SetTool(EditorTool.Eraser);

        // act
        driver.Click(1, 0);

        // assert
        Assert.Equal(["#__#", "#__#"], driver.Picture);
    }

    /// <summary>Verifies that a left-click picks only the primary colour.</summary>
    [Fact]
    public void Should_SetPrimaryColour_When_ColourPickerIsLeftClicked()
    {
        // arrange
        using var driver = new CanvasDriver("B.");
        driver.Canvas.SetTool(EditorTool.ColourPicker);

        // act
        driver.Click(0, 0);

        // assert
        Assert.Equal(CanvasDriver.Blue, driver.Canvas.PrimaryColour);
        Assert.Equal(CanvasDriver.Red, driver.Canvas.SecondaryColour);
    }

    /// <summary>Verifies that a right-click picks only the secondary colour.</summary>
    [Fact]
    public void Should_SetSecondaryColour_When_ColourPickerIsRightClicked()
    {
        // arrange
        using var driver = new CanvasDriver("B.");
        driver.Canvas.SetTool(EditorTool.ColourPicker);

        // act
        driver.Click(0, 0, MouseButtons.Right);

        // assert
        Assert.Equal(Rgba.Black, driver.Canvas.PrimaryColour);
        Assert.Equal(CanvasDriver.Blue, driver.Canvas.SecondaryColour);
    }

    /// <summary>Verifies that picking a colour is not an edit.</summary>
    [Fact]
    public void Should_LeavePictureUnchanged_When_ColourPickerIsUsed()
    {
        // arrange
        using var driver = new CanvasDriver("B.");
        driver.Canvas.SetTool(EditorTool.ColourPicker);

        // act
        driver.Click(0, 0);

        // assert
        Assert.Equal(["B."], driver.Picture);
        Assert.False(driver.Document.CanUndo);
    }
}
