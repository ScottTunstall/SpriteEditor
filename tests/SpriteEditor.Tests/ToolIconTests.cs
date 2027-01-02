using SpriteEditor.Controls;

namespace SpriteEditor.Tests;

/// <summary>Tests the pictures on the tool buttons.</summary>
public sealed class ToolIconTests
{
    /// <summary>Verifies that no icon brings its own background, which would make its button look selected.</summary>
    [Fact]
    public void Should_BeMostlyTransparent_When_IconIsLoaded()
    {
        // arrange
        using var icons = new ToolIconSet();

        // act
        EditorTool[] filled = Enum.GetValues<EditorTool>()
            .Where(tool => GetTransparentShare(icons.GetImage(tool)) < 0.5)
            .ToArray();

        // assert
        Assert.Empty(filled);
    }

    /// <summary>Verifies that no icon includes the blue line that marks a selected button in the program it came from.</summary>
    [Fact]
    public void Should_HaveNoHighlightLine_When_IconIsLoaded()
    {
        // arrange
        using var icons = new ToolIconSet();
        int highlight = Color.FromArgb(0x01, 0x79, 0xD4).ToArgb();

        // act
        EditorTool[] marked = Enum.GetValues<EditorTool>()
            .Where(tool => GetPixels(icons.GetImage(tool)).Any(pixel => pixel.ToArgb() == highlight))
            .ToArray();

        // assert
        Assert.Empty(marked);
    }

    private static double GetTransparentShare(Bitmap icon) => GetPixels(icon).Average(pixel => pixel.A == 0 ? 1.0 : 0.0);

    private static IEnumerable<Color> GetPixels(Bitmap icon) => Enumerable.Range(0, icon.Width * icon.Height)
        .Select(index => icon.GetPixel(index % icon.Width, index / icon.Width));
}
