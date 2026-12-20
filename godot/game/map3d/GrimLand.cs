// Landscape pass for every mood: fuller woods with undergrowth, rolling hills with rock, tree lines under the
// mountains, beaches, reedy marsh pools, rivers that run with real water, dunes, snowfields, and the land's works (farms, mines,
// quarries, lumber camps, pastures, camps, plantations) built in earnest. Every other mood keeps its own look: all of this is
// reached only where Mood.Cur.Models is set (always, but for --models=old); textured or flat by Mood.Cur.Textured.
using System;
using System.Collections.Generic;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;
using static Meridian.Game.Map3D.Hex3;

namespace Meridian.Game.Map3D;

/// The textured mood's extra plants, built once each as instanced props.
public static class GrimFlora
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Color H(string h) => new Color(h);
    public static bool Small(Prop p) => p is Prop.Fern or Prop.TallGrass or Prop.Stump or Prop.Bush;

    /// Builds one of the textured mood's own props; false for the props the older builders make.
    public static bool Build(MB m, Prop kind)
    {
        var was = MB.MatMap; MB.MatMap = null;
        try
        {
            switch (kind)
            {
                case Prop.Fern: Fern(m); return true;
                case Prop.Bush: Bush(m); return true;
                case Prop.TallGrass: TallGrass(m); return true;
                case Prop.Stump: Stump(m); return true;
                case Prop.Log: Log(m); return true;
                case Prop.JungleTree: JungleTree(m); return true;
                case Prop.Pine: Pine(m); return true;
                case Prop.Birch: Birch(m); return true;
                case Prop.Snag: Snag(m); return true;
            }
            return false;
        }
        finally { MB.MatMap = was; m.Mat = 0; m.Sway = 0; }
    }
    /// The same for a camera far above: a few triangles in the same outline.
    public static bool BuildFar(MB m, Prop kind)
    {
        var was = MB.MatMap; MB.MatMap = null;
        try
        {
            switch (kind)
            {
                case Prop.JungleTree:
                    m.Mat = GrimTex.Bark; m.Frustum(V(0, 0, 0), 0.05f, 0.035f, 0.8f, 4, H("#5b4a3a"), 0, null, 1, 0);
                    m.Mat = GrimTex.Leaves; m.Blob(V(0, 0.86f, 0), V(0.4f, 0.16f, 0.4f), H("#2f4a27"), 5, 2, 0.2f, 3, H("#3b5a2e"));
                    return true;
                case Prop.Pine:
                    m.Mat = GrimTex.Bark; m.Frustum(V(0, 0, 0), 0.04f, 0.03f, 0.7f, 4, H("#6b4a36"), 0, null, 1, 0);
                    m.Mat = GrimTex.Pinefoliage; m.Blob(V(0, 0.76f, 0), V(0.24f, 0.14f, 0.24f), H("#2c3f2a"), 5, 2, 0.2f, 3);
                    return true;
                case Prop.Birch:
                    m.Mat = GrimTex.Bark; m.Frustum(V(0, 0, 0), 0.03f, 0.02f, 0.5f, 4, H("#d6d0c2"), 0, null, 1, 0);
                    m.Mat = GrimTex.Leaves; m.Blob(V(0, 0.6f, 0), V(0.2f, 0.26f, 0.2f), H("#6f7f3a"), 5, 2, 0.2f, 4);
                    return true;
                case Prop.Log:
                case Prop.Snag:
                    return Build(m, kind);
            }
            return false;
        }
        finally { MB.MatMap = was; m.Mat = 0; }
    }

    // a fern: seven fronds arching out from the crown
    static void Fern(MB m)
    {
        m.Mat = GrimTex.Leaves; m.Sway = 0.12f;
        var c = H("#3e5a2c");
        for (int i = 0; i < 7; i++)
        {
            float a = i * 0.9f + 0.2f, l = 0.15f + 0.04f * (i % 3);
            var d = V(Mathf.Cos(a), 0, Mathf.Sin(a)); var s = V(-d.Z, 0, d.X) * 0.03f;
            var b = V(0, 0.01f, 0); var mid = d * l * 0.5f + V(0, 0.09f, 0); var tip = d * l + V(0, 0.03f, 0);
            var col = i % 2 == 0 ? c : Pal.Lt(c, 0.1f);
            m.Tri2(b, mid + s, mid - s, col); m.Tri2(mid + s, tip, mid - s, Pal.Lt(col, 0.06f));
        }
    }
    // a bramble or juniper: three clumps
    static void Bush(MB m)
    {
        m.Mat = GrimTex.Leaves; var c = H("#44562f");
        m.Blob(V(0, 0.07f, 0), V(0.12f, 0.09f, 0.11f), c, 7, 3, 0.25f, 3, Pal.Lt(c, 0.1f), true);
        m.Blob(V(0.09f, 0.05f, 0.05f), V(0.08f, 0.07f, 0.08f), Pal.Dk(c, 0.9f), 6, 3, 0.25f, 4, null, true);
        m.Blob(V(-0.08f, 0.04f, 0.06f), V(0.07f, 0.06f, 0.07f), Pal.Lt(c, 0.06f), 6, 3, 0.25f, 5, null, true);
    }
    // a tussock: many thin blades leaning out
    static void TallGrass(MB m)
    {
        m.Mat = GrimTex.Steppe; m.Sway = 0.2f;
        var c = H("#8a8350");
        for (int i = 0; i < 11; i++)
        {
            float a = i * 2.39f, r = 0.012f + 0.01f * (i % 3), h = 0.12f + 0.05f * (i % 4);
            var b = V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); var tip = b + V(Mathf.Cos(a) * 0.06f, h, Mathf.Sin(a) * 0.06f);
            var s = V(-Mathf.Sin(a), 0, Mathf.Cos(a)) * 0.008f;
            m.Tri2(b - s, b + s, tip, i % 3 == 0 ? Pal.Lt(c, 0.12f) : i % 3 == 1 ? Pal.Dk(c, 0.85f) : c);
        }
    }
    // a stump: sawn flat, roots spreading
    static void Stump(MB m)
    {
        m.Mat = GrimTex.Bark; var w = H("#5a4634");
        m.Frustum(V(0, 0, 0), 0.07f, 0.06f, 0.075f, 7, w, 0, null, 1, 0);
        for (int q = 0; q < 4; q++) { float a = q * 1.6f + 0.4f; m.Rod(V(0, 0.03f, 0), V(Mathf.Cos(a) * 0.12f, 0, Mathf.Sin(a) * 0.12f), 0.025f, 0.006f, w, 4); }
        m.Mat = GrimTex.Timber; m.Disc(V(0, 0.076f, 0), 0.06f, 7, H("#b39a74"));
    }
    // a fallen trunk, moss on its back, a snapped limb
    static void Log(MB m)
    {
        m.Mat = GrimTex.Bark; var w = H("#4f3f30");
        m.Rod(V(-0.28f, 0.045f, 0), V(0.28f, 0.04f, 0.02f), 0.045f, 0.038f, w, 7);
        m.Rod(V(0.05f, 0.06f, 0.02f), V(0.12f, 0.16f, 0.1f), 0.014f, 0.004f, w, 4);
        m.Mat = GrimTex.Leaves; m.Blob(V(-0.08f, 0.08f, 0), V(0.12f, 0.02f, 0.03f), H("#4b5f2e"), 6, 2, 0.3f, 7, null, true);
    }
    // a kapok: a tall bare trunk on buttress fins, an umbrella crown, creepers hanging
    static void JungleTree(MB m)
    {
        Color bark = H("#6a5a48"), leaf = H("#2f4a27");
        m.Mat = GrimTex.Bark;
        m.Frustum(V(0, 0, 0), 0.06f, 0.035f, 0.82f, 7, bark, 0, null, 1, 0);
        for (int q = 0; q < 5; q++)
        {
            float a = q * 1.26f; var d = V(Mathf.Cos(a), 0, Mathf.Sin(a));
            m.Tri2(V(0, 0.3f, 0) + d * 0.02f, d * 0.2f, d * 0.03f, Pal.Dk(bark, 0.9f));
        }
        var arms = new[] { V(0.24f, 0.86f, 0.05f), V(-0.2f, 0.9f, 0.14f), V(0.02f, 0.92f, -0.24f), V(-0.1f, 0.8f, -0.1f) };
        foreach (var a in arms) m.Rod(V(0, 0.66f, 0), a, 0.024f, 0.01f, bark, 4);
        m.Mat = GrimTex.Leaves;
        m.Blob(V(0, 0.94f, 0), V(0.3f, 0.1f, 0.3f), leaf, 9, 3, 0.2f, 3, Pal.Lt(leaf, 0.1f));
        foreach (var a in arms) m.Blob(a + V(0, 0.05f, 0), V(0.18f, 0.08f, 0.18f), Pal.Lt(leaf, 0.04f), 8, 3, 0.25f, (int)(a.X * 50) + 9, Pal.Lt(leaf, 0.14f));
        m.Sway = 0.15f;
        for (int q = 0; q < 6; q++)
        {
            float a = q * 1.05f + 0.3f, r = 0.2f + 0.06f * (q % 2); var top = V(Mathf.Cos(a) * r, 0.88f, Mathf.Sin(a) * r);
            m.Rod(top, top + V(0.01f, -0.28f - 0.08f * (q % 3), 0), 0.006f, 0.003f, H("#3d5230"), 3);
        }
    }
    // a Scots pine: tall, the bark redder above, a broken flat crown
    static void Pine(MB m)
    {
        Color bark = H("#5a4030"), up = H("#8a5a3c"), c = H("#2c3f2a");
        m.Mat = GrimTex.Bark;
        m.Frustum(V(0, 0, 0), 0.045f, 0.03f, 0.4f, 6, bark, 0, null, 1, 0);
        m.Frustum(V(0, 0.4f, 0), 0.03f, 0.018f, 0.36f, 6, up, 0, null, 1, 0);
        var limbs = new[] { V(0.18f, 0.7f, 0.04f), V(-0.16f, 0.74f, 0.08f), V(0.02f, 0.82f, -0.16f), V(-0.06f, 0.64f, -0.1f) };
        foreach (var l in limbs) m.Rod(V(0, 0.6f, 0), l, 0.014f, 0.006f, up, 3);
        m.Mat = GrimTex.Pinefoliage;
        foreach (var l in limbs) m.Blob(l + V(0, 0.03f, 0), V(0.13f, 0.06f, 0.12f), Pal.Lt(c, 0.04f * (int)(l.Y * 10 % 3)), 7, 3, 0.25f, (int)(l.X * 70) + 5, Pal.Lt(c, 0.12f));
        m.Blob(V(0, 0.82f, 0), V(0.12f, 0.07f, 0.12f), c, 7, 3, 0.25f, 4, Pal.Lt(c, 0.1f));
    }
    // a birch: a slim pale trunk marked black, a loose crown of small clumps
    static void Birch(MB m)
    {
        Color bark = H("#d8d2c4"), mark = H("#2e2a28"), c = H("#6f7f3a");
        m.Mat = GrimTex.Bark;
        m.Frustum(V(0, 0, 0), 0.028f, 0.016f, 0.62f, 6, bark, 0, null, 1, 0);
        for (int q = 0; q < 4; q++) m.Frustum(V(0, 0.08f + q * 0.13f, 0), 0.029f - q * 0.003f, 0.028f - q * 0.003f, 0.02f, 6, mark, q, null, 1, 0);
        m.Rod(V(0, 0.36f, 0), V(0.12f, 0.52f, 0.03f), 0.01f, 0.004f, bark, 3); m.Rod(V(0, 0.42f, 0), V(-0.1f, 0.58f, -0.04f), 0.01f, 0.004f, bark, 3);
        m.Mat = GrimTex.Leaves; m.Sway = 0.08f;
        var spots = new[] { V(0, 0.62f, 0), V(0.12f, 0.52f, 0.04f), V(-0.11f, 0.56f, -0.03f), V(0.03f, 0.46f, 0.1f), V(-0.02f, 0.5f, -0.11f) };
        int n = 0; foreach (var s in spots) m.Blob(s, V(0.1f, 0.11f, 0.1f), n % 2 == 0 ? c : Pal.Lt(c, 0.1f), 6, 3, 0.25f, 20 + n++, Pal.Lt(c, 0.16f));
    }
    // a dead trunk standing in wet ground, snapped off
    static void Snag(MB m)
    {
        m.Mat = GrimTex.Bark; var w = H("#4a4038");
        m.Frustum(V(0, -0.02f, 0), 0.05f, 0.035f, 0.32f, 6, w, 0, null, 1, 0);
        m.Frustum(V(0, 0.3f, 0), 0.035f, 0, 0.1f, 5, Pal.Lt(w, 0.1f), 0.5f);
        m.Rod(V(0, 0.22f, 0), V(0.12f, 0.34f, 0.03f), 0.012f, 0, w, 3);
        for (int q = 0; q < 3; q++) { float a = q * 2.1f; m.Rod(V(0, 0.03f, 0), V(Mathf.Cos(a) * 0.1f, -0.01f, Mathf.Sin(a) * 0.1f), 0.02f, 0.004f, w, 3); }
    }
}

