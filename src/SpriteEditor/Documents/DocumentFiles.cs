using SpriteEditor.Core.Imaging;
using SpriteEditor.Dialogs;
using SpriteEditor.Infrastructure;

namespace SpriteEditor.Documents;

/// <summary>Opens, saves, and closes images, and makes sure that changes are not lost without asking.</summary>
public sealed class DocumentFiles
{
    private readonly DocumentWorkspace _workspace;
    private readonly DocumentPalettes _palettes;
    private readonly DocumentViews _views;
    private readonly IEditorDialogs _dialogs;
    private readonly RecentFilesStore _recent;

    /// <summary>Creates the file commands.</summary>
    /// <param name="workspace">The open images.</param>
    /// <param name="palettes">The palettes of the open images.</param>
    /// <param name="views">The record of how each image file was last shown.</param>
    /// <param name="dialogs">The dialogs to ask questions with.</param>
    /// <param name="recent">The list of recent image files.</param>
    public DocumentFiles(
        DocumentWorkspace workspace,
        DocumentPalettes palettes,
        DocumentViews views,
        IEditorDialogs dialogs,
        RecentFilesStore recent)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(palettes);
        ArgumentNullException.ThrowIfNull(views);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(recent);
        _workspace = workspace;
        _palettes = palettes;
        _views = views;
        _dialogs = dialogs;
        _recent = recent;
    }

    /// <summary>Raised when the list of recent image files changes.</summary>
    public event EventHandler? RecentChanged;

    public IReadOnlyList<string> Recent => _recent.Files;

    /// <summary>Asks for an image file and opens it.</summary>
    public void Open()
    {
        if (_dialogs.ChooseImageToOpen() is { } path)
        {
            Open(path);
        }
    }

    /// <summary>Opens an image file, or shows its tab if it is already open.</summary>
    /// <param name="path">The image file.</param>
    public void Open(string path) => _dialogs.Try(() =>
    {
        bool wasOpen = _workspace.Find(path) is not null;
        bool loaded = Show(path);
        AddRecent(path);
        if (loaded)
        {
            _views.Restore(_workspace.Active);
            _palettes.ChooseForOpened(path, reloaded: wasOpen);
        }
    });

    /// <summary>Saves an image to its file, asking for one if it has none.</summary>
    /// <param name="session">The image to save.</param>
    /// <returns>true if the image was saved; otherwise, false.</returns>
    public bool Save(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return session.Document.FilePath is { } path ? SaveTo(session, path) : SaveAs(session);
    }

    /// <summary>Asks where to save an image, and saves it there.</summary>
    /// <param name="session">The image to save. Its tab is shown while asking.</param>
    /// <returns>true if the image was saved; otherwise, false.</returns>
    public bool SaveAs(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        DocumentSession original = _workspace.Active;
        Show(session);
        string suggestedName = session.Document.FilePath is null ? "sprite.png" : session.Name;
        bool saved = _dialogs.ChooseImageToSave(suggestedName) is { } path && SaveTo(session, path);
        Show(original);
        return saved;
    }

    /// <summary>Saves every image that has unsaved changes, stopping if one is not saved.</summary>
    public void SaveAll()
    {
        _workspace.Active.Canvas.FinishText();

        // All stops at the first image that is not saved.
        _ = _workspace.GetSessions().Where(session => session.Document.IsDirty).All(Save);
    }

    /// <summary>Closes an image, asking first if it has unsaved changes.</summary>
    /// <param name="session">The image to close. If the user cancels, it is left showing.</param>
    public void Close(DocumentSession session)
    {
        DocumentSession original = _workspace.Active;
        if (ConfirmDiscard(session))
        {
            _views.Remember(session);
            _workspace.Close(session);
            Show(original);
        }
    }

    /// <summary>Asks about each image that has unsaved changes, before the program closes.</summary>
    /// <returns>true if nothing stands in the way of closing; otherwise, false.</returns>
    public bool ConfirmDiscardAll() => _workspace.GetSessions().All(ConfirmDiscard);

    /// <summary>Empties the list of recent image files, and forgets how every image file was shown.</summary>
    public void ClearRecent()
    {
        _recent.Clear();
        _views.Clear();
        UpdateRecent();
    }

    private bool ConfirmDiscard(DocumentSession session)
    {
        session.Canvas.FinishText();
        if (!session.Document.IsDirty)
        {
            return true;
        }

        Show(session);
        return _dialogs.AskToSaveChanges() switch
        {
            UnsavedChangesAnswer.Save => Save(session),
            UnsavedChangesAnswer.Discard => true,
            _ => false
        };
    }

    // Showing an image again would needlessly take the keyboard focus.
    private void Show(DocumentSession session)
    {
        if (!ReferenceEquals(session, _workspace.Active))
        {
            _workspace.Activate(session);
        }
    }

    // A file is only ever open in one tab, so that there is only one set of edits to it.
    // Returns whether the file was read, rather than its open tab just being shown.
    private bool Show(string path)
    {
        if (_workspace.Find(path) is not { } open)
        {
            _workspace.Add(LoadDocument(path));
            return true;
        }

        _workspace.Activate(open);
        if (!open.Document.IsDirty || !_dialogs.ConfirmReload())
        {
            return false;
        }

        _views.Remember(open);

        // Load before closing anything, so that the edits survive if the file cannot be read.
        _workspace.Replace(open, LoadDocument(path));
        return true;
    }

    private static ImageDocument LoadDocument(string path)
    {
        ImageDocument document = ImageDocument.FromBuffer(ImageFileService.Load(path));
        document.MarkSaved(path);
        return document;
    }

    private bool SaveTo(DocumentSession session, string path) => _dialogs.Try(() =>
    {
        if (_workspace.Find(path) is { } open && !ReferenceEquals(open, session))
        {
            throw new InvalidOperationException(
                $"{Path.GetFileName(path)} is open in another tab. Close that tab first, or use a different name.");
        }

        session.Canvas.FinishText();
        ImageFileService.Save(path, session.Document.Pixels);
        session.Document.MarkSaved(path);
        AddRecent(path);
        _palettes.RememberSaved(session);
        _views.Remember(session);
    });

    private void AddRecent(string path)
    {
        _recent.Add(path);
        UpdateRecent();
    }

    // Only sprites in the recent list are remembered, so clearing that list clears their palettes too.
    private void UpdateRecent()
    {
        _palettes.KeepOnly(_recent.Files);
        RecentChanged?.Invoke(this, EventArgs.Empty);
    }
}
