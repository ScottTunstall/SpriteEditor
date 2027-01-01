namespace SpriteEditor.Controls;

/// <summary>A left/right split container with a visible splitter bar and grip.</summary>
public sealed class SplitView : SplitContainer
{
    private const int BarWidth = 9;
    private const int GripDotCount = 7;
    private const int GripDotSize = 3;
    private const int GripDotSpacing = 6;

    /// <summary>Creates the split container used by the editor and preview.</summary>
    public SplitView()
    {
        SplitterWidth = BarWidth;
        TabStop = false;
        DoubleBuffered = true;
        SetStyle(ControlStyles.ResizeRedraw, true);
        SplitterMoved += (_, _) => Invalidate();
    }

    /// <summary>Draws the splitter bar and grip.</summary>
    /// <param name="e">The paint event data.</param>
    protected override void OnPaint(PaintEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (Panel2Collapsed)
        {
            return;
        }

        Rectangle bar = SplitterRectangle;
        e.Graphics.FillRectangle(SystemBrushes.Control, bar);
        e.Graphics.DrawLine(SystemPens.ControlDarkDark, bar.Left, bar.Top, bar.Left, bar.Bottom);
        e.Graphics.DrawLine(SystemPens.ControlDarkDark, bar.Right - 1, bar.Top, bar.Right - 1, bar.Bottom);
        DrawGrip(e.Graphics, bar);
    }

    private static void DrawGrip(Graphics graphics, Rectangle bar)
    {
        int left = bar.Left + (bar.Width - GripDotSize) / 2;
        int top = bar.Top + (bar.Height - GripDotCount * GripDotSpacing) / 2;
        for (int index = 0; index < GripDotCount; index++)
        {
            graphics.FillRectangle(
                SystemBrushes.ControlDarkDark,
                left,
                top + index * GripDotSpacing,
                GripDotSize,
                GripDotSize);
        }
    }
}
