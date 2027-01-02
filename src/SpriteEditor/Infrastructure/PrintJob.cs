using System.Drawing.Printing;
using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Infrastructure;

/// <summary>Prints an image as large as the page allows.</summary>
public sealed class PrintJob : IDisposable
{
    private readonly PrintDocument _document = new();
    private readonly Bitmap _bitmap;

    /// <summary>Creates a print job for an image.</summary>
    /// <param name="pixels">The pixels to print.</param>
    public PrintJob(IReadOnlyPixelBuffer pixels)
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
