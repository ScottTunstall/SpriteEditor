using SpriteEditor.Core.Palettes;
using SpriteEditor.Dialogs;
using SpriteEditor.Infrastructure;

namespace SpriteEditor.Tests;

/// <summary>Verifies what the Settings window shows and returns.</summary>
public sealed class SettingsDialogTests
{
    private const string Hero = @"C:\Art\hero.png";
    private const string Enemy = @"C:\Art\enemy.png";

    /// <summary>Verifies that each sprite is listed with its full path and the full path of its palette.</summary>
    [Fact]
    public void Should_ShowFullPaths_When_SpritesAreListed()
    {
        // arrange
        using SettingsDialog dialog = CreateDialog();

        // act
        IEnumerable<string?> lines = GetList(dialog).Items.Cast<object>().Select(item => item.ToString());

        // assert
        Assert.Equal(
            [@"C:\Art\hero.png: always load C:\Palettes\warm.gpl", @"C:\Art\enemy.png: never load C:\Palettes\cold.gpl"],
            lines);
    }

    /// <summary>Verifies that the list grows with the window, so that long paths can be read.</summary>
    [Fact]
    public void Should_WidenList_When_WindowIsWidened()
    {
        // arrange
        using SettingsDialog dialog = CreateDialog();
        dialog.PerformLayout();
        int before = GetList(dialog).Width;

        // act
        dialog.Width += 200;

        // assert
        Assert.Equal(FormBorderStyle.Sizable, dialog.FormBorderStyle);
        Assert.Equal(before + 200, GetList(dialog).Width);
    }

    /// <summary>Verifies that unticked boxes are returned as questions and warnings to show again.</summary>
    [Fact]
    public void Should_LeaveOutUntickedChoices_When_SettingsAreRead()
    {
        // arrange
        using SettingsDialog dialog = CreateDialog();

        // act
        GetAll(dialog).OfType<CheckBox>().Single().Checked = false;
        GetList(dialog).SetItemChecked(0, false);
        EditorSettings settings = dialog.GetSettings();

        // assert
        Assert.True(settings.WarnAboutPaletteMismatch);
        Assert.Equal([Enemy], settings.SettledPalettes.Keys);
    }

    /// <summary>Verifies that the remap choice is shown, and that another one can be chosen.</summary>
    /// <param name="current">The choice made before.</param>
    /// <param name="text">How it should be shown.</param>
    [Theory]
    [InlineData(RemapChoice.Ask, "Ask whether to remap the sprite")]
    [InlineData(RemapChoice.Always, "Always remap the sprite")]
    [InlineData(RemapChoice.Never, "Never remap the sprite")]
    public void Should_ShowAndReturnRemapChoice_When_SettingsAreRead(RemapChoice current, string text)
    {
        // arrange
        using SettingsDialog dialog = CreateDialog(current);
        ComboBox box = GetAll(dialog).OfType<ComboBox>().Single();
        string shown = box.Text;
        RemapChoice unchanged = dialog.GetSettings().Remap;

        // act
        box.SelectedItem = "Always remap the sprite";

        // assert
        Assert.Equal((text, current), (shown, unchanged));
        Assert.Equal(RemapChoice.Always, dialog.GetSettings().Remap);
    }

    private static SettingsDialog CreateDialog(RemapChoice remap = RemapChoice.Ask) => new(new EditorSettings(
        WarnAboutPaletteMismatch: false,
        remap,
        new Dictionary<string, SpritePalette>
        {
            [Hero] = new(@"C:\Palettes\warm.gpl", PaletteLoadChoice.Always),
            [Enemy] = new(@"C:\Palettes\cold.gpl", PaletteLoadChoice.Never)
        }));

    private static CheckedListBox GetList(SettingsDialog dialog) => GetAll(dialog).OfType<CheckedListBox>().Single();

    private static IEnumerable<Control> GetAll(Control parent) =>
        parent.Controls.Cast<Control>().SelectMany(control => GetAll(control).Prepend(control));
}
