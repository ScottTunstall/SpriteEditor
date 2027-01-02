using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;

namespace SpriteEditor.Dialogs;

/// <summary>What to do with an image that has unsaved changes.</summary>
public enum UnsavedChangesAnswer
{
    /// <summary>Keep the image open.</summary>
    Cancel,
    /// <summary>Save the changes first.</summary>
    Save,
    /// <summary>Lose the changes.</summary>
    Discard
}

/// <summary>Every question and message that opening, saving, closing, and pasting can show.</summary>
public interface IEditorDialogs
{
    /// <summary>Asks for an image file to open.</summary>
    /// <returns>The path of the file, or null if the user cancels.</returns>
    string? ChooseImageToOpen();

    /// <summary>Asks where to save an image.</summary>
    /// <param name="suggestedName">The file name to suggest.</param>
    /// <returns>The path of the file, or null if the user cancels.</returns>
    string? ChooseImageToSave(string suggestedName);

    /// <summary>Asks for a palette file, or an image to take colours from.</summary>
    /// <returns>The path of the file, or null if the user cancels.</returns>
    string? ChoosePaletteToOpen();

    /// <summary>Asks where to save a palette.</summary>
    /// <returns>The path of the file, or null if the user cancels.</returns>
    string? ChoosePaletteToSave();

    /// <summary>Asks whether to save an image before it is closed.</summary>
    /// <returns>The answer.</returns>
    UnsavedChangesAnswer AskToSaveChanges();

    /// <summary>Asks whether to lose the changes to an image that is already open and read its file again.</summary>
    /// <returns>true to reload; otherwise, false.</returns>
    bool ConfirmReload();

    /// <summary>Asks whether to make room for a pasted image that is larger than the canvas.</summary>
    /// <returns>true to enlarge the canvas; otherwise, false.</returns>
    bool ConfirmEnlargeCanvas();

    /// <summary>Asks what to do with pasted colours that the palette lacks.</summary>
    /// <param name="options">The choices to offer.</param>
    /// <returns>The palette to paste with, or null to cancel.</returns>
    ColourPalette? ChoosePastePalette(IReadOnlyList<PasteOption> options);

    /// <summary>Asks whether to load the palette a sprite was last used with.</summary>
    /// <param name="spriteName">The name of the sprite.</param>
    /// <param name="palettePath">The path of the palette.</param>
    /// <returns>The answer.</returns>
    PaletteAnswer AskToLoadPalette(string spriteName, string palettePath);

    /// <summary>Warns that a palette lacks some of the sprite's colours, and asks whether to use it anyway.</summary>
    /// <returns>The answer.</returns>
    PaletteMismatchAnswer AskToUseMismatchedPalette();

    /// <summary>Asks for any colour, whether or not it is in the palette.</summary>
    /// <param name="current">The colour to start from.</param>
    /// <returns>A solid colour, or null if the user cancels.</returns>
    Rgba? ChooseColour(Rgba current);

    /// <summary>Asks whether to change the sprite's colours to ones in its changed palette.</summary>
    /// <returns>The answer.</returns>
    RemapAnswer AskToRemapSprite();

    /// <summary>Lets the user look at the settings and change them.</summary>
    /// <param name="current">The settings as they are now.</param>
    /// <returns>The new settings, or null if the user cancels.</returns>
    EditorSettings? EditSettings(EditorSettings current);

    /// <summary>Says that the palette a sprite was last used with is gone.</summary>
    /// <param name="spriteName">The name of the sprite.</param>
    /// <param name="palettePath">The path the palette had.</param>
    void ShowPaletteMissing(string spriteName, string palettePath);

    /// <summary>Shows why something could not be done.</summary>
    /// <param name="message">The explanation.</param>
    void ShowError(string message);
}

/// <summary>Helpers for running commands that may fail.</summary>
public static class EditorDialogsExtensions
{
    /// <summary>Runs a command, and shows the reason if it fails.</summary>
    /// <param name="dialogs">The dialogs to show the reason with.</param>
    /// <param name="action">The command to run.</param>
    /// <returns>true if the command succeeded; otherwise, false.</returns>
    public static bool Try(this IEditorDialogs dialogs, Action action)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(action);
        try
        {
            action();
            return true;
        }
        catch (Exception exception)
        {
            dialogs.ShowError(exception.Message);
            return false;
        }
    }
}
