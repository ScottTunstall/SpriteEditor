using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Core.Tools;

/// <summary>Replaces one color wherever it appears. This happens on the first point; dragging further adds nothing.</summary>
public sealed class RecolorDrag : DragEdit
{
    /// <summary>Starts recoloring.</summary>
    /// <param name="document">The image to recolor.</param>
    /// <param name="start">The point that was pressed.</param>
    /// <param name="target">The color to replace, or null for the color at the start.</param>
    /// <param name="replacement">The color to use instead.</param>
    /// <param name="tolerance">How closely a pixel color must match the color being replaced.</param>
    public RecolorDrag(ImageDocument document, PixelPoint start, Rgba? target, Rgba replacement, int tolerance)
        : base(document, start)
    {
        PixelBuffer recolored = Original.Clone();
        PixelPainter.Recolor(recolored, Selection, target ?? Original[start.X, start.Y], replacement, tolerance);
        PreviewPixels = recolored;
    }

    /// <inheritdoc/>
    protected override void Update(PixelPoint point, DragModifiers modifiers)
    {
        // Every matching pixel has already changed.
    }
}
