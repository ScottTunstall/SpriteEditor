using SpriteEditor.Controls;
using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Dialogs;

/// <summary>Asks the user for the size and background of a new image.</summary>
public sealed class NewImageDialog : Form
{
    private readonly NumericUpDown _width = new();
    private readonly NumericUpDown _height = new();
    private readonly ComboBox _background = new();

    /// <summary>Creates the new-image dialog.</summary>
    /// <param name="defaultWidth">The initial image width.</param>
    /// <param name="defaultHeight">The initial image height.</param>
    public NewImageDialog(int defaultWidth = 32, int defaultHeight = 32)
    {
        Text = "New Image";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        MaximizeBox = false;
        ClientSize = new Size(280, 160);
        var layout = CreateLayout(4);
        ConfigureDimension(_width, defaultWidth);
        ConfigureDimension(_height, defaultHeight);
        _background.Dock = DockStyle.Fill;
        _background.DropDownStyle = ComboBoxStyle.DropDownList;
        _background.Items.AddRange("White", "Transparent", "Black");
        _background.SelectedIndex = 0;
        layout.Controls.Add(CreateLabel("Width"), 0, 0);
        layout.Controls.Add(_width, 1, 0);
        layout.Controls.Add(CreateLabel("Height"), 0, 1);
        layout.Controls.Add(_height, 1, 1);
        layout.Controls.Add(CreateLabel("Background"), 0, 2);
        layout.Controls.Add(_background, 1, 2);
        AddButtons(layout, 3, out Button ok, out Button cancel);
        Controls.Add(layout);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    public int ImageWidth => (int)_width.Value;
    public int ImageHeight => (int)_height.Value;
    public Rgba Background => _background.SelectedIndex switch
    {
        1 => Rgba.Transparent,
        2 => Rgba.Black,
        _ => Rgba.White
    };

    private static TableLayoutPanel CreateLayout(int rows)
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = rows,
            Padding = new Padding(10)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int index = 0; index < rows - 1; index++)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        }

        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        return layout;
    }

    private static Label CreateLabel(string text) => new()
    {
        Text = text,
        TextAlign = ContentAlignment.MiddleLeft,
        Dock = DockStyle.Fill
    };

    private static void ConfigureDimension(NumericUpDown control, int value)
    {
        control.Minimum = 1;
        control.Maximum = 16384;
        control.Value = value;
        control.Dock = DockStyle.Fill;
    }

    private static void AddButtons(TableLayoutPanel layout, int row, out Button ok, out Button cancel)
    {
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        ok = new Button { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true };
        cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };
        buttons.Controls.Add(ok);
        buttons.Controls.Add(cancel);
        layout.Controls.Add(buttons, 0, row);
        layout.SetColumnSpan(buttons, 2);
    }
}

/// <summary>Asks the user for new image dimensions.</summary>
public sealed class ResizeDialog : Form
{
    private readonly NumericUpDown _width = new();
    private readonly NumericUpDown _height = new();
    private readonly CheckBox _maintainAspect = new();
    private readonly ToolTip _toolTip = new();
    private readonly int _originalWidth;
    private readonly int _originalHeight;
    private bool _updating;

    /// <summary>Creates the resize dialog using the current image dimensions.</summary>
    /// <param name="currentWidth">The current image width.</param>
    /// <param name="currentHeight">The current image height.</param>
    public ResizeDialog(int currentWidth, int currentHeight)
    {
        _originalWidth = currentWidth;
        _originalHeight = currentHeight;
        Text = "Resize Image";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(300, 180);
        ConfigureDimension(_width, currentWidth);
        ConfigureDimension(_height, currentHeight);
        _maintainAspect.Text = "Maintain aspect ratio";
        _maintainAspect.Checked = true;
        _maintainAspect.AutoSize = true;
        _toolTip.Describe(
            _maintainAspect,
            "Ticked: changing the width or height changes the other to match, so the image is not stretched.");
        _width.ValueChanged += (_, _) => UpdateOtherDimension(widthChanged: true);
        _height.ValueChanged += (_, _) => UpdateOtherDimension(widthChanged: false);
        var layout = CreateLayout(4);
        layout.Controls.Add(CreateLabel("Width"), 0, 0);
        layout.Controls.Add(_width, 1, 0);
        layout.Controls.Add(CreateLabel("Height"), 0, 1);
        layout.Controls.Add(_height, 1, 1);
        layout.Controls.Add(_maintainAspect, 0, 2);
        layout.SetColumnSpan(_maintainAspect, 2);
        AddButtons(layout, 3, out Button ok, out Button cancel);
        Controls.Add(layout);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    public int ImageWidth => (int)_width.Value;
    public int ImageHeight => (int)_height.Value;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _toolTip.Dispose();
        }

