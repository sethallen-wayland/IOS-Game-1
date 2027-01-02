// The ground of the map: bevelled hex tiles at stepped heights, water, peaks and hills, rivers and roads, borders, and dark
// cloud over the unknown. Ported from the Godot map (godot/game/map3d/Terrain3D.cs, Hex3.cs) in the Bright mood's colours.
// The map is built in chunks of tiles, each one mesh for the ground and one for the water, and a chunk is built again only
// when something drawn on one of its tiles changes. The world wraps both ways: chunks are drawn again a world away as the
// camera nears an edge. Trees, rocks and clouds are copies of a few small meshes (Props.cs); what the player sees now and
// what they have seen before is a picture over the ground (the veil), so moving units do not rebuild anything.
using System.Numerics;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Fjell;

public static class Hex3
{
    /// Corner radius of a tile (a tile is 2 across, flat side to flat side), and the distance between rows.
    public const float R = 1.1547005f, DZ = 1.7320508f;
    public const float WaterY = -0.13f, CloudY = 0.05f;
    /// Corner offsets from a tile's centre, clockwise from the north: N, NE, SE, S, SW, NW (x east, z south).
    public static readonly Vector3[] Cnr =
    {
        new(0, 0, -R), new(1, 0, -R / 2), new(1, 0, R / 2), new(0, 0, R), new(-1, 0, R / 2), new(-1, 0, -R / 2),
    };
    /// The two corners of the side facing each neighbour, in the rules' neighbour order NW, NE, W, E, SW, SE.
    public static readonly int[][] EDGE = { new[] { 5, 0 }, new[] { 0, 1 }, new[] { 4, 5 }, new[] { 1, 2 }, new[] { 3, 4 }, new[] { 2, 3 } };
    /// From a tile's centre to the middle of the side facing each neighbour (NW, NE, W, E, SW, SE).
    public static readonly Vector3[] Mid = new Vector3[6];
    /// The neighbour faced by the side between corner k and corner k + 1.
    public static readonly int[] SideOf = { 1, 3, 5, 4, 2, 0 };
    static Hex3() { for (int e = 0; e < 6; e++) Mid[e] = (Cnr[EDGE[e][0]] + Cnr[EDGE[e][1]]) / 2; }
    /// The middle of a tile (coordinates need not be wrapped).
    public static Vector3 Centre(int x, int y) => new(x * 2f + ((y & 1) != 0 ? 2f : 1f), 0, y * DZ + R);
    /// The k-th neighbour of (x, y), unwrapped, in the rules' order NW, NE, W, E, SW, SE.
    public static (int x, int y) Neighbour(int x, int y, int k)
    {
        int p = y & 1;
        return k == 0 ? (x + p - 1, y - 1) : k == 1 ? (x + p, y - 1) : k == 2 ? (x - 1, y) : k == 3 ? (x + 1, y) : k == 4 ? (x + p - 1, y + 1) : (x + p, y + 1);
    }
    /// The tile under a point of the ground (unwrapped): the one whose centre is nearest.
    public static (int x, int y) At(float wx, float wz)
    {
        int r = (int)MathF.Round((wz - R) / DZ);
        int bx = 0, by = 0; float best = float.MaxValue;
        for (int ty = r - 1; ty <= r + 1; ty++)
        {
            float off = (ty & 1) != 0 ? 2f : 1f;
            int tx = (int)MathF.Round((wx - off) / 2f);
            for (int dx = -1; dx <= 1; dx++)
            {
                var c = Centre(tx + dx, ty); float d = (c.X - wx) * (c.X - wx) + (c.Z - wz) * (c.Z - wz);
                if (d < best) { best = d; bx = tx + dx; by = ty; }
            }
        }
        return (bx, by);
    }
    public static bool Wet(Tile t) => t.terrain is "coast" or "ocean" or "packice" or "lake";
    public static bool Deep(Tile t) => t.terrain is "ocean" or "packice";
    /// How high the ground of a tile stands.
    /// Where on a tile its resource is shown: toward the north-east corner, clear of the middle (as on the Godot map).
    public static readonly Vector3 ResourceAt = new(0.5f, 0, -0.46f);
    public static float TopY(Tile t) => Wet(t) ? WaterY : t.terrain == "mountain" ? 0.2f : t.terrain == "glacier" ? 0.12f : t.hills ? 0.14f : t.terrain == "tundra" ? 0.04f : 0f;
    /// Where a river crosses the side between tiles i and n, as a share of that side from its middle (the 2D map's riverShift).
    public static float RiverShift(int i, int n) => (float)((Jit(Math.Min(i, n), Math.Max(i, n)) - 0.5) * 0.56 * (i < n ? 1 : -1));
    /// Where a river passes through the middle of a tile: well off centre, so that it winds.
    public static (float x, float y) RiverHub(int i) => ((float)((Jit(i, 101) - 0.5) * 0.8), (float)((Jit(i, 103) - 0.5) * 0.8));
    public static double Jit(int i, int k) { double v = Math.Sin(i * 127.1 + k * 311.7) * 43758.5453; return v - Math.Floor(v); }
    /// The neighbour directions in order around a tile, clockwise from NW.
    public static readonly int[] RING = { 0, 1, 3, 5, 4, 2 };
    /// Where three tiles that carry a river (or a road) touch each other, the link opposite the one with the lowest index is left out.
    public static bool SpareLink(State s, int tx, int ty, int e, Func<Tile, bool> flag)
    {
        int i = idx(s, tx, ty); var (nx, ny) = Neighbour(tx, ty, e); int n = idx(s, nx, ny), r = Array.IndexOf(RING, e);
        foreach (int d in new[] { 1, 5 })
        {
            var (cx, cy) = Neighbour(tx, ty, RING[(r + d) % 6]);
            int c = idx(s, cx, cy);
            if (c < i && c < n && flag(s.tiles[c])) return true;
        }
        return false;
    }
}

