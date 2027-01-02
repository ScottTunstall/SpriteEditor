using SpriteEditor.Core.Selection;
using SpriteEditor.Controls;

namespace SpriteEditor;

public sealed partial class MainForm
{
    private ToolStripMenuItem? _undoItem;
    private ToolStripMenuItem _redoItem = null!;
    private ToolStripItem? _undoButton;
    private ToolStripItem? _redoButton;
    private ToolStripMenuItem[] _selectionItems = [];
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
        menu.MouseDown += (_, _) => ActiveCanvas.FinishText();
        var file = new ToolStripMenuItem("&File");
        var edit = new ToolStripMenuItem("&Edit");
        var view = new ToolStripMenuItem("&View");
        var image = new ToolStripMenuItem("&Image");
        menu.Items.AddRange(file, edit, view, image);

        _recentFilesItem = MenuItem("Open &Recent", Keys.None, null);
        _saveAllItem = MenuItem("Save A&ll", Keys.Control | Keys.Alt | Keys.S, (_, _) => Files.SaveAll(), AppIcons.SaveAll);
        file.DropDownItems.AddRange(
            MenuItem("&New", Keys.Control | Keys.N, (_, _) => NewImage(), AppIcons.NewImage),
            MenuItem("&Open...", Keys.Control | Keys.O, (_, _) => Files.Open(), AppIcons.OpenImage),
            _recentFilesItem,
            new ToolStripSeparator(),
            MenuItem("&Save", Keys.Control | Keys.S, (_, _) => Files.Save(Workspace.Active), AppIcons.SaveImage),
            MenuItem("Save &As...", Keys.Control | Keys.Shift | Keys.S, (_, _) => Files.SaveAs(Workspace.Active), AppIcons.SaveImage),
            _saveAllItem,
            new ToolStripSeparator(),
            MenuItem("&Print...", Keys.Control | Keys.P, (_, _) => PrintCurrent()),
            new ToolStripSeparator(),
            MenuItem("Se&ttings...", Keys.None, (_, _) => Palettes.EditSettings()),
            new ToolStripSeparator(),
            MenuItem("&Close", Keys.Control | Keys.W, (_, _) => Files.Close(Workspace.Active), AppIcons.Document),
            MenuItem("E&xit", Keys.Alt | Keys.F4, (_, _) => Close())
        );

        _undoItem = MenuItem("&Undo", Keys.Control | Keys.Z, (_, _) => RunUiAction(ActiveCanvas.Document.Undo), AppIcons.Undo);
        _redoItem = MenuItem("&Redo", Keys.Control | Keys.Y, (_, _) => RunUiAction(ActiveCanvas.Document.Redo), AppIcons.Redo);
        ToolStripMenuItem copyShape = MenuItem("Copy Selection Shape", Keys.Control | Keys.Alt | Keys.Shift | Keys.C, (_, _) => CopySelectionShape());
        ToolStripMenuItem erase = MenuItem("&Erase Selection", Keys.Delete, (_, _) => EraseSelected());
        ToolStripMenuItem fill = CreateBackspaceMenuItem();
        ToolStripMenuItem deselect = MenuItem("&Deselect", Keys.Control | Keys.D, (_, _) => RunUiAction(ActiveEditor.Deselect));
        ToolStripMenuItem zoomToSelection = MenuItem("Zoom to S&election", Keys.Control | Keys.Shift | Keys.B, (_, _) => ActiveCanvas.ZoomToSelection());
        ToolStripMenuItem crop = MenuItem("Crop to &Selection", Keys.Control | Keys.Shift | Keys.X, (_, _) => RunUiAction(ActiveEditor.CropToSelection));
        _selectionItems = [copyShape, erase, fill, deselect, zoomToSelection, crop];
        edit.DropDownItems.AddRange(
            _undoItem,
            _redoItem,
            new ToolStripSeparator(),
            MenuItem("Cu&t", Keys.Control | Keys.X, (_, _) => Cut(), AppIcons.Cut),
            MenuItem("&Copy", Keys.Control | Keys.C, (_, _) => Copy(), AppIcons.Copy),
            MenuItem("&Paste", Keys.Control | Keys.V, (_, _) => Paste(), AppIcons.Paste),
            MenuItem("Paste into New &Image", Keys.Control | Keys.Alt | Keys.V, (_, _) => PasteIntoNewImage()),
            new ToolStripSeparator(),
            copyShape,
            BuildPasteSelectionMenu(),
            new ToolStripSeparator(),
            erase,
            fill,
            MenuItem("&Invert Selection", Keys.Control | Keys.I, (_, _) => RunUiAction(ActiveEditor.InvertSelection)),
            MenuItem("Select &All", Keys.Control | Keys.A, (_, _) => RunUiAction(ActiveEditor.SelectAll)),
            deselect
        );

