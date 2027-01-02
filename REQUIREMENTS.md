# Requirements

What SpriteEditor does, and what it deliberately doesn't. The [user guide](README.md#user-guide) explains the same features to the people who use them, [CONTRIBUTING.md](CONTRIBUTING.md) covers how the code is organised, and [LEDGER.md](LEDGER.md) tracks what is left to do.

## Purpose

A small, maintainable, pixel-art-oriented graphics editor for Windows, written in C# with Windows Forms and .NET 10. The interface follows paint.net: File, Edit, View, and Image menus; a Tools window; a tool options bar; and a status bar.

## Exclusions

SpriteEditor deliberately leaves these out:

- Multiple layers, layer management, flattened/copy-flattened commands, and layer-specific paste commands.
- Anti-aliasing, soft brush edges, and smoothing during display or shape rendering.
- Inch/centimetre units and DPI-dependent rulers/status values; the editor uses pixels only.
- Brush hardness and opacity controls; brushes are hard-edged and fully opaque except for explicit transparency/erasing.
- Partial transparency. A pixel is either a solid colour or fully transparent. `Rgba` enforces this for every source (files, clipboard, tools): alpha below 128 becomes 0 and the rest becomes 255.

The editor is therefore a single-layer RGBA sprite editor. Menu items that only make sense with layers, metrics, or the excluded rendering modes are omitted rather than shown as broken commands. Advanced paint.net effects, scanner acquisition, proprietary PDN, and optional codecs that need external support are out of scope.

## Functional scope

### File and palettes

- New, Open, Save, Save As, Save All, Close, and Exit.
- Multiple images open simultaneously in main-window tabs. New/Open add a tab without discarding existing images; a file is open in at most one tab, so reopening it shows that tab (offering to reload if it has unsaved changes) and Save As cannot overwrite a file open in another tab; Close closes only the active tab; a close button appears on the tab under the pointer and closes that tab; right-clicking a tab offers Copy Path, Open Containing Folder, Save, Save As, and Close for that tab; Save All saves every dirty image.
- Recent-file list (up to ten entries) with Clear Recent.
- Each recent sprite remembers the palette file last loaded while its tab was active (kept through Save and Save As, forgotten by From image, and by merging or extending the palette). Opening the sprite names that palette and asks whether to load it, even if another open image is using the same palette; reloading a sprite that is using it does not ask. The answers are Yes, "Always yes for this image", and No, and "Don't ask again for this image" makes Yes or No permanent for that sprite only, until a palette is loaded by hand for that sprite. A sprite whose palette is turned down does not take the same palette from another image either; a missing palette file is reported once and then forgotten. Sprites that leave the recent list are forgotten.
- Print using the Windows printing dialog/print document pipeline.
- PNG, BMP, JPEG, GIF, and TIFF loading, refused when the image uses more than 256 distinct colours (transparent counts as one); PNG, BMP, and JPEG saving. Other codecs are reported clearly as unsupported.
- Palette loading compatible with LibreSprite documentation:
  - GIMP `.gpl` (`GIMP Palette`, optional `Name:`, ignored `Columns:`, `R G B [name]` rows, comments/blank lines).
  - JASC Paint Shop Pro `.pal` (`JASC-PAL`, version, count, RGB rows).
  - Animator/Animator Pro `.col` (768-byte 6-bit RGB or 776-byte Pro RGB with an 8-byte header; 256 entries in file order).
  - PNG and other image codecs supported by the app as colour strips; read pixels left-to-right, top-to-bottom.
- Palette save as `.gpl` and `.pal`; palette swatches set primary/secondary colours. Loading a palette changes available swatches, not existing image pixels.
- Double-clicking a palette swatch replaces that colour with any RGB colour. The primary and secondary colours follow if they used the old colour, and the palette is unlinked from its file. If the sprite then has colours that the palette lacks, the user is asked "Do you want to remap the sprite to match the palette?" Yes changes the old colour to the new one and other missing colours to the closest ones, as one undoable action that includes the palette. No leaves the pixels as they are. "Don't ask me again" repeats the answer from then on.
- Loading a palette by hand warns if it lacks any of the sprite's colours (transparent does not count). Yes continues; No, or closing the warning, keeps the present palette. "Don't show this again" turns the warning off for every sprite, with either answer. A sprite's remembered palette loads without this warning, because the user has already agreed to it.
- File > Settings controls whether to remember the zoom and preview settings of each image file (on by default), and whether to ask, always remap, or never remap after a palette colour is changed. It also lists what has been turned off: the incompatible palette warning, and each sprite that always or never loads its remembered palette. Unticking one brings the question back.
- `.hex` is intentionally not claimed as supported, matching the LibreSprite reference.

