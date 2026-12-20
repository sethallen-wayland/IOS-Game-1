// The True Start world: one fixed map of the known world of Meridian, like Civilization's True Start Location Earth. Its continents,
// seas and lands are always the same, drawn from the sketch below and stretched to the size of map chosen, and each people starts in
// its own homeland: the Rimeborn in the frozen north, the Durn in the mountains under it, the Ashari in the southern desert, the
// Nerethi on the eastern isles. Homelands of peoples not in the match lie empty, free to settle. Only the resources, ruins and
// city-states change from match to match.
namespace Meridian.Core;

public static partial class Engine
{
    /// The known world, one character a cell (the map is stretched over it, so a cell is about one tile on a small map). It wraps
    /// east to west and north to south, like every map.
    ///   . sea   i pack ice   s glacier   t tundra   F tundra forest   g grassland   p plains   f forest   h hills
    ///   H plains hills   m mountains   k dark wooded hills   b moor   w marsh   j jungle   d desert   D desert hills   v fire hills
    static readonly string[] KNOWN_WORLD =
    {
        "iiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiii",
        "iiiiii.......ssssss.........ssss.......iiiiiiiii",
        ".......sssssttttttttss....sstttss.........ii....",
        "......ssttttFFFttttttts...stttbbbbs.............",
        ".....sttFFFFFFtttFFFtts...ttbbbbwbbtt...........",
        "....tttFFFFFtttmmmtFFtt...tbbwbbbbbbt...........",
        ".....ttFFFttmmmmmmmmttt..ppbbbbbwbbHH...........",
        "......tttpmmmmmmmmmmmpp..pHHbbbbbbHHH......f....",
        ".......ppgmmmmhmmmmmpgg..pppHHppppHHHp....fg....",
        "..h...hhpggghhgpgggpfffffgpppHHHpppHHpp...ff....",
        ".hhh.hhhhgggggpppgfffffffffppppHHHppHppp........",
        ".hhhhhhhggggppgppgfffffffffffpppHHpppppp.....g..",
        "..hhhhhhggpggppggffffffjfffffppppppHppp.....ggg.",
        "...hhhhgggggppkkkffffffffffffppppHHppp......ggf.",
        "....hhggggppkkkkkkkfffffwwfffpppppppp...........",
        ".....ggggpppkkkkkkkkgg..wwwww...pppp......f.....",
        "......ggpppkkkkkkkhgg....www.....pp......ggg....",
        ".......ppHH..kkkhhggg......................gg...",
        "................ggw....................vv.......",
        "......pddddddd....wwjjjjj....ppvvvvvvvvvv.......",
        ".....ppdddddddddd..wwjjjjjjw..pvvvvvvvvvv.......",
        "....ppdddDDddddddd..wwjjjjjjw.ppvvvvvmvvvp..f...",
        "....pdddDDDdddddddd.wjjjjjjjjw.pppvvvvvvpp.ggf..",
        ".....dddddddddddddd..wjjjjjwww..ppppvvvpp...g...",
        ".....pddddddddDDddp...wwjjjwww...pppppp.........",
        "......ppdddddddddpp....wwwww.....ppp............",
        ".......pppdddddppp..............................",
        ".........ppppppp................................",
        ".............................................iii",
        "iiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiiii",
    };
    /// Where each people's homeland lies on the sketch (column, row).
    public static readonly JsMap<(double x, double y)> HOMELANDS = new()
    {
        ["humans"] = (12, 11), ["elves"] = (22, 12), ["dwarves"] = (14, 8), ["orcs"] = (34, 11), ["darkelves"] = (14, 15), ["lizardfolk"] = (24, 21),
        ["halflings"] = (4, 12), ["drakkull"] = (32, 21), ["seaelves"] = (45, 12), ["ashari"] = (11, 22), ["rimeborn"] = (10, 4), ["barrowed"] = (31, 6),
    };
    /// The world's own seed: the land is the same in every match.
    const uint KNOWN_WORLD_SEED = 0x4d455249;

    static char knownCell(double sx, double sy)
    {
        int W = KNOWN_WORLD[0].Length, H = KNOWN_WORLD.Length;
        int cx = ((int)Math.Floor(sx) % W + W) % W, cy = ((int)Math.Floor(sy) % H + H) % H;
        return KNOWN_WORLD[cy][cx];
    }
    /// The sketch position of tile i.
    static (double x, double y) sketchAt(State s, int i)
    {
        int W = KNOWN_WORLD[0].Length, H = KNOWN_WORLD.Length;
        double x = i % s.w + ((i / s.w) % 2 == 1 ? 0.5 : 0) + 0.25, y = i / s.w + 0.5;
        return (x * W / s.w, y * H / s.h);
    }
    /// The tile nearest a sketch position.
    static int tileAtSketch(State s, double sx, double sy)
    {
        int W = KNOWN_WORLD[0].Length, H = KNOWN_WORLD.Length;
        int y = Math.Clamp((int)Math.Floor(sy * s.h / H), 0, s.h - 1);
        int x = Math.Clamp((int)Math.Floor(sx * s.w / W - (y % 2 == 1 ? 0.5 : 0)), 0, s.w - 1);
        return y * s.w + x;
    }

