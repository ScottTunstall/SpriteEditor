namespace SpriteEditor.Controls;

/// <summary>Top window row with the main menu on the left, window buttons on the right, and the document tabs between.</summary>
public sealed class MenuTabRow : TableLayoutPanel
{
    /// <summary>Creates the row containing the menu, document tabs, and window buttons.</summary>
    /// <param name="menu">The main menu.</param>
    /// <param name="tabs">The document tab strip.</param>
    /// <param name="windowButtons">The buttons that show or hide windows.</param>
    public MenuTabRow(MenuStrip menu, DocumentTabControl tabs, params WindowToggleButton[] windowButtons)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(tabs);
        ArgumentNullException.ThrowIfNull(windowButtons);

        Dock = DockStyle.Top;
        Height = DocumentTabControl.StripHeight;
        ColumnCount = 3;
        RowCount = 1;
        ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // A side-docked menu would lay its items out vertically, so center it with an anchor instead.
        menu.Dock = DockStyle.None;
        menu.Anchor = AnchorStyles.Left;
        tabs.Dock = DockStyle.Fill;
        Controls.Add(menu, 0, 0);
        Controls.Add(tabs, 1, 0);
        Controls.Add(CreateButtonRow(windowButtons), 2, 0);
    }

    private static FlowLayoutPanel CreateButtonRow(WindowToggleButton[] buttons)
    {
        var row = new FlowLayoutPanel
        {
            Anchor = AnchorStyles.None,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            Margin = new Padding(4, 0, 4, 0)
        };
        row.Controls.AddRange(buttons);
        return row;
    }
}
