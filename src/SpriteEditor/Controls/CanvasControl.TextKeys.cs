namespace SpriteEditor.Controls;

// While text is being typed the keyboard belongs to it, so tool and menu shortcuts must not act.
public sealed partial class CanvasControl
{
    /// <summary>Treats typed characters as text instead of menu shortcuts.</summary>
    /// <param name="charCode">The character that was typed.</param>
    /// <returns>true when the canvas wants the character.</returns>
    protected override bool IsInputChar(char charCode) => IsEditingText || base.IsInputChar(charCode);

    /// <summary>Adds a typed character to the text.</summary>
    /// <param name="e">The key press data.</param>
    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        if (IsEditingText && !char.IsControl(e.KeyChar))
        {
            EditText(text => text.Insert(e.KeyChar.ToString()));
            e.Handled = true;
        }
    }

    private bool ProcessTextKey(ref Message msg, Keys keyData)
    {
        if (TryRunTextCommand(keyData & ~Keys.Shift))
        {
            return true;
        }

        // Returning false without asking the parents lets the key arrive as a typed character.
        return !IsTyping(keyData) && base.ProcessCmdKey(ref msg, keyData);
    }

    private bool TryRunTextCommand(Keys key)
    {
        Action? command = key switch
        {
            Keys.Escape => FinishText,
            Keys.Control | Keys.V => () => EditText(text => text.Insert(Clipboard.GetText())),
            _ => GetTextEdit(key)
        };
        command?.Invoke();
        return command is not null;
    }

    private Action? GetTextEdit(Keys key) => key switch
    {
        Keys.Enter => () => EditText(text => text.Insert("\n")),
        Keys.Back => () => EditText(text => text.Backspace()),
        Keys.Delete => () => EditText(text => text.Delete()),
        _ => GetCaretMove(key)
    };

    private Action? GetCaretMove(Keys key) => key switch
    {
        Keys.Left => () => EditText(text => text.MoveLeft()),
        Keys.Right => () => EditText(text => text.MoveRight()),
        Keys.Up => () => EditText(text => text.MoveUp()),
        Keys.Down => () => EditText(text => text.MoveDown()),
        _ => GetLineMove(key)
    };

    private Action? GetLineMove(Keys key) => key switch
    {
        Keys.Home => () => EditText(text => text.MoveHome()),
        Keys.End => () => EditText(text => text.MoveEnd()),
        _ => null
    };

    // AltGr arrives as Control with Alt, and types characters on many keyboards.
    private static bool IsTyping(Keys keyData) =>
        keyData.HasFlag(Keys.Control) == keyData.HasFlag(Keys.Alt) &&
        (keyData & Keys.KeyCode) is < Keys.F1 or > Keys.F24;
}
