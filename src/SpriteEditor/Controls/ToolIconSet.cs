namespace SpriteEditor.Controls;

/// <summary>Loads the reference tool icons embedded in the Windows application.</summary>
public sealed class ToolIconSet : IDisposable
{
    private const string ResourcePrefix = "SpriteEditor.Tools.";
    private readonly Dictionary<EditorTool, Bitmap> _images = new();

    /// <summary>Loads all embedded tool icons.</summary>
    public ToolIconSet()
    {
        foreach (EditorTool tool in Enum.GetValues<EditorTool>())
        {
            string resourceName = $"{ResourcePrefix}{tool}.png";
            Stream? stream = typeof(ToolIconSet).Assembly.GetManifestResourceStream(resourceName);
            if (stream is null)
            {
                throw new InvalidOperationException($"The embedded tool icon '{resourceName}' was not found.");
            }

            using (stream)
            using (var source = new Bitmap(stream))
            {
                // Clone so the bitmap does not depend on the resource stream remaining open.
                _images.Add(tool, new Bitmap(source));
            }
        }
    }

    /// <summary>Gets the image for a tool.</summary>
    /// <param name="tool">The tool whose image is needed.</param>
    /// <returns>The tool image.</returns>
    public Bitmap GetImage(EditorTool tool) => _images[tool];

    /// <summary>Releases all loaded images.</summary>
    public void Dispose()
    {
        foreach (Bitmap image in _images.Values)
        {
            image.Dispose();
        }

        _images.Clear();
    }
}
