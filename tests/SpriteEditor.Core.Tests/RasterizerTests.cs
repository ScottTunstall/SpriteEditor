using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Core.Tests;

/// <summary>Tests the pixels chosen for a line.</summary>
public sealed class RasterizerTests
{
    /// <summary>Verifies that a line has no gaps or extra pixels in any direction.</summary>
    /// <param name="endX">The column where the line ends.</param>
    /// <param name="endY">The row where the line ends.</param>
    [Theory]
    [InlineData(5, 0)]
    [InlineData(-5, 0)]
    [InlineData(0, 5)]
    [InlineData(0, -5)]
    [InlineData(5, 2)]
    [InlineData(-5, 2)]
    [InlineData(2, -5)]
    [InlineData(-2, -5)]
    public void Should_JoinBothEndsWithoutGaps_When_LineIsDrawn(int endX, int endY)
    {
        // arrange
        var start = new PixelPoint(0, 0);
        var end = new PixelPoint(endX, endY);

        // act
        PixelPoint[] line = Rasterizer.Line(start, end).ToArray();

        // assert
        Assert.Equal(start, line[0]);
        Assert.Equal(end, line[^1]);
        Assert.Equal(6, line.Length);
        Assert.All(line.Zip(line.Skip(1)), pair =>
            Assert.Equal(1, Math.Max(Math.Abs(pair.First.X - pair.Second.X), Math.Abs(pair.First.Y - pair.Second.Y))));
    }

    /// <summary>Verifies that a line with no length is one pixel.</summary>
    [Fact]
    public void Should_ReturnOnePixel_When_LineStartsAndEndsTogether()
    {
        // arrange
        var point = new PixelPoint(3, 4);

        // act
        IEnumerable<PixelPoint> line = Rasterizer.Line(point, point);

        // assert
        Assert.Equal([point], line);
    }
}