public sealed partial class TileBuilder
{
    /// Draws with one material, whatever colour is given (MatMap and FloorSwap off), then puts things back.
    void WithMat(int mat, Action draw)
    {
        var m = k.S; int was = m.Mat; var map = MB.MatMap; var fl = MB.FloorSwap;
        m.Mat = mat; MB.MatMap = null; MB.FloorSwap = null;
        try { draw(); } finally { m.Mat = was; MB.MatMap = map; MB.FloorSwap = fl; }
    }

    // ---------- woods ----------

    /// A wood in the textured mood: more trees of more kinds, an undergrowth of fern and bramble, stumps and a fallen trunk.
    int GrimWood(Tile t, int i, bool built)
    {
        var md = Mood.Cur; bool jungle = t.feature == "jungle", tundra = t.terrain == "tundra";
        int want = built ? 7 : jungle ? 16 : 14; var placed = new List<Vector3>();
        for (int q = 0; q < want * 6 && placed.Count < want; q++)
        {
            var sp = Spot(0.36f, 0.95f, 0.1f); if (!sp.HasValue) continue;
            var rel = sp.Value - pt; if (rel.Z > -0.15f && Mathf.Abs(rel.X) < 0.5f) continue;
            float low = rel.Z < -0.5f ? 0.74f : 1;
            bool near = false; foreach (var o in placed) if (o.DistanceTo(sp.Value) < (jungle ? 0.22f : 0.25f)) near = true;
            if (near) continue;
            placed.Add(sp.Value);
            float f = g.F(), sc = g.R(0.55f, 1.02f) * low;
            bool dead = md.DeadTrees > 0 && MB.Hash(i, placed.Count, 61) < md.DeadTrees * (tundra ? 0.6f : 0.8f);
            if (dead) AddProp(f < 0.3f ? Prop.Snag : Prop.DeadTree, sp.Value, sc);
            else if (jungle) { if (f < 0.4f) AddProp(Prop.JungleTree, sp.Value, sc * 1.1f, Leaf(0.1f)); else AddProp(Prop.Broadleaf, sp.Value, sc * 0.95f, JungleLeaf()); }
            else if (tundra) { if (f < 0.8f) AddProp(Prop.ConiferSnow, sp.Value, sc); else AddProp(Prop.Pine, sp.Value, sc * 0.9f, Leaf(0.05f)); }
            else if (f < 0.34f) AddProp(Prop.Conifer, sp.Value, sc, Leaf(0.1f));
            else if (f < 0.5f) AddProp(Prop.Pine, sp.Value, sc * 1.05f, Leaf(0.08f));
            else if (f < 0.85f) AddProp(Prop.Broadleaf, sp.Value, sc * 0.85f, f > 0.82f ? md.AutumnTint : Leaf(0.14f));
            else AddProp(Prop.Birch, sp.Value, sc * 0.95f, Leaf(0.14f));
        }
        // the undergrowth (the glade at the front included: it is low)
        int under = built ? 4 : jungle ? 12 : 9;
        for (int q = 0; q < under; q++)
        {
            var sp = Spot(0.25f, 0.92f, 0.05f); if (!sp.HasValue) continue;
            float f = g.F();
            if (tundra) AddProp(f < 0.5f ? Prop.TallGrass : Prop.Bush, sp.Value, g.R(0.7f, 1.1f), f < 0.5f ? new Color(0.9f, 0.92f, 0.95f) : new Color(0.8f, 0.85f, 0.9f));
            else if (f < 0.55f) AddProp(Prop.Fern, sp.Value, g.R(0.8f, 1.3f), Leaf(0.12f));
            else AddProp(Prop.Bush, sp.Value, g.R(0.7f, 1.2f), Leaf(0.12f));
        }
        if (!built)
        {
            var sp = Spot(0.4f, 0.85f, 0.15f); if (sp.HasValue) AddProp(Prop.Log, sp.Value, g.R(0.8f, 1.1f));
            for (int q = 0; q < 2; q++) { sp = Spot(0.3f, 0.9f, 0.06f); if (sp.HasValue) AddProp(Prop.Stump, sp.Value, g.R(0.7f, 1.0f)); }
            if (g.F() < 0.5f) { sp = Spot(0.3f, 0.85f, 0.08f); if (sp.HasValue) AddProp(Prop.Rock, sp.Value, g.R(0.07f, 0.12f)); }
        }
        return placed.Count;
    }

    // ---------- hills ----------

