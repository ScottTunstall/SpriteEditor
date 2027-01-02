using SpriteEditor.Core.Imaging;
using SpriteEditor.Infrastructure;

namespace SpriteEditor.Tests;

/// <summary>Tests loading image files, which may use up to 256 colours.</summary>
public sealed class ImageFileTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("SpriteEditorTests");

    /// <summary>Deletes the files made by the test.</summary>
    public void Dispose() => _folder.Delete(recursive: true);

    /// <summary>Verifies that an image with as many colours as allowed keeps every pixel.</summary>
    /// <param name="fileName">The name of the file, which sets its format.</param>
    [Theory]
    [InlineData("sprite.png")]
    [InlineData("sprite.bmp")]
    public void Should_LoadEveryPixel_When_ImageUses256Colours(string fileName)
    {
        // arrange
        PixelBuffer pixels = CreateImage(256);
        string path = Save(fileName, pixels);

        // act
        PixelBuffer loaded = ImageFileService.Load(path);

        // assert
        Assert.Equal(pixels.ToArray(), loaded.ToArray());
    }

    /// <summary>Verifies that an image with one colour too many is refused, and that the message names the file.</summary>
    /// <param name="fileName">The name of the file, which sets its format.</param>
    [Theory]
    [InlineData("photo.png")]
    [InlineData("photo.bmp")]
    public void Should_Throw_When_ImageUsesMoreThan256Colours(string fileName)
    {
        // arrange
        string path = Save(fileName, CreateImage(257));

        // act
        Action act = () => ImageFileService.Load(path);

        // assert
        Assert.StartsWith(
            $"{fileName} uses more than 256 colours",
            Assert.Throws<InvalidDataException>(act).Message,
            StringComparison.Ordinal);
    }

    /// <summary>Verifies that the limit is on colours, not on the size of the image.</summary>
    [Fact]
    public void Should_LoadImage_When_LargeImageUsesFewColours()
    {
        // arrange
        string path = Save("large.png", new PixelBuffer(600, 400, CanvasDriver.Red) { [599, 399] = CanvasDriver.Blue });

        // act
        PixelBuffer loaded = ImageFileService.Load(path);

        // assert
        Assert.Equal([CanvasDriver.Red, CanvasDriver.Blue], loaded.DistinctColours());
    }

    /// <summary>Verifies that a refused image cannot be used as a palette either.</summary>
    [Fact]
    public void Should_Throw_When_PaletteIsLoadedFromImageWithTooManyColours()
    {
        // arrange
        string path = Save("photo.png", CreateImage(257));

        // act
        Action act = () => ImageFileService.LoadPalette(path);

        // assert
        Assert.Throws<InvalidDataException>(act);
    }

    /// <summary>Verifies that partly transparent pixels become solid or transparent, and keep their colour when solid.</summary>
    [Fact]
    public void Should_MakePixelsSolidOrTransparent_When_ImageHasSoftEdges()
    {
        // arrange
        string path = Path.Combine(_folder.FullName, "soft.png");
        using (var bitmap = new Bitmap(4, 1))
        {
            bitmap.SetPixel(0, 0, Color.FromArgb(255, 200, 100, 50));
            bitmap.SetPixel(1, 0, Color.FromArgb(128, 200, 100, 50));
            bitmap.SetPixel(2, 0, Color.FromArgb(127, 200, 100, 50));
            bitmap.Save(path);
        }

        // act
        PixelBuffer loaded = ImageFileService.Load(path);

        // assert
        var solid = new Rgba(200, 100, 50, 255);
        Assert.Equal([solid, solid, solid.WithAlpha(0), Rgba.Transparent], loaded.ToArray());
    }

    // The last colours are at the end, so that the whole image has to be checked.
    private static PixelBuffer CreateImage(int colours)
    {
        var pixels = new PixelBuffer(300, 1, Rgba.Black);
        for (int index = 1; index < colours; index++)
        {
            pixels[pixels.Width - index, 0] = new Rgba((byte)index, (byte)(index / 256), 200, 255);
        }

        return pixels;
    }

    private string Save(string fileName, PixelBuffer pixels)
    {
        string path = Path.Combine(_folder.FullName, fileName);
        ImageFileService.Save(path, pixels);
        return path;
    }
}
