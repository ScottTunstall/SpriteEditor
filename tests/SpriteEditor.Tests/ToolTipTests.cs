using SpriteEditor.Controls;
using SpriteEditor.Core.Applications;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;
using SpriteEditor.Dialogs;
using SpriteEditor.Infrastructure;

namespace SpriteEditor.Tests;

/// <summary>Verifies that toolbar items and check boxes explain themselves.</summary>
public sealed class ToolTipTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("SpriteEditorTests");

    /// <summary>Deletes the files made by the test.</summary>
    public void Dispose() => _folder.Delete(recursive: true);

    /// <summary>Verifies that no item on any bar of the main window lacks a tooltip.</summary>
    [Fact]
    public void Should_ExplainEveryItem_When_MainWindowHasToolbars()
    {
        // arrange
        using var form = new MainForm(
            new ImageDocument(8, 8, Rgba.White),
            new DocumentEditorFactory(),
            new FakeDialogs(),
            _folder.FullName);
        ToolStrip[] bars = GetAll(form).OfType<ToolStrip>().Where(bar => bar is not MenuStrip).ToArray();

        // act
        string[] unexplained = bars.SelectMany(bar => bar.Items.Cast<ToolStripItem>())
            .Where(item => item is not (ToolStripSeparator or ToolStripProgressBar) && string.IsNullOrEmpty(GetHelp(item)))
            .Select(item => $"{item.GetType().Name} '{item.Text}'")
            .ToArray();

        // assert
        Assert.Equal(4, bars.Length);
        Assert.All(bars, bar => Assert.True(bar.ShowItemToolTips));
        Assert.Empty(unexplained);
    }

    /// <summary>Verifies that no check box in a dialog lacks a tooltip.</summary>
    [Fact]
    public void Should_ExplainEveryCheckBox_When_DialogHasCheckBoxes()
    {
        // arrange
        using var resize = new ResizeDialog(8, 8);
        using var settings = new SettingsDialog(new EditorSettings(true, RemapChoice.Ask, true, new Dictionary<string, SpritePalette>()));

        // act
        Control[] boxes = new Control[] { resize, settings }
            .SelectMany(GetAll)
            .Where(control => control is CheckBox or CheckedListBox)
            .ToArray();

        // assert
        Assert.Equal(4, boxes.Length);
        Assert.All(boxes, box => Assert.False(string.IsNullOrEmpty(box.AccessibleDescription)));
    }

    // The tooltip of a control on a toolbar is also its description for screen readers.
    private static string? GetHelp(ToolStripItem item) =>
        item is ToolStripControlHost host ? host.Control.AccessibleDescription : item.ToolTipText;

    private static IEnumerable<Control> GetAll(Control parent) =>
        parent.Controls.Cast<Control>().SelectMany(control => GetAll(control).Prepend(control));
}