/// The map's colours: the Godot map's Bright mood.
public static class Pal
{
    static Col H(string h) => Col.Hex(h);
    public static readonly Col Grass = H("#8cc25a"), Plains = H("#a9b55b"), Desert = H("#dcc084"), Tundra = H("#a6b7c1"), Forest = H("#6aa84a"), Marsh = H("#6f9a62"), Mtn = H("#8e9a80");
    public static readonly Col Hill = H("#9aba58"), HillPlains = H("#a8b355"), HillDesert = H("#d6b874"), HillTundra = H("#b9c6cc");
    public static readonly Col Soil = H("#8a6744"), SoilD = H("#6b4d33"), SoilDesert = H("#c9a56a"), SoilTundra = H("#8d8f96"), Sand = H("#e8d6a2"), Deep = H("#2c6f9c");
    public static readonly Col Rock = H("#8f9096"), RockD = H("#74727a"), Snow = H("#f6f9fc"), PeakFoot = H("#8a8272"), PeakFootCold = H("#8a8f98");
    public static readonly Col Jungle = H("#3f7a3a"), Glacier = H("#e2eef3"), GlacierD = H("#a9c8d6"), Ice = H("#f2f8fb");
    public static readonly Col Ash = H("#5b5455"), AshD = H("#3b3537"), Basalt = H("#4a3e3b"), Blight = H("#6b5a72");
    public static readonly Col Surf = H("#f2fbff"), River = H("#4fb7ea"), RiverBank = H("#cfc07a"), Road = H("#d9b77e"), RoadD = H("#b9955f");
    public static readonly Col WaterDeep = new(0.16f, 0.5f, 0.8f, 0.84f), WaterShallow = new(0.22f, 0.74f, 0.86f, 0.74f), SurfWash = new(1, 1, 1, 0.35f);
    public static readonly Col UnknownA = H("#18262c"), UnknownB = H("#1c2c33"), UnknownSide = H("#141f24"), UnknownSoil = H("#10191d");
    public static readonly Col Stone = H("#c9c6bd"), StoneD = H("#a19d94");
    public static readonly Col TuftGrass = H("#6fae45"), TuftPlains = H("#d9c856"), TuftMarsh = H("#5f8f4a"), TuftTundra = H("#a8b08a");
    public static readonly Col Conifer = H("#37824e"), Broadleaf = H("#6cb54c"), Bush = H("#a9b84e"), Autumn = new(1.5f, 0.95f, 0.5f);
    public const string Neutral = "#8a8170";
    public static Col Realm(State s, int owner) => Col.Hex(owner >= 0 && owner < s.players.Count && RACES.TryGetValue(s.players[owner].race, out var r) ? r.color : Neutral);
}

/// What the viewer knows of the map.
public sealed class Sight
{
    public readonly State s; public readonly int player; public readonly bool reveal;
    public byte[] vis = Array.Empty<byte>();
    public byte[]? hidden;
    readonly Dictionary<int, City> cityAt = new();
    readonly Dictionary<int, int> owners = new();
    public Sight(State s, int player, bool reveal)
    {
        this.s = s; this.player = player; this.reveal = reveal;
        Refresh();
    }
    /// Works out again what the player can see, and where the cities stand. Call after every change to the state.
    public void Refresh()
    {
        cityAt.Clear(); owners.Clear();
        foreach (var c in s.cities) { cityAt[idx(s, c.x, c.y)] = c; owners[c.id] = c.owner; }
        vis = visibleTiles(s, player);
        hidden = null;
        if (s.players.Any((p) => p.id != player && p.race == "halflings"))
        {
            hidden = new byte[s.w * s.h];
            for (int i = 0; i < s.tiles.Count; i++) if (s.tiles[i].city != null && detailHidden(s, player, i)) hidden[i] = 1;
        }
    }
    public bool Known(int i) => reveal || s.players[player].explored[i] == 1;
    public bool Seen(int i) => reveal || (i < vis.Length && vis[i] != 0);
    public bool Veiled(int i) => hidden != null && hidden[i] != 0;
    public int? OwnerAt(int i)
    {
        var t = s.tiles[i];
        if (t.city == null || !Known(i) || Veiled(i)) return null;
        return owners.TryGetValue(t.city.Value, out int o) ? o : null;
    }
    public City? CityShown(int i) => cityAt.TryGetValue(i, out var c) && Known(i) && !Veiled(i) ? c : null;
    public float Top(int i) => Known(i) ? Hex3.TopY(s.tiles[i]) : Hex3.CloudY;

    /// A number that changes when anything the ground draws on the tile changes (what can be seen now is the veil's, not this).
    public int Signature(int i)
    {
        if (!Known(i)) return 1;
        var t = s.tiles[i];
        bool veiled = Veiled(i);
        var h = new HashCode();
        h.Add(t.terrain); h.Add(t.shaped); h.Add(t.hills); h.Add(t.feature); h.Add(t.river); h.Add(t.road); h.Add(t.ruin); h.Add(t.lair); h.Add(t.volcano);
        h.Add(veiled ? null : t.improvement); h.Add(veiled ? null : t.quarter); h.Add(t.wonder);
        h.Add(OwnerAt(i) ?? -2);
        h.Add(!veiled && cityAt.ContainsKey(i));
        return h.ToHashCode() | 2;
    }
}

public sealed class TileBuilder
{
    public static bool cloudBanks = false;   // banked cloud props where the unknown meets known land (the shader's drifting cloud does this now)
    readonly Sight c; readonly Mb m, w; readonly List<PropCopy> props;
    State s => c.s;
    static Vector3 V(float x, float y, float z) => new(x, y, z);
    readonly List<(Vector3 p, float r)> keep = new();
    Rng g = new(0, 0);
    Vector3 pt;

    public TileBuilder(Sight sight, Mb ground, Mb water, List<PropCopy> props) { c = sight; m = ground; w = water; this.props = props; }

    bool Clear(Vector3 p, float d) { foreach (var q in keep) { float dx = p.X - q.p.X, dz = p.Z - q.p.Z; float rr = d + q.r; if (dx * dx + dz * dz < rr * rr) return false; } return true; }
    Vector3? Spot(float rmin, float rmax, float clear = 0.1f)
    {
        for (int t = 0; t < 10; t++)
        {
            float a = g.R(0, MathF.Tau), r = MathF.Sqrt(g.R(rmin * rmin, rmax * rmax));
            var p = pt + V(MathF.Cos(a) * r, 0, MathF.Sin(a) * r * 0.92f);
            if (Clear(p, clear)) return p;
        }
        return null;
    }
    void AddProp(Prop kind, Vector3 p, float scale, Col? tint = null, float squash = 1) => props.Add(new PropCopy(kind, p, g.R(0, MathF.Tau), scale, tint ?? Col.White, squash));