    /// Rolling hills: broad mounds of the tile's own ground, rock breaking through their flanks, scrub on the slopes.
    void GrimHills(Tile t, bool built)
    {
        var m = k.S; var top = TopOf(t); int mat = GrimTex.Ground(t);
        var hc = Pal.Dk(top.Lerp(HillColor(t), 0.5f), 0.9f);
        int n = built ? 3 : 3;
        for (int q = 0; q < n; q++)
        {
            float a = q * 2.1f + g.R(0, 1); float rr = built ? 0.76f : q == 0 ? 0.5f : 0.64f; var at = pt + V(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr * 0.9f);
            float sz = built ? 0.32f : q == 0 ? 0.58f : 0.44f;
            if (!Clear(at, sz * 0.3f)) continue;
            WithMat(mat, () =>
            {
                m.Blob(at, V(sz, sz * 0.62f, sz * 0.88f), hc, 11, 5, 0.1f, g.I(99), Pal.Lt(hc, 0.12f), true);
                m.Blob(at + V(sz * 0.5f, 0, sz * 0.25f), V(sz * 0.55f, sz * 0.36f, sz * 0.5f), Pal.Lt(hc, 0.05f), 9, 3, 0.1f, g.I(99), null, true);
            });
            // a scarp of rock on one side
            float ra = g.R(0, Mathf.Tau); var rp = at + V(Mathf.Cos(ra) * sz * 0.6f, sz * 0.2f, Mathf.Sin(ra) * sz * 0.52f);
            var rc = Pal.Rock.Lerp(Pal.RockD, g.F() * 0.5f);
            WithMat(GrimTex.Rock, () =>
            {
                m.Blob(rp, V(sz * 0.34f, sz * 0.2f, sz * 0.24f), rc, 6, 3, 0.35f, g.I(999), Pal.Lt(rc, 0.08f));
                if (!built && q == 0 && g.F() < 0.6f)
                {
                    // a tor on the crown: stacked slabs
                    var tp = at + V(g.R(-0.08f, 0.08f), sz * 0.56f, g.R(-0.08f, 0.08f));
                    for (int s = 0; s < 3; s++) { float w = 0.13f - s * 0.025f; using (k.Rot(tp + V(0, s * 0.055f, 0), g.R(-6, 6), g.R(0, 90), g.R(-6, 6))) m.Box(V(0, 0, 0), V(w * 1.3f, 0.055f, w), Pal.Lt(rc, 0.04f * s)); }
                }
            });
            for (int b = 0; b < 2; b++)
            {
                float ba = g.R(0, Mathf.Tau); var bp = at + V(Mathf.Cos(ba) * sz * 0.72f, sz * 0.2f, Mathf.Sin(ba) * sz * 0.66f);
                if (t.terrain == "desert") AddProp(Prop.Bush, bp, g.R(0.5f, 0.8f), new Color(1.45f, 0.95f, 0.4f));
                else if (t.terrain == "tundra") AddProp(Prop.TallGrass, bp, g.R(0.7f, 1f), new Color(0.85f, 0.85f, 0.9f));
                else AddProp(g.F() < 0.5f ? Prop.Bush : Prop.TallGrass, bp, g.R(0.6f, 1f), Leaf(0.1f));
            }
        }
    }

    // ---------- mountains ----------

    /// Below the peaks: scree spilling out, and where it is not cold a line of dark pines climbing the foot.
    void GrimMountainFoot(bool cold, int i)
    {
        var m = k.S;
        WithMat(GrimTex.Gravel, () =>
        {
            for (int q = 0; q < 3; q++)
            {
                float a = g.R(0.2f, Mathf.Pi - 0.2f), d = g.R(0.6f, 0.85f); var at = pt + V(Mathf.Cos(a) * d, 0.004f, Mathf.Sin(a) * d * 0.9f);
                m.Blob(at, V(g.R(0.16f, 0.26f), 0.035f, g.R(0.1f, 0.16f)), Pal.Rock.Lerp(Pal.RockD, 0.3f), 7, 2, 0.25f, g.I(999), null, true);
            }
        });
        int n = cold ? 2 : 6;
        for (int q = 0; q < n; q++)
        {
            float a = g.R(0, Mathf.Tau), d = g.R(0.72f, 0.95f); var at = pt + V(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d * 0.92f);
            if (!Clear(at, 0.04f)) continue;
            float sc = g.R(0.42f, 0.7f) * (Mathf.Sin(a) < -0.3f ? 0.8f : 1);
            if (cold) AddProp(Prop.ConiferSnow, at, sc); else AddProp(g.F() < 0.7f ? Prop.Conifer : Prop.Pine, at, sc, Leaf(0.06f));
        }
    }

    // ---------- coast ----------

    /// Where land meets the water: a strip of beach or shingle along the shore, stones and driftwood on it.
    void GrimShore(Tile t, int i, int[] nb, bool built)
    {
        if (t.terrain == "mountain" || t.terrain == "glacier") return;
        var m = k.S; bool shingle = t.terrain == "tundra" || t.hills || MB.Hash(i, 2, 77) < 0.3f;
        var sand = shingle ? Pal.Rock.Lerp(Pal.Sand, 0.45f) : Pal.Sand;
        int mat = shingle ? GrimTex.Gravel : GrimTex.Sand;
        for (int e = 0; e < 6; e++)
        {
            int n = nb[e]; if (!c.Known(n) || !Wet(s.tiles[n])) continue;
            Vector3 a = Cnr[MapRender.EDGE[e][0]], b = Cnr[MapRender.EDGE[e][1]];
            int seg = 5; float lift = 0.006f;
            var x = new Rng(i * 7 + e, 31);
            WithMat(mat, () =>
            {
                float prev = x.R(0.72f, 0.8f);
                for (int q = 0; q < seg; q++)
                {
                    float u0 = q / (float)seg, u1 = (q + 1) / (float)seg, inn = x.R(0.7f, 0.8f);
                    var o0 = pt + a.Lerp(b, u0) * 0.985f; var o1 = pt + a.Lerp(b, u1) * 0.985f;
                    var i0 = pt + a.Lerp(b, u0) * prev; var i1 = pt + a.Lerp(b, u1) * inn; prev = inn;
                    o0.Y += lift; o1.Y += lift; i0.Y += lift; i1.Y += lift;
                    m.Quad(o0, o1, i1, i0, sand.Lerp(Pal.Lt(sand, 0.1f), x.F()), pt - V(0, 1, 0));
                }
                // a dark tide line where the waves reach
                m.Quad(pt + a * 0.985f + V(0, lift + 0.002f, 0), pt + b * 0.985f + V(0, lift + 0.002f, 0), pt + b * 0.94f + V(0, lift + 0.002f, 0), pt + a * 0.94f + V(0, lift + 0.002f, 0), Pal.Dk(sand, 0.72f), pt - V(0, 1, 0));
            });
            if (built) continue;
            for (int q = 0; q < 2; q++)
            {
                var at = pt + a.Lerp(b, x.R(0.15f, 0.85f)) * x.R(0.82f, 0.92f);
                if (!Clear(at, 0.05f)) continue;
                float f = x.F();
                if (f < 0.45f) AddProp(Prop.Rock, at, x.R(0.06f, 0.12f));
                else if (f < 0.75f) AddProp(Prop.Log, at, x.R(0.45f, 0.7f), new Color(1.35f, 1.3f, 1.25f));
                else if (!shingle) AddProp(Prop.TallGrass, at, x.R(0.7f, 1.0f), new Color(1.1f, 1.05f, 0.85f));
            }
        }
    }

    // ---------- marsh ----------

    /// Black pools of standing water with muddy rims, lily pads, reeds and cat's-tails, drowned trunks.
    void GrimMarsh()
    {
        var m = k.S; var md = Mood.Cur;
        var water = StillWater(0.62f);
        for (int q = 0; q < 4; q++)
        {
            var sp = Spot(0.25f, 0.8f, 0.18f); if (!sp.HasValue) continue;
            float r = g.R(0.18f, 0.32f); var at = sp.Value; float rot = g.R(0, 3);
            // the pool is two or three overlapping hollows, its rim trodden mud
            var lobes = new List<(Vector3 c, float r)> { (at, r) };
            for (int l = 0; l < 2; l++) { float la = g.R(0, Mathf.Tau); lobes.Add((at + V(Mathf.Cos(la) * r * 0.6f, 0, Mathf.Sin(la) * r * 0.45f), r * g.R(0.45f, 0.7f))); }
            WithMat(GrimTex.Mud, () => { foreach (var (lc, lr) in lobes) m.Disc(lc + V(0, 0.006f, 0), lr * 1.25f, 11, Pal.MarshRim, rot, 0.8f); });
            foreach (var (lc, lr) in lobes) m.Disc(lc + V(0, 0.012f, 0), lr, 11, water, rot, 0.78f);
            k.G.Disc(at + V(-r * 0.25f, 0.014f, -r * 0.15f), r * 0.22f, 7, Pal.Dk(Pal.MarshGlint, 0.35f), rot, 0.5f);
            WithMat(GrimTex.Leaves, () =>
            {
                for (int p = 0; p < 4; p++)
                {
                    float pa = g.R(0, Mathf.Tau), pr = g.R(0.2f, 0.8f) * r;
                    m.Disc(at + V(Mathf.Cos(pa) * pr, 0.028f, Mathf.Sin(pa) * pr * 0.7f), g.R(0.025f, 0.04f), 6, new Color("#4d6a33"), g.R(0, 3));
                }
            });
            for (int z = 0; z < 4; z++)
            {
                float za = g.R(0, Mathf.Tau); var zp = at + V(Mathf.Cos(za) * r * 1.15f, 0, Mathf.Sin(za) * r * 0.9f);
                AddProp(z % 2 == 0 ? Prop.Reed : Prop.TallGrass, zp, g.R(0.8f, 1.3f), z % 2 == 0 ? (Color?)null : new Color(0.85f, 0.95f, 0.7f));
            }
            if (g.F() < 0.45f) AddProp(Prop.Snag, at + V(g.R(-0.3f, 0.3f) * r, 0, g.R(-0.3f, 0.3f) * r), g.R(0.6f, 0.95f));
        }
        for (int q = 0; q < 4; q++) { var sp = Spot(0, 0.88f, 0.04f); if (sp.HasValue) AddProp(Prop.TallGrass, sp.Value, g.R(0.8f, 1.2f), new Color(0.8f, 0.95f, 0.7f)); }
    }

