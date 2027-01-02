namespace SpriteEditor.Controls;

/// <summary>Identifies a tool in the editor.</summary>
public enum EditorTool
{
    /// <summary>Selects a rectangular area.</summary>
    RectangleSelect,
    /// <summary>Selects a freeform area.</summary>
    LassoSelect,
    /// <summary>Selects an elliptical area.</summary>
    EllipseSelect,
    /// <summary>Selects pixels with similar colours.</summary>
    MagicWand,
    /// <summary>Moves pixels.</summary>
    MovePixels,
    /// <summary>Moves the selection outline.</summary>
    MoveSelection,
    /// <summary>Changes the image magnification.</summary>
    Zoom,
    /// <summary>Moves the visible image area.</summary>
    Pan,
    /// <summary>Fills an area with similar colours.</summary>
    PaintBucket,
    /// <summary>Draws a colour gradient.</summary>
    Gradient,
    /// <summary>Paints with a brush.</summary>
    Paintbrush,
    /// <summary>Erases pixels.</summary>
    Eraser,
    /// <summary>Draws a one-pixel line.</summary>
    Pencil,
    /// <summary>Picks a colour from the image.</summary>
    ColourPicker,
    /// <summary>Copies pixels from one place to another.</summary>
    CloneStamp,
    /// <summary>Replaces colours in the image.</summary>
    Recolour,
    /// <summary>Adds text to the image.</summary>
    Text,
    /// <summary>Draws a line.</summary>
    Line,
    /// <summary>Draws a rectangle or ellipse.</summary>
    Shapes
}
