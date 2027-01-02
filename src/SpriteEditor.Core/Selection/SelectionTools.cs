using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Core.Selection;

/// <summary>Creates selection masks using deterministic, hard-edged algorithms.</summary>
public static class SelectionTools
{
    /// <summary>Creates a rectangular selection, clipped to the image area.</summary>
    /// <param name="width">The number of pixels across the selection.</param>
    /// <param name="height">The number of pixels down the selection.</param>
    /// <param name="rectangle">The requested selection area.</param>
    /// <param name="kind">The shape information to store with the selection.</param>
    /// <returns>The new selection.</returns>
    public static SelectionMask FromRectangle(
        int width,
        int height,
        PixelRectangle rectangle,
        SelectionShapeKind kind = SelectionShapeKind.Rectangle)
    {
        ValidateDimensions(width, height);
        var canvas = new PixelRectangle(0, 0, width, height);
        PixelRectangle clipped = rectangle.Intersect(canvas);
        var cells = new bool[checked(width * height)];
        if (!clipped.IsEmpty)
        {
            FillRectangle(cells, width, clipped);
        }

        return SelectionMask.Create(width, height, cells, kind, clipped, Array.Empty<PixelPoint>());
    }

    /// <summary>Creates an elliptical selection, clipped to the image area.</summary>
    /// <param name="width">The number of pixels across the selection.</param>
    /// <param name="height">The number of pixels down the selection.</param>
    /// <param name="rectangle">The area occupied by the ellipse.</param>
    /// <param name="kind">The shape information to store with the selection.</param>
    /// <returns>The new selection.</returns>
    public static SelectionMask FromEllipse(
        int width,
        int height,
        PixelRectangle rectangle,
        SelectionShapeKind kind = SelectionShapeKind.Ellipse)
    {
        ValidateDimensions(width, height);
        var canvas = new PixelRectangle(0, 0, width, height);
        PixelRectangle clipped = rectangle.Intersect(canvas);
        var cells = new bool[checked(width * height)];
        if (!clipped.IsEmpty)
        {
            FillEllipse(cells, width, clipped);
        }

        return SelectionMask.Create(width, height, cells, kind, clipped, Array.Empty<PixelPoint>());
    }

    /// <summary>Creates a selection from a lasso outline.</summary>
    /// <param name="width">The number of pixels across the selection.</param>
    /// <param name="height">The number of pixels down the selection.</param>
    /// <param name="points">The points that make up the lasso outline.</param>
    /// <returns>The new selection.</returns>
    public static SelectionMask FromLasso(
        int width,
        int height,
        IReadOnlyList<PixelPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        ValidateDimensions(width, height);
        if (points.Count == 0)
        {
            throw new ArgumentException("A lasso requires at least one point.", nameof(points));
        }

        var cells = new bool[checked(width * height)];
        if (points.Count == 1)
        {
            SetIfInside(cells, width, height, points[0]);
        }
        else if (points.Count == 2)
        {
            FillLine(cells, width, height, points[0], points[1]);
        }
        else
        {
            FillPolygon(cells, width, height, points);
        }

        return SelectionMask.Create(width, height, cells, SelectionShapeKind.Lasso, null, points);
    }

    /// <summary>Moves a selection to a new position.</summary>
    /// <param name="selection">The selection to move.</param>
    /// <param name="deltaX">The horizontal distance to move the selection.</param>
    /// <param name="deltaY">The vertical distance to move the selection.</param>
    /// <returns>A new selection with the moved pixels.</returns>
    public static SelectionMask Move(SelectionMask selection, int deltaX, int deltaY)
    {
        ArgumentNullException.ThrowIfNull(selection);
        var cells = new bool[selection.Width * selection.Height];
        for (int y = 0; y < selection.Height; y++)
        {
            MoveRow(selection, cells, deltaX, deltaY, y);
        }

        PixelRectangle? bounds = selection.ShapeBounds?.Offset(deltaX, deltaY);
        PixelPoint[] points = selection.ShapePoints
            .Select(point => point.Offset(deltaX, deltaY))
            .ToArray();
        return SelectionMask.Create(selection.Width, selection.Height, cells, selection.Kind, bounds, points);
    }

    /// <summary>Combines a newly made selection with the one already in place.</summary>
    /// <param name="current">The selection already in place, or null if there is none.</param>
    /// <param name="added">The new selection.</param>
    /// <param name="mode">The way to combine the two selections.</param>
    /// <returns>The combined selection, which may be empty.</returns>
    public static SelectionMask Combine(SelectionMask? current, SelectionMask added, SelectionCombineMode mode)
    {
        ArgumentNullException.ThrowIfNull(added);
        if (current is not null)
        {
            return current.Combine(added, mode);
        }

        // With nothing selected these all come to the new selection, so keep its shape too.
        return mode is SelectionCombineMode.Replace or SelectionCombineMode.Add or SelectionCombineMode.InvertOverlap
            ? added
            : new SelectionMask(added.Width, added.Height).Combine(added, mode);
    }

