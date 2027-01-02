using System.Text.Json;

namespace SpriteEditor.Infrastructure;

/// <summary>Reads and writes small per-user settings files.</summary>
public static class SettingsFile
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    /// <summary>Gets the default location of a settings file.</summary>
    /// <param name="fileName">The name of the file.</param>
    /// <returns>The full path of the file.</returns>
    public static string GetDefaultPath(string fileName) => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SpriteEditor",
        fileName);

    /// <summary>Loads settings, or returns empty ones if the file is missing or cannot be read.</summary>
    /// <param name="path">The settings file to read.</param>
    /// <returns>The settings.</returns>
    public static T Load<T>(string path)
        where T : class, new()
    {
        if (!File.Exists(path))
        {
            return new T();
        }

        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path)) ?? new T();
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            return new T();
        }
    }

    /// <summary>Saves settings, creating the folder if needed.</summary>
    /// <param name="path">The settings file to write.</param>
    /// <param name="settings">The settings to save.</param>
    public static void Save<T>(string path, T settings)
    {
        string? directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(path, JsonSerializer.Serialize(settings, Options));
    }
}
