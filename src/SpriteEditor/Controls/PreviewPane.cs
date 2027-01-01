namespace SpriteEditor.Controls;

/// <summary>The right-hand split pane: a live preview below a small zoom bar.</summary>
public sealed class PreviewPane : Panel
{
    private readonly PreviewSurface _surface = new() { Dock = DockStyle.Fill };
    private readonly ToolStripButton _zoomLabel;

    public PreviewPane()
    {
        _zoomLabel = ZoomButton(string.Empty, "Back to actual size", _surface.ActualSize);
        var bar = new ToolStrip { Dock = DockStyle.Top, GripStyle = ToolStripGripStyle.Hidden };
        bar.Items.AddRange(
            ZoomButton("\u2212", "Zoom out", _surface.ZoomOut),
            _zoomLabel,
            ZoomButton("+", "Zoom in", _surface.ZoomIn));
        Controls.Add(_surface);
        Controls.Add(bar);
        _surface.ZoomChanged += (_, _) => ShowZoom();
        ShowZoom();
    }

    public void SetCanvas(CanvasControl canvas) => _surface.SetCanvas(canvas);

    public void SetTool(EditorTool tool) => _surface.SetTool(tool);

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

    private void ShowZoom() => _zoomLabel.Text = $"{_surface.Zoom * 100:0.##}%";
}
