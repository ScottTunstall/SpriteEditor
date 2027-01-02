using System.Drawing.Drawing2D;

namespace SpriteEditor.Controls;

/// <summary>The document tab strip. Only the tab headers are shown; canvases are hosted separately.</summary>
public sealed class DocumentTabControl : TabControl
{
    private const int TabWidth = 160;
    private const int TabHeight = 30;
    private const int TabTopMargin = 2;
    private const int CloseSize = 16;
    private const int CloseInset = 4;
    private const int CrossInset = 5;
    private const int IconSpace = 22;

    // The icon and label are centred, so the room the close button needs is reserved on both sides.
    private const int MaxLabelWidth = TabWidth - 2 * (CloseSize + 2 * CloseInset) - IconSpace;
    private const int PaintMessage = 0x000F;
    private const int LeftButtonDownMessage = 0x0201;
    private const int LeftButtonDoubleClickMessage = 0x0203;
    private static readonly Color CloseColour = Color.FromArgb(201, 79, 70);

    private int _hoveredIndex = -1;
    private TabPage? _pressedPage;

    /// <summary>Creates the document tab strip.</summary>
    public DocumentTabControl()
    {
        Alignment = TabAlignment.Top;
        Appearance = TabAppearance.Normal;
        SizeMode = TabSizeMode.Fixed;
        ItemSize = new Size(TabWidth, TabHeight);
        Multiline = false;
        Padding = new Point(12, 5);
        Margin = System.Windows.Forms.Padding.Empty;
        Height = StripHeight;
        ShowToolTips = true;
    }

    /// <summary>Raised when the close button on a tab is clicked.</summary>
    public event TabControlEventHandler? CloseRequested;

    /// <summary>Height that shows the tab headers without the page area below them.</summary>
    public static int StripHeight => TabHeight + TabTopMargin;

    /// <summary>Sets a tab's text and icon, shortening long names so they stay clear of the close button.</summary>
    /// <param name="page">The tab to label.</param>
    /// <param name="name">The name to show, shortened in the middle when it is too long.</param>
    /// <param name="suffix">Text that is always shown after the name.</param>
    /// <param name="imageKey">The icon to show before the name.</param>
    public void SetTabLabel(TabPage page, string name, string suffix, string imageKey)
    {
        ArgumentNullException.ThrowIfNull(page);
        page.ImageKey = imageKey;
        string text = FitLabel(name, suffix);
        if (page.Text == text)
        {
            return;
        }

        page.Text = text;
        RefreshLabelLayout();
    }

    /// <summary>Selects the tab at the given offset from the current one, wrapping at either end.</summary>
    public void SelectAdjacentTab(int offset)
    {
        if (TabCount > 0)
        {
            SelectedIndex = (SelectedIndex + offset + TabCount) % TabCount;
        }
    }

    /// <summary>Gets the area of the close button on a tab.</summary>
    /// <param name="index">The position of the tab in the strip.</param>
    /// <returns>The close button area in the coordinates of this control.</returns>
    public Rectangle GetCloseBounds(int index)
    {
        Rectangle tab = GetTabRect(index);
        return new Rectangle(tab.Right - CloseSize - CloseInset, tab.Top + CloseInset, CloseSize, CloseSize);
    }

    /// <summary>Finds the tab whose header is at a point.</summary>
    /// <param name="point">The point in the coordinates of this control.</param>
    /// <returns>The tab at the point, or null when there is no tab there.</returns>
    public TabPage? GetTabAt(Point point)
    {
        int index = FindTabIndex(point);
        return index < 0 ? null : TabPages[index];
    }

    /// <summary>Shows the close button on the tab under the pointer.</summary>
    /// <param name="e">The mouse event data.</param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        SetHoveredIndex(FindTabIndex(e.Location));
    }

    /// <summary>Hides the close button when the pointer leaves the tab strip.</summary>
    /// <param name="e">The event data.</param>
    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        SetHoveredIndex(-1);
    }

    /// <summary>Requests a close when the mouse is released on the close button that was pressed.</summary>
    /// <param name="e">The mouse event data.</param>
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        TabPage? pressed = _pressedPage;
        _pressedPage = null;
        if (IsReleasedOn(pressed, e))
        {
            CloseRequested?.Invoke(this,
                new TabControlEventArgs(pressed, TabPages.IndexOf(pressed!), TabControlAction.Deselecting));
        }
    }

    private bool IsReleasedOn(TabPage? pressed, MouseEventArgs e) =>
        pressed is not null && e.Button == MouseButtons.Left && FindCloseButton(e.Location) == pressed;

    /// <summary>Draws the close button over the tabs and keeps a click on it from selecting the tab.</summary>
    /// <param name="m">The window message.</param>
    protected override void WndProc(ref Message m)
    {
        if (TryPressCloseButton(m))
        {
            return;
        }

        base.WndProc(ref m);
        if (m.Msg == PaintMessage)
        {
            PaintCloseButton();
        }
    }

    private bool TryPressCloseButton(Message message)
    {
        if (message.Msg is not (LeftButtonDownMessage or LeftButtonDoubleClickMessage))
        {
            return false;
        }

        // The low and high words of LParam are the signed pointer coordinates.
        int position = unchecked((int)message.LParam.ToInt64());
        _pressedPage = FindCloseButton(new Point((short)position, (short)(position >> 16)));
        Capture = _pressedPage is not null;
        return Capture;
    }

    private int FindTabIndex(Point point)
    {
        for (int index = 0; index < TabCount; index++)
        {
            if (GetTabRect(index).Contains(point))
            {
                return index;
            }
        }

        return -1;
    }

    private TabPage? FindCloseButton(Point point)
    {
        int index = FindTabIndex(point);
        return index >= 0 && GetCloseBounds(index).Contains(point) ? TabPages[index] : null;
    }

    private void SetHoveredIndex(int index)
    {
        if (_hoveredIndex != index)
        {
            _hoveredIndex = index;
            Invalidate();
        }
    }

    private void PaintCloseButton()
    {
        if (_hoveredIndex < 0 || _hoveredIndex >= TabCount)
        {
            return;
        }

        Rectangle bounds = GetCloseBounds(_hoveredIndex);
        using Graphics graphics = Graphics.FromHwnd(Handle);
        using var background = new SolidBrush(CloseColour);
        graphics.FillRectangle(background, bounds);
        bounds.Inflate(-CrossInset, -CrossInset);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var cross = new Pen(Color.White, 1.5f);
        graphics.DrawLine(cross, bounds.Left, bounds.Top, bounds.Right, bounds.Bottom);
        graphics.DrawLine(cross, bounds.Left, bounds.Bottom, bounds.Right, bounds.Top);
    }

    private string FitLabel(string name, string suffix)
    {
        string label = name + suffix;
        for (int kept = name.Length - 1; kept > 0 && MeasureLabel(label) > MaxLabelWidth; kept--)
        {
            // Keep both ends, so that numbered files and their extensions can still be told apart.
            label = $"{name[..(kept - kept / 2)]}…{name[^(kept / 2)..]}{suffix}";
        }

        return label;
    }

    private int MeasureLabel(string label) =>
        TextRenderer.MeasureText(label, Font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;

    // Windows positions a fixed-width tab's label only when the tab is added or the tab size changes,
    // so a renamed tab would draw its icon over its text. Changing the size and back recomputes it.
    private void RefreshLabelLayout()
    {
        ItemSize = new Size(TabWidth + 1, TabHeight);
        ItemSize = new Size(TabWidth, TabHeight);
    }
}
