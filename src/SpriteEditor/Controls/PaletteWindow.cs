namespace SpriteEditor.Controls;

/// <summary>An owned floating palette toolbar, independent of the canvas layout.</summary>
public sealed class PaletteWindow : Form
{
    /// <summary>Creates a floating window containing a palette panel.</summary>
    /// <param name="palette">The palette controls to display.</param>
    public PaletteWindow(PalettePanel palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        Text = "Palette";
        StartPosition = FormStartPosition.Manual;
        MinimumSize = new Size(190, 300);
        FormBorderStyle = FormBorderStyle.SizableToolWindow;
        ResetPlacement();
        ShowInTaskbar = false;
        MinimizeBox = false;
        MaximizeBox = false;
        palette.Dock = DockStyle.Fill;
        Controls.Add(palette);
    }

    /// <summary>Restores the default position and size.</summary>
    public void ResetPlacement()
    {
        Location = new Point(245, 110);
        ClientSize = new Size(225, 500);
    }

    /// <summary>Shows the palette window and brings it to the front.</summary>
    public void ShowPalette()
    {
        if (!Visible)
        {
            Show();
        }

        BringToFront();
    }

    /// <summary>Hides the palette window instead of closing it when the user closes it.</summary>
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
}
