namespace SpriteEditor.Dialogs;

/// <summary>Asks the user for text and font settings.</summary>
public sealed class TextInputDialog : Form
{
    private readonly TextBox _text = new();
    private readonly ComboBox _fontFamily = new();
    private readonly NumericUpDown _fontSize = new();
    private readonly CheckBox _bold = new();
    private readonly CheckBox _italic = new();

    /// <summary>Creates the text-input dialog.</summary>
    public TextInputDialog()
    {
        Text = "Text";
        FormBorderStyle = FormBorderStyle.Sizable;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(430, 270);
        MinimizeBox = false;
        MaximizeBox = false;

        _text.Multiline = true;
        _text.AcceptsReturn = true;
        _text.AcceptsTab = true;
        _text.ScrollBars = ScrollBars.Vertical;
        _text.Dock = DockStyle.Fill;
        _fontFamily.Dock = DockStyle.Fill;
        _fontFamily.DropDownStyle = ComboBoxStyle.DropDown;
        _fontFamily.Items.AddRange("Segoe UI", "Arial", "Consolas", "Times New Roman");
        _fontFamily.Text = "Segoe UI";
        _fontSize.Minimum = 1;
        _fontSize.Maximum = 256;
        _fontSize.Value = 16;
        _fontSize.Width = 65;
        _bold.Text = "Bold";
        _italic.Text = "Italic";
        _bold.AutoSize = true;
        _italic.AutoSize = true;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 4,
            Padding = new Padding(8)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 75));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.Controls.Add(_text, 0, 0);
        layout.SetColumnSpan(_text, 2);
        layout.Controls.Add(new Label { Text = "Font", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
        layout.Controls.Add(_fontFamily, 1, 1);
        var options = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        options.Controls.Add(new Label { Text = "Size", AutoSize = true, Margin = new Padding(3, 7, 3, 3) });
        options.Controls.Add(_fontSize);
        options.Controls.Add(_bold);
        options.Controls.Add(_italic);
        layout.Controls.Add(options, 0, 2);
        layout.SetColumnSpan(options, 2);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var ok = new Button { Text = "Finish", DialogResult = DialogResult.OK, AutoSize = true };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };
        buttons.Controls.Add(ok);
        buttons.Controls.Add(cancel);
        layout.Controls.Add(buttons, 0, 3);
        layout.SetColumnSpan(buttons, 2);
        Controls.Add(layout);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    public string TextContent => _text.Text;
    public string FontFamily => _fontFamily.Text;
    public float FontSize => (float)_fontSize.Value;
    public FontStyle TextFontStyle => (_bold.Checked ? FontStyle.Bold : FontStyle.Regular) |
                                      (_italic.Checked ? FontStyle.Italic : FontStyle.Regular);
}
