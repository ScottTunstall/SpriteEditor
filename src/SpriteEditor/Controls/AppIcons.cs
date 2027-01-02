using System.Drawing.Drawing2D;

namespace SpriteEditor.Controls;

/// <summary>Original, paint.net-inspired toolbar and document icons drawn without external assets.</summary>
public static class AppIcons
{
    public const string Document = "document";
    public const string DirtyDocument = "dirty-document";
    public const string NewImage = "new-image";
    public const string OpenImage = "open-image";
    public const string SaveImage = "save-image";
    public const string SaveAll = "save-all";
    public const string Undo = "undo";
    public const string Redo = "redo";
    public const string Cut = "cut";
    public const string Copy = "copy";
    public const string Paste = "paste";

    /// <summary>Adds the application's icons to an image list.</summary>
    /// <param name="images">The image list that will contain the icons.</param>
    public static void AddTo(ImageList images)
    {
        // Once its handle exists, the list copies each image, so the originals can be disposed straight away.
        // Without a handle it would hold on to them and never dispose them.
        _ = images.Handle;
        Add(images, Document, CreateDocument(false));
        Add(images, DirtyDocument, CreateDocument(true));
        Add(images, NewImage, CreateNewImage());
        Add(images, OpenImage, CreateOpenImage());
        Add(images, SaveImage, CreateSaveImage(false));
        Add(images, SaveAll, CreateSaveImage(true));
        Add(images, Undo, CreateArrow(false));
        Add(images, Redo, CreateArrow(true));
        Add(images, Cut, CreateCut());
        Add(images, Copy, CreateCopy());
        Add(images, Paste, CreatePaste());
    }

    private static void Add(ImageList images, string key, Bitmap bitmap)
    {
        using (bitmap)
        {
            images.Images.Add(key, bitmap);
        }
    }

    private static Bitmap CreateDocument(bool dirty)
    {
        Bitmap bitmap = NewBitmap();
        using Graphics graphics = Graphics.FromImage(bitmap);
        DrawPage(graphics, new Rectangle(3, 1, 10, 14));
        if (dirty)
        {
            using var pen = new Pen(Color.FromArgb(220, 80, 40), 2);
            pen.StartCap = LineCap.Round;
            pen.EndCap = LineCap.Round;
            graphics.DrawLine(pen, 10, 9, 14, 13);
            graphics.DrawLine(pen, 14, 9, 10, 13);
            graphics.DrawLine(pen, 12, 8, 12, 14);
        }

        return bitmap;
    }

    private static Bitmap CreateNewImage()
    {
        Bitmap bitmap = NewBitmap();
        using Graphics graphics = Graphics.FromImage(bitmap);
        DrawPage(graphics, new Rectangle(1, 1, 10, 14));
        using var pen = new Pen(Color.FromArgb(40, 145, 75), 2);
        pen.StartCap = LineCap.Round;
        graphics.DrawLine(pen, 11, 8, 11, 15);
        graphics.DrawLine(pen, 7.5f, 11.5f, 14.5f, 11.5f);
        return bitmap;
    }

    private static Bitmap CreateOpenImage()
    {
        Bitmap bitmap = NewBitmap();
        using Graphics graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var brush = new SolidBrush(Color.FromArgb(245, 190, 65));
        using var pen = new Pen(Color.FromArgb(150, 105, 25));
        PointF[] folder =
        [
            new(1, 5), new(6, 5), new(8, 3), new(14, 3), new(15, 13), new(1, 13)
        ];
        graphics.FillPolygon(brush, folder);
        graphics.DrawPolygon(pen, folder);
        graphics.DrawLine(Pens.White, 3, 7, 13, 7);
        return bitmap;
    }

    private static Bitmap CreateSaveImage(bool multiple)
    {
        Bitmap bitmap = NewBitmap();
        using Graphics graphics = Graphics.FromImage(bitmap);
        if (multiple)
        {
            DrawFloppy(graphics, new Rectangle(1, 1, 10, 12));
            DrawFloppy(graphics, new Rectangle(5, 4, 10, 12));
        }
        else
        {
            DrawFloppy(graphics, new Rectangle(2, 1, 12, 14));
        }

        return bitmap;
    }

