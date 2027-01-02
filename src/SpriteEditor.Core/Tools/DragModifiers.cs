namespace SpriteEditor.Core.Tools;

/// <summary>Choices made with the keyboard while dragging.</summary>
[Flags]
public enum DragModifiers
{
    /// <summary>The drag works normally.</summary>
    None = 0,
    /// <summary>Keeps shapes in proportion and lines at regular angles.</summary>
    Constrain = 1,
    /// <summary>Leaves a copy of moved pixels where they were.</summary>
    Copy = 2
}
