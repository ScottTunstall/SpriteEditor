using SpriteEditor.Core.Selection;
using SpriteEditor.Controls;
using SpriteEditor.Infrastructure;

namespace SpriteEditor;

public sealed partial class MainForm
{
    private ToolStripMenuItem? _undoItem;
    private ToolStripMenuItem _redoItem = null!;
    private ToolStripItem? _undoButton;
    private ToolStripItem? _redoButton;
    private ToolStripMenuItem _cropItem = null!;
    private ToolStripMenuItem _pixelGridItem = null!;
    private ToolStripMenuItem _rulersItem = null!;
    private ToolStripMenuItem _splitItem = null!;
    private ToolStripMenuItem[] _previewZoomItems = [];
    private ToolStripMenuItem _recentFilesItem = null!;
    private ToolStripMenuItem _saveAllItem = null!;

    private void BuildMenus()
    {
        var menu = new MenuStrip { ImageList = _icons };
        MainMenuStrip = menu;
        menu.MouseDown += (_, _) => _canvas.FinishText();
        var file = new ToolStripMenuItem("&File");
        var edit = new ToolStripMenuItem("&Edit");
        var view = new ToolStripMenuItem("&View");
        var image = new ToolStripMenuItem("&Image");
        menu.Items.AddRange(file, edit, view, image);

        _recentFilesItem = MenuItem("Open &Recent", Keys.None, null);
        _saveAllItem = MenuItem("Save A&ll", Keys.Control | Keys.Alt | Keys.S, (_, _) => SaveAll(), AppIcons.SaveAll);
        file.DropDownItems.AddRange(
            MenuItem("&New", Keys.Control | Keys.N, (_, _) => NewImage(), AppIcons.NewImage),
            MenuItem("&Open...", Keys.Control | Keys.O, (_, _) => OpenImage(), AppIcons.OpenImage),
            _recentFilesItem,
            new ToolStripSeparator(),
            MenuItem("&Save", Keys.Control | Keys.S, (_, _) => SaveCurrent(), AppIcons.SaveImage),
            MenuItem("Save &As...", Keys.Control | Keys.Shift | Keys.S, (_, _) => SaveCurrentAs(), AppIcons.SaveImage),
            _saveAllItem,
            new ToolStripSeparator(),
            MenuItem("&Print...", Keys.Control | Keys.P, (_, _) => PrintCurrent()),
            MenuItem("&Close", Keys.Control | Keys.W, (_, _) => CloseImage(), AppIcons.Document),
            MenuItem("E&xit", Keys.Alt | Keys.F4, (_, _) => Close())
        );

        _undoItem = MenuItem("&Undo", Keys.Control | Keys.Z, (_, _) => RunUiAction(_canvas.Document.Undo), AppIcons.Undo);
        _redoItem = MenuItem("&Redo", Keys.Control | Keys.Y, (_, _) => RunUiAction(_canvas.Document.Redo), AppIcons.Redo);
        edit.DropDownItems.AddRange(
            _undoItem,
            _redoItem,
            new ToolStripSeparator(),
            MenuItem("Cu&t", Keys.Control | Keys.X, (_, _) => Cut(), AppIcons.Cut),
            MenuItem("&Copy", Keys.Control | Keys.C, (_, _) => Copy(), AppIcons.Copy),
            MenuItem("&Paste", Keys.Control | Keys.V, (_, _) => Paste(), AppIcons.Paste),
            MenuItem("Paste into New &Image", Keys.Control | Keys.Alt | Keys.V, (_, _) => PasteIntoNewImage()),
            new ToolStripSeparator(),
            MenuItem("Copy Selection Shape", Keys.Control | Keys.Alt | Keys.Shift | Keys.C, (_, _) => CopySelectionShape()),
            BuildPasteSelectionMenu(),
            new ToolStripSeparator(),
            MenuItem("&Erase Selection", Keys.Delete, (_, _) => RunUiAction(_editor.EraseSelection)),
            CreateBackspaceMenuItem(),
            MenuItem("&Invert Selection", Keys.Control | Keys.I, (_, _) => RunUiAction(_editor.InvertSelection)),
            MenuItem("Select &All", Keys.Control | Keys.A, (_, _) => RunUiAction(_editor.SelectAll)),
            MenuItem("&Deselect", Keys.Control | Keys.D, (_, _) => RunUiAction(_editor.Deselect))
        );

        _pixelGridItem = MenuItem("Pixel &Grid", Keys.None, (_, _) =>
        {
            _canvas.PixelGridVisible = !_canvas.PixelGridVisible;
            _pixelGridItem.Checked = _canvas.PixelGridVisible;
        });
        _rulersItem = MenuItem("Pixel &Rulers (8 px)", Keys.None, (_, _) =>
        {
            _canvas.RulersVisible = !_canvas.RulersVisible;
            _rulersItem.Checked = _canvas.RulersVisible;
        });
        view.DropDownItems.AddRange(
            MenuItem("Zoom &In", Keys.Control | Keys.Oemplus, (_, _) => _canvas.ZoomIn()),
            MenuItem("Zoom &Out", Keys.Control | Keys.OemMinus, (_, _) => _canvas.ZoomOut()),
            MenuItem("Zoom to &Window", Keys.Control | Keys.B, (_, _) => _canvas.FitToWindow()),
            MenuItem("Zoom to S&election", Keys.Control | Keys.Shift | Keys.B, (_, _) => _canvas.ZoomToSelection()),
            MenuItem("Actual &Size", Keys.Control | Keys.D0, (_, _) => _canvas.ActualSize()),
            new ToolStripSeparator(),
            _pixelGridItem,
            _rulersItem,
            new ToolStripSeparator(),
            BuildPreviewMenu(),
            new ToolStripSeparator(),
            MenuItem("&Palette Window", Keys.F4, (_, _) => TogglePaletteWindow()),
            MenuItem("&Tools Window", Keys.F5, (_, _) => ToggleToolsWindow())
        );
        _pixelGridItem.Checked = _canvas.PixelGridVisible;
        _rulersItem.Checked = _canvas.RulersVisible;

        _cropItem = MenuItem("Crop to &Selection", Keys.Control | Keys.Shift | Keys.X, (_, _) => RunUiAction(_editor.CropToSelection));
        image.DropDownItems.AddRange(
            _cropItem,
            MenuItem("&Resize...", Keys.Control | Keys.R, (_, _) => ShowResizeDialog()),
            MenuItem("Canvas &Size...", Keys.Control | Keys.Shift | Keys.R, (_, _) => ShowCanvasSizeDialog()),
            new ToolStripSeparator(),
            MenuItem("Flip &Horizontal", Keys.None, (_, _) => RunUiAction(_editor.FlipHorizontal)),
            MenuItem("Flip &Vertical", Keys.None, (_, _) => RunUiAction(_editor.FlipVertical)),
            MenuItem("Rotate 90° &Clockwise", Keys.Control | Keys.H, (_, _) => RunUiAction(_editor.Rotate90Clockwise)),
            MenuItem("Rotate 90° Counter-Clock&wise", Keys.Control | Keys.G, (_, _) => RunUiAction(_editor.Rotate90CounterClockwise)),
            MenuItem("Rotate 180°", Keys.None, (_, _) => RunUiAction(_editor.Rotate180))
        );

        Controls.Add(new MenuTabRow(
            menu,
            _documentTabs,
            WindowButton(_toolsWindow, "Tools", "Tools (F5)", ToggleToolsWindow, ResetToolsWindow),
            WindowButton(_paletteWindow, "Palette", "Palette (F4)", TogglePaletteWindow, ResetPaletteWindow)));
        RefreshRecentFiles();
        RefreshRecentPalettes();
        UpdateMenuState();
    }

