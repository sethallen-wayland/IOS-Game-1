// Port of src/engine/mapgen.ts
// The TypeScript keeps its noise in Float32Array: values are rounded to 32-bit floats when stored and
// widened to doubles for every calculation. float[] with double arithmetic does the same here.
namespace Meridian.Core;

public class MapResult { public List<int> starts = new(); public List<int> towns = new(); }

public static partial class Engine
{
    /// Smooth noise that tiles seamlessly across both map seams.
    static float[] torusNoise(State s, double cells)
    {
        int nx = Math.Max(2, Js.RoundI(s.w / cells)), ny = Math.Max(2, Js.RoundI(s.h / cells));
        var lat = new float[nx * ny];
        for (int i = 0; i < lat.Length; i++) lat[i] = (float)rand(s);
        var @out = new float[s.w * s.h];
        double sm(double t) => t * t * (3 - 2 * t);
        for (int y = 0; y < s.h; y++)
            for (int x = 0; x < s.w; x++)
            {
                double u = ((double)x / s.w) * nx, v = ((double)y / s.h) * ny;
                int x0 = (int)Math.Floor(u), y0 = (int)Math.Floor(v);
                double fx = sm(u - x0), fy = sm(v - y0);
                double g(int ix, int iy) => lat[(iy % ny) * nx + (ix % nx)];
                double a = g(x0, y0) * (1 - fx) + g(x0 + 1, y0) * fx;
                double b = g(x0, y0 + 1) * (1 - fx) + g(x0 + 1, y0 + 1) * fx;
                @out[y * s.w + x] = (float)(a * (1 - fy) + b * fy);
            }
        return @out;
    }
    static float[] fbm(State s, double cells)
    {
        float[] a = torusNoise(s, cells), b = torusNoise(s, cells / 2), c = torusNoise(s, cells / 4);
        var @out = new float[a.Length];
        for (int i = 0; i < @out.Length; i++) @out[i] = (float)((double)a[i] * 0.55 + (double)b[i] * 0.3 + (double)c[i] * 0.15);
        return @out;
    }
    static double quantile(float[] v, double q, Func<int, bool>? mask = null)
    {
        var arr = new List<double>();
        for (int i = 0; i < v.Length; i++) if (mask == null || mask(i)) arr.Add(v[i]);
        Js.Sort(arr, (a, b) => a - b);
        return arr.Count != 0 ? arr[Math.Min(arr.Count - 1, (int)Math.Floor(q * arr.Count))] : 0;
    }

    /// Open-land tiles connected to `from` (8-way), mountains and water blocking.
    static HashSet<int> landComponent(State s, int from)
    {
        var seen = new HashSet<int> { from };
        var q = new List<int> { from };
        while (q.Count != 0)
        {
            int c = q[q.Count - 1];
            q.RemoveAt(q.Count - 1);
            foreach (int n in neighbors(s, c)) if (!seen.Contains(n) && isOpenLand(s.tiles[n])) { seen.Add(n); q.Add(n); }
        }
        return seen;
    }
    static HashSet<int> largestComponent(State s)
    {
        var best = new HashSet<int>();
        var done = new HashSet<int>();
        for (int i = 0; i < s.tiles.Count; i++)
        {
            if (done.Contains(i) || !isOpenLand(s.tiles[i])) continue;
            var c = landComponent(s, i);
            foreach (int k in c) done.Add(k);
            if (c.Count > best.Count) best = c;
        }
        return best;
    }

    static readonly List<string> LUXURIES = new() { "gems", "silk", "wine", "spice", "incense" };
    static bool resourceFits(Tile t, string r)
    {
        if (!string.IsNullOrEmpty(t.resource) || t.terrain == "mountain") return false;
        if (r == "fish" || r == "pearls") return t.terrain == "coast";
        if (isWater(t) || t.terrain == "glacier") return false;
        if (r == "game") return t.feature == "forest" || t.feature == "jungle" || t.terrain == "tundra";
        // jungle hides the richest luxuries; ash is full of ore
        if (t.feature == "jungle") return r == "silk" || r == "spice" || r == "incense";
        if (t.feature == "ashfield") return r == "iron" || r == "starmetal";
        if (!string.IsNullOrEmpty(t.feature)) return false;
        switch (r)
        {
            case "grain": return (t.terrain == "grassland" || t.terrain == "plains") && !t.hills;
            case "stone": return t.terrain != "grassland" || t.hills;
            case "gems": case "iron": case "starmetal": return t.hills || t.terrain == "desert" || t.terrain == "tundra";
            case "horses": return (t.terrain == "grassland" || t.terrain == "plains") && !t.hills;
            case "crystal": return true;
            default: return !t.hills && t.terrain != "tundra";
        }
    }

