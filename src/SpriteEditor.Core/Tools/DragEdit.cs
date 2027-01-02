using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.Tools;

/// <summary>
/// An edit made by dragging. It shows what the result would be, and leaves the image alone until it is committed,
/// so giving up part-way needs nothing more than forgetting the edit.
/// </summary>
public abstract class DragEdit
{
    private readonly ImageDocument _document;

    /// <summary>Starts a drag.</summary>
    /// <param name="document">The image to edit.</param>
    /// <param name="start">The point where the drag starts.</param>
    protected DragEdit(ImageDocument document, PixelPoint start)
    {
        ArgumentNullException.ThrowIfNull(document);
        _document = document;
        Original = document.Pixels;
        Selection = document.Selection;
        Start = start;
        Last = start;
    }

    public PixelPoint Start { get; }

    /// <summary>The point the drag has reached.</summary>
    public PixelPoint Last { get; private set; }

    /// <summary>What the image would look like, or null if the drag has not changed it.</summary>
    public IReadOnlyPixelBuffer? PreviewPixels { get; protected set; }

    /// <summary>What the selection would be, or null if the drag has not changed it. It may be empty.</summary>
    public SelectionMask? PreviewSelection { get; protected set; }

    /// <summary>The image as it was when the drag started.</summary>
    protected IReadOnlyPixelBuffer Original { get; }

    /// <summary>The selection as it was when the drag started.</summary>
    protected SelectionMask? Selection { get; }

    /// <summary>Continues the drag to another point.</summary>
    /// <param name="point">The point reached.</param>
    /// <param name="modifiers">The keyboard choices in effect.</param>
    public void DragTo(PixelPoint point, DragModifiers modifiers = DragModifiers.None)
    {
        Update(point, modifiers);
        Last = point;
    }

    /// <summary>Ends the drag and applies its result as one undoable action.</summary>
    /// <param name="point">The point where the drag ends.</param>
    /// <param name="modifiers">The keyboard choices in effect.</param>
    public void Commit(PixelPoint point, DragModifiers modifiers = DragModifiers.None)
    {
        Complete(point, modifiers);
        _document.Execute(transaction =>
        {
            if (PreviewPixels is not null)
            {
                transaction.ReplacePixels(PreviewPixels);
            }

            if (PreviewSelection is not null)
            {
                transaction.SetSelection(PreviewSelection);
            }
        });
    }

    /// <summary>Updates the preview for the point the drag is moving to.</summary>
    /// <param name="point">The point reached.</param>
    /// <param name="modifiers">The keyboard choices in effect.</param>
    protected abstract void Update(PixelPoint point, DragModifiers modifiers);

    /// <summary>Makes any final change to the preview.</summary>
    /// <param name="point">The point where the drag ends.</param>
    /// <param name="modifiers">The keyboard choices in effect.</param>
    protected virtual void Complete(PixelPoint point, DragModifiers modifiers)
    {
    }
}
