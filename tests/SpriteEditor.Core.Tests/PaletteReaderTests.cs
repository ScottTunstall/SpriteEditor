using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;

namespace SpriteEditor.Core.Tests;

/// <summary>Tests reading palette files, including damaged ones.</summary>
public sealed class PaletteReaderTests
{
    /// <summary>Verifies that the extra lines GIMP writes are not mistaken for colours.</summary>
    [Fact]
    public void Should_IgnoreExtraLines_When_GplWasSavedByGimp()
    {
        // arrange
        const string text = "GIMP Palette\nName: Bears\nColumns: 16\n#\n\n  8   9  10\tgrey3\n; note\n255 255 255\tWhite\n";

        // act
        ColourPalette palette = PaletteReader.ReadGpl(text);

        // assert
        Assert.Equal("Bears", palette.Name);
        Assert.Equal(
            [new PaletteEntry(new Rgba(8, 9, 10, 255), "grey3"), new PaletteEntry(Rgba.White, "White")],
            palette.Entries);
    }

    /// <summary>Verifies that names may have several words, and that unnamed colours are numbered.</summary>
    [Fact]
    public void Should_NameColours_When_GplNamesAreLongOrMissing()
    {
        // arrange
        const string text = "GIMP Palette\n1 2 3 Dark Forest Green\n4 5 6\n";

        // act
        ColourPalette palette = PaletteReader.ReadGpl(text);

        // assert
        Assert.Equal("Palette", palette.Name);
        Assert.Equal(["Dark Forest Green", "Colour 2"], palette.Entries.Select(entry => entry.Name));
    }

    /// <summary>Verifies that files with the wrong first line, or without colours, are rejected.</summary>
    /// <param name="first">The first line of the file.</param>
    /// <param name="second">The second line of the file.</param>
    [Theory]
    [InlineData("", "1 2 3")]
    [InlineData("JASC-PAL", "1 2 3")]
    [InlineData("GIMP Palette", "")]
    [InlineData("GIMP Palette", "Name: Empty")]
    public void Should_Throw_When_GplHasWrongHeaderOrNoColours(string first, string second)
    {
        // arrange
        string text = $"{first}\n{second}\n";

        // act
        Action act = () => PaletteReader.ReadGpl(text);

        // assert
        Assert.Throws<InvalidDataException>(act);
    }

    /// <summary>Verifies that the message says which line is wrong.</summary>
    /// <param name="line">The line to reject.</param>
    [Theory]
    [InlineData("1 2")]
    [InlineData("256 0 0")]
    [InlineData("0 256 0")]
    [InlineData("0 0 256")]
    [InlineData("-1 0 0")]
    [InlineData("red 0 0")]
    public void Should_ReportLineNumber_When_GplColourIsInvalid(string line)
    {
        // arrange
        string text = $"GIMP Palette\n# comment\n1 2 3\n{line}\n";

        // act
        Action act = () => PaletteReader.ReadGpl(text);

        // assert
        Assert.Contains("line 4", Assert.Throws<InvalidDataException>(act).Message, StringComparison.Ordinal);
    }

    /// <summary>Verifies that a palette is limited to 256 colours.</summary>
    [Fact]
    public void Should_Throw_When_GplHasTooManyColours()
    {
        // arrange
        string text = "GIMP Palette\n" + string.Concat(Enumerable.Repeat("1 2 3\n", 257));

        // act
        Action act = () => PaletteReader.ReadGpl(text);

        // assert
        Assert.Throws<InvalidDataException>(act);
    }

    /// <summary>Verifies that files from Windows and old Mac computers can be read.</summary>
    /// <param name="lineEnding">The characters that end each line.</param>
    [Theory]
    [InlineData("\r\n")]
    [InlineData("\r")]
    [InlineData("\n")]
    public void Should_ReadEveryColour_When_PalUsesOtherLineEndings(string lineEnding)
    {
        // arrange
        string text = string.Join(lineEnding, "JASC-PAL", "0100", "2", "1 2 3", "4 5 6", "");

        // act
        ColourPalette palette = PaletteReader.ReadPal(text);

        // assert
        Assert.Equal(
            [new PaletteEntry(new Rgba(1, 2, 3, 255), "Colour 1"), new PaletteEntry(new Rgba(4, 5, 6, 255), "Colour 2")],
            palette.Entries);
    }

    /// <summary>Verifies that the largest allowed palette can be read.</summary>
    [Fact]
    public void Should_ReadEveryColour_When_PalIsFull()
    {
        // arrange
        string text = "JASC-PAL\n0100\n256\n" + string.Concat(Enumerable.Range(0, 256).Select(index => $"{index} 0 0\n"));

        // act
        ColourPalette palette = PaletteReader.ReadPal(text);

        // assert
        Assert.Equal(256, palette.Entries.Count);
        Assert.Equal(new Rgba(255, 0, 0, 255), palette.Entries[255].Colour);
    }

