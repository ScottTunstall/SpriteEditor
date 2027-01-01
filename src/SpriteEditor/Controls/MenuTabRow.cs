namespace SpriteEditor.Controls;

/// <summary>Top window row with the main menu on the left and the document tabs filling the rest.</summary>
public sealed class MenuTabRow : TableLayoutPanel
{
    public MenuTabRow(MenuStrip menu, DocumentTabControl tabs)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(tabs);

        Dock = DockStyle.Top;
        Height = DocumentTabControl.StripHeight;
        ColumnCount = 2;
        RowCount = 1;
        ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // A side-docked menu would lay its items out vertically, so center it with an anchor instead.
        menu.Dock = DockStyle.None;
        menu.Anchor = AnchorStyles.Left;
        tabs.Dock = DockStyle.Fill;
        Controls.Add(menu, 0, 0);
        Controls.Add(tabs, 1, 0);
    }
}
