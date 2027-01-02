using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.Tests;

/// <summary>Tests hard-edged painting operations.</summary>
public sealed class PixelPainterTests
{
    /// <summary>Verifies that a brush paints exactly its requested size.</summary>
    /// <param name="brushSize">The brush width and height.</param>
    /// <param name="first">The first expected painted coordinate.</param>
    /// <param name="last">The last expected painted coordinate.</param>
    [Theory]
    [InlineData(1, 4, 4)]
    [InlineData(2, 4, 5)]
    [InlineData(3, 3, 5)]
    [InlineData(4, 3, 6)]
    [InlineData(5, 2, 6)]
    public void Should_PaintExpectedArea_When_BrushSizeChanges(int brushSize, int first, int last)
    {
        // arrange
        var buffer = new PixelBuffer(10, 10, Rgba.White);
        var point = new PixelPoint(4, 4);

        // act
        PixelPainter.DrawLine(buffer, point, point, Rgba.Black, brushSize);

        // assert
        Assert.Equal(brushSize * brushSize, buffer.ToArray().Count(color => color == Rgba.Black));
        Assert.Equal(Rgba.Black, buffer[first, first]);
        Assert.Equal(Rgba.Black, buffer[last, last]);
    }

    /// <summary>Verifies that recoloring honors both tolerance and selection.</summary>
    [Fact]
    public void Should_RecolorMatchingPixels_When_ToleranceAndSelectionAreProvided()
    {
        // arrange
        var buffer = new PixelBuffer(2, 1, new Rgba(10, 10, 10, 255))
        {
            [1, 0] = new Rgba(20, 20, 20, 255)
        };
        SelectionMask selection = SelectionTools.FromRectangle(2, 1, new PixelRectangle(0, 0, 1, 1));

        // act
        PixelPainter.Recolor(buffer, selection, new Rgba(10, 10, 10, 255), Rgba.Black, tolerance: 5);

        // assert
        Assert.Equal(Rgba.Black, buffer[0, 0]);
        Assert.Equal(new Rgba(20, 20, 20, 255), buffer[1, 0]);
    }

    /// <summary>Verifies that an unknown shape is rejected instead of being drawn as an ellipse.</summary>
    [Fact]
    public void Should_Throw_When_ShapeKindIsInvalid()
    {
        // arrange
        var buffer = new PixelBuffer(2, 2);

        // act
        Exception? exception = Record.Exception(() => PixelPainter.DrawShape(
            buffer, new PixelRectangle(0, 0, 2, 2), (EditorShapeKind)99, true, Rgba.Black));

        // assert
        Assert.IsType<ArgumentOutOfRangeException>(exception);
    }

    /// <summary>Verifies that a rectangle outline is as thick as the brush and grows inwards.</summary>
    /// <param name="brushSize">The thickness of the outline.</param>
    /// <param name="expected">The number of pixels the outline covers in an 8 by 6 rectangle.</param>
    [Theory]
    [InlineData(1, 24)]
    [InlineData(2, 40)]
    [InlineData(3, 48)]
    [InlineData(200, 48)]
    public void Should_ThickenOutlineInwards_When_BrushSizeChanges(int brushSize, int expected)
    {
        // arrange
        var buffer = new PixelBuffer(12, 10, Rgba.White);
        var bounds = new PixelRectangle(2, 2, 8, 6);

        // act
        PixelPainter.DrawShape(
            buffer, bounds, EditorShapeKind.Rectangle, filled: false, Rgba.Black, brushSize: brushSize);

        // assert
        Assert.Equal(expected, buffer.ToArray().Count(color => color == Rgba.Black));
        Assert.Equal(Rgba.Black, buffer[2, 2]);
        Assert.Equal(Rgba.White, buffer[1, 1]);
    }

    /// <summary>Verifies that a thick ellipse outline keeps its thickness at the sides and leaves its middle empty.</summary>
    [Fact]
    public void Should_LeaveMiddleEmpty_When_EllipseOutlineIsThick()
    {
        // arrange
        var buffer = new PixelBuffer(21, 21, Rgba.White);

        // act
        PixelPainter.DrawShape(
            buffer, new PixelRectangle(0, 0, 21, 21), EditorShapeKind.Ellipse, filled: false, Rgba.Black, brushSize: 4);

        // assert
        Assert.Equal(Rgba.Black, buffer[3, 10]);
        Assert.Equal(Rgba.White, buffer[4, 10]);
        Assert.Equal(Rgba.Black, buffer[10, 3]);
        Assert.Equal(Rgba.White, buffer[10, 10]);
    }

    /// <summary>Verifies that brush size has no effect on a filled shape.</summary>
    [Fact]
    public void Should_IgnoreBrushSize_When_ShapeIsFilled()
    {
        // arrange
        var thin = new PixelBuffer(12, 10, Rgba.White);
        var thick = new PixelBuffer(12, 10, Rgba.White);
        var bounds = new PixelRectangle(1, 1, 9, 7);

        // act
        PixelPainter.DrawShape(thin, bounds, EditorShapeKind.Ellipse, filled: true, Rgba.Black);
        PixelPainter.DrawShape(thick, bounds, EditorShapeKind.Ellipse, filled: true, Rgba.Black, brushSize: 5);

        // assert
        Assert.Equal(thin.ToArray(), thick.ToArray());
    }
}
