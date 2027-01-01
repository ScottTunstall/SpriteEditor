using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.Imaging;

public enum CanvasAnchor
{
    TopLeft,
    Top,
    TopRight,
    Left,
    Center,
    Right,
    BottomLeft,
    Bottom,
    BottomRight
}

/// <summary>Pure pixel transformations. Every operation returns a new buffer.</summary>
public static class ImageTransforms
{
    public static PixelBuffer Crop(PixelBuffer source, PixelRectangle rectangle)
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

    public static PixelBuffer Resize(PixelBuffer source, int width, int height)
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

    public static PixelBuffer CanvasSize(
        PixelBuffer source,
        int width,
        int height,
        CanvasAnchor anchor = CanvasAnchor.Center)
    {
        ArgumentNullException.ThrowIfNull(source);
        ValidateDimensions(width, height);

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
        PixelBuffer source,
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

    public static PixelBuffer FlipHorizontal(PixelBuffer source)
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

    public static PixelBuffer FlipVertical(PixelBuffer source)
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

    public static PixelBuffer Rotate90Clockwise(PixelBuffer source)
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

    public static PixelBuffer Rotate90CounterClockwise(PixelBuffer source)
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

    public static PixelBuffer Rotate180(PixelBuffer source)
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

    public static PixelBuffer MovePixels(
        PixelBuffer source,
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

    private static PixelBuffer CreateMoveResult(PixelBuffer source, SelectionMask? selection, bool copy) =>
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
        PixelBuffer source,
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
        PixelBuffer source,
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
