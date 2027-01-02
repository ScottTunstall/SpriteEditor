using SpriteEditor.Core.Applications;

namespace SpriteEditor.Core.Tests;

/// <summary>Tests editing typed text.</summary>
public sealed class TextEditBufferTests
{
    /// <summary>Verifies that typing and deleting happen at the caret.</summary>
    [Fact]
    public void Should_EditAtCaret_When_CaretIsMoved()
    {
        // arrange
        var buffer = new TextEditBuffer();
        buffer.Insert("cart");

        // act
        buffer.MoveLeft();
        buffer.Backspace();
        buffer.Insert("s");
        buffer.Delete();

        // assert
        Assert.Equal("cas", buffer.Text);
        Assert.Equal(3, buffer.Caret);
    }

    /// <summary>Verifies that moving between lines keeps the column where the line is long enough.</summary>
    [Fact]
    public void Should_KeepColumn_When_MovingBetweenLines()
    {
        // arrange
        var buffer = new TextEditBuffer();
        buffer.Insert("ab\r\nlonger");

        // act
        buffer.MoveUp();
        int column = buffer.CaretColumn;
        buffer.MoveDown();

        // assert
        Assert.Equal(2, column);
        Assert.Equal(1, buffer.CaretLine);
        Assert.Equal(2, buffer.CaretColumn);
    }

    /// <summary>Verifies that a two-part character is removed as one.</summary>
    [Fact]
    public void Should_RemoveWholeCharacter_When_BackspacingSurrogatePair()
    {
        // arrange
        var buffer = new TextEditBuffer();
        buffer.Insert("a\U0001F600");

        // act
        buffer.Backspace();

        // assert
        Assert.Equal("a", buffer.Text);
    }

    /// <summary>Verifies that editing an empty buffer is harmless.</summary>
    [Fact]
    public void Should_DoNothing_When_BufferIsEmpty()
    {
        // arrange
        var buffer = new TextEditBuffer();

        // act
        buffer.Backspace();
        buffer.Delete();
        buffer.MoveUp();

        // assert
        Assert.Equal(string.Empty, buffer.Text);
        Assert.Equal(0, buffer.Caret);
    }
}
