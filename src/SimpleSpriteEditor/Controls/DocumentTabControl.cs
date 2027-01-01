namespace SimpleSpriteEditor.Controls;

/// <summary>The main-window document tab strip, with one canvas hosted by each tab page.</summary>
public sealed class DocumentTabControl : TabControl
{
    public DocumentTabControl()
    {
        Dock = DockStyle.Fill;
        Alignment = TabAlignment.Top;
        Appearance = TabAppearance.Normal;
        SizeMode = TabSizeMode.Fixed;
        ItemSize = new Size(160, 30);
        Multiline = false;
        Padding = new Point(12, 5);
    }
}
