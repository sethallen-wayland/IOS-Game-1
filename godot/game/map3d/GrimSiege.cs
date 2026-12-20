// Grim (textured): new siege engines. Heavy squared timber, iron strapping and spoked iron-shod wheels; the catapult an onager with
// its rope skein and padded stop beam, the ram a hide-roofed tortoise with an iron ram's head on chains, the tower three storeys of
// planks and hides with a drawbridge and parapet, the ballista and scorpion torsion bows on a turning trestle, the trebuchet a
// counterweight engine with a box of stones, the dwarves' bombard a banded bronze gun on a split-trail carriage. Each keeps the parts
// its old model moved (wheels, the throwing arm, the stone, the recoil) about the same pivots, and its crew and muzzle.
using System;
using Godot;

namespace Meridian.Game.Map3D;

public static partial class Figures
{
    static readonly Color Iron = new("#4a4a50"), Rope = new("#8a7450");

    /// A squared beam from a to b.
    static void Beam(MB s, Vector3 a, Vector3 b, float w, Color col) => s.Rod(a, b, w, col, 4);
    /// An iron band round a beam at p, along `along` (x, y or z of the beam).
    static void Band(MB s, Vector3 p, Vector3 size) => s.Box(p, size, Iron);

    /// A spoked wheel with an iron tyre, turning about the X axis at p.
    static void GWheel(Kit k, Vector3 p, float r, int spokes = 8)
    {
        var s = k.S;
        using var wh = k.Part(Rg.Wheel, p);
        using var _ = k.Rot(p, 0, 0, 90);
        // (here the wheel lies in the local XZ plane, its axle along local Y)
        int n = 14; Vector3 P(int i, float rr) { float a = Mathf.Tau * i / n; return V(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr); }
        for (int i = 0; i < n; i++)
        {
            s.Rod(P(i, r * 0.9f), P(i + 1, r * 0.9f), r * 0.11f, Pal.DWood, 4);
            s.Rod(P(i, r * 1.0f), P(i + 1, r * 1.0f), r * 0.05f, Iron, 4);
        }
        for (int q = 0; q < spokes; q++) { float a = Mathf.Tau * (q + 0.5f) / spokes; s.Rod(V(0, 0, 0), V(Mathf.Cos(a) * r * 0.86f, 0, Mathf.Sin(a) * r * 0.86f), r * 0.055f, Pal.Wood, 4); }
        s.Frustum(V(0, -r * 0.2f, 0), r * 0.22f, r * 0.22f, r * 0.4f, 8, Pal.DWood, 0, null, 1, 2);
        s.Frustum(V(0, -r * 0.3f, 0), r * 0.12f, r * 0.12f, r * 0.6f, 6, Iron, 0, null, 1, 2);
    }
    /// A heap of round stones (shot for the engines).
    static void StonePile(MB s, Vector3 at, float r, int n, int seed)
    {
        for (int q = 0; q < n; q++)
        {
            float a = q * 2.4f, d = q == 0 ? 0 : r * (0.9f + 0.3f * MB.Hash(seed, q, 1)), y = q == 0 ? r * 1.6f : 0;
            if (q >= 5) { a = (q - 5) * 2.1f + 0.7f; d = r * 0.6f; y = r * 1.3f; }
            s.Blob(at + V(Mathf.Cos(a) * d, r * 0.85f + y, Mathf.Sin(a) * d), V(r, r * 0.9f, r), q % 2 == 0 ? Pal.Rock : Pal.RockD, 6, 3, 0.15f, seed + q);
        }
    }