    // ---------- open land ----------

    /// Grass and plains: tussocks, a bramble, stones half sunk in the turf.
    void GrimMeadow(Tile t, bool forest, bool built)
    {
        int n = forest ? 2 : built ? 3 : 6;
        for (int q = 0; q < n; q++)
        {
            var sp = Spot(0.2f, 0.9f, 0.05f); if (!sp.HasValue) continue;
            float f = g.F();
            if (f < 0.65f) AddProp(Prop.TallGrass, sp.Value, g.R(0.8f, 1.3f), t.terrain == "plains" ? new Color(1.1f, 1.02f, 0.8f) : Leaf(0.1f));
            else AddProp(Prop.Bush, sp.Value, g.R(0.6f, 1.0f), Leaf(0.12f));
        }
    }
    /// Sand: dunes with a sharp crest and a steep lee, a ridge of rock, bleached bones, dry scrub.
    void GrimDesert(Tile t, int i, bool built)
    {
        var m = k.S;
        if (!t.hills)
            WithMat(GrimTex.Sand, () =>
            {
                for (int q = 0; q < (built ? 1 : 3); q++)
                {
                    var sp = Spot(0.3f, 0.75f, 0.24f); if (!sp.HasValue) continue;
                    Dune(sp.Value, g.R(0.34f, 0.55f), g.R(0.12f, 0.2f), g.R(-0.4f, 0.4f) - Mathf.Pi / 2);
                }
            });
        if (!built && MB.Hash(i, 9, 12) < 0.45f)
        {
            var sp = Spot(0.5f, 0.85f, 0.18f);
            if (sp.HasValue) WithMat(GrimTex.Sandstone, () =>
            {
                // a butte: banded rock, narrowing in steps
                var c0 = new Color("#a8805a"); float y = 0;
                for (int s = 0; s < 3; s++) { float r = 0.22f - s * 0.05f, h = 0.11f - s * 0.015f; m.Frustum(sp.Value + V(s * 0.01f, y, 0), r, r * 0.9f, h, 7, s % 2 == 0 ? c0 : Pal.Lt(c0, 0.12f), s * 0.4f, null, 1, 1); y += h; }
                for (int s = 0; s < 3; s++) { float a = s * 2.2f; m.Blob(sp.Value + V(Mathf.Cos(a) * 0.19f, 0.02f, Mathf.Sin(a) * 0.17f), V(0.04f, 0.03f, 0.04f), Pal.Dk(c0, 0.85f), 5, 2, 0.3f, s, null, true); }
            });
        }
        if (!built && MB.Hash(i, 10, 13) < 0.3f)
        {
            var sp = Spot(0.4f, 0.8f, 0.1f);
            if (sp.HasValue) WithMat(GrimTex.Bone, () =>
            {
                // the bones of something large, half buried
                using var _ = k.At(sp.Value, g.R(0, 360), 0.8f);
                m.Rod(V(-0.12f, 0.01f, 0), V(0.12f, 0.01f, 0), 0.012f, Pal.Ivory, 4);
                for (int r = 0; r < 5; r++) { float x = -0.09f + r * 0.045f; m.Rod(V(x, 0.01f, 0), V(x + 0.01f, 0.07f, 0.07f), 0.007f, 0.004f, Pal.Ivory, 3); m.Rod(V(x, 0.01f, 0), V(x + 0.01f, 0.07f, -0.07f), 0.007f, 0.004f, Pal.Ivory, 3); }
                m.Blob(V(0.16f, 0.03f, 0), V(0.04f, 0.03f, 0.03f), Pal.Ivory, 5, 3, 0.15f, 2);
            });
        }
        for (int q = 0; q < 2; q++) { var sp = Spot(0.45f, 0.85f, 0.1f); if (sp.HasValue) AddProp(Prop.Cactus, sp.Value, g.R(0.8f, 1.25f)); }
        for (int q = 0; q < 2; q++) { var sp = Spot(0.3f, 0.9f, 0.05f); if (sp.HasValue) AddProp(Prop.Bush, sp.Value, g.R(0.5f, 0.8f), new Color(1.45f, 0.95f, 0.4f)); }
    }
    /// A crescent dune: windward slope long and low, the lee short and steep, horns trailing downwind.
    void Dune(Vector3 at, float len, float h, float yaw)
    {
        var m = k.S; int n = 7; var dir = V(Mathf.Cos(yaw), 0, Mathf.Sin(yaw)); var side = V(-dir.Z, 0, dir.X);
        var col = Pal.Lt(Pal.Desert, 0.14f); var lee = Pal.Dk(Pal.Desert, 0.9f);
        Vector3 pc = default, pw = default, pl = default;
        for (int q = 0; q <= n; q++)
        {
            float u = q / (float)n * 2 - 1, hh = h * (1 - u * u), bow = (1 - u * u) * len * 0.15f;
            var crest = at + side * (u * len) + dir * (-bow * 0.3f) + V(0, hh, 0);
            var wind = at + side * (u * len * 1.05f) - dir * (len * 0.55f * (1 - u * u * 0.6f));
            var leeB = at + side * (u * len) + dir * (hh * 1.2f + 0.02f) + dir * (u * u * len * 0.1f);
            if (q > 0) { m.Quad(pw, wind, crest, pc, col, at - V(0, 1, 0)); m.Quad(pc, crest, leeB, pl, lee, at - V(0, 1, 0)); }
            pc = crest; pw = wind; pl = leeB;
        }
    }
    /// Cold ground: drifts of snow, a frozen pond, boulders with snow on their backs, pale grass.
    void GrimTundra(Tile t, bool forest, bool built)
    {
        var m = k.S;
        WithMat(GrimTex.Snow, () =>
        {
            for (int q = 0; q < 4; q++) { var sp = Spot(0.2f, 0.85f, 0.16f); if (sp.HasValue) m.Blob(sp.Value, V(g.R(0.12f, 0.24f), g.R(0.025f, 0.045f), g.R(0.08f, 0.15f)), Pal.Dk(Pal.SnowDrift, 0.92f), 8, 2, 0.15f, g.I(99), null, true); }
        });
        if (!built && !forest && g.F() < 0.5f)
        {
            var sp = Spot(0.35f, 0.75f, 0.24f);
            if (sp.HasValue) WithMat(GrimTex.Ice, () => { float r = g.R(0.16f, 0.24f); m.Disc(sp.Value + V(0, 0.008f, 0), r * 1.2f, 9, Pal.SnowDrift, 0.3f, 0.8f); m.Disc(sp.Value + V(0, 0.014f, 0), r, 9, Pal.GlacierD, 0.3f, 0.78f); });
        }
        if (!built)
            for (int q = 0; q < 2; q++)
            {
                var sp = Spot(0.45f, 0.88f, 0.12f); if (!sp.HasValue) continue;
                float sz = g.R(0.07f, 0.12f); var p = sp.Value;
                WithMat(GrimTex.Rock, () => m.Blob(p + V(0, sz * 0.4f, 0), V(sz * 1.2f, sz, sz), Pal.Rock.Lerp(Pal.RockD, g.F()), 6, 3, 0.3f, g.I(999)));
                WithMat(GrimTex.Snow, () => m.Blob(p + V(0, sz * 1.15f, 0), V(sz * 0.9f, sz * 0.3f, sz * 0.75f), Pal.Snow, 6, 2, 0.2f, g.I(999), null, true));
            }
        for (int q = 0; q < 4; q++) { var sp = Spot(0, 0.88f, 0.04f); if (sp.HasValue) AddProp(Prop.TallGrass, sp.Value, g.R(0.7f, 1.1f), new Color(0.95f, 0.9f, 0.85f)); }
    }

