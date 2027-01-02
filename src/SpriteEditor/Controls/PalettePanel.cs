using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;
using DrawingColor = System.Drawing.Color;

namespace SpriteEditor.Controls;

/// <summary>Says which color of a palette something is about.</summary>
/// <param name="index">The position of the color in the palette.</param>
public sealed class PaletteColorEventArgs(int index) : EventArgs
{
    public int Index { get; } = index;
}

/// <summary>Palette swatches and primary/secondary color controls.</summary>
public sealed class PalettePanel : UserControl
{
    private readonly FlowLayoutPanel _swatches = new();
    private readonly Button _primaryButton;
    private readonly Button _secondaryButton;
    private readonly Label _nameLabel = new();
    private readonly PaletteColorMenu _colorMenu = new();
    private readonly ToolTip _toolTip = new() { ShowAlways = true };
    private readonly Font _colorFont = new("Segoe UI", 8F);

    /// <summary>Creates the palette swatches and color controls.</summary>
    /// <param name="palette">The palette to start with.</param>
    public PalettePanel(ColorPalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        Palette = palette;
        Dock = DockStyle.Fill;
        BackColor = SystemColors.Control;
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(5)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _primaryButton = CreateColorButton();
        _secondaryButton = CreateColorButton();
        _primaryButton.Click += (_, _) => ChooseColor(_primaryButton, primary: true);
        _secondaryButton.Click += (_, _) => ChooseColor(_secondaryButton, primary: false);
        FlowLayoutPanel colors = CreateWrappingRow();
        colors.Controls.Add(_primaryButton);
        colors.Controls.Add(_secondaryButton);
        root.Controls.Add(colors, 0, 0);

        FlowLayoutPanel actions = CreateWrappingRow();
        var load = new Button { Text = "Load...", AutoSize = true };
        var recent = new Button { Text = "Recent \u25BE", AutoSize = true };
        var save = new Button { Text = "Save...", AutoSize = true };
        var fromImage = new Button { Text = "From image", AutoSize = true };
        load.Click += (_, _) => LoadPaletteRequested?.Invoke(this, EventArgs.Empty);
        recent.Click += (_, _) => RecentMenu.Show(recent, new Point(0, recent.Height));
        save.Click += (_, _) => SavePaletteRequested?.Invoke(this, EventArgs.Empty);
        fromImage.Click += (_, _) => CreatePaletteRequested?.Invoke(this, EventArgs.Empty);
        actions.Controls.Add(load);
        actions.Controls.Add(recent);
        actions.Controls.Add(save);
        actions.Controls.Add(fromImage);
        root.Controls.Add(actions, 0, 1);

        _nameLabel.Dock = DockStyle.Fill;
        _nameLabel.Text = "Palette";
        _nameLabel.TextAlign = ContentAlignment.MiddleLeft;
        root.Controls.Add(_nameLabel, 0, 2);

        _swatches.Dock = DockStyle.Fill;
        _swatches.AutoScroll = true;
        _swatches.FlowDirection = FlowDirection.LeftToRight;
        _swatches.WrapContents = true;
        _swatches.Padding = new Padding(2);
        // The first layout after narrowing can leave a horizontal scroll bar that the wrapped swatches do not need.
        _swatches.SizeChanged += (_, _) => _swatches.PerformLayout();
        root.Controls.Add(_swatches, 0, 3);
        Controls.Add(root);
        SetColors(Rgba.Black, Rgba.White);
        SetPalette(palette);
    }

    public Rgba PrimaryColor { get; private set; }
    public Rgba SecondaryColor { get; private set; }
    public ColorPalette Palette { get; private set; }

    /// <summary>Menu opened by the Recent button. The main form fills it with recent palettes.</summary>
    public ContextMenuStrip RecentMenu { get; } = new();

    public event EventHandler? ColorsChanged;

    /// <summary>Raised when a color in the palette is double-clicked, to change it.</summary>
    public event EventHandler<PaletteColorEventArgs>? ColorEditRequested;
    public event EventHandler? LoadPaletteRequested;
    public event EventHandler? SavePaletteRequested;
    public event EventHandler? CreatePaletteRequested;

