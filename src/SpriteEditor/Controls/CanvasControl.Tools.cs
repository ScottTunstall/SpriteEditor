using SpriteEditor.Core.Geometry;

namespace SpriteEditor.Controls;

// Turns mouse and keyboard input into tool use, panning, and zooming.
public sealed partial class CanvasControl
{
    /// <summary>Starts the active tool or pan operation for a mouse press.</summary>
    /// <param name="e">The mouse event data.</param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        HideKeyboardCursor();
        InitializeMouseDown(e);
        PixelPoint imagePoint = ViewToImage(e.Location);
        UpdateMouseCursor(imagePoint);
        HandleMouseDown(e, imagePoint);
        RefreshCursor();
    }

    private void InitializeMouseDown(MouseEventArgs e)
    {
        Focus();
        Capture = true;
        _startClient = e.Location;
        _mouseLocation = e.Location;
        _activeButton = e.Button;
    }

    private void UpdateMouseCursor(PixelPoint imagePoint)
    {
        _cursorPosition = imagePoint;
        CursorMoved?.Invoke(this, EventArgs.Empty);
    }

    private void HandleMouseDown(MouseEventArgs e, PixelPoint imagePoint)
    {
        if (!TryBeginPan(e) && !TryBeginTextDrag(e, imagePoint))
        {
            UseTool(imagePoint, e.Button);
        }
    }

    private void UseTool(PixelPoint imagePoint, MouseButtons button)
    {
        switch (Tool)
        {
            case EditorTool.Zoom:
                _dragging = true;
                _zoomRectangle = Rectangle.Empty;
                break;
            case EditorTool.Text:
                BeginText(imagePoint);
                break;
            default:
                _tools.Press(imagePoint, button, ModifierKeys);
                Invalidate();
                NotifyToolStatusChanged();
                break;
        }
    }

    private bool TryBeginPan(MouseEventArgs e)
    {
        if (!_spacePressed && Tool != EditorTool.Pan)
        {
            return false;
        }

        BeginPan(e);
        return true;
    }

    /// <summary>Updates the cursor, tool preview, or pan position for a mouse move.</summary>
    /// <param name="e">The mouse event data.</param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        _mouseLocation = e.Location;
        HideKeyboardCursorOnMouseMove();
        PixelPoint imagePoint = ViewToImage(e.Location);
        UpdateMouseCursor(imagePoint);
        RefreshCursor();
        if (HandlePanning(e))
        {
            return;
        }

        if (IsDragging)
        {
            ContinueDrag(e.Location, imagePoint);
        }

        NotifyToolStatusChanged();
    }

    private void ContinueDrag(Point location, PixelPoint imagePoint)
    {
        switch (Tool)
        {
            case EditorTool.Zoom:
                UpdateZoomRectangle(location);
                break;
            case EditorTool.Text:
                DragText(imagePoint);
                break;
            default:
                _tools.DragTo(imagePoint, ModifierKeys);
                Invalidate();
                break;
        }
    }

    private bool HandlePanning(MouseEventArgs e)
    {
        if (!_panning)
        {
            return false;
        }

        _pan = new PointF(
            _panStart.X + e.Location.X - _panStartClient.X,
            _panStart.Y + e.Location.Y - _panStartClient.Y);
        Invalidate();
        return true;
    }

    /// <summary>Completes the active tool or pan operation for a mouse release.</summary>
    /// <param name="e">The mouse event data.</param>
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (HandlePanningMouseUp())
        {
            return;
        }

        if (!CanFinishMouseUp())
        {
            return;
        }

        if (Tool == EditorTool.Zoom)
        {
            FinishZoom();
        }
        else
        {
            _tools.Release(ViewToImage(e.Location), ModifierKeys);
        }

        CompleteMouseUp();
    }

    private bool HandlePanningMouseUp()
    {
        if (!_panning)
        {
            return false;
        }

        EndPan();
        Capture = false;
        return true;
    }

    private bool CanFinishMouseUp()
    {
        if (IsDragging)
        {
            return true;
        }

        Capture = false;
        return false;
    }

    private void CompleteMouseUp()
    {
        _dragging = false;
        _activeButton = MouseButtons.None;
        Capture = false;
        RefreshCursor();
        Invalidate();
        NotifyToolStatusChanged();
    }

    /// <summary>Clears the cursor position when the pointer leaves the canvas.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _cursorPosition = null;
        CursorMoved?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Zooms the canvas when Ctrl is held during a mouse-wheel event.</summary>
    /// <param name="e">The mouse event data.</param>
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if ((ModifierKeys & Keys.Control) == Keys.Control)
        {
            if (e.Delta > 0)
            {
                ZoomIn();
            }
            else if (e.Delta < 0)
            {
                ZoomOut();
            }
        }
    }

    /// <summary>Handles tool shortcuts and pan or selection keyboard input.</summary>
    /// <param name="e">The key event data.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (IsEditingText)
        {
            return;
        }

        RefreshCursor();
        if (HandleSpaceKey(e))
        {
            return;
        }

        if (HandleArrowKey(e))
        {
            return;
        }

        HandleEscapeKey(e);
    }

    private bool HandleSpaceKey(KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Space)
        {
            return false;
        }

        _spacePressed = true;
        RefreshCursor();
        e.Handled = true;
        return true;
    }

    private bool HandleArrowKey(KeyEventArgs e)
    {
        if (Tool != EditorTool.MovePixels || !IsArrowKey(e.KeyCode))
        {
            return false;
        }

        MovePixelsWithArrow(e);
        e.Handled = true;
        return true;
    }

    private void MovePixelsWithArrow(KeyEventArgs e)
    {
        (int deltaX, int deltaY) = GetArrowDelta(e.KeyCode, GetMoveAmount());
        _editor.MovePixels(deltaX, deltaY);
    }

    private static int GetMoveAmount() =>
        (ModifierKeys & Keys.Control) == Keys.Control ? 10 : 1;

    private static (int DeltaX, int DeltaY) GetArrowDelta(Keys key, int amount) =>
        key switch
        {
            Keys.Left => (-amount, 0),
            Keys.Right => (amount, 0),
            Keys.Up => (0, -amount),
            Keys.Down => (0, amount),
            _ => (0, 0)
        };

    private void HandleEscapeKey(KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Escape)
        {
            return;
        }

        CancelActiveOperation();
        HideKeyboardCursor();
        RefreshCursor();
        e.Handled = true;
    }

    /// <summary>Releases the pan key state and refreshes the tool cursor.</summary>
    /// <param name="e">The key event data.</param>
    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.KeyCode == Keys.Space)
        {
            _spacePressed = false;
            e.Handled = true;
        }

        RefreshCursor();
    }

    private void RefreshCursor() => Cursor = IsOverText(_mouseLocation)
        ? Cursors.SizeAll
        : ToolCursors.Get(GetCursorTool(), GetCursorState());

    // Holding Space pans with any tool.
    private EditorTool GetCursorTool() =>
        _panning || (_spacePressed && !IsDragging) ? EditorTool.Pan : Tool;

    private ToolCursorState GetCursorState()
    {
        if (!IsDragging)
        {
            return GetModifierCursorState();
        }

        return _activeButton == MouseButtons.Right ? ToolCursorState.PressedRight : ToolCursorState.Pressed;
    }

    private static ToolCursorState GetModifierCursorState()
    {
        if ((ModifierKeys & Keys.Control) == Keys.Control)
        {
            return ToolCursorState.Control;
        }

        return (ModifierKeys & Keys.Alt) == Keys.Alt ? ToolCursorState.Alt : ToolCursorState.Normal;
    }

    private static bool IsSelectionTool(EditorTool tool) => tool is
        EditorTool.RectangleSelect or EditorTool.LassoSelect or EditorTool.EllipseSelect or EditorTool.MagicWand or
        EditorTool.MoveSelection;

    private static bool IsArrowKey(Keys key) => key is Keys.Left or Keys.Right or Keys.Up or Keys.Down;

    private void BeginPan(MouseEventArgs e)
    {
        // Pressing another button to pan would otherwise leave a stroke going after both are released.
        _tools.Cancel();
        _panning = true;
        _dragging = true;
        _panStartClient = e.Location;
        _panStart = _pan;
        ToolStatusChanged?.Invoke(this, EventArgs.Empty);
    }

    private void EndPan()
    {
        _panning = false;
        _dragging = false;
        RefreshCursor();
    }

    private void NotifyToolStatusChanged() => ToolStatusChanged?.Invoke(this, EventArgs.Empty);

    private void UpdateZoomRectangle(Point location)
    {
        int left = Math.Min(_startClient.X, location.X);
        int top = Math.Min(_startClient.Y, location.Y);
        int right = Math.Max(_startClient.X, location.X);
        int bottom = Math.Max(_startClient.Y, location.Y);
        _zoomRectangle = right - left >= 4 && bottom - top >= 4
            ? Rectangle.FromLTRB(left, top, right, bottom)
            : Rectangle.Empty;
        Invalidate();
    }

    private void FinishZoom()
    {
        if (_zoomRectangle.IsEmpty)
        {
            if (_activeButton == MouseButtons.Right)
            {
                ZoomOut();
            }
            else
            {
                ZoomIn();
            }

            return;
        }

        ZoomToViewRectangle(_zoomRectangle);
        _zoomRectangle = Rectangle.Empty;
    }

    private void ZoomToViewRectangle(Rectangle rectangle)
    {
        PointF origin = ImageOrigin;
        int left = (int)Math.Floor((Math.Min(rectangle.Left, rectangle.Right) - origin.X) / _zoom);
        int top = (int)Math.Floor((Math.Min(rectangle.Top, rectangle.Bottom) - origin.Y) / _zoom);
        int right = (int)Math.Ceiling((Math.Max(rectangle.Left, rectangle.Right) - origin.X) / _zoom);
        int bottom = (int)Math.Ceiling((Math.Max(rectangle.Top, rectangle.Bottom) - origin.Y) / _zoom);
        var bounds = new PixelRectangle(left, top, Math.Max(1, right - left), Math.Max(1, bottom - top));
        SetZoomCore(CalculateFit(bounds), fit: false);
        CenterOn(bounds);
    }
}
