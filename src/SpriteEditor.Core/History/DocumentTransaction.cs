using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.History;

/// <summary>Groups a set of pixel/selection changes into one undoable action.</summary>
public sealed class DocumentTransaction : IDisposable
{
    private ImageDocument? _document;

    internal DocumentTransaction(ImageDocument document) => _document = document;

    public PixelBuffer Pixels => CurrentDocument.Pixels;
    public SelectionMask? Selection => CurrentDocument.Selection;

    /// <summary>Changes the selection used by the image.</summary>
    /// <param name="selection">The new selection, or null to clear the selection.</param>
    public void SetSelection(SelectionMask? selection) => CurrentDocument.SetSelection(selection);

    /// <summary>Replaces the pixels used by the image.</summary>
    /// <param name="pixels">The new pixels.</param>
    public void ReplacePixels(PixelBuffer pixels) => CurrentDocument.ReplacePixels(pixels);

    /// <summary>Notifies listeners that the image has changed.</summary>
    public void NotifyChanged() => CurrentDocument.NotifyChanged();

    /// <summary>Saves the changes as one undoable action.</summary>
    public void Commit()
    {
        ImageDocument document = TakeDocument();
        document.CommitTransaction();
    }

    /// <summary>Discards the changes made during the transaction.</summary>
    public void Cancel()
    {
        ImageDocument document = TakeDocument();
        document.CancelTransaction();
    }

    /// <summary>Cancels the transaction if it has not been completed.</summary>
    public void Dispose()
    {
        if (_document is not null)
        {
            Cancel();
        }
    }

    private ImageDocument CurrentDocument => _document ??
        throw new InvalidOperationException("The document transaction has already been completed.");

    private ImageDocument TakeDocument()
    {
        ImageDocument document = CurrentDocument;
        _document = null;
        return document;
    }
}
