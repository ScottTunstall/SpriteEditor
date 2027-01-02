using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.History;

/// <summary>An image and its selection at one moment. Neither is ever changed, so snapshots can share them.</summary>
internal sealed record DocumentSnapshot(IReadOnlyPixelBuffer Pixels, SelectionMask? Selection)
{
    /// <summary>The change of palette made by the edit that led to this snapshot, if any.</summary>
    internal PaletteSwap? PaletteSwap { get; init; }

    /// <summary>Checks whether another snapshot has the same pixels and selection.</summary>
    /// <param name="other">The snapshot to compare with.</param>
    /// <returns>true when both look the same; otherwise, false.</returns>
    internal bool Matches(DocumentSnapshot other) => HasSamePixels(other) && HasSameSelection(other);

    /// <summary>Checks whether another snapshot has the same selection.</summary>
    /// <param name="other">The snapshot to compare with.</param>
    /// <returns>true when the same pixels are selected, or nothing is selected in either; otherwise, false.</returns>
    internal bool HasSameSelection(DocumentSnapshot other) =>
        Selection is null ? other.Selection is null : Selection.ContentEquals(other.Selection);

    private bool HasSamePixels(DocumentSnapshot other) =>
        ReferenceEquals(Pixels, other.Pixels) ||
        (Pixels.Width == other.Pixels.Width && Pixels.Span.SequenceEqual(other.Pixels.Span));
}
