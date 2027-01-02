using System.Drawing.Drawing2D;
using SpriteEditor.Core.Applications;
using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.History;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;
using SpriteEditor.Core.Selection;
using SpriteEditor.Infrastructure;

namespace SpriteEditor.Controls;

/// <summary>Displays a document and owns view state; mouse tools are implemented in the other partial.</summary>
public sealed partial class CanvasControl : Control
{
    private const int RulerThickness = 20;
    private const int RulerInterval = 8;
    private const int CheckerboardTileSize = 8;
    private const int OutlineInterval = 50;
    private static readonly double[] ZoomSteps = [0.05, 0.1, 0.25, 0.5, 0.75, 1, 2, 3, 4, 6, 8, 12, 16, 24, 32, 48, 64];

    private readonly ImageDocument _document;
    private readonly DocumentEditor _editor;
    private readonly SelectionRenderer _selectionRenderer = new();
    private readonly System.Windows.Forms.Timer _outlineTimer = new() { Interval = OutlineInterval };
    private bool _advancingOutline;
    private Bitmap? _bitmap;
    private PixelBuffer? _bitmapSource;
    private PixelBuffer? _previewBuffer;
    private SelectionMask? _previewSelection;
    private EditorTool _tool = EditorTool.Paintbrush;
    private ColorPalette _palette;
    private Rgba _primaryColor;
    private Rgba _secondaryColor;
    private double _zoom = 1;
    private double _previousZoom = 1;
    private PointF _pan;
    private bool _fitActive;
    private bool _rulersVisible = true;
    private bool _pixelGridVisible = true;
    private bool _spacePressed;
    private bool _panning;
    private Point _panStartClient;
    private PointF _panStart;
    private bool _dragging;
    private MouseButtons _activeButton;
    private PixelPoint _startImage;
    private PixelPoint _lastImage;
    private Point _startClient;
    private DocumentTransaction? _transaction;
    private PixelBuffer? _originalBuffer;
    private SelectionMask? _originalSelection;
    private SelectionCombineMode _selectionMode;
    private PixelPoint? _cloneSource;
    private Rgba? _recolorTarget;
    private List<PixelPoint> _lassoPoints = new();
    private Rectangle _zoomRectangle;
    private PixelPoint? _cursorPosition;

    /// <summary>Creates a canvas for an image, its editing commands, and its tool settings.</summary>
    /// <param name="document">The image to display and edit.</param>
    /// <param name="editor">The commands used to edit the image.</param>
    /// <param name="options">The current tool settings.</param>
    /// <param name="palette">The colors available for drawing.</param>
    public CanvasControl(ImageDocument document, DocumentEditor editor, ToolOptions options, ColorPalette palette)
    {
        _document = document ?? throw new ArgumentNullException(nameof(document));
        _editor = editor ?? throw new ArgumentNullException(nameof(editor));
        Options = options ?? throw new ArgumentNullException(nameof(options));
        ArgumentNullException.ThrowIfNull(palette);
        _palette = palette;
        _primaryColor = palette.GetClosest(Rgba.Black);
        _secondaryColor = palette.GetClosest(Rgba.White);
        SetStyle(
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.Selectable |
            ControlStyles.UserPaint,
            true);
        BackColor = SystemColors.ControlDark;
        RefreshCursor();
        _outlineTimer.Tick += (_, _) => AdvanceOutline();
        _caretTimer.Tick += (_, _) => BlinkCaret();
        AttachDocument();
    }

    public event EventHandler? CursorMoved;
    public event EventHandler? ZoomChanged;
    public event EventHandler? ColorsChanged;
    public event EventHandler? ToolStatusChanged;

    /// <summary>Raised when the image may look different, but not when only the selection outline moves.</summary>
    public event EventHandler? ImageInvalidated;

