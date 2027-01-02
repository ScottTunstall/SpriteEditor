using System.Globalization;
using SpriteEditor.Core.Geometry;

namespace SpriteEditor.Controls;

/// <summary>Carries a requested magnification.</summary>
/// <param name="zoom">The requested magnification, where 1 means actual size.</param>
public sealed class ZoomChangedEventArgs(double zoom) : EventArgs
{
    public double Zoom { get; } = zoom;
}

/// <summary>The bottom status bar, ordered like paint.net's status bar.</summary>
public sealed class EditorStatusBar : StatusStrip
{
    private readonly ToolStripStatusLabel _help = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ToolStripProgressBar _progress = new() { Width = 100, Visible = false };
    private readonly ToolStripStatusLabel _imageSize = new() { ToolTipText = "The size of the image" };
    private readonly ToolStripStatusLabel _cursor = new()
    {
        Text = "—, —",
        ToolTipText = "The pixel under the pointer: across, then down"
    };
    private readonly ToolStripStatusLabel _units = new() { Text = "px", ToolTipText = "Positions are in pixels" };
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

    // Otherwise it would not appear while the Tools or Palette window has the keyboard.
    private readonly ToolTip _toolTip = new() { ShowAlways = true };
    private bool _updating;

    /// <summary>Creates the editor status bar.</summary>
    public EditorStatusBar()
    {
        GripStyle = ToolStripGripStyle.Visible;
        // Unlike other toolbars, status bars show no tooltips unless asked to.
        ShowItemToolTips = true;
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
        _toolTip.Describe(_zoomText, "Type a zoom percentage and press Enter.");
        _toolTip.Describe(zoomSliderHost, "Drag to zoom in or out.");
        _zoomText.TextBox.KeyDown += OnZoomTextKeyDown;
        _zoomToggle.Click += OnZoomToggleClick;
        _zoomSlider.ValueChanged += OnZoomSliderValueChanged;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _toolTip.Dispose();
        }
    }

    /// <summary>Handles Enter in the zoom text box and requests the entered magnification.</summary>
    /// <param name="sender">The zoom text box.</param>
    /// <param name="args">The key event data.</param>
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

    /// <summary>Requests a toggle between fit-to-window and the previous zoom.</summary>
    /// <param name="sender">The fit button.</param>
    /// <param name="e">The event data.</param>
    private void OnZoomToggleClick(object? sender, EventArgs e) =>
        ZoomToggleRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>Requests the magnification selected with the zoom slider.</summary>
    /// <param name="sender">The zoom slider.</param>
    /// <param name="e">The event data.</param>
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

    /// <summary>Shows help or status text for the active tool.</summary>
    /// <param name="text">The text to display. The tooltip has all of it, even when the bar is too narrow.</param>
    public void SetToolStatus(string text)
    {
        _help.Text = text;
        _help.ToolTipText = text;
    }

    /// <summary>Shows the image dimensions.</summary>
    /// <param name="width">The image width in pixels.</param>
    /// <param name="height">The image height in pixels.</param>
    public void SetImageSize(int width, int height) => _imageSize.Text = $"{width} × {height} px";

    /// <summary>Shows the cursor's image coordinates.</summary>
    /// <param name="point">The cursor position, or null when the cursor is outside the image.</param>
    public void SetCursor(PixelPoint? point) => _cursor.Text = point is { } value
        ? $"{value.X}, {value.Y}"
        : "—, —";

    /// <summary>Shows the current magnification in the zoom controls.</summary>
    /// <param name="zoom">The current magnification, where 1 means actual size.</param>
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
