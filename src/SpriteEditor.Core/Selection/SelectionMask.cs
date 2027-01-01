using SpriteEditor.Core.Geometry;

namespace SpriteEditor.Core.Selection;

/// <summary>A selection mask and the shape metadata needed to save it as JSON.</summary>
public sealed class SelectionMask
{
    private static readonly Dictionary<SelectionCombineMode, Func<bool, bool, bool>> CombineOperations = new()
    {
        [SelectionCombineMode.Replace] = (_, right) => right,
        [SelectionCombineMode.Add] = (left, right) => left || right,
        [SelectionCombineMode.Subtract] = (left, right) => left && !right,
        [SelectionCombineMode.Intersect] = (left, right) => left && right,
        [SelectionCombineMode.InvertOverlap] = (left, right) => left != right
    };

    private readonly bool[] _cells;
    private readonly IReadOnlyList<PixelPoint> _shapePoints;

    /// <summary>Creates a selection with no selected pixels.</summary>
    /// <param name="width">The number of pixels across the selection.</param>
    /// <param name="height">The number of pixels down the selection.</param>
    public SelectionMask(int width, int height)
        : this(width, height, CreateEmptyCells(width, height), SelectionShapeKind.None, null, Array.Empty<PixelPoint>())
    {
    }

    private SelectionMask(
        int width,
        int height,
        bool[] cells,
        SelectionShapeKind kind,
        PixelRectangle? shapeBounds,
        IReadOnlyList<PixelPoint> shapePoints)
    {
        if (width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }

        if (height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height));
        }

        if (cells.Length != checked(width * height))
        {
            throw new ArgumentException("Selection data does not match the image dimensions.", nameof(cells));
        }

        Width = width;
        Height = height;
        _cells = cells;
        Kind = kind;
        ShapeBounds = shapeBounds;
        _shapePoints = Array.AsReadOnly(shapePoints.ToArray());
        Count = CountCells(cells);
    }

    public int Width { get; }
    public int Height { get; }
    public SelectionShapeKind Kind { get; }
    public PixelRectangle? ShapeBounds { get; }
    public IReadOnlyList<PixelPoint> ShapePoints => _shapePoints;
    public int Count { get; private set; }

    public bool this[int x, int y]
    {
        get
        {
            ValidateCoordinates(x, y);
            return _cells[GetIndex(x, y)];
        }
    }

    /// <summary>Checks whether a point is selected.</summary>
    /// <param name="point">The point to check.</param>
    /// <returns>true when the point is selected; otherwise, false.</returns>
    public bool Contains(PixelPoint point) =>
        IsInside(point) && _cells[GetIndex(point.X, point.Y)];

    /// <summary>Returns a row of cells; rows outside the selection are empty of selected cells.</summary>
    internal ReadOnlySpan<bool> GetRow(int y) =>
        y >= 0 && y < Height ? _cells.AsSpan(y * Width, Width) : new bool[Width];

    private bool IsInside(PixelPoint point) =>
        point.X >= 0 && point.X < Width && point.Y >= 0 && point.Y < Height;

    /// <summary>Creates a selection that contains every pixel.</summary>
    /// <param name="width">The number of pixels across the selection.</param>
    /// <param name="height">The number of pixels down the selection.</param>
    /// <returns>A selection containing the whole area.</returns>
    public static SelectionMask Full(int width, int height) =>
        Create(width, height, CreateFullCells(width, height), SelectionShapeKind.All,
            new PixelRectangle(0, 0, width, height), Array.Empty<PixelPoint>());

    /// <summary>Creates an independent copy of the selection.</summary>
    /// <returns>A copy with the same selected pixels and shape information.</returns>
    public SelectionMask Clone() => Create(Width, Height, (bool[])_cells.Clone(), Kind, ShapeBounds, _shapePoints);

    /// <summary>Combines this selection with another selection.</summary>
    /// <param name="other">The selection to combine with.</param>
    /// <param name="mode">The way to combine the selected pixels.</param>
    /// <returns>A new selection containing the combined pixels.</returns>
    public SelectionMask Combine(SelectionMask other, SelectionCombineMode mode)
    {
        ArgumentNullException.ThrowIfNull(other);
        ValidateDimensions(other);
        var result = new bool[_cells.Length];
        Func<bool, bool, bool> combine = GetCombineOperation(mode);
        for (int index = 0; index < result.Length; index++)
        {
            result[index] = combine(_cells[index], other._cells[index]);
        }

        bool replaceMetadata = mode == SelectionCombineMode.Replace;
        return CreateCombined(other, result, replaceMetadata);
    }

    private void ValidateDimensions(SelectionMask other)
    {
        if (other.Width != Width || other.Height != Height)
        {
            throw new ArgumentException("Selections must have the same dimensions.", nameof(other));
        }
    }

    private static Func<bool, bool, bool> GetCombineOperation(SelectionCombineMode mode)
    {
        if (!CombineOperations.TryGetValue(mode, out Func<bool, bool, bool>? operation))
        {
            throw new ArgumentOutOfRangeException(nameof(mode));
        }

        return operation;
    }

    private SelectionMask CreateCombined(SelectionMask other, bool[] result, bool replaceMetadata) =>
        Create(
            Width,
            Height,
            result,
            replaceMetadata ? other.Kind : Kind,
            replaceMetadata ? other.ShapeBounds : ShapeBounds,
            replaceMetadata ? other._shapePoints : _shapePoints);

    /// <summary>Removes every selected pixel.</summary>
    public void Clear()
    {
        Array.Clear(_cells);
        Count = 0;
    }

    /// <summary>Selects the pixels that were not selected and clears the pixels that were selected.</summary>
    public void Invert()
    {
        for (int index = 0; index < _cells.Length; index++)
        {
            _cells[index] = !_cells[index];
        }

        Count = CountCells(_cells);
    }

    /// <summary>Finds the smallest rectangle that contains all selected pixels.</summary>
    /// <returns>The selected area, or null when no pixels are selected.</returns>
    public PixelRectangle? GetBounds()
    {
        if (Count == 0)
        {
            return null;
        }

        return FindBounds();
    }

    private PixelRectangle FindBounds()
    {
        int left = Width;
        int top = Height;
        int right = -1;
        int bottom = -1;
        for (int y = 0; y < Height; y++)
        {
            ExpandBoundsToRow(y, ref left, ref top, ref right, ref bottom);
        }

        return new PixelRectangle(left, top, right - left + 1, bottom - top + 1);
    }

    private void ExpandBoundsToRow(int y, ref int left, ref int top, ref int right, ref int bottom)
    {
        for (int x = 0; x < Width; x++)
        {
            if (_cells[GetIndex(x, y)])
            {
                left = Math.Min(left, x);
                top = Math.Min(top, y);
                right = Math.Max(right, x);
                bottom = Math.Max(bottom, y);
            }
        }
    }

    /// <summary>Compares the selected pixels with another selection.</summary>
    /// <param name="other">The selection to compare with.</param>
    /// <returns>true when both selections contain the same information; otherwise, false.</returns>
    public bool ContentEquals(SelectionMask? other)
    {
        if (other is null || !HasSameShape(other))
        {
            return false;
        }

        return CellsEqual(other);
    }

    private bool CellsEqual(SelectionMask other)
    {
        for (int index = 0; index < _cells.Length; index++)
        {
            if (_cells[index] != other._cells[index])
            {
                return false;
            }
        }

        return true;
    }

    private bool HasSameShape(SelectionMask other) =>
        other.Width == Width && other.Height == Height && other.Count == Count;

    internal static SelectionMask Create(
        int width,
        int height,
        bool[] cells,
        SelectionShapeKind kind,
        PixelRectangle? shapeBounds,
        IReadOnlyList<PixelPoint> shapePoints) =>
        new(width, height, cells, kind, shapeBounds, shapePoints);

    private static bool[] CreateFullCells(int width, int height)
    {
        bool[] cells = CreateEmptyCells(width, height);
        Array.Fill(cells, true);
        return cells;
    }

    private static bool[] CreateEmptyCells(int width, int height)
    {
        if (width <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }

        if (height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(height));
        }

        return new bool[checked(width * height)];
    }

    private static int CountCells(bool[] cells) =>
        cells.Count(cell => cell);

    private int GetIndex(int x, int y) => y * Width + x;

    private void ValidateCoordinates(int x, int y)
    {
        ValidateCoordinate(x, Width, nameof(x));
        ValidateCoordinate(y, Height, nameof(y));
    }

    private static void ValidateCoordinate(int value, int maximum, string parameterName)
    {
        if (value < 0 || value >= maximum)
        {
            throw new ArgumentOutOfRangeException(parameterName);
        }
    }
}
