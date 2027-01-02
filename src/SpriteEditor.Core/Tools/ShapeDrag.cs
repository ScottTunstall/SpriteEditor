using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.Tools;

/// <summary>How a shape is drawn.</summary>
/// <param name="Shape">The kind of shape.</param>
/// <param name="Filled">true to fill the shape; false to draw only its outline.</param>
/// <param name="Colour">The colour of the shape.</param>
/// <param name="BrushSize">The thickness of the outline.</param>
public sealed record ShapeStyle(EditorShapeKind Shape, bool Filled, Rgba Colour, int BrushSize);

/// <summary>Draws a shape that fills the rectangle between the two ends of the drag.</summary>
/// <param name="document">The image to draw on.</param>
/// <param name="start">The corner where the shape starts.</param>
/// <param name="style">How the shape is drawn.</param>
public sealed class ShapeDrag(ImageDocument document, PixelPoint start, ShapeStyle style) : DragEdit(document, start)
{
    /// <inheritdoc/>
    protected override void Update(PixelPoint point, DragModifiers modifiers)
    {
        PixelBuffer preview = Original.Clone();
        PixelPainter.DrawShape(
            preview,
            DragGeometry.GetRectangle(Start, point, modifiers),
            style.Shape,
            style.Filled,
            style.Colour,
            Selection,
            style.BrushSize);
        PreviewPixels = preview;
    }
}
