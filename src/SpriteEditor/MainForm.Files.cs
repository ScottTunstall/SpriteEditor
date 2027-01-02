using System.Drawing.Printing;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;
using SpriteEditor.Dialogs;
using SpriteEditor.Infrastructure;

namespace SpriteEditor;

public sealed partial class MainForm
{
    private void NewImage()
    {
        int defaultWidth = 32;
        int defaultHeight = 32;
        if (Clipboard.ContainsImage())
        {
            using var clipboardImage = Clipboard.GetImage();
            if (clipboardImage is not null)
            {
                defaultWidth = Math.Clamp(clipboardImage.Width, 1, 16384);
                defaultHeight = Math.Clamp(clipboardImage.Height, 1, 16384);
            }
        }

        using var dialog = new NewImageDialog(defaultWidth, defaultHeight);
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        AddDocument(new ImageDocument(dialog.ImageWidth, dialog.ImageHeight, dialog.Background));
    }

    private void OpenImage()
    {
        using var dialog = new OpenFileDialog();
        dialog.Title = "Open image";
        dialog.Filter = ImageFileService.OpenFilter;
        dialog.CheckFileExists = true;
        dialog.Multiselect = false;
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        OpenFile(dialog.FileName);
    }

    private void OpenRecentFile(string path) => OpenFile(path);

    private void OpenFile(string path)
    {
        RunUiAction(() =>
        {
            bool loaded = ShowFile(path);
            _recentFiles.Add(path);
            UpdateRecentFiles();
            if (loaded)
            {
                OfferRememberedPalette(path);
            }
        });
    }

    // A file is only ever open in one tab, so that there is only one set of edits to it.
    // Returns whether the file was read, rather than its open tab just being shown.
    private bool ShowFile(string path)
    {
        if (FindTab(path) is not { } tab)
        {
            AddDocument(LoadDocument(path));
            return true;
        }

        SelectDocumentTab(tab);
        if (!tab.Document.IsDirty || !ConfirmReload())
        {
            return false;
        }

        ReloadTab(tab, path);
        return true;
    }

    private static ImageDocument LoadDocument(string path)
    {
        ImageDocument document = ImageDocument.FromBuffer(ImageFileService.Load(path));
        document.MarkSaved(path);
        return document;
    }

    private bool ConfirmReload() =>
        MessageBox.Show(
            this,
            "This image is already open in a tab. Lose changes and reload?",
            "Image already open",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2) == DialogResult.Yes;

    private void ReloadTab(DocumentTab tab, string path)
    {
        // Load before closing anything, so that the edits survive if the file cannot be read.
        ImageDocument document = LoadDocument(path);
        AddDocument(document, _documentTabs.TabPages.IndexOf(tab.Page));
        CloseDocumentTab(tab);
        RestoreOriginalTab(FindTab(document));
    }

    private bool SaveCurrent()
    {
        _canvas.FinishText();
        string? path = _canvas.Document.FilePath;
        return path is null ? SaveCurrentAs() : SaveToPath(path);
    }

    private bool SaveCurrentAs()
    {
        using var dialog = new SaveFileDialog();
        dialog.Title = "Save image";
        dialog.Filter = "PNG image|*.png|BMP image|*.bmp|JPEG image|*.jpg;*.jpeg";
        dialog.FilterIndex = 1;
        dialog.DefaultExt = "png";
        dialog.AddExtension = true;
        dialog.OverwritePrompt = true;
        dialog.FileName = _canvas.Document.FilePath is { } path ? Path.GetFileName(path) : "sprite.png";
        return dialog.ShowDialog(this) == DialogResult.OK && SaveToPath(dialog.FileName);
    }

    private void SaveAll()
    {
        _canvas.FinishText();
        DocumentTab? original = ActiveTab;
        List<DocumentTab> dirtyTabs = GetDirtyTabs();
        try
        {
            SaveDirtyTabs(dirtyTabs);
        }
        finally
        {
            RestoreOriginalTab(original);
        }
    }

