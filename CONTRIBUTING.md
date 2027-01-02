# Contributing

How SpriteEditor is built, organised, and tested. See [REQUIREMENTS.md](REQUIREMENTS.md) for what it should do and [LEDGER.md](LEDGER.md) for what is left to do.

## Build and test

You need Windows and the .NET 10 SDK.

```
dotnet build SpriteEditor.sln
dotnet test SpriteEditor.sln
dotnet run --project src/SpriteEditor
```

GitHub Actions runs the same build and tests on Windows for every push to `main` and every pull request (`.github/workflows/build.yml`). See [setup/README.md](setup/README.md) for the installer.

When a feature changes, update its page in `docs/` as well as [REQUIREMENTS.md](REQUIREMENTS.md). The guide is for people who don't program, so keep it in plain English.

## Architecture

```text
src/
  SpriteEditor.Core/       # net10.0: everything that does not need a window
    Geometry/                  # points and rectangles
    Imaging/                   # pixel buffers, the image document, painting, transforms
    Selection/                 # selection masks and shapes
    History/                   # transactions, snapshots, undo and redo
    Palettes/                  # palette model, readers, and writers
    Applications/              # one-step editing commands (DocumentEditor) and text entry
    Tools/                     # edits made by dragging: one DragEdit class for each kind
  SpriteEditor/            # net10.0-windows: Windows Forms
    Program.cs                 # composition root
    MainForm*.cs               # layout, menus, shortcuts, and wiring
    Documents/                 # open images: tabs, files, palettes, and remembered views
    Controls/                  # canvas, tool controller, tabs, tools, palette, status bar
    Dialogs/                   # questions and messages, behind IEditorDialogs
    Infrastructure/            # image files, clipboard, printing, settings
    Resources/                 # icons and cursors
tests/
  SpriteEditor.Core.Tests/ # the core project on its own
  SpriteEditor.Tests/      # the real canvas driven by mouse and keyboard messages, the main window with fake dialogs, and files
docs/                      # user guide, one page for each section, linked from README.md
setup/                     # Windows installer
```

The core project has no reference to Windows Forms and targets plain `net10.0`, so the compiler keeps the two apart. Where a change belongs:

| Change | Place |
|---|---|
| A command that acts at once, such as a flip | `DocumentEditor` |
| A tool that works by dragging | A `DragEdit` class, created in `CanvasToolController` |
| Zoom, panning, or how the image is drawn | `CanvasControl` |
| What happens to tabs | `DocumentWorkspace` |
| Opening, saving, and closing | `DocumentFiles` |
| Which palette an image gets | `DocumentPalettes` |
| What is remembered about how an image file was shown | `DocumentViews` |
| A new question or message | `IEditorDialogs`, `EditorDialogs`, and `FakeDialogs` in the tests |

### Design decisions

- Pixels are stored as an `Rgba` value array in row-major order, with `A = 0` representing transparency.
- A document owns its pixel buffer, optional selection mask, file path, and undo/redo history.
- Each document tab owns its canvas and view state. Switching tabs preserves pixels, history, selection, zoom, pan, the tool settings (`ToolOptions`), and how the preview shows the image (`PreviewState`), but the selected tool is the same for every image; the active canvas/editor is the target of shared commands.
- Every committed edit is an undoable command. A transaction works on a copy, and the document changes and raises its events only when it is committed, so nothing can see or save a half-finished edit.
- Every drag is a `DragEdit`, which holds a preview and commits it once, on release. The canvas draws the preview in place of the document. Cancelling forgets the preview, and so does any other change to the document, because the preview is based on the image as it was.
- Undo steps share pixels and selections that did not change, and the oldest are dropped past 100 steps or 256 MB per document.
- Image transformations replace the buffer atomically and clear or transform the selection according to the operation.
- Zoom is a view concern and never changes pixels. Fit-to-window preserves the previous zoom for the status-bar toggle and uses the full available content rectangle, allowing small images to fill the limiting client dimension.
- The canvas uses nearest-neighbour sampling and integer pixel coordinates; the pixel grid is hidden below 200%. Rulers use pixels only, with labels/ticks every 8 pixels; no inch or centimetre mode exists.
- Palette parsers return a new palette model and report malformed input with useful errors; they do not mutate the document.
- Recent files, palette preferences, and the view of each image file are stored in per-user application settings, not source control.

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
- Use “tell, don't ask”: commands and domain services mutate state and raise events; the UI observes state instead of reaching into pixel buffers to coordinate behaviour. `ImageDocument.Pixels` is read-only, so a transaction is the only way to change an image.
- Favour principle of least surprise: standard shortcuts, clear enabled states, predictable selection behaviour, nearest-neighbour display, and explicit errors for unsupported files.
- Keep pixel operations deterministic and testable. Use integer pixel coordinates and RGBA values; no hidden anti-aliasing or colour blending.
- Validate file sizes, dimensions, palette entries, and user input at boundaries. Never silently truncate or overflow.
- Dispose GDI+ images, streams, and WinForms resources deterministically. Do not keep file handles open after an operation.
- Keep UI event handlers thin. Put editing behaviour in application/domain services and keep dialogs limited to presentation.
- Add focused tests for pixel operations, selections, history, transformations, palette parsing, and main-window workflows. Build and run the tests before considering a change complete.
- Do not commit build outputs, user documents, settings, or temporary files.
- Keep cyclomatic complexity at **4** or less for every method. `CodeMetricsConfig.txt` sets the limit and `CA1502` enforces it, so going over fails the build. Refactor instead of suppressing it.

## Mutation testing

Stryker.NET (`dotnet-stryker`, pinned in `.config/dotnet-tools.json`) makes small faults in a temporary build of the code and reports the ones no test notices. It doesn't change the source files. Use it to find weak tests; it is not part of the normal build, and there is no score to reach.

1. Close the running app, then run `dotnet tool restore` once from the repository root.
2. Run `dotnet stryker` in `tests/SpriteEditor.Core.Tests` to check the core project, or in `tests/SpriteEditor.Tests` to check the canvas and its tools.
3. Open the HTML report from the `StrykerOutput` folder, which Git ignores.

Each test project has its own `stryker-config.json`. Many surviving faults on the canvas only skip a redraw or a cursor change, so judge each one before adding a test.
