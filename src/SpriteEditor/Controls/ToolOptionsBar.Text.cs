using System.Globalization;

namespace SpriteEditor.Controls;

// The settings shown while the Text tool is active.
public sealed partial class ToolOptionsBar
{
    private readonly List<ToolStripItem> _textItems = [];
    private readonly List<Font> _styleFonts = [];
    private readonly Dictionary<FontStyle, ToolStripButton> _styleButtons = [];
    private readonly Dictionary<HorizontalAlignment, ToolStripButton> _alignmentButtons = [];
    private FontPicker _fontPicker = null!;
    private ComboBox _fontSize = null!;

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
        _fontPicker = CreateFontPicker();
        _fontSize = CreateSizeBox();
        var fontHost = new ToolStripControlHost(_fontPicker);
        var sizeHost = new ToolStripControlHost(_fontSize);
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
            AlignmentButton("Centre", HorizontalAlignment.Center),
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
        picker.DropDownClosed += (_, _) => NotifyUnlessShowing(ChoiceCompleted);
        return picker;
    }

    private ComboBox CreateSizeBox()
    {
        var box = new ComboBox { Width = 55 };
        box.Items.AddRange("6", "8", "10", "12", "14", "16", "18", "24", "32", "48", "64", "72");
        box.Text = _options.FontSize.ToString(CultureInfo.CurrentCulture);
        box.TextChanged += (_, _) => ApplyFontSize(box.Text);
        box.DropDownClosed += (_, _) => NotifyUnlessShowing(ChoiceCompleted);
        box.KeyDown += (_, args) =>
        {
            if (args.KeyCode == Keys.Enter)
            {
                args.SuppressKeyPress = true;
                NotifyUnlessShowing(ChoiceCompleted);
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
            NotifyUnlessShowing(ChoiceCompleted);
        };
        _styleButtons[style] = button;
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
        ShowAlignment();
        NotifyOptionsChanged();
        NotifyUnlessShowing(ChoiceCompleted);
    }

    private void ShowAlignment()
    {
        foreach ((HorizontalAlignment choice, ToolStripButton button) in _alignmentButtons)
        {
            button.Checked = choice == _options.TextAlignment;
        }
    }

    private void ShowTextOptions()
    {
        _fontPicker.SelectedItem = _options.FontFamily;
        _fontSize.Text = _options.FontSize.ToString(CultureInfo.CurrentCulture);
        foreach ((FontStyle style, ToolStripButton button) in _styleButtons)
        {
            button.Checked = _options.TextStyle.HasFlag(style);
        }

        ShowAlignment();
    }

    private void ShowTextItems(bool visible)
    {
        foreach (ToolStripItem item in _textItems)
        {
            item.Visible = visible;
        }
    }
}
