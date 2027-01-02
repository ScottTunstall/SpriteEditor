using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;

namespace SpriteEditor.Core.Tests;

/// <summary>Tests how gradients mix the colors of a palette.</summary>
public sealed class GradientTests
{
    /// <summary>Verifies that the share of each color matches the position in the gradient.</summary>
    /// <param name="percent">How far through the gradient the pixels are.</param>
    /// <param name="expected">The expected number of white pixels out of 16.</param>
    [Theory]
    [InlineData(0, 0)]
    [InlineData(25, 4)]
    [InlineData(50, 8)]
    [InlineData(75, 12)]
    [InlineData(100, 16)]
    public void Should_MixColorsInProportion_When_PaletteHasOnlyEnds(int percent, int expected)
    {
        // arrange
        ColorPalette palette = Create(Rgba.Black, Rgba.White);

        // act
        Rgba[] dots = DrawAt(percent, Rgba.Black, Rgba.White, palette);

        // assert
        Assert.Equal(expected, dots.Count(dot => dot == Rgba.White));
        Assert.Equal(16 - expected, dots.Count(dot => dot == Rgba.Black));
    }

    /// <summary>Verifies that transparent is mixed in the same way, without darkening the solid color.</summary>
    /// <param name="percent">How far through the gradient the pixels are.</param>
    /// <param name="expected">The expected number of transparent pixels out of 16.</param>
    [Theory]
    [InlineData(0, 0)]
    [InlineData(25, 4)]
    [InlineData(50, 8)]
    [InlineData(100, 16)]
    public void Should_MixTransparentInProportion_When_GradientEndsTransparent(int percent, int expected)
    {
        // arrange
        ColorPalette palette = Create(Rgba.White);

        // act
        Rgba[] dots = DrawAt(percent, Rgba.White, Rgba.Transparent, palette);

        // assert
        Assert.Equal(expected, dots.Count(dot => dot == Rgba.Transparent));
        Assert.Equal(16 - expected, dots.Count(dot => dot == Rgba.White));
    }

    /// <summary>Verifies that a color the palette has is used as it is, instead of being mixed.</summary>
    [Fact]
    public void Should_UseExactColor_When_PaletteHasIt()
    {
        // arrange
        var gray = new Rgba(128, 128, 128, 255);
        ColorPalette palette = Create(Rgba.Black, gray, Rgba.White);

        // act
        Rgba[] dots = DrawAt(50, Rgba.Black, Rgba.White, palette);

        // assert
        Assert.All(dots, dot => Assert.Equal(gray, dot));
    }

    /// <summary>Verifies that shades on the way are used, but unrelated colors are not.</summary>
    [Fact]
    public void Should_IgnoreUnrelatedColors_When_PaletteHasShadesBetweenEnds()
    {
        // arrange
        var gray = new Rgba(125, 130, 135, 255);
        var brown = new Rgba(128, 64, 0, 255);
        ColorPalette palette = Create(Rgba.Black, brown, gray, Rgba.White);

        // act
        Rgba[] dots = [.. DrawAt(25, Rgba.Black, Rgba.White, palette), .. DrawAt(75, Rgba.Black, Rgba.White, palette)];

        // assert
        Assert.Equal([Rgba.Black, gray, Rgba.White], dots.Distinct().OrderBy(dot => dot.R));
    }

    /// <summary>Verifies that only the shade between the ends is used, not ones to the side, past the ends, or transparent.</summary>
    /// <param name="percent">How far through the gradient the pixels are.</param>
    /// <param name="expectedFirst">The expected number of pixels in the first color.</param>
    /// <param name="expectedMiddle">The expected number of pixels in the shade between.</param>
    [Theory]
    [InlineData(0, 16, 0)]
    [InlineData(25, 8, 8)]
    [InlineData(50, 0, 16)]
    [InlineData(75, 0, 8)]
    [InlineData(100, 0, 0)]
    public void Should_PassThroughShadeBetween_When_EndsAreBothColored(int percent, int expectedFirst, int expectedMiddle)
    {
        // arrange
        var first = new Rgba(200, 40, 60, 255);
        var middle = new Rgba(120, 120, 140, 255);
        var second = new Rgba(40, 200, 220, 255);
        var pastFirst = new Rgba(230, 10, 30, 255);
        var pastSecond = new Rgba(20, 220, 240, 255);
        var besideRed = new Rgba(190, 120, 140, 255);
        var besideGreen = new Rgba(120, 190, 140, 255);
        var besideBlue = new Rgba(120, 120, 70, 255);
        ColorPalette palette = Create(
            Rgba.Transparent, pastSecond, second, besideRed, besideGreen, besideBlue, middle, first, pastFirst);

        // act
        Rgba[] dots = DrawAt(percent, first, second, palette);

        // assert
        Assert.Equal(
            (expectedFirst, expectedMiddle, 16 - expectedFirst - expectedMiddle),
            (dots.Count(dot => dot == first), dots.Count(dot => dot == middle), dots.Count(dot => dot == second)));
    }

    /// <summary>Verifies that a gradient between two equal colors is that color throughout.</summary>
    [Fact]
    public void Should_FillWithOneColor_When_EndsAreTheSame()
    {
        // arrange
        ColorPalette palette = Create(Rgba.Black, Rgba.White);

        // act
        Rgba[] dots = DrawAt(50, Rgba.White, Rgba.White, palette);

        // assert
        Assert.All(dots, dot => Assert.Equal(Rgba.White, dot));
    }

    /// <summary>Verifies that half and half gives an even checkered pattern.</summary>
    [Fact]
    public void Should_SpreadDotsEvenly_When_ColorsAreMixedEqually()
    {
        // arrange
        ColorPalette palette = Create(Rgba.Black, Rgba.White);

        // act
        Rgba[] dots = DrawAt(50, Rgba.Black, Rgba.White, palette);

        // assert
        Assert.All(Enumerable.Range(0, 16), index =>
            Assert.Equal((index % 4 + index / 4) % 2 == 0 ? Rgba.White : Rgba.Black, dots[index]));
    }

    // The gradient is so long that all 16 pixels are at the same place in it.
    private static Rgba[] DrawAt(int percent, Rgba first, Rgba second, ColorPalette palette)
    {
        const int length = 1_000_000;
        var pixels = new PixelBuffer(4, 4);
        var start = new PixelPoint(-percent * (length / 100), 0);
        PixelPainter.DrawLinearGradient(pixels, null, start, start.Offset(length, 0), first, second, palette);
        return pixels.ToArray();
    }

    private static ColorPalette Create(params Rgba[] colors) =>
        new("Test", colors.Select(color => new PaletteEntry(color, "Color")));
}
