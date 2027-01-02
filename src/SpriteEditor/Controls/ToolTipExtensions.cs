namespace SpriteEditor.Controls;

/// <summary>Helps to explain controls to the user.</summary>
public static class ToolTipExtensions
{
    /// <summary>Explains a control, both when the mouse is over it and to screen readers.</summary>
    /// <param name="toolTip">The tooltip to show the text with.</param>
    /// <param name="control">The control to explain.</param>
    /// <param name="text">What the control does.</param>
    public static void Describe(this ToolTip toolTip, Control control, string text)
    {
        ArgumentNullException.ThrowIfNull(toolTip);
        ArgumentNullException.ThrowIfNull(control);
        toolTip.SetToolTip(control, text);
        control.AccessibleDescription = text;
    }

    /// <summary>Explains a control on a toolbar, and its label. A toolbar shows no tooltips of its own for controls.</summary>
    /// <param name="toolTip">The tooltip to show the text with.</param>
    /// <param name="host">The toolbar item that holds the control.</param>
    /// <param name="text">What the control does.</param>
    /// <param name="label">The label beside the control, if it has one.</param>
    public static void Describe(
        this ToolTip toolTip,
        ToolStripControlHost host,
        string text,
        ToolStripLabel? label = null)
    {
        ArgumentNullException.ThrowIfNull(toolTip);
        ArgumentNullException.ThrowIfNull(host);
        host.Control.AccessibleDescription = text;
        AttachOnEnter(toolTip, host.Control, text);
        if (label is not null)
        {
            label.ToolTipText = text;
        }
    }

    // A hidden control sits in the toolbar's overflow popup. A tooltip set then would belong to that popup, and never
    // appear in the window, so wait until the mouse reaches the control.
    private static void AttachOnEnter(ToolTip toolTip, Control control, string text)
    {
        if (control is ComboBox { DropDownStyle: ComboBoxStyle.DropDown } box)
        {
            ShowOnEnter(toolTip, box, text);
            return;
        }

        // The arrows and typing area of a number box are controls of their own.
        foreach (Control part in control.Controls.Cast<Control>().Prepend(control))
        {
            part.MouseEnter += (_, _) => toolTip.SetToolTip(part, text);
        }
    }

    // Windows makes the part of the list that can be typed in, and ordinary tooltips do not notice the mouse there.
    private static void ShowOnEnter(ToolTip toolTip, ComboBox box, string text)
    {
        box.MouseEnter += (_, _) => toolTip.Show(text, box, 0, box.Height + 2, toolTip.AutoPopDelay);
        box.MouseLeave += (_, _) => toolTip.Hide(box);
        box.DropDown += (_, _) => toolTip.Hide(box);
    }
}
