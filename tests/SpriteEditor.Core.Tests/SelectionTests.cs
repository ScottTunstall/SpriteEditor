using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.Tests;

/// <summary>Tests selection creation and manipulation.</summary>
public sealed class SelectionTests
{
    /// <summary>Verifies that rectangle selections are clipped and combined correctly.</summary>
    [Fact]
    public void Should_ClipAndCombineRectangles_When_RectanglesOverlap()
    {
        // arrange
        SelectionMask first = SelectionTools.FromRectangle(4, 4,
            new PixelRectangle(-1, -1, 3, 3));
        SelectionMask second = SelectionTools.FromRectangle(4, 4,
            new PixelRectangle(1, 1, 3, 3));

        // act
        SelectionMask added = first.Combine(second, SelectionCombineMode.Add);
        SelectionMask intersected = first.Combine(second, SelectionCombineMode.Intersect);

        // assert
        Assert.True(added[0, 0]);
        Assert.True(added[3, 3]);
        Assert.True(intersected[1, 1]);
        Assert.False(intersected[0, 0]);
        Assert.Equal(1, intersected.Count);
    }

    /// <summary>Verifies that lasso and ellipse selections have hard edges.</summary>
    [Fact]
    public void Should_CreateHardEdgedMasks_When_LassoAndEllipseAreDrawn()
    {
        // arrange
        SelectionMask lasso = SelectionTools.FromLasso(5, 5,
        [
            new PixelPoint(1, 1), new PixelPoint(4, 1), new PixelPoint(4, 4), new PixelPoint(1, 4)
        ]);
        SelectionMask ellipse = SelectionTools.FromEllipse(5, 5, new PixelRectangle(0, 0, 5, 5));

        // act
        bool lassoCentre = lasso[2, 2];
        bool lassoCorner = lasso[0, 0];
        bool ellipseCentre = ellipse[2, 2];
        bool ellipseCorner = ellipse[0, 0];

        // assert
        Assert.True(lassoCentre);
        Assert.False(lassoCorner);
        Assert.True(ellipseCentre);
        Assert.False(ellipseCorner);
    }

    /// <summary>Verifies that the wand can select connected or global matching pixels.</summary>
    [Fact]
    public void Should_SelectConnectedOrGlobalPixels_When_WandModeChanges()
    {
        // arrange
        var buffer = new PixelBuffer(3, 1, Rgba.White)
        {
            [1, 0] = Rgba.Black,
            [2, 0] = Rgba.White
        };

        // act
        SelectionMask connected = SelectionTools.MagicWand(buffer, new PixelPoint(0, 0), 0);
        SelectionMask global = SelectionTools.MagicWand(buffer, new PixelPoint(0, 0), 0, contiguous: false);

        // assert
        Assert.Equal(1, connected.Count);
        Assert.Equal(2, global.Count);
        Assert.False(connected[1, 0]);
        Assert.False(global[1, 0]);
    }

    /// <summary>Verifies that transparent pixels with different hidden colours match each other.</summary>
    [Fact]
    public void Should_IgnoreHiddenColours_When_TransparentPixelsAreMatched()
    {
        // arrange
        var magenta = new Rgba(255, 0, 255, 0);
        var buffer = new PixelBuffer(3, 1, Rgba.Transparent)
        {
            [1, 0] = magenta,
            [2, 0] = Rgba.Black
        };

        // act
        SelectionMask selection = SelectionTools.MagicWand(buffer, new PixelPoint(0, 0), 0);

        // assert
        Assert.Equal(magenta, buffer[1, 0]);
        Assert.Equal(2, selection.Count);
    }

    /// <summary>Verifies that inverting gives the opposite selection and leaves the first one as it was.</summary>
    [Fact]
    public void Should_CreateOppositeSelection_When_SelectionIsInverted()
    {
        // arrange
        SelectionMask selection = SelectionTools.FromRectangle(3, 1, new PixelRectangle(0, 0, 1, 1));

        // act
        SelectionMask inverted = selection.Invert();

        // assert
        Assert.Equal([false, true, true], Enumerable.Range(0, 3).Select(x => inverted[x, 0]));
        Assert.Equal(2, inverted.Count);
        Assert.Equal(1, selection.Count);
    }

    /// <summary>Verifies how a new selection is combined when nothing is selected yet.</summary>
    /// <param name="mode">The way to combine them.</param>
    /// <param name="expected">The number of pixels that should be selected.</param>
    [Theory]
    [InlineData(SelectionCombineMode.Replace, 2)]
    [InlineData(SelectionCombineMode.Add, 2)]
    [InlineData(SelectionCombineMode.InvertOverlap, 2)]
    [InlineData(SelectionCombineMode.Subtract, 0)]
    [InlineData(SelectionCombineMode.Intersect, 0)]
    public void Should_TreatNoSelectionAsEmpty_When_SelectionsAreCombined(SelectionCombineMode mode, int expected)
    {
        // arrange
        SelectionMask added = SelectionTools.FromRectangle(3, 1, new PixelRectangle(0, 0, 2, 1));

        // act
        SelectionMask combined = SelectionTools.Combine(null, added, mode);

        // assert
        Assert.Equal(expected, combined.Count);
    }

    /// <summary>Verifies that selection creation rejects invalid dimensions.</summary>
    [Fact]
    public void Should_Throw_When_SelectionDimensionsAreInvalid()
    {
        // arrange
        var rectangle = new PixelRectangle(0, 0, 1, 1);

        // act
        Exception? exception = Record.Exception(() => SelectionTools.FromRectangle(0, 1, rectangle));

        // assert
        Assert.IsType<ArgumentOutOfRangeException>(exception);
    }
}