### Edit and selections

- Undo/redo with per-document history and dirty-state tracking. Each image keeps up to 100 steps and 256 MB of them, always including the latest.
- A drag with any tool changes the image only when the button is released. Esc, or any other change to the image, gives the drag up.
- Cut, Copy, Paste, and Paste into New Image, with a PNG copy on the clipboard so that transparent pixels survive; pasted transparent pixels leave the image underneath unchanged (the single-layer equivalent of the relevant paint.net clipboard behaviour). An image larger than the canvas offers to enlarge it, which is undone together with the paste.
- Selection shape copy/paste as JSON and replace/add/subtract/intersect/invert combination modes.
- Erase Selection, Fill Selection, Invert Selection, Select All, and Deselect. Commands that need a selection are greyed out without one, and Backspace (Fill Selection) then does nothing. Delete (Erase Selection) makes the selected pixels transparent and deselects, as one undoable action, and does nothing without a selection. It also works while the Tools or Palette window has the keyboard, as does number pad Del with Num Lock on or off when its cell cursor is hidden.
- Rectangle, lasso, ellipse, and magic-wand selections, including add/subtract/intersect/invert and Shift constraints where applicable.
- Selections constrain all editing operations.

### View and image operations

- Zoom in/out, actual size, Zoom to Window (always fits the full available canvas, including upscaling small sprites), a status-bar fit/previous-zoom toggle, zoom to selection, a pixel grid enabled by default (shown at 200% or higher), optional pixel rulers with a fixed 8-pixel interval, and Ctrl+mouse-wheel zoom.
- New documents default to 32×32 pixels and initially fit the available client area, enlarging the canvas view as much as possible without changing pixel dimensions.
- Crop to selection, Resize (scale), Canvas Size (with anchor), Flip Horizontal, Flip Vertical, Rotate 90° clockwise/counter-clockwise, and Rotate 180°.
- Colour profile and flatten commands are omitted because they are outside the initial single-layer/pixel-editor scope.

### Tools

- Rectangle Select, Lasso Select, Ellipse Select, Magic Wand.
- Move Pixels (drag, copy-move, and arrow-key nudge) and Move Selection (drag).
- Zoom and Pan (including Space-to-pan).
- Each image has its own palette and drawing colours, shown in the Palette window while it is active. An opened image uses its remembered palette file; otherwise the palette in use if it has all the image's colours, then the default palette on the same condition, then the image's own colours. New images start with the palette in use.
- Each open image also has its own canvas zoom and tool settings (everything on the options bar). Switching tabs restores them, and changing them for one image never affects another. New and newly opened images start with the default settings; reloading a file keeps the ones in use for it. The selected tool is shared: it stays selected when another image is shown, and then uses that image's settings and colours.
- Drawing only uses colours from the image's palette, plus transparent. The primary and secondary colour buttons offer only those. Colours that are picked or cloned from an image become the closest palette colour. Moving pixels and loading a palette leave the image's own colours as they are. Pasting colours that the palette lacks offers Remap (closest colours), Merge (new colours replace entries that neither image uses, counting repeats as unused), Extend (new colours are appended, up to 256), or Cancel. Colours that do not fit, least used first, become the closest ones. Merge and Extend unlink the palette file and are not undone with the paste. Paste into New Image gives the image its own colours and only asks when there are more than 256.
- Paint Bucket and a linear Gradient. The gradient dithers in a 4x4 pattern between the two colours and the palette colours that lie close to the straight path between them.
- Paintbrush (hard, fixed size), Eraser, and one-pixel Pencil.
- Colour Picker, Clone Stamp, and Recolour. Recolour changes every pixel of exactly the clicked colour, within the selection if there is one, to the primary colour (left button) or the secondary colour (right button). It has no options. Tolerance applies only to the Paint Bucket and Magic Wand.
- Line and basic rectangle/ellipse shapes, filled or outlined (brush size sets the outline thickness, growing inwards); text entry rasterises to hard-edged pixels with single-bit text rendering.
- Left button uses the primary colour and right button uses the secondary colour for painting/drawing tools.

