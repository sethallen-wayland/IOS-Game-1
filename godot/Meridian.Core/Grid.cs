// Port of src/engine/grid.ts. The TypeScript takes anything with w and h; here it is always the State.
namespace Meridian.Core;

public static partial class Engine
{
    public static int wrapX(State s, int x) => ((x % s.w) + s.w) % s.w;
    public static int wrapY(State s, int y) => ((y % s.h) + s.h) % s.h;
    /// Tile index for any coordinate; the world wraps both ways.
    public static int idx(State s, int x, int y) => wrapY(s, y) * s.w + wrapX(s, x);
    public static int xOf(State s, int i) => i % s.w;
    public static int yOf(State s, int i) => i / s.w;
    public static Tile tileAt(State s, int x, int y) => s.tiles[idx(s, x, y)];

    /// Signed shortest offset from a to b along one wrapped axis.
    public static int delta(int size, int a, int b)
    {
        int d = (((b - a) % size) + size) % size;
        if (d > size / 2.0) d -= size;
        return d;
    }
    /// Hex steps between two tiles, across either seam (pointy-top hexes, odd rows half a tile to the right).
    /// Doubled coordinates X = 2x + (y & 1): rows wrap over h, columns over 2w.
    public static int dist(State s, int ax, int ay, int bx, int by)
    {
        int h = s.h, w2 = s.w * 2;
        int dy = (by - ay) % h;
        if (dy < 0) dy += h;
        if (dy * 2 > h) dy = h - dy;
        int dx = (2 * (bx - ax) + (by & 1) - (ay & 1)) % w2;
        if (dx < 0) dx += w2;
        if (dx > s.w) dx = w2 - dx;
        return dx > dy ? (dx + dy) / 2 : dy;
    }
    public static int distI(State s, int a, int b) => dist(s, a % s.w, a / s.w, b % s.w, b / s.w);

    /// The six neighbouring tile indexes, in the order NW, NE, W, E, SW, SE.
    public static List<int> neighbors(State s, int i)
    {
        int w = s.w, h = s.h;
        int x = i % w, y = i / w;
        int up = (y == 0 ? h - 1 : y - 1) * w, row = y * w, down = (y == h - 1 ? 0 : y + 1) * w;
        int xw = x == 0 ? w - 1 : x - 1, xe = x == w - 1 ? 0 : x + 1;
        return (y & 1) != 0
            ? new List<int>(6) { up + x, up + xe, row + xw, row + xe, down + x, down + xe }
            : new List<int>(6) { up + xw, up + x, row + xw, row + xe, down + xw, down + x };
    }
    /// Every tile index within r hex steps of (x, y), including the centre, without duplicates:
    /// rows from dy = -r to +r, within a row west to east.
    public static List<int> within(State s, int x, int y, int r)
    {
        var o = new List<int>();
        HashSet<int>? seen = 2 * r + 1 > s.w || 2 * r + 1 > s.h ? new HashSet<int>() : null;
        int cx = 2 * x + (y & 1);
        for (int dy = -r; dy <= r; dy++)
        {
            int yy = y + dy, p = yy & 1;
            int row = wrapY(s, yy) * s.w;
            int span = 2 * r - Math.Abs(dy);
            for (int X = cx - span; X <= cx + span; X += 2)
            {
                int i = row + wrapX(s, (X - p) / 2);
                if (seen != null && !seen.Add(i)) continue;
                o.Add(i);
            }
        }
        return o;
    }
}
