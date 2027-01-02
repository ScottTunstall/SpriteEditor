using SpriteEditor.Controls;
using SpriteEditor.Core.Palettes;
using SpriteEditor.Infrastructure;

namespace SpriteEditor.Dialogs;

/// <summary>The choices that the Settings window can change.</summary>
/// <param name="WarnAboutPaletteMismatch">Whether to warn when a palette lacks some of the sprite's colours.</param>
/// <param name="Remap">What to do about the sprite when a palette colour it uses is changed.</param>
/// <param name="RememberViews">Whether to remember the zoom and preview settings of each image file.</param>
/// <param name="SettledPalettes">The sprites that open without a question about their palette, by path.</param>
public sealed record EditorSettings(
    bool WarnAboutPaletteMismatch,
    RemapChoice Remap,
    bool RememberViews,
    IReadOnlyDictionary<string, SpritePalette> SettledPalettes);

/// <summary>Shows what the editor remembers, and the questions and warnings that have been turned off.</summary>
public sealed class SettingsDialog : Form
{
    private readonly EditorSettings _current;
    private readonly CheckBox _rememberViews = new();
    private readonly CheckBox _hideMismatchWarning = new();
    private readonly ComboBox _remap = new();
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
        ClientSize = new Size(460, 380);
        MinimumSize = Size;
        ClientSize = new Size(640, 380);

        _rememberViews.Text = "&Remember the zoom and preview settings of each image";
        _rememberViews.Checked = current.RememberViews;
        _rememberViews.AutoSize = true;
        _toolTip.Describe(
            _rememberViews,
            "Ticked: an image opens with the zoom and preview settings it had last time.\nUnticked: every image opens in the usual way.");
        _hideMismatchWarning.Text = "&Don't warn me when a palette is incompatible with the sprite";
        _hideMismatchWarning.Checked = !current.WarnAboutPaletteMismatch;
        _hideMismatchWarning.AutoSize = true;
        _toolTip.Describe(
            _hideMismatchWarning,
            "Untick to be warned when you load a palette that lacks some of the sprite's colours.");
        ConfigureRemap();
        ConfigureSettledPalettes();

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7, Padding = new Padding(10) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(_rememberViews);
        layout.Controls.Add(_hideMismatchWarning);
        layout.Controls.Add(CreateLabel("When I change a palette colour that the &sprite uses:"));
        layout.Controls.Add(_remap);
        layout.Controls.Add(CreateLabel("Don't ask about the &palette when I open these sprites:"));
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
            (RemapChoice)_remap.SelectedIndex,
            _rememberViews.Checked,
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

    private static Label CreateLabel(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Margin = new Padding(3, 12, 3, 3)
    };

    // The items are in the order of the choices they stand for.
    private void ConfigureRemap()
    {
        _remap.DropDownStyle = ComboBoxStyle.DropDownList;
        _remap.Width = 260;
        _remap.Items.AddRange("Ask whether to remap the sprite", "Always remap the sprite", "Never remap the sprite");
        _remap.SelectedIndex = (int)_current.Remap;
        _toolTip.Describe(_remap, "Remapping changes the sprite's colours to match the palette.");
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