    // ---------- rivers ----------

    /// Water lying on the land, drawn solid (the sea's see-through water foams where it is shallow): the river's colour, darker,
    /// in the ice's smooth finish so that it catches the sky.
    static Color StillWater(float f) { var r = Pal.River; return new Color(r.R * 0.55f * f, r.G * 0.62f * f, r.B * 0.68f * f); }

    /// A river in the textured mood: a muddy bank, a stony bed, and water that is the water of the lakes and seas.
    void GrimRiver(List<Vector3> path, Vector3 t0, Vector3 t1, float tileY)
    {
        var m = k.S; var md = Mood.Cur;
        WithMat(GrimTex.Mud, () => Ribbon(m, path, t0, t1, 0.56f, 0.008f, Pal.RiverBank, tileY));
        WithMat(GrimTex.Gravel, () => Ribbon(m, path, t0, t1, 0.4f, 0.013f, Pal.Dk(Pal.RiverBank, 0.62f), float.NaN));
        var w = StillWater(1);
        WithMat(GrimTex.Ice, () => Ribbon(m, path, t0, t1, 0.32f, 0.018f, w, float.NaN));
        // stones and reeds along the banks
        for (int q = 1; q < path.Count - 1; q += 3)
        {
            var d = path[q + 1] - path[q - 1]; d.Y = 0; if (d.LengthSquared() < 1e-6f) continue; d = d.Normalized();
            var nrm = V(-d.Z, 0, d.X) * (g.F() < 0.5f ? 1 : -1);
            var at = path[q] + nrm * g.R(0.22f, 0.27f);
            float f = g.F();
            if (f < 0.4f) AddProp(Prop.Rock, at, g.R(0.04f, 0.07f));
            else if (f < 0.7f) AddProp(Prop.Reed, at, g.R(0.6f, 0.9f));
        }
    }
    /// Where rivers meet, rise or end: a pool of the same.
    void GrimRiverPool(Vector3 hub, float r)
    {
        var m = k.S; var md = Mood.Cur;
        WithMat(GrimTex.Mud, () => m.Disc(hub + V(0, 0.008f, 0), r + 0.1f, 9, Pal.RiverBank, 0.3f));
        WithMat(GrimTex.Gravel, () => m.Disc(hub + V(0, 0.013f, 0), r + 0.02f, 9, Pal.Dk(Pal.RiverBank, 0.62f), 0.3f));
        WithMat(GrimTex.Ice, () => m.Disc(hub + V(0, 0.018f, 0), r, 9, StillWater(1), 0.3f));
    }

    // ---------- the land's works ----------

    /// The works in the textured mood. False where the older builder still draws it (boats, the well).
    bool GrimWork(Tile t, Rng gi, Color team)
    {
        switch (t.improvement)
        {
            case "farm": GrimFarm(gi); return true;
            case "mine": GrimMine(gi); return true;
            case "quarry": GrimQuarry(gi); return true;
            case "lumbercamp": GrimLumber(gi); return true;
            case "pasture": GrimPasture(gi); return true;
            case "camp": GrimCamp(gi); return true;
            case "plantation": GrimPlantation(t, gi, team); return true;
        }
        return false;
    }
    static readonly Color Earth = new("#6e5640"), EarthD = new("#5a4532"), Wheat = new("#d6aa45"), WheatD = new("#a88a3c"), Greens = new("#56703a"), Hay = new("#b89a58");

    /// A dry-stone wall from a to b: rough stones laid in a line, a coping of upright ones.
    void StoneWall(Vector3 a, Vector3 b, Rng x, float h = 0.05f)
    {
        var m = k.S; var d = b - a; float len = d.Length(); if (len < 0.01f) return;
        float yaw = Mathf.RadToDeg(Mathf.Atan2(-d.Z, d.X)); int n = Math.Max(2, (int)(len / 0.07f));
        WithMat(GrimTex.Fieldstone, () =>
        {
            using var _ = k.At(a, yaw);
            for (int q = 0; q < n; q++)
            {
                float u = (q + 0.5f) * len / n;
                m.BoxB(V(u, 0, x.R(-0.005f, 0.005f)), V(len / n * 1.02f, h * x.R(0.85f, 1.1f), 0.05f), Pal.Stone.Lerp(Pal.StoneD, x.F()), 0.85f, 0.8f);
            }
        });
    }
    /// A field: its soil, and rows of what grows in it.
    void Field(Vector3 at, float yaw, float w, float d, int kind, Rng x)
    {
        var m = k.S;
        using var _ = k.At(at, yaw);
        WithMat(GrimTex.Dirt, () => m.BoxB(V(0, 0, 0), V(w, 0.018f, d), kind == 1 ? EarthD : Earth, 1, 1));
        int rows = kind == 0 ? 7 : kind == 1 ? 8 : 5;
        for (int q = 0; q < rows; q++)
        {
            float z = -d / 2 + d * (q + 0.5f) / rows;
            switch (kind)
            {
                case 0: // wheat standing ripe
                    WithMat(GrimTex.Steppe, () => m.BoxB(V(0, 0.018f, z), V(w * 0.95f, 0.07f, d / rows * 0.78f), q % 2 == 0 ? Wheat : Pal.Lt(Wheat, 0.08f), 1, 0.5f, Pal.Lt(Wheat, 0.15f)));
                    break;
                case 1: // ploughed furrows
                    WithMat(GrimTex.Dirt, () => m.BoxB(V(0, 0.018f, z), V(w * 0.96f, 0.03f, d / rows * 0.6f), Earth, 1, 0.25f, Pal.Lt(Earth, 0.05f)));
                    break;
                case 2: // cabbages and roots
                    WithMat(GrimTex.Leaves, () => { for (float px = -w / 2 + 0.05f; px < w / 2 - 0.02f; px += 0.075f) m.Blob(V(px + x.R(-0.01f, 0.01f), 0.04f, z), V(0.03f, 0.025f, 0.03f), Greens.Lerp(Pal.Lt(Greens, 0.15f), x.F()), 5, 2, 0.2f, x.I(99), null, true); });
                    break;
            }
        }
        if (kind == 0)
        {
            // stooks of cut sheaves along one edge
            WithMat(GrimTex.Thatch, () => { for (int q = 0; q < 3; q++) m.Frustum(V(-w / 2 + 0.08f + q * 0.13f, 0.018f, d / 2 + 0.05f), 0.035f, 0.01f, 0.09f, 6, Hay, q); });
        }
    }
    void Haystack(Vector3 p, float sc) => WithMat(GrimTex.Thatch, () => { k.S.Frustum(p, 0.09f * sc, 0.08f * sc, 0.08f * sc, 8, Hay, 0, null, 1, 0); k.S.Blob(p + V(0, 0.08f * sc, 0), V(0.08f * sc, 0.09f * sc, 0.08f * sc), Hay, 8, 3, 0.1f, 3, Pal.Lt(Hay, 0.08f), true); });
    void Cart(Vector3 p, float yaw)
    {
        var m = k.S; using var _ = k.At(p, yaw);
        m.BoxB(V(0, 0.05f, 0), V(0.16f, 0.05f, 0.1f), Pal.Wood, 1, 1, Pal.LWood);
        foreach (float sz in new[] { -1f, 1f }) using (k.Rot(V(0, 0.05f, sz * 0.058f), 90, 0, 0)) m.Frustum(V(0, -0.006f, 0), 0.045f, 0.045f, 0.012f, 8, Pal.DWood, 0, null, 1, 2);
        m.Rod(V(0.08f, 0.06f, -0.03f), V(0.22f, 0.02f, -0.03f), 0.006f, Pal.DWood, 3); m.Rod(V(0.08f, 0.06f, 0.03f), V(0.22f, 0.02f, 0.03f), 0.006f, Pal.DWood, 3);
    }
    /// A barn: a long timber hall, the roof in the people's own way.
    void Barn(Vector3 p, float yaw)
    {
        var m = k.S; using var _ = k.At(p, yaw);
        m.BoxB(V(0, 0, 0), V(0.34f, 0.15f, 0.2f), Pal.Wood);
        m.Gable(V(0, 0.15f, 0), 0.38f, 0.26f, 0.13f, Pal.RoofT, Pal.Wood);
        m.Box(V(0, 0.06f, 0.101f), V(0.1f, 0.12f, 0.01f), Pal.DWood);
        m.Rod(V(-0.05f, 0.005f, 0.102f), V(0.05f, 0.115f, 0.102f), 0.005f, Pal.LWood, 3);
    }