    private List<DocumentTab> GetDirtyTabs()
    {
        var dirtyTabs = new List<DocumentTab>();
        foreach (TabPage page in _documentTabs.TabPages)
        {
            if (page.Tag is DocumentTab { Document.IsDirty: true } tab)
            {
                dirtyTabs.Add(tab);
            }
        }

        return dirtyTabs;
    }

    private void SaveDirtyTabs(IEnumerable<DocumentTab> dirtyTabs)
    {
        foreach (DocumentTab tab in dirtyTabs)
        {
            SelectDocumentTab(tab);
            if (!SaveCurrent())
            {
                return;
            }
        }
    }

    private void RestoreOriginalTab(DocumentTab? original)
    {
        if (original is null)
        {
            return;
        }

        if (FindTab(original.Document) is { } current)
        {
            SelectDocumentTab(current);
        }
    }

    private bool SaveToPath(string path)
    {
        if (IsOpenInAnotherTab(path))
        {
            ShowError(new InvalidOperationException(
                $"{Path.GetFileName(path)} is open in another tab. Close that tab first, or use a different name."));
            return false;
        }

        try
        {
            ImageFileService.Save(path, _canvas.Document.Pixels);
            _canvas.Document.MarkSaved(path);
            _recentFiles.Add(path);
            UpdateRecentFiles();
            _spritePalettes.Set(path, ActiveTab?.Palette);
            UpdateDocumentChrome();
            return true;
        }
        catch (Exception exception)
        {
            ShowError(exception);
            return false;
        }
    }

    private bool IsOpenInAnotherTab(string path) =>
        FindTab(path) is { } tab && !ReferenceEquals(tab.Document, _canvas.Document);

    private void CloseImage()
    {
        if (ActiveTab is not { } tab || !ConfirmDiscardChanges())
        {
            return;
        }

        CloseDocumentTab(tab);
    }

    private bool ConfirmAllDiscardChanges() =>
        GetDocumentTabs().All(ConfirmTabDiscardChanges);

    private List<DocumentTab> GetDocumentTabs()
    {
        var tabs = new List<DocumentTab>();
        foreach (TabPage page in _documentTabs.TabPages)
        {
            if (page.Tag is DocumentTab tab)
            {
                tabs.Add(tab);
            }
        }

        return tabs;
    }

    private bool ConfirmTabDiscardChanges(DocumentTab tab)
    {
        tab.Canvas.FinishText();
        if (!tab.Document.IsDirty)
        {
            return true;
        }

        SelectDocumentTab(tab);
        return ConfirmDiscardChanges();
    }

    private bool ConfirmDiscardChanges()
    {
        _canvas.FinishText();
        if (!_canvas.Document.IsDirty)
        {
            return true;
        }

        DialogResult result = MessageBox.Show(
            this,
            "The image has unsaved changes. Save them before continuing?",
            "Unsaved changes",
            MessageBoxButtons.YesNoCancel,
            MessageBoxIcon.Warning);
        if (result == DialogResult.Cancel)
        {
            return false;
        }

        return result == DialogResult.No || SaveCurrent();
    }

