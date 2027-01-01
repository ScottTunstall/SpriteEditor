namespace SpriteEditor.Controls;

/// <summary>An owned floating palette toolbar, independent of the canvas layout.</summary>
public sealed class PaletteWindow : Form
{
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

    public void ShowPalette()
    {
        if (!Visible)
        {
            Show();
        }

        BringToFront();
    }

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
