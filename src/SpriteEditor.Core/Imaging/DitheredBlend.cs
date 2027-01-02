using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Palettes;

namespace SpriteEditor.Core.Imaging;

/// <summary>Blends two colours by mixing dots of palette colours, as pixel artists do.</summary>
internal sealed class DitheredBlend
{
    private const int PatternSize = 4;
    private const int DotCount = PatternSize * PatternSize;

    // How far a colour may stray from the straight path between the two ends, as a fraction of that path.
    // Farther colours, such as brown between black and white, would show up as stray dots.
    private const double MaximumStray = 0.125;

    // The order in which the dots of each 4x4 square change colour. It keeps them evenly spread out.
    private static readonly int[] DotOrder = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5];

    private readonly Stop[] _stops;

    /// <summary>Chooses the palette colours that the blend passes through.</summary>
    /// <param name="first">The colour at the start of the blend.</param>
    /// <param name="second">The colour at the end of the blend.</param>
    /// <param name="palette">The colours that may be used.</param>
    public DitheredBlend(Rgba first, Rgba second, ColourPalette palette)
    {
        Rgba start = palette.GetClosest(first);
        Rgba end = palette.GetClosest(second);
        _stops = [new Stop(0, start), .. FindColoursBetween(start, end, palette), new Stop(1, end)];
    }

    /// <summary>Finds the colour of one pixel.</summary>
    /// <param name="point">The pixel, which decides its place in the pattern.</param>
    /// <param name="amount">How far the pixel is through the blend, from 0 to 1.</param>
    /// <returns>A palette colour or transparent.</returns>
    public Rgba GetColour(PixelPoint point, double amount)
    {
        int index = Array.FindLastIndex(_stops, stop => stop.Position <= amount);
        Stop from = _stops[index];
        if (index == _stops.Length - 1)
        {
            return from.Colour;
        }

        Stop to = _stops[index + 1];
        double share = (amount - from.Position) / (to.Position - from.Position);
        int dot = DotOrder[point.Y % PatternSize * PatternSize + point.X % PatternSize];
        return share * DotCount > dot + 0.5 ? to.Colour : from.Colour;
    }

    private static IEnumerable<Stop> FindColoursBetween(Rgba start, Rgba end, ColourPalette palette) =>
        !HasPath(start, end)
            ? []
            : palette.Entries
                .Select(entry => entry.Colour)
                .Where(colour => colour.A > 0)
                .Distinct()
                .Select(colour => new Stop(GetPosition(start, end, colour), colour))
                .Where(stop => IsNearPath(start, end, stop))
                .OrderBy(stop => stop.Position);

    // Nothing lies between a colour and transparent, so those two are mixed directly.
    private static bool HasPath(Rgba start, Rgba end) => start.A > 0 && end.A > 0 && start != end;

    // The place on the straight path from start to end that is nearest to the colour.
    private static double GetPosition(Rgba start, Rgba end, Rgba colour)
    {
        int red = end.R - start.R;
        int green = end.G - start.G;
        int blue = end.B - start.B;
        double along = (colour.R - start.R) * red + (colour.G - start.G) * green + (colour.B - start.B) * blue;
        return along / (red * red + green * green + blue * blue);
    }

    private static bool IsNearPath(Rgba start, Rgba end, Stop stop)
    {
        double red = start.R + (end.R - start.R) * stop.Position - stop.Colour.R;
        double green = start.G + (end.G - start.G) * stop.Position - stop.Colour.G;
        double blue = start.B + (end.B - start.B) * stop.Position - stop.Colour.B;
        double stray = Math.Sqrt(red * red + green * green + blue * blue);
        return stop.Position is > 0 and < 1 && stray <= MaximumStray * Math.Sqrt(start.GetSquaredDistance(end));
    }

    private readonly record struct Stop(double Position, Rgba Colour);
}
