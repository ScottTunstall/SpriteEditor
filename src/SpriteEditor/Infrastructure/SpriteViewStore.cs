namespace SpriteEditor.Infrastructure;

/// <summary>How an image file was last shown.</summary>
/// <param name="Path">The full path of the image file.</param>
/// <param name="Zoom">The magnification of the canvas, where 1 means actual size.</param>
/// <param name="FitToWindow">Whether the image was fitted to the canvas.</param>
/// <param name="PreviewZoom">The magnification of the preview, where 1 means actual size.</param>
/// <param name="PreviewFitToWindow">Whether the image was fitted to the preview.</param>
/// <param name="ShowTransparency">Whether the preview showed transparent pixels as a checkerboard.</param>
/// <param name="Background">The colour the preview can show in place of transparent pixels, as a 32-bit ARGB value.</param>
public sealed record SpriteView(
    string Path,
    double Zoom,
    bool FitToWindow,
    double PreviewZoom,
    bool PreviewFitToWindow,
    bool ShowTransparency,
    int Background);

/// <summary>Keeps the per-user record of how each image file was last shown.</summary>
public sealed class SpriteViewStore
{
    // Plenty for anyone's sprites, while keeping the file small enough to read and write at once.
    private const int MaximumViews = 500;
    private readonly string _path;
    private readonly List<SpriteView> _views;

    /// <summary>Creates the record and loads its saved entries.</summary>
    /// <param name="path">The location of the record.</param>
    public SpriteViewStore(string path)
    {
        _path = path;

        // Someone may have edited the file by hand.
        _views = SettingsFile.Load<List<SpriteView?>>(_path).OfType<SpriteView>().Where(view => view.Path is not null).ToList();
    }

    /// <summary>Finds how an image file was last shown.</summary>
    /// <param name="path">The path of the image file.</param>
    /// <returns>The view, or null if none is remembered.</returns>
    public SpriteView? Find(string path)
    {
        string fullPath = Path.GetFullPath(path);
        return _views.Find(view => IsFor(view, fullPath));
    }

    /// <summary>Remembers how image files are shown. The ones remembered longest ago are dropped when there are too many.</summary>
    /// <param name="views">The views, which replace any earlier ones of the same files.</param>
    public void Set(IReadOnlyCollection<SpriteView> views)
    {
        ArgumentNullException.ThrowIfNull(views);
        if (views.All(_views.Contains))
        {
            return;
        }

        _views.RemoveAll(old => views.Any(view => IsFor(old, view.Path)));
        _views.InsertRange(0, views);
        if (_views.Count > MaximumViews)
        {
            _views.RemoveRange(MaximumViews, _views.Count - MaximumViews);
        }

        Save();
    }

    /// <summary>Forgets how every image file was shown.</summary>
    public void Clear()
    {
        _views.Clear();
        Save();
    }

    private static bool IsFor(SpriteView view, string path) =>
        string.Equals(view.Path, path, StringComparison.OrdinalIgnoreCase);

    private void Save() => SettingsFile.Save(_path, _views);
}
