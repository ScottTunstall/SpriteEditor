using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.Imaging;

/// <summary>Pure pixel transformations. Every operation returns a new buffer.</summary>
public static class ImageTransforms
{
    /// <summary>Copies the part of an image inside a rectangle.</summary>
    /// <param name="source">The image to crop.</param>
    /// <param name="rectangle">The area to keep.</param>
    /// <returns>A new image containing the cropped area.</returns>
    public static PixelBuffer Crop(IReadOnlyPixelBuffer source, PixelRectangle rectangle)
    {
        ArgumentNullException.ThrowIfNull(source);
        PixelRectangle clipped = rectangle.Intersect(new PixelRectangle(0, 0, source.Width, source.Height));
        if (clipped.IsEmpty)
        {
            throw new ArgumentException("The crop rectangle does not intersect the image.", nameof(rectangle));
        }

        var result = new PixelBuffer(clipped.Width, clipped.Height);
        for (int y = 0; y < clipped.Height; y++)
        {
            for (int x = 0; x < clipped.Width; x++)
            {
                result[x, y] = source[clipped.Left + x, clipped.Top + y];
            }
        }

        return result;
    }

    /// <summary>Changes the size of an image without smoothing its pixels.</summary>
    /// <param name="source">The image to resize.</param>
    /// <param name="width">The new number of pixels across the image.</param>
    /// <param name="height">The new number of pixels down the image.</param>
    /// <returns>A new image with the requested dimensions.</returns>
    public static PixelBuffer Resize(IReadOnlyPixelBuffer source, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(source);
        ValidateDimensions(width, height);
        var result = new PixelBuffer(width, height);
        for (int y = 0; y < height; y++)
        {
            int sourceY = Math.Min(source.Height - 1, (int)((y + 0.5) * source.Height / height));
            for (int x = 0; x < width; x++)
            {
                int sourceX = Math.Min(source.Width - 1, (int)((x + 0.5) * source.Width / width));
                result[x, y] = source[sourceX, sourceY];
            }
        }

        return result;
    }