    /// The onager: an iron-bound frame on four wheels, a skein of twisted rope at the foot of the arm, a padded beam that stops it.
    static void GCatapult(Kit k, Color team, RaceLook L)
    {
        var s = k.S; Crew(k, team, L, V(-0.38f, 0, 0.32f));
        StonePile(s, V(0.36f, 0, 0.32f), 0.045f, 7, 3);
        using var machine = k.Group(Rg.Machine, V(0, 0, 0), 0.3f);
        foreach (float sx in Sides)
        {
            Beam(s, V(sx * 0.17f, 0.17f, -0.4f), V(sx * 0.17f, 0.17f, 0.4f), 0.038f, Pal.Wood);
            GWheel(k, V(sx * 0.235f, 0.13f, -0.26f), 0.13f); GWheel(k, V(sx * 0.235f, 0.13f, 0.26f), 0.13f);
            foreach (float z in new[] { -0.34f, 0.0f, 0.34f }) Band(s, V(sx * 0.17f, 0.17f, z), V(0.065f, 0.065f, 0.02f));
            // the uprights of the stop beam and their braces
            Beam(s, V(sx * 0.17f, 0.18f, 0.38f), V(sx * 0.12f, 0.62f, 0.3f), 0.028f, Pal.Wood);
            Beam(s, V(sx * 0.17f, 0.18f, 0.06f), V(sx * 0.12f, 0.62f, 0.3f), 0.022f, Pal.DWood);
            // the skein's housing, and its winding wheels
            Beam(s, V(sx * 0.13f, 0.17f, 0.16f), V(sx * 0.13f, 0.34f, 0.16f), 0.03f, Pal.DWood);
            using (k.Rot(V(sx * 0.165f, 0.26f, 0.16f), 0, 0, 90)) { s.Frustum(V(0, -0.012f, 0), 0.05f, 0.05f, 0.024f, 8, Iron, 0, null, 1, 2); for (int q = 0; q < 4; q++) { float aw = q * Mathf.Pi / 4; s.Rod(V(Mathf.Cos(aw) * -0.07f, 0, Mathf.Sin(aw) * -0.07f), V(Mathf.Cos(aw) * 0.07f, 0, Mathf.Sin(aw) * 0.07f), 0.008f, Pal.DWood, 4); } }
        }
        foreach (float z in new[] { -0.34f, 0.0f, 0.34f }) Beam(s, V(-0.2f, 0.19f, z), V(0.2f, 0.19f, z), 0.03f, Pal.DWood);
        Beam(s, V(-0.15f, 0.62f, 0.3f), V(0.15f, 0.62f, 0.3f), 0.038f, Pal.Wood);
        s.Blob(V(0, 0.6f, 0.26f), V(0.09f, 0.05f, 0.045f), L.leather, 6, 3, 0.1f, 2);
        var a = V(0, 0.26f, 0.16f); var b = V(0, 0.84f, -0.42f);
        s.Rod(V(-0.15f, 0.26f, 0.16f), V(0.15f, 0.26f, 0.16f), 0.05f, Rope, 7);
        for (int q = -2; q <= 2; q++) s.Rod(V(q * 0.05f, 0.21f, 0.16f), V(q * 0.05f + 0.025f, 0.31f, 0.16f), 0.012f, Pal.Dk(Rope, 0.8f), 3);
        using (k.Part(Rg.Sling, a))
        {
            s.Rod(a, b, 0.034f, 0.024f, Pal.LWood, 4);
            foreach (float t in new[] { 0.25f, 0.55f, 0.85f }) { var p = a.Lerp(b, t); s.Rod(p - (b - a).Normalized() * 0.012f, p + (b - a).Normalized() * 0.012f, 0.04f - 0.01f * t, Iron, 6); }
            s.Frustum(b + V(0, -0.03f, -0.03f), 0.05f, 0.09f, 0.06f, 9, Pal.DWood); s.Frustum(b + V(0, 0.025f, -0.03f), 0.092f, 0.092f, 0.012f, 9, Iron, 0, null, 1, 0);
        }
        using (k.Part(Rg.SlingAmmo, a)) s.Blob(b + V(0, 0.06f, -0.03f), V(0.065f, 0.06f, 0.065f), Pal.Rock, 6, 3, 0.18f, 4);
        Shoots(k, 7, "rock", a + V(0, 0.82f, 0.12f), false);
        // a pavise of planks in the realm's colour across the front, and its pennant
        s.Box(V(0, 0.34f, 0.43f), V(0.36f, 0.26f, 0.025f), team, 1, 1); for (int q = -1; q <= 1; q++) s.Box(V(q * 0.12f, 0.34f, 0.445f), V(0.012f, 0.25f, 0.008f), Pal.Dk(team, 0.7f));
        foreach (float sx in Sides) foreach (float sy in Sides) s.Blob(V(sx * 0.15f, 0.34f + sy * 0.1f, 0.447f), V(0.012f, 0.012f, 0.006f), Iron, 4, 2, 0, 1);
        s.Rod(V(0.2f, 0.17f, -0.4f), V(0.2f, 0.9f, -0.4f), 0.01f, Pal.DWood, 4); Pennant(k, V(0.2f, 0.9f, -0.4f), team, 0.24f, 0.12f, 1);
    }

