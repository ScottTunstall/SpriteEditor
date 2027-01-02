using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Core.Tests;

/// <summary>Tests pixel storage and copying.</summary>
public sealed class PixelBufferTests
{
    /// <summary>Verifies that pixels can be stored and retrieved by coordinate.</summary>
    [Fact]
    public void Should_StoreAndRetrievePixels_When_BufferIsIndexed()
    {
        // arrange
        var buffer = new PixelBuffer(2, 2, Rgba.White)
        {
            [1, 0] = new Rgba(1, 2, 3, 255)
        };

        // act
        Rgba indexed = buffer[1, 0];
        Rgba untouched = buffer[0, 1];

        // assert
        Assert.Equal(new Rgba(1, 2, 3, 255), indexed);
        Assert.Equal(Rgba.White, untouched);
    }

    /// <summary>Verifies that an invalid coordinate is rejected.</summary>
    [Fact]
    public void Should_Throw_When_CoordinateIsOutsideBuffer()
    {
        // arrange
        var buffer = new PixelBuffer(2, 2);

        // act
        Exception? exception = Record.Exception(() => buffer[2, 0]);

        // assert
        Assert.IsType<ArgumentOutOfRangeException>(exception);
    }

    /// <summary>Verifies that exported pixels do not change the buffer.</summary>
    [Fact]
    public void Should_ReturnIndependentPixels_When_ArrayIsExported()
    {
        // arrange
        var source = new PixelBuffer(2, 1, Rgba.Black)
        {
            [1, 0] = Rgba.White
        };

        // act
        Rgba[] values = source.ToArray();
        values[0] = Rgba.Transparent;

        // assert
        Assert.Equal(Rgba.Black, source[0, 0]);
        Assert.Equal(Rgba.White, values[1]);
    }

    /// <summary>Verifies that pixels are copied between buffers with the same dimensions.</summary>
    [Fact]
    public void Should_CopyPixels_When_DimensionsMatch()
    {
        // arrange
        var source = new PixelBuffer(2, 1, Rgba.Black)
        {
            [1, 0] = Rgba.White
        };
        var destination = new PixelBuffer(2, 1, Rgba.Transparent);

        // act
        destination.CopyFrom(source);

        // assert
        Assert.Equal(source[0, 0], destination[0, 0]);
        Assert.Equal(source[1, 0], destination[1, 0]);
    }

    /// <summary>Verifies that buffers with different dimensions cannot be copied together.</summary>
    [Fact]
    public void Should_Throw_When_SourceDimensionsDoNotMatch()
    {
        // arrange
        var destination = new PixelBuffer(2, 1);
        var source = new PixelBuffer(1, 1);

        // act
        Exception? exception = Record.Exception(() => destination.CopyFrom(source));

        // assert
        Assert.IsType<ArgumentException>(exception);
    }

    /// <summary>Verifies that a point is recognised only inside the buffer.</summary>
    [Fact]
    public void Should_CheckBounds_When_PointIsTested()
    {
        // arrange
        var buffer = new PixelBuffer(2, 1);

        // act
        bool inside = buffer.Contains(new PixelPoint(1, 0));
        bool outside = buffer.Contains(new PixelPoint(2, 0));

        // assert
        Assert.True(inside);
        Assert.False(outside);
    }

    /// <summary>Verifies that colours are listed once, and that hidden colours in transparent pixels are not counted.</summary>
    [Fact]
    public void Should_ListEachColourOnce_When_ColoursRepeat()
    {
        // arrange
        var pixels = new PixelBuffer(5, 1, Rgba.White)
        {
            [1, 0] = new Rgba(1, 2, 3, 0),
            [2, 0] = Rgba.Transparent,
            [4, 0] = Rgba.Black
        };

        // act
        IEnumerable<Rgba> colours = pixels.DistinctColours();

        // assert
        Assert.Equal([Rgba.White, Rgba.Transparent, Rgba.Black], colours);
    }
}
