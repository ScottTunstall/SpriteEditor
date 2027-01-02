# SpriteEditor — Implementation Ledger

## Purpose

Build a small, maintainable, pixel-art-oriented graphics editor with C#, Windows Forms, and .NET 10. The interface follows the supplied `paint-net-menus.md` summary: File, Edit, View, and Image menus; a Tools window; a tool options bar; and a paint.net-style status bar. This ledger is the first project artifact and should be committed to git before implementation.

## Coding standards

- Target .NET 10 and enable nullable reference types and implicit usings.
- Enforce warnings-as-errors solution-wide through `Directory.Build.props`: all compiler/analyzer warnings and MSBuild warnings are errors (`WarningsAsErrors=*`), including for future projects.
- Use C# conventions consistently: PascalCase types/methods, camelCase parameters/local variables, descriptive names, and file-scoped namespaces.
- Name unit tests `Should_(action)_When_(condition)` and separate arrange, act, and assert with `// arrange`, `// act`, and `// assert` comments.
- Document every public method and named event handler with plain-English XML documentation.
- Inject factory interfaces with a `Create()` method at module boundaries; reuse the abstraction instead of using delegates or creating a separate interface for each consumer.
- Keep business rules independent of WinForms. Domain and application services must not create controls, dialogs, or Windows message loops.
- Prefer small, cohesive classes with one responsibility. Use interfaces at module boundaries and constructor injection rather than service locators or global mutable state.
- Follow SOLID where it improves the design; do not introduce abstraction solely for its own sake.
- Use “tell, don't ask”: commands and domain services mutate state and raise events; the UI observes state instead of reaching into pixel buffers to coordinate behavior.
- Favor principle of least surprise: standard shortcuts, clear enabled states, predictable selection behavior, nearest-neighbor display, and explicit errors for unsupported files.
- Keep pixel operations deterministic and testable. Use integer pixel coordinates and RGBA values; no hidden anti-aliasing or color blending.
- Validate file sizes, dimensions, palette entries, and user input at boundaries. Never silently truncate or overflow.
- Dispose GDI+ images, streams, and WinForms resources deterministically. Do not keep file handles open after an operation.
- Keep UI event handlers thin. Put editing behavior in application/domain services and keep dialogs limited to presentation.
- Add focused tests for pixel operations, selections, history, transformations, and palette parsing. Run build and tests before considering the implementation complete.
- Do not commit build outputs, user documents, settings, or temporary files. Add a .gitignore.

## Explicit exclusions and interpretation

The following requested exceptions are not implemented in the initial version:

- Multiple layers, layer management, flattened/copy-flattened commands, and layer-specific paste commands.
- Anti-aliasing, soft brush edges, and smoothing during display or shape rendering.
- Inch/centimeter units and DPI-dependent rulers/status values; the editor uses pixels only.
- Brush hardness and opacity controls; brushes are hard-edged and fully opaque except for explicit transparency/erasing.
- Partial transparency. A pixel is either a solid color or fully transparent. `Rgba` enforces this for every source (files, clipboard, tools): alpha below 128 becomes 0 and the rest becomes 255.

The editor is therefore a single-layer RGBA sprite editor. Menu items that only make sense with layers, metrics, or the excluded rendering modes are omitted rather than shown as broken commands. Advanced paint.net effects, scanner acquisition, proprietary PDN, and optional codecs that need external support are outside the initial scope.

## Initial functional scope

### File and palettes

- New, Open, Save, Save As, Save All, Close, and Exit.
- Multiple images open simultaneously in main-window tabs. New/Open add a tab without discarding existing images; a file is open in at most one tab, so reopening it shows that tab (offering to reload if it has unsaved changes) and Save As cannot overwrite a file open in another tab; Close closes only the active tab; a close button appears on the tab under the pointer and closes that tab; right-clicking a tab offers Copy Path, Open Containing Folder, Save, Save As, and Close for that tab; Save All saves every dirty image.
- Recent-file list (up to ten entries) with Clear Recent.
- Each recent sprite remembers the palette file last loaded while its tab was active (kept through Save and Save As, forgotten by From image, and by merging or extending the palette). Opening the sprite names that palette and asks whether to load it, unless it is already loaded; the answers are Yes, Always yes, and No, and "Don't ask again" makes Yes or No permanent for that sprite, until a palette is loaded by hand for that sprite; a missing palette file is reported once and then forgotten. Sprites that leave the recent list are forgotten.
- Print using the Windows printing dialog/print document pipeline.
- PNG, BMP, JPEG, GIF, and TIFF loading, refused when the image uses more than 256 distinct colors (transparent counts as one); PNG, BMP, and JPEG saving. Other codecs are reported clearly as unsupported.
- Palette loading compatible with LibreSprite documentation:
  - GIMP `.gpl` (`GIMP Palette`, optional `Name:`, ignored `Columns:`, `R G B [name]` rows, comments/blank lines).
  - JASC Paint Shop Pro `.pal` (`JASC-PAL`, version, count, RGB rows).
  - Animator/Animator Pro `.col` (768-byte 6-bit RGB or 776-byte Pro RGB with an 8-byte header; 256 entries in file order).
  - PNG and other image codecs supported by the app as color strips; read pixels left-to-right, top-to-bottom.