    void GrimFarm(Rng x)
    {
        var m = k.S;
        // a patchwork of fields in front and to the sides; the steading at the back
        Field(V(-0.42f, 0, 0.36f), 10, 0.6f, 0.44f, 0, x);
        Field(V(0.42f, 0, 0.4f), -12, 0.56f, 0.44f, 1, x);
        Field(V(-0.66f, 0, -0.2f), 72, 0.44f, 0.3f, 2, x);
        Field(V(0.66f, 0, -0.14f), -70, 0.42f, 0.3f, 0, x);
        StoneWall(V(-0.78f, 0, 0.08f), V(-0.1f, 0, 0.13f), x);
        StoneWall(V(0.12f, 0, 0.14f), V(0.74f, 0, 0.08f), x);
        StoneWall(V(-0.02f, 0, 0.18f), V(0.02f, 0, 0.66f), x, 0.04f);
        // a track from the steading out through the fields
        WithMat(GrimTex.Dirt, () => { for (int q = 0; q < 6; q++) m.Disc(V(0.0f + 0.02f * (q % 2), 0.02f, -0.36f + q * 0.16f), 0.07f, 6, Pal.RoadD, q, 0.8f); });
        House(V(0.12f, 0, -0.6f), 8, 0.28f, 0.2f, 0.16f, Pal.Wall, Pal.RoofT);
        Barn(V(-0.26f, 0, -0.56f), -8);
        Haystack(V(-0.5f, 0, -0.42f), 1); Haystack(V(-0.56f, 0, -0.62f), 0.8f);
        Cart(V(0.36f, 0, -0.42f), 30);
        // a scarecrow in the wheat
        using (k.At(V(-0.36f, 0.02f, 0.32f), 20))
        {
            m.Rod(V(0, 0, 0), V(0, 0.2f, 0), 0.008f, Pal.DWood, 3); m.Rod(V(-0.06f, 0.15f, 0), V(0.06f, 0.15f, 0), 0.006f, Pal.DWood, 3);
            WithMat(GrimTex.Sackcloth, () => { m.Box(V(0, 0.13f, 0), V(0.05f, 0.06f, 0.03f), new Color("#6b5a40")); m.Blob(V(0, 0.21f, 0), V(0.022f, 0.024f, 0.022f), new Color("#a08a5c"), 5, 3, 0.1f, 2); });
            WithMat(GrimTex.Thatch, () => m.Frustum(V(0, 0.225f, 0), 0.035f, 0, 0.03f, 6, Hay));
        }
    }

    /// A crag: a cluster of broken rock, darker in its clefts, with shelves of bedding showing.
    void Crag(Vector3 c, Vector3 size, int seed)
    {
        var m = k.S; var x = new Rng(seed, 17);
        WithMat(GrimTex.Rock, () =>
        {
            for (int q = 0; q < 6; q++)
            {
                float a = q * 1.05f + x.R(-0.3f, 0.3f), d = q == 0 ? 0 : x.R(0.35f, 0.75f);
                var p = c + V(Mathf.Cos(a) * d * size.X, 0, Mathf.Sin(a) * d * size.Z * 0.8f);
                float hy = size.Y * (q == 0 ? 1 : x.R(0.45f, 0.8f)), rx = size.X * (q == 0 ? 0.55f : x.R(0.3f, 0.45f));
                var col = (q % 2 == 0 ? Pal.Rock : Pal.RockD).Lerp(Pal.RockD, x.F() * 0.4f);
                m.Blob(p + V(0, hy * 0.35f, 0), V(rx, hy, rx * x.R(0.7f, 1f)), col, 6, 3, 0.38f, x.I(999), Pal.Lt(col, 0.06f));
            }
            for (int q = 0; q < 3; q++)
            {
                var p = c + V(x.R(-0.4f, 0.4f) * size.X, size.Y * x.R(0.2f, 0.7f), size.Z * x.R(0.3f, 0.55f));
                using (k.Rot(p, x.R(-8, 8), x.R(-25, 25), x.R(-10, 10))) m.Box(V(0, 0, 0), V(size.X * x.R(0.3f, 0.5f), 0.04f, 0.12f), Pal.Lt(Pal.RockD, 0.05f));
            }
        });
    }

