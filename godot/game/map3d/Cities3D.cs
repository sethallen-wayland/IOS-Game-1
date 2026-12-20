// The cities of the 3D map. A settlement grows with its size (hamlet, town, city, great city) and is built the way its people
// build: human keeps and gables, elven spires and tree-homes, a dwarven gate in the rock, orc tents behind stakes, dark-elf needles,
// a lizardfolk pyramid over stilt huts, halfling burrows and gardens, a Drakkull crag with its roost. What the city holds is shown:
// each building of the centre adds its own structure, and each wonder stands as a landmark at the edge of the tile (Wonders.cs).
// Free towns are plain; the dark Citadel is apart.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game.Map3D;

public static partial class Cities
{
    static readonly Dictionary<string, ArrayMesh> cache = new();
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Color Hex(string h) => new Color(h);
    static readonly float[] Sides = { -1f, 1f };
    public static int CacheCount => cache.Count;
    /// The buildings that stand in the centre (the others stand in their quarters).
    static readonly string[] CORE = { "walls", "granary", "monument", "watermill", "deepmine", "tavern", "aqueduct" };

    /// 0 hamlet (to 3), 1 town (to 7), 2 city (to 12), 3 great city.
    public static int Tier(int size) => size <= 3 ? 0 : size <= 7 ? 1 : size <= 12 ? 2 : 3;
    /// The wonder a city is at work on (in its queue, with something done), if any.
    public static string? WonderInHand(City c)
    {
        foreach (var q in c.queue) if (q.kind == "wonder" && c.progress.Get(itemKey(q), 0) > 0) return q.id;
        return null;
    }
    /// For pictures of the wonders only: stands them in two rows before the city instead of round its edge.
    public static bool Gallery;
    public static string Key(State s, City c)
    {
        string race = c.dark ? "dark" : c.owner != NEUTRAL ? s.players[c.owner].race : "free";
        string col = c.owner != NEUTRAL ? RACES[s.players[c.owner].race].color : c.dark ? MapRender.DARK_COLOR : MapRender.NEUTRAL_COLOR;
        var sb = new StringBuilder();
        sb.Append(race).Append('|').Append(col).Append('|').Append(Tier(c.size)).Append(c.capital ? 'C' : 'c').Append(c.id % 3).Append('|');
        foreach (string b in CORE) sb.Append(c.buildings.Contains(b) ? '1' : '0');
        // wonders stand on tiles of their own now; only the gallery of pictures puts them round the city
        if (Gallery && c.wonders != null) foreach (string w in c.wonders) sb.Append('|').Append(w);
        if (Gallery && WonderInHand(c) is string hand) sb.Append("|+").Append(hand);
        if (Gallery) sb.Append("|G");
        return sb.ToString();
    }
    public static ArrayMesh Get(State s, City c)
    {
        string key = Key(s, c);
        if (cache.TryGetValue(key, out var have)) return have;
        if (cache.Count > 600) cache.Clear();
        var k = new Kit();
        if (c.dark) Citadel(k);
        else
        {
            bool free = c.owner == NEUTRAL;
            var team = free ? Hex("#a89c84") : Pal.Team(RACES[s.players[c.owner].race].color);
            string race = free ? "free" : s.players[c.owner].race;
            var look = LookOf(race, Tier(c.size));
            MB.MatMap = GrimTex.Wears(race) && Mood.Cur.Textured ? GrimTex.Town(race, look.stone, look.wall, look.roof2, look.ground, look.yard, team) : null;
            MB.FloorSwap = MB.MatMap != null ? GrimTex.Floors(race) : null;
            Town(k, race, team, Tier(c.size), new HashSet<string>(c.buildings), c.capital, c.id % 3);
            MB.MatMap = null; MB.FloorSwap = null;
            if (Mood.Cur.Torches) { Torch(k, V(-0.5f, 0, 0.8f), 1.15f); Torch(k, V(0.5f, 0, 0.8f), 1.15f); if (Tier(c.size) >= 2) { Torch(k, V(-0.88f, 0, 0.1f)); Torch(k, V(0.88f, 0, 0.1f)); } }
            var all = Gallery ? new List<string>(c.wonders ?? new List<string>()) : new List<string>();
            string? hand = Gallery ? WonderInHand(c) : null;
            for (int n = 0; n < all.Count + (hand != null ? 1 : 0) && n < Slots.Length; n++)
            {
                float a = Mathf.DegToRad(Slots[n]); float r = 0.9f;
                var at = Gallery ? V((n % 5 - 2) * 1.9f + (n >= 5 ? 0.95f : 0), 0, n >= 5 ? 3.0f : 1.6f) : V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r * 0.98f);
                using (k.At(at, 0, 1.3f))
                    if (n < all.Count) Wonders.Build(k, all[n], team); else Wonders.Scaffold(k, hand!, team);
            }
        }
        var mesh = k.S.Build();
        cache[key] = mesh;
        return mesh;
    }
    /// Where a city's wonders stand, in the order they were raised: round the edge of its tile, the back first (degrees; 0 east, -90 north).
    static readonly float[] Slots = { 178, 2, -142, -38, 138, 42, -90, 112, 68, 90 };

    // ---------- shared parts ----------
    static void House(Kit k, Vector3 p, float yaw, float w, float d, float h, Color wall, Color roof, bool chimney = true)
    {
        using var _ = k.At(p, yaw); var m = k.S;
        m.BoxB(V(0, 0, 0), V(w, h, d), wall);
        m.Gable(V(0, h, 0), w * 1.16f, d * 1.25f, h * 0.85f, roof, wall);
        m.Box(V(0, h * 0.4f, d / 2), V(w * 0.2f, h * 0.8f, 0.012f), Pal.DWood);
        Pane(k, V(w * 0.3f, h * 0.6f, d / 2), V(w * 0.14f, h * 0.3f, 0.012f));
        if (chimney) m.BoxB(V(w * 0.28f, h, -d * 0.2f), V(w * 0.14f, h * 0.95f, w * 0.14f), Pal.StoneD);
    }
    /// A window: glass by day, lit from inside in a mood that has the lamps on.
    public static void Pane(Kit k, Vector3 ctr, Vector3 size)
    {
        if (Mood.Cur.LitWindows) k.G.Box(ctr, size, Pal.WindowLight); else k.S.Box(ctr, size, Pal.Window);
    }
    /// A torch on a post, and the pool of its light on the ground.
    public static void Torch(Kit k, Vector3 p, float sz = 1)
    {
        k.S.Rod(p, p + V(0, 0.3f * sz, 0), 0.016f * sz, Pal.DWood, 4);
        k.S.Frustum(p + V(0, 0.3f * sz, 0), 0.016f * sz, 0.034f * sz, 0.05f * sz, 5, Pal.Dark, 0, null, 1, 0);
        k.G.Frustum(p + V(0, 0.35f * sz, 0), 0.036f * sz, 0, 0.13f * sz, 5, Pal.TorchFlame);
        k.G.Frustum(p + V(0.008f, 0.35f * sz, 0.004f), 0.02f * sz, 0, 0.08f * sz, 4, Pal.Lt(Pal.TorchFlame, 0.45f));
        k.G.Disc(p + V(0, 0.016f, 0), 0.2f * sz, 8, Pal.TorchPool); k.G.Disc(p + V(0, 0.02f, 0), 0.1f * sz, 8, Pal.Lt(Pal.TorchPool, 0.18f));
    }
    public static void Forget() => cache.Clear();
    public static void Banner(Kit k, Vector3 b, Color team, float poleH, float len, float hh, Color? pole = null)
    {
        var m = k.S; m.Rod(b - V(0, 0.1f, 0), b + V(0, poleH, 0), 0.012f, pole ?? Pal.DWood, 4);
        var t = b + V(0, poleH, 0);
        m.Flag(t, V(len, 0, 0.03f), hh, team, true);
        m.Blob(t + V(0, 0.02f, 0), V(0.022f, 0.022f, 0.022f), Pal.Gold, 4, 3, 0, 1);
    }
    /// A thread of smoke: a few pale puffs that drift.
    public static void Smoke(Kit k, Vector3 p, float sz = 1, Color? col = null)
    {
        var c = col ?? Hex("#d9d6d0"); k.S.Sway = 0.35f;
        for (int q = 0; q < 3; q++) k.S.Blob(p + V(0.03f * q, 0.08f + 0.11f * q, 0.02f * q) * sz, V(0.04f, 0.04f, 0.04f) * sz * (1 + 0.35f * q), c.Lerp(Colors.White, 0.15f * q), 5, 3, 0.2f, q + 3);
        k.S.Sway = 0;
    }
    static void Tower(Kit k, Vector3 p, float r, float h, Color roof, Color stone, bool flag = false, Color? team = null, int n = 8, float roofH = 2.3f)
    {
        var m = k.S;
        m.Frustum(p, r * 1.08f, r * 0.95f, h, n, stone, 0, null, 1, 0);
        m.Frustum(p + V(0, h, 0), r * 1.2f, r * 1.2f, r * 0.5f, n, Pal.Dk(stone, 0.82f));
        m.Frustum(p + V(0, h + r * 0.5f, 0), r * 1.35f, 0, r * roofH, n, roof);
        m.Box(p + V(0, h * 0.62f, r), V(r * 0.3f, r * 0.7f, 0.02f), Pal.Dark);
        if (flag) Banner(k, p + V(0, h + r * (roofH + 0.3f), 0), team!.Value, 0.3f, 0.22f, 0.14f);
    }
    static void Tree(Kit k, Vector3 p, float sc, Color leaf, int seed)
    {
        var m = k.S;
        m.Rod(p, p + V(0, 0.3f * sc, 0), 0.035f * sc, 0.025f * sc, Pal.Trunk, 5);
        m.Blob(p + V(0, 0.46f * sc, 0), V(0.2f, 0.2f, 0.2f) * sc, leaf, 6, 3, 0.16f, seed, Pal.Lt(leaf, 0.14f));
    }
    static void Brazier(Kit k, Vector3 p, float sz, Color? flame = null)
    {
        k.S.Frustum(p, 0.02f * sz, 0.05f * sz, 0.1f * sz, 5, Pal.Dark, 0, null, 1, 0);
        k.G.Frustum(p + V(0, 0.1f * sz, 0), 0.04f * sz, 0, 0.13f * sz, 5, flame ?? Hex("#ff9a2e"));
    }

    // ---------- the look of each people ----------
    sealed class Look { public Color stone, wall, roof2, ground, yard; }
    static Look LookOf(string race, int tier) => race switch
    {
        "elves" => new Look { stone = Hex("#f1efe6"), wall = Hex("#f4f1e4"), roof2 = Hex("#d9c06a"), ground = Hex("#9ac878"), yard = Hex("#a9cf86") },
        "dwarves" => new Look { stone = Hex("#8f8d92"), wall = Hex("#9d9a98"), roof2 = Hex("#5f5c62"), ground = Hex("#a8a49c"), yard = Hex("#b5b1a8") },
        "orcs" => new Look { stone = Hex("#6e5a44"), wall = Hex("#8a6a48"), roof2 = Hex("#7a5a3c"), ground = Hex("#9a7f5c"), yard = Hex("#8f7350") },
        "darkelves" => new Look { stone = Hex("#3b3548"), wall = Hex("#4a4258"), roof2 = Hex("#2a2536"), ground = Hex("#6a637a"), yard = Hex("#756e86") },
        "lizardfolk" => new Look { stone = Hex("#d9c08a"), wall = Hex("#cfb47c"), roof2 = Hex("#c9a35a"), ground = Hex("#8fae7a"), yard = Hex("#b9a878") },
        "halflings" => new Look { stone = Hex("#c9b48a"), wall = Hex("#e9dcb8"), roof2 = Hex("#7ab04e"), ground = Hex("#8fc862"), yard = Hex("#a3d06e") },
        "drakkull" => new Look { stone = Hex("#5c545c"), wall = Hex("#6a6068"), roof2 = Hex("#b8402a"), ground = Hex("#8d8790"), yard = Hex("#9a949c") },
        // the later races: their own colours on a borrowed way of building (see Arch)
        "seaelves" => new Look { stone = Hex("#eef3f4"), wall = Hex("#f4f7f6"), roof2 = Hex("#3c7fc0"), ground = Hex("#d8cc9e"), yard = Hex("#e2d8b0") },
        "ashari" => new Look { stone = Hex("#d9b48a"), wall = Hex("#e6c59a"), roof2 = Hex("#b0447a"), ground = Hex("#d9bf8a"), yard = Hex("#e3cc9a") },
        "rimeborn" => new Look { stone = Hex("#b8c2c8"), wall = Hex("#c9d2d8"), roof2 = Hex("#6fa3c4"), ground = Hex("#d9e2e6"), yard = Hex("#e4ebee") },
        "barrowed" => new Look { stone = Hex("#8a867a"), wall = Hex("#a19c8e"), roof2 = Hex("#3d3d4a"), ground = Hex("#6e6a62"), yard = Hex("#7a766c") },
        _ => new Look { stone = Pal.Stone, wall = Pal.Wall, roof2 = Pal.RoofT, ground = tier == 0 ? Hex("#b9a276") : Hex("#cdbb94"), yard = Hex("#cdbb94") },
    };

    /// The way of building a later race borrows: the shapes of an older people's houses, keeps and walls, in its own colours.
    static string Arch(string race) => race switch { "seaelves" => "elves", "ashari" => "lizardfolk", "rimeborn" => "dwarves", "barrowed" => "darkelves", _ => race };
    static void Town(Kit k, string race, Color team, int tier, HashSet<string> has, bool capital, int variant)
    {
        var m = k.S; var g = new Rng(tier * 7 + variant, 11); bool free = race == "free";
        var L = LookOf(race, tier); Color teamD = Pal.Dk(team, 0.85f);
        race = Arch(race);
        bool walls = has.Contains("walls");
        m.Disc(V(0, 0.012f, 0), tier == 0 ? 0.76f : 0.88f, 6, L.ground, Mathf.Pi / 6);
        if (tier >= 1) m.Disc(V(0.05f, 0.016f, 0.2f), 0.4f, 8, L.yard);
        if (walls) Walls(k, race, team, tier, L);
        else if (tier >= 1 && race is "humans" or "free" or "halflings" or "elves")
        {
            // an open town: a low fence (or hedge) round the back
            for (int i = 0; i < 9; i++)
            {
                float a0 = Mathf.Pi * (1.0f + i / 9f), a1 = Mathf.Pi * (1.0f + (i + 1) / 9f);
                var a = V(Mathf.Cos(a0) * 0.84f, 0, Mathf.Sin(a0) * 0.8f); var b = V(Mathf.Cos(a1) * 0.84f, 0, Mathf.Sin(a1) * 0.8f);
                if (race == "halflings") m.Blob((a + b) / 2 + V(0, 0.02f, 0), V(0.16f, 0.07f, 0.06f), Hex("#5f9a45"), 5, 2, 0.15f, i, null, true);
                else { m.Rod(a, a + V(0, 0.1f, 0), 0.014f, Pal.DWood, 4); m.Rod(a + V(0, 0.07f, 0), b + V(0, 0.07f, 0), 0.009f, Pal.Wood, 3); }
            }
        }
        var kp = V(-0.04f, 0, -0.3f);
        Keep(k, race, team, tier, capital, L, kp);

        // what the city has built in its centre
        var taken = new List<Vector3>();
        void Place(string id, Vector3 at, Action<Vector3> build) { if (!has.Contains(id)) return; taken.Add(at); build(at); }
        Place("granary", V(0.52f, 0, 0.24f), (p) => Granary(k, race, team, p, L));
        Place("monument", V(0.1f, 0, 0.52f), (p) => Monument(k, team, p, L));
        Place("tavern", V(-0.46f, 0, 0.4f), (p) => Tavern(k, race, team, p, L));
        Place("watermill", V(-0.66f, 0, -0.02f), (p) => Watermill(k, team, p, L));
        Place("deepmine", V(0.58f, 0, -0.34f), (p) => DeepMine(k, team, p));
        if (has.Contains("aqueduct")) Aqueduct(k, L);

        // homes: more with every step in size, most roofed in the owner's colour
        var spots = new (float x, float z, float yaw)[]
        {
            (-0.5f, 0.1f, 25), (0.44f, -0.26f, -70), (0.3f, 0.5f, 30), (-0.3f, 0.5f, 10), (0.44f, 0.1f, -20),
            (-0.56f, -0.24f, 80), (-0.12f, 0.14f, 0), (0.6f, -0.02f, -85), (-0.62f, 0.3f, 60), (0.2f, 0.16f, 45), (-0.1f, 0.6f, 0), (0.62f, 0.38f, -40), (-0.32f, 0.26f, 20),
        };
        int count = free ? 3 + tier * 2 : new[] { 3, 5, 8, 11 }[tier], made = 0;
        for (int i = 0; i < spots.Length && made < count; i++)
        {
            var sp = spots[(i + variant * 2) % spots.Length]; var at = V(sp.x, 0, sp.z);
            bool clash = false; foreach (var t in taken) if (t.DistanceTo(at) < 0.25f) clash = true;
            if (clash) continue;
            float sc = (tier == 0 ? 1.08f : 0.95f) * g.R(0.9f, 1.1f);
            Home(k, race, team, teamD, L, at, sp.yaw + g.R(-8, 8), sc, made, g);
            made++;
        }
        if (tier >= 1 && !has.Contains("monument")) { m.Frustum(V(0.1f, 0, 0.3f), 0.05f, 0.05f, 0.05f, 7, Pal.StoneD); k.G.Disc(V(0.1f, 0.052f, 0.3f), 0.038f, 7, Hex("#7fd4ee")); }
        if (free) m.Blob(kp + V(0, tier == 0 ? 0.36f : 0.4f + 0.12f * tier + 0.05f, 0), V(0.14f, 0.12f, 0.14f), Hex("#d9c9a0"), 8, 3, 0, 2, null, true);
    }

    /// One home, the way its people build.
    static void Home(Kit k, string race, Color team, Color teamD, Look L, Vector3 p, float yaw, float sc, int i, Rng g)
    {
        var m = k.S; bool alt = i % 3 == 2;
        using var _ = k.At(p, yaw, sc);
        if (Grim(race)) { if (race == "humans") ArdeniHome(k, team, teamD, i, g); else DrakkullHome(k, team, i, g); return; }
        switch (race)
        {
            case "elves":
                if (i % 3 == 1)
                {
                    // a tree-home: a hut in the fork of a great tree, a lantern at its door
                    m.Rod(V(0, 0, 0), V(0, 0.34f, 0), 0.05f, 0.035f, Hex("#8a6a48"), 5);
                    m.Frustum(V(0.02f, 0.2f, 0.02f), 0.1f, 0.1f, 0.012f, 7, Pal.LWood); m.Frustum(V(0.02f, 0.21f, 0.02f), 0.065f, 0.06f, 0.07f, 6, L.wall, 0, null, 1, 0); m.Frustum(V(0.02f, 0.28f, 0.02f), 0.085f, 0, 0.1f, 6, team);
                    m.Blob(V(-0.04f, 0.5f, -0.03f), V(0.2f, 0.17f, 0.2f), Hex("#4f9a52"), 6, 3, 0.18f, i, Hex("#6ab25e")); m.Blob(V(0.1f, 0.42f, 0.08f), V(0.12f, 0.1f, 0.12f), Hex("#5aa658"), 5, 3, 0.18f, i + 7);
                    k.G.Blob(V(0.09f, 0.22f, 0.1f), V(0.016f, 0.02f, 0.016f), Hex("#ffe9a0"), 4, 2, 0, 1);
                }
                else { m.Frustum(V(0, 0, 0), 0.09f, 0.08f, 0.14f, 7, L.wall, 0, null, 1, 0); m.Frustum(V(0, 0.14f, 0), 0.115f, 0, 0.3f, 7, alt ? L.roof2 : team); m.Box(V(0, 0.06f, 0.082f), V(0.04f, 0.1f, 0.012f), Hex("#6a8a5a")); k.G.Blob(V(0, 0.45f, 0), V(0.012f, 0.016f, 0.012f), Hex("#bfffd0"), 4, 2, 0, 2); }
                break;
            case "dwarves":
            {
                // a stone hall: low, square, a slab for a roof, the door framed in gold
                float w = 0.26f, d = 0.2f, h = 0.13f + 0.02f * (i % 3);
                m.BoxB(V(0, 0, 0), V(w, h, d), L.wall, 0.94f, 0.94f); m.BoxB(V(0, h, 0), V(w * 1.04f, 0.035f, d * 1.06f), alt ? L.roof2 : team);
                m.Box(V(0, h * 0.42f, d / 2), V(w * 0.3f, h * 0.84f, 0.014f), Pal.Gold); m.Box(V(0, h * 0.38f, d / 2 + 0.004f), V(w * 0.2f, h * 0.74f, 0.014f), Hex("#2a2422"));
                m.BoxB(V(w * 0.3f, h, -d * 0.2f), V(0.05f, 0.1f, 0.05f), L.stone); k.G.Disc(V(w * 0.3f, h + 0.102f, -d * 0.2f), 0.018f, 4, Hex("#ff9a2e"));
                break;
            }
            case "orcs":
                // a hide tent, its poles showing, a stripe of the clan's colour
                m.Frustum(V(0, 0, 0), 0.15f, 0.02f, 0.24f, 6, i % 2 == 0 ? Hex("#8a6a48") : Hex("#9a7a52"), 0.5f, null, 1, 0);
                m.Frustum(V(0, 0.07f, 0), 0.112f, 0.086f, 0.04f, 6, team, 0.5f, null, 1, 0);
                m.Tri(V(-0.045f, 0, 0.13f), V(0.045f, 0, 0.13f), V(0, 0.13f, 0.075f), Pal.Dark, V(0, 0.05f, -1));
                foreach (float sx in Sides) m.Rod(V(sx * 0.02f, 0.22f, 0), V(sx * 0.07f, 0.32f, 0), 0.008f, Pal.DWood, 3);
                break;
            case "darkelves":
            {
                // tall and narrow under a steep roof, one lit window
                float h = 0.2f + 0.04f * (i % 3);
                m.BoxB(V(0, 0, 0), V(0.14f, h, 0.13f), L.wall, 0.92f, 0.92f); m.Frustum(V(0, h, 0), 0.115f, 0, 0.24f, 4, alt ? L.roof2 : team, Mathf.Pi / 4);
                k.G.Box(V(0, h * 0.62f, 0.064f), V(0.03f, 0.06f, 0.012f), Hex("#c45aff")); m.Box(V(0, 0.04f, 0.066f), V(0.04f, 0.08f, 0.01f), Pal.Dark);
                break;
            }
            case "lizardfolk":
                // a thatched hut on stilts, a ladder to its door
                foreach (float sx in Sides) foreach (float sz in Sides) m.Rod(V(sx * 0.08f, 0, sz * 0.07f), V(sx * 0.08f, 0.12f, sz * 0.07f), 0.012f, Pal.DWood, 4);
                m.Box(V(0, 0.125f, 0), V(0.22f, 0.02f, 0.19f), Pal.LWood); m.Frustum(V(0, 0.135f, 0), 0.09f, 0.085f, 0.07f, 6, Hex("#b98a55"), 0, null, 1, 0);
                m.Blob(V(0, 0.2f, 0), V(0.13f, 0.12f, 0.13f), alt ? L.roof2 : Hex("#d9b860"), 7, 3, 0.06f, i, null, true); m.Frustum(V(0, 0.2f, 0), 0.132f, 0.125f, 0.025f, 7, team, 0, null, 1, 0);
                m.Rod(V(0.02f, 0, 0.17f), V(0.02f, 0.125f, 0.1f), 0.008f, Pal.Wood, 3); m.Rod(V(-0.03f, 0, 0.17f), V(-0.03f, 0.125f, 0.1f), 0.008f, Pal.Wood, 3);
                break;
            case "halflings":
                // a burrow: a round door in a green mound, a window, a chimney, a patch of garden
                m.Blob(V(0, 0, 0), V(0.17f, 0.13f, 0.15f), i % 2 == 0 ? Hex("#6fb24a") : Hex("#7fbf52"), 7, 3, 0.08f, i, Hex("#8fd060"), true);
                using (k.Rot(V(0, 0.055f, 0.142f), 90, 0, 0)) { m.Frustum(V(0, 0, 0), 0.058f, 0.058f, 0.012f, 9, Hex("#e9dcb8")); m.Frustum(V(0, 0.012f, 0), 0.046f, 0.046f, 0.008f, 9, alt ? Hex("#d9b43c") : team); m.Blob(V(0, 0.022f, 0), V(0.008f, 0.006f, 0.008f), Pal.Gold, 4, 2, 0, 1); }
                k.G.Blob(V(0.1f, 0.07f, 0.1f), V(0.018f, 0.018f, 0.012f), Hex("#ffe08a"), 5, 2, 0, 2);
                m.BoxB(V(-0.06f, 0.1f, -0.03f), V(0.03f, 0.08f, 0.03f), Hex("#b5552f"));
                for (int q = 0; q < 3; q++) m.Blob(V(-0.14f + q * 0.05f, 0.012f, 0.2f), V(0.02f, 0.02f, 0.02f), q == 1 ? Hex("#e87ab0") : Hex("#f0cf63"), 4, 2, 0, q);
                break;
            case "drakkull":
            {
                // a round hut of dark stone under a swept roof
                m.Frustum(V(0, 0, 0), 0.1f, 0.085f, 0.13f, 6, L.wall, 0, null, 1, 0); m.Frustum(V(0, 0.13f, 0), 0.13f, 0.03f, 0.14f, 6, alt ? L.roof2 : team, 0, null, 1, 0); m.Frustum(V(0, 0.27f, 0), 0.03f, 0, 0.12f, 4, L.roof2);
                m.Box(V(0, 0.05f, 0.09f), V(0.04f, 0.09f, 0.012f), Pal.Dark);
                break;
            }
            default:
            {
                Color roof = race == "free" ? (i % 2 == 0 ? Hex("#9a8f7a") : Hex("#b8ab90")) : alt ? (i % 2 == 0 ? L.roof2 : Hex("#b5552f")) : (i % 2 == 0 ? team : teamD);
                House(k, V(0, 0, 0), 0, 0.24f, 0.18f, 0.14f + 0.02f * (i % 3), i % 4 == 3 ? Hex("#e6d3ae") : L.wall, roof);
                break;
            }
        }
    }

    /// The seat of the place, at the back of the tile: it grows with the city, and the capital's is crowned in gold.
    static void Keep(Kit k, string race, Color team, int tier, bool capital, Look L, Vector3 kp)
    {
        var m = k.S; Color stone = L.stone; float T = tier;
        if (tier == 0)
        {
            // a hamlet: the headman's home and the banner
            using (k.At(kp + V(0, 0, 0.02f), 0, 1.5f)) Home(k, race, team, Pal.Dk(team, 0.85f), L, V(0, 0, 0), 0, 1, 0, new Rng(1, 1));
            Banner(k, kp + V(0.32f, 0, 0.1f), team, 0.7f, 0.28f, 0.18f);
            if (capital) { m.Frustum(kp + V(-0.32f, 0, 0.05f), 0.07f, 0.06f, 0.55f, 6, stone, 0, null, 1, 0); m.Frustum(kp + V(-0.32f, 0.55f, 0.05f), 0.095f, 0, 0.22f, 6, Pal.Gold); }
            return;
        }
        float top;   // where the capital's gold goes
        if (Grim(race)) { if (race == "humans") ArdeniKeep(k, team, tier, capital, ref kp, out top); else DrakkullKeep(k, team, tier, capital, ref kp, out top); }
        else switch (race)
        {
            case "elves":
            {
                // white spires round a great tree
                float h = 0.85f + 0.18f * T;
                m.Rod(kp + V(-0.3f, 0, -0.12f), kp + V(-0.26f, 0.5f, -0.12f), 0.09f, 0.06f, Hex("#8a6a48"), 6);
                m.Blob(kp + V(-0.28f, 0.72f, -0.12f), V(0.34f, 0.28f, 0.32f), Hex("#4f9a52"), 7, 4, 0.16f, 4, Hex("#6ab25e")); m.Blob(kp + V(-0.05f, 0.55f, -0.22f), V(0.22f, 0.18f, 0.2f), Hex("#5aa658"), 6, 3, 0.16f, 6);
                void Spire(Vector3 p, float r, float hh, bool flag)
                {
                    m.Frustum(p, r * 1.25f, r * 0.8f, hh, 7, stone, 0, null, 1, 0); m.Frustum(p + V(0, hh * 0.62f, 0), r * 1.35f, r * 1.25f, 0.03f, 7, Pal.Gold);
                    m.Frustum(p + V(0, hh, 0), r * 1.15f, r * 1.1f, 0.035f, 7, Pal.Gold); m.Frustum(p + V(0, hh + 0.035f, 0), r * 1.05f, 0, r * 4.2f, 7, team);
                    k.G.Box(p + V(0, hh * 0.8f, r * 0.82f), V(r * 0.4f, r * 1.2f, 0.012f), Hex("#bfffd0")); if (flag) Banner(k, p + V(0, hh + r * 4.2f, 0), team, 0.26f, 0.24f, 0.13f, Pal.Gold);
                }
                Spire(kp + V(0.06f, 0, 0), 0.11f, h, !capital);
                Spire(kp + V(0.3f, 0, 0.1f), 0.075f, h * 0.62f, false);
                if (tier >= 2) Spire(kp + V(-0.14f, 0, 0.16f), 0.07f, h * 0.5f, false);
                if (tier >= 3) Spire(kp + V(0.26f, 0, -0.2f), 0.08f, h * 0.76f, false);
                m.Rod(kp + V(0.1f, h * 0.45f, 0.02f), kp + V(0.28f, h * 0.42f, 0.1f), 0.014f, Pal.LWood, 4);
                kp += V(0.06f, 0, 0); top = h + 0.035f + 0.46f;
                break;
            }
            case "dwarves":
            {
                // the mountain, and the great gate cut into it
                float h = 0.95f + 0.16f * T;
                var bk = kp + V(0, 0, -0.16f);
                m.Frustum(bk, 0.56f, 0.34f, h * 0.5f, 7, Hex("#7d7b82"), 0.3f, null, 1, 0); m.Frustum(bk + V(0.03f, h * 0.5f, 0), 0.34f, 0.17f, h * 0.3f, 7, Hex("#8b8990"), 0.7f, null, 1, 0); m.Frustum(bk + V(0.05f, h * 0.8f, 0), 0.17f, 0, h * 0.2f, 6, Pal.Snow, 0.2f);
                m.Blob(bk + V(-0.42f, 0, 0.14f), V(0.2f, 0.26f, 0.2f), Hex("#74727a"), 6, 3, 0.2f, 3, null, true); m.Blob(bk + V(0.44f, 0, 0.1f), V(0.18f, 0.2f, 0.18f), Hex("#74727a"), 6, 3, 0.2f, 5, null, true);
                var gt = kp + V(0, 0, 0.26f); float gh = 0.34f + 0.05f * T;
                m.BoxB(gt, V(0.36f, gh, 0.12f), stone); m.Box(gt + V(0, gh * 0.45f, 0.062f), V(0.2f, gh * 0.9f, 0.012f), Hex("#241f1e")); k.G.Box(gt + V(0, gh * 0.25f, 0.064f), V(0.1f, gh * 0.4f, 0.012f), Hex("#ff9a2e"));
                m.BoxB(gt + V(0, gh, 0), V(0.42f, 0.05f, 0.16f), Pal.Gold); m.Frustum(gt + V(0, gh + 0.05f, 0), 0.12f, 0, 0.1f, 4, Pal.Gold, Mathf.Pi / 4);
                foreach (float sx in Sides) { m.BoxB(gt + V(sx * 0.2f, 0, 0.03f), V(0.09f, gh + 0.1f, 0.12f), stone, 0.85f, 0.85f); m.BoxB(gt + V(sx * 0.2f, gh + 0.1f, 0.03f), V(0.11f, 0.03f, 0.14f), Pal.Gold); m.Box(gt + V(sx * 0.2f, gh * 0.55f, 0.095f), V(0.05f, gh * 0.6f, 0.012f), team); Brazier(k, gt + V(sx * 0.2f, gh + 0.13f, 0.03f), 0.8f); }
                if (tier >= 2) { m.BoxB(kp + V(0.42f, 0, 0.12f), V(0.2f, 0.5f, 0.2f), stone, 0.9f, 0.9f); m.BoxB(kp + V(0.42f, 0.5f, 0.12f), V(0.24f, 0.05f, 0.24f), Pal.Dk(stone, 0.8f)); foreach (float sx in Sides) foreach (float sz in Sides) m.BoxB(kp + V(0.42f + sx * 0.09f, 0.55f, 0.12f + sz * 0.09f), V(0.05f, 0.05f, 0.05f), stone); Banner(k, kp + V(0.42f, 0.55f, 0.12f), team, 0.3f, 0.2f, 0.13f); }
                if (tier >= 3) { m.BoxB(kp + V(-0.42f, 0, 0.12f), V(0.18f, 0.4f, 0.18f), stone, 0.9f, 0.9f); m.BoxB(kp + V(-0.42f, 0.4f, 0.12f), V(0.22f, 0.05f, 0.22f), team); }
                if (!capital) Banner(k, bk + V(0.05f, h * 0.96f, 0), team, 0.3f, 0.26f, 0.15f);
                Smoke(k, bk + V(-0.16f, h * 0.62f, 0.05f), 1.4f);
                kp = bk + V(0.05f, 0, 0); top = h - 0.1f;
                break;
            }
            case "orcs":
            {
                // the chief's great tent under crossed tusks, a watch platform, the fire
                float h = 0.56f + 0.1f * T, r = 0.34f + 0.03f * T;
                m.Frustum(kp, r, 0.04f, h, 7, Hex("#7a5a3c"), 0.3f, null, 1, 0); m.Frustum(kp + V(0, h * 0.28f, 0), r * 0.74f, r * 0.6f, h * 0.12f, 7, team, 0.3f, null, 1, 0);
                m.Tri(kp + V(-0.1f, 0, r * 0.93f), kp + V(0.1f, 0, r * 0.93f), kp + V(0, 0.3f, r * 0.55f), Pal.Dark, kp + V(0, 0.1f, -1));
                foreach (float sx in Sides) { m.Rod(kp + V(sx * 0.2f, 0, r * 0.95f), kp + V(sx * 0.12f, 0.36f, r * 0.9f), 0.04f, 0.03f, Pal.Ivory, 5); m.Rod(kp + V(sx * 0.12f, 0.36f, r * 0.9f), kp + V(-sx * 0.06f, 0.62f, r * 0.8f), 0.03f, 0, Pal.Ivory, 5); m.Rod(kp + V(sx * 0.04f, h - 0.04f, 0), kp + V(sx * 0.16f, h + 0.18f, 0), 0.012f, Pal.DWood, 3); }
                m.Blob(kp + V(0, 0.36f, r * 0.74f), V(0.05f, 0.055f, 0.05f), Pal.Ivory, 5, 3, 0, 2);
                if (!capital) Banner(k, kp + V(0, h, 0), team, 0.34f, 0.26f, 0.16f);
                if (tier >= 2)
                {
                    var tp = kp + V(0.46f, 0, 0.14f);
                    foreach (float sx in Sides) foreach (float sz in Sides) m.Rod(tp + V(sx * 0.09f, 0, sz * 0.09f), tp + V(sx * 0.06f, 0.56f, sz * 0.06f), 0.014f, Pal.DWood, 4);
                    m.Box(tp + V(0, 0.56f, 0), V(0.2f, 0.02f, 0.2f), Pal.Wood); m.Frustum(tp + V(0, 0.7f, 0), 0.17f, 0, 0.14f, 4, team, Mathf.Pi / 4); foreach (float sx in Sides) foreach (float sz in Sides) m.Rod(tp + V(sx * 0.09f, 0.57f, sz * 0.09f), tp + V(sx * 0.09f, 0.7f, sz * 0.09f), 0.008f, Pal.DWood, 3);
                }
                if (tier >= 3) { var tp = kp + V(-0.44f, 0, 0.16f); m.Rod(tp, tp + V(0, 0.6f, 0), 0.03f, Pal.DWood, 5); for (int q = 0; q < 3; q++) m.Blob(tp + V(0, 0.2f + 0.16f * q, 0.03f), V(0.05f, 0.055f, 0.05f), Pal.Ivory, 5, 3, 0, q); m.Flag(tp + V(0, 0.6f, 0), V(0.22f, 0, 0.02f), 0.14f, team, true); }
                m.Disc(kp + V(0.12f, 0.016f, 0.56f), 0.07f, 6, Pal.Dark); k.G.Frustum(kp + V(0.12f, 0.02f, 0.56f), 0.05f, 0, 0.16f, 5, Hex("#ff9a2e")); Smoke(k, kp + V(0.12f, 0.16f, 0.56f));
                top = h + 0.02f;
                break;
            }
            case "darkelves":
            {
                // black needles, lit from within, joined by a bridge
                float h = 1.0f + 0.2f * T;
                void Needle(Vector3 p, float r, float hh, bool flag)
                {
                    m.Frustum(p, r * 1.3f, r * 0.8f, hh, 6, stone, 0.2f, null, 1, 0); m.Frustum(p + V(0, hh, 0), r * 1.5f, r * 1.2f, r * 0.7f, 6, Hex("#cfc8e0"), 0.2f, null, 1, 2);
                    for (int q = 0; q < 6; q++) { float a = 0.2f + q * Mathf.Tau / 6; m.Frustum(p + V(Mathf.Cos(a) * r * 1.3f, hh + r * 0.6f, Mathf.Sin(a) * r * 1.3f), r * 0.3f, 0, r * 1.5f, 4, stone); }
                    m.Frustum(p + V(0, hh + r * 0.7f, 0), r * 1.05f, 0, r * 4.4f, 6, team, 0.2f);
                    foreach (float f in new[] { 0.45f, 0.72f }) k.G.Box(p + V(0, hh * f, r * 0.98f), V(r * 0.3f, hh * 0.12f, 0.02f), Hex("#c45aff"));
                    if (flag) Banner(k, p + V(0, hh + r * 5.1f, 0), team, 0.24f, 0.22f, 0.13f, Hex("#cfc8e0"));
                }
                Needle(kp, 0.12f, h, !capital);
                Needle(kp + V(0.3f, 0, 0.12f), 0.08f, h * 0.62f, false);
                m.Box(kp + V(0.16f, h * 0.44f, 0.06f), V(0.3f, 0.03f, 0.05f), Hex("#cfc8e0"));
                if (tier >= 2) Needle(kp + V(-0.28f, 0, 0.1f), 0.085f, h * 0.74f, false);
                if (tier >= 3) { Needle(kp + V(0.14f, 0, -0.28f), 0.09f, h * 0.84f, false); m.Box(kp + V(-0.14f, h * 0.5f, 0.05f), V(0.28f, 0.03f, 0.05f), Hex("#cfc8e0")); }
                top = h + 0.12f * 5.1f;
                break;
            }
            case "lizardfolk":
            {
                // a stepped pyramid with a temple on its top, stairs up the front
                int steps = 3 + (tier >= 2 ? 1 : 0); float w = 0.62f + 0.06f * T, sh = 0.15f + 0.02f * T; float y = 0;
                for (int q = 0; q < steps; q++) { float ww = w * (1 - 0.2f * q); m.BoxB(kp + V(0, y, 0), V(ww, sh, ww * 0.9f), q % 2 == 0 ? stone : Pal.Dk(stone, 0.92f), 0.93f, 0.93f, Pal.Lt(stone, 0.15f)); m.Box(kp + V(0, y + sh * 0.5f, ww * 0.45f + 0.02f), V(0.12f, sh * 1.02f, 0.08f), Pal.Lt(stone, 0.3f)); y += sh; }
                float tw2 = w * (1 - 0.2f * steps) + 0.04f;
                m.BoxB(kp + V(0, y, 0), V(tw2, 0.14f, tw2 * 0.8f), Pal.Lt(stone, 0.1f)); m.Box(kp + V(0, y + 0.06f, tw2 * 0.4f), V(tw2 * 0.4f, 0.12f, 0.014f), Pal.Dark);
                m.BoxB(kp + V(0, y + 0.14f, 0), V(tw2 * 1.2f, 0.05f, tw2 * 1.0f), team, 0.8f, 0.8f); m.BoxB(kp + V(0, y + 0.19f, 0), V(tw2 * 0.8f, 0.04f, tw2 * 0.66f), Pal.Gold, 0.7f, 0.7f);
                foreach (float sx in Sides) { Brazier(k, kp + V(sx * w * 0.42f, sh, w * 0.38f), 1.1f); m.Blob(kp + V(sx * 0.1f, 0.05f, w * 0.5f), V(0.045f, 0.06f, 0.06f), Hex("#6a9a5a"), 5, 3, 0.1f, 4); }
                if (!capital) Banner(k, kp + V(0, y + 0.23f, 0), team, 0.3f, 0.24f, 0.14f);
                if (tier >= 3) foreach (float sx in Sides) { m.Frustum(kp + V(sx * 0.5f, 0, 0.3f), 0.05f, 0.04f, 0.5f, 5, stone, 0, null, 1, 0); m.Blob(kp + V(sx * 0.5f, 0.5f, 0.3f), V(0.07f, 0.08f, 0.09f), Pal.Gold, 5, 3, 0.1f, 2); }
                top = y + 0.23f;
                break;
            }
            case "halflings":
            {
                // the great hill: a round door, lit windows, a windmill on top and the party tree beside
                float r = 0.42f + 0.04f * T, h = 0.3f + 0.05f * T;
                m.Blob(kp, V(r, h, r * 0.8f), Hex("#6fb24a"), 9, 4, 0.06f, 3, Hex("#8fd060"), true);
                using (k.Rot(kp + V(0, 0.12f, r * 0.76f), 80, 0, 0)) { m.Frustum(V(0, 0, 0), 0.13f, 0.13f, 0.02f, 10, Hex("#e9dcb8")); m.Frustum(V(0, 0.02f, 0), 0.105f, 0.105f, 0.012f, 10, team); m.Blob(V(0, 0.035f, 0), V(0.016f, 0.012f, 0.016f), Pal.Gold, 4, 2, 0, 1); }
                foreach (float sx in Sides) { k.G.Blob(kp + V(sx * r * 0.52f, 0.15f, r * 0.62f), V(0.035f, 0.035f, 0.02f), Hex("#ffe08a"), 6, 2, 0, 2); m.BoxB(kp + V(sx * r * 0.4f, h * 0.8f, -0.05f), V(0.045f, 0.14f, 0.045f), Hex("#b5552f")); }
                Smoke(k, kp + V(r * 0.4f, h * 0.8f + 0.14f, -0.05f));
                var ml = kp + V(-0.05f, h * 0.92f, -0.04f); float mh = 0.3f + 0.05f * T;
                m.Frustum(ml, 0.09f, 0.06f, mh, 6, L.wall, 0, null, 1, 0); m.Frustum(ml + V(0, mh, 0), 0.085f, 0, 0.1f, 6, team);
                for (int q = 0; q < 4; q++) { float a = 0.5f + q * Mathf.Pi / 2; var tipv = V(Mathf.Cos(a) * 0.22f, Mathf.Sin(a) * 0.22f, 0); var hub = ml + V(0, mh * 0.82f, 0.08f); m.Rod(hub, hub + tipv, 0.008f, Pal.DWood, 3); m.Cloth(hub + tipv * 0.25f, hub + tipv, hub + tipv + V(-tipv.Y, tipv.X, 0) * 0.26f, Pal.Cream, 0.08f, 0.2f, 0.25f); }
                Tree(k, kp + V(0.46f, 0, 0.12f), 1.5f + 0.2f * T, Hex("#5fa84a"), 3);
                if (tier >= 2) for (int q = 0; q < 5; q++) k.G.Blob(kp + V(0.46f + Mathf.Cos(q * 1.3f) * 0.2f, 0.52f + 0.06f * (q % 2), 0.12f + Mathf.Sin(q * 1.3f) * 0.2f), V(0.016f, 0.02f, 0.016f), q % 2 == 0 ? Hex("#ffd45a") : Hex("#ff8a5a"), 4, 2, 0, q);
                if (!capital) Banner(k, ml + V(0, mh + 0.1f, 0), team, 0.24f, 0.22f, 0.13f);
                kp = ml; top = mh + 0.1f;
                break;
            }
            case "drakkull":
            {
                // a crag with the roost on its top, a drake at rest there, a tower against the rock
                float h = 0.95f + 0.2f * T;
                m.Frustum(kp, 0.36f, 0.24f, h * 0.45f, 6, Hex("#6a6470"), 0.4f, null, 1, 0); m.Frustum(kp + V(0.03f, h * 0.45f, -0.02f), 0.25f, 0.17f, h * 0.35f, 6, Hex("#7a7480"), 0.9f, null, 1, 0); m.Frustum(kp + V(0.05f, h * 0.8f, -0.03f), 0.2f, 0.24f, h * 0.2f, 6, Hex("#6a6470"), 0.2f);
                foreach (var (x, z, s2) in new[] { (-0.34f, 0.1f, 0.5f), (0.36f, -0.1f, 0.62f), (0.1f, -0.36f, 0.42f) }) m.Frustum(kp + V(x, 0, z), 0.14f, 0, h * s2, 5, Hex("#5c5662"), x);
                var rp = kp + V(0.05f, h, -0.03f);
                for (int q = 0; q < 7; q++) { float a = q * Mathf.Tau / 7; m.Rod(rp + V(Mathf.Cos(a) * 0.2f, 0, Mathf.Sin(a) * 0.2f), rp + V(Mathf.Cos(a) * 0.26f, 0.13f, Mathf.Sin(a) * 0.26f), 0.02f, 0, Hex("#e8dcc0"), 4); }
                if (tier >= 2)
                {
                    // the drake: folded wings in the owner's colour
                    m.Blob(rp + V(0, 0.1f, 0), V(0.09f, 0.08f, 0.14f), Hex("#8c3a34"), 6, 3, 0.05f, 2); m.Rod(rp + V(0, 0.13f, 0.1f), rp + V(0, 0.28f, 0.2f), 0.045f, 0.035f, Hex("#8c3a34"), 5); m.Rod(rp + V(0, 0.28f, 0.2f), rp + V(0, 0.25f, 0.33f), 0.04f, 0.02f, Hex("#8c3a34"), 4);
                    foreach (float sx in Sides) { m.Tri2(rp + V(sx * 0.06f, 0.16f, 0.06f), rp + V(sx * 0.3f, 0.34f, -0.1f), rp + V(sx * 0.14f, 0.06f, -0.22f), team); m.Rod(rp + V(sx * 0.03f, 0.3f, 0.19f), rp + V(sx * 0.06f, 0.38f, 0.1f), 0.012f, 0, Hex("#e8dcc0"), 3); }
                    m.Rod(rp + V(0, 0.1f, -0.12f), rp + V(0.1f, 0.02f, -0.3f), 0.035f, 0.01f, Hex("#8c3a34"), 4);
                }
                var tp = kp + V(-0.26f, 0, 0.2f); float th = h * 0.62f;
                m.Frustum(tp, 0.1f, 0.085f, th, 6, Hex("#e3ddd0"), 0, null, 1, 0); m.Frustum(tp + V(0, th, 0), 0.13f, 0, 0.26f, 6, L.roof2); k.G.Box(tp + V(0, th * 0.7f, 0.09f), V(0.03f, 0.08f, 0.012f), Hex("#ff9a2e"));
                if (tier >= 3) { var t2 = kp + V(0.3f, 0, 0.2f); m.Frustum(t2, 0.085f, 0.07f, th * 0.8f, 6, Hex("#e3ddd0"), 0, null, 1, 0); m.Frustum(t2 + V(0, th * 0.8f, 0), 0.11f, 0, 0.22f, 6, L.roof2); }
                Banner(k, tp + V(0, th + 0.26f, 0), team, 0.26f, 0.24f, 0.14f);
                kp = rp + V(0, -h, 0) + V(0.3f, 0, -0.1f); top = h * 0.9f;
                if (capital) { m.Frustum(rp + V(0.26f, -h * 0.2f, -0.12f), 0.05f, 0.04f, h * 0.3f + 0.1f, 5, Hex("#e3ddd0"), 0, null, 1, 0); kp = rp + V(0.26f, -h, -0.12f); top = h * 1.1f + 0.1f; }
                break;
            }
            default:
            {
                float kw = 0.36f + 0.05f * T, kh = 0.46f + 0.14f * T, kd = 0.3f + 0.04f * T;
                m.BoxB(kp, V(kw, kh, kd), stone, 0.92f, 0.92f); m.BoxB(kp + V(0, kh, 0), V(kw + 0.02f, 0.05f, kd + 0.02f), Pal.StoneD);
                foreach (float sx in new[] { -1f, 0, 1f }) foreach (float sz in Sides) m.BoxB(kp + V(sx * kw * 0.42f, kh + 0.05f, sz * kd * 0.44f), V(0.07f, 0.06f, 0.06f), stone);
                m.Box(kp + V(0, kh * 0.6f, kd / 2 + 0.002f), V(0.1f, kh * 0.5f, 0.02f), team); m.Box(kp + V(0, 0.1f, kd / 2 + 0.003f), V(0.09f, 0.2f, 0.02f), Pal.DWood);
                Tower(k, kp + V(0, kh, 0), 0.115f + 0.012f * T, 0.3f + 0.12f * T, team, stone, !capital, team);
                if (tier >= 2) { Tower(k, kp + V(kw / 2, 0, kd / 2), 0.085f, kh + 0.12f, team, stone); Tower(k, kp + V(-kw / 2, 0, kd / 2), 0.085f, kh + 0.12f, team, stone); }
                if (tier >= 3) { Tower(k, kp + V(kw / 2, 0, -kd / 2), 0.09f, kh + 0.26f, team, stone); Tower(k, kp + V(-kw / 2, 0, -kd / 2), 0.09f, kh + 0.26f, team, stone); }
                top = kh + 0.3f + 0.12f * T + 0.2f;
                break;
            }
        }
        if (capital)
        {
            // the capital: a gilded spire over everything, and the realm's great banner
            m.Frustum(kp + V(0, top, 0), 0.06f, 0.045f, 0.3f, 6, race == "darkelves" || race == "drakkull" ? Hex("#cfc8e0") : stone, 0, null, 1, 0);
            m.Frustum(kp + V(0, top + 0.3f, 0), 0.09f, 0, 0.26f, 6, Pal.Gold);
            k.G.Blob(kp + V(0, top + 0.6f, 0), V(0.04f, 0.04f, 0.04f), Hex("#ffe08a"), 5, 3, 0, 1);
            Banner(k, kp + V(0, top + 0.14f, 0), team, 0.36f, 0.38f, 0.24f);
        }
    }

    static void Walls(Kit k, string race, Color team, int tier, Look L)
    {
        var m = k.S; float rr = 0.86f, wh = 0.2f + 0.03f * tier; var vs = new Vector3[6]; Color stone = L.stone, dk = Pal.Dk(L.stone, 0.82f);
        for (int i = 0; i < 6; i++) { float a = Mathf.Pi / 6 + Mathf.Pi / 3 * i; vs[i] = V(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr); }
        for (int i = 0; i < 6; i++)
        {
            Vector3 a = vs[i], b = vs[(i + 1) % 6]; var d = b - a; float len = d.Length(); float yaw = Mathf.RadToDeg(Mathf.Atan2(-d.Z, d.X));
            bool gate = i == 0;   // the south side
            using (k.At((a + b) / 2, yaw))
            {
                if (Grim(race)) { if (race == "humans") ArdeniWallRun(k, team, len, wh, gate); else DrakkullWallRun(k, team, len, wh, gate); }
                else switch (race)
                {
                    case "orcs":
                        // a palisade of sharpened trunks
                        for (int q = 0; q < 11; q++) { if (gate && q >= 4 && q <= 6) continue; float x = -len / 2 + len * (q + 0.5f) / 11; m.Frustum(V(x, 0, 0), 0.042f, 0.036f, wh * (0.95f + 0.25f * (q % 2)), 4, q % 2 == 0 ? Hex("#7a5a3c") : Hex("#6a4a30"), 0.7f, null, 1, 0); m.Frustum(V(x, wh * (0.95f + 0.25f * (q % 2)), 0), 0.036f, 0, 0.07f, 4, Hex("#b98a55"), 0.7f); }
                        m.Box(V(0, wh * 0.6f, 0.03f), V(len, 0.025f, 0.02f), Pal.DWood);
                        if (gate) foreach (float sx in Sides) { m.Rod(V(sx * 0.16f, 0, 0), V(sx * 0.08f, wh * 2.0f, 0), 0.03f, 0.01f, Pal.Ivory, 5); }
                        break;
                    case "halflings":
                        // a hedgerow, flowers in it
                        if (!gate) { m.Blob(V(0, 0, 0), V(len * 0.52f, wh * 0.8f, 0.07f), Hex("#4f9443"), 8, 3, 0.1f, i, Hex("#62a84e"), true); for (int q = 0; q < 4; q++) m.Blob(V(-len * 0.4f + q * len * 0.27f, wh * 0.66f, 0.04f), V(0.018f, 0.018f, 0.018f), q % 2 == 0 ? Hex("#f4f0f7") : Hex("#e87ab0"), 4, 2, 0, q); }
                        else { foreach (float sx in Sides) { m.Blob(V(sx * len * 0.34f, 0, 0), V(len * 0.2f, wh * 0.8f, 0.07f), Hex("#4f9443"), 6, 3, 0.1f, i, Hex("#62a84e"), true); m.Rod(V(sx * 0.14f, 0, 0), V(sx * 0.14f, wh * 1.5f, 0), 0.018f, Pal.Wood, 4); } m.Rod(V(-0.14f, wh * 1.5f, 0), V(0.14f, wh * 1.5f, 0), 0.016f, Pal.Wood, 4); m.Box(V(0, wh * 1.25f, 0), V(0.14f, 0.07f, 0.012f), team); }
                        break;
                    default:
                    {
                        float th = race == "dwarves" ? 0.13f : 0.09f;
                        m.BoxB(V(0, 0, 0), V(len, wh, th), race == "elves" ? L.wall : stone, 1, 0.85f);
                        m.BoxB(V(0, wh, 0), V(len, 0.03f, th * 1.25f), race == "elves" ? Pal.Gold : dk);
                        if (race == "elves") m.Blob(V(0, wh + 0.03f, 0), V(len * 0.46f, 0.05f, th * 0.6f), Hex("#5aa658"), 8, 2, 0.15f, i, null, true);
                        else if (race == "darkelves" || race == "drakkull") { for (int q = 0; q < 7; q++) m.Frustum(V(-len / 2 + len * (q + 0.5f) / 7, wh + 0.03f, -th * 0.3f), 0.025f, 0, 0.1f, 4, race == "drakkull" ? Hex("#e8dcc0") : Hex("#cfc8e0")); }
                        else { int n = 5; for (int q = 0; q < n; q++) m.BoxB(V(-len / 2 + len * (q + 0.5f) / n, wh + 0.03f, -th * 0.45f), V(len / n * 0.5f, 0.055f, th * 0.35f), stone); }
                        if (gate)
                        {
                            m.BoxB(V(0, 0, 0), V(0.3f, wh * 1.6f, th * 2.0f), stone); m.BoxB(V(0, wh * 1.6f, 0), V(0.34f, 0.04f, th * 2.3f), race == "dwarves" || race == "elves" || race == "lizardfolk" ? Pal.Gold : dk);
                            if (race is "humans" or "free" or "dwarves" or "lizardfolk") for (int q = 0; q < 3; q++) m.BoxB(V(-0.12f + 0.12f * q, wh * 1.6f + 0.04f, th), V(0.06f, 0.05f, 0.05f), stone);
                            m.Box(V(0, wh * 0.45f, th * 1.02f), V(0.16f, wh * 0.9f, 0.02f), race == "darkelves" ? Pal.Dark : Pal.DWood);
                            m.Box(V(0, wh * 1.25f, th * 1.03f), V(0.12f, wh * 0.4f, 0.015f), team);
                        }
                        break;
                    }
                }
            }
            // the corners
            if (Grim(race)) { if (race == "humans") ArdeniTurret(k, a, 0.08f, wh * 1.6f, team, GrimTex.TerracottaTeam, false, team); else DrakkullWallCorner(k, a, wh, team, i); }
            else switch (race)
            {
                case "orcs": m.Rod(a, a + V(0, wh * 1.9f, 0), 0.035f, 0.02f, Pal.DWood, 5); m.Blob(a + V(0, wh * 1.95f, 0), V(0.045f, 0.05f, 0.045f), Pal.Ivory, 5, 3, 0, i); m.Pennant(a + V(0, wh * 1.7f, 0), a + V(0, wh * 1.3f, 0), a + V(0.14f, wh * 1.45f, 0.02f), team); break;
                case "halflings": m.Rod(a, a + V(0, wh * 1.5f, 0), 0.014f, Pal.DWood, 4); k.G.Blob(a + V(0, wh * 1.55f, 0), V(0.024f, 0.03f, 0.024f), Hex("#ffe08a"), 5, 3, 0, i); break;
                case "elves": m.Frustum(a, 0.05f, 0.03f, wh * 2.0f, 6, L.wall, 0, null, 1, 0); m.Frustum(a + V(0, wh * 2.0f, 0), 0.055f, 0, 0.2f, 6, team); k.G.Blob(a + V(0, wh * 1.6f, 0.04f), V(0.014f, 0.02f, 0.014f), Hex("#bfffd0"), 4, 2, 0, i); break;
                case "dwarves": m.BoxB(a, V(0.18f, wh * 1.5f, 0.18f), stone, 0.9f, 0.9f); m.BoxB(a + V(0, wh * 1.5f, 0), V(0.2f, 0.04f, 0.2f), team); m.Frustum(a + V(0, wh * 1.5f + 0.04f, 0), 0.1f, 0, 0.08f, 4, Pal.Gold, Mathf.Pi / 4); break;
                case "darkelves": m.Frustum(a, 0.075f, 0.045f, wh * 2.2f, 6, stone, 0, null, 1, 0); m.Frustum(a + V(0, wh * 2.2f, 0), 0.07f, 0, 0.26f, 6, team); k.G.Box(a + V(0, wh * 1.5f, 0), V(0.1f, 0.05f, 0.1f), Hex("#c45aff")); break;
                case "lizardfolk": m.BoxB(a, V(0.17f, wh * 1.2f, 0.17f), stone, 0.8f, 0.8f); m.BoxB(a + V(0, wh * 1.2f, 0), V(0.12f, wh * 0.5f, 0.12f), Pal.Lt(stone, 0.15f), 0.8f, 0.8f); m.BoxB(a + V(0, wh * 1.7f, 0), V(0.1f, 0.03f, 0.1f), team); break;
                case "drakkull": m.Frustum(a, 0.1f, 0.06f, wh * 1.4f, 5, stone, i, null, 1, 0); m.Rod(a + V(0, wh * 1.3f, 0), a + V(a.X * 0.12f, wh * 2.5f, a.Z * 0.12f), 0.04f, 0, Hex("#e8dcc0"), 4); m.Frustum(a + V(0, wh * 1.2f, 0), 0.09f, 0.09f, 0.03f, 5, team, i, null, 1, 0); break;
                default: Tower(k, a, 0.095f, wh * 1.55f, team, stone); break;
            }
        }
    }

    // ---------- the buildings of the centre ----------
    static void Granary(Kit k, string race, Color team, Vector3 p, Look L)
    {
        var m = k.S;
        if (race == "lizardfolk")
        {
            // the spawning pool: warm water in a stone ring, eggs at its edge
            m.Frustum(p, 0.17f, 0.15f, 0.05f, 8, L.stone, 0, null, 1, 0); k.G.Disc(p + V(0, 0.045f, 0), 0.14f, 8, Hex("#6fe0c4"));
            for (int q = 0; q < 5; q++) m.Blob(p + V(Mathf.Cos(q * 1.3f) * 0.1f, 0.06f, Mathf.Sin(q * 1.3f) * 0.1f), V(0.025f, 0.034f, 0.025f), q % 2 == 0 ? Pal.Cream : Hex("#d8e8c8"), 5, 3, 0, q);
            m.BoxB(p + V(0, 0, -0.17f), V(0.1f, 0.16f, 0.05f), L.stone, 0.8f, 0.8f); m.BoxB(p + V(0, 0.16f, -0.17f), V(0.07f, 0.03f, 0.05f), team);
            return;
        }
        // a round store on staddle stones, thatched, sacks at its door
        foreach (float sx in Sides) foreach (float sz in Sides) m.BoxB(p + V(sx * 0.07f, 0, sz * 0.07f), V(0.035f, 0.04f, 0.035f), Pal.StoneD);
        m.Frustum(p + V(0, 0.04f, 0), 0.115f, 0.125f, 0.19f, 8, Hex("#d9c28a"), 0, null, 1, 2); m.Frustum(p + V(0, 0.23f, 0), 0.155f, 0.02f, 0.17f, 8, Hex("#d9ae45")); m.Frustum(p + V(0, 0.12f, 0), 0.127f, 0.127f, 0.025f, 8, team, 0, null, 1, 0);
        m.Blob(p + V(0.13f, 0.03f, 0.1f), V(0.04f, 0.045f, 0.035f), Pal.Cream, 5, 3, 0.1f, 1); m.Blob(p + V(0.08f, 0.03f, 0.15f), V(0.04f, 0.04f, 0.035f), Hex("#e3d3a8"), 5, 3, 0.1f, 2);
        m.Blob(p + V(-0.14f, 0.03f, 0.1f), V(0.06f, 0.05f, 0.05f), Hex("#f0cf63"), 5, 2, 0.15f, 3, null, true);
    }
    static void Monument(Kit k, Color team, Vector3 p, Look L)
    {
        var m = k.S;
        m.BoxB(p, V(0.2f, 0.03f, 0.2f), Pal.StoneD); m.BoxB(p + V(0, 0.03f, 0), V(0.14f, 0.04f, 0.14f), Pal.Stone);
        m.Frustum(p + V(0, 0.07f, 0), 0.05f, 0.032f, 0.4f, 4, Hex("#e8e2d2"), Mathf.Pi / 4, null, 1, 0); m.Frustum(p + V(0, 0.47f, 0), 0.034f, 0, 0.07f, 4, Pal.Gold, Mathf.Pi / 4);
        m.Box(p + V(0, 0.16f, 0.04f), V(0.05f, 0.07f, 0.012f), team);
    }
    static void Tavern(Kit k, string race, Color team, Vector3 p, Look L)
    {
        var m = k.S;
        using var _ = k.At(p, 20);
        if (race == "halflings")
        {
            // the Burrow: a broad mound with two doors and a bench of barrels
            m.Blob(V(0, 0, 0), V(0.22f, 0.15f, 0.17f), Hex("#7fbf52"), 8, 3, 0.06f, 5, Hex("#9ad868"), true);
            foreach (float sx in Sides) using (k.Rot(V(sx * 0.08f, 0.055f, 0.155f), 88, 0, 0)) { m.Frustum(V(0, 0, 0), 0.055f, 0.055f, 0.012f, 9, Hex("#e9dcb8")); m.Frustum(V(0, 0.012f, 0), 0.042f, 0.042f, 0.008f, 9, sx > 0 ? team : Hex("#d9b43c")); }
        }
        else { m.BoxB(V(0, 0, 0), V(0.28f, 0.13f, 0.2f), Hex("#e6d3ae")); m.BoxB(V(0, 0.13f, 0), V(0.3f, 0.1f, 0.22f), Hex("#7a5236"), 1, 1); m.Gable(V(0, 0.23f, 0), 0.34f, 0.27f, 0.13f, team, Hex("#7a5236")); m.Box(V(0, 0.055f, 0.1f), V(0.06f, 0.11f, 0.012f), Pal.DWood); k.G.Box(V(0.09f, 0.08f, 0.1f), V(0.045f, 0.045f, 0.012f), Hex("#ffd45a")); k.G.Box(V(-0.09f, 0.08f, 0.1f), V(0.045f, 0.045f, 0.012f), Hex("#ffd45a")); m.BoxB(V(0.1f, 0.3f, -0.03f), V(0.045f, 0.1f, 0.045f), Pal.StoneD); Smoke(k, V(0.1f, 0.4f, -0.03f), 0.8f); }
        // the sign: a tankard on a bracket; barrels by the door
        m.Rod(V(-0.17f, 0, 0.12f), V(-0.17f, 0.3f, 0.12f), 0.012f, Pal.DWood, 4); m.Rod(V(-0.17f, 0.29f, 0.12f), V(-0.09f, 0.29f, 0.12f), 0.008f, Pal.DWood, 3); m.Box(V(-0.11f, 0.23f, 0.12f), V(0.07f, 0.08f, 0.012f), Pal.Gold);
        foreach (var (x, z) in new[] { (0.17f, 0.14f), (0.22f, 0.08f) }) { m.Frustum(V(x, 0, z), 0.035f, 0.035f, 0.075f, 7, Pal.Wood, 0, Pal.LWood); m.Frustum(V(x, 0.03f, z), 0.037f, 0.037f, 0.012f, 7, Pal.DSteel, 0, null, 1, 0); }
    }
    static void Watermill(Kit k, Color team, Vector3 p, Look L)
    {
        var m = k.S;
        using var _ = k.At(p, 80);
        m.BoxB(V(0, 0, 0), V(0.22f, 0.16f, 0.17f), Hex("#e6d3ae")); m.Gable(V(0, 0.16f, 0), 0.26f, 0.22f, 0.12f, team, Hex("#e6d3ae"));
        // the wheel, and its race
        using (k.Rot(V(0, 0.12f, 0.13f), 90, 0, 0))
        {
            m.Frustum(V(0, -0.02f, 0), 0.13f, 0.13f, 0.04f, 10, Pal.DWood, 0, Pal.Wood, 1, 2); m.Frustum(V(0, -0.025f, 0), 0.03f, 0.03f, 0.05f, 6, Pal.DSteel, 0, null, 1, 2);
            for (int q = 0; q < 8; q++) { float a = q * Mathf.Tau / 8; m.Box(V(Mathf.Cos(a) * 0.13f, 0, Mathf.Sin(a) * 0.13f), V(0.035f, 0.05f, 0.012f), Pal.LWood); }
        }
        k.G.Box(V(0, 0.014f, 0.2f), V(0.5f, 0.012f, 0.07f), Hex("#6fc4ea")); m.Box(V(0, 0.012f, 0.2f), V(0.52f, 0.012f, 0.11f), Pal.StoneD);
    }
    static void DeepMine(Kit k, Color team, Vector3 p)
    {
        var m = k.S;
        using var _ = k.At(p, -25);
        // a pit-head: a spoil heap, a timbered mouth, a headframe with its wheel, a cart of ore
        m.Blob(V(0, 0, -0.06f), V(0.2f, 0.16f, 0.15f), Hex("#6e6a70"), 7, 3, 0.2f, 4, Hex("#85818a"), true);
        m.Box(V(0, 0.06f, 0.07f), V(0.1f, 0.12f, 0.06f), Hex("#1d1a1f")); foreach (float sx in Sides) m.Rod(V(sx * 0.06f, 0, 0.1f), V(sx * 0.055f, 0.14f, 0.1f), 0.014f, Pal.Wood, 4); m.Box(V(0, 0.14f, 0.1f), V(0.16f, 0.025f, 0.03f), Pal.Wood);
        foreach (float sx in Sides) m.Rod(V(sx * 0.09f, 0.1f, -0.04f), V(0, 0.42f, -0.04f), 0.012f, Pal.DWood, 4);
        using (k.Rot(V(0, 0.42f, -0.04f), 0, 0, 90)) m.Frustum(V(0, -0.012f, 0), 0.05f, 0.05f, 0.024f, 8, Pal.DSteel, 0, null, 1, 2);
        m.Rod(V(0, 0.42f, -0.04f), V(0, 0.16f, 0.02f), 0.004f, Pal.Ivory, 3);
        m.BoxB(V(0.14f, 0.02f, 0.16f), V(0.08f, 0.05f, 0.11f), Pal.Wood, 1.2f, 1.1f); m.Blob(V(0.14f, 0.08f, 0.16f), V(0.04f, 0.03f, 0.05f), Pal.Gold, 5, 2, 0.3f, 2, null, true);
        k.G.Blob(V(-0.08f, 0.13f, 0.11f), V(0.014f, 0.018f, 0.014f), Hex("#ffd36b"), 4, 2, 0, 1); m.Pennant(V(0, 0.5f, -0.04f), V(0, 0.44f, -0.04f), V(0.1f, 0.47f, -0.03f), team);
    }
    static void Aqueduct(Kit k, Look L)
    {
        // arches carrying water in from the hills behind
        var m = k.S; Vector3 a = V(-1.02f, 0, -0.42f), b = V(-0.3f, 0, -0.66f); int n = 5; var st = Hex("#d6d0c2");
        var d = (b - a) / n; float h = 0.34f;
        for (int q = 0; q <= n; q++) m.BoxB(a + d * q, V(0.05f, h, 0.06f), st);
        float yaw = Mathf.RadToDeg(Mathf.Atan2(-d.Z, d.X));
        using (k.At((a + b) / 2 + V(0, h, 0), yaw)) { m.BoxB(V(0, 0, 0), V((b - a).Length() + 0.06f, 0.05f, 0.08f), st); k.G.Box(V(0, 0.052f, 0), V((b - a).Length() + 0.04f, 0.008f, 0.04f), Hex("#6fc4ea")); for (int q = 0; q < n; q++) m.Box(V(-(b - a).Length() / 2 + d.Length() * (q + 0.5f), -0.04f, 0), V(d.Length() * 0.5f, 0.08f, 0.06f), Pal.Dk(st, 0.9f), 0.4f, 1); }
        m.Frustum(b + V(0.06f, 0, 0.04f), 0.07f, 0.07f, 0.06f, 7, st); k.G.Disc(b + V(0.06f, 0.062f, 0.04f), 0.055f, 7, Hex("#6fc4ea"));
    }

    /// The dark power's seat: black rock, crooked spires, a sick light.
    static void Citadel(Kit k)
    {
        var m = k.S;
        Color rock = Hex("#2e2a36"), rockL = Hex("#453d52"), glow = Hex("#c45aff"), red = Hex("#a02a4a");
        m.Disc(V(0, 0.012f, 0), 0.9f, 6, Hex("#231f2b"), Mathf.Pi / 6);
        // a ring of fangs for a wall
        for (int i = 0; i < 18; i++)
        {
            float a = Mathf.Tau * i / 18; if (i == 4 || i == 5) continue;
            var b = V(Mathf.Cos(a) * 0.84f, 0, Mathf.Sin(a) * 0.8f);
            using (k.Rot(b, Mathf.Sin(a) * 12, a * 57, -Mathf.Cos(a) * 12)) m.Frustum(V(0, 0, 0), 0.1f, 0, 0.34f + 0.12f * (i % 3), 4, i % 2 == 0 ? rock : rockL, 0.6f);
        }
        // the keep: stacked blocks narrowing to a crown of spikes
        var kp = V(0, 0, -0.2f);
        m.Frustum(kp, 0.42f, 0.32f, 0.5f, 6, rock, 0.3f, null, 1, 0);
        m.Frustum(kp + V(0, 0.5f, 0), 0.36f, 0.26f, 0.08f, 6, rockL, 0.3f);
        m.Frustum(kp + V(0, 0.58f, 0), 0.24f, 0.17f, 0.6f, 6, rock, 0.8f, null, 1, 0);
        m.Frustum(kp + V(0, 1.18f, 0), 0.24f, 0.2f, 0.07f, 6, rockL, 0.8f);
        for (int i = 0; i < 6; i++) { float a = Mathf.Tau * i / 6 + 0.8f; using (k.Rot(kp + V(Mathf.Cos(a) * 0.19f, 1.22f, Mathf.Sin(a) * 0.19f), Mathf.Sin(a) * 22, 0, -Mathf.Cos(a) * 22)) m.Frustum(V(0, 0, 0), 0.055f, 0, 0.36f, 4, rock); }
        m.Frustum(kp + V(0, 1.22f, 0), 0.1f, 0, 0.7f, 5, rock);
        k.G.Blob(kp + V(0, 1.98f, 0), V(0.06f, 0.09f, 0.06f), glow, 5, 3, 0.1f, 2);
        // slits of light, and a gate like a mouth
        foreach (float a in new[] { 0.3f + Mathf.Pi / 2, 0.3f + Mathf.Pi / 2 + 1.05f, 0.3f + Mathf.Pi / 2 - 1.05f })
            k.G.Box(kp + V(Mathf.Cos(a) * 0.2f, 0.9f, Mathf.Sin(a) * 0.2f), V(0.05f, 0.18f, 0.05f), glow);
        k.G.Box(kp + V(0, 0.16f, 0.36f), V(0.16f, 0.3f, 0.04f), Hex("#7a2ad0"));
        m.Tri(kp + V(-0.12f, 0.34f, 0.37f), kp + V(0.12f, 0.34f, 0.37f), kp + V(0, 0.5f, 0.36f), rockL, kp);
        // side towers
        foreach (var (x, z, h) in new[] { (-0.5f, 0.1f, 0.8f), (0.52f, 0.0f, 0.95f), (0.3f, -0.56f, 0.7f), (-0.36f, -0.56f, 0.6f) })
        {
            m.Frustum(V(x, 0, z), 0.13f, 0.09f, h, 5, rock, x, null, 1, 0);
            m.Frustum(V(x, h, z), 0.13f, 0, 0.36f, 5, rockL, x);
            k.G.Box(V(x, h * 0.7f, z + 0.1f), V(0.035f, 0.1f, 0.03f), glow);
        }
        // banners the colour of old blood, and a fire that gives no warmth
        foreach (float sx in Sides)
        {
            var b = V(sx * 0.3f, 0, 0.56f);
            m.Rod(b, b + V(0, 0.7f, 0), 0.016f, rock, 4);
            m.Flag(b + V(0, 0.68f, 0), V(sx * 0.2f, 0, 0.02f), 0.3f, red, true);
        }
        m.Frustum(V(0, 0, 0.5f), 0.09f, 0.11f, 0.1f, 6, rockL, 0, null, 1, 0);
        k.G.Frustum(V(0, 0.1f, 0.5f), 0.075f, 0, 0.26f, 5, Hex("#8a3aff")); k.G.Frustum(V(0.02f, 0.1f, 0.5f), 0.04f, 0, 0.16f, 4, Hex("#e0a8ff"));
    }
}