    /// The body of a tile: top, bevel, and sides as deep as the lower ground around it asks.
    void Body(Vector3 p, float y, Col top, Col side, Col soil, float[] nbTop, float lip = 0.1f)
    {
        float R = Hex3.R, ri = R - lip, ro = R - 0.015f, bev = 0.07f;
        var up = V(0, y, 0); var o = p + V(0, y - 0.5f, 0);
        for (int n = 0; n < 6; n++)
        {
            Vector3 c0 = Hex3.Cnr[n], c1 = Hex3.Cnr[(n + 1) % 6];
            Vector3 i0 = p + up + c0 * (ri / R), i1 = p + up + c1 * (ri / R), o0 = p + c0 * (ro / R) + V(0, y - bev, 0), o1 = p + c1 * (ro / R) + V(0, y - bev, 0);
            m.Tri(p + up, i0, i1, top, o);
            m.Quad(i0, i1, o1, o0, top.Lt(0.16f), o);
            float drop = y - nbTop[Hex3.SideOf[n]];
            float sy = y - (drop > 0.02f ? 0.26f : 0.16f);
            Vector3 s0 = p + c0 * (ro / R) + V(0, sy, 0), s1 = p + c1 * (ro / R) + V(0, sy, 0);
            m.Quad(o0, o1, s1, s0, side, o);
            if (drop > 0.2f)
            {
                float by = y - drop - 0.32f;
                Vector3 b0 = p + c0 * (ro / R) + V(0, by, 0), b1 = p + c1 * (ro / R) + V(0, by, 0);
                m.Quad(s0, s1, b1, b0, soil, o);
            }
        }
    }

    static Col TopColor(Tile t) => t.terrain switch
    {
        "plains" => Pal.Plains, "desert" => Pal.Desert, "tundra" => Pal.Tundra, "mountain" => t.volcano ? Pal.Basalt : Pal.Mtn, "glacier" => Pal.Glacier,
        _ => Pal.Grass,
    };
    static Col HillColor(Tile t) => t.terrain switch { "plains" => Pal.HillPlains, "desert" => Pal.HillDesert, "tundra" => Pal.HillTundra, _ => Pal.Hill };
    /// The colour each school lends the land it has shaped.
    public static Col ShapedInk(string school) => school switch
    {
        "life" => new Col(0.36f, 0.86f, 0.30f), "flame" => new Col(1f, 0.42f, 0.12f), "sight" => new Col(0.55f, 0.82f, 1f), _ => new Col(0.55f, 0.30f, 0.92f),
    };
    public static Col TopOf(Tile t)
    {
        bool mountain = t.terrain == "mountain";
        Col top = TopColor(t);
        if (isWoods(t) && t.terrain != "tundra" && t.terrain != "desert") top = t.feature == "jungle" ? Pal.Jungle : Pal.Forest;
        if (t.hills && !mountain) top = HillColor(t);
        if (t.feature == "marsh") top = Pal.Marsh;
        if (t.feature == "ashfield") top = t.hills ? Pal.Ash.Lt(0.08f) : Pal.Ash;
        if (t.feature == "blightmoor") top = Pal.Blight;
        // land shaped by a realm's magic takes on its school's colour: the map shows whose power runs where
        if (t.shaped != null) top = top.Lerp(ShapedInk(t.shaped), t.shaped == "sight" ? 0.42f : t.shaped == "flame" ? 0.4f : 0.34f);
        return top;
    }

    /// Everything on one tile. (tx, ty) need not be wrapped: the tile is built where those coordinates put it.
    public void Tile(int tx, int ty)
    {
        int i = idx(s, tx, ty);
        var p = Hex3.Centre(tx, ty);
        var nb = new int[6]; var nbTop = new float[6];
        for (int e = 0; e < 6; e++) { var (nx, ny) = Hex3.Neighbour(tx, ty, e); nb[e] = idx(s, nx, ny); nbTop[e] = c.Top(nb[e]); }
        g = new Rng(i % s.w, i / s.w);
        keep.Clear();

        if (!c.Known(i))
        {
            // the unknown: a dark slab, and cloud banked up where it meets known land
            bool edge = false; foreach (int n in nb) if (c.Known(n)) edge = true;
            Body(p, Hex3.CloudY, ((tx + ty) & 1) != 0 ? Pal.UnknownA : Pal.UnknownB, Pal.UnknownSide, Pal.UnknownSoil, nbTop, 0.06f);
            if (edge && cloudBanks)
            {
                pt = p + V(0, Hex3.CloudY, 0);
                for (int e = 0; e < 6; e++)
                {
                    if (!c.Known(nb[e])) continue;
                    for (int q = 0; q < 2; q++)
                    {
                        var at = pt + Hex3.Mid[e] * g.R(0.55f, 0.95f) + (Hex3.Cnr[Hex3.EDGE[e][0]] - Hex3.Cnr[Hex3.EDGE[e][1]]) * g.R(-0.4f, 0.4f);
                        AddProp(Prop.Cloud, at + V(0, g.R(0.0f, 0.1f), 0), g.R(0.4f, 0.62f), null, g.R(0.55f, 0.8f));
                    }
                }
                AddProp(Prop.Cloud, pt + V(g.R(-0.2f, 0.2f), 0, g.R(-0.2f, 0.2f)), g.R(0.5f, 0.7f), null, 0.6f);
            }
            return;
        }

        var t = s.tiles[i];
        bool veiled = c.Veiled(i);
        float y = Hex3.TopY(t);
        pt = p + V(0, y, 0);
        var city = c.CityShown(i);
        int? owner = c.OwnerAt(i);

        if (Hex3.Wet(t)) { Water(t, i, p, nb, nbTop, owner); return; }

        bool coastal = false; foreach (int n in nb) if (Hex3.Wet(s.tiles[n]) && c.Known(n)) coastal = true;
        bool forest = isWoods(t), marsh = t.feature == "marsh", mountain = t.terrain == "mountain";
        Col top = TopOf(t);
        Col side = coastal ? Pal.Sand.Dk(0.92f) : top.Dk(0.8f);
        Col soil = t.terrain == "desert" ? Pal.SoilDesert : t.terrain is "tundra" or "glacier" ? Pal.SoilTundra : t.feature == "ashfield" ? Pal.AshD : mountain ? Pal.RockD : Pal.Soil;
        Body(p, y, top, side, soil, nbTop);

        // what must stay clear of scattered things: the middle (where units stand), rivers and roads, and whatever is built here
        bool built = city != null || (!veiled && (t.improvement != null || t.quarter != null)) || t.wonder != null || t.ruin || t.lair;
        keep.Add((pt, built ? 0.74f : 0.4f));
        if (t.resource != null && resourceVisible(s, c.player, t)) keep.Add((pt + Hex3.ResourceAt, 0.3f));
        if (t.river) Links(tx, ty, i, true, y, nb, nbTop);
        if (t.road) Links(tx, ty, i, false, y, nb, nbTop);
        if (city == null) Scatter(t, i, built, forest, marsh, mountain);
        if (owner != null) Border(i, p, y, nb, owner.Value, false);
    }

