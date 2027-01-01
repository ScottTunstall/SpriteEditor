namespace SimpleSpriteEditor.Core.Selection;

public enum SelectionShapeKind
{
    None,
    Rectangle,
    Ellipse,
    Lasso,
    MagicWand,
    All
}

public enum SelectionCombineMode
{
    Replace,
    Add,
    Subtract,
    Intersect,
    InvertOverlap
}

public enum EditorShapeKind
{
    Rectangle,
    Ellipse
}