- Palette save as `.gpl` and `.pal`; palette swatches set primary/secondary colors. Loading a palette changes available swatches, not existing image pixels.
- `.hex` is intentionally not claimed as supported, matching the LibreSprite reference.

### Edit and selections

- Undo/redo with per-document history and dirty-state tracking.
- Cut, Copy, Paste, and Paste into New Image, with a PNG copy on the clipboard so that transparent pixels survive; pasted transparent pixels leave the image underneath unchanged (the single-layer equivalent of the relevant paint.net clipboard behavior).
- Selection shape copy/paste as JSON and replace/add/subtract/intersect/invert combination modes.
- Erase Selection, Fill Selection, Invert Selection, Select All, and Deselect.
- Rectangle, lasso, ellipse, and magic-wand selections, including add/subtract/intersect/invert and Shift constraints where applicable.
- Selections constrain all editing operations.

### View and image operations

- Zoom in/out, actual size, Zoom to Window (always fits the full available canvas, including upscaling small sprites), a status-bar fit/previous-zoom toggle, zoom to selection, a pixel grid enabled by default (shown at 200% or higher), optional pixel rulers with a fixed 8-pixel interval, and Ctrl+mouse-wheel zoom.
- New documents default to 32×32 pixels and initially fit the available client area, enlarging the canvas view as much as possible without changing pixel dimensions.
- Crop to selection, Resize (scale), Canvas Size (with anchor), Flip Horizontal, Flip Vertical, Rotate 90° clockwise/counter-clockwise, and Rotate 180°.
- Color profile and flatten commands are omitted because they are outside the initial single-layer/pixel-editor scope.

### Tools

- Rectangle Select, Lasso Select, Ellipse Select, Magic Wand.
- Move Pixels (drag, copy-move, and arrow-key nudge) and Move Selection (drag).
- Zoom and Pan (including Space-to-pan).
- Each image has its own palette and drawing colors, shown in the Palette window while it is active. An opened image uses its remembered palette file; otherwise the palette in use if it has all the image's colors, then the default palette on the same condition, then the image's own colors. New images start with the palette in use.
- Drawing only uses colors from the image's palette, plus transparent. Colors that are mixed, picked, or cloned become the closest palette color. Moving pixels and loading a palette leave the image's own colors as they are. Pasting colors that the palette lacks offers Remap (closest colors), Merge (new colors replace entries that neither image uses, counting repeats as unused), Extend (new colors are appended, up to 256), or Cancel. Colors that do not fit, least used first, become the closest ones. Merge and Extend unlink the palette file and are not undone with the paste. Paste into New Image gives the image its own colors and only asks when there are more than 256.
- Paint Bucket and a linear Gradient. The gradient dithers in a 4x4 pattern between the two colors and the palette colors that lie close to the straight path between them.
- Paintbrush (hard, fixed size), Eraser, and one-pixel Pencil.
- Color Picker, Clone Stamp, and Recolor with both sampling modes and tolerance.
- Line and basic rectangle/ellipse shapes, filled or outlined (brush size sets the outline thickness, growing inwards); text entry rasterizes to hard-edged pixels with single-bit text rendering.
- Left button uses the primary color and right button uses the secondary color for painting/drawing tools.

### Status bar and chrome

