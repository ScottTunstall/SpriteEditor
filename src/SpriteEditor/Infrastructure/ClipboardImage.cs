using System.Drawing.Imaging;
using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Infrastructure;

/// <summary>Converts images to and from the formats used on the clipboard.</summary>
public static class ClipboardImage
{
    // The standard picture format turns transparent pixels gray, so a PNG copy goes with it. Many programs use this name.
    private const string PngFormat = "PNG";

    /// <summary>Prepares an image for the clipboard.</summary>
    /// <param name="bitmap">The image to copy, which must stay open until the clipboard has its own copy.</param>
    /// <returns>The image in the formats that other programs look for.</returns>
    public static DataObject ToData(Bitmap bitmap)
    {
        ArgumentNullException.ThrowIfNull(bitmap);
        var png = new MemoryStream();
        bitmap.Save(png, ImageFormat.Png);
        var data = new DataObject();
        data.SetData(PngFormat, autoConvert: false, png);
        data.SetImage(bitmap);
        return data;
    }

    /// <summary>Reads an image from the clipboard's contents.</summary>
    /// <param name="data">The contents of the clipboard, or null when it is empty.</param>
    /// <returns>The image, or null when there is none.</returns>
    public static PixelBuffer? FromData(IDataObject? data)
    {
        object? contents = data?.GetData(PngFormat, autoConvert: false) ?? data?.GetData(DataFormats.Bitmap);
        return contents switch
        {
            Stream png => ReadPng(png),
            Image image => Read(image),
            _ => null
        };
    }

    private static PixelBuffer ReadPng(Stream png)
    {
        using Stream contents = png;
        using var bitmap = new Bitmap(contents, useIcm: false);
        return ImageFileService.ToBuffer(bitmap);
    }

    private static PixelBuffer Read(Image image)
    {
        using Image contents = image;
        using var bitmap = new Bitmap(contents);
        return ImageFileService.ToBuffer(bitmap);
    }
}
