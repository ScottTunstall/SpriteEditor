using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;

namespace SpriteEditor.Core.Tools;

/// <summary>Fills the image or selection with a gradient that follows the drag.</summary>
/// <param name="document">The image to draw on.</param>
/// <param name="start">The point where the first colour begins.</param>
/// <param name="first">The colour at the start of the drag.</param>
/// <param name="second">The colour at the end of the drag.</param>
/// <param name="palette">The colours that may be used.</param>
public sealed class GradientDrag(
    ImageDocument document,
    PixelPoint start,
    Rgba first,
    Rgba second,
    ColourPalette palette)
    : DragEdit(document, start)
{
    /// <inheritdoc/>
    protected override void Update(PixelPoint point, DragModifiers modifiers)
    {
        PixelBuffer preview = Original.Clone();
        PixelPainter.DrawLinearGradient(preview, Selection, Start, point, first, second, palette);
        PreviewPixels = preview;
    }
}