    /// One river is tried for each this many tiles of the map (many run into another and join it as a tributary).
    const double RIVER_AREA = 75;
    /// How far a river's choice of the next tile strays from the lowest: random noise up to this much elevation.
    const double RIVER_WANDER = 0.06;
    /// What carrying straight on costs a river, in elevation: it would rather turn.
    const double RIVER_STRAIGHT = 0.03;
    static readonly int[][] RIVER_DIRS = { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };
    /// One inland lake is tried for each this many tiles of the map (a small map gets about three).
    const double LAKE_AREA = 700;
    /// Lakes keep this far from the sea (and from one another) at their seed tile, and two tiles clear of other water as they grow.
    const int LAKE_INLAND = 3;
    /// Small inland lakes of shallow water, each grown from a low seed tile out over neighbouring open land. A lake never touches other
    /// water, so it can't join the sea, and stays off the map's rim. Returns the lake tiles.
    static HashSet<int> lakes(State s, float[] elev)
    {
        var lake = new HashSet<int>();
        int N = s.w * s.h;
        double area = N / LAKE_AREA;
        int want = Math.Max(1, Js.RoundI(area * (0.75 + 0.5 * rand(s))));
        bool inside(int i) { int x = i % s.w, y = i / s.w; return x >= 2 && x < s.w - 2 && y >= 2 && y < s.h - 2; }
        bool fits(int i) { var t = s.tiles[i]; return inside(i) && isOpenLand(t) && !t.volcano && !lake.Contains(i); }
        int made = 0;
        for (int tries = 0; made < want && tries < want * 40; tries++)
        {
            // the lowest of a few random spots, so lakes lie in hollows
            int seed = -1;
            for (int k = 0; k < 4; k++)
            {
                int c = randInt(s, N);
                if (!fits(c) || within(s, c % s.w, c / s.w, LAKE_INLAND).Any((q) => isWater(s.tiles[q]) || lake.Contains(q))) continue;
                if (seed < 0 || elev[c] < elev[seed]) seed = c;
            }
            if (seed < 0) continue;
            double r = rand(s);
            int size = r < 0.2 ? 1 : r < 0.9 ? 2 + randInt(s, 3) : 5 + randInt(s, 2);
            var mine = new List<int> { seed };
            while (mine.Count < size)
            {
                var edge = new List<int>();
                foreach (int m in mine)
                    foreach (int n in neighbors(s, m))
                    {
                        if (edge.Contains(n) || mine.Contains(n) || !fits(n)) continue;
                        // never within two tiles of any water but this lake's own
                        if (within(s, n % s.w, n / s.w, 2).Any((q) => (isWater(s.tiles[q]) || lake.Contains(q)) && !mine.Contains(q))) continue;
                        edge.Add(n);
                    }
                if (edge.Count == 0) break;
                mine.Add(edge[randInt(s, edge.Count)]);
            }
            foreach (int i in mine) lake.Add(i);
            made++;
        }
        foreach (int i in lake)
        {
            var t = s.tiles[i];
            t.terrain = "coast"; t.hills = false; t.feature = null; t.resource = null; t.river = false;
        }
        return lake;
    }

