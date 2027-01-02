using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;

namespace SpriteEditor.Core.Tests;

/// <summary>Tests palette readers and writers.</summary>
public sealed class PaletteTests
{
    /// <summary>Verifies that GIMP palette text is read correctly.</summary>
    [Fact]
    public void Should_ReadGplPalette_When_ContentsAreValid()
    {
        // arrange
        const string text = "GIMP Palette\nName: Test\n# comment\n255 0 1 Red\n2 3 4 Blue\n";

        // act
        ColourPalette palette = PaletteReader.ReadGpl(text);

        // assert
        Assert.Equal("Test", palette.Name);
        Assert.Equal(new Rgba(255, 0, 1, 255), palette.Entries[0].Colour);
    }

    /// <summary>Verifies that JASC palette text is read correctly.</summary>
    [Fact]
    public void Should_ReadPalPalette_When_ContentsAreValid()
    {
        // arrange
        const string text = "JASC-PAL\n0100\n2\n10 20 30\n40 50 60\n";

        // act
        ColourPalette palette = PaletteReader.ReadPal(text);

        // assert
        Assert.Equal(2, palette.Entries.Count);
        Assert.Equal(new Rgba(10, 20, 30, 255), palette.Entries[0].Colour);
        Assert.Equal(new Rgba(40, 50, 60, 255), palette.Entries[1].Colour);
    }

    /// <summary>Verifies that Animator Pro palette data is read correctly.</summary>
    [Fact]
    public void Should_ReadAnimatorProPalette_When_ContentsAreValid()
    {
        // arrange
        var data = new byte[776];
        data[4] = 0x23;
        data[5] = 0xB1;
        data[8] = 9;
        data[9] = 8;
        data[10] = 7;

        // act
        ColourPalette palette = PaletteReader.ReadCol(data);

        // assert
        Assert.Equal(256, palette.Entries.Count);
        Assert.Equal(new Rgba(9, 8, 7, 255), palette.Entries[0].Colour);
    }

    /// <summary>Verifies that blank lines do not hide JASC palette entries.</summary>
    [Fact]
    public void Should_SkipBlankLines_When_PalEntriesAreSeparated()
    {
        // arrange
        const string text = "JASC-PAL\n0100\n2\n1 2 3\n\n4 5 6\n";

        // act
        ColourPalette palette = PaletteReader.ReadPal(text);

        // assert
        Assert.Equal(2, palette.Entries.Count);
        Assert.Equal(new Rgba(4, 5, 6, 255), palette.Entries[1].Colour);
    }

    /// <summary>Verifies that hidden colours in transparent pixels do not consume palette entries.</summary>
    [Fact]
    public void Should_IgnoreHiddenColours_When_CreatingPaletteFromPixels()
    {
        // arrange
        var buffer = new PixelBuffer(3, 1, Rgba.Transparent)
        {
            [1, 0] = new Rgba(255, 0, 255, 0),
            [2, 0] = Rgba.Black
        };

        // act
        ColourPalette palette = PaletteReader.FromPixels(buffer);

        // assert
        Assert.Equal(2, palette.Entries.Count);
        Assert.Equal(Rgba.Transparent, palette.Entries[0].Colour);
    }

    /// <summary>Verifies that an unexpected COL file length is rejected.</summary>
    [Fact]
    public void Should_Throw_When_ColFileLengthIsUnexpected()
    {
        // arrange
        var data = new byte[11];

        // act
        Exception? exception = Record.Exception(() => PaletteReader.ReadCol(data));

        // assert
        Assert.IsType<InvalidDataException>(exception);
    }

    /// <summary>Verifies that colour channels outside the COL format are rejected.</summary>
    [Fact]
    public void Should_Throw_When_ColChannelIsInvalid()
    {
        // arrange
        var data = new byte[768];
        data[0] = 64;

        // act
        Exception? exception = Record.Exception(() => PaletteReader.ReadCol(data));

        // assert
        Assert.IsType<InvalidDataException>(exception);
    }

    /// <summary>Verifies that a palette can be written and read again.</summary>
    [Fact]
    public void Should_RoundTripPalette_When_GplFormatIsUsed()
    {
        // arrange
        var palette = new ColourPalette("Test", [new PaletteEntry(new Rgba(1, 2, 3, 255), "One")]);

        // act
        string text = PaletteWriter.WriteGpl(palette);
        ColourPalette restored = PaletteReader.ReadGpl(text);

        // assert
        Assert.Equal(palette.Entries[0].Colour, restored.Entries[0].Colour);
        Assert.Equal("Test", restored.Name);
    }
}
