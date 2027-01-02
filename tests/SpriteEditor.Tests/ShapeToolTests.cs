using SpriteEditor.Controls;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Tests;

/// <summary>Tests the Line and Shapes tools.</summary>
public sealed class ShapeToolTests
{
    /// <summary>Verifies that a line joins the start and end of a drag.</summary>
    [Fact]
    public void Should_DrawStraightLine_When_LineIsDragged()
    {
        // arrange
        using var driver = new CanvasDriver(".....", ".....", ".....", ".....");
        driver.Canvas.SetTool(EditorTool.Line);

        // act
        driver.Drag([(0, 0), (4, 0), (3, 3)]);

        // assert
        Assert.Equal(["#....", ".#...", "..#..", "...#."], driver.Picture);
    }

    /// <summary>Verifies that the right button draws with the secondary colour.</summary>
    [Fact]
    public void Should_DrawWithSecondaryColour_When_LineIsDraggedWithRightButton()
    {
        // arrange
        using var driver = new CanvasDriver("....");
        driver.Canvas.SetTool(EditorTool.Line);

        // act
        driver.Drag([(0, 0), (3, 0)], MouseButtons.Right);

        // assert
        Assert.Equal(["RRRR"], driver.Picture);
    }

    /// <summary>Verifies that the brush size sets the thickness of a line.</summary>
    [Fact]
    public void Should_DrawThickerLine_When_LineBrushSizeIsIncreased()
    {
        // arrange
        using var driver = new CanvasDriver(".....", ".....", ".....", ".....");
        driver.Options.BrushSize = 3;
        driver.Canvas.SetTool(EditorTool.Line);

        // act
        driver.Drag([(1, 1), (3, 1)]);

        // assert
        Assert.Equal(["#####", "#####", "#####", "....."], driver.Picture);
    }

    /// <summary>Verifies that Shift snaps a line to the nearest neat angle.</summary>
    [Fact]
    public void Should_KeepLineLevel_When_LineIsDraggedNearlyLevelWithShift()
    {
        // arrange
        using var driver = new CanvasDriver("..........", "..........");
        driver.Canvas.SetTool(EditorTool.Line);

        // act
        driver.Drag([(0, 0), (9, 1)], held: Keys.Shift);

        // assert
        Assert.Equal(["##########", ".........."], driver.Picture);
    }

    /// <summary>Verifies that a line snaps to a diagonal and keeps its start.</summary>
    [Fact]
    public void Should_SnapToDiagonal_When_LineIsDraggedUpwardsWithShift()
    {
        // arrange
        using var driver = new CanvasDriver(".......", ".......", ".......", ".......", ".......", ".......", ".......");
        driver.Canvas.SetTool(EditorTool.Line);

        // act
        driver.Drag([(1, 5), (5, 0)], held: Keys.Shift);

        // assert
        Assert.Equal([".......", ".....#.", "....#..", "...#...", "..#....", ".#.....", "......."], driver.Picture);
    }

    /// <summary>Verifies that a filled rectangle covers the dragged area.</summary>
    [Fact]
    public void Should_DrawSolidRectangle_When_ShapeIsFilled()
    {
        // arrange
        using var driver = new CanvasDriver(".....", ".....", ".....", ".....");
        driver.Canvas.SetTool(EditorTool.Shapes);

        // act
        driver.Drag([(1, 0), (4, 2)]);

        // assert
        Assert.Equal([".####", ".####", ".####", "....."], driver.Picture);
    }

    /// <summary>Verifies that the brush size sets the thickness of an outline.</summary>
    /// <param name="brushSize">The thickness of the outline.</param>
    /// <param name="beside">The expected second and fourth rows.</param>
    /// <param name="middle">The expected middle row.</param>
    [Theory]
    [InlineData(1, "#...#", "#...#")]
    [InlineData(2, "#####", "##.##")]
    public void Should_DrawOutline_When_ShapeIsNotFilled(int brushSize, string beside, string middle)
    {
        // arrange
        using var driver = new CanvasDriver(".....", ".....", ".....", ".....", ".....");
        driver.Options.Filled = false;
        driver.Options.BrushSize = brushSize;
        driver.Canvas.SetTool(EditorTool.Shapes);

        // act
        driver.Drag([(0, 0), (4, 4)]);

        // assert
        Assert.Equal(["#####", beside, middle, beside, "#####"], driver.Picture);
    }

    /// <summary>Verifies that an ellipse leaves the corners of the dragged area alone.</summary>
    [Fact]
    public void Should_DrawEllipse_When_EllipseIsChosen()
    {
        // arrange
        using var driver = new CanvasDriver(".....", ".....", ".....", ".....", ".....");
        driver.Options.Shape = EditorShapeKind.Ellipse;
        driver.Canvas.SetTool(EditorTool.Shapes);

        // act
        driver.Drag([(0, 0), (4, 4)], MouseButtons.Right);

        // assert
        Assert.Equal([".RRR.", "RRRRR", "RRRRR", "RRRRR", ".RRR."], driver.Picture);
    }

    /// <summary>Verifies that Shift makes both sides as long as the longer one.</summary>
    [Fact]
    public void Should_DrawSquare_When_ShapeIsDraggedWithShift()
    {
        // arrange
        using var driver = new CanvasDriver(".....", ".....", ".....", ".....");
        driver.Canvas.SetTool(EditorTool.Shapes);

        // act
        driver.Drag([(0, 0), (2, 1)], held: Keys.Shift);

        // assert
        Assert.Equal(["###..", "###..", "###..", "....."], driver.Picture);
    }

    /// <summary>Verifies that a square keeps the corner where the drag started.</summary>
    [Fact]
    public void Should_GrowSquareTowardsPointer_When_ShapeIsDraggedUpAndLeftWithShift()
    {
        // arrange
        using var driver = new CanvasDriver(".....", ".....", ".....", ".....");
        driver.Canvas.SetTool(EditorTool.Shapes);

        // act
        driver.Drag([(4, 3), (2, 2)], held: Keys.Shift);

        // assert
        Assert.Equal([".....", "..###", "..###", "..###"], driver.Picture);
    }
}
