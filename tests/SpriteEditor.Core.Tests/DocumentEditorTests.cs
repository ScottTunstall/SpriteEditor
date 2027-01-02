using SpriteEditor.Core.Applications;
using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;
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

    /// <summary>Verifies that the recolor command changes the sampled pixels.</summary>
    [Fact]
    public void Should_RecolorPixels_When_RecolorCommandIsCalled()
    {
        // arrange
        var document = new ImageDocument(2, 1, Rgba.White);
        document.Pixels[1, 0] = new Rgba(20, 20, 20, 255);
        var editor = new DocumentEditor(document);

        // act
        editor.Recolor(new PixelPoint(0, 0), Rgba.Black, Rgba.White, 0, RecolorMode.SamplingOnce);

        // assert
        Assert.Equal(Rgba.Black, document.Pixels[0, 0]);
        Assert.Equal(new Rgba(20, 20, 20, 255), document.Pixels[1, 0]);
    }

    /// <summary>Verifies that the gradient command paints between its endpoints.</summary>
    [Fact]
    public void Should_DrawGradient_When_GradientCommandIsCalled()
    {
        // arrange
        var document = new ImageDocument(2, 1, Rgba.White);
        var editor = new DocumentEditor(document);
        var palette = new ColorPalette("Test", [new PaletteEntry(Rgba.Black, "Black"), new PaletteEntry(Rgba.White, "White")]);

        // act
        editor.DrawLinearGradient(new PixelPoint(0, 0), new PixelPoint(1, 0), Rgba.Black, Rgba.White, palette);

        // assert
        Assert.Equal(Rgba.Black, document.Pixels[0, 0]);
        Assert.Equal(Rgba.White, document.Pixels[1, 0]);
    }

    /// <summary>Verifies that an unknown recolor mode is rejected.</summary>
    [Fact]
    public void Should_Throw_When_RecolorModeIsInvalid()
    {
        // arrange
        var document = new ImageDocument(1, 1, Rgba.White);
        var editor = new DocumentEditor(document);

        // act
        Exception? exception = Record.Exception(() => editor.Recolor(
            new PixelPoint(0, 0), Rgba.Black, Rgba.White, 0, (RecolorMode)99));

        // assert
        Assert.IsType<ArgumentOutOfRangeException>(exception);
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
}
