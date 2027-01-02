using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Core.Tools;

/// <summary>Draws a straight line from where the drag starts to where it ends.</summary>
/// <param name="document">The image to draw on.</param>
/// <param name="start">The point where the line starts.</param>
/// <param name="colour">The colour of the line.</param>
/// <param name="brushSize">The thickness of the line.</param>
public sealed class LineDrag(ImageDocument document, PixelPoint start, Rgba colour, int brushSize)
    : DragEdit(document, start)
{
    /// <inheritdoc/>
    protected override void Update(PixelPoint point, DragModifiers modifiers)
    {
        PixelBuffer preview = Original.Clone();
        PixelPoint end = DragGeometry.GetLineEnd(Start, point, modifiers);
        PixelPainter.DrawLine(preview, Start, end, colour, brushSize, Selection);
        PreviewPixels = preview;
    }
}
