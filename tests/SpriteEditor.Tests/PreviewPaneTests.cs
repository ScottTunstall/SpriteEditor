using SpriteEditor.Controls;
using SpriteEditor.Core.Imaging;

namespace SpriteEditor.Tests;

/// <summary>Tests the transparency controls above the preview.</summary>
public sealed class PreviewPaneTests : IDisposable
{
    private static readonly Color Checkerboard = Color.FromArgb(238, 238, 238);

    private readonly FakeDialogs _dialogs = new();

    // The left half is transparent and the right half is red.
    private readonly CanvasDriver _driver = new("____RRRR", "____RRRR", "____RRRR", "____RRRR");
    private readonly PreviewState _state = new();
    private readonly PreviewPane _pane;

    /// <summary>Creates a preview of a picture that is partly transparent.</summary>
    public PreviewPaneTests()
    {
        _pane = new PreviewPane(_dialogs) { Size = new Size(400, 200) };
        _pane.CreateControl();
        _pane.SetCanvas(_driver.Canvas, _state);
    }

    private PreviewSurface Surface => _pane.Controls.OfType<PreviewSurface>().Single();
    private ToolStrip Bar => _pane.Controls.OfType<ToolStrip>().Single();
    private CheckBox Transparency =>
        (CheckBox)Bar.Items.OfType<ToolStripControlHost>().Single(host => host.Control is CheckBox).Control;
    private string? ZoomText => Bar.Items.Cast<ToolStripItem>().Single(item => item.AccessibleName == "Back to actual size").Text;
    private ToolStripItem Swatch => Bar.Items.Cast<ToolStripItem>().Single(item => item.AccessibleName == "Background colour");

    /// <summary>Releases the preview and its canvas.</summary>
    public void Dispose()
    {
        _pane.Dispose();
        _driver.Dispose();
    }

    /// <summary>Verifies that the preview starts with the usual checkerboard and no colour to choose.</summary>
    [Fact]
    public void Should_ShowCheckerboard_When_TransparencyIsOn()
    {
        // act
        (Color left, Color right) = CapturePixels();

        // assert
        Assert.True(Transparency.Checked);
        Assert.False(Swatch.Available);
        Assert.Equal((Checkerboard.ToArgb(), Color.Red.ToArgb()), (left.ToArgb(), right.ToArgb()));
    }

    /// <summary>Verifies that a solid colour replaces only the transparent pixels, and can then be changed.</summary>
    [Fact]
    public void Should_ShowSolidColour_When_TransparencyIsOff()
    {
        // act
        Transparency.Checked = false;

        // assert
        (Color left, Color right) = CapturePixels();
        Assert.True(Swatch.Available);
        Assert.Equal((Color.Black.ToArgb(), Color.Red.ToArgb()), (left.ToArgb(), right.ToArgb()));
    }

    /// <summary>Verifies that the chosen colour appears in the preview and nowhere else.</summary>
    [Fact]
    public void Should_ChangeOnlyPreview_When_ColourIsChosen()
    {
        // arrange
        Transparency.Checked = false;
        _dialogs.NewColour = new Rgba(10, 120, 30, 255);
        int completed = 0;
        _pane.ChoiceCompleted += (_, _) => completed++;

        // act
        Swatch.PerformClick();

        // assert
        (Color left, Color right) = CapturePixels();
        Assert.Equal((Color.FromArgb(10, 120, 30).ToArgb(), Color.Red.ToArgb()), (left.ToArgb(), right.ToArgb()));
        Assert.Equal(1, completed);
        Assert.Equal(["____RRRR", "____RRRR", "____RRRR", "____RRRR"], _driver.Picture);
        Assert.False(_driver.Document.IsDirty);
        using Bitmap canvas = _driver.Capture();
        Assert.Equal(Checkerboard.ToArgb(), canvas.GetPixel(3, 3).ToArgb());
    }

    /// <summary>Verifies that cancelling the colour picker keeps the present colour.</summary>
    [Fact]
    public void Should_KeepColour_When_ColourPickerIsCanceled()
    {
        // arrange
        Transparency.Checked = false;
        _dialogs.NewColour = CanvasDriver.Blue;
        Swatch.PerformClick();
        _dialogs.NewColour = null;

        // act
        Swatch.PerformClick();

        // assert
        Assert.Equal(["colour?", "colour?"], _dialogs.Asked);
        Assert.Equal(Color.Blue.ToArgb(), CapturePixels().Left.ToArgb());
    }

    /// <summary>Verifies that the checkerboard comes back, and that the chosen colour is kept for next time.</summary>
    [Fact]
    public void Should_RememberColour_When_TransparencyIsTurnedOnAndOff()
    {
        // arrange
        Transparency.Checked = false;
        _dialogs.NewColour = CanvasDriver.Blue;
        Swatch.PerformClick();

        // act
        Transparency.Checked = true;
        Color on = CapturePixels().Left;
        Transparency.Checked = false;
        Color off = CapturePixels().Left;

        // assert
        Assert.Equal((Checkerboard.ToArgb(), Color.Blue.ToArgb()), (on.ToArgb(), off.ToArgb()));
    }