    private void PrintCurrent()
    {
        try
        {
            using var job = new PrintJob(_canvas.Document.Pixels);
            job.Print(this);
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private void LoadPalette()
    {
        using var dialog = new OpenFileDialog();
        dialog.Title = "Load palette";
        dialog.Filter = "Palettes and images|*.gpl;*.pal;*.col;*.png;*.bmp;*.jpg;*.jpeg;*.gif;*.tif;*.tiff|GIMP palette|*.gpl|JASC palette|*.pal|Animator Pro palette|*.col|PNG image|*.png";
        dialog.CheckFileExists = true;
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        LoadPalette(dialog.FileName);
    }

    // Loading a palette by hand starts afresh, so its sprite goes back to asking.
    private void LoadPalette(string path, PaletteLoadChoice choice = PaletteLoadChoice.Ask)
    {
        RunUiAction(() =>
        {
            _palette.SetPalette(ImageFileService.LoadPalette(path));
            _recentPalettes.Add(path);
            RefreshRecentPalettes();
            RememberPalette(new SpritePalette(Path.GetFullPath(path), choice));
        });
    }

    private void OpenRecentPalette(string path) => LoadPalette(path);

    private void SavePalette()
    {
        ColorPalette? currentPalette = _palette.Palette;
        if (currentPalette is null)
        {
            return;
        }

        ColorPalette palette = currentPalette;
        using var dialog = new SaveFileDialog();
        dialog.Title = "Save palette";
        dialog.Filter = "GIMP palette|*.gpl|JASC palette|*.pal";
        dialog.FilterIndex = 1;
        dialog.DefaultExt = "gpl";
        dialog.AddExtension = true;
        dialog.OverwritePrompt = true;
        dialog.FileName = "palette.gpl";
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            string path = dialog.FileName;
            RunUiAction(() => ImageFileService.SavePalette(path, palette));
        }
    }

    private void CreatePaletteFromImage()
    {
        RunUiAction(() =>
        {
            _palette.SetPalette(PaletteReader.FromPixels(_canvas.Document.Pixels));
            RememberPalette(null);
        });
    }

    private void ShowResizeDialog()
    {
        using var dialog = new ResizeDialog(_canvas.Document.Pixels.Width, _canvas.Document.Pixels.Height);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            int width = dialog.ImageWidth;
            int height = dialog.ImageHeight;
            RunUiAction(() => _editor.Resize(width, height));
        }
    }

    private void ShowCanvasSizeDialog()
    {
        using var dialog = new CanvasSizeDialog(_canvas.Document.Pixels.Width, _canvas.Document.Pixels.Height);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            int width = dialog.ImageWidth;
            int height = dialog.ImageHeight;
            var anchor = dialog.SelectedAnchor;
            RunUiAction(() => _editor.CanvasSize(width, height, anchor));
        }
    }

    private void RunUiAction(Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
    }

    private void ShowError(Exception exception) =>
        MessageBox.Show(this, exception.Message, "SpriteEditor", MessageBoxButtons.OK, MessageBoxIcon.Error);

    private sealed class PrintJob : IDisposable
    {
        private readonly PrintDocument _document = new();
        private readonly Bitmap _bitmap;

        /// <summary>Creates a print job for an image.</summary>
        /// <param name="pixels">The pixels to print.</param>
        public PrintJob(PixelBuffer pixels)
        {
            _bitmap = ImageFileService.ToBitmap(pixels);
            _document.PrintPage += OnPrintPage;
        }

        /// <summary>Shows the print dialog and prints the image when the user confirms.</summary>
        /// <param name="owner">The window that owns the print dialog.</param>
        public void Print(IWin32Window owner)
        {
            using var dialog = new PrintDialog();
            dialog.Document = _document;
            if (dialog.ShowDialog(owner) == DialogResult.OK)
            {
                _document.Print();
            }
        }

        /// <summary>Draws the image on the current print page.</summary>
        /// <param name="sender">The print document that raised the event.</param>
        /// <param name="args">The print page layout and graphics.</param>
        private void OnPrintPage(object? sender, PrintPageEventArgs args)
        {
            if (args.Graphics is not { } graphics)
            {
                args.HasMorePages = false;
                return;
            }

            graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
            graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
            Rectangle bounds = args.MarginBounds;
            double scale = Math.Min((double)bounds.Width / _bitmap.Width, (double)bounds.Height / _bitmap.Height);
            int width = Math.Max(1, (int)(_bitmap.Width * scale));
            int height = Math.Max(1, (int)(_bitmap.Height * scale));
            var destination = new Rectangle(
                bounds.X + (bounds.Width - width) / 2,
                bounds.Y + (bounds.Height - height) / 2,
                width,
                height);
            graphics.DrawImage(_bitmap, destination);
            args.HasMorePages = false;
        }

        /// <summary>Releases the resources used by the print job.</summary>
        public void Dispose()
        {
            _bitmap.Dispose();
            _document.Dispose();
        }
    }
}
