using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;

namespace SpriteEditor.Core.Tests;

/// <summary>Tests making room in a palette for new colors.</summary>
public sealed class PaletteMergerTests
{
    private static readonly Rgba Red = new(255, 0, 0, 255);
    private static readonly Rgba Green = new(0, 255, 0, 255);
    private static readonly Rgba Blue = new(0, 0, 255, 255);

    /// <summary>Verifies that new colors replace unused entries, and that entries in use keep their places.</summary>
    [Fact]
    public void Should_ReplaceUnusedEntries_When_Merging()
    {
        // arrange
        ColorPalette palette = CreatePalette(Rgba.Black, Green, Rgba.White);
        PixelBuffer image = CreateImage(Rgba.Black, Rgba.White);

        // act
        ColorPalette merged = PaletteMerger.Merge(palette, image, CreateImage(Red));

        // assert
        Assert.Equal([Rgba.Black, Red, Rgba.White], GetColors(merged));
    }

    /// <summary>Verifies that an entry needed only by the added image is not replaced.</summary>
    [Fact]
    public void Should_KeepEntry_When_OnlyAddedImageUsesIt()
    {
        // arrange
        ColorPalette palette = CreatePalette(Green, Rgba.White, Rgba.Black);
        PixelBuffer image = CreateImage(Rgba.Black);

        // act
        ColorPalette merged = PaletteMerger.Merge(palette, image, CreateImage(Green, Red));

        // assert
        Assert.Equal([Green, Red, Rgba.Black], GetColors(merged));
    }

    /// <summary>Verifies that repeats of a color in use count as unused, as in palettes padded with black.</summary>
    [Fact]
    public void Should_ReplaceRepeatedEntries_When_Merging()
    {
        // arrange
        ColorPalette palette = CreatePalette(Rgba.Black, Rgba.Black, Rgba.Black);
        PixelBuffer image = CreateImage(Rgba.Black);

        // act
        ColorPalette merged = PaletteMerger.Merge(palette, image, CreateImage(Red));

        // assert
        Assert.Equal([Rgba.Black, Red, Rgba.Black], GetColors(merged));
    }

    /// <summary>Verifies that the colors covering the most pixels go first when there is not enough room.</summary>
    [Fact]
    public void Should_PreferCommonColors_When_MergingWithoutEnoughRoom()
    {
        // arrange
        ColorPalette palette = CreatePalette(Rgba.Black, Rgba.White);
        PixelBuffer image = CreateImage(Rgba.Black);

        // act
        ColorPalette merged = PaletteMerger.Merge(palette, image, CreateImage(Red, Blue, Blue, Green));

        // assert
        Assert.Equal([Rgba.Black, Blue], GetColors(merged));
    }

    /// <summary>Verifies that nothing changes when every entry is in use.</summary>
    [Fact]
    public void Should_KeepEveryEntry_When_MergingIntoFullyUsedPalette()
    {
        // arrange
        ColorPalette palette = CreatePalette(Rgba.Black, Rgba.White);
        PixelBuffer image = CreateImage(Rgba.Black, Rgba.White);

        // act
        ColorPalette merged = PaletteMerger.Merge(palette, image, CreateImage(Red));

        // assert
        Assert.Equal([Rgba.Black, Rgba.White], GetColors(merged));
    }

    /// <summary>Verifies that extending adds only new solid colors, after the existing ones.</summary>
    [Fact]
    public void Should_AppendNewColors_When_Extending()
    {
        // arrange
        ColorPalette palette = CreatePalette(Rgba.Black, Green);
        PixelBuffer added = CreateImage(Red, Green, Rgba.Transparent, Blue, Blue);

        // act
        ColorPalette extended = PaletteMerger.Extend(palette, added);

        // assert
        Assert.Equal([Rgba.Black, Green, Blue, Red], GetColors(extended));
        Assert.Equal("Test", extended.Name);
        Assert.Equal(["Color 3", "Color 4"], extended.Entries.Skip(2).Select(entry => entry.Name));
    }

    /// <summary>Verifies that a palette never grows beyond 256 colors.</summary>
    [Fact]
    public void Should_StopAt256Colors_When_Extending()
    {
        // arrange
        Rgba[] grays = Enumerable.Range(0, 255).Select(level => new Rgba((byte)level, (byte)level, (byte)level, 255)).ToArray();
        ColorPalette palette = CreatePalette(grays);

        // act
        ColorPalette extended = PaletteMerger.Extend(palette, CreateImage(Red, Blue, Blue));

        // assert
        Assert.Equal([.. grays, Blue], GetColors(extended));
    }

    private static Rgba[] GetColors(ColorPalette palette) => palette.Entries.Select(entry => entry.Color).ToArray();

    private static ColorPalette CreatePalette(params Rgba[] colors) =>
        new("Test", colors.Select(color => new PaletteEntry(color, "Old")));

    private static PixelBuffer CreateImage(params Rgba[] colors)
    {
        var pixels = new PixelBuffer(colors.Length, 1);
        for (int x = 0; x < colors.Length; x++)
        {
            pixels[x, 0] = colors[x];
        }

        return pixels;
    }
}
