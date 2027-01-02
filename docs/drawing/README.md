# Drawing and painting

Pick a tool from the **Tools** window, or press its key. Then click or drag on the picture.

**Left or right button?** Most drawing tools use your main colour with the left mouse button and your second colour with the right. See [Colours and palettes](../colours/README.md).

**Made a mistake?** Press **Ctrl+Z** to undo and **Ctrl+Y** to redo.

## The drawing tools

| | Tool | Key | What it does |
|---|---|---|---|
| ![](../../src/SpriteEditor/Resources/Tools/Pencil.png) | **Pencil** | P | Draws one pixel at a time. Best for fine detail. |
| ![](../../src/SpriteEditor/Resources/Tools/Paintbrush.png) | **Paintbrush** | B | Like the pencil, but you can make it bigger with **Brush size**. |
| ![](../../src/SpriteEditor/Resources/Tools/Eraser.png) | **Eraser** | E | Rubs out, leaving the area see-through. |
| ![](../../src/SpriteEditor/Resources/Tools/PaintBucket.png) | **Paint Bucket** | F | Fills an area of one colour with a new colour. |
| ![](../../src/SpriteEditor/Resources/Tools/Gradient.png) | **Gradient** | G | Drag to fill with a blend from one colour to the other. See [below](#gradient). |
| ![](../../src/SpriteEditor/Resources/Tools/Line.png) | **Line / Curve** | O | Draws a straight line. Hold **Shift** to keep it at a neat angle. |
| ![](../../src/SpriteEditor/Resources/Tools/Shapes.png) | **Shapes** | O, then O again | Draws a rectangle or ellipse. Hold **Shift** for a perfect square or circle. |
| ![](../../src/SpriteEditor/Resources/Tools/ColorPicker.png) | **Color Picker** | K | Picks up a colour from the picture. Left-click sets your main colour, right-click sets your second. |
| ![](../../src/SpriteEditor/Resources/Tools/CloneStamp.png) | **Clone Stamp** | L | Copies one part of the picture onto another. |
| ![](../../src/SpriteEditor/Resources/Tools/Recolor.png) | **Recolor** | R | Swaps one colour for another. |
| ![](../../src/SpriteEditor/Resources/Tools/Text.png) | **Text** | T | Types words. See [Adding text](../text/README.md). |

When two tools share a key, press it twice quickly to get the second one.

## More about some of them

### Paint Bucket

Normally it fills only the area you click, stopping where the colour changes. Untick **Contiguous** in the options bar, or hold **Shift**, to change that colour everywhere.

### Gradient

A gradient only uses colours from your palette. Where there's no colour in between, it mixes dots of the ones you have. This is called dithering. Shades that fit between your two colours are used if your palette has them, which makes the blend smoother.

### Shapes

In the options bar, choose **Rectangle** or **Ellipse**, and tick **Filled** for a solid shape. Untick it to get an outline instead, and use **Brush size** to make the outline thicker. It gets thicker on the inside, so the shape stays the size you dragged.

### Clone Stamp

1. Hold **Ctrl** and click the part you want to copy from.
2. Let go of Ctrl, then drag where you want the copy to appear.

If the part you're copying has colours that aren't in your palette, the copy uses the closest ones.

### Recolor

1. Choose the new colour as your main colour.
2. Click the colour you want to replace.

Every matching pixel in the picture changes, not just the ones you click. To change only one part, [select it first](../selecting/README.md).

The option **Sampling secondary color** replaces your second colour instead, wherever you click.

### What does "Tolerance" mean?

It's how fussy the tool is about colours matching. At **0**, only the exact same colour counts. Higher numbers include similar shades too. The most is 255, which matches nearly everything.

---

[All sections](../../README.md#user-guide) · Next: [Colours and palettes](../colours/README.md)
