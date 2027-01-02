using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.History;

/// <summary>
/// Groups a set of pixel/selection changes into one undoable action. The changes are made to a copy, so nothing
/// else sees them until they are committed.
/// </summary>
public sealed class DocumentTransaction : IDisposable
{
    private readonly ImageDocument _document;
    private PixelBuffer? _edited;
    private SelectionMask? _selection;
    private bool _completed;

    internal DocumentTransaction(ImageDocument document)
    {
        _document = document;
        _selection = document.Selection;
    }

    /// <summary>The pixels being edited, including any changes made so far.</summary>
    public PixelBuffer Pixels
    {
        get
        {
            EnsureActive();
            return _edited ??= _document.Pixels.Clone();
        }
    }

    /// <summary>The selection being edited, including any changes made so far.</summary>
    public SelectionMask? Selection
    {
        get
        {
            EnsureActive();
            return _selection;
        }
    }

    // Reading through this leaves the pixels uncopied, which matters when only the selection changes.
    private IReadOnlyPixelBuffer CurrentPixels => _edited ?? _document.Pixels;

    /// <summary>Changes the selection used by the image.</summary>
    /// <param name="selection">The new selection, or null to clear the selection.</param>
    public void SetSelection(SelectionMask? selection)
    {
        EnsureActive();
        ImageDocument.ValidateSelection(selection, CurrentPixels);

        // An empty selection would block all editing while showing nothing, so treat it as no selection.
        _selection = selection is { Count: > 0 } ? selection : null;
    }

    /// <summary>Replaces the pixels used by the image. A selection made for another size is cleared.</summary>
    /// <param name="pixels">The new pixels.</param>
    public void ReplacePixels(IReadOnlyPixelBuffer pixels)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        EnsureActive();
        if (pixels.Width != CurrentPixels.Width || pixels.Height != CurrentPixels.Height)
        {
            _selection = null;
        }

        _edited = pixels.Clone();
    }

    /// <summary>Saves the changes as one undoable action.</summary>
    public void Commit()
    {
        EnsureActive();
        _completed = true;
        _document.CommitTransaction(CurrentPixels, _selection);
    }

    /// <summary>Discards the changes made during the transaction.</summary>
    public void Cancel()
    {
        EnsureActive();
        _completed = true;
        _document.CancelTransaction();
    }

    /// <summary>Cancels the transaction if it has not been completed.</summary>
    public void Dispose()
    {
        if (!_completed)
        {
            Cancel();
        }
    }

    private void EnsureActive()
    {
        if (_completed)
        {
            throw new InvalidOperationException("The document transaction has already been completed.");
        }
    }
}
