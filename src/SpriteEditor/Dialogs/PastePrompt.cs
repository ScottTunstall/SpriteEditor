using SpriteEditor.Core.Imaging;
using SpriteEditor.Core.Palettes;

namespace SpriteEditor.Dialogs;

/// <summary>One way to fit a pasted image to a palette.</summary>
/// <param name="Name">The name of the choice.</param>
/// <param name="Description">What the choice does, including how many colors fit.</param>
/// <param name="Palette">The palette that results from the choice.</param>
/// <param name="IsAvailable">Whether the choice would make any difference.</param>
public sealed record PasteOption(string Name, string Description, ColorPalette Palette, bool IsAvailable);

/// <summary>Asks what to do with pasted colors that the palette lacks.</summary>
public static class PastePrompt
{
    /// <summary>Shows the question and waits for an answer.</summary>
    /// <param name="owner">The window that owns the question.</param>
    /// <param name="options">The choices to offer.</param>
    /// <returns>The palette to paste with, or null to cancel.</returns>
    public static ColorPalette? Show(IWin32Window owner, IReadOnlyList<PasteOption> options)
    {
        Dictionary<TaskDialogButton, ColorPalette> palettes = options.ToDictionary(CreateButton, option => option.Palette);
        var page = new TaskDialogPage
        {
            Caption = "Paste",
            Text = "The palette is different. Would you like to remap the image being pasted, " +
                   "try to merge the palette into unused palette entries, or extend the palette?",
            Icon = TaskDialogIcon.Information,
            AllowCancel = true,
            SizeToContent = true
        };
        foreach (TaskDialogButton button in palettes.Keys)
        {
            page.Buttons.Add(button);
        }

        page.Buttons.Add(TaskDialogButton.Cancel);
        return palettes.GetValueOrDefault(TaskDialog.ShowDialog(owner, page));
    }

    private static TaskDialogButton CreateButton(PasteOption option) =>
        new TaskDialogCommandLinkButton(option.Name, option.Description) { Enabled = option.IsAvailable };

    /// <summary>Works out the choices for a pasted image.</summary>
    /// <param name="palette">The palette of the image being edited.</param>
    /// <param name="image">The image being edited.</param>
    /// <param name="pasted">The image being pasted.</param>
    /// <returns>The remap, merge, and extend choices, in that order.</returns>
    public static IReadOnlyList<PasteOption> CreateOptions(ColorPalette palette, IReadOnlyPixelBuffer image, IReadOnlyPixelBuffer pasted)
    {
        ArgumentNullException.ThrowIfNull(palette);
        int missing = palette.FindMissingColors(pasted).Count;
        return
        [
            new PasteOption("&Remap", "Changes the pasted image to the closest colors in the palette.", palette, true),
            CreateOption(
                "&Merge",
                "Puts new colors in palette entries that aren't used.",
                "Every palette entry is in use.",
                PaletteMerger.Merge(palette, image, pasted),
                pasted,
                missing),
            CreateOption(
                "&Extend",
                "Adds new colors to the end of the palette.",
                "The palette is full.",
                PaletteMerger.Extend(palette, pasted),
                pasted,
                missing)
        ];
    }

    private static PasteOption CreateOption(
        string name,
        string action,
        string noRoom,
        ColorPalette palette,
        IReadOnlyPixelBuffer pasted,
        int missing)
    {
        int fitted = missing - palette.FindMissingColors(pasted).Count;
        string result = fitted == missing
            ? $"{action} New colors: {missing}."
            : $"{action} Only {fitted} of {missing} fit; the rest change to the closest colors.";
        return new PasteOption(name, fitted == 0 ? noRoom : result, palette, fitted > 0);
    }
}
