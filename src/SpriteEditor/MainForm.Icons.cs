using SpriteEditor.Controls;

namespace SpriteEditor;

public sealed partial class MainForm
{
    private void BuildToolBar()
    {
        _undoButton = ToolButton("Undo", AppIcons.Undo, (_, _) => RunUiAction(ActiveCanvas.Document.Undo));
        _redoButton = ToolButton("Redo", AppIcons.Redo, (_, _) => RunUiAction(ActiveCanvas.Document.Redo));
        _toolBar.Items.AddRange(
            ToolButton("New image", AppIcons.NewImage, (_, _) => NewImage()),
            ToolButton("Open image", AppIcons.OpenImage, (_, _) => Files.Open()),
            ToolButton("Save", AppIcons.SaveImage, (_, _) => Files.Save(Workspace.Active)),
            ToolButton("Save all", AppIcons.SaveAll, (_, _) => Files.SaveAll()),
            new ToolStripSeparator(),
            _undoButton,
            _redoButton,
            new ToolStripSeparator(),
            ToolButton("Cut", AppIcons.Cut, (_, _) => Cut()),
            ToolButton("Copy", AppIcons.Copy, (_, _) => Copy()),
            ToolButton("Paste", AppIcons.Paste, (_, _) => Paste())
        );
    }

    private static ToolStripButton ToolButton(string text, string imageKey, EventHandler handler)
    {
        var button = new ToolStripButton
        {
            Name = $"tool-{imageKey}",
            Text = text,
            ToolTipText = text,
            ImageKey = imageKey,
            DisplayStyle = ToolStripItemDisplayStyle.Image,
            AutoSize = false,
            Width = 28
        };
        button.Click += handler;
        return button;
    }
}
