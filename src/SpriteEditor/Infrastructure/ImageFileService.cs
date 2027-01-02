using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;
using CoreColourPalette = SpriteEditor.Core.Palettes.ColourPalette;

namespace SpriteEditor.Infrastructure;

/// <summary>Win32 GDI+ adapter for image and palette files.</summary>
public static class ImageFileService
{
    public const string OpenFilter =
        "Images|*.png;*.bmp;*.jpg;*.jpeg;*.gif;*.tif;*.tiff|All supported images|*.png;*.bmp;*.jpg;*.jpeg;*.gif;*.tif;*.tiff";

    /// <summary>The most colours an image may use. Sprites need few; true-colour pictures belong in a paint program.</summary>
    public const int MaximumColours = 256;

    /// <summary>Loads an image file into a pixel buffer.</summary>
    /// <param name="path">The image file to open.</param>
    /// <returns>The pixels read from the file.</returns>
    /// <exception cref="InvalidDataException">The image uses more than <see cref="MaximumColours"/> colours.</exception>
    public static PixelBuffer Load(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);

        // Read the pixels directly. Drawing the image premultiplies alpha, which zeroes the RGB of fully
        // transparent pixels and rounds the RGB of partly transparent ones.
        using var bitmap = new Bitmap(stream, useIcm: false);
        PixelBuffer pixels = ToBuffer(bitmap);
        if (pixels.DistinctColours().Skip(MaximumColours).Any())
        {
            throw new InvalidDataException(
                $"{Path.GetFileName(path)} uses more than {MaximumColours} colours, which is the most SpriteEditor can open. " +
                "Use a paint program for photos and other true-colour pictures.");
        }

        return pixels;
    }

    /// <summary>Saves a pixel buffer as an image file.</summary>
    /// <param name="path">The destination file.</param>
    /// <param name="buffer">The pixels to save.</param>
    public static void Save(string path, IReadOnlyPixelBuffer buffer)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        string extension = Path.GetExtension(path).ToLowerInvariant();
        if (extension is not (".png" or ".bmp" or ".jpg" or ".jpeg"))
        {
            throw new NotSupportedException($"Saving '{extension}' is not supported. Choose PNG, BMP, or JPEG.");
        }

        using var bitmap = ToBitmap(buffer);
        if (extension is ".jpg" or ".jpeg")
        {
            using var flattened = new Bitmap(buffer.Width, buffer.Height, PixelFormat.Format24bppRgb);
            using (var graphics = Graphics.FromImage(flattened))
            {
                graphics.Clear(Color.White);
                graphics.DrawImage(bitmap, new Rectangle(0, 0, buffer.Width, buffer.Height));
            }

            flattened.Save(path, ImageFormat.Jpeg);
            return;
        }

        bitmap.Save(path, extension == ".png" ? ImageFormat.Png : ImageFormat.Bmp);
    }

    /// <summary>Loads a palette from a palette file or an image.</summary>
    /// <param name="path">The palette or image file to open.</param>
    /// <returns>The palette read from the file.</returns>
    public static CoreColourPalette LoadPalette(string path)
    {
        string extension = Path.GetExtension(path).ToLowerInvariant();
        return extension switch
        {
            ".gpl" => PaletteReader.ReadGpl(File.ReadAllText(path)),
            ".pal" => PaletteReader.ReadPal(File.ReadAllText(path)),
            ".col" => PaletteReader.ReadCol(File.ReadAllBytes(path)),
            _ => PaletteReader.FromPixels(Load(path))
        };
    }

    /// <summary>Saves a palette to a supported palette file.</summary>
    /// <param name="path">The destination palette file.</param>
    /// <param name="palette">The palette to save.</param>
    public static void SavePalette(string path, CoreColourPalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        string extension = Path.GetExtension(path).ToLowerInvariant();
        string content = extension switch
        {
            ".gpl" => PaletteWriter.WriteGpl(palette),
            ".pal" => PaletteWriter.WritePal(palette),
            _ => throw new NotSupportedException("Choose a .gpl or .pal palette file.")
        };
        File.WriteAllText(path, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    internal static PixelBuffer ToBuffer(Bitmap bitmap)
    {
        var result = new PixelBuffer(bitmap.Width, bitmap.Height);
        BitmapData data = bitmap.LockBits(
            new Rectangle(0, 0, bitmap.Width, bitmap.Height),
            ImageLockMode.ReadOnly,
            PixelFormat.Format32bppArgb);
        try
        {
            int stride = Math.Abs(data.Stride);
            var row = new byte[stride];
            for (int y = 0; y < bitmap.Height; y++)
            {
                Marshal.Copy(data.Scan0 + y * data.Stride, row, 0, row.Length);
                for (int x = 0; x < bitmap.Width; x++)
                {
                    int offset = x * 4;
                    result[x, y] = new Rgba(row[offset + 2], row[offset + 1], row[offset], row[offset + 3]);
                }
            }
        }
        finally
        {
            bitmap.UnlockBits(data);
        }

        return result;
    }

    internal static Bitmap ToBitmap(IReadOnlyPixelBuffer buffer)
    {
        var bitmap = new Bitmap(buffer.Width, buffer.Height, PixelFormat.Format32bppArgb);
        BitmapData data = bitmap.LockBits(
            new Rectangle(0, 0, buffer.Width, buffer.Height),
            ImageLockMode.WriteOnly,
            PixelFormat.Format32bppArgb);
        try
        {
            int stride = Math.Abs(data.Stride);
            var row = new byte[stride];
            for (int y = 0; y < buffer.Height; y++)
            {
                Array.Clear(row);
                for (int x = 0; x < buffer.Width; x++)
                {
                    Rgba colour = buffer[x, y];
                    int offset = x * 4;
                    row[offset] = colour.B;
                    row[offset + 1] = colour.G;
                    row[offset + 2] = colour.R;
                    row[offset + 3] = colour.A;
                }

                Marshal.Copy(row, 0, data.Scan0 + y * data.Stride, row.Length);
            }
        }
        finally
        {
            bitmap.UnlockBits(data);
        }

        return bitmap;
    }
}