- Tool help/live status area, progress area, image dimensions in pixels, cursor coordinates (including negative off-image coordinates), pixel unit label, editable zoom percentage, fit/actual-size toggle, and zoom slider.
- Tools window toggled with F5 and tool shortcuts.
- Floating palette toolbar toggled with F4, with primary/secondary color controls, left/right swatch behavior, and the Load, Recent, Save, and From image palette commands. It is owned by the main window rather than docked into the canvas layout.
- Paint.net-style selection display (moving dashed outline; blue highlight with selection tools). Move Pixels carries the selection with the pixels, and an empty selection counts as no selection.
- Number pad pixel editing on the canvas: 8/4/6/2 move a visible cell cursor (Ctrl moves 10), number pad Enter/Shift+Enter plot primary/secondary, number pad Del erases that pixel; mouse use or Esc hides the cursor. Works with Num Lock on or off; the separate arrows, Space, Enter, and Delete keys keep their usual meanings.
- Text is typed on the canvas (no dialog) with live preview and caret. Tool options: previewing font list, pixel size, bold, italic, underline, strikethrough, left/center/right, Finish. Movable by handle or box; applied as one undoable action by Esc, Finish, clicking elsewhere, tool or tab change, or a command. Typing suppresses tool and editing shortcuts. Transparent pixels keep what is underneath.
- View > Preview > Show (Ctrl+\): editable canvas on the left and a live, read-only view of the active document on the right, initially actual size with its own zoom. Fit to Window, Zoom In, and Zoom Out in the same menu are enabled only while the preview is shown; fitting persists through pane, image, and tab changes until the next zoom.
- Tool-specific paint.net mouse cursors, including variants for dragging, panning, zooming, and adding to or subtracting from a selection.
- Tools and Palette window buttons at the right of the menu row, highlighted while the window is visible; Ctrl+Shift+click resets position and size.
- Main-window document tab strip on the menu row, to the right of the menu, with independent per-document canvases and a paint.net-inspired icon toolbar/menu/tab icon set.
- Compact floating Tools window uses a tightly spaced two-column reference icon palette with hover tooltips (name, shortcut, and help), including the Zoom magnifying-glass icon.

## Intentional follow-up boundaries

The initial simple-editor implementation does not attempt scanner/WIA acquisition, PDN or codecs requiring external native support, color-profile management, interactive move/resize handles, curve handle editing, multi-shape gradient editing, or a separate History window. These are follow-up features rather than silently broken menu items. The requested layer, anti-aliasing, metrics, brush-hardness, and opacity exclusions remain in force.

## Architecture and proposed layout

```text
LEDGER.md
SpriteEditor.sln
global.json
.gitignore
src/
  SpriteEditor.Core/       # net10.0-windows domain and application services
    Geometry/                  # rectangles, points, selection shapes
    Imaging/                   # RGBA buffer, image document, transforms
    Selection/                 # selection mask and shape operations
    History/                   # undo/redo commands and snapshots
    Palettes/                  # palette model and parsers
    Applications/              # edit/view/image commands (UI-independent)
  SpriteEditor/          # net10.0-windows WinForms presentation
    Program.cs                 # composition root and application startup
    MainForm.cs                # tabbed documents, menus, chrome, and command wiring
    Controls/                  # canvas, document tabs, icons, tools, palette, status bar
    Resources/Tools/           # embedded reference icons for the floating tool palette
    Dialogs/                   # file, resize, canvas, color, and message dialogs
    Infrastructure/            # image codecs and recent-file settings
    Properties/                # project resources if needed
tests/
  SpriteEditor.Core.Tests/ # focused domain/application tests
  SpriteEditor.Tests/      # every tool and the number pad, driven through the real canvas with mouse and keyboard messages; image and palette files
docs/
  <section>/README.md        # plain-English user guide, one page per section, linked from README.md
  images/                    # screenshots used by the guide
setup/
  SpriteEditor.iss         # Windows Inno Setup installer
  Build-Setup.ps1          # Windows-only Release build and ISCC invocation
  README.md                # Windows setup build and installation instructions
```

The core project has no WinForms dependency. The Windows project contains only presentation and platform adapters. The `Program` composition root constructs the core services and injects them into the form.

## Data and behavioral decisions

- Pixels are stored as an `Rgba` value array in row-major order, with `A = 0` representing transparency.
- A document owns its pixel buffer, optional selection mask, file path, and undo/redo history.
- Each document tab owns its canvas and view state. Switching tabs preserves pixels, history, selection, zoom, and pan; the active canvas/editor is the target of shared commands.
- Every committed edit is an undoable command; intermediate mouse-move previews do not create history entries.
- Image transformations replace the buffer atomically and clear or transform the selection according to the operation.
- Zoom is a view concern and never changes pixels. Fit-to-window preserves the previous zoom for the status-bar toggle and uses the full available content rectangle, allowing small images to fill the limiting client dimension.
- The canvas uses nearest-neighbor sampling and integer pixel coordinates; the pixel grid is hidden below 200%. Rulers use pixels only, with labels/ticks every 8 pixels; no inch or centimeter mode exists.
- Palette parsers return a new palette model and report malformed input with useful errors; they do not mutate the document.
- Recent files and palette preferences are stored in per-user application settings, not source control.

## Verification plan

1. Restore, build the solution with the .NET 10 SDK, and resolve all warnings/errors.
2. Run core tests for RGBA pixels, rectangular/elliptical/lasso selections, wand/fill behavior, transforms, undo/redo, and GPL/PAL/COL parsing.
3. Perform a Windows smoke test of startup, New/Open/Save, palette loading, drawing, selection editing, zoom, image transforms, and status-bar updates.
4. Verify excluded features are not exposed as misleading menu items and unsupported formats produce explicit messages.
5. Review the final diff against this ledger and record any intentional follow-up work separately.

