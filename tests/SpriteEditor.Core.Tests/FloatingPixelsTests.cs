using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Core.Tests;

/// <summary>Tests pixels that are moved over an image.</summary>
public sealed class FloatingPixelsTests
{
    /// <summary>Verifies that the background shows through transparent floating pixels.</summary>
    [Fact]
    public void Should_KeepBackground_When_FloatingPixelIsTransparent()
    {
        // arrange
        var pixels = new PixelBuffer(2, 1, Rgba.Transparent) { [1, 0] = Rgba.Black };
        var floating = new FloatingPixels(new PixelBuffer(3, 1, Rgba.White), null, pixels);

        // act
        PixelBuffer result = floating.ComposeAt(PixelPoint.Zero);

        // assert
        Assert.Equal(Rgba.White, result[0, 0]);
        Assert.Equal(Rgba.Black, result[1, 0]);
    }

    /// <summary>Verifies that moving leaves no copy behind, even partly outside the image.</summary>
    [Fact]
    public void Should_LeaveNoTrace_When_PixelsAreMoved()
    {
        // arrange
        var floating = new FloatingPixels(
            new PixelBuffer(3, 1, Rgba.White), null, new PixelBuffer(2, 1, Rgba.Black));
        floating.ComposeAt(PixelPoint.Zero);

        // act
        PixelBuffer result = floating.ComposeAt(new PixelPoint(2, 0));

        // assert
        Assert.Equal(Rgba.White, result[0, 0]);
        Assert.Equal(Rgba.White, result[1, 0]);
        Assert.Equal(Rgba.Black, result[2, 0]);
    }
}