    /// The tortoise: a ram slung under a plank roof draped in raw hides, on four wheels.
    static void GRam(Kit k, Color team, RaceLook L)
    {
        var s = k.S; Crew(k, team, L, V(-0.36f, 0, -0.32f));
        using var machine = k.Group(Rg.Machine, V(0, 0, 0), 0.3f);
        foreach (float sx in Sides)
        {
            GWheel(k, V(sx * 0.255f, 0.12f, -0.27f), 0.12f); GWheel(k, V(sx * 0.255f, 0.12f, 0.25f), 0.12f);
            Beam(s, V(sx * 0.2f, 0.17f, -0.44f), V(sx * 0.2f, 0.17f, 0.42f), 0.034f, Pal.Wood);
            foreach (float z in new[] { -0.36f, -0.06f, 0.24f }) { Beam(s, V(sx * 0.2f, 0.17f, z), V(sx * 0.2f, 0.58f, z), 0.026f, Pal.DWood); Band(s, V(sx * 0.2f, 0.2f, z), V(0.06f, 0.025f, 0.06f)); }
            Beam(s, V(sx * 0.2f, 0.58f, -0.44f), V(sx * 0.2f, 0.58f, 0.36f), 0.024f, Pal.Wood);
            Beam(s, V(sx * 0.2f, 0.2f, -0.36f), V(sx * 0.2f, 0.55f, -0.06f), 0.016f, Pal.DWood); Beam(s, V(sx * 0.2f, 0.2f, 0.24f), V(sx * 0.2f, 0.55f, -0.06f), 0.016f, Pal.DWood);
        }
        foreach (float z in new[] { -0.36f, 0.24f }) Beam(s, V(-0.22f, 0.19f, z), V(0.22f, 0.19f, z), 0.028f, Pal.DWood);
        // the roof: planks stepped down each side, hides over them hanging ragged past the eaves
        int planks = 5;
        foreach (float sx in Sides)
        {
            for (int q = 0; q < planks; q++)
            {
                float u0 = q / (float)planks, u1 = (q + 1) / (float)planks;
                Vector3 P(float u, float z) => V(sx * (0.27f - 0.27f * u), 0.56f + 0.24f * u, z);
                s.Quad2(P(u0, -0.48f), P(u0, 0.4f), P(u1, 0.4f) + V(0, 0.006f, 0), P(u1, -0.48f) + V(0, 0.006f, 0), q % 2 == 0 ? Pal.DWood : Pal.Dk(Pal.DWood, 0.85f));
            }
            for (int h = 0; h < 3; h++)
            {
                float z0 = -0.46f + h * 0.29f, z1 = z0 + 0.3f; var hide = h == 1 ? Pal.Dk(L.leather, 0.85f) : L.leather;
                Vector3 R(float z) => V(0, 0.81f, z); Vector3 E2(float z, float j) => V(sx * (0.31f + 0.02f * j), 0.5f - 0.05f * j, z);
                s.Quad2(R(z0) + V(0, 0.008f, 0), R(z1) + V(0, 0.008f, 0), E2(z1, MB.Hash(h, 1, (int)(sx + 2))), E2(z0, MB.Hash(h, 2, (int)(sx + 2))), hide);
                s.Tri2(E2(z0, 0), E2(z1, 0), E2((z0 + z1) / 2, 0) + V(sx * 0.01f, -0.07f, 0), Pal.Dk(hide, 0.9f));
            }
        }
        s.Box(V(0, 0.83f, -0.04f), V(0.06f, 0.025f, 0.92f), team);
        foreach (float sx in Sides) s.Box(V(sx * 0.14f, 0.7f, 0.405f), V(0.04f, 0.18f, 0.012f), team, 1, 1);
        // the log, barked, with an iron ram's head, hung on chains
        s.Rod(V(0, 0.36f, -0.5f), V(0, 0.36f, 0.42f), 0.075f, 0.068f, Pal.LWood, 8);
        foreach (float z in new[] { -0.4f, -0.1f, 0.2f }) s.Rod(V(0, 0.36f, z - 0.015f), V(0, 0.36f, z + 0.015f), 0.08f, Iron, 8);
        using (k.Rot(V(0, 0.36f, 0.42f), 90, 0, 0))
        {
            s.Frustum(V(0, 0, 0), 0.085f, 0.07f, 0.1f, 8, Iron, 0, Pal.Dk(Iron, 0.8f), 1, 2);
            s.Blob(V(0, 0.12f, 0), V(0.065f, 0.06f, 0.07f), Iron, 7, 3, 0, 3);
        }
        foreach (float sx in Sides) Curl(s, V(sx * 0.07f, 0.4f, 0.5f), sx, 0.07f, Pal.Dk(Iron, 1.2f));
        foreach (float z in new[] { -0.3f, 0.12f }) for (int q = 0; q < 4; q++) s.Rod(V(0, 0.58f - q * 0.05f, z), V(0, 0.54f - q * 0.05f, z), 0.012f, Iron, 4);
    }

