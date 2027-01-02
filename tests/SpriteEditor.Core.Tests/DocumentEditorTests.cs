using SpriteEditor.Core.Applications;
using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.Tests;

/// <summary>Tests application-level editing commands.</summary>
public sealed class DocumentEditorTests
{
    /// <summary>Verifies that cropping to a curved selection clears pixels outside it.</summary>
    [Fact]
    public void Should_ClearOutsideCorners_When_CroppingToEllipse()
    {
        // arrange
        var document = new ImageDocument(5, 5, Rgba.White);
        var editor = new DocumentEditor(document);
        document.Execute(transaction => transaction.SetSelection(
            SelectionTools.FromEllipse(5, 5, new PixelRectangle(0, 0, 5, 5))));

        // act
        editor.CropToSelection();

        // assert
        Assert.Equal(5, document.Pixels.Width);
        Assert.Equal(Rgba.Transparent, document.Pixels[0, 0]);
        Assert.Equal(Rgba.White, document.Pixels[2, 2]);
    }

    /// <summary>Verifies that plotting sets a single pixel that can be undone.</summary>
    [Fact]
    public void Should_SetOnePixel_When_PixelIsPlotted()
    {
        // arrange
        var document = new ImageDocument(2, 1, Rgba.White);
        var editor = new DocumentEditor(document);

        // act
        editor.PlotPixel(new PixelPoint(1, 0), Rgba.Black);

        // assert
        Assert.Equal(Rgba.White, document.Pixels[0, 0]);
        Assert.Equal(Rgba.Black, document.Pixels[1, 0]);
        Assert.True(document.CanUndo);
    }

    /// <summary>Verifies that plotting respects the selection.</summary>
    [Fact]
    public void Should_LeavePixel_When_PlottingOutsideSelection()
    {
        // arrange
        var document = new ImageDocument(2, 1, Rgba.White);
        var editor = new DocumentEditor(document);
        editor.SetSelection(SelectionTools.FromRectangle(2, 1, new PixelRectangle(0, 0, 1, 1)));

        // act
        editor.PlotPixel(new PixelPoint(1, 0), Rgba.Black);

        // assert
        Assert.Equal(Rgba.White, document.Pixels[1, 0]);
    }

    /// <summary>Verifies that the image shows through the transparent parts of what is pasted.</summary>
    [Fact]
    public void Should_KeepImageUnderneath_When_PastedPixelsAreTransparent()
    {
        // arrange
        var document = new ImageDocument(4, 1, Rgba.White);
        var editor = new DocumentEditor(document);
        var clipboard = new PixelBuffer(3, 1, Rgba.Black) { [1, 0] = Rgba.Transparent };

        // act
        editor.Paste(clipboard, new PixelPoint(1, 0));

        // assert
        Assert.Equal([Rgba.White, Rgba.Black, Rgba.White, Rgba.Black], document.Pixels.ToArray());
    }

    /// <summary>Verifies that pasting stays inside the image and the selection.</summary>
    [Fact]
    public void Should_PasteOnlyInsideSelection_When_PastedPixelsReachBeyondIt()
    {
        // arrange
        var document = new ImageDocument(4, 1, Rgba.White);
        document.Execute(transaction =>
            transaction.SetSelection(SelectionTools.FromRectangle(4, 1, new PixelRectangle(2, 0, 2, 1))));
        var editor = new DocumentEditor(document);

        // act
        editor.Paste(new PixelBuffer(6, 2, Rgba.Black), new PixelPoint(-1, 0));

        // assert
        Assert.Equal([Rgba.White, Rgba.White, Rgba.Black, Rgba.Black], document.Pixels.ToArray());
    }

    /// <summary>Verifies that a pasted image larger than the canvas is undone together with the larger canvas.</summary>
    [Fact]
    public void Should_UndoInOneStep_When_PasteEnlargesCanvas()
    {
        // arrange
        var document = new ImageDocument(3, 1, Rgba.White);
        var editor = new DocumentEditor(document);

        // act
        editor.PasteAndEnlargeCanvas(new PixelBuffer(1, 3, Rgba.Black));

        // assert
        Assert.Equal(
            [
                Rgba.White, Rgba.Black, Rgba.White,
                Rgba.Transparent, Rgba.Black, Rgba.Transparent,
                Rgba.Transparent, Rgba.Black, Rgba.Transparent
            ],
            document.Pixels.ToArray());
        document.Undo();
        Assert.Equal((3, 1), (document.Pixels.Width, document.Pixels.Height));
        Assert.False(document.CanUndo);
    }

    /// <summary>Verifies that pixels are pasted in the middle, and cut off where they do not fit.</summary>
    /// <param name="width">The width of the pasted image.</param>
    /// <param name="expected">The picture afterwards, with '#' for pasted pixels.</param>
    [Theory]
    [InlineData(1, "..#..")]
    [InlineData(3, ".###.")]
    [InlineData(9, "#####")]
    public void Should_PasteInMiddle_When_PasteIsCentred(int width, string expected)
    {
        // arrange
        var document = new ImageDocument(5, 1, Rgba.White);
        var editor = new DocumentEditor(document);

        // act
        editor.PasteCentred(new PixelBuffer(width, 1, Rgba.Black));

        // assert
        Assert.Equal(expected, string.Concat(document.Pixels.ToArray().Select(colour => colour == Rgba.Black ? '#' : '.')));
    }

    /// <summary>Verifies that an image counts as larger if it reaches beyond the canvas in one direction only.</summary>
    /// <param name="width">The width of the image.</param>
    /// <param name="height">The height of the image.</param>
    /// <param name="expected">Whether it is larger than the canvas.</param>
    [Theory]
    [InlineData(2, 2, false)]
    [InlineData(3, 1, true)]
    [InlineData(1, 3, true)]
    public void Should_CompareBothDirections_When_ImageMayBeLargerThanCanvas(int width, int height, bool expected)
    {
        // arrange
        var editor = new DocumentEditor(new ImageDocument(2, 2, Rgba.White));

        // act
        bool larger = editor.IsLargerThanCanvas(new PixelBuffer(width, height));

        // assert
        Assert.Equal(expected, larger);
    }

    /// <summary>Verifies that copying takes only the selected pixels and leaves the image alone.</summary>
    [Fact]
    public void Should_LeaveOutUnselectedPixels_When_SelectionIsCopied()
    {
        // arrange
        var document = new ImageDocument(4, 1, Rgba.White);
        var editor = new DocumentEditor(document);
        editor.SetSelection(SelectionTools.FromRectangle(4, 1, new PixelRectangle(1, 0, 3, 1)));
        editor.SetSelection(
            SelectionTools.FromRectangle(4, 1, new PixelRectangle(2, 0, 1, 1)),
            SelectionCombineMode.Subtract);

        // act
        PixelBuffer copy = editor.CopySelection();

        // assert
        Assert.Equal([Rgba.White, Rgba.Transparent, Rgba.White], copy.ToArray());
        Assert.All(document.Pixels.ToArray(), colour => Assert.Equal(Rgba.White, colour));
    }

    /// <summary>Verifies that everything is copied when nothing is selected.</summary>
    [Fact]
    public void Should_CopyWholeImage_When_NothingIsSelected()
    {
        // arrange
        var editor = new DocumentEditor(new ImageDocument(2, 1, Rgba.Black));

        // act
        PixelBuffer copy = editor.CopySelection();

        // assert
        Assert.Equal([Rgba.Black, Rgba.Black], copy.ToArray());
    }
}