    void GrimMine(Rng x)
    {
        var m = k.S;
        using var _ = k.At(V(0, 0, 0), -18, 0.85f);
        // the hillside the adit is driven into
        Crag(V(0, 0, -0.66f), V(0.62f, 0.42f, 0.36f), 11);
        Crag(V(-0.6f, 0, -0.34f), V(0.28f, 0.2f, 0.24f), 12);
        // the adit: a dark mouth propped with timber sets
        m.Box(V(0, 0.13f, -0.29f), V(0.24f, 0.26f, 0.16f), new Color("#141114"));
        for (int q = 0; q < 2; q++)
        {
            float z = -0.2f + q * 0.07f;
            m.Rod(V(-0.13f, 0, z), V(-0.12f, 0.3f, z), 0.022f, Pal.Wood, 5); m.Rod(V(0.13f, 0, z), V(0.12f, 0.3f, z), 0.022f, Pal.Wood, 5);
            m.Box(V(0, 0.31f, z), V(0.34f, 0.045f, 0.05f), Pal.DWood);
        }
        k.G.Blob(V(0.17f, 0.25f, -0.13f), V(0.02f, 0.026f, 0.02f), new Color("#ffc65a"), 4, 3, 0, 1);
        // rails out to the tip, a tub of ore on them
        foreach (float sx in new[] { -1f, 1f }) WithMat(GrimTex.Iron, () => m.Rod(V(sx * 0.05f, 0.014f, -0.2f), V(sx * 0.05f + 0.06f, 0.014f, 0.62f), 0.008f, Pal.DSteel, 3));
        for (int q = 0; q < 7; q++) m.Box(V(0.01f * q, 0.006f, -0.14f + q * 0.12f), V(0.17f, 0.012f, 0.03f), Pal.DWood);
        using (k.At(V(0.04f, 0.014f, 0.3f), 4))
        {
            WithMat(GrimTex.Iron, () => m.BoxB(V(0, 0.02f, 0), V(0.11f, 0.07f, 0.15f), new Color("#4a4440"), 1.1f, 1.1f));
            WithMat(GrimTex.Rock, () => m.Blob(V(0, 0.09f, 0), V(0.05f, 0.03f, 0.07f), Pal.RockD, 6, 2, 0.3f, 3, null, true));
            m.Blob(V(0.02f, 0.11f, 0.02f), V(0.016f, 0.014f, 0.016f), Pal.Gold, 4, 2, 0.2f, 4);
        }
        // the spoil heaps
        WithMat(GrimTex.Gravel, () =>
        {
            m.Blob(V(0.36f, 0.0f, 0.66f), V(0.24f, 0.16f, 0.2f), new Color("#5e5852"), 9, 3, 0.15f, 21, null, true);
            m.Blob(V(-0.52f, 0.0f, 0.36f), V(0.2f, 0.12f, 0.18f), new Color("#67605a"), 9, 3, 0.15f, 22, null, true);
        });
        // a headframe over the shaft: four legs, a wheel, the rope down
        using (k.At(V(0.5f, 0, -0.18f), 0))
        {
            foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) m.Rod(V(sx * 0.1f, 0, sz * 0.08f), V(sx * 0.04f, 0.5f, sz * 0.04f), 0.014f, Pal.Wood, 4);
            m.Rod(V(-0.08f, 0.24f, -0.06f), V(0.08f, 0.24f, -0.06f), 0.01f, Pal.DWood, 3); m.Rod(V(-0.08f, 0.24f, 0.06f), V(0.08f, 0.24f, 0.06f), 0.01f, Pal.DWood, 3);
            m.Box(V(0, 0.5f, 0), V(0.12f, 0.03f, 0.12f), Pal.DWood);
            WithMat(GrimTex.Iron, () =>
            {
                int n = 10; for (int q = 0; q < n; q++) { float a0 = Mathf.Tau * q / n, a1 = Mathf.Tau * (q + 1) / n; m.Rod(V(Mathf.Cos(a0) * 0.08f, 0.6f + Mathf.Sin(a0) * 0.08f, 0), V(Mathf.Cos(a1) * 0.08f, 0.6f + Mathf.Sin(a1) * 0.08f, 0), 0.007f, Pal.DSteel, 3); }
                m.Rod(V(-0.08f, 0.6f, 0), V(0.08f, 0.6f, 0), 0.005f, Pal.DSteel, 3); m.Rod(V(0, 0.52f, 0), V(0, 0.68f, 0), 0.005f, Pal.DSteel, 3);
            });
            m.Rod(V(0.08f, 0.6f, 0), V(0.08f, 0.02f, 0), 0.003f, Pal.Ivory, 3);
            WithMat(GrimTex.Rock, () => m.Disc(V(0, 0.006f, 0), 0.08f, 6, new Color("#121012")));
        }
        // the winding house
        using (k.At(V(-0.3f, 0, -0.08f), 15))
        {
            m.BoxB(V(0, 0, 0), V(0.2f, 0.12f, 0.15f), Pal.Wood);
            m.Gable(V(0, 0.12f, 0), 0.24f, 0.2f, 0.09f, Pal.RoofT, Pal.Wood);
        }
        // pit props stacked
        for (int q = 0; q < 3; q++) using (k.Rot(V(-0.6f, 0.02f + (q == 2 ? 0.035f : 0), 0.0f + (q == 2 ? 0.02f : q * 0.04f)), 0, 70, 90)) m.Frustum(V(0, -0.14f, 0), 0.018f, 0.018f, 0.28f, 5, Pal.Wood, 0, Pal.LWood, 1, 2);
    }

    void GrimQuarry(Rng x)
    {
        var m = k.S;
        // the working face: the raw rock above, cut back in benches below it
        var pale = new Color("#b9b2a2"); var rough = Pal.Rock;
        Crag(V(-0.05f, 0, -0.74f), V(0.7f, 0.46f, 0.3f), 31);
        Crag(V(-0.7f, 0, -0.38f), V(0.24f, 0.22f, 0.26f), 32);
        WithMat(GrimTex.Ashlar, () =>
        {
            m.BoxB(V(-0.08f, 0, -0.5f), V(0.98f, 0.36f, 0.24f), pale, 1, 1, Pal.Lt(pale, 0.08f));
            m.BoxB(V(-0.12f, 0, -0.33f), V(0.86f, 0.22f, 0.16f), Pal.Dk(pale, 0.94f), 1, 1, Pal.Lt(pale, 0.06f));
            m.BoxB(V(-0.18f, 0, -0.2f), V(0.66f, 0.1f, 0.14f), pale, 1, 1, Pal.Lt(pale, 0.1f));
            // cut blocks waiting to go
            foreach (var (p, sz) in new[] { (V(0.48f, 0, 0.36f), 0.13f), (V(0.64f, 0, 0.24f), 0.11f), (V(0.52f, 0.1f, 0.33f), 0.1f), (V(0.34f, 0, 0.52f), 0.1f), (V(-0.46f, 0, 0.5f), 0.12f), (V(-0.3f, 0, 0.58f), 0.1f) })
                using (k.At(p, x.R(-15, 15))) m.BoxB(V(0, 0, 0), V(sz * 1.4f, sz * 0.75f, sz), Pal.Lt(pale, x.R(0, 0.1f)));
        });
        // chips and rubble across the floor
        WithMat(GrimTex.Gravel, () =>
        {
            m.Disc(V(0.05f, 0.008f, 0.05f), 0.62f, 9, new Color("#8e877a"), 0.2f, 0.75f);
            m.Blob(V(-0.62f, 0, 0.12f), V(0.18f, 0.1f, 0.15f), new Color("#a39c8e"), 8, 3, 0.2f, 33, null, true);
        });
        // a treadwheel crane: an A-frame, a jib, the wheel beside it
        using (k.At(V(0.52f, 0, -0.18f), -30))
        {
            m.Rod(V(-0.08f, 0, 0.05f), V(0, 0.5f, 0), 0.014f, Pal.Wood, 4); m.Rod(V(0.08f, 0, 0.05f), V(0, 0.5f, 0), 0.014f, Pal.Wood, 4); m.Rod(V(0, 0, -0.12f), V(0, 0.5f, 0), 0.014f, Pal.Wood, 4);
            m.Rod(V(0, 0.48f, 0), V(0.05f, 0.42f, 0.32f), 0.012f, Pal.DWood, 4);
            m.Rod(V(0.05f, 0.42f, 0.32f), V(0.05f, 0.14f, 0.32f), 0.003f, Pal.Ivory, 3);
            WithMat(GrimTex.Ashlar, () => m.BoxB(V(0.05f, 0.04f, 0.32f), V(0.1f, 0.08f, 0.08f), pale));
            int n = 10; for (int q = 0; q < n; q++) { float a0 = Mathf.Tau * q / n, a1 = Mathf.Tau * (q + 1) / n; foreach (float sx in new[] { -0.03f, 0.03f }) m.Rod(V(-0.16f + sx, 0.13f + Mathf.Sin(a0) * 0.12f, Mathf.Cos(a0) * 0.12f), V(-0.16f + sx, 0.13f + Mathf.Sin(a1) * 0.12f, Mathf.Cos(a1) * 0.12f), 0.007f, Pal.Wood, 3); }
            m.Rod(V(-0.2f, 0.13f, 0), V(-0.12f, 0.13f, 0), 0.01f, Pal.DWood, 3);
        }
        // a sledge with a block lashed on, and the masons' lodge
        using (k.At(V(-0.1f, 0, 0.42f), 12))
        {
            m.Rod(V(-0.1f, 0.01f, -0.04f), V(0.12f, 0.02f, -0.04f), 0.01f, Pal.DWood, 3); m.Rod(V(-0.1f, 0.01f, 0.04f), V(0.12f, 0.02f, 0.04f), 0.01f, Pal.DWood, 3);
            WithMat(GrimTex.Ashlar, () => m.BoxB(V(0, 0.02f, 0), V(0.14f, 0.07f, 0.1f), pale));
        }
        House(V(-0.6f, 0, -0.1f), 70, 0.2f, 0.16f, 0.12f, Pal.Wall, Pal.RoofT, 1, false);
    }

    void GrimLumber(Rng x)
    {
        var m = k.S;
        // a clearing of stumps, the wood still standing at its back
        foreach (var p in new[] { V(0.46f, 0, 0.36f), V(0.62f, 0, 0.12f), V(-0.12f, 0, 0.62f), V(0.24f, 0, 0.62f), V(-0.68f, 0, 0.08f), V(0.7f, 0, -0.18f) })
            AddProp(Prop.Stump, pt + p, x.R(0.8f, 1.1f));
        foreach (var p in new[] { V(-0.62f, 0, -0.46f), V(0.6f, 0, -0.5f), V(0.2f, 0, -0.78f), V(-0.82f, 0, -0.12f) })
            AddProp(x.F() < 0.6f ? Prop.Conifer : Prop.Pine, pt + p, x.R(0.6f, 0.85f), Leaf(0.08f));
        // stacks of trimmed logs
        void Stack(Vector3 at, float yaw, float len)
        {
            using var _ = k.At(at, yaw);
            int[] rows = { 3, 2, 1 }; float r = 0.035f;
            for (int row = 0; row < 3; row++)
                for (int q = 0; q < rows[row]; q++)
                {
                    float px = (q - (rows[row] - 1) / 2f) * r * 2.05f, py = r + row * r * 1.75f;
                    WithMat(GrimTex.Bark, () => m.Rod(V(px, py, -len / 2), V(px, py, len / 2), r, r * 0.95f, new Color("#5a4634"), 6));
                }
            WithMat(GrimTex.Timber, () => { foreach (float sz in new[] { -1f, 1f }) for (int row = 0; row < 3; row++) for (int q = 0; q < rows[row]; q++) { float px = (q - (rows[row] - 1) / 2f) * r * 2.05f, py = r + row * r * 1.75f; using (k.Rot(V(px, py, sz * (len / 2 + 0.002f)), 90, 0, 0)) m.Disc(V(0, 0, 0), r * 0.92f, 6, Pal.LWood); } });
        }
        Stack(V(-0.48f, 0, 0.36f), 70, 0.42f);
        Stack(V(0.44f, 0, -0.16f), 10, 0.36f);
        // a sawpit trestle with a log on it, a chopping block with the axe in it
        using (k.At(V(-0.12f, 0, -0.32f), 20))
        {
            foreach (float sx in new[] { -0.12f, 0.12f }) { m.Rod(V(sx, 0, -0.04f), V(sx, 0.12f, 0), 0.008f, Pal.DWood, 3); m.Rod(V(sx, 0, 0.04f), V(sx, 0.12f, 0), 0.008f, Pal.DWood, 3); }
            WithMat(GrimTex.Bark, () => m.Rod(V(-0.2f, 0.14f, 0), V(0.22f, 0.14f, 0), 0.03f, 0.027f, new Color("#5a4634"), 6));
            WithMat(GrimTex.Iron, () => m.Box(V(0.05f, 0.2f, 0), V(0.004f, 0.1f, 0.05f), Pal.Steel));
        }
        using (k.At(V(0.2f, 0, -0.44f), 0))
        {
            m.Frustum(V(0, 0, 0), 0.045f, 0.045f, 0.05f, 7, Pal.Wood, 0, Pal.LWood);
            m.Rod(V(0, 0.05f, 0), V(0.05f, 0.14f, 0.02f), 0.006f, Pal.DWood, 3); WithMat(GrimTex.Iron, () => m.Box(V(0.004f, 0.052f, 0), V(0.03f, 0.02f, 0.006f), Pal.Steel));
        }
        WithMat(GrimTex.Timber, () => m.Disc(V(0.1f, 0.008f, -0.36f), 0.24f, 8, new Color("#a08566"), 0.4f, 0.7f));
        House(V(-0.18f, 0, -0.66f), -8, 0.28f, 0.2f, 0.14f, Pal.Wood, Pal.RoofT, 1, true);
    }

    void GrimPasture(Rng x)
    {
        var m = k.S;
        // a ring of dry-stone wall with a timber gate at the front
        var ring = new Vector3[8];
        for (int q = 0; q < 8; q++) { float a = Mathf.Tau * q / 8 + 0.2f; ring[q] = V(Mathf.Cos(a) * 0.78f, 0, Mathf.Sin(a) * 0.7f); }
        for (int q = 0; q < 8; q++) if (q != 1) StoneWall(ring[q], ring[(q + 1) % 8], x, 0.055f);
        Fence(ring[1], ring[1].Lerp(ring[2], 0.45f), 2);
        // the flock: wool in sackcloth's weave, faces dark
        foreach (var (p, yaw) in new[] { (V(-0.46f, 0, -0.22f), 40f), (V(0.42f, 0, -0.3f), -70f), (V(-0.22f, 0, 0.48f), 120f), (V(0.5f, 0, 0.3f), 200f), (V(-0.55f, 0, 0.2f), 260f), (V(0.18f, 0, 0.46f), 10f) })
            WithMat(GrimTex.Sackcloth, () => Sheep(p, yaw, new Color("#d9cfb8")));
        WithMat(GrimTex.Hide, () =>
        {
            Quadruped(V(0.26f, 0, -0.5f), 110, 0.34f, new Color("#5b3e2a"), new Color("#3a281c"), false);
            Quadruped(V(-0.3f, 0, -0.52f), 60, 0.32f, new Color("#2f2622"), new Color("#1e1816"), false);
        });
        // a trough and a hay rack, the shepherd's round hut
        WithMat(GrimTex.Timber, () => m.BoxB(V(0.52f, 0, -0.02f), V(0.22f, 0.05f, 0.07f), Pal.DWood, 1, 1, new Color("#3f5560")));
        Haystack(V(-0.5f, 0, -0.04f), 0.9f);
        using (k.At(V(0.0f, 0, -0.66f), 0))
        {
            WithMat(GrimTex.Fieldstone, () => m.Frustum(V(0, 0, 0), 0.12f, 0.115f, 0.11f, 9, Pal.Stone, 0, null, 1, 0));
            WithMat(GrimTex.Thatch, () => m.Frustum(V(0, 0.11f, 0), 0.15f, 0, 0.14f, 9, Hay));
            m.Box(V(0, 0.045f, 0.12f), V(0.05f, 0.09f, 0.01f), Pal.DWood);
        }
    }

    void GrimCamp(Rng x)
    {
        var m = k.S;
        // hide tents on their poles
        foreach (var (at, yaw, col) in new[] { (V(-0.46f, 0, -0.44f), 20f, new Color("#8a6a4a")), (V(0.4f, 0, -0.5f), -25f, new Color("#76583c")), (V(-0.62f, 0, 0.1f), 60f, new Color("#9a7a56")) })
            using (k.At(at, yaw))
            {
                WithMat(GrimTex.Hide, () => m.Frustum(V(0, 0, 0), 0.22f, 0.025f, 0.34f, 7, col, 0.5f, null, 1, 0));
                m.Tri(V(-0.06f, 0, 0.19f), V(0.06f, 0, 0.19f), V(0, 0.18f, 0.11f), new Color("#1d1814"), V(0, 0.1f, -1));
                for (int q = 0; q < 3; q++) { float a = q * 2.1f; m.Rod(V(0, 0.3f, 0), V(Mathf.Cos(a) * 0.04f, 0.42f, Mathf.Sin(a) * 0.04f), 0.006f, Pal.DWood, 3); }
            }
        // the fire in a ring of stones, a spit over it
        WithMat(GrimTex.Rock, () => { for (int q = 0; q < 8; q++) { float a = Mathf.Tau * q / 8; m.Blob(V(-0.05f + Mathf.Cos(a) * 0.1f, 0.012f, 0.46f + Mathf.Sin(a) * 0.08f), V(0.025f, 0.02f, 0.022f), Pal.RockD, 5, 2, 0.3f, q); } });
        WithMat(GrimTex.Ash, () => m.Disc(V(-0.05f, 0.01f, 0.46f), 0.08f, 7, new Color("#2a2420")));
        Flame(V(-0.05f, 0.015f, 0.46f), 0.04f);
        m.Rod(V(-0.17f, 0, 0.46f), V(-0.15f, 0.12f, 0.46f), 0.006f, Pal.DWood, 3); m.Rod(V(0.07f, 0, 0.46f), V(0.05f, 0.12f, 0.46f), 0.006f, Pal.DWood, 3); m.Rod(V(-0.19f, 0.115f, 0.46f), V(0.09f, 0.115f, 0.46f), 0.005f, Pal.DWood, 3);
        // a rack of pelts drying
        using (k.At(V(0.5f, 0, 0.22f), -20))
        {
            m.Rod(V(-0.14f, 0, 0), V(-0.14f, 0.24f, 0), 0.01f, Pal.DWood, 3); m.Rod(V(0.14f, 0, 0), V(0.14f, 0.24f, 0), 0.01f, Pal.DWood, 3); m.Rod(V(-0.16f, 0.23f, 0), V(0.16f, 0.23f, 0), 0.008f, Pal.Wood, 3);
            WithMat(GrimTex.Leather, () =>
            {
                m.Quad2(V(-0.12f, 0.22f, 0.005f), V(-0.02f, 0.22f, 0.005f), V(-0.03f, 0.08f, 0.005f), V(-0.11f, 0.06f, 0.005f), new Color("#7a5232"));
                m.Quad2(V(0.01f, 0.22f, 0.005f), V(0.12f, 0.22f, 0.005f), V(0.11f, 0.09f, 0.005f), V(0.02f, 0.07f, 0.005f), new Color("#9c7a55"));
            });
        }
        // antlers and a skull by the tent
        WithMat(GrimTex.Bone, () =>
        {
            m.Blob(V(0.2f, 0.03f, -0.22f), V(0.035f, 0.03f, 0.05f), Pal.Ivory, 5, 3, 0.1f, 2);
            foreach (float sx in new[] { -1f, 1f }) { m.Rod(V(0.2f + sx * 0.02f, 0.05f, -0.22f), V(0.2f + sx * 0.09f, 0.14f, -0.25f), 0.006f, Pal.Ivory, 3); m.Rod(V(0.2f + sx * 0.06f, 0.1f, -0.24f), V(0.2f + sx * 0.08f, 0.16f, -0.2f), 0.005f, 0, Pal.Ivory, 3); }
        });
        Crate(V(-0.28f, 0, -0.16f), 0.08f); Barrel(V(-0.16f, 0, -0.2f), 0.04f);
    }

    void GrimPlantation(Tile t, Rng x, Color team)
    {
        var m = k.S;
        Color fruit = t.resource switch { "wine" => new Color("#4b2340"), "silk" => new Color("#e8e2da"), "spice" => new Color("#a8352a"), "incense" => new Color("#b98a3c"), _ => new Color("#c46a3a") };
        bool vines = t.resource == "wine";
        for (int r = 0; r < 5; r++)
        {
            float z = -0.36f + r * 0.22f; float half = r == 0 || r == 4 ? 0.52f : 0.76f;
            WithMat(GrimTex.Dirt, () => m.BoxB(V(0, 0, z), V(half * 2, 0.025f, 0.12f), Earth, 1, 0.5f, Pal.Lt(Earth, 0.06f)));
            if (vines)
            {
                // trellis posts with the wire between, vines along it
                for (float px = -half + 0.06f; px < half; px += 0.24f) m.Rod(V(px, 0, z), V(px, 0.14f, z), 0.006f, Pal.DWood, 3);
                m.Rod(V(-half + 0.06f, 0.12f, z), V(half - 0.06f, 0.12f, z), 0.002f, Pal.DSteel, 3);
            }
            for (float px = -half + 0.08f; px < half - 0.02f; px += 0.11f)
            {
                if (Math.Abs(px) < 0.24f && r > 0 && r < 4 && z > -0.2f) continue;
                float h = vines ? 0.1f : 0.07f;
                WithMat(GrimTex.Leaves, () => m.Blob(V(px, h, z), V(0.06f, vines ? 0.045f : 0.06f, 0.05f), Greens.Lerp(new Color("#3f5a2c"), x.F()), 6, 3, 0.25f, x.I(99), Pal.Lt(Greens, 0.1f)));
                m.Blob(V(px + 0.025f, h - 0.01f, z + 0.035f), V(0.018f, 0.02f, 0.018f), fruit, 4, 2, 0, 1);
            }
        }
        House(V(-0.12f, 0, -0.68f), 5, 0.26f, 0.18f, 0.14f, Pal.Wall, team, 1, false);
        WithMat(GrimTex.Timber, () => { for (int q = 0; q < 3; q++) m.Frustum(V(0.3f + q * 0.08f, 0, -0.64f), 0.03f, 0.036f, 0.045f, 7, Pal.LWood, 0, fruit); });
        Crate(V(0.56f, 0, -0.56f), 0.08f);
    }
}
