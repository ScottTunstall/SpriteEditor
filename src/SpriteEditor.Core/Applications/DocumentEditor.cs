using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.Applications;

/// <summary>Application commands for the single-layer document.</summary>
/// <param name="document">The document whose pixels and selection are edited.</param>
public sealed class DocumentEditor(ImageDocument document)
{
    private ImageDocument Document { get; } = document ?? throw new ArgumentNullException(nameof(document));

    /// <summary>Fills the current selection with a colour.</summary>
    /// <param name="colour">The colour to use for the fill.</param>
    public void FillSelection(Rgba colour) => Document.Execute(transaction =>
        PixelPainter.Fill(transaction.Pixels, transaction.Selection, colour));

    /// <summary>Sets one pixel as an undoable action, leaving pixels outside any selection unchanged.</summary>
    /// <param name="point">The pixel to set. Points outside the image are ignored.</param>
    /// <param name="colour">The colour to give the pixel.</param>
    public void PlotPixel(PixelPoint point, Rgba colour) => Document.Execute(transaction =>
        PixelPainter.DrawLine(transaction.Pixels, point, point, colour, 1, transaction.Selection));

    /// <summary>Clears the current selection by making its pixels transparent.</summary>
    public void EraseSelection() => FillSelection(Rgba.Transparent);

    /// <summary>Makes the selected pixels transparent and clears the selection, as one undoable action.</summary>
    public void EraseAndDeselect() => Document.Execute(transaction =>
    {
        PixelPainter.Fill(transaction.Pixels, transaction.Selection, Rgba.Transparent);
        transaction.SetSelection(null);
    });

    /// <summary>Selects every pixel in the image.</summary>
    public void SelectAll() => Document.Execute(transaction =>
        transaction.SetSelection(SelectionMask.Full(Document.Pixels.Width, Document.Pixels.Height)));

    /// <summary>Clears the current selection.</summary>
    public void Deselect() => Document.Execute(transaction => transaction.SetSelection(null));

    /// <summary>Selects the pixels that are not currently selected.</summary>
    public void InvertSelection()
    {
        if (Document.Selection is not { } selection)
        {
            SelectAll();
            return;
        }

        Document.Execute(transaction => transaction.SetSelection(selection.Invert()));
    }

    /// <summary>Combines a selection with the current selection.</summary>
    /// <param name="selection">The selection to combine.</param>
    /// <param name="mode">The way to combine the two selections.</param>
    public void SetSelection(SelectionMask? selection, SelectionCombineMode mode = SelectionCombineMode.Replace)
    {
        ArgumentNullException.ThrowIfNull(selection);
        SelectionMask combined = SelectionTools.Combine(Document.Selection, selection, mode);
        Document.Execute(transaction => transaction.SetSelection(combined));
    }

    /// <summary>Selects pixels that match the colour at a starting point.</summary>
    /// <param name="start">The point whose colour is matched.</param>
    /// <param name="tolerance">How closely a pixel colour must match the starting colour.</param>
    /// <param name="contiguous">true to select only connected pixels; false to select matching pixels anywhere.</param>
    /// <param name="mode">The way to combine the pixels with the current selection.</param>
    public void SelectSimilar(PixelPoint start, int tolerance, bool contiguous, SelectionCombineMode mode) =>
        SetSelection(SelectionTools.MagicWand(Document.Pixels, start, tolerance, contiguous), mode);

    /// <summary>Fills pixels that match the colour at a starting point.</summary>
    /// <param name="start">The point where the fill starts.</param>
    /// <param name="colour">The colour to use for the fill.</param>
    /// <param name="tolerance">How closely a pixel colour must match the starting colour.</param>
    /// <param name="contiguous">true to fill only connected pixels; false to fill matching pixels anywhere.</param>
    public void PaintBucket(PixelPoint start, Rgba colour, int tolerance, bool contiguous = true)
    {
        SelectionMask wand = SelectionTools.MagicWand(Document.Pixels, start, tolerance, contiguous);
        if (Document.Selection is not null)
        {
            wand = Document.Selection.Combine(wand, SelectionCombineMode.Intersect);
        }

        Document.Execute(transaction => PixelPainter.Fill(transaction.Pixels, wand, colour));
    }

    /// <summary>Moves the selected pixels and their selection, or the whole image if nothing is selected.</summary>
    /// <param name="deltaX">The horizontal distance to move.</param>
    /// <param name="deltaY">The vertical distance to move.</param>
    public void MovePixels(int deltaX, int deltaY)
    {
        PixelBuffer moved = ImageTransforms.MovePixels(Document.Pixels, Document.Selection, deltaX, deltaY);
        SelectionMask? selection = Document.Selection is { } current
            ? SelectionTools.Move(current, deltaX, deltaY)
            : null;
        Document.Execute(transaction =>
        {
            transaction.ReplacePixels(moved);
            transaction.SetSelection(selection);
        });
    }

