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
    private readonly PixelPoint[] _shapePoints;

    public SelectionMask(int width, int height)
        : this(width, height, new bool[checked(width * height)], SelectionShapeKind.None, null, Array.Empty<PixelPoint>())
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
        _shapePoints = shapePoints.ToArray();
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

    public bool Contains(PixelPoint point) =>
        IsInside(point) && _cells[GetIndex(point.X, point.Y)];

    /// <summary>Returns a row of cells; rows outside the selection are empty of selected cells.</summary>
    internal ReadOnlySpan<bool> GetRow(int y) =>
        y >= 0 && y < Height ? _cells.AsSpan(y * Width, Width) : new bool[Width];

    private bool IsInside(PixelPoint point) =>
        point.X >= 0 && point.X < Width && point.Y >= 0 && point.Y < Height;

    public static SelectionMask Full(int width, int height) =>
        Create(width, height, CreateFullCells(width, height), SelectionShapeKind.All,
            new PixelRectangle(0, 0, width, height), Array.Empty<PixelPoint>());

    public SelectionMask Clone() => Create(Width, Height, (bool[])_cells.Clone(), Kind, ShapeBounds, _shapePoints);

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

    public void Clear()
    {
        Array.Clear(_cells);
        Count = 0;
    }

    public void Invert()
    {
        for (int index = 0; index < _cells.Length; index++)
        {
            _cells[index] = !_cells[index];
        }

        Count = CountCells(_cells);
    }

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
        var cells = new bool[checked(width * height)];
        Array.Fill(cells, true);
        return cells;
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