    public ImageDocument Document => _document;
    private ToolOptions Options { get; }
    public EditorTool Tool => _tool;
    public ColorPalette Palette => _palette;
    public Rgba PrimaryColor => _primaryColor;
    public Rgba SecondaryColor => _secondaryColor;
    public double Zoom => _zoom;
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool RulersVisible
    {
        get => _rulersVisible;
        set
        {
            if (_rulersVisible == value)
            {
                return;
            }

            _rulersVisible = value;
            Invalidate();
        }
    }

    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool PixelGridVisible
    {
        get => _pixelGridVisible;
        set
        {
            _pixelGridVisible = value;
            Invalidate();
        }
    }

    public PixelPoint? CursorPosition => _cursorPosition;

    /// <summary>Changes the active editing tool.</summary>
    /// <param name="tool">The tool to use.</param>
    public void SetTool(EditorTool tool)
    {
        if (_tool == tool)
        {
            return;
        }

        FinishText();
        CancelActiveOperation();
        HideKeyboardCursor();
        _tool = tool;
        RefreshCursor();
        Invalidate();
        ToolStatusChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Changes the colors available for drawing. The image itself stays as it is.</summary>
    /// <param name="palette">The palette to draw with.</param>
    public void SetPalette(ColorPalette palette)
    {
        _palette = palette ?? throw new ArgumentNullException(nameof(palette));
        SetColors(_primaryColor, _secondaryColor);
    }

    /// <summary>Sets the colors used by painting tools. Colors missing from the palette become the closest ones in it.</summary>
    /// <param name="primary">The primary drawing color.</param>
    /// <param name="secondary">The secondary drawing color.</param>
    public void SetColors(Rgba primary, Rgba secondary)
    {
        _primaryColor = _palette.GetClosest(primary);
        _secondaryColor = _palette.GetClosest(secondary);
        RefreshText();
    }

    /// <summary>Increases the image magnification.</summary>
    public void ZoomIn() => SetZoomCore(NextZoom(_zoom, direction: 1), fit: false);

    /// <summary>Decreases the image magnification.</summary>
    public void ZoomOut() => SetZoomCore(NextZoom(_zoom, direction: -1), fit: false);

    /// <summary>Sets the image magnification.</summary>
    /// <param name="zoom">The requested magnification, where 1 means actual size.</param>
    public void SetZoom(double zoom) => SetZoomCore(zoom, fit: false);

    /// <summary>Shows the image at its actual pixel size.</summary>
    public void ActualSize()
    {
        _pan = PointF.Empty;
        SetZoomCore(1, fit: false);
    }

    /// <summary>Magnifies or reduces the image to fit the available canvas.</summary>
    public void FitToWindow()
    {
        if (!_fitActive)
        {
            _previousZoom = _zoom;
        }

        _pan = PointF.Empty;
        Rectangle content = ContentRectangle;
        if (content.Width <= 0 || content.Height <= 0)
        {
            // Tab layout can temporarily report a zero-sized canvas. Fit again on resize.
            _fitActive = true;
            return;
        }

        double fit = CalculateFit(new PixelRectangle(0, 0, _document.Pixels.Width, _document.Pixels.Height));
        SetZoomCore(fit, fit: true);
    }

    /// <summary>Switches between fitting the window and the previous magnification.</summary>
    public void ToggleFitToWindow()
    {
        if (_fitActive)
        {
            SetZoomCore(_previousZoom, fit: false);
            return;
        }

        FitToWindow();
    }

    /// <summary>Magnifies the image so the current selection fills the canvas.</summary>
    public void ZoomToSelection()
    {
        PixelRectangle? bounds = GetSelectionBounds();
        if (bounds is null || bounds.Value.IsEmpty)
        {
            return;
        }

        _pan = PointF.Empty;
        SetZoomCore(CalculateFit(bounds.Value), fit: false);
        CenterOn(bounds.Value);
    }

    private SelectionMask? CurrentSelection => _previewSelection ?? _document.Selection;

    private PixelRectangle? GetSelectionBounds() => CurrentSelection?.GetBounds();

    private PixelPoint ViewToImage(Point point)
    {
        PointF origin = ImageOrigin;
        return new PixelPoint(
            (int)Math.Floor((point.X - origin.X) / _zoom),
            (int)Math.Floor((point.Y - origin.Y) / _zoom));
    }

    /// <summary>Builds the text shown in the status bar.</summary>
    /// <returns>The current tool, cursor, and selection status.</returns>
    public string GetStatusText()
    {
        string coordinates = GetCoordinatesText(_cursorPosition);
        if (_dragging)
        {
            return GetDraggingStatusText();
        }

        string selectionText = GetSelectionText(CurrentSelection);
        return $"{ToolCatalog.Get(_tool).Name}: {ToolCatalog.Get(_tool).Help}{coordinates}{selectionText}";
    }

    private static string GetCoordinatesText(PixelPoint? cursorPosition) =>
        cursorPosition is { } point ? $" ({point.X}, {point.Y})" : string.Empty;

    private string GetDraggingStatusText() =>
        _tool switch
        {
            EditorTool.MovePixels or EditorTool.MoveSelection => $"Moving selection{PixelsText()}",
            EditorTool.Gradient => "Drag to define the gradient",
            EditorTool.Line => "Drag to draw a line; Shift constrains the angle",
            EditorTool.Shapes => "Drag to draw a shape; Shift constrains proportions",
            EditorTool.Zoom => "Drag a rectangle to zoom",
            EditorTool.Pan => "Panning",
            _ => ToolCatalog.Get(_tool).Help
        };

    private static string GetSelectionText(SelectionMask? selection) =>
        selection is null ? string.Empty : $" | Selection: {selection.Count} px";

    /// <summary>Fits the image again when the canvas size changes.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (_fitActive)
        {
            FitToWindow();
        }

        Invalidate();
    }

