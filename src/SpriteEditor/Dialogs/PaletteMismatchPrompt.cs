namespace SpriteEditor.Dialogs;

/// <summary>The answer to the warning about a palette that lacks some of a sprite's colours.</summary>
/// <param name="Continue">Whether to use the palette anyway.</param>
/// <param name="ShowAgain">Whether to give the warning the next time.</param>
public sealed record PaletteMismatchAnswer(bool Continue, bool ShowAgain);

/// <summary>Warns that a palette lacks some of a sprite's colours.</summary>
public static class PaletteMismatchPrompt
{
    /// <summary>Shows the warning and waits for an answer.</summary>
    /// <param name="owner">The window that owns the warning.</param>
    /// <returns>The answer. Closing the warning without answering counts as No, and it is shown the next time.</returns>
    public static PaletteMismatchAnswer Show(IWin32Window owner)
    {
        var yes = new TaskDialogButton("&Yes");
        var no = new TaskDialogButton("&No");
        var page = new TaskDialogPage
        {
            Caption = "Load palette",
            Text = "The palette is incompatible with the sprite. Any edits made will replace colours.\n\n" +
                   "Continue with this palette?",
            Icon = TaskDialogIcon.Warning,
            Buttons = { yes, no },
            DefaultButton = yes,
            Verification = new TaskDialogVerificationCheckBox("&Don't show this again"),
            AllowCancel = true,
            SizeToContent = true
        };
        TaskDialogButton button = TaskDialog.ShowDialog(owner, page);
        bool answered = button == yes || button == no;
        return new PaletteMismatchAnswer(button == yes, !answered || !page.Verification.Checked);
    }
}
