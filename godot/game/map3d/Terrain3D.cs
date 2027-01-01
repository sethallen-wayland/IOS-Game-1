// The ground of the 3D map: bevelled hex tiles at stepped heights, water, hills, peaks, rivers, roads, borders, cloud over the unknown.
// What stands on the ground (improvements, quarters, resources, ruins) is in Props3D.cs.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;
using static Meridian.Game.Map3D.Hex3;

namespace Meridian.Game.Map3D;

/// The small things scattered by the hundred, drawn as instances of one mesh each.
public enum Prop { Conifer, ConiferSnow, Broadleaf, Rock, Tuft, Cactus, Reed, Cloud, DeadTree,
    /// (the textured mood's own: see GrimFlora)
    Fern, Bush, TallGrass, Stump, Log, JungleTree, Pine, Birch, Snag, Count }
public sealed class PropList
{
    public readonly List<(Transform3D at, Color tint)>[] items = new List<(Transform3D, Color)>[(int)Prop.Count];
    public PropList() { for (int k = 0; k < items.Length; k++) items[k] = new(); }
    public void Add(Prop kind, Vector3 p, float yaw, float scale, Color tint, float squash = 1)
    {
        scale *= MapScale.Prop(kind);
        items[(int)kind].Add((new Transform3D(new Basis(Vector3.Up, yaw).Scaled(new Vector3(scale, scale * squash, scale)), p), tint));
    }
}

public sealed partial class TileBuilder
{
    readonly MapCtx c; readonly Kit k; readonly PropList props;
    State s => c.s;
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Color Hex(string h) => new Color(h);

    // per tile
    readonly List<(Vector3 p, float r)> keep = new();
    Rng g = new(0, 0);
    Vector3 pt; bool fog; Color fogMul = Colors.White;

    public TileBuilder(MapCtx ctx, Kit kit, PropList props) { c = ctx; k = kit; this.props = props; }

