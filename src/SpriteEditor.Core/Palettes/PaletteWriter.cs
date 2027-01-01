using System.Globalization;
using System.Text;

namespace SpriteEditor.Core.Palettes;

/// <summary>Writes palettes in interchangeable, documented text formats.</summary>
public static class PaletteWriter
{
    /// <summary>Converts a palette to the GIMP palette text format.</summary>
    /// <param name="palette">The palette to write.</param>
    /// <returns>The palette file contents.</returns>
    public static string WriteGpl(ColorPalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        var builder = new StringBuilder();
        builder.AppendLine("GIMP Palette");
        if (!string.Equals(palette.Name, "Palette", StringComparison.Ordinal))
        {
            builder.Append("Name: ").AppendLine(palette.Name);
        }

        foreach (PaletteEntry entry in palette.Entries)
        {
            builder.Append(entry.Color.R.ToString(CultureInfo.InvariantCulture)).Append(' ')
                .Append(entry.Color.G.ToString(CultureInfo.InvariantCulture)).Append(' ')
                .Append(entry.Color.B.ToString(CultureInfo.InvariantCulture)).Append(' ')
                .AppendLine(entry.Name);
        }

        return builder.ToString();
    }

    /// <summary>Converts a palette to the JASC palette text format.</summary>
    /// <param name="palette">The palette to write.</param>
    /// <returns>The palette file contents.</returns>
    public static string WritePal(ColorPalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        var builder = new StringBuilder();
        builder.AppendLine("JASC-PAL");
        builder.AppendLine("0100");
        builder.AppendLine(palette.Entries.Count.ToString(CultureInfo.InvariantCulture));
        foreach (var color in palette.Entries.Select(entry => entry.Color))
        {
            builder.Append(color.R.ToString(CultureInfo.InvariantCulture)).Append(' ')
                .Append(color.G.ToString(CultureInfo.InvariantCulture)).Append(' ')
                .AppendLine(color.B.ToString(CultureInfo.InvariantCulture));
        }

        return builder.ToString();
    }
}
