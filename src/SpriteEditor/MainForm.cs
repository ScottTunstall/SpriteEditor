using SpriteEditor.Core.Applications;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Controls;
using SpriteEditor.Dialogs;
using SpriteEditor.Documents;
using SpriteEditor.Infrastructure;

namespace SpriteEditor;

/// <summary>The main window: its layout, menus, and shortcuts, and the wiring between its parts.</summary>
public sealed partial class MainForm : Form
{
    private static readonly Dictionary<Keys, int> TabShortcutOffsets = new()
    {
        [Keys.Control | Keys.Tab] = 1,
        [Keys.Control | Keys.PageDown] = 1,
        [Keys.Control | Keys.Shift | Keys.Tab] = -1,
        [Keys.Control | Keys.PageUp] = -1
    };

    private readonly IEditorDialogs _dialogs;
    private readonly DocumentTabControl _documentTabs;
    private readonly SplitView _split;
    private readonly PreviewPane _preview;
    private readonly ImageList _icons;
    private readonly ToolStrip _toolBar;
    private readonly PalettePanel _palette;
    private readonly PaletteWindow _paletteWindow;
    private readonly ToolOptionsBar _optionsBar;
    private readonly ToolsWindow _toolsWindow;
    private readonly EditorStatusBar _statusBar;
    private CanvasControl? _followedCanvas;
    private EditorTool _selectedTool = EditorTool.Paintbrush;
    private char _lastShortcut;
    private DateTime _lastShortcutTime;
    private bool _splitPositioned;

    /// <summary>Creates the main editor window for an image and its editing commands.</summary>
    /// <param name="document">The image shown when the window opens.</param>
    /// <param name="editorFactory">The factory used to create editing commands for each document.</param>
    /// <param name="dialogs">The dialogs to ask questions with, or null for the usual Windows ones.</param>
    /// <param name="settingsFolder">The folder for recent files and palettes, or null for the user's own.</param>
    public MainForm(
        ImageDocument document,
        IDocumentEditorFactory editorFactory,
        IEditorDialogs? dialogs = null,
        string? settingsFolder = null)
    {
        _dialogs = dialogs ?? new EditorDialogs(this);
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
        var canvasHost = new Panel { Dock = DockStyle.Fill };
        _preview = new PreviewPane(_dialogs) { Dock = DockStyle.Fill };
        _split = new SplitView { Dock = DockStyle.Fill, Panel2Collapsed = true };
        _split.Panel1.Controls.Add(canvasHost);
        _split.Panel2.Controls.Add(_preview);
        _toolBar = new ToolStrip
        {
            Dock = DockStyle.Top,
            GripStyle = ToolStripGripStyle.Hidden,
            ImageList = _icons,
            Padding = new Padding(2)
        };
        _palette = new PalettePanel(DocumentPalettes.Default);
        _statusBar = new EditorStatusBar { Dock = DockStyle.Bottom };
        _toolsWindow = new ToolsWindow { Owner = this };
        _paletteWindow = new PaletteWindow(_palette) { Owner = this };

        Controls.Add(_split);
        Controls.Add(_statusBar);
        Controls.Add(_optionsBar);
        Controls.Add(_toolBar);

        Workspace = new DocumentWorkspace(
            document,
            _palette.Palette,
            editorFactory,
            _documentTabs,
            canvasHost);
        string folder = settingsFolder ?? SettingsFile.DefaultFolder;
        var preferences = new PreferencesStore(Path.Combine(folder, "preferences.json"));
        Palettes = new DocumentPalettes(
            Workspace,
            _dialogs,
            new SpritePaletteStore(Path.Combine(folder, "sprite-palettes.json")),
            new RecentFilesStore(Path.Combine(folder, "recent-palettes.json")),
            preferences);
        Views = new DocumentViews(
            _dialogs,
            new SpriteViewStore(Path.Combine(folder, "sprite-views.json")),
            preferences);
        Files = new DocumentFiles(
            Workspace,
            Palettes,
            Views,
            _dialogs,
            new RecentFilesStore(Path.Combine(folder, "recent-files.json")));
        BuildMenus();
        BuildTabMenu();
        BuildToolBar();
        UpdateToolBarState();
        WireEvents();
        ShowActiveDocument();
        Shown += (_, _) =>
        {
            _toolsWindow.ShowTools();
            _paletteWindow.ShowPalette();
            ActiveCanvas.FitToWindow();
            FocusCanvas();
        };
    }

    /// <summary>The open images.</summary>
    public DocumentWorkspace Workspace { get; }

    /// <summary>The commands that open, save, and close images.</summary>
    public DocumentFiles Files { get; }

    /// <summary>The palettes of the open images.</summary>
    public DocumentPalettes Palettes { get; }

