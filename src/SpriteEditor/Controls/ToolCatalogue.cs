namespace SpriteEditor.Controls;

/// <summary>Provides display information for the available tools.</summary>
public static class ToolCatalogue
{
    private static IReadOnlyList<ToolDefinition> All { get; } = Array.AsReadOnly<ToolDefinition>([

        new ToolDefinition(EditorTool.RectangleSelect, "Rectangle Select", "S", "Drag a rectangle. Shift constrains a square; Ctrl/Alt modify the selection."),
        new ToolDefinition(EditorTool.LassoSelect, "Lasso Select", "S twice", "Drag a freeform selection; it closes back to the start."),
        new ToolDefinition(EditorTool.EllipseSelect, "Ellipse Select", "S three times", "Drag an ellipse. Shift constrains a circle."),
        new ToolDefinition(EditorTool.MagicWand, "Magic Wand", "S four times", "Click a connected colour region. Shift selects all matching colours."),
        new ToolDefinition(EditorTool.MovePixels, "Move Pixels", "M", "Drag to move pixels; Ctrl copies. Arrow keys nudge by one pixel."),
        new ToolDefinition(EditorTool.MoveSelection, "Move Selection", "M twice", "Drag to move only the selection outline."),
        new ToolDefinition(EditorTool.Zoom, "Zoom", "Z", "Left-click zooms in, right-click zooms out, or drag a rectangle."),
        new ToolDefinition(EditorTool.Pan, "Pan", "H", "Drag to pan. Hold Space with any tool to pan temporarily."),
        new ToolDefinition(EditorTool.PaintBucket, "Paint Bucket", "F", "Click to fill a similar connected colour. Shift fills globally."),
        new ToolDefinition(EditorTool.Gradient, "Gradient", "G", "Drag from the primary to the secondary colour. Mixes dots of palette colours."),
        new ToolDefinition(EditorTool.Paintbrush, "Paintbrush", "B", "Drag to paint with a hard brush. Left/right choose primary/secondary."),
        new ToolDefinition(EditorTool.Eraser, "Eraser", "E", "Drag to erase to transparency."),
        new ToolDefinition(EditorTool.Pencil, "Pencil", "P", "Draw an exact one-pixel line."),
        new ToolDefinition(EditorTool.ColourPicker, "Colour Picker", "K", "Left-click samples primary; right-click samples secondary. Uses the closest palette colour."),
        new ToolDefinition(EditorTool.CloneStamp, "Clone Stamp", "L", "Ctrl+click a source, then drag to clone pixels."),
        new ToolDefinition(EditorTool.Recolour, "Recolour", "R", "Left-click a colour to replace it everywhere with your primary colour, or right-click for your secondary colour."),
        new ToolDefinition(EditorTool.Text, "Text", "T", "Click and type. Drag the handle to move; Esc or Finish applies the text."),
        new ToolDefinition(EditorTool.Line, "Line / Curve", "O", "Drag a line. Shift constrains it to 15-degree angles."),
        new ToolDefinition(EditorTool.Shapes, "Shapes", "O twice", "Drag a rectangle or ellipse. Choose filled or outline, and the outline's brush size, in the tool bar.")
    ]);

    /// <summary>Finds the display information for a tool.</summary>
    /// <param name="tool">The tool to find.</param>
    /// <returns>The tool's name, shortcut, and help text.</returns>
    public static ToolDefinition Get(EditorTool tool) =>
        All.Single(definition => definition.Tool == tool);

    /// <summary>Finds tools whose shortcuts begin with a character.</summary>
    /// <param name="shortcut">The first character of the shortcut.</param>
    /// <returns>The matching tool definitions.</returns>
    public static IEnumerable<ToolDefinition> WithShortcut(char shortcut) =>
        All.Where(definition => definition.Shortcut.StartsWith(
            shortcut.ToString(),
            StringComparison.OrdinalIgnoreCase));
}
