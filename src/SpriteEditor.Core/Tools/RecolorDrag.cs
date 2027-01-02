using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Core.Tools;

/// <summary>Replaces the color at a point wherever it appears. This happens on the first point; dragging further adds nothing.</summary>
public sealed class RecolorDrag : DragEdit
{
    /// <summary>Starts recoloring.</summary>
    /// <param name="document">The image to recolor.</param>
    /// <param name="start">The point that was pressed, which must be inside the image.</param>
    /// <param name="replacement">The color to use instead.</param>
    public RecolorDrag(ImageDocument document, PixelPoint start, Rgba replacement)
        : base(document, start)
    {
        PixelBuffer recolored = Original.Clone();
        PixelPainter.Recolor(recolored, Selection, Original[start.X, start.Y], replacement);
        PreviewPixels = recolored;
    }

    /// <inheritdoc/>
    protected override void Update(PixelPoint point, DragModifiers modifiers)
    {
        // Every matching pixel has already changed.
    }
}
