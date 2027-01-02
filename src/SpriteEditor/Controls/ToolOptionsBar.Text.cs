using System.Globalization;

namespace SpriteEditor.Controls;

// The settings shown while the Text tool is active.
public sealed partial class ToolOptionsBar
{
    private readonly List<ToolStripItem> _textItems = [];
    private readonly List<Font> _styleFonts = [];
    private readonly Dictionary<HorizontalAlignment, ToolStripButton> _alignmentButtons = [];

    /// <summary>Raised when a choice has been made and typing can carry on.</summary>
    public event EventHandler? ChoiceCompleted;

    /// <summary>Raised when the Finish button applies the text being typed.</summary>
    public event EventHandler? FinishTextRequested;

    // Items do not dispose the fonts they are given.
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _toolTip.Dispose();
            _styleFonts.ForEach(font => font.Dispose());
            _styleFonts.Clear();
        }
    }

    private void AddTextItems()
    {
        var fontLabel = new ToolStripLabel("Font");
        var fontHost = new ToolStripControlHost(CreateFontPicker());
        var sizeHost = new ToolStripControlHost(CreateSizeBox());
        _toolTip.Describe(fontHost, "The font for your text.", fontLabel);
        _toolTip.Describe(sizeHost, "The height of the letters in pixels, from 1 to 256.");
        _textItems.AddRange(
        [
            fontLabel,
            fontHost,
            sizeHost,
            new ToolStripSeparator(),
            StyleButton("B", "Bold", FontStyle.Bold),
            StyleButton("I", "Italic", FontStyle.Italic),
            StyleButton("U", "Underline", FontStyle.Underline),
            StyleButton("S", "Strikethrough", FontStyle.Strikeout),
            new ToolStripSeparator(),
            AlignmentButton("Left", HorizontalAlignment.Left),
            AlignmentButton("Center", HorizontalAlignment.Center),
            AlignmentButton("Right", HorizontalAlignment.Right),
            new ToolStripSeparator(),
            new ToolStripButton("\u2713 Finish", null, (_, _) => FinishTextRequested?.Invoke(this, EventArgs.Empty))
            {
                ToolTipText = "Add the text to the image (Esc)"
            }
        ]);
        Items.AddRange(_textItems.ToArray());
    }

    private FontPicker CreateFontPicker()
    {
        var picker = new FontPicker(_options.FontFamily);
        picker.SelectedIndexChanged += (_, _) =>
        {
            _options.FontFamily = (string)picker.SelectedItem!;
            NotifyOptionsChanged();
        };
        picker.DropDownClosed += (_, _) => ChoiceCompleted?.Invoke(this, EventArgs.Empty);
        return picker;
    }

    private ComboBox CreateSizeBox()
    {
        var box = new ComboBox { Width = 55 };
        box.Items.AddRange("6", "8", "10", "12", "14", "16", "18", "24", "32", "48", "64", "72");
        box.Text = _options.FontSize.ToString(CultureInfo.CurrentCulture);
        box.TextChanged += (_, _) => ApplyFontSize(box.Text);
        box.DropDownClosed += (_, _) => ChoiceCompleted?.Invoke(this, EventArgs.Empty);
        box.KeyDown += (_, args) =>
        {
            if (args.KeyCode == Keys.Enter)
            {
                args.SuppressKeyPress = true;
                ChoiceCompleted?.Invoke(this, EventArgs.Empty);
            }
        };
        return box;
    }

    private void ApplyFontSize(string value)
    {
        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.CurrentCulture, out int size) && size is >= 1 and <= 256)
        {
            _options.FontSize = size;
            NotifyOptionsChanged();
        }
    }

    private ToolStripButton StyleButton(string text, string description, FontStyle style)
    {
        var font = new Font(Font, style);
        _styleFonts.Add(font);
        var button = new ToolStripButton(text)
        {
            ToolTipText = description,
            CheckOnClick = true,
            Font = font
        };
        button.CheckedChanged += (_, _) =>
        {
            _options.TextStyle = button.Checked ? _options.TextStyle | style : _options.TextStyle & ~style;
            NotifyOptionsChanged();
            ChoiceCompleted?.Invoke(this, EventArgs.Empty);
        };
        return button;
    }

    private ToolStripButton AlignmentButton(string text, HorizontalAlignment alignment)
    {
        var button = new ToolStripButton(text)
        {
            ToolTipText = $"Align {text.ToLowerInvariant()}",
            Checked = _options.TextAlignment == alignment
        };
        button.Click += (_, _) => SelectAlignment(alignment);
        _alignmentButtons[alignment] = button;
        return button;
    }

    private void SelectAlignment(HorizontalAlignment alignment)
    {
        _options.TextAlignment = alignment;
        foreach ((HorizontalAlignment choice, ToolStripButton button) in _alignmentButtons)
        {
            button.Checked = choice == alignment;
        }

        NotifyOptionsChanged();
        ChoiceCompleted?.Invoke(this, EventArgs.Empty);
    }

    private void ShowTextItems(bool visible)
    {
        foreach (ToolStripItem item in _textItems)
        {
            item.Visible = visible;
        }
    }
}
