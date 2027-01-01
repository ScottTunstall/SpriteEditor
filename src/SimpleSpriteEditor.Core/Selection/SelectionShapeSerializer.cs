using System.Text.Json;
using System.Text.Json.Serialization;
using SimpleSpriteEditor.Core.Geometry;

namespace SimpleSpriteEditor.Core.Selection;

/// <summary>Serializes a selection shape without serializing image pixels.</summary>
public static class SelectionShapeSerializer
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string Serialize(SelectionMask selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        if (selection.Count == 0)
        {
            throw new InvalidOperationException("There is no selection to copy.");
        }

        var data = new SelectionShapeData
        {
            Kind = selection.Kind,
            Bounds = ToSerializedRectangle(selection.GetBounds()),
            Points = selection.ShapePoints.ToList(),
            Cells = CopyCells(selection)
        };
        return JsonSerializer.Serialize(data, SerializerOptions);
    }

    private static SerializedRectangle? ToSerializedRectangle(PixelRectangle? bounds) =>
        bounds is { } value
            ? new SerializedRectangle { X = value.X, Y = value.Y, Width = value.Width, Height = value.Height }
            : null;

    private static bool[] CopyCells(SelectionMask selection)
    {
        var cells = new bool[selection.Width * selection.Height];
        for (int y = 0; y < selection.Height; y++)
        {
            for (int x = 0; x < selection.Width; x++)
            {
                cells[y * selection.Width + x] = selection[x, y];
            }
        }

        return cells;
    }

    public static SelectionMask Deserialize(string json, int width, int height)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        SelectionShapeData data = DeserializeData(json);
        List<PixelPoint> points = data.Points ?? new List<PixelPoint>();
        SelectionMask? selection = CreateFromCells(data, width, height, points);
        if (selection is not null)
        {
            return selection;
        }

        return CreateFromShape(data, width, height, points);
    }

    private static SelectionShapeData DeserializeData(string json)
    {
        if (JsonSerializer.Deserialize<SelectionShapeData?>(json, SerializerOptions) is not { } data)
        {
            throw new InvalidDataException("The selection JSON is empty.");
        }

        return data;
    }

    private static SelectionMask? CreateFromCells(
        SelectionShapeData data,
        int width,
        int height,
        List<PixelPoint> points)
    {
        if (data.Cells is null || data.Cells.Length != checked(width * height))
        {
            return null;
        }

        PixelRectangle? bounds = ToPixelRectangle(data.Bounds);
        return SelectionMask.Create(width, height, data.Cells, data.Kind, bounds, points);
    }

    private static PixelRectangle? ToPixelRectangle(SerializedRectangle? rectangle) =>
        rectangle is { } value
            ? new PixelRectangle(value.X, value.Y, value.Width, value.Height)
            : null;

    private static SelectionMask CreateFromShape(
        SelectionShapeData data,
        int width,
        int height,
        List<PixelPoint> points)
    {
        if (data.Kind is SelectionShapeKind.Rectangle or SelectionShapeKind.All)
        {
            return CreateRectangle(data, width, height);
        }

        return CreateOtherShape(data, width, height, points);
    }

    private static SelectionMask CreateOtherShape(
        SelectionShapeData data,
        int width,
        int height,
        List<PixelPoint> points)
    {
        if (data.Kind == SelectionShapeKind.Ellipse)
        {
            return CreateEllipse(data, width, height);
        }

        if (data.Kind == SelectionShapeKind.Lasso)
        {
            return CreateLasso(width, height, points);
        }

        throw new InvalidDataException("The selection JSON does not contain a reusable shape.");
    }

    private static SelectionMask CreateRectangle(SelectionShapeData data, int width, int height)
    {
        if (data.Bounds is not { } rectangle)
        {
            throw new InvalidDataException("The selection JSON does not contain a reusable shape.");
        }

        return SelectionTools.FromRectangle(width, height,
            new PixelRectangle(rectangle.X, rectangle.Y, rectangle.Width, rectangle.Height),
            data.Kind);
    }

    private static SelectionMask CreateEllipse(SelectionShapeData data, int width, int height)
    {
        if (data.Bounds is not { } ellipse)
        {
            throw new InvalidDataException("The selection JSON does not contain a reusable shape.");
        }

        return SelectionTools.FromEllipse(width, height,
            new PixelRectangle(ellipse.X, ellipse.Y, ellipse.Width, ellipse.Height));
    }

    private static SelectionMask CreateLasso(
        int width,
        int height,
        List<PixelPoint> points)
    {
        if (points.Count == 0)
        {
            throw new InvalidDataException("The selection JSON does not contain a reusable shape.");
        }

        return SelectionTools.FromLasso(width, height, points);
    }

    private sealed class SelectionShapeData
    {
        public SelectionShapeKind Kind { get; init; }
        public SerializedRectangle? Bounds { get; init; }
        public List<PixelPoint>? Points { get; init; }
        public bool[]? Cells { get; init; }
    }

    private sealed class SerializedRectangle
    {
        public int X { get; init; }
        public int Y { get; init; }
        public int Width { get; init; }
        public int Height { get; init; }
    }
}
