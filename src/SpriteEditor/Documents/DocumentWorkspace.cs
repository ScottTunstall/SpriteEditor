using SpriteEditor.Controls;
using SpriteEditor.Core.Applications;
using SpriteEditor.Core.History;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;

namespace SpriteEditor.Documents;

/// <summary>The open images. There is always at least one, and exactly one of them is active.</summary>
public sealed class DocumentWorkspace
{
    private const int DefaultImageSize = 32;
    private readonly DocumentTabControl _tabs;
    private readonly Control _canvasHost;
    private readonly IDocumentEditorFactory _editorFactory;
    private bool _changingTabs;
    private int _nextDocumentId;

    /// <summary>Creates the workspace with its first image.</summary>
    /// <param name="document">The first image.</param>
    /// <param name="palette">The palette for the first image.</param>
    /// <param name="editorFactory">The factory used to create editing commands for each image.</param>
    /// <param name="tabs">The tab strip.</param>
    /// <param name="canvasHost">The control that holds the canvases.</param>
    public DocumentWorkspace(
        ImageDocument document,
        ColourPalette palette,
        IDocumentEditorFactory editorFactory,
        DocumentTabControl tabs,
        Control canvasHost)
    {
        ArgumentNullException.ThrowIfNull(editorFactory);
        ArgumentNullException.ThrowIfNull(tabs);
        ArgumentNullException.ThrowIfNull(canvasHost);
        _editorFactory = editorFactory;
        _tabs = tabs;
        _canvasHost = canvasHost;
        Active = CreateSession(document, palette, new ToolOptions(), null);
        Activate(Active);
        _tabs.SelectedIndexChanged += OnTabSelected;
    }

    /// <summary>Raised after another image becomes the active one.</summary>
    public event EventHandler? ActiveChanged;

    /// <summary>Raised when the pixels, selection, saved state, or file of the active image changes.</summary>
    public event EventHandler? ActiveDocumentChanged;

    /// <summary>Raised when undo or redo in the active image has to change its palette too.</summary>
    public event EventHandler<PaletteSwapEventArgs>? ActivePaletteSwapReplayed;

    /// <summary>The image that commands act on.</summary>
    public DocumentSession Active { get; private set; }

    /// <summary>
    /// Opens an image in a new tab and makes it active. It starts with the palette and colours in use, and with the usual
    /// tool settings.
    /// </summary>
    /// <param name="document">The image.</param>
    /// <returns>The open image.</returns>
    public DocumentSession Add(ImageDocument document) =>
        Add(document, new ToolOptions(), null);

    /// <summary>Shows another version of an open image in its place, and keeps its tool settings.</summary>
    /// <param name="session">The image to close, without asking about unsaved changes.</param>
    /// <param name="document">The image to show instead.</param>
    public void Replace(DocumentSession session, ImageDocument document)
    {
        ArgumentNullException.ThrowIfNull(session);
        Add(document, session.Canvas.Options, IndexOf(session));
        Close(session);
    }

    private DocumentSession Add(ImageDocument document, ToolOptions options, int? index)
    {
        CanvasControl previous = Active.Canvas;
        DocumentSession session = CreateSession(document, previous.Palette, options, index);
        session.Canvas.SetColours(previous.PrimaryColour, previous.SecondaryColour);

        // The palette is the same one, so remember the same palette file for it.
        session.LoadedPalettePath = Active.LoadedPalettePath;
        session.Palette = Active.LoadedPalettePath is { } path ? new SpritePalette(path) : null;
        Activate(session);
        if (_canvasHost.IsHandleCreated)
        {
            session.Canvas.FitToWindow();
        }

        return session;
    }

    /// <summary>Makes an open image the active one.</summary>
    /// <param name="session">The image to show. Nothing happens if it has been closed.</param>
    public void Activate(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!GetSessions().Contains(session))
        {
            return;
        }

        Active.Canvas.FinishText();
        Active = session;
        SelectActiveTab();
        ShowActiveCanvas();
        ActiveChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Closes an image without asking about unsaved changes. Closing the last one leaves a blank image.</summary>
    /// <param name="session">The image to close.</param>
    public void Close(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        int index = IndexOf(session);
        Detach(session);
        ChangeTabs(() => _tabs.TabPages.Remove(session.Page));
        if (ReferenceEquals(session, Active))
        {
            ActivateNeighbour(index);
        }
        else
        {
            // Removing a tab can make Windows select another one.
            Activate(Active);
        }

        session.Page.Dispose();
        session.Canvas.Dispose();
    }

    /// <summary>Lists the open images.</summary>
    /// <returns>The images in tab order, which stays the same if some are then opened or closed.</returns>
    public IReadOnlyList<DocumentSession> GetSessions() =>
        _tabs.TabPages.Cast<TabPage>().Select(page => page.Tag).OfType<DocumentSession>().ToList();