    private static WindowToggleButton WindowButton(
        Form window,
        string iconName,
        string description,
        Action toggle,
        Action reset)
    {
        var button = new WindowToggleButton(window, iconName, description);
        button.ToggleRequested += (_, _) => toggle();
        button.ResetRequested += (_, _) => reset();
        return button;
    }

    private ToolStripMenuItem CreateBackspaceMenuItem()
    {
        ToolStripMenuItem item = MenuItem(
            "&Fill Selection",
            Keys.None,
            (_, _) => RunUiAction(() => _editor.FillSelection(_canvas.PrimaryColor)));
        item.ShortcutKeyDisplayString = "Backspace";
        return item;
    }

    private static ToolStripMenuItem MenuItem(string text, Keys shortcut, EventHandler? handler, string? imageKey = null)
    {
        var item = new ToolStripMenuItem(text) { ImageKey = imageKey };
        if (shortcut != Keys.None)
        {
            item.ShortcutKeys = shortcut;
        }

        if (handler is not null)
        {
            item.Click += handler;
        }

        return item;
    }

    private ToolStripMenuItem BuildPreviewMenu()
    {
        _splitItem = MenuItem("&Show", Keys.Control | Keys.OemPipe, (_, _) => ToggleSplit());
        _splitItem.ShortcutKeyDisplayString = "Ctrl+\\";
        _previewZoomItems =
        [
            MenuItem("&Fit to Window", Keys.None, (_, _) => _preview.FitToWindow()),
            MenuItem("Zoom &In", Keys.None, (_, _) => _preview.ZoomIn()),
            MenuItem("Zoom &Out", Keys.None, (_, _) => _preview.ZoomOut())
        ];
        var menu = new ToolStripMenuItem("Pre&view");
        menu.DropDownItems.AddRange(_splitItem, new ToolStripSeparator());
        menu.DropDownItems.AddRange(_previewZoomItems);
        UpdateSplitItems();
        return menu;
    }

