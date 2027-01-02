using SpriteEditor.Core.History;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.Imaging;

/// <summary>Owns one single-layer image, its selection, and its undo history.</summary>
public sealed class ImageDocument
{
    private const int HistoryLimit = 100;
    private readonly List<DocumentSnapshot> _undo = new();
    private readonly List<DocumentSnapshot> _redo = new();
    private PixelBuffer _pixels;
    private SelectionMask? _selection;
    private DocumentSnapshot? _transactionSnapshot;
    private DocumentSnapshot? _savedSnapshot;
    private bool _dirty;

    /// <summary>Creates a new image filled with the given color.</summary>
    /// <param name="width">The number of pixels across the image.</param>
    /// <param name="height">The number of pixels down the image.</param>
    /// <param name="background">The color used to fill the image.</param>
    public ImageDocument(int width, int height, Rgba background)
    {
        _pixels = new PixelBuffer(width, height, background);
        _dirty = true;
    }

    private ImageDocument(PixelBuffer pixels, SelectionMask? selection, bool saved)
    {
        _pixels = pixels.Clone();
        ValidateSelectionDimensions(selection);
        _selection = selection?.Clone();
        _savedSnapshot = saved ? CaptureSnapshot() : null;
        _dirty = !saved;
    }

    public event EventHandler? Changed;
    public event EventHandler? SelectionChanged;
    public event EventHandler? DirtyChanged;
    public event EventHandler? FilePathChanged;

    public PixelBuffer Pixels => _pixels;
    public SelectionMask? Selection => _selection;
    public string? FilePath { get; private set; }
    public bool IsDirty => _dirty;
    public bool CanUndo => _transactionSnapshot is null && _undo.Count > 0;
    public bool CanRedo => _transactionSnapshot is null && _redo.Count > 0;

    /// <summary>Creates a saved image from an existing pixel buffer.</summary>
    /// <param name="buffer">The pixels to copy into the image.</param>
    /// <param name="selection">The optional selection to copy into the image.</param>
    /// <returns>The new image.</returns>
    public static ImageDocument FromBuffer(PixelBuffer buffer, SelectionMask? selection = null)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        return new ImageDocument(buffer, selection, saved: true);
    }

    /// <summary>Starts a group of changes that can be saved together or canceled.</summary>
    /// <returns>The transaction used to make the changes.</returns>
    public DocumentTransaction BeginTransaction()
    {
        if (_transactionSnapshot is not null)
        {
            throw new InvalidOperationException("A document transaction is already active.");
        }

        _transactionSnapshot = CaptureSnapshot();
        return new DocumentTransaction(this);
    }

    /// <summary>Performs a group of changes and saves them as one undoable action.</summary>
    /// <param name="edit">The changes to perform.</param>
    public void Execute(Action<DocumentTransaction> edit)
    {
        ArgumentNullException.ThrowIfNull(edit);
        using DocumentTransaction transaction = BeginTransaction();
        edit(transaction);
        transaction.Commit();
    }

    /// <summary>Reverses the most recent undoable action.</summary>
    public void Undo()
    {
        EnsureNoTransaction();
        if (_undo.Count == 0)
        {
            return;
        }

        _redo.Add(CaptureSnapshot());
        DocumentSnapshot snapshot = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);
        Restore(snapshot);
        UpdateDirtyState();
        NotifyChanged();
        NotifySelectionChanged();
    }

    /// <summary>Reapplies an action that was reversed by undo.</summary>
    public void Redo()
    {
        EnsureNoTransaction();
        if (_redo.Count == 0)
        {
            return;
        }

        _undo.Add(CaptureSnapshot());
        DocumentSnapshot snapshot = _redo[^1];
        _redo.RemoveAt(_redo.Count - 1);
        Restore(snapshot);
        UpdateDirtyState();
        NotifyChanged();
        NotifySelectionChanged();
    }

    /// <summary>Checks whether the image belongs to a file, however the file location is written.</summary>
    /// <param name="path">The file location to compare with.</param>
    /// <returns>true when both locations name the same file; otherwise, false.</returns>
    public bool IsStoredAt(string path) =>
        FilePath is not null &&
        string.Equals(Path.GetFullPath(FilePath), Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase);

    /// <summary>Marks the current image as saved and records its file location.</summary>
    /// <param name="path">The saved file location, or null when the image has no file location.</param>
    public void MarkSaved(string? path)
    {
        FilePath = path;
        _savedSnapshot = CaptureSnapshot();
        _dirty = false;
        FilePathChanged?.Invoke(this, EventArgs.Empty);
        DirtyChanged?.Invoke(this, EventArgs.Empty);
    }

    internal void SetSelection(SelectionMask? selection)
    {
        ValidateSelectionDimensions(selection);
        // An empty selection would block all editing while showing nothing, so treat it as no selection.
        _selection = selection is { Count: > 0 } ? selection.Clone() : null;
        NotifySelectionChanged();
    }

    private void ValidateSelectionDimensions(SelectionMask? selection)
    {
        if (selection is null)
        {
            return;
        }

        if (selection.Width != _pixels.Width || selection.Height != _pixels.Height)
        {
            throw new ArgumentException("Selection dimensions must match the image.", nameof(selection));
        }
    }

    internal void ReplacePixels(PixelBuffer pixels)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        _pixels = pixels.Clone();
        if (_selection is not null &&
            (_selection.Width != _pixels.Width || _selection.Height != _pixels.Height))
        {
            _selection = null;
        }
    }

    internal void NotifyChanged() => Changed?.Invoke(this, EventArgs.Empty);

    internal void CommitTransaction()
    {
        DocumentSnapshot before = _transactionSnapshot ??
            throw new InvalidOperationException("No document transaction is active.");
        if (before.Matches(_pixels, _selection))
        {
            _transactionSnapshot = null;
            return;
        }

        _undo.Add(before);
        if (_undo.Count > HistoryLimit)
        {
            _undo.RemoveAt(0);
        }

        _redo.Clear();
        _transactionSnapshot = null;
        UpdateDirtyState();
        NotifyChanged();
    }

    internal void CancelTransaction()
    {
        DocumentSnapshot before = _transactionSnapshot ??
            throw new InvalidOperationException("No document transaction is active.");
        Restore(before);
        _transactionSnapshot = null;
        NotifyChanged();
        NotifySelectionChanged();
    }

    private DocumentSnapshot CaptureSnapshot() => new(_pixels, _selection);

    private void Restore(DocumentSnapshot snapshot)
    {
        _pixels = snapshot.Pixels.Clone();
        _selection = snapshot.Selection?.Clone();
    }

    private bool IsSaved() => _savedSnapshot is not null && _savedSnapshot.Matches(_pixels, _selection);

    private void UpdateDirtyState()
    {
        bool wasDirty = _dirty;
        _dirty = !IsSaved();
        if (wasDirty != _dirty)
        {
            DirtyChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void NotifySelectionChanged() => SelectionChanged?.Invoke(this, EventArgs.Empty);

    private void EnsureNoTransaction()
    {
        if (_transactionSnapshot is not null)
        {
            throw new InvalidOperationException("Finish or cancel the active transaction first.");
        }
    }
}
