using SpriteEditor.Core.Geometry;

namespace SpriteEditor.Core.Selection;

/// <summary>Traces the boundary of a selection, including the edges of holes.</summary>
public static class SelectionOutline
{
    /// <summary>
    /// Finds the outside edges and hole edges of a selection and joins them into closed loops.
    /// The loops contain pixel-corner coordinates, and the first corner is not repeated at the end.
    /// Selected pixels lie to the right of the direction of travel.
    /// </summary>
    /// <param name="selection">The selection whose edges should be traced.</param>
    /// <returns>The closed loops that make up the selection outline.</returns>
    public static IReadOnlyList<PixelPoint[]> Trace(SelectionMask selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        Dictionary<PixelPoint, Stack<PixelPoint>> edges = FindEdges(selection);
        var loops = new List<PixelPoint[]>();
        foreach (PixelPoint start in edges.Keys)
        {
            // Two loops can share a corner where selected pixels touch diagonally.
            while (edges[start].Count > 0)
            {
                loops.Add(TraceLoop(edges, start));
            }
        }

        return loops;
    }

    // Works on whole runs of pixels, because most of a large selection is interior with no edges.
    private static Dictionary<PixelPoint, Stack<PixelPoint>> FindEdges(SelectionMask selection)
    {
        var edges = new Dictionary<PixelPoint, Stack<PixelPoint>>();
        for (int y = 0; y < selection.Height; y++)
        {
            ReadOnlySpan<bool> row = selection.GetRow(y);
            for (int start = 0; TryFindRun(row, true, ref start, out int end); start = end)
            {
                AddEdge(edges, new PixelPoint(end, y), new PixelPoint(end, y + 1));
                AddEdge(edges, new PixelPoint(start, y + 1), new PixelPoint(start, y));
                AddTopEdges(edges, selection.GetRow(y - 1)[..end], start, y);
                AddBottomEdges(edges, selection.GetRow(y + 1)[..end], start, y + 1);
            }
        }

        return edges;
    }

    private static void AddTopEdges(
        Dictionary<PixelPoint, Stack<PixelPoint>> edges,
        ReadOnlySpan<bool> above,
        int start,
        int y)
    {
        for (; TryFindRun(above, false, ref start, out int end); start = end)
        {
            AddEdge(edges, new PixelPoint(start, y), new PixelPoint(end, y));
        }
    }

    private static void AddBottomEdges(
        Dictionary<PixelPoint, Stack<PixelPoint>> edges,
        ReadOnlySpan<bool> below,
        int start,
        int y)
    {
        for (; TryFindRun(below, false, ref start, out int end); start = end)
        {
            AddEdge(edges, new PixelPoint(end, y), new PixelPoint(start, y));
        }
    }

    // Moves start to the next cell with the value and returns where that run of cells ends.
    private static bool TryFindRun(ReadOnlySpan<bool> cells, bool value, ref int start, out int end)
    {
        end = cells.Length;
        int offset = cells[start..].IndexOf(value);
        if (offset < 0)
        {
            return false;
        }

        start += offset;
        int length = cells[start..].IndexOf(!value);
        if (length >= 0)
        {
            end = start + length;
        }

        return true;
    }

    private static void AddEdge(
        Dictionary<PixelPoint, Stack<PixelPoint>> edges,
        PixelPoint start,
        PixelPoint end)
    {
        if (!edges.TryGetValue(start, out Stack<PixelPoint>? ends))
        {
            ends = new Stack<PixelPoint>(1);
            edges.Add(start, ends);
        }

        ends.Push(end);
    }

    private static PixelPoint[] TraceLoop(Dictionary<PixelPoint, Stack<PixelPoint>> edges, PixelPoint start)
    {
        var corners = new List<PixelPoint>();
        PixelPoint current = start;
        do
        {
            AddCorner(corners, current);
            current = edges[current].Pop();
        }
        while (current != start);

        RemoveStraightStart(corners);
        return corners.ToArray();
    }

    // Extends the last edge instead of adding a corner in the middle of a straight line.
    private static void AddCorner(List<PixelPoint> corners, PixelPoint point)
    {
        if (corners.Count >= 2 && IsStraight(corners[^2], corners[^1], point))
        {
            corners[^1] = point;
        }
        else
        {
            corners.Add(point);
        }
    }

    private static void RemoveStraightStart(List<PixelPoint> corners)
    {
        if (IsStraight(corners[^2], corners[^1], corners[0]))
        {
            corners.RemoveAt(corners.Count - 1);
        }

        if (IsStraight(corners[^1], corners[0], corners[1]))
        {
            corners.RemoveAt(0);
        }
    }

    private static bool IsStraight(PixelPoint first, PixelPoint second, PixelPoint third) =>
        (first.X == second.X && second.X == third.X) || (first.Y == second.Y && second.Y == third.Y);
}
