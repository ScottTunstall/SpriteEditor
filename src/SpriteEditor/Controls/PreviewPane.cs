using SpriteEditor.Core.Imaging;
using SpriteEditor.Dialogs;

namespace SpriteEditor.Controls;

/// <summary>The right-hand split pane: a live, view-only preview below a titled zoom bar.</summary>
public sealed class PreviewPane : Panel
{
    private readonly PreviewSurface _surface = new() { Dock = DockStyle.Fill };
    private readonly ToolStripButton _zoomLabel;
    private readonly CheckBox _transparency = new() { Text = "Transparency", Checked = true, AutoSize = true };
    private readonly ColourButton _colourButton = new()
    {
        Visible = false,
        ToolTipText = "The colour to show in place of transparent pixels. Click to change it.",
        AccessibleName = "Background colour"
    };

    // Otherwise it would not appear while the Tools or Palette window has the keyboard.
    private readonly ToolTip _toolTip = new() { ShowAlways = true };
    private readonly IEditorDialogs _dialogs;

    /// <summary>Creates the read-only preview pane, its zoom controls, and its transparency controls.</summary>
    /// <param name="dialogs">The dialogs to ask for a colour with.</param>
    public PreviewPane(IEditorDialogs dialogs)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        _dialogs = dialogs;
        _zoomLabel = ZoomButton(string.Empty, "Back to actual size", _surface.ActualSize);
        var bar = new ToolStrip { Dock = DockStyle.Top, GripStyle = ToolStripGripStyle.Hidden };
        bar.Items.AddRange(
            new ToolStripLabel("Preview") { ToolTipText = "View only. Edit the image in the left pane." },
            new ToolStripSeparator(),
            ZoomButton("\u2212", "Zoom out", _surface.ZoomOut),
            _zoomLabel,
            ZoomButton("+", "Zoom in", _surface.ZoomIn),
            new ToolStripSeparator(),
            CreateTransparencyHost(),
            _colourButton);
        _colourButton.Click += (_, _) => ChooseColour();
        Controls.Add(_surface);
        Controls.Add(bar);
        _surface.ZoomChanged += (_, _) => ShowZoom();
        ShowZoom();
    }

    /// <summary>Raised when a transparency choice has been made and drawing can carry on.</summary>
    public event EventHandler? ChoiceCompleted;

    /// <summary>Connects the preview to a canvas, and shows it as it was last shown.</summary>
    /// <param name="canvas">The canvas to preview.</param>
    /// <param name="state">How to show this canvas. The preview's controls change it.</param>
    public void SetCanvas(CanvasControl canvas, PreviewState state)
    {
        _surface.SetCanvas(canvas, state);
        ShowTransparency();
    }

    /// <summary>Sets the tool used by the preview's zoom controls.</summary>
    /// <param name="tool">The active tool.</param>
    public void SetTool(EditorTool tool) => _surface.SetTool(tool);

    /// <summary>Fits the image to the preview, and keeps it fitted until the zoom is next changed.</summary>
    public void FitToWindow() => _surface.FitToWindow();

    /// <summary>Increases the preview magnification.</summary>
    public void ZoomIn() => _surface.ZoomIn();

    /// <summary>Decreases the preview magnification.</summary>
    public void ZoomOut() => _surface.ZoomOut();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _toolTip.Dispose();
        }

        base.Dispose(disposing);
    }

    private ToolStripControlHost CreateTransparencyHost()
    {
        // The toolbar paints its own background, which the check box would otherwise cover with a flat one.
        _transparency.BackColor = Color.Transparent;
        _transparency.CheckedChanged += (_, _) => ChangeTransparency();
        var host = new ToolStripControlHost(_transparency);
        _toolTip.Describe(
            host,
            "Ticked: show transparent pixels as a checkerboard.\nUnticked: show them in a colour, as they might look in a game.");
        return host;
    }

    private void ChooseColour()
    {
        PreviewState state = _surface.State;
        if (_dialogs.ChooseColour(new Rgba(state.Background.R, state.Background.G, state.Background.B, 255)) is { } chosen)
        {
            state.Background = Color.FromArgb(chosen.R, chosen.G, chosen.B);
        }

        CompleteChoice();
    }

    private void ChangeTransparency()
    {
        // Showing another image also changes the check box, but then the user has not chosen anything.
        if (_surface.State.ShowTransparency != _transparency.Checked)
        {
            _surface.State.ShowTransparency = _transparency.Checked;
            CompleteChoice();
        }
    }

    private void CompleteChoice()
    {
        ShowTransparency();
        ChoiceCompleted?.Invoke(this, EventArgs.Empty);
    }

    private void ShowTransparency()
    {
        PreviewState state = _surface.State;
        _transparency.Checked = state.ShowTransparency;
        _colourButton.Visible = !state.ShowTransparency;
        _colourButton.Colour = state.Background;
        _surface.Invalidate();
    }

    private static ToolStripButton ZoomButton(string text, string description, Action action)
    {
        var button = new ToolStripButton(text)
        {
            DisplayStyle = ToolStripItemDisplayStyle.Text,
            ToolTipText = description,
            AccessibleName = description
        };
        button.Click += (_, _) => action();
        return button;
    }

    private void ShowZoom() => _zoomLabel.Text = $"{_surface.State.Zoom * 100:0.##}%";

    /// <summary>A toolbar button that shows a colour.</summary>
    private sealed class ColourButton : ToolStripButton
    {
        private const int Border = 3;
        private Color _colour;

        public ColourButton()
        {
            DisplayStyle = ToolStripItemDisplayStyle.None;
            AutoSize = false;
            Width = 28;
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public Color Colour
        {
            get => _colour;
            set
            {
                _colour = value;
                Invalidate();
            }
        }

        /// <summary>Draws the colour on top of the usual button.</summary>
        /// <param name="e">The paint event data.</param>
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var swatch = new Rectangle(Border, Border, Width - 2 * Border - 1, Height - 2 * Border - 1);
            using var brush = new SolidBrush(_colour);
            using var pen = new Pen(SystemColors.ControlDarkDark);
            e.Graphics.FillRectangle(brush, swatch);
            e.Graphics.DrawRectangle(pen, swatch);
        }
    }
}
