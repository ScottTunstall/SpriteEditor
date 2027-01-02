using SpriteEditor.Controls;

namespace SpriteEditor.Tests;

/// <summary>Tests how the Tools window shows which tool is selected.</summary>
public sealed class ToolsWindowTests
{
    /// <summary>Verifies that no box appears around the window's default button, which need not be the selected tool.</summary>
    [Fact]
    public void Should_DrawNoBox_When_ButtonBecomesDefault()
    {
        // arrange
        using var window = new ToolsWindow();
        Button button = window.Controls.Cast<Control>().SelectMany(grid => grid.Controls.OfType<Button>())
            .Single(candidate => candidate.Tag is EditorTool.RectangleSelect);
        button.CreateControl();
        using var bitmap = new Bitmap(button.Width, button.Height);

        // act
        button.NotifyDefault(true);

        // assert
        button.DrawToBitmap(bitmap, button.ClientRectangle);
        Color[] edge = Enumerable.Range(0, button.Width).Select(x => bitmap.GetPixel(x, 0)).Distinct().ToArray();
        Assert.Equal(EditorTool.Paintbrush, window.SelectedTool);
        Assert.Equal([Color.White.ToArgb()], edge.Select(colour => colour.ToArgb()));
    }
}
