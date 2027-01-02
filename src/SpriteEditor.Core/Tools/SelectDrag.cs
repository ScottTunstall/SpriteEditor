using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.Tools;

/// <summary>Selects the area drawn by the drag. A click without moving selects one pixel.</summary>
/// <param name="document">The image whose selection changes.</param>
/// <param name="start">The point where the drag starts.</param>
/// <param name="mode">The way to combine the area with the current selection.</param>
public abstract class SelectDrag(ImageDocument document, PixelPoint start, SelectionCombineMode mode)
    : DragEdit(document, start)
{
    /// <inheritdoc/>
    protected sealed override void Update(PixelPoint point, DragModifiers modifiers) =>
        PreviewSelection = SelectionTools.Combine(Selection, CreateArea(point, modifiers), mode);

    /// <inheritdoc/>
    protected sealed override void Complete(PixelPoint point, DragModifiers modifiers)
    {
        if (PreviewSelection is null)
        {
            Update(point, modifiers);
        }
    }

    /// <summary>Creates the area drawn so far.</summary>
    /// <param name="point">The point reached.</param>
    /// <param name="modifiers">The keyboard choices in effect.</param>
    /// <returns>The area, before it is combined with the current selection.</returns>
    protected abstract SelectionMask CreateArea(PixelPoint point, DragModifiers modifiers);
}

/// <summary>Selects a rectangle or ellipse.</summary>
/// <param name="document">The image whose selection changes.</param>
/// <param name="start">The corner where the shape starts.</param>
/// <param name="mode">The way to combine the shape with the current selection.</param>
/// <param name="shape">The shape to select.</param>
public sealed class ShapeSelectDrag(
    ImageDocument document,
    PixelPoint start,
    SelectionCombineMode mode,
    EditorShapeKind shape)
    : SelectDrag(document, start, mode)
{
    /// <inheritdoc/>
    protected override SelectionMask CreateArea(PixelPoint point, DragModifiers modifiers)
    {
        PixelRectangle bounds = DragGeometry.GetRectangle(Start, point, modifiers);
        return shape == EditorShapeKind.Rectangle
            ? SelectionTools.FromRectangle(Original.Width, Original.Height, bounds)
            : SelectionTools.FromEllipse(Original.Width, Original.Height, bounds);
    }
}

/// <summary>Selects the area inside a freehand outline.</summary>
/// <param name="document">The image whose selection changes.</param>
/// <param name="start">The point where the outline starts.</param>
/// <param name="mode">The way to combine the area with the current selection.</param>
public sealed class LassoSelectDrag(ImageDocument document, PixelPoint start, SelectionCombineMode mode)
    : SelectDrag(document, start, mode)
{
    private readonly List<PixelPoint> _points = [start];

    /// <inheritdoc/>
    protected override SelectionMask CreateArea(PixelPoint point, DragModifiers modifiers)
    {
        if (_points[^1] != point)
        {
            _points.Add(point);
        }

        return SelectionTools.FromLasso(Original.Width, Original.Height, _points);
    }
}