    /// <summary>Verifies that a damaged JASC palette is rejected with a useful message.</summary>
    /// <param name="lines">The lines of the file, separated by '|'.</param>
    /// <param name="expected">Part of the message to expect.</param>
    [Theory]
    [InlineData("JASC|0100|1|1 2 3", "header")]
    [InlineData("JASC-PAL|0200|1|1 2 3", "header")]
    [InlineData("JASC-PAL|0100", "header")]
    [InlineData("JASC-PAL|0100|-1|1 2 3", "count is invalid")]
    [InlineData("JASC-PAL|0100|257|1 2 3", "count is invalid")]
    [InlineData("JASC-PAL|0100|many|1 2 3", "count is invalid")]
    [InlineData("JASC-PAL|0100|0", "no colours")]
    [InlineData("JASC-PAL|0100|2|1 2 3", "ended before")]
    public void Should_ExplainProblem_When_PalIsDamaged(string lines, string expected)
    {
        // arrange
        string text = lines.Replace('|', '\n');

        // act
        Action act = () => PaletteReader.ReadPal(text);

        // assert
        Assert.Contains(expected, Assert.Throws<InvalidDataException>(act).Message, StringComparison.Ordinal);
    }

    /// <summary>Verifies that the message says which line is wrong.</summary>
    [Fact]
    public void Should_ReportLineNumber_When_PalColourIsInvalid()
    {
        // arrange
        const string text = "JASC-PAL\n0100\n2\n1 2 3\n4 5 300\n";

        // act
        Action act = () => PaletteReader.ReadPal(text);

        // assert
        Assert.Contains("line 5", Assert.Throws<InvalidDataException>(act).Message, StringComparison.Ordinal);
    }

    /// <summary>Verifies that the 0 to 63 range of the older format becomes 0 to 255.</summary>
    [Fact]
    public void Should_BrightenColours_When_ColUsesSixBits()
    {
        // arrange
        var data = new byte[768];
        data[3] = 63;
        data[4] = 32;
        data[767] = 1;

        // act
        ColourPalette palette = PaletteReader.ReadCol(data);

        // assert
        Assert.Equal(256, palette.Entries.Count);
        Assert.Equal(Rgba.Black, palette.Entries[0].Colour);
        Assert.Equal(new PaletteEntry(new Rgba(255, 130, 0, 255), "Colour 2"), palette.Entries[1]);
        Assert.Equal(new Rgba(0, 0, 4, 255), palette.Entries[255].Colour);
    }

    /// <summary>Verifies that the newer format is read without changing its colours.</summary>
    [Fact]
    public void Should_KeepColoursExact_When_ColUsesEightBits()
    {
        // arrange
        byte[] data = CreateProCol();
        data[11] = 255;
        data[12] = 64;
        data[775] = 1;

        // act
        ColourPalette palette = PaletteReader.ReadCol(data);

        // assert
        Assert.Equal(256, palette.Entries.Count);
        Assert.Equal(new Rgba(255, 64, 0, 255), palette.Entries[1].Colour);
        Assert.Equal(new Rgba(0, 0, 1, 255), palette.Entries[255].Colour);
    }

    /// <summary>Verifies that files of the right size but another type are rejected.</summary>
    /// <param name="position">The header byte to damage.</param>
    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    public void Should_Throw_When_ProColHeaderIsWrong(int position)
    {
        // arrange
        byte[] data = CreateProCol();
        data[position] ^= 1;

        // act
        Action act = () => PaletteReader.ReadCol(data);

        // assert
        Assert.Throws<InvalidDataException>(act);
    }

    /// <summary>Verifies that files that are too short or too long are rejected.</summary>
    /// <param name="length">The size of the file.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(767)]
    [InlineData(769)]
    [InlineData(775)]
    [InlineData(777)]
    public void Should_Throw_When_ColLengthIsWrong(int length)
    {
        // arrange
        byte[] data = new byte[length];

        // act
        Action act = () => PaletteReader.ReadCol(data);

        // assert
        Assert.Contains("768 or 776", Assert.Throws<InvalidDataException>(act).Message, StringComparison.Ordinal);
    }

    /// <summary>Verifies that colours are listed in the order they appear.</summary>
    [Fact]
    public void Should_ListEachColourOnce_When_CreatingPaletteFromPixels()
    {
        // arrange
        var pixels = new PixelBuffer(4, 1, Rgba.White) { [1, 0] = Rgba.Black, [3, 0] = Rgba.Black };

        // act
        ColourPalette palette = PaletteReader.FromPixels(pixels, 2);

        // assert
        Assert.Equal([new PaletteEntry(Rgba.White, "Colour 1"), new PaletteEntry(Rgba.Black, "Colour 2")], palette.Entries);
    }

    /// <summary>Verifies that an image with more colours than allowed is rejected.</summary>
    [Fact]
    public void Should_Throw_When_ImageHasTooManyColours()
    {
        // arrange
        var pixels = new PixelBuffer(2, 1, Rgba.White) { [1, 0] = Rgba.Black };

        // act
        Action act = () => PaletteReader.FromPixels(pixels, 1);

        // assert
        Assert.Throws<InvalidDataException>(act);
    }

    /// <summary>Verifies that the limit must be between 1 and 256.</summary>
    /// <param name="maximumColours">The limit to reject.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(257)]
    public void Should_Throw_When_MaximumColoursIsOutOfRange(int maximumColours)
    {
        // arrange
        var pixels = new PixelBuffer(1, 1, Rgba.White);

        // act
        Action act = () => PaletteReader.FromPixels(pixels, maximumColours);

        // assert
        Assert.Throws<ArgumentOutOfRangeException>(act);
    }

    private static byte[] CreateProCol()
    {
        var data = new byte[776];
        data[4] = 0x23;
        data[5] = 0xB1;
        return data;
    }
}
