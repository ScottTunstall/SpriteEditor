using System.Drawing.Drawing2D;
using SpriteEditor.Core.Applications;
using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Infrastructure;

namespace SpriteEditor.Controls;

// Text is typed straight onto the canvas and only becomes part of the image when it is finished.
public sealed partial class CanvasControl
{
    private const int HandleSize = 14;
    private readonly System.Windows.Forms.Timer _caretTimer = new() { Interval = 500 };
    private TextEditBuffer? _text;
    private RenderedText? _renderedText;
    private PixelBuffer? _textPreview;
    private PixelPoint _textAnchor;
    private PixelPoint _textDragStart;
    private PixelPoint _textDragAnchor;
    private bool _textSecondary;
    private bool _caretShown;
    private Point _mouseLocation;

    public bool IsEditingText => _text is not null;

    /// <summary>Draws the text again after its font, colour, or content changes.</summary>
    public void RefreshText()
    {
        if (_text is not { } text)
        {
            return;
        }

        var appearance = new TextAppearance(
            Options.FontFamily,
            Options.FontSize,
            Options.TextStyle,
            Options.TextAlignment,
            _textSecondary ? SecondaryColour : PrimaryColour);
        _renderedText = TextRasterizer.Render(text.Text, text.CaretLine, text.CaretColumn, appearance);
        var layer = new FloatingPixels(_document.Pixels, _document.Selection, _renderedText.Pixels);
        _textPreview = layer.ComposeAt(_textAnchor.Offset(_renderedText.OffsetX, 0));
        _caretShown = true;
        Invalidate();
    }

    /// <summary>Makes any text being typed part of the image, as one undoable action.</summary>
    public void FinishText()
    {
        if (_text is not { } text)
        {
            return;
        }

        PixelBuffer? composed = _textPreview;
        DiscardText();
        if (composed is not null && !string.IsNullOrWhiteSpace(text.Text))
        {
            _document.Execute(transaction => transaction.ReplacePixels(composed));
        }
    }

    private void BeginText(PixelPoint point)
    {
        if (!_document.Pixels.Contains(point))
        {
            return;
        }

        HideKeyboardCursor();
        _text = new TextEditBuffer();
        _textAnchor = point;
        _textSecondary = _activeButton == MouseButtons.Right;
        _caretTimer.Start();
        RefreshText();
    }

    private void DiscardText()
    {
        if (_text is null)
        {
            return;
        }

        _text = null;
        _renderedText = null;
        _textPreview = null;
        _dragging = false;
        _caretTimer.Stop();
        ResetBitmap();
        Invalidate();
    }

    private void EditText(Action<TextEditBuffer> edit)
    {
        if (_text is { } text)
        {
            edit(text);
            RefreshText();
        }
    }

    private bool TryBeginTextDrag(MouseEventArgs e, PixelPoint point)
    {
        if (!IsOverText(e.Location))
        {
            FinishText();
            return false;
        }

        _textDragStart = point;
        _textDragAnchor = _textAnchor;
        _dragging = true;
        return true;
    }

    private void DragText(PixelPoint point)
    {
        if (_text is null)
        {
            return;
        }

        _textAnchor = _textDragAnchor.Offset(point.X - _textDragStart.X, point.Y - _textDragStart.Y);
        RefreshText();
    }

    private bool IsOverText(Point location) =>
        _renderedText is not null && (GetTextArea().Contains(location) || GetTextHandle().Contains(location));

    private RectangleF GetTextArea()
    {
        RenderedText text = _renderedText!;
        PointF origin = ImageOrigin;
        float zoom = (float)_zoom;
        return new RectangleF(
            origin.X + (_textAnchor.X + text.OffsetX) * zoom,
            origin.Y + _textAnchor.Y * zoom,
            text.Pixels.Width * zoom,
            text.Pixels.Height * zoom);
    }

    // Like paint.net, the handle for moving the text hangs below its bottom-right corner.
    private RectangleF GetTextHandle()
    {
        RectangleF area = GetTextArea();
        return new RectangleF(area.Right + 2, area.Bottom + 2, HandleSize, HandleSize);
    }

    private void BlinkCaret()
    {
        _caretShown = !_caretShown;
        _advancingOutline = true;
        Invalidate();
        _advancingOutline = false;
    }

    private void DrawTextEditor(Graphics graphics)
    {
        if (_renderedText is not { } text)
        {
            return;
        }

        using var under = new Pen(Color.White);
        using var dashes = new Pen(Color.Black) { DashStyle = DashStyle.Dash };
        Rectangle area = Rectangle.Round(GetTextArea());
        graphics.DrawRectangle(under, area);
        graphics.DrawRectangle(dashes, area);
        DrawTextHandle(graphics, Rectangle.Round(GetTextHandle()));
        if (_caretShown)
        {
            float x = area.Left + text.Caret.X * (float)_zoom;
            float top = area.Top + text.Caret.Y * (float)_zoom;
            using var caret = new Pen(Color.Black, 2);
            graphics.DrawLine(caret, x, top, x, top + text.LineHeight * (float)_zoom);
        }
    }

    private static void DrawTextHandle(Graphics graphics, Rectangle handle)
    {
        graphics.FillRectangle(Brushes.White, handle);
        graphics.DrawRectangle(Pens.Black, handle);
        int middleX = handle.Left + handle.Width / 2;
        int middleY = handle.Top + handle.Height / 2;
        graphics.DrawLine(Pens.Black, middleX, handle.Top + 3, middleX, handle.Bottom - 3);
        graphics.DrawLine(Pens.Black, handle.Left + 3, middleY, handle.Right - 3, middleY);
    }
}
