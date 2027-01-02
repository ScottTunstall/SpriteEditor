using SpriteEditor.Controls;
using SpriteEditor.Dialogs;
using SpriteEditor.Infrastructure;

namespace SpriteEditor.Documents;

/// <summary>Remembers the zoom and preview settings of each image file, unless the user has turned that off.</summary>
public sealed class DocumentViews
{
    private readonly IEditorDialogs _dialogs;
    private readonly SpriteViewStore _store;
    private readonly PreferencesStore _preferences;

    /// <summary>Creates the commands that remember and restore views.</summary>
    /// <param name="dialogs">The dialogs to report problems with.</param>
    /// <param name="store">The record of how each image file was last shown.</param>
    /// <param name="preferences">The user's choices, such as whether to remember anything.</param>
    public DocumentViews(IEditorDialogs dialogs, SpriteViewStore store, PreferencesStore preferences)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(preferences);
        _dialogs = dialogs;
        _store = store;
        _preferences = preferences;
    }

    /// <summary>Raised when an image gets back the view it was last shown with.</summary>
    public event EventHandler? Restored;

    /// <summary>Remembers how images are shown now. Images without a file are left out.</summary>
    /// <param name="sessions">The images.</param>
    public void Remember(params IEnumerable<DocumentSession> sessions)
    {
        if (_preferences.RememberViews)
        {
            SpriteView[] views = sessions.Select(Describe).OfType<SpriteView>().ToArray();
            _dialogs.Try(() => _store.Set(views));
        }
    }

    /// <summary>Shows an image, which has just been opened, as it was last shown.</summary>
    /// <param name="session">The image.</param>
    public void Restore(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (_preferences.RememberViews && Find(session) is { } view)
        {
            Apply(view, session);
            Restored?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Forgets how every image file was shown.</summary>
    public void Clear() => _dialogs.Try(_store.Clear);

    private SpriteView? Find(DocumentSession session) =>
        session.Document.FilePath is { } path ? _store.Find(path) : null;

    private static SpriteView? Describe(DocumentSession session)
    {
        PreviewState preview = session.Preview;
        return session.Document.FilePath is { } path
            ? new SpriteView(
                Path.GetFullPath(path),
                session.Canvas.Zoom,
                session.Canvas.IsFitToWindow,
                preview.Zoom,
                preview.FitActive,
                preview.ShowTransparency,
                preview.Background.ToArgb())
            : null;
    }

    private static void Apply(SpriteView view, DocumentSession session)
    {
        if (view.FitToWindow)
        {
            // The window may have another size now, so the old zoom means nothing.
            session.Canvas.FitToWindow();
        }
        else
        {
            session.Canvas.SetZoom(view.Zoom);
        }

        PreviewState preview = session.Preview;
        preview.Zoom = CanvasControl.ClampZoom(view.PreviewZoom);
        preview.FitActive = view.PreviewFitToWindow;
        preview.ShowTransparency = view.ShowTransparency;
        preview.Background = Color.FromArgb(255, Color.FromArgb(view.Background));
    }
}
