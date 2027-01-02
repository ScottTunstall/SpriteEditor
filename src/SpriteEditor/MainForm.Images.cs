using SpriteEditor.Core.Imaging;
using SpriteEditor.Dialogs;
using SpriteEditor.Infrastructure;

namespace SpriteEditor;

// Commands that ask for a size, and printing.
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

        Workspace.Add(new ImageDocument(dialog.ImageWidth, dialog.ImageHeight, dialog.Background));
    }

    private void PrintCurrent() => RunUiAction(() =>
    {
        using var job = new PrintJob(ActiveCanvas.Document.Pixels);
        job.Print(this);
    });

    private void ShowResizeDialog()
    {
        using var dialog = new ResizeDialog(ActiveCanvas.Document.Pixels.Width, ActiveCanvas.Document.Pixels.Height);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            int width = dialog.ImageWidth;
            int height = dialog.ImageHeight;
            RunUiAction(() => ActiveEditor.Resize(width, height));
        }
    }

    private void ShowCanvasSizeDialog()
    {
        using var dialog = new CanvasSizeDialog(ActiveCanvas.Document.Pixels.Width, ActiveCanvas.Document.Pixels.Height);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            int width = dialog.ImageWidth;
            int height = dialog.ImageHeight;
            var anchor = dialog.SelectedAnchor;
            RunUiAction(() => ActiveEditor.CanvasSize(width, height, anchor));
        }
    }

    private void RunUiAction(Action action) => _dialogs.Try(action);
}
