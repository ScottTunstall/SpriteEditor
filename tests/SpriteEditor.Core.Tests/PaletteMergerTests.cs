using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;

namespace SpriteEditor.Core.Tests;

/// <summary>Tests making room in a palette for new colours.</summary>
public sealed class PaletteMergerTests
{
    private static readonly Rgba Red = new(255, 0, 0, 255);
    private static readonly Rgba Green = new(0, 255, 0, 255);
    private static readonly Rgba Blue = new(0, 0, 255, 255);

    /// <summary>Verifies that new colours replace unused entries, and that entries in use keep their places.</summary>
    [Fact]
    public void Should_ReplaceUnusedEntries_When_Merging()
    {
        // arrange
        ColourPalette palette = CreatePalette(Rgba.Black, Green, Rgba.White);
        PixelBuffer image = CreateImage(Rgba.Black, Rgba.White);

        // act
        ColourPalette merged = PaletteMerger.Merge(palette, image, CreateImage(Red));

        // assert
        Assert.Equal([Rgba.Black, Red, Rgba.White], GetColours(merged));
    }

    /// <summary>Verifies that an entry needed only by the added image is not replaced.</summary>
    [Fact]
    public void Should_KeepEntry_When_OnlyAddedImageUsesIt()
    {
        // arrange
        ColourPalette palette = CreatePalette(Green, Rgba.White, Rgba.Black);
        PixelBuffer image = CreateImage(Rgba.Black);

        // act
        ColourPalette merged = PaletteMerger.Merge(palette, image, CreateImage(Green, Red));

        // assert
        Assert.Equal([Green, Red, Rgba.Black], GetColours(merged));
    }

    /// <summary>Verifies that repeats of a colour in use count as unused, as in palettes padded with black.</summary>
    [Fact]
    public void Should_ReplaceRepeatedEntries_When_Merging()
    {
        // arrange
        ColourPalette palette = CreatePalette(Rgba.Black, Rgba.Black, Rgba.Black);
        PixelBuffer image = CreateImage(Rgba.Black);

        // act
        ColourPalette merged = PaletteMerger.Merge(palette, image, CreateImage(Red));

        // assert
        Assert.Equal([Rgba.Black, Red, Rgba.Black], GetColours(merged));
    }

    /// <summary>Verifies that the colours covering the most pixels go first when there is not enough room.</summary>
    [Fact]
    public void Should_PreferCommonColours_When_MergingWithoutEnoughRoom()
    {
        // arrange
        ColourPalette palette = CreatePalette(Rgba.Black, Rgba.White);
        PixelBuffer image = CreateImage(Rgba.Black);

        // act
        ColourPalette merged = PaletteMerger.Merge(palette, image, CreateImage(Red, Blue, Blue, Green));

        // assert
        Assert.Equal([Rgba.Black, Blue], GetColours(merged));
    }

    /// <summary>Verifies that nothing changes when every entry is in use.</summary>
    [Fact]
    public void Should_KeepEveryEntry_When_MergingIntoFullyUsedPalette()
    {
        // arrange
        ColourPalette palette = CreatePalette(Rgba.Black, Rgba.White);
        PixelBuffer image = CreateImage(Rgba.Black, Rgba.White);

        // act
        ColourPalette merged = PaletteMerger.Merge(palette, image, CreateImage(Red));

        // assert
        Assert.Equal([Rgba.Black, Rgba.White], GetColours(merged));
    }

    /// <summary>Verifies that extending adds only new solid colours, after the existing ones.</summary>
    [Fact]
    public void Should_AppendNewColours_When_Extending()
    {
        // arrange
        ColourPalette palette = CreatePalette(Rgba.Black, Green);
        PixelBuffer added = CreateImage(Red, Green, Rgba.Transparent, Blue, Blue);

        // act
        ColourPalette extended = PaletteMerger.Extend(palette, added);

        // assert
        Assert.Equal([Rgba.Black, Green, Blue, Red], GetColours(extended));
        Assert.Equal("Test", extended.Name);
        Assert.Equal(["Colour 3", "Colour 4"], extended.Entries.Skip(2).Select(entry => entry.Name));
    }

    /// <summary>Verifies that a palette never grows beyond 256 colours.</summary>
    [Fact]
    public void Should_StopAt256Colours_When_Extending()
    {
        // arrange
        Rgba[] greys = Enumerable.Range(0, 255).Select(level => new Rgba((byte)level, (byte)level, (byte)level, 255)).ToArray();
        ColourPalette palette = CreatePalette(greys);

        // act
        ColourPalette extended = PaletteMerger.Extend(palette, CreateImage(Red, Blue, Blue));

        // assert
        Assert.Equal([.. greys, Blue], GetColours(extended));
    }

    private static Rgba[] GetColours(ColourPalette palette) => palette.Entries.Select(entry => entry.Colour).ToArray();

    private static ColourPalette CreatePalette(params Rgba[] colours) =>
        new("Test", colours.Select(colour => new PaletteEntry(colour, "Old")));

    private static PixelBuffer CreateImage(params Rgba[] colours)
    {
        var pixels = new PixelBuffer(colours.Length, 1);
        for (int x = 0; x < colours.Length; x++)
        {
            pixels[x, 0] = colours[x];
        }

        return pixels;
    }
}