    static HashSet<int> terrain(State s, double landShare, List<(int at, double r)>? isles = null)
    {
        float[] elev = fbm(s, 10), moist = fbm(s, 8), temp = fbm(s, 14), rough = fbm(s, 5);
        // islands: each is a ragged chain of lobes laid down by a wandering walk from its middle, the ground pushed about by a second
        // noise so no shore runs round in a circle; between the islands the land falls away to sea
        if (isles != null)
        {
            float[] warpX = fbm(s, 6), warpY = fbm(s, 6);
            const double ROW = 0.8660254;
            double W = s.w, H = s.h * ROW;
            (double x, double y) at2(int i) => (i % s.w + ((i / s.w) % 2 == 1 ? 0.5 : 0), (i / s.w) * ROW);
            double wrap(double d, double span) { d %= span; if (d > span / 2) d -= span; if (d < -span / 2) d += span; return d; }
            var lobes = new List<(double x, double y, double r)>();
            foreach (var (c, r) in isles)
            {
                var (x, y) = at2(c);
                double ang = rand(s) * Math.PI * 2, steps = 3 + Math.Floor(rand(s) * 3);
                lobes.Add((x, y, r * 0.7));
                for (int k = 0; k < steps; k++)
                {
                    ang += (rand(s) - 0.5) * 2.2;
                    double step = r * (0.24 + 0.2 * rand(s));
                    x += Math.Cos(ang) * step; y += Math.Sin(ang) * step;
                    lobes.Add((x, y, r * (0.38 + 0.3 * rand(s))));
                }
                // walk back towards the middle so the island stays about where it was placed
                var (cx, cy) = at2(c); double mx = 0, my = 0; int from = lobes.Count - (int)steps - 1;
                for (int k = from; k < lobes.Count; k++) { mx += wrap(lobes[k].x - cx, W); my += wrap(lobes[k].y - cy, H); }
                mx /= lobes.Count - from; my /= lobes.Count - from;
                // then shrink the whole chain to the island's own footprint, so that it keeps clear of its neighbours
                double extent = 0;
                for (int k = from; k < lobes.Count; k++) { double ox = wrap(lobes[k].x - mx - cx, W), oy = wrap(lobes[k].y - my - cy, H); extent = Math.Max(extent, Math.Sqrt(ox * ox + oy * oy) + lobes[k].r * 1.2); }
                double fit = Math.Min(1, r * 1.2 / extent);
                for (int k = from; k < lobes.Count; k++)
                {
                    double ox = wrap(lobes[k].x - mx - cx, W) * fit, oy = wrap(lobes[k].y - my - cy, H) * fit;
                    lobes[k] = (cx + ox, cy + oy, lobes[k].r * Math.Max(fit, 0.8));
                }
            }
            double reach = isles.Count > 0 ? isles.Max((o) => o.r) : 1;
            for (int i = 0; i < elev.Length; i++)
            {
                var (px, py) = at2(i);
                px += ((double)warpX[i] - 0.5) * reach * 0.9; py += ((double)warpY[i] - 0.5) * reach * 0.9;
                double lift = 0;
                foreach (var (lx, ly, lr) in lobes)
                {
                    double dx = wrap(px - lx, W), dy = wrap(py - ly, H);
                    double d = Math.Sqrt(dx * dx + dy * dy) / lr;
                    if (d < 1.6) lift = Math.Max(lift, 1 - d * d / 2.56);
                }
                elev[i] = (float)(((double)elev[i] - 0.5) * 0.5 + lift);
            }
        }
        // (an island world's shores are where its islands' rise meets the sea, not wherever a set share of land would put them)
        double sea = isles != null ? 0.42 : quantile(elev, 1 - landShare);
        bool isLandI(int i) => elev[i] > sea;
        double peak = quantile(rough, 0.91, isLandI), hill = quantile(rough, 0.74, isLandI);
        double cold = quantile(temp, 0.12, isLandI), hot = quantile(temp, 0.86, isLandI);
        double frozen = quantile(temp, 0.04, isLandI), coolThird = quantile(temp, 0.33);
        double wet = quantile(moist, 0.62, isLandI), soaked = quantile(moist, 0.93, isLandI), dry = quantile(moist, 0.4, isLandI);
        s.tiles = new List<Tile>();
        for (int i = 0; i < s.w * s.h; i++)
        {
            if (!isLandI(i)) { s.tiles.Add(new Tile { terrain = "ocean" }); continue; }
            if (rough[i] > peak) { s.tiles.Add(new Tile { terrain = "mountain" }); continue; }
            if (temp[i] < frozen) { s.tiles.Add(new Tile { terrain = "glacier" }); continue; }
            var t = new Tile { terrain = "grassland" };
            if (temp[i] < cold) t.terrain = "tundra";
            else if (temp[i] > hot && moist[i] < wet) t.terrain = "desert";
            else if (moist[i] < dry) t.terrain = "plains";
            if (rough[i] > hill) t.hills = true;
            if (t.terrain != "desert")
            {
                if (moist[i] > soaked && !t.hills && t.terrain != "tundra") t.feature = "marsh";
                else if (moist[i] > wet) t.feature = temp[i] > hot ? "jungle" : "forest";
            }
            s.tiles.Add(t);
        }
        for (int i = 0; i < s.tiles.Count; i++)
            if (s.tiles[i].terrain == "ocean" && neighbors(s, i).Any((n) => !isWater(s.tiles[n]))) s.tiles[i].terrain = "coast";
        // inland lakes, before the rivers, so a river may run down into one
        var lakeTiles = lakes(s, elev);
        // rivers run downhill from rough ground to the sea, wandering as they go: each step leans away from the way it came,
        // so a river bends rather than running straight down a long smooth slope
        carveRivers(s, elev, (i) => rough[i] >= hill);
        // the coldest open sea freezes over
        double iceSea = quantile(temp, 0.05, (i) => !isLandI(i));
        for (int i = 0; i < s.tiles.Count; i++) if (s.tiles[i].terrain == "ocean" && temp[i] < iceSea) s.tiles[i] = new Tile { terrain = "packice" };
        volcanoes(s);
        oases(s);
        reefs(s, temp, coolThird, lakeTiles);
        return lakeTiles;
    }

