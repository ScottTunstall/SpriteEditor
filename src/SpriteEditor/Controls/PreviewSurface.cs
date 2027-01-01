namespace SpriteEditor.Controls;

/// <summary>A read-only, live view of a canvas's image with its own zoom, initially actual size.</summary>
public sealed class PreviewSurface : Panel
{
    private CanvasControl? _canvas;
    private EditorTool _tool;

    public PreviewSurface()
    {
        AutoScroll = true;
        BackColor = SystemColors.ControlDark;
        DoubleBuffered = true;
        ResizeRedraw = true;
    }

    public event EventHandler? ZoomChanged;

    public double Zoom { get; private set; } = 1;

    /// <summary>Shows the given canvas and follows every repaint of it, including strokes in progress.</summary>
    public void SetCanvas(CanvasControl canvas)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        Detach();
        _canvas = canvas;
        _canvas.Invalidated += OnCanvasInvalidated;
        RefreshView();
    }

    /// <summary>Lets the Zoom tool work here too; other tools do nothing in this view.</summary>
    public void SetTool(EditorTool tool)
    {
        _tool = tool;
        ShowCursor(ToolCursorState.Normal);
    }

    public void ActualSize() => SetZoom(1, ViewCenter);

    public void ZoomIn() => StepZoom(1, ViewCenter);

    public void ZoomOut() => StepZoom(-1, ViewCenter);

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_canvas is null)
        {
            return;
        }

        Rectangle bounds = GetImageBounds();
        _canvas.DrawImage(e.Graphics, bounds);
        using var border = new Pen(SystemColors.ControlDarkDark);
        e.Graphics.DrawRectangle(border, bounds.X - 1, bounds.Y - 1, bounds.Width + 1, bounds.Height + 1);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if ((ModifierKeys & Keys.Control) != Keys.Control)
        {
            base.OnMouseWheel(e);
            return;
        }

        if (e is HandledMouseEventArgs handled)
        {
            handled.Handled = true;
        }

        StepZoom(Math.Sign(e.Delta), e.Location);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        ShowCursor(e.Button == MouseButtons.Right ? ToolCursorState.PressedRight : ToolCursorState.Pressed);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        ShowCursor(ToolCursorState.Normal);
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (_tool == EditorTool.Zoom)
        {
            StepZoom(e.Button == MouseButtons.Right ? -1 : 1, e.Location);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Detach();
        }

        base.Dispose(disposing);
    }

    private void ShowCursor(ToolCursorState state) =>
        Cursor = _tool == EditorTool.Zoom ? ToolCursors.Get(_tool, state) : Cursors.Default;

    private Point ViewCenter => new(ClientSize.Width / 2, ClientSize.Height / 2);

    private Size ScaledImageSize => _canvas is null
        ? Size.Empty
        : new Size(Scale(_canvas.ImageSize.Width), Scale(_canvas.ImageSize.Height));

    private int Scale(int length) => Math.Max(1, (int)Math.Round(length * Zoom));

    private void Detach()
    {
        if (_canvas is not null)
        {
            _canvas.Invalidated -= OnCanvasInvalidated;
            _canvas = null;
        }
    }

    private void StepZoom(int direction, Point anchor)
    {
        if (direction != 0)
        {
            SetZoom(CanvasControl.NextZoom(Zoom, direction), anchor);
        }
    }

    // Keeps the image point under the anchor in place when the zoomed image is larger than the view.
    private void SetZoom(double zoom, Point anchor)
    {
        Rectangle before = GetImageBounds();
        double scale = zoom / Zoom;
        Zoom = zoom;
        RefreshView();
        AutoScrollPosition = new Point(
            (int)Math.Round((anchor.X - before.X) * scale) - anchor.X,
            (int)Math.Round((anchor.Y - before.Y) * scale) - anchor.Y);
        ZoomChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnCanvasInvalidated(object? sender, InvalidateEventArgs e) => RefreshView();

    private void RefreshView()
    {
        AutoScrollMinSize = ScaledImageSize;
        Invalidate();
    }

    // Centers an image that fits; a larger one starts at the scrolled origin.
    private Rectangle GetImageBounds()
    {
        Size image = ScaledImageSize;
        return new Rectangle(
            Math.Max(0, (ClientSize.Width - image.Width) / 2) + AutoScrollPosition.X,
            Math.Max(0, (ClientSize.Height - image.Height) / 2) + AutoScrollPosition.Y,
            image.Width,
            image.Height);
    }
}
