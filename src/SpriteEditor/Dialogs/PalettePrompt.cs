using SpriteEditor.Core.Palettes;

namespace SpriteEditor.Dialogs;

/// <summary>The answer to the question about loading a sprite's palette.</summary>
/// <param name="Load">Whether to load the palette now.</param>
/// <param name="Choice">What to do the next time the sprite is opened.</param>
public sealed record PaletteAnswer(bool Load, PaletteLoadChoice Choice);

/// <summary>Asks whether to load the palette a sprite was last used with.</summary>
public static class PalettePrompt
{
    /// <summary>Shows the question and waits for an answer.</summary>
    /// <param name="owner">The window that owns the question.</param>
    /// <param name="spriteName">The name of the sprite.</param>
    /// <param name="palettePath">The path of the palette.</param>
    /// <returns>The answer. Closing the question without answering changes nothing.</returns>
    public static PaletteAnswer Show(IWin32Window owner, string spriteName, string palettePath)
    {
        var yes = new TaskDialogButton("&Yes");
        var always = new TaskDialogButton("&Always yes");
        var no = new TaskDialogButton("&No");

        // Windows cuts off the end of a long path, so give the palette's name a line of its own.
        string palette = $"{Path.GetFileName(palettePath)}\n{Path.GetDirectoryName(palettePath)}";
        var page = new TaskDialogPage
        {
            Caption = "Load palette",
            Text = $"{spriteName} was last used with this palette:\n\n{palette}\n\nDo you want to load it?",
            Icon = TaskDialogIcon.Information,
            Buttons = { yes, always, no },
            DefaultButton = yes,
            Verification = new TaskDialogVerificationCheckBox("&Don't ask again"),
            AllowCancel = true,
            SizeToContent = true
        };
        TaskDialogButton button = TaskDialog.ShowDialog(owner, page);
        bool dontAskAgain = page.Verification.Checked;
        var answers = new Dictionary<TaskDialogButton, PaletteAnswer>
        {
            [yes] = new(true, dontAskAgain ? PaletteLoadChoice.Always : PaletteLoadChoice.Ask),
            [always] = new(true, PaletteLoadChoice.Always),
            [no] = new(false, dontAskAgain ? PaletteLoadChoice.Never : PaletteLoadChoice.Ask)
        };
        return answers.GetValueOrDefault(button, new PaletteAnswer(false, PaletteLoadChoice.Ask));
    }
}
