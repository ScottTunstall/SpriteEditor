using SpriteEditor.Core.Applications;
using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;
using SpriteEditor.Core.Selection;
using SpriteEditor.Core.Tools;

namespace SpriteEditor.Controls;

/// <summary>
/// Decides what the chosen tool does to the image when it is used at a pixel. It knows nothing about zoom, drawing,
/// or the window; the tools that only affect those (Zoom, Pan, and typing text) belong to the canvas.
/// </summary>
public sealed class CanvasToolController
{
    private readonly ImageDocument _document;
    private readonly DocumentEditor _editor;
    private readonly ToolOptions _options;
    private PixelPoint? _cloneSource;

    /// <summary>Creates the tools for an image.</summary>
    /// <param name="document">The image the tools work on.</param>
    /// <param name="editor">The commands used to edit the image.</param>
    /// <param name="options">The current tool settings.</param>
    /// <param name="palette">The colors available for drawing.</param>
    public CanvasToolController(
        ImageDocument document,
        DocumentEditor editor,
        ToolOptions options,
        ColorPalette palette)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(palette);
        _document = document;
        _editor = editor;
        _options = options;
        Palette = palette;
        SetColors(Rgba.Black, Rgba.White);
    }

    /// <summary>Raised when the Color Picker changes a drawing color.</summary>
    public event EventHandler? ColorPicked;

    public EditorTool Tool { get; private set; } = EditorTool.Paintbrush;
    public ColorPalette Palette { get; private set; }
    public Rgba PrimaryColor { get; private set; }
    public Rgba SecondaryColor { get; private set; }

    /// <summary>The drag in progress, or null if there is none.</summary>
    public DragEdit? CurrentDrag { get; private set; }

    /// <summary>Changes the tool, giving up any drag in progress.</summary>
    /// <param name="tool">The tool to use.</param>
    public void SetTool(EditorTool tool)
    {
        Cancel();
        Tool = tool;
    }

    /// <summary>Changes the colors available for drawing.</summary>
    /// <param name="palette">The palette to draw with.</param>
    public void SetPalette(ColorPalette palette)
    {
        Palette = palette ?? throw new ArgumentNullException(nameof(palette));
        SetColors(PrimaryColor, SecondaryColor);
    }

    /// <summary>Sets the drawing colors. Colors missing from the palette become the closest ones in it.</summary>
    /// <param name="primary">The primary drawing color.</param>
    /// <param name="secondary">The secondary drawing color.</param>
    public void SetColors(Rgba primary, Rgba secondary)
    {
        PrimaryColor = Palette.GetClosest(primary);
        SecondaryColor = Palette.GetClosest(secondary);
    }

    /// <summary>Uses the tool at a pixel, which either acts at once or starts a drag.</summary>
    /// <param name="point">The pixel, which may be outside the image.</param>
    /// <param name="button">The mouse button pressed.</param>
    /// <param name="modifiers">The Shift, Ctrl, and Alt keys held down.</param>
    public void Press(PixelPoint point, MouseButtons button, Keys modifiers)
    {
        Cancel();
        if (!ActAtOnce(point, button, modifiers))
        {
            CurrentDrag = CreateDrag(point, button, modifiers);
        }
    }

    /// <summary>Continues the drag in progress, if any.</summary>
    /// <param name="point">The pixel reached.</param>
    /// <param name="modifiers">The Shift, Ctrl, and Alt keys held down.</param>
    public void DragTo(PixelPoint point, Keys modifiers) =>
        CurrentDrag?.DragTo(point, GetDragModifiers(modifiers));

    /// <summary>Applies the drag in progress, if any, as one undoable action.</summary>
    /// <param name="point">The pixel where the drag ends.</param>
    /// <param name="modifiers">The Shift, Ctrl, and Alt keys held down.</param>
    public void Release(PixelPoint point, Keys modifiers)
    {
        DragEdit? drag = CurrentDrag;

        // Applying it changes the image, which would otherwise look like something else interrupting the drag.
        CurrentDrag = null;
        drag?.Commit(point, GetDragModifiers(modifiers));
    }

    /// <summary>Gives up the drag in progress, if any. The image has not been changed yet.</summary>
    public void Cancel() => CurrentDrag = null;

    private bool ActAtOnce(PixelPoint point, MouseButtons button, Keys modifiers)
    {
        if (Tool == EditorTool.CloneStamp)
        {
            return TrySetCloneSource(point, modifiers);
        }

        if (!_document.Pixels.Contains(point) || GetPixelAction(button, modifiers) is not { } action)
        {
            return false;
        }

        action(point);
        return true;
    }

    private Action<PixelPoint>? GetPixelAction(MouseButtons button, Keys modifiers)
    {
        bool contiguous = _options.Contiguous && !modifiers.HasFlag(Keys.Shift);
        return Tool switch
        {
            EditorTool.ColorPicker => point => PickColor(point, button),
            EditorTool.PaintBucket => point =>
                _editor.PaintBucket(point, GetColor(button), _options.Tolerance, contiguous),
            EditorTool.MagicWand => point =>
                _editor.SelectSimilar(point, _options.Tolerance, contiguous, GetCombineMode(button, modifiers)),
            _ => null
        };
    }

    private bool TrySetCloneSource(PixelPoint point, Keys modifiers)
    {
        if (!modifiers.HasFlag(Keys.Control))
        {
            return false;
        }

        _cloneSource = point;
        return true;
    }

    private void PickColor(PixelPoint point, MouseButtons button)
    {
        Rgba color = _document.Pixels[point.X, point.Y];
        if (button == MouseButtons.Right)
        {
            SetColors(PrimaryColor, color);
        }
        else
        {
            SetColors(color, SecondaryColor);
        }

        ColorPicked?.Invoke(this, EventArgs.Empty);
    }

    private DragEdit? CreateDrag(PixelPoint start, MouseButtons button, Keys modifiers) => Tool switch
    {
        EditorTool.Paintbrush => new BrushDrag(_document, start, GetColor(button), _options.BrushSize),
        EditorTool.Pencil => new BrushDrag(_document, start, GetColor(button), 1),
        EditorTool.Eraser => new BrushDrag(_document, start, Rgba.Transparent, _options.BrushSize),
        EditorTool.Line => new LineDrag(_document, start, GetColor(button), _options.BrushSize),
        EditorTool.Shapes => new ShapeDrag(
            _document,
            start,
            new ShapeStyle(_options.Shape, _options.Filled, GetColor(button), _options.BrushSize)),
        EditorTool.Gradient => new GradientDrag(_document, start, GetColor(button), GetOtherColor(button), Palette),
        EditorTool.CloneStamp => CreateCloneDrag(start),
        EditorTool.Recolor => CreateRecolorDrag(start, button),
        EditorTool.MovePixels => new MovePixelsDrag(_document, start),
        EditorTool.MoveSelection => CreateMoveSelectionDrag(start),
        _ => CreateSelectDrag(start, GetCombineMode(button, modifiers))
    };

    private SelectDrag? CreateSelectDrag(PixelPoint start, SelectionCombineMode mode) => Tool switch
    {
        EditorTool.RectangleSelect => new ShapeSelectDrag(_document, start, mode, EditorShapeKind.Rectangle),
        EditorTool.EllipseSelect => new ShapeSelectDrag(_document, start, mode, EditorShapeKind.Ellipse),
        EditorTool.LassoSelect => new LassoSelectDrag(_document, start, mode),
        _ => null
    };

    private CloneDrag? CreateCloneDrag(PixelPoint start) =>
        _cloneSource is { } source
            ? new CloneDrag(_document, start, source, _options.BrushSize, Palette)
            : null;

    private RecolorDrag? CreateRecolorDrag(PixelPoint start, MouseButtons button)
    {
        if (!_document.Pixels.Contains(start))
        {
            return null;
        }

        Rgba? target = _options.RecolorSampling == RecolorMode.SamplingSecondaryColor ? SecondaryColor : null;
        return new RecolorDrag(_document, start, target, GetColor(button), _options.Tolerance);
    }

    private MoveSelectionDrag? CreateMoveSelectionDrag(PixelPoint start) =>
        _document.Selection is null ? null : new MoveSelectionDrag(_document, start);

    private Rgba GetColor(MouseButtons button) => button == MouseButtons.Right ? SecondaryColor : PrimaryColor;

    private Rgba GetOtherColor(MouseButtons button) => button == MouseButtons.Right ? PrimaryColor : SecondaryColor;

    private static DragModifiers GetDragModifiers(Keys modifiers) =>
        (modifiers.HasFlag(Keys.Shift) ? DragModifiers.Constrain : DragModifiers.None) |
        (modifiers.HasFlag(Keys.Control) ? DragModifiers.Copy : DragModifiers.None);

    private static SelectionCombineMode GetCombineMode(MouseButtons button, Keys modifiers)
    {
        bool control = modifiers.HasFlag(Keys.Control);
        bool alt = modifiers.HasFlag(Keys.Alt);
        return button switch
        {
            MouseButtons.Left => GetLeftButtonMode(control, alt),
            MouseButtons.Right => GetRightButtonMode(control, alt),
            _ => SelectionCombineMode.Replace
        };
    }

    private static SelectionCombineMode GetLeftButtonMode(bool control, bool alt)
    {
        if (control)
        {
            return SelectionCombineMode.Add;
        }

        return alt ? SelectionCombineMode.Subtract : SelectionCombineMode.Replace;
    }

    private static SelectionCombineMode GetRightButtonMode(bool control, bool alt)
    {
        if (alt)
        {
            return SelectionCombineMode.Intersect;
        }

        return control ? SelectionCombineMode.InvertOverlap : SelectionCombineMode.Replace;
    }
}
