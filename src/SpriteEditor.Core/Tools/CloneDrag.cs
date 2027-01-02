using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;

namespace SpriteEditor.Core.Tools;

/// <summary>Paints freehand with a copy of another part of the image.</summary>
public sealed class CloneDrag : DragEdit
{
    private readonly PixelBuffer _painted;
    private readonly PixelBuffer _source;
    private readonly PixelPoint _offset;
    private readonly int _brushSize;

    /// <summary>Starts cloning, which copies to the first point straight away.</summary>
    /// <param name="document">The image to paint on and copy from.</param>
    /// <param name="start">The point where painting starts.</param>
    /// <param name="source">The point that is copied to the start.</param>
    /// <param name="brushSize">The width and height of the brush.</param>
    /// <param name="palette">The colours that may be used.</param>
    public CloneDrag(ImageDocument document, PixelPoint start, PixelPoint source, int brushSize, ColourPalette palette)
        : base(document, start)
    {
        ArgumentNullException.ThrowIfNull(palette);

        // Copies are drawn with the palette too, even where the picture has other colours.
        _source = palette.Apply(Original);
        _painted = Original.Clone();
        _offset = start.Offset(-source.X, -source.Y);
        _brushSize = brushSize;
        PreviewPixels = _painted;
        CloneTo(start);
    }

    /// <inheritdoc/>
    protected override void Update(PixelPoint point, DragModifiers modifiers) => CloneTo(point);

    private void CloneTo(PixelPoint point) =>
        PixelPainter.CloneLine(_painted, _source, _offset, Last, point, _brushSize, Selection);
}
