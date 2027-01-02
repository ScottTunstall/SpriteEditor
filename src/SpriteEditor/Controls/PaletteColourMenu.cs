using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;
using DrawingColour = System.Drawing.Color;

namespace SpriteEditor.Controls;

/// <summary>A popup for choosing a drawing colour, which only offers colours that can be drawn with.</summary>
public sealed class PaletteColourMenu : ToolStripDropDown
{
    private const int SwatchSize = 22;
    private const int SwatchMargin = 1;
    private const int Columns = 16;

    private readonly ToolTip _toolTip = new() { ShowAlways = true };
    private Action<Rgba> _choose = _ => { };

    /// <summary>Shows the colours of a palette below a control.</summary>
    /// <param name="anchor">The control to show them below.</param>
    /// <param name="palette">The palette to choose from.</param>
    /// <param name="current">The colour in use, which is marked.</param>
    /// <param name="choose">Receives the chosen colour. It is not called if the popup is closed without a choice.</param>
    public void Open(Control anchor, ColourPalette palette, Rgba current, Action<Rgba> choose)
    {
        ArgumentNullException.ThrowIfNull(anchor);
        ArgumentNullException.ThrowIfNull(choose);
        _choose = choose;
        Fill(palette, current);
        Show(anchor, new Point(0, anchor.Height));
        FindButtons().FirstOrDefault(button => button.Tag is Rgba colour && colour == current)?.Focus();
    }

    /// <summary>Replaces the colours on offer with those of a palette, and Transparent.</summary>
    /// <param name="palette">The palette to choose from.</param>
    /// <param name="current">The colour in use, which is marked.</param>
    public void Fill(ColourPalette palette, Rgba current)
    {
        ArgumentNullException.ThrowIfNull(palette);
        Clear();
        var panel = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MaximumSize = new Size(Columns * (SwatchSize + 2 * SwatchMargin), 0),
            Margin = Padding.Empty
        };
        Button[] swatches = palette.Entries.Select(entry => entry.Colour)
            .Where(colour => colour.A > 0)
            .Distinct()
            .Select(colour => CreateSwatch(colour, current))
            .ToArray();
        panel.Controls.AddRange(swatches);
        if (swatches.Length > 0)
        {
            panel.SetFlowBreak(swatches[^1], true);
        }

        panel.Controls.Add(CreateTransparentButton(current));
        Items.Add(new ToolStripControlHost(panel) { Margin = new Padding(3) });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Clear();
            _toolTip.Dispose();
        }

        base.Dispose(disposing);
    }

    private void Clear()
    {
        _toolTip.RemoveAll();
        ToolStripItem[] previous = Items.Cast<ToolStripItem>().ToArray();
        Items.Clear();
        Array.ForEach(previous, item => item.Dispose());
    }

    private IEnumerable<Button> FindButtons() => Items.OfType<ToolStripControlHost>()
        .SelectMany(host => host.Control.Controls.OfType<Button>());

    private Button CreateSwatch(Rgba colour, Rgba current)
    {
        Button button = CreateButton(colour, current, $"#{colour.R:X2}{colour.G:X2}{colour.B:X2}");
        button.Size = new Size(SwatchSize, SwatchSize);
        button.BackColor = DrawingColour.FromArgb(colour.R, colour.G, colour.B);
        button.FlatAppearance.MouseOverBackColor = button.BackColor;
        _toolTip.SetToolTip(button, button.AccessibleName);
        return button;
    }

    private Button CreateTransparentButton(Rgba current)
    {
        Button button = CreateButton(Rgba.Transparent, current, "Transparent");
        button.Text = button.AccessibleName;
        button.AutoSize = true;
        return button;
    }

    private Button CreateButton(Rgba colour, Rgba current, string name)
    {
        var button = new Button
        {
            FlatStyle = FlatStyle.Flat,
            Margin = new Padding(SwatchMargin),
            AccessibleName = name,
            Tag = colour
        };
        bool marked = colour == current;
        button.FlatAppearance.BorderSize = marked ? 3 : 1;
        button.FlatAppearance.BorderColor = marked ? SystemColors.Highlight : SystemColors.ControlDark;
        button.Click += (_, _) =>
        {
            Close(ToolStripDropDownCloseReason.ItemClicked);
            _choose(colour);
        };
        return button;
    }
}
