using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.Tests;

/// <summary>Tests creating and moving selections.</summary>
public sealed class SelectionToolsTests
{
    /// <summary>Verifies that a lasso that never moved selects the pixel it started on.</summary>
    [Fact]
    public void Should_SelectOnePixel_When_LassoHasOnePoint()
    {
        // arrange
        PixelPoint[] points = [new(2, 1)];

        // act
        SelectionMask selection = SelectionTools.FromLasso(4, 3, points);

        // assert
        Assert.Equal([new PixelPoint(2, 1)], SelectedPixels(selection));
    }

    /// <summary>Verifies that a lasso with two points selects the line between them.</summary>
    [Fact]
    public void Should_SelectLine_When_LassoHasTwoPoints()
    {
        // arrange
        PixelPoint[] points = [new(0, 0), new(2, 2)];

        // act
        SelectionMask selection = SelectionTools.FromLasso(4, 3, points);

        // assert
        Assert.Equal([new PixelPoint(0, 0), new PixelPoint(1, 1), new PixelPoint(2, 2)], SelectedPixels(selection));
    }

    /// <summary>Verifies that lasso points outside the image select nothing.</summary>
    /// <param name="x">The column of the point.</param>
    /// <param name="y">The row of the point.</param>
    [Theory]
    [InlineData(-1, 0)]
    [InlineData(4, 0)]
    [InlineData(0, -1)]
    [InlineData(0, 3)]
    public void Should_SelectNothing_When_LassoPointIsOutsideImage(int x, int y)
    {
        // arrange
        PixelPoint[] points = [new(x, y)];

        // act
        SelectionMask selection = SelectionTools.FromLasso(4, 3, points);

        // assert
        Assert.Empty(SelectedPixels(selection));
    }

    /// <summary>Verifies that a lasso needs at least one point.</summary>
    [Fact]
    public void Should_Throw_When_LassoHasNoPoints()
    {
        // arrange
        PixelPoint[] points = [];

        // act
        Action act = () => SelectionTools.FromLasso(4, 3, points);

        // assert
        Assert.Throws<ArgumentException>(act);
    }

    /// <summary>Verifies that pixels moved past the edge are dropped instead of wrapping around.</summary>
    [Fact]
    public void Should_DropPixelsPastEdge_When_SelectionIsMoved()
    {
        // arrange
        SelectionMask original = SelectionTools.FromRectangle(4, 3, new PixelRectangle(1, 1, 2, 1));

        // act
        SelectionMask moved = SelectionTools.Move(original, 2, 1);

        // assert
        Assert.Equal([new PixelPoint(3, 2)], SelectedPixels(moved));
    }

    /// <summary>Verifies that the wand cannot start outside the image.</summary>
    [Fact]
    public void Should_Throw_When_MagicWandStartsOutsideImage()
    {
        // arrange
        var pixels = new PixelBuffer(4, 3);

        // act
        Action act = () => SelectionTools.MagicWand(pixels, new PixelPoint(4, 0), 0);

        // assert
        Assert.Throws<ArgumentOutOfRangeException>(act);
    }

    /// <summary>Verifies that tolerance must be between 0 and 255.</summary>
    /// <param name="tolerance">The tolerance to reject.</param>
    [Theory]
    [InlineData(-1)]
    [InlineData(256)]
    public void Should_Throw_When_MagicWandToleranceIsOutOfRange(int tolerance)
    {
        // arrange
        var pixels = new PixelBuffer(4, 3);

        // act
        Action act = () => SelectionTools.MagicWand(pixels, new PixelPoint(0, 0), tolerance);

        // assert
        Assert.Throws<ArgumentOutOfRangeException>(act);
    }

    private static PixelPoint[] SelectedPixels(SelectionMask selection) =>
        Enumerable.Range(0, selection.Width * selection.Height)
            .Select(index => new PixelPoint(index % selection.Width, index / selection.Width))
            .Where(selection.Contains)
            .ToArray();
}