        base.Dispose(disposing);
    }

    private void UpdateOtherDimension(bool widthChanged)
    {
        if (!ShouldUpdateOtherDimension())
        {
            return;
        }

        _updating = true;
        try
        {
            NumericUpDown target = GetOtherDimensionTarget(widthChanged);
            target.Value = ClampDimension(GetOtherDimensionValue(widthChanged), target);
        }
        finally
        {
            _updating = false;
        }
    }

    private bool ShouldUpdateOtherDimension() =>
        !_updating && _maintainAspect.Checked;

    private double GetOtherDimensionValue(bool widthChanged) =>
        widthChanged
            ? (double)_width.Value * _originalHeight / _originalWidth
            : (double)_height.Value * _originalWidth / _originalHeight;

    private NumericUpDown GetOtherDimensionTarget(bool widthChanged) =>
        widthChanged ? _height : _width;

    private static TableLayoutPanel CreateLayout(int rows)
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = rows,
            Padding = new Padding(10)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 105));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int index = 0; index < rows - 1; index++)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        }

        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        return layout;
    }

    private static Label CreateLabel(string text) => new()
    {
        Text = text,
        TextAlign = ContentAlignment.MiddleLeft,
        Dock = DockStyle.Fill
    };

    private static void ConfigureDimension(NumericUpDown control, int value)
    {
        control.Minimum = 1;
        control.Maximum = 16384;
        control.Value = value;
        control.Dock = DockStyle.Fill;
    }

    private static decimal ClampDimension(double value, NumericUpDown target)
    {
        double clamped = Math.Clamp(value, (double)target.Minimum, (double)target.Maximum);
        return (decimal)Math.Round(clamped);
    }

    private static void AddButtons(TableLayoutPanel layout, int row, out Button ok, out Button cancel)
    {
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        ok = new Button { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true };
        cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };
        buttons.Controls.Add(ok);
        buttons.Controls.Add(cancel);
        layout.Controls.Add(buttons, 0, row);
        layout.SetColumnSpan(buttons, 2);
    }
}

/// <summary>Asks the user for new canvas dimensions and an anchor position.</summary>
public sealed class CanvasSizeDialog : Form
{
    private readonly NumericUpDown _width = new();
    private readonly NumericUpDown _height = new();
    private readonly ComboBox _anchor = new();

    /// <summary>Creates the canvas-size dialog using the current image dimensions.</summary>
    /// <param name="currentWidth">The current image width.</param>
    /// <param name="currentHeight">The current image height.</param>
    public CanvasSizeDialog(int currentWidth, int currentHeight)
    {
        Text = "Canvas Size";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(320, 200);
        ConfigureDimension(_width, currentWidth);
        ConfigureDimension(_height, currentHeight);
        _anchor.Dock = DockStyle.Fill;
        _anchor.DropDownStyle = ComboBoxStyle.DropDownList;
        _anchor.Items.AddRange(
            "Top left", "Top", "Top right", "Left", "Center", "Right", "Bottom left", "Bottom", "Bottom right"
        );
        _anchor.SelectedIndex = 4;
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 4,
            Padding = new Padding(10)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 105));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int index = 0; index < 3; index++)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        }

        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(CreateLabel("Width"), 0, 0);
        layout.Controls.Add(_width, 1, 0);
        layout.Controls.Add(CreateLabel("Height"), 0, 1);
        layout.Controls.Add(_height, 1, 1);
        layout.Controls.Add(CreateLabel("Anchor"), 0, 2);
        layout.Controls.Add(_anchor, 1, 2);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };
        buttons.Controls.Add(ok);
        buttons.Controls.Add(cancel);
        layout.Controls.Add(buttons, 0, 3);
        layout.SetColumnSpan(buttons, 2);
        Controls.Add(layout);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    public int ImageWidth => (int)_width.Value;
    public int ImageHeight => (int)_height.Value;
    public CanvasAnchor SelectedAnchor => (CanvasAnchor)_anchor.SelectedIndex;

    private static Label CreateLabel(string text) => new()
    {
        Text = text,
        TextAlign = ContentAlignment.MiddleLeft,
        Dock = DockStyle.Fill
    };

    private static void ConfigureDimension(NumericUpDown control, int value)
    {
        control.Minimum = 1;
        control.Maximum = 16384;
        control.Value = value;
        control.Dock = DockStyle.Fill;
    }
}
