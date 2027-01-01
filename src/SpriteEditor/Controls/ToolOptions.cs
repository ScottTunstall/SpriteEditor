using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Controls;

/// <summary>Holds the settings for the active editing tool.</summary>
public sealed class ToolOptions
{
    /// <summary>The width and height of the brush.</summary>
    public int BrushSize { get; set; } = 1;
    /// <summary>How closely colors must match when using a color-based tool.</summary>
    public int Tolerance { get; set; }
    /// <summary>The shape drawn by the shape tool.</summary>
    public EditorShapeKind Shape { get; set; } = EditorShapeKind.Rectangle;
    /// <summary>true to fill shapes; false to draw only their outlines.</summary>
    public bool Filled { get; set; } = true;
    /// <summary>true to limit color-based selections to connected pixels.</summary>
    public bool Contiguous { get; set; } = true;
    /// <summary>The method used to choose the color to replace.</summary>
    public RecolorMode RecolorSampling { get; set; }
}
