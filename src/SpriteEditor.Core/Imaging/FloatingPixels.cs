using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Selection;

namespace SpriteEditor.Core.Imaging;

/// <summary>Pixels that can still be moved over the image they were placed on.</summary>
/// <param name="background">The image before the pixels were placed.</param>
/// <param name="selection">The optional area where the pixels may appear.</param>
/// <param name="pixels">The pixels being placed. Transparent ones leave the background showing.</param>
public sealed class FloatingPixels(
    IReadOnlyPixelBuffer background,
    SelectionMask? selection,
    IReadOnlyPixelBuffer pixels)
{
    private readonly PixelBuffer _background = background.Clone();
    private readonly SelectionMask? _selection = selection;
    private readonly PixelBuffer _pixels = pixels.Clone();

    /// <summary>Gets the area the pixels cover at a location, which may extend beyond the image.</summary>
    /// <param name="location">The image position of the top-left floating pixel.</param>
    /// <returns>The covered area.</returns>
    public PixelRectangle BoundsAt(PixelPoint location) => new(location.X, location.Y, _pixels.Width, _pixels.Height);

    /// <summary>Draws the floating pixels over a copy of the background.</summary>
    /// <param name="location">The image position of the top-left floating pixel.</param>
    /// <returns>The combined image.</returns>
    public PixelBuffer ComposeAt(PixelPoint location)
    {
        PixelBuffer result = _background.Clone();
        for (int index = 0; index < _pixels.Length; index++)
        {
            var offset = new PixelPoint(index % _pixels.Width, index / _pixels.Width);
            Place(result, location.Offset(offset.X, offset.Y), _pixels[offset.X, offset.Y]);
        }

        return result;
    }

    private void Place(PixelBuffer result, PixelPoint destination, Rgba colour)
    {
        if (colour.A > 0 && result.Contains(destination) && IsAllowed(destination))
        {
            result[destination.X, destination.Y] = colour;
        }
    }

    private bool IsAllowed(PixelPoint point) => _selection is null || _selection.Contains(point);
}
