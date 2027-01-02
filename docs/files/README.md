# Opening, saving and printing

## Start a new picture

1. Choose **File > New** (Ctrl+N).
2. Type the width and height in pixels. Small sprites are often 16, 32 or 64 pixels wide.
3. Choose a background: **White**, **Transparent** (see-through) or **Black**.
4. Click **OK**.

If you've copied a picture from somewhere else, its size is filled in for you.

## Open a picture

Choose **File > Open** (Ctrl+O). You can open PNG, BMP, JPEG, GIF and TIFF files.

The picture can use up to 256 different colours, which is plenty for a sprite. Photos and other pictures with more colours won't open. Use a paint program for those.

Each pixel in SpriteEditor is either a solid colour or completely see-through. If a picture you open or paste has partly see-through pixels, such as soft edges or shadows, each one changes to whichever is closer. The file itself doesn't change unless you save over it.

**File > Open Recent** lists the last ten pictures you used. **Clear Recent**, at the bottom of that list, empties it. It also makes SpriteEditor forget the [zoom and preview settings](../zoom-and-preview/README.md#spriteeditor-remembers-your-view) of your pictures.

## Work with tabs

Each picture opens in its own tab, so you can have several open at once.

- Click a tab to switch to it, or press **Ctrl+Tab**.
- Each picture remembers its own zoom, colours and tool settings, such as **Brush size**. They come back when you return to its tab.
- The tool you're using stays the same when you switch. If you have the Pencil, you'll still have it, but it draws in the colour you last chose for that picture.
- Hold the mouse over a tab and click the **X** to close it, or press **Ctrl+W**.
- Right-click a tab to save it, close it, copy its location, or open the folder it's in.

A picture can only be open in one tab. If you open it again, SpriteEditor takes you to that tab. If it has unsaved changes, you're asked whether to lose them and load the file again.

## Save your work

- **File > Save** (Ctrl+S) saves the picture. The first time, you choose a name and folder.
- **File > Save As** (Ctrl+Shift+S) saves a copy under a new name.
- **File > Save All** (Ctrl+Alt+S) saves every picture that has changed.

If you close a picture with unsaved changes, you're asked whether to save it first.

### Which file type should I choose?

| Type | Use it for |
|---|---|
| **PNG** | Almost everything. It keeps every pixel exact and remembers see-through areas. |
| **BMP** | Older programs that ask for it. |
| **JPEG** | Sharing a finished picture. It blurs pixel art slightly, and see-through areas turn white. The blur adds extra colours, so you often can't open the picture here again. Keep a PNG copy. |

You can open GIF and TIFF files but not save them. Use **Save As** and choose PNG instead.

## Print

Choose **File > Print** (Ctrl+P). The picture is enlarged or shrunk to fit the page.

## Settings

Choose **File > Settings** to change what SpriteEditor remembers, or to bring back a message you told it not to show again. Change what you need, then click **OK**.

- **Remember the zoom and preview settings of each image** opens each picture [the way you last looked at it](../zoom-and-preview/README.md#spriteeditor-remembers-your-view). Untick it to open every picture in the usual way.
- **Don't warn me when a palette is incompatible with the sprite** turns off the warning you get when you load a palette that doesn't have all the colours in your picture.
- **When I change a palette colour that the sprite uses** decides what happens to your picture when you [change a colour in the palette](../colours/README.md#change-a-colour-in-the-palette). It can ask you, always change the picture to match, or never change it.
- **Don't ask about the palette when I open these sprites** lists the pictures that always or never load [the palette they were last used with](../colours/README.md#spriteeditor-remembers-your-palette). Untick one to be asked again. If a line is too long to read, drag the edge of the window to make it bigger.

---

[All sections](../../README.md#user-guide) · Next: [Drawing and painting](../drawing/README.md)
