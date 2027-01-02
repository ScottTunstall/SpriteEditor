using System.Runtime.InteropServices;
using SpriteEditor.Controls;
using SpriteEditor.Core.Applications;
using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;
using SpriteEditor.Core.Selection;

// The driver sets the keyboard state of its thread, and the app's tool cursors are shared, so run one test at a time.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace SpriteEditor.Tests;

/// <summary>Uses a real canvas as a person would, by sending it mouse and keyboard messages.</summary>
/// <remarks>
/// Pictures are written as rows of letters: '.' white, '#' black, 'R' red, 'B' blue, 'w' nearly white, and '_' transparent.
/// The primary colour is black and the secondary colour is red. The palette has every colour above.
/// </remarks>
internal sealed class CanvasDriver : IDisposable
{
    private const int CellSize = 12;
    private const int KeyDownMessage = 0x0100;
    private const int KeyUpMessage = 0x0101;
    private const int CharacterMessage = 0x0102;
    private const int MouseMoveMessage = 0x0200;
    private const int ExtendedKey = 0x01000000;

    public static readonly Rgba Red = new(255, 0, 0, 255);
    public static readonly Rgba Blue = new(0, 0, 255, 255);

    private static readonly Dictionary<char, Rgba> Colours = new()
    {
        ['.'] = Rgba.White,
        ['#'] = Rgba.Black,
        ['R'] = Red,
        ['B'] = Blue,
        ['w'] = new Rgba(250, 250, 250, 255),
        ['_'] = Rgba.Transparent
    };

    /// <summary>Creates a canvas showing a picture.</summary>
    /// <param name="picture">The rows of the picture.</param>
    public CanvasDriver(params string[] picture)
    {
        var pixels = new PixelBuffer(picture[0].Length, picture.Length);
        for (int y = 0; y < pixels.Height; y++)
        {
            for (int x = 0; x < pixels.Width; x++)
            {
                pixels[x, y] = Colours[picture[y][x]];
            }
        }

        Document = ImageDocument.FromBuffer(pixels);
        Canvas = new CanvasControl(Document, new DocumentEditor(Document), Options, CreatePalette([.. Colours.Values]))
        {
            RulersVisible = false,
            Size = new Size(pixels.Width * CellSize, pixels.Height * CellSize)
        };
        Canvas.CreateControl();
        Canvas.SetZoom(CellSize);
        Canvas.SetColours(Rgba.Black, Red);
    }

    /// <summary>Creates a palette.</summary>
    /// <param name="colours">The colours it should have.</param>
    /// <returns>The new palette.</returns>
    public static ColourPalette CreatePalette(params Rgba[] colours) =>
        new("Test", colours.Select(colour => new PaletteEntry(colour, "Colour")));

    public ToolOptions Options { get; } = new();
    public ImageDocument Document { get; }
    public CanvasControl Canvas { get; }

    /// <summary>The picture as it is now. A '?' marks any colour that has no letter.</summary>
    public string[] Picture => Rows(point =>
        Colours.FirstOrDefault(pair => pair.Value == Document.Pixels[point.X, point.Y], new('?', default)).Key);

    /// <summary>The selection as it is now, with '#' for selected pixels.</summary>
    public string[] Selection => Rows(point => Document.Selection?.Contains(point) == true ? '#' : '.');

    /// <summary>Selects a rectangle without using a tool.</summary>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    public void SelectArea(int x, int y, int width, int height) =>
        Document.Execute(transaction => transaction.SetSelection(SelectionTools.FromRectangle(
            Document.Pixels.Width, Document.Pixels.Height, new PixelRectangle(x, y, width, height))));

    /// <summary>Clicks the middle of a pixel.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="button">The mouse button to use.</param>
    /// <param name="held">The Shift, Ctrl, or Alt keys held down.</param>
    public void Click(int x, int y, MouseButtons button = MouseButtons.Left, Keys held = Keys.None) =>
        Drag([(x, y)], button, held);

    /// <summary>Presses a mouse button on the first pixel, moves through the others, and releases it on the last.</summary>
    /// <param name="path">The pixels to visit.</param>
    /// <param name="button">The mouse button to use.</param>
    /// <param name="held">The Shift, Ctrl, or Alt keys held down.</param>
    public void Drag((int X, int Y)[] path, MouseButtons button = MouseButtons.Left, Keys held = Keys.None)
    {
        PressMouse(path, button, held);
        ReleaseMouse(path[^1].X, path[^1].Y, button);
        HoldKeys(Keys.None);
    }

    /// <summary>Releases a mouse button that <see cref="PressMouse"/> left pressed.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="button">The mouse button to release.</param>
    public void ReleaseMouse(int x, int y, MouseButtons button = MouseButtons.Left) =>
        SendMouse(ButtonMessage(button) + 1, (x, y), 0);

