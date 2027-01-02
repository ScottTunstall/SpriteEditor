# Selecting, moving and copying

Selecting means marking part of a picture so that you only change that part. A selection has a moving dashed line around it.

![The lower part of a sprite, selected](../images/selection.png)

**While something is selected, you can only draw inside it.** Press **Enter** or **Ctrl+D** to clear the selection.

## Select something

| | Tool | Key | How to use it |
|---|---|---|---|
| ![](../../src/SpriteEditor/Resources/Tools/RectangleSelect.png) | **Rectangle Select** | S | Drag out a box. Hold **Shift** for a square. |
| ![](../../src/SpriteEditor/Resources/Tools/LassoSelect.png) | **Lasso Select** | S twice | Draw around what you want by hand. |
| ![](../../src/SpriteEditor/Resources/Tools/EllipseSelect.png) | **Ellipse Select** | S three times | Drag out an oval. Hold **Shift** for a circle. |
| ![](../../src/SpriteEditor/Resources/Tools/MagicWand.png) | **Magic Wand** | S four times | Click a colour to select the area around it that matches. |

Press the key quickly to step through the tools.

The Magic Wand normally selects only the area joined to where you click. Untick **Contiguous** in the options bar, or hold **Shift**, to select that colour everywhere. Raise [**Tolerance**](../drawing/README.md#what-does-tolerance-mean) to include similar colours.

- **Ctrl+A** selects everything.
- **Ctrl+I** swaps the selection, so that everything else is selected instead.

### Add to a selection, or take away from it

- Hold **Ctrl** and drag to add another area.
- Hold **Alt** and drag to take an area away.

## Move it

| | Tool | Key | What it does |
|---|---|---|---|
| ![](../../src/SpriteEditor/Resources/Tools/MovePixels.png) | **Move Pixels** | M | Drag to move what you selected. Hold **Ctrl** to leave a copy behind. The arrow keys move it one pixel at a time, or ten with Ctrl. |
| ![](../../src/SpriteEditor/Resources/Tools/MoveSelection.png) | **Move Selection** | M twice | Moves only the dashed line, not the picture. |

If nothing is selected, Move Pixels moves the whole picture.

## Cut, copy and paste

- **Ctrl+C** copies and **Ctrl+X** cuts.
- **Ctrl+V** pastes into the middle of the picture. If something is selected, only the part that lands inside the selection appears.
- **Ctrl+Alt+V** pastes into a new picture of its own.

The picture shows through any see-through parts of what you paste. What you paste becomes part of the picture straight away. To move it afterwards, select it and use Move Pixels.

If what you're pasting has colours that aren't in the picture's palette, you're asked what to do:

- **Remap** changes each new colour to the closest one in your palette. The palette stays the same.
- **Merge** swaps colours you aren't using for the new ones. The palette stays the same size.
- **Extend** adds the new colours to the end of the palette, which can hold up to 256.
- **Cancel** pastes nothing.

If there isn't room for every new colour, the ones used most go in, and the rest change to the closest match. The question tells you how many fit. **Ctrl+Z** undoes the paste, but not the change to the palette.

Pasting into a new picture doesn't ask, because the new picture takes the pasted colours as its palette. The exception is a picture with more than 256 colours.

If what you're pasting is too big, you're asked whether to make the picture larger. **Ctrl+Z** undoes that and the paste together.

## Rub out or fill

- **Delete** rubs out the selected area, leaving it see-through, and clears the selection. It does nothing if nothing is selected. **Del** on the number pad does the same, unless you're [drawing with the number pad](../number-pad/README.md).
- **Backspace** fills it with your main colour. It also does nothing if nothing is selected.

> **Take care:** if nothing is selected, Cut takes the **whole picture**. Press **Ctrl+Z** if you do this by accident.

## Reuse the shape of a selection

**Edit > Copy Selection Shape** remembers the outline of your selection, not what's inside it. You can then put that outline back, even in another picture. Choose **Edit > Paste Selection Shape**, then one of these:

- **Replace** selects just that shape. Anything you had selected before is no longer selected.
- **Add** adds the shape to what's already selected.
- **Subtract** takes the shape away from what's already selected.
- **Intersect** keeps only the parts that are in both.

---

[All sections](../../README.md#user-guide) · Next: [Adding text](../text/README.md)
