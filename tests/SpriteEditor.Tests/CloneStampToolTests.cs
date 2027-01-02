using SpriteEditor.Controls;

namespace SpriteEditor.Tests;

/// <summary>Tests the Clone Stamp.</summary>
public sealed class CloneStampToolTests
{
    /// <summary>Verifies that a drag copies the pixels beside the source.</summary>
    [Fact]
    public void Should_CopyPixelsFromSource_When_SourceIsSetWithCtrlClick()
    {
        // arrange
        using var driver = new CanvasDriver("RB....");
        driver.Canvas.SetTool(EditorTool.CloneStamp);
        driver.Click(0, 0, held: Keys.Control);

        // act
        driver.Drag([(3, 0), (4, 0)]);

        // assert
        Assert.Equal(["RB.RB."], driver.Picture);
    }

    /// <summary>Verifies that the stamp does nothing until it has a source.</summary>
    [Fact]
    public void Should_LeavePictureUnchanged_When_NoSourceHasBeenSet()
    {
        // arrange
        using var driver = new CanvasDriver("RB....");
        driver.Canvas.SetTool(EditorTool.CloneStamp);

        // act
        driver.Drag([(3, 0), (4, 0)]);

        // assert
        Assert.Equal(["RB...."], driver.Picture);
        Assert.False(driver.Document.CanUndo);
    }

    /// <summary>Verifies that the copy lines up with the source across and down.</summary>
    [Fact]
    public void Should_KeepSameDistanceFromSource_When_CopyingToAnotherRow()
    {
        // arrange
        using var driver = new CanvasDriver(".RB...", "......", "......");
        driver.Canvas.SetTool(EditorTool.CloneStamp);
        driver.Click(1, 0, held: Keys.Control);

        // act
        driver.Drag([(3, 2), (4, 2)]);

        // assert
        Assert.Equal([".RB...", "......", "...RB."], driver.Picture);
    }

    /// <summary>Verifies that a click is enough to copy.</summary>
    [Fact]
    public void Should_CopyOnePixel_When_ClickedWithoutDragging()
    {
        // arrange
        using var driver = new CanvasDriver("R...");
        driver.Canvas.SetTool(EditorTool.CloneStamp);
        driver.Click(0, 0, held: Keys.Control);

        // act
        driver.Click(2, 0);

        // assert
        Assert.Equal(["R.R."], driver.Picture);
    }

    /// <summary>Verifies that copies stay inside the selection.</summary>
    [Fact]
    public void Should_CopyOnlyIntoSelection_When_CloneStampCrossesItsEdge()
    {
        // arrange
        using var driver = new CanvasDriver("RB....");
        driver.SelectArea(3, 0, 1, 1);
        driver.Canvas.SetTool(EditorTool.CloneStamp);
        driver.Click(0, 0, held: Keys.Control);

        // act
        driver.Drag([(3, 0), (4, 0)]);

        // assert
        Assert.Equal(["RB.R.."], driver.Picture);
    }
}
