using System.Diagnostics;
using SpriteEditor.Controls;
using SpriteEditor.Documents;

namespace SpriteEditor;

public sealed partial class MainForm
{
    private readonly ContextMenuStrip _tabMenu = new();
    private ToolStripMenuItem _tabNameItem = null!;
    private ToolStripMenuItem _copyPathItem = null!;
    private ToolStripMenuItem _openFolderItem = null!;
    private DocumentSession? _menuSession;

    private void BuildTabMenu()
    {
        _tabMenu.ImageList = _icons;
        _tabNameItem = new ToolStripMenuItem { Enabled = false };
        _copyPathItem = MenuItem("&Copy Path", Keys.None, (_, _) => CopyTabPath(), AppIcons.Copy);
        _openFolderItem = MenuItem("&Open Containing Folder", Keys.None, (_, _) => OpenTabFolder(), AppIcons.OpenImage);
        _tabMenu.Items.AddRange(
            _tabNameItem,
            new ToolStripSeparator(),
            _copyPathItem,
            _openFolderItem,
            new ToolStripSeparator(),
            TabMenuItem("&Save", "Ctrl+S", AppIcons.SaveImage, session => Files.Save(session)),
            TabMenuItem("Save &As...", "Ctrl+Shift+S", AppIcons.SaveImage, session => Files.SaveAs(session)),
            new ToolStripSeparator(),
            TabMenuItem("C&lose", "Ctrl+W", AppIcons.Document, Files.Close));
    }

    // The shortcuts are only shown here; the File menu handles them for the active tab.
    private ToolStripMenuItem TabMenuItem(string text, string shortcut, string imageKey, Action<DocumentSession> command)
    {
        ToolStripMenuItem item = MenuItem(text, Keys.None, (_, _) => RunTabCommand(command), imageKey);
        item.ShortcutKeyDisplayString = shortcut;
        return item;
    }

    private void RunTabCommand(Action<DocumentSession> command)
    {
        if (_menuSession is { } session)
        {
            command(session);
        }
    }

    /// <summary>Shows the menu for the tab that was right-clicked.</summary>
    /// <param name="sender">The tab control that raised the event.</param>
    /// <param name="e">The mouse event data.</param>
    private void OnDocumentTabsMouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Right || _documentTabs.GetTabAt(e.Location)?.Tag is not DocumentSession session)
        {
            return;
        }

        _menuSession = session;
        _tabNameItem.Text = session.Name.Replace("&", "&&", StringComparison.Ordinal);
        _copyPathItem.Enabled = session.Document.FilePath is not null;
        _openFolderItem.Enabled = session.Document.FilePath is not null;
        _tabMenu.Show(_documentTabs, e.Location);
    }

    private void CopyTabPath()
    {
        if (_menuSession?.Document.FilePath is { } path)
        {
            RunUiAction(() => Clipboard.SetText(path));
        }
    }

    private void OpenTabFolder()
    {
        if (_menuSession?.Document.FilePath is { } path)
        {
            string explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
            RunUiAction(() => Process.Start(explorer, $"/select,\"{path}\"").Dispose());
        }
    }
}
