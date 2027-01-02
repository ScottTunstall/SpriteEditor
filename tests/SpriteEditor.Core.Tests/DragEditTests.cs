using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;
using SpriteEditor.Core.Selection;
using SpriteEditor.Core.Tools;

namespace SpriteEditor.Core.Tests;

/// <summary>Tests edits made by dragging, apart from any window.</summary>
public sealed class DragEditTests
{
    private static readonly PixelPoint First = new(0, 0);
    private static readonly PixelPoint Last = new(3, 0);
    private static readonly ColorPalette Palette =
        new("Test", [new PaletteEntry(Rgba.Black, "Black"), new PaletteEntry(Rgba.White, "White")]);

    private static readonly Dictionary<string, Func<ImageDocument, DragEdit>> Drags = new()
    {
        ["Brush"] = document => new BrushDrag(document, First, Rgba.Black, 1),
        ["Clone"] = document => new CloneDrag(document, First, Last, 1, Palette),
        ["Recolor"] = document => new RecolorDrag(document, First, null, Rgba.Black, 0),
        ["Line"] = document => new LineDrag(document, First, Rgba.Black, 1),
        ["Gradient"] = document => new GradientDrag(document, First, Rgba.Black, Rgba.White, Palette),
        ["Shape"] = document =>
            new ShapeDrag(document, First, new ShapeStyle(EditorShapeKind.Rectangle, true, Rgba.Black, 1)),
        ["Move pixels"] = document => new MovePixelsDrag(document, First),
        ["Move selection"] = document => new MoveSelectionDrag(document, First),
        ["Select"] = document =>
            new ShapeSelectDrag(document, First, SelectionCombineMode.Replace, EditorShapeKind.Rectangle),
        ["Lasso"] = document => new LassoSelectDrag(document, First, SelectionCombineMode.Replace)
    };

    public static TheoryData<string> Names => new(Drags.Keys);

    /// <summary>Verifies that every drag leaves the image alone until it ends, and is then one undoable action.</summary>
    /// <param name="name">The drag to check.</param>
    [Theory]
    [MemberData(nameof(Names))]
    public void Should_ChangeImageOnlyOnCommit_When_Dragging(string name)
    {
        // arrange
        ImageDocument document = CreateDocument();
        IReadOnlyPixelBuffer pixels = document.Pixels;
        SelectionMask? selection = document.Selection;
        int changes = 0;
        document.Changed += (_, _) => changes++;

        // act
        DragEdit drag = Drags[name](document);
        drag.DragTo(new PixelPoint(1, 0));
        drag.DragTo(Last);
        (IReadOnlyPixelBuffer, SelectionMask?, int) during = (document.Pixels, document.Selection, changes);
        drag.Commit(Last);

        // assert
        Assert.Equal((pixels, selection, 0), during);
        Assert.Equal(1, changes);
        document.Undo();
        Assert.Same(pixels, document.Pixels);
        Assert.Same(selection, document.Selection);
        Assert.False(document.CanUndo);
    }

    /// <summary>Verifies that the color to replace can be given instead of taken from the image.</summary>
    /// <param name="given">Whether white is given as the color to replace.</param>
    /// <param name="expected">The picture afterwards, with '#' for black.</param>
    [Theory]
    [InlineData(false, "....")]
    [InlineData(true, "####")]
    public void Should_ReplaceTargetColor_When_Recoloring(bool given, string expected)
    {
        // arrange
        // The first pixel is black, and becomes white unless white is what is being replaced.
        ImageDocument document = ImageDocument.FromBuffer(new PixelBuffer(4, 1, Rgba.White) { [0, 0] = Rgba.Black });

        // act
        new RecolorDrag(document, First, given ? Rgba.White : null, given ? Rgba.Black : Rgba.White, 0).Commit(First);

        // assert
        Assert.Equal(expected, string.Concat(document.Pixels.ToArray().Select(color => color == Rgba.Black ? '#' : '.')));
    }

    /// <summary>Verifies that a gradient paints between the ends of the drag.</summary>
    [Fact]
    public void Should_DrawGradient_When_Dragging()
    {
        // arrange
        var document = new ImageDocument(2, 1, Rgba.Transparent);
        var drag = new GradientDrag(document, First, Rgba.Black, Rgba.White, Palette);

        // act
        drag.DragTo(new PixelPoint(1, 0));
        drag.Commit(new PixelPoint(1, 0));

        // assert
        Assert.Equal([Rgba.Black, Rgba.White], document.Pixels.ToArray());
    }

    private static ImageDocument CreateDocument()
    {
        var pixels = new PixelBuffer(5, 2, Rgba.White) { [3, 0] = Rgba.Black, [1, 1] = Rgba.Black };
        return ImageDocument.FromBuffer(pixels, SelectionTools.FromRectangle(5, 2, new PixelRectangle(0, 0, 5, 1)));
    }
}
