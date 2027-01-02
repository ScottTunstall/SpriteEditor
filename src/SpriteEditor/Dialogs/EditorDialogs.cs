using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;
using SpriteEditor.Infrastructure;

namespace SpriteEditor.Dialogs;

/// <summary>Shows the editor's questions and messages as Windows dialogs.</summary>
/// <param name="owner">The window that owns the dialogs.</param>
public sealed class EditorDialogs(IWin32Window owner) : IEditorDialogs
{
    /// <inheritdoc/>
    public string? ChooseImageToOpen()
    {
        using var dialog = new OpenFileDialog();
        dialog.Title = "Open image";
        dialog.Filter = ImageFileService.OpenFilter;
        return ChooseFile(dialog);
    }

    /// <inheritdoc/>
    public string? ChooseImageToSave(string suggestedName)
    {
        using var dialog = new SaveFileDialog();
        dialog.Title = "Save image";
        dialog.Filter = "PNG image|*.png|BMP image|*.bmp|JPEG image|*.jpg;*.jpeg";
        dialog.DefaultExt = "png";
        dialog.FileName = suggestedName;
        return ChooseFile(dialog);
    }

    /// <inheritdoc/>
    public string? ChoosePaletteToOpen()
    {
        using var dialog = new OpenFileDialog();
        dialog.Title = "Load palette";
        dialog.Filter = "Palettes and images|*.gpl;*.pal;*.col;*.png;*.bmp;*.jpg;*.jpeg;*.gif;*.tif;*.tiff|GIMP palette|*.gpl|JASC palette|*.pal|Animator Pro palette|*.col|PNG image|*.png";
        return ChooseFile(dialog);
    }

    /// <inheritdoc/>
    public string? ChoosePaletteToSave()
    {
        using var dialog = new SaveFileDialog();
        dialog.Title = "Save palette";
        dialog.Filter = "GIMP palette|*.gpl|JASC palette|*.pal";
        dialog.DefaultExt = "gpl";
        dialog.FileName = "palette.gpl";
        return ChooseFile(dialog);
    }

    /// <inheritdoc/>
    public UnsavedChangesAnswer AskToSaveChanges() =>
        MessageBox.Show(
            owner,
            "The image has unsaved changes. Save them before continuing?",
            "Unsaved changes",
            MessageBoxButtons.YesNoCancel,
            MessageBoxIcon.Warning) switch
        {
            DialogResult.Yes => UnsavedChangesAnswer.Save,
            DialogResult.No => UnsavedChangesAnswer.Discard,
            _ => UnsavedChangesAnswer.Cancel
        };

    /// <inheritdoc/>
    public bool ConfirmReload() =>
        MessageBox.Show(
            owner,
            "This image is already open in a tab. Lose changes and reload?",
            "Image already open",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2) == DialogResult.Yes;

    /// <inheritdoc/>
    public bool ConfirmEnlargeCanvas() =>
        MessageBox.Show(
            owner,
            "The pasted image is larger than the canvas. Enlarge the canvas?",
            "Paste",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question) == DialogResult.Yes;

    /// <inheritdoc/>
    public ColourPalette? ChoosePastePalette(IReadOnlyList<PasteOption> options) => PastePrompt.Show(owner, options);

    /// <inheritdoc/>
    public PaletteAnswer AskToLoadPalette(string spriteName, string palettePath) =>
        PalettePrompt.Show(owner, spriteName, palettePath);

    /// <inheritdoc/>
    public PaletteMismatchAnswer AskToUseMismatchedPalette() => PaletteMismatchPrompt.Show(owner);

    /// <inheritdoc/>
    public Rgba? ChooseColour(Rgba current)
    {
        using var dialog = new ColorDialog
        {
            AnyColor = true,
            FullOpen = true,
            Color = Color.FromArgb(current.R, current.G, current.B)
        };
        return dialog.ShowDialog(owner) == DialogResult.OK
            ? new Rgba(dialog.Color.R, dialog.Color.G, dialog.Color.B, 255)
            : null;
    }

    /// <inheritdoc/>
    public RemapAnswer AskToRemapSprite() => RemapPrompt.Show(owner);

    /// <inheritdoc/>
    public EditorSettings? EditSettings(EditorSettings current)
    {
        using var dialog = new SettingsDialog(current);
        return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.GetSettings() : null;
    }

    /// <inheritdoc/>
    public void ShowPaletteMissing(string spriteName, string palettePath) =>
        MessageBox.Show(
            owner,
            $"{spriteName} was last used with this palette, but the file can no longer be found:\n\n{palettePath}",
            "Palette not found",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);

    /// <inheritdoc/>
    public void ShowError(string message) =>
        MessageBox.Show(owner, message, "SpriteEditor", MessageBoxButtons.OK, MessageBoxIcon.Error);

    private string? ChooseFile(FileDialog dialog) =>
        dialog.ShowDialog(owner) == DialogResult.OK ? dialog.FileName : null;
}