    /// <summary>The zoom and preview settings remembered for image files.</summary>
    public DocumentViews Views { get; }

    private CanvasControl ActiveCanvas => Workspace.Active.Canvas;

    private DocumentEditor ActiveEditor => Workspace.Active.Editor;

    private void WireEvents()
    {
        _statusBar.ZoomRequested += (_, args) => ActiveCanvas.SetZoom(args.Zoom);
        _statusBar.ZoomToggleRequested += (_, _) => ActiveCanvas.ToggleFitToWindow();
        _optionsBar.OptionsChanged += (_, _) =>
        {
            ActiveCanvas.RefreshText();
            ShowToolStatus();
        };
        _optionsBar.ChoiceCompleted += (_, _) => FocusCanvas();
        _preview.ChoiceCompleted += (_, _) => FocusCanvas();
        _optionsBar.FinishTextRequested += (_, _) =>
        {
            ActiveCanvas.FinishText();
            FocusCanvas();
        };

        // Commands act on the image, so typed text has to become part of it first.
        _toolBar.MouseDown += (_, _) => ActiveCanvas.FinishText();
        _documentTabs.MouseDown += (_, _) => ActiveCanvas.FinishText();
        _toolsWindow.ToolSelected += (_, _) =>
        {
            SelectTool(_toolsWindow.SelectedTool);
            FocusCanvas();
        };
        foreach (Form window in new Form[] { _toolsWindow, _paletteWindow })
        {
            window.KeyPreview = true;
            window.KeyDown += OnFloatingWindowKeyDown;
        }

        _palette.ColoursChanged += (_, _) =>
        {
            ActiveCanvas.SetColours(_palette.PrimaryColour, _palette.SecondaryColour);
            FocusCanvas();
        };
        _palette.ColourEditRequested += (_, args) =>
        {
            Palettes.EditColour(args.Index);
            FocusCanvas();
        };
        _palette.LoadPaletteRequested += (_, _) => Palettes.Load();
        _palette.SavePaletteRequested += (_, _) => Palettes.Save();
        _palette.CreatePaletteRequested += (_, _) => Palettes.CreateFromImage();
        Workspace.ActiveChanged += (_, _) => ShowActiveDocument();
        Workspace.ActiveDocumentChanged += (_, _) => UpdateDocumentChrome();
        Palettes.PaletteChanged += (_, _) => ShowPalette();
        Palettes.RecentChanged += (_, _) => RefreshRecentPalettes();
        Views.Restored += (_, _) => _preview.SetCanvas(ActiveCanvas, Workspace.Active.Preview);
        Files.RecentChanged += (_, _) => RefreshRecentFiles();
        _documentTabs.CloseRequested += OnDocumentTabCloseRequested;
        _documentTabs.MouseUp += OnDocumentTabsMouseUp;

        // Dragging the splitter takes keyboard focus; hand it back to the canvas.
        _split.MouseUp += (_, _) => ActiveCanvas.Focus();
    }

    private void ShowActiveDocument()
    {
        // Otherwise the tab menu could keep a closed image and its undo history in memory.
        _menuSession = null;
        FollowCanvas(ActiveCanvas);
        _preview.SetCanvas(ActiveCanvas, Workspace.Active.Preview);
        ShowPalette();
        _optionsBar.SetOptions(ActiveCanvas.Options);

        // The tool stays in hand from one image to the next. Its settings and colours belong to each image.
        SelectTool(_selectedTool);
        UpdateDocumentChrome();
        if (ActiveCanvas.IsHandleCreated)
        {
            ActiveCanvas.Focus();
        }
    }

    // Only the active canvas has anything to say to the rest of the window.
    private void FollowCanvas(CanvasControl canvas)
    {
        if (_followedCanvas is { } previous)
        {
            previous.CursorMoved -= OnCanvasCursorMoved;
            previous.ZoomChanged -= OnCanvasZoomChanged;
            previous.ToolStatusChanged -= OnCanvasToolStatusChanged;
            previous.ColoursChanged -= OnCanvasColoursChanged;
        }

        _followedCanvas = canvas;
        canvas.CursorMoved += OnCanvasCursorMoved;
        canvas.ZoomChanged += OnCanvasZoomChanged;
        canvas.ToolStatusChanged += OnCanvasToolStatusChanged;
        canvas.ColoursChanged += OnCanvasColoursChanged;
    }

    /// <summary>Updates the status bar when the active canvas cursor moves.</summary>
    /// <param name="sender">The canvas that raised the event.</param>
    /// <param name="e">The event data.</param>
    private void OnCanvasCursorMoved(object? sender, EventArgs e)
    {
        _statusBar.SetCursor(ActiveCanvas.CursorPosition);
        ShowToolStatus();
    }

