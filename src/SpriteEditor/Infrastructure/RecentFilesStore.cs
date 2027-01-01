using System.Text.Json;

namespace SpriteEditor.Infrastructure;

/// <summary>Per-user recent path list, capped at ten entries.</summary>
public sealed class RecentFilesStore
{
    private const int MaximumFiles = 10;
    private readonly string _path;
    private readonly List<string> _files;

    public RecentFilesStore(string? path = null, string? fileName = null)
    {
        _path = path ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SpriteEditor",
            fileName ?? "recent-files.json");
        _files = Load();
    }

    public IReadOnlyList<string> Files => _files.AsReadOnly();

    public void Add(string path)
    {
        string fullPath = Path.GetFullPath(path);
        _files.RemoveAll(file => string.Equals(file, fullPath, StringComparison.OrdinalIgnoreCase));
        _files.Insert(0, fullPath);
        if (_files.Count > MaximumFiles)
        {
            _files.RemoveRange(MaximumFiles, _files.Count - MaximumFiles);
        }

        Save();
    }

    public void Clear()
    {
        _files.Clear();
        Save();
    }

    private List<string> Load()
    {
        if (!File.Exists(_path))
        {
            return new List<string>();
        }

        try
        {
            return JsonSerializer.Deserialize<List<string>>(File.ReadAllText(_path)) ?? new List<string>();
        }
        catch (JsonException)
        {
            return new List<string>();
        }
        catch (IOException)
        {
            return new List<string>();
        }
        catch (UnauthorizedAccessException)
        {
            return new List<string>();
        }
    }

    private void Save()
    {
        string? directory = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(_path, JsonSerializer.Serialize(_files, new JsonSerializerOptions { WriteIndented = true }));
    }
}
