namespace SpriteEditor.Core.Imaging;

/// <summary>Describes how the recolor tool chooses the color to replace.</summary>
public enum RecolorMode
{
    /// <summary>Uses the color at the clicked point.</summary>
    SamplingOnce,
    /// <summary>Uses the secondary color as the color to replace.</summary>
    SamplingSecondaryColor
}
