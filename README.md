# SpriteEditor

A single-layer, pixel-art-oriented graphics editor built with C#, Windows Forms, and .NET 10.

## Build and run

Requirements: Windows 10/11 (x64) and the .NET 10 SDK. WinForms does not run on Linux.

```powershell
dotnet restore SpriteEditor.sln
dotnet run --project src/SpriteEditor/SpriteEditor.csproj
```

Run the core tests with:

```powershell
dotnet test tests/SpriteEditor.Core.Tests/SpriteEditor.Core.Tests.csproj
```

## Windows installer

The Windows-only Inno Setup project is in `setup/`. Build it from Windows PowerShell with:

```powershell
powershell -ExecutionPolicy Bypass -File .\setup\Build-Setup.ps1
```

The build script always compiles `SpriteEditor.sln` in **Release** configuration. The installer lets the user choose the destination folder and offers an optional .NET 10 Desktop Runtime download/install task. See `setup/README.md` for details.

## Included

- Paint.net-style File, Edit, View, and Image menus, Tools window, tool options bar, floating palette toolbar (F4), and status bar.
- Tabbed documents on the menu row, to the right of the menu as in Paint.net, with independent canvas, undo history, selection, zoom, and pan state per image. New/Open add tabs, and a file is only ever open in one tab: opening it again shows that tab and offers to reload it if it has unsaved changes; Save All saves every dirty image. Hover over a tab to show its close button, or right-click it to copy its path, open its folder, save, or close it.
- Paint.net-inspired icon toolbar plus menu and document-tab icons.
- Window buttons at the right of the menu row show or hide the Tools (F5) and Palette (F4) windows. Hold Ctrl+Shift while clicking, or with F5/F4, to reset a window's position and size.
- Compact floating Tools window uses the reference two-column tool icons, including the Zoom magnifying glass, with hover tooltips showing tool names, shortcuts, and help.
- New documents default to 32×32 pixels and open zoomed to fill the available client area, including enlargement for small sprites. **Zoom to Window** always refits; the status-bar **Fit** button toggles the previous zoom.
- Paint.net-style selection display: a moving dashed outline, plus a blue highlight while a selection tool is active.
- Number pad pixel editing: 8/4/6/2 move a cursor over the grid (Ctrl moves 10), number pad Enter plots the primary color, Shift with it the secondary, and number pad Del erases the pixel. Using the mouse or Esc hides the cursor. The number pad works with Num Lock on or off.
- Text is typed straight onto the canvas, as in Paint.net. The tool options bar sets the font (with a preview of each), size, bold, italic, underline, strikethrough, and alignment. Drag the handle (or inside the box) to move it; Esc, Finish, clicking elsewhere, changing tool, or running a command applies it.
- **View > Preview > Show** (Ctrl+\) shows the zoomed, editable image on the left and a live view on the right, with a draggable divider. The right pane starts at actual size and has its own zoom: use its zoom bar, Ctrl+wheel, the Zoom tool, or Fit to Window, Zoom In, and Zoom Out in the same menu, which are available while the preview is shown. Fit to Window keeps the image fitted as the pane changes size, until you zoom.
- Optional pixel-only rulers with ticks and labels every 8 pixels; no inch or centimeter units.
- Pixel grid enabled by default, with the existing legibility threshold (shown at 200% zoom or higher).
- Hard-edged painting, erasing, pencil, shapes, lines, text rasterization, bucket/gradient fills, recolor, color picker, and clone stamp.
- Rectangle, lasso, ellipse, and magic-wand selections with modifier combinations and selection-constrained editing.
- Undo/redo, clipboard operations, selection-shape JSON, zoom/pan, pixel grid/rulers, crop, resize, canvas size, flips, and quarter-turn rotations.
- PNG/BMP/JPEG/GIF/TIFF loading and PNG/BMP/JPEG saving through the Windows GDI+ codecs.
- LibreSprite-compatible palette loading: GIMP `.gpl`, JASC `.pal`, Animator/Animator Pro `.col`, and image color strips. Palettes can be saved as `.gpl` or `.pal`.
- Remembers the palette file last loaded while each recent sprite was being edited, and offers to load it when you open that sprite again. Choose Always yes to load it every time, or tick "Don't ask again" to make Yes or No permanent for that sprite; loading a palette for that sprite by hand brings the question back. Clear Recent clears these too.

Layers, anti-aliasing, inch/centimeter units, brush hardness, and opacity are intentionally excluded. See `LEDGER.md` for the coding standards, architecture, detailed scope, verification results, and intentional follow-up boundaries.
