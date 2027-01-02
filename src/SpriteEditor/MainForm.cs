using SpriteEditor.Core.Applications;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;
using SpriteEditor.Controls;
using SpriteEditor.Infrastructure;

namespace SpriteEditor;

/// <summary>The main window that coordinates documents, tools, and editor commands.</summary>
public sealed partial class MainForm : Form
{
    private static readonly Dictionary<Keys, int> TabShortcutOffsets = new()
    {
        [Keys.Control | Keys.Tab] = 1,
        [Keys.Control | Keys.PageDown] = 1,
        [Keys.Control | Keys.Shift | Keys.Tab] = -1,
        [Keys.Control | Keys.PageUp] = -1
    };

    private DocumentEditor _editor = null!;
    private readonly IDocumentEditorFactory _editorFactory;
    private CanvasControl _canvas = null!;
    private readonly DocumentTabControl _documentTabs;
    private readonly Panel _canvasHost;
    private readonly SplitView _split;
    private readonly PreviewPane _preview;
    private readonly ImageList _icons;
    private readonly ToolStrip _toolBar;
    private readonly PalettePanel _palette;
    private readonly PaletteWindow _paletteWindow;
    private readonly ToolOptionsBar _optionsBar;
    private readonly ToolsWindow _toolsWindow;
    private readonly EditorStatusBar _statusBar;
    private readonly RecentFilesStore _recentFiles;
    private readonly RecentFilesStore _recentPalettes;
    private EditorTool _selectedTool = EditorTool.Paintbrush;
    private char _lastShortcut;
    private DateTime _lastShortcutTime;
    private bool _suspendTabEvents;
    private bool _splitPositioned;
    private int _nextDocumentId;

    /// <summary>Creates the main editor window for an image and its editing commands.</summary>
    /// <param name="document">The image shown when the window opens.</param>
    /// <param name="editorFactory">The factory used to create editing commands for each document.</param>
    public MainForm(ImageDocument document, IDocumentEditorFactory editorFactory)
    {
        _editorFactory = editorFactory ?? throw new ArgumentNullException(nameof(editorFactory));
        _recentFiles = new RecentFilesStore();
        _recentPalettes = new RecentFilesStore(fileName: "recent-palettes.json");
        Text = "SpriteEditor";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1100, 760);
        MinimumSize = new Size(700, 500);

        _icons = new ImageList
        {
            ImageSize = new Size(16, 16),
            ColorDepth = ColorDepth.Depth32Bit
        };
        AppIcons.AddTo(_icons);
        _optionsBar = new ToolOptionsBar { Dock = DockStyle.Top };
        _documentTabs = new DocumentTabControl { ImageList = _icons };
        _canvasHost = new Panel { Dock = DockStyle.Fill };
        _preview = new PreviewPane { Dock = DockStyle.Fill };
        _split = new SplitView { Dock = DockStyle.Fill, Panel2Collapsed = true };
        _split.Panel1.Controls.Add(_canvasHost);
        _split.Panel2.Controls.Add(_preview);
        _toolBar = new ToolStrip
        {
            Dock = DockStyle.Top,
            GripStyle = ToolStripGripStyle.Hidden,
            ImageList = _icons,
            Padding = new Padding(2)
        };
        _palette = new PalettePanel(DefaultPalette);
        _statusBar = new EditorStatusBar { Dock = DockStyle.Bottom };
        _toolsWindow = new ToolsWindow { Owner = this };
        _paletteWindow = new PaletteWindow(_palette) { Owner = this };

        Controls.Add(_split);
        Controls.Add(_statusBar);
        Controls.Add(_optionsBar);
        Controls.Add(_toolBar);

