using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Controls;

/// <summary>The paint.net-like options strip for the active tool.</summary>
public sealed partial class ToolOptionsBar : ToolStrip
{
    private readonly ToolOptions _options = new();

    // Otherwise it would not appear while the Tools or Palette window has the keyboard.
    private readonly ToolTip _toolTip = new() { ShowAlways = true };
    private readonly ToolStripLabel _brushLabel;
    private readonly ToolStripControlHost _brushHost;
    private readonly ToolStripLabel _toleranceLabel;
    private readonly ToolStripControlHost _toleranceHost;
    private readonly ToolStripLabel _shapeLabel;
    private readonly ToolStripControlHost _shapeHost;
    private readonly ToolStripLabel _filledLabel;
    private readonly ToolStripControlHost _filledHost;
    private readonly ToolStripControlHost _contiguousHost;
    private readonly ToolStripLabel _recolorLabel;
    private readonly ToolStripControlHost _recolorHost;
    private EditorTool _tool;

    /// <summary>Creates the options strip for the active tool.</summary>
    public ToolOptionsBar()
    {
        GripStyle = ToolStripGripStyle.Hidden;
        Padding = new Padding(4);

        var brush = new NumericUpDown
        {
            Minimum = 1,
            Maximum = 256,
            Width = 52,
            Value = _options.BrushSize
        };
        brush.ValueChanged += (_, _) =>
        {
            _options.BrushSize = (int)brush.Value;
            NotifyOptionsChanged();
        };
        _brushLabel = new ToolStripLabel("Brush size");
        _brushHost = new ToolStripControlHost(brush);

        var tolerance = new NumericUpDown
        {
            Minimum = 0,
            Maximum = 255,
            Width = 52,
            Value = _options.Tolerance
        };
        tolerance.ValueChanged += (_, _) =>
        {
            _options.Tolerance = (int)tolerance.Value;
            NotifyOptionsChanged();
        };
        _toleranceLabel = new ToolStripLabel("Tolerance");
        _toleranceHost = new ToolStripControlHost(tolerance);

        var shape = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 90
        };
        shape.Items.AddRange("Rectangle", "Ellipse");
        shape.SelectedIndex = 0;
        shape.SelectedIndexChanged += (_, _) =>
        {
            _options.Shape = GetShape(shape.SelectedIndex);
            NotifyOptionsChanged();
        };
        _shapeLabel = new ToolStripLabel("Shape");
        _shapeHost = new ToolStripControlHost(shape);

        var filled = new CheckBox { Text = "Filled", Checked = _options.Filled, AutoSize = true };
        filled.CheckedChanged += (_, _) =>
        {
            _options.Filled = filled.Checked;
            UpdateBrushSizeState();
            NotifyOptionsChanged();
        };
        _filledLabel = new ToolStripLabel("Fill");
        _filledHost = new ToolStripControlHost(filled);

        var contiguous = new CheckBox { Text = "Contiguous", Checked = _options.Contiguous, AutoSize = true };
        contiguous.CheckedChanged += (_, _) =>
        {
            _options.Contiguous = contiguous.Checked;
            NotifyOptionsChanged();
        };
        _contiguousHost = new ToolStripControlHost(contiguous);

        var recolor = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 145
        };
        recolor.Items.AddRange("Sampling once", "Sampling secondary color");
        recolor.SelectedIndex = 0;
        recolor.SelectedIndexChanged += (_, _) =>
        {
            _options.RecolorSampling = GetRecolorMode(recolor.SelectedIndex);
            NotifyOptionsChanged();
        };
        _recolorLabel = new ToolStripLabel("Recolor");
        _recolorHost = new ToolStripControlHost(recolor);

        Items.AddRange(
            _brushLabel, _brushHost,
            new ToolStripSeparator(),
            _toleranceLabel, _toleranceHost,
            _shapeLabel, _shapeHost,
            _filledLabel, _filledHost,
            _contiguousHost,
            _recolorLabel, _recolorHost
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
            "How different a color can be and still match. 0 matches only the exact color.",
            _toleranceLabel);
        _toolTip.Describe(_shapeHost, "The shape to draw.", _shapeLabel);
        _toolTip.Describe(
            _filledHost,
            "Ticked: draw a solid shape.\nUnticked: draw only its outline.",
            _filledLabel);
        _toolTip.Describe(
            _contiguousHost,
            "Ticked: only the connected area you click.\nUnticked, or with Shift held: that color everywhere in the image.");
        _toolTip.Describe(
            _recolorHost,
            "Sampling once: replace the color you click.\nSampling secondary color: always replace your secondary color.",
            _recolorLabel);
    }

    private void NotifyOptionsChanged() => OptionsChanged?.Invoke(this, EventArgs.Empty);

    private static EditorShapeKind GetShape(int selectedIndex) =>
        selectedIndex == 1 ? EditorShapeKind.Ellipse : EditorShapeKind.Rectangle;

    private static RecolorMode GetRecolorMode(int selectedIndex) =>
        selectedIndex == 1 ? RecolorMode.SamplingSecondaryColor : RecolorMode.SamplingOnce;

    public ToolOptions Options => _options;
    public event EventHandler? OptionsChanged;

    /// <summary>Shows only the options that belong to the chosen tool.</summary>
    /// <param name="tool">The active tool.</param>
    public void SetTool(EditorTool tool)
    {
        _tool = tool;
        bool brush = tool is EditorTool.Paintbrush or EditorTool.Eraser or EditorTool.Line or
                     EditorTool.Shapes or EditorTool.CloneStamp;
        bool tolerance = tool is EditorTool.MagicWand or EditorTool.PaintBucket or EditorTool.Recolor;
        bool shape = tool == EditorTool.Shapes;
        bool recolor = tool == EditorTool.Recolor;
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
        _recolorLabel.Visible = recolor;
        _recolorHost.Visible = recolor;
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