    /// The same values spread evenly over 0 to 1 by rank, so a threshold of 0.7 marks the top 30% of the map.
    static float[] evenly(float[] v)
    {
        var order = Enumerable.Range(0, v.Length).OrderBy((i) => v[i]).ThenBy((i) => i).ToArray();
        var o = new float[v.Length];
        for (int k = 0; k < order.Length; k++) o[order[k]] = (float)(k / (double)Math.Max(1, order.Length - 1));
        return o;
    }

    static MapResult generateTrueStart(State s, List<string> races)
    {
        var cfg = MAP_SIZES[s.size];
        long matchRng = s.rng;
        // the land itself comes from the world's own seed, so it is the same every match (and on every map size, stretched)
        s.rng = KNOWN_WORLD_SEED ^ (uint)(s.w * 131 + s.h);
        float[] warpX = fbm(s, 7), warpY = fbm(s, 7), rough = evenly(fbm(s, 4)), moist = evenly(fbm(s, 5)), crag = evenly(torusNoise(s, 1.6));
        double reach = 0.55 * Math.Max(1, (double)s.w / KNOWN_WORLD[0].Length);
        s.tiles = new List<Tile>();
        var zone = new char[s.w * s.h];
        for (int i = 0; i < s.w * s.h; i++)
        {
            var (sx, sy) = sketchAt(s, i);
            // a little wander at the edges of each region, so no shore or border runs along the sketch's grid
            double kx = KNOWN_WORLD[0].Length / (double)s.w;
            sx += ((double)warpX[i] - 0.5) * reach * 2.2 * kx; sy += ((double)warpY[i] - 0.5) * reach * 2.2 * kx;
            char z = zone[i] = knownCell(sx, sy);
            double r = rough[i], m = moist[i], cr = crag[i];
            var t = new Tile { terrain = "grassland" };
            switch (z)
            {
                case '.': t.terrain = "ocean"; break;
                case 'i': t.terrain = "packice"; break;
                case 's': t.terrain = r > 0.7 ? "mountain" : "glacier"; break;
                case 't': t.terrain = "tundra"; t.hills = r > 0.66; if (m > 0.68) t.feature = "forest"; break;
                case 'F': t.terrain = "tundra"; t.hills = r > 0.7; if (m > 0.3) t.feature = "forest"; break;
                case 'g': t.terrain = "grassland"; t.hills = r > 0.7; if (m > 0.72) t.feature = "forest"; else if (m < 0.2 && !t.hills) t.feature = "marsh"; break;
                case 'p': t.terrain = "plains"; t.hills = r > 0.68; if (m > 0.75) t.feature = "forest"; break;
                case 'f': t.terrain = m > 0.5 ? "grassland" : "plains"; t.hills = r > 0.74; if (m > 0.22) t.feature = "forest"; break;
                case 'h': t.terrain = "grassland"; t.hills = r > 0.38; if (m > 0.78) t.feature = "forest"; break;
                case 'H': t.terrain = "plains"; t.hills = r > 0.3; if (r > 0.82) { t.terrain = "mountain"; t.hills = false; } break;
                case 'm': if (cr * 0.6 + r * 0.4 > 0.42) t.terrain = "mountain"; else { t.terrain = m > 0.5 ? "tundra" : "plains"; t.hills = true; } break;
                case 'k': t.terrain = "grassland"; t.hills = r > 0.35; if (m > 0.25) t.feature = "forest"; break;
                case 'b': t.terrain = m > 0.55 ? "tundra" : "plains"; t.hills = r > 0.45; if (m > 0.7 && !t.hills) t.feature = "marsh"; break;
                case 'w': t.terrain = "grassland"; if (m > 0.3 && r < 0.7) t.feature = "marsh"; else if (m > 0.2) t.feature = "jungle"; break;
                case 'j': t.terrain = m > 0.4 ? "grassland" : "plains"; t.hills = r > 0.75; if (m > 0.18) t.feature = "jungle"; break;
                case 'd': t.terrain = "desert"; t.hills = r > 0.78; break;
                case 'D': t.terrain = "desert"; t.hills = r > 0.3; if (r > 0.85) { t.terrain = "mountain"; t.hills = false; } break;
                case 'v': if (cr * 0.6 + r * 0.4 > 0.55) t.terrain = "mountain"; else { t.terrain = "plains"; t.hills = r > 0.28; } break;
            }
            if (t.terrain == "mountain") { t.hills = false; t.feature = null; }
            s.tiles.Add(t);
        }
        for (int i = 0; i < s.tiles.Count; i++)
            if (s.tiles[i].terrain == "ocean" && neighbors(s, i).Any((n) => !isWater(s.tiles[n]))) s.tiles[i].terrain = "coast";
        // the height of the land: it rises away from the sea and up into the mountains
        var elev = new float[s.tiles.Count];
        var far = new int[s.tiles.Count];
        var queue = new Queue<int>();
        for (int i = 0; i < s.tiles.Count; i++) { if (isWater(s.tiles[i])) queue.Enqueue(i); else far[i] = -1; }
        while (queue.Count > 0)
        {
            int c = queue.Dequeue();
            foreach (int n in neighbors(s, c)) if (far[n] < 0) { far[n] = far[c] + 1; queue.Enqueue(n); }
        }
        for (int i = 0; i < s.tiles.Count; i++)
        {
            var t = s.tiles[i];
            elev[i] = isWater(t) ? 0.1f : (float)(0.3 + 0.05 * far[i] + (t.terrain == "mountain" ? 0.3 : t.hills ? 0.12 : 0) + rough[i] * 0.1);
        }
        var lake = lakes(s, elev);
        carveRivers(s, elev, (i) => s.tiles[i].hills || neighbors(s, i).Any((n) => s.tiles[n].terrain == "mountain"));
        // the fire hills smoulder: a volcano or two among them, ringed with ash
        var fire = Enumerable.Range(0, s.tiles.Count).Where((i) => zone[i] == 'v' && s.tiles[i].terrain == "mountain").ToList();
        var peaks = new List<int>();
        foreach (int i in fire)
        {
            if (peaks.Count >= Math.Max(2, s.w / 30)) break;
            if (peaks.Any((p) => dist(s, i % s.w, i / s.w, p % s.w, p / s.w) < 5) || rand(s) < 0.6) continue;
            peaks.Add(i); s.tiles[i].volcano = true;
            foreach (int n in within(s, i % s.w, i / s.w, 2)) if (n != i) makeAsh(s.tiles[n]);
        }
        oases(s);
        // warmth by latitude: the middle row is the warmest
        var temp = new float[s.tiles.Count];
        for (int i = 0; i < s.tiles.Count; i++) temp[i] = (float)(1 - Math.Abs((i / s.w) + 0.5 - s.h / 2.0) / (s.h / 2.0));
        reefs(s, temp, quantile(temp, 0.33), lake);

        // what changes from match to match: resources, starts' fitting, city-states
        s.rng = matchRng;
        scatterResources(s, lake);
        bool site(int i, int land)
        {
            var t = s.tiles[i];
            return isOpenLand(t) && !t.hills && !lake.Contains(i) && neighbors(s, i).Count((n) => isOpenLand(s.tiles[n])) >= land
                && !neighbors(s, i).Any(lake.Contains) && !within(s, i % s.w, i / s.w, 3).Any((k) => s.tiles[k].volcano);
        }
        var starts = new List<int>();
        foreach (var race in races)
        {
            var (hx, hy) = HOMELANDS.TryGetValue(race, out var h) ? h : (24.0, 12.0);
            int home = tileAtSketch(s, hx, hy);
            int best = -1, bd = int.MaxValue;
            // the nearest good site to the homeland's heart, kept clear of the other starts
            for (int need = 4; need >= 2 && best < 0; need--)
                for (int i = 0; i < s.tiles.Count; i++)
                {
                    if (!site(i, need) || starts.Any((o) => dist(s, i % s.w, i / s.w, o % s.w, o / s.w) < 6)) continue;
                    int d = dist(s, i % s.w, i / s.w, home % s.w, home / s.w);
                    if (d < bd) { bd = d; best = i; }
                }
            if (best < 0) best = Enumerable.Range(0, s.tiles.Count).First((i) => isOpenLand(s.tiles[i]) && !starts.Contains(i));
            starts.Add(best);
        }
        for (int k = 0; k < starts.Count; k++) fitStart(s, starts[k], races[k]);
        // the city-states, anywhere on the land, clear of the starts and of one another
        var spots = Enumerable.Range(0, s.tiles.Count).Where((i) => site(i, 3)).ToList();
        var towns = new List<int>();
        bool clear(int i, List<int> list, int d) => list.All((o) => dist(s, i % s.w, i / s.w, o % s.w, o / s.w) >= d);
        for (int tries = 0; towns.Count < cfg.towns && tries < 6000 && spots.Count > 0; tries++)
        {
            int i = pick(s, spots);
            if (!isOpenLand(s.tiles[i]) || !string.IsNullOrEmpty(s.tiles[i].resource)) continue;
            int ease = tries / 2000;
            if (clear(i, starts, 7 - ease) && clear(i, towns, 6 - ease)) towns.Add(i);
        }
        foreach (int i in towns) { var t = s.tiles[i]; t.feature = null; t.hills = false; if (t.terrain == "desert" || t.terrain == "tundra") t.terrain = "plains"; }
        return new MapResult { starts = starts, towns = towns };
    }
}
