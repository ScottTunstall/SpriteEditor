using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.History;

internal sealed class DocumentSnapshot(PixelBuffer pixels, SelectionMask? selection)
{
    internal PixelBuffer Pixels { get; } = pixels.Clone();
    internal SelectionMask? Selection { get; } = selection?.Clone();

    /// <summary>Checks whether the supplied pixels and selection match this snapshot.</summary>
    /// <param name="pixels">The pixels to compare.</param>
    /// <param name="selection">The selection to compare.</param>
    /// <returns>true when both values match this snapshot; otherwise, false.</returns>
    internal bool Matches(PixelBuffer pixels, SelectionMask? selection) =>
        HasSameDimensions(pixels) &&
        SelectionMatches(selection) &&
        HasSamePixels(pixels);

    private bool HasSameDimensions(PixelBuffer pixels) =>
        pixels.Width == Pixels.Width && pixels.Height == Pixels.Height;

    private bool SelectionMatches(SelectionMask? selection)
    {
        if (selection is null || Selection is null)
        {
            return selection is null && Selection is null;
        }

        return selection.ContentEquals(Selection);
    }

    private bool HasSamePixels(PixelBuffer pixels)
    {
        for (int index = 0; index < pixels.Length; index++)
        {
            if (!pixels.Span[index].Equals(Pixels.Span[index]))
            {
                return false;
            }
        }

        return true;
    }
}
