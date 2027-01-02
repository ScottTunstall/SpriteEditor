using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Core.Tools;

/// <summary>Replaces the colour at a point wherever it appears. This happens on the first point; dragging further adds nothing.</summary>
public sealed class RecolourDrag : DragEdit
{
    /// <summary>Starts recolouring.</summary>
    /// <param name="document">The image to recolour.</param>
    /// <param name="start">The point that was pressed, which must be inside the image.</param>
    /// <param name="replacement">The colour to use instead.</param>
    public RecolourDrag(ImageDocument document, PixelPoint start, Rgba replacement)
        : base(document, start)
    {
        PixelBuffer recoloured = Original.Clone();
        PixelPainter.Recolour(recoloured, Selection, Original[start.X, start.Y], replacement);
        PreviewPixels = recoloured;
    }

    /// <inheritdoc/>
    protected override void Update(PixelPoint point, DragModifiers modifiers)
    {
        // Every matching pixel has already changed.
    }
}
