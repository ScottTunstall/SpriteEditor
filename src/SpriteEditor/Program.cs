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
        var editor = new DocumentEditor(document);
        using var form = new MainForm(document, editor);
        Application.Run(form);
    }
}
