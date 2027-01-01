using SpriteEditor.Core.Applications;
using SpriteEditor.Core.Imaging;

namespace SpriteEditor;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        var document = new ImageDocument(32, 32, Rgba.White);
        using var form = new MainForm(document, new DocumentEditorFactory());
        Application.Run(form);
    }
}
