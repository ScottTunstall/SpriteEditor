using SpriteEditor.Controls;
using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Tests;

/// <summary>Tests the Palette window's colour buttons.</summary>
public sealed class PalettePanelTests
{
    /// <summary>Verifies that a solid colour shows its code, and that a transparent one is not mistaken for it.</summary>
    /// <param name="alpha">The alpha value of the colour.</param>
    /// <param name="expected">The expected label.</param>
    [Theory]
    [InlineData(255, "#FF0000")]
    [InlineData(0, "Transparent")]
    public void Should_DescribeColour_When_ColourIsChosen(byte alpha, string expected)
    {
        // arrange
        using var panel = new PalettePanel(CanvasDriver.CreatePalette(CanvasDriver.Red, Rgba.Black));

        // act
        panel.SetColours(CanvasDriver.Red.WithAlpha(alpha), Rgba.Black);

        // assert
        Assert.Equal([expected, "#000000"], FindButtons(panel).Select(button => button.Text).Take(2));
    }

    /// <summary>Verifies that colours missing from the palette, such as mixed ones, become the closest ones in it.</summary>
    [Fact]
    public void Should_ChooseClosestColour_When_ColourIsNotInPalette()
    {
        // arrange
        using var panel = new PalettePanel(CanvasDriver.CreatePalette(CanvasDriver.Red, Rgba.Black));

        // act
        panel.SetColours(new Rgba(200, 30, 30, 255), new Rgba(20, 30, 20, 255));

        // assert
        Assert.Equal((CanvasDriver.Red, Rgba.Black), (panel.PrimaryColour, panel.SecondaryColour));
    }

    /// <summary>Verifies that loading a palette moves the chosen colours to it.</summary>
    [Fact]
    public void Should_UpdateChosenColours_When_PaletteIsReplaced()
    {
        // arrange
        using var panel = new PalettePanel(CanvasDriver.CreatePalette(CanvasDriver.Red, Rgba.Black));
        panel.SetColours(CanvasDriver.Red, Rgba.Black);

        // act
        panel.SetPalette(CanvasDriver.CreatePalette(Rgba.White, CanvasDriver.Blue, new Rgba(200, 0, 0, 255)));

        // assert
        Assert.Equal(["#C80000", "#C80000"], FindButtons(panel).Select(button => button.Text).Take(2));
    }

    /// <summary>Verifies that only colours that can be drawn with are offered, each of them once.</summary>
    [Fact]
    public void Should_OfferOnlyPaletteColoursAndTransparent_When_ColourMenuIsFilled()
    {
        // arrange
        using var menu = new PaletteColourMenu();
        menu.Fill(CanvasDriver.CreatePalette(Rgba.White), Rgba.White);

        // act
        menu.Fill(
            CanvasDriver.CreatePalette(CanvasDriver.Red, Rgba.Black, CanvasDriver.Red, Rgba.Transparent),
            Rgba.Black);

        // assert
        Control panel = ((ToolStripControlHost)Assert.Single(menu.Items.Cast<ToolStripItem>())).Control;
        Assert.Equal(["#FF0000", "#000000", "Transparent"], FindButtons(panel).Select(button => button.AccessibleName));
    }

    private static IEnumerable<Button> FindButtons(Control parent) => parent.Controls.Cast<Control>()
        .SelectMany(child => child is Button button ? [button] : FindButtons(child));
}
