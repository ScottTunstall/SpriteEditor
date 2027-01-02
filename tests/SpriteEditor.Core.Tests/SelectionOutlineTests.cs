using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.Tests;

/// <summary>Tests selection boundary tracing.</summary>
public sealed class SelectionOutlineTests
{
    /// <summary>Verifies that straight edges are merged into rectangle corners.</summary>
    [Fact]
    public void Should_MergeStraightEdges_When_TracingRectangle()
    {
        // arrange
        SelectionMask selection = SelectionTools.FromRectangle(8, 8, new PixelRectangle(2, 3, 4, 2));

        // act
        IReadOnlyList<PixelPoint[]> loops = SelectionOutline.Trace(selection);

        // assert
        PixelPoint[] loop = Assert.Single(loops);
        Assert.Equal(4, loop.Length);
        Assert.Equal(
            new HashSet<PixelPoint> { new(2, 3), new(6, 3), new(6, 5), new(2, 5) },
            loop.ToHashSet());
    }

    /// <summary>Verifies that holes and separate areas each produce an outline.</summary>
    [Fact]
    public void Should_ReturnAllLoops_When_SelectionHasHolesAndSeparateAreas()
    {
        // arrange
        SelectionMask ring = SelectionTools.FromRectangle(9, 9, new PixelRectangle(0, 0, 5, 5))
            .Combine(SelectionTools.FromRectangle(9, 9, new PixelRectangle(1, 1, 3, 3)),
                SelectionCombineMode.Subtract);
        SelectionMask diagonal = ring.Combine(
            SelectionTools.FromRectangle(9, 9, new PixelRectangle(5, 5, 2, 2)), SelectionCombineMode.Add);

        // act
        int ringLoops = SelectionOutline.Trace(ring).Count;
        int diagonalLength = GetOutlineLength(SelectionOutline.Trace(diagonal));
        int emptyLoops = SelectionOutline.Trace(new SelectionMask(4, 4)).Count;

        // assert
        Assert.Equal(2, ringLoops);
        Assert.Equal(20 + 12 + 8, diagonalLength);
        Assert.Equal(0, emptyLoops);
    }

    /// <summary>Verifies that every boundary edge is covered for irregular selections.</summary>
    /// <param name="seed">The value used to create the test pattern.</param>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Should_CoverEveryEdge_When_SelectionIsIrregular(int seed)
    {
        // arrange
        var random = new Random(seed);
        var pixels = new PixelBuffer(23, 17, Rgba.White);
        for (int index = 0; index < pixels.Length; index++)
        {
            pixels[index % 23, index / 23] = index > 0 && random.Next(2) == 0 ? Rgba.White : Rgba.Black;
        }

        SelectionMask selection = SelectionTools.MagicWand(pixels, new PixelPoint(0, 0), 0, contiguous: false);
        int expected = Enumerable.Range(0, pixels.Length)
            .Select(index => new PixelPoint(index % 23, index / 23))
            .Where(selection.Contains)
            .Sum(point => new[] { point.Offset(1, 0), point.Offset(-1, 0), point.Offset(0, 1), point.Offset(0, -1) }
                .Count(neighbour => !selection.Contains(neighbour)));

        // act
        int actual = GetOutlineLength(SelectionOutline.Trace(selection));

        // assert
        Assert.Equal(expected, actual);
    }

    private static int GetOutlineLength(IReadOnlyList<PixelPoint[]> loops) => loops.Sum(loop => loop
        .Zip(loop.Skip(1).Append(loop[0]), (a, b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y)).Sum());
}
