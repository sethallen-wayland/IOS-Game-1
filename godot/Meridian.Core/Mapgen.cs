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
        if (isWater(t)) return false;
        if (r == "game") return t.feature == "forest" || t.terrain == "tundra";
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

    static readonly int[][] RIVER_DIRS = { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };
    static void terrain(State s, double landShare, List<(int at, double r)>? isles = null)
    {
        float[] elev = fbm(s, 10), moist = fbm(s, 8), temp = fbm(s, 14), rough = fbm(s, 5);
        // islands: the land rises round each island's middle and falls away to sea between them, the noise only roughening the shores
        if (isles != null)
            for (int i = 0; i < elev.Length; i++)
            {
                double lift = 0;
                foreach (var (at, r) in isles)
                {
                    double d = dist(s, i % s.w, i / s.w, at % s.w, at / s.w) / r;
                    if (d < 1.6) lift = Math.Max(lift, 1 - d * d / 2.56);
                }
                elev[i] = (float)((double)elev[i] * 0.35 + lift);
            }
        double sea = quantile(elev, 1 - landShare);
        bool isLandI(int i) => elev[i] > sea;
        double peak = quantile(rough, 0.91, isLandI), hill = quantile(rough, 0.74, isLandI);
        double cold = quantile(temp, 0.12, isLandI), hot = quantile(temp, 0.86, isLandI);
        double wet = quantile(moist, 0.62, isLandI), soaked = quantile(moist, 0.93, isLandI), dry = quantile(moist, 0.4, isLandI);
        s.tiles = new List<Tile>();
        for (int i = 0; i < s.w * s.h; i++)
        {
            if (!isLandI(i)) { s.tiles.Add(new Tile { terrain = "ocean" }); continue; }
            if (rough[i] > peak) { s.tiles.Add(new Tile { terrain = "mountain" }); continue; }
            var t = new Tile { terrain = "grassland" };
            if (temp[i] < cold) t.terrain = "tundra";
            else if (temp[i] > hot && moist[i] < wet) t.terrain = "desert";
            else if (moist[i] < dry) t.terrain = "plains";
            if (rough[i] > hill) t.hills = true;
            if (t.terrain != "desert")
            {
                if (moist[i] > soaked && !t.hills && t.terrain != "tundra") t.feature = "marsh";
                else if (moist[i] > wet) t.feature = "forest";
            }
            s.tiles.Add(t);
        }
        for (int i = 0; i < s.tiles.Count; i++)
            if (s.tiles[i].terrain == "ocean" && neighbors(s, i).Any((n) => !isWater(s.tiles[n]))) s.tiles[i].terrain = "coast";
        // rivers run downhill from rough ground to the sea
        int rivers = Js.RoundI((s.w * s.h) / 170.0);
        for (int r = 0; r < rivers; r++)
        {
            int cur = randInt(s, s.tiles.Count);
            if (!isOpenLand(s.tiles[cur]) || rough[cur] < hill) continue;
            var path = new List<int>();
            for (int step = 0; step < 24; step++)
            {
                path.Add(cur);
                int x = cur % s.w, y = cur / s.w;
                int next = -1; double low = double.PositiveInfinity;
                foreach (int n in neighbors(s, cur))
                {
                    if (path.Contains(n) || s.tiles[n].terrain == "mountain") continue;
                    double e = isWater(s.tiles[n]) ? -1 : elev[n] + rand(s) * 0.02;
                    if (e < low) { low = e; next = n; }
                }
                if (next < 0 || isWater(s.tiles[next])) break;
                cur = next;
            }
            if (path.Count >= 3) foreach (int i in path) s.tiles[i].river = true;
        }
    }

    static void scatterResources(State s)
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
            if (t.terrain == "mountain" || t.terrain == "desert" || t.terrain == "tundra") { t.terrain = rand(s) < 0.5 ? "grassland" : "plains"; }
            if (t.feature == "marsh") t.feature = null;
        }
        List<int> freeLand() => near.Where((k) => { var t = s.tiles[k]; return isOpenLand(t) && string.IsNullOrEmpty(t.resource); }).ToList();
        int count(Func<Tile, bool> f) => near.Count((k) => f(s.tiles[k]));
        void place(string r)
        {
            var spots = freeLand();
            if (spots.Count == 0) return;
            var t = s.tiles[pick(s, spots)];
            t.feature = null; t.hills = false;
            if (t.terrain == "desert" || t.terrain == "tundra") t.terrain = "plains";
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
        if (race == "elves")
        {
            var spots = near.Where((k) => { var t = s.tiles[k]; return isOpenLand(t) && string.IsNullOrEmpty(t.feature) && (string.IsNullOrEmpty(t.resource) || t.resource == "game"); }).ToList();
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
        var cfg = MAP_SIZES[s.size];
        for (int attempt = 0; ; attempt++)
        {
            s.rng = unchecked((uint)(s.seed + attempt * 7919L));
            terrain(s, Math.Min(0.75, 0.52 + attempt * 0.03));
            scatterResources(s);
            var main = largestComponent(s);
            var sites = main.Where((i) =>
            {
                var t = s.tiles[i];
                return !t.hills && neighbors(s, i).Count((n) => isOpenLand(s.tiles[n])) >= 4;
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
            if (isles.Count < n && attempt < 30) continue;
            int smalls = n + cfg.towns / 2;
            for (int k = 0; k < smalls; k++) { int c = spot(small + 3); if (c >= 0) isles.Add((c, small * (0.7 + 0.5 * rand(s)))); }
            terrain(s, 0.36, isles);
            scatterResources(s);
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
                    // near its middle, but with the sea within two tiles, so the capital can have a harbour
                    int d = dist(s, i % s.w, i / s.w, at % s.w, at / s.w);
                    int wet = 0; foreach (int q in within(s, i % s.w, i / s.w, 2)) if (isWater(s.tiles[q])) wet++;
                    if (wet < 4 || neighbors(s, i).Any((q) => isWater(s.tiles[q]))) continue;
                    if (d < bd) { bd = d; bi = i; }
                }
                if (bi < 0 || bd > big * 1.1) { ok = false; break; }
                var home = landComponent(s, bi);
                if (home.Count < need || homes.Any((h) => h.Contains(bi))) { ok = false; break; }
                starts.Add(bi); homes.Add(home);
            }
            if (!ok && attempt < 30) continue;
            if (!ok) return fallbackContinent(s, races);
            for (int k = 0; k < starts.Count; k++) fitStart(s, starts[k], races[k]);
            // no two starts may be joined by land or by coastal water a unit could wade along: between peoples there must be ocean
            if (!seaApart(s, starts) && attempt < 30) continue;
            if (!seaApart(s, starts)) return fallbackContinent(s, races);
            homes = starts.Select((i) => landComponent(s, i)).ToList();
            // and no people's island much poorer in room than another's
            int least = homes.Min((h) => h.Count), most = homes.Max((h) => h.Count);
            if (most > least * 1.35 && attempt < 30) continue;
            var towns = new List<int>();
            var sites = Enumerable.Range(0, N).Where((i) => isOpenLand(s.tiles[i]) && string.IsNullOrEmpty(s.tiles[i].resource) && neighbors(s, i).Count((q) => isOpenLand(s.tiles[q])) >= 3).ToList();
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
