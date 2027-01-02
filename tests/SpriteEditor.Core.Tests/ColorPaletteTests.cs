using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;

namespace SpriteEditor.Core.Tests;

/// <summary>Tests matching colors to a palette.</summary>
public sealed class ColorPaletteTests
{
    private static readonly Rgba Red = new(255, 0, 0, 255);

    /// <summary>Verifies that the closest color is chosen, and that exact matches are kept.</summary>
    /// <param name="red">The red channel of the color to match.</param>
    /// <param name="green">The green channel of the color to match.</param>
    /// <param name="blue">The blue channel of the color to match.</param>
    /// <param name="expected">The position of the expected palette color.</param>
    [Theory]
    [InlineData(0, 0, 0, 0)]
    [InlineData(255, 0, 0, 2)]
    [InlineData(127, 127, 127, 0)]
    [InlineData(128, 128, 128, 1)]
    [InlineData(200, 60, 60, 2)]
    [InlineData(200, 240, 200, 1)]
    [InlineData(200, 200, 240, 1)]
    public void Should_FindClosestColor_When_ColorIsSolid(byte red, byte green, byte blue, int expected)
    {
        // arrange
        ColorPalette palette = Create(Rgba.Black, Rgba.White, Red);

        // act
        Rgba closest = palette.GetClosest(new Rgba(red, green, blue, 255));

        // assert
        Assert.Equal(palette.Entries[expected].Color, closest);
    }

    /// <summary>Verifies that transparent is always available, even when the palette does not list it.</summary>
    [Fact]
    public void Should_StayTransparent_When_ColorIsTransparent()
    {
        // arrange
        ColorPalette palette = Create(Rgba.White);

        // act
        Rgba closest = palette.GetClosest(Red.WithAlpha(0));

        // assert
        Assert.Equal(Rgba.Transparent, closest);
    }

    /// <summary>Verifies that black does not become transparent, though both have the same hidden channels.</summary>
    [Fact]
    public void Should_StaySolid_When_PaletteListsTransparent()
    {
        // arrange
        ColorPalette palette = Create(Rgba.Transparent, Red);

        // act
        Rgba closest = palette.GetClosest(Rgba.Black);

        // assert
        Assert.Equal(Red, closest);
    }

    /// <summary>Verifies that a palette made from an empty picture still works.</summary>
    [Fact]
    public void Should_UseTransparent_When_PaletteHasNoSolidColors()
    {
        // arrange
        ColorPalette palette = Create(Rgba.Transparent);

        // act
        Rgba closest = palette.GetClosest(Red);

        // assert
        Assert.Equal(Rgba.Transparent, closest);
    }

    /// <summary>Verifies that an image is converted without changing the original.</summary>
    [Fact]
    public void Should_ConvertCopy_When_PaletteIsApplied()
    {
        // arrange
        ColorPalette palette = Create(Rgba.Black, Red);
        var pixels = new PixelBuffer(2, 2, new Rgba(20, 20, 20, 255))
        {
            [1, 0] = new Rgba(250, 90, 90, 255),
            [0, 1] = Rgba.Transparent
        };

        // act
        PixelBuffer result = palette.Apply(pixels);

        // assert
        Assert.Equal([Rgba.Black, Red, Rgba.Transparent, Rgba.Black], result.ToArray());
        Assert.Equal(new Rgba(20, 20, 20, 255), pixels[0, 0]);
    }

    /// <summary>Verifies that an image matches only when every solid color is in the palette.</summary>
    /// <param name="red">The red channel of one pixel.</param>
    /// <param name="alpha">The alpha channel of that pixel.</param>
    /// <param name="expected">Whether the image should match.</param>
    [Theory]
    [InlineData(255, 255, true)]
    [InlineData(254, 255, false)]
    [InlineData(254, 0, true)]
    public void Should_CheckEveryColor_When_ImageIsCompared(byte red, byte alpha, bool expected)
    {
        // arrange
        ColorPalette palette = Create(Rgba.Black, Red);
        var pixels = new PixelBuffer(3, 1, Rgba.Black) { [2, 0] = new Rgba(red, 0, 0, alpha) };

        // act
        bool matches = palette.HasAllColors(pixels);

        // assert
        Assert.Equal(expected, matches);
    }

    /// <summary>Verifies that an image keeps the current palette when it can be drawn with it.</summary>
    [Fact]
    public void Should_KeepPalette_When_ImageHasNoOtherColors()
    {
        // arrange
        ColorPalette palette = Create(Rgba.Black, Rgba.White, Red);

        // act
        ColorPalette chosen = palette.ChooseFor(new PixelBuffer(2, 1, Rgba.White));

        // assert
        Assert.Same(palette, chosen);
    }

    /// <summary>Verifies that an image with other colors gets a palette of exactly its own colors.</summary>
    [Fact]
    public void Should_UseOwnColors_When_ImageHasOtherColors()
    {
        // arrange
        ColorPalette palette = Create(Rgba.Black, Rgba.White);

        // act
        ColorPalette chosen = palette.ChooseFor(new PixelBuffer(2, 1, Red) { [1, 0] = Rgba.White });

        // assert
        Assert.Equal([Red, Rgba.White], chosen.Entries.Select(entry => entry.Color));
    }

    /// <summary>Verifies that an image with too many colors for a palette keeps the current one.</summary>
    /// <param name="colors">The number of colors in the image.</param>
    /// <param name="expected">The expected number of palette colors.</param>
    [Theory]
    [InlineData(256, 256)]
    [InlineData(257, 1)]
    public void Should_KeepPalette_When_ImageHasTooManyColors(int colors, int expected)
    {
        // arrange
        ColorPalette palette = Create(Rgba.White);
        var pixels = new PixelBuffer(colors, 1);
        for (int x = 0; x < colors; x++)
        {
            pixels[x, 0] = new Rgba((byte)x, (byte)(x / 256), 9, 255);
        }

        // act
        ColorPalette chosen = palette.ChooseFor(pixels);

        // assert
        Assert.Equal(expected, chosen.Entries.Count);
    }

    private static ColorPalette Create(params Rgba[] colors) =>
        new("Test", colors.Select(color => new PaletteEntry(color, "Color")));
}
