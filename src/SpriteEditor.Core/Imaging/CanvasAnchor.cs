namespace SpriteEditor.Core.Imaging;

/// <summary>Describes where the existing image sits when the canvas size changes.</summary>
public enum CanvasAnchor
{
    /// <summary>Keeps the image at the top-left corner.</summary>
    TopLeft,
    /// <summary>Keeps the image centered along the top edge.</summary>
    Top,
    /// <summary>Keeps the image at the top-right corner.</summary>
    TopRight,
    /// <summary>Keeps the image centered along the left edge.</summary>
    Left,
    /// <summary>Keeps the image in the center.</summary>
    Center,
    /// <summary>Keeps the image centered along the right edge.</summary>
    Right,
    /// <summary>Keeps the image at the bottom-left corner.</summary>
    BottomLeft,
    /// <summary>Keeps the image centered along the bottom edge.</summary>
    Bottom,
    /// <summary>Keeps the image at the bottom-right corner.</summary>
    BottomRight
}