    /// The siege tower: three storeys of timber, planked and hung with hides, a raised drawbridge and a parapet at the top.
    static void GTower(Kit k, Color team, RaceLook L)
    {
        var s = k.S; Crew(k, team, L, V(-0.38f, 0, 0.32f));
        using var machine = k.Group(Rg.Machine, V(0, 0, 0), 0.3f);
        foreach (float sx in Sides) foreach (float z in new[] { -0.22f, 0f, 0.22f }) GWheel(k, V(sx * 0.26f, 0.1f, z), 0.1f, 6);
        float y0 = 0.14f, y1 = 1.4f;
        Vector3 C(float sx, float sz, float y) { float t = (y - y0) / (y1 - y0), w = 0.23f - 0.05f * t; return V(sx * w, y, sz * w); }
        foreach (float sx in Sides) foreach (float sz in Sides) Beam(s, C(sx, sz, y0), C(sx, sz, y1 + 0.04f), 0.032f, Pal.Wood);
        float[] floors = { y0, 0.56f, 0.98f, y1 };
        foreach (float y in floors)
        {
            foreach (float sz in Sides) Beam(s, C(-1, sz, y), C(1, sz, y), 0.022f, Pal.DWood);
            foreach (float sx in Sides) Beam(s, C(sx, -1, y), C(sx, 1, y), 0.022f, Pal.DWood);
        }
        s.Box(V(0, y1, 0), V(0.38f, 0.025f, 0.38f), Pal.LWood);
        // the walls: planks on the front and sides, storey by storey; raw hides over the front
        for (int f = 0; f < 3; f++)
        {
            float ya = floors[f] + 0.02f, yb = floors[f + 1] - 0.01f;
            int n = 5;
            for (int q = 0; q < n; q++)
            {
                float u0 = q / (float)n, u1 = (q + 1) / (float)n; var col = (q + f) % 2 == 0 ? Pal.Wood : Pal.Dk(Pal.Wood, 0.85f);
                Vector3 F(float u, float y, float sx2, float sz2, bool side) { var a = C(sx2 < 0 ? -1 : 1, sz2, y); var b = side ? C(sx2 < 0 ? -1 : 1, -sz2, y) : C(-sx2, sz2, y); return a.Lerp(b, u); }
                // front (+Z)
                s.Quad2(C(-1, 1, ya).Lerp(C(1, 1, ya), u0) + V(0, 0, 0.012f), C(-1, 1, ya).Lerp(C(1, 1, ya), u1) + V(0, 0, 0.012f), C(-1, 1, yb).Lerp(C(1, 1, yb), u1) + V(0, 0, 0.012f), C(-1, 1, yb).Lerp(C(1, 1, yb), u0) + V(0, 0, 0.012f), col);
                foreach (float sx in Sides) s.Quad2(C(sx, -1, ya).Lerp(C(sx, 1, ya), u0) + V(sx * 0.012f, 0, 0), C(sx, -1, ya).Lerp(C(sx, 1, ya), u1) + V(sx * 0.012f, 0, 0), C(sx, -1, yb).Lerp(C(sx, 1, yb), u1) + V(sx * 0.012f, 0, 0), C(sx, -1, yb).Lerp(C(sx, 1, yb), u0) + V(sx * 0.012f, 0, 0), col);
            }
            var mid = (C(0, 1, ya) + C(0, 1, yb)) / 2;
            s.Box(mid + V(0, 0, 0.02f), V(0.02f, 0.11f, 0.01f), Grime);
            if (f < 2) { var hm = (C(-1, 1, ya) + C(1, 1, yb)) / 2; s.Quad2(C(-0.8f, 1, yb - 0.02f) + V(0, 0, 0.022f), C(0.8f, 1, yb - 0.02f) + V(0, 0, 0.022f), C(0.75f, 1, ya + 0.08f) + V(0, 0, 0.022f), C(-0.7f, 1, ya + 0.05f) + V(0, 0, 0.022f), f == 0 ? L.leather : Pal.Dk(L.leather, 0.85f)); }
        }
        // the open back: cross-braces and a ladder
        for (int f = 0; f < 3; f++) { s.Rod(C(-1, -1, floors[f]), C(1, -1, floors[f + 1]), 0.012f, Pal.DWood, 4); s.Rod(C(1, -1, floors[f]), C(-1, -1, floors[f + 1]), 0.012f, Pal.DWood, 4); }
        foreach (float sx in new[] { -0.06f, 0.06f }) s.Rod(V(sx, y0, -0.12f), V(sx, y1, -0.1f), 0.01f, Pal.LWood, 4);
        for (int q = 1; q < 12; q++) s.Rod(V(-0.06f, y0 + q * 0.105f, -0.12f + q * 0.0017f), V(0.06f, y0 + q * 0.105f, -0.12f + q * 0.0017f), 0.007f, Pal.LWood, 3);
        // the parapet, the drawbridge raised against the front, the chains that will let it down, the banner
        foreach (float sx in new[] { -1f, -0.33f, 0.33f, 1f }) foreach (float sz in Sides) s.BoxB(C(sx, sz, y1) + V(0, 0, 0), V(0.05f, 0.11f, 0.05f), Pal.Wood, 1, 1, Pal.LWood);
        foreach (float sz in new[] { -0.33f, 0.33f }) foreach (float sx in Sides) s.BoxB(C(sx, sz, y1), V(0.05f, 0.11f, 0.05f), Pal.Wood, 1, 1, Pal.LWood);
        var hinge = C(0, 1, floors[2] + 0.06f) + V(0, 0, 0.03f);
        s.Box(hinge + V(0, 0.2f, 0.01f), V(0.28f, 0.4f, 0.025f), Pal.LWood); for (int q = -1; q <= 1; q++) s.Box(hinge + V(q * 0.09f, 0.2f, 0.026f), V(0.012f, 0.38f, 0.01f), Pal.DWood);
        s.Box(hinge + V(0, 0.28f, 0.03f), V(0.14f, 0.14f, 0.008f), team);
        foreach (float sx in Sides) s.Rod(hinge + V(sx * 0.13f, 0.38f, 0.02f), C(sx * 0.7f, 1, y1 + 0.1f), 0.006f, Iron, 3);
        s.Rod(C(1, -1, y1), C(1, -1, y1) + V(0, 0.42f, 0), 0.011f, Pal.DWood, 4); s.Flag(C(1, -1, y1) + V(0, 0.42f, 0), V(0.24f, 0, 0.02f), 0.15f, team, true);
    }

