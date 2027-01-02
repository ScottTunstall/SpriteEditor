using SpriteEditor.Controls;

namespace SpriteEditor.Tests;

/// <summary>Tests the Move Pixels tool.</summary>
public sealed class MovePixelsToolTests
{
    /// <summary>Verifies that the space left behind is transparent.</summary>
    [Fact]
    public void Should_MoveWholePicture_When_NothingIsSelected()
    {
        // arrange
        using var driver = new CanvasDriver("#R....");
        driver.Canvas.SetTool(EditorTool.MovePixels);

        // act
        driver.Drag([(0, 0), (2, 0)]);

        // assert
        Assert.Equal(["__#R.."], driver.Picture);
    }

    /// <summary>Verifies that the selection follows its pixels.</summary>
    [Fact]
    public void Should_MoveSelectedPixelsAndOutline_When_AreaIsSelected()
    {
        // arrange
        using var driver = new CanvasDriver("#R....");
        driver.SelectArea(0, 0, 1, 1);
        driver.Canvas.SetTool(EditorTool.MovePixels);

        // act
        driver.Drag([(0, 0), (3, 0)]);

        // assert
        Assert.Equal(["_R.#.."], driver.Picture);
        Assert.Equal(["...#.."], driver.Selection);
    }

    /// <summary>Verifies that Ctrl copies instead of moving.</summary>
    [Fact]
    public void Should_LeaveCopyBehind_When_DraggedWithCtrl()
    {
        // arrange
        using var driver = new CanvasDriver("#R....");
        driver.SelectArea(0, 0, 1, 1);
        driver.Canvas.SetTool(EditorTool.MovePixels);

        // act
        driver.Drag([(0, 0), (3, 0)], held: Keys.Control);

        // assert
        Assert.Equal(["#R.#.."], driver.Picture);
    }

    /// <summary>Verifies that pixels move as far as the pointer, across and down.</summary>
    [Fact]
    public void Should_FollowPointer_When_DraggedFromMiddle()
    {
        // arrange
        using var driver = new CanvasDriver(".....", ".#...", ".....");
        driver.SelectArea(1, 1, 1, 1);
        driver.Canvas.SetTool(EditorTool.MovePixels);

        // act
        driver.Drag([(1, 1), (3, 2)]);

        // assert
        Assert.Equal([".....", "._...", "...#."], driver.Picture);
    }

    /// <summary>Verifies that each arrow key moves the pixels and the selection one step.</summary>
    /// <param name="key">The arrow key to press.</param>
    /// <param name="x">The expected column.</param>
    /// <param name="y">The expected row.</param>
    [Theory]
    [InlineData(Keys.Left, 0, 1)]
    [InlineData(Keys.Right, 2, 1)]
    [InlineData(Keys.Up, 1, 0)]
    [InlineData(Keys.Down, 1, 2)]
    public void Should_NudgeSelectedPixels_When_ArrowKeyIsPressed(Keys key, int x, int y)
    {
        // arrange
        using var driver = new CanvasDriver("...", ".#.", "...");
        driver.SelectArea(1, 1, 1, 1);
        driver.Canvas.SetTool(EditorTool.MovePixels);

        // act
        driver.Press(key);

        // assert
        Assert.Equal('#', driver.Picture[y][x]);
        Assert.Equal('_', driver.Picture[1][1]);
        Assert.Equal('#', driver.Selection[y][x]);
    }

    /// <summary>Verifies that Ctrl makes the arrow keys move further.</summary>
    [Fact]
    public void Should_MoveTenPixels_When_ArrowKeyIsPressedWithCtrl()
    {
        // arrange
        using var driver = new CanvasDriver("#...........");
        driver.SelectArea(0, 0, 1, 1);
        driver.Canvas.SetTool(EditorTool.MovePixels);

        // act
        driver.Press(Keys.Right, Keys.Control);

        // assert
        Assert.Equal(["_.........#."], driver.Picture);
    }
}
