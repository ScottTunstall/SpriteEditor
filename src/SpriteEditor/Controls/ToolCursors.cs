using System.ComponentModel;
using System.Runtime.InteropServices;

namespace SpriteEditor.Controls;

/// <summary>What the user is doing with a tool, for tools whose cursor changes to match.</summary>
public enum ToolCursorState
{
    Normal,
    Pressed,
    PressedRight,
    Control,
    Alt
}

/// <summary>Loads the embedded paint.net tool cursors, so the pointer shows which tool is active.</summary>
public static class ToolCursors
{
    private const string ResourcePrefix = "SpriteEditor.Cursors.";

    // The last row and column of each image are not part of the cursor: a red pixel in each marks the hot spot.
    private const int CursorSize = 32;
    private static readonly int MarkerColour = Color.Red.ToArgb();

    private static readonly Dictionary<(EditorTool Tool, ToolCursorState State), string> Images = new()
    {
        [(EditorTool.RectangleSelect, ToolCursorState.Normal)] = "RectangleSelectTool",
        [(EditorTool.RectangleSelect, ToolCursorState.Pressed)] = "RectangleSelectToolMouseDown",
        [(EditorTool.RectangleSelect, ToolCursorState.Control)] = "RectangleSelectToolPlus",
        [(EditorTool.RectangleSelect, ToolCursorState.Alt)] = "RectangleSelectToolMinus",
        [(EditorTool.LassoSelect, ToolCursorState.Normal)] = "LassoSelectTool",
        [(EditorTool.LassoSelect, ToolCursorState.Pressed)] = "LassoSelectToolMouseDown",
        [(EditorTool.LassoSelect, ToolCursorState.Control)] = "LassoSelectToolPlus",
        [(EditorTool.LassoSelect, ToolCursorState.Alt)] = "LassoSelectToolMinus",
        [(EditorTool.EllipseSelect, ToolCursorState.Normal)] = "EllipseSelectTool",
        [(EditorTool.EllipseSelect, ToolCursorState.Pressed)] = "EllipseSelectToolMouseDown",
        [(EditorTool.EllipseSelect, ToolCursorState.Control)] = "EllipseSelectToolPlus",
        [(EditorTool.EllipseSelect, ToolCursorState.Alt)] = "EllipseSelectToolMinus",
        [(EditorTool.MagicWand, ToolCursorState.Normal)] = "MagicWandTool",
        [(EditorTool.MagicWand, ToolCursorState.Control)] = "MagicWandToolPlus",
        [(EditorTool.MagicWand, ToolCursorState.Alt)] = "MagicWandToolMinus",
        [(EditorTool.Zoom, ToolCursorState.Normal)] = "ZoomTool",
        [(EditorTool.Zoom, ToolCursorState.Pressed)] = "ZoomToolPlus",
        [(EditorTool.Zoom, ToolCursorState.PressedRight)] = "ZoomToolMinus",
        [(EditorTool.Pan, ToolCursorState.Normal)] = "HandOpen",
        [(EditorTool.Pan, ToolCursorState.Pressed)] = "HandClosed",
        [(EditorTool.PaintBucket, ToolCursorState.Normal)] = "PaintBucketTool",
        [(EditorTool.Gradient, ToolCursorState.Normal)] = "GradientTool",
        [(EditorTool.Gradient, ToolCursorState.Pressed)] = "GradientToolMouseDown",
        [(EditorTool.Paintbrush, ToolCursorState.Normal)] = "PaintBrushTool",
        [(EditorTool.Eraser, ToolCursorState.Normal)] = "EraserTool",
        [(EditorTool.Pencil, ToolCursorState.Normal)] = "PencilTool",
        [(EditorTool.ColourPicker, ToolCursorState.Normal)] = "ColourPickerTool",
        [(EditorTool.CloneStamp, ToolCursorState.Normal)] = "CloneStampTool",
        [(EditorTool.CloneStamp, ToolCursorState.Control)] = "CloneStampToolSetSource",
        [(EditorTool.Recolour, ToolCursorState.Normal)] = "RecolourTool",
        [(EditorTool.Text, ToolCursorState.Normal)] = "TextTool",
        [(EditorTool.Line, ToolCursorState.Normal)] = "ShapesTool",
        [(EditorTool.Line, ToolCursorState.Pressed)] = "ShapesToolMouseDown",
        [(EditorTool.Shapes, ToolCursorState.Normal)] = "ShapesTool",
        [(EditorTool.Shapes, ToolCursorState.Pressed)] = "ShapesToolMouseDown"
    };

    // The cursors are shared by every canvas and live as long as the application.
    private static readonly Dictionary<string, Cursor> Loaded = new();

    /// <summary>Returns the tool's cursor for a state, or its normal cursor if it has none for that state.</summary>
    public static Cursor Get(EditorTool tool, ToolCursorState state = ToolCursorState.Normal)
    {
        if (Images.TryGetValue((tool, state), out string? name))
        {
            return Load(name);
        }

        return state switch
        {
            ToolCursorState.Normal => Cursors.SizeAll, // The move tools have no image of their own.
            ToolCursorState.PressedRight => Get(tool, ToolCursorState.Pressed),
            _ => Get(tool)
        };
    }

    private static Cursor Load(string name)
    {
        if (!Loaded.TryGetValue(name, out Cursor? cursor))
        {
            cursor = Create(name);
            Loaded.Add(name, cursor);
        }

        return cursor;
    }

    private static Cursor Create(string name)
    {
        string resourceName = $"{ResourcePrefix}{name}.png";
        using Stream stream = typeof(ToolCursors).Assembly.GetManifestResourceStream(resourceName) ??
            throw new InvalidOperationException($"The embedded cursor '{resourceName}' was not found.");
        using var source = new Bitmap(stream);
        using Bitmap image = source.Clone(
            new Rectangle(0, 0, CursorSize, CursorSize),
            System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        return ToCursor(image, FindHotSpot(source));
    }

    private static Point FindHotSpot(Bitmap source)
    {
        IEnumerable<int> positions = Enumerable.Range(0, CursorSize);
        return new Point(
            positions.First(x => source.GetPixel(x, CursorSize).ToArgb() == MarkerColour),
            positions.First(y => source.GetPixel(CursorSize, y).ToArgb() == MarkerColour));
    }

    // Windows Forms can only load monochrome cursors, so create the colour cursor through Windows.
    private static Cursor ToCursor(Bitmap image, Point hotSpot)
    {
        IntPtr icon = image.GetHicon();
        try
        {
            ThrowIfFailed(GetIconInfo(icon, out IconInfo info));
            try
            {
                info.IsIcon = false;
                info.HotSpotX = hotSpot.X;
                info.HotSpotY = hotSpot.Y;
                IntPtr handle = CreateIconIndirect(ref info);
                ThrowIfFailed(handle != IntPtr.Zero);
                return new Cursor(handle);
            }
            finally
            {
                DeleteObject(info.Mask);
                DeleteObject(info.Color);
            }
        }
        finally
        {
            DestroyIcon(icon);
        }
    }

    private static void ThrowIfFailed(bool succeeded)
    {
        if (!succeeded)
        {
            throw new Win32Exception();
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IconInfo
    {
        [MarshalAs(UnmanagedType.Bool)]
        public bool IsIcon;
        public int HotSpotX;
        public int HotSpotY;
        public IntPtr Mask;
        public IntPtr Color;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetIconInfo(IntPtr icon, out IconInfo info);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr CreateIconIndirect(ref IconInfo info);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr icon);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(IntPtr handle);
}
