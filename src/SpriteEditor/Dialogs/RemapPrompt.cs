namespace SpriteEditor.Dialogs;

/// <summary>The answer to the question about remapping a sprite.</summary>
/// <param name="Remap">Whether to change the sprite's colours to ones in the palette.</param>
/// <param name="AskAgain">Whether to ask the next time, instead of giving the same answer.</param>
public sealed record RemapAnswer(bool Remap, bool AskAgain);

/// <summary>Asks whether to change a sprite's colours to ones in its changed palette.</summary>
public static class RemapPrompt
{
    /// <summary>Shows the question and waits for an answer.</summary>
    /// <param name="owner">The window that owns the question.</param>
    /// <returns>The answer. Closing the question without answering counts as No, and it is asked the next time.</returns>
    public static RemapAnswer Show(IWin32Window owner)
    {
        var yes = new TaskDialogButton("&Yes");
        var no = new TaskDialogButton("&No");
        var page = new TaskDialogPage
        {
            Caption = "Change palette",
            Text = "Do you want to remap the sprite to match the palette?",
            Icon = TaskDialogIcon.Information,
            Buttons = { yes, no },
            DefaultButton = yes,
            Verification = new TaskDialogVerificationCheckBox("&Don't ask me again"),
            AllowCancel = true,
            SizeToContent = true
        };
        TaskDialogButton button = TaskDialog.ShowDialog(owner, page);
        bool answered = button == yes || button == no;
        return new RemapAnswer(button == yes, !answered || !page.Verification.Checked);
    }
}