    void Water(Tile t, int i, Vector3 p, int[] nb, float[] nbTop, int? owner)
    {
        bool deep = Hex3.Deep(t); float bed = deep ? -0.62f : -0.36f;
        var bedTop = new float[6];
        for (int e = 0; e < 6; e++) bedTop[e] = c.Known(nb[e]) && Hex3.Wet(s.tiles[nb[e]]) ? (Hex3.Deep(s.tiles[nb[e]]) ? -0.62f : -0.36f) : 0;
        Body(p, bed, deep ? Pal.Deep : Pal.Sand, deep ? Pal.Deep.Dk(0.85f) : Pal.Sand.Dk(0.85f), Pal.SoilD, bedTop);
        var wc = deep ? Pal.WaterDeep : Pal.WaterShallow;
        var wp = p + V(0, Hex3.WaterY, 0); var below = wp - V(0, 1, 0);
        for (int n = 0; n < 6; n++)
        {
            Vector3 e0 = Hex3.Cnr[n], e1 = Hex3.Cnr[(n + 1) % 6];
            w.Tri(wp, wp + e0, wp + e1, wc, below);
            int e = Hex3.SideOf[n];
            if (!c.Known(nb[e]) || Hex3.Wet(s.tiles[nb[e]])) continue;
            // surf along the shore
            var up = V(0, 0.008f, 0);
            m.Quad(wp + e0 * 0.99f + up, wp + e1 * 0.99f + up, wp + e1 * 0.9f + up, wp + e0 * 0.9f + up, Pal.Surf, below);
            w.Quad(wp + e0 * 0.9f + up, wp + e1 * 0.9f + up, wp + e1 * 0.78f + up, wp + e0 * 0.78f + up, Pal.SurfWash, below);
        }
        pt = wp;
        if (t.terrain == "packice")
            for (int q = 0; q < 4; q++) { var at = wp + V(g.R(-0.6f, 0.6f), 0, g.R(-0.6f, 0.6f)); m.Blob(at, V(g.R(0.2f, 0.34f), g.R(0.05f, 0.1f), g.R(0.18f, 0.3f)), Pal.Ice, 6, 2, 0.2f, g.I(999), null, true); }
        if (t.feature == "reef")
            for (int q = 0; q < 5; q++) { var at = wp + V(g.R(-0.6f, 0.6f), -0.05f, g.R(-0.6f, 0.6f)); m.Blob(at, V(0.12f, 0.08f, 0.1f), q % 2 == 0 ? Col.Hex("#e0726a") : Col.Hex("#f0a35e"), 5, 3, 0.3f, g.I(999)); }
        if (!deep && t.resource == null && g.F() < 0.14f)
        {
            var at = p + V(g.R(-0.5f, 0.5f), Hex3.WaterY - 0.09f, g.R(-0.6f, -0.3f));
            m.Blob(at + V(0, 0.06f, 0), V(0.17f, 0.11f, 0.14f), Pal.Rock.Lerp(Pal.RockD, g.F()), 5, 3, 0.28f, g.I(9999));
        }
        if (owner != null) Border(i, p, Hex3.WaterY, nb, owner.Value, true);
    }

    // ---------- peaks, hills, woods and the small things of each land ----------

