using SpriteEditor.Controls;
using SpriteEditor.Core.Geometry;

namespace SpriteEditor.Tests;

/// <summary>Tests placing single pixels with the number pad.</summary>
public sealed class NumberPadTests
{
    /// <summary>Verifies that the first key only shows the cursor.</summary>
    [Fact]
    public void Should_ShowCursorInCorner_When_MouseIsNotOverPicture()
    {
        // arrange
        using var driver = new CanvasDriver("...", "...", "...");

        // act
        driver.PressPad(Keys.NumPad6);

        // assert
        Assert.Equal(PixelPoint.Zero, driver.Canvas.CursorPosition);
        Assert.Equal(["...", "...", "..."], driver.Picture);
        Assert.False(driver.Document.CanUndo);
    }

    /// <summary>Verifies that the cursor starts where the mouse is.</summary>
    [Fact]
    public void Should_ShowCursorUnderMouse_When_MouseIsOverPicture()
    {
        // arrange
        using var driver = new CanvasDriver("...", "...", "...");
        driver.PixelAt(2, 1);

        // act
        driver.PressPad(Keys.NumPad4);

        // assert
        Assert.Equal(new PixelPoint(2, 1), driver.Canvas.CursorPosition);
    }

    /// <summary>Verifies every direction, with Num Lock on and off.</summary>
    /// <param name="key">The key to press.</param>
    /// <param name="x">The expected column.</param>
    /// <param name="y">The expected row.</param>
    [Theory]
    [InlineData(Keys.NumPad4, 0, 1)]
    [InlineData(Keys.NumPad6, 2, 1)]
    [InlineData(Keys.NumPad8, 1, 0)]
    [InlineData(Keys.NumPad2, 1, 2)]
    [InlineData(Keys.Left, 0, 1)]
    [InlineData(Keys.Right, 2, 1)]
    [InlineData(Keys.Up, 1, 0)]
    [InlineData(Keys.Down, 1, 2)]
    public void Should_MoveOnePixel_When_DirectionIsPressed(Keys key, int x, int y)
    {
        // arrange
        using var driver = new CanvasDriver("...", "...", "...");
        driver.PixelAt(1, 1);
        driver.PressPad(Keys.NumPad6);

        // act
        driver.PressPad(key);

        // assert
        Assert.Equal(new PixelPoint(x, y), driver.Canvas.CursorPosition);
    }

    /// <summary>Verifies that Ctrl makes the cursor move further.</summary>
    [Fact]
    public void Should_MoveTenPixels_When_DirectionIsPressedWithCtrl()
    {
        // arrange
        using var driver = new CanvasDriver("............");
        driver.PressPad(Keys.NumPad6);

        // act
        driver.PressPad(Keys.NumPad6, Keys.Control);

        // assert
        Assert.Equal(new PixelPoint(10, 0), driver.Canvas.CursorPosition);
    }

    /// <summary>Verifies that the cursor cannot leave the picture.</summary>
    /// <param name="key">The key to press.</param>
    /// <param name="x">The expected column.</param>
    /// <param name="y">The expected row.</param>
    [Theory]
    [InlineData(Keys.NumPad4, 0, 1)]
    [InlineData(Keys.NumPad6, 2, 1)]
    [InlineData(Keys.NumPad8, 1, 0)]
    [InlineData(Keys.NumPad2, 1, 2)]
    public void Should_StopAtEdge_When_MovingPastIt(Keys key, int x, int y)
    {
        // arrange
        using var driver = new CanvasDriver("...", "...", "...");
        driver.PixelAt(1, 1);
        driver.PressPad(Keys.NumPad6);

        // act
        driver.PressPad(key, Keys.Control);

        // assert
        Assert.Equal(new PixelPoint(x, y), driver.Canvas.CursorPosition);
    }