    /// The ballista (and the scorpion, heavier, iron-armed, behind a shield): a torsion bow on a turning trestle.
    static void GBallista(Kit k, Color team, RaceLook L, bool heavy)
    {
        var s = k.S; Crew(k, team, L, V(-0.34f, 0, -0.26f));
        using var machine = k.Group(Rg.Machine, V(0, 0, 0), 0.3f);
        float sc = heavy ? 1.15f : 1f; Color arm = heavy ? Iron : Pal.LWood;
        // the trestle: crossed feet, a post, struts
        Beam(s, V(-0.26f, 0.025f, 0), V(0.26f, 0.025f, 0), 0.03f, Pal.DWood); Beam(s, V(0, 0.025f, -0.26f), V(0, 0.025f, 0.26f), 0.03f, Pal.DWood);
        Beam(s, V(0, 0.02f, 0), V(0, 0.4f, 0), 0.04f, Pal.Wood);
        foreach (var d in new[] { V(0.22f, 0, 0), V(-0.22f, 0, 0), V(0, 0, 0.22f), V(0, 0, -0.22f) }) s.Rod(V(0, 0.03f, 0) + d, V(0, 0.28f, 0), 0.014f, Pal.DWood, 4);
        s.Frustum(V(0, 0.38f, 0), 0.07f, 0.07f, 0.05f, 8, Iron);
        using (k.Rot(V(0, 0.47f, 0), -12, 0, 0))
        {
            Beam(s, V(0, 0, -0.42f * sc), V(0, 0, 0.36f * sc), 0.04f, Pal.Wood); s.Box(V(0, 0.03f, -0.02f), V(0.03f, 0.012f, 0.72f * sc), Pal.Dk(Pal.Wood, 0.6f));
            // the torsion frame: two skeins of rope between iron-capped beams
            var fz = 0.2f * sc;
            foreach (float y in new[] { -0.08f, 0.1f }) { Beam(s, V(-0.16f * sc, y, fz), V(0.16f * sc, y, fz), 0.03f, Pal.Wood); foreach (float sx in Sides) s.Frustum(V(sx * 0.1f * sc, y + (y > 0 ? 0.02f : -0.04f), fz), 0.035f, 0.035f, 0.02f, 8, Iron); }
            foreach (float sx in Sides) { s.Rod(V(sx * 0.1f * sc, -0.08f, fz), V(sx * 0.1f * sc, 0.1f, fz), 0.03f, Rope, 7); Beam(s, V(sx * 0.16f * sc, -0.1f, fz), V(sx * 0.16f * sc, 0.12f, fz), 0.018f, Pal.DWood); }
            foreach (float sx in Sides) s.Rod(V(sx * 0.1f * sc, 0.01f, fz), V(sx * 0.38f * sc, 0.01f, 0.05f), 0.022f, 0.014f, arm, 5);
            foreach (float sx in Sides) s.Rod(V(sx * 0.38f * sc, 0.01f, 0.05f), V(0, 0.04f, -0.24f), 0.004f, Pal.Ivory, 3);
            // the bolt, iron-headed and fletched
            s.Rod(V(0, 0.05f, -0.22f), V(0, 0.05f, 0.36f * sc), 0.01f, Pal.LWood, 4); s.Rod(V(0, 0.05f, 0.36f * sc), V(0, 0.05f, 0.44f * sc), 0.024f, 0, Iron, 4);
            foreach (float sx in Sides) s.Tri2(V(0, 0.05f, -0.2f), V(0, 0.05f, -0.12f), V(sx * 0.03f, 0.06f, -0.21f), Pal.Ivory);
            // the winch at the back
            s.Rod(V(-0.09f, 0.0f, -0.38f * sc), V(0.09f, 0.0f, -0.38f * sc), 0.028f, Pal.DWood, 7);
            foreach (float sx in Sides) { s.Rod(V(sx * 0.09f, 0, -0.38f * sc), V(sx * 0.11f, 0.08f, -0.38f * sc), 0.008f, Iron, 3); s.Rod(V(sx * 0.09f, 0, -0.38f * sc), V(sx * 0.11f, -0.08f, -0.38f * sc), 0.008f, Iron, 3); }
            if (heavy)
            {
                s.Box(V(0, 0.08f, 0.28f * sc), V(0.42f, 0.24f, 0.02f), team, 1, 1); s.Box(V(0, 0.08f, 0.27f * sc), V(0.44f, 0.26f, 0.012f), Iron, 1, 1);
                s.Box(V(0, 0.05f, 0.292f * sc), V(0.06f, 0.05f, 0.01f), Grime);
                foreach (float sx in Sides) foreach (float sy in Sides) s.Blob(V(sx * 0.18f, 0.08f + sy * 0.09f, 0.292f * sc), V(0.013f, 0.013f, 0.007f), Iron, 4, 2, 0, 1);
            }
            else s.Box(V(0, 0.02f, -0.34f), V(0.12f, 0.08f, 0.06f), team);
            Shoots(k, 7, "bolt", V(0, 0.06f, 0.4f), false);
        }
    }