    void Scatter(Tile t, int i, bool built, bool forest, bool marsh, bool mountain)
    {
        if (mountain)
        {
            bool cold = false; foreach (int n in neighbors(s, i)) if (s.tiles[n].terrain == "tundra") cold = true;
            var bc = t.volcano ? Pal.Basalt : cold ? Pal.PeakFootCold : Pal.PeakFoot;
            var low = V(0, -0.02f, 0);
            switch ((int)(Rng.Hash(i, 4, 93) * 5))
            {
                case 0:
                    Peak(pt + V(g.R(-0.1f, 0.1f), -0.02f, -0.12f), 0.72f, g.R(1.35f, 1.8f), !t.volcano, bc);
                    Peak(pt + V(-0.48f, -0.02f, 0.36f), 0.42f, g.R(0.7f, 1.0f), cold || g.F() < 0.4f, bc);
                    Peak(pt + V(0.5f, -0.02f, 0.3f), 0.4f, g.R(0.6f, 0.9f), cold, bc);
                    break;
                case 1:
                {
                    float a = g.R(-0.5f, 0.5f); var d = V(MathF.Cos(a), 0, MathF.Sin(a)) * 0.36f;
                    Peak(pt - d + V(0, 0, -0.08f) + low, 0.58f, g.R(1.3f, 1.65f), !t.volcano, bc);
                    Peak(pt + d + V(0, 0, -0.08f) + low, 0.55f, g.R(1.05f, 1.4f), cold || g.F() < 0.6f, bc);
                    Peak(pt + V(g.R(-0.3f, 0.3f), -0.02f, 0.5f), 0.34f, g.R(0.5f, 0.75f), cold, bc);
                    break;
                }
                case 2:
                    Peak(pt + V(g.R(-0.08f, 0.08f), -0.02f, -0.05f), 0.92f, g.R(1.05f, 1.3f), cold || g.F() < 0.5f, bc);
                    for (int q = 0; q < 3; q++) { float a = q * 2.1f + g.R(0, 1.2f); Peak(pt + V(MathF.Cos(a) * 0.6f, -0.02f, MathF.Sin(a) * 0.55f), 0.34f, g.R(0.6f, 0.95f), cold, bc); }
                    break;
                case 3:
                    Peak(pt + V(g.R(-0.15f, 0.15f), -0.02f, -0.1f), 0.5f, g.R(1.9f, 2.3f), !t.volcano, bc);
                    Peak(pt + V(g.R(-0.1f, 0.1f), -0.02f, 0.05f), 0.8f, g.R(0.55f, 0.75f), cold, bc);
                    for (int q = 0; q < 3; q++) { float sz = g.R(0.16f, 0.26f); m.Blob(pt + V(g.R(-0.65f, 0.65f), sz * 0.4f, g.R(0.25f, 0.65f)), V(sz, sz * 0.8f, sz), Pal.Rock.Lerp(Pal.RockD, g.F()), 5, 3, 0.3f, g.I(9999)); }
                    break;
                default:
                {
                    float a = g.R(-0.9f, 0.9f); var d = V(MathF.Cos(a), 0, MathF.Sin(a));
                    for (int q = -1; q <= 1; q++) Peak(pt + d * (0.46f * q) + V(g.R(-0.08f, 0.08f), -0.02f, g.R(-0.14f, 0.02f)), q == 0 ? 0.5f : 0.42f, q == 0 ? g.R(1.3f, 1.7f) : g.R(0.9f, 1.25f), !t.volcano && (q == 0 || cold || g.F() < 0.4f), bc);
                    break;
                }
            }
            if (t.volcano) { m.Glow = 1; m.Disc(pt + V(0, 1.2f, -0.1f), 0.12f, 6, Col.Hex("#ff5a1f")); m.Glow = 0; }
            for (int q = 0; q < 2; q++) AddProp(Prop.Rock, pt + V(g.R(-0.7f, 0.7f), 0, g.R(0.55f, 0.8f)), g.R(0.08f, 0.15f));
            return;
        }
        if (t.hills)
        {
            var hc = t.feature == "ashfield" ? Pal.Ash.Lt(0.06f) : t.feature == "blightmoor" ? Pal.Blight : HillColor(t);
            if (t.shaped != null) hc = hc.Lerp(ShapedInk(t.shaped), 0.3f);
            for (int q = 0; q < 3; q++)
            {
                float a = q * 2.1f + g.R(0, 1); float rr = built ? 0.78f : q == 0 ? 0.52f : 0.62f; var at = pt + V(MathF.Cos(a) * rr, 0, MathF.Sin(a) * rr * 0.9f);
                float sz = built ? 0.26f : q == 0 ? 0.46f : 0.36f;
                if (!Clear(at, sz * 0.35f)) continue;
                m.Blob(at, V(sz, sz * 0.5f, sz * 0.9f), hc, 7, 3, 0.12f, g.I(99), hc.Lt(0.14f), true);
                if (g.F() < 0.5f) AddProp(Prop.Rock, at + V(sz * 0.5f, sz * 0.2f, sz * 0.3f), 0.1f);
            }
        }
        if (forest)
        {
            int want = built ? 5 : t.feature == "jungle" ? 12 : 9; var placed = new List<Vector3>();
            for (int q = 0; q < want * 5 && placed.Count < want; q++)
            {
                var sp = Spot(0.42f, 0.92f, 0.12f); if (!sp.HasValue) continue;
                // a glade at the front of the tile, so that whoever stands in the wood can be seen
                var rel = sp.Value - pt; if (rel.Z > -0.2f && MathF.Abs(rel.X) < 0.56f) continue;
                float low = rel.Z < -0.5f ? 0.74f : 1;
                bool near = false; foreach (var o in placed) if (Vector3.Distance(o, sp.Value) < (t.feature == "jungle" ? 0.24f : 0.3f)) near = true;
                if (near) continue;
                placed.Add(sp.Value);
                float f = g.F();
                if (t.feature == "jungle") AddProp(Prop.Jungle, sp.Value, g.R(0.72f, 0.98f) * low, Leaf(0.1f));
                else if (t.terrain == "tundra") AddProp(Prop.ConiferSnow, sp.Value, g.R(0.6f, 0.9f) * low);
                else if (f < 0.55f) AddProp(Prop.Conifer, sp.Value, g.R(0.62f, 0.95f) * low, Leaf(0.1f));
                else AddProp(Prop.Broadleaf, sp.Value, g.R(0.55f, 0.75f) * low, f > 0.93f ? Pal.Autumn : Leaf(0.14f));
            }
        }
        if (marsh)
        {
            for (int q = 0; q < 3; q++) { var sp = Spot(0.2f, 0.8f, 0.2f); if (sp.HasValue) m.Disc(sp.Value + V(0, 0.01f, 0), g.R(0.16f, 0.28f), 7, Col.Hex("#4f8a86"), g.R(0, 3), 0.8f); }
            for (int q = 0; q < 6; q++) { var sp = Spot(0.1f, 0.86f, 0.05f); if (sp.HasValue) AddProp(Prop.Reed, sp.Value, g.R(0.8f, 1.2f)); }
            return;
        }
        switch (t.terrain)
        {
            case "glacier":
                for (int q = 0; q < 4; q++) { var sp = Spot(0.25f, 0.8f, 0.16f); if (sp.HasValue) m.Blob(sp.Value, V(g.R(0.16f, 0.3f), g.R(0.1f, 0.22f), g.R(0.14f, 0.26f)), Pal.Ice, 5, 3, 0.25f, g.I(999), Pal.Ice.Lt(0.3f)); }
                break;
            case "grassland":
            case "plains":
            {
                var tc = t.terrain == "grassland" ? Pal.TuftGrass : Pal.TuftPlains;
                for (int q = 0; q < (forest ? 3 : 7); q++) { var sp = Spot(0, 0.86f, 0.03f); if (sp.HasValue) AddProp(Prop.Tuft, sp.Value, g.R(1f, 1.6f), tc); }
                if (!forest && !built && g.F() < 0.42f)
                {
                    var sp = Spot(0.5f, 0.82f, 0.14f);
                    if (sp.HasValue) { if (t.terrain == "grassland") AddProp(Prop.Broadleaf, sp.Value, g.R(0.45f, 0.6f), g.F() < 0.2f ? Pal.Autumn : Leaf(0.14f)); else m.Blob(sp.Value + V(0, 0.05f, 0), V(0.12f, 0.09f, 0.11f), Pal.Bush, 5, 3, 0.2f, g.I(99)); }
                }
                if (g.F() < 0.4f) { var sp = Spot(0.45f, 0.82f, 0.08f); if (sp.HasValue) AddProp(Prop.Rock, sp.Value, g.R(0.06f, 0.11f)); }
                break;
            }
            case "desert":
                if (!forest) for (int q = 0; q < 2; q++) { var sp = Spot(0.35f, 0.85f, 0.12f); if (sp.HasValue && g.F() < 0.7f) AddProp(Prop.Cactus, sp.Value, g.R(0.7f, 1.1f)); }
                for (int q = 0; q < 2; q++) { var sp = Spot(0.3f, 0.8f, 0.1f); if (sp.HasValue) AddProp(Prop.Rock, sp.Value, g.R(0.06f, 0.12f), new Col(1.35f, 1.05f, 0.75f)); }
                if (t.feature == "oasis") { m.Disc(pt + V(0.1f, 0.01f, 0.2f), 0.34f, 8, Col.Hex("#3fa3bd"), 0.2f, 0.8f); AddProp(Prop.Broadleaf, pt + V(-0.35f, 0, 0.1f), 0.5f, Leaf(0.1f)); }
                break;
            case "tundra":
                for (int q = 0; q < 4; q++) { var sp = Spot(0, 0.86f, 0.04f); if (sp.HasValue) AddProp(Prop.Tuft, sp.Value, g.R(0.9f, 1.3f), Pal.TuftTundra); }
                for (int q = 0; q < 2; q++) { var sp = Spot(0.3f, 0.8f, 0.1f); if (sp.HasValue) AddProp(Prop.Rock, sp.Value, g.R(0.07f, 0.13f), new Col(1.05f, 1.1f, 1.2f)); }
                break;
        }
    }
    Col Leaf(float spread) { float k = 1 + g.R(-spread, spread); return new Col(k, k * g.R(0.97f, 1.03f), k); }

