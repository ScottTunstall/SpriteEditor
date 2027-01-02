using System.Buffers.Binary;
using System.Globalization;
using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Core.Palettes;

/// <summary>Readers for the palette formats documented by LibreSprite.</summary>
public static class PaletteReader
{
    /// <summary>Reads colours from a GIMP palette file.</summary>
    /// <param name="text">The contents of the palette file.</param>
    /// <returns>The colours read from the file.</returns>
    public static ColourPalette ReadGpl(string text)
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
        if (!TryReadRgb(parts, out Rgba colour))
        {
            throw new InvalidDataException($"Invalid GIMP palette colour on line {lineNumber}.");
        }

        return new PaletteEntry(colour, GetGplEntryName(parts, entryIndex));
    }

    private static string GetGplEntryName(string[] parts, int entryIndex) =>
        parts.Length > 3
            ? string.Join(' ', parts.Skip(3))
            : $"Colour {entryIndex + 1}";

    private static bool TryReadRgb(string[] parts, out Rgba colour)
    {
        if (parts.Length < 3)
        {
            colour = default;
            return false;
        }

        bool redValid = TryReadByte(parts[0], out byte red);
        bool greenValid = TryReadByte(parts[1], out byte green);
        bool blueValid = TryReadByte(parts[2], out byte blue);
        colour = new Rgba(red, green, blue, 255);
        return redValid && greenValid && blueValid;
    }

    /// <summary>Reads colours from a JASC palette file.</summary>
    /// <param name="text">The contents of the palette file.</param>
    /// <returns>The colours read from the file.</returns>
    public static ColourPalette ReadPal(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        string[] lines = NormaliseLines(text);
        ValidatePalHeader(lines);
        int declaredCount = ReadDeclaredCount(lines);
        var entries = new List<PaletteEntry>(declaredCount);
        int lineIndex = 3;
        for (int index = 0; index < declaredCount; index++)
        {
            lineIndex = SkipBlankLines(lines, lineIndex);
            if (lineIndex >= lines.Length)
            {
                throw new InvalidDataException("The JASC palette ended before the declared colour count.");
            }

            entries.Add(ReadPalEntry(lines[lineIndex], lineIndex, index));
            lineIndex++;
        }

        return Create("JASC palette", entries);
    }

    private static string[] NormaliseLines(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal)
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
            throw new InvalidDataException("The JASC palette colour count is invalid.");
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
        if (!TryReadRgb(parts, out Rgba colour))
        {
            throw new InvalidDataException($"Invalid JASC palette colour on line {lineIndex + 1}.");
        }

        return new PaletteEntry(colour, $"Colour {entryIndex + 1}");
    }

    /// <summary>Reads colours from an Animator or Animator Pro palette file.</summary>
    /// <param name="data">The contents of the palette file.</param>
    /// <returns>The colours read from the file.</returns>
    public static ColourPalette ReadCol(byte[] data)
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

    /// <summary>Creates a palette from the colours used by an image.</summary>
    /// <param name="pixels">The image whose colours should be included.</param>
    /// <param name="maximumColours">The greatest number of colours the palette may contain.</param>
    /// <returns>The colours found in the image.</returns>
    public static ColourPalette FromPixels(IReadOnlyPixelBuffer pixels, int maximumColours = 256)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        ValidateMaximumColours(maximumColours);
        var entries = new List<PaletteEntry>();
        var seen = new HashSet<Rgba>();
        foreach (Rgba colour in pixels.Span)
        {
            AddPixelColour(colour, maximumColours, entries, seen);
        }

        return Create("Image palette", entries);
    }

    private static void ValidateMaximumColours(int maximumColours)
    {
        if (maximumColours is <= 0 or > 256)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumColours));
        }
    }

    private static void AddPixelColour(
        Rgba colour,
        int maximumColours,
        List<PaletteEntry> entries,
        HashSet<Rgba> seen)
    {
        // Fully transparent pixels look the same, so their hidden RGB must not use up palette entries.
        Rgba normalised = colour.A == 0 ? Rgba.Transparent : colour;
        if (!seen.Add(normalised))
        {
            return;
        }

        if (entries.Count == maximumColours)
        {
            throw new InvalidDataException($"The image contains more than {maximumColours} distinct colours.");
        }

        entries.Add(new PaletteEntry(normalised, $"Colour {entries.Count + 1}"));
    }

    private static ColourPalette ReadAnimatorCol(byte[] data, int offset, int bits, int? count = null)
    {
        int entryCount = count ?? 256;
        var entries = new List<PaletteEntry>(entryCount);
        for (int index = 0; index < entryCount; index++)
        {
            int position = offset + index * 3;
            byte red = ReadChannel(data[position], bits);
            byte green = ReadChannel(data[position + 1], bits);
            byte blue = ReadChannel(data[position + 2], bits);
            entries.Add(new PaletteEntry(new Rgba(red, green, blue, 255), $"Colour {index + 1}"));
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
            throw new InvalidDataException("The COL file contains a colour channel outside its valid range.");
        }

        return (byte)Math.Round(value * 255.0 / maximum);
    }

    private static bool TryReadByte(string value, out byte result) =>
        byte.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result);

    private static ColourPalette Create(string? name, List<PaletteEntry> entries)
    {
        if (entries.Count == 0)
        {
            throw new InvalidDataException("The palette contains no colours.");
        }

        try
        {
            return new ColourPalette(name, entries);
        }
        catch (ArgumentException exception)
        {
            throw new InvalidDataException(exception.Message, exception);
        }
    }
}