    /// <summary>Drags as <see cref="Drag"/> does, but leaves the button pressed.</summary>
    /// <param name="path">The pixels to visit.</param>
    /// <param name="button">The mouse button to use.</param>
    /// <param name="held">The Shift, Ctrl, or Alt keys held down.</param>
    public void PressMouse((int X, int Y)[] path, MouseButtons button = MouseButtons.Left, Keys held = Keys.None)
    {
        HoldKeys(held);
        int pressed = button == MouseButtons.Right ? 2 : 1;
        SendMouse(ButtonMessage(button), path[0], pressed);
        foreach ((int X, int Y) cell in path.Skip(1))
        {
            SendMouse(MouseMoveMessage, cell, pressed);
        }
    }

    /// <summary>Finds which pixel of the picture is now at a place on the screen.</summary>
    /// <param name="x">The column that was there when the canvas was created.</param>
    /// <param name="y">The row that was there when the canvas was created.</param>
    /// <returns>The pixel that is there now.</returns>
    public PixelPoint? PixelAt(int x, int y)
    {
        SendMouse(MouseMoveMessage, (x, y), 0);
        return Canvas.CursorPosition;
    }

    /// <summary>Presses and releases a key.</summary>
    /// <param name="key">The key to press.</param>
    /// <param name="held">The Shift, Ctrl, or Alt keys held down.</param>
    public void Press(Keys key, Keys held = Keys.None)
    {
        HoldKeys(held);
        KeyDown(key);
        KeyUp(key);
        HoldKeys(Keys.None);
    }

    /// <summary>Presses and releases a key on the number pad.</summary>
    /// <param name="key">The key to press. With Num Lock off, the pad sends arrow keys and Delete.</param>
    /// <param name="held">The Shift, Ctrl, or Alt keys held down.</param>
    /// <returns>true when the canvas kept the key, so that menu shortcuts cannot use it too.</returns>
    public bool PressPad(Keys key, Keys held = Keys.None)
    {
        HoldKeys(held);
        bool kept = SendKeyDown(key, key == Keys.Enter ? ExtendedKey : 0);
        KeyUp(key);
        HoldKeys(Keys.None);
        return kept;
    }

    /// <summary>Presses a key without releasing it.</summary>
    /// <param name="key">The key to press.</param>
    public void KeyDown(Keys key) =>
        // These keys carry this flag; without it they would be the number pad's.
        SendKeyDown(key, key is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Delete ? ExtendedKey : 0);

    /// <summary>Releases a key.</summary>
    /// <param name="key">The key to release.</param>
    public void KeyUp(Keys key) => SendMessage(Canvas.Handle, KeyUpMessage, (int)key, 0);

    /// <summary>Types characters.</summary>
    /// <param name="text">The characters to type.</param>
    public void Type(string text)
    {
        foreach (char character in text)
        {
            SendMessage(Canvas.Handle, CharacterMessage, character, 0);
        }
    }

    /// <summary>Draws the canvas as it appears on the screen.</summary>
    /// <returns>A picture of the canvas.</returns>
    public Bitmap Capture()
    {
        var bitmap = new Bitmap(Canvas.Width, Canvas.Height);
        Canvas.DrawToBitmap(bitmap, Canvas.ClientRectangle);
        return bitmap;
    }

    /// <summary>Releases the canvas and every key.</summary>
    public void Dispose()
    {
        HoldKeys(Keys.None);
        Canvas.Dispose();
    }

    private string[] Rows(Func<PixelPoint, char> letter) => Enumerable.Range(0, Document.Pixels.Height)
        .Select(y => string.Concat(Enumerable.Range(0, Document.Pixels.Width).Select(x => letter(new PixelPoint(x, y)))))
        .ToArray();

    private static int ButtonMessage(MouseButtons button) => button == MouseButtons.Right ? 0x0204 : 0x0201;

    private void SendMouse(int message, (int X, int Y) cell, int pressed)
    {
        int x = cell.X * CellSize + CellSize / 2;
        int y = cell.Y * CellSize + CellSize / 2;
        SendMessage(Canvas.Handle, message, pressed, (y << 16) | (x & 0xFFFF));
    }

    private bool SendKeyDown(Keys key, int flags)
    {
        var message = Message.Create(Canvas.Handle, KeyDownMessage, (int)key, flags);
        if (Canvas.PreProcessMessage(ref message))
        {
            return true;
        }

        SendMessage(Canvas.Handle, KeyDownMessage, (int)key, flags);
        return false;
    }

    private static void HoldKeys(Keys held)
    {
        var state = new byte[256];
        state[(int)Keys.ShiftKey] = Pressed(held, Keys.Shift);
        state[(int)Keys.ControlKey] = Pressed(held, Keys.Control);
        state[(int)Keys.Menu] = Pressed(held, Keys.Alt);
        SetKeyboardState(state);
    }

    private static byte Pressed(Keys held, Keys key) => held.HasFlag(key) ? (byte)0x80 : (byte)0;

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetKeyboardState(byte[] state);
}