    /// Rivers run downhill from rough ground (`source`) to the sea, wandering as they go: each step leans away from the way it
    /// came, so a river bends rather than running straight down a long smooth slope.
    static void carveRivers(State s, float[] elev, Func<int, bool> source)
    {
        int rivers = Js.RoundI((s.w * s.h) / RIVER_AREA);
        for (int r = 0; r < rivers; r++)
        {
            int cur = randInt(s, s.tiles.Count);
            if (!isOpenLand(s.tiles[cur]) || !source(cur)) continue;
            var path = new List<int>();
            int lastDir = -1;
            for (int step = 0; step < 28; step++)
            {
                path.Add(cur);
                var around = neighbors(s, cur);
                int next = -1, nextDir = -1; double low = double.PositiveInfinity;
                for (int d = 0; d < around.Count; d++)
                {
                    int n = around[d];
                    if (path.Contains(n) || s.tiles[n].terrain == "mountain") continue;
                    double e = isWater(s.tiles[n]) ? -1 : elev[n] + rand(s) * RIVER_WANDER + (d == lastDir ? RIVER_STRAIGHT : 0);
                    if (e < low) { low = e; next = n; nextDir = d; }
                }
                if (next < 0 || isWater(s.tiles[next])) break;
                cur = next; lastDir = nextDir;
            }
            if (path.Count >= 3) foreach (int i in path) s.tiles[i].river = true;
        }
    }

    /// One smouldering peak in some long mountain ranges, ringed with ash.
    static void volcanoes(State s)
    {
        var done = new HashSet<int>();
        var ranges = new List<List<int>>();
        for (int i = 0; i < s.tiles.Count; i++)
        {
            if (done.Contains(i) || s.tiles[i].terrain != "mountain") continue;
            var group = new List<int> { i }; done.Add(i);
            for (int k = 0; k < group.Count; k++)
                foreach (int n in neighbors(s, group[k])) if (!done.Contains(n) && s.tiles[n].terrain == "mountain") { done.Add(n); group.Add(n); }
            if (group.Count >= 5) ranges.Add(group);
        }
        int most = Math.Max(1, Math.Min(3, Js.RoundI((s.w * s.h) / 1500.0)));
        int made = 0;
        foreach (var g in ranges)
        {
            if (made >= most) break;
            if (made > 0 && rand(s) < 0.4) continue;
            int peak = g[randInt(s, g.Count)];
            s.tiles[peak].volcano = true; made++;
            foreach (int n in within(s, peak % s.w, peak / s.w, 2)) if (n != peak) makeAsh(s.tiles[n]);
        }
    }
    /// Desert springs: most beside rivers, and one in any wide desert that has none.
    static void oases(State s)
    {
        bool has(int i, int r) => within(s, i % s.w, i / s.w, r).Any((k) => s.tiles[k].feature == "oasis");
        for (int i = 0; i < s.tiles.Count; i++)
        {
            var t = s.tiles[i];
            if (t.terrain != "desert" || !string.IsNullOrEmpty(t.feature) || has(i, 3)) continue;
            bool wet = t.river || neighbors(s, i).Any((n) => s.tiles[n].river);
            if (rand(s) < (wet ? 0.25 : 0)) t.feature = "oasis";
        }
        for (int i = 0; i < s.tiles.Count; i++)
        {
            var t = s.tiles[i];
            if (t.terrain != "desert" || !string.IsNullOrEmpty(t.feature) || has(i, 4)) continue;
            int dry = within(s, i % s.w, i / s.w, 2).Count((k) => s.tiles[k].terrain == "desert");
            if (dry >= 9) t.feature = "oasis";
        }
    }
    /// Coral off warm shores.
    static void reefs(State s, float[] temp, double coolThird, HashSet<int> lake)
    {
        for (int i = 0; i < s.tiles.Count; i++)
        {
            var t = s.tiles[i];
            if (t.terrain != "coast" || temp[i] < coolThird || lake.Contains(i)) continue;
            bool warm = neighbors(s, i).Any((n) => { var o = s.tiles[n]; return o.terrain == "grassland" || o.terrain == "plains" || o.feature == "jungle"; });
            if (warm && rand(s) < 1.0 / 6) t.feature = "reef";
        }
    }

    static void scatterResources(State s, HashSet<int> lake)
    {
        int land = s.tiles.Count((t) => isOpenLand(t));
        var plan = new List<(string, double)>
        {
            ("grain", land / 45.0), ("game", land / 55.0), ("stone", land / 60.0), ("fish", land / 45.0),
            ("horses", land / 80.0), ("iron", land / 80.0), ("starmetal", land / 140.0), ("crystal", land / 90.0), ("pearls", land / 120.0),
        };
        plan.AddRange(LUXURIES.Select((l) => (l, land / 110.0)));
        foreach (var (r, n) in plan)
        {
            int placed = 0;
            for (int tries = 0; placed < n && tries < n * 40; tries++)
            {
                int i = randInt(s, s.tiles.Count);
                var t = s.tiles[i];
                if (!resourceFits(t, r)) continue;
                // fish swim in lakes, but pearls are of the sea
                if (r == "pearls" && lake.Contains(i)) continue;
                if (neighbors(s, i).Any((k) => !string.IsNullOrEmpty(s.tiles[k].resource))) continue;
                t.resource = r; placed++;
            }
        }
    }

    static T pick<T>(State s, List<T> arr) { return arr[randInt(s, arr.Count)]; }