    /// <summary>Verifies that the cursor stays in view when the picture is larger than the canvas.</summary>
    /// <param name="across">The key for the horizontal direction.</param>
    /// <param name="down">The key for the vertical direction.</param>
    /// <param name="corner">The column and row of the corner to reach.</param>
    [Theory]
    [InlineData(Keys.NumPad4, Keys.NumPad8, 0)]
    [InlineData(Keys.NumPad6, Keys.NumPad2, 19)]
    public void Should_ScrollToCursor_When_ItLeavesVisibleArea(Keys across, Keys down, int corner)
    {
        // arrange
        using var driver = new CanvasDriver(Enumerable.Repeat(new string('.', 20), 20).ToArray());
        driver.Canvas.SetZoom(driver.Canvas.Zoom * 2);
        driver.PixelAt(10, 10);
        driver.PressPad(Keys.NumPad6);

        // act
        driver.PressPad(across, Keys.Control);
        driver.PressPad(down, Keys.Control);

        // assert
        Assert.Equal(new PixelPoint(corner, corner), driver.PixelAt(corner, corner));
    }

    /// <summary>Verifies that Enter uses the primary colour, and Shift+Enter the secondary colour.</summary>
    /// <param name="held">The key held down.</param>
    /// <param name="expected">The expected bottom row.</param>
    [Theory]
    [InlineData(Keys.None, ".#.")]
    [InlineData(Keys.Shift, ".R.")]
    public void Should_PlotPixel_When_EnterIsPressed(Keys held, string expected)
    {
        // arrange
        using var driver = new CanvasDriver("...", "...", "...");
        driver.PixelAt(1, 2);
        driver.PressPad(Keys.NumPad6);

        // act
        driver.PressPad(Keys.Enter, held);

        // assert
        Assert.Equal(["...", "...", expected], driver.Picture);
    }

    /// <summary>Verifies that Del makes the pixel transparent, with Num Lock on and off.</summary>
    /// <param name="key">The key to press.</param>
    [Theory]
    [InlineData(Keys.Decimal)]
    [InlineData(Keys.Delete)]
    public void Should_ErasePixel_When_DelIsPressed(Keys key)
    {
        // arrange
        using var driver = new CanvasDriver("##", "##");
        driver.PixelAt(1, 0);
        driver.PressPad(Keys.NumPad6);

        // act
        driver.PressPad(key);

        // assert
        Assert.Equal(["#_", "##"], driver.Picture);
    }

    /// <summary>Verifies that each plotted pixel is one undoable action.</summary>
    [Fact]
    public void Should_RestorePixel_When_PlotIsUndone()
    {
        // arrange
        using var driver = new CanvasDriver("...", "...", "...");
        driver.PressPad(Keys.NumPad6);
        driver.PressPad(Keys.Enter);
        driver.PressPad(Keys.NumPad6);
        driver.PressPad(Keys.Enter);

        // act
        driver.Document.Undo();

        // assert
        Assert.Equal(["#..", "...", "..."], driver.Picture);
    }

    /// <summary>Verifies that plotting stays inside the selection.</summary>
    [Fact]
    public void Should_LeavePixel_When_CursorIsOutsideSelection()
    {
        // arrange
        using var driver = new CanvasDriver("...", "...", "...");
        driver.SelectArea(1, 1, 2, 2);
        driver.PressPad(Keys.NumPad6);

        // act
        driver.PressPad(Keys.Enter);

        // assert
        Assert.Equal(["...", "...", "..."], driver.Picture);
    }

    /// <summary>Verifies that the editing keys do nothing until a direction has been pressed.</summary>
    /// <param name="key">The key to press.</param>
    [Theory]
    [InlineData(Keys.Enter)]
    [InlineData(Keys.Decimal)]
    [InlineData(Keys.Delete)]
    public void Should_LeavePictureUnchanged_When_CursorIsNotShowing(Keys key)
    {
        // arrange
        using var driver = new CanvasDriver("##", "##");
        driver.PixelAt(0, 0);

        // act
        driver.PressPad(key);

        // assert
        Assert.Equal(["##", "##"], driver.Picture);
        Assert.False(driver.Document.CanUndo);
    }

    /// <summary>Verifies that Del at the cursor cannot also run the Delete menu command.</summary>
    /// <param name="key">The key to press.</param>
    [Theory]
    [InlineData(Keys.NumPad6)]
    [InlineData(Keys.Enter)]
    [InlineData(Keys.Decimal)]
    [InlineData(Keys.Delete)]
    public void Should_KeepKeyFromMenus_When_CursorIsShowing(Keys key)
    {
        // arrange
        using var driver = new CanvasDriver("...", "...", "...");
        driver.PressPad(Keys.NumPad6);

        // act
        bool kept = driver.PressPad(key);

        // assert
        Assert.True(kept);
    }