    void Peak(Vector3 b, float r, float h, bool snowCap, Col baseCol)
    {
        // a cragged cone: three rings narrowing to a summit pushed a little off centre, snow on the upper faces
        const float jag = 0.35f;
        h *= 1 + 0.32f * jag;
        int n = 7; float[] fy = { 0, 0.36f, 0.68f }; float[] fr = { 1, 0.66f - 0.14f * jag, 0.34f - 0.15f * jag };
        var apexOff = V(g.R(-0.12f, 0.12f) * r, 0, g.R(-0.12f, 0.12f) * r) * (1 + 2.2f * jag);
        var rings = new Vector3[3, n];
        for (int a = 0; a < 3; a++) for (int j = 0; j < n; j++)
        {
            float an = MathF.Tau * (j + 0.5f * a) / n + g.R(-0.12f, 0.12f); float rr = r * fr[a] * g.R(0.82f, 1.15f);
            rings[a, j] = b + apexOff * fy[a] + V(MathF.Cos(an) * rr, h * fy[a] * g.R(0.9f, 1.1f), MathF.Sin(an) * rr);
        }
        var apex = b + apexOff + V(0, h, 0); var o = b + V(0, h * 0.3f, 0);
        Col c0 = baseCol, c1 = Pal.Rock, c2 = snowCap ? Pal.Snow : Pal.Rock.Lt(0.2f);
        for (int j = 0; j < n; j++)
        {
            int j2 = (j + 1) % n;
            m.Tri(rings[0, j], rings[0, j2], rings[1, j], c0, o); m.Tri(rings[0, j2], rings[1, j2], rings[1, j], c0.Lerp(c1, 0.5f), o);
            m.Tri(rings[1, j], rings[1, j2], rings[2, j], c1, o); m.Tri(rings[1, j2], rings[2, j2], rings[2, j], snowCap && g.F() < 0.45f ? c2 : c1, o);
            m.Tri(rings[2, j], rings[2, j2], apex, c2, o);
        }
    }

    // ---------- rivers and roads: the same links between tiles as the 2D map draws ----------

    List<int> LinkSides(int tx, int ty, int[] nb, bool river, out bool lone)
    {
        Func<Tile, bool> flag = river ? (q) => q.river : (q) => q.road;
        var list = new List<int>();
        bool linked = false, mouth = false; int ends = 0;
        for (int e = 0; e < 6; e++) if (flag(s.tiles[nb[e]])) ends++;
        for (int e = 0; e < 6; e++)
        {
            var nt = s.tiles[nb[e]];
            if (flag(nt)) { linked = true; if (Hex3.SpareLink(s, tx, ty, e, flag)) continue; }
            else if (river ? !Hex3.Wet(nt) || mouth || ends > 1 : c.CityShown(nb[e]) == null) continue;
            else if (river) mouth = true;
            linked = true;
            list.Add(e);
        }
        lone = !linked;
        return list;
    }
    Vector3 Hub(int i, bool river)
    {
        if (!river) return V((Rng.Hash(i, 3, 2) - 0.5f) * 0.3f, 0, (Rng.Hash(i, 7, 2) - 0.5f) * 0.3f);
        var (hx, hy) = Hex3.RiverHub(i);
        return V(hx * Hex3.R, 0, hy * Hex3.R);
    }
    const float ROAD_W = 0.13f;