    /// <summary>Finds the open image that belongs to a file.</summary>
    /// <param name="path">The path of the file.</param>
    /// <returns>The image, or null if the file is not open.</returns>
    public DocumentSession? Find(string path) =>
        GetSessions().FirstOrDefault(session => session.Document.IsStoredAt(path));

    /// <summary>Gets the position of an image's tab.</summary>
    /// <param name="session">The image to find.</param>
    /// <returns>The position, or -1 if the image has been closed.</returns>
    public int IndexOf(DocumentSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return _tabs.TabPages.IndexOf(session.Page);
    }

    private DocumentSession CreateSession(ImageDocument document, ColourPalette palette, ToolOptions options, int? index)
    {
        ArgumentNullException.ThrowIfNull(document);
        DocumentEditor editor = _editorFactory.Create(document) ??
            throw new InvalidOperationException("The editor factory returned no commands.");
        var page = new TabPage { Name = $"document-{++_nextDocumentId}", ImageKey = AppIcons.Document };
        var canvas = new CanvasControl(document, editor, options, palette) { Dock = DockStyle.Fill };
        var session = new DocumentSession(page, canvas, editor);
        page.Tag = session;
        _canvasHost.Controls.Add(canvas);
        ChangeTabs(() => InsertPage(page, index));
        Attach(session);
        UpdateTab(session);
        return session;
    }

    private void InsertPage(TabPage page, int? index)
    {
        // Insert does nothing before the window exists, so only use it when a position is asked for.
        if (index is { } position)
        {
            _tabs.TabPages.Insert(position, page);
        }
        else
        {
            _tabs.TabPages.Add(page);
        }
    }

    private void ActivateNeighbour(int closedIndex)
    {
        IReadOnlyList<DocumentSession> sessions = GetSessions();
        if (sessions.Count == 0)
        {
            Add(new ImageDocument(DefaultImageSize, DefaultImageSize, Rgba.White));
        }
        else
        {
            Activate(sessions[Math.Min(closedIndex, sessions.Count - 1)]);
        }
    }

    private void SelectActiveTab() => ChangeTabs(() => _tabs.SelectedTab = Active.Page);

    private void ShowActiveCanvas()
    {
        // Show the new canvas before hiding the old one so focus and painting never fall through to the host.
        Active.Canvas.Visible = true;
        Active.Canvas.BringToFront();
        foreach (Control other in _canvasHost.Controls)
        {
            other.Visible = ReferenceEquals(other, Active.Canvas);
        }
    }

    // Keeps the tab strip's own events from being mistaken for the user choosing a tab.
    private void ChangeTabs(Action change)
    {
        bool changing = _changingTabs;
        _changingTabs = true;
        try
        {
            change();
        }
        finally
        {
            _changingTabs = changing;
        }
    }

    /// <summary>Activates the image whose tab the user chose.</summary>
    /// <param name="sender">The tab control that raised the event.</param>
    /// <param name="e">The event data.</param>
    private void OnTabSelected(object? sender, EventArgs e)
    {
        if (!_changingTabs && _tabs.SelectedTab?.Tag is DocumentSession session)
        {
            Activate(session);
        }
    }

    private void Attach(DocumentSession session)
    {
        session.Document.Changed += OnDocumentEvent;
        session.Document.SelectionChanged += OnDocumentEvent;
        session.Document.DirtyChanged += OnDocumentEvent;
        session.Document.FilePathChanged += OnDocumentEvent;
        session.Document.PaletteSwapReplayed += OnPaletteSwapReplayed;
    }

    private void Detach(DocumentSession session)
    {
        session.Document.Changed -= OnDocumentEvent;
        session.Document.SelectionChanged -= OnDocumentEvent;
        session.Document.DirtyChanged -= OnDocumentEvent;
        session.Document.FilePathChanged -= OnDocumentEvent;
        session.Document.PaletteSwapReplayed -= OnPaletteSwapReplayed;
    }

    /// <summary>Passes on a change of palette. Only the active image can be undone or redone.</summary>
    /// <param name="sender">The image that raised the event.</param>
    /// <param name="e">The change to make.</param>
    private void OnPaletteSwapReplayed(object? sender, PaletteSwapEventArgs e) =>
        ActivePaletteSwapReplayed?.Invoke(this, e);

    /// <summary>Refreshes the tab of an image that changed.</summary>
    /// <param name="sender">The image that raised the event.</param>
    /// <param name="e">The event data.</param>
    private void OnDocumentEvent(object? sender, EventArgs e)
    {
        if (GetSessions().FirstOrDefault(session => ReferenceEquals(session.Document, sender)) is not { } changed)
        {
            return;
        }

        UpdateTab(changed);
        if (ReferenceEquals(changed, Active))
        {
            ActiveDocumentChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void UpdateTab(DocumentSession session)
    {
        bool dirty = session.Document.IsDirty;
        _tabs.SetTabLabel(
            session.Page,
            session.Name,
            dirty ? " *" : string.Empty,
            dirty ? AppIcons.DirtyDocument : AppIcons.Document);
        session.Page.ToolTipText = session.Document.FilePath ?? "Untitled";
    }
}