    /// The counterweight trebuchet: two A-frames on a wheeled bed, a long arm, a hinged box of stones, a sling, a windlass.
    static void GTrebuchet(Kit k, Color team, RaceLook L)
    {
        var s = k.S; Crew(k, team, L, V(-0.42f, 0, 0.36f));
        StonePile(s, V(0.4f, 0, 0.36f), 0.04f, 6, 9);
        using var machine = k.Group(Rg.Machine, V(0, 0, 0), 0.3f);
        foreach (float sx in Sides)
        {
            Beam(s, V(sx * 0.21f, 0.1f, -0.46f), V(sx * 0.21f, 0.1f, 0.46f), 0.036f, Pal.Wood);
            GWheel(k, V(sx * 0.27f, 0.09f, -0.32f), 0.09f, 6); GWheel(k, V(sx * 0.27f, 0.09f, 0.32f), 0.09f, 6);
            Beam(s, V(sx * 0.2f, 0.12f, 0.32f), V(sx * 0.1f, 1.02f, 0), 0.03f, Pal.Wood); Beam(s, V(sx * 0.2f, 0.12f, -0.32f), V(sx * 0.1f, 1.02f, 0), 0.03f, Pal.Wood);
            Beam(s, V(sx * 0.2f, 0.12f, 0), V(sx * 0.1f, 1.0f, 0), 0.024f, Pal.DWood);
            Beam(s, V(sx * 0.17f, 0.45f, 0.21f), V(sx * 0.17f, 0.45f, -0.21f), 0.018f, Pal.DWood);
            Band(s, V(sx * 0.1f, 1.0f, 0), V(0.05f, 0.08f, 0.08f));
            foreach (float z in new[] { -0.4f, 0.4f }) Band(s, V(sx * 0.21f, 0.1f, z), V(0.06f, 0.06f, 0.02f));
        }
        foreach (float z in new[] { -0.4f, 0f, 0.4f }) Beam(s, V(-0.23f, 0.11f, z), V(0.23f, 0.11f, z), 0.028f, Pal.DWood);
        s.Rod(V(-0.15f, 1.0f, 0), V(0.15f, 1.0f, 0), 0.026f, Iron, 7);
        // the windlass that draws the arm down
        s.Rod(V(-0.17f, 0.3f, -0.3f), V(0.17f, 0.3f, -0.3f), 0.045f, Pal.DWood, 8);
        foreach (float sx in Sides) for (int q = 0; q < 4; q++) { float a = q * Mathf.Pi / 4; s.Rod(V(sx * 0.18f, 0.3f + Mathf.Sin(a) * 0.1f, -0.3f + Mathf.Cos(a) * 0.1f), V(sx * 0.18f, 0.3f - Mathf.Sin(a) * 0.1f, -0.3f - Mathf.Cos(a) * 0.1f), 0.009f, Pal.Wood, 4); }
        var a0 = V(0, 0.72f, 0.3f); var b0 = V(0, 1.52f, -0.56f); var axle = V(0, 1.0f, 0);
        s.Rod(V(0, 0.3f, -0.3f), b0.Lerp(a0, 0.0f) + V(0, -0.1f, 0), 0.004f, Rope, 3);
        using (k.Part(Rg.Sling, axle))
        {
            s.Rod(a0, b0, 0.04f, 0.022f, Pal.LWood, 4);
            foreach (float t in new[] { 0.12f, 0.36f, 0.6f }) { var p = a0.Lerp(b0, t); s.Rod(p - (b0 - a0).Normalized() * 0.014f, p + (b0 - a0).Normalized() * 0.014f, 0.046f - 0.02f * t, Iron, 6); }
            // the counterweight: a box of planks bound with iron, full of stones, hung on a hinge
            s.Rod(a0, a0 + V(0, -0.12f, 0), 0.014f, Iron, 4); s.Rod(a0 + V(-0.06f, -0.12f, 0), a0 + V(0.06f, -0.12f, 0), 0.012f, Iron, 4);
            var box = a0 + V(0, -0.38f, 0);
            s.BoxB(box, V(0.22f, 0.26f, 0.22f), Pal.DWood, 1.1f, 1.1f, Pal.Dk(Pal.DWood, 0.7f));
            foreach (float y in new[] { 0.02f, 0.24f }) s.Box(box + V(0, y, 0), V(0.235f, 0.02f, 0.235f), Iron);
            foreach (float sx in Sides) foreach (float sz in Sides) s.Box(box + V(sx * 0.11f, 0.13f, sz * 0.11f), V(0.02f, 0.27f, 0.02f), Iron);
            for (int q = 0; q < 5; q++) s.Blob(box + V((MB.Hash(q, 1, 9) - 0.5f) * 0.16f, 0.27f, (MB.Hash(q, 2, 9) - 0.5f) * 0.16f), V(0.04f, 0.03f, 0.04f), q % 2 == 0 ? Pal.Rock : Pal.RockD, 5, 3, 0.2f, q);
            s.Box(box + V(0, 0.13f, 0.122f), V(0.13f, 0.13f, 0.008f), team);
            s.Rod(b0, b0 + V(0, -0.36f, -0.06f), 0.005f, Rope, 3); s.Rod(b0, b0 + V(0.02f, -0.34f, -0.02f), 0.005f, Rope, 3);
        }
        using (k.Part(Rg.SlingAmmo, axle)) { s.Blob(b0 + V(0, -0.4f, -0.05f), V(0.058f, 0.052f, 0.058f), Pal.Rock, 6, 3, 0.18f, 4); s.Blob(b0 + V(0, -0.43f, -0.05f), V(0.05f, 0.03f, 0.05f), L.leather, 5, 3, 0, 5, null, true); }
        Shoots(k, 7, "rock", V(0, 1.95f, 0.25f), false);
        s.Rod(V(0.1f, 1.04f, 0), V(0.1f, 1.3f, 0), 0.008f, Pal.DWood, 3); Pennant(k, V(0.1f, 1.3f, 0), team, 0.26f, 0.13f, 1);
    }

