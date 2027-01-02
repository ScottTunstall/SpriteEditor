using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Core.Tests;

/// <summary>Tests color values and color comparisons.</summary>
public sealed class RgbaTests
{
    /// <summary>Verifies that a color survives conversion to and from its integer representation.</summary>
    [Fact]
    public void Should_RoundTripColor_When_IntegerRepresentationIsUsed()
    {
        // arrange
        var color = new Rgba(1, 2, 3, 255);

        // act
        Rgba restored = Rgba.FromArgb(color.ToArgb());

        // assert
        Assert.Equal(color, restored);
    }

    /// <summary>Verifies that a color is always solid or fully transparent, however it is made.</summary>
    /// <param name="alpha">The alpha value asked for.</param>
    /// <param name="expected">The alpha value the color should have.</param>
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
        Rgba[] colors = [new(1, 2, 3, alpha), Rgba.Black.WithAlpha(alpha), Rgba.White with { A = alpha }, Rgba.FromArgb(argb)];

        // assert
        Assert.All(colors, color => Assert.Equal(expected, color.A));
    }

    /// <summary>Verifies that making a color transparent or solid keeps its other channels.</summary>
    [Fact]
    public void Should_KeepOtherChannels_When_AlphaIsChanged()
    {
        // arrange
        var color = new Rgba(1, 2, 3, 255);

        // act
        Rgba changed = color.WithAlpha(0);

        // assert
        Assert.Equal((1, 2, 3, 0), (changed.R, changed.G, changed.B, changed.A));
    }

    /// <summary>Verifies that hidden RGB values do not affect comparisons of transparent colors.</summary>
    [Fact]
    public void Should_IgnoreHiddenColors_When_BothColorsAreTransparent()
    {
        // arrange
        var first = new Rgba(255, 0, 255, 0);
        var second = Rgba.Black.WithAlpha(0);

        // act
        int difference = first.Difference(second);

        // assert
        Assert.Equal(0, difference);
    }

    /// <summary>Verifies that a transparent color still differs from an opaque one.</summary>
    [Fact]
    public void Should_ReportFullDifference_When_OnlyOneColorIsTransparent()
    {
        // arrange
        var magenta = new Rgba(255, 0, 255, 0);

        // act
        int difference = magenta.Difference(Rgba.Black);

        // assert
        Assert.Equal(255, difference);
    }
}