    /// Shapes the land around a start so the race's opening is always playable.
    static void fitStart(State s, int i, string race)
    {
        int x = i % s.w, y = i / s.w;
        var c = s.tiles[i];
        c.terrain = "plains"; c.hills = false; c.feature = null; c.resource = null; c.river = true;
        var ring1 = neighbors(s, i);
        var near = within(s, x, y, 2).Where((k) => k != i).ToList();
        foreach (int k in ring1)
        {
            var t = s.tiles[k];
            if (isWater(t)) continue;
            // (the Ashari keep their desert and the Rimeborn their tundra: it is good land to them)
            bool home = (race == "ashari" && t.terrain == "desert") || (race == "rimeborn" && t.terrain == "tundra");
            if (!home && (t.terrain == "mountain" || t.terrain == "desert" || t.terrain == "tundra" || t.terrain == "glacier")) { t.terrain = rand(s) < 0.5 ? "grassland" : "plains"; t.volcano = false; }
            if (t.feature == "marsh" || t.feature == "ashfield" || t.feature == "oasis") t.feature = null;
        }
        List<int> freeLand() => near.Where((k) => { var t = s.tiles[k]; return isOpenLand(t) && string.IsNullOrEmpty(t.resource); }).ToList();
        int count(Func<Tile, bool> f) => near.Count((k) => f(s.tiles[k]));
        void place(string r)
        {
            var spots = freeLand();
            if (spots.Count == 0) return;
            var t = s.tiles[pick(s, spots)];
            t.feature = null; t.hills = false;
            if (t.terrain == "desert" || t.terrain == "tundra" || t.terrain == "glacier") t.terrain = "plains";
            if (r == "stone" || r == "gems" || r == "iron") t.hills = true;
            if (r == "game") t.feature = "forest";
            t.resource = r;
        }
        while (count((t) => !string.IsNullOrEmpty(t.resource) && RESOURCE_KIND[t.resource] == "bonus") < 2 && freeLand().Count != 0) place(pick(s, new List<string> { "grain", "game", "stone" }));
        if (count((t) => !string.IsNullOrEmpty(t.resource) && RESOURCE_KIND[t.resource] == "luxury") < 1) place(pick(s, new List<string> { "silk", "wine", "spice", "incense", "gems" }));
        var wide = within(s, x, y, 5);
        if (!wide.Any((k) => s.tiles[k].resource == "horses" || s.tiles[k].resource == "iron"))
        {
            var spots = wide.Where((k) => { var t = s.tiles[k]; return isOpenLand(t) && string.IsNullOrEmpty(t.resource) && k != i; }).ToList();
            if (spots.Count != 0)
            {
                var t = s.tiles[pick(s, spots)];
                t.feature = null;
                if (rand(s) < 0.5) { t.resource = "horses"; t.hills = false; if (t.terrain != "grassland") t.terrain = "plains"; }
                else { t.resource = "iron"; t.hills = true; }
            }
        }
        var outer = near.Where((k) => dist(s, x, y, k % s.w, k / s.w) == 2 && string.IsNullOrEmpty(s.tiles[k].resource) && isOpenLand(s.tiles[k])).ToList();
        if ((race == "dwarves" || race == "drakkull") && !near.Any((k) => s.tiles[k].terrain == "mountain") && outer.Count != 0)
        {
            var t = s.tiles[pick(s, outer)];
            t.terrain = "mountain"; t.hills = false; t.feature = null; t.river = false; t.resource = null;
        }
        if (race == "lizardfolk" && !near.Any((k) => s.tiles[k].terrain == "coast" || s.tiles[k].feature == "marsh"))
        {
            foreach (int k in Js.Slice(outer, 0, 2)) { var t = s.tiles[k]; if (t.terrain == "mountain") continue; t.hills = false; t.terrain = "grassland"; t.feature = "marsh"; }
        }
        if (race == "seaelves" && !ring1.Any((k) => isWater(s.tiles[k])))
        {
            // the Nerethi start on the shore, with a reef off it
            var spots = ring1.Where((k) => isOpenLand(s.tiles[k]) && string.IsNullOrEmpty(s.tiles[k].resource)).ToList();
            if (spots.Count > 0)
            {
                var t = s.tiles[pick(s, spots)];
                t.terrain = "coast"; t.hills = false; t.feature = "reef"; t.river = false; t.improvement = null;
            }
        }
        else if (race == "seaelves" && !near.Any((k) => s.tiles[k].feature == "reef"))
        {
            var coast = near.Where((k) => s.tiles[k].terrain == "coast" && string.IsNullOrEmpty(s.tiles[k].feature)).ToList();
            if (coast.Count > 0) s.tiles[pick(s, coast)].feature = "reef";
        }
        if (race == "ashari")
        {
            // three desert tiles and an oasis within reach
            // (the outer ring first; on a small island, the inner one too)
            var spots = outer.Where((k) => string.IsNullOrEmpty(s.tiles[k].resource) && s.tiles[k].terrain != "mountain").ToList();
            var inner = ring1.Where((k) => isOpenLand(s.tiles[k]) && string.IsNullOrEmpty(s.tiles[k].resource) && s.tiles[k].terrain != "desert").ToList();
            while (count((t) => t.terrain == "desert") < 3 && (spots.Count != 0 || inner.Count != 0))
            {
                var list = spots.Count != 0 ? spots : inner;
                var t = s.tiles[Js.Splice(list, randInt(s, list.Count), 1)[0]];
                t.terrain = "desert"; t.feature = null; t.hills = false;
            }
            if (!near.Any((k) => s.tiles[k].feature == "oasis"))
            {
                var dry = near.Where((k) => s.tiles[k].terrain == "desert" && string.IsNullOrEmpty(s.tiles[k].resource)).ToList();
                if (dry.Count > 0) { var t = s.tiles[pick(s, dry)]; t.feature = "oasis"; t.hills = false; }
            }
        }
        if (race == "rimeborn")
        {
            // three tundra tiles within reach
            var spots = outer.Where((k) => string.IsNullOrEmpty(s.tiles[k].resource) && s.tiles[k].terrain != "mountain" && s.tiles[k].terrain != "tundra").ToList();
            var inner = ring1.Where((k) => isOpenLand(s.tiles[k]) && string.IsNullOrEmpty(s.tiles[k].resource) && s.tiles[k].terrain != "tundra").ToList();
            while (count((t) => t.terrain == "tundra") < 3 && (spots.Count != 0 || inner.Count != 0))
            {
                var list = spots.Count != 0 ? spots : inner;
                var t = s.tiles[Js.Splice(list, randInt(s, list.Count), 1)[0]];
                t.terrain = "tundra"; if (t.feature != "forest") t.feature = null;
            }
        }
        if (race == "elves")
        {
            var spots = near.Where((k) => { var t = s.tiles[k]; return isOpenLand(t) && (string.IsNullOrEmpty(t.feature) || t.feature == "jungle" || t.feature == "ashfield") && (string.IsNullOrEmpty(t.resource) || t.resource == "game"); }).ToList();
            while (count((t) => t.feature == "forest") < 4 && spots.Count != 0)
            {
                var t = s.tiles[Js.Splice(spots, randInt(s, spots.Count), 1)[0]];
                if (t.terrain == "desert") t.terrain = "plains";
                t.feature = "forest";
            }
        }
    }

