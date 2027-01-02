namespace SpriteEditor.Controls;

/// <summary>A read-only, live view of a canvas's image with its own zoom, initially actual size.</summary>
public sealed class PreviewSurface : Panel
{
    private const double MaximumZoom = 64;
    private CanvasControl? _canvas;
    private EditorTool _tool;

    /// <summary>Creates the read-only preview surface.</summary>
    public PreviewSurface()
    {
        AutoScroll = true;
        BackColor = SystemColors.ControlDark;
        DoubleBuffered = true;
        ResizeRedraw = true;
    }

    public event EventHandler? ZoomChanged;

    /// <summary>How the present image is shown.</summary>
    public PreviewState State { get; private set; } = new();

    /// <summary>Shows the given canvas and follows every repaint of it, including strokes in progress.</summary>
    /// <param name="canvas">The canvas to show.</param>
    /// <param name="state">How to show it. Zooming and scrolling change this, so that the image can be shown the same way again.</param>
    public void SetCanvas(CanvasControl canvas, PreviewState state)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(state);
        State.Scroll = new Point(-AutoScrollPosition.X, -AutoScrollPosition.Y);
        Detach();
        _canvas = canvas;
        _canvas.ImageInvalidated += OnCanvasInvalidated;
        State = state;
        RefreshView();
        AutoScrollPosition = state.Scroll;
        ZoomChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Lets the Zoom tool work here too; other tools do nothing in this view.</summary>
    public void SetTool(EditorTool tool)
    {
        _tool = tool;
        ShowCursor(ToolCursorState.Normal);
    }

    /// <summary>Shows the preview at actual pixel size.</summary>
    public void ActualSize() => SetZoom(1, ViewCentre);

    /// <summary>Fits the image to the preview, and keeps it fitted until the zoom is next changed.</summary>
    public void FitToWindow()
    {
        State.FitActive = true;
        RefreshView();
    }

    /// <summary>Increases the preview magnification.</summary>
    public void ZoomIn() => StepZoom(1, ViewCentre);

    /// <summary>Decreases the preview magnification.</summary>
    public void ZoomOut() => StepZoom(-1, ViewCentre);

    /// <summary>Draws the current image and border in the preview.</summary>
    /// <param name="e">The paint event data.</param>
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_canvas is null)
        {
            return;
        }

        Rectangle bounds = GetImageBounds();
        _canvas.DrawImage(e.Graphics, bounds, State.ShowTransparency ? null : State.Background);
        using var border = new Pen(SystemColors.ControlDarkDark);
        e.Graphics.DrawRectangle(border, bounds.X - 1, bounds.Y - 1, bounds.Width + 1, bounds.Height + 1);
    }

    /// <summary>Zooms the preview when Ctrl is held during a mouse-wheel event.</summary>
    /// <param name="e">The mouse event data.</param>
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

    /// <summary>Shows the pressed tool cursor when the preview mouse button is pressed.</summary>
    /// <param name="e">The mouse event data.</param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        ShowCursor(e.Button == MouseButtons.Right ? ToolCursorState.PressedRight : ToolCursorState.Pressed);
    }

    /// <summary>Restores the normal tool cursor when the preview mouse button is released.</summary>
    /// <param name="e">The mouse event data.</param>
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        ShowCursor(ToolCursorState.Normal);
    }

    /// <summary>Changes the preview zoom for a zoom-tool click.</summary>
    /// <param name="e">The mouse event data.</param>
    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (_tool == EditorTool.Zoom)
        {
            StepZoom(e.Button == MouseButtons.Right ? -1 : 1, e.Location);
        }
    }

    /// <summary>Fits the image again when the preview changes size.</summary>
    /// <param name="eventargs">The event data.</param>
    protected override void OnResize(EventArgs eventargs)
    {
        base.OnResize(eventargs);
        if (State.FitActive)
        {
            RefreshView();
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

    private Point ViewCentre => new(ClientSize.Width / 2, ClientSize.Height / 2);

    private Size ScaledImageSize => _canvas is null
        ? Size.Empty
        : new Size(Scale(_canvas.ImageSize.Width), Scale(_canvas.ImageSize.Height));

    private int Scale(int length) => Math.Max(1, (int)Math.Round(length * State.Zoom));

    private void Detach()
    {
        if (_canvas is not null)
        {
            _canvas.ImageInvalidated -= OnCanvasInvalidated;
            _canvas = null;
        }
    }

    private void StepZoom(int direction, Point anchor)
    {
        if (direction != 0)
        {
            SetZoom(CanvasControl.NextZoom(State.Zoom, direction), anchor);
        }
    }

    // Keeps the image point under the anchor in place when the zoomed image is larger than the view.
    private void SetZoom(double zoom, Point anchor)
    {
        Rectangle before = GetImageBounds();
        double scale = zoom / State.Zoom;
        State.FitActive = false;
        State.Zoom = zoom;
        RefreshView();
        AutoScrollPosition = new Point(
            (int)Math.Round((anchor.X - before.X) * scale) - anchor.X,
            (int)Math.Round((anchor.Y - before.Y) * scale) - anchor.Y);
        ZoomChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Refreshes the preview when the canvas image changes.</summary>
    /// <param name="sender">The canvas that raised the event.</param>
    /// <param name="e">The event data.</param>
    private void OnCanvasInvalidated(object? sender, EventArgs e) => RefreshView();

    private void RefreshView()
    {
        // A fitted image never needs scroll bars, and they would take up some of the space it should fill.
        AutoScrollMinSize = State.FitActive ? Size.Empty : ScaledImageSize;
        if (State.FitActive)
        {
            UpdateFit();
        }

        Invalidate();
    }

    private void UpdateFit()
    {
        // Leave room for the one-pixel border around the image.
        int width = ClientSize.Width - 2;
        int height = ClientSize.Height - 2;
        if (_canvas is null || Math.Min(width, height) <= 0)
        {
            return;
        }

        double fit = Math.Min((double)width / _canvas.ImageSize.Width, (double)height / _canvas.ImageSize.Height);
        State.Zoom = Math.Min(fit, MaximumZoom);
        ZoomChanged?.Invoke(this, EventArgs.Empty);
    }

    // Centres an image that fits; a larger one starts at the scrolled origin.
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