    // The zoom items act on the right-hand pane, so they are only available while the view is split.
    private void UpdateSplitItems()
    {
        bool split = !_split.Panel2Collapsed;
        _splitItem.Checked = split;
        Array.ForEach(_previewZoomItems, item => item.Enabled = split);
    }

    private ToolStripMenuItem BuildPasteSelectionMenu()
    {
        var menu = new ToolStripMenuItem("&Paste Selection Shape");
        menu.DropDownItems.AddRange(
            SelectionPasteItem("Replace", SelectionCombineMode.Replace),
            SelectionPasteItem("Add", SelectionCombineMode.Add),
            SelectionPasteItem("Subtract", SelectionCombineMode.Subtract),
            SelectionPasteItem("Intersect", SelectionCombineMode.Intersect)
        );
        return menu;
    }

    private ToolStripMenuItem SelectionPasteItem(string text, SelectionCombineMode mode)
    {
        Keys shortcut = mode == SelectionCombineMode.Replace
            ? Keys.Control | Keys.Alt | Keys.Shift | Keys.V
            : Keys.None;
        var item = MenuItem(text, shortcut, (_, _) => PasteSelectionShape(mode));
        item.Tag = mode;
        return item;
    }

    private void RefreshRecentFiles() =>
        RefreshRecentMenu(_recentFilesItem.DropDownItems, _recentFiles, OpenRecentFile, UpdateRecentFiles);

    private void RefreshRecentPalettes() =>
        RefreshRecentMenu(_palette.RecentMenu.Items, _recentPalettes, OpenRecentPalette, RefreshRecentPalettes);

    private void RefreshRecentMenu(
        ToolStripItemCollection items,
        RecentFilesStore store,
        Action<string> open,
        Action refresh)
    {
        ToolStripItem[] previous = items.Cast<ToolStripItem>().ToArray();
        items.Clear();
        DisposeMenuItems(previous);
        if (store.Files.Count == 0)
        {
            items.Add(new ToolStripMenuItem("(empty)") { Enabled = false });
        }
        else
        {
            foreach (string path in store.Files)
            {
                var item = new ToolStripMenuItem(Path.GetFileName(path)) { Tag = path };
                item.Click += (_, _) => open(path);
                items.Add(item);
            }
        }

        items.Add(new ToolStripSeparator());
        var clear = new ToolStripMenuItem("Clear Recent") { Enabled = store.Files.Count > 0 };
        clear.Click += (_, _) =>
        {
            store.Clear();
            refresh();
        };
        items.Add(clear);
    }

    private void DisposeMenuItems(ToolStripItem[] items)
    {
        void DisposeAll() => Array.ForEach(items, item => item.Dispose());

        // One of these items may still be handling the click that led here, so let it finish first.
        if (IsHandleCreated)
        {
            BeginInvoke(DisposeAll);
        }
        else
        {
            DisposeAll();
        }
    }

    private void UpdateToolBarState()
    {
        // The toolbar is built after the menus, which already ask for a first update.
        if (_undoButton is not null && _redoButton is not null)
        {
            _undoButton.Enabled = _canvas.Document.CanUndo;
            _redoButton.Enabled = _canvas.Document.CanRedo;
        }
    }

    private void UpdateMenuState()
    {
        if (_undoItem is null)
        {
            return;
        }

        _undoItem.Enabled = _canvas.Document.CanUndo;
        _redoItem.Enabled = _canvas.Document.CanRedo;
        UpdateToolBarState();
        _cropItem.Enabled = _canvas.Document.Selection?.GetBounds() is { IsEmpty: false };
        _saveAllItem.Enabled = _documentTabs.TabPages.Cast<TabPage>().Any(page =>
            page.Tag is DocumentTab { Document.IsDirty: true });
        _pixelGridItem.Checked = _canvas.PixelGridVisible;
        _rulersItem.Checked = _canvas.RulersVisible;
    }
}
