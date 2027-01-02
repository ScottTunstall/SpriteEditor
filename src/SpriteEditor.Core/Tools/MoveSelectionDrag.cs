using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.Tools;

/// <summary>Moves the outline of the selection and leaves the pixels where they are.</summary>
/// <param name="document">The image whose selection moves.</param>
/// <param name="start">The point where the drag starts.</param>
public sealed class MoveSelectionDrag(ImageDocument document, PixelPoint start) : DragEdit(document, start)
{
    /// <inheritdoc/>
    protected override void Update(PixelPoint point, DragModifiers modifiers)
    {
        if (Selection is { } selection)
        {
            PreviewSelection = SelectionTools.Move(selection, point.X - Start.X, point.Y - Start.Y);
        }
    }
}
