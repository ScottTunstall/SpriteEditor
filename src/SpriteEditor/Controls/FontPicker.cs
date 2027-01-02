using System.Drawing.Text;
using SpriteEditor.Infrastructure;

namespace SpriteEditor.Controls;

/// <summary>A list of the installed fonts that shows a sample of each one.</summary>
public sealed class FontPicker : ComboBox
{
    private const string Sample = "The quick brown fox";

    /// <summary>Creates the list and selects a font.</summary>
    /// <param name="selected">The name of the font to select at first.</param>
    public FontPicker(string selected)
    {
        DropDownStyle = ComboBoxStyle.DropDownList;
        DrawMode = DrawMode.OwnerDrawFixed;
        ItemHeight = 20;
        Width = 170;
        DropDownWidth = 360;
        IntegralHeight = false;
        DropDownHeight = 440;
        Items.AddRange(GetFontNames());
        SelectedItem = selected;
        if (SelectedIndex < 0 && Items.Count > 0)
        {
            SelectedIndex = 0;
        }
    }

    private static object[] GetFontNames()
    {
        using var fonts = new InstalledFontCollection();
        FontFamily[] families = fonts.Families;
        object[] names = Array.ConvertAll(families, family => (object)family.Name);
        Array.ForEach(families, family => family.Dispose());
        return names;
    }

    /// <summary>Draws a font's name, and in the open list a sample written in that font.</summary>
    /// <param name="e">The item to draw.</param>
    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        e.DrawBackground();
        if (e.Index < 0)
        {
            return;
        }

        string name = (string)Items[e.Index]!;
        TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix;
        TextRenderer.DrawText(e.Graphics, name, Font, e.Bounds, e.ForeColor, flags);
        if (!e.State.HasFlag(DrawItemState.ComboBoxEdit))
        {
            using Font font = TextRasterizer.CreateFont(name, 15, FontStyle.Regular);
            TextRenderer.DrawText(e.Graphics, Sample, font, e.Bounds, e.ForeColor, flags | TextFormatFlags.Right);
        }
    }
}
