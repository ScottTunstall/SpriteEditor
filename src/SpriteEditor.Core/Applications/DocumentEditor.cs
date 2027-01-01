using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.History;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.Applications;

/// <summary>Application commands for the single-layer document.</summary>
public sealed class DocumentEditor(ImageDocument document)
{
    private ImageDocument Document { get; } = document ?? throw new ArgumentNullException(nameof(document));

    public void FillSelection(Rgba color) => Document.Execute(transaction =>
        PixelPainter.Fill(transaction.Pixels, transaction.Selection, color));

    public void EraseSelection() => FillSelection(Rgba.Transparent);

    public void SelectAll() => Document.Execute(transaction =>
        transaction.SetSelection(SelectionMask.Full(Document.Pixels.Width, Document.Pixels.Height)));

    public void Deselect() => Document.Execute(transaction => transaction.SetSelection(null));

    public void InvertSelection()
    {
        if (Document.Selection is null)
        {
            SelectAll();
            return;
        }

        SelectionMask inverted = Document.Selection.Clone();
        inverted.Invert();
        Document.Execute(transaction => transaction.SetSelection(inverted));
    }

    public void SetSelection(SelectionMask? selection, SelectionCombineMode mode = SelectionCombineMode.Replace)
    {
        ArgumentNullException.ThrowIfNull(selection);
        SelectionMask combined;
        if (Document.Selection is null)
        {
            combined = mode is SelectionCombineMode.Replace or SelectionCombineMode.Add or SelectionCombineMode.InvertOverlap
                ? selection
                : new SelectionMask(selection.Width, selection.Height).Combine(selection, mode);
        }
        else
        {
            combined = Document.Selection.Combine(selection, mode);
        }

        Document.Execute(transaction => transaction.SetSelection(combined));
    }

    public void PaintBucket(PixelPoint start, Rgba color, int tolerance, bool contiguous = true)
    {
        SelectionMask wand = SelectionTools.MagicWand(Document.Pixels, start, tolerance, contiguous);
        if (Document.Selection is not null)
        {
            wand = Document.Selection.Combine(wand, SelectionCombineMode.Intersect);
        }

        Document.Execute(transaction => PixelPainter.Fill(transaction.Pixels, wand, color));
    }

    public void Recolor(
        PixelPoint start,
        Rgba primary,
        Rgba secondary,
        int tolerance,
        RecolorMode mode)
    {
        if (!Document.Pixels.Contains(start))
        {
            throw new ArgumentOutOfRangeException(nameof(start));
        }

        Rgba target = mode == RecolorMode.SamplingSecondaryColor
            ? secondary
            : Document.Pixels[start.X, start.Y];
        Document.Execute(transaction => PixelPainter.Recolor(
            transaction.Pixels,
            transaction.Selection,
            target,
            primary,
            tolerance));
    }

    public void DrawLinearGradient(
        PixelPoint start,
        PixelPoint end,
        Rgba first,
        Rgba second)
    {
        Document.Execute(transaction => PixelPainter.DrawLinearGradient(
            transaction.Pixels,
            transaction.Selection,
            start,
            end,
            first,
            second));
    }

    public void CropToSelection()
    {
        PixelRectangle bounds = GetSelectionBounds();
        PixelBuffer cropped = ImageTransforms.Crop(Document.Pixels, bounds);
        if (Document.Selection is { } selection)
        {
            ClearOutsideSelection(cropped, selection, bounds);
        }

        Document.Execute(transaction =>
        {
            transaction.ReplacePixels(cropped);
            transaction.SetSelection(null);
        });
    }

    private PixelRectangle GetSelectionBounds() => Document.Selection?.GetBounds() ??
        throw new InvalidOperationException("Select an area before cropping.");

    private static void ClearOutsideSelection(
        PixelBuffer cropped,
        SelectionMask selection,
        PixelRectangle bounds)
    {
        for (int y = 0; y < cropped.Height; y++)
        {
            ClearRowOutsideSelection(cropped, selection, bounds, y);
        }
    }

    private static void ClearRowOutsideSelection(
        PixelBuffer cropped,
        SelectionMask selection,
        PixelRectangle bounds,
        int y)
    {
        for (int x = 0; x < cropped.Width; x++)
        {
            if (!selection.Contains(new PixelPoint(bounds.X + x, bounds.Y + y)))
            {
                cropped[x, y] = Rgba.Transparent;
            }
        }
    }

    public void Resize(int width, int height)
    {
        PixelBuffer resized = ImageTransforms.Resize(Document.Pixels, width, height);
        Document.Execute(transaction =>
        {
            transaction.ReplacePixels(resized);
            transaction.SetSelection(null);
        });
    }

    public void CanvasSize(int width, int height, CanvasAnchor anchor)
    {
        PixelBuffer resized = ImageTransforms.CanvasSize(Document.Pixels, width, height, anchor);
        Document.Execute(transaction =>
        {
            transaction.ReplacePixels(resized);
            transaction.SetSelection(null);
        });
    }

    public void FlipHorizontal() => Transform(ImageTransforms.FlipHorizontal(Document.Pixels));

    public void FlipVertical() => Transform(ImageTransforms.FlipVertical(Document.Pixels));

    public void Rotate90Clockwise() => Transform(ImageTransforms.Rotate90Clockwise(Document.Pixels));

    public void Rotate90CounterClockwise() => Transform(ImageTransforms.Rotate90CounterClockwise(Document.Pixels));

    public void Rotate180() => Transform(ImageTransforms.Rotate180(Document.Pixels));

    public void Paste(PixelBuffer clipboard, PixelPoint location)
    {
        ArgumentNullException.ThrowIfNull(clipboard);
        Document.Execute(transaction =>
        {
            for (int y = 0; y < clipboard.Height; y++)
            {
                PasteRow(transaction, clipboard, location, y);
            }
        });
    }

    private static void PasteRow(
        DocumentTransaction transaction,
        PixelBuffer clipboard,
        PixelPoint location,
        int y)
    {
        for (int x = 0; x < clipboard.Width; x++)
        {
            PixelPoint destination = location.Offset(x, y);
            if (CanPaste(transaction.Pixels, transaction.Selection, destination))
            {
                transaction.Pixels[destination.X, destination.Y] = clipboard[x, y];
            }
        }
    }

    private static bool CanPaste(PixelBuffer pixels, SelectionMask? selection, PixelPoint destination) =>
        pixels.Contains(destination) && (selection is null || selection.Contains(destination));

    private void Transform(PixelBuffer transformed) => Document.Execute(transaction =>
    {
        transaction.ReplacePixels(transformed);
        transaction.SetSelection(null);
    });
}
