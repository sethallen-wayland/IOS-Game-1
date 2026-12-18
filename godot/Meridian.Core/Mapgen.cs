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
    static void terrain(State s, double landShare)
    {
        float[] elev = fbm(s, 10), moist = fbm(s, 8), temp = fbm(s, 14), rough = fbm(s, 5);
        double sea = quantile(elev, 1 - landShare);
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
        // rivers run downhill from rough ground to the sea, wandering as they go: each step leans away from the way it came,
        // so a river bends rather than running straight down a long smooth slope
        int rivers = Js.RoundI((s.w * s.h) / RIVER_AREA);
        for (int r = 0; r < rivers; r++)
        {
            int cur = randInt(s, s.tiles.Count);
            if (!isOpenLand(s.tiles[cur]) || rough[cur] < hill) continue;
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
        // the coldest open sea freezes over
        double iceSea = quantile(temp, 0.05, (i) => !isLandI(i));
        for (int i = 0; i < s.tiles.Count; i++) if (s.tiles[i].terrain == "ocean" && temp[i] < iceSea) s.tiles[i] = new Tile { terrain = "packice" };
        volcanoes(s);
        oases(s);
        reefs(s, temp, coolThird);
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
    static void reefs(State s, float[] temp, double coolThird)
    {
        for (int i = 0; i < s.tiles.Count; i++)
        {
            var t = s.tiles[i];
            if (t.terrain != "coast" || temp[i] < coolThird) continue;
            bool warm = neighbors(s, i).Any((n) => { var o = s.tiles[n]; return o.terrain == "grassland" || o.terrain == "plains" || o.feature == "jungle"; });
            if (warm && rand(s) < 1.0 / 6) t.feature = "reef";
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
            // the Sea Elves start on the shore, with a reef off it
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
            var spots = outer.Where((k) => string.IsNullOrEmpty(s.tiles[k].resource) && s.tiles[k].terrain != "mountain").ToList();
            while (count((t) => t.terrain == "desert") < 3 && spots.Count != 0)
            {
                var t = s.tiles[Js.Splice(spots, randInt(s, spots.Count), 1)[0]];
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
            while (count((t) => t.terrain == "tundra") < 3 && spots.Count != 0)
            {
                var t = s.tiles[Js.Splice(spots, randInt(s, spots.Count), 1)[0]];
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
                // and well clear of any volcano
                return !t.hills && neighbors(s, i).Count((n) => isOpenLand(s.tiles[n])) >= 4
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
}
