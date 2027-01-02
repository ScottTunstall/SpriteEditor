using SpriteEditor.Controls;

namespace SpriteEditor;

public sealed partial class MainForm
{
    private void BuildToolBar()
    {
        _undoButton = ToolButton("Undo", "Ctrl+Z", AppIcons.Undo, (_, _) => RunUiAction(ActiveCanvas.Document.Undo));
        _redoButton = ToolButton("Redo", "Ctrl+Y", AppIcons.Redo, (_, _) => RunUiAction(ActiveCanvas.Document.Redo));
        _toolBar.Items.AddRange(
            ToolButton("New image", "Ctrl+N", AppIcons.NewImage, (_, _) => NewImage()),
            ToolButton("Open image", "Ctrl+O", AppIcons.OpenImage, (_, _) => Files.Open()),
            ToolButton("Save", "Ctrl+S", AppIcons.SaveImage, (_, _) => Files.Save(Workspace.Active)),
            ToolButton("Save all", "Ctrl+Alt+S", AppIcons.SaveAll, (_, _) => Files.SaveAll()),
            new ToolStripSeparator(),
            _undoButton,
            _redoButton,
            new ToolStripSeparator(),
            ToolButton("Cut", "Ctrl+X", AppIcons.Cut, (_, _) => Cut()),
            ToolButton("Copy", "Ctrl+C", AppIcons.Copy, (_, _) => Copy()),
            ToolButton("Paste", "Ctrl+V", AppIcons.Paste, (_, _) => Paste())
        );
    }

    private static ToolStripButton ToolButton(string text, string shortcut, string imageKey, EventHandler handler)
    {
        var button = new ToolStripButton
        {
            Name = $"tool-{imageKey}",
            Text = text,
            ToolTipText = $"{text} ({shortcut})",
            ImageKey = imageKey,
            DisplayStyle = ToolStripItemDisplayStyle.Image,
            AutoSize = false,
            Width = 28
        };
        button.Click += handler;
        return button;
    }
}
