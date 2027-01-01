using SimpleSpriteEditor.Core.Imaging;
using SimpleSpriteEditor.Core.Selection;

namespace SimpleSpriteEditor.Core.History;

/// <summary>Groups a set of pixel/selection changes into one undoable action.</summary>
public sealed class DocumentTransaction : IDisposable
{
    private ImageDocument? _document;

    internal DocumentTransaction(ImageDocument document) => _document = document;

    public PixelBuffer Pixels => CurrentDocument.Pixels;
    public SelectionMask? Selection => CurrentDocument.Selection;

    public void SetSelection(SelectionMask? selection) => CurrentDocument.SetSelection(selection);

    public void ReplacePixels(PixelBuffer pixels) => CurrentDocument.ReplacePixels(pixels);

    public void NotifyChanged() => CurrentDocument.NotifyChanged();

    public void Commit()
    {
        ImageDocument document = TakeDocument();
        document.CommitTransaction();
    }

    public void Cancel()
    {
        ImageDocument document = TakeDocument();
        document.CancelTransaction();
    }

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
