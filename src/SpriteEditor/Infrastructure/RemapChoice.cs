using System.Text.Json.Serialization;

namespace SpriteEditor.Infrastructure;

/// <summary>What to do about a sprite's colours when a change to its palette leaves some of them out.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<RemapChoice>))]
public enum RemapChoice
{
    Ask,
    Always,
    Never
}
