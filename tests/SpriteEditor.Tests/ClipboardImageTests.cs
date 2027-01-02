using SpriteEditor.Core.Imaging;
using SpriteEditor.Infrastructure;

namespace SpriteEditor.Tests;

/// <summary>Tests the formats used for copying and pasting. The real clipboard is left alone.</summary>
public sealed class ClipboardImageTests
{
    /// <summary>Verifies that transparent pixels are still transparent after copying and pasting.</summary>
    [Fact]
    public void Should_KeepEveryPixel_When_ImageIsCopiedAndPasted()
    {
        // arrange
        using var bitmap = new Bitmap(3, 1);
        bitmap.SetPixel(0, 0, Color.Red);
        bitmap.SetPixel(2, 0, Color.Blue);

        // act
        PixelBuffer? pasted = ClipboardImage.FromData(ClipboardImage.ToData(bitmap));

        // assert
        Assert.NotNull(pasted);
        Assert.Equal([CanvasDriver.Red, Rgba.Transparent, CanvasDriver.Blue], pasted.ToArray());
    }

    /// <summary>Verifies that programs without PNG support can still paste the image.</summary>
    [Fact]
    public void Should_OfferStandardPicture_When_ImageIsCopied()
    {
        // arrange
        using var bitmap = new Bitmap(3, 2);

        // act
        DataObject data = ClipboardImage.ToData(bitmap);

        // assert
        Assert.Equal(new Size(3, 2), data.GetImage()?.Size);
    }

    /// <summary>Verifies that pictures from programs without PNG support can be pasted.</summary>
    [Fact]
    public void Should_ReadStandardPicture_When_ClipboardHasNoPng()
    {
        // arrange
        using var bitmap = new Bitmap(1, 1);
        bitmap.SetPixel(0, 0, Color.Blue);
        var data = new DataObject();
        data.SetImage(bitmap);

        // act
        PixelBuffer? pasted = ClipboardImage.FromData(data);

        // assert
        Assert.NotNull(pasted);
        Assert.Equal([CanvasDriver.Blue], pasted.ToArray());
    }

    /// <summary>Verifies that there is nothing to paste without a picture.</summary>
    /// <param name="text">The text on the clipboard, or null when it is empty.</param>
    [Theory]
    [InlineData("words")]
    [InlineData(null)]
    public void Should_ReadNothing_When_ClipboardHasNoPicture(string? text)
    {
        // arrange
        DataObject? data = text is null ? null : new DataObject(text);

        // act
        PixelBuffer? pasted = ClipboardImage.FromData(data);

        // assert
        Assert.Null(pasted);
    }
}
