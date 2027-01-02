using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Controls;

// A cursor moved with the number pad, for placing single pixels precisely.
public sealed partial class CanvasControl
{
    private const long ExtendedKeyFlag = 0x01000000;

    private PixelPoint? _keyboardCell;
    private Point _keyboardMousePosition;

    /// <summary>Keeps the arrow keys on the canvas instead of letting them move the focus.</summary>
    /// <param name="keyData">The key and its modifiers.</param>
    /// <returns>true when the canvas handles the key itself.</returns>
    protected override bool IsInputKey(Keys keyData) =>
        IsEditingText || IsArrowKey(keyData & Keys.KeyCode) || base.IsInputKey(keyData);

    /// <summary>Handles the number pad before menu and window shortcuts can act on the same keys.</summary>
    /// <param name="msg">The window message.</param>
    /// <param name="keyData">The key and its modifiers.</param>
    /// <returns>true when the key has been handled.</returns>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (IsEditingText)
        {
            return ProcessTextKey(ref msg, keyData);
        }

        bool extended = (msg.LParam.ToInt64() & ExtendedKeyFlag) != 0;
        return HandleNumberPadKey(keyData, extended) || base.ProcessCmdKey(ref msg, keyData);
    }

    private bool HandleNumberPadKey(Keys keyData, bool extended)
    {
        Keys key = keyData & Keys.KeyCode;
        if (GetPadDirection(key, extended) is { } direction)
        {
            MoveKeyboardCursor(direction);
            return true;
        }

        return HandlePadEdit(key, keyData.HasFlag(Keys.Shift), extended);
    }

    // With Num Lock off the pad sends arrow keys, which lack the extended flag of the separate arrow keys.
    private static Keys? GetPadDirection(Keys key, bool extended) => key switch
    {
        Keys.NumPad4 => Keys.Left,
        Keys.NumPad6 => Keys.Right,
        Keys.NumPad8 => Keys.Up,
        Keys.NumPad2 => Keys.Down,
        Keys.Left or Keys.Right or Keys.Up or Keys.Down when !extended => key,
        _ => null
    };

    // Until the cursor is showing, these keys keep their usual meaning.
    private bool HandlePadEdit(Keys key, bool shift, bool extended)
    {
        if (_keyboardCell is null || GetPadColour(key, shift, extended) is not { } colour)
        {
            return false;
        }

        PlotAtKeyboardCell(colour);
        return true;
    }

    // The pad's Enter is extended and the main one is not; for Delete it is the other way round.
    private Rgba? GetPadColour(Keys key, bool shift, bool extended) => key switch
    {
        Keys.Enter when extended => shift ? SecondaryColour : PrimaryColour,
        Keys.Decimal => Rgba.Transparent,
        Keys.Delete when !extended => Rgba.Transparent,
        _ => null
    };

    private void MoveKeyboardCursor(Keys key)
    {
        (int deltaX, int deltaY) = GetArrowDelta(key, GetMoveAmount());
        PixelPoint cell = _keyboardCell?.Offset(deltaX, deltaY) ?? GetKeyboardStartCell();
        _keyboardCell = ClampToImage(cell);
        _keyboardMousePosition = MousePosition;
        ScrollIntoView(_keyboardCell.Value);
        UpdateMouseCursor(_keyboardCell.Value);
        NotifyToolStatusChanged();
        Invalidate();
    }

    // The first key press shows the cursor where the mouse is, or in the top-left corner.
    private PixelPoint GetKeyboardStartCell() =>
        _cursorPosition is { } point && _document.Pixels.Contains(point) ? point : PixelPoint.Zero;

    private PixelPoint ClampToImage(PixelPoint point) => new(
        Math.Clamp(point.X, 0, _document.Pixels.Width - 1),
        Math.Clamp(point.Y, 0, _document.Pixels.Height - 1));

    private RectangleF GetCellRectangle(PixelPoint cell)
    {
        PointF origin = ImageOrigin;
        float size = (float)_zoom;
        return new RectangleF(origin.X + cell.X * size, origin.Y + cell.Y * size, size, size);
    }

    private void ScrollIntoView(PixelPoint cell)
    {
        RectangleF area = GetCellRectangle(cell);
        Rectangle content = ContentRectangle;
        _pan = new PointF(
            _pan.X + GetScroll(area.Left, area.Right, content.Left, content.Right),
            _pan.Y + GetScroll(area.Top, area.Bottom, content.Top, content.Bottom));
    }

    private static float GetScroll(float start, float end, int minimum, int maximum) =>
        Math.Max(0, minimum - start) + Math.Min(0, maximum - end);

    private void PlotAtKeyboardCell(Rgba colour)
    {
        if (_keyboardCell is { } cell && !IsDragging)
        {
            _editor.PlotPixel(cell, colour);
        }
    }

    // A small nudge of the mouse is ignored, so that it does not hide the cursor by accident.
    private void HideKeyboardCursorOnMouseMove()
    {
        Size tolerance = SystemInformation.DragSize;
        if (Math.Abs(MousePosition.X - _keyboardMousePosition.X) > tolerance.Width ||
            Math.Abs(MousePosition.Y - _keyboardMousePosition.Y) > tolerance.Height)
        {
            HideKeyboardCursor();
        }
    }

    private void HideKeyboardCursor()
    {
        if (_keyboardCell is not null)
        {
            _keyboardCell = null;
            Invalidate();
        }
    }

    private void DrawKeyboardCursor(Graphics graphics)
    {
        if (_keyboardCell is not { } cell)
        {
            return;
        }

        // A white line inside a black one shows up on any colour.
        Rectangle area = Rectangle.Round(GetCellRectangle(ClampToImage(cell)));
        using var outer = new Pen(Color.Black, 3);
        using var inner = new Pen(Color.White, 1);
        graphics.DrawRectangle(outer, area);
        graphics.DrawRectangle(inner, area);
    }
}
