using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Infrastructure;

/// <summary>The settings that control how text looks.</summary>
/// <param name="Family">The name of the font.</param>
/// <param name="Size">The height of the letters in image pixels.</param>
/// <param name="Style">Bold, italic, underline, and strikeout choices.</param>
/// <param name="Alignment">Where each line sits relative to the clicked point.</param>
/// <param name="Colour">The colour of the letters.</param>
public sealed record TextAppearance(
    string Family,
    float Size,
    FontStyle Style,
    HorizontalAlignment Alignment,
    Rgba Colour);

/// <summary>Text drawn into pixels, positioned relative to the clicked point.</summary>
/// <param name="Pixels">The drawn letters on a transparent background.</param>
/// <param name="OffsetX">The horizontal distance from the clicked point to the left edge of the pixels.</param>
/// <param name="Caret">The top of the caret, relative to the top-left of the pixels.</param>
/// <param name="LineHeight">The height of one line.</param>
public sealed record RenderedText(PixelBuffer Pixels, int OffsetX, Point Caret, int LineHeight);

/// <summary>Rasterises text without anti-aliased glyph edges.</summary>
public static class TextRasterizer
{
    private const int MaximumSide = 4096;

    /// <summary>Creates a font, adding a style that the family insists on when it lacks the one asked for.</summary>
    /// <param name="family">The name of the font.</param>
    /// <param name="size">The size in pixels.</param>
    /// <param name="style">The preferred style.</param>
    /// <returns>The font, which the caller must dispose.</returns>
    public static Font CreateFont(string family, float size, FontStyle style)
    {
        using var fontFamily = new FontFamily(family);
        FontStyle[] choices = [style, style | FontStyle.Bold, style | FontStyle.Italic, style | FontStyle.Bold | FontStyle.Italic];
        FontStyle available = choices.FirstOrDefault(fontFamily.IsStyleAvailable, style);
        return new Font(fontFamily, size, available, GraphicsUnit.Pixel);
    }

    /// <summary>Draws text with hard-edged letters and reports where the caret belongs.</summary>
    /// <param name="text">The text, with lines separated by a line feed.</param>
    /// <param name="caretLine">The line holding the caret.</param>
    /// <param name="caretColumn">The number of characters before the caret on that line.</param>
    /// <param name="appearance">How the text should look.</param>
    /// <returns>The drawn text.</returns>
    public static RenderedText Render(string text, int caretLine, int caretColumn, TextAppearance appearance)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(appearance);
        using Font font = CreateFont(appearance.Family, appearance.Size, appearance.Style);
        using StringFormat typographic = StringFormat.GenericTypographic;
        using var format = new StringFormat(typographic);
        format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
        using var scratch = new Bitmap(1, 1);
        using var measure = Graphics.FromImage(scratch);
        int Width(string value) => (int)Math.Ceiling(measure.MeasureString(value, font, PointF.Empty, format).Width);

        string[] lines = text.Split('\n');
        int lineHeight = (int)Math.Ceiling(font.GetHeight(measure));
        int widest = lines.Max(Width);
        float factor = GetAlignmentFactor(appearance.Alignment);
        int[] starts = lines.Select(line => (int)((widest - Width(line)) * factor)).ToArray();

        // The extra width leaves room for letters that lean past their measured edge.
        using var bitmap = new Bitmap(
            Math.Clamp(widest + lineHeight / 4 + 1, 1, MaximumSide),
            Math.Clamp(lineHeight * lines.Length, 1, MaximumSide),
            PixelFormat.Format32bppArgb);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
        graphics.SmoothingMode = SmoothingMode.None;
        using var brush = new SolidBrush(Color.FromArgb(appearance.Colour.ToArgb()));
        for (int index = 0; index < lines.Length; index++)
        {
            graphics.DrawString(lines[index], font, brush, starts[index], index * lineHeight, format);
        }

        var caret = new Point(starts[caretLine] + Width(lines[caretLine][..caretColumn]), caretLine * lineHeight);
        return new RenderedText(ImageFileService.ToBuffer(bitmap), -(int)(widest * factor), caret, lineHeight);
    }

    private static float GetAlignmentFactor(HorizontalAlignment alignment) => alignment switch
    {
        HorizontalAlignment.Center => 0.5f,
        HorizontalAlignment.Right => 1f,
        _ => 0f
    };
}