    /// <summary>Selects pixels whose colours are close to the colour at a starting point.</summary>
    /// <param name="source">The image to search.</param>
    /// <param name="start">The point whose colour is used for matching.</param>
    /// <param name="tolerance">How closely a pixel colour must match the starting colour.</param>
    /// <param name="contiguous">true to select only connected pixels; false to select matching pixels anywhere.</param>
    /// <returns>The new selection.</returns>
    public static SelectionMask MagicWand(
        IReadOnlyPixelBuffer source,
        PixelPoint start,
        int tolerance,
        bool contiguous = true)
    {
        ArgumentNullException.ThrowIfNull(source);
        ValidateTolerance(tolerance);
        if (!source.Contains(start))
        {
            throw new ArgumentOutOfRangeException(nameof(start), "The wand must start inside the image.");
        }

        Rgba target = source[start.X, start.Y];
        var cells = new bool[source.Length];
        FillMagicWand(source, start, target, tolerance, contiguous, cells);
        return SelectionMask.Create(source.Width, source.Height, cells, SelectionShapeKind.MagicWand, null,
            [start]);
    }

    private static void FillRectangle(bool[] cells, int width, PixelRectangle clipped)
    {
        for (int y = clipped.Top; y < clipped.Bottom; y++)
        {
            for (int x = clipped.Left; x < clipped.Right; x++)
            {
                cells[y * width + x] = true;
            }
        }
    }

    private static void FillEllipse(bool[] cells, int width, PixelRectangle clipped)
    {
        for (int y = clipped.Top; y < clipped.Bottom; y++)
        {
            FillEllipseRow(cells, width, clipped, y);
        }
    }

    private static void FillEllipseRow(bool[] cells, int width, PixelRectangle clipped, int y)
    {
        double radiusX = clipped.Width / 2.0;
        double radiusY = clipped.Height / 2.0;
        double centreX = clipped.Left + radiusX;
        double centreY = clipped.Top + radiusY;
        for (int x = clipped.Left; x < clipped.Right; x++)
        {
            if (IsInsideEllipse(x, y, centreX, centreY, radiusX, radiusY))
            {
                cells[y * width + x] = true;
            }
        }
    }

    private static bool IsInsideEllipse(
        int x,
        int y,
        double centreX,
        double centreY,
        double radiusX,
        double radiusY)
    {
        double normalisedX = (x + 0.5 - centreX) / radiusX;
        double normalisedY = (y + 0.5 - centreY) / radiusY;
        return normalisedX * normalisedX + normalisedY * normalisedY <= 1.0;
    }

    private static void SetIfInside(bool[] cells, int width, int height, PixelPoint point)
    {
        if (!IsHorizontallyInside(point.X, width))
        {
            return;
        }

        if (!IsVerticallyInside(point.Y, height))
        {
            return;
        }

        cells[point.Y * width + point.X] = true;
    }

    private static bool IsHorizontallyInside(int x, int width) =>
        x >= 0 && x < width;

    private static bool IsVerticallyInside(int y, int height) =>
        y >= 0 && y < height;

    private static void FillLine(
        bool[] cells,
        int width,
        int height,
        PixelPoint first,
        PixelPoint second)
    {
        foreach (PixelPoint point in Rasterizer.Line(first, second))
        {
            SetIfInside(cells, width, height, point);
        }
    }

    private static void FillPolygon(
        bool[] cells,
        int width,
        int height,
        IReadOnlyList<PixelPoint> points)
    {
        var intersections = new List<double>(points.Count);
        for (int y = 0; y < height; y++)
        {
            FillPolygonRow(cells, width, y, points, intersections);
        }
    }

    private static void FillPolygonRow(
        bool[] cells,
        int width,
        int y,
        IReadOnlyList<PixelPoint> points,
        List<double> intersections)
    {
        intersections.Clear();
        double scanY = y + 0.5;
        AddIntersections(points, scanY, intersections);
        intersections.Sort();
        FillIntersectionSpans(cells, width, y, intersections);
    }

    private static void AddIntersections(
        IReadOnlyList<PixelPoint> points,
        double scanY,
        List<double> intersections)
    {
        for (int index = 0; index < points.Count; index++)
        {
            PixelPoint first = points[index];
            PixelPoint second = points[(index + 1) % points.Count];
            if (!CrossesScanLine(first, second, scanY))
            {
                continue;
            }

            intersections.Add(CalculateIntersection(first, second, scanY));
        }
    }

