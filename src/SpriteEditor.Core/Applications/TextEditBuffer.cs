namespace SpriteEditor.Core.Applications;

/// <summary>Text being typed onto an image, with a caret showing where the next change happens.</summary>
public sealed class TextEditBuffer
{
    /// <summary>Gets the typed text, with lines separated by a line feed.</summary>
    public string Text { get; private set; } = string.Empty;

    /// <summary>Gets the caret position, counted in characters from the start of the text.</summary>
    public int Caret { get; private set; }

    /// <summary>Gets the zero-based line that holds the caret.</summary>
    public int CaretLine => Text[..Caret].Count(character => character == '\n');

    /// <summary>Gets the number of characters between the start of the caret's line and the caret.</summary>
    public int CaretColumn => Caret - LineStart;

    private int LineStart => Caret == 0 ? 0 : Text.LastIndexOf('\n', Caret - 1) + 1;

    private int LineEnd => Text.IndexOf('\n', Caret) is var end && end < 0 ? Text.Length : end;

    // Characters outside the basic plane take two positions, which must stay together.
    private int PreviousLength => Caret > 1 && char.IsSurrogatePair(Text, Caret - 2) ? 2 : Math.Min(1, Caret);

    private int NextLength =>
        Caret + 1 < Text.Length && char.IsSurrogatePair(Text, Caret) ? 2 : Math.Min(1, Text.Length - Caret);

    /// <summary>Inserts text at the caret and moves the caret past it.</summary>
    /// <param name="value">The text to insert.</param>
    public void Insert(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        string normalised = value.ReplaceLineEndings("\n");
        Text = Text.Insert(Caret, normalised);
        Caret += normalised.Length;
    }

    /// <summary>Removes the character before the caret.</summary>
    public void Backspace()
    {
        int length = PreviousLength;
        Text = Text.Remove(Caret - length, length);
        Caret -= length;
    }

    /// <summary>Removes the character after the caret.</summary>
    public void Delete() => Text = Text.Remove(Caret, NextLength);

    /// <summary>Moves the caret back one character.</summary>
    public void MoveLeft() => Caret -= PreviousLength;

    /// <summary>Moves the caret forward one character.</summary>
    public void MoveRight() => Caret += NextLength;

    /// <summary>Moves the caret to the start of its line.</summary>
    public void MoveHome() => Caret = LineStart;

    /// <summary>Moves the caret to the end of its line.</summary>
    public void MoveEnd() => Caret = LineEnd;

    /// <summary>Moves the caret to the line above, keeping its column where possible.</summary>
    public void MoveUp() => MoveToLine(CaretLine - 1);

    /// <summary>Moves the caret to the line below, keeping its column where possible.</summary>
    public void MoveDown() => MoveToLine(CaretLine + 1);

    private void MoveToLine(int line)
    {
        string[] lines = Text.Split('\n');
        if (line < 0 || line >= lines.Length)
        {
            return;
        }

        int column = Math.Min(CaretColumn, lines[line].Length);
        Caret = lines.Take(line).Sum(previous => previous.Length + 1) + column;
    }
}