    /// <summary>Copies the selected pixels, or the whole image if nothing is selected.</summary>
    /// <returns>The smallest image that holds the pixels, transparent wherever it reaches outside the selection.</returns>
    public PixelBuffer CopySelection()
    {
        if (Document.Selection is not { } selection || selection.GetBounds() is not { } bounds)
        {
            return Document.Pixels.Clone();
        }

        PixelBuffer copy = Document.Pixels.Clone();
        PixelPainter.Fill(copy, selection.Invert(), Rgba.Transparent);
        return ImageTransforms.Crop(copy, bounds);
    }

    /// <summary>Crops the image to the area covered by the current selection.</summary>
    public void CropToSelection()
    {
        if (Document.Selection is null)
        {
            throw new InvalidOperationException("Select an area before cropping.");
        }

        Transform(CopySelection());
    }

    /// <summary>Changes the image size by resampling its pixels.</summary>
    /// <param name="width">The new number of pixels across the image.</param>
    /// <param name="height">The new number of pixels down the image.</param>
    public void Resize(int width, int height) =>
        Transform(ImageTransforms.Resize(Document.Pixels, width, height));

    /// <summary>Adds or removes canvas space around the existing image.</summary>
    /// <param name="width">The new number of pixels across the canvas.</param>
    /// <param name="height">The new number of pixels down the canvas.</param>
    /// <param name="anchor">The position that keeps the existing image anchored.</param>
    public void CanvasSize(int width, int height, CanvasAnchor anchor) =>
        Transform(ImageTransforms.CanvasSize(Document.Pixels, width, height, anchor));

    /// <summary>Flips the image from left to right.</summary>
    public void FlipHorizontal() => Transform(ImageTransforms.FlipHorizontal(Document.Pixels));

    /// <summary>Flips the image from top to bottom.</summary>
    public void FlipVertical() => Transform(ImageTransforms.FlipVertical(Document.Pixels));

    /// <summary>Turns the image a quarter turn to the right.</summary>
    public void Rotate90Clockwise() => Transform(ImageTransforms.Rotate90Clockwise(Document.Pixels));

    /// <summary>Turns the image a quarter turn to the left.</summary>
    public void Rotate90CounterClockwise() => Transform(ImageTransforms.Rotate90CounterClockwise(Document.Pixels));

    /// <summary>Turns the image halfway around.</summary>
    public void Rotate180() => Transform(ImageTransforms.Rotate180(Document.Pixels));

    /// <summary>Checks whether an image reaches beyond the canvas in either direction.</summary>
    /// <param name="clipboard">The pixels to check.</param>
    /// <returns>true when the image is wider or taller than the canvas; otherwise, false.</returns>
    public bool IsLargerThanCanvas(IReadOnlyPixelBuffer clipboard)
    {
        ArgumentNullException.ThrowIfNull(clipboard);
        return clipboard.Width > Document.Pixels.Width || clipboard.Height > Document.Pixels.Height;
    }

    /// <summary>Places copied pixels in the middle of the image. Transparent ones leave the image showing through.</summary>
    /// <param name="clipboard">The pixels to paste.</param>
    public void PasteCentred(IReadOnlyPixelBuffer clipboard)
    {
        ArgumentNullException.ThrowIfNull(clipboard);
        Paste(clipboard, GetCentredLocation(Document.Pixels, clipboard));
    }

    /// <summary>
    /// Enlarges the canvas to the right and down until copied pixels fit, then places them in the middle, all as one
    /// undoable action. This clears the selection, as changing the canvas size always does.
    /// </summary>
    /// <param name="clipboard">The pixels to paste.</param>
    public void PasteAndEnlargeCanvas(IReadOnlyPixelBuffer clipboard)
    {
        ArgumentNullException.ThrowIfNull(clipboard);
        PixelBuffer enlarged = ImageTransforms.CanvasSize(
            Document.Pixels,
            Math.Max(Document.Pixels.Width, clipboard.Width),
            Math.Max(Document.Pixels.Height, clipboard.Height),
            CanvasAnchor.TopLeft);
        var pasted = new FloatingPixels(enlarged, null, clipboard);
        Transform(pasted.ComposeAt(GetCentredLocation(enlarged, clipboard)));
    }

    /// <summary>Places copied pixels at a point in the image. Transparent ones leave the image showing through.</summary>
    /// <param name="clipboard">The pixels to paste.</param>
    /// <param name="location">The point where the pasted pixels begin.</param>
    public void Paste(IReadOnlyPixelBuffer clipboard, PixelPoint location)
    {
        ArgumentNullException.ThrowIfNull(clipboard);
        var pasted = new FloatingPixels(Document.Pixels, Document.Selection, clipboard);
        Document.Execute(transaction => transaction.ReplacePixels(pasted.ComposeAt(location)));
    }

    private static PixelPoint GetCentredLocation(IReadOnlyPixelBuffer canvas, IReadOnlyPixelBuffer pasted) =>
        new((canvas.Width - pasted.Width) / 2, (canvas.Height - pasted.Height) / 2);

    private void Transform(PixelBuffer transformed) => Document.Execute(transaction =>
    {
        transaction.ReplacePixels(transformed);
        transaction.SetSelection(null);
    });
}
