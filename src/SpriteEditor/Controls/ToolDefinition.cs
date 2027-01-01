namespace SpriteEditor.Controls;

/// <summary>Describes the name, keyboard shortcut, and help text for a tool.</summary>
/// <param name="Tool">The tool being described.</param>
/// <param name="Name">The name shown to the user.</param>
/// <param name="Shortcut">The keyboard shortcut for the tool.</param>
/// <param name="Help">The instructions shown for the tool.</param>
public sealed record ToolDefinition(EditorTool Tool, string Name, string Shortcut, string Help);
