using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Core.Tests;

/// <summary>Tests colour values and colour comparisons.</summary>
public sealed class RgbaTests
{
    /// <summary>Verifies that a colour survives conversion to and from its integer representation.</summary>
    [Fact]
    public void Should_RoundTripColour_When_IntegerRepresentationIsUsed()
    {
        // arrange
        var colour = new Rgba(1, 2, 3, 255);

        // act
        Rgba restored = Rgba.FromArgb(colour.ToArgb());

        // assert
        Assert.Equal(colour, restored);
    }

    /// <summary>Verifies that a colour is always solid or fully transparent, however it is made.</summary>
    /// <param name="alpha">The alpha value asked for.</param>
    /// <param name="expected">The alpha value the colour should have.</param>
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 0)]
    [InlineData(127, 0)]
    [InlineData(128, 255)]
    [InlineData(254, 255)]
    [InlineData(255, 255)]
    public void Should_BeSolidOrTransparent_When_AlphaIsProvided(byte alpha, byte expected)
    {
        // arrange
        int argb = (alpha << 24) | 0x010203;

        // act
        Rgba[] colours = [new(1, 2, 3, alpha), Rgba.Black.WithAlpha(alpha), Rgba.White with { A = alpha }, Rgba.FromArgb(argb)];

        // assert
        Assert.All(colours, colour => Assert.Equal(expected, colour.A));
    }

    /// <summary>Verifies that making a colour transparent or solid keeps its other channels.</summary>
    [Fact]
    public void Should_KeepOtherChannels_When_AlphaIsChanged()
    {
        // arrange
        var colour = new Rgba(1, 2, 3, 255);

        // act
        Rgba changed = colour.WithAlpha(0);

        // assert
        Assert.Equal((1, 2, 3, 0), (changed.R, changed.G, changed.B, changed.A));
    }

    /// <summary>Verifies that hidden RGB values do not affect comparisons of transparent colours.</summary>
    [Fact]
    public void Should_IgnoreHiddenColours_When_BothColoursAreTransparent()
    {
        // arrange
        var first = new Rgba(255, 0, 255, 0);
        var second = Rgba.Black.WithAlpha(0);

        // act
        int difference = first.Difference(second);

        // assert
        Assert.Equal(0, difference);
    }

    /// <summary>Verifies that a transparent colour still differs from an opaque one.</summary>
    [Fact]
    public void Should_ReportFullDifference_When_OnlyOneColourIsTransparent()
    {
        // arrange
        var magenta = new Rgba(255, 0, 255, 0);

        // act
        int difference = magenta.Difference(Rgba.Black);

        // assert
        Assert.Equal(255, difference);
    }
}