    private static void ValidateDimensions(int width, int height)
    {
        if (width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }

        if (height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height));
        }
    }

    /// <summary>Adds or removes space around an image while keeping the chosen anchor in place.</summary>
    /// <param name="source">The image to place on the new canvas.</param>
    /// <param name="width">The new number of pixels across the canvas.</param>
    /// <param name="height">The new number of pixels down the canvas.</param>
    /// <param name="anchor">The position that keeps the existing image anchored.</param>
    /// <returns>A new image with the requested canvas dimensions.</returns>
    public static PixelBuffer CanvasSize(
        IReadOnlyPixelBuffer source,
        int width,
        int height,
        CanvasAnchor anchor = CanvasAnchor.Center)
    {
        ArgumentNullException.ThrowIfNull(source);
        ValidateDimensions(width, height);
        if (!Enum.IsDefined(typeof(CanvasAnchor), anchor))
        {
            throw new ArgumentOutOfRangeException(nameof(anchor));
        }

        // CanvasAnchor values are arranged in a 3×3 grid: left/center/right and top/middle/bottom.
        int offsetX = GetAnchorOffset((int)anchor % 3, width - source.Width);
        int offsetY = GetAnchorOffset((int)anchor / 3, height - source.Height);
        var result = new PixelBuffer(width, height);
        for (int y = 0; y < source.Height; y++)
        {
            int destinationY = y + offsetY;
            if (!IsVisible(destinationY, height))
            {
                continue;
            }

            CopyRow(source, result, y, destinationY, offsetX, width);
        }

        return result;
    }

    private static int GetAnchorOffset(int position, int delta) =>
        position switch
        {
            0 => 0,
            2 => delta,
            _ => delta / 2
        };

    private static bool IsVisible(int value, int length) => value >= 0 && value < length;

    private static void CopyRow(
        IReadOnlyPixelBuffer source,
        PixelBuffer result,
        int y,
        int destinationY,
        int offsetX,
        int width)
    {
        for (int x = 0; x < source.Width; x++)
        {
            int destinationX = x + offsetX;
            if (IsVisible(destinationX, width))
            {
                result[destinationX, destinationY] = source[x, y];
            }
        }
    }

    /// <summary>Flips an image from left to right.</summary>
    /// <param name="source">The image to flip.</param>
    /// <returns>A new flipped image.</returns>
    public static PixelBuffer FlipHorizontal(IReadOnlyPixelBuffer source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var result = new PixelBuffer(source.Width, source.Height);
        for (int y = 0; y < source.Height; y++)
        {
            for (int x = 0; x < source.Width; x++)
            {
                result[source.Width - 1 - x, y] = source[x, y];
            }
        }

        return result;
    }

    /// <summary>Flips an image from top to bottom.</summary>
    /// <param name="source">The image to flip.</param>
    /// <returns>A new flipped image.</returns>
    public static PixelBuffer FlipVertical(IReadOnlyPixelBuffer source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var result = new PixelBuffer(source.Width, source.Height);
        for (int y = 0; y < source.Height; y++)
        {
            for (int x = 0; x < source.Width; x++)
            {
                result[x, source.Height - 1 - y] = source[x, y];
            }
        }

        return result;
    }

    /// <summary>Turns an image a quarter turn to the right.</summary>
    /// <param name="source">The image to rotate.</param>
    /// <returns>A new rotated image.</returns>
    public static PixelBuffer Rotate90Clockwise(IReadOnlyPixelBuffer source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var result = new PixelBuffer(source.Height, source.Width);
        for (int y = 0; y < source.Height; y++)
        {
            for (int x = 0; x < source.Width; x++)
            {
                result[source.Height - 1 - y, x] = source[x, y];
            }
        }

        return result;
    }

    /// <summary>Turns an image a quarter turn to the left.</summary>
    /// <param name="source">The image to rotate.</param>
    /// <returns>A new rotated image.</returns>
    public static PixelBuffer Rotate90CounterClockwise(IReadOnlyPixelBuffer source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var result = new PixelBuffer(source.Height, source.Width);
        for (int y = 0; y < source.Height; y++)
        {
            for (int x = 0; x < source.Width; x++)
            {
                result[y, source.Width - 1 - x] = source[x, y];
            }
        }

        return result;
    }

    /// <summary>Turns an image halfway around.</summary>
    /// <param name="source">The image to rotate.</param>
    /// <returns>A new rotated image.</returns>
    public static PixelBuffer Rotate180(IReadOnlyPixelBuffer source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var result = new PixelBuffer(source.Width, source.Height);
        for (int y = 0; y < source.Height; y++)
        {
            for (int x = 0; x < source.Width; x++)
            {
                result[source.Width - 1 - x, source.Height - 1 - y] = source[x, y];
            }
        }

        return result;
    }

    /// <summary>Moves selected pixels, or all pixels, to a new position.</summary>
    /// <param name="source">The image containing the pixels to move.</param>
    /// <param name="selection">The pixels to move, or null to move the whole image.</param>
    /// <param name="deltaX">The horizontal distance to move the pixels.</param>
    /// <param name="deltaY">The vertical distance to move the pixels.</param>
    /// <param name="copy">true to leave the original pixels in place; false to clear them.</param>
    /// <returns>A new image containing the moved pixels.</returns>
    public static PixelBuffer MovePixels(
        IReadOnlyPixelBuffer source,
        SelectionMask? selection,
        int deltaX,
        int deltaY,
        bool copy = false)
    {
        ArgumentNullException.ThrowIfNull(source);
        PixelBuffer result = CreateMoveResult(source, selection, copy);
        if (selection is null)
        {
            CopyMovedPixels(source, result, null, deltaX, deltaY);
            return result;
        }

        if (!copy)
        {
            ClearSelection(result, selection);
        }

        CopyMovedPixels(source, result, selection, deltaX, deltaY);
        return result;
    }

    private static PixelBuffer CreateMoveResult(IReadOnlyPixelBuffer source, SelectionMask? selection, bool copy) =>
        selection is null && !copy
            ? new PixelBuffer(source.Width, source.Height)
            : source.Clone();

    private static void ClearSelection(PixelBuffer result, SelectionMask selection)
    {
        for (int y = 0; y < result.Height; y++)
        {
            ClearSelectionRow(result, selection, y);
        }
    }

    private static void ClearSelectionRow(PixelBuffer result, SelectionMask selection, int y)
    {
        for (int x = 0; x < result.Width; x++)
        {
            if (selection.Contains(new PixelPoint(x, y)))
            {
                result[x, y] = Rgba.Transparent;
            }
        }
    }

    private static void CopyMovedPixels(
        IReadOnlyPixelBuffer source,
        PixelBuffer result,
        SelectionMask? selection,
        int deltaX,
        int deltaY)
    {
        for (int y = 0; y < source.Height; y++)
        {
            CopyMovedRow(source, result, selection, deltaX, deltaY, y);
        }
    }

    private static void CopyMovedRow(
        IReadOnlyPixelBuffer source,
        PixelBuffer result,
        SelectionMask? selection,
        int deltaX,
        int deltaY,
        int y)
    {
        for (int x = 0; x < source.Width; x++)
        {
            PixelPoint point = new(x, y);
            if (!IsSelectionAllowed(selection, point))
            {
                continue;
            }

            PixelPoint destination = point.Offset(deltaX, deltaY);
            if (result.Contains(destination))
            {
                result[destination.X, destination.Y] = source[x, y];
            }
        }
    }

    private static bool IsSelectionAllowed(SelectionMask? selection, PixelPoint point) =>
        selection is null || selection.Contains(point);
}
