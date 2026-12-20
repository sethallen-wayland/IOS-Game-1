// What stands on the ground of the 3D map: the scattered instanced props, improvements, quarters, resources, ruins and lairs.
using System;
using System.Collections.Generic;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game.Map3D;

/// The meshes of the instanced props, built once.
public static class PropMeshes
{
    static readonly ArrayMesh?[] cache = new ArrayMesh?[(int)Prop.Count];
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    /// Props too small to matter from far away: hidden when the camera is high, and they cast no shadow.
    public static bool Small(Prop p) => p == Prop.Tuft || p == Prop.Reed || p == Prop.Rock || GrimFlora.Small(p);
    static readonly ArrayMesh?[] farCache = new ArrayMesh?[(int)Prop.Count];
    /// Throws the meshes away (the mood changed: they are built again in its colours and shapes when next asked for).
    public static void Forget() { Array.Clear(cache); Array.Clear(farCache); }
    /// The same prop for a camera high above the map: a handful of triangles with the same outline and colours.
    public static ArrayMesh GetFar(Prop kind)
    {
        if (farCache[(int)kind] is ArrayMesh have) return have;
        var m = new MB(); MB.MatMap = Mood.Cur.Textured ? GrimTex.Props() : null;
        try {
        if (GrimFlora.BuildFar(m, kind)) return farCache[(int)kind] = m.Build();
        switch (kind)
        {
            case Prop.Conifer:
            case Prop.ConiferSnow:
            {
                var c1 = Pal.Conifer; bool snow = kind == Prop.ConiferSnow;
                m.Frustum(V(0, 0.1f, 0), 0.29f, 0.1f, 0.5f, 4, snow ? Pal.ConiferSnowy : Pal.Lt(c1, 0.04f), 0, null, 1, 0);
                m.Frustum(V(0, 0.6f, 0), 0.17f, 0, 0.41f, 4, snow ? Pal.Snow : Pal.Lt(c1, 0.14f), 0.6f, null, 1, 0);
                break;
            }
            case Prop.Broadleaf:
            {
                var c1 = Pal.Broadleaf;
                if (Mood.Cur.Gnarled) m.Blob(V(0.08f, 0.52f, 0.02f), V(0.33f, 0.3f, 0.29f), Pal.Lt(c1, 0.05f), 5, 2, 0.2f, 5, Pal.Lt(c1, 0.14f));
                else m.Blob(V(0, 0.56f, 0), V(0.31f, 0.4f, 0.31f), Pal.Lt(c1, 0.05f), 5, 2, 0.12f, 5, Pal.Lt(c1, 0.14f));
                break;
            }
            case Prop.Cactus:
                m.Frustum(V(0, 0, 0), 0.06f, 0.04f, 0.38f, 4, Pal.Cactus); m.Box(V(0.02f, 0.2f, 0), V(0.24f, 0.05f, 0.05f), Pal.Cactus);
                break;
            case Prop.DeadTree:
                m.Rod(V(0, 0, 0), V(0.03f, 0.74f, 0), 0.05f, 0.012f, Pal.DeadWood, 3);
                m.Rod(V(0.01f, 0.36f, 0), V(0.22f, 0.6f, 0.04f), 0.022f, 0, Pal.DeadWood, 3); m.Rod(V(0.02f, 0.46f, 0), V(-0.18f, 0.7f, -0.05f), 0.02f, 0, Pal.DeadWood, 3);
                break;
            default: return farCache[(int)kind] = Get(kind);
        }
        return farCache[(int)kind] = m.Build();
        } finally { MB.MatMap = null; }
    }
    /// Potential Graphic Change: fuller trees, rocks and plants for the "Grim (textured)" mood, each part of its own material.
    static bool GrimProp(MB m, Prop kind)
    {
        var g = new Rng(5, (int)kind);
        switch (kind)
        {
            case Prop.Conifer:
            case Prop.ConiferSnow:
            {
                // a spruce: a bare foot of trunk, then seven drooping whorls of needles narrowing to a spire
                bool snow = kind == Prop.ConiferSnow; var c1 = Pal.Conifer;
                m.Mat = GrimTex.Bark; m.Frustum(V(0, 0, 0), 0.05f, 0.03f, 0.3f, 6, Pal.DWood, 0, null, 1, 0);
                for (int q = 0; q < 6; q++) { float a = q * 1.1f; m.Rod(V(0, 0.03f, 0), V(Mathf.Cos(a) * 0.08f, 0, Mathf.Sin(a) * 0.08f), 0.022f, 0.004f, Pal.DWood, 3); }
                int tiers = 7; float y = 0.12f;
                for (int q = 0; q < tiers; q++)
                {
                    float t = q / (float)(tiers - 1), r = Mathf.Lerp(0.3f, 0.07f, t), hh = Mathf.Lerp(0.16f, 0.1f, t);
                    var col = Pal.Lt(c1, 0.03f * q);
                    m.Mat = GrimTex.Pinefoliage;
                    // the whorl's skirt droops below its base, then rises to the next
                    m.Frustum(V(0, y - hh * 0.25f, 0), r, r * 0.25f, hh, 9, col, q * 0.6f, null, 1, 0);
                    if (snow) { m.Mat = GrimTex.Snow; m.Frustum(V(0, y + hh * 0.2f, 0), r * 0.72f, r * 0.3f, hh * 0.35f, 9, Pal.Snow, q * 0.6f + 0.3f, null, 1, 0); }
                    y += hh * 0.62f;
                }
                m.Mat = GrimTex.Pinefoliage; m.Frustum(V(0, y - 0.02f, 0), 0.05f, 0, 0.14f, 6, snow ? Pal.Snow : Pal.Lt(c1, 0.2f));
                m.Mat = 0; return true;
            }
            case Prop.Broadleaf:
            {
                // an oak: a buttressed trunk that forks in three, a crown of several clumps, darker beneath
                var c1 = Pal.Broadleaf;
                m.Mat = GrimTex.Bark;
                m.Frustum(V(0, 0, 0), 0.065f, 0.04f, 0.32f, 7, Pal.Trunk, 0, null, 1, 0);
                for (int q = 0; q < 4; q++) { float a = q * 1.6f + 0.3f; m.Rod(V(0, 0.06f, 0), V(Mathf.Cos(a) * 0.1f, 0, Mathf.Sin(a) * 0.1f), 0.03f, 0.006f, Pal.Trunk, 4); }
                var forks = new[] { V(0.14f, 0.56f, 0.02f), V(-0.12f, 0.6f, 0.08f), V(0.0f, 0.66f, -0.13f) };
                foreach (var f in forks) m.Rod(V(0, 0.3f, 0), f, 0.034f, 0.012f, Pal.Trunk, 5);
                m.Mat = GrimTex.Leaves;
                m.Blob(V(0, 0.7f, 0), V(0.26f, 0.2f, 0.26f), c1, 9, 5, 0.18f, 5, Pal.Lt(c1, 0.12f));
                foreach (var f in forks) m.Blob(f + V(f.X * 0.6f, 0.04f, f.Z * 0.6f), V(0.17f, 0.14f, 0.17f), Pal.Lt(c1, 0.04f), 8, 4, 0.2f, (int)(f.X * 100) + 9, Pal.Lt(c1, 0.14f));
                m.Blob(V(0.04f, 0.52f, 0.03f), V(0.24f, 0.1f, 0.24f), Pal.Dk(c1, 0.86f), 8, 3, 0.2f, 11);
                m.Mat = 0; return true;
            }
            case Prop.DeadTree:
            {
                // a dead oak: split bark, a broken top, limbs that fork and fork again
                var w = Pal.DeadWood; m.Mat = GrimTex.Bark;
                m.Frustum(V(0, 0, 0), 0.06f, 0.035f, 0.42f, 6, w, 0, null, 1, 0);
                m.Frustum(V(0, 0.42f, 0), 0.035f, 0.012f, 0.12f, 5, w, 0.4f);
                for (int q = 0; q < 4; q++) { float a = q * 1.7f; m.Rod(V(0, 0.05f, 0), V(Mathf.Cos(a) * 0.1f, 0, Mathf.Sin(a) * 0.1f), 0.026f, 0.004f, w, 4); }
                var limbs = new[] { (V(0, 0.3f, 0), V(0.24f, 0.62f, 0.06f)), (V(0, 0.36f, 0), V(-0.22f, 0.7f, -0.06f)), (V(0, 0.22f, 0), V(-0.18f, 0.44f, 0.16f)), (V(0, 0.46f, 0), V(0.06f, 0.8f, -0.12f)) };
                foreach (var (a0, a1) in limbs)
                {
                    m.Rod(a0, a1, 0.024f, 0.008f, w, 4);
                    var mid = a0.Lerp(a1, 0.65f);
                    m.Rod(mid, mid + V(a1.X * 0.4f - 0.04f, 0.14f, a1.Z * 0.4f + 0.05f), 0.01f, 0, w, 3);
                    m.Rod(a1, a1 + V(a1.X * 0.3f, 0.08f, -a1.Z * 0.3f + 0.03f), 0.008f, 0, w, 3);
                }
                m.Mat = 0; return true;
            }
            case Prop.Rock:
            {
                // a cluster: one big weathered stone, two at its foot, cracked faces
                m.Mat = GrimTex.Rock; var c = Pal.Rock.Lerp(Pal.RockD, 0.4f);
                m.Blob(V(0, 0.26f, 0), V(0.85f, 0.6f, 0.7f), c, 7, 4, 0.32f, 77, Pal.Lt(c, 0.1f));
                m.Blob(V(0.75f, 0.12f, 0.35f), V(0.4f, 0.28f, 0.35f), Pal.RockD, 6, 3, 0.35f, 78);
                m.Blob(V(-0.6f, 0.1f, 0.45f), V(0.32f, 0.2f, 0.28f), c, 6, 3, 0.35f, 79);
                m.Mat = 0; return true;
            }
            case Prop.Cactus:
            {
                // a saguaro: ribbed, three arms that turn up
                float h = 0.42f; var cc = Pal.Cactus; m.Mat = GrimTex.Cactusskin;
                m.Frustum(V(0, 0, 0), 0.05f, 0.045f, h, 10, cc, 0, null, 1, 0); m.Blob(V(0, h, 0), V(0.045f, 0.04f, 0.045f), cc, 10, 3, 0, 1, null, true);
                foreach (var (y0, dx, dz, up) in new[] { (0.42f, 0.11f, 0f, 0.3f), (0.3f, -0.1f, 0.02f, 0.28f), (0.55f, 0.02f, -0.1f, 0.18f) })
                {
                    var a = V(0, h * y0, 0); var b = V(dx, h * y0 + 0.02f, dz);
                    m.Rod(a, b, 0.03f, 0.028f, cc, 8); m.Rod(b, b + V(0, h * up, 0), 0.028f, 0.022f, cc, 8); m.Blob(b + V(0, h * up, 0), V(0.022f, 0.02f, 0.022f), cc, 8, 2, 0, 2, null, true);
                }
                m.Mat = 0; return true;
            }
            case Prop.Reed:
            {
                // a clump: many blades, some bent, cat's-tail heads
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 2.4f, rr = 0.02f + 0.035f * (i % 3); var b = V(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr);
                    var tip = b + V(Mathf.Cos(a) * 0.05f, 0.18f + 0.05f * (i % 4), Mathf.Sin(a) * 0.05f);
                    m.Mat = GrimTex.Leaves; m.Rod(b, tip, 0.007f, 0.002f, Pal.Reed, 3);
                    if (i % 3 == 0) { m.Mat = GrimTex.Bark; m.Rod(tip - V(0, 0.07f, 0), tip - V(0, 0.01f, 0), 0.014f, Pal.ReedHead, 5); }
                }
                m.Mat = 0; return true;
            }
        }
        return false;
    }
    public static ArrayMesh Get(Prop kind)
    {
        if (cache[(int)kind] is ArrayMesh have) return have;
        var m = new MB(); var g = new Rng(3, (int)kind);
        MB.MatMap = Mood.Cur.Textured && kind != Prop.Cloud && kind != Prop.Tuft ? GrimTex.Props() : null;
        try {
        if (GrimFlora.Build(m, kind)) { }
        else if (Mood.Cur.Textured && GrimProp(m, kind)) { }
        else switch (kind)
        {
            case Prop.Conifer:
            case Prop.ConiferSnow:
            {
                var c1 = Pal.Conifer; bool snow = kind == Prop.ConiferSnow;
                m.Frustum(V(0, 0, 0), 0.05f, 0.04f, 0.2f, 5, Pal.DWood, 0, null, 1, 0);
                m.Frustum(V(0, 0.14f, 0), 0.3f, 0.13f, 0.32f, 6, snow ? Pal.ConiferSnowy : c1, 0, null, 1, 0);
                m.Frustum(V(0, 0.4f, 0), 0.23f, 0.09f, 0.3f, 6, snow ? Pal.Lt(c1, 0.5f) : Pal.Lt(c1, 0.08f), 0.5f, null, 1, 0);
                m.Frustum(V(0, 0.65f, 0), 0.15f, 0, 0.36f, 6, snow ? Pal.Snow : Pal.Lt(c1, 0.16f), 1f, null, 1, 0);
                break;
            }
            case Prop.Broadleaf:
            {
                var c1 = Pal.Broadleaf;
                if (Mood.Cur.Gnarled)
                {
                    // crooked: a trunk that bends twice, a bare limb, the crown low and off to one side
                    m.Rod(V(0, 0, 0), V(-0.07f, 0.2f, 0.02f), 0.055f, 0.045f, Pal.Trunk, 5); m.Rod(V(-0.07f, 0.2f, 0.02f), V(0.06f, 0.42f, -0.02f), 0.045f, 0.035f, Pal.Trunk, 5);
                    m.Rod(V(-0.03f, 0.27f, 0.01f), V(-0.27f, 0.5f, 0.06f), 0.024f, 0, Pal.Trunk, 3); m.Rod(V(0.06f, 0.42f, -0.02f), V(0.02f, 0.8f, -0.1f), 0.022f, 0, Pal.Trunk, 3);
                    m.Blob(V(0.15f, 0.56f, 0), V(0.27f, 0.19f, 0.25f), c1, 6, 4, 0.24f, 5, Pal.Lt(c1, 0.12f));
                    m.Blob(V(-0.07f, 0.52f, 0.1f), V(0.17f, 0.12f, 0.16f), Pal.Dk(c1, 0.86f), 5, 3, 0.24f, 9);
                    break;
                }
                m.Rod(V(0, 0, 0), V(0, 0.45f, 0), 0.045f, 0.035f, Pal.Trunk, 5);
                m.Blob(V(0, 0.66f, 0), V(0.3f, 0.3f, 0.3f), c1, 6, 4, 0.16f, 5, Pal.Lt(c1, 0.14f));
                m.Blob(V(0.1f, 0.48f, 0.06f), V(0.2f, 0.17f, 0.2f), Pal.Dk(c1, 0.9f), 5, 3, 0.16f, 9);
                break;
            }
            case Prop.DeadTree:
            {
                // bare: a leaning trunk and a few forked limbs
                var w = Pal.DeadWood; var top = V(0.04f, 0.5f, -0.01f);
                m.Rod(V(0, 0, 0), V(-0.02f, 0.26f, 0.01f), 0.05f, 0.04f, w, 5); m.Rod(V(-0.02f, 0.26f, 0.01f), top, 0.04f, 0.028f, w, 5);
                m.Rod(top, V(0.2f, 0.78f, 0.05f), 0.026f, 0, w, 4); m.Rod(top, V(-0.14f, 0.86f, -0.06f), 0.026f, 0, w, 4);
                m.Rod(V(-0.01f, 0.3f, 0.01f), V(-0.26f, 0.52f, 0.08f), 0.022f, 0, w, 3); m.Rod(V(0.01f, 0.38f, 0), V(0.24f, 0.5f, -0.1f), 0.02f, 0, w, 3);
                m.Rod(V(0.12f, 0.64f, 0.03f), V(0.3f, 0.66f, 0.12f), 0.012f, 0, Pal.Lt(w, 0.1f), 3); m.Rod(V(-0.06f, 0.7f, -0.03f), V(-0.22f, 0.74f, 0.04f), 0.012f, 0, Pal.Lt(w, 0.1f), 3);
                break;
            }
            case Prop.Rock: m.Blob(V(0, 0.3f, 0), V(1, 0.65f, 0.8f), Pal.Rock.Lerp(Pal.RockD, 0.4f), 5, 3, 0.28f, 77); break;
            case Prop.Tuft:
                m.NoGrade = true; // white: the colour is each tuft's own
                for (int i = 0; i < 3; i++) { float a = i * 2.1f; m.Frustum(V(Mathf.Cos(a) * 0.03f, 0, Mathf.Sin(a) * 0.03f), 0.022f, 0, 0.07f + 0.02f * i, 3, Colors.White, a); }
                break;
            case Prop.Cactus:
            {
                float h = 0.36f; var cc = Pal.Cactus;
                m.Frustum(V(0, 0, 0), 0.05f, 0.045f, h, 6, cc, 0, null, 1, 0); m.Frustum(V(0, h, 0), 0.045f, 0, 0.04f, 6, cc);
                m.Rod(V(0, h * 0.45f, 0), V(0.1f, h * 0.5f, 0), 0.03f, cc, 5); m.Rod(V(0.1f, h * 0.5f, 0), V(0.1f, h * 0.8f, 0), 0.03f, 0.02f, cc, 5);
                m.Rod(V(0, h * 0.3f, 0), V(-0.09f, h * 0.35f, 0), 0.03f, cc, 5); m.Rod(V(-0.09f, h * 0.35f, 0), V(-0.09f, h * 0.62f, 0), 0.03f, 0.02f, cc, 5);
                break;
            }
            case Prop.Reed:
                for (int i = 0; i < 4; i++)
                {
                    float a = i * 1.7f; var b = V(Mathf.Cos(a) * 0.04f, 0, Mathf.Sin(a) * 0.04f); var tip = b + V(Mathf.Cos(a) * 0.03f, 0.2f + 0.04f * i, Mathf.Sin(a) * 0.03f);
                    m.Rod(b, tip, 0.008f, Pal.Reed, 3);
                    if (i % 2 == 0) m.Rod(tip, tip + V(0, 0.06f, 0), 0.016f, Pal.ReedHead, 4);
                }
                break;
            case Prop.Cloud:
            {
                var c0 = Pal.Cloud;
                m.Blob(V(0, 0.2f, 0), V(1, 0.5f, 0.9f), c0, 7, 4, 0.14f, 21, Pal.CloudTop);
                m.Blob(V(0.6f, 0.1f, 0.3f), V(0.6f, 0.34f, 0.55f), c0, 6, 3, 0.14f, 22, Pal.CloudTop2);
                m.Blob(V(-0.55f, 0.1f, -0.2f), V(0.55f, 0.3f, 0.5f), c0, 6, 3, 0.14f, 23, Pal.CloudTop2);
                break;
            }
        }
        var mesh = m.Build();
        cache[(int)kind] = mesh;
        return mesh;
        } finally { MB.MatMap = null; }
    }
}

