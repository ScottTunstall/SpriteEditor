using SpriteEditor.Core.Geometry;

namespace SpriteEditor.Core.Tests;

/// <summary>Tests integer geometry values.</summary>
public sealed class GeometryTests
{
    /// <summary>Verifies that offsetting a point preserves its coordinates.</summary>
    [Fact]
    public void Should_MovePoint_When_OffsetIsApplied()
    {
        // arrange
        var point = new PixelPoint(2, 3);

        // act
        PixelPoint moved = point.Offset(-1, 4);

        // assert
        Assert.Equal(new PixelPoint(1, 7), moved);
        Assert.Equal(new PixelPoint(0, 0), PixelPoint.Zero);
    }

    /// <summary>Verifies that rectangle containment follows its edges.</summary>
    [Fact]
    public void Should_CheckContainment_When_PointIsTested()
    {
        // arrange
        var rectangle = new PixelRectangle(1, 1, 2, 2);

        // act
        bool inside = rectangle.Contains(new PixelPoint(1, 1));
        bool outside = rectangle.Contains(new PixelPoint(3, 3));

        // assert
        Assert.True(inside);
        Assert.False(outside);
    }

    /// <summary>Verifies that a rectangle can be created from two points.</summary>
    [Fact]
    public void Should_CreateRectangle_When_PointsAreProvided()
    {
        // arrange
        var first = new PixelPoint(3, 4);
        var second = new PixelPoint(1, 2);

        // act
        PixelRectangle rectangle = PixelRectangle.FromPoints(first, second);

        // assert
        Assert.Equal(new PixelRectangle(1, 2, 3, 3), rectangle);
    }
}
