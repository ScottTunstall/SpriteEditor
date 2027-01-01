using SimpleSpriteEditor.Core.Geometry;

namespace SimpleSpriteEditor.Core.Imaging;

/// <summary>Integer-only rasterization primitives. No anti-aliasing is performed.</summary>
public static class Rasterizer
{
    public static IEnumerable<PixelPoint> Line(PixelPoint start, PixelPoint end)
    {
        int x = start.X;
        int y = start.Y;
        int deltaX = Math.Abs(end.X - x);
        int stepX = GetStep(x, end.X);
        int deltaY = -Math.Abs(end.Y - y);
        int stepY = GetStep(y, end.Y);
        int error = deltaX + deltaY;

        while (true)
        {
            yield return new PixelPoint(x, y);
            if (HasReachedEnd(x, y, end))
            {
                yield break;
            }

            (x, y, error) = Step(x, y, error, deltaX, deltaY, stepX, stepY);
        }
    }

    private static int GetStep(int current, int end) => current < end ? 1 : -1;

    private static bool HasReachedEnd(int x, int y, PixelPoint end) => x == end.X && y == end.Y;

    private static (int X, int Y, int Error) Step(
        int x,
        int y,
        int error,
        int deltaX,
        int deltaY,
        int stepX,
        int stepY)
    {
        int doubledError = 2 * error;
        if (doubledError >= deltaY)
        {
            error += deltaY;
            x += stepX;
        }

        if (doubledError <= deltaX)
        {
            error += deltaX;
            y += stepY;
        }

        return (x, y, error);
    }
}
