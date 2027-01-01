using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using SimpleSpriteEditor.Core.Imaging;

namespace SimpleSpriteEditor.Infrastructure;

/// <summary>Rasterizes text without anti-aliased glyph edges.</summary>
public static class TextRasterizer
{
    public static PixelBuffer Render(
        string text,
        string fontFamily,
        float fontSize,
        FontStyle style,
        Rgba color)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException("Text cannot be empty.", nameof(text));
        }

        if (string.IsNullOrWhiteSpace(fontFamily))
        {
            throw new ArgumentException("A font family is required.", nameof(fontFamily));
        }

        if (fontSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(fontSize));
        }

        using var font = new Font(fontFamily, fontSize, style, GraphicsUnit.Pixel);
        using var measurementBitmap = new Bitmap(1, 1);
        using var measurementGraphics = Graphics.FromImage(measurementBitmap);
        SizeF measured = measurementGraphics.MeasureString(
            text,
            font,
            PointF.Empty,
            StringFormat.GenericTypographic);
        int width = Math.Max(1, (int)Math.Ceiling(measured.Width) + 2);
        int height = Math.Max(1, (int)Math.Ceiling(measured.Height) + 2);
        using var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.Transparent);
        graphics.TextRenderingHint = TextRenderingHint.SingleBitPerPixel;
        graphics.SmoothingMode = SmoothingMode.None;
        using var brush = new SolidBrush(Color.FromArgb(color.A, color.R, color.G, color.B));
        using var format = new StringFormat();
        format.FormatFlags = StringFormatFlags.MeasureTrailingSpaces;
        graphics.DrawString(text, font, brush, 0, 0, format);
        return ImageFileService.ToBuffer(bitmap);
    }
}
