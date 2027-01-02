using SpriteEditor.Controls;
using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Tests;

/// <summary>Tests the Palette window's color buttons.</summary>
public sealed class PalettePanelTests
{
    /// <summary>Verifies that a solid color shows its code, and that a transparent one is not mistaken for it.</summary>
    /// <param name="alpha">The alpha value of the color.</param>
    /// <param name="expected">The expected label.</param>
    [Theory]
    [InlineData(255, "#FF0000")]
    [InlineData(0, "Transparent")]
    public void Should_DescribeColor_When_ColorIsChosen(byte alpha, string expected)
    {
        // arrange
        using var panel = new PalettePanel(CanvasDriver.CreatePalette(CanvasDriver.Red, Rgba.Black));

        // act
        panel.SetColors(CanvasDriver.Red.WithAlpha(alpha), Rgba.Black);

        // assert
        Assert.Equal([expected, "#000000"], FindButtons(panel).Select(button => button.Text).Take(2));
    }

    /// <summary>Verifies that colors missing from the palette, such as mixed ones, become the closest ones in it.</summary>
    [Fact]
    public void Should_ChooseClosestColor_When_ColorIsNotInPalette()
    {
        // arrange
        using var panel = new PalettePanel(CanvasDriver.CreatePalette(CanvasDriver.Red, Rgba.Black));

        // act
        panel.SetColors(new Rgba(200, 30, 30, 255), new Rgba(20, 30, 20, 255));

        // assert
        Assert.Equal((CanvasDriver.Red, Rgba.Black), (panel.PrimaryColor, panel.SecondaryColor));
    }

    /// <summary>Verifies that loading a palette moves the chosen colors to it.</summary>
    [Fact]
    public void Should_UpdateChosenColors_When_PaletteIsReplaced()
    {
        // arrange
        using var panel = new PalettePanel(CanvasDriver.CreatePalette(CanvasDriver.Red, Rgba.Black));
        panel.SetColors(CanvasDriver.Red, Rgba.Black);

        // act
        panel.SetPalette(CanvasDriver.CreatePalette(Rgba.White, CanvasDriver.Blue, new Rgba(200, 0, 0, 255)));

        // assert
        Assert.Equal(["#C80000", "#C80000"], FindButtons(panel).Select(button => button.Text).Take(2));
    }

    private static IEnumerable<Button> FindButtons(Control parent) => parent.Controls.Cast<Control>()
        .SelectMany(child => child is Button button ? [button] : FindButtons(child));
}
