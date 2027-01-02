using SpriteEditor.Controls;
using SpriteEditor.Core.Palettes;

namespace SpriteEditor.Dialogs;

/// <summary>The choices that the Settings window can change.</summary>
/// <param name="WarnAboutPaletteMismatch">Whether to warn when a palette lacks some of the sprite's colors.</param>
/// <param name="SettledPalettes">The sprites that open without a question about their palette, by path.</param>
public sealed record EditorSettings(
    bool WarnAboutPaletteMismatch,
    IReadOnlyDictionary<string, SpritePalette> SettledPalettes);

/// <summary>Shows the questions and warnings that have been turned off, so that they can be turned on again.</summary>
public sealed class SettingsDialog : Form
{
    private readonly EditorSettings _current;
    private readonly CheckBox _hideMismatchWarning = new();
    private readonly CheckedListBox _settledPalettes = new();
    private readonly ToolTip _toolTip = new();

    /// <summary>Creates the settings dialog.</summary>
    /// <param name="current">The settings as they are now.</param>
    public SettingsDialog(EditorSettings current)
    {
        ArgumentNullException.ThrowIfNull(current);
        _current = current;
        Text = "Settings";
        FormBorderStyle = FormBorderStyle.Sizable;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = false;
        ShowIcon = false;
        ShowInTaskbar = false;
        ClientSize = new Size(460, 300);
        MinimumSize = Size;
        ClientSize = new Size(640, 300);

        _hideMismatchWarning.Text = "&Don't warn me when a palette is incompatible with the sprite";
        _hideMismatchWarning.Checked = !current.WarnAboutPaletteMismatch;
        _hideMismatchWarning.AutoSize = true;
        _toolTip.Describe(
            _hideMismatchWarning,
            "Untick to be warned when you load a palette that lacks some of the sprite's colors.");
        ConfigureSettledPalettes();

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(10) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(_hideMismatchWarning);
        layout.Controls.Add(new Label
        {
            Text = "Don't ask about the &palette when I open these sprites:",
            AutoSize = true,
            Margin = new Padding(3, 12, 3, 3)
        });
        layout.Controls.Add(_settledPalettes);
        layout.Controls.Add(CreateButtons());
        Controls.Add(layout);
    }

    /// <summary>Gets the settings as chosen in the dialog.</summary>
    /// <returns>The settings. Sprites that were unticked are left out.</returns>
    public EditorSettings GetSettings()
    {
        HashSet<string> kept = _settledPalettes.CheckedItems.OfType<SettledItem>().Select(item => item.Sprite).ToHashSet();
        return new EditorSettings(
            !_hideMismatchWarning.Checked,
            _current.SettledPalettes.Where(pair => kept.Contains(pair.Key)).ToDictionary());
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _toolTip.Dispose();
        }

        base.Dispose(disposing);
    }

    private void ConfigureSettledPalettes()
    {
        _settledPalettes.Dock = DockStyle.Fill;
        _settledPalettes.CheckOnClick = true;
        _settledPalettes.HorizontalScrollbar = true;
        _settledPalettes.IntegralHeight = false;
        _toolTip.Describe(_settledPalettes, "Untick a sprite to be asked about its palette the next time you open it.");
        foreach ((string sprite, SpritePalette palette) in _current.SettledPalettes)
        {
            _settledPalettes.Items.Add(new SettledItem(sprite, palette), isChecked: true);
        }

        if (_settledPalettes.Items.Count == 0)
        {
            _settledPalettes.Items.Add("(none)");
            _settledPalettes.Enabled = false;
        }
    }

    private FlowLayoutPanel CreateButtons()
    {
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };
        AcceptButton = ok;
        CancelButton = cancel;
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true };
        buttons.Controls.AddRange(cancel, ok);
        return buttons;
    }

    private sealed record SettledItem(string Sprite, SpritePalette Palette)
    {
        public override string ToString()
        {
            string choice = Palette.Choice == PaletteLoadChoice.Always ? "always load" : "never load";
            return $"{Sprite}: {choice} {Palette.Path}";
        }
    }
}
