using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;
using SpriteEditor.Dialogs;

namespace SpriteEditor.Tests;

/// <summary>Tests the choices offered when pasted colours are not in the palette.</summary>
public sealed class PastePromptTests
{
    private static readonly PixelBuffer BlackImage = new(1, 1, Rgba.Black);

    /// <summary>Verifies what each choice does to the palette when there is room.</summary>
    [Fact]
    public void Should_OfferEveryChoice_When_NewColoursFit()
    {
        // arrange
        ColourPalette palette = CanvasDriver.CreatePalette(Rgba.Black, Rgba.White);
        var pasted = new PixelBuffer(1, 1, CanvasDriver.Red);

        // act
        IReadOnlyList<PasteOption> options = PastePrompt.CreateOptions(palette, BlackImage, pasted);

        // assert
        Assert.Equal(["&Remap", "&Merge", "&Extend"], options.Select(option => option.Name));
        Assert.All(options, option => Assert.True(option.IsAvailable));
        Assert.Same(palette, options[0].Palette);
        Assert.Equal([Rgba.Black, CanvasDriver.Red], options[1].Palette.Entries.Select(entry => entry.Colour));
        Assert.Equal([Rgba.Black, Rgba.White, CanvasDriver.Red], options[2].Palette.Entries.Select(entry => entry.Colour));
        Assert.EndsWith("New colours: 1.", options[1].Description, StringComparison.Ordinal);
    }

    /// <summary>Verifies that the user is told when only some colours fit.</summary>
    [Fact]
    public void Should_SayHowManyFit_When_MergeHasTooLittleRoom()
    {
        // arrange
        ColourPalette palette = CanvasDriver.CreatePalette(Rgba.Black, Rgba.White);
        var pasted = new PixelBuffer(2, 1, CanvasDriver.Red) { [1, 0] = CanvasDriver.Blue };

        // act
        PasteOption merge = PastePrompt.CreateOptions(palette, BlackImage, pasted)[1];

        // assert
        Assert.True(merge.IsAvailable);
        Assert.Contains("Only 1 of 2 fit", merge.Description, StringComparison.Ordinal);
    }

    /// <summary>Verifies that choices that cannot add any colour are turned off.</summary>
    [Fact]
    public void Should_TurnOffChoices_When_PaletteHasNoRoom()
    {
        // arrange
        var image = new PixelBuffer(256, 1);
        for (int x = 0; x < image.Width; x++)
        {
            image[x, 0] = new Rgba((byte)x, 9, 9, 255);
        }

        ColourPalette palette = PaletteReader.FromPixels(image);

        // act
        IReadOnlyList<PasteOption> options = PastePrompt.CreateOptions(palette, image, new PixelBuffer(1, 1, CanvasDriver.Blue));

        // assert
        Assert.Equal([true, false, false], options.Select(option => option.IsAvailable));
    }
}
