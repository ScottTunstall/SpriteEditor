using SimpleSpriteEditor.Core.Imaging;
using SimpleSpriteEditor.Core.Palettes;
using DrawingColor = System.Drawing.Color;

namespace SimpleSpriteEditor.Controls;

/// <summary>Palette swatches and primary/secondary color controls.</summary>
public sealed class PalettePanel : UserControl
{
    private readonly FlowLayoutPanel _swatches = new();
    private readonly Button _primaryButton;
    private readonly Button _secondaryButton;
    private readonly Label _nameLabel = new();

    public PalettePanel()
    {
        Dock = DockStyle.Fill;
        BackColor = SystemColors.Control;
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(5)
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _primaryButton = CreateColorButton();
        _secondaryButton = CreateColorButton();
        _primaryButton.Click += (_, _) => ChooseColor(primary: true);
        _secondaryButton.Click += (_, _) => ChooseColor(primary: false);
        var colors = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        colors.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        colors.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        colors.Controls.Add(_primaryButton, 0, 0);
        colors.Controls.Add(_secondaryButton, 1, 0);
        root.Controls.Add(colors, 0, 0);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        var load = new Button { Text = "Load...", AutoSize = true };
        var save = new Button { Text = "Save...", AutoSize = true };
        var fromImage = new Button { Text = "From image", AutoSize = true };
        load.Click += (_, _) => LoadPaletteRequested?.Invoke(this, EventArgs.Empty);
        save.Click += (_, _) => SavePaletteRequested?.Invoke(this, EventArgs.Empty);
        fromImage.Click += (_, _) => CreatePaletteRequested?.Invoke(this, EventArgs.Empty);
        actions.Controls.Add(load);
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
        root.Controls.Add(_swatches, 0, 3);
        Controls.Add(root);
        SetColors(Rgba.Black, Rgba.White);
    }

    public Rgba PrimaryColor { get; private set; }
    public Rgba SecondaryColor { get; private set; }
    public ColorPalette? Palette { get; private set; }
    public event EventHandler? ColorsChanged;
    public event EventHandler? LoadPaletteRequested;
    public event EventHandler? SavePaletteRequested;
    public event EventHandler? CreatePaletteRequested;

    public void SetPalette(ColorPalette palette)
    {
        Palette = palette ?? throw new ArgumentNullException(nameof(palette));
        _nameLabel.Text = $"Palette: {palette.Name} ({palette.Entries.Count})";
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

    private void ClearSwatches()
    {
        while (_swatches.Controls.Count > 0)
        {
            Control control = _swatches.Controls[0];
            _swatches.Controls.RemoveAt(0);
            control.Dispose();
        }
    }

    private void AddSwatches(ColorPalette palette)
    {
        foreach (PaletteEntry entry in palette.Entries)
        {
            ColorSwatch swatch = CreateSwatch(entry.Color);
            WireSwatch(swatch);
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

    private void WireSwatch(ColorSwatch swatch)
    {
        swatch.MouseDown += (_, args) =>
        {
            SetSwatchColor(swatch, args.Button);
            NotifyColorsChanged();
        };
    }

    private void SetSwatchColor(ColorSwatch swatch, MouseButtons button)
    {
        bool primary = button != MouseButtons.Right;
        Rgba primaryColor = primary ? swatch.Color : PrimaryColor;
        Rgba secondaryColor = primary ? PrimaryColor : swatch.Color;
        SetColors(primaryColor, secondaryColor);
    }

    private void NotifyColorsChanged() => ColorsChanged?.Invoke(this, EventArgs.Empty);

    public void SetColors(Rgba primary, Rgba secondary)
    {
        PrimaryColor = primary;
        SecondaryColor = secondary;
        _primaryButton.BackColor = ToDrawingColor(primary);
        _secondaryButton.BackColor = ToDrawingColor(secondary);
        _primaryButton.Text = ToHex(primary);
        _secondaryButton.Text = ToHex(secondary);
    }

    private static Button CreateColorButton() => new()
    {
        Dock = DockStyle.Fill,
        FlatStyle = FlatStyle.Flat,
        Margin = new Padding(2),
        Font = new Font("Segoe UI", 8F)
    };

    private void ChooseColor(bool primary)
    {
        using var dialog = new ColorDialog();
        dialog.AnyColor = true;
        dialog.FullOpen = true;
        dialog.Color = ToDrawingColor(GetCurrentColor(primary));
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var color = dialog.Color;
        var rgba = new Rgba(color.R, color.G, color.B, 255);
        SetChosenColor(primary, rgba);
        NotifyColorsChanged();
    }

    private Rgba GetCurrentColor(bool primary) =>
        primary ? PrimaryColor : SecondaryColor;

    private void SetChosenColor(bool primary, Rgba color)
    {
        Rgba primaryColor = primary ? color : PrimaryColor;
        Rgba secondaryColor = primary ? SecondaryColor : color;
        SetColors(primaryColor, secondaryColor);
    }

    private static DrawingColor ToDrawingColor(Rgba color) =>
        DrawingColor.FromArgb(color.A, color.R, color.G, color.B);

    private static string ToHex(Rgba color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    private sealed class ColorSwatch(Rgba color) : Control
    {
        public Rgba Color { get; } = color;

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
