using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;

namespace SpriteEditor.Core.Tests;

/// <summary>Tests matching colours to a palette.</summary>
public sealed class ColourPaletteTests
{
    private static readonly Rgba Red = new(255, 0, 0, 255);

    /// <summary>Verifies that the closest colour is chosen, and that exact matches are kept.</summary>
    /// <param name="red">The red channel of the colour to match.</param>
    /// <param name="green">The green channel of the colour to match.</param>
    /// <param name="blue">The blue channel of the colour to match.</param>
    /// <param name="expected">The position of the expected palette colour.</param>
    [Theory]
    [InlineData(0, 0, 0, 0)]
    [InlineData(255, 0, 0, 2)]
    [InlineData(127, 127, 127, 0)]
    [InlineData(128, 128, 128, 1)]
    [InlineData(200, 60, 60, 2)]
    [InlineData(200, 240, 200, 1)]
    [InlineData(200, 200, 240, 1)]
    public void Should_FindClosestColour_When_ColourIsSolid(byte red, byte green, byte blue, int expected)
    {
        // arrange
        ColourPalette palette = Create(Rgba.Black, Rgba.White, Red);

        // act
        Rgba closest = palette.GetClosest(new Rgba(red, green, blue, 255));

        // assert
        Assert.Equal(palette.Entries[expected].Colour, closest);
    }

    /// <summary>Verifies that transparent is always available, even when the palette does not list it.</summary>
    [Fact]
    public void Should_StayTransparent_When_ColourIsTransparent()
    {
        // arrange
        ColourPalette palette = Create(Rgba.White);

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
        ColourPalette palette = Create(Rgba.Transparent, Red);

        // act
        Rgba closest = palette.GetClosest(Rgba.Black);

        // assert
        Assert.Equal(Red, closest);
    }

    /// <summary>Verifies that a palette made from an empty picture still works.</summary>
    [Fact]
    public void Should_UseTransparent_When_PaletteHasNoSolidColours()
    {
        // arrange
        ColourPalette palette = Create(Rgba.Transparent);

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
        ColourPalette palette = Create(Rgba.Black, Red);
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

    /// <summary>Verifies that an image matches only when every solid colour is in the palette.</summary>
    /// <param name="red">The red channel of one pixel.</param>
    /// <param name="alpha">The alpha channel of that pixel.</param>
    /// <param name="expected">Whether the image should match.</param>
    [Theory]
    [InlineData(255, 255, true)]
    [InlineData(254, 255, false)]
    [InlineData(254, 0, true)]
    public void Should_CheckEveryColour_When_ImageIsCompared(byte red, byte alpha, bool expected)
    {
        // arrange
        ColourPalette palette = Create(Rgba.Black, Red);
        var pixels = new PixelBuffer(3, 1, Rgba.Black) { [2, 0] = new Rgba(red, 0, 0, alpha) };

        // act
        bool matches = palette.HasAllColours(pixels);

        // assert
        Assert.Equal(expected, matches);
    }

    /// <summary>Verifies that an image keeps the current palette when it can be drawn with it.</summary>
    [Fact]
    public void Should_KeepPalette_When_ImageHasNoOtherColours()
    {
        // arrange
        ColourPalette palette = Create(Rgba.Black, Rgba.White, Red);

        // act
        ColourPalette chosen = palette.ChooseFor(new PixelBuffer(2, 1, Rgba.White));

        // assert
        Assert.Same(palette, chosen);
    }

    /// <summary>Verifies that an image with other colours gets a palette of exactly its own colours.</summary>
    [Fact]
    public void Should_UseOwnColours_When_ImageHasOtherColours()
    {
        // arrange
        ColourPalette palette = Create(Rgba.Black, Rgba.White);

        // act
        ColourPalette chosen = palette.ChooseFor(new PixelBuffer(2, 1, Red) { [1, 0] = Rgba.White });

        // assert
        Assert.Equal([Red, Rgba.White], chosen.Entries.Select(entry => entry.Colour));
    }

    /// <summary>Verifies that an image with too many colours for a palette keeps the current one.</summary>
    /// <param name="colours">The number of colours in the image.</param>
    /// <param name="expected">The expected number of palette colours.</param>
    [Theory]
    [InlineData(256, 256)]
    [InlineData(257, 1)]
    public void Should_KeepPalette_When_ImageHasTooManyColours(int colours, int expected)
    {
        // arrange
        ColourPalette palette = Create(Rgba.White);
        var pixels = new PixelBuffer(colours, 1);
        for (int x = 0; x < colours; x++)
        {
            pixels[x, 0] = new Rgba((byte)x, (byte)(x / 256), 9, 255);
        }

        // act
        ColourPalette chosen = palette.ChooseFor(pixels);

        // assert
        Assert.Equal(expected, chosen.Entries.Count);
    }

    private static ColourPalette Create(params Rgba[] colours) =>
        new("Test", colours.Select(colour => new PaletteEntry(colour, "Colour")));
}
