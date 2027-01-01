using System.Globalization;
using SimpleSpriteEditor.Core.Geometry;

namespace SimpleSpriteEditor.Controls;

public sealed class ZoomChangedEventArgs(double zoom) : EventArgs
{
    public double Zoom { get; } = zoom;
}

/// <summary>The bottom status bar, ordered like paint.net's status bar.</summary>
public sealed class EditorStatusBar : StatusStrip
{
    private readonly ToolStripStatusLabel _help = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ToolStripProgressBar _progress = new() { Width = 100, Visible = false };
    private readonly ToolStripStatusLabel _imageSize = new();
    private readonly ToolStripStatusLabel _cursor = new() { Text = "—, —" };
    private readonly ToolStripStatusLabel _units = new() { Text = "px" };
    private readonly ToolStripTextBox _zoomText = new() { Width = 55 };
    private readonly ToolStripButton _zoomToggle = new()
    {
        Text = "Fit",
        ToolTipText = "Toggle fit-to-window and the previous zoom"
    };
    private readonly TrackBar _zoomSlider = new()
    {
        Minimum = 5,
        Maximum = 6400,
        Value = 100,
        Width = 120,
        Height = 22,
        TickStyle = TickStyle.None
    };
    private bool _updating;

    public EditorStatusBar()
    {
        GripStyle = ToolStripGripStyle.Visible;
        _help.Text = "Ready";
        _imageSize.Text = "0 × 0 px";
        _zoomText.Text = "100%";
        var zoomSliderHost = new ToolStripControlHost(_zoomSlider);
        Items.AddRange(
            _help,
            new ToolStripSeparator(),
            _progress,
            _imageSize,
            _cursor,
            _units,
            _zoomText,
            _zoomToggle,
            zoomSliderHost
        );
        _zoomText.TextBox.KeyDown += OnZoomTextKeyDown;
        _zoomToggle.Click += OnZoomToggleClick;
        _zoomSlider.ValueChanged += OnZoomSliderValueChanged;
    }

    private void OnZoomTextKeyDown(object? sender, KeyEventArgs args)
    {
        if (args.KeyCode != Keys.Enter)
        {
            return;
        }

        string value = _zoomText.Text.Trim().TrimEnd('%').Trim();
        if (TryParsePositiveZoom(value, out double percent))
        {
            ZoomRequested?.Invoke(this, new ZoomChangedEventArgs(percent / 100));
        }
        else
        {
            SetZoom(CurrentZoom);
        }

        args.Handled = true;
        args.SuppressKeyPress = true;
    }

    private static bool TryParsePositiveZoom(string value, out double percent) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out percent) && percent > 0;

    private void OnZoomToggleClick(object? sender, EventArgs e) =>
        ZoomToggleRequested?.Invoke(this, EventArgs.Empty);

    private void OnZoomSliderValueChanged(object? sender, EventArgs e)
    {
        if (!_updating)
        {
            ZoomRequested?.Invoke(this, new ZoomChangedEventArgs(_zoomSlider.Value / 100.0));
        }
    }

    public event EventHandler<ZoomChangedEventArgs>? ZoomRequested;
    public event EventHandler? ZoomToggleRequested;
    private double CurrentZoom { get; set; } = 1;

    public void SetToolStatus(string text) => _help.Text = text;

    public void SetImageSize(int width, int height) => _imageSize.Text = $"{width} × {height} px";

    public void SetCursor(PixelPoint? point) => _cursor.Text = point is { } value
        ? $"{value.X}, {value.Y}"
        : "—, —";

    public void SetZoom(double zoom)
    {
        CurrentZoom = zoom;
        _updating = true;
        try
        {
            double percent = Math.Clamp(zoom * 100, 0.01, 6400);
            _zoomText.Text = $"{percent:0.##}%";
            _zoomSlider.Value = Math.Clamp((int)Math.Round(percent), _zoomSlider.Minimum, _zoomSlider.Maximum);
        }
        finally
        {
            _updating = false;
        }
    }

}