    private static bool CrossesScanLine(PixelPoint first, PixelPoint second, double scanY) =>
        (first.Y <= scanY && second.Y > scanY) ||
        (second.Y <= scanY && first.Y > scanY);

    private static double CalculateIntersection(PixelPoint first, PixelPoint second, double scanY) =>
        first.X + (scanY - first.Y) * (second.X - first.X) / (second.Y - first.Y);

    private static void FillIntersectionSpans(
        bool[] cells,
        int width,
        int y,
        List<double> intersections)
    {
        for (int index = 0; index + 1 < intersections.Count; index += 2)
        {
            FillIntersectionSpan(cells, width, y, intersections[index], intersections[index + 1]);
        }
    }

    private static void FillIntersectionSpan(
        bool[] cells,
        int width,
        int y,
        double start,
        double end)
    {
        int startX = Math.Max(0, (int)Math.Ceiling(start - 0.5));
        int endX = Math.Min(width - 1, (int)Math.Ceiling(end - 0.5) - 1);
        for (int x = startX; x <= endX; x++)
        {
            cells[y * width + x] = true;
        }
    }

    private static void MoveRow(
        SelectionMask selection,
        bool[] cells,
        int deltaX,
        int deltaY,
        int y)
    {
        for (int x = 0; x < selection.Width; x++)
        {
            MovePixel(selection, cells, deltaX, deltaY, x, y);
        }
    }

    private static void MovePixel(
        SelectionMask selection,
        bool[] cells,
        int deltaX,
        int deltaY,
        int x,
        int y)
    {
        var destination = new PixelPoint(x + deltaX, y + deltaY);
        var canvas = new PixelRectangle(0, 0, selection.Width, selection.Height);
        if (!canvas.Contains(destination))
        {
            return;
        }

        if (!selection[x, y])
        {
            return;
        }

        cells[destination.Y * selection.Width + destination.X] = true;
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

    private static void ValidateTolerance(int tolerance)
    {
        if (tolerance is < 0 or > 255)
        {
            throw new ArgumentOutOfRangeException(nameof(tolerance));
        }
    }

    private static void FillMagicWand(
        IReadOnlyPixelBuffer source,
        PixelPoint start,
        Rgba target,
        int tolerance,
        bool contiguous,
        bool[] cells)
    {
        if (!contiguous)
        {
            FillGlobalSelection(source, target, tolerance, cells);
            return;
        }

        FillContiguousSelection(source, start, target, tolerance, cells);
    }

    private static void FillGlobalSelection(
        IReadOnlyPixelBuffer source,
        Rgba target,
        int tolerance,
        bool[] cells)
    {
        for (int index = 0; index < cells.Length; index++)
        {
            if (MatchesTarget(source.Span[index], target, tolerance))
            {
                cells[index] = true;
            }
        }
    }

    private static void FillContiguousSelection(
        IReadOnlyPixelBuffer source,
        PixelPoint start,
        Rgba target,
        int tolerance,
        bool[] cells)
    {
        var pending = new Queue<int>();
        pending.Enqueue(start.Y * source.Width + start.X);
        cells[start.Y * source.Width + start.X] = true;
        while (pending.Count > 0)
        {
            int index = pending.Dequeue();
            int x = index % source.Width;
            int y = index / source.Width;
            EnqueueNeighbours(source, target, tolerance, cells, pending, x, y);
        }
    }

    private static void EnqueueNeighbours(
        IReadOnlyPixelBuffer source,
        Rgba target,
        int tolerance,
        bool[] cells,
        Queue<int> pending,
        int x,
        int y)
    {
        TryEnqueue(source, target, tolerance, cells, pending, x - 1, y);
        TryEnqueue(source, target, tolerance, cells, pending, x + 1, y);
        TryEnqueue(source, target, tolerance, cells, pending, x, y - 1);
        TryEnqueue(source, target, tolerance, cells, pending, x, y + 1);
    }

    private static bool MatchesTarget(Rgba candidate, Rgba target, int tolerance) =>
        target.Difference(candidate) <= tolerance;

    private static void TryEnqueue(
        IReadOnlyPixelBuffer source,
        Rgba target,
        int tolerance,
        bool[] cells,
        Queue<int> pending,
        int x,
        int y)
    {
        if (!source.Contains(new PixelPoint(x, y)))
        {
            return;
        }

        int index = y * source.Width + x;
        if (cells[index])
        {
            return;
        }

        if (!MatchesTarget(source.Span[index], target, tolerance))
        {
            return;
        }

        cells[index] = true;
        pending.Enqueue(index);
    }
}
