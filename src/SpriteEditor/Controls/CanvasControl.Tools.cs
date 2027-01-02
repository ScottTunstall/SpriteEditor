using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.History;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Controls;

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
        if (TryBeginPan(e) || TryBeginTextDrag(e, imagePoint))
        {
            return;
        }

        if (TryBeginZoom(imagePoint))
        {
            return;
        }

        HandleStandardMouseDown(e, imagePoint);
    }

    private bool TryBeginPan(MouseEventArgs e)
    {
        if (!_spacePressed && _tool != EditorTool.Pan)
        {
            return false;
        }

        BeginPan(e);
        return true;
    }

    private bool TryBeginZoom(PixelPoint imagePoint)
    {
        if (_tool != EditorTool.Zoom)
        {
            return false;
        }

        _dragging = true;
        _startImage = imagePoint;
        _lastImage = imagePoint;
        _zoomRectangle = Rectangle.Empty;
        return true;
    }

    private void HandleStandardMouseDown(MouseEventArgs e, PixelPoint imagePoint)
    {
        if (TryPickColor(imagePoint, e.Button))
        {
            return;
        }

        if (IsSelectionTool(_tool))
        {
            BeginSelection(imagePoint, e);
            return;
        }

        DispatchMouseDownTool(imagePoint);
    }

    private bool TryPickColor(PixelPoint point, MouseButtons button)
    {
        if (_tool != EditorTool.ColorPicker)
        {
            return false;
        }

        PickColor(point, button);
        return true;
    }

    private void DispatchMouseDownTool(PixelPoint imagePoint)
    {
        Action<PixelPoint> action = _tool switch
        {
            EditorTool.Paintbrush or EditorTool.Eraser or EditorTool.Pencil => BeginPaint,
            EditorTool.PaintBucket => FillBucket,
            EditorTool.Gradient or EditorTool.Line or EditorTool.Shapes or EditorTool.MovePixels => BeginPreview,
            EditorTool.MoveSelection => BeginMoveSelection,
            EditorTool.CloneStamp => BeginClone,
            EditorTool.Recolor => BeginRecolor,
            EditorTool.Text => BeginText,
            _ => static _ => { }
        };
        action(imagePoint);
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

        if (!CanHandleMouseMove())
        {
            return;
        }

        if (_tool == EditorTool.Zoom)
        {
            UpdateZoomRectangle(e.Location);
            NotifyToolStatusChanged();
            return;
        }

        DispatchMouseMoveTool(imagePoint);
        NotifyToolStatusChanged();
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

    private bool CanHandleMouseMove()
    {
        if (_dragging)
        {
            return true;
        }

        NotifyToolStatusChanged();
        return false;
    }

    private void DispatchMouseMoveTool(PixelPoint imagePoint)
    {
        Action<PixelPoint> action = _tool switch
        {
            EditorTool.RectangleSelect or EditorTool.EllipseSelect or EditorTool.LassoSelect => UpdateSelection,
            EditorTool.Paintbrush or EditorTool.Eraser or EditorTool.Pencil => UpdatePaintLineTool,
            EditorTool.Gradient => UpdateGradientTool,
            EditorTool.Line => UpdateLineTool,
            EditorTool.Shapes => UpdateShapeTool,
            EditorTool.MovePixels => UpdateMovePixelsTool,
            EditorTool.MoveSelection => UpdateMoveSelectionTool,
            EditorTool.CloneStamp => CloneLineTool,
            EditorTool.Recolor => UpdateRecolorTool,
            EditorTool.Text => DragText,
            _ => static _ => { }
        };
        action(imagePoint);
    }

    private void UpdatePaintLineTool(PixelPoint point)
    {
        DrawPaintLine(_lastImage, point);
        _lastImage = point;
    }

    private void UpdateGradientTool(PixelPoint point)
    {
        UpdateGradient(point);
        _lastImage = point;
    }

    private void UpdateLineTool(PixelPoint point)
    {
        UpdateLine(point);
        _lastImage = point;
    }

    private void UpdateShapeTool(PixelPoint point)
    {
        UpdateShape(point);
        _lastImage = point;
    }

    private void UpdateMovePixelsTool(PixelPoint point)
    {
        UpdateMovePixels(point);
        _lastImage = point;
    }

    private void UpdateMoveSelectionTool(PixelPoint point)
    {
        UpdateMoveSelection(point);
        _lastImage = point;
    }

    private void CloneLineTool(PixelPoint point)
    {
        CloneLine(_lastImage, point);
        _lastImage = point;
    }

    private void UpdateRecolorTool(PixelPoint point)
    {
        UpdateRecolor();
        _lastImage = point;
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

        PixelPoint imagePoint = ViewToImage(e.Location);
        DispatchMouseUpTool(imagePoint);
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
        if (_dragging)
        {
            return true;
        }

        Capture = false;
        return false;
    }

    private void DispatchMouseUpTool(PixelPoint imagePoint)
    {
        Action action = _tool switch
        {
            EditorTool.RectangleSelect or EditorTool.EllipseSelect or EditorTool.LassoSelect or
                EditorTool.MoveSelection => () => FinishSelection(imagePoint),
            EditorTool.Paintbrush or EditorTool.Eraser or EditorTool.Pencil or
                EditorTool.CloneStamp or EditorTool.Recolor => FinishTransaction,
            EditorTool.Gradient or EditorTool.Line or EditorTool.Shapes or EditorTool.MovePixels => FinishPreview,
            EditorTool.Zoom => FinishZoom,
            _ => static () => { }
        };
        action();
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
        if (_tool != EditorTool.MovePixels || !IsArrowKey(e.KeyCode))
        {
            return false;
        }

        MovePixelsWithArrow(e);
        e.Handled = true;
        return true;
    }

    private void MovePixelsWithArrow(KeyEventArgs e)
    {
        int amount = GetMoveAmount();
        (int deltaX, int deltaY) = GetArrowDelta(e.KeyCode, amount);
        PixelBuffer moved = ImageTransforms.MovePixels(
            _document.Pixels,
            _document.Selection,
            deltaX,
            deltaY);
        SelectionMask? movedSelection = MoveSelectionMask(_document.Selection, deltaX, deltaY);
        _document.Execute(transaction =>
        {
            transaction.ReplacePixels(moved);
            transaction.SetSelection(movedSelection);
        });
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
        _panning || (_spacePressed && !_dragging) ? EditorTool.Pan : _tool;

    private ToolCursorState GetCursorState()
    {
        if (!_dragging)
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
        EditorTool.RectangleSelect or EditorTool.LassoSelect or EditorTool.EllipseSelect or EditorTool.MagicWand;

    private static bool IsArrowKey(Keys key) => key is Keys.Left or Keys.Right or Keys.Up or Keys.Down;

    private void BeginPan(MouseEventArgs e)
    {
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

    private void BeginSelection(PixelPoint point, MouseEventArgs e)
    {
        _startImage = point;
        _lastImage = point;
        _originalSelection = _document.Selection?.Clone();
        _selectionMode = GetSelectionMode(e);
        if (_tool == EditorTool.MagicWand)
        {
            BeginMagicWandSelection(point);
            return;
        }

        BeginDragSelection(point);
    }

    private void BeginMagicWandSelection(PixelPoint point)
    {
        if (!_document.Pixels.Contains(point))
        {
            return;
        }

        bool contiguous = GetContiguousOption();
        SelectionMask wand = SelectionTools.MagicWand(_document.Pixels, point, Options.Tolerance, contiguous);
        SelectionMask combined = CombineSelection(wand, _originalSelection, _selectionMode);
        _document.Execute(transaction => transaction.SetSelection(combined));
    }

    private bool GetContiguousOption() =>
        Options.Contiguous && (ModifierKeys & Keys.Shift) != Keys.Shift;

    private void BeginDragSelection(PixelPoint point)
    {
        _dragging = true;
        _lassoPoints = _tool == EditorTool.LassoSelect ? [point] : [];
        _previewSelection = null;
    }

    private void UpdateSelection(PixelPoint point)
    {
        _lastImage = point;
        SelectionMask? created = _tool switch
        {
            EditorTool.RectangleSelect => SelectionTools.FromRectangle(
                _document.Pixels.Width,
                _document.Pixels.Height,
                ConstrainedRectangle(point, square: (ModifierKeys & Keys.Shift) == Keys.Shift)),
            EditorTool.EllipseSelect => SelectionTools.FromEllipse(
                _document.Pixels.Width,
                _document.Pixels.Height,
                ConstrainedRectangle(point, square: (ModifierKeys & Keys.Shift) == Keys.Shift)),
            EditorTool.LassoSelect => UpdateLasso(point),
            _ => null
        };
        if (created is not null)
        {
            _previewSelection = CombineSelection(created, _originalSelection, _selectionMode);
            Invalidate();
        }
    }

    private SelectionMask UpdateLasso(PixelPoint point)
    {
        if (_lassoPoints.Count == 0 || _lassoPoints[^1] != point)
        {
            _lassoPoints.Add(point);
        }

        return SelectionTools.FromLasso(_document.Pixels.Width, _document.Pixels.Height, _lassoPoints);
    }

    private void FinishSelection(PixelPoint point)
    {
        if (_tool == EditorTool.MoveSelection)
        {
            FinishMoveSelection();
        }
        else
        {
            FinishShapeSelection(point);
        }

        ResetSelectionState();
    }

    private void FinishMoveSelection()
    {
        if (_previewSelection is not null)
        {
            _document.Execute(transaction => transaction.SetSelection(_previewSelection));
        }
    }

    private void FinishShapeSelection(PixelPoint point)
    {
        if (_previewSelection is null)
        {
            UpdateSelection(point);
        }

        CommitPreviewSelection();
    }

    private void CommitPreviewSelection()
    {
        if (_previewSelection is not null)
        {
            SelectionMask selection = _previewSelection;
            _document.Execute(transaction => transaction.SetSelection(selection));
        }
    }

    private void ResetSelectionState()
    {
        _previewSelection = null;
        _originalSelection = null;
        _lassoPoints.Clear();
    }

    private static SelectionMask CombineSelection(
        SelectionMask created,
        SelectionMask? current,
        SelectionCombineMode mode)
    {
        if (current is null)
        {
            return CombineWithoutCurrent(created, mode);
        }

        return current.Combine(created, mode);
    }

    private static SelectionMask CombineWithoutCurrent(SelectionMask created, SelectionCombineMode mode)
    {
        if (mode is SelectionCombineMode.Replace or SelectionCombineMode.Add or SelectionCombineMode.InvertOverlap)
        {
            return created;
        }

        return new SelectionMask(created.Width, created.Height).Combine(created, mode);
    }

    private static SelectionCombineMode GetSelectionMode(MouseEventArgs e)
    {
        bool control = (ModifierKeys & Keys.Control) == Keys.Control;
        bool alt = (ModifierKeys & Keys.Alt) == Keys.Alt;
        if (e.Button == MouseButtons.Right)
        {
            return GetRightButtonSelectionMode(control, alt);
        }

        if (e.Button == MouseButtons.Left)
        {
            return GetLeftButtonSelectionMode(control, alt);
        }

        return SelectionCombineMode.Replace;
    }

    private static SelectionCombineMode GetRightButtonSelectionMode(bool control, bool alt)
    {
        if (alt)
        {
            return SelectionCombineMode.Intersect;
        }

        if (control)
        {
            return SelectionCombineMode.InvertOverlap;
        }

        return SelectionCombineMode.Replace;
    }

    private static SelectionCombineMode GetLeftButtonSelectionMode(bool control, bool alt)
    {
        if (control)
        {
            return SelectionCombineMode.Add;
        }

        if (alt)
        {
            return SelectionCombineMode.Subtract;
        }

        return SelectionCombineMode.Replace;
    }

    private PixelRectangle ConstrainedRectangle(PixelPoint end, bool square)
    {
        PixelRectangle rectangle = PixelRectangle.FromPoints(_startImage, end);
        if (!square)
        {
            return rectangle;
        }

        int deltaX = end.X - _startImage.X;
        int deltaY = end.Y - _startImage.Y;
        int size = Math.Max(Math.Abs(deltaX), Math.Abs(deltaY));
        PixelPoint constrainedEnd = new(
            _startImage.X + (deltaX < 0 ? -size : size),
            _startImage.Y + (deltaY < 0 ? -size : size));
        return PixelRectangle.FromPoints(_startImage, constrainedEnd);
    }

    private void BeginPaint(PixelPoint point)
    {
        _startImage = point;
        _lastImage = point;
        _originalBuffer = _document.Pixels.Clone();
        _originalSelection = _document.Selection?.Clone();
        _transaction = _document.BeginTransaction();
        _dragging = true;
        DrawPaintLine(point, point);
    }

    private void DrawPaintLine(PixelPoint start, PixelPoint end)
    {
        if (_transaction is null)
        {
            return;
        }

        Rgba color = GetPaintColor();
        int brushSize = _tool == EditorTool.Pencil ? 1 : Options.BrushSize;
        PixelPainter.DrawLine(
            _transaction.Pixels,
            start,
            end,
            color,
            brushSize,
            _transaction.Selection);
        _transaction.NotifyChanged();
    }

    private Rgba GetPaintColor()
    {
        if (_tool == EditorTool.Eraser)
        {
            return Rgba.Transparent;
        }

        return _activeButton == MouseButtons.Right ? SecondaryColor : PrimaryColor;
    }

    private void FillBucket(PixelPoint point)
    {
        if (!_document.Pixels.Contains(point))
        {
            return;
        }

        Rgba color = _activeButton == MouseButtons.Right ? SecondaryColor : PrimaryColor;
        bool contiguous = Options.Contiguous && (ModifierKeys & Keys.Shift) != Keys.Shift;
        _editor.PaintBucket(point, color, Options.Tolerance, contiguous);
    }

    private void BeginPreview(PixelPoint point)
    {
        _startImage = point;
        _lastImage = point;
        _originalBuffer = _document.Pixels.Clone();
        _originalSelection = _document.Selection?.Clone();
        _previewBuffer = _document.Pixels.Clone();
        _dragging = true;
    }

    private void UpdateGradient(PixelPoint point)
    {
        if (_originalBuffer is null)
        {
            return;
        }

        PixelBuffer preview = _originalBuffer.Clone();
        Rgba first = _activeButton == MouseButtons.Right ? SecondaryColor : PrimaryColor;
        Rgba second = _activeButton == MouseButtons.Right ? PrimaryColor : SecondaryColor;
        PixelPainter.DrawLinearGradient(preview, _originalSelection, _startImage, point, first, second, _palette);
        _previewBuffer = preview;
        Invalidate();
    }

    private void UpdateLine(PixelPoint point)
    {
        if (_originalBuffer is null)
        {
            return;
        }

        PixelPoint end = (ModifierKeys & Keys.Shift) == Keys.Shift ? ConstrainAngle(point) : point;
        PixelBuffer preview = _originalBuffer.Clone();
        Rgba color = _activeButton == MouseButtons.Right ? SecondaryColor : PrimaryColor;
        PixelPainter.DrawLine(preview, _startImage, end, color, Options.BrushSize, _originalSelection);
        _previewBuffer = preview;
        Invalidate();
    }

    private void UpdateShape(PixelPoint point)
    {
        if (_originalBuffer is null)
        {
            return;
        }

        PixelRectangle bounds = ConstrainedRectangle(point, square: (ModifierKeys & Keys.Shift) == Keys.Shift);
        PixelBuffer preview = _originalBuffer.Clone();
        Rgba color = _activeButton == MouseButtons.Right ? SecondaryColor : PrimaryColor;
        PixelPainter.DrawShape(
            preview,
            bounds,
            Options.Shape,
            Options.Filled,
            color,
            _originalSelection,
            Options.BrushSize);
        _previewBuffer = preview;
        Invalidate();
    }

    private PixelPoint ConstrainAngle(PixelPoint point)
    {
        int deltaX = point.X - _startImage.X;
        int deltaY = point.Y - _startImage.Y;
        double angle = Math.Atan2(deltaY, deltaX);
        double step = Math.PI / 12;
        double constrained = Math.Round(angle / step) * step;
        int length = (int)Math.Round(Math.Sqrt(deltaX * deltaX + deltaY * deltaY));
        return new PixelPoint(
            _startImage.X + (int)Math.Round(Math.Cos(constrained) * length),
            _startImage.Y + (int)Math.Round(Math.Sin(constrained) * length));
    }

    private void UpdateMovePixels(PixelPoint point)
    {
        if (_originalBuffer is null)
        {
            return;
        }

        bool copy = (ModifierKeys & Keys.Control) == Keys.Control;
        int deltaX = point.X - _startImage.X;
        int deltaY = point.Y - _startImage.Y;
        _previewBuffer = ImageTransforms.MovePixels(_originalBuffer, _originalSelection, deltaX, deltaY, copy);
        _previewSelection = MoveSelectionMask(_originalSelection, deltaX, deltaY);
        Invalidate();
    }

    private static SelectionMask? MoveSelectionMask(SelectionMask? selection, int deltaX, int deltaY) =>
        selection is null ? null : SelectionTools.Move(selection, deltaX, deltaY);

    private void BeginMoveSelection(PixelPoint point)
    {
        if (_document.Selection is null)
        {
            return;
        }

        _startImage = point;
        _lastImage = point;
        _originalSelection = _document.Selection.Clone();
        _previewSelection = _originalSelection;
        _dragging = true;
    }

    private void UpdateMoveSelection(PixelPoint point)
    {
        if (_originalSelection is null)
        {
            return;
        }

        _previewSelection = SelectionTools.Move(
            _originalSelection,
            point.X - _startImage.X,
            point.Y - _startImage.Y);
        Invalidate();
    }

    private void BeginClone(PixelPoint point)
    {
        if (TrySetCloneSource(point))
        {
            return;
        }

        BeginCloneWithSource(point);
    }

    private bool TrySetCloneSource(PixelPoint point)
    {
        if ((ModifierKeys & Keys.Control) != Keys.Control)
        {
            return false;
        }

        _cloneSource = point;
        NotifyToolStatusChanged();
        return true;
    }

    private void BeginCloneWithSource(PixelPoint point)
    {
        if (_cloneSource is null)
        {
            NotifyToolStatusChanged();
            return;
        }

        _startImage = point;
        _lastImage = point;

        // Copies are drawn with the palette too, even where the picture has other colors.
        _originalBuffer = _palette.Apply(_document.Pixels);
        _originalSelection = _document.Selection?.Clone();
        _transaction = _document.BeginTransaction();
        _dragging = true;
        CloneLine(point, point);
    }

    private void NotifyToolStatusChanged() => ToolStatusChanged?.Invoke(this, EventArgs.Empty);

    private void CloneLine(PixelPoint start, PixelPoint end)
    {
        CloneContext? context = CreateCloneContext();
        if (context is null)
        {
            return;
        }

        PixelPoint offset = GetCloneOffset(context.CloneSource);
        int brushSize = Options.BrushSize;
        foreach (PixelPoint point in Rasterizer.Line(start, end))
        {
            CloneBrush(context, point, offset, brushSize);
        }

        context.Transaction.NotifyChanged();
    }

    private CloneContext? CreateCloneContext()
    {
        if (_transaction is not { } transaction ||
            _originalBuffer is not { } originalBuffer ||
            _cloneSource is not { } cloneSource)
        {
            return null;
        }

        return new CloneContext(transaction, originalBuffer, cloneSource);
    }

    private PixelPoint GetCloneOffset(PixelPoint cloneSource) =>
        new(_startImage.X - cloneSource.X, _startImage.Y - cloneSource.Y);

    private static void CloneBrush(
        CloneContext context,
        PixelPoint point,
        PixelPoint offset,
        int brushSize)
    {
        PixelRectangle area = PixelPainter.GetBrushArea(point, brushSize);
        for (int y = area.Top; y < area.Bottom; y++)
        {
            for (int x = area.Left; x < area.Right; x++)
            {
                ClonePixel(context, new PixelPoint(x, y), offset);
            }
        }
    }

    private static void ClonePixel(CloneContext context, PixelPoint destination, PixelPoint offset)
    {
        PixelPoint source = destination.Offset(-offset.X, -offset.Y);
        if (!CanClonePixel(context, destination, source))
        {
            return;
        }

        context.Transaction.Pixels[destination.X, destination.Y] = context.OriginalBuffer[source.X, source.Y];
    }

    private static bool CanClonePixel(CloneContext context, PixelPoint destination, PixelPoint source)
    {
        if (!context.Transaction.Pixels.Contains(destination))
        {
            return false;
        }

        if (!context.OriginalBuffer.Contains(source))
        {
            return false;
        }

        return IsCloneSelectionAllowed(context.Transaction, destination);
    }

    private static bool IsCloneSelectionAllowed(DocumentTransaction transaction, PixelPoint destination) =>
        transaction.Selection is null || transaction.Selection.Contains(destination);

    private sealed record CloneContext(
        DocumentTransaction Transaction,
        PixelBuffer OriginalBuffer,
        PixelPoint CloneSource);

    private void BeginRecolor(PixelPoint point)
    {
        if (!_document.Pixels.Contains(point))
        {
            return;
        }

        _startImage = point;
        _lastImage = point;
        _originalBuffer = _document.Pixels.Clone();
        _originalSelection = _document.Selection?.Clone();
        _transaction = _document.BeginTransaction();
        _dragging = true;
        _recolorTarget = Options.RecolorSampling == RecolorMode.SamplingSecondaryColor
            ? SecondaryColor
            : _originalBuffer[point.X, point.Y];
        ApplyRecolor();
    }

    private void UpdateRecolor()
    {
        if (_transaction is null || _recolorTarget is not { } target)
        {
            return;
        }

        Rgba replacement = _activeButton == MouseButtons.Right ? SecondaryColor : PrimaryColor;
        PixelPainter.Recolor(
            _transaction.Pixels,
            _transaction.Selection,
            target,
            replacement,
            Options.Tolerance);
        _transaction.NotifyChanged();
    }

    private void ApplyRecolor() => UpdateRecolor();

    private void PickColor(PixelPoint point, MouseButtons button)
    {
        if (!_document.Pixels.Contains(point))
        {
            return;
        }

        Rgba color = _palette.GetClosest(_document.Pixels[point.X, point.Y]);
        SetPickedColor(color, button);
        NotifyColorPicked();
    }

    private void SetPickedColor(Rgba color, MouseButtons button)
    {
        if (button == MouseButtons.Right)
        {
            _secondaryColor = color;
        }
        else
        {
            _primaryColor = color;
        }
    }

    private void NotifyColorPicked()
    {
        ColorsChanged?.Invoke(this, EventArgs.Empty);
        ToolStatusChanged?.Invoke(this, EventArgs.Empty);
    }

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

    private void FinishTransaction()
    {
        if (_transaction is not null)
        {
            _transaction.Commit();
            _transaction = null;
        }

        _originalBuffer = null;
        _originalSelection = null;
        _previewBuffer = null;
        _recolorTarget = null;
    }

    private void FinishPreview()
    {
        if (_previewBuffer is not null)
        {
            PixelBuffer preview = _previewBuffer;
            SelectionMask? selection = CurrentSelection;
            _document.Execute(transaction =>
            {
                transaction.ReplacePixels(preview);
                transaction.SetSelection(selection);
            });
        }

        _previewBuffer = null;
        _previewSelection = null;
        _originalBuffer = null;
        _originalSelection = null;
    }
}