    /// Fills `s.tiles` and returns start sites (one per race given) and free-town sites.
    public static MapResult generateMap(State s, List<string> races)
    {
        if (s.map == "islands") return generateIslands(s, races);
        if (s.map == "truestart") return generateTrueStart(s, races);
        var cfg = MAP_SIZES[s.size];
        for (int attempt = 0; ; attempt++)
        {
            s.rng = unchecked((uint)(s.seed + attempt * 7919L));
            var lake = terrain(s, Math.Min(0.75, 0.52 + attempt * 0.03));
            scatterResources(s, lake);
            var main = largestComponent(s);
            var sites = main.Where((i) =>
            {
                var t = s.tiles[i];
                // and well clear of any volcano
                // and not on a lake's shore
                return !t.hills && neighbors(s, i).Count((n) => isOpenLand(s.tiles[n])) >= 4 && !neighbors(s, i).Any(lake.Contains)
                    && !within(s, i % s.w, i / s.w, 3).Any((k) => s.tiles[k].volcano);
            }).ToList();
            Js.Sort(sites, (a, b) => a - b);
            if (sites.Count < races.Count * 12 && attempt < 12) continue;
            // spread the starts: keep the best of several farthest-point picks
            var starts = new List<int>(); double spread = -1;
            for (int tryN = 0; tryN < 6; tryN++)
            {
                var chosen = new List<int> { pick(s, sites) };
                while (chosen.Count < races.Count)
                {
                    int bi = -1, bd = -1;
                    for (int k = 0; k < 60; k++)
                    {
                        int c = pick(s, sites);
                        int d = chosen.Min((o) => dist(s, c % s.w, c / s.w, o % s.w, o / s.w));
                        if (d > bd) { bd = d; bi = c; }
                    }
                    chosen.Add(bi);
                }
                double min = double.PositiveInfinity;
                for (int a = 0; a < chosen.Count; a++)
                    for (int b = a + 1; b < chosen.Count; b++)
                        min = Math.Min(min, dist(s, chosen[a] % s.w, chosen[a] / s.w, chosen[b] % s.w, chosen[b] / s.w));
                if (min > spread) { spread = min; starts = chosen; }
            }
            if (spread < 8 && attempt < 12) continue;
            for (int k = 0; k < starts.Count; k++) fitStart(s, starts[k], races[k]);
            // fitting may raise a mountain: make sure everyone can still reach everyone
            var comp = landComponent(s, starts[0]);
            if (!starts.All((i) => comp.Contains(i)) && attempt < 12) continue;
            var towns = new List<int>();
            bool far(int i, List<int> list, int d) => list.All((o) => dist(s, i % s.w, i / s.w, o % s.w, o / s.w) >= d);
            for (int tries = 0; towns.Count < cfg.towns && tries < 6000; tries++)
            {
                int i = pick(s, sites);
                if (!comp.Contains(i) || !isOpenLand(s.tiles[i]) || !string.IsNullOrEmpty(s.tiles[i].resource)) continue;
                int ease = tries / 2000;
                if (far(i, starts, 7 - ease) && far(i, towns, 6 - ease)) towns.Add(i);
            }
            if (towns.Count < cfg.towns && attempt < 12) continue;
            foreach (int i in towns) { var t = s.tiles[i]; t.feature = null; t.hills = false; if (t.terrain == "desert" || t.terrain == "tundra") t.terrain = "plains"; }
            return new MapResult { starts = starts, towns = towns };
        }
    }

