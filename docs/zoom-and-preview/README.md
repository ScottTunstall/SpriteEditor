# Zooming and the preview

## Zoom in and out

Zooming only changes how close you are. It never changes the picture itself.

- Hold **Ctrl** and roll the mouse wheel.
- Press **Ctrl** with **+** or **-**.
- Use the slider at the bottom right, or type a percentage beside it and press **Enter**.
- ![](../../src/SpriteEditor/Resources/Tools/Zoom.png) Choose the **Zoom** tool (Z): left-click to get closer, right-click to go back, or drag a box around the part you want to see.

Useful views:

- **Ctrl+B** fits the whole picture in the window.
- **Ctrl+0** shows it at its real size.
- **Ctrl+Shift+B** zooms in on what you've selected.
- **Fit**, at the bottom, switches between fitting the window and the zoom you had before.

## Move around

When you're zoomed in, hold the **Space bar** and drag to slide the picture around. You can also use the ![](../../src/SpriteEditor/Resources/Tools/Pan.png) **Pan** tool (H).

## See a preview as you draw

Pixel art can look very different at its real size. The preview shows your picture beside the one you're drawing on, and updates as you draw.

![Drawing on the left, with the preview on the right](../images/preview.png)

Choose **View > Preview > Show**, or press **Ctrl+\\**. Do the same again to hide it.

- You can't draw on the preview. It's only for looking.
- It has its own zoom. Use the **-** and **+** buttons above it, or **View > Preview > Zoom In** and **Zoom Out**.
- **View > Preview > Fit to Window** fills the space, and keeps filling it if you change the size of the window.
- Click the percentage above the preview to go back to real size.
- Drag the bar in the middle to give either side more room.
- Each open picture keeps its own preview settings. Switch to another picture and back, and the zoom and background are just as you left them.

### See how it will look in a game

In a game, your sprite sits on top of something: grass, sky, a dark cave. You can try out a background colour in the preview.

1. Untick **Transparency**, above the preview. The checked pattern is replaced by a solid colour, which is black to begin with.
2. A small coloured box appears beside it. Click it, choose a colour, and press **OK**.

Tick **Transparency** again to bring the checked pattern back.

This only changes the preview. Your picture stays see-through, and is saved that way.

## SpriteEditor remembers your view

When you open a picture again, even days later, it has the same zoom and the same preview settings as when you closed it: the preview's zoom, whether **Transparency** is ticked, and the background colour. This happens by itself.

**Don't want this?** Choose **File > Settings** and untick **Remember the zoom and preview settings of each image**.

If you move or rename the picture's file, it starts afresh.

---

[All sections](../../README.md#user-guide) · Next: [Resizing, cropping and turning](../size-and-rotation/README.md)