### Mutation testing

Stryker.NET (`dotnet-stryker`, pinned in `.config/dotnet-tools.json`) makes small faults in a temporary build of the code and reports the ones no test notices. It doesn't change the source files. Use it to find weak tests; it is not part of the normal build, and there is no score to reach.

1. Close the running app, then run `dotnet tool restore` once from the repository root.
2. Run `dotnet stryker` in `tests/SpriteEditor.Core.Tests` to check the core project, or in `tests/SpriteEditor.Tests` to check the canvas and its tools.
3. Open the HTML report from the `StrykerOutput` folder, which Git ignores.

Each test project has its own `stryker-config.json`. Many surviving faults on the canvas only skip a redraw or a cursor change, so judge each one before adding a test.

## Current status

- [x] Requirements inspected.
- [x] LibreSprite palette behavior checked against the supplied reference.
- [x] Coding standards, scope, architecture, and verification plan recorded.
- [x] Solution and projects created.
- [x] Core implementation completed.
- [x] WinForms presentation completed.
- [x] Solution build completed with zero warnings/errors.
- [x] Roslynator.Analyzers 5.1.1 installed in the core, WinForms, and test projects; analyzer-enabled rebuild and tests passed.
- [x] Solution-wide warnings-as-errors policy added and verified through restore, rebuild, and tests.
- [x] Core automated tests completed (191 tests passing).
- [x] Canvas tests completed for all 19 tools, number pad editing, and image and palette files, covering mouse buttons, modifier keys, selections, undo, and Esc (227 tests passing).
- [x] Windows startup smoke check completed; interactive file/edit smoke testing remains a manual Windows step.
- [x] Multi-document add/switch/close and floating-tool-icon smoke tests completed with a temporary WinForms harness.
- [x] Zoom-to-window initial, repeated-fit, and resize measurements passed.
- [x] ReSharper CLI code analysis completed; all reported warnings and suggestions were resolved (0 findings).
- [x] Floating Tools palette updated with borderless buttons and transparent, centered icon artwork.
- [ ] Machine-wide ReSharper CLI installation requires an elevated session; analysis used the existing per-user CLI.

## Completed continuation — cyclomatic complexity limit

### Requirement and enforcement

- Maximum cyclomatic complexity is **4** in the solution.
- `CodeMetricsConfig.txt` sets the `.NET` analyzer threshold to 4.
- `Directory.Build.props` and `.editorconfig` promote `CA1502` to an error, so exceeding the limit fails the build.
- The rule was verified to fail the initial build on existing methods; refactoring is required rather than suppression.

### Saved refactoring state

- First refactoring batch completed in:
  - `src/SpriteEditor.Core/Imaging/PixelBuffer.cs`
  - `src/SpriteEditor.Core/Imaging/PixelPainter.cs`
  - `src/SpriteEditor.Core/Imaging/Rasterizer.cs`
  - `src/SpriteEditor.Core/History/DocumentSnapshot.cs`
  - `src/SpriteEditor.Core/Imaging/ImageDocument.cs`
  - `src/SpriteEditor.Core/Applications/DocumentEditor.cs`
- The build after that batch reduced the reported violations from **31 methods to 20**, with no new helper-method violations reported.
- Additional refactors completed in:
  - `src/SpriteEditor.Core/Imaging/ImageTransforms.cs` — `Resize`, `CanvasSize`, and move/copy helpers.
  - `src/SpriteEditor.Core/Palettes/PaletteReader.cs` — GPL, PAL, COL, and image-palette helpers.
  - `src/SpriteEditor.Core/Selection/SelectionMask.cs` — predicates, bounds, combine operations, and validation helpers.
  - `src/SpriteEditor.Core/Selection/SelectionShapeSerializer.cs` — serialization and shape/cell deserialization helpers.
- The remaining core and UI refactors were also completed and verified.

### Verification history

- `dotnet build SpriteEditor.sln --no-restore` succeeded with **0 warnings and 0 errors**.
- `dotnet test tests/SpriteEditor.Core.Tests/SpriteEditor.Core.Tests.csproj --no-restore` passed **16/16 tests**.
- `SonarAnalyzer.CSharp` 10.38.0.16364 is installed solution-wide through `Directory.Build.props`.
- The complexity limit remains **4**; no `CA1502` suppressions or threshold changes were introduced.
- The application, tests, and installer are Windows-only. The setup script must be run on Windows with the .NET 10 SDK and Inno Setup.
- The final Windows-only retarget and setup files were not built or run in this Linux environment; their project paths, XML, installer settings, and Release-build command were checked statically.
