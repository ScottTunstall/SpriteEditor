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
    /// <summary>The name of the font used by the text tool.</summary>
    public string FontFamily { get; set; } = "Segoe UI";
    /// <summary>The height of typed letters in image pixels.</summary>
    public int FontSize { get; set; } = 16;
    /// <summary>The bold, italic, underline, and strikeout choices for text.</summary>
    public FontStyle TextStyle { get; set; }
    /// <summary>Where each line of text sits relative to the clicked point.</summary>
    public HorizontalAlignment TextAlignment { get; set; }
}
