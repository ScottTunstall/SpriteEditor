using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.Tools;

/// <summary>Moves the selected pixels and their selection, or the whole image if nothing is selected.</summary>
/// <param name="document">The image to edit.</param>
/// <param name="start">The point where the drag starts.</param>
public sealed class MovePixelsDrag(ImageDocument document, PixelPoint start) : DragEdit(document, start)
{
    /// <inheritdoc/>
    protected override void Update(PixelPoint point, DragModifiers modifiers)
    {
        int deltaX = point.X - Start.X;
        int deltaY = point.Y - Start.Y;
        bool copy = modifiers.HasFlag(DragModifiers.Copy);
        PreviewPixels = ImageTransforms.MovePixels(Original, Selection, deltaX, deltaY, copy);
        PreviewSelection = Selection is { } selection ? SelectionTools.Move(selection, deltaX, deltaY) : null;
    }
}
