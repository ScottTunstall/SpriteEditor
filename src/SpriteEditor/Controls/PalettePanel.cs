using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;
using DrawingColour = System.Drawing.Color;

namespace SpriteEditor.Controls;

/// <summary>Says which colour of a palette something is about.</summary>
/// <param name="index">The position of the colour in the palette.</param>
public sealed class PaletteColourEventArgs(int index) : EventArgs
{
    public int Index { get; } = index;
}

/// <summary>Palette swatches and primary/secondary colour controls.</summary>
public sealed class PalettePanel : UserControl
{
    private readonly FlowLayoutPanel _swatches = new();
    private readonly Button _primaryButton;
    private readonly Button _secondaryButton;
    private readonly Label _nameLabel = new();
    private readonly PaletteColourMenu _colourMenu = new();
    private readonly ToolTip _toolTip = new() { ShowAlways = true };
    private readonly Font _colourFont = new("Segoe UI", 8F);

    /// <summary>Creates the palette swatches and colour controls.</summary>
    /// <param name="palette">The palette to start with.</param>
    public PalettePanel(ColourPalette palette)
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

        _primaryButton = CreateColourButton();
        _secondaryButton = CreateColourButton();
        _primaryButton.Click += (_, _) => ChooseColour(_primaryButton, primary: true);
        _secondaryButton.Click += (_, _) => ChooseColour(_secondaryButton, primary: false);
        FlowLayoutPanel colours = CreateWrappingRow();
        colours.Controls.Add(_primaryButton);
        colours.Controls.Add(_secondaryButton);
        root.Controls.Add(colours, 0, 0);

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
        SetColours(Rgba.Black, Rgba.White);
        SetPalette(palette);
    }

    public Rgba PrimaryColour { get; private set; }
    public Rgba SecondaryColour { get; private set; }
    public ColourPalette Palette { get; private set; }

    /// <summary>Menu opened by the Recent button. The main form fills it with recent palettes.</summary>
    public ContextMenuStrip RecentMenu { get; } = new();

    public event EventHandler? ColoursChanged;

    /// <summary>Raised when a colour in the palette is double-clicked, to change it.</summary>
    public event EventHandler<PaletteColourEventArgs>? ColourEditRequested;
    public event EventHandler? LoadPaletteRequested;
    public event EventHandler? SavePaletteRequested;
    public event EventHandler? CreatePaletteRequested;

    /// <summary>Replaces the swatches, and changes the drawing colours to the closest ones in the new palette.</summary>
    /// <param name="palette">The palette to display.</param>
    public void SetPalette(ColourPalette palette)
    {
        Palette = palette ?? throw new ArgumentNullException(nameof(palette));
        _nameLabel.Text = $"Palette: {palette.Name} ({palette.Entries.Count})";
        SetColours(PrimaryColour, SecondaryColour);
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
            _colourMenu.Dispose();
            _toolTip.Dispose();
            _colourFont.Dispose();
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

    private void AddSwatches(ColourPalette palette)
    {
        for (int index = 0; index < palette.Entries.Count; index++)
        {
            ColourSwatch swatch = CreateSwatch(palette.Entries[index].Colour);
            WireSwatch(swatch, index);
            _toolTip.Describe(
                swatch,
                $"{ToLabel(swatch.Colour)}\nLeft-click: main colour. Right-click: second colour.\nDouble-click: change this colour.");
            _swatches.Controls.Add(swatch);
        }
    }

    private static ColourSwatch CreateSwatch(Rgba colour) => new(colour)
    {
        Width = 20,
        Height = 20,
        Margin = new Padding(2),
        Cursor = Cursors.Hand
    };

    private void WireSwatch(ColourSwatch swatch, int index)
    {
        swatch.MouseDown += (_, args) =>
        {
            SetSwatchColour(swatch, args.Button);
            NotifyColoursChanged();
        };
        swatch.MouseDoubleClick += (_, args) =>
        {
            if (args.Button == MouseButtons.Left)
            {
                // Changing the colour replaces this swatch, so let it finish with the click first.
                BeginInvoke(() => ColourEditRequested?.Invoke(this, new PaletteColourEventArgs(index)));
            }
        };
    }

    private void SetSwatchColour(ColourSwatch swatch, MouseButtons button)
    {
        SetChosenColour(button != MouseButtons.Right, swatch.Colour);
    }

    private void NotifyColoursChanged() => ColoursChanged?.Invoke(this, EventArgs.Empty);

    /// <summary>Sets the drawing colours. Colours missing from the palette become the closest ones in it.</summary>
    /// <param name="primary">The colour used by the left mouse button.</param>
    /// <param name="secondary">The colour used by the right mouse button.</param>
    public void SetColours(Rgba primary, Rgba secondary)
    {
        PrimaryColour = Palette.GetClosest(primary);
        SecondaryColour = Palette.GetClosest(secondary);
        ShowColour(_primaryButton, PrimaryColour);
        ShowColour(_secondaryButton, SecondaryColour);
    }

    private static void ShowColour(Button button, Rgba colour)
    {
        button.BackColor = ToDrawingColour(colour);
        button.ForeColor = GetReadableTextColour(colour);
        button.Text = ToLabel(colour);
    }

    // The panel shows through a transparent colour, so judge the brightness of the panel instead.
    private static DrawingColour GetReadableTextColour(Rgba colour)
    {
        double brightness = colour.A == 0
            ? SystemColors.Control.GetBrightness() * 255
            : colour.R * 0.299 + colour.G * 0.587 + colour.B * 0.114;
        return brightness < 128 ? DrawingColour.White : DrawingColour.Black;
    }

    private static FlowLayoutPanel CreateWrappingRow() => new()
    {
        Dock = DockStyle.Fill,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        WrapContents = true,
        Margin = Padding.Empty
    };

    private Button CreateColourButton() => new()
    {
        Size = new Size(100, 26),
        FlatStyle = FlatStyle.Flat,
        FlatAppearance = { BorderColor = DrawingColour.Black },
        Margin = new Padding(2),
        Font = _colourFont
    };

    private void ChooseColour(Button button, bool primary) =>
        _colourMenu.Open(button, Palette, primary ? PrimaryColour : SecondaryColour, colour =>
        {
            SetChosenColour(primary, colour);
            NotifyColoursChanged();
        });

    private void SetChosenColour(bool primary, Rgba colour)
    {
        Rgba primaryColour = primary ? colour : PrimaryColour;
        Rgba secondaryColour = primary ? SecondaryColour : colour;
        SetColours(primaryColour, secondaryColour);
    }

    private static DrawingColour ToDrawingColour(Rgba colour) =>
        DrawingColour.FromArgb(colour.A, colour.R, colour.G, colour.B);

    private static string ToLabel(Rgba colour) => colour.A == 0 ? "Transparent" : ToHex(colour);

    private static string ToHex(Rgba colour) => $"#{colour.R:X2}{colour.G:X2}{colour.B:X2}";

    private sealed class ColourSwatch(Rgba colour) : Control
    {
        public Rgba Colour { get; } = colour;

        /// <summary>Draws a palette colour swatch.</summary>
        /// <param name="e">The paint event data.</param>
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.Clear(SystemColors.Control);
            using var brush = new SolidBrush(ToSwatchColour(Colour));
            e.Graphics.FillRectangle(brush, ClientRectangle);
            using var pen = new Pen(SystemColors.ControlDark);
            e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        private static DrawingColour ToSwatchColour(Rgba colour) =>
            DrawingColour.FromArgb(colour.A, colour.R, colour.G, colour.B);
    }
}
