namespace SpriteEditor.Controls;

/// <summary>How the preview shows one image. Each open image has its own, so switching tabs never changes it.</summary>
public sealed class PreviewState
{
    /// <summary>The magnification, where 1 means actual size.</summary>
    public double Zoom { get; set; } = 1;

    /// <summary>Whether the image stays fitted to the preview until the zoom is next changed.</summary>
    public bool FitActive { get; set; }

    /// <summary>How far the preview was scrolled when the image was last shown.</summary>
    public Point Scroll { get; set; }

    /// <summary>Whether transparent pixels show as a checkerboard instead of the background colour.</summary>
    public bool ShowTransparency { get; set; } = true;

    /// <summary>The solid colour to show in place of transparent pixels.</summary>
    public Color Background { get; set; } = Color.Black;
}
