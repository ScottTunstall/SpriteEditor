using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;
using SpriteEditor.Infrastructure;

namespace SpriteEditor.Tests;

/// <summary>Tests loading and saving palette files.</summary>
public sealed class PaletteFileTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("SpriteEditorTests");

    /// <summary>Deletes the files made by the test.</summary>
    public void Dispose() => _folder.Delete(recursive: true);

    /// <summary>Verifies that each kind of palette file is recognised, in capitals or not.</summary>
    /// <param name="extension">The end of the file name.</param>
    /// <param name="text">The contents of the file.</param>
    [Theory]
    [InlineData(".gpl", "GIMP Palette\n1 2 3\n")]
    [InlineData(".PAL", "JASC-PAL\n0100\n1\n1 2 3\n")]
    public void Should_ChooseFormatFromFileName_When_PaletteIsLoaded(string extension, string text)
    {
        // arrange
        string path = CreatePath(extension);
        File.WriteAllText(path, text);

        // act
        ColourPalette palette = ImageFileService.LoadPalette(path);

        // assert
        Assert.Equal(new Rgba(1, 2, 3, 255), Assert.Single(palette.Entries).Colour);
    }

    /// <summary>Verifies that COL files are read as data instead of text.</summary>
    [Fact]
    public void Should_ReadAnimatorPalette_When_ColFileIsLoaded()
    {
        // arrange
        string path = CreatePath(".col");
        File.WriteAllBytes(path, [63, .. new byte[767]]);

        // act
        ColourPalette palette = ImageFileService.LoadPalette(path);

        // assert
        Assert.Equal(256, palette.Entries.Count);
        Assert.Equal(CanvasDriver.Red, palette.Entries[0].Colour);
    }

    /// <summary>Verifies that a picture can be used as a palette.</summary>
    [Fact]
    public void Should_UseColoursOfPicture_When_ImageIsLoadedAsPalette()
    {
        // arrange
        string path = CreatePath(".png");
        ImageFileService.Save(path, new PixelBuffer(2, 1, CanvasDriver.Red) { [1, 0] = CanvasDriver.Blue });

        // act
        ColourPalette palette = ImageFileService.LoadPalette(path);

        // assert
        Assert.Equal([CanvasDriver.Red, CanvasDriver.Blue], palette.Entries.Select(entry => entry.Colour));
    }

    /// <summary>Verifies that saving and loading a palette keeps its colours and their order.</summary>
    /// <param name="extension">The end of the file name.</param>
    [Theory]
    [InlineData(".gpl")]
    [InlineData(".pal")]
    public void Should_ReadSameColours_When_PaletteWasSaved(string extension)
    {
        // arrange
        string path = CreatePath(extension);
        Rgba[] colours = [new(1, 2, 3, 255), new(250, 128, 0, 255), new(1, 2, 3, 255)];
        ImageFileService.SavePalette(path, new ColourPalette("Test", colours.Select(colour => new PaletteEntry(colour, "Name"))));

        // act
        ColourPalette palette = ImageFileService.LoadPalette(path);

        // assert
        Assert.Equal(colours, palette.Entries.Select(entry => entry.Colour));
    }

    private string CreatePath(string extension) => Path.Combine(_folder.FullName, "palette" + extension);
}