    /// The dwarves' bombard: a banded bronze gun with a ram's head at the muzzle, on an iron-shod split-trail carriage.
    static void GThunderRam(Kit k, Color team, RaceLook L)
    {
        var s = k.S; var bronze = Hex("#b07a34"); var bronzeD = Hex("#7a5224");
        Crew(k, team, L, V(-0.4f, 0, 0.28f));
        using var machine = k.Group(Rg.Machine, V(0, 0, 0), 0.3f);
        foreach (float sx in Sides)
        {
            GWheel(k, V(sx * 0.25f, 0.18f, 0.02f), 0.18f, 10);
            // the cheeks of the carriage, and its trail to the ground behind
            s.Quad2(V(sx * 0.15f, 0.12f, 0.14f), V(sx * 0.15f, 0.36f, 0.06f), V(sx * 0.15f, 0.3f, -0.2f), V(sx * 0.15f, 0.12f, -0.22f), L.wood);
            Beam(s, V(sx * 0.15f, 0.14f, -0.18f), V(sx * 0.07f, 0.03f, -0.56f), 0.035f, L.wood);
            foreach (float z in new[] { 0.06f, -0.12f }) Band(s, V(sx * 0.155f, 0.22f, z), V(0.012f, 0.18f, 0.025f));
        }
        Beam(s, V(-0.09f, 0.05f, -0.48f), V(0.09f, 0.05f, -0.48f), 0.025f, Pal.Dk(L.wood, 0.8f));
        s.Rod(V(-0.28f, 0.18f, 0.02f), V(0.28f, 0.18f, 0.02f), 0.028f, Iron, 6);
        using (k.Rot(V(0, 0.34f, -0.1f), -62, 0, 0))
        using (k.Pulled(Rg.Pull, V(0, -0.13f, 0)))
        {
            Shoots(k, 7, "ball", V(0, 0.56f, 0), false, null, Mathf.Pi);
            s.Frustum(V(0, -0.24f, 0), 0.115f, 0.088f, 0.74f, 12, bronze, 0, Pal.Dark, 1, 2);
            foreach (float y in new[] { -0.2f, -0.02f, 0.14f, 0.3f, 0.42f }) s.Frustum(V(0, y, 0), 0.118f - 0.03f * (y + 0.2f), 0.118f - 0.03f * (y + 0.2f), 0.035f, 12, y > 0.4f ? team : bronzeD, 0, null, 1, 2);
            s.Blob(V(0, -0.26f, 0), V(0.11f, 0.07f, 0.11f), bronzeD, 8, 3, 0, 2); s.Blob(V(0, -0.33f, 0), V(0.035f, 0.035f, 0.035f), bronzeD, 5, 3, 0, 3);
            foreach (float sx in Sides) s.Rod(V(sx * 0.1f, -0.04f, 0), V(sx * 0.15f, -0.04f, 0), 0.026f, bronzeD, 6);
            foreach (float sx in Sides) { Curl(s, V(sx * 0.1f, 0.47f, 0.02f), sx, 0.085f, Pal.Gold); k.G.Blob(V(sx * 0.06f, 0.51f, -0.075f), V(0.018f, 0.018f, 0.012f), Hex("#ff8a2a"), 4, 2, 0, 3); }
            k.G.Disc(V(0, 0.515f, 0), 0.06f, 8, Hex("#ff9a2e"));
        }
        // shot, a powder keg, the rammer, the banner
        foreach (var (x, z, y) in new[] { (0.3f, 0.34f, 0f), (0.39f, 0.27f, 0f), (0.3f, 0.24f, 0f), (0.33f, 0.28f, 0.07f) }) s.Blob(V(x, 0.045f + y, z), V(0.045f, 0.045f, 0.045f), Iron, 6, 3, 0, 4);
        s.Frustum(V(0.42f, 0, 0.06f), 0.06f, 0.065f, 0.07f, 9, L.wood); s.Frustum(V(0.42f, 0.07f, 0.06f), 0.065f, 0.06f, 0.07f, 9, L.wood); foreach (float y in new[] { 0.02f, 0.12f }) s.Frustum(V(0.42f, y, 0.06f), 0.067f, 0.067f, 0.012f, 9, Iron, 0, null, 1, 0);
        s.Rod(V(-0.28f, 0.02f, -0.3f), V(-0.12f, 0.03f, 0.1f), 0.01f, Pal.LWood, 4); s.Blob(V(-0.12f, 0.03f, 0.1f), V(0.025f, 0.025f, 0.03f), Rope, 5, 3, 0, 6);
        s.Rod(V(0.12f, 0.24f, -0.42f), V(0.12f, 0.86f, -0.42f), 0.011f, Pal.DWood, 4); s.Flag(V(0.12f, 0.86f, -0.42f), V(0.24f, 0, 0.02f), 0.15f, team, false);
    }
}
