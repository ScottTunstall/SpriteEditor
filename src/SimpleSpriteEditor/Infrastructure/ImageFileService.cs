using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using SimpleSpriteEditor.Core.Imaging;
using SimpleSpriteEditor.Core.Palettes;
using CoreColorPalette = SimpleSpriteEditor.Core.Palettes.ColorPalette;

namespace SimpleSpriteEditor.Infrastructure;

/// <summary>Win32 GDI+ adapter for image and palette files.</summary>
public static class ImageFileService
{
    public const string OpenFilter =
        "Images|*.png;*.bmp;*.jpg;*.jpeg;*.gif;*.tif;*.tiff|All supported images|*.png;*.bmp;*.jpg;*.jpeg;*.gif;*.tif;*.tiff";

    public static PixelBuffer Load(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var image = Image.FromStream(stream, useEmbeddedColorManagement: false, validateImageData: true);
        using var bitmap = new Bitmap(image.Width, image.Height, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.CompositingMode = CompositingMode.SourceCopy;
            graphics.DrawImage(image, new Rectangle(0, 0, image.Width, image.Height));
        }

        return ToBuffer(bitmap);
    }

    public static void Save(string path, PixelBuffer buffer)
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

    public static CoreColorPalette LoadPalette(string path)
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

    public static void SavePalette(string path, CoreColorPalette palette)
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

    internal static Bitmap ToBitmap(PixelBuffer buffer)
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
                    Rgba color = buffer[x, y];
                    int offset = x * 4;
                    row[offset] = color.B;
                    row[offset + 1] = color.G;
                    row[offset + 2] = color.R;
                    row[offset + 3] = color.A;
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
