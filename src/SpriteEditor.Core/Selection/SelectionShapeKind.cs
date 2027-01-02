namespace SpriteEditor.Core.Selection;

/// <summary>Describes the shape that produced a selection.</summary>
public enum SelectionShapeKind
{
    /// <summary>The selection has no reusable shape information.</summary>
    None,
    /// <summary>The selection was made with a rectangle.</summary>
    Rectangle,
    /// <summary>The selection was made with an ellipse.</summary>
    Ellipse,
    /// <summary>The selection was made with a lasso.</summary>
    Lasso,
    /// <summary>The selection was made with a colour-based wand.</summary>
    MagicWand,
    /// <summary>The selection contains the whole image.</summary>
    All
}