    private static void DrawFloppy(Graphics graphics, Rectangle bounds)
    {
        using var brush = new SolidBrush(Color.FromArgb(65, 105, 145));
        using var pen = new Pen(Color.FromArgb(35, 55, 85));
        graphics.FillRectangle(brush, bounds);
        graphics.DrawRectangle(pen, bounds);
        Rectangle label = new(bounds.X + 3, bounds.Y + 2, bounds.Width - 6, 4);
        graphics.FillRectangle(Brushes.White, label);
        Rectangle shutter = new(bounds.X + 4, bounds.Bottom - 5, bounds.Width - 8, 4);
        graphics.FillRectangle(SystemBrushes.ControlLight, shutter);
        graphics.DrawRectangle(Pens.Gray, shutter);
    }

    private static Bitmap CreateArrow(bool reverse)
    {
        Bitmap bitmap = NewBitmap();
        using Graphics graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(Color.FromArgb(45, 95, 155), 2);
        pen.EndCap = LineCap.Round;
        Rectangle arc = new(2, 2, 12, 12);
        graphics.DrawArc(pen, arc, reverse ? 200 : 20, 220);
        PointF[] arrow = reverse
            ? [new PointF(2, 3), new PointF(7, 2), new PointF(4, 7)]
            : [new PointF(14, 13), new PointF(9, 14), new PointF(12, 9)];
        using var brush = new SolidBrush(Color.FromArgb(45, 95, 155));
        graphics.FillPolygon(brush, arrow);
        return bitmap;
    }

    private static Bitmap CreateCut()
    {
        Bitmap bitmap = NewBitmap();
        using Graphics graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(Color.FromArgb(80, 80, 85), 1.5f);
        graphics.DrawLine(pen, 5, 5, 13, 14);
        graphics.DrawLine(pen, 11, 5, 3, 14);
        using var brush = new SolidBrush(Color.FromArgb(80, 80, 85));
        graphics.FillEllipse(brush, 1, 1, 5, 5);
        graphics.FillEllipse(brush, 10, 1, 5, 5);
        return bitmap;
    }

    private static Bitmap CreateCopy()
    {
        Bitmap bitmap = NewBitmap();
        using Graphics graphics = Graphics.FromImage(bitmap);
        DrawPage(graphics, new Rectangle(1, 1, 9, 12));
        DrawPage(graphics, new Rectangle(6, 4, 9, 12));
        return bitmap;
    }

    private static Bitmap CreatePaste()
    {
        Bitmap bitmap = NewBitmap();
        using Graphics graphics = Graphics.FromImage(bitmap);
        using var brush = new SolidBrush(Color.FromArgb(190, 145, 75));
        using var pen = new Pen(Color.FromArgb(105, 75, 35));
        Rectangle board = new(3, 2, 10, 13);
        graphics.FillRectangle(brush, board);
        graphics.DrawRectangle(pen, board);
        graphics.FillRectangle(SystemBrushes.ControlLight, new Rectangle(5, 4, 6, 9));
        graphics.FillRectangle(Brushes.Gray, new Rectangle(6, 1, 4, 3));
        return bitmap;
    }

    private static void DrawPage(Graphics graphics, Rectangle bounds)
    {
        using var brush = new SolidBrush(Color.White);
        using var pen = new Pen(Color.FromArgb(70, 105, 145));
        graphics.FillRectangle(brush, bounds);
        graphics.DrawRectangle(pen, bounds);
        graphics.DrawLine(Pens.LightGray, bounds.X + 2, bounds.Y + 5, bounds.Right - 2, bounds.Y + 5);
        graphics.DrawLine(Pens.LightGray, bounds.X + 2, bounds.Y + 8, bounds.Right - 2, bounds.Y + 8);
        graphics.DrawLine(Pens.LightGray, bounds.X + 2, bounds.Y + 11, bounds.Right - 3, bounds.Y + 11);
    }

    private static Bitmap NewBitmap()
    {
        var bitmap = new Bitmap(16, 16);
        using Graphics graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.Transparent);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        return bitmap;
    }
}
