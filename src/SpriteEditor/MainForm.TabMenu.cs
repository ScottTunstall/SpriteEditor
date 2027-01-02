using System.Diagnostics;
using SpriteEditor.Controls;

namespace SpriteEditor;

public sealed partial class MainForm
{
    private readonly ContextMenuStrip _tabMenu = new();
    private ToolStripMenuItem _tabNameItem = null!;
    private ToolStripMenuItem _copyPathItem = null!;
    private ToolStripMenuItem _openFolderItem = null!;
    private DocumentTab? _menuTab;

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
            TabMenuItem("&Save", "Ctrl+S", AppIcons.SaveImage, tab => SaveTab(tab, SaveCurrent)),
            TabMenuItem("Save &As...", "Ctrl+Shift+S", AppIcons.SaveImage, tab => SaveTab(tab, SaveCurrentAs)),
            new ToolStripSeparator(),
            TabMenuItem("C&lose", "Ctrl+W", AppIcons.Document, CloseTab));
    }

    // The shortcuts are only shown here; the File menu handles them for the active tab.
    private ToolStripMenuItem TabMenuItem(string text, string shortcut, string imageKey, Action<DocumentTab> command)
    {
        ToolStripMenuItem item = MenuItem(text, Keys.None, (_, _) => RunTabCommand(command), imageKey);
        item.ShortcutKeyDisplayString = shortcut;
        return item;
    }

    private void RunTabCommand(Action<DocumentTab> command)
    {
        if (_menuTab is { } tab)
        {
            command(tab);
        }
    }

    /// <summary>Shows the menu for the tab that was right-clicked.</summary>
    /// <param name="sender">The tab control that raised the event.</param>
    /// <param name="e">The mouse event data.</param>
    private void OnDocumentTabsMouseUp(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Right || _documentTabs.GetTabAt(e.Location)?.Tag is not DocumentTab tab)
        {
            return;
        }

        _menuTab = tab;
        _tabNameItem.Text = GetTabName(tab).Replace("&", "&&", StringComparison.Ordinal);
        _copyPathItem.Enabled = tab.Document.FilePath is not null;
        _openFolderItem.Enabled = tab.Document.FilePath is not null;
        _tabMenu.Show(_documentTabs, e.Location);
    }

    private void CopyTabPath()
    {
        if (_menuTab?.Document.FilePath is { } path)
        {
            RunUiAction(() => Clipboard.SetText(path));
        }
    }

    private void OpenTabFolder()
    {
        if (_menuTab?.Document.FilePath is { } path)
        {
            string explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
            RunUiAction(() => Process.Start(explorer, $"/select,\"{path}\"").Dispose());
        }
    }

    // Saving works on the active document, so show the tab while it saves and then go back.
    private void SaveTab(DocumentTab tab, Func<bool> save)
    {
        DocumentTab? original = ActiveTab;
        SelectDocumentTab(tab);
        save();
        RestoreOriginalTab(original);
    }
}