    /// <summary>Verifies that Del keeps its usual meaning until the cursor is showing.</summary>
    [Fact]
    public void Should_LeaveDelForMenus_When_CursorIsNotShowing()
    {
        // arrange
        using var driver = new CanvasDriver("...", "...", "...");

        // act
        bool kept = driver.PressPad(Keys.Delete);

        // assert
        Assert.False(kept);
    }

    /// <summary>Verifies that only the number pad edits at the cursor.</summary>
    /// <param name="key">The key to press.</param>
    [Theory]
    [InlineData(Keys.Enter)]
    [InlineData(Keys.Delete)]
    [InlineData(Keys.Right)]
    [InlineData(Keys.Down)]
    public void Should_LeavePictureUnchanged_When_OrdinaryKeyIsPressed(Keys key)
    {
        // arrange
        using var driver = new CanvasDriver("BB", "BB");
        driver.PressPad(Keys.NumPad6);

        // act
        driver.Press(key);

        // assert
        Assert.Equal(["BB", "BB"], driver.Picture);
        Assert.False(driver.Document.CanUndo);
        Assert.Equal(PixelPoint.Zero, driver.Canvas.CursorPosition);
    }

    /// <summary>Verifies that Esc hides the cursor.</summary>
    [Fact]
    public void Should_StopPlotting_When_EscapeIsPressed()
    {
        // arrange
        using var driver = new CanvasDriver("...", "...", "...");
        driver.PressPad(Keys.NumPad6);
        driver.Press(Keys.Escape);

        // act
        driver.PressPad(Keys.Enter);

        // assert
        Assert.Equal(["...", "...", "..."], driver.Picture);
        Assert.False(driver.Document.CanUndo);
    }

    /// <summary>Verifies that clicking hides the cursor.</summary>
    [Fact]
    public void Should_StopPlotting_When_MouseIsClicked()
    {
        // arrange
        using var driver = new CanvasDriver("...", "...", "...");
        driver.Canvas.SetTool(EditorTool.Pan);
        driver.PressPad(Keys.NumPad6);
        driver.Click(1, 1);

        // act
        driver.PressPad(Keys.Enter);

        // assert
        Assert.Equal(["...", "...", "..."], driver.Picture);
        Assert.False(driver.Document.CanUndo);
    }

    /// <summary>Verifies that the number pad cannot interrupt a mouse drag.</summary>
    [Fact]
    public void Should_LeavePictureUnchanged_When_EnterIsPressedDuringDrag()
    {
        // arrange
        using var driver = new CanvasDriver("...", "...", "...");
        driver.Canvas.SetTool(EditorTool.Paintbrush);
        driver.PressMouse([(0, 0)]);
        driver.PressPad(Keys.NumPad6);
        driver.PressPad(Keys.NumPad6);
        driver.PressPad(Keys.Enter);

        // act
        driver.Press(Keys.Escape);

        // assert
        Assert.Equal(["...", "...", "..."], driver.Picture);
        Assert.False(driver.Document.CanUndo);
    }

    /// <summary>Verifies that the cursor is a white line inside a black one.</summary>
    [Fact]
    public void Should_DrawBoxAroundPixel_When_CursorIsShown()
    {
        // arrange
        using var driver = new CanvasDriver("BBB", "BBB", "BBB");
        driver.PixelAt(1, 1);

        // act
        driver.PressPad(Keys.NumPad6);

        // assert
        using Bitmap screen = driver.Capture();
        Color[] edge = [screen.GetPixel(11, 18), screen.GetPixel(12, 18), screen.GetPixel(13, 18), screen.GetPixel(18, 18)];
        Assert.Equal(
            [Color.Black.ToArgb(), Color.White.ToArgb(), Color.Black.ToArgb(), Color.Blue.ToArgb()],
            edge.Select(colour => colour.ToArgb()));
    }
}
