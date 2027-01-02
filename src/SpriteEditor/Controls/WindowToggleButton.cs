namespace SpriteEditor.Controls;

/// <summary>A small icon button that shows, hides, or resets a floating window and is highlighted while it is visible.</summary>
public sealed class WindowToggleButton : Button
{
    private const int ButtonSize = 22;
    private const int IconSize = 16;
    private const string ResourcePrefix = "SpriteEditor.Windows.";
    private static readonly Color BorderColour = Color.FromArgb(0x01, 0x79, 0xD4);
    private static readonly Color InnerBorderColour = Color.FromArgb(0xEE, 0xEE, 0xEE);
    private static readonly Color FillColour = Color.FromArgb(0xAE, 0xCC, 0xE3);
    private static readonly Color HoverColour = Color.FromArgb(0xD3, 0xE3, 0xF0);

    private readonly Form _window;
    private readonly Bitmap _icon;

    // Otherwise it would not appear while the Tools or Palette window has the keyboard.
    private readonly ToolTip _toolTip = new() { ShowAlways = true };
    private bool _hovered;

    /// <summary>Creates a button that shows or hides a window.</summary>
    /// <param name="window">The window controlled by the button.</param>
    /// <param name="iconName">The name of the button icon.</param>
    /// <param name="description">The text shown to describe the button.</param>
    public WindowToggleButton(Form window, string iconName, string description)
    {
        _window = window ?? throw new ArgumentNullException(nameof(window));
        _icon = LoadIcon(iconName);
        Size = new Size(ButtonSize, ButtonSize);
        Margin = new Padding(0, 0, 1, 0);
        TabStop = false;
        AccessibleName = description;
        _toolTip.SetToolTip(this, description);

        // Clicking must not take keyboard focus from the canvas.
        SetStyle(ControlStyles.Selectable, false);
        _window.VisibleChanged += OnWindowVisibleChanged;
    }

    /// <summary>Raised by a plain click.</summary>
    public event EventHandler? ToggleRequested;

    /// <summary>Raised by a click with Ctrl and Shift held.</summary>
    public event EventHandler? ResetRequested;

    /// <summary>Raises the toggle or reset request for a button click.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        bool reset = (ModifierKeys & (Keys.Control | Keys.Shift)) == (Keys.Control | Keys.Shift);
        if (reset)
        {
            ResetRequested?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            ToggleRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Highlights the button when the pointer enters it.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        SetHovered(true);
    }

    /// <summary>Removes the highlight when the pointer leaves the button.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        SetHovered(false);
    }

    /// <summary>Draws the button icon and visible-window highlight.</summary>
    /// <param name="pevent">The paint event data.</param>
    protected override void OnPaint(PaintEventArgs pevent)
    {
        pevent.Graphics.Clear(_hovered ? HoverColour : BackColor);
        if (_window.Visible)
        {
            DrawHighlight(pevent.Graphics);
        }

        int offset = (ButtonSize - IconSize) / 2;
        pevent.Graphics.DrawImage(_icon, new Rectangle(offset, offset, IconSize, IconSize));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _window.VisibleChanged -= OnWindowVisibleChanged;
            _toolTip.Dispose();
            _icon.Dispose();
        }

        base.Dispose(disposing);
    }

    private static void DrawHighlight(Graphics graphics)
    {
        using var fill = new SolidBrush(FillColour);
        using var border = new Pen(BorderColour);
        using var innerBorder = new Pen(InnerBorderColour);
        graphics.FillRectangle(fill, 0, 0, ButtonSize, ButtonSize);
        graphics.DrawRectangle(border, 0, 0, ButtonSize - 1, ButtonSize - 1);
        graphics.DrawRectangle(innerBorder, 1, 1, ButtonSize - 3, ButtonSize - 3);
    }

    private static Bitmap LoadIcon(string iconName)
    {
        string resourceName = $"{ResourcePrefix}{iconName}.png";
        using Stream stream = typeof(WindowToggleButton).Assembly.GetManifestResourceStream(resourceName) ??
            throw new InvalidOperationException($"The embedded window icon '{resourceName}' was not found.");
        using var source = new Bitmap(stream);

        // Clone so the bitmap does not depend on the resource stream remaining open.
        return new Bitmap(source);
    }

    private void SetHovered(bool hovered)
    {
        _hovered = hovered;
        Invalidate();
    }

    /// <summary>Refreshes the button when its controlled window becomes visible or hidden.</summary>
    /// <param name="sender">The controlled window.</param>
    /// <param name="e">The event data.</param>
    private void OnWindowVisibleChanged(object? sender, EventArgs e) => Invalidate();
}