        AddDocument(document);
        BuildMenus();
        BuildTabMenu();
        BuildToolBar();
        UpdateToolBarState();
        WireEvents();
        SelectTool(EditorTool.Paintbrush);
        RefreshRecentFiles();
        UpdateDocumentChrome();
        Shown += (_, _) =>
        {
            _toolsWindow.ShowTools();
            _paletteWindow.ShowPalette();
            _canvas.FitToWindow();
            FocusCanvas();
        };
    }

    private DocumentTab? ActiveTab => _documentTabs.SelectedTab?.Tag as DocumentTab;

    private void WireEvents()
    {
        _statusBar.ZoomRequested += (_, args) => _canvas.SetZoom(args.Zoom);
        _statusBar.ZoomToggleRequested += (_, _) => _canvas.ToggleFitToWindow();
        _optionsBar.OptionsChanged += (_, _) =>
        {
            _canvas.RefreshText();
            _statusBar.SetToolStatus(_canvas.GetStatusText());
        };
        _optionsBar.ChoiceCompleted += (_, _) => FocusCanvas();
        _optionsBar.FinishTextRequested += (_, _) =>
        {
            _canvas.FinishText();
            FocusCanvas();
        };

        // Commands act on the image, so typed text has to become part of it first.
        _toolBar.MouseDown += (_, _) => _canvas.FinishText();
        _documentTabs.MouseDown += (_, _) => _canvas.FinishText();
        _toolsWindow.ToolSelected += (_, _) =>
        {
            SelectTool(_toolsWindow.SelectedTool);
            FocusCanvas();
        };
        _palette.ColorsChanged += (_, _) =>
        {
            _canvas.SetColors(_palette.PrimaryColor, _palette.SecondaryColor);
            FocusCanvas();
        };
        _palette.LoadPaletteRequested += (_, _) => LoadPalette();
        _palette.SavePaletteRequested += (_, _) => SavePalette();
        _palette.CreatePaletteRequested += (_, _) => CreatePaletteFromImage();
        _documentTabs.SelectedIndexChanged += OnDocumentTabsSelected;
        _documentTabs.CloseRequested += OnDocumentTabCloseRequested;
        _documentTabs.MouseUp += OnDocumentTabsMouseUp;

        // Dragging the splitter takes keyboard focus; hand it back to the canvas.
        _split.MouseUp += (_, _) => _canvas.Focus();
    }

    private void WireCanvasEvents(CanvasControl canvas)
    {
        canvas.CursorMoved += (_, _) => OnCanvasCursorMoved(canvas);
        canvas.ZoomChanged += (_, _) => OnCanvasZoomChanged(canvas);
        canvas.ToolStatusChanged += (_, _) => OnCanvasToolStatusChanged(canvas);
        canvas.ColorsChanged += (_, _) => _palette.SetColors(canvas.PrimaryColor, canvas.SecondaryColor);
    }

    /// <summary>Updates the status bar when the active canvas cursor moves.</summary>
    /// <param name="canvas">The canvas that raised the event.</param>
    private void OnCanvasCursorMoved(CanvasControl canvas)
    {
        if (!ReferenceEquals(canvas, _canvas))
        {
            return;
        }

        _statusBar.SetCursor(canvas.CursorPosition);
        _statusBar.SetToolStatus(canvas.GetStatusText());
    }

    /// <summary>Updates the zoom display when the active canvas zoom changes.</summary>
    /// <param name="canvas">The canvas that raised the event.</param>
    private void OnCanvasZoomChanged(CanvasControl canvas)
    {
        if (ReferenceEquals(canvas, _canvas))
        {
            _statusBar.SetZoom(canvas.Zoom);
        }
    }

    /// <summary>Updates the tool help when the active canvas status changes.</summary>
    /// <param name="canvas">The canvas that raised the event.</param>
    private void OnCanvasToolStatusChanged(CanvasControl canvas)
    {
        if (ReferenceEquals(canvas, _canvas))
        {
            _statusBar.SetToolStatus(canvas.GetStatusText());
        }
    }

    // Take the keyboard back from the floating windows, so that the arrow keys reach the canvas.
    private void FocusCanvas()
    {
        Activate();
        _canvas.Focus();
    }

    private void ApplyPalette(ColorPalette palette)
    {
        _canvas.SetPalette(palette);
        ShowPalette(_canvas);
    }

    // Each image has its own palette and drawing colors. The Palette window shows those of the active image.
    private void ShowPalette(CanvasControl canvas)
    {
        if (!ReferenceEquals(_palette.Palette, canvas.Palette))
        {
            _palette.SetPalette(canvas.Palette);
        }

        _palette.SetColors(canvas.PrimaryColor, canvas.SecondaryColor);
    }

    private void AddDocument(ImageDocument document, int? index = null)
    {
        ArgumentNullException.ThrowIfNull(document);
        DocumentEditor editor = _editorFactory.Create(document) ??
            throw new InvalidOperationException("The editor factory returned no commands.");
        var page = new TabPage
        {
            Name = $"document-{++_nextDocumentId}",
            ImageKey = AppIcons.Document
        };
        var canvas = new CanvasControl(document, editor, _optionsBar.Options, _palette.Palette) { Dock = DockStyle.Fill };

        // A new image starts with the palette in use, so remember the same palette file for it.
        SpritePalette? palette = GetPaletteInUse();
        var tab = new DocumentTab(page, canvas, editor) { Palette = palette, LoadedPalettePath = palette?.Path };
        page.Tag = tab;
        _canvasHost.Controls.Add(canvas);
        InsertTabPage(page, index);
        WireCanvasEvents(canvas);
        AttachDocument(tab);
        canvas.SetColors(_palette.PrimaryColor, _palette.SecondaryColor);
        canvas.SetTool(_selectedTool);
        UpdateTab(tab);

        _suspendTabEvents = true;
        try
        {
            _documentTabs.SelectedTab = page;
        }
        finally
        {
            _suspendTabEvents = false;
        }

        ActivateTab(tab);
        if (IsHandleCreated)
        {
            canvas.FitToWindow();
        }

    }

    private void InsertTabPage(TabPage page, int? index)
    {
        // Insert does nothing before the window exists, so only use it when a position is asked for.
        if (index is { } position)
        {
            _documentTabs.TabPages.Insert(position, page);
        }
        else
        {
            _documentTabs.TabPages.Add(page);
        }
    }

    private void ActivateTab(DocumentTab tab)
    {
        _canvas?.FinishText();
        _canvas = tab.Canvas;
        _editor = tab.Editor;
        ShowCanvas(tab.Canvas);
        ShowPalette(tab.Canvas);
        SelectTool(_selectedTool);
        UpdateDocumentChrome();
        if (tab.Canvas.IsHandleCreated)
        {
            tab.Canvas.Focus();
        }
    }

    private void ShowCanvas(CanvasControl canvas)
    {
        // Show the new canvas before hiding the old one so focus and painting never fall through to the host.
        canvas.Visible = true;
        canvas.BringToFront();
        foreach (Control other in _canvasHost.Controls)
        {
            other.Visible = ReferenceEquals(other, canvas);
        }

        _preview.SetCanvas(canvas);
    }

    private void ToggleSplit()
    {
        _split.Panel2Collapsed = !_split.Panel2Collapsed;
        UpdateSplitItems();
        if (!_splitPositioned)
        {
            // Start with equal halves, then keep wherever the user drags the splitter.
            _split.SplitterDistance = (_split.Width - _split.SplitterWidth) / 2;
            _splitPositioned = true;
        }
    }

    private void SelectDocumentTab(DocumentTab tab)
    {
        if (!ReferenceEquals(ActiveTab, tab))
        {
            _suspendTabEvents = true;
            try
            {
                _documentTabs.SelectedTab = tab.Page;
            }
            finally
            {
                _suspendTabEvents = false;
            }
        }

        ActivateTab(tab);
    }

    /// <summary>Activates the document represented by the selected tab.</summary>
    /// <param name="sender">The tab control that raised the event.</param>
    /// <param name="e">The event data.</param>
    private void OnDocumentTabsSelected(object? sender, EventArgs e)
    {
        if (!_suspendTabEvents && ActiveTab is { } tab)
        {
            ActivateTab(tab);
        }
    }

    /// <summary>Closes the document whose tab close button was clicked.</summary>
    /// <param name="sender">The tab control that raised the event.</param>
    /// <param name="e">The tab to close.</param>
    private void OnDocumentTabCloseRequested(object? sender, TabControlEventArgs e)
    {
        if (e.TabPage?.Tag is DocumentTab tab)
        {
            CloseTab(tab);
        }
    }

    private void CloseTab(DocumentTab tab)
    {
        DocumentTab? original = ActiveTab;
        if (!ConfirmTabDiscardChanges(tab))
        {
            return;
        }

        CloseDocumentTab(tab);
        RestoreOriginalTab(original);
    }

    private void CloseDocumentTab(DocumentTab tab)
    {
        int index = _documentTabs.TabPages.IndexOf(tab.Page);
        DetachDocument(tab);

        // Otherwise the tab menu would keep the closed image and its undo history in memory.
        _menuTab = null;
        _suspendTabEvents = true;
        try
        {
            _documentTabs.TabPages.Remove(tab.Page);
            tab.Page.Dispose();
            tab.Canvas.Dispose();
            if (_documentTabs.TabPages.Count == 0)
            {
                _suspendTabEvents = false;
                AddDocument(new ImageDocument(32, 32, Rgba.White));
                return;
            }

            _documentTabs.SelectedIndex = Math.Min(index, _documentTabs.TabPages.Count - 1);
        }
        finally
        {
            _suspendTabEvents = false;
        }

        if (ActiveTab is { } active)
        {
            ActivateTab(active);
        }
    }

    private void AttachDocument(DocumentTab tab)
    {
        tab.Document.Changed += OnDocumentChanged;
        tab.Document.SelectionChanged += OnSelectionChanged;
        tab.Document.DirtyChanged += OnDirtyChanged;
        tab.Document.FilePathChanged += OnFilePathChanged;
    }

    private void DetachDocument(DocumentTab tab)
    {
        tab.Document.Changed -= OnDocumentChanged;
        tab.Document.SelectionChanged -= OnSelectionChanged;
        tab.Document.DirtyChanged -= OnDirtyChanged;
        tab.Document.FilePathChanged -= OnFilePathChanged;
    }

    private DocumentTab? FindTab(ImageDocument document)
    {
        foreach (TabPage page in _documentTabs.TabPages)
        {
            if (page.Tag is DocumentTab tab && ReferenceEquals(tab.Document, document))
            {
                return tab;
            }
        }

        return null;
    }

    private DocumentTab? FindTab(string path) =>
        GetDocumentTabs().Find(tab => tab.Document.IsStoredAt(path));

    private void UpdateTab(DocumentTab tab)
    {
        _documentTabs.SetTabLabel(tab.Page, GetTabName(tab), GetDirtySuffix(tab), GetTabImageKey(tab));
        tab.Page.ToolTipText = tab.Document.FilePath ?? "Untitled";
    }

    private static string GetTabName(DocumentTab tab) =>
        tab.Document.FilePath is { } path ? Path.GetFileName(path) : "Untitled";

    private static string GetDirtySuffix(DocumentTab tab) =>
        tab.Document.IsDirty ? " *" : string.Empty;

    private static string GetTabImageKey(DocumentTab tab) =>
        tab.Document.IsDirty ? AppIcons.DirtyDocument : AppIcons.Document;

    /// <summary>Refreshes window information after a document event.</summary>
    /// <param name="sender">The document that raised the event.</param>
    private void OnDocumentEvent(object? sender)
    {
        if (sender is not ImageDocument document || FindTab(document) is not { } tab)
        {
            return;
        }

        UpdateTab(tab);
        if (ReferenceEquals(tab, ActiveTab))
        {
            UpdateDocumentChrome();
        }
    }

    /// <summary>Handles a document pixel or history change.</summary>
    /// <param name="sender">The document that raised the event.</param>
    /// <param name="e">The event data.</param>
    private void OnDocumentChanged(object? sender, EventArgs e) => OnDocumentEvent(sender);

    /// <summary>Handles a document selection change.</summary>
    /// <param name="sender">The document that raised the event.</param>
    /// <param name="e">The event data.</param>
    private void OnSelectionChanged(object? sender, EventArgs e) => OnDocumentEvent(sender);

    /// <summary>Handles a document dirty-state change.</summary>
    /// <param name="sender">The document that raised the event.</param>
    /// <param name="e">The event data.</param>
    private void OnDirtyChanged(object? sender, EventArgs e) => OnDocumentEvent(sender);

    /// <summary>Handles a document file path change.</summary>
    /// <param name="sender">The document that raised the event.</param>
    /// <param name="e">The event data.</param>
    private void OnFilePathChanged(object? sender, EventArgs e) => OnDocumentEvent(sender);

    private void SelectTool(EditorTool tool)
    {
        _selectedTool = tool;
        _canvas.SetTool(tool);
        _optionsBar.SetTool(tool);
        _toolsWindow.SelectTool(tool);
        _preview.SetTool(tool);
        _statusBar.SetToolStatus(_canvas.GetStatusText());
    }

    private bool HandleToolShortcut(char shortcut)
    {
        List<ToolDefinition> group = ToolCatalog.WithShortcut(shortcut).ToList();
        if (group.Count == 0)
        {
            return false;
        }

        bool cycle = ShouldCycleShortcut(shortcut);
        int index = GetShortcutIndex(group, cycle);
        _lastShortcut = shortcut;
        _lastShortcutTime = DateTime.UtcNow;
        SelectTool(group[index].Tool);
        return true;
    }

    private bool ShouldCycleShortcut(char shortcut) =>
        char.ToUpperInvariant(_lastShortcut) == char.ToUpperInvariant(shortcut) &&
        DateTime.UtcNow - _lastShortcutTime < TimeSpan.FromSeconds(1);

    private int GetShortcutIndex(List<ToolDefinition> group, bool cycle)
    {
        int current = group.FindIndex(definition => definition.Tool == _canvas.Tool);
        if (!cycle || current < 0)
        {
            return 0;
        }

        return (current + 1) % group.Count;
    }

    private void ToggleToolsWindow() => ToggleWindow(_toolsWindow, _toolsWindow.ShowTools);

    private void TogglePaletteWindow() => ToggleWindow(_paletteWindow, _paletteWindow.ShowPalette);

    private void ToggleWindow(Form window, Action show)
    {
        if (window.Visible)
        {
            window.Hide();
        }
        else
        {
            show();
        }

        // Keep keyboard focus here so the same shortcut works again straight away.
        Activate();
    }

    private void ResetToolsWindow()
    {
        _toolsWindow.ResetPlacement();
        _toolsWindow.ShowTools();
        Activate();
    }

    private void ResetPaletteWindow()
    {
        _paletteWindow.ResetPlacement();
        _paletteWindow.ShowPalette();
        Activate();
    }

    private void UpdateDocumentChrome()
    {
        if (ActiveTab is not { } tab)
        {
            return;
        }

        UpdateTab(tab);
        string name = tab.Document.FilePath is { } path ? Path.GetFileName(path) : "Untitled";
        Text = $"SpriteEditor - {name}{(_canvas.Document.IsDirty ? " *" : string.Empty)}";
        _statusBar.SetImageSize(_canvas.Document.Pixels.Width, _canvas.Document.Pixels.Height);
        _statusBar.SetZoom(_canvas.Zoom);
        _statusBar.SetCursor(_canvas.CursorPosition);
        _statusBar.SetToolStatus(_canvas.GetStatusText());
        UpdateMenuState();
    }

    private static ColorPalette CreateDefaultPalette()
    {
        Rgba[] colors =
        [
            new(0, 0, 0, 255), new(255, 255, 255, 255), new(128, 128, 128, 255), new(192, 192, 192, 255),
            new(255, 0, 0, 255), new(255, 128, 0, 255), new(255, 255, 0, 255), new(0, 255, 0, 255),
            new(0, 255, 255, 255), new(0, 128, 255, 255), new(0, 0, 255, 255), new(128, 0, 255, 255),
            new(255, 0, 255, 255), new(128, 0, 0, 255), new(128, 64, 0, 255), new(0, 128, 64, 255)
        ];
        return new ColorPalette("Default", colors.Select((color, index) =>
            new PaletteEntry(color, $"Color {index + 1}")));
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        FinishTextBeforeCommand(keyData);
        if (HandleWindowShortcut(keyData))
        {
            return true;
        }

        if (IsTextInputControl())
        {
            return base.ProcessCmdKey(ref msg, keyData);
        }

        return HandleRemainingCommandKey(keyData) || base.ProcessCmdKey(ref msg, keyData);
    }

    // Control shortcuts act on the image, including when the focus is in the options bar.
    private void FinishTextBeforeCommand(Keys keyData)
    {
        if (keyData.HasFlag(Keys.Control) && !keyData.HasFlag(Keys.Alt))
        {
            _canvas.FinishText();
        }
    }

    private bool HandleWindowShortcut(Keys keyData)
    {
        if (GetWindowCommand(keyData) is not { } command)
        {
            return HandleTabShortcut(keyData);
        }

        command();
        return true;
    }

    private Action? GetWindowCommand(Keys keyData) => keyData switch
    {
        Keys.F5 => ToggleToolsWindow,
        Keys.F4 => TogglePaletteWindow,
        Keys.Control | Keys.Shift | Keys.F5 => ResetToolsWindow,
        Keys.Control | Keys.Shift | Keys.F4 => ResetPaletteWindow,
        _ => null
    };

    private bool HandleTabShortcut(Keys keyData)
    {
        if (!TabShortcutOffsets.TryGetValue(keyData, out int offset))
        {
            return false;
        }

        _documentTabs.SelectAdjacentTab(offset);
        return true;
    }

    private bool IsTextInputControl() =>
        ActiveControl is TextBoxBase or NumericUpDown or ComboBox;

    private bool HandleRemainingCommandKey(Keys keyData)
    {
        if (HandleEditShortcut(keyData))
        {
            return true;
        }

        return TryHandleToolShortcut(keyData);
    }

    private bool HandleEditShortcut(Keys keyData)
    {
        if (keyData == Keys.Back)
        {
            RunUiAction(() => _editor.FillSelection(_canvas.PrimaryColor));
            return true;
        }

        if (keyData == Keys.Enter)
        {
            RunUiAction(_editor.Deselect);
            return true;
        }

        return false;
    }

    private bool TryHandleToolShortcut(Keys keyData)
    {
        Keys code = keyData & Keys.KeyCode;
        Keys modifiers = keyData & (Keys.Control | Keys.Alt | Keys.Shift);
        if (modifiers != Keys.None)
        {
            return false;
        }

        if (code < Keys.A || code > Keys.Z)
        {
            return false;
        }

        return HandleToolShortcut((char)code);
    }

    /// <summary>Prompts the user before closing a window with unsaved changes.</summary>
    /// <param name="e">The form closing event data.</param>
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!ConfirmAllDiscardChanges())
        {
            e.Cancel = true;
            return;
        }

        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _toolsWindow.Dispose();
            _paletteWindow.Dispose();
            _tabMenu.Dispose();
        }

        base.Dispose(disposing);
        if (disposing)
        {
            // The controls disposed above draw from this list.
            _icons.Dispose();
        }
    }

    private sealed class DocumentTab(TabPage page, CanvasControl canvas, DocumentEditor editor)
    {
        public TabPage Page { get; } = page;
        public CanvasControl Canvas { get; } = canvas;
        public DocumentEditor Editor { get; } = editor;

        /// <summary>The palette file remembered for the image, whether or not it is in use.</summary>
        public SpritePalette? Palette { get; set; }

        /// <summary>The file that the palette in use came from, if any.</summary>
        public string? LoadedPalettePath { get; set; }
        public ImageDocument Document => Canvas.Document;
    }
}
