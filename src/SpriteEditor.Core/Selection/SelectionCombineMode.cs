namespace SpriteEditor.Core.Selection;

/// <summary>Describes how a new selection is combined with the current selection.</summary>
public enum SelectionCombineMode
{
    /// <summary>Uses the new selection and discards the current selection.</summary>
    Replace,
    /// <summary>Adds the new selection to the current selection.</summary>
    Add,
    /// <summary>Removes the new selection from the current selection.</summary>
    Subtract,
    /// <summary>Keeps only pixels that are in both selections.</summary>
    Intersect,
    /// <summary>Selects pixels that are in exactly one of the two selections.</summary>
    InvertOverlap
}
