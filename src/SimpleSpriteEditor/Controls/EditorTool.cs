using SimpleSpriteEditor.Core.Imaging;
using SimpleSpriteEditor.Core.Selection;

namespace SimpleSpriteEditor.Controls;

public enum EditorTool
{
    RectangleSelect,
    LassoSelect,
    EllipseSelect,
    MagicWand,
    MovePixels,
    MoveSelection,
    Zoom,
    Pan,
    PaintBucket,
    Gradient,
    Paintbrush,
    Eraser,
    Pencil,
    ColorPicker,
    CloneStamp,
    Recolor,
    Text,
    Line,
    Shapes
}

public sealed record ToolDefinition(EditorTool Tool, string Name, string Shortcut, string Help);

public static class ToolCatalog
{
    private static IReadOnlyList<ToolDefinition> All { get; } = Array.AsReadOnly<ToolDefinition>([

        new ToolDefinition(EditorTool.RectangleSelect, "Rectangle Select", "S", "Drag a rectangle. Shift constrains a square; Ctrl/Alt modify the selection."),
        new ToolDefinition(EditorTool.LassoSelect, "Lasso Select", "S twice", "Drag a freeform selection; it closes back to the start."),
        new ToolDefinition(EditorTool.EllipseSelect, "Ellipse Select", "S three times", "Drag an ellipse. Shift constrains a circle."),
        new ToolDefinition(EditorTool.MagicWand, "Magic Wand", "S four times", "Click a connected color region. Shift selects all matching colors."),
        new ToolDefinition(EditorTool.MovePixels, "Move Pixels", "M", "Drag to move pixels; Ctrl copies. Arrow keys nudge by one pixel."),
        new ToolDefinition(EditorTool.MoveSelection, "Move Selection", "M twice", "Drag to move only the selection outline."),
        new ToolDefinition(EditorTool.Zoom, "Zoom", "Z", "Left-click zooms in, right-click zooms out, or drag a rectangle."),
        new ToolDefinition(EditorTool.Pan, "Pan", "H", "Drag to pan. Hold Space with any tool to pan temporarily."),
        new ToolDefinition(EditorTool.PaintBucket, "Paint Bucket", "F", "Click to fill a similar connected color. Shift fills globally."),
        new ToolDefinition(EditorTool.Gradient, "Gradient", "G", "Drag from the primary to the secondary color."),
        new ToolDefinition(EditorTool.Paintbrush, "Paintbrush", "B", "Drag to paint with a hard brush. Left/right choose primary/secondary."),
        new ToolDefinition(EditorTool.Eraser, "Eraser", "E", "Drag to erase to transparency."),
        new ToolDefinition(EditorTool.Pencil, "Pencil", "P", "Draw an exact one-pixel line."),
        new ToolDefinition(EditorTool.ColorPicker, "Color Picker", "K", "Left-click samples primary; right-click samples secondary."),
        new ToolDefinition(EditorTool.CloneStamp, "Clone Stamp", "L", "Ctrl+click a source, then drag to clone pixels."),
        new ToolDefinition(EditorTool.Recolor, "Recolor", "R", "Drag to replace a clicked color. Choose sampling mode and tolerance in the tool bar."),
        new ToolDefinition(EditorTool.Text, "Text", "T", "Click to enter text; it is rasterized as hard-edged pixels when finished."),
        new ToolDefinition(EditorTool.Line, "Line / Curve", "O", "Drag a line. Shift constrains it to 15-degree angles."),
        new ToolDefinition(EditorTool.Shapes, "Shapes", "O twice", "Drag a rectangle or ellipse. Choose filled/outline in the tool bar.")
    ]);

    public static ToolDefinition Get(EditorTool tool) =>
        All.Single(definition => definition.Tool == tool);

    public static IEnumerable<ToolDefinition> WithShortcut(char shortcut) =>
        All.Where(definition => definition.Shortcut.StartsWith(
            shortcut.ToString(),
            StringComparison.OrdinalIgnoreCase));
}

public sealed class ToolOptions
{
    public int BrushSize { get; set; } = 1;
    public int Tolerance { get; set; }
    public EditorShapeKind Shape { get; set; } = EditorShapeKind.Rectangle;
    public bool Filled { get; set; } = true;
    public bool Contiguous { get; set; } = true;
    public RecolorMode RecolorSampling { get; set; }
}
