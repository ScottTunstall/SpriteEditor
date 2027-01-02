using SpriteEditor.Controls;

namespace SpriteEditor.Tests;

/// <summary>Tests the Text tool.</summary>
public sealed class TextToolTests
{
    /// <summary>Verifies that finished text becomes part of the picture.</summary>
    [Fact]
    public void Should_DrawTextInPrimaryColour_When_EscapeIsPressedAfterTyping()
    {
        // arrange
        using CanvasDriver driver = CreateBlank();
        driver.Canvas.SetTool(EditorTool.Text);
        driver.Click(4, 2);
        driver.Type("Hi");

        // act
        driver.Press(Keys.Escape);

        // assert
        Assert.False(driver.Canvas.IsEditingText);
        Assert.True(Count(driver, '#') > 10);
        Assert.Equal(0, Count(driver, '?'));
    }

    /// <summary>Verifies that a right-click types in the secondary colour.</summary>
    [Fact]
    public void Should_DrawTextInSecondaryColour_When_StartedWithRightButton()
    {
        // arrange
        using CanvasDriver driver = CreateBlank();
        driver.Canvas.SetTool(EditorTool.Text);
        driver.Click(4, 2, MouseButtons.Right);
        driver.Type("Hi");

        // act
        driver.Press(Keys.Escape);

        // assert
        Assert.True(Count(driver, 'R') > 10);
        Assert.Equal(0, Count(driver, '#'));
    }

    /// <summary>Verifies that text being typed is only a preview.</summary>
    [Fact]
    public void Should_LeavePictureUnchanged_When_TextIsNotFinished()
    {
        // arrange
        using CanvasDriver driver = CreateBlank();
        driver.Canvas.SetTool(EditorTool.Text);
        driver.Click(4, 2);

        // act
        driver.Type("Hi");

        // assert
        Assert.True(driver.Canvas.IsEditingText);
        Assert.Equal(0, Count(driver, '#'));
        Assert.False(driver.Document.CanUndo);
    }

    /// <summary>Verifies that changing tool finishes the text.</summary>
    [Fact]
    public void Should_ApplyText_When_AnotherToolIsChosen()
    {
        // arrange
        using CanvasDriver driver = CreateBlank();
        driver.Canvas.SetTool(EditorTool.Text);
        driver.Click(4, 2);
        driver.Type("Hi");

        // act
        driver.Canvas.SetTool(EditorTool.Pencil);

        // assert
        Assert.True(Count(driver, '#') > 10);
    }

    /// <summary>Verifies that the text is one undoable action.</summary>
    [Fact]
    public void Should_RemoveAllText_When_Undone()
    {
        // arrange
        using CanvasDriver driver = CreateBlank();
        driver.Canvas.SetTool(EditorTool.Text);
        driver.Click(4, 2);
        driver.Type("Hi");
        driver.Press(Keys.Escape);

        // act
        driver.Document.Undo();

        // assert
        Assert.Equal(0, Count(driver, '#'));
        Assert.False(driver.Document.CanUndo);
    }

    /// <summary>Verifies that clicking without typing is not an edit.</summary>
    [Fact]
    public void Should_AddNothing_When_NoTextIsTyped()
    {
        // arrange
        using CanvasDriver driver = CreateBlank();
        driver.Canvas.SetTool(EditorTool.Text);
        driver.Click(4, 2);

        // act
        driver.Press(Keys.Escape);

        // assert
        Assert.False(driver.Document.CanUndo);
    }

    /// <summary>Verifies that moved text matches text typed in the new place.</summary>
    [Fact]
    public void Should_MoveText_When_DraggedBeforeFinishing()
    {
        // arrange
        using CanvasDriver driver = CreateBlank();
        driver.Canvas.SetTool(EditorTool.Text);
        using CanvasDriver expected = CreateBlank();
        expected.Canvas.SetTool(EditorTool.Text);
        expected.Click(7, 3);
        expected.Type("Hi");
        expected.Press(Keys.Escape);
        driver.Click(4, 2);
        driver.Type("Hi");

        // act
        driver.Drag([(5, 4), (8, 5)]);
        driver.Press(Keys.Escape);

        // assert
        Assert.Equal(expected.Picture, driver.Picture);
    }

    /// <summary>Verifies that Backspace removes the last letter.</summary>
    [Fact]
    public void Should_ChangeText_When_BackspaceIsPressed()
    {
        // arrange
        using CanvasDriver driver = CreateBlank();
        driver.Canvas.SetTool(EditorTool.Text);
        using CanvasDriver expected = CreateBlank();
        expected.Canvas.SetTool(EditorTool.Text);
        expected.Click(4, 2);
        expected.Type("H");
        expected.Press(Keys.Escape);
        driver.Click(4, 2);
        driver.Type("Hi");

        // act
        driver.Press(Keys.Back);
        driver.Press(Keys.Escape);

        // assert
        Assert.Equal(expected.Picture, driver.Picture);
    }

    private static CanvasDriver CreateBlank() => new(Enumerable.Repeat(new string('.', 40), 30).ToArray());

    private static int Count(CanvasDriver driver, char letter) =>
        driver.Picture.Sum(row => row.Count(pixel => pixel == letter));
}