    /// <summary>Draws the canvas image, selection, grid, rulers, and active operation.</summary>
    /// <param name="e">The paint event data.</param>
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.Clear(BackColor);
        RectangleF imageRectangle = GetImageRectangle();
        DrawImage(e.Graphics, imageRectangle);
        DrawSelectionTint(e.Graphics);
        DrawPixelGridIfVisible(e.Graphics, imageRectangle);
        DrawZoomRectangleIfNeeded(e.Graphics);
        using var border = new Pen(SystemColors.ControlDarkDark);
        e.Graphics.DrawRectangle(border, Rectangle.Round(imageRectangle));
        DrawSelectionOutline(e.Graphics);
        DrawKeyboardCursor(e.Graphics);
        DrawTextEditor(e.Graphics);
        DrawRulersIfVisible(e.Graphics, imageRectangle);
    }

    /// <summary>Size in pixels of the image as currently shown, including any operation in progress.</summary>
    public Size ImageSize => new(GetPaintBuffer().Width, GetPaintBuffer().Height);

    /// <summary>Draws the image as currently shown, including any operation in progress, over a checkerboard.</summary>
    public void DrawImage(Graphics graphics, RectangleF bounds)
    {
        ArgumentNullException.ThrowIfNull(graphics);
        DrawCheckerboard(graphics, bounds);
        Bitmap bitmap = GetBitmap(GetPaintBuffer());
        GraphicsState state = graphics.Save();
        graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
        graphics.PixelOffsetMode = PixelOffsetMode.Half;
        graphics.SmoothingMode = SmoothingMode.None;
        graphics.CompositingMode = CompositingMode.SourceOver;
        graphics.DrawImage(bitmap, bounds);
        graphics.Restore(state);
    }

    private PixelBuffer GetPaintBuffer() => _previewBuffer ?? _document.Pixels;

    private void DrawPixelGridIfVisible(Graphics graphics, RectangleF rectangle)
    {
        if (!_pixelGridVisible)
        {
            return;
        }

        if (_zoom < 2)
        {
            return;
        }

        DrawPixelGrid(graphics, rectangle);
    }

    private void DrawZoomRectangleIfNeeded(Graphics graphics)
    {
        if (!_dragging)
        {
            return;
        }

        if (_tool != EditorTool.Zoom)
        {
            return;
        }

        if (_zoomRectangle.IsEmpty)
        {
            return;
        }

        using var pen = new Pen(SystemColors.Highlight, 1);
        graphics.DrawRectangle(pen, _zoomRectangle);
    }

    private void DrawRulersIfVisible(Graphics graphics, RectangleF rectangle)
    {
        if (!_rulersVisible)
        {
            return;
        }

        DrawRulers(graphics, rectangle);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _outlineTimer.Dispose();
            DiscardText();
            _caretTimer.Dispose();
            CancelActiveOperation();
            _document.Changed -= OnDocumentChanged;
            _document.SelectionChanged -= OnSelectionChanged;
            ResetBitmap();
        }

        base.Dispose(disposing);
    }

    private void AttachDocument()
    {
        _document.Changed += OnDocumentChanged;
        _document.SelectionChanged += OnSelectionChanged;
    }

    /// <summary>Refreshes the canvas when the document image or history changes.</summary>
    /// <param name="sender">The document that raised the event.</param>
    /// <param name="e">The event data.</param>
    private void OnDocumentChanged(object? sender, EventArgs e)
    {
        DiscardText();
        ResetBitmap();
        Invalidate();
        ToolStatusChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Refreshes the canvas when the document selection changes.</summary>
    /// <param name="sender">The document that raised the event.</param>
    /// <param name="e">The event data.</param>
    private void OnSelectionChanged(object? sender, EventArgs e)
    {
        Invalidate();
        ToolStatusChanged?.Invoke(this, EventArgs.Empty);
    }

    private Rectangle ContentRectangle
    {
        get
        {
            int left = _rulersVisible ? RulerThickness : 0;
            int top = _rulersVisible ? RulerThickness : 0;
            return new Rectangle(
                left,
                top,
                Math.Max(0, ClientSize.Width - left),
                Math.Max(0, ClientSize.Height - top));
        }
    }

    private PointF ImageOrigin
    {
        get
        {
            Rectangle content = ContentRectangle;
            return new PointF(
                content.X + (content.Width - _document.Pixels.Width * (float)_zoom) / 2 + _pan.X,
                content.Y + (content.Height - _document.Pixels.Height * (float)_zoom) / 2 + _pan.Y);
        }
    }

    private RectangleF GetImageRectangle()
    {
        PointF origin = ImageOrigin;
        return new RectangleF(origin.X, origin.Y, _document.Pixels.Width * (float)_zoom, _document.Pixels.Height * (float)_zoom);
    }

    private double CalculateFit(PixelRectangle bounds)
    {
        Rectangle content = ContentRectangle;
        double availableWidth = Math.Max(1, content.Width);
        double availableHeight = Math.Max(1, content.Height);
        return Math.Clamp(Math.Min(availableWidth / bounds.Width, availableHeight / bounds.Height), 0.05, 64);
    }

    private void CenterOn(PixelRectangle bounds)
    {
        Rectangle content = ContentRectangle;
        double centerX = bounds.X + bounds.Width / 2.0;
        double centerY = bounds.Y + bounds.Height / 2.0;
        float baseX = content.X + (content.Width - _document.Pixels.Width * (float)_zoom) / 2;
        float baseY = content.Y + (content.Height - _document.Pixels.Height * (float)_zoom) / 2;
        _pan = new PointF(
            (float)(content.X + content.Width / 2.0 - baseX - centerX * _zoom),
            (float)(content.Y + content.Height / 2.0 - baseY - centerY * _zoom));
        Invalidate();
    }

    private void SetZoomCore(double value, bool fit)
    {
        _zoom = Math.Clamp(value, 0.05, 64);
        _fitActive = fit;
        ZoomChanged?.Invoke(this, EventArgs.Empty);
        ToolStatusChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }

    internal static double NextZoom(double current, int direction) =>
        direction > 0 ? NextZoomUp(current) : NextZoomDown(current);

    private static double NextZoomUp(double current) =>
        ZoomSteps.Where(step => step > current + 0.0001).DefaultIfEmpty(current).First();

    private static double NextZoomDown(double current) =>
        ZoomSteps.Where(step => step < current - 0.0001).DefaultIfEmpty(current).Last();

    private static void DrawCheckerboard(Graphics graphics, RectangleF rectangle)
    {
        if (IsCheckerboardHidden(rectangle))
        {
            return;
        }

        GraphicsState state = graphics.Save();
        try
        {
            graphics.SetClip(rectangle, CombineMode.Intersect);

            // Draw only the visible tiles; a zoomed image can extend far beyond the view.
            RectangleF visible = graphics.VisibleClipBounds;
            using var light = new SolidBrush(Color.FromArgb(238, 238, 238));
            using var dark = new SolidBrush(Color.FromArgb(198, 198, 198));
            for (float y = FirstVisibleTile(rectangle.Top, visible.Top); y < visible.Bottom; y += CheckerboardTileSize)
            {
                DrawCheckerboardRow(graphics, rectangle, visible, y, light, dark);
            }
        }
        finally
        {
            graphics.Restore(state);
        }
    }

    private static float FirstVisibleTile(float imageStart, float visibleStart) =>
        imageStart + MathF.Floor(Math.Max(0, visibleStart - imageStart) / CheckerboardTileSize) * CheckerboardTileSize;

    private static bool IsCheckerboardHidden(RectangleF rectangle) =>
        rectangle.IsEmpty || rectangle.Width <= 0 || rectangle.Height <= 0;

    private static void DrawCheckerboardRow(
        Graphics graphics,
        RectangleF rectangle,
        RectangleF visible,
        float y,
        Brush light,
        Brush dark)
    {
        for (float x = FirstVisibleTile(rectangle.Left, visible.Left); x < visible.Right; x += CheckerboardTileSize)
        {
            bool alternate = ((int)((x - rectangle.Left) / CheckerboardTileSize) +
                              (int)((y - rectangle.Top) / CheckerboardTileSize)) % 2 == 0;
            graphics.FillRectangle(alternate ? light : dark, x, y, CheckerboardTileSize, CheckerboardTileSize);
        }
    }

    private Bitmap GetBitmap(PixelBuffer buffer)
    {
        if (_bitmap is null || !ReferenceEquals(_bitmapSource, buffer) || _previewBuffer is not null)
        {
            ResetBitmap();
            _bitmap = ImageFileService.ToBitmap(buffer);
            _bitmapSource = buffer;
        }

        return _bitmap;
    }

    private void ResetBitmap()
    {
        _bitmap?.Dispose();
        _bitmap = null;
        _bitmapSource = null;
    }

    private SelectionMask? VisibleSelection => CurrentSelection is { Count: > 0 } selection ? selection : null;

    // Like paint.net, tint only while a selection tool is active so colors stay accurate for painting.
    private void DrawSelectionTint(Graphics graphics)
    {
        if (VisibleSelection is { } selection && (IsSelectionTool(_tool) || _tool == EditorTool.MoveSelection))
        {
            _selectionRenderer.DrawTint(graphics, selection, ImageOrigin, _zoom);
        }
    }

    private void DrawSelectionOutline(Graphics graphics)
    {
        SelectionMask? selection = VisibleSelection;
        _outlineTimer.Enabled = selection is not null;
        if (selection is null)
        {
            return;
        }

        long started = Environment.TickCount64;
        _selectionRenderer.DrawOutline(graphics, selection, ImageOrigin, _zoom);

        // Animate a very intricate outline more slowly so drawing it leaves time for everything else.
        int elapsed = (int)(Environment.TickCount64 - started);
        _outlineTimer.Interval = Math.Max(OutlineInterval, elapsed * 5);
    }

    private void AdvanceOutline()
    {
        // Painting starts the timer again when this canvas is next shown.
        if (!Visible)
        {
            _outlineTimer.Stop();
            return;
        }

        _selectionRenderer.Advance();
        _advancingOutline = true;
        Invalidate();
        _advancingOutline = false;
    }

    /// <summary>Raises the image-invalidated event when the canvas needs repainting.</summary>
    /// <param name="e">The invalidate event data.</param>
    protected override void OnInvalidated(InvalidateEventArgs e)
    {
        base.OnInvalidated(e);
        if (!_advancingOutline)
        {
            ImageInvalidated?.Invoke(this, EventArgs.Empty);
        }
    }

    private void DrawPixelGrid(Graphics graphics, RectangleF rectangle)
    {
        GraphicsState state = graphics.Save();
        try
        {
            graphics.SetClip(rectangle);
            using var pen = new Pen(Color.FromArgb(70, 0, 0, 0), 1);
            for (int x = 0; x <= _document.Pixels.Width; x++)
            {
                float viewX = ImageOrigin.X + x * (float)_zoom;
                graphics.DrawLine(pen, viewX, rectangle.Top, viewX, rectangle.Bottom);
            }

            for (int y = 0; y <= _document.Pixels.Height; y++)
            {
                float viewY = ImageOrigin.Y + y * (float)_zoom;
                graphics.DrawLine(pen, rectangle.Left, viewY, rectangle.Right, viewY);
            }
        }
        finally
        {
            graphics.Restore(state);
        }
    }

    private void DrawRulers(Graphics graphics, RectangleF imageRectangle)
    {
        using var background = new SolidBrush(SystemColors.ControlLight);
        using var pen = new Pen(SystemColors.ControlDarkDark);
        graphics.FillRectangle(background, 0, 0, ClientSize.Width, RulerThickness);
        graphics.FillRectangle(background, 0, 0, RulerThickness, ClientSize.Height);
        graphics.DrawLine(pen, 0, RulerThickness, ClientSize.Width, RulerThickness);
        graphics.DrawLine(pen, RulerThickness, 0, RulerThickness, ClientSize.Height);
        DrawHorizontalRulers(graphics, pen, imageRectangle);
        DrawVerticalRulers(graphics, pen, imageRectangle);
    }

    private void DrawHorizontalRulers(Graphics graphics, Pen pen, RectangleF imageRectangle)
    {
        for (int x = 0; x <= _document.Pixels.Width; x += RulerInterval)
        {
            float viewX = imageRectangle.Left + x * (float)_zoom;
            if (IsRulerPositionHidden(viewX, ClientSize.Width))
            {
                continue;
            }

            graphics.DrawLine(pen, viewX, RulerThickness - 7, viewX, RulerThickness);
            graphics.DrawString(x.ToString(), Font, SystemBrushes.ControlText, viewX + 2, 2);
        }
    }

    private void DrawVerticalRulers(Graphics graphics, Pen pen, RectangleF imageRectangle)
    {
        for (int y = 0; y <= _document.Pixels.Height; y += RulerInterval)
        {
            float viewY = imageRectangle.Top + y * (float)_zoom;
            if (IsRulerPositionHidden(viewY, ClientSize.Height))
            {
                continue;
            }

            graphics.DrawLine(pen, RulerThickness - 7, viewY, RulerThickness, viewY);
            graphics.DrawString(y.ToString(), Font, SystemBrushes.ControlText, 2, viewY + 2);
        }
    }

    private static bool IsRulerPositionHidden(float view, int clientLength) =>
        view < RulerThickness || view > clientLength;

    private string PixelsText() => $" {_startImage.X}, {_startImage.Y} -> {_lastImage.X}, {_lastImage.Y}";

    private void CancelActiveOperation()
    {
        if (_transaction is not null)
        {
            _transaction.Cancel();
            _transaction = null;
        }

        _previewBuffer = null;
        _previewSelection = null;
        _originalBuffer = null;
        _originalSelection = null;
        _dragging = false;
        _panning = false;
        _zoomRectangle = Rectangle.Empty;
        _lassoPoints.Clear();
        _recolorTarget = null;
        ResetBitmap();
        Invalidate();
    }
}
