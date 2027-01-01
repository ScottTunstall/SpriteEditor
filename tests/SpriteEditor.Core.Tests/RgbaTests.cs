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
        var color = new Rgba(1, 2, 3, 4);

        // act
        Rgba restored = Rgba.FromArgb(color.ToArgb());

        // assert
        Assert.Equal(color, restored);
    }

    /// <summary>Verifies that alpha can be changed without changing the other channels.</summary>
    [Fact]
    public void Should_ChangeAlpha_When_NewAlphaIsProvided()
    {
        // arrange
        var color = new Rgba(1, 2, 3, 4);

        // act
        Rgba changed = color.WithAlpha(9);

        // assert
        Assert.Equal(new Rgba(1, 2, 3, 9), changed);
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
