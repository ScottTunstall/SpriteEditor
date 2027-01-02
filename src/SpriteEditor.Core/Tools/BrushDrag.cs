using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Core.Tools;

/// <summary>Paints freehand with one color. Erasing is painting with transparent.</summary>
public sealed class BrushDrag : DragEdit
{
    private readonly PixelBuffer _painted;
    private readonly Rgba _color;
    private readonly int _brushSize;

    /// <summary>Starts painting, which marks the first point straight away.</summary>
    /// <param name="document">The image to paint on.</param>
    /// <param name="start">The point where painting starts.</param>
    /// <param name="color">The color to paint with.</param>
    /// <param name="brushSize">The width and height of the brush.</param>
    public BrushDrag(ImageDocument document, PixelPoint start, Rgba color, int brushSize)
        : base(document, start)
    {
        _painted = Original.Clone();
        _color = color;
        _brushSize = brushSize;
        PreviewPixels = _painted;
        PaintTo(start);
    }

    /// <inheritdoc/>
    protected override void Update(PixelPoint point, DragModifiers modifiers) => PaintTo(point);

    private void PaintTo(PixelPoint point) =>
        PixelPainter.DrawLine(_painted, Last, point, _color, _brushSize, Selection);
}