    void Links(int tx, int ty, int i, bool river, float y, int[] nb, float[] nbTop)
    {
        var sides = LinkSides(tx, ty, nb, river, out bool lone);
        var hub = pt + Hub(i, river);
        Col bank = Pal.RiverBank, water = Pal.River, core = Pal.River.Lt(0.25f);
        if (sides.Count == 0)
        {
            if (!lone) return;
            if (river) { m.Disc(hub + V(0, 0.008f, 0), 0.4f, 8, bank, 0.3f, 0.8f); m.Disc(hub + V(0, 0.016f, 0), 0.3f, 8, water, 0.3f, 0.8f); m.Disc(hub + V(0.05f, 0.022f, 0), 0.12f, 6, core, 0.3f, 0.8f); }
            else { var a = hub + V(-0.4f, 0, 0.13f); var b = hub + V(0.4f, 0, -0.13f); var d = Vector3.Normalize(b - a); Lay(new List<Vector3> { a, hub, b }, d, d, false, y); }
            keep.Add((hub, 0.42f));
            return;
        }
        Vector3 End(int e, out Vector3 tangent, out bool toSea)
        {
            tangent = Hex3.Mid[e];
            var nt = s.tiles[nb[e]];
            toSea = river && Hex3.Wet(nt);
            float ey = toSea ? y : Math.Max(y, Hex3.Wet(nt) ? y : nbTop[e]);
            var shift = river ? (Hex3.Cnr[Hex3.EDGE[e][1]] - Hex3.Cnr[Hex3.EDGE[e][0]]) * Hex3.RiverShift(i, nb[e]) : Vector3.Zero;
            return V(pt.X, ey, pt.Z) + Hex3.Mid[e] + shift;
        }
        if (sides.Count == 2)
        {
            var a = End(sides[0], out var ta, out bool seaA); var b = End(sides[1], out var tb, out bool seaB);
            var path = new List<Vector3>();
            if (seaA) path.Add(V(a.X, Hex3.WaterY + 0.004f, a.Z) + ta * 0.2f);
            int n = 10;
            for (int q = 0; q <= n; q++)
            {
                float u = q / (float)n, w1 = 1 - u;
                var at = river
                    ? a * (w1 * w1 * w1) + (a - ta * 0.55f) * (3 * w1 * w1 * u) + (b - tb * 0.55f) * (3 * w1 * u * u) + b * (u * u * u)
                    : a * (w1 * w1) + hub * (2 * w1 * u) + b * (u * u);
                float ramp = u < 0.3f ? 1 - u / 0.3f : u > 0.7f ? (u - 0.7f) / 0.3f : 0; ramp = ramp * ramp * (3 - 2 * ramp);
                at.Y = y + ((u < 0.5f ? a.Y : b.Y) - y) * ramp;
                path.Add(at);
            }
            if (seaB) path.Add(V(b.X, Hex3.WaterY + 0.004f, b.Z) + tb * 0.2f);
            Lay(path, -ta, tb, river, y);
        }
        else
        {
            foreach (int e in sides)
            {
                var a = End(e, out var ta, out bool sea);
                var path = new List<Vector3>();
                int n = 5;
                var bend = river ? a - Hex3.Mid[e] * 0.55f : Vector3.Lerp(hub, a, 0.5f);
                for (int q = 0; q <= n; q++)
                {
                    float u = q / (float)n, w1 = 1 - u;
                    var at = hub * (w1 * w1) + bend * (2 * w1 * u) + a * (u * u);
                    float ramp = u > 0.4f ? (u - 0.4f) / 0.6f : 0; ramp = ramp * ramp * (3 - 2 * ramp);
                    at.Y = y + (a.Y - y) * ramp;
                    path.Add(at);
                }
                if (sea) path.Add(V(a.X, Hex3.WaterY + 0.004f, a.Z) + ta * 0.2f);
                var dir = a - hub; dir.Y = 0; dir = Vector3.Normalize(dir);
                Lay(path, dir, ta, river, y);
            }
            if (river) { float r = sides.Count == 1 ? 0.3f : 0.2f; m.Disc(hub + V(0, 0.008f, 0), r + 0.09f, 8, bank, 0.3f); m.Disc(hub + V(0, 0.016f, 0), r, 8, water, 0.3f); m.Disc(hub + V(0, 0.022f, 0), r * 0.4f, 6, core, 0.3f); }
            else { m.Disc(hub + V(0, 0.042f, 0), ROAD_W * 0.55f, 8, Pal.RoadD, 0.3f); m.Disc(hub + V(0, 0.048f, 0), ROAD_W * 0.33f, 8, Pal.Road, 0.3f); }
            keep.Add((hub, 0.3f));
        }
    }
    void Lay(List<Vector3> path, Vector3 t0, Vector3 t1, bool river, float tileY)
    {
        if (river)
        {
            Ribbon(path, t0, t1, 0.52f, 0.008f, Pal.RiverBank, tileY);
            Ribbon(path, t0, t1, 0.36f, 0.016f, Pal.River, float.NaN);
            Ribbon(path, t0, t1, 0.14f, 0.022f, Pal.River.Lt(0.25f), float.NaN);
        }
        else
        {
            Ribbon(path, t0, t1, ROAD_W, 0.042f, Pal.RoadD, tileY);
            Ribbon(path, t0, t1, ROAD_W * 0.6f, 0.048f, Pal.Road, float.NaN);
        }
        for (int q = 0; q < path.Count; q += 2) keep.Add((path[q], river ? 0.3f : 0.14f));
    }
    void Ribbon(List<Vector3> pts, Vector3 t0, Vector3 t1, float wd, float lift, Col col, float skirtTo)
    {
        Vector3 pl = default, pr = default;
        for (int q = 0; q < pts.Count; q++)
        {
            Vector3 t = q == 0 ? t0 : q == pts.Count - 1 ? t1 : pts[q + 1] - pts[q - 1];
            t.Y = 0; t = Vector3.Normalize(t);
            var nrm = new Vector3(-t.Z, 0, t.X);
            var l = pts[q] + nrm * wd / 2 + new Vector3(0, lift, 0); var r = pts[q] - nrm * wd / 2 + new Vector3(0, lift, 0);
            if (q > 0)
            {
                m.Quad(pl, pr, r, l, col, (pl + r) / 2 + new Vector3(0, -1, 0));
                if (!float.IsNaN(skirtTo) && (pts[q].Y > skirtTo + 0.02f || pts[q - 1].Y > skirtTo + 0.02f))
                {
                    var mid = (pl + pr + l + r) / 4; var dk = col.Dk(0.8f);
                    m.Quad(pl, l, new Vector3(l.X, skirtTo, l.Z), new Vector3(pl.X, skirtTo, pl.Z), dk, mid);
                    m.Quad(pr, r, new Vector3(r.X, skirtTo, r.Z), new Vector3(pr.X, skirtTo, pr.Z), dk, mid);
                }
            }
            pl = l; pr = r;
        }
    }

    // ---------- borders ----------

    /// A realm's border: an unbroken band along every side its land shares with land that is not its own, lit on the outer edge.
    /// Where the border turns off onto the next tile of the realm it fills the corner, so the band runs on without a break.
    void Border(int i, Vector3 p, float y, int[] nb, int owner, bool wet)
    {
        var col = Pal.Realm(s, owner);
        var lite = col.Lt(0.25f); var dark = col.Dk(0.8f);
        const float f1 = 0.86f, f2 = 0.8f;
        float h = y + (wet ? 0.02f : 0.036f);
        var up = V(0, h, 0); var o = p + V(0, y - 1, 0);
        bool mine(int e) => c.OwnerAt(nb[e]) == owner;
        void Joint(int at, int toward)
        {
            Vector3 v = p + Hex3.Cnr[at] + up, along = Hex3.Cnr[toward] - Hex3.Cnr[at];
            Vector3 a1 = p + Hex3.Cnr[at] * f1 + up, a2 = p + Hex3.Cnr[at] * f2 + up, q1 = v + along * (1 - f1), q2 = v + along * (1 - f2);
            m.Glow = 0.6f; m.Tri(v, a1, q1, lite, o); m.Glow = 0;
            m.Quad(a1, a2, q2, q1, dark, o);
        }
        for (int e = 0; e < 6; e++)
        {
            if (mine(e)) continue;
            int ca = Hex3.EDGE[e][0], cb = Hex3.EDGE[e][1];
            Vector3 a = Hex3.Cnr[ca], b = Hex3.Cnr[cb];
            m.Glow = 0.6f; m.Quad(p + a + up, p + b + up, p + b * f1 + up, p + a * f1 + up, lite, o); m.Glow = 0;
            m.Quad(p + a * f1 + up, p + b * f1 + up, p + b * f2 + up, p + a * f2 + up, dark, o);
            int before = (ca + 5) % 6, after = (cb + 1) % 6;
            if (mine(Hex3.SideOf[before])) Joint(ca, before);
            if (mine(Hex3.SideOf[cb])) Joint(cb, after);
        }
    }
}

