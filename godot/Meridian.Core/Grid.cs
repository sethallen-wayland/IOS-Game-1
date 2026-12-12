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
    /// Steps between two tiles: diagonals count as 1, across either seam.
    public static int dist(State s, int ax, int ay, int bx, int by) => Math.Max(Math.Abs(delta(s.w, ax, bx)), Math.Abs(delta(s.h, ay, by)));
    public static int distI(State s, int a, int b) => dist(s, a % s.w, a / s.w, b % s.w, b / s.w);

    static readonly int[][] DIRS = { new[] { -1, -1 }, new[] { 0, -1 }, new[] { 1, -1 }, new[] { -1, 0 }, new[] { 1, 0 }, new[] { -1, 1 }, new[] { 0, 1 }, new[] { 1, 1 } };
    /// The eight neighbouring tile indexes.
    public static List<int> neighbors(State s, int i)
    {
        int x = i % s.w, y = i / s.w;
        var o = new List<int>(8);
        foreach (var d in DIRS) o.Add(idx(s, x + d[0], y + d[1]));
        return o;
    }
    /// Every tile index within r steps of (x, y), including the centre.
    public static List<int> within(State s, int x, int y, int r)
    {
        var o = new List<int>();
        var seen = new HashSet<int>();
        for (int dy = -r; dy <= r; dy++)
            for (int dx = -r; dx <= r; dx++)
            {
                int i = idx(s, x + dx, y + dy);
                if (seen.Add(i)) o.Add(i);
            }
        return o;
    }
}
