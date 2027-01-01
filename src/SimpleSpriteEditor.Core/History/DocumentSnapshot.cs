using SimpleSpriteEditor.Core.Imaging;
using SimpleSpriteEditor.Core.Selection;

namespace SimpleSpriteEditor.Core.History;

internal sealed class DocumentSnapshot(PixelBuffer pixels, SelectionMask? selection)
{
    public PixelBuffer Pixels { get; } = pixels.Clone();
    public SelectionMask? Selection { get; } = selection?.Clone();

    public bool Matches(PixelBuffer pixels, SelectionMask? selection) =>
        HasSameDimensions(pixels) &&
        SelectionMaskSnapshotExtensions.ContentEquals(selection, Selection) &&
        HasSamePixels(pixels);

    private bool HasSameDimensions(PixelBuffer pixels) =>
        pixels.Width == Pixels.Width && pixels.Height == Pixels.Height;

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

internal static class SelectionMaskSnapshotExtensions
{
    public static bool ContentEquals(this SelectionMask? selection, SelectionMask? other)
    {
        if (selection is null || other is null)
        {
            return selection is null && other is null;
        }

        return selection.ContentEquals(other);
    }
}
