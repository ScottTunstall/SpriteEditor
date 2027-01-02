using SpriteEditor.Core.Geometry;
using SpriteEditor.Core.Palettes;

namespace SpriteEditor.Core.Imaging;

/// <summary>Blends two colors by mixing dots of palette colors, as pixel artists do.</summary>
internal sealed class DitheredBlend
{
    private const int PatternSize = 4;
    private const int DotCount = PatternSize * PatternSize;

    // How far a color may stray from the straight path between the two ends, as a fraction of that path.
    // Farther colors, such as brown between black and white, would show up as stray dots.
    private const double MaximumStray = 0.125;

    // The order in which the dots of each 4x4 square change color. It keeps them evenly spread out.
    private static readonly int[] DotOrder = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5];

    private readonly Stop[] _stops;

    /// <summary>Chooses the palette colors that the blend passes through.</summary>
    /// <param name="first">The color at the start of the blend.</param>
    /// <param name="second">The color at the end of the blend.</param>
    /// <param name="palette">The colors that may be used.</param>
    public DitheredBlend(Rgba first, Rgba second, ColorPalette palette)
    {
        Rgba start = palette.GetClosest(first);
        Rgba end = palette.GetClosest(second);
        _stops = [new Stop(0, start), .. FindColorsBetween(start, end, palette), new Stop(1, end)];
    }

    /// <summary>Finds the color of one pixel.</summary>
    /// <param name="point">The pixel, which decides its place in the pattern.</param>
    /// <param name="amount">How far the pixel is through the blend, from 0 to 1.</param>
    /// <returns>A palette color or transparent.</returns>
    public Rgba GetColor(PixelPoint point, double amount)
    {
        int index = Array.FindLastIndex(_stops, stop => stop.Position <= amount);
        Stop from = _stops[index];
        if (index == _stops.Length - 1)
        {
            return from.Color;
        }

        Stop to = _stops[index + 1];
        double share = (amount - from.Position) / (to.Position - from.Position);
        int dot = DotOrder[point.Y % PatternSize * PatternSize + point.X % PatternSize];
        return share * DotCount > dot + 0.5 ? to.Color : from.Color;
    }

    private static IEnumerable<Stop> FindColorsBetween(Rgba start, Rgba end, ColorPalette palette) =>
        !HasPath(start, end)
            ? []
            : palette.Entries
                .Select(entry => entry.Color)
                .Where(color => color.A > 0)
                .Distinct()
                .Select(color => new Stop(GetPosition(start, end, color), color))
                .Where(stop => IsNearPath(start, end, stop))
                .OrderBy(stop => stop.Position);

    // Nothing lies between a color and transparent, so those two are mixed directly.
    private static bool HasPath(Rgba start, Rgba end) => start.A > 0 && end.A > 0 && start != end;

    // The place on the straight path from start to end that is nearest to the color.
    private static double GetPosition(Rgba start, Rgba end, Rgba color)
    {
        int red = end.R - start.R;
        int green = end.G - start.G;
        int blue = end.B - start.B;
        double along = (color.R - start.R) * red + (color.G - start.G) * green + (color.B - start.B) * blue;
        return along / (red * red + green * green + blue * blue);
    }

    private static bool IsNearPath(Rgba start, Rgba end, Stop stop)
    {
        double red = start.R + (end.R - start.R) * stop.Position - stop.Color.R;
        double green = start.G + (end.G - start.G) * stop.Position - stop.Color.G;
        double blue = start.B + (end.B - start.B) * stop.Position - stop.Color.B;
        double stray = Math.Sqrt(red * red + green * green + blue * blue);
        return stop.Position is > 0 and < 1 && stray <= MaximumStray * Math.Sqrt(start.GetSquaredDistance(end));
    }

    private readonly record struct Stop(double Position, Rgba Color);
}
