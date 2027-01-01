using SpriteEditor.Controls;
using SpriteEditor.Dialogs;
using SpriteEditor.Infrastructure;

namespace SpriteEditor;

public sealed partial class MainForm
{
    private void ShowText(TextRequestedEventArgs args)
    {
        using var dialog = new TextInputDialog();
        if (dialog.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dialog.TextContent))
        {
            return;
        }

        string content = dialog.TextContent;
        string fontFamily = dialog.FontFamily;
        float fontSize = dialog.FontSize;
        FontStyle fontStyle = dialog.TextFontStyle;
        RunUiAction(() =>
        {
            var text = TextRasterizer.Render(
                content,
                fontFamily,
                fontSize,
                fontStyle,
                args.Secondary ? _canvas.SecondaryColor : _canvas.PrimaryColor);
            _editor.Paste(text, args.Location);
        });
    }
}