    /// <summary>Replaces the swatches, and changes the drawing colors to the closest ones in the new palette.</summary>
    /// <param name="palette">The palette to display.</param>
    public void SetPalette(ColorPalette palette)
    {
        Palette = palette ?? throw new ArgumentNullException(nameof(palette));
        _nameLabel.Text = $"Palette: {palette.Name} ({palette.Entries.Count})";
        SetColors(PrimaryColor, SecondaryColor);
        _swatches.SuspendLayout();
        try
        {
            ClearSwatches();
            AddSwatches(palette);
        }
        finally
        {
            _swatches.ResumeLayout();
        }
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            RecentMenu.Dispose();
            _colorMenu.Dispose();
            _toolTip.Dispose();
            _colorFont.Dispose();
        }
    }

    private void ClearSwatches()
    {
        _toolTip.RemoveAll();
        while (_swatches.Controls.Count > 0)
        {
            Control control = _swatches.Controls[0];
            _swatches.Controls.RemoveAt(0);
            control.Dispose();
        }
    }

    private void AddSwatches(ColorPalette palette)
    {
        for (int index = 0; index < palette.Entries.Count; index++)
        {
            ColorSwatch swatch = CreateSwatch(palette.Entries[index].Color);
            WireSwatch(swatch, index);
            _toolTip.Describe(
                swatch,
                $"{ToLabel(swatch.Color)}\nLeft-click: main color. Right-click: second color.\nDouble-click: change this color.");
            _swatches.Controls.Add(swatch);
        }
    }

    private static ColorSwatch CreateSwatch(Rgba color) => new(color)
    {
        Width = 20,
        Height = 20,
        Margin = new Padding(2),
        Cursor = Cursors.Hand
    };

    private void WireSwatch(ColorSwatch swatch, int index)
    {
        swatch.MouseDown += (_, args) =>
        {
            SetSwatchColor(swatch, args.Button);
            NotifyColorsChanged();
        };
        swatch.MouseDoubleClick += (_, args) =>
        {
            if (args.Button == MouseButtons.Left)
            {
                // Changing the color replaces this swatch, so let it finish with the click first.
                BeginInvoke(() => ColorEditRequested?.Invoke(this, new PaletteColorEventArgs(index)));
            }
        };
    }

    private void SetSwatchColor(ColorSwatch swatch, MouseButtons button)
    {
        SetChosenColor(button != MouseButtons.Right, swatch.Color);
    }

    private void NotifyColorsChanged() => ColorsChanged?.Invoke(this, EventArgs.Empty);

    /// <summary>Sets the drawing colors. Colors missing from the palette become the closest ones in it.</summary>
    /// <param name="primary">The color used by the left mouse button.</param>
    /// <param name="secondary">The color used by the right mouse button.</param>
    public void SetColors(Rgba primary, Rgba secondary)
    {
        PrimaryColor = Palette.GetClosest(primary);
        SecondaryColor = Palette.GetClosest(secondary);
        ShowColor(_primaryButton, PrimaryColor);
        ShowColor(_secondaryButton, SecondaryColor);
    }

    private static void ShowColor(Button button, Rgba color)
    {
        button.BackColor = ToDrawingColor(color);
        button.ForeColor = GetReadableTextColor(color);
        button.Text = ToLabel(color);
    }

    // The panel shows through a transparent color, so judge the brightness of the panel instead.
    private static DrawingColor GetReadableTextColor(Rgba color)
    {
        double brightness = color.A == 0
            ? SystemColors.Control.GetBrightness() * 255
            : color.R * 0.299 + color.G * 0.587 + color.B * 0.114;
        return brightness < 128 ? DrawingColor.White : DrawingColor.Black;
    }

    private static FlowLayoutPanel CreateWrappingRow() => new()
    {
        Dock = DockStyle.Fill,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        WrapContents = true,
        Margin = Padding.Empty
    };

    private Button CreateColorButton() => new()
    {
        Size = new Size(100, 26),
        FlatStyle = FlatStyle.Flat,
        FlatAppearance = { BorderColor = DrawingColor.Black },
        Margin = new Padding(2),
        Font = _colorFont
    };

    private void ChooseColor(Button button, bool primary) =>
        _colorMenu.Open(button, Palette, primary ? PrimaryColor : SecondaryColor, color =>
        {
            SetChosenColor(primary, color);
            NotifyColorsChanged();
        });

    private void SetChosenColor(bool primary, Rgba color)
    {
        Rgba primaryColor = primary ? color : PrimaryColor;
        Rgba secondaryColor = primary ? SecondaryColor : color;
        SetColors(primaryColor, secondaryColor);
    }

    private static DrawingColor ToDrawingColor(Rgba color) =>
        DrawingColor.FromArgb(color.A, color.R, color.G, color.B);

    private static string ToLabel(Rgba color) => color.A == 0 ? "Transparent" : ToHex(color);

    private static string ToHex(Rgba color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    private sealed class ColorSwatch(Rgba color) : Control
    {
        public Rgba Color { get; } = color;

        /// <summary>Draws a palette color swatch.</summary>
        /// <param name="e">The paint event data.</param>
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.Clear(SystemColors.Control);
            using var brush = new SolidBrush(ToSwatchColor(Color));
            e.Graphics.FillRectangle(brush, ClientRectangle);
            using var pen = new Pen(SystemColors.ControlDark);
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        private static DrawingColor ToSwatchColor(Rgba color) =>
            DrawingColor.FromArgb(color.A, color.R, color.G, color.B);
    }
}