    /// An island world: each player starts on a large island of its own, with smaller islands about, and open ocean between them, so
    /// that every other people, and most of the room to grow, lies over the sea. City-states stand on the smaller islands where they can.
    public static int[] islandFails = new int[6];
    static MapResult generateIslands(State s, List<string> races)
    {
        var cfg = MAP_SIZES[s.size];
        int n = races.Count, N = s.w * s.h;
        for (int attempt = 0; ; attempt++)
        {
            s.rng = unchecked((uint)(s.seed + attempt * 7919L));
            // where the islands lie: a big one for each player, as far apart as can be, then smaller ones in the gaps
            double big = Math.Sqrt(N * 0.30 / n / Math.PI), small = big * 0.55;
            var isles = new List<(int at, double r)>();
            int spot(double gap)
            {
                int bi = -1; double bd = -1;
                for (int k = 0; k < 80; k++)
                {
                    int c = randInt(s, N);
                    double d = isles.Count == 0 ? 999 : isles.Min((o) => dist(s, c % s.w, c / s.w, o.at % s.w, o.at / s.w) - o.r);
                    if (d > bd) { bd = d; bi = c; }
                }
                return bd >= gap ? bi : -1;
            }
            for (int k = 0; k < n; k++) { int c = spot(big + 4); if (c >= 0) isles.Add((c, big * (0.92 + 0.16 * rand(s)))); }
            if (isles.Count < n && attempt < 80) { islandFails[0]++; continue; }
            int smalls = n + cfg.towns / 2;
            for (int k = 0; k < smalls; k++) { int c = spot(small * 1.4 + 3); if (c >= 0) isles.Add((c, small * (0.7 + 0.5 * rand(s)))); }
            var lake = terrain(s, 0.36, isles);
            scatterResources(s, lake);
            // the starts: one on each player's island, on good open ground near its middle
            var starts = new List<int>(); var homes = new List<HashSet<int>>(); bool ok = true;
            int need = Js.RoundI(N * 0.30 / n * 0.55);
            for (int k = 0; k < n && ok; k++)
            {
                int at = isles[k].at, bi = -1, bd = 999;
                for (int i = 0; i < N; i++)
                {
                    var t = s.tiles[i];
                    if (!isOpenLand(t) || t.hills || neighbors(s, i).Count((q) => isOpenLand(s.tiles[q])) < 5) continue;
                    // well clear of any volcano, as on a continent
                    if (within(s, i % s.w, i / s.w, 3).Any((q) => s.tiles[q].volcano)) continue;
                    // near its middle, but with the sea within two tiles, so the capital can have a harbour
                    int d = dist(s, i % s.w, i / s.w, at % s.w, at / s.w);
                    int wet = 0; foreach (int q in within(s, i % s.w, i / s.w, 2)) if (isWater(s.tiles[q])) wet++;
                    if (wet < 4 || neighbors(s, i).Any((q) => isWater(s.tiles[q]))) continue;
                    if (d < bd) { bd = d; bi = i; }
                }
                if (bi < 0 || bd > big * 1.1) { islandFails[1]++; ok = false; break; }
                if (starts.Any((o) => dist(s, o % s.w, o / s.w, bi % s.w, bi / s.w) < 8)) { islandFails[3]++; ok = false; break; }
                starts.Add(bi);
            }
            if (!ok && attempt < 80) continue;
            if (!ok) return fallbackContinent(s, races);
            // where two peoples' islands touch, or nearly, the sea is cut through between them
            carveApart(s, starts);
            for (int k = 0; k < starts.Count; k++) fitStart(s, starts[k], races[k]);
            homes = starts.Select((i) => landComponent(s, i)).ToList();
            if (homes.Any((h) => h.Count < need)) { islandFails[2]++; if (attempt < 80) continue; return fallbackContinent(s, races); }
            // no two starts may be joined by land or by coastal water a unit could wade along: between peoples there must be ocean
            if (!seaApart(s, starts) && attempt < 80) { islandFails[4]++; continue; }
            if (!seaApart(s, starts)) return fallbackContinent(s, races);
            homes = starts.Select((i) => landComponent(s, i)).ToList();
            // and no people's island much poorer in room than another's
            int least = homes.Min((h) => h.Count), most = homes.Max((h) => h.Count);
            if (most > least * (n >= 6 ? 1.5 : 1.35)) { islandFails[5]++; if (attempt < 80) continue; return fallbackContinent(s, races); }
            var towns = new List<int>();
            var sites = Enumerable.Range(0, N).Where((i) => isOpenLand(s.tiles[i]) && string.IsNullOrEmpty(s.tiles[i].resource) && neighbors(s, i).Count((q) => isOpenLand(s.tiles[q])) >= 3 && !neighbors(s, i).Any(lake.Contains)).ToList();
            bool far(int i, List<int> list, int d) => list.All((o) => dist(s, i % s.w, i / s.w, o % s.w, o / s.w) >= d);
            // city-states first on the smaller islands, then, if room is short, on the players' own islands far from their starts
            for (int pass = 0; pass < 2 && towns.Count < cfg.towns; pass++)
                for (int tries = 0; towns.Count < cfg.towns && tries < 4000; tries++)
                {
                    int i = sites[randInt(s, sites.Count)];
                    if (pass == 0 && homes.Any((h) => h.Contains(i))) continue;
                    if (far(i, starts, pass == 0 ? 6 : 8) && far(i, towns, 5)) towns.Add(i);
                }
            foreach (int i in towns) { var t = s.tiles[i]; t.feature = null; t.hills = false; if (t.terrain == "desert" || t.terrain == "tundra") t.terrain = "plains"; }
            return new MapResult { starts = starts, towns = towns };
        }
    }
    /// Cuts open sea between the peoples' islands: each tile of land or coastal water goes to the start nearest it over such ground, and
    /// a band two tiles either side of where one start's ground meets another's is sunk (sparing the ground about each start).
    static void carveApart(State s, List<int> starts)
    {
        int N = s.w * s.h;
        var owner = new int[N]; Array.Fill(owner, -1);
        var q = new Queue<int>();
        for (int k = 0; k < starts.Count; k++) { owner[starts[k]] = k; q.Enqueue(starts[k]); }
        while (q.Count > 0)
        {
            int c = q.Dequeue();
            foreach (int nb in neighbors(s, c)) if (owner[nb] < 0 && s.tiles[nb].terrain != "ocean") { owner[nb] = owner[c]; q.Enqueue(nb); }
        }
        var sink = new HashSet<int>();
        for (int i = 0; i < N; i++)
        {
            if (owner[i] < 0) continue;
            if (!neighbors(s, i).Any((nb) => owner[nb] >= 0 && owner[nb] != owner[i])) continue;
            foreach (int k in within(s, i % s.w, i / s.w, 2))
                if (starts.All((o) => dist(s, k % s.w, k / s.w, o % s.w, o / s.w) > 5)) sink.Add(k);
        }
        if (sink.Count == 0) return;
        foreach (int i in sink) { var t = s.tiles[i]; t.terrain = "ocean"; t.hills = false; t.feature = null; t.resource = null; t.river = false; }
        // the shores again: water beside land is coastal, water away from it open sea
        for (int i = 0; i < N; i++)
        {
            var t = s.tiles[i];
            if (!isWater(t)) continue;
            bool shore = neighbors(s, i).Any((nb) => !isWater(s.tiles[nb]));
            t.terrain = shore ? "coast" : "ocean";
            if (!shore && (t.resource == "fish" || t.resource == "pearls")) t.resource = null;
        }
    }
    /// True when no start can reach another over land and coastal water.
    static bool seaApart(State s, List<int> starts)
    {
        var seen = new int[s.w * s.h]; Array.Fill(seen, -1);
        for (int k = 0; k < starts.Count; k++)
        {
            if (seen[starts[k]] >= 0) return false;
            var q = new Queue<int>(); q.Enqueue(starts[k]); seen[starts[k]] = k;
            while (q.Count > 0)
            {
                int c = q.Dequeue();
                foreach (int nb in neighbors(s, c))
                {
                    var t = s.tiles[nb];
                    if (t.terrain == "ocean" || t.terrain == "mountain") continue;
                    if (seen[nb] == k) continue;
                    if (seen[nb] >= 0) return false;
                    seen[nb] = k; q.Enqueue(nb);
                }
            }
        }
        return true;
    }
    /// When no island world can be made from this seed, a continent instead (so a match always starts).
    static MapResult fallbackContinent(State s, List<string> races) { s.map = "continent"; return generateMap(s, races); }
}
