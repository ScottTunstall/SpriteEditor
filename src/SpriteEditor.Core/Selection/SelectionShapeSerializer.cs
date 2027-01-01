using System.Text.Json;
using System.Text.Json.Serialization;
using SpriteEditor.Core.Geometry;

namespace SpriteEditor.Core.Selection;

/// <summary>Serializes a selection shape without serializing image pixels.</summary>
public static class SelectionShapeSerializer
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>Converts a selection and its shape information into text that can be saved.</summary>
    /// <param name="selection">The selection to save.</param>
    /// <returns>Text containing the selection data.</returns>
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

    /// <summary>Restores a selection from saved text.</summary>
    /// <param name="json">The saved selection data.</param>
    /// <param name="width">The number of pixels across the restored selection.</param>
    /// <param name="height">The number of pixels down the restored selection.</param>
    /// <returns>The restored selection.</returns>
    public static SelectionMask Deserialize(string json, int width, int height)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        ValidateDimensions(width, height);
        SelectionShapeData data = DeserializeData(json);
        if (!Enum.IsDefined(typeof(SelectionShapeKind), data.Kind))
        {
            throw new InvalidDataException("The selection JSON contains an unknown shape type.");
        }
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