### Status bar and chrome

- Tool help/live status area, progress area, image dimensions in pixels, cursor coordinates (including negative off-image coordinates), pixel unit label, editable zoom percentage, fit/actual-size toggle, and zoom slider.
- Tools window toggled with F5 and tool shortcuts.
- Floating palette toolbar toggled with F4, with primary/secondary colour controls, left/right swatch behaviour, and the Load, Recent, Save, and From image palette commands. It is owned by the main window rather than docked into the canvas layout.
- Paint.net-style selection display (moving dashed outline; blue highlight with selection tools). Move Pixels carries the selection with the pixels, and an empty selection counts as no selection.
- Number pad pixel editing on the canvas: 8/4/6/2 move a visible cell cursor (Ctrl moves 10), number pad Enter/Shift+Enter plot primary/secondary, number pad Del erases that pixel; mouse use or Esc hides the cursor. Works with Num Lock on or off; the separate arrows, Space, Enter, and Delete keys keep their usual meanings.
- Text is typed on the canvas (no dialog) with live preview and caret. Tool options: previewing font list, pixel size, bold, italic, underline, strikethrough, left/centre/right, Finish. Movable by handle or box; applied as one undoable action by Esc, Finish, clicking elsewhere, tool or tab change, or a command. Typing suppresses tool and editing shortcuts. Transparent pixels keep what is underneath.
- View > Preview > Show (Ctrl+\): editable canvas on the left and a live, read-only view of the active document on the right, initially actual size with its own zoom. Fit to Window, Zoom In, and Zoom Out in the same menu are enabled only while the preview is shown; fitting persists through changes to the pane and the image until the next zoom.
- The preview bar has a Transparency check box, ticked at startup. Unticking it shows transparent pixels in a solid colour instead of the checkerboard, and shows a swatch of that colour (initially black) that opens the colour picker. Any RGB colour is allowed, in the palette or not. This is display only: it never changes the image, its palette, or the editing canvas. It is remembered with the image file, as described below.
- Each open image has its own preview zoom (including Fit to Window), scroll position, Transparency setting, and background colour. Switching tabs restores them, and changing them for one image never affects another.
- The canvas zoom and the preview's zoom, Transparency setting, and background colour are remembered for each image file, and restored when it is opened or reloaded. Fit to Window is remembered as such, so the image fits the window as it is then. They are recorded when the image is saved or closed and when the program closes, for the 500 files recorded last, whether or not they are in the recent list. Clear Recent for files forgets them all. File > Settings turns this off, and then nothing is recorded or restored. Scroll positions, tool settings, and drawing colours are not kept after an image is closed.
- Tool-specific paint.net mouse cursors, including variants for dragging, panning, zooming, and adding to or subtracting from a selection.
- Tools and Palette window buttons at the right of the menu row, highlighted while the window is visible; Ctrl+Shift+click resets position and size.
- Main-window document tab strip on the menu row, to the right of the menu, with independent per-document canvases and a paint.net-inspired icon toolbar/menu/tab icon set.
- Compact floating Tools window uses a tightly spaced two-column reference icon palette with hover tooltips (name, shortcut, and help), including the Zoom magnifying-glass icon.
- Every item on the icon, options, preview, and status bars has a tooltip, as does every check box in the app's own dialogs. Icon bar tooltips include the shortcut.

## Possible later features

SpriteEditor does not attempt scanner/WIA acquisition, PDN or codecs requiring external native support, colour-profile management, interactive move/resize handles, curve handle editing, multi-shape gradient editing, or a separate History window. These could be added later; until then they have no menu items. The requested layer, anti-aliasing, metrics, brush-hardness, and opacity exclusions above are permanent.
