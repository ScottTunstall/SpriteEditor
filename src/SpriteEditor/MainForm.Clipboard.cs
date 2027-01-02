using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;
using SpriteEditor.Core.Selection;
using SpriteEditor.Dialogs;
using SpriteEditor.Infrastructure;

namespace SpriteEditor;

public sealed partial class MainForm
{
    private void Cut()
    {
        Copy();
        RunUiAction(_editor.EraseSelection);
    }

    private void Copy()
    {
        RunUiAction(() =>
        {
            PixelBuffer? buffer = CreateSelectionBuffer();
            if (buffer is null)
            {
                return;
            }

            using var bitmap = ImageFileService.ToBitmap(buffer);
            Clipboard.SetDataObject(ClipboardImage.ToData(bitmap), copy: true);
        });
    }

    private void Paste()
    {
        RunUiAction(() =>
        {
            PixelBuffer? clipboard = ReadClipboardImage();
            if (clipboard is null)
            {
                return;
            }

            ImageDocument document = _canvas.Document;
            if (ChoosePastePalette(_canvas.Palette, document.Pixels, clipboard) is not { } palette)
            {
                return;
            }

            UseEditedPalette(palette);
            clipboard = palette.Apply(clipboard);
            PixelPoint location = GetPasteLocation(document, clipboard);
            location = EnlargeDocumentIfRequested(document, clipboard, location);
            _editor.Paste(clipboard, location);
        });
    }

    // Returns the palette to paste with, or null if the user cancels.
    private ColorPalette? ChoosePastePalette(ColorPalette palette, PixelBuffer image, PixelBuffer pasted) =>
        palette.HasAllColors(pasted)
            ? palette
            : PastePrompt.Show(this, PastePrompt.CreateOptions(palette, image, pasted));

    private static PixelPoint GetPasteLocation(ImageDocument document, PixelBuffer clipboard) =>
        new(
            (document.Pixels.Width - clipboard.Width) / 2,
            (document.Pixels.Height - clipboard.Height) / 2);

    private PixelPoint EnlargeDocumentIfRequested(
        ImageDocument document,
        PixelBuffer clipboard,
        PixelPoint location)
    {
        if (!IsOversized(document, clipboard))
        {
            return location;
        }

        DialogResult enlarge = MessageBox.Show(
            this,
            "The pasted image is larger than the canvas. Enlarge the canvas?",
            "Paste",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);
        if (enlarge != DialogResult.Yes)
        {
            return location;
        }

        return EnlargeDocument(document, clipboard);
    }

    private static bool IsOversized(ImageDocument document, PixelBuffer clipboard) =>
        clipboard.Width > document.Pixels.Width || clipboard.Height > document.Pixels.Height;

    private static PixelPoint EnlargeDocument(ImageDocument document, PixelBuffer clipboard)
    {
        int width = Math.Max(document.Pixels.Width, clipboard.Width);
        int height = Math.Max(document.Pixels.Height, clipboard.Height);
        PixelBuffer enlarged = ImageTransforms.CanvasSize(
            document.Pixels,
            width,
            height,
            CanvasAnchor.TopLeft);
        document.Execute(transaction =>
        {
            transaction.ReplacePixels(enlarged);
            transaction.SetSelection(null);
        });
        return new PixelPoint((width - clipboard.Width) / 2, (height - clipboard.Height) / 2);
    }

    // A new image takes the pasted colors as its palette, so there is only a question if they are too many for one.
    private void PasteIntoNewImage()
    {
        RunUiAction(() =>
        {
            PixelBuffer? clipboard = ReadClipboardImage();
            if (clipboard is null)
            {
                return;
            }

            var document = new ImageDocument(clipboard.Width, clipboard.Height, Rgba.Transparent);
            ColorPalette own = ChooseOwnPalette(_canvas.Palette, clipboard);
            if (ChoosePastePalette(own, document.Pixels, clipboard) is { } palette)
            {
                document.Execute(transaction => transaction.ReplacePixels(palette.Apply(clipboard)));
                AddDocument(document);
                GivePalette(palette);
            }
        });
    }

    private void CopySelectionShape()
    {
        RunUiAction(() =>
        {
            SelectionMask? selection = _canvas.Document.Selection;
            if (selection is null || selection.Count == 0)
            {
                throw new InvalidOperationException("Select an area before copying its shape.");
            }

            Clipboard.SetText(SelectionShapeSerializer.Serialize(selection));
        });
    }

    private void PasteSelectionShape(SelectionCombineMode mode)
    {
        RunUiAction(() =>
        {
            if (!Clipboard.ContainsText())
            {
                return;
            }

            SelectionMask selection = SelectionShapeSerializer.Deserialize(
                Clipboard.GetText(),
                _canvas.Document.Pixels.Width,
                _canvas.Document.Pixels.Height);
            _editor.SetSelection(selection, mode);
        });
    }

    private PixelBuffer? CreateSelectionBuffer()
    {
        ImageDocument document = _canvas.Document;
        SelectionMask? selection = document.Selection;
        PixelRectangle bounds = GetCopyBounds(document, selection);
        if (bounds.IsEmpty)
        {
            return null;
        }

        var buffer = new PixelBuffer(bounds.Width, bounds.Height);
        CopySelectionBuffer(document, selection, bounds, buffer);
        return buffer;
    }

    private static PixelRectangle GetCopyBounds(ImageDocument document, SelectionMask? selection) =>
        selection?.GetBounds() ??
        new PixelRectangle(0, 0, document.Pixels.Width, document.Pixels.Height);

    private static void CopySelectionBuffer(
        ImageDocument document,
        SelectionMask? selection,
        PixelRectangle bounds,
        PixelBuffer buffer)
    {
        for (int y = 0; y < bounds.Height; y++)
        {
            CopySelectionRow(document, selection, bounds, buffer, y);
        }
    }

    private static void CopySelectionRow(
        ImageDocument document,
        SelectionMask? selection,
        PixelRectangle bounds,
        PixelBuffer buffer,
        int y)
    {
        for (int x = 0; x < bounds.Width; x++)
        {
            CopySelectionPixel(document, selection, bounds, buffer, x, y);
        }
    }

    private static void CopySelectionPixel(
        ImageDocument document,
        SelectionMask? selection,
        PixelRectangle bounds,
        PixelBuffer buffer,
        int x,
        int y)
    {
        var source = new PixelPoint(bounds.X + x, bounds.Y + y);
        buffer[x, y] = GetCopyPixel(document, selection, source);
    }

    private static Rgba GetCopyPixel(ImageDocument document, SelectionMask? selection, PixelPoint source) =>
        selection is null || selection.Contains(source)
            ? document.Pixels[source.X, source.Y]
            : Rgba.Transparent;

    private static PixelBuffer? ReadClipboardImage() => ClipboardImage.FromData(Clipboard.GetDataObject());
}
