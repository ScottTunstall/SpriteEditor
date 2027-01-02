using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.History;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.Applications;

/// <summary>Application commands for the single-layer document.</summary>
/// <param name="document">The document whose pixels and selection are edited.</param>
public sealed class DocumentEditor(ImageDocument document)
{
    private ImageDocument Document { get; } = document ?? throw new ArgumentNullException(nameof(document));

    /// <summary>Fills the current selection with a color.</summary>
    /// <param name="color">The color to use for the fill.</param>
    public void FillSelection(Rgba color) => Document.Execute(transaction =>
        PixelPainter.Fill(transaction.Pixels, transaction.Selection, color));

    /// <summary>Sets one pixel as an undoable action, leaving pixels outside any selection unchanged.</summary>
    /// <param name="point">The pixel to set. Points outside the image are ignored.</param>
    /// <param name="color">The color to give the pixel.</param>
    public void PlotPixel(PixelPoint point, Rgba color) => Document.Execute(transaction =>
        PixelPainter.DrawLine(transaction.Pixels, point, point, color, 1, transaction.Selection));

    /// <summary>Clears the current selection by making its pixels transparent.</summary>
    public void EraseSelection() => FillSelection(Rgba.Transparent);

    /// <summary>Selects every pixel in the image.</summary>
    public void SelectAll() => Document.Execute(transaction =>
        transaction.SetSelection(SelectionMask.Full(Document.Pixels.Width, Document.Pixels.Height)));

    /// <summary>Clears the current selection.</summary>
    public void Deselect() => Document.Execute(transaction => transaction.SetSelection(null));

    /// <summary>Selects the pixels that are not currently selected.</summary>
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

    /// <summary>Combines a selection with the current selection.</summary>
    /// <param name="selection">The selection to combine.</param>
    /// <param name="mode">The way to combine the two selections.</param>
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

    /// <summary>Fills pixels that match the color at a starting point.</summary>
    /// <param name="start">The point where the fill starts.</param>
    /// <param name="color">The color to use for the fill.</param>
    /// <param name="tolerance">How closely a pixel color must match the starting color.</param>
    /// <param name="contiguous">true to fill only connected pixels; false to fill matching pixels anywhere.</param>
    public void PaintBucket(PixelPoint start, Rgba color, int tolerance, bool contiguous = true)
    {
        SelectionMask wand = SelectionTools.MagicWand(Document.Pixels, start, tolerance, contiguous);
        if (Document.Selection is not null)
        {
            wand = Document.Selection.Combine(wand, SelectionCombineMode.Intersect);
        }

        Document.Execute(transaction => PixelPainter.Fill(transaction.Pixels, wand, color));
    }

    /// <summary>Changes pixels that match a selected color.</summary>
    /// <param name="start">The point used to sample the color to replace.</param>
    /// <param name="primary">The color to use for replacement.</param>
    /// <param name="secondary">The secondary color used by the alternate sampling mode.</param>
    /// <param name="tolerance">How closely a pixel color must match the color being replaced.</param>
    /// <param name="mode">The method used to choose the color to replace.</param>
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

        if (!Enum.IsDefined(typeof(RecolorMode), mode))
        {
            throw new ArgumentOutOfRangeException(nameof(mode));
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

    /// <summary>Fills the image with a color gradient between two points.</summary>
    /// <param name="start">The point where the first color begins.</param>
    /// <param name="end">The point where the second color ends.</param>
    /// <param name="first">The color at the starting point.</param>
    /// <param name="second">The color at the ending point.</param>
    /// <param name="palette">The colors that may be used.</param>
    public void DrawLinearGradient(
        PixelPoint start,
        PixelPoint end,
        Rgba first,
        Rgba second,
        ColorPalette palette)
    {
        Document.Execute(transaction => PixelPainter.DrawLinearGradient(
            transaction.Pixels,
            transaction.Selection,
            start,
            end,
            first,
            second,
            palette));
    }

    /// <summary>Crops the image to the area covered by the current selection.</summary>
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

    /// <summary>Changes the image size by resampling its pixels.</summary>
    /// <param name="width">The new number of pixels across the image.</param>
    /// <param name="height">The new number of pixels down the image.</param>
    public void Resize(int width, int height)
    {
        PixelBuffer resized = ImageTransforms.Resize(Document.Pixels, width, height);
        Document.Execute(transaction =>
        {
            transaction.ReplacePixels(resized);
            transaction.SetSelection(null);
        });
    }

    /// <summary>Adds or removes canvas space around the existing image.</summary>
    /// <param name="width">The new number of pixels across the canvas.</param>
    /// <param name="height">The new number of pixels down the canvas.</param>
    /// <param name="anchor">The position that keeps the existing image anchored.</param>
    public void CanvasSize(int width, int height, CanvasAnchor anchor)
    {
        PixelBuffer resized = ImageTransforms.CanvasSize(Document.Pixels, width, height, anchor);
        Document.Execute(transaction =>
        {
            transaction.ReplacePixels(resized);
            transaction.SetSelection(null);
        });
    }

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

    /// <summary>Places copied pixels at a point in the image. Transparent ones leave the image showing through.</summary>
    /// <param name="clipboard">The pixels to paste.</param>
    /// <param name="location">The point where the pasted pixels begin.</param>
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
            if (clipboard[x, y].A > 0 && CanPaste(transaction.Pixels, transaction.Selection, destination))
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