    /// <summary>Updates the zoom display when the active canvas zoom changes.</summary>
    /// <param name="sender">The canvas that raised the event.</param>
    /// <param name="e">The event data.</param>
    private void OnCanvasZoomChanged(object? sender, EventArgs e) => _statusBar.SetZoom(ActiveCanvas.Zoom);

    /// <summary>Updates the tool help when the active canvas status changes.</summary>
    /// <param name="sender">The canvas that raised the event.</param>
    /// <param name="e">The event data.</param>
    private void OnCanvasToolStatusChanged(object? sender, EventArgs e) => ShowToolStatus();

    /// <summary>Updates the Palette window when a colour is picked from the image.</summary>
    /// <param name="sender">The canvas that raised the event.</param>
    /// <param name="e">The event data.</param>
    private void OnCanvasColoursChanged(object? sender, EventArgs e) =>
        _palette.SetColours(ActiveCanvas.PrimaryColour, ActiveCanvas.SecondaryColour);

    /// <summary>Lets Delete act on the image while the Tools or Palette window has the keyboard.</summary>
    /// <param name="sender">The floating window.</param>
    /// <param name="e">The key event data.</param>
    private void OnFloatingWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyData is Keys.Delete or Keys.Decimal)
        {
            e.Handled = EraseSelected();
        }
    }

    private void ShowToolStatus() => _statusBar.SetToolStatus(ActiveCanvas.GetStatusText());

    // Take the keyboard back from the floating windows, so that the arrow keys reach the canvas.
    private void FocusCanvas()
    {
        Activate();
        ActiveCanvas.Focus();
    }

    // Each image has its own palette and drawing colours. The Palette window shows those of the active image.
    private void ShowPalette()
    {
        CanvasControl canvas = ActiveCanvas;
        if (!ReferenceEquals(_palette.Palette, canvas.Palette))
        {
            _palette.SetPalette(canvas.Palette);
        }

        _palette.SetColours(canvas.PrimaryColour, canvas.SecondaryColour);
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

    /// <summary>Closes the document whose tab close button was clicked.</summary>
    /// <param name="sender">The tab control that raised the event.</param>
    /// <param name="e">The tab to close.</param>
    private void OnDocumentTabCloseRequested(object? sender, TabControlEventArgs e)
    {
        if (e.TabPage?.Tag is DocumentSession session)
        {
            Files.Close(session);
        }
    }

    private void SelectTool(EditorTool tool)
    {
        _selectedTool = tool;
        ActiveCanvas.SetTool(tool);
        _optionsBar.SetTool(tool);
        _toolsWindow.SelectTool(tool);
        _preview.SetTool(tool);
        ShowToolStatus();
    }

    private bool HandleToolShortcut(char shortcut)
    {
        List<ToolDefinition> group = ToolCatalogue.WithShortcut(shortcut).ToList();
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
        int current = group.FindIndex(definition => definition.Tool == ActiveCanvas.Tool);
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
        DocumentSession session = Workspace.Active;
        Text = $"SpriteEditor - {session.Name}{(session.Document.IsDirty ? " *" : string.Empty)}";
        _statusBar.SetImageSize(ActiveCanvas.Document.Pixels.Width, ActiveCanvas.Document.Pixels.Height);
        _statusBar.SetZoom(ActiveCanvas.Zoom);
        _statusBar.SetCursor(ActiveCanvas.CursorPosition);
        ShowToolStatus();
        UpdateMenuState();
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
            ActiveCanvas.FinishText();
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

        // With Num Lock on, the number pad's Del key sends this instead of Delete.
        return keyData == Keys.Decimal ? EraseSelected() : TryHandleToolShortcut(keyData);
    }

    // Erasing clears the selection, so without this check a second key press would erase the whole image.
    private bool EraseSelected()
    {
        if (ActiveCanvas.Document.Selection is null)
        {
            return false;
        }

        ActiveCanvas.FinishText();
        RunUiAction(ActiveEditor.EraseAndDeselect);
        return true;
    }

    // Does nothing without a selection, because that would fill the whole image.
    private void FillSelected()
    {
        if (ActiveCanvas.Document.Selection is not null)
        {
            RunUiAction(() => ActiveEditor.FillSelection(ActiveCanvas.PrimaryColour));
        }
    }

    private bool HandleEditShortcut(Keys keyData)
    {
        if (keyData == Keys.Back)
        {
            FillSelected();
            return true;
        }

        if (keyData == Keys.Enter)
        {
            RunUiAction(ActiveEditor.Deselect);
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
        if (!Files.ConfirmDiscardAll())
        {
            e.Cancel = true;
            return;
        }

        Views.Remember(Workspace.GetSessions());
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
}
