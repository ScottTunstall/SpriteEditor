using SpriteEditor.Controls;
using SpriteEditor.Core.Applications;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;

namespace SpriteEditor.Documents;

/// <summary>One open image, with its tab, canvas, editing commands, and link to a palette file.</summary>
/// <param name="page">The tab that stands for the image.</param>
/// <param name="canvas">The canvas that shows the image.</param>
/// <param name="editor">The commands that edit the image.</param>
public sealed class DocumentSession(TabPage page, CanvasControl canvas, DocumentEditor editor)
{
    public TabPage Page { get; } = page;
    public CanvasControl Canvas { get; } = canvas;
    public DocumentEditor Editor { get; } = editor;
    public ImageDocument Document => Canvas.Document;

    /// <summary>How the preview shows the image.</summary>
    public PreviewState Preview { get; } = new();

    /// <summary>The name to show for the image.</summary>
    public string Name => Document.FilePath is { } path ? Path.GetFileName(path) : "Untitled";

    /// <summary>The palette file remembered for the image, whether or not it is in use.</summary>
    public SpritePalette? Palette { get; set; }

    /// <summary>The file that the palette in use came from, if any.</summary>
    public string? LoadedPalettePath { get; set; }

    /// <summary>Whether the palette in use came from the palette file remembered for the image.</summary>
    public bool IsPaletteLoaded =>
        Palette is { } palette &&
        string.Equals(palette.Path, LoadedPalettePath, StringComparison.OrdinalIgnoreCase);
}
