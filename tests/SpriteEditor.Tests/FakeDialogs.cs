using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;
using SpriteEditor.Dialogs;

namespace SpriteEditor.Tests;

/// <summary>Answers the editor's questions without showing anything, and keeps a list of what was asked.</summary>
internal sealed class FakeDialogs : IEditorDialogs
{
    /// <summary>The questions and messages so far, in order.</summary>
    public List<string> Asked { get; } = [];

    /// <summary>The files to choose, one for each question. When they run out, the user cancels.</summary>
    public Queue<string> Files { get; } = new();

    public UnsavedChangesAnswer SaveChanges { get; set; }
    public bool Reload { get; set; }
    public bool EnlargeCanvas { get; set; }
    public PaletteMismatchAnswer UseMismatchedPalette { get; set; } = new(false, true);

    public RemapAnswer RemapSprite { get; set; } = new(false, true);

    /// <summary>The colour chosen when any colour is asked for, or null to cancel.</summary>
    public Rgba? NewColour { get; set; }

    /// <summary>Makes the changes in the Settings window. Without it, the user cancels.</summary>
    public Func<EditorSettings, EditorSettings>? ChangeSettings { get; set; }

    public PaletteAnswer LoadPalette { get; set; } = new(false, PaletteLoadChoice.Ask);

    /// <inheritdoc/>
    public string? ChooseImageToOpen() => Choose("open image");

    /// <inheritdoc/>
    public string? ChooseImageToSave(string suggestedName) => Choose($"save image as {suggestedName}");

    /// <inheritdoc/>
    public string? ChoosePaletteToOpen() => Choose("open palette");

    /// <inheritdoc/>
    public string? ChoosePaletteToSave() => Choose("save palette");

    /// <inheritdoc/>
    public UnsavedChangesAnswer AskToSaveChanges() => Answer("save changes?", SaveChanges);

    /// <inheritdoc/>
    public bool ConfirmReload() => Answer("reload?", Reload);

    /// <inheritdoc/>
    public bool ConfirmEnlargeCanvas() => Answer("enlarge canvas?", EnlargeCanvas);

    /// <inheritdoc/>
    public ColourPalette? ChoosePastePalette(IReadOnlyList<PasteOption> options) =>
        Answer<ColourPalette?>("paste palette?", null);

    /// <inheritdoc/>
    public PaletteAnswer AskToLoadPalette(string spriteName, string palettePath) =>
        Answer($"load palette for {spriteName}?", LoadPalette);

    /// <inheritdoc/>
    public PaletteMismatchAnswer AskToUseMismatchedPalette() => Answer("use mismatched palette?", UseMismatchedPalette);

    /// <inheritdoc/>
    public Rgba? ChooseColour(Rgba current) => Answer("colour?", NewColour);

    /// <inheritdoc/>
    public RemapAnswer AskToRemapSprite() => Answer("remap?", RemapSprite);

    /// <inheritdoc/>
    public EditorSettings? EditSettings(EditorSettings current) => Answer("settings", ChangeSettings?.Invoke(current));

    /// <inheritdoc/>
    public void ShowPaletteMissing(string spriteName, string palettePath) =>
        Asked.Add($"palette missing for {spriteName}");

    /// <inheritdoc/>
    public void ShowError(string message) => Asked.Add($"error: {message}");

    private string? Choose(string question) => Answer(question, Files.Count > 0 ? Files.Dequeue() : null);

    private T Answer<T>(string question, T answer)
    {
        Asked.Add(question);
        return answer;
    }
}
