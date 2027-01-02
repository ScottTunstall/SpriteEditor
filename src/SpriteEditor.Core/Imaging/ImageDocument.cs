using SpriteEditor.Core.History;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.Imaging;

/// <summary>Owns one single-layer image, its selection, and its undo history.</summary>
public sealed class ImageDocument
{
    private const long DefaultHistoryByteLimit = 256L * 1024 * 1024;
    private readonly DocumentHistory _history = new();
    private DocumentSnapshot _current;
    private DocumentSnapshot? _saved;
    private bool _transactionActive;

    /// <summary>Creates a new image filled with the given colour.</summary>
    /// <param name="width">The number of pixels across the image.</param>
    /// <param name="height">The number of pixels down the image.</param>
    /// <param name="background">The colour used to fill the image.</param>
    public ImageDocument(int width, int height, Rgba background)
    {
        _current = new DocumentSnapshot(new PixelBuffer(width, height, background), null);
        IsDirty = true;
    }

    private ImageDocument(DocumentSnapshot saved)
    {
        _current = saved;
        _saved = saved;
    }

    public event EventHandler? Changed;
    public event EventHandler? SelectionChanged;
    public event EventHandler? DirtyChanged;
    public event EventHandler? FilePathChanged;

    /// <summary>Raised when undo or redo reaches an edit that came with a change of palette.</summary>
    public event EventHandler<PaletteSwapEventArgs>? PaletteSwapReplayed;

    /// <summary>The image as of the last completed edit. Use a transaction to change it.</summary>
    public IReadOnlyPixelBuffer Pixels => _current.Pixels;
    public SelectionMask? Selection => _current.Selection;
    public string? FilePath { get; private set; }
    public bool IsDirty { get; private set; }
    public bool CanUndo => !_transactionActive && _history.CanUndo;
    public bool CanRedo => !_transactionActive && _history.CanRedo;

    /// <summary>The most memory that undo steps may use, in bytes. The latest step is kept however large it is.</summary>
    public long HistoryByteLimit { get; init; } = DefaultHistoryByteLimit;

    /// <summary>Creates a saved image from an existing pixel buffer.</summary>
    /// <param name="buffer">The pixels to copy into the image.</param>
    /// <param name="selection">The optional selection to copy into the image.</param>
    /// <returns>The new image.</returns>
    public static ImageDocument FromBuffer(IReadOnlyPixelBuffer buffer, SelectionMask? selection = null)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        ValidateSelection(selection, buffer);
        return new ImageDocument(new DocumentSnapshot(buffer.Clone(), selection));
    }

    /// <summary>Starts a group of changes that can be saved together or cancelled.</summary>
    /// <returns>The transaction used to make the changes.</returns>
    public DocumentTransaction BeginTransaction()
    {
        if (_transactionActive)
        {
            throw new InvalidOperationException("A document transaction is already active.");
        }

        _transactionActive = true;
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
        if (_history.CanUndo)
        {
            PaletteSwap? undone = _current.PaletteSwap;
            Show(_history.Undo(_current));
            Replay(undone?.Reverse());
        }
    }

    /// <summary>Reapplies an action that was reversed by undo.</summary>
    public void Redo()
    {
        EnsureNoTransaction();
        if (_history.CanRedo)
        {
            Show(_history.Redo(_current));
            Replay(_current.PaletteSwap);
        }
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
        _saved = _current;
        IsDirty = false;
        FilePathChanged?.Invoke(this, EventArgs.Empty);
        DirtyChanged?.Invoke(this, EventArgs.Empty);
    }

    internal static void ValidateSelection(SelectionMask? selection, IReadOnlyPixelBuffer pixels)
    {
        if (selection is not null && (selection.Width != pixels.Width || selection.Height != pixels.Height))
        {
            throw new ArgumentException("Selection dimensions must match the image.", nameof(selection));
        }
    }

    internal void CommitTransaction(DocumentSnapshot edited)
    {
        _transactionActive = false;
        if (_current.Matches(edited))
        {
            // The same pixels may have been selected with another shape, which copying the shape depends on.
            _current = _current with { Selection = edited.Selection };
            return;
        }

        _history.Add(_current, HistoryByteLimit);
        Show(edited);
    }

    internal void CancelTransaction() => _transactionActive = false;

    private void Show(DocumentSnapshot snapshot)
    {
        bool selectionChanged = !_current.HasSameSelection(snapshot);
        _current = snapshot;
        UpdateDirtyState();
        Changed?.Invoke(this, EventArgs.Empty);
        if (selectionChanged)
        {
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void Replay(PaletteSwap? swap)
    {
        if (swap is not null)
        {
            PaletteSwapReplayed?.Invoke(this, new PaletteSwapEventArgs(swap));
        }
    }

    private void UpdateDirtyState()
    {
        bool wasDirty = IsDirty;
        IsDirty = _saved is null || !_saved.Matches(_current);
        if (wasDirty != IsDirty)
        {
            DirtyChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void EnsureNoTransaction()
    {
        if (_transactionActive)
        {
            throw new InvalidOperationException("Finish or cancel the active transaction first.");
        }
    }
}
