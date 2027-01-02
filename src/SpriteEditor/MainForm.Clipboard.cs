using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;
using SpriteEditor.Core.Selection;
using SpriteEditor.Infrastructure;

namespace SpriteEditor;

public sealed partial class MainForm
{
    private void Cut()
    {
        Copy();
        RunUiAction(ActiveEditor.EraseSelection);
    }

    private void Copy() => RunUiAction(() =>
    {
        using Bitmap bitmap = ImageFileService.ToBitmap(ActiveEditor.CopySelection());
        Clipboard.SetDataObject(ClipboardImage.ToData(bitmap), copy: true);
    });

    private void Paste() => RunUiAction(() =>
    {
        if (ReadClipboardImage() is { } clipboard)
        {
            Paste(clipboard);
        }
    });

    private void Paste(PixelBuffer clipboard)
    {
        if (Palettes.ChooseForPaste(ActiveCanvas.Palette, ActiveCanvas.Document.Pixels, clipboard) is not { } palette)
        {
            return;
        }

        Palettes.UseEdited(palette);
        PixelBuffer pasted = palette.Apply(clipboard);
        if (ActiveEditor.IsLargerThanCanvas(pasted) && _dialogs.ConfirmEnlargeCanvas())
        {
            ActiveEditor.PasteAndEnlargeCanvas(pasted);
        }
        else
        {
            ActiveEditor.PasteCentred(pasted);
        }
    }

    // A new image takes the pasted colours as its palette, so there is only a question if they are too many for one.
    private void PasteIntoNewImage() => RunUiAction(() =>
    {
        if (ReadClipboardImage() is not { } clipboard)
        {
            return;
        }

        var document = new ImageDocument(clipboard.Width, clipboard.Height, Rgba.Transparent);
        if (Palettes.ChooseForPaste(Palettes.ChooseOwn(clipboard), document.Pixels, clipboard) is { } palette)
        {
            document.Execute(transaction => transaction.ReplacePixels(palette.Apply(clipboard)));
            Workspace.Add(document);
            Palettes.Give(palette);
        }
    });

    private void CopySelectionShape() => RunUiAction(() =>
    {
        SelectionMask selection = ActiveCanvas.Document.Selection ??
            throw new InvalidOperationException("Select an area before copying its shape.");
        Clipboard.SetText(SelectionShapeSerialiser.Serialise(selection));
    });

    private void PasteSelectionShape(SelectionCombineMode mode) => RunUiAction(() =>
    {
        if (!Clipboard.ContainsText())
        {
            return;
        }

        SelectionMask selection = SelectionShapeSerialiser.Deserialise(
            Clipboard.GetText(),
            ActiveCanvas.Document.Pixels.Width,
            ActiveCanvas.Document.Pixels.Height);
        ActiveEditor.SetSelection(selection, mode);
    });

    private static PixelBuffer? ReadClipboardImage() => ClipboardImage.FromData(Clipboard.GetDataObject());
}
