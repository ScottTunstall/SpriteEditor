using SpriteEditor.Controls;
using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Tests;

/// <summary>Tests the Paint Bucket, Gradient, and Recolor tools.</summary>
public sealed class FillToolTests
{
    /// <summary>Verifies that a fill stops where the color changes.</summary>
    [Fact]
    public void Should_FillConnectedArea_When_PaintBucketIsClicked()
    {
        // arrange
        using var driver = new CanvasDriver("..#..", "..#..");
        driver.Canvas.SetTool(EditorTool.PaintBucket);

        // act
        driver.Click(0, 0, MouseButtons.Right);

        // assert
        Assert.Equal(["RR#..", "RR#.."], driver.Picture);
    }

    /// <summary>Verifies that Shift fills areas that are not connected.</summary>
    [Fact]
    public void Should_FillMatchingPixelsEverywhere_When_PaintBucketIsClickedWithShift()
    {
        // arrange
        using var driver = new CanvasDriver("..#..", "..#..");
        driver.Canvas.SetTool(EditorTool.PaintBucket);

        // act
        driver.Click(0, 0, MouseButtons.Right, Keys.Shift);

        // assert
        Assert.Equal(["RR#RR", "RR#RR"], driver.Picture);
    }

    /// <summary>Verifies that turning off Contiguous fills areas that are not connected.</summary>
    [Fact]
    public void Should_FillMatchingPixelsEverywhere_When_PaintBucketIsNotContiguous()
    {
        // arrange
        using var driver = new CanvasDriver("..#..");
        driver.Options.Contiguous = false;
        driver.Canvas.SetTool(EditorTool.PaintBucket);

        // act
        driver.Click(0, 0, MouseButtons.Right);

        // assert
        Assert.Equal(["RR#RR"], driver.Picture);
    }

    /// <summary>Verifies that tolerance decides whether similar colors are filled.</summary>
    /// <param name="tolerance">How different a color may be.</param>
    /// <param name="expected">The expected picture.</param>
    [Theory]
    [InlineData(0, "#w.B")]
    [InlineData(5, "###B")]
    public void Should_FillSimilarColors_When_PaintBucketToleranceAllows(int tolerance, string expected)
    {
        // arrange
        using var driver = new CanvasDriver(".w.B");
        driver.Options.Tolerance = tolerance;
        driver.Canvas.SetTool(EditorTool.PaintBucket);

        // act
        driver.Click(0, 0);

        // assert
        Assert.Equal([expected], driver.Picture);
    }

    /// <summary>Verifies that a fill stays inside the selection.</summary>
    [Fact]
    public void Should_FillOnlyInsideSelection_When_PaintBucketIsClicked()
    {
        // arrange
        using var driver = new CanvasDriver(".....");
        driver.SelectArea(1, 0, 3, 1);
        driver.Canvas.SetTool(EditorTool.PaintBucket);

        // act
        driver.Click(2, 0);

        // assert
        Assert.Equal([".###."], driver.Picture);
    }

    /// <summary>Verifies that a gradient starts and ends with the chosen colors, and which button reverses it.</summary>
    /// <param name="button">The mouse button to use.</param>
    /// <param name="first">The expected color on the left.</param>
    /// <param name="last">The expected color on the right.</param>
    [Theory]
    [InlineData(MouseButtons.Left, '#', 'R')]
    [InlineData(MouseButtons.Right, 'R', '#')]
    public void Should_RunBetweenChosenColors_When_GradientIsDragged(MouseButtons button, char first, char last)
    {
        // arrange
        using var driver = new CanvasDriver(Enumerable.Repeat(new string('.', 20), 4).ToArray());
        driver.Canvas.SetTool(EditorTool.Gradient);

        // act
        driver.Drag([(0, 0), (19, 0)], button);

        // assert
        Assert.All(driver.Picture, row => Assert.Equal((first, last), (row[0], row[^1])));
    }