    /// <summary>Verifies that each image keeps its own preview settings, whatever is done to another one.</summary>
    [Fact]
    public void Should_RestoreEverySetting_When_ReturningToImage()
    {
        // arrange
        using var other = new CanvasDriver("____BBBB", "____BBBB", "____BBBB", "____BBBB");
        var otherState = new PreviewState();
        _pane.ZoomIn();
        Transparency.Checked = false;
        _dialogs.NewColour = CanvasDriver.Blue;
        Swatch.PerformClick();
        int completed = 0;
        _pane.ChoiceCompleted += (_, _) => completed++;

        // act
        _pane.SetCanvas(other.Canvas, otherState);
        (string? Zoom, bool Transparent, bool Swatch) fresh = (ZoomText, Transparency.Checked, Swatch.Available);
        int completedBySwitching = completed;
        _pane.ZoomIn();
        _pane.ZoomIn();
        Transparency.Checked = false;
        _dialogs.NewColour = CanvasDriver.Red;
        Swatch.PerformClick();
        Transparency.Checked = true;
        completed = 0;
        _pane.SetCanvas(_driver.Canvas, _state);

        // assert
        Assert.Equal(("100%", true, false), fresh);
        Assert.Equal((0, 0), (completedBySwitching, completed));
        Assert.Equal(("200%", false, true), (ZoomText, Transparency.Checked, Swatch.Available));
        Assert.Equal(Color.Blue.ToArgb(), _state.Background.ToArgb());
        Assert.Equal(Color.Blue.ToArgb(), CaptureImagePixel(16, 8).ToArgb());
        _pane.SetCanvas(other.Canvas, otherState);
        Assert.Equal(("300%", true), (ZoomText, Transparency.Checked));
        Assert.Equal(Color.Red.ToArgb(), otherState.Background.ToArgb());
    }

    /// <summary>Verifies that fitting one image to the window leaves the others at their own zoom.</summary>
    [Fact]
    public void Should_KeepFitToOneImage_When_SwitchingImages()
    {
        // arrange
        using var other = new CanvasDriver("RR", "RR");
        _pane.FitToWindow();
        string? fitted = ZoomText;

        // act
        _pane.SetCanvas(other.Canvas, new PreviewState());
        string? actual = ZoomText;
        _pane.Width += 100;
        _pane.SetCanvas(_driver.Canvas, _state);

        // assert
        Assert.NotEqual("100%", fitted);
        Assert.Equal("100%", actual);
        Assert.True(_state.FitActive);
        Assert.Equal(Math.Min((Surface.ClientSize.Width - 2) / 8.0, (Surface.ClientSize.Height - 2) / 4.0), _state.Zoom, 6);
    }

    /// <summary>Verifies that the preview returns to the same part of a large image.</summary>
    [Fact]
    public void Should_RestoreScrollPosition_When_ReturningToImage()
    {
        // arrange
        using var other = new CanvasDriver("RR", "RR");
        while (_state.Zoom < 64)
        {
            _pane.ZoomIn();
        }

        Surface.AutoScrollPosition = new Point(50, 20);
        Point before = Surface.AutoScrollPosition;

        // act
        _pane.SetCanvas(other.Canvas, new PreviewState());
        Point onOther = Surface.AutoScrollPosition;
        _pane.SetCanvas(_driver.Canvas, _state);

        // assert
        Assert.Equal(new Point(-50, -20), before);
        Assert.Equal(Point.Empty, onOther);
        Assert.Equal(before, Surface.AutoScrollPosition);
    }

    private Color CaptureImagePixel(int imageWidth, int imageHeight)
    {
        PreviewSurface surface = Surface;
        using var bitmap = new Bitmap(surface.Width, surface.Height);
        surface.DrawToBitmap(bitmap, surface.ClientRectangle);
        return bitmap.GetPixel((surface.ClientSize.Width - imageWidth) / 2, (surface.ClientSize.Height - imageHeight) / 2);
    }

    // Reads the first pixel of the image, which is transparent, and the last one, which is red.
    private (Color Left, Color Right) CapturePixels()
    {
        PreviewSurface surface = Surface;
        using var bitmap = new Bitmap(surface.Width, surface.Height);
        surface.DrawToBitmap(bitmap, surface.ClientRectangle);
        int x = (surface.ClientSize.Width - 8) / 2;
        int y = (surface.ClientSize.Height - 4) / 2;
        return (bitmap.GetPixel(x, y), bitmap.GetPixel(x + 7, y));
    }
}
