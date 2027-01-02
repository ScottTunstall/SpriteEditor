# Colours and palettes

![The Palette window](../images/palette-window.png)

Press **F4** if you can't see the Palette window.

## Your two colours

You always have two colours ready, shown by the two wide buttons at the top:

- The **top** button is your **main** colour, used by the left mouse button.
- The **bottom** button is your **second** colour, used by the right mouse button.

## Choose a colour

- **Use one of the small squares:** left-click to set your main colour, or right-click to set your second.
- **Use a wide button:** click it, then click a colour in the list that opens. It shows the colours in your palette, plus **Transparent**. The one you're using has a thick border.
- **Copy one from the picture:** choose the **Colour Picker** tool (K). Left-click sets your main colour and right-click sets your second. If that colour isn't in your palette, you get the closest one.

Each button shows the colour's code, such as `#FF0000` for red. If it says **Transparent**, you'll be drawing see-through pixels, just like the Eraser.

## Change a colour in the palette

**Double-click** one of the small squares, choose any colour you like, and click **OK**. The new colour takes that square's place. If you were drawing with the old colour, you'll now be drawing with the new one.

If your picture uses the old colour, you're asked "Do you want to remap the sprite to match the palette?"

- **Yes** changes the old colour to the new one everywhere in the picture. Any other colours that aren't in the palette change to the closest match. **Ctrl+Z** undoes the picture and the palette together.
- **No** leaves the picture as it is and only changes the palette.
- Tick **Don't ask me again** to get the same answer every time. You can change that in [Settings](../files/README.md#settings).

## Use a palette

A palette is a set of colours, shown as the small squares. **You can only draw with the colours in your palette**, plus see-through.

Each picture has its own palette and its own two colours. When you switch to another picture, the Palette window switches too. Loading a palette changes the colours you can draw with in the current picture. It doesn't change what's already there.

When you open a picture, its own colours become its palette. If the palette you're using, or SpriteEditor's built-in one, already has them all, you get that instead. A new picture starts with the palette you're using.

- **Load...** opens a palette file (`.gpl`, `.pal` or `.col`). You can also choose a picture with up to 256 colours, and its colours become the palette.
  If the palette doesn't have all the colours in your picture, SpriteEditor warns you first. Choose **Yes** to use it anyway: your picture stays as it is, but you can only draw with the new palette's colours. Choose **No** to keep the palette you have. Tick **Don't show this again** to turn the warning off for every picture. You can turn it back on in [Settings](../files/README.md#settings).
- **Recent** lists the palettes you've used lately.
- **Save...** saves the current palette as a `.gpl` or `.pal` file.
- **From image** makes a palette from the colours in the picture you're working on.

## SpriteEditor remembers your palette

When you load a palette while working on a picture, SpriteEditor remembers the two go together. Next time you open that picture, it asks whether you'd like the palette back:

![The question asking whether to load the palette](../images/palette-question.png)

- **Yes** loads it this time.
- **Always yes for this image** loads it every time you open this picture, without asking. It only counts for this picture: you're still asked about others, even if they use the same palette.
- **No** doesn't load it. The picture is opened as if it had no remembered palette.
- **Don't ask again for this image** makes your Yes or No permanent for this picture.

If you change the palette with **From image**, by changing one of its colours, or by merging or extending it when you paste, it no longer matches the file, so SpriteEditor stops remembering that file. Use **Save...** to keep the new palette.

**Changed your mind?** Load any palette while that picture is open and it starts asking again. Or choose **File > Settings** and untick the picture.

SpriteEditor only remembers palettes for pictures in your **Open Recent** list, so **Clear Recent** clears them too.

---

[All sections](../../README.md#user-guide) · Next: [Selecting, moving and copying](../selecting/README.md)