    /// <summary>Verifies that a gradient mixes dots of its two colors when the palette has nothing in between.</summary>
    [Fact]
    public void Should_MixDotsOfPaletteColors_When_GradientIsDragged()
    {
        // arrange
        using var driver = new CanvasDriver(Enumerable.Repeat(new string('.', 20), 4).ToArray());
        driver.Canvas.SetTool(EditorTool.Gradient);
        driver.Canvas.SetPalette(CanvasDriver.CreatePalette(Rgba.Black, CanvasDriver.Red));

        // act
        driver.Drag([(0, 0), (19, 0)]);

        // assert
        string middle = string.Concat(driver.Picture.Select(row => row[8..12]));
        Assert.InRange(middle.Count(pixel => pixel == 'R'), 6, 10);
        Assert.DoesNotContain(string.Concat(driver.Picture), pixel => pixel is not ('#' or 'R'));
    }

    /// <summary>Verifies that a gradient stays inside the selection.</summary>
    [Fact]
    public void Should_BlendOnlyInsideSelection_When_GradientIsDragged()
    {
        // arrange
        using var driver = new CanvasDriver("....");
        driver.SelectArea(0, 0, 1, 1);
        driver.Canvas.SetTool(EditorTool.Gradient);

        // act
        driver.Drag([(0, 0), (3, 0)]);

        // assert
        Assert.Equal(["#..."], driver.Picture);
    }

    /// <summary>Verifies that every pixel of the clicked color changes.</summary>
    [Fact]
    public void Should_ReplaceColorEverywhere_When_RecolorIsClicked()
    {
        // arrange
        using var driver = new CanvasDriver("B.B", ".B.");
        driver.Canvas.SetTool(EditorTool.Recolor);

        // act
        driver.Click(0, 0);

        // assert
        Assert.Equal(["#.#", ".#."], driver.Picture);
    }

    /// <summary>Verifies that the right button replaces with the secondary color.</summary>
    [Fact]
    public void Should_ReplaceWithSecondaryColor_When_RecolorIsUsedWithRightButton()
    {
        // arrange
        using var driver = new CanvasDriver("B.B");
        driver.Canvas.SetTool(EditorTool.Recolor);

        // act
        driver.Click(0, 0, MouseButtons.Right);

        // assert
        Assert.Equal(["R.R"], driver.Picture);
    }

    /// <summary>Verifies that the secondary color is replaced wherever the click lands.</summary>
    [Fact]
    public void Should_ReplaceSecondaryColor_When_RecolorSamplesSecondaryColor()
    {
        // arrange
        using var driver = new CanvasDriver("R.B");
        driver.Options.RecolorSampling = RecolorMode.SamplingSecondaryColor;
        driver.Canvas.SetTool(EditorTool.Recolor);

        // act
        driver.Click(1, 0);

        // assert
        Assert.Equal(["#.B"], driver.Picture);
    }

    /// <summary>Verifies that recoloring stays inside the selection.</summary>
    [Fact]
    public void Should_ReplaceOnlyInsideSelection_When_RecolorIsClicked()
    {
        // arrange
        using var driver = new CanvasDriver("BBB");
        driver.SelectArea(0, 0, 2, 1);
        driver.Canvas.SetTool(EditorTool.Recolor);

        // act
        driver.Click(0, 0);

        // assert
        Assert.Equal(["##B"], driver.Picture);
    }

    /// <summary>Verifies that a gradient to transparent mixes solid and transparent dots, without other colors.</summary>
    [Fact]
    public void Should_MixSolidAndTransparentDots_When_GradientGoesToTransparent()
    {
        // arrange
        using var driver = new CanvasDriver(Enumerable.Repeat(new string('.', 20), 4).ToArray());
        driver.Canvas.SetTool(EditorTool.Gradient);
        driver.Canvas.SetColors(CanvasDriver.Red, Rgba.Transparent);

        // act
        driver.Drag([(0, 0), (19, 0)]);

        // assert
        Assert.All(driver.Picture, row => Assert.Equal(('R', '_'), (row[0], row[^1])));
        string middle = string.Concat(driver.Picture.Select(row => row[8..12]));
        Assert.InRange(middle.Count(pixel => pixel == '_'), 6, 10);
        Assert.DoesNotContain(string.Concat(driver.Picture), pixel => pixel is not ('R' or '_'));
    }
}
