using SpriteEditor.Controls;

namespace SpriteEditor.Tests;

/// <summary>Tests the Rectangle, Lasso, Ellipse, Magic Wand, and Move Selection tools.</summary>
public sealed class SelectionToolTests
{
    /// <summary>Verifies that both corners of the drag are included.</summary>
    [Fact]
    public void Should_SelectDraggedArea_When_RectangleSelectIsUsed()
    {
        // arrange
        using var driver = new CanvasDriver("......", "......", "......", "......");
        driver.Canvas.SetTool(EditorTool.RectangleSelect);

        // act
        driver.Drag([(1, 1), (3, 2)]);

        // assert
        Assert.Equal(["......", ".###..", ".###..", "......"], driver.Selection);
    }

    /// <summary>Verifies that Shift makes both sides as long as the longer one.</summary>
    [Fact]
    public void Should_SelectSquare_When_RectangleSelectIsUsedWithShift()
    {
        // arrange
        using var driver = new CanvasDriver("......", "......", "......", "......");
        driver.Canvas.SetTool(EditorTool.RectangleSelect);

        // act
        driver.Drag([(0, 0), (2, 1)], held: Keys.Shift);

        // assert
        Assert.Equal(["###...", "###...", "###...", "......"], driver.Selection);
    }

    /// <summary>Verifies how each key and button combines a new area with the old one.</summary>
    /// <param name="button">The mouse button to use.</param>
    /// <param name="held">The key held down.</param>
    /// <param name="expected">The expected selection.</param>
    [Theory]
    [InlineData(MouseButtons.Left, Keys.None, "...##.")]
    [InlineData(MouseButtons.Left, Keys.Control, ".####.")]
    [InlineData(MouseButtons.Left, Keys.Alt, ".##...")]
    [InlineData(MouseButtons.Right, Keys.Alt, "...#..")]
    [InlineData(MouseButtons.Right, Keys.Control, ".##.#.")]
    public void Should_CombineWithSelection_When_KeyIsHeld(MouseButtons button, Keys held, string expected)
    {
        // arrange
        using var driver = new CanvasDriver("......");
        driver.SelectArea(1, 0, 3, 1);
        driver.Canvas.SetTool(EditorTool.RectangleSelect);

        // act
        driver.Drag([(3, 0), (4, 0)], button, held);

        // assert
        Assert.Equal([expected], driver.Selection);
    }

    /// <summary>Verifies that the lasso closes back to its start.</summary>
    [Fact]
    public void Should_SelectEnclosedPixels_When_LassoIsDraggedAroundThem()
    {
        // arrange
        using var driver = new CanvasDriver("......", "......", "......", "......");
        driver.Canvas.SetTool(EditorTool.LassoSelect);

        // act
        driver.Drag([(1, 0), (4, 0), (4, 3), (1, 3)]);

        // assert
        Assert.Equal([".###..", ".###..", ".###..", "......"], driver.Selection);
    }

    /// <summary>Verifies that an ellipse leaves out the corners of the dragged area.</summary>
    [Fact]
    public void Should_SelectOval_When_EllipseSelectIsUsed()
    {
        // arrange
        using var driver = new CanvasDriver(".....", ".....", ".....", ".....", ".....");
        driver.Canvas.SetTool(EditorTool.EllipseSelect);

        // act
        driver.Drag([(0, 0), (4, 4)]);

        // assert
        Assert.Equal([".###.", "#####", "#####", "#####", ".###."], driver.Selection);
    }

    /// <summary>Verifies that Shift makes a circle that keeps the corner where the drag started.</summary>
    [Fact]
    public void Should_SelectCircle_When_EllipseSelectIsDraggedUpAndLeftWithShift()
    {
        // arrange
        using var driver = new CanvasDriver("......", "......", "......", "......", "......");
        driver.Canvas.SetTool(EditorTool.EllipseSelect);

        // act
        driver.Drag([(5, 4), (1, 3)], held: Keys.Shift);

        // assert
        Assert.Equal(["..###.", ".#####", ".#####", ".#####", "..###."], driver.Selection);
    }

    /// <summary>Verifies that the wand stops where the colour changes.</summary>
    [Fact]
    public void Should_SelectConnectedColour_When_MagicWandIsClicked()
    {
        // arrange
        using var driver = new CanvasDriver("..#.", "..#.");
        driver.Canvas.SetTool(EditorTool.MagicWand);

        // act
        driver.Click(0, 0);

        // assert
        Assert.Equal(["##..", "##.."], driver.Selection);
    }

    /// <summary>Verifies that Shift selects areas that are not connected.</summary>
    [Fact]
    public void Should_SelectColourEverywhere_When_MagicWandIsClickedWithShift()
    {
        // arrange
        using var driver = new CanvasDriver("..#.", "..#.");
        driver.Canvas.SetTool(EditorTool.MagicWand);

        // act
        driver.Click(0, 0, held: Keys.Shift);

        // assert
        Assert.Equal(["##.#", "##.#"], driver.Selection);
    }

    /// <summary>Verifies that Ctrl keeps what was already selected.</summary>
    [Fact]
    public void Should_AddToSelection_When_MagicWandIsClickedWithCtrl()
    {
        // arrange
        using var driver = new CanvasDriver("..#.");
        driver.Canvas.SetTool(EditorTool.MagicWand);
        driver.Click(0, 0);

        // act
        driver.Click(3, 0, held: Keys.Control);

        // assert
        Assert.Equal(["##.#"], driver.Selection);
    }

    /// <summary>Verifies that the picture stays where it is.</summary>
    [Fact]
    public void Should_MoveOnlyOutline_When_MoveSelectionIsDragged()
    {
        // arrange
        using var driver = new CanvasDriver("##....");
        driver.SelectArea(0, 0, 2, 1);
        driver.Canvas.SetTool(EditorTool.MoveSelection);

        // act
        driver.Drag([(0, 0), (3, 0)]);

        // assert
        Assert.Equal(["...##."], driver.Selection);
        Assert.Equal(["##...."], driver.Picture);
    }

    /// <summary>Verifies that the selection moves as far as the pointer, across and down.</summary>
    [Fact]
    public void Should_FollowPointer_When_MoveSelectionIsDraggedFromMiddle()
    {
        // arrange
        using var driver = new CanvasDriver("......", "......", "......", "......");
        driver.SelectArea(1, 1, 2, 1);
        driver.Canvas.SetTool(EditorTool.MoveSelection);

        // act
        driver.Drag([(2, 1), (4, 3)]);

        // assert
        Assert.Equal(["......", "......", "......", "...##."], driver.Selection);
    }

    /// <summary>Verifies that there is nothing to move without a selection.</summary>
    [Fact]
    public void Should_SelectNothing_When_MoveSelectionIsDraggedWithoutSelection()
    {
        // arrange
        using var driver = new CanvasDriver("##....");
        driver.Canvas.SetTool(EditorTool.MoveSelection);

        // act
        driver.Drag([(0, 0), (3, 0)]);

        // assert
        Assert.Null(driver.Document.Selection);
        Assert.False(driver.Document.CanUndo);
    }
}