    bool Clear(Vector3 p, float d) { foreach (var q in keep) { float dx = p.X - q.p.X, dz = p.Z - q.p.Z; float rr = d + q.r; if (dx * dx + dz * dz < rr * rr) return false; } return true; }
    Vector3? Spot(float rmin, float rmax, float clear = 0.1f)
    {
        for (int t = 0; t < 10; t++)
        {
            float a = g.R(0, Mathf.Tau), r = Mathf.Sqrt(g.R(rmin * rmin, rmax * rmax));
            var p = pt + V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r * 0.92f);
            if (Clear(p, clear)) return p;
        }
        return null;
    }
    void AddProp(Prop kind, Vector3 p, float scale, Color? tint = null, float squash = 1)
    {
        var t = tint ?? Colors.White;
        if (fog) t = new Color(t.R * fogMul.R, t.G * fogMul.G, t.B * fogMul.B);
        props.Add(kind, p, g.R(0, Mathf.Tau), scale, t, squash);
    }

    /// The body of a tile: top, bevel, and sides as deep as the lower ground around it asks.
    void Body(Vector3 p, float y, Color top, Color side, Color soil, float[] nbTop, float lip = 0.1f, bool ground = false)
    {
        var m = k.S;
        float ri = R - lip, ro = R - 0.015f, bev = 0.07f;
        var up = V(0, y, 0); var o = p + V(0, y - 0.5f, 0);
        for (int n = 0; n < 6; n++)
        {
            Vector3 c0 = Cnr[n], c1 = Cnr[(n + 1) % 6];
            Vector3 i0 = p + up + c0 * (ri / R), i1 = p + up + c1 * (ri / R), o0 = p + c0 * (ro / R) + V(0, y - bev, 0), o1 = p + c1 * (ro / R) + V(0, y - bev, 0);
            m.Ground = ground ? 1 : 0;
            m.Tri(p + up, i0, i1, top, o);
            m.Quad(i0, i1, o1, o0, Pal.Lt(top, 0.16f), o);
            m.Ground = 0;
            float drop = y - nbTop[SideOf[n]];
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

    static Color TopColor(Tile t) => t.terrain switch
    {
        "plains" => Pal.Plains, "desert" => Pal.Desert, "tundra" => Pal.Tundra, "mountain" => t.volcano ? Pal.Basalt : Pal.Mtn, "glacier" => Pal.Glacier,
        _ => Pal.Grass,
    };
    /// The colour each school lends the land it has shaped (MatchScreen.SCHOOL_INK).
    public static Color ShapedInk(string school) => school switch
    {
        "life" => new Color(0.36f, 0.86f, 0.30f), "flame" => new Color(1f, 0.42f, 0.12f), "sight" => new Color(0.55f, 0.82f, 1f), _ => new Color(0.55f, 0.30f, 0.92f),
    };
    /// The colour of a land tile's open top.
    public static Color TopOf(Tile t)
    {
        bool mountain = t.terrain == "mountain";
        Color top = TopColor(t);
        if (isWoods(t) && t.terrain != "tundra" && t.terrain != "desert") top = t.feature == "jungle" ? Pal.Jungle : Pal.Forest;
        if (t.hills && !mountain) top = HillColor(t);
        if (t.feature == "marsh") top = Pal.Marsh;
        if (t.feature == "ashfield") top = t.hills ? Pal.Lt(Pal.Ash, 0.08f) : Pal.Ash;
        if (t.feature == "blightmoor") top = Pal.Blight;
        // land shaped by a realm's magic takes on its school's colour: the map shows whose power runs where
        if (t.shaped != null) top = top.Lerp(ShapedInk(t.shaped), t.shaped == "sight" ? 0.42f : t.shaped == "flame" ? 0.4f : 0.34f);
        return top;
    }
    static Color HillColor(Tile t) => t.terrain switch { "plains" => Pal.HillPlains, "desert" => Pal.HillDesert, "tundra" => Pal.HillTundra, _ => Pal.Hill };

    /// Everything on one tile. (tx, ty) need not be wrapped: the tile is built where those coordinates put it.
    public void Tile(int tx, int ty)
    {
        int i = idx(s, tx, ty);
        var p = Centre(tx, ty);
        var m = k.S;
        var nb = new int[6]; var nbTop = new float[6];
        for (int e = 0; e < 6; e++) { var (nx, ny) = MapRender.hexNeighbor(tx, ty, e); nb[e] = idx(s, nx, ny); nbTop[e] = c.Top(nb[e]); }
        g = new Rng(i % s.w, i / s.w);
        keep.Clear();
        k.Fog = false; k.Burnt = false; fog = false;

        if (!c.Known(i))
        {
            // the unknown: a dark slab, and cloud banked up where it meets known land
            bool edge = false; foreach (int n in nb) if (c.Known(n)) edge = true;
            Body(p, CloudY, ((tx + ty) & 1) != 0 ? Pal.UnknownA : Pal.UnknownB, Pal.UnknownSide, Pal.UnknownSoil, nbTop, 0.06f);
            if (edge)
            {
                pt = p + V(0, CloudY, 0);
                for (int e = 0; e < 6; e++)
                {
                    if (!c.Known(nb[e])) continue;
                    for (int q = 0; q < 2; q++)
                    {
                        var at = pt + Mid[e] * g.R(0.55f, 0.95f) + (Cnr[MapRender.EDGE[e][0]] - Cnr[MapRender.EDGE[e][1]]) * g.R(-0.4f, 0.4f);
                        AddProp(Prop.Cloud, at + V(0, g.R(0.0f, 0.1f), 0), g.R(0.4f, 0.62f), null, g.R(0.55f, 0.8f));
                    }
                }
                AddProp(Prop.Cloud, pt + V(g.R(-0.2f, 0.2f), 0, g.R(-0.2f, 0.2f)), g.R(0.5f, 0.7f), null, 0.6f);
            }
            return;
        }

        var t = s.tiles[i]; var md = Mood.Cur;
        fog = !c.Seen(i);
        k.Fog = fog; fogMul = fog ? md.VeilProps : Colors.White;
        bool veiled = c.Veiled(i);
        float y = TopY(t);
        pt = p + V(0, y, 0);
        var city = c.CityShown(i);
        int? owner = c.OwnerAt(i);

        if (Wet(t)) { Water(t, i, p, nb, nbTop, owner, veiled); k.Fog = false; return; }

        bool coastal = false; foreach (int n in nb) if (Wet(s.tiles[n]) && c.Known(n)) coastal = true;
        bool forest = isWoods(t), marsh = t.feature == "marsh", mountain = t.terrain == "mountain";
        Color top = TopOf(t);
        Color side = coastal ? Pal.Dk(Pal.Sand, 0.92f) : Pal.Dk(top, 0.8f);
        Color soil = t.terrain == "desert" ? Pal.SoilDesert : t.terrain == "tundra" || t.terrain == "glacier" ? Pal.SoilTundra : t.feature == "ashfield" ? Pal.AshD : mountain ? Pal.RockD : Pal.Soil;
        if (md.Textured) m.Mat = GrimTex.Ground(t);
        Body(p, y, top, side, soil, nbTop, ground: true);
        m.Mat = 0;

        // what must stay clear of scattered things: the middle (where units stand), rivers and roads, and whatever is built here
        bool built = city != null || (!veiled && (t.improvement != null || t.quarter != null)) || t.wonder != null || t.ruin || t.lair || c.QueuedAt(i) != null;
        keep.Add((pt, built ? 0.74f : 0.4f));
        bool resource = t.resource != null && c.v.lens.resources && resourceVisible(s, c.v.player, t);
        if (resource) keep.Add((pt + ResourceAt, 0.3f));
        if (t.river) Links(tx, ty, i, true, y, nb, nbTop);
        if (t.road) Links(tx, ty, i, false, y, nb, nbTop);
        if (t.river && t.road && city == null) Bridge(tx, ty, i, nb);

        if (city == null && !built && !mountain) Omens(t, i, forest, marsh, coastal);
        if (city == null) Scatter(t, i, built, forest, marsh, mountain);
        if (city == null && md.Models && coastal) GrimShore(t, i, nb, built);
        if (city == null) Joins(t, i, nb, forest, mountain);
        if (owner != null && c.v.lens.borders) Border(i, p, y, nb, owner.Value, false);

        // Potential Graphic Change: what people built on the land, in the textured mood
        string? ownRace = owner is int ow && ow >= 0 && ow < s.players.Count ? s.players[ow].race : null;
        if (md.Textured) { m.Mat = GrimTex.Dirt; MB.MatMap = GrimTex.Works(ownRace, ownRace != null ? Pal.Team(Palette.Player(ownRace)) : Colors.White); MB.FloorSwap = GrimTex.Floors(ownRace, city == null && (t.quarter != null || t.wonder != null)); }
        try {
        if (city == null)
        {
            if (t.wonder != null) WonderAt(t.wonder, owner, false);
            else if (!veiled && t.quarter != null && owner != null) Quarter(t, owner.Value);
            else if (c.QueuedAt(i) is { } wq && wq.type.StartsWith("wonder:")) WonderAt(wq.type[7..], wq.owner, true);
            else if (c.QueuedAt(i) is { } qd) QuarterWorks(qd.type, qd.owner);
            else if (!veiled && t.improvement != null) Improvement(t, i, owner);
            if (t.ruin) Ruin(); else if (t.lair) Lair();
            if (resource) Resource(t.resource!, false);
        }
        } finally { m.Mat = 0; MB.MatMap = null; MB.FloorSwap = null; }
        k.Fog = false; k.Burnt = false;
    }

    /// Where on a tile its resource is shown: toward the north-east corner, clear of the middle.
    public static readonly Vector3 ResourceAt = new Vector3(0.5f, 0, -0.46f);

    void Water(Tile t, int i, Vector3 p, int[] nb, float[] nbTop, int? owner, bool veiled)
    {
        var m = k.S;
        bool deep = t.terrain == "ocean" || t.terrain == "packice"; float bed = deep ? -0.62f : -0.36f;
        var bedTop = new float[6]; for (int e = 0; e < 6; e++) bedTop[e] = c.Known(nb[e]) && Wet(s.tiles[nb[e]]) ? (s.tiles[nb[e]].terrain is "ocean" or "packice" ? -0.62f : -0.36f) : 0;
        Body(p, bed, deep ? Pal.Deep : Pal.Sand, deep ? Pal.Dk(Pal.Deep, 0.85f) : Pal.Dk(Pal.Sand, 0.85f), Pal.SoilD, bedTop);
        var md = Mood.Cur; var wc = md.Raw(deep ? md.WaterDeep : md.WaterShallow);
        var wp = p + V(0, WaterY, 0); var below = wp - V(0, 1, 0);
        for (int n = 0; n < 6; n++)
        {
            Vector3 e0 = Cnr[n], e1 = Cnr[(n + 1) % 6];
            k.W.Tri(wp, wp + e0, wp + e1, wc, below);
            int e = SideOf[n];
            if (!c.Known(nb[e])) continue;
            if (!Wet(s.tiles[nb[e]]))
            {
                // surf along the shore
                m.Quad(wp + e0 * 0.99f + V(0, 0.008f, 0), wp + e1 * 0.99f + V(0, 0.008f, 0), wp + e1 * 0.9f + V(0, 0.008f, 0), wp + e0 * 0.9f + V(0, 0.008f, 0), Pal.Surf, below);
                k.W.Quad(wp + e0 * 0.9f + V(0, 0.006f, 0), wp + e1 * 0.9f + V(0, 0.006f, 0), wp + e1 * 0.78f + V(0, 0.006f, 0), wp + e0 * 0.78f + V(0, 0.006f, 0), md.Raw(md.SurfWash), below);
            }
        }
        // a few ripples, clear of the middle
        for (int q = 0; q < 3; q++)
        {
            var at = wp + V(g.R(-0.7f, 0.7f), 0.006f, g.R(-0.7f, 0.7f)); float l = g.R(0.15f, 0.3f);
            if (at.DistanceTo(wp) < 0.5f) continue;
            k.W.Quad(at + V(-l, 0, -0.012f), at + V(l, 0, -0.012f), at + V(l, 0, 0.012f), at + V(-l, 0, 0.012f), md.Raw(new Color(md.Ripple.R, md.Ripple.G, md.Ripple.B, md.Ripple.A * (deep ? 0.3f : 0.45f))), below);
        }
        pt = wp;
        if (t.terrain == "packice") PackIce(wp);
        if (t.feature == "reef") Reef(wp);
        bool built = !veiled && (t.improvement != null || t.quarter != null);
        if (!deep && !built && t.resource == null && g.F() < 0.14f)
        {
            var at = p + V(g.R(-0.5f, 0.5f), WaterY - 0.09f, g.R(-0.6f, -0.3f));
            m.Blob(at + V(0, 0.06f, 0), V(0.17f, 0.11f, 0.14f), Pal.Rock.Lerp(Pal.RockD, g.F()), 5, 3, 0.28f, g.I(9999));
            m.Blob(at + V(0.2f, 0.04f, 0.08f), V(0.1f, 0.07f, 0.08f), Pal.RockD, 5, 3, 0.28f, g.I(9999));
        }
        if (owner != null && c.v.lens.borders) Border(i, p, WaterY, nb, owner.Value, true);
        if (!veiled && t.quarter != null && owner != null) Quarter(t, owner.Value);
        else if (c.QueuedAt(i) is { } qd) QuarterWorks(qd.type, qd.owner);
        else if (!veiled && t.improvement != null) Improvement(t, i, owner);
        if (t.resource != null && c.v.lens.resources && resourceVisible(s, c.v.player, t)) Resource(t.resource, true);
    }

    static readonly int[] Opp = { 5, 4, 3, 2, 1, 0 };
    static int Axis(int e) => e < 3 ? e : 5 - e;
    int Run(int i, int e) { int k = 0; for (int at = i; k < 6; k++) { at = neighbors(s, at)[e]; if (s.tiles[at].terrain != "mountain") break; } return k; }
    /// The axis (0 NW–SE, 1 NE–SW, 2 W–E) a mountain's ridge runs along: the one with the longest unbroken run of mountains through it; -1 if it stands alone.
    int RidgeAxis(int i)
    {
        // any axis with a mountain on it may be chosen, the longer runs more often: ranges wander and fork rather than run straight
        float best = 0; int pick = -1;
        for (int a = 0; a < 3; a++) { int l = Run(i, a) + Run(i, Opp[a]); if (l == 0) continue; float w = (0.6f + 0.2f * l) * (0.25f + MB.Hash(i, a, 91)); if (w > best) { best = w; pick = a; } }
        return pick;
    }

    /// Mountains next to mountains join into a range, and woods next to woods into one wood: a lower peak, or a stand of trees,
    /// on the shared edge. Each edge belongs to one of its two tiles (the one it lies east or south of), so it is drawn once.
    void Joins(Tile t, int i, int[] nb, bool forest, bool mountain)
    {
        if (!mountain && !forest) return;
        var md = Mood.Cur;
        for (int e = 3; e < 6; e++)
        {
            int n = nb[e]; if (!c.Known(n)) continue;
            var o = s.tiles[n]; if (Wet(o) || c.CityShown(n) != null) continue;
            var mid = pt + Mid[e]; var along = (Cnr[MapRender.EDGE[e][0]] - Cnr[MapRender.EDGE[e][1]]).Normalized();
            if (mountain && o.terrain == "mountain")
            {
                // ranges run in lines: each mountain picks the axis its longest run of mountains lies on, and joins along that only
                if (RidgeAxis(i) != Axis(e) && RidgeAxis(n) != Axis(e)) continue;
                bool cold = t.terrain == "tundra" || o.terrain == "tundra";
                foreach (int q in neighbors(s, i)) if (s.tiles[q].terrain == "tundra") cold = true;
                var bc = cold ? Pal.PeakFootCold : Pal.PeakFoot;
                var low = V(0, -0.02f, 0); float bend = g.R(-0.3f, 0.3f);
                switch ((int)(MB.Hash(i, e, 92) * 4))
                {
                    case 0: // a crest of three, bowed to one side
                        Peak(mid + along * bend + low, 0.5f, g.R(0.85f, 1.1f), cold || g.F() < 0.3f, bc);
                        Peak(mid - Mid[e] * 0.48f + along * bend * 0.5f + low, 0.5f, g.R(1.1f, 1.4f), cold || g.F() < 0.5f, bc);
                        Peak(mid + Mid[e] * 0.48f + along * bend * 0.5f + low, 0.5f, g.R(1.1f, 1.4f), cold || g.F() < 0.5f, bc);
                        break;
                    case 1: // one broad shoulder
                        Peak(mid + along * bend + low, 0.8f, g.R(1.0f, 1.3f), cold || g.F() < 0.4f, bc);
                        break;
                    case 2: // a pair of teeth, off the line
                        Peak(mid + along * (bend + 0.3f) - Mid[e] * 0.2f + low, 0.42f, g.R(1.2f, 1.6f), cold || g.F() < 0.5f, bc);
                        Peak(mid + along * (bend - 0.3f) + Mid[e] * 0.25f + low, 0.5f, g.R(0.8f, 1.1f), cold, bc);
                        break;
                    default: // a low wall of tumbled rock
                        for (int q = -1; q <= 1; q++)
                        {
                            float sz = g.R(0.32f, 0.46f);
                            k.S.Blob(mid + Mid[e] * (0.42f * q) + along * (bend + g.R(-0.15f, 0.15f)) + V(0, sz * 0.5f, 0), V(sz, sz * g.R(0.9f, 1.4f), sz * 0.9f), Pal.Rock.Lerp(Pal.RockD, g.F() * 0.7f), 6, 3, 0.3f, g.I(9999));
                        }
                        break;
                }
            }
            else if (forest && isWoods(o) && !mountain && o.terrain != "mountain")
            {
                float lift = Mathf.Max(TopY(o) - TopY(t), 0);
                for (int q = 0; q < 2; q++)
                {
                    var at = mid + along * (-0.27f + 0.54f * q + g.R(-0.12f, 0.12f)) + Mid[e] * g.R(-0.1f, 0.1f) + V(0, lift, 0);
                    float f = g.F(), sc = g.R(0.6f, 0.85f);
                    if (!Clear(at, 0.1f)) continue;
                    // (kept low on the two southern edges: they stand in front of this tile's middle, where its unit is)
                    float low = e == 3 ? 0.9f : 0.74f;
                    bool tundra = t.terrain == "tundra" || o.terrain == "tundra";
                    bool dead = md.DeadTrees > 0 && MB.Hash(i, 30 + e * 4 + q, 61) < md.DeadTrees * (tundra ? 0.6f : 1);
                    if (dead) AddProp(Prop.DeadTree, at, sc * low * 1.05f);
                    else if (t.feature == "jungle") AddProp(Prop.Broadleaf, at, sc * 1.05f * low, JungleLeaf());
                    else if (tundra) AddProp(Prop.ConiferSnow, at, sc * low);
                    else if (f < 0.55f) AddProp(Prop.Conifer, at, sc * low, Leaf(0.1f));
                    else AddProp(Prop.Broadleaf, at, sc * 0.85f * low, f > 0.93f ? md.AutumnTint : Leaf(0.14f));
                }
            }
        }
    }

    /// Pale stone of land shaped to Sight: it catches the light.
    static readonly Color SightStone = new(0.8f, 0.92f, 1.15f);
    /// Marks of a school on land shaped to it, where the ground itself does not show it:
    /// Sight raises pale standing stones (one beside a farm or mine), Shadow leaves bare snags on open ground.
    void ShapedMarks(Tile t, bool built)
    {
        if (t.shaped == null) return;
        if (t.shaped == "sight")
            for (int q = 0; q < (built ? 1 : 3); q++) { var sp = built ? Spot(0.76f, 0.9f, 0.08f) : Spot(0.3f, 0.8f, 0.12f); if (sp.HasValue) AddProp(Prop.Rock, sp.Value, g.R(0.2f, 0.26f), SightStone, 2.0f); }
        else if (t.shaped == "shadow" && !built)
            for (int q = 0; q < 2; q++) { var sp = Spot(0.35f, 0.85f, 0.14f); if (sp.HasValue) AddProp(g.F() < 0.5f ? Prop.Snag : Prop.DeadTree, sp.Value, g.R(0.45f, 0.65f)); }
    }

    void Scatter(Tile t, int i, bool built, bool forest, bool marsh, bool mountain)
    {
        var m = k.S; var md = Mood.Cur;
        if (!mountain) ShapedMarks(t, built);
        if (mountain && t.volcano)
        {
            Volcano();
            for (int q = 0; q < 2; q++) AddProp(Prop.Rock, pt + V(g.R(-0.7f, 0.7f), 0, g.R(0.55f, 0.8f)), g.R(0.08f, 0.15f), Pal.Basalt);
            return;
        }
        if (mountain)
        {
            bool cold = false; foreach (int n in neighbors(s, i)) if (s.tiles[n].terrain == "tundra") cold = true;
            var bc = cold ? Pal.PeakFootCold : Pal.PeakFoot;
            var low = V(0, -0.02f, 0);
            switch ((int)(MB.Hash(i, 4, 93) * 5))
            {
                case 0: // one great peak with two spurs
                    Peak(pt + V(g.R(-0.1f, 0.1f), -0.02f, -0.12f), 0.72f, g.R(1.35f, 1.8f), true, bc);
                    Peak(pt + V(-0.48f, -0.02f, 0.36f), 0.42f, g.R(0.7f, 1.0f), cold || g.F() < 0.4f, bc);
                    Peak(pt + V(0.5f, -0.02f, 0.3f), 0.4f, g.R(0.6f, 0.9f), cold, bc);
                    break;
                case 1: // twin summits
                {
                    float a = g.R(-0.5f, 0.5f); var d = V(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.36f;
                    Peak(pt - d + V(0, 0, -0.08f) + low, 0.58f, g.R(1.3f, 1.65f), true, bc);
                    Peak(pt + d + V(0, 0, -0.08f) + low, 0.55f, g.R(1.05f, 1.4f), cold || g.F() < 0.6f, bc);
                    Peak(pt + V(g.R(-0.3f, 0.3f), -0.02f, 0.5f), 0.34f, g.R(0.5f, 0.75f), cold, bc);
                    break;
                }
                case 2: // a broad massif
                    Peak(pt + V(g.R(-0.08f, 0.08f), -0.02f, -0.05f), 0.92f, g.R(1.05f, 1.3f), cold || g.F() < 0.5f, bc);
                    for (int q = 0; q < 3; q++) { float a = q * 2.1f + g.R(0, 1.2f); Peak(pt + V(Mathf.Cos(a) * 0.6f, -0.02f, Mathf.Sin(a) * 0.55f), 0.34f, g.R(0.6f, 0.95f), cold, bc); }
                    break;
                case 3: // a lone spire over scree
                    Peak(pt + V(g.R(-0.15f, 0.15f), -0.02f, -0.1f), 0.5f, g.R(1.9f, 2.3f), true, bc);
                    Peak(pt + V(g.R(-0.1f, 0.1f), -0.02f, 0.05f), 0.8f, g.R(0.55f, 0.75f), cold, bc);
                    for (int q = 0; q < 3; q++) { float sz = g.R(0.16f, 0.26f); m.Blob(pt + V(g.R(-0.65f, 0.65f), sz * 0.4f, g.R(0.25f, 0.65f)), V(sz, sz * 0.8f, sz), Pal.Rock.Lerp(Pal.RockD, g.F()), 5, 3, 0.3f, g.I(9999)); }
                    break;
                default: // a row of teeth
                {
                    float a = g.R(-0.9f, 0.9f); var d = V(Mathf.Cos(a), 0, Mathf.Sin(a));
                    for (int q = -1; q <= 1; q++) Peak(pt + d * (0.46f * q) + V(g.R(-0.08f, 0.08f), -0.02f, g.R(-0.14f, 0.02f)), q == 0 ? 0.5f : 0.42f, q == 0 ? g.R(1.3f, 1.7f) : g.R(0.9f, 1.25f), q == 0 || cold || g.F() < 0.4f, bc);
                    break;
                }
            }
            for (int q = 0; q < 2; q++) AddProp(Prop.Rock, pt + V(g.R(-0.7f, 0.7f), 0, g.R(0.55f, 0.8f)), g.R(0.08f, 0.15f));
            if (md.Models && !built) GrimMountainFoot(cold, i);
            return;
        }
        if (t.hills && md.Models) GrimHills(t, built);
        else if (t.hills)
        {
            var hc = t.feature == "ashfield" ? Pal.Lt(Pal.Ash, 0.06f) : t.feature == "blightmoor" ? Pal.Blight : HillColor(t);
            for (int q = 0; q < 3; q++)
            {
                float a = q * 2.1f + g.R(0, 1); float rr = built ? 0.78f : q == 0 ? 0.52f : 0.62f; var at = pt + V(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr * 0.9f);
                float sz = built ? 0.26f : q == 0 ? 0.46f : 0.36f;
                if (!Clear(at, sz * 0.35f)) continue;
                m.Blob(at, V(sz, sz * 0.5f, sz * 0.9f), hc, 7, 3, 0.12f, g.I(99), Pal.Lt(hc, 0.14f), true);
                if (g.F() < 0.5f) AddProp(Prop.Rock, at + V(sz * 0.5f, sz * 0.2f, sz * 0.3f), 0.1f);
            }
        }
        int trees = 0;
        if (forest && md.Models) trees = GrimWood(t, i, built);
        else if (forest)
        {
            int want = built ? 5 : t.feature == "jungle" ? 12 : 9; var placed = new List<Vector3>();
            for (int q = 0; q < want * 5 && placed.Count < want; q++)
            {
                var sp = Spot(0.42f, 0.92f, 0.12f); if (!sp.HasValue) continue;
                // a glade at the front of the tile, so that whoever stands in the wood can be seen
                var rel = sp.Value - pt; if (rel.Z > -0.2f && Mathf.Abs(rel.X) < 0.56f) continue;
                float low = rel.Z < -0.5f ? 0.74f : 1; // the far rim stands before the next tile north: shorter there, so its unit shows
                bool near = false; foreach (var o in placed) if (o.DistanceTo(sp.Value) < (t.feature == "jungle" ? 0.24f : 0.3f)) near = true;
                if (near) continue;
                placed.Add(sp.Value);
                float f = g.F();
                // (which trees are dead is drawn from the place, not from the tile's own run of numbers: the wood stands the same in every mood)
                bool dead = md.DeadTrees > 0 && MB.Hash(i, placed.Count, 61) < md.DeadTrees * (t.terrain == "tundra" ? 0.6f : 1);
                if (dead) { float sc = t.terrain == "tundra" ? g.R(0.6f, 0.9f) : f < 0.55f ? g.R(0.62f, 0.95f) : g.R(0.55f, 0.75f); g.F(); AddProp(Prop.DeadTree, sp.Value, sc * low * 1.05f); }
                // jungle: broad dark crowns, bigger than any wood's
                else if (t.feature == "jungle") AddProp(Prop.Broadleaf, sp.Value, g.R(0.72f, 0.98f) * low, JungleLeaf());
                else if (t.terrain == "tundra") AddProp(Prop.ConiferSnow, sp.Value, g.R(0.6f, 0.9f) * low);
                else if (f < 0.55f) AddProp(Prop.Conifer, sp.Value, g.R(0.62f, 0.95f) * low, Leaf(0.1f));
                else AddProp(Prop.Broadleaf, sp.Value, g.R(0.55f, 0.75f) * low, f > 0.93f ? md.AutumnTint : Leaf(0.14f));
            }
            trees = placed.Count;
        }
        // the biomes that replace a terrain's own scatter
        if (t.feature == "ashfield") { Ashfield(built); return; }
        if (t.feature == "blightmoor") { Blightmoor(built); return; }
        if (t.feature == "oasis") { Oasis(built); return; }
        if (md.Models)
        {
            if (t.terrain == "desert") { GrimDesert(t, i, built); return; }
            if (t.terrain == "tundra") { GrimTundra(t, forest, built); if (marsh) GrimMarsh(); return; }
            if ((t.terrain == "grassland" || t.terrain == "plains") && !marsh) GrimMeadow(t, forest, built);
            if (marsh) { GrimMarsh(); return; }
        }
        switch (t.terrain)
        {
            case "glacier":
            {
                // ice blocks and blue crevasses
                for (int q = 0; q < 4; q++) { var sp = Spot(0.25f, 0.8f, 0.16f); if (sp.HasValue) m.Blob(sp.Value, V(g.R(0.16f, 0.3f), g.R(0.1f, 0.22f), g.R(0.14f, 0.26f)), Pal.Ice, 5, 3, 0.25f, g.I(999), Pal.Lt(Pal.Ice, 0.3f)); }
                for (int q = 0; q < 2; q++)
                {
                    float a = g.R(0, Mathf.Tau), l = g.R(0.25f, 0.4f); var at = pt + V(g.R(-0.4f, 0.4f), 0.008f, g.R(-0.5f, 0.3f));
                    var d = V(Mathf.Cos(a), 0, Mathf.Sin(a)) * l; var w = V(-Mathf.Sin(a), 0, Mathf.Cos(a)) * 0.03f;
                    m.Quad(at - d - w, at + d - w, at + d + w, at - d + w, Pal.GlacierD);
                }
                break;
            }
            case "grassland":
            case "plains":
            {
                var tc = marsh ? md.TuftMarsh : t.terrain == "grassland" ? md.TuftGrass : md.TuftPlains;
                // grass that has died, in pale patches
                bool pale = md.DeadGrassShare > 0 && t.terrain == "grassland" && !marsh && !forest && MB.Hash(i, 3, 71) < md.DeadGrassShare;
                if (pale)
                {
                    var x = new Rng(i, 71); tc = md.DeadGrass;
                    for (int q = 0; q < 3; q++) { float a = x.R(0, Mathf.Tau), r = x.R(0.25f, 0.6f); m.Disc(pt + V(Mathf.Cos(a) * r, 0.006f + 0.002f * q, Mathf.Sin(a) * r * 0.9f), x.R(0.26f, 0.42f), 7, Pal.DeadGrass.Lerp(Pal.Grass, x.R(0.1f, 0.4f)), x.R(0, 3), x.R(0.6f, 0.9f)); }
                }
                for (int q = 0; q < (forest ? 3 : 7); q++) { var sp = Spot(0, 0.86f, 0.03f); if (sp.HasValue) AddProp(Prop.Tuft, sp.Value, g.R(1f, 1.6f), tc); }
                if (!forest && !marsh && !built && g.F() < 0.42f)
                {
                    var sp = Spot(0.5f, 0.82f, 0.14f);
                    if (sp.HasValue) { if (t.terrain == "grassland") AddProp(pale ? Prop.DeadTree : Prop.Broadleaf, sp.Value, g.R(0.45f, 0.6f), g.F() < 0.2f ? (pale ? Colors.White : md.AutumnTint) : pale ? LeafNone() : Leaf(0.14f)); else m.Blob(sp.Value + V(0, 0.05f, 0), V(0.12f, 0.09f, 0.11f), Pal.Bush, 5, 3, 0.2f, g.I(99)); }
                }
                if (g.F() < 0.4f) { var sp = Spot(0.45f, 0.82f, 0.08f); if (sp.HasValue) AddProp(Prop.Rock, sp.Value, g.R(0.06f, 0.11f)); }
                if (t.terrain == "plains" && !forest && !marsh && !t.hills) for (int q = 0; q < 2; q++) { var sp = Spot(0.3f, 0.75f, 0.2f); if (sp.HasValue) m.Blob(sp.Value, V(0.3f, 0.03f, 0.2f), Pal.Lt(Pal.Plains, 0.06f), 6, 2, 0.2f, g.I(99), null, true); }
                break;
            }
            case "desert":
            {
                if (!t.hills) for (int q = 0; q < 3; q++) { var sp = Spot(0.3f, 0.72f, 0.22f); if (sp.HasValue) m.Blob(sp.Value, V(g.R(0.3f, 0.48f), g.R(0.06f, 0.1f), g.R(0.2f, 0.3f)), Pal.Lt(Pal.Desert, 0.1f), 7, 2, 0.15f, g.I(99), Pal.Lt(Pal.Desert, 0.2f), true); }
                for (int q = 0; q < 2; q++)
                {
                    var sp = Spot(0.45f, 0.82f, 0.1f); if (!sp.HasValue) continue;
                    if (g.F() < 0.55f) AddProp(Prop.Cactus, sp.Value, g.R(0.8f, 1.2f)); else AddProp(Prop.Rock, sp.Value, g.R(0.1f, 0.17f), md.DesertRockTint);
                }
                break;
            }
            case "tundra":
            {
                for (int q = 0; q < 3; q++) { var sp = Spot(0.2f, 0.75f, 0.2f); if (sp.HasValue) m.Blob(sp.Value, V(g.R(0.2f, 0.4f), 0.05f, g.R(0.15f, 0.3f)), Pal.SnowDrift, 6, 2, 0.2f, g.I(99), null, true); }
                if (!forest && !built) for (int q = 0; q < 2; q++) { var sp = Spot(0.5f, 0.82f, 0.12f); if (sp.HasValue) { if (g.F() < 0.35f) AddProp(Prop.ConiferSnow, sp.Value, g.R(0.45f, 0.7f)); else AddProp(Prop.Rock, sp.Value, g.R(0.1f, 0.16f), md.TundraRockTint); } }
                for (int q = 0; q < 4; q++) { var sp = Spot(0, 0.85f, 0.03f); if (sp.HasValue) AddProp(Prop.Tuft, sp.Value, 1.2f, md.TuftTundra); }
                break;
            }
        }
        if (marsh)
        {
            // pools and reeds
            for (int q = 0; q < 3; q++)
            {
                var sp = Spot(0.3f, 0.75f, 0.2f); if (!sp.HasValue) continue;
                float r = g.R(0.2f, 0.34f);
                m.Disc(sp.Value + V(0, 0.008f, 0), r * 1.2f, 7, Pal.MarshRim, g.R(0, 3), 0.75f);
                m.Disc(sp.Value + V(0, 0.014f, 0), r, 7, Pal.MarshPool, g.R(0, 3), 0.72f);
                k.G.Disc(sp.Value + V(r * 0.2f, 0.018f, -r * 0.1f), r * 0.3f, 5, Pal.MarshGlint, 0, 0.5f);
                for (int z = 0; z < 3; z++) AddProp(Prop.Reed, sp.Value + V(g.R(-1, 1) * r, 0, g.R(-1, 1) * r * 0.7f), g.R(0.8f, 1.3f));
            }
        }
    }
    Color JungleLeaf() { float f = g.R(-0.06f, 0.06f); return new Color(0.34f + f, 0.56f + f, 0.36f + f); }

    /// A cone of black rock with a glowing crater, lava down one flank and smoke above.
    void Volcano()
    {
        var m = k.S;
        int n = 9; float r0 = 0.88f, r1 = 0.3f, h = 1.25f;
        var o = pt + V(0, h * 0.3f, 0);
        var low = new Vector3[n]; var high = new Vector3[n];
        for (int j = 0; j < n; j++)
        {
            float a = Mathf.Tau * j / n + g.R(-0.1f, 0.1f);
            low[j] = pt + V(Mathf.Cos(a) * r0 * g.R(0.9f, 1.08f), -0.02f, Mathf.Sin(a) * r0 * 0.92f * g.R(0.9f, 1.08f));
            high[j] = pt + V(Mathf.Cos(a) * r1 * g.R(0.9f, 1.1f), h * g.R(0.94f, 1.04f), Mathf.Sin(a) * r1 * g.R(0.9f, 1.1f));
        }
        var crater = pt + V(0, h * 0.86f, 0);
        for (int j = 0; j < n; j++)
        {
            int j2 = (j + 1) % n;
            m.Quad(low[j], low[j2], high[j2], high[j], (j & 1) == 0 ? Pal.Basalt : Pal.BasaltD, o);
            m.Tri(high[j], high[j2], crater, Pal.BasaltD, o);
        }
        // the fire in the crater, and a tongue of lava down the near side
        k.G.Disc(crater + V(0, 0.03f, 0), r1 * 0.78f, 7, Pal.Lava, 0, 1);
        int side = 2 + g.I(3);
        k.G.Rod(high[side] + V(0, -0.02f, 0), low[side].Lerp(high[side], 0.15f), 0.05f, 0.08f, Pal.Lava, 4);
        // smoke
        for (int q = 0; q < 3; q++) AddProp(Prop.Cloud, crater + V(g.R(-0.1f, 0.25f) + q * 0.12f, 0.25f + q * 0.28f, g.R(-0.1f, 0.1f)), 0.22f + q * 0.1f, new Color(0.78f, 0.74f, 0.74f), 0.7f);
    }
    /// Grey ash: dark rocks and embers that still glow.
    void Ashfield(bool built)
    {
        var m = k.S;
        for (int q = 0; q < (built ? 2 : 4); q++) { var sp = Spot(0.35f, 0.85f, 0.1f); if (sp.HasValue) m.Blob(sp.Value + V(0, 0.04f, 0), V(g.R(0.08f, 0.16f), g.R(0.06f, 0.1f), g.R(0.08f, 0.14f)), Pal.BasaltD.Lerp(Pal.AshD, g.F()), 5, 3, 0.3f, g.I(999)); }
        for (int q = 0; q < 5; q++) { var sp = Spot(0.2f, 0.85f, 0.04f); if (sp.HasValue) k.G.Disc(sp.Value + V(0, 0.01f, 0), g.R(0.025f, 0.045f), 5, Pal.Ember, g.R(0, 3), 1); }
    }
    /// Grey-violet moor: dead trees, withered tufts, and a sickly light in the hollows.
    void Blightmoor(bool built)
    {
        if (!built) for (int q = 0; q < 3; q++) { var sp = Spot(0.45f, 0.85f, 0.14f); if (sp.HasValue) AddProp(Prop.DeadTree, sp.Value, g.R(0.5f, 0.75f)); }
        for (int q = 0; q < 5; q++) { var sp = Spot(0, 0.85f, 0.03f); if (sp.HasValue) AddProp(Prop.Tuft, sp.Value, g.R(1f, 1.4f), new Color(0.55f, 0.48f, 0.6f)); }
        for (int q = 0; q < 2; q++) { var sp = Spot(0.3f, 0.8f, 0.12f); if (sp.HasValue) { k.S.Disc(sp.Value + V(0, 0.008f, 0), g.R(0.14f, 0.22f), 7, Pal.BlightD, g.R(0, 3), 0.75f); k.G.Disc(sp.Value + V(0, 0.014f, 0), 0.05f, 5, Pal.BlightGlow, 0, 1); } }
    }
    /// A pool ringed with green, and palms leaning over it.
    void Oasis(bool built)
    {
        var m = k.S;
        var at = pt + V(g.R(-0.15f, 0.15f), 0, g.R(-0.35f, -0.15f));
        m.Disc(at + V(0, 0.006f, 0), 0.5f, 9, Pal.Grass, g.R(0, 3), 0.7f);
        m.Disc(at + V(0, 0.012f, 0), 0.36f, 9, Pal.Oasis, g.R(0, 3), 0.68f);
        k.G.Disc(at + V(0.08f, 0.016f, -0.05f), 0.08f, 5, Pal.MarshGlint, 0, 0.5f);
        for (int q = 0; q < (built ? 2 : 4); q++)
        {
            float a = q * 1.7f + g.R(0, 0.8f); var foot = at + V(Mathf.Cos(a) * 0.5f, 0, Mathf.Sin(a) * 0.42f);
            if (!Clear(foot, 0.05f)) continue;
            var top = foot + V(Mathf.Cos(a) * -0.12f, g.R(0.5f, 0.68f), Mathf.Sin(a) * -0.1f);
            m.Rod(foot, top, 0.035f, 0.025f, Pal.Trunk, 4);
            for (int f = 0; f < 5; f++)
            {
                float fa = f * Mathf.Tau / 5 + g.R(0, 0.5f); var tip = top + V(Mathf.Cos(fa) * 0.26f, -0.12f, Mathf.Sin(fa) * 0.26f);
                var side = V(-Mathf.Sin(fa), 0, Mathf.Cos(fa)) * 0.07f; var mid = top.Lerp(tip, 0.5f) + V(0, 0.05f, 0);
                m.Tri2(top + V(0, 0.02f, 0), mid + side, tip, Pal.Palm);
                m.Tri2(top + V(0, 0.02f, 0), tip, mid - side, Pal.Lt(Pal.Palm, 0.12f));
            }
        }
        for (int q = 0; q < 3; q++) { var sp = Spot(0.3f, 0.8f, 0.08f); if (sp.HasValue) AddProp(Prop.Reed, sp.Value, g.R(0.7f, 1.0f)); }
    }
    /// Floes of ice crowding the water.
    void PackIce(Vector3 wp)
    {
        var m = k.S;
        for (int q = 0; q < 7; q++)
        {
            var at = wp + V(g.R(-0.6f, 0.6f), 0.0f, g.R(-0.6f, 0.6f));
            m.Disc(at + V(0, 0.01f, 0), g.R(0.18f, 0.34f), 5 + g.I(3), Pal.Ice, g.R(0, 3), g.R(0.7f, 0.95f));
            if (g.F() < 0.5f) m.Blob(at + V(0, 0.02f, 0), V(g.R(0.08f, 0.16f), g.R(0.04f, 0.08f), g.R(0.08f, 0.14f)), Pal.Ice, 5, 2, 0.25f, g.I(999), Pal.Lt(Pal.GlacierD, 0.5f), true);
        }
    }
    /// Coral just breaking the surface.
    void Reef(Vector3 wp)
    {
        var m = k.S;
        for (int q = 0; q < 10; q++)
        {
            var at = wp + V(g.R(-0.68f, 0.68f), 0.0f, g.R(-0.68f, 0.68f));
            if (at.DistanceTo(wp) < 0.32f) continue;
            float f = g.F(); var col = f < 0.4f ? Pal.Coral : f < 0.75f ? Pal.Coral2 : Pal.Coral3;
            m.Blob(at, V(g.R(0.1f, 0.17f), g.R(0.05f, 0.09f), g.R(0.09f, 0.15f)), col, 6, 2, 0.3f, g.I(999), Pal.Lt(col, 0.2f), true);
        }
    }

    Color Leaf(float spread) { float f = g.R(-spread, spread) * Mood.Cur.LeafSpread; return new Color(1 + f, 1 + f * 0.5f, 1 - f); }
    Color LeafNone() { g.F(); return Colors.White; }

    void Peak(Vector3 b, float r, float h, bool snowCap, Color baseCol)
    {
        var m = k.S; var md = Mood.Cur; float jag = md.Jagged;
        int was = m.Mat; var wasMap = MB.MatMap;
        if (md.Textured) { m.Mat = GrimTex.Rock; MB.MatMap = new[] { (Pal.Snow, GrimTex.Snow) }; }
        try { if (md.Models) GrimPeak(m, b, r, h, snowCap, baseCol); else PeakBody(m, md, jag, b, r, h, snowCap, baseCol); } finally { m.Mat = was; MB.MatMap = wasMap; }
    }
    /// Potential Graphic Change: a craggier mountain for the textured mood: more faces, a ridged summit, buttresses of rock at
    /// its foot and snow lying on the upper ledges.
    void GrimPeak(MB m, Vector3 b, float r, float h, bool snowCap, Color baseCol)
    {
        var x = new Rng((int)(b.X * 41) + 3, (int)(b.Z * 43) + 5);
        h *= 1.25f; int n = 11;
        float[] fy = { 0, 0.2f, 0.42f, 0.62f, 0.8f, 0.92f }; float[] fr = { 1, 0.78f, 0.56f, 0.38f, 0.22f, 0.1f };
        var apexOff = V(x.R(-0.2f, 0.2f) * r, 0, x.R(-0.2f, 0.2f) * r);
        int R = fy.Length; var rings = new Vector3[R, n];
        for (int a = 0; a < R; a++) for (int j = 0; j < n; j++)
        {
            float an = Mathf.Tau * (j + 0.5f * a) / n + x.R(-0.15f, 0.15f); float rr = r * fr[a] * x.R(0.75f, 1.2f) * (j % 3 == 0 ? 1.12f : 1);
            rings[a, j] = b + apexOff * fy[a] + V(Mathf.Cos(an) * rr, h * fy[a] * x.R(0.88f, 1.12f), Mathf.Sin(an) * rr);
        }
        var apex = b + apexOff + V(x.R(-0.04f, 0.04f), h, x.R(-0.04f, 0.04f)); var o = b + V(0, h * 0.3f, 0);
        Color rock = Pal.Rock, rockD = Pal.RockD, snow = Pal.Snow;
        for (int a = 0; a < R - 1; a++)
            for (int j = 0; j < n; j++)
            {
                int j2 = (j + 1) % n; bool hi = a >= 3;
                Color ca = a == 0 ? baseCol.Lerp(rock, 0.3f) : (j % 2 == 0 ? rock : rockD), cb = (a + j) % 3 == 0 ? rockD : rock;
                // snow lies on the faces that look up, high on the mountain
                if (snowCap && hi && x.F() < 0.7f) ca = snow; if (snowCap && a >= 2 && x.F() < 0.35f) cb = snow;
                m.Tri(rings[a, j], rings[a, j2], rings[a + 1, j], ca, o); m.Tri(rings[a, j2], rings[a + 1, j2], rings[a + 1, j], cb, o);
            }
        for (int j = 0; j < n; j++) m.Tri(rings[R - 1, j], rings[R - 1, (j + 1) % n], apex, snowCap ? snow : rock, o);
        // buttresses: lesser crags leaning on its flanks
        int count = r > 0.6f ? 4 : 2;
        for (int q = 0; q < count; q++)
        {
            float a = x.R(0, Mathf.Tau), d = r * x.R(0.5f, 0.8f), sh = h * x.R(0.3f, 0.5f), sr = r * x.R(0.25f, 0.38f);
            var foot = b + V(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
            m.Frustum(foot, sr, sr * 0.15f, sh, 6, q % 2 == 0 ? rock : rockD, a, snowCap && x.F() < 0.4f ? snow : null, 1, 0);
        }
        // scree at the foot
        for (int q = 0; q < 5; q++) { float a = x.R(0, Mathf.Tau), d = r * x.R(0.85f, 1.05f); m.Blob(b + V(Mathf.Cos(a) * d, 0.02f, Mathf.Sin(a) * d), V(0.05f, 0.03f, 0.04f), rockD, 5, 2, 0.3f, q); }
    }
    void PeakBody(MB m, Mood md, float jag, Vector3 b, float r, float h, bool snowCap, Color baseCol)
    {
        // jagged: taller and narrower toward the top, the summit pushed off to one side
        h *= 1 + 0.32f * jag;
        if (snowCap && md.SnowCaps < 1) snowCap = MB.Hash((int)(b.X * 31), (int)(b.Z * 37), 5) < md.SnowCaps;
        int n = 7; float[] fy = { 0, 0.36f, 0.68f }; float[] fr = { 1, 0.66f - 0.14f * jag, 0.34f - 0.15f * jag };
        var apexOff = V(g.R(-0.12f, 0.12f) * r, 0, g.R(-0.12f, 0.12f) * r) * (1 + 2.2f * jag);
        var rings = new Vector3[3, n];
        for (int a = 0; a < 3; a++) for (int j = 0; j < n; j++)
        {
            float an = Mathf.Tau * (j + 0.5f * a) / n + g.R(-0.12f, 0.12f); float rr = r * fr[a] * g.R(0.82f, 1.15f);
            rings[a, j] = b + apexOff * fy[a] + V(Mathf.Cos(an) * rr, h * fy[a] * g.R(0.9f, 1.1f), Mathf.Sin(an) * rr);
        }
        var apex = b + apexOff + V(0, h, 0); var o = b + V(0, h * 0.3f, 0);
        Color c0 = baseCol, c1 = Pal.Rock, c2 = snowCap ? Pal.Snow : Pal.Lt(Pal.Rock, 0.2f);
        for (int j = 0; j < n; j++)
        {
            int j2 = (j + 1) % n;
            m.Tri(rings[0, j], rings[0, j2], rings[1, j], c0, o); m.Tri(rings[0, j2], rings[1, j2], rings[1, j], c0.Lerp(c1, 0.5f), o);
            m.Tri(rings[1, j], rings[1, j2], rings[2, j], c1, o); m.Tri(rings[1, j2], rings[2, j2], rings[2, j], snowCap && g.F() < 0.45f ? c2 : c1, o);
            m.Tri(rings[2, j], rings[2, j2], apex, c2, o);
        }
        if (jag > 0.5f)
        {
            // splinters of rock leaning out from the foot
            var x = new Rng((int)(b.X * 53) + 7, (int)(b.Z * 59));
            int count = r > 0.6f ? 3 : 1;
            for (int q = 0; q < count; q++)
            {
                float a = x.R(0, Mathf.Tau), d = r * x.R(0.55f, 0.85f), sh = h * x.R(0.35f, 0.6f);
                var foot = b + V(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
                var tip = foot + V(Mathf.Cos(a) * sh * 0.3f, sh, Mathf.Sin(a) * sh * 0.3f);
                m.Rod(foot, tip, r * x.R(0.16f, 0.24f), 0, q % 2 == 0 ? c1 : c0.Lerp(c1, 0.5f), 4);
            }
        }
    }

    // ---------- rivers and roads: the same links between tiles as the 2D map draws ----------

    /// The sides a river or road leaves a tile by (MapRender.draw's `link`), and whether it stands alone.
    List<int> LinkSides(int tx, int ty, int[] nb, bool river, out bool lone)
    {
        Func<Tile, bool> flag = river ? (q) => q.river : (q) => q.road;
        var list = new List<int>();
        bool linked = false, mouth = false; int ends = 0;
        for (int e = 0; e < 6; e++) if (flag(s.tiles[nb[e]])) ends++;
        for (int e = 0; e < 6; e++)
        {
            var nt = s.tiles[nb[e]];
            if (flag(nt)) { linked = true; if (MapRender.spareLink(s, tx, ty, e, flag)) continue; }
            else if (river ? !Wet(nt) || mouth || ends > 1 : !c.cityAt.ContainsKey(nb[e])) continue;
            else if (river) mouth = true;
            linked = true;
            list.Add(e);
        }
        lone = !linked;
        return list;
    }
    /// Where a river or road passes through the middle of a tile: a little off centre, so lines wander.
    Vector3 Hub(int i, bool river)
    {
        if (!river) return V((MB.Hash(i, 3, 2) - 0.5f) * 0.3f, 0, (MB.Hash(i, 7, 2) - 0.5f) * 0.3f);
        // rivers swing well off centre (the same point the 2D map uses), so they wind
        var (hx, hy) = MapRender.riverHub(i);
        return V((float)hx * R, 0, (float)hy * R);
    }

    void Links(int tx, int ty, int i, bool river, float y, int[] nb, float[] nbTop)
    {
        var m = k.S;
        var sides = LinkSides(tx, ty, nb, river, out bool lone);
        var hub = pt + Hub(i, river);
        Color bank = Pal.RiverBank, water = Pal.River, core = Pal.Lt(Pal.River, 0.25f);
        if (sides.Count == 0)
        {
            if (!lone) return;
            if (river && Mood.Cur.Models) GrimRiverPool(hub, 0.3f);
            else if (river) { m.Disc(hub + V(0, 0.008f, 0), 0.4f, 8, bank, 0.3f, 0.8f); m.Disc(hub + V(0, 0.016f, 0), 0.3f, 8, water, 0.3f, 0.8f); m.Disc(hub + V(0.05f, 0.022f, 0), 0.12f, 6, core, 0.3f, 0.8f); }
            else { var a = hub + V(-0.4f, 0, 0.13f); var b = hub + V(0.4f, 0, -0.13f); Lay(new List<Vector3> { a, hub, b }, (b - a).Normalized(), (b - a).Normalized(), false, y); }
            keep.Add((hub, 0.42f));
            return;
        }
        // where the line crosses each side: the height both tiles agree on, and past a river's mouth the drop to the sea
        Vector3 End(int e, out Vector3 tangent, out bool toSea)
        {
            tangent = Mid[e];
            var nt = s.tiles[nb[e]];
            toSea = river && Wet(nt);
            float ey = toSea ? y : Math.Max(y, Wet(nt) ? y : nbTop[e]);
            // a river crosses the side off its middle (the same place the tile beyond, and the 2D map, put it)
            var shift = river ? (Cnr[MapRender.EDGE[e][1]] - Cnr[MapRender.EDGE[e][0]]) * (float)MapRender.riverShift(i, nb[e]) : Vector3.Zero;
            return V(pt.X, ey, pt.Z) + Mid[e] + shift;
        }
        if (sides.Count == 2)
        {
            var a = End(sides[0], out var ta, out bool seaA); var b = End(sides[1], out var tb, out bool seaB);
            var path = new List<Vector3>();
            if (seaA) path.Add(V(a.X, WaterY + 0.004f, a.Z) + ta * 0.2f);
            int n = 10;
            for (int q = 0; q <= n; q++)
            {
                float u = q / (float)n, w = 1 - u;
                // a river leaves each side square to it (so it runs on smoothly into the next tile) and bends between;
                // a road cuts through the hub
                var at = river
                    ? a * (w * w * w) + (a - ta * 0.55f) * (3 * w * w * u) + (b - tb * 0.55f) * (3 * w * u * u) + b * (u * u * u)
                    : a * (w * w) + hub * (2 * w * u) + b * (u * u);
                float ramp = u < 0.3f ? 1 - u / 0.3f : u > 0.7f ? (u - 0.7f) / 0.3f : 0; ramp = ramp * ramp * (3 - 2 * ramp);
                at.Y = Mathf.Lerp(y, u < 0.5f ? a.Y : b.Y, ramp);
                path.Add(at);
            }
            if (seaB) path.Add(V(b.X, WaterY + 0.004f, b.Z) + tb * 0.2f);
            Lay(path, -ta, tb, river, y);
        }
        else
        {
            foreach (int e in sides)
            {
                var a = End(e, out var ta, out bool sea);
                var path = new List<Vector3>();
                int n = 5;
                // (a river bends in, square to the side it crosses; a road runs straight)
                var bend = river ? a - Mid[e] * 0.55f : hub.Lerp(a, 0.5f);
                for (int q = 0; q <= n; q++)
                {
                    float u = q / (float)n, w = 1 - u;
                    var at = hub * (w * w) + bend * (2 * w * u) + a * (u * u);
                    float ramp = u > 0.4f ? (u - 0.4f) / 0.6f : 0; ramp = ramp * ramp * (3 - 2 * ramp);
                    at.Y = Mathf.Lerp(y, a.Y, ramp);
                    path.Add(at);
                }
                if (sea) path.Add(V(a.X, WaterY + 0.004f, a.Z) + ta * 0.2f);
                var dir = (a - hub); dir.Y = 0; dir = dir.Normalized();
                Lay(path, dir, ta, river, y);
            }
            // the meeting place (or a spring, or a road's end)
            if (river && Mood.Cur.Models) { GrimRiverPool(hub, sides.Count == 1 ? 0.26f : 0.2f); if (sides.Count == 1) { AddProp(Prop.Rock, hub + V(0.24f, 0, -0.16f), 0.13f); AddProp(Prop.Rock, hub + V(-0.2f, 0, -0.2f), 0.1f); } }
            else if (river) { float r = sides.Count == 1 ? 0.3f : 0.2f; m.Disc(hub + V(0, 0.008f, 0), r + 0.09f, 8, bank, 0.3f); m.Disc(hub + V(0, 0.016f, 0), r, 8, water, 0.3f); m.Disc(hub + V(0, 0.022f, 0), r * 0.4f, 6, core, 0.3f); if (sides.Count == 1) { AddProp(Prop.Rock, hub + V(0.24f, 0, -0.16f), 0.13f); AddProp(Prop.Rock, hub + V(-0.2f, 0, -0.2f), 0.1f); } }
            else { m.Disc(hub + V(0, 0.042f, 0), ROAD_W * 0.55f, 8, Pal.RoadD, 0.3f); m.Disc(hub + V(0, 0.048f, 0), ROAD_W * 0.33f, 8, Pal.Road, 0.3f); }
            keep.Add((hub, 0.3f));
        }
    }
    /// How wide a road is drawn, in tile units (a tile is about 2 across).
    const float ROAD_W = 0.13f;
    /// Lays a river or a road along a path (points on the ground, already at their heights).
    void Lay(List<Vector3> path, Vector3 t0, Vector3 t1, bool river, float tileY)
    {
        var m = k.S;
        if (river && Mood.Cur.Models) GrimRiver(path, t0, t1, tileY);
        else if (river)
        {
            Ribbon(m, path, t0, t1, 0.52f, 0.008f, Pal.RiverBank, tileY);
            Ribbon(m, path, t0, t1, 0.36f, 0.016f, Pal.River, float.NaN);
            Ribbon(m, path, t0, t1, 0.14f, 0.022f, Pal.Lt(Pal.River, 0.25f), float.NaN);
        }
        else
        {
            // a road is a thin track: a narrow dark edge and a lighter core
            // laid just above a border's band (0.036), so a road runs on unbroken where it crosses one
            Ribbon(m, path, t0, t1, ROAD_W, 0.042f, Pal.RoadD, tileY);
            Ribbon(m, path, t0, t1, ROAD_W * 0.6f, 0.048f, Pal.Road, float.NaN);
        }
        for (int q = 0; q < path.Count; q += 2) keep.Add((path[q], river ? 0.3f : 0.14f));
    }
    static void Ribbon(MB m, List<Vector3> pts, Vector3 t0, Vector3 t1, float w, float lift, Color col, float skirtTo)
    {
        Vector3 pl = default, pr = default;
        for (int q = 0; q < pts.Count; q++)
        {
            Vector3 t = q == 0 ? t0 : q == pts.Count - 1 ? t1 : pts[q + 1] - pts[q - 1];
            t.Y = 0; t = t.Normalized();
            var nrm = new Vector3(-t.Z, 0, t.X);
            var l = pts[q] + nrm * w / 2 + new Vector3(0, lift, 0); var r = pts[q] - nrm * w / 2 + new Vector3(0, lift, 0);
            if (q > 0)
            {
                m.Quad(pl, pr, r, l, col, (pl + r) / 2 + new Vector3(0, -1, 0));
                if (!float.IsNaN(skirtTo) && (pts[q].Y > skirtTo + 0.02f || pts[q - 1].Y > skirtTo + 0.02f))
                {
                    // an embankment where the line climbs to higher ground
                    var mid = (pl + pr + l + r) / 4; var dk = Pal.Dk(col, 0.8f);
                    m.Quad(pl, l, new Vector3(l.X, skirtTo, l.Z), new Vector3(pl.X, skirtTo, pl.Z), dk, mid);
                    m.Quad(pr, r, new Vector3(r.X, skirtTo, r.Z), new Vector3(pr.X, skirtTo, pr.Z), dk, mid);
                }
            }
            pl = l; pr = r;
        }
    }
    void Bridge(int tx, int ty, int i, int[] nb)
    {
        var roads = LinkSides(tx, ty, nb, false, out _);
        var rivers = LinkSides(tx, ty, nb, true, out _);
        if (roads.Count == 0 || rivers.Count == 0) return;
        var hubR = pt + Hub(i, false);
        var d = Mid[roads[0]];
        float yaw = Mathf.RadToDeg(Mathf.Atan2(-d.Z, d.X));
        var at = pt + Hub(i, true);
        // the bridge sits where the road meets the river: on the road's line, nearest the river's middle
        var along = hubR + d * Mathf.Clamp((at - hubR).Dot(d), -0.2f, 0.5f);
        using var scope = k.At(along, yaw, 0.42f); var m = k.S;
        m.Box(V(0, 0.1f, 0), V(0.5f, 0.05f, 0.42f), Pal.Stone);
        foreach (float sx in new[] { -1f, 1f })
        {
            var o = V(sx * 0.4f, -0.2f, 0);
            m.Quad(V(sx * 0.25f, 0.125f, -0.21f), V(sx * 0.25f, 0.125f, 0.21f), V(sx * 0.66f, 0.04f, 0.21f), V(sx * 0.66f, 0.04f, -0.21f), Pal.Stone, o);
            foreach (float sz in new[] { -1f, 1f })
            {
                m.Quad(V(sx * 0.25f, 0.125f, sz * 0.21f), V(sx * 0.66f, 0.04f, sz * 0.21f), V(sx * 0.66f, 0.0f, sz * 0.21f), V(sx * 0.25f, 0.0f, sz * 0.21f), Pal.StoneD, o);
                m.Rod(V(sx * 0.25f, 0.19f, sz * 0.23f), V(sx * 0.62f, 0.1f, sz * 0.23f), 0.03f, Pal.StoneD);
                m.BoxB(V(sx * 0.64f, 0.0f, sz * 0.23f), V(0.08f, 0.17f, 0.08f), Pal.Stone);
            }
        }
        foreach (float sz in new[] { -1f, 1f }) m.Box(V(0, 0.17f, sz * 0.23f), V(0.52f, 0.08f, 0.06f), Pal.StoneD);
    }

    // ---------- borders ----------

    /// A lit strip along every side that faces other land than the owner's.
    /// A realm's border: an unbroken band along every side its land shares with land that is not its own. Each tile lays the band
    /// on its own sides, from the very edge inward, and where the border turns off onto the next tile of the realm it fills the
    /// corner up to the side the two share (the tile beyond fills the other half), so the band runs on without a break.
    void Border(int i, Vector3 p, float y, int[] nb, int owner, bool wet)
    {
        var col = Pal.Team(c.ColorOf(owner));
        var lite = Pal.Lt(col, 0.25f); var dark = Pal.Dk(col, 0.8f);
        int pattern = c.PatternOf(owner); var gap = new Color(0.06f, 0.06f, 0.07f); // access: the realm's border pattern (0: unbroken)
        const float f1 = 0.86f, f2 = 0.8f;
        float h = y + (wet ? 0.02f : 0.036f);
        var up = V(0, h, 0); var o = p + V(0, y - 1, 0);
        bool mine(int e) => c.OwnerAt(nb[e]) == owner;
        // the corner at `at`, turning onto the side toward `toward` (a corner beside it): the glow and the dark of the band
        void Joint(int at, int toward)
        {
            Vector3 v = p + Cnr[at] + up, along = Cnr[toward] - Cnr[at];
            Vector3 a1 = p + Cnr[at] * f1 + up, a2 = p + Cnr[at] * f2 + up, q1 = v + along * (1 - f1), q2 = v + along * (1 - f2);
            k.G.Tri(v, a1, q1, lite, o);
            k.S.Quad(a1, a2, q2, q1, dark, o);
        }
        for (int e = 0; e < 6; e++)
        {
            if (mine(e)) continue;
            int ca = MapRender.EDGE[e][0], cb = MapRender.EDGE[e][1];
            Vector3 a = Cnr[ca], b = Cnr[cb];
            if (pattern > 0)
            {
                // access: the colour-blind-safe colours give each realm a pattern along its border (Palette.Pattern), so whose land
                // it is never rests on the hue alone: the band in eight pieces, those off the pattern nearly black
                const int n = 8;
                for (int q = 0; q < n; q++)
                {
                    float t0 = q / (float)n, t1 = (q + 1) / (float)n;
                    bool on = Palette.PatternOn(pattern, t0, t1);
                    Vector3 a0 = a.Lerp(b, t0), a1 = a.Lerp(b, t1);
                    k.G.Quad(p + a0 + up, p + a1 + up, p + a1 * f1 + up, p + a0 * f1 + up, on ? lite : gap, o);
                    k.S.Quad(p + a0 * f1 + up, p + a1 * f1 + up, p + a1 * f2 + up, p + a0 * f2 + up, on ? dark : gap, o);
                }
            }
            else
            {
                k.G.Quad(p + a + up, p + b + up, p + b * f1 + up, p + a * f1 + up, lite, o);
                k.S.Quad(p + a * f1 + up, p + b * f1 + up, p + b * f2 + up, p + a * f2 + up, dark, o);
            }
            // where the border goes on beyond this tile, fill the corner
            int before = (ca + 5) % 6, after = (cb + 1) % 6;
            if (mine(SideOf[before])) Joint(ca, before);
            if (mine(SideOf[cb])) Joint(cb, after);
        }
    }
}
