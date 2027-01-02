# SpriteEditor — Status and roadmap

What is left to do. Finished work is in the Git history.

- [REQUIREMENTS.md](REQUIREMENTS.md): what the program does, and what it deliberately doesn't
- [CONTRIBUTING.md](CONTRIBUTING.md): architecture, coding standards, and testing

## Status

Everything in the requirements is implemented. The build has no warnings, and the tests cover the core, all 19 tools, number pad editing, image and palette files, and opening, saving, and closing images in the main window.

## To do

- [ ] Run the core tests on Linux as well. The project no longer needs Windows, but a few of its tests use `C:\` paths.
- [ ] Move zoom, pan, and fit calculations out of `CanvasControl`, which is still the largest class.
- [ ] Decide whether `IDocumentEditorFactory` earns its place. It follows the factory rule in the coding standards, but has one implementation and returns a concrete class.

## Before a release

The tests don't cover these, so check them by hand on Windows:

1. Startup, and the New, Open, Save, and Print dialogs.
2. Cut, copy, and paste, within SpriteEditor and with another program.
3. The Tools and Palette windows, the preview pane, and keyboard shortcuts.
4. The installer, built with `setup/Build-Setup.ps1`.
