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

    private static double GetTransparentShare(Bitmap icon) => Enumerable.Range(0, icon.Width * icon.Height)
        .Average(index => icon.GetPixel(index % icon.Width, index / icon.Width).A == 0 ? 1.0 : 0.0);
}