        _pixelGridItem = MenuItem("Pixel &Grid", Keys.None, (_, _) =>
        {
            ActiveCanvas.PixelGridVisible = !ActiveCanvas.PixelGridVisible;
            _pixelGridItem.Checked = ActiveCanvas.PixelGridVisible;
        });
        _rulersItem = MenuItem("Pixel &Rulers (8 px)", Keys.None, (_, _) =>
        {
            ActiveCanvas.RulersVisible = !ActiveCanvas.RulersVisible;
            _rulersItem.Checked = ActiveCanvas.RulersVisible;
        });
        view.DropDownItems.AddRange(
            MenuItem("Zoom &In", Keys.Control | Keys.Oemplus, (_, _) => ActiveCanvas.ZoomIn()),
            MenuItem("Zoom &Out", Keys.Control | Keys.OemMinus, (_, _) => ActiveCanvas.ZoomOut()),
            MenuItem("Zoom to &Window", Keys.Control | Keys.B, (_, _) => ActiveCanvas.FitToWindow()),
            zoomToSelection,
            MenuItem("Actual &Size", Keys.Control | Keys.D0, (_, _) => ActiveCanvas.ActualSize()),
            new ToolStripSeparator(),
            _pixelGridItem,
            _rulersItem,
            new ToolStripSeparator(),
            BuildPreviewMenu(),
            new ToolStripSeparator(),
            MenuItem("&Palette Window", Keys.F4, (_, _) => TogglePaletteWindow()),
            MenuItem("&Tools Window", Keys.F5, (_, _) => ToggleToolsWindow())
        );
        _pixelGridItem.Checked = ActiveCanvas.PixelGridVisible;
        _rulersItem.Checked = ActiveCanvas.RulersVisible;

        image.DropDownItems.AddRange(
            crop,
            MenuItem("&Resize...", Keys.Control | Keys.R, (_, _) => ShowResizeDialog()),
            MenuItem("Canvas &Size...", Keys.Control | Keys.Shift | Keys.R, (_, _) => ShowCanvasSizeDialog()),
            new ToolStripSeparator(),
            MenuItem("Flip &Horizontal", Keys.None, (_, _) => RunUiAction(ActiveEditor.FlipHorizontal)),
            MenuItem("Flip &Vertical", Keys.None, (_, _) => RunUiAction(ActiveEditor.FlipVertical)),
            MenuItem("Rotate 90° &Clockwise", Keys.Control | Keys.H, (_, _) => RunUiAction(ActiveEditor.Rotate90Clockwise)),
            MenuItem("Rotate 90° Counter-Clock&wise", Keys.Control | Keys.G, (_, _) => RunUiAction(ActiveEditor.Rotate90CounterClockwise)),
            MenuItem("Rotate 180°", Keys.None, (_, _) => RunUiAction(ActiveEditor.Rotate180))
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
            (_, _) => FillSelected());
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
        RefreshRecentMenu(_recentFilesItem.DropDownItems, Files.Recent, Files.Open, Files.ClearRecent);

    private void RefreshRecentPalettes() => RefreshRecentMenu(
        _palette.RecentMenu.Items,
        Palettes.Recent,
        Palettes.Load,
        Palettes.ClearRecent);

    private void RefreshRecentMenu(
        ToolStripItemCollection items,
        IReadOnlyList<string> paths,
        Action<string> open,
        Action clear)
    {
        ToolStripItem[] previous = items.Cast<ToolStripItem>().ToArray();
        items.Clear();
        DisposeMenuItems(previous);
        if (paths.Count == 0)
        {
            items.Add(new ToolStripMenuItem("(empty)") { Enabled = false });
        }
        else
        {
            foreach (string path in paths)
            {
                var item = new ToolStripMenuItem(Path.GetFileName(path)) { Tag = path };
                item.Click += (_, _) => open(path);
                items.Add(item);
            }
        }

        items.Add(new ToolStripSeparator());
        var clearItem = new ToolStripMenuItem("Clear Recent") { Enabled = paths.Count > 0 };
        clearItem.Click += (_, _) => clear();
        items.Add(clearItem);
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
            _undoButton.Enabled = ActiveCanvas.Document.CanUndo;
            _redoButton.Enabled = ActiveCanvas.Document.CanRedo;
        }
    }

    private void UpdateMenuState()
    {
        if (_undoItem is null)
        {
            return;
        }

        _undoItem.Enabled = ActiveCanvas.Document.CanUndo;
        _redoItem.Enabled = ActiveCanvas.Document.CanRedo;
        UpdateToolBarState();
        Array.ForEach(_selectionItems, item => item.Enabled = ActiveCanvas.Document.Selection is not null);
        _saveAllItem.Enabled = Workspace.GetSessions().Any(session => session.Document.IsDirty);
        _pixelGridItem.Checked = ActiveCanvas.PixelGridVisible;
        _rulersItem.Checked = ActiveCanvas.RulersVisible;
    }
}
