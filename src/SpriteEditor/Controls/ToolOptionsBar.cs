using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Controls;

/// <summary>The paint.net-like options strip for the active tool.</summary>
public sealed partial class ToolOptionsBar : ToolStrip
{
    private ToolOptions _options = new();
    private bool _showingOptions;

    // Otherwise it would not appear while the Tools or Palette window has the keyboard.
    private readonly ToolTip _toolTip = new() { ShowAlways = true };
    private readonly ToolStripLabel _brushLabel;
    private readonly NumericUpDown _brush;
    private readonly ToolStripControlHost _brushHost;
    private readonly ToolStripLabel _toleranceLabel;
    private readonly NumericUpDown _tolerance;
    private readonly ToolStripControlHost _toleranceHost;
    private readonly ToolStripLabel _shapeLabel;
    private readonly ComboBox _shape;
    private readonly ToolStripControlHost _shapeHost;
    private readonly ToolStripLabel _filledLabel;
    private readonly CheckBox _filled;
    private readonly ToolStripControlHost _filledHost;
    private readonly CheckBox _contiguous;
    private readonly ToolStripControlHost _contiguousHost;
    private EditorTool _tool;

    /// <summary>Creates the options strip for the active tool.</summary>
    public ToolOptionsBar()
    {
        GripStyle = ToolStripGripStyle.Hidden;
        Padding = new Padding(4);

        _brush = new NumericUpDown
        {
            Minimum = 1,
            Maximum = 256,
            Width = 52,
            Value = _options.BrushSize
        };
        _brush.ValueChanged += (_, _) =>
        {
            _options.BrushSize = (int)_brush.Value;
            NotifyOptionsChanged();
        };
        _brushLabel = new ToolStripLabel("Brush size");
        _brushHost = new ToolStripControlHost(_brush);

        _tolerance = new NumericUpDown
        {
            Minimum = 0,
            Maximum = 255,
            Width = 52,
            Value = _options.Tolerance
        };
        _tolerance.ValueChanged += (_, _) =>
        {
            _options.Tolerance = (int)_tolerance.Value;
            NotifyOptionsChanged();
        };
        _toleranceLabel = new ToolStripLabel("Tolerance");
        _toleranceHost = new ToolStripControlHost(_tolerance);

        _shape = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 90
        };
        _shape.Items.AddRange("Rectangle", "Ellipse");
        _shape.SelectedIndex = 0;
        _shape.SelectedIndexChanged += (_, _) =>
        {
            _options.Shape = GetShape(_shape.SelectedIndex);
            NotifyOptionsChanged();
        };
        _shapeLabel = new ToolStripLabel("Shape");
        _shapeHost = new ToolStripControlHost(_shape);

        _filled = new CheckBox { Text = "Filled", Checked = _options.Filled, AutoSize = true };
        _filled.CheckedChanged += (_, _) =>
        {
            _options.Filled = _filled.Checked;
            UpdateBrushSizeState();
            NotifyOptionsChanged();
        };
        _filledLabel = new ToolStripLabel("Fill");
        _filledHost = new ToolStripControlHost(_filled);

        _contiguous = new CheckBox { Text = "Contiguous", Checked = _options.Contiguous, AutoSize = true };
        _contiguous.CheckedChanged += (_, _) =>
        {
            _options.Contiguous = _contiguous.Checked;
            NotifyOptionsChanged();
        };
        _contiguousHost = new ToolStripControlHost(_contiguous);

        Items.AddRange(
            _brushLabel, _brushHost,
            new ToolStripSeparator(),
            _toleranceLabel, _toleranceHost,
            _shapeLabel, _shapeHost,
            _filledLabel, _filledHost,
            _contiguousHost
        );
        AddTextItems();
        DescribeItems();
        SetTool(EditorTool.Paintbrush);
    }

    private void DescribeItems()
    {
        _toolTip.Describe(_brushHost, "How wide the brush is, in pixels.", _brushLabel);
        _toolTip.Describe(
            _toleranceHost,
            "How different a colour can be and still match. 0 matches only the exact colour.",
            _toleranceLabel);
        _toolTip.Describe(_shapeHost, "The shape to draw.", _shapeLabel);
        _toolTip.Describe(
            _filledHost,
            "Ticked: draw a solid shape.\nUnticked: draw only its outline.",
            _filledLabel);
        _toolTip.Describe(
            _contiguousHost,
            "Ticked: only the connected area you click.\nUnticked, or with Shift held: that colour everywhere in the image.");
    }

    private void NotifyOptionsChanged() => NotifyUnlessShowing(OptionsChanged);

    // Showing the settings of another image also changes the controls, but then the user has not chosen anything.
    private void NotifyUnlessShowing(EventHandler? handler)
    {
        if (!_showingOptions)
        {
            handler?.Invoke(this, EventArgs.Empty);
        }
    }

    private static EditorShapeKind GetShape(int selectedIndex) =>
        selectedIndex == 1 ? EditorShapeKind.Ellipse : EditorShapeKind.Rectangle;

    public event EventHandler? OptionsChanged;

    /// <summary>Shows the settings of an image. From then on, the controls change those settings.</summary>
    /// <param name="options">The settings to show.</param>
    public void SetOptions(ToolOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _showingOptions = true;
        try
        {
            FinishTyping();
            _options = options;
            ShowDrawingOptions();
            ShowTextOptions();
        }
        finally
        {
            _showingOptions = false;
        }

        UpdateBrushSizeState();
    }

    // A typed number only counts once its box is left or read. Read it now, so that it goes to the image it was meant for.
    private void FinishTyping()
    {
        _ = _brush.Value;
        _ = _tolerance.Value;
    }

    private void ShowDrawingOptions()
    {
        _brush.Value = _options.BrushSize;
        _tolerance.Value = _options.Tolerance;
        _shape.SelectedIndex = _options.Shape == EditorShapeKind.Ellipse ? 1 : 0;
        _filled.Checked = _options.Filled;
        _contiguous.Checked = _options.Contiguous;
    }

    /// <summary>Shows only the options that belong to the chosen tool.</summary>
    /// <param name="tool">The active tool.</param>
    public void SetTool(EditorTool tool)
    {
        _tool = tool;
        bool brush = tool is EditorTool.Paintbrush or EditorTool.Eraser or EditorTool.Line or
                     EditorTool.Shapes or EditorTool.CloneStamp;
        bool tolerance = tool is EditorTool.MagicWand or EditorTool.PaintBucket;
        bool shape = tool == EditorTool.Shapes;
        bool contiguous = tool is EditorTool.MagicWand or EditorTool.PaintBucket;
        _brushLabel.Visible = brush;
        _brushHost.Visible = brush;
        _toleranceLabel.Visible = tolerance;
        _toleranceHost.Visible = tolerance;
        _shapeLabel.Visible = shape;
        _shapeHost.Visible = shape;
        _filledLabel.Visible = shape;
        _filledHost.Visible = shape;
        _contiguousHost.Visible = contiguous;
        ShowTextItems(tool == EditorTool.Text);
        UpdateBrushSizeState();
    }

    // A filled shape has no outline for the brush size to change.
    private void UpdateBrushSizeState()
    {
        bool enabled = _tool != EditorTool.Shapes || !_options.Filled;
        _brushLabel.Enabled = enabled;
        _brushHost.Enabled = enabled;
    }
}
