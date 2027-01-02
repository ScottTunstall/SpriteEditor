using System.Buffers.Binary;
using System.Globalization;
using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Core.Palettes;

/// <summary>Readers for the palette formats documented by LibreSprite.</summary>
public static class PaletteReader
{
    /// <summary>Reads colors from a GIMP palette file.</summary>
    /// <param name="text">The contents of the palette file.</param>
    /// <returns>The colors read from the file.</returns>
    public static ColorPalette ReadGpl(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        using var reader = new StringReader(text);
        ValidateGplHeader(reader.ReadLine());
        var entries = new List<PaletteEntry>();
        string? name = null;
        int lineNumber = 1;
        while (reader.ReadLine() is { } rawLine)
        {
            lineNumber++;
            string line = rawLine.Trim();
            if (IsIgnoredGplLine(line))
            {
                continue;
            }

            if (line.StartsWith("Name:", StringComparison.OrdinalIgnoreCase))
            {
                name = line[5..].Trim();
                continue;
            }

            entries.Add(ReadGplEntry(line, lineNumber, entries.Count));
        }

        return Create(name, entries);
    }

    private static void ValidateGplHeader(string? header)
    {
        if (!string.Equals(header?.Trim().TrimStart('\uFEFF'), "GIMP Palette", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("The GIMP palette header must be 'GIMP Palette'.");
        }
    }

    // GIMP writes a "Columns:" line, which only says how wide to draw the palette.
    private static bool IsIgnoredGplLine(string line) =>
        line.Length == 0 || line.StartsWith('#') || line.StartsWith(';') ||
        line.StartsWith("Columns:", StringComparison.OrdinalIgnoreCase);

    private static PaletteEntry ReadGplEntry(string line, int lineNumber, int entryIndex)
    {
        string[] parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (!TryReadRgb(parts, out Rgba color))
        {
            throw new InvalidDataException($"Invalid GIMP palette color on line {lineNumber}.");
        }

        return new PaletteEntry(color, GetGplEntryName(parts, entryIndex));
    }

    private static string GetGplEntryName(string[] parts, int entryIndex) =>
        parts.Length > 3
            ? string.Join(' ', parts.Skip(3))
            : $"Color {entryIndex + 1}";

    private static bool TryReadRgb(string[] parts, out Rgba color)
    {
        if (parts.Length < 3)
        {
            color = default;
            return false;
        }

        bool redValid = TryReadByte(parts[0], out byte red);
        bool greenValid = TryReadByte(parts[1], out byte green);
        bool blueValid = TryReadByte(parts[2], out byte blue);
        color = new Rgba(red, green, blue, 255);
        return redValid && greenValid && blueValid;
    }

    /// <summary>Reads colors from a JASC palette file.</summary>
    /// <param name="text">The contents of the palette file.</param>
    /// <returns>The colors read from the file.</returns>
    public static ColorPalette ReadPal(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        string[] lines = NormalizeLines(text);
        ValidatePalHeader(lines);
        int declaredCount = ReadDeclaredCount(lines);
        var entries = new List<PaletteEntry>(declaredCount);
        int lineIndex = 3;
        for (int index = 0; index < declaredCount; index++)
        {
            lineIndex = SkipBlankLines(lines, lineIndex);
            if (lineIndex >= lines.Length)
            {
                throw new InvalidDataException("The JASC palette ended before the declared color count.");
            }

            entries.Add(ReadPalEntry(lines[lineIndex], lineIndex, index));
            lineIndex++;
        }

        return Create("JASC palette", entries);
    }

    private static string[] NormalizeLines(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal)
        .Replace('\r', '\n')
        .Split('\n');

    private static void ValidatePalHeader(string[] lines)
    {
        if (lines.Length < 3 ||
            !string.Equals(lines[0].Trim().TrimStart('\uFEFF'), "JASC-PAL", StringComparison.OrdinalIgnoreCase) ||
            lines[1].Trim() != "0100")
        {
            throw new InvalidDataException("The JASC palette header must be 'JASC-PAL' followed by '0100'.");
        }
    }

    private static int ReadDeclaredCount(string[] lines)
    {
        if (!int.TryParse(lines[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int declaredCount) ||
            declaredCount is < 0 or > 256)
        {
            throw new InvalidDataException("The JASC palette color count is invalid.");
        }

        return declaredCount;
    }

    private static int SkipBlankLines(string[] lines, int lineIndex)
    {
        while (lineIndex < lines.Length && lines[lineIndex].Trim().Length == 0)
        {
            lineIndex++;
        }

        return lineIndex;
    }

    private static PaletteEntry ReadPalEntry(string line, int lineIndex, int entryIndex)
    {
        string[] parts = line.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (!TryReadRgb(parts, out Rgba color))
        {
            throw new InvalidDataException($"Invalid JASC palette color on line {lineIndex + 1}.");
        }

        return new PaletteEntry(color, $"Color {entryIndex + 1}");
    }

    /// <summary>Reads colors from an Animator or Animator Pro palette file.</summary>
    /// <param name="data">The contents of the palette file.</param>
    /// <returns>The colors read from the file.</returns>
    public static ColorPalette ReadCol(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Length == 768)
        {
            return ReadAnimatorCol(data, 0, 6);
        }

        if (data.Length != 776)
        {
            throw new InvalidDataException("The COL file must contain either 768 or 776 bytes.");
        }

        ValidateProColHeader(data);
        return ReadAnimatorCol(data, 8, 8, 256);
    }

    private static void ValidateProColHeader(byte[] data)
    {
        ushort magic = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(4, 2));
        ushort version = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(6, 2));
        if (magic != 0xB123 || version != 0)
        {
            throw new InvalidDataException("The COL file has an unsupported Animator Pro header.");
        }
    }

    /// <summary>Creates a palette from the colors used by an image.</summary>
    /// <param name="pixels">The image whose colors should be included.</param>
    /// <param name="maximumColors">The greatest number of colors the palette may contain.</param>
    /// <returns>The colors found in the image.</returns>
    public static ColorPalette FromPixels(IReadOnlyPixelBuffer pixels, int maximumColors = 256)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        ValidateMaximumColors(maximumColors);
        var entries = new List<PaletteEntry>();
        var seen = new HashSet<Rgba>();
        foreach (Rgba color in pixels.Span)
        {
            AddPixelColor(color, maximumColors, entries, seen);
        }

        return Create("Image palette", entries);
    }

    private static void ValidateMaximumColors(int maximumColors)
    {
        if (maximumColors is <= 0 or > 256)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumColors));
        }
    }

    private static void AddPixelColor(
        Rgba color,
        int maximumColors,
        List<PaletteEntry> entries,
        HashSet<Rgba> seen)
    {
        // Fully transparent pixels look the same, so their hidden RGB must not use up palette entries.
        Rgba normalized = color.A == 0 ? Rgba.Transparent : color;
        if (!seen.Add(normalized))
        {
            return;
        }

        if (entries.Count == maximumColors)
        {
            throw new InvalidDataException($"The image contains more than {maximumColors} distinct colors.");
        }

        entries.Add(new PaletteEntry(normalized, $"Color {entries.Count + 1}"));
    }

    private static ColorPalette ReadAnimatorCol(byte[] data, int offset, int bits, int? count = null)
    {
        int entryCount = count ?? 256;
        var entries = new List<PaletteEntry>(entryCount);
        for (int index = 0; index < entryCount; index++)
        {
            int position = offset + index * 3;
            byte red = ReadChannel(data[position], bits);
            byte green = ReadChannel(data[position + 1], bits);
            byte blue = ReadChannel(data[position + 2], bits);
            entries.Add(new PaletteEntry(new Rgba(red, green, blue, 255), $"Color {index + 1}"));
        }

        return Create("Animator Pro palette", entries);
    }

    private static byte ReadChannel(byte value, int bits)
    {
        if (bits == 8)
        {
            return value;
        }

        int maximum = (1 << bits) - 1;
        if (value > maximum)
        {
            throw new InvalidDataException("The COL file contains a color channel outside its valid range.");
        }

        return (byte)Math.Round(value * 255.0 / maximum);
    }

    private static bool TryReadByte(string value, out byte result) =>
        byte.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result);

    private static ColorPalette Create(string? name, List<PaletteEntry> entries)
    {
        if (entries.Count == 0)
        {
            throw new InvalidDataException("The palette contains no colors.");
        }

        try
        {
            return new ColorPalette(name, entries);
        }
        catch (ArgumentException exception)
        {
            throw new InvalidDataException(exception.Message, exception);
        }
    }
}
