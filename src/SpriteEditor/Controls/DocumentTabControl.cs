namespace SpriteEditor.Controls;

/// <summary>The document tab strip. Only the tab headers are shown; canvases are hosted separately.</summary>
public sealed class DocumentTabControl : TabControl
{
    private const int TabWidth = 160;
    private const int TabHeight = 30;
    private const int TabTopMargin = 2;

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
    }

    /// <summary>Height that shows the tab headers without the page area below them.</summary>
    public static int StripHeight => TabHeight + TabTopMargin;

    /// <summary>Sets a tab's text and icon, keeping them aligned when the text changes.</summary>
    public void SetTabLabel(TabPage page, string text, string imageKey)
    {
        ArgumentNullException.ThrowIfNull(page);
        page.ImageKey = imageKey;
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

    // Windows positions a fixed-width tab's label only when the tab is added or the tab size changes,
    // so a renamed tab would draw its icon over its text. Changing the size and back recomputes it.
    private void RefreshLabelLayout()
    {
        ItemSize = new Size(TabWidth + 1, TabHeight);
        ItemSize = new Size(TabWidth, TabHeight);
    }
}
