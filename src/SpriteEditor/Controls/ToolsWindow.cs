namespace SpriteEditor.Controls;

/// <summary>A floating, two-column tool palette with reference icons and hover tooltips.</summary>
public sealed class ToolsWindow : Form
{
    private static readonly EditorTool[] DisplayOrder =
    [
        EditorTool.RectangleSelect, EditorTool.MovePixels,
        EditorTool.LassoSelect, EditorTool.MoveSelection,
        EditorTool.EllipseSelect, EditorTool.Zoom,
        EditorTool.MagicWand, EditorTool.Pan,
        EditorTool.PaintBucket, EditorTool.Gradient,
        EditorTool.Paintbrush, EditorTool.Eraser,
        EditorTool.Pencil, EditorTool.ColourPicker,
        EditorTool.CloneStamp, EditorTool.Recolour,
        EditorTool.Text, EditorTool.Line,
        EditorTool.Shapes
    ];

    private static readonly Size DefaultClientSize = new(64, 284);

    private readonly TableLayoutPanel _grid = new();

    // The image normally has the keyboard, and tooltips otherwise only appear in the window that has it.
    private readonly ToolTip _toolTip = new() { ShowAlways = true };
    private readonly ToolIconSet _icons = new();
    private readonly Dictionary<EditorTool, Button> _buttons = new();
    private bool _placed;

    /// <summary>Creates the floating tool palette.</summary>
    public ToolsWindow()
    {
        InitialiseForm();
        InitialiseGrid();
        CreateToolButtons();
        Controls.Add(_grid);
        SelectTool(EditorTool.Paintbrush);
    }

    private void InitialiseForm()
    {
        Text = "Tools";
        StartPosition = FormStartPosition.Manual;
        ClientSize = DefaultClientSize;
        MinimumSize = new Size(64, 200);
        ShowInTaskbar = false;
        MinimizeBox = false;
        MaximizeBox = false;
        FormBorderStyle = FormBorderStyle.SizableToolWindow;
        BackColor = Color.White;
    }

    private void InitialiseGrid()
    {
        _grid.Dock = DockStyle.Fill;
        _grid.BackColor = Color.White;
        _grid.Padding = new Padding(2);
        _grid.ColumnCount = 2;
        _grid.RowCount = (DisplayOrder.Length + 1) / 2;
        _grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 28));
        _grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 28));
        for (int row = 0; row < _grid.RowCount; row++)
        {
            _grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        }
    }

    private void CreateToolButtons()
    {
        for (int index = 0; index < DisplayOrder.Length; index++)
        {
            EditorTool tool = DisplayOrder[index];
            Button button = CreateToolButton(tool);
            WireToolButton(button, tool);
            AddToolButton(button, tool, index);
            _buttons.Add(tool, button);
        }
    }

    private Button CreateToolButton(EditorTool tool)
    {
        ToolDefinition definition = ToolCatalogue.Get(tool);
        var button = new ToolButton
        {
            Width = GetButtonWidth(tool),
            Height = 26,
            Margin = new Padding(1),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            Image = _icons.GetImage(tool),
            Text = string.Empty,
            AccessibleName = $"{definition.Name} ({definition.Shortcut})",
            Tag = tool,
            Cursor = Cursors.Hand,
            ImageAlign = ContentAlignment.MiddleCenter,
            TextAlign = ContentAlignment.MiddleCenter,
            TextImageRelation = TextImageRelation.Overlay,
            Padding = Padding.Empty
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(230, 240, 250);
        _toolTip.SetToolTip(button, $"{definition.Name} ({definition.Shortcut})\n{definition.Help}");
        return button;
    }

    private static int GetButtonWidth(EditorTool tool) =>
        tool == EditorTool.Shapes ? 54 : 26;

    private void WireToolButton(Button button, EditorTool tool)
    {
        button.Click += (_, _) =>
        {
            SelectTool(tool);
            NotifyToolSelected();
        };
    }

    private void AddToolButton(Button button, EditorTool tool, int index)
    {
        int row = index / 2;
        int column = index % 2;
        if (tool == EditorTool.Shapes)
        {
            _grid.SetColumnSpan(button, 2);
            _grid.Controls.Add(button, 0, row);
        }
        else
        {
            _grid.Controls.Add(button, column, row);
        }
    }

    private void NotifyToolSelected() => ToolSelected?.Invoke(this, EventArgs.Empty);

    public EditorTool SelectedTool { get; private set; } = EditorTool.Paintbrush;
    public event EventHandler? ToolSelected;

    /// <summary>Highlights the button for the chosen tool.</summary>
    /// <param name="tool">The tool to select.</param>
    public void SelectTool(EditorTool tool)
    {
        SelectedTool = tool;
        foreach ((EditorTool candidate, Button button) in _buttons)
        {
            bool selected = candidate == tool;
            button.BackColor = selected ? Color.FromArgb(210, 230, 250) : Color.White;
        }
    }

    /// <summary>Shows the tool palette and brings it to the front.</summary>
    public void ShowTools()
    {
        if (!_placed)
        {
            ResetPlacement();
        }

        if (!Visible)
        {
            Show();
        }

        BringToFront();
    }

    /// <summary>Restores the default size and the default position beside the main window's right edge.</summary>
    public void ResetPlacement()
    {
        ClientSize = DefaultClientSize;
        if (Owner is { } owner)
        {
            Location = new Point(
                Math.Max(0, owner.Right - Width - 20),
                owner.Top + 150);
        }

        _placed = true;
    }

    /// <summary>Hides the tools window instead of closing it when the user closes it.</summary>
    /// <param name="e">The form closing event data.</param>
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _toolTip.Dispose();
            _icons.Dispose();
        }
    }

    /// <summary>A button that only ever looks selected when its tool is.</summary>
    private sealed class ToolButton : Button
    {
        /// <summary>Ignores becoming the window's default button, which would draw a black box around it.</summary>
        /// <param name="value">Whether the button is the default one.</param>
        public override void NotifyDefault(bool value) => base.NotifyDefault(false);
    }
}