public sealed partial class TileBuilder
{
    // ---------- shared parts ----------
    void House(Vector3 p, float yaw, float w, float d, float h, Color wall, Color roof, float sc = 1, bool chimney = true)
    {
        using var _ = k.At(p, yaw, sc); var m = k.S;
        m.BoxB(V(0, 0, 0), V(w, h, d), wall);
        m.Gable(V(0, h, 0), w * 1.16f, d * 1.25f, h * 0.85f, roof, wall);
        m.Box(V(0, h * 0.4f, d / 2), V(w * 0.2f, h * 0.8f, 0.012f), Pal.DWood);
        Cities.Pane(k, V(w * 0.3f, h * 0.6f, d / 2), V(w * 0.14f, h * 0.3f, 0.012f));
        if (chimney) m.BoxB(V(w * 0.28f, h, -d * 0.2f), V(w * 0.14f, h * 0.95f, w * 0.14f), Pal.StoneD);
    }
    void Banner(Vector3 b, Color team, float poleH, float len, float hh)
    {
        var m = k.S; m.Rod(b - V(0, 0.05f, 0), b + V(0, poleH, 0), 0.012f, Pal.DWood, 4);
        var t = b + V(0, poleH, 0);
        m.Tri2(t, t + V(len, -hh * 0.5f, 0.03f), t + V(0, -hh, 0), team);
    }
    void Patch(Vector3 p, float yaw, float w, float d, Color a, Color b, int rows, float rh = 0.035f)
    {
        using var _ = k.At(p, yaw); var m = k.S;
        m.BoxB(V(0, 0, 0), V(w, 0.02f, d), a);
        for (int q = 0; q < rows; q++) m.BoxB(V(0, 0.02f, -d / 2 + d * (q + 0.5f) / rows), V(w * 0.96f, rh, d / rows * 0.55f), b);
    }
    void Fence(Vector3 a, Vector3 b, int posts)
    {
        var m = k.S;
        for (int q = 0; q <= posts; q++) { var at = a.Lerp(b, q / (float)posts); m.Rod(at, at + V(0, 0.1f, 0), 0.012f, Pal.DWood, 4); }
        m.Rod(a + V(0, 0.07f, 0), b + V(0, 0.07f, 0), 0.008f, Pal.Wood, 3);
    }
    void Crate(Vector3 p, float sz, Color? col = null) => k.S.BoxB(p, V(sz, sz * 0.8f, sz), col ?? Pal.Wood, 1, 1, Pal.LWood);
    void Barrel(Vector3 p, float r = 0.05f) { k.S.Frustum(p, r, r, r * 2.2f, 7, Pal.Wood, 0, Pal.LWood); k.S.Frustum(p + V(0, r * 0.9f, 0), r * 1.06f, r * 1.06f, r * 0.3f, 7, Pal.DSteel, 0, null, 1, 0); }
    void Sheep(Vector3 p, float yaw, Color wool)
    {
        using var _ = k.At(p, yaw); var m = k.S;
        m.Blob(V(0, 0.09f, 0), V(0.075f, 0.065f, 0.105f), wool, 6, 3, 0.1f, 3);
        m.Blob(V(0, 0.115f, 0.11f), V(0.035f, 0.038f, 0.045f), Pal.Dark, 5, 3, 0, 4);
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) m.Rod(V(sx * 0.04f, 0.05f, sz * 0.06f), V(sx * 0.04f, 0, sz * 0.06f), 0.012f, Pal.Dark, 3);
    }
    void Quadruped(Vector3 p, float yaw, float sc, Color col, Color mane, bool antlers)
    {
        using var _ = k.At(p, yaw, sc); var s = k.S;
        s.Blob(V(0, 0.42f, 0), V(0.125f, 0.135f, 0.29f), col, 6, 3, 0.03f, 1);
        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) s.Rod(V(sx * 0.08f, 0.38f, sz * 0.2f), V(sx * 0.085f, 0, sz * 0.21f + 0.01f), 0.042f, 0.03f, col, 4);
        s.Rod(V(0, 0.45f, 0.2f), V(0, 0.68f, 0.36f), 0.085f, 0.06f, col, 5);
        s.Rod(V(0, 0.7f, 0.33f), V(0, 0.6f, 0.53f), 0.065f, 0.04f, col, 5);
        if (antlers) foreach (float sx in new[] { -1f, 1f }) { s.Rod(V(sx * 0.04f, 0.73f, 0.34f), V(sx * 0.14f, 0.92f, 0.3f), 0.016f, Pal.Ivory, 3); s.Rod(V(sx * 0.1f, 0.84f, 0.31f), V(sx * 0.2f, 0.88f, 0.36f), 0.013f, 0, Pal.Ivory, 3); }
        else s.Rod(V(0, 0.5f, 0.16f), V(0, 0.76f, 0.31f), 0.035f, mane, 4);
        s.Rod(V(0, 0.47f, -0.27f), V(0, 0.24f, -0.35f), 0.04f, 0.015f, mane, 4);
    }
    void Crystal(Vector3 p, float h, float r, Color col, float lean = 0, float yaw = 0)
    {
        using var _ = k.Rot(p, lean, yaw, lean * 0.6f);
        k.G.Frustum(V(0, 0, 0), r, r * 0.8f, h * 0.7f, 5, col, 0, null, 1, 0);
        k.G.Frustum(V(0, h * 0.7f, 0), r * 0.8f, 0, h * 0.3f, 5, Pal.Lt(col, 0.35f));
    }
    // ---------- omens: the rare small things a dark mood scatters over open land ----------
    /// Standing stones, a gibbet, crows on the wing, wisps of mist. Which tile has what is drawn from the tile's place alone (never
    /// from its own run of numbers), so everything else on the tile is the same with and without them.
    void Omens(Tile t, int i, bool forest, bool marsh, bool coastal)
    {
        var md = Mood.Cur;
        if (md.StandingStones <= 0 && md.Gibbets <= 0 && md.Crows <= 0 && md.Wisps <= 0) return;
        if (t.river || t.road || t.ruin || t.lair || t.resource != null) { if (!marsh) return; }
        var m = k.S; var x = new Rng(i * 3 + 1, 97);
        bool open = !forest && !marsh && !t.hills && t.terrain != "desert" && t.terrain != "glacier" && t.feature == null;
        bool gibbet = false;
        if (open && MB.Hash(i, 5, 83) < md.StandingStones)
        {
            // a broken ring round the back of the tile; two of the stones carry a lintel
            int n = 7; float r0 = 0.66f; Vector3? last = null; float lastH = 0;
            for (int q = 0; q < n; q++)
            {
                float a = Mathf.Pi * (1.08f + 0.84f * q / (n - 1)) + x.R(-0.05f, 0.05f);
                if (q == 4 && x.F() < 0.7f) { last = null; continue; }
                var at = pt + V(Mathf.Cos(a) * r0, 0, Mathf.Sin(a) * r0 * 0.9f); float hh = x.R(0.26f, 0.4f);
                using (k.Rot(at, x.R(-7, 7), Mathf.RadToDeg(-a) + 90, x.R(-7, 7))) m.BoxB(V(0, -0.02f, 0), V(0.13f, hh, 0.075f), x.F() < 0.5f ? Pal.Rock : Pal.RockD, 0.7f, 0.8f, Pal.Lt(Pal.Rock, 0.12f));
                if (last.HasValue && q == 2) { float top = Math.Min(hh, lastH) - 0.02f; m.Box((at + last.Value) / 2 + V(0, top + 0.03f, 0), V(at.DistanceTo(last.Value) + 0.12f, 0.055f, 0.09f), Pal.RockD); }
                last = at; lastH = hh; keep.Add((at, 0.1f));
            }
        }
        else if (!forest && !marsh && MB.Hash(i, 6, 84) < md.Gibbets)
        {
            // a post, an arm, and an iron cage that swings
            gibbet = true;
            var at = pt + V(-0.6f, 0, -0.42f);
            using (k.At(at, x.R(-25, 25)))
            {
                m.Rod(V(0, -0.03f, 0), V(0, 0.72f, 0), 0.026f, 0.02f, Pal.DWood, 4); m.Rod(V(0, 0.68f, 0), V(0.3f, 0.68f, 0), 0.018f, Pal.DWood, 4); m.Rod(V(0, 0.5f, 0), V(0.16f, 0.68f, 0), 0.013f, Pal.DWood, 3);
                m.Disc(V(0, 0.008f, 0), 0.12f, 6, Pal.SoilD);
                m.Sway = 0.12f;
                m.Rod(V(0.27f, 0.68f, 0), V(0.27f, 0.56f, 0), 0.005f, Pal.Dark, 3);
                foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) m.Rod(V(0.27f + sx * 0.04f, 0.56f, sz * 0.04f), V(0.27f + sx * 0.035f, 0.34f, sz * 0.035f), 0.006f, Pal.Dark, 3);
                m.Frustum(V(0.27f, 0.545f, 0), 0.01f, 0.062f, 0.02f, 4, Pal.Dark, Mathf.Pi / 4); m.Frustum(V(0.27f, 0.33f, 0), 0.056f, 0.056f, 0.014f, 4, Pal.Dark, Mathf.Pi / 4);
                m.Blob(V(0.27f, 0.42f, 0), V(0.022f, 0.05f, 0.022f), Pal.Ivory, 4, 3, 0.2f, 3);
                m.Sway = 0;
            }
            keep.Add((at, 0.2f));
        }
        if (MB.Hash(i, 7, 85) < md.Crows * (gibbet ? 12 : forest ? 1.6f : 1))
        {
            // two or three, wheeling: a body and two wings that beat
            int n = 2 + x.I(2);
            for (int q = 0; q < n; q++)
            {
                var at = pt + V(x.R(-0.6f, 0.6f), x.R(0.95f, 1.35f), x.R(-0.7f, 0.1f));
                using (k.Rot(at, 0, x.R(0, 360), x.R(-18, 18)))
                {
                    m.Blob(V(0, 0, 0), V(0.016f, 0.014f, 0.045f), Pal.Crow, 4, 2, 0, 1); m.Tri2(V(0, 0, 0.045f), V(0.012f, 0.004f, 0.085f), V(-0.012f, 0.004f, 0.085f), Pal.Crow);
                    foreach (float sx in new[] { -1f, 1f }) { m.Cloth(V(0, 0.004f, -0.03f), V(0, 0.004f, 0.03f), V(sx * 0.07f, 0.03f, 0.012f), Pal.Crow, 0, 0, 0.5f); m.Cloth(V(sx * 0.07f, 0.03f, 0.012f), V(0, 0.004f, 0.03f), V(sx * 0.14f, 0.012f, 0.03f), Pal.Crow, 0.5f, 0, 0.85f); }
                }
            }
        }
        if ((marsh || coastal) && !md.Textured && MB.Hash(i, 8, 86) < md.Wisps * (marsh ? 1 : 0.3f))
        {
            // low mist lying over wet ground: thin sheets in the water's see-through mesh (so the plain water of the Low level has none);
            // not in the textured mood, whose water shader draws them as flat grey slabs
            var wc = md.Raw(md.Wisp);
            for (int q = 0; q < 3; q++)
            {
                var at = pt + V(x.R(-0.55f, 0.55f), 0.1f + 0.07f * q, x.R(-0.55f, 0.45f));
                k.W.Disc(at, x.R(0.3f, 0.5f), 7, wc, x.R(0, 3), x.R(0.35f, 0.55f));
            }
        }
    }

    void Flame(Vector3 p, float sz)
    {
        k.G.Frustum(p, sz, 0, sz * 2.6f, 5, Hex("#ff9a2e"));
        k.G.Frustum(p + V(sz * 0.2f, 0, sz * 0.1f), sz * 0.6f, 0, sz * 1.6f, 4, Hex("#ffd45a"));
    }
    /// A wonder on a tile of its own: a paved court with the landmark in the middle (half-raised in scaffolding while it is built).
    void WonderAt(string id, int? owner, bool building)
    {
        var team = owner is int o && o != Meridian.Core.Engine.NEUTRAL ? Pal.Team(c.ColorOf(o)) : Hex("#a89c84");
        using var _ = k.At(pt, 0);
        Paved(0.86f, Hex("#d8cba6"));
        k.S.Disc(V(0, 0.016f, 0), 0.7f, 6, Hex("#e6dcbc"), Mathf.Pi / 6);
        using var __ = k.At(V(0, 0.016f, 0.05f), 0, 1.75f);
        if (building) Wonders.Scaffold(k, id, team); else Wonders.Build(k, id, team);
    }
    void Paved(float r, Color col) => k.S.Disc(V(0, 0.012f, 0), r, 6, col, Mathf.Pi / 6);

    // ---------- improvements ----------
    void Improvement(Tile t, int i, int? owner)
    {
        k.Burnt = t.pillaged;
        var team = owner != null ? Pal.Team(c.ColorOf(owner.Value)) : Pal.RoofT;
        var gi = new Rng(i, 5);
        using var _ = k.At(pt, 0); var m = k.S;
        if (!(Mood.Cur.Textured && GrimWork(t, gi, team)))
        switch (t.improvement)
        {
            case "farm":
                Patch(V(-0.42f, 0, 0.42f), 12, 0.62f, 0.5f, Hex("#d9ae45"), Hex("#f0cf63"), 6, 0.06f);
                Patch(V(0.42f, 0, 0.44f), -8, 0.6f, 0.48f, Hex("#7a5a3c"), Hex("#6fae48"), 5, 0.045f);
                Patch(V(-0.62f, 0, -0.18f), 78, 0.5f, 0.34f, Hex("#7a5a3c"), Hex("#94683f"), 5, 0.02f);
                House(V(0.05f, 0, -0.6f), 8, 0.3f, 0.22f, 0.17f, Pal.Wall, Hex("#c9a35a"));
                using (k.Rot(V(-0.3f, 0.05f, -0.5f), 0, 30, 90)) m.Frustum(V(0, -0.05f, 0), 0.05f, 0.05f, 0.1f, 8, Hex("#e3c35c"), 0, null, 1, 2);
                Fence(V(-0.7f, 0, 0.12f), V(-0.12f, 0, 0.14f), 4);
                break;
            case "mine":
                using (k.At(V(0, 0, 0), -20, 0.8f))
                {
                    m.Blob(V(0, 0.16f, -0.62f), V(0.6f, 0.52f, 0.42f), Pal.Rock, 7, 4, 0.2f, 11, Pal.Lt(Pal.Rock, 0.12f));
                    m.Blob(V(-0.56f, 0.08f, -0.3f), V(0.26f, 0.22f, 0.24f), Pal.RockD, 6, 3, 0.25f, 12); m.Blob(V(0.56f, 0.07f, -0.36f), V(0.24f, 0.2f, 0.2f), Pal.RockD, 6, 3, 0.25f, 13);
                    m.Box(V(0, 0.14f, -0.26f), V(0.26f, 0.28f, 0.2f), Hex("#1d1a1f"));
                    m.Rod(V(-0.15f, 0, -0.16f), V(-0.14f, 0.33f, -0.16f), 0.025f, Pal.Wood); m.Rod(V(0.15f, 0, -0.16f), V(0.14f, 0.33f, -0.16f), 0.025f, Pal.Wood); m.Box(V(0, 0.33f, -0.16f), V(0.4f, 0.05f, 0.06f), Pal.Wood);
                    k.G.Blob(V(0.2f, 0.27f, -0.12f), V(0.025f, 0.03f, 0.025f), Hex("#ffd36b"), 4, 3, 0, 1);
                    foreach (float sx in new[] { -1f, 1f }) m.Rod(V(sx * 0.06f, 0.012f, -0.2f), V(sx * 0.06f, 0.012f, 0.7f), 0.01f, Pal.DSteel, 3);
                    for (int q = 0; q < 6; q++) m.Box(V(0, 0.006f, -0.1f + q * 0.14f), V(0.2f, 0.012f, 0.035f), Pal.DWood);
                    m.BoxB(V(0, 0.04f, 0.62f), V(0.16f, 0.1f, 0.22f), Pal.Wood, 1.2f, 1.1f); m.Blob(V(0, 0.15f, 0.62f), V(0.07f, 0.05f, 0.09f), Pal.Gold, 5, 3, 0.3f, 14);
                    m.Blob(V(0.5f, 0.05f, 0.42f), V(0.14f, 0.09f, 0.12f), Pal.RockD, 6, 3, 0.3f, 15); m.Blob(V(0.54f, 0.1f, 0.4f), V(0.05f, 0.04f, 0.05f), Pal.Gold, 4, 3, 0.3f, 16);
                }
                break;
            case "lumbercamp":
                for (int q = 0; q < 3; q++) using (k.Rot(V(-0.52f, 0.045f + (q == 2 ? 0.075f : 0), 0.38f + (q == 2 ? 0.045f : q * 0.09f)), 0, 12, 90)) m.Frustum(V(0, -0.22f, 0), 0.045f, 0.045f, 0.44f, 6, Pal.Wood, 0, Pal.LWood, 1, 2);
                for (int q = 0; q < 3; q++) using (k.Rot(V(0.5f, 0.045f + (q == 2 ? 0.075f : 0), -0.2f + (q == 2 ? 0.045f : q * 0.09f)), 0, 80, 90)) m.Frustum(V(0, -0.2f, 0), 0.045f, 0.045f, 0.4f, 6, Hex("#7a4e2c"), 0, Pal.LWood, 1, 2);
                House(V(-0.2f, 0, -0.6f), -10, 0.3f, 0.22f, 0.15f, Pal.Wood, Hex("#4f7a3a"), 1, false);
                foreach (var sp in new[] { V(0.55f, 0, 0.45f), V(0.25f, 0, 0.62f), V(-0.68f, 0, -0.12f) }) { m.Frustum(sp, 0.06f, 0.05f, 0.07f, 6, Pal.Wood, 0, Pal.LWood); }
                m.Rod(V(0.5f, 0.07f, 0.45f), V(0.6f, 0.25f, 0.5f), 0.012f, Pal.DWood, 4); m.Box(V(0.52f, 0.1f, 0.46f), V(0.02f, 0.07f, 0.09f), Pal.Steel);
                break;
            case "pasture":
            {
                var ring = new Vector3[7];
                for (int q = 0; q < 7; q++) { float a = Mathf.Tau * q / 7 + 0.3f; ring[q] = V(Mathf.Cos(a) * 0.74f, 0, Mathf.Sin(a) * 0.68f); }
                for (int q = 0; q < 7; q++) if (q != 1) Fence(ring[q], ring[(q + 1) % 7], 2);
                Sheep(V(-0.48f, 0, -0.25f), 40, Pal.Cream); Sheep(V(0.45f, 0, -0.3f), -70, Pal.Cream); Sheep(V(-0.2f, 0, 0.5f), 120, Hex("#d8cdb8")); Sheep(V(0.5f, 0, 0.3f), 200, Pal.Cream);
                m.BoxB(V(0.1f, 0, -0.55f), V(0.3f, 0.06f, 0.1f), Pal.DWood, 1, 1, Hex("#6fb4c4"));
                m.Blob(V(-0.5f, 0.06f, 0.25f), V(0.11f, 0.1f, 0.11f), Hex("#e3c35c"), 6, 3, 0.1f, 3);
                break;
            }
            case "camp":
                foreach (var (at, yaw, col) in new[] { (V(-0.45f, 0, -0.45f), 20f, Hex("#c9a56a")), (V(0.4f, 0, -0.5f), -25f, Hex("#b98a55")) })
                    using (k.At(at, yaw))
                    {
                        m.Frustum(V(0, 0, 0), 0.26f, 0.02f, 0.36f, 6, col, 0.5f, null, 1, 0);
                        m.Tri(V(-0.07f, 0, 0.225f), V(0.07f, 0, 0.225f), V(0, 0.2f, 0.13f), Pal.Dark, V(0, 0.1f, -1));
                        m.Rod(V(0, 0.34f, 0), V(0, 0.44f, 0), 0.01f, Pal.DWood, 3);
                    }
                m.Disc(V(-0.05f, 0.012f, 0.5f), 0.11f, 7, Pal.RockD); Flame(V(-0.05f, 0.02f, 0.5f), 0.045f);
                m.Rod(V(0.42f, 0, 0.35f), V(0.42f, 0.22f, 0.35f), 0.012f, Pal.DWood, 3); m.Rod(V(0.7f, 0, 0.2f), V(0.7f, 0.22f, 0.2f), 0.012f, Pal.DWood, 3); m.Rod(V(0.42f, 0.21f, 0.35f), V(0.7f, 0.21f, 0.2f), 0.009f, Pal.Wood, 3);
                m.Quad2(V(0.47f, 0.2f, 0.325f), V(0.55f, 0.2f, 0.28f), V(0.55f, 0.07f, 0.28f), V(0.47f, 0.08f, 0.325f), Hex("#a8744a")); m.Quad2(V(0.58f, 0.2f, 0.265f), V(0.66f, 0.2f, 0.22f), V(0.66f, 0.09f, 0.22f), V(0.58f, 0.06f, 0.265f), Hex("#c7a27c"));
                break;
            case "quarry":
                m.BoxB(V(-0.1f, 0, -0.56f), V(0.95f, 0.14f, 0.4f), Pal.Stone, 0.96f, 0.9f, Pal.Lt(Pal.Stone, 0.2f));
                m.BoxB(V(-0.3f, 0.14f, -0.64f), V(0.5f, 0.13f, 0.26f), Pal.StoneD, 0.95f, 0.9f, Pal.Stone);
                m.BoxB(V(-0.62f, 0, -0.12f), V(0.3f, 0.1f, 0.4f), Pal.StoneD, 0.94f, 0.94f, Pal.Stone);
                foreach (var (at, sz) in new[] { (V(0.5f, 0, 0.42f), 0.16f), (V(0.66f, 0, 0.3f), 0.13f), (V(0.52f, 0.13f, 0.4f), 0.12f), (V(-0.4f, 0, 0.52f), 0.14f) }) m.BoxB(at, V(sz * 1.3f, sz * 0.8f, sz), Hex("#dedbd2"));
                { var b = V(0.48f, 0, -0.42f); m.Rod(b + V(-0.1f, 0, 0.08f), b + V(0, 0.5f, 0), 0.018f, Pal.Wood); m.Rod(b + V(0.1f, 0, 0.08f), b + V(0, 0.5f, 0), 0.018f, Pal.Wood); m.Rod(b + V(0, 0, -0.12f), b + V(0, 0.5f, 0), 0.018f, Pal.Wood); m.Rod(b + V(0, 0.5f, 0), b + V(0, 0.2f, 0.02f), 0.005f, Pal.Ivory, 3); m.BoxB(b + V(0, 0.1f, 0.02f), V(0.1f, 0.09f, 0.1f), Hex("#dedbd2")); }
                break;
            case "plantation":
            {
                Color fruit = t.resource switch { "wine" => Hex("#7b3fa0"), "silk" => Hex("#f4f0f7"), "spice" => Hex("#d9482b"), "incense" => Hex("#d9a53c"), _ => Hex("#e0683c") };
                for (int r = 0; r < 4; r++)
                {
                    float z = -0.3f + r * 0.28f; float half = r == 0 || r == 3 ? 0.5f : 0.72f;
                    m.BoxB(V(0, 0, z), V(half * 2, 0.02f, 0.14f), Hex("#7a5a3c"));
                    for (float x = -half + 0.1f; x < half; x += 0.2f)
                    {
                        if (Math.Abs(x) < 0.28f && r > 0 && r < 3) continue;
                        m.Blob(V(x, 0.08f, z), V(0.085f, 0.075f, 0.075f), Hex("#4f9443"), 5, 3, 0.15f, gi.I(99), Hex("#62a84e"));
                        m.Blob(V(x + 0.03f, 0.13f, z + 0.03f), V(0.028f, 0.028f, 0.028f), fruit, 4, 2, 0, 1);
                    }
                }
                House(V(-0.1f, 0, -0.66f), 5, 0.26f, 0.18f, 0.14f, Pal.Wall, team, 1, false);
                Crate(V(0.3f, 0, -0.62f), 0.1f); Crate(V(0.44f, 0, -0.58f), 0.08f, fruit);
                break;
            }
            case "boats":
                foreach (var (at, yaw, sc) in new[] { (V(-0.4f, 0, 0.3f), 35f, 1f), (V(0.45f, 0, -0.35f), -50f, 0.85f) })
                    using (k.At(at, yaw, sc)) SmallBoat(Pal.Cream, team);
                for (int q = 0; q < 5; q++) { float a = 1.2f + q * 0.5f; var b = V(Mathf.Cos(a) * 0.42f + 0.2f, 0.01f, Mathf.Sin(a) * 0.34f + 0.2f); m.Blob(b, V(0.035f, 0.035f, 0.035f), q % 2 == 0 ? Hex("#e2533a") : Pal.Cream, 4, 3, 0, 1); }
                break;
            case "well":
                m.Frustum(V(0, 0, -0.5f), 0.26f, 0.24f, 0.12f, 8, Pal.Stone, 0, null, 1, 0);
                k.G.Disc(V(0, 0.1f, -0.5f), 0.19f, 8, Hex("#7fe8ff"));
                foreach (float sx in new[] { -1f, 1f }) m.Rod(V(sx * 0.24f, 0, -0.5f), V(sx * 0.2f, 0.42f, -0.5f), 0.022f, Pal.StoneD);
                m.Frustum(V(0, 0.42f, -0.5f), 0.3f, 0, 0.16f, 4, Hex("#5a3f94"), Mathf.Pi / 4);
                Crystal(V(-0.55f, 0, -0.15f), 0.32f, 0.06f, Hex("#9ff3ff"), 8); Crystal(V(0.55f, 0, -0.2f), 0.26f, 0.05f, Hex("#c7a8ff"), -10); Crystal(V(0.4f, 0, 0.5f), 0.2f, 0.045f, Hex("#9ff3ff"), 12, 40); Crystal(V(-0.45f, 0, 0.5f), 0.24f, 0.05f, Hex("#c7a8ff"), -6, 80);
                for (int q = 0; q < 6; q++) { float a = Mathf.Tau * q / 6; m.BoxB(V(Mathf.Cos(a) * 0.36f, 0, -0.5f + Mathf.Sin(a) * 0.36f), V(0.07f, 0.03f, 0.07f), Pal.StoneD); }
                break;
        }
        if (t.pillaged)
        {
            // what is left: scorched ground and a few black beams
            k.Burnt = false;
            m.Disc(V(0, 0.014f, 0), 0.5f, 7, Hex("#4a423a"), 0.4f, 0.8f);
            Wreck(0, 0.75f, 1);
        }
        k.Burnt = false;
    }
    /// A small open boat, bow toward +Z, on the water (the waterline is at y = 0).
    void SmallBoat(Color sail, Color trim, bool mast = true)
    {
        var m = k.S;
        float[] zs = { -0.3f, -0.18f, 0f, 0.18f, 0.32f }; float[] w = { 0.03f, 0.1f, 0.12f, 0.09f, 0.01f }; float[] gy = { 0.1f, 0.07f, 0.06f, 0.07f, 0.12f };
        for (int q = 0; q < 4; q++)
        {
            var o = V(0, 0.03f, (zs[q] + zs[q + 1]) / 2);
            foreach (float sx in new[] { -1f, 1f })
            {
                m.Quad(V(sx * w[q], gy[q], zs[q]), V(sx * w[q + 1], gy[q + 1], zs[q + 1]), V(sx * w[q + 1] * 0.5f, -0.03f, zs[q + 1]), V(sx * w[q] * 0.5f, -0.03f, zs[q]), q % 2 == 0 ? Pal.Wood : Hex("#7a4e2c"), o);
                m.Quad(V(sx * w[q] * 0.9f, gy[q] - 0.03f, zs[q]), V(sx * w[q + 1] * 0.9f, gy[q + 1] - 0.03f, zs[q + 1]), V(0, gy[q + 1] - 0.03f, zs[q + 1]), V(0, gy[q] - 0.03f, zs[q]), Pal.LWood, V(0, -1, 0));
            }
        }
        m.Box(V(0, 0.075f, 0), V(0.24f, 0.015f, 0.04f), trim);
        if (!mast) return;
        m.Rod(V(0, 0.03f, 0.04f), V(0, 0.46f, 0.04f), 0.012f, Pal.Wood, 4);
        m.Tri2(V(0, 0.44f, 0.05f), V(0, 0.14f, 0.05f), V(0.02f, 0.14f, -0.24f), sail);
    }

    // ---------- quarters: one plain building each, roofed in the owner's colour ----------
    void Quarter(Tile t, int owner)
    {
        var team = Pal.Team(c.ColorOf(owner)); var teamD = Pal.Dk(team, 0.82f);
        using var _ = k.At(pt, 0); var m = k.S;
        int bits = c.QuarterBits(c.s.tiles.IndexOf(t)); bool b1 = (bits & 1) != 0, b2 = (bits & 2) != 0;
        if (t.quarter != "harbour") Paved(0.86f, t.pillaged ? Hex("#8f8676") : Hex("#cdbb94"));
        k.Burnt = t.pillaged;
        // a pillaged quarter is the same place fallen in: walls at half height, everything ash-grey, then rubble and embers on top
        using var __ = k.Stretch(V(0, 0, 0), t.pillaged ? V(1, 0.5f, 1) : V(1, 1, 1));
        switch (t.quarter)
        {
            case "academy":
                m.Frustum(V(-0.1f, 0, -0.35f), 0.3f, 0.26f, 0.62f, 8, Pal.Stone, 0, null, 1, 0);
                m.Frustum(V(-0.1f, 0.62f, -0.35f), 0.32f, 0.32f, 0.05f, 8, Pal.StoneD);
                m.Blob(V(-0.1f, 0.67f, -0.35f), V(0.28f, 0.26f, 0.28f), team, 8, 3, 0, 1, Pal.Lt(team, 0.15f), true);
                m.Rod(V(-0.1f, 0.9f, -0.35f), V(-0.1f, 1.12f, -0.35f), 0.015f, Pal.Gold, 4); k.G.Blob(V(-0.1f, 1.14f, -0.35f), V(0.045f, 0.045f, 0.045f), Hex("#9ed4f5"), 5, 3, 0, 2);
                House(V(0.45f, 0, -0.1f), -80, 0.4f, 0.26f, 0.22f, Pal.Wall, teamD, 1, false);
                m.Box(V(-0.1f, 0.2f, -0.06f), V(0.12f, 0.3f, 0.02f), Pal.DWood);
                for (int q = 0; q < 3; q++) m.Box(V(-0.1f + Mathf.Cos(q * 2.1f + 1.57f) * 0.29f, 0.42f, -0.35f + Mathf.Sin(q * 2.1f + 1.57f) * 0.29f), V(0.07f, 0.12f, 0.07f), Pal.Window);
                m.BoxB(V(-0.5f, 0, 0.45f), V(0.2f, 0.08f, 0.14f), Pal.StoneD); k.G.Blob(V(-0.5f, 0.14f, 0.45f), V(0.06f, 0.06f, 0.06f), Hex("#9ed4f5"), 5, 3, 0, 3);
                if (b1)
                {   // library: a long hall, tall blue windows, a scroll-rack by the door
                    House(V(-0.5f, 0, 0.1f), 70, 0.5f, 0.3f, 0.26f, Pal.Ivory, Hex("#3f6fae"), 1, false);
                    for (int q = 0; q < 3; q++) k.G.Box(V(-0.36f + 0.02f * q, 0.16f, -0.08f + q * 0.14f), V(0.012f, 0.14f, 0.05f), Hex("#9ed4f5"));
                    m.BoxB(V(-0.22f, 0, 0.5f), V(0.16f, 0.14f, 0.07f), Pal.Wood); for (int q = 0; q < 3; q++) m.Box(V(-0.27f + q * 0.05f, 0.17f, 0.5f), V(0.035f, 0.07f, 0.06f), q == 1 ? Hex("#b8402a") : Hex("#3f8f5a"));
                }
                if (b2)
                {   // college: a second, taller tower with a gold cap and an orrery ring
                    m.Frustum(V(0.42f, 0, 0.42f), 0.16f, 0.13f, 0.86f, 6, Pal.Ivory, 0, null, 1, 0); m.Frustum(V(0.42f, 0.86f, 0.42f), 0.18f, 0.18f, 0.04f, 6, Pal.StoneD); m.Frustum(V(0.42f, 0.9f, 0.42f), 0.16f, 0, 0.3f, 6, Pal.Gold);
                    for (int q = 0; q < 8; q++) { float a0 = q * Mathf.Tau / 8, a1 = (q + 1) * Mathf.Tau / 8; k.G.Rod(V(0.42f + Mathf.Cos(a0) * 0.24f, 1.0f + Mathf.Sin(a0) * 0.06f, 0.42f + Mathf.Sin(a0) * 0.24f), V(0.42f + Mathf.Cos(a1) * 0.24f, 1.0f + Mathf.Sin(a1) * 0.06f, 0.42f + Mathf.Sin(a1) * 0.24f), 0.01f, Hex("#9ed4f5"), 3); }
                    Cities.Pane(k, V(0.42f, 0.5f, 0.56f), V(0.06f, 0.14f, 0.02f));
                }
                break;
            case "market":
                foreach (var (at, yaw, stripe) in new[] { (V(-0.48f, 0, -0.38f), 15f, team), (V(0.4f, 0, -0.48f), -20f, Hex("#e0b040")), (V(0.56f, 0, 0.28f), -75f, team), (V(-0.5f, 0, 0.4f), 70f, Hex("#d9643a")) })
                    using (k.At(at, yaw))
                    {
                        m.BoxB(V(0, 0, 0), V(0.34f, 0.1f, 0.2f), Pal.Wood, 1, 1, Pal.LWood);
                        foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) m.Rod(V(sx * 0.16f, 0, sz * 0.09f), V(sx * 0.16f, 0.3f, sz * 0.09f), 0.01f, Pal.DWood, 3);
                        for (int q = 0; q < 4; q++) { float x0 = -0.2f + q * 0.1f; m.Quad2(V(x0, 0.34f, -0.12f), V(x0 + 0.1f, 0.34f, -0.12f), V(x0 + 0.1f, 0.26f, 0.16f), V(x0, 0.26f, 0.16f), q % 2 == 0 ? stripe : Pal.Cream); }
                        m.Blob(V(-0.08f, 0.12f, 0.02f), V(0.05f, 0.035f, 0.05f), Hex("#d9482b"), 4, 2, 0.2f, 3); m.Blob(V(0.07f, 0.12f, 0), V(0.05f, 0.035f, 0.05f), Hex("#e3c35c"), 4, 2, 0.2f, 4);
                    }
                Barrel(V(0.1f, 0, -0.62f)); Crate(V(-0.1f, 0, 0.66f), 0.11f); Crate(V(0.05f, 0, 0.62f), 0.09f);
                Banner(V(0, 0, -0.66f), team, 0.6f, 0.22f, 0.16f);
                if (b1)
                {   // bazaar: a great round striped tent in the middle of the stalls
                    for (int q = 0; q < 8; q++) { float a0 = q * Mathf.Tau / 8, a1 = (q + 1) * Mathf.Tau / 8; var col = q % 2 == 0 ? team : Pal.Cream; Vector3 p0 = V(Mathf.Cos(a0) * 0.3f, 0.22f, Mathf.Sin(a0) * 0.3f - 0.05f), p1 = V(Mathf.Cos(a1) * 0.3f, 0.22f, Mathf.Sin(a1) * 0.3f - 0.05f); m.Tri(p0, p1, V(0, 0.62f, -0.05f), col, V(0, -1, -0.05f)); if (q != 2) m.Quad(V(p0.X * 0.92f, 0, p0.Z * 0.92f), V(p1.X * 0.92f, 0, p1.Z * 0.92f), p1, p0, Pal.Dk(col, 0.9f), V(0, 0.1f, -0.05f)); }
                    m.Rod(V(0, 0.6f, -0.05f), V(0, 0.8f, -0.05f), 0.01f, Pal.DWood, 3); m.Pennant(V(0, 0.8f, -0.05f), V(0, 0.7f, -0.05f), V(0.16f, 0.75f, -0.03f), Pal.Gold);
                }
                if (b2)
                {   // counting house: a stone vault with a gilt door and a heap of coin
                    m.BoxB(V(0.1f, 0, 0.52f), V(0.36f, 0.3f, 0.26f), Pal.Stone, 0.94f, 0.94f); m.BoxB(V(0.1f, 0.3f, 0.52f), V(0.4f, 0.05f, 0.3f), Pal.StoneD); m.Frustum(V(0.1f, 0.35f, 0.52f), 0.14f, 0, 0.14f, 4, Pal.Gold, Mathf.Pi / 4);
                    m.Box(V(0.1f, 0.13f, 0.655f), V(0.1f, 0.2f, 0.012f), Pal.Gold); k.G.Blob(V(0.36f, 0.03f, 0.66f), V(0.06f, 0.035f, 0.05f), Hex("#ffd45a"), 5, 2, 0.2f, 2, null, true);
                }
                break;
            case "forge":
                m.BoxB(V(-0.15f, 0, -0.42f), V(0.6f, 0.3f, 0.42f), Hex("#8d8780"), 0.96f, 0.96f);
                m.Gable(V(-0.15f, 0.3f, -0.42f), 0.68f, 0.5f, 0.22f, teamD, Hex("#8d8780"));
                m.BoxB(V(0.32f, 0, -0.5f), V(0.22f, 0.78f, 0.22f), Pal.StoneD, 0.8f, 0.8f); k.G.Disc(V(0.32f, 0.785f, -0.5f), 0.07f, 5, Hex("#ff9a2e"));
                m.Box(V(-0.15f, 0.13f, -0.2f), V(0.2f, 0.22f, 0.02f), Hex("#1d1a1f")); k.G.Box(V(-0.15f, 0.08f, -0.195f), V(0.15f, 0.1f, 0.02f), Hex("#ff8a2a"));
                m.BoxB(V(-0.5f, 0, 0.35f), V(0.1f, 0.08f, 0.1f), Pal.DWood); m.BoxB(V(-0.5f, 0.08f, 0.35f), V(0.2f, 0.06f, 0.08f), Pal.DSteel, 1, 1, Pal.Steel);
                m.BoxB(V(0.5f, 0, 0.35f), V(0.26f, 0.12f, 0.2f), Pal.Dark); m.Blob(V(0.5f, 0.12f, 0.35f), V(0.11f, 0.06f, 0.08f), Hex("#3a3a44"), 5, 2, 0.3f, 6, null, true);
                Barrel(V(0.1f, 0, 0.6f));
                if (b1)
                {   // workshop: an open shed, a great cog wheel on its wall, timber stacked outside
                    m.BoxB(V(-0.5f, 0, -0.02f), V(0.3f, 0.24f, 0.3f), Pal.Wood, 1, 1); m.Gable(V(-0.5f, 0.24f, -0.02f), 0.36f, 0.36f, 0.14f, team, Pal.Wood);
                    using (k.Rot(V(-0.34f, 0.2f, -0.02f), 0, 0, 90)) { m.Frustum(V(0, 0, 0), 0.13f, 0.13f, 0.03f, 8, Pal.DSteel, 0, Pal.Steel); for (int q = 0; q < 8; q++) m.Box(V(Mathf.Cos(q * Mathf.Tau / 8) * 0.14f, 0.015f, Mathf.Sin(q * Mathf.Tau / 8) * 0.14f), V(0.04f, 0.03f, 0.04f), Pal.DSteel); }
                    for (int q = 0; q < 3; q++) using (k.Rot(V(-0.28f, 0.03f + q * 0.045f, 0.52f), 0, 12, 90)) m.Frustum(V(0, -0.15f, 0), 0.025f, 0.025f, 0.3f, 5, Pal.LWood);
                }
                if (b2)
                {   // foundry: a blast furnace, its mouth white-hot, a channel of molten metal
                    m.Frustum(V(0.45f, 0, 0.0f), 0.2f, 0.13f, 0.62f, 6, Hex("#6b4d3f"), 0, null, 1, 0); m.Frustum(V(0.45f, 0.62f, 0), 0.15f, 0.15f, 0.05f, 6, Pal.Dark); k.G.Disc(V(0.45f, 0.675f, 0), 0.1f, 6, Hex("#ffb04a"));
                    k.G.Box(V(0.45f, 0.1f, 0.185f), V(0.1f, 0.12f, 0.012f), Hex("#fff0a0")); k.G.Box(V(0.45f, 0.02f, 0.4f), V(0.05f, 0.012f, 0.4f), Hex("#ff8a2a"));
                    Cities.Smoke(k, V(0.45f, 0.72f, 0), 1.3f);
                }
                break;
            case "sanctum":
                for (int q = 0; q < 6; q++)
                {
                    float a = Mathf.Tau * q / 6 + 0.26f; var b = V(Mathf.Cos(a) * 0.62f, 0, Mathf.Sin(a) * 0.58f);
                    m.BoxB(b, V(0.13f, 0.34f + 0.08f * (q % 2), 0.1f), Hex("#9a96a8"), 0.8f, 0.8f);
                }
                m.Frustum(V(0, 0, -0.42f), 0.26f, 0.2f, 0.1f, 6, Pal.StoneD);
                Crystal(V(0, 0.1f, -0.42f), 0.5f, 0.09f, Hex("#cfa8f3")); Crystal(V(0.12f, 0.1f, -0.4f), 0.26f, 0.05f, Hex("#9f7ae0"), 14); Crystal(V(-0.12f, 0.1f, -0.46f), 0.3f, 0.05f, Hex("#b68cf0"), -12, 30);
                Banner(V(-0.55f, 0, 0.5f), team, 0.5f, 0.2f, 0.16f); Banner(V(0.55f, 0, 0.5f), team, 0.5f, 0.2f, 0.16f);
                if (b1)
                {   // shrine: a little pillared house of light
                    m.BoxB(V(-0.42f, 0, 0.12f), V(0.3f, 0.05f, 0.26f), Pal.Stone); foreach (float sx in new[] { -1f, 1f }) foreach (float sz in new[] { -1f, 1f }) m.Frustum(V(-0.42f + sx * 0.11f, 0.05f, 0.12f + sz * 0.09f), 0.02f, 0.018f, 0.22f, 5, Pal.Ivory, 0, null, 1, 0);
                    m.Gable(V(-0.42f, 0.27f, 0.12f), 0.32f, 0.28f, 0.1f, team, Pal.Ivory); k.G.Blob(V(-0.42f, 0.14f, 0.12f), V(0.05f, 0.07f, 0.05f), Hex("#f0d8ff"), 5, 3, 0, 4);
                }
                if (b2)
                {   // spire: a needle of pale stone holding a crystal high over the ring
                    m.Frustum(V(0.4f, 0, 0.1f), 0.12f, 0.05f, 0.95f, 5, Hex("#b9b6c8"), 0, null, 1, 0); m.Frustum(V(0.4f, 0.95f, 0.1f), 0.09f, 0.09f, 0.03f, 5, Pal.Gold);
                    Crystal(V(0.4f, 0.98f, 0.1f), 0.34f, 0.06f, Hex("#cfa8f3"));
                }
                break;
            case "plaza":
                m.Disc(V(0, 0.016f, 0), 0.6f, 12, Hex("#e2d6b8"));
                m.Frustum(V(0, 0, -0.4f), 0.16f, 0.13f, 0.16f, 6, Pal.Stone);
                m.BoxB(V(0, 0.16f, -0.4f), V(0.09f, 0.26f, 0.07f), Pal.Gold, 0.8f, 0.8f); m.Blob(V(0, 0.47f, -0.4f), V(0.05f, 0.055f, 0.05f), Pal.Gold, 5, 3, 0, 1); m.Rod(V(0.05f, 0.36f, -0.4f), V(0.14f, 0.56f, -0.36f), 0.012f, Pal.Gold, 3);
                for (int q = 0; q < 5; q++)
                {
                    float a = Mathf.Pi + Mathf.Pi * q / 4; var b = V(Mathf.Cos(a) * 0.66f, 0, Mathf.Sin(a) * 0.62f);
                    m.Frustum(b, 0.045f, 0.04f, 0.4f, 6, Pal.Ivory, 0, null, 1, 0); m.BoxB(b + V(0, 0.4f, 0), V(0.12f, 0.04f, 0.12f), Pal.Stone);
                }
                m.Frustum(V(0.42f, 0, 0.42f), 0.13f, 0.13f, 0.06f, 8, Pal.StoneD); k.G.Disc(V(0.42f, 0.062f, 0.42f), 0.1f, 8, Hex("#7fd4ee"));
                Banner(V(-0.5f, 0, 0.45f), team, 0.55f, 0.24f, 0.17f);
                if (b1)
                {   // theatre: half a ring of stone seats round a stage
                    for (int r = 0; r < 3; r++) for (int q = 0; q < 6; q++) { float a = Mathf.Pi * (0.08f + 0.84f * q / 5); float rr = 0.2f + r * 0.085f; m.BoxB(V(-0.36f + Mathf.Cos(a) * rr, 0, 0.3f + Mathf.Sin(a) * rr * 0.9f), V(0.1f, 0.04f + r * 0.045f, 0.085f), r % 2 == 0 ? Pal.Stone : Pal.Ivory); }
                    m.BoxB(V(-0.36f, 0, 0.24f), V(0.26f, 0.03f, 0.1f), Pal.LWood); m.Quad2(V(-0.5f, 0.03f, 0.2f), V(-0.22f, 0.03f, 0.2f), V(-0.22f, 0.24f, 0.2f), V(-0.5f, 0.24f, 0.2f), team);
                }
                if (b2)
                {   // great hall: a long high-roofed hall with banners at its door
                    m.BoxB(V(0.2f, 0, -0.5f), V(0.7f, 0.26f, 0.3f), Pal.Wall); m.Gable(V(0.2f, 0.26f, -0.5f), 0.78f, 0.38f, 0.3f, team, Pal.Wall);
                    m.Box(V(0.2f, 0.12f, -0.346f), V(0.1f, 0.2f, 0.012f), Pal.DWood); foreach (float sx in new[] { -1f, 1f }) m.Box(V(0.2f + sx * 0.2f, 0.2f, -0.346f), V(0.06f, 0.2f, 0.012f), Pal.Gold);
                }
                break;
            case "garrison":
            {
                var cs = new[] { V(-0.6f, 0, -0.55f), V(0.6f, 0, -0.55f), V(0.6f, 0, 0.5f), V(-0.6f, 0, 0.5f) };
                for (int q = 0; q < 4; q++)
                {
                    Vector3 a = cs[q], b = cs[(q + 1) % 4]; int n = 8;
                    for (int z = 0; z <= n; z++) { if (q == 2 && (z == 4 || z == 3 || z == 5)) continue; var at = a.Lerp(b, z / (float)n); m.Frustum(at, 0.04f, 0.0f, 0.24f + 0.03f * (z % 2), 4, Pal.Wood, 0.7f); }
                }
                m.BoxB(V(-0.2f, 0, -0.32f), V(0.5f, 0.2f, 0.28f), Hex("#8d8780")); m.Gable(V(-0.2f, 0.2f, -0.32f), 0.58f, 0.34f, 0.16f, team, Hex("#8d8780"));
                m.BoxB(V(0.42f, 0, -0.38f), V(0.2f, 0.5f, 0.2f), Pal.Stone); m.Frustum(V(0.42f, 0.5f, -0.38f), 0.2f, 0, 0.2f, 4, team, Mathf.Pi / 4);
                Banner(V(0.42f, 0.68f, -0.38f), team, 0.3f, 0.22f, 0.14f);
                m.Rod(V(-0.3f, 0, 0.25f), V(-0.3f, 0.26f, 0.25f), 0.014f, Pal.DWood); m.Rod(V(-0.4f, 0.18f, 0.25f), V(-0.2f, 0.18f, 0.25f), 0.012f, Pal.DWood); m.Blob(V(-0.3f, 0.3f, 0.25f), V(0.04f, 0.045f, 0.04f), Hex("#d8c9a0"), 5, 3, 0, 4);
                m.Frustum(V(0.3f, 0, 0.25f), 0.09f, 0.09f, 0.02f, 8, Pal.Cream); m.Frustum(V(0.3f, 0.02f, 0.25f), 0.05f, 0.05f, 0.005f, 8, Hex("#d83a34"));
                if (b1)
                {   // barracks: a second long hall and rows of tents
                    m.BoxB(V(-0.38f, 0, 0.08f), V(0.3f, 0.16f, 0.2f), Hex("#8d8780")); m.Gable(V(-0.38f, 0.16f, 0.08f), 0.36f, 0.26f, 0.12f, team, Hex("#8d8780"));
                    for (int q = 0; q < 3; q++) m.Frustum(V(-0.05f + q * 0.16f, 0, 0.02f), 0.07f, 0, 0.13f, 4, Pal.Cream, Mathf.Pi / 4);
                }
                if (b2)
                {   // armoury: a squat stone store, shields on its wall, a rack of spears
                    m.BoxB(V(0.38f, 0, 0.12f), V(0.26f, 0.24f, 0.24f), Pal.StoneD, 0.94f, 0.94f); m.BoxB(V(0.38f, 0.24f, 0.12f), V(0.3f, 0.04f, 0.28f), Pal.Dark);
                    for (int q = 0; q < 3; q++) { m.Frustum(V(0.3f + q * 0.08f, 0.13f, 0.245f), 0.035f, 0.035f, 0.01f, 6, q == 1 ? Pal.Steel : team); m.Rod(V(0.12f + q * 0.03f, 0, 0.3f), V(0.14f + q * 0.03f, 0.4f, 0.24f), 0.006f, Pal.LWood, 3); }
                }
                break;
            }
            case "harbour":
            {
                // on a coast tile: a pier and a warehouse on piles, turned to the nearest land
                float yaw = 0; int i = c.s.tiles.IndexOf(t);
                var near = neighbors(c.s, i);
                for (int e = 0; e < 6; e++) if (!Hex3.Wet(c.s.tiles[near[e]])) { var d = Hex3.Mid[e]; yaw = Mathf.RadToDeg(Mathf.Atan2(d.X, d.Z)) + 180; break; }
                using (k.At(V(0, 0.07f, 0), yaw))
                {
                    m.Box(V(0, 0, -0.5f), V(1.1f, 0.03f, 0.5f), Pal.LWood, 1, 1, null, true);
                    m.Box(V(0, 0, 0.2f), V(0.24f, 0.03f, 1.0f), Pal.LWood, 1, 1, null, true);
                    foreach (float x in new[] { -0.5f, 0, 0.5f }) foreach (float z in new[] { -0.72f, -0.28f }) m.Rod(V(x, -0.3f, z), V(x, 0.05f, z), 0.025f, Pal.DWood, 5);
                    foreach (float z in new[] { 0.1f, 0.4f, 0.68f }) foreach (float x in new[] { -0.11f, 0.11f }) m.Rod(V(x, -0.3f, z), V(x, 0.07f, z), 0.02f, Pal.DWood, 5);
                    House(V(-0.26f, 0.015f, -0.56f), 0, 0.42f, 0.26f, 0.2f, Pal.Wall, team, 1, false);
                    Barrel(V(0.2f, 0.015f, -0.62f), 0.045f); Crate(V(0.36f, 0.015f, -0.5f), 0.1f); Crate(V(0.3f, 0.015f, -0.36f), 0.08f);
                    m.Frustum(V(0.46f, 0.015f, -0.7f), 0.07f, 0.05f, 0.5f, 6, Pal.Ivory, 0, null, 1, 0); m.Frustum(V(0.46f, 0.515f, -0.7f), 0.075f, 0.075f, 0.02f, 6, Pal.StoneD); k.G.Frustum(V(0.46f, 0.535f, -0.7f), 0.045f, 0.045f, 0.06f, 5, Hex("#ffe08a")); m.Frustum(V(0.46f, 0.595f, -0.7f), 0.08f, 0, 0.08f, 6, team);
                    if (b1)
                    {   // lighthouse: a tall banded tower at the pier's end
                        for (int q = 0; q < 4; q++) m.Frustum(V(0, 0.03f + q * 0.2f, 0.72f), 0.1f - q * 0.012f, 0.088f - q * 0.012f, 0.2f, 7, q % 2 == 0 ? Pal.Ivory : team, 0, null, 1, 0);
                        m.Frustum(V(0, 0.83f, 0.72f), 0.09f, 0.09f, 0.02f, 7, Pal.StoneD); k.G.Frustum(V(0, 0.85f, 0.72f), 0.05f, 0.05f, 0.09f, 5, Hex("#fff0a0")); m.Frustum(V(0, 0.94f, 0.72f), 0.09f, 0, 0.1f, 7, Hex("#b8402a"));
                    }
                    if (b2)
                    {   // shipyard: a hull on the slip, ribs still bare
                        using (k.At(V(-0.42f, 0.04f, 0.2f), 90, 1.25f)) SmallBoat(Pal.Cream, team, false);
                        for (int q = 0; q < 4; q++) foreach (float sx in new[] { -1f, 1f }) m.Rod(V(-0.42f + sx * 0.2f, -0.2f, 0.02f + q * 0.12f), V(-0.42f + sx * 0.16f, 0.26f, 0.02f + q * 0.12f), 0.01f, Pal.LWood, 3);
                        m.Rod(V(-0.62f, 0.26f, 0.02f), V(-0.62f, 0.26f, 0.38f), 0.01f, Pal.LWood, 3);
                    }
                    using (k.At(V(0.32f, -0.07f, 0.45f), 10, 0.9f)) SmallBoat(Pal.Cream, team, false);
                }
                break;
            }
            default:
                House(V(0, 0, -0.3f), 0, 0.5f, 0.34f, 0.26f, Pal.Wall, team);
                break;
        }
        k.Burnt = false;
        if (t.pillaged) Wreck(t.quarter == "harbour" ? 0.09f : 0, 1, 2);
    }
    /// What pillage leaves on top of the fallen buildings: rubble, charred beams, embers still alight, smoke.
    void Wreck(float y, float sc, float ys)
    {
        var m = k.S; var g = new Rng((int)(pt.X * 13), (int)(pt.Z * 7));
        using var _ = k.Stretch(V(0, y, 0), V(sc, ys * sc, sc));
        for (int q = 0; q < 7; q++)
        {
            float a = q * 0.9f + g.F(); float r = 0.2f + 0.4f * g.F(); var p = V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
            m.Blob(p + V(0, 0.02f, 0), V(0.07f + 0.05f * g.F(), 0.04f, 0.06f), q % 2 == 0 ? Hex("#8d8780") : Hex("#5f5a55"), 5, 2, 0.3f, q + 3, null, true);
            if (q % 2 == 0) m.Rod(p + V(0.05f, 0, 0.04f), p + V(g.R(-0.12f, 0.12f), 0.2f + 0.14f * g.F(), g.R(-0.1f, 0.1f)), 0.018f, Hex("#3a2f28"), 4);
            if (q % 3 == 0) k.G.Blob(p + V(-0.04f, 0.035f, 0.05f), V(0.035f, 0.02f, 0.03f), Hex("#ff7a1a"), 4, 2, 0.2f, q);
        }
        m.Rod(V(-0.3f, 0.03f, 0.25f), V(0.2f, 0.1f, 0.35f), 0.02f, Hex("#3a2f28"), 4);
        Cities.Smoke(k, V(-0.15f, 0.12f, -0.2f), 1.5f, Hex("#6a6460")); Cities.Smoke(k, V(0.3f, 0.1f, 0.15f), 1.1f, Hex("#7d7772"));
    }
    /// A quarter still being raised: the paved yard, a shell in scaffolding.
    void QuarterWorks(string type, int owner)
    {
        var team = Pal.Team(c.ColorOf(owner));
        using var _ = k.At(pt, 0);
        if (type != "harbour") Paved(0.86f, Hex("#cdbb94"));
        using var __ = k.At(V(0, type == "harbour" ? 0.07f : 0.012f, -0.2f));
        if (type == "harbour") k.S.Box(V(0, 0, 0), V(1.0f, 0.03f, 0.7f), Pal.LWood, 1, 1, null, true);
        Wonders.Works(k, 0.7f, 0.5f, team);
    }

    // ---------- ruins and lairs ----------
    void Ruin()
    {
        using var _ = k.At(pt, 0); var m = k.S;
        var st = Hex("#c2bdb0"); var moss = Hex("#8fa77a");
        m.Disc(V(0, 0.012f, 0), 0.7f, 7, Hex("#b9b29f"), 0.4f, 0.85f);
        float[] hs = { 0.52f, 0.3f, 0.44f, 0.16f, 0.36f };
        for (int q = 0; q < 5; q++)
        {
            float a = Mathf.Pi * 0.9f + Mathf.Pi * 1.2f * q / 4; var b = V(Mathf.Cos(a) * 0.6f, 0, Mathf.Sin(a) * 0.56f);
            m.BoxB(b, V(0.15f, 0.04f, 0.15f), Pal.StoneD);
            m.Frustum(b + V(0, 0.04f, 0), 0.055f, 0.05f, hs[q], 6, q % 2 == 0 ? st : moss.Lerp(st, 0.6f), 0, null, 1, 1);
        }
        // a broken arch between the two tallest, and a fallen drum
        { float a0 = Mathf.Pi * 0.9f, a2 = Mathf.Pi * 0.9f + Mathf.Pi * 1.2f * 0.5f; var p0 = V(Mathf.Cos(a0) * 0.6f, 0.56f, Mathf.Sin(a0) * 0.56f); var p2 = V(Mathf.Cos(a2) * 0.6f, 0.48f, Mathf.Sin(a2) * 0.56f); m.Rod(p0, p0.Lerp(p2, 0.62f) + V(0, 0.03f, 0), 0.05f, st); }
        using (k.Rot(V(0.42f, 0.05f, 0.45f), 0, 40, 90)) m.Frustum(V(0, -0.1f, 0), 0.05f, 0.05f, 0.22f, 6, st, 0, null, 1, 2);
        m.BoxB(V(-0.4f, 0, 0.5f), V(0.16f, 0.09f, 0.12f), moss.Lerp(st, 0.5f)); m.BoxB(V(0.1f, 0, 0.62f), V(0.12f, 0.07f, 0.1f), st);
        k.G.Blob(V(0, 0.16f, -0.52f), V(0.035f, 0.05f, 0.035f), Hex("#ffe08a"), 4, 3, 0, 1);
        m.Frustum(V(0, 0, -0.52f), 0.1f, 0.08f, 0.1f, 6, Pal.StoneD);
    }
    void Lair()
    {
        using var _ = k.At(pt, 0); var m = k.S;
        var hide = Hex("#5a3a28"); var red = new Color(MapRender.RAIDER_COLOR).Lerp(Hex("#b8402a"), 0.6f);
        m.Disc(V(0, 0.012f, 0), 0.72f, 7, Hex("#6f5a44"), 0.2f, 0.85f);
        for (int q = 0; q < 14; q++)
        {
            if (q >= 3 && q <= 4) continue;
            float a = Mathf.Tau * q / 14; var b = V(Mathf.Cos(a) * 0.8f, 0, Mathf.Sin(a) * 0.74f);
            using (k.Rot(b, Mathf.Sin(a) * 18, 0, -Mathf.Cos(a) * 18)) m.Frustum(V(0, 0, 0), 0.045f, 0, 0.36f + 0.06f * (q % 3), 4, Pal.DWood, a);
        }
        m.Frustum(V(-0.1f, 0, -0.5f), 0.36f, 0.03f, 0.5f, 7, hide, 0.3f, null, 1, 0);
        m.Tri(V(-0.2f, 0, -0.2f), V(0f, 0, -0.2f), V(-0.1f, 0.26f, -0.3f), Pal.Dark, V(-0.1f, 0.1f, -1));
        foreach (float sx in new[] { -1f, 1f }) m.Rod(V(-0.1f + sx * 0.05f, 0.46f, -0.5f), V(-0.1f + sx * 0.16f, 0.66f, -0.5f), 0.012f, Pal.DWood, 3);
        m.Rod(V(0.5f, 0, -0.42f), V(0.5f, 0.6f, -0.42f), 0.02f, Pal.DWood); m.Blob(V(0.5f, 0.64f, -0.42f), V(0.06f, 0.065f, 0.06f), Pal.Ivory, 5, 3, 0, 2); m.Rod(V(0.44f, 0.66f, -0.42f), V(0.36f, 0.74f, -0.42f), 0.014f, 0, Pal.Ivory, 3); m.Rod(V(0.56f, 0.66f, -0.42f), V(0.64f, 0.74f, -0.42f), 0.014f, 0, Pal.Ivory, 3);
        m.Tri2(V(0.5f, 0.56f, -0.42f), V(0.5f, 0.36f, -0.42f), V(0.74f, 0.44f, -0.4f), red);
        m.Disc(V(0.36f, 0.014f, 0.46f), 0.1f, 6, Pal.Dark); Flame(V(0.36f, 0.02f, 0.46f), 0.045f);
        m.Rod(V(-0.55f, 0, 0.42f), V(-0.55f, 0.5f, 0.42f), 0.016f, Pal.DWood); m.Tri2(V(-0.55f, 0.5f, 0.42f), V(-0.55f, 0.3f, 0.42f), V(-0.32f, 0.38f, 0.44f), red);
    }

    // ---------- resources: a small sign of what the land holds ----------
    void Resource(string kind, bool wet)
    {
        using var _ = k.At(pt + ResourceAt, 0); var m = k.S;
        switch (kind)
        {
            case "grain":
                foreach (var b in new[] { V(-0.12f, 0, 0.04f), V(0.1f, 0, -0.06f), V(0.02f, 0, 0.16f) })
                { m.Frustum(b, 0.075f, 0.04f, 0.17f, 6, Hex("#e3c35c"), 0, null, 1, 0); m.Frustum(b + V(0, 0.17f, 0), 0.04f, 0.085f, 0.09f, 6, Hex("#f0d878")); m.Frustum(b + V(0, 0.15f, 0), 0.048f, 0.048f, 0.03f, 6, Hex("#a8744a"), 0, null, 1, 0); }
                break;
            case "game":
                Quadruped(V(0, 0, 0), 215, 0.42f, Hex("#a8744a"), Hex("#f1e7cd"), true);
                Quadruped(V(0.16f, 0, -0.14f), 250, 0.32f, Hex("#b98a55"), Hex("#f1e7cd"), false);
                break;
            case "fish":
                for (int q = 0; q < 3; q++)
                {
                    float a = q * 2.2f + 0.4f; var b = V(Mathf.Cos(a) * 0.13f, 0.0f, Mathf.Sin(a) * 0.12f);
                    using (k.Rot(b, -35, a * 57 + 40, 0)) { m.Blob(V(0, 0.07f, 0), V(0.035f, 0.045f, 0.1f), Hex("#c7d4de"), 5, 3, 0, 1, Hex("#7fa0b8")); m.Tri2(V(0, 0.07f, -0.09f), V(0, 0.13f, -0.16f), V(0, 0.02f, -0.16f), Hex("#7fa0b8")); }
                    k.W.Disc(b + V(0, 0.008f, 0), 0.1f, 7, new Color(1, 1, 1, 0.4f));
                }
                break;
            case "stone":
                m.BoxB(V(-0.08f, 0, 0), V(0.2f, 0.11f, 0.14f), Hex("#dedbd2")); m.BoxB(V(0.12f, 0, 0.03f), V(0.15f, 0.1f, 0.13f), Hex("#c9c6bd")); m.BoxB(V(0, 0.11f, 0.01f), V(0.17f, 0.1f, 0.12f), Hex("#e8e5dc"));
                break;
            case "gems":
                m.Blob(V(0, 0.03f, 0), V(0.16f, 0.07f, 0.13f), Pal.RockD, 5, 2, 0.25f, 3, null, true);
                Crystal(V(-0.06f, 0.04f, 0), 0.2f, 0.04f, Hex("#ff5a7a"), -12); Crystal(V(0.06f, 0.04f, 0.03f), 0.16f, 0.035f, Hex("#4ade80"), 14, 30); Crystal(V(0, 0.05f, -0.05f), 0.24f, 0.04f, Hex("#5ab4ff"), 3, 60);
                break;
            case "silk":
                m.Rod(V(-0.13f, 0, 0), V(-0.13f, 0.26f, 0), 0.012f, Pal.DWood, 4); m.Rod(V(0.13f, 0, 0), V(0.13f, 0.26f, 0), 0.012f, Pal.DWood, 4); m.Rod(V(-0.15f, 0.25f, 0), V(0.15f, 0.25f, 0), 0.01f, Pal.Wood, 4);
                m.Quad2(V(-0.11f, 0.25f, 0), V(-0.01f, 0.25f, 0), V(-0.01f, 0.05f, 0.05f), V(-0.11f, 0.07f, 0.05f), Hex("#e87ab0")); m.Quad2(V(0.01f, 0.25f, 0), V(0.11f, 0.25f, 0), V(0.11f, 0.09f, 0.05f), V(0.01f, 0.04f, 0.05f), Hex("#b68cf0"));
                m.Blob(V(0, 0.03f, 0.16f), V(0.04f, 0.03f, 0.05f), Pal.Ivory, 5, 3, 0, 1); m.Blob(V(0.1f, 0.03f, 0.15f), V(0.035f, 0.03f, 0.045f), Pal.Ivory, 5, 3, 0, 2);
                break;
            case "wine":
                for (int r = 0; r < 2; r++)
                {
                    float z = -0.08f + r * 0.17f;
                    m.Rod(V(-0.17f, 0, z), V(-0.17f, 0.17f, z), 0.01f, Pal.DWood, 3); m.Rod(V(0.17f, 0, z), V(0.17f, 0.17f, z), 0.01f, Pal.DWood, 3); m.Rod(V(-0.17f, 0.16f, z), V(0.17f, 0.16f, z), 0.007f, Pal.Wood, 3);
                    for (int q = 0; q < 3; q++) { m.Blob(V(-0.11f + q * 0.11f, 0.13f, z), V(0.05f, 0.04f, 0.035f), Hex("#4f9443"), 4, 2, 0.2f, q); m.Blob(V(-0.11f + q * 0.11f, 0.08f, z + 0.02f), V(0.025f, 0.035f, 0.025f), Hex("#7b3fa0"), 4, 3, 0, 5); }
                }
                break;
            case "spice":
                foreach (var (b, col) in new[] { (V(-0.11f, 0, 0.02f), Hex("#d9482b")), (V(0.09f, 0, -0.05f), Hex("#e8a020")), (V(0.02f, 0, 0.14f), Hex("#8a5a2a")) })
                { m.Frustum(b, 0.06f, 0.075f, 0.09f, 6, Hex("#c9b48a"), 0, null, 1, 0); m.Blob(b + V(0, 0.09f, 0), V(0.065f, 0.045f, 0.065f), col, 5, 2, 0.1f, 2, null, true); }
                break;
            case "pearls":
                using (k.At(V(0, 0.0f, 0), 0))
                {
                    m.Blob(V(0, 0.01f, 0), V(0.14f, 0.045f, 0.12f), Hex("#d8cfc0"), 6, 2, 0.1f, 1, Hex("#f0e6d8"), true);
                    using (k.Rot(V(0, 0.03f, -0.1f), -50, 0, 0)) m.Blob(V(0, 0, 0.1f), V(0.14f, 0.04f, 0.12f), Hex("#e8a8b8"), 6, 2, 0.1f, 2, Hex("#f0e6d8"), true);
                    k.G.Blob(V(0, 0.075f, 0.01f), V(0.04f, 0.04f, 0.04f), Hex("#fffaf0"), 5, 3, 0, 3);
                }
                break;
            case "incense":
                m.Frustum(V(0, 0, 0), 0.05f, 0.09f, 0.1f, 6, Hex("#b8862e"), 0, null, 1, 0); m.Frustum(V(0, 0.1f, 0), 0.09f, 0.05f, 0.04f, 6, Hex("#d9a53c"));
                foreach (float a in new[] { 0.5f, 2.6f, 4.7f }) m.Rod(V(Mathf.Cos(a) * 0.06f, 0, Mathf.Sin(a) * 0.06f), V(Mathf.Cos(a) * 0.09f, -0.0f, Mathf.Sin(a) * 0.09f) + V(0, 0.0f, 0), 0.012f, Hex("#b8862e"), 3);
                k.G.Blob(V(0, 0.15f, 0), V(0.025f, 0.02f, 0.025f), Hex("#ff9a2e"), 4, 2, 0, 1);
                m.Blob(V(0.02f, 0.24f, 0), V(0.04f, 0.04f, 0.04f), Hex("#e0dce8"), 5, 3, 0.2f, 2); m.Blob(V(-0.02f, 0.34f, 0.02f), V(0.055f, 0.05f, 0.055f), Hex("#eeeaf4"), 5, 3, 0.2f, 3); m.Blob(V(0.04f, 0.46f, 0), V(0.07f, 0.055f, 0.07f), Hex("#f6f3fa"), 5, 3, 0.2f, 4);
                break;
            case "horses":
                Quadruped(V(-0.02f, 0, 0), 205, 0.5f, Hex("#7a4e2c"), Hex("#2a2b33"), false);
                Fence(V(-0.24f, 0, 0.2f), V(0.24f, 0, 0.24f), 3);
                break;
            case "iron":
                m.Blob(V(0, 0.02f, 0), V(0.18f, 0.13f, 0.15f), Hex("#5a5560"), 6, 3, 0.25f, 7, Hex("#6e6874"), true);
                m.Blob(V(0.07f, 0.1f, 0.06f), V(0.06f, 0.05f, 0.05f), Hex("#b5552f"), 4, 2, 0.3f, 8); m.Blob(V(-0.08f, 0.08f, 0.02f), V(0.05f, 0.045f, 0.05f), Hex("#c8643c"), 4, 2, 0.3f, 9);
                m.BoxB(V(0.2f, 0, 0.14f), V(0.12f, 0.04f, 0.06f), Pal.DSteel, 0.8f, 0.7f, Pal.Steel); m.BoxB(V(0.16f, 0, 0.22f), V(0.12f, 0.04f, 0.06f), Pal.DSteel, 0.8f, 0.7f, Pal.Steel);
                break;
            case "starmetal":
                m.Disc(V(0, 0.012f, 0), 0.24f, 7, Hex("#3a3340"), 0.3f);
                m.Blob(V(0, 0.07f, 0), V(0.13f, 0.11f, 0.12f), Hex("#2b3350"), 6, 3, 0.3f, 12, Hex("#3d4a78"));
                k.G.Blob(V(0.04f, 0.15f, 0.04f), V(0.035f, 0.03f, 0.035f), Hex("#7fe8ff"), 4, 2, 0.3f, 13); k.G.Blob(V(-0.07f, 0.1f, 0.07f), V(0.03f, 0.025f, 0.03f), Hex("#7fe8ff"), 4, 2, 0.3f, 14);
                k.G.Frustum(V(0.02f, 0.2f, 0), 0.012f, 0, 0.14f, 4, Hex("#bff6ff"));
                break;
            case "crystal":
                Crystal(V(0, 0, 0), 0.4f, 0.06f, Hex("#c7a8ff")); Crystal(V(0.1f, 0, 0.05f), 0.24f, 0.045f, Hex("#e0c8ff"), 16); Crystal(V(-0.1f, 0, 0.03f), 0.28f, 0.045f, Hex("#b68cf0"), -14, 40); Crystal(V(0.02f, 0, 0.12f), 0.16f, 0.04f, Hex("#e0c8ff"), 20, 90);
                break;
        }
    }
}