/// The part of the ground in sight (a box around where the screen's corners meet the ground), the eye, and how far from
/// the eye a metre still covers enough of the screen for a model's fine detail to show.
public readonly record struct View(float X0, float X1, float Z0, float Z1, Vector3 Eye, float Near)
{
    /// Whether a thing at p is near enough to the eye, for the screen, to want its detailed model.
    public bool Close(Vector3 p) => Vector3.DistanceSquared(p, Eye) < Near * Near;
    public bool Holds(float x, float z, float margin = 0) => x >= X0 - margin && x <= X1 + margin && z >= Z0 - margin && z <= Z1 + margin;
}

/// The whole ground, in chunks.
public sealed class Land
{
    public const int CH = 8;
    readonly Sight sight;
    State s => sight.s;
    readonly int cw, chh;
    readonly int[] sig;
    readonly Chunk[] chunks;
    public float WorldW => s.w * 2f;
    public float WorldH => s.h * Hex3.DZ;
    sealed class Chunk { public int ground = -1, water = -1; public List<PropCopy> props = new(); public bool dirty = true; public Vector3 mid; }

    public Land(Sight sight)
    {
        this.sight = sight;
        cw = (s.w + CH - 1) / CH; chh = (s.h + CH - 1) / CH;
        sig = new int[s.w * s.h];
        chunks = new Chunk[cw * chh];
        for (int k = 0; k < chunks.Length; k++)
        {
            int cx = k % cw, cy = k / cw;
            var a = Hex3.Centre(cx * CH, cy * CH); var b = Hex3.Centre(Math.Min(s.w, cx * CH + CH) - 1, Math.Min(s.h, cy * CH + CH) - 1);
            chunks[k] = new Chunk { mid = (a + b) / 2 };
        }
    }

    /// Builds again every chunk where something drawn has changed. Returns how many were built.
    public int Update()
    {
        // a tile's look depends on its neighbours (sides, shores, borders), so a change marks the chunks of the tile and around it
        for (int i = 0; i < sig.Length; i++)
        {
            int v = sight.Signature(i);
            if (v == sig[i]) continue;
            sig[i] = v;
            int x = i % s.w, y = i / s.w;
            Mark(x, y);
            for (int e = 0; e < 6; e++) { var (nx, ny) = Hex3.Neighbour(x, y, e); Mark(wrapX(s, nx), wrapY(s, ny)); }
        }
        int built = 0;
        var ground = new Mb(); var water = new Mb();
        for (int k = 0; k < chunks.Length; k++)
        {
            var ch = chunks[k];
            if (!ch.dirty) continue;
            ch.dirty = false; built++;
            if (ch.ground >= 0) Eng.DropMesh(ch.ground); if (ch.water >= 0) Eng.DropMesh(ch.water);
            ground.Clear(); water.Clear(); water.Jit = 0; ch.props.Clear();
            var tb = new TileBuilder(sight, ground, water, ch.props);
            int cx = k % cw, cy = k / cw;
            for (int y = cy * CH; y < Math.Min(s.h, cy * CH + CH); y++)
                for (int x = cx * CH; x < Math.Min(s.w, cx * CH + CH); x++) tb.Tile(x, y);
            ch.ground = ground.Upload(Surface.Solid, 0.9f);
            ch.water = water.Upload(Surface.Water, 0.1f);
        }
        return built;
    }
    /// Lets go of every chunk's meshes (a new match builds its own ground).
    public void Dispose()
    {
        foreach (var ch in chunks) { if (ch.ground >= 0) Eng.DropMesh(ch.ground); if (ch.water >= 0) Eng.DropMesh(ch.water); ch.ground = ch.water = -1; }
    }
    void Mark(int x, int y) => chunks[(y / CH) * cw + x / CH].dirty = true;

    /// The copy of a point nearest `near`, a whole number of worlds away (the world wraps both ways).
    public Vector3 Nearest(Vector3 p, Vector3 near)
    {
        float W = WorldW, H = WorldH;
        p.X += MathF.Round((near.X - p.X) / W) * W;
        p.Z += MathF.Round((near.Z - p.Z) / H) * H;
        return p;
    }

    /// Puts every chunk within `reach` of the point looked at (each where it is nearest), and its trees and rocks.
    public void Draw(View v, Props props)
    {
        float W = WorldW, H = WorldH, hx = CH + 1.5f, hz = CH * Hex3.DZ / 2 + 1.5f;
        Span<Copy> one = stackalloc Copy[1];
        foreach (var ch in chunks)
        {
            for (int oz = -1; oz <= 1; oz++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    var off = new Vector3(ox * W, 0, oz * H);
                    var mid = ch.mid + off;
                    if (mid.X + hx < v.X0 || mid.X - hx > v.X1 || mid.Z + hz < v.Z0 || mid.Z - hz > v.Z1) continue;
                    one[0] = Shapes.At(off.X, 0, off.Z);
                    if (ch.ground >= 0) Eng.Put(ch.ground, one);
                    if (ch.water >= 0) Eng.Put(ch.water, one);
                    props.Add(ch.props, off, v);
                }
        }
    }

    /// The veil: red where the player sees now, green where they have seen before; a few texels to a tile, the whole world across.
    public void Veil()
    {
        int W = s.w * 4, H = (int)MathF.Ceiling(WorldH * 2);
        var rg = new byte[W * H * 2];
        float sx = WorldW / W, sz = WorldH / H;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                var (tx, ty) = Hex3.At((x + 0.5f) * sx, (y + 0.5f) * sz);
                int i = idx(s, tx, ty);
                rg[(y * W + x) * 2] = (byte)(sight.Seen(i) ? 255 : 0);
                rg[(y * W + x) * 2 + 1] = (byte)(sight.Known(i) ? 255 : 0);   // never seen: the shader draws drifting cloud there
            }
        Eng.SetVeil(rg, W, H, 0, 0, WorldW, WorldH);
    }
}
