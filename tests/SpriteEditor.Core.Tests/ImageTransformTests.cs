using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.Tests;

/// <summary>Tests pure image transformations.</summary>
public sealed class ImageTransformTests
{
    /// <summary>Verifies that common transformations produce the expected pixels and dimensions.</summary>
    [Fact]
    public void Should_PreserveExpectedPixels_When_TransformsAreApplied()
    {
        // arrange
        var buffer = new PixelBuffer(2, 3)
        {
            [0, 0] = Rgba.Black,
            [1, 2] = Rgba.White
        };

        // act
        PixelBuffer rotated = ImageTransforms.Rotate90Clockwise(buffer);
        PixelBuffer flipped = ImageTransforms.FlipHorizontal(buffer);
        PixelBuffer resized = ImageTransforms.Resize(buffer, 4, 6);

        // assert
        Assert.Equal(3, rotated.Width);
        Assert.Equal(2, rotated.Height);
        Assert.Equal(Rgba.Black, rotated[2, 0]);
        Assert.Equal(Rgba.White, flipped[0, 2]);
        Assert.Equal(4, resized.Width);
        Assert.Equal(6, resized.Height);
    }

    /// <summary>Verifies that copy-move leaves the original pixels in place.</summary>
    [Fact]
    public void Should_LeaveOriginalPixels_When_CopyMoveIsPerformed()
    {
        // arrange
        var buffer = new PixelBuffer(2, 1, Rgba.White)
        {
            [0, 0] = Rgba.Black
        };

        // act
        PixelBuffer moved = ImageTransforms.MovePixels(buffer, null, 1, 0, copy: true);

        // assert
        Assert.Equal(Rgba.Black, moved[0, 0]);
        Assert.Equal(Rgba.Black, moved[1, 0]);
    }

    /// <summary>Verifies that an unknown canvas anchor is rejected.</summary>
    [Fact]
    public void Should_Throw_When_CanvasAnchorIsInvalid()
    {
        // arrange
        var buffer = new PixelBuffer(2, 2);

        // act
        Exception? exception = Record.Exception(() =>
            ImageTransforms.CanvasSize(buffer, 4, 4, (CanvasAnchor)99));

        // assert
        Assert.IsType<ArgumentOutOfRangeException>(exception);
    }

    /// <summary>Verifies that a selection is used to limit moved pixels.</summary>
    [Fact]
    public void Should_MoveOnlySelectedPixels_When_SelectionIsProvided()
    {
        // arrange
        var buffer = new PixelBuffer(2, 1, Rgba.White)
        {
            [0, 0] = Rgba.Black,
            [1, 0] = Rgba.Black
        };
        SelectionMask selection = SelectionTools.FromRectangle(2, 1, new PixelRectangle(0, 0, 1, 1));

        // act
        PixelBuffer moved = ImageTransforms.MovePixels(buffer, selection, 1, 0);

        // assert
        Assert.Equal(Rgba.Transparent, moved[0, 0]);
        Assert.Equal(Rgba.Black, moved[1, 0]);
    }
}
