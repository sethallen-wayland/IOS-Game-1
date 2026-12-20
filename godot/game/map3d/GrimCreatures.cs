// The races' great creatures in the textured (grim) mood: new designs on the same rigs. Each keeps its old groups and parts
// (Beast and BeastLeg with the four legs; Upper and Leg with the arms and head; Neck, Tail, Wings), its pivots and its attack
// point, so the walk, the swing and the shot are the old ones. The creatures' own stuff is forced to a material (bark and leaves,
// stone, bone, scales, fur), their gear (steel, leather, the owner's cloth) matched by colour as the race's is.
using System;
using Godot;
using Meridian.Core;

namespace Meridian.Game.Map3D;

public static partial class Figures
{
    /// A hanging fringe of `n` tufts (fur, rags, weed) from `a` to `b`, each `len` long.
    static void Fringe(MB s, Vector3 a, Vector3 b, int n, float len, Color c, int seed, Vector3? outw = null)
    {
        var o = outw ?? Vector3.Zero;
        for (int q = 0; q < n; q++)
        {
            var p = a.Lerp(b, (q + 0.5f) / n); float l = len * (0.7f + 0.6f * MB.Hash(seed, q, 3));
            var side = (b - a).Normalized() * ((b - a).Length() / n * 0.75f);
            s.Tri2(p - side, p + side, p + V(0, -l, 0) + o * l * 0.4f, Jit(c, q, seed));
        }
    }

    /// A lofted limb from `a` to `b` through a bend, with rings of `r0`..`r1` (for creatures' legs and arms).
    static void Limb(MB s, Vector3 a, Vector3 b, float r0, float r1, Color c, int seed, float jit = 0.04f, int n = 8)
    {
        var d = b - a; var m = a + d * 0.5f;
        Loft(s, new[] { a, a.Lerp(m, 0.5f), m, m.Lerp(b, 0.5f), b }, new[] { E(r0, r0), E(r0 * 0.95f, r0 * 0.95f), E((r0 + r1) * 0.5f, (r0 + r1) * 0.5f), E(r1 * 1.05f, r1 * 1.05f), E(r1, r1) },
            new[] { c }, n, jit, seed, false);
    }

    // ---------- the Rimeborn's Warbear ----------
    static void GWarbear(Kit k, Color team, RaceLook L)
    {
        var s = k.S; var fur = Hex("#e4e6e2"); var furD = Hex("#b8bcb8"); var steel = L.metal; var steelD = L.metalD; var dark = Hex("#1e1e22");
        float y = 0.42f, len = 0.33f, gir = 0.2f;
        var mid = V(0, y, 0);
        using var beast = k.Group(Rg.Beast, mid, y);
        using (new ForceMat(GrimTex.Dyed))
        {
            GBeastBody(k, "wolf", fur, y, len, gir, 0.06f, mid);
            // the great hump over the shoulders, shaggy flanks and belly
            s.Blob(V(0, y + 0.12f, len * 0.4f), V(gir * 1.02f, gir * 0.8f, len * 0.5f), fur, 9, 4, 0.08f, 2);
            foreach (float sx in Sides) Fringe(s, V(sx * gir * 0.95f, y - 0.02f, len * 0.7f), V(sx * gir * 0.9f, y - 0.04f, -len * 0.8f), 12, 0.07f, furD, 3 + (int)sx, V(sx, 0, 0));
            Fringe(s, V(-gir * 0.5f, y - gir * 0.85f, len * 0.5f), V(gir * 0.5f, y - gir * 0.85f, len * 0.5f), 5, 0.05f, furD, 6);
        }
        // the plate barding over shoulders and back, the caparison of the owner's colour, gold-hemmed
        foreach (float sx in Sides)
        {
            Vector3 a = V(sx * (gir + 0.02f), y + 0.1f, len * 0.5f), b = V(sx * (gir + 0.02f), y + 0.1f, -len * 0.75f);
            Vector3 c = b + V(sx * 0.03f, -gir * 1.1f, 0), e = a + V(sx * 0.03f, -gir * 1.1f, 0);
            s.Quad2(a, b, c, e, team); s.Rod(e, c, 0.012f, Pal.Gold, 4);
            for (int q = 0; q < 3; q++) s.Blob(V(sx * gir * 0.78f, y + 0.18f - q * 0.04f, len * 0.55f), V(0.1f - q * 0.01f, 0.05f, 0.12f), q == 0 ? steel : steelD, 7, 3, 0, 4 + q, null, true);
        }
        for (int q = 0; q < 4; q++) s.Blob(V(0, y + gir * 0.98f + 0.02f - q * 0.008f, len * (0.45f - 0.3f * q)), V(gir * 0.95f, 0.05f, len * 0.22f), q % 2 == 0 ? steel : steelD, 8, 3, 0, 8 + q, null, true);
        for (int q = 0; q < 4; q++) s.Frustum(V(0, y + gir + 0.06f, len * (0.45f - 0.3f * q)), 0.026f, 0, 0.08f, 4, steelD);
        // the neck and head: heavy brow, small ears, the jaws parted on yellowed teeth, a steel chanfron down the face
        var chest = V(0, y + 0.08f, len * 0.8f);
        using (k.Part(Rg.Neck, chest))
        {
            var hd = V(0, y + 0.1f, len + 0.2f);
            using (new ForceMat(GrimTex.Dyed))
            {
                Loft(s, new[] { chest + V(0, -0.04f, -0.04f), chest.Lerp(hd, 0.5f), hd + V(0, 0, -0.04f) }, new[] { E(0.17f, 0.17f), E(0.14f, 0.14f), E(0.11f, 0.11f) }, new[] { fur }, 10, 0.08f, 91, false);
                s.Blob(hd, V(0.12f, 0.11f, 0.12f), fur, 8, 4, 0.05f, 6);
                s.Rod(hd + V(0, -0.02f, 0.06f), hd + V(0, -0.04f, 0.22f), 0.075f, 0.05f, furD, 7);
                s.Rod(hd + V(0, -0.09f, 0.06f), hd + V(0, -0.11f, 0.19f), 0.045f, 0.032f, furD, 6);
                foreach (float sx in Sides) s.Blob(hd + V(sx * 0.085f, 0.095f, -0.04f), V(0.035f, 0.035f, 0.02f), fur, 5, 3, 0, 8);
                Fringe(s, hd + V(-0.12f, -0.04f, -0.04f), hd + V(0.12f, -0.04f, -0.04f), 6, 0.07f, furD, 9);
            }
            s.Blob(hd + V(0, -0.035f, 0.23f), V(0.032f, 0.026f, 0.02f), dark, 5, 2, 0, 7);
            s.Rod(hd + V(0, -0.075f, 0.08f), hd + V(0, -0.08f, 0.2f), 0.035f, 0.03f, Hex("#5a2a2a"), 5);
            foreach (float sx in Sides)
            {
                s.Rod(hd + V(sx * 0.03f, -0.06f, 0.19f), hd + V(sx * 0.03f, -0.1f, 0.2f), 0.009f, 0, Hex("#d8ccaa"), 3);
                s.Rod(hd + V(sx * 0.03f, -0.115f, 0.17f), hd + V(sx * 0.03f, -0.08f, 0.18f), 0.008f, 0, Hex("#d8ccaa"), 3);
                s.Blob(hd + V(sx * 0.05f, 0.035f, 0.1f), V(0.013f, 0.012f, 0.01f), dark, 4, 2, 0, 9);
                s.Box(hd + V(sx * 0.1f, 0.0f, 0.0f), V(0.02f, 0.08f, 0.1f), steel);
            }
            s.Blob(hd + V(0, 0.04f, -0.01f), V(0.12f, 0.09f, 0.12f), steel, 8, 3, 0, 10, null, true);
            s.Box(hd + V(0, 0.04f, 0.14f), V(0.06f, 0.03f, 0.18f), steel, 0.7f, 1);
            s.Rod(hd + V(0, 0.12f, 0), hd + V(0, 0.22f, -0.04f), 0.025f, 0, steelD, 4);
            s.Rod(hd + V(0, 0.12f, -0.04f), hd + V(0, 0.2f, -0.16f), 0.03f, 0.018f, team, 4);
        }
        using (k.Part(Rg.Tail, V(0, y + 0.02f, -len * 0.98f))) using (new ForceMat(GrimTex.Dyed)) s.Blob(V(0, y + 0.04f, -len - 0.06f), V(0.045f, 0.045f, 0.04f), fur, 5, 3, 0.1f, 11);
        s.Rod(V(-0.1f, y + 0.16f, -len * 0.55f), V(-0.1f, y + 0.74f, -len * 0.6f), 0.012f, Pal.DWood, 4);
        s.Flag(V(-0.1f, y + 0.74f, -len * 0.6f), V(-0.24f, 0, -0.02f), 0.16f, team, true);
    }

    // ---------- the elves' Treant ----------
    static void GTreant(Kit k, Color team, RaceLook L)
    {
        var s = k.S; var bark = Hex("#5a4430"); var barkD = Hex("#3a2a1c"); var leaf = Hex("#3f6e2e"); var leafL = Hex("#5e8a3a"); var moss = Hex("#5a7a32");
        float lh = 0.3f; var hip = V(0, lh, 0);
        using var upper = k.Group(Rg.Upper, hip, lh);
        using (new ForceMat(GrimTex.Bark))
        {
            foreach (float sx in Sides)
            {
                using var lg = k.Group(Rg.Leg, hip, lh); using var lp = k.Part(sx < 0 ? Rg.LegL : Rg.LegR, V(sx * 0.08f, lh, 0));
                // each leg a twist of three roots, splaying into clawing rootlets at the ground
                for (int q = 0; q < 3; q++)
                {
                    float a = q * Mathf.Tau / 3 + sx;
                    var t = V(sx * 0.08f + Mathf.Cos(a) * 0.035f, lh + 0.06f, Mathf.Sin(a) * 0.035f); var m = V(sx * 0.11f + Mathf.Cos(a + 1) * 0.03f, lh * 0.5f, 0.02f + Mathf.Sin(a + 1) * 0.03f);
                    var b = V(sx * 0.13f + Mathf.Cos(a + 2) * 0.03f, 0.05f, 0.02f + Mathf.Sin(a + 2) * 0.03f);
                    s.Rod(t, m, 0.042f, 0.036f, q == 1 ? barkD : bark, 6); s.Rod(m, b, 0.036f, 0.03f, q == 1 ? barkD : bark, 6);
                }
                for (int q = 0; q < 5; q++) { float a = (q - 2) * 0.62f; var f = V(sx * 0.13f, 0.06f, 0.02f); var m = f + V(Mathf.Sin(a) * 0.08f, 0.02f, Mathf.Cos(a) * 0.08f); s.Rod(f, m, 0.03f, 0.02f, barkD, 4); s.Rod(m, m + V(Mathf.Sin(a) * 0.07f, -0.06f, Mathf.Cos(a) * 0.06f), 0.02f, 0.004f, barkD, 4); }
            }
            // the trunk: lofted, knotted, leaning a little, its bark in ridges
            Loft(s, new[] { V(0, lh - 0.08f, 0), V(0.01f, lh + 0.1f, 0), V(0.0f, lh + 0.28f, 0.01f), V(-0.01f, lh + 0.44f, 0.02f), V(0, lh + 0.56f, 0.02f) },
                new[] { E(0.18f, 0.16f), E(0.15f, 0.13f), E(0.14f, 0.12f), E(0.16f, 0.13f), E(0.12f, 0.1f) }, new[] { bark }, 11, 0.1f, 101, true);
            for (int q = 0; q < 9; q++) { float a = q * Mathf.Tau / 9 + 0.2f, r = 0.145f; s.Rod(V(Mathf.Cos(a) * r, lh - 0.04f, Mathf.Sin(a) * r * 0.85f), V(Mathf.Cos(a + 0.25f) * r, lh + 0.5f, Mathf.Sin(a + 0.25f) * r * 0.85f), 0.014f, 0.01f, barkD, 4); }
            s.Blob(V(-0.1f, lh + 0.2f, 0.09f), V(0.04f, 0.04f, 0.03f), barkD, 5, 3, 0.2f, 3);
        }
        using (new ForceMat(GrimTex.Leaves))
        {
            s.Blob(V(0.1f, lh + 0.1f, 0.1f), V(0.07f, 0.05f, 0.05f), moss, 5, 3, 0.25f, 4);
            s.Blob(V(-0.13f, lh + 0.38f, -0.06f), V(0.05f, 0.08f, 0.05f), moss, 5, 3, 0.25f, 5);
            Fringe(s, V(-0.14f, lh + 0.36f, 0.06f), V(-0.06f, lh + 0.4f, 0.13f), 4, 0.1f, moss, 6);
        }
        // the owner's colour: a cloth wound about the trunk, its end hanging
        s.Frustum(V(0, lh + 0.06f, 0), 0.165f, 0.16f, 0.05f, 11, team, 0, null, 1.1f, 0);
        s.Quad2(V(0.12f, lh + 0.1f, 0.09f), V(0.16f, lh + 0.08f, 0.07f), V(0.2f, lh - 0.1f, 0.1f), V(0.15f, lh - 0.1f, 0.13f), team);
        using (k.Part(Rg.Head, V(0, lh + 0.5f, 0.1f)))
        {
            // the face in the bark: a heavy brow, deep eyes with a glow in them, a mouth split in the wood
            using (new ForceMat(GrimTex.Bark))
            {
                s.Box(V(0, lh + 0.45f, 0.14f), V(0.2f, 0.04f, 0.06f), barkD, 0.9f, 0.7f);
                s.Rod(V(0, lh + 0.43f, 0.14f), V(0, lh + 0.33f, 0.17f), 0.03f, 0.04f, bark, 5);
                foreach (var (x, z) in new[] { (-0.09f, 0.03f), (0.1f, -0.03f), (0.02f, -0.1f), (-0.03f, 0.08f) })
                {
                    var b0 = V(x * 0.5f, lh + 0.52f, z * 0.5f); var b1 = V(x * 1.9f, lh + 0.8f, z * 1.9f);
                    s.Rod(b0, b1, 0.045f, 0.022f, bark, 5); s.Rod(b1, b1 + V(x * 0.8f, 0.1f, z * 0.8f), 0.022f, 0.006f, bark, 4);
                }
            }
            foreach (float sx in Sides) { s.Blob(V(sx * 0.05f, lh + 0.4f, 0.135f), V(0.03f, 0.024f, 0.02f), Grime, 4, 2, 0, 4); k.G.Blob(V(sx * 0.05f, lh + 0.4f, 0.145f), V(0.014f, 0.012f, 0.008f), Hex("#e8d84a"), 4, 2, 0, 4); }
            s.Box(V(0, lh + 0.28f, 0.15f), V(0.09f, 0.025f, 0.02f), Grime);
            // the crown: many clusters of leaves on the boughs, darker within
            using (new ForceMat(GrimTex.Leaves))
                for (int q = 0; q < 14; q++)
                {
                    float a = q * 2.4f, r = q < 6 ? 0.1f : 0.2f, yy = q < 6 ? 0.98f : 0.86f + 0.06f * MB.Hash(q, 1, 1);
                    var c = V(Mathf.Cos(a) * r, yy + lh - 0.3f, Mathf.Sin(a) * r - 0.02f);
                    s.Blob(c, V(0.11f, 0.08f, 0.11f) * (0.8f + 0.4f * MB.Hash(q, 2, 2)), q % 3 == 0 ? leafL : q % 3 == 1 ? leaf : Pal.Dk(leaf, 0.8f), 6, 3, 0.25f, 20 + q);
                }
        }
        foreach (float sx in Sides)
        {
            var sh = V(sx * 0.13f, lh + 0.42f, 0); var el = V(sx * 0.3f, lh + 0.26f, 0.06f); var hd = V(sx * 0.33f, lh + 0.04f, 0.14f);
            using var arm = k.Part(sx > 0 ? Rg.ArmR : Rg.ArmL, sh);
            using (new ForceMat(GrimTex.Bark))
            {
                Limb(s, sh, el, 0.06f, 0.048f, bark, 102 + (int)sx, 0.1f, 7); Limb(s, el, hd, 0.048f, 0.034f, bark, 104 + (int)sx, 0.1f, 7);
                s.Blob(el, V(0.05f, 0.05f, 0.05f), barkD, 5, 3, 0.2f, 7);
                for (int q = 0; q < 4; q++) { var f = hd + V(sx * (0.01f + 0.025f * q), -0.06f + 0.015f * q, 0.03f * (q - 1.5f)); s.Rod(hd, f, 0.02f, 0.014f, barkD, 4); s.Rod(f, f + V(sx * 0.02f, -0.07f, 0.03f), 0.014f, 0, barkD, 3); }
                s.Rod(el, el + V(sx * 0.08f, 0.14f, -0.02f), 0.02f, 0.008f, bark, 4);
            }
            using (new ForceMat(GrimTex.Leaves)) s.Blob(el + V(sx * 0.09f, 0.17f, -0.02f), V(0.07f, 0.055f, 0.07f), leafL, 6, 3, 0.25f, 30 + (int)sx);
        }
    }

    // ---------- the dwarves' Rune Golem ----------
    static void GRuneGolem(Kit k, Color team, RaceLook L)
    {
        var s = k.S; var stone = Hex("#a49f95"); var stoneD = Hex("#7c776e"); var bronze = Hex("#a07a3a"); var rune = Hex("#6fe6ff");
        float lh = 0.26f; var hip = V(0, lh, 0);
        using var upper = k.Group(Rg.Upper, hip, lh);
        // hewn stone: lofted blocks with chipped faces (few corners, rough rings)
        void Hewn(Vector3 a, Vector3 b, float w0, float d0, float w1, float d1, Color c, int seed) =>
            Loft(s, new[] { a, a.Lerp(b, 0.5f), b }, new[] { E(w0, d0), E((w0 + w1) * 0.55f, (d0 + d1) * 0.55f), E(w1, d1) }, new[] { c }, 6, 0.09f, seed, true, true, 0.4f);
        foreach (float sx in Sides)
        {
            using var lg = k.Group(Rg.Leg, hip, lh); using var lp = k.Part(sx < 0 ? Rg.LegL : Rg.LegR, V(sx * 0.1f, lh, 0));
            using (new ForceMat(GrimTex.Rock))
            {
                Hewn(V(sx * 0.1f, 0.0f, 0.02f), V(sx * 0.1f, 0.07f, 0.02f), 0.11f, 0.14f, 0.1f, 0.12f, stoneD, 111 + (int)sx);
                Hewn(V(sx * 0.1f, 0.07f, 0), V(sx * 0.1f, lh, 0), 0.075f, 0.08f, 0.09f, 0.09f, stone, 113 + (int)sx);
            }
            using (new ForceMat(GrimTex.Iron)) s.Frustum(V(sx * 0.1f, lh * 0.55f, 0), 0.095f, 0.095f, 0.03f, 8, bronze, 0, null, 1, 0);
            k.G.Rod(V(sx * 0.1f, 0.1f, 0.085f), V(sx * 0.1f, lh * 0.5f, 0.088f), 0.008f, rune, 3);
        }
        using (new ForceMat(GrimTex.Rock))
        {
            Hewn(V(0, lh - 0.04f, 0), V(0, lh + 0.06f, 0), 0.17f, 0.12f, 0.18f, 0.13f, stoneD, 115);
            // the trunk: a great block wider at the shoulders, a slab over each, the breast carved
            Hewn(V(0, lh + 0.05f, 0), V(0, lh + 0.4f, 0), 0.17f, 0.13f, 0.24f, 0.15f, stone, 116);
            foreach (float sx in Sides) Hewn(V(sx * 0.22f, lh + 0.3f, 0), V(sx * 0.25f, lh + 0.46f, 0), 0.1f, 0.12f, 0.08f, 0.1f, stoneD, 117 + (int)sx);
            // cracks and moss in the joints
        }
        using (new ForceMat(GrimTex.Iron))
        {
            s.Frustum(V(0, lh + 0.03f, 0), 0.185f, 0.185f, 0.035f, 8, bronze, 0.4f, null, 1, 0);
            s.Frustum(V(0, lh + 0.33f, 0), 0.23f, 0.23f, 0.03f, 8, bronze, 0.4f, null, 1, 0);
            for (int q = 0; q < 6; q++) { float a = q * Mathf.Tau / 6; s.Blob(V(Mathf.Cos(a) * 0.23f, lh + 0.345f, Mathf.Sin(a) * 0.15f), V(0.014f, 0.014f, 0.014f), Pal.Dk(bronze, 0.7f), 4, 2, 0, q); }
        }
        s.Box(V(0, lh - 0.06f, 0.13f), V(0.14f, 0.16f, 0.02f), team, 0.8f, 1);
        var ch = V(0, lh + 0.24f, 0.145f);
        k.G.Rod(ch + V(0, -0.11f, 0), ch + V(0, 0.11f, 0), 0.009f, rune, 3);
        foreach (float sx in Sides) { k.G.Rod(ch + V(0, 0.07f, 0), ch + V(sx * 0.08f, 0.0f, 0), 0.008f, rune, 3); k.G.Rod(ch + V(0, -0.05f, 0), ch + V(sx * 0.08f, -0.11f, 0), 0.008f, rune, 3); }
        k.G.Blob(ch + V(0, 0.02f, -0.01f), V(0.03f, 0.03f, 0.012f), rune, 5, 2, 0, 3);
        using (new ForceMat(GrimTex.Turf)) { s.Blob(V(-0.14f, lh + 0.4f, 0.06f), V(0.05f, 0.025f, 0.04f), Hex("#4a6a2a"), 5, 2, 0.3f, 3); s.Blob(V(0.08f, lh + 0.06f, 0.12f), V(0.04f, 0.02f, 0.02f), Hex("#4a6a2a"), 5, 2, 0.3f, 4); }
        using (k.Part(Rg.Head, V(0, lh + 0.39f, 0.04f)))
        {
            using (new ForceMat(GrimTex.Rock))
            {
                Hewn(V(0, lh + 0.36f, 0.05f), V(0, lh + 0.5f, 0.05f), 0.08f, 0.08f, 0.075f, 0.07f, stone, 119);
                s.Box(V(0, lh + 0.455f, 0.12f), V(0.15f, 0.035f, 0.04f), stoneD, 0.9f, 0.8f);
                // the beard of stone, layered slabs
                for (int q = 0; q < 3; q++) s.Frustum(V(0, lh + 0.36f - q * 0.06f, 0.12f + q * 0.008f), 0.07f - q * 0.015f, 0.06f - q * 0.015f, 0.06f, 5, q % 2 == 0 ? stoneD : stone, Mathf.Pi / 5);
            }
            using (new ForceMat(GrimTex.Iron)) s.Frustum(V(0, lh + 0.47f, 0.05f), 0.088f, 0.085f, 0.03f, 8, bronze, 0.4f, null, 1, 0);
            k.G.Box(V(0, lh + 0.42f, 0.13f), V(0.1f, 0.018f, 0.01f), rune);
        }
        foreach (float sx in Sides)
        {
            var sh = V(sx * 0.23f, lh + 0.33f, 0); var hd = V(sx * 0.29f, lh + 0.0f, 0.06f);
            using var arm = k.Part(sx > 0 ? Rg.ArmR : Rg.ArmL, sh);
            using (new ForceMat(GrimTex.Rock))
            {
                Hewn(sh, sh + V(sx * 0.03f, -0.15f, 0.02f), 0.065f, 0.065f, 0.06f, 0.06f, stoneD, 121 + (int)sx);
                Hewn(hd + V(0, 0.0f, 0), hd + V(0, 0.2f, 0), 0.075f, 0.075f, 0.07f, 0.07f, stone, 123 + (int)sx);
                s.Blob(hd + V(0, -0.04f, 0.01f), V(0.09f, 0.075f, 0.09f), stoneD, 6, 3, 0.18f, 125 + (int)sx);
            }
            using (new ForceMat(GrimTex.Iron)) s.Frustum(V(hd.X, hd.Y + 0.15f, hd.Z), 0.08f, 0.08f, 0.03f, 8, bronze, 0.4f, null, 1, 0);
            k.G.Rod(hd + V(sx * 0.072f, 0.02f, 0), hd + V(sx * 0.072f, 0.14f, 0), 0.008f, rune, 3);
        }
    }

    // ---------- the orcs' War Troll ----------
    static void GWarTroll(Kit k, Color team, RaceLook L)
    {
        var s = k.S; var skin = Hex("#6a7e6a"); var skinD = Hex("#4e604e"); var belly = Hex("#8a9a80"); var hair = Hex("#242826");
        float lh = 0.28f; var hip = V(0, lh, 0);
        using var upper = k.Group(Rg.Upper, hip, lh);
        foreach (float sx in Sides)
        {
            using var lg = k.Group(Rg.Leg, hip, lh); using var lp = k.Part(sx < 0 ? Rg.LegL : Rg.LegR, V(sx * 0.11f, lh, 0));
            var kn = V(sx * 0.16f, lh * 0.5f, 0.06f); var an = V(sx * 0.15f, 0.05f, 0.0f);
            using (new ForceMat(GrimTex.Flesh))
            {
                Limb(s, V(sx * 0.1f, lh + 0.03f, 0), kn, 0.09f, 0.068f, skin, 131 + (int)sx, 0.05f); s.Blob(kn, V(0.07f, 0.07f, 0.07f), skin, 6, 3, 0.05f, 2);
                Limb(s, kn, an, 0.066f, 0.055f, skin, 133 + (int)sx, 0.05f);
                // a broad bare foot, its toes clawed
                s.Blob(V(sx * 0.15f, 0.03f, 0.05f), V(0.065f, 0.035f, 0.1f), skinD, 6, 3, 0.05f, 3);
                for (int q = -1; q <= 1; q++) s.Rod(V(sx * 0.15f + q * 0.03f, 0.03f, 0.13f), V(sx * 0.15f + q * 0.035f, 0.01f, 0.17f), 0.018f, 0.01f, skinD, 4);
            }
            for (int q = -1; q <= 1; q++) s.Rod(V(sx * 0.15f + q * 0.035f, 0.01f, 0.17f), V(sx * 0.15f + q * 0.036f, 0.0f, 0.19f), 0.009f, 0, Hex("#c8bc98"), 3);
        }
        // a loincloth in the owner's colour on a hide belt hung with bones
        s.Frustum(V(0, lh - 0.02f, 0), 0.17f, 0.17f, 0.05f, 10, L.leather, 0, null, 1, 0);
        s.Quad2(V(-0.09f, lh, 0.15f), V(0.09f, lh, 0.15f), V(0.08f, lh - 0.22f, 0.17f), V(-0.08f, lh - 0.22f, 0.17f), team);
        Fringe(s, V(-0.08f, lh - 0.22f, 0.17f), V(0.08f, lh - 0.22f, 0.17f), 5, 0.04f, team, 7);
        foreach (float sx in Sides) s.Blob(V(sx * 0.15f, lh - 0.05f, 0.08f), V(0.018f, 0.03f, 0.018f), Hex("#d8ccaa"), 4, 2, 0, 8);
        using (new ForceMat(GrimTex.Flesh))
        {
            // the hunched body: a sagging belly, a barrel chest, the hump of the shoulders thrust forward
            Loft(s, new[] { V(0, lh - 0.02f, 0.0f), V(0, lh + 0.1f, 0.04f), V(0, lh + 0.22f, 0.05f), V(0, lh + 0.34f, 0.04f), V(0, lh + 0.44f, 0.02f), V(0, lh + 0.5f, 0.06f) },
                new[] { E(0.17f, 0.15f), E(0.2f, 0.18f), E(0.21f, 0.17f), E(0.24f, 0.17f), E(0.2f, 0.15f), E(0.08f, 0.08f) }, new[] { skin }, 12, 0.04f, 135);
            s.Blob(V(0, lh + 0.12f, 0.12f), V(0.15f, 0.13f, 0.08f), belly, 8, 3, 0.04f, 2);
            s.Blob(V(0, lh + 0.42f, -0.06f), V(0.17f, 0.11f, 0.12f), skinD, 7, 3, 0.08f, 4);
            // warts and scars over the hide
            for (int q = 0; q < 10; q++) { float a = q * 2.1f; s.Blob(V(Mathf.Cos(a) * 0.2f, lh + 0.1f + 0.035f * q, Mathf.Sin(a) * 0.16f + 0.03f), V(0.014f, 0.014f, 0.014f), skinD, 4, 2, 0, q); }
        }
        for (int q = 0; q < 6; q++) s.Rod(V(0, lh + 0.5f - q * 0.05f, -0.12f - q * 0.02f), V(0.01f * (q % 2), lh + 0.54f - q * 0.06f, -0.22f - q * 0.02f), 0.028f, 0, hair, 3);
        // a necklace of teeth and skulls
        for (int q = 0; q < 7; q++) { float a = Mathf.Pi * (0.15f + 0.7f * q / 6f); s.Blob(V(Mathf.Cos(a) * 0.16f, lh + 0.42f - Mathf.Sin(a) * 0.02f, Mathf.Sin(a) * 0.13f + 0.04f), V(0.016f, 0.022f, 0.014f), Hex("#d8ccaa"), 4, 2, 0, q); }
        var hc = V(0, lh + 0.42f, 0.22f);
        using (k.Part(Rg.Head, V(0, lh + 0.38f, 0.12f)))
        {
            using (new ForceMat(GrimTex.Flesh))
            {
                s.Blob(hc, V(0.09f, 0.085f, 0.09f), skin, 8, 4, 0.04f, 5);
                s.Box(hc + V(0, 0.045f, 0.07f), V(0.16f, 0.035f, 0.05f), skinD, 0.85f, 0.7f);
                s.Rod(hc + V(0, 0.01f, 0.07f), hc + V(0, -0.07f, 0.18f), 0.034f, 0.026f, skinD, 6);
                s.Blob(hc + V(0, -0.07f, 0.18f), V(0.03f, 0.025f, 0.025f), skinD, 5, 3, 0, 6);
                // the heavy underbite jaw
                s.Blob(hc + V(0, -0.07f, 0.06f), V(0.085f, 0.045f, 0.075f), skinD, 7, 3, 0.04f, 7);
                foreach (float sx in Sides)
                {
                    s.Rod(hc + V(sx * 0.08f, 0.02f, 0), hc + V(sx * 0.17f, 0.08f, -0.07f), 0.03f, 0.004f, skin, 4);
                    s.Blob(hc + V(sx * 0.06f, -0.01f, 0.07f), V(0.025f, 0.02f, 0.02f), skin, 4, 2, 0, 8);
                }
            }
            foreach (float sx in Sides)
            {
                s.Rod(hc + V(sx * 0.05f, -0.08f, 0.1f), hc + V(sx * 0.065f, -0.01f, 0.13f), 0.016f, 0, Hex("#d8ccaa"), 4);
                s.Blob(hc + V(sx * 0.04f, 0.02f, 0.088f), V(0.016f, 0.012f, 0.01f), Grime, 4, 2, 0, 6);
                k.G.Blob(hc + V(sx * 0.04f, 0.02f, 0.094f), V(0.008f, 0.007f, 0.005f), Hex("#e8c03a"), 4, 2, 0, 6);
            }
            s.Blob(hc + V(0, 0.07f, -0.04f), V(0.065f, 0.04f, 0.075f), hair, 5, 3, 0.25f, 7);
        }
        foreach (float sx in Sides)
        {
            var sh = V(sx * 0.22f, lh + 0.38f, 0.04f); var el = V(sx * 0.31f, lh + 0.16f, 0.1f); var hd = V(sx * 0.3f, lh - 0.06f, 0.17f);
            using var arm = k.Part(sx > 0 ? Rg.ArmR : Rg.ArmL, sh);
            using (new ForceMat(GrimTex.Flesh))
            {
                s.Blob(sh, V(0.09f, 0.08f, 0.09f), skin, 7, 3, 0.05f, 2);
                Limb(s, sh, el, 0.08f, 0.064f, skin, 141 + (int)sx, 0.05f); s.Blob(el, V(0.062f, 0.062f, 0.062f), skin, 6, 3, 0.05f, 3);
                Limb(s, el, hd, 0.066f, 0.056f, skin, 143 + (int)sx, 0.05f);
                s.Blob(hd, V(0.075f, 0.07f, 0.075f), skinD, 7, 3, 0.06f, 8);
                for (int q = 0; q < 3; q++) s.Rod(hd + V(sx * 0.02f * (q - 1), -0.04f, 0.04f), hd + V(sx * 0.025f * (q - 1), -0.08f, 0.07f), 0.018f, 0.01f, skinD, 4);
            }
            if (sx < 0) s.Rod(sh.Lerp(el, 0.45f), sh.Lerp(el, 0.7f), 0.086f, 0.074f, team, 7);
            else
            {
                s.Rod(sh.Lerp(el, 0.45f), sh.Lerp(el, 0.6f), 0.086f, 0.078f, L.leather, 7);
                // the club: a young tree, its root-end studded with iron and bound in iron hoops
                using (k.Rot(hd, 18, 0, -28))
                {
                    using (new ForceMat(GrimTex.Bark))
                    {
                        Limb(s, V(0, -0.1f, 0), V(0, 0.3f, 0), 0.032f, 0.05f, L.wood, 145, 0.06f, 7);
                        Loft(s, new[] { V(0, 0.28f, 0), V(0, 0.42f, 0), V(0, 0.58f, 0), V(0, 0.66f, 0) }, new[] { E(0.06f, 0.06f), E(0.09f, 0.085f), E(0.1f, 0.095f), E(0.07f, 0.07f) }, new[] { Pal.Dk(L.wood, 0.85f) }, 8, 0.12f, 146);
                    }
                    using (new ForceMat(GrimTex.Iron))
                    {
                        foreach (float yy in new[] { 0.34f, 0.6f }) s.Frustum(V(0, yy, 0), 0.092f, 0.092f, 0.025f, 8, Hex("#4a4a50"), 0, null, 1, 0);
                        for (int q = 0; q < 9; q++) { float a = q * 2.3f, yy = 0.4f + 0.025f * q; s.Rod(V(Mathf.Cos(a) * 0.08f, yy, Mathf.Sin(a) * 0.08f), V(Mathf.Cos(a) * 0.16f, yy + 0.02f, Mathf.Sin(a) * 0.16f), 0.02f, 0, Hex("#5a5a60"), 4); }
                    }
                }
            }
        }
    }

    // ---------- the dark elves' Cave Spider (the mount; returns its back's height) ----------
    static float GCaveSpider(Kit k, Color team)
    {
        var s = k.S; var body = Hex("#262030"); var bodyL = Hex("#3a3248"); var mark = Hex("#7a2ab0"); var leg = Hex("#201a28"); var hair = Hex("#4a4050");
        float y = 0.3f;
        var mid = V(0, y, 0);
        using var beast = k.Group(Rg.Beast, mid, y);
        using (new ForceMat(GrimTex.Scales))
        {
            // the abdomen: a lofted bulb, banded, bristling
            using (k.Rot(V(0, y + 0.07f, -0.24f), 90, 0, 0))
            {
                Vector3 At(float z, float dy) => V(0, z, -dy);
                Loft(s, new[] { At(-0.27f, 0.02f), At(-0.2f, 0), At(-0.06f, -0.02f), At(0.08f, -0.01f), At(0.18f, 0.03f), At(0.24f, 0.06f) },
                    new[] { E(0.05f, 0.05f), E(0.16f, 0.14f), E(0.21f, 0.18f), E(0.2f, 0.17f), E(0.14f, 0.12f), E(0.07f, 0.06f) }, new[] { body, bodyL, body, bodyL, body }, 12, 0.03f, 151, true, true, Mathf.Pi / 2);
            }
            for (int q = 0; q < 18; q++) { float a = q * 2.4f, zz = -0.42f + 0.025f * q; var p = V(Mathf.Cos(a) * 0.15f, y + 0.07f + Mathf.Abs(Mathf.Sin(a)) * 0.14f, zz + 0.1f); s.Rod(p, p + V(Mathf.Cos(a) * 0.03f, 0.03f, -0.01f), 0.005f, 0, hair, 3); }
            // the head-and-chest, the fangs, the cluster of eyes
            Loft(s, new[] { V(0, y - 0.06f, 0.08f), V(0, y + 0.01f, 0.08f), V(0, y + 0.08f, 0.07f), V(0, y + 0.11f, 0.06f) },
                new[] { E(0.12f, 0.14f), E(0.14f, 0.16f), E(0.12f, 0.13f), E(0.07f, 0.08f) }, new[] { body }, 10, 0.03f, 152, true, true);
            s.Blob(V(0, y + 0.01f, 0.22f), V(0.08f, 0.07f, 0.065f), body, 7, 3, 0.03f, 3);
            foreach (float sx in Sides)
            {
                s.Rod(V(sx * 0.035f, y - 0.03f, 0.26f), V(sx * 0.04f, y - 0.09f, 0.3f), 0.024f, 0.018f, bodyL, 5);
                // the pedipalps, feeling forward
                s.Rod(V(sx * 0.06f, y - 0.02f, 0.25f), V(sx * 0.1f, y - 0.06f, 0.36f), 0.014f, 0.01f, leg, 4);
            }
        }
        foreach (float sx in Sides)
        {
            s.Rod(V(sx * 0.04f, y - 0.09f, 0.3f), V(sx * 0.025f, y - 0.15f, 0.29f), 0.014f, 0, Hex("#c8bca0"), 4);
            for (int q = 0; q < 4; q++) k.G.Blob(V(sx * (0.018f + 0.022f * (q % 2)), y + 0.035f + 0.016f * (q / 2), 0.275f - 0.012f * (q % 2)), V(0.012f, 0.012f, 0.008f), Hex("#ff3a5a"), 4, 2, 0, 4 + q);
        }
        // the markings: an hourglass in the owner's colour, the race's violet about it
        for (int q = 0; q < 3; q++) s.Box(V(0, y + 0.255f - q * 0.02f, -0.14f - q * 0.09f), V(0.1f - q * 0.02f, 0.012f, 0.05f), q == 1 ? team : mark, 0.6f, 1);
        // eight legs of three joints each, knees high, bristled
        foreach (float sx in Sides) for (int i = 0; i < 4; i++)
        {
            float z0 = 0.15f - i * 0.07f, spread = (i - 1.5f);
            var root = V(sx * 0.11f, y, z0); var knee = V(sx * 0.3f, y + 0.25f - Mathf.Abs(spread) * 0.03f, z0 + spread * -0.1f);
            var shin = V(sx * 0.42f, y + 0.1f, z0 + spread * -0.17f); var foot = V(sx * 0.48f, 0.01f, z0 + spread * -0.21f);
            using var lg = k.Group(Rg.BeastLeg, mid, y);
            using var lp = k.Part(i < 2 ? (sx < 0 ? Rg.LegFL : Rg.LegFR) : (sx < 0 ? Rg.LegHL : Rg.LegHR), root);
            using (new ForceMat(GrimTex.Scales))
            {
                s.Rod(root, knee, 0.032f, 0.026f, leg, 6); s.Blob(knee, V(0.03f, 0.03f, 0.03f), bodyL, 5, 3, 0, 9);
                s.Rod(knee, shin, 0.025f, 0.02f, leg, 6); s.Blob(shin, V(0.02f, 0.02f, 0.02f), bodyL, 4, 2, 0, 10);
                s.Rod(shin, foot, 0.019f, 0.006f, leg, 5);
            }
            for (int q = 0; q < 3; q++) { var p = root.Lerp(knee, 0.3f + 0.25f * q); s.Rod(p, p + V(sx * 0.012f, 0.03f, 0.01f), 0.004f, 0, hair, 3); }
        }
        // a saddle on its chest, a web-line trailing
        s.Box(V(0, y + 0.12f, 0.07f), V(0.2f, 0.03f, 0.18f), team);
        s.Box(V(0, y + 0.145f, 0.07f), V(0.12f, 0.03f, 0.12f), Pal.Leather, 0.9f, 0.9f);
        s.Rod(V(0, y + 0.0f, -0.5f), V(0.06f, 0.02f, -0.6f), 0.003f, Hex("#d8d8dc"), 3);
        return y + 0.14f;
    }

    // ---------- the halflings' war badger ----------
    static float GBadger(Kit k, Color team)
    {
        var s = k.S; var col = Hex("#6a686c"); var dark = Hex("#222226"); var white = Hex("#e2e0d8");
        float y = 0.27f, len = 0.29f, gir = 0.17f;
        var mid = V(0, y, 0);
        using var beast = k.Group(Rg.Beast, mid, y);
        using (new ForceMat(GrimTex.Dyed))
        {
            GBeastBody(k, "wolf", col, y, len, gir, 0.045f, mid);
            s.Blob(V(0, y - 0.06f, 0.02f), V(gir * 0.85f, gir * 0.55f, len * 0.9f), dark, 8, 3, 0.06f, 2);
            foreach (float sx in Sides) Fringe(s, V(sx * gir * 0.95f, y, len * 0.6f), V(sx * gir * 0.95f, y, -len * 0.8f), 10, 0.05f, Pal.Lt(col, 0.1f), 4 + (int)sx, V(sx, 0, 0));
        }
        var chest = V(0, y + 0.02f, len * 0.75f);
        using (k.Part(Rg.Neck, chest))
        {
            var hd = V(0, y + 0.02f, len + 0.1f);
            using (new ForceMat(GrimTex.Dyed))
            {
                Loft(s, new[] { chest + V(0, 0, -0.04f), chest.Lerp(hd, 0.5f), hd }, new[] { E(0.12f, 0.12f), E(0.1f, 0.1f), E(0.085f, 0.085f) }, new[] { col }, 10, 0.06f, 161, false);
                // the long wedge of a face, white with two black stripes over the eyes
                Loft(s, new[] { hd, hd + V(0, -0.02f, 0.07f), hd + V(0, -0.045f, 0.15f), hd + V(0, -0.055f, 0.18f) }, new[] { E(0.085f, 0.08f), E(0.07f, 0.065f), E(0.04f, 0.04f), E(0.02f, 0.02f) }, new[] { white }, 9, 0, 162, true, false, Mathf.Pi / 2);
                foreach (float sx in Sides)
                {
                    s.Rod(hd + V(sx * 0.045f, 0.04f, -0.05f), hd + V(sx * 0.028f, -0.02f, 0.14f), 0.028f, 0.012f, dark, 5);
                    s.Blob(hd + V(sx * 0.07f, 0.055f, -0.05f), V(0.025f, 0.022f, 0.014f), white, 4, 2, 0, 3);
                }
            }
            foreach (float sx in Sides) s.Blob(hd + V(sx * 0.035f, 0.022f, 0.06f), V(0.011f, 0.011f, 0.009f), Grime, 4, 2, 0, 4);
            s.Blob(hd + V(0, -0.055f, 0.185f), V(0.02f, 0.016f, 0.014f), Grime, 4, 2, 0, 5);
            // a leather muzzle-strap and the reins
            s.Frustum(hd + V(0, -0.07f, 0.08f), 0.06f, 0.055f, 0.014f, 8, Pal.Dk(Pal.Leather, 0.7f), 0, null, 1, 0);
        }
        using (k.Part(Rg.Tail, V(0, y + 0.02f, -len))) using (new ForceMat(GrimTex.Dyed)) s.Rod(V(0, y + 0.02f, -len), V(0, y - 0.02f, -len - 0.1f), 0.045f, 0.015f, col, 5);
        // a quilted saddle cloth, the owner's colour, with a harness of straps and a buckle
        s.Box(V(0, y + gir * 0.9f, 0), V(gir * 1.9f, 0.03f, len * 0.8f), team, 1, 1);
        foreach (float sx in Sides) { s.Quad2(V(sx * gir * 0.95f, y + gir * 0.9f, len * 0.4f), V(sx * gir * 0.95f, y + gir * 0.9f, -len * 0.4f), V(sx * gir * 1.05f, y + gir * 0.3f, -len * 0.4f), V(sx * gir * 1.05f, y + gir * 0.3f, len * 0.4f), team); s.Rod(V(sx * gir * 1.05f, y + gir * 0.3f, len * 0.4f), V(sx * gir * 1.05f, y + gir * 0.3f, -len * 0.4f), 0.008f, Brass, 3); }
        s.Rod(V(-gir, y + gir * 0.5f, len * 0.55f), V(gir, y + gir * 0.5f, len * 0.55f), 0.01f, Pal.Dk(Pal.Leather, 0.7f), 3);
        return y + gir * 0.92f;
    }

    // ---------- the lizardfolk's Bog Hydra ----------
    static void GBogHydra(Kit k, Color team, RaceLook L)
    {
        var s = k.S; var col = Hex("#465e3a"); var colD = Hex("#2e4228"); var belly = Hex("#a8a070"); var spine = Hex("#c08a2a"); var weed = Hex("#4a5a2a"); var mud = Hex("#3a3020");
        float y = 0.3f, len = 0.3f, gir = 0.22f;
        var mid = V(0, y, 0);
        using var beast = k.Group(Rg.Beast, mid, y);
        using (new ForceMat(GrimTex.Scales))
        {
            GBeastBody(k, "lizard", col, y, len, gir, 0.06f, mid);
            s.Blob(V(0, y - 0.09f, 0.02f), V(gir * 0.85f, gir * 0.5f, len * 0.9f), belly, 8, 3, 0.04f, 2);
            // rows of knobbed scutes down the back, the spines between
            for (int q = 0; q < 7; q++) foreach (float sx in Sides) s.Blob(V(sx * gir * 0.45f, y + gir * 0.78f - Mathf.Abs(q - 3) * 0.01f, len * (0.7f - 0.24f * q)), V(0.03f, 0.018f, 0.035f), colD, 5, 2, 0.1f, q);
            for (int q = 0; q < 6; q++) s.Tri2(V(0, y + gir * 0.85f, len * (0.6f - 0.25f * q)), V(0, y + gir * 0.85f + 0.1f, len * (0.47f - 0.25f * q)), V(0, y + gir * 0.83f, len * (0.32f - 0.25f * q)), spine);
            using (k.Part(Rg.Tail, V(0, y, -len * 0.9f)))
            {
                Loft(s, new[] { V(0, y, -len * 0.8f), V(0.03f, y * 0.7f, -len - 0.12f), V(0.08f, y * 0.4f, -len - 0.28f), V(0.18f, y * 0.15f, -len - 0.4f) },
                    new[] { E(gir * 0.6f, gir * 0.55f), E(0.1f, 0.09f), E(0.06f, 0.05f), E(0.012f, 0.012f) }, new[] { col }, 9, 0.03f, 171);
            }
        }
        // weed and mud hanging from its flanks and belly
        using (new ForceMat(GrimTex.Mud)) foreach (float sx in Sides) s.Blob(V(sx * gir * 0.8f, y - 0.12f, -0.05f), V(0.05f, 0.04f, 0.12f), mud, 6, 3, 0.25f, 3 + (int)sx);
        foreach (float sx in Sides) Fringe(s, V(sx * gir * 0.9f, y - 0.04f, len * 0.5f), V(sx * gir * 0.9f, y - 0.04f, -len * 0.6f), 8, 0.08f, weed, 9 + (int)sx, V(sx, 0, 0));
        s.Box(V(0, y + gir * 0.8f, 0.02f), V(gir * 1.5f, 0.03f, len * 0.5f), team, 0.9f, 1);
        using var neck = k.Part(Rg.Neck, V(0, y + 0.1f, len * 0.7f));
        foreach (int i in new[] { -1, 0, 1 })
        {
            float hgt = i == 0 ? 0.92f : 0.74f;
            var p0 = V(i * 0.1f, y + 0.08f, len * 0.7f); var p1 = V(i * 0.2f, y + 0.3f, len + 0.02f); var p2 = V(i * 0.26f, hgt - 0.08f, len + 0.06f - Mathf.Abs(i) * 0.02f); var hd = V(i * 0.26f, hgt, len + 0.12f);
            using (new ForceMat(GrimTex.Scales))
            {
                Loft(s, new[] { p0, p0.Lerp(p1, 0.5f), p1, p1.Lerp(p2, 0.5f), p2, hd + V(0, -0.02f, -0.03f) },
                    new[] { E(0.085f, 0.085f), E(0.075f, 0.075f), E(0.066f, 0.066f), E(0.058f, 0.058f), E(0.052f, 0.052f), E(0.05f, 0.05f) }, new[] { col }, 9, 0.03f, 172 + i, false);
                // the pale throat, ringed
                for (int q = 0; q < 4; q++) { var p = p1.Lerp(p2, q / 4f) + V(0, -0.02f, 0.045f); s.Blob(p, V(0.04f, 0.018f, 0.02f), belly, 5, 2, 0, q); }
                // the head: a flat viper's skull, brow horns, the jaws apart on fangs
                s.Blob(hd, V(0.062f, 0.048f, 0.075f), col, 7, 3, 0.03f, 3 + i);
                s.Rod(hd + V(0, 0.005f, 0.04f), hd + V(0, -0.01f, 0.16f), 0.048f, 0.026f, col, 6);
                s.Rod(hd + V(0, -0.045f, 0.03f), hd + V(0, -0.085f, 0.13f), 0.032f, 0.016f, belly, 5);
                foreach (float sx in Sides) s.Rod(hd + V(sx * 0.035f, 0.04f, 0.0f), hd + V(sx * 0.05f, 0.08f, -0.06f), 0.014f, 0, colD, 4);
            }
            foreach (float sx in Sides)
            {
                k.G.Blob(hd + V(sx * 0.04f, 0.025f, 0.05f), V(0.012f, 0.011f, 0.01f), Hex("#e8c83a"), 4, 2, 0, 5);
                s.Rod(hd + V(sx * 0.02f, -0.02f, 0.13f), hd + V(sx * 0.02f, -0.06f, 0.13f), 0.008f, 0, Hex("#d8ccaa"), 3);
                s.Tri2(hd + V(sx * 0.03f, 0.02f, -0.02f), hd + V(sx * 0.13f, 0.09f, -0.09f), hd + V(sx * 0.05f, -0.06f, -0.07f), team);
                s.Rod(hd + V(sx * 0.13f, 0.09f, -0.09f), hd + V(sx * 0.05f, -0.06f, -0.07f), 0.005f, colD, 3);
            }
            s.Rod(hd + V(0, -0.04f, 0.13f), hd + V(0, -0.09f, 0.17f), 0.007f, Hex("#a02a3a"), 3);
        }
    }

    // ---------- the drakkull's Ember Wyrmling ----------
    static void GEmberWyrmling(Kit k, Color team, RaceLook L)
    {
        var s = k.S; var col = Hex("#b83a2a"); var colD = Hex("#6e1e16"); var belly = Hex("#c8985a"); var horn = Hex("#d8ccb0"); var fire = Hex("#ff7a1a");
        float y = 0.34f, len = 0.24f, gir = 0.12f;
        var mid = V(0, y, 0);
        using var beast = k.Group(Rg.Beast, mid, y);
        using (new ForceMat(GrimTex.Redscale))
        {
            GBeastBody(k, "drake", col, y, len, gir, 0.04f, mid);
            for (int q = 0; q < 5; q++) s.Frustum(V(0, y - gir * 0.62f, len * (0.55f - 0.25f * q)), gir * 0.62f, gir * 0.62f, 0.012f, 8, Pal.Dk(belly, 0.9f), 0, null, 1.3f, 0);
            for (int q = 0; q < 5; q++) s.Frustum(V(0, y + gir * 0.92f, len * (0.6f - 0.3f * q)), 0.02f, 0, 0.06f, 4, horn);
        }
        // embers glowing through cracks in its scales
        for (int q = 0; q < 6; q++) k.G.Rod(V((q % 2 == 0 ? 1 : -1) * gir * 0.9f, y + 0.01f * q, len * (0.5f - 0.2f * q)), V((q % 2 == 0 ? 1 : -1) * gir * 0.92f, y - 0.03f + 0.01f * q, len * (0.42f - 0.2f * q)), 0.006f, Hex("#ffa040"), 3);
        var chest = V(0, y + 0.04f, len * 0.75f); var n1 = V(0, y + 0.22f, len + 0.08f); var hd = V(0, y + 0.32f, len + 0.18f);
        var mouth = hd + V(0, -0.05f, 0.2f);
        using (k.Part(Rg.Neck, chest))
        {
            using (new ForceMat(GrimTex.Redscale))
            {
                Loft(s, new[] { chest, chest.Lerp(n1, 0.5f), n1, n1.Lerp(hd, 0.5f), hd + V(0, 0, -0.02f) }, new[] { E(0.075f, 0.075f), E(0.068f, 0.068f), E(0.06f, 0.06f), E(0.056f, 0.056f), E(0.052f, 0.052f) }, new[] { col }, 9, 0.03f, 181, false);
                s.Blob(hd, V(0.064f, 0.056f, 0.075f), col, 7, 3, 0.03f, 4);
                s.Rod(hd + V(0, 0.005f, 0.04f), hd + V(0, -0.025f, 0.19f), 0.05f, 0.028f, col, 7);
                s.Rod(hd + V(0, -0.05f, 0.03f), hd + V(0, -0.085f, 0.16f), 0.034f, 0.018f, belly, 5);
                foreach (float sx in Sides)
                {
                    s.Rod(hd + V(sx * 0.035f, 0.05f, 0.0f), hd + V(sx * 0.08f, 0.13f, -0.14f), 0.022f, 0.012f, horn, 5); s.Rod(hd + V(sx * 0.08f, 0.13f, -0.14f), hd + V(sx * 0.09f, 0.16f, -0.2f), 0.012f, 0, horn, 4);
                    s.Rod(hd + V(sx * 0.05f, 0.0f, -0.02f), hd + V(sx * 0.1f, -0.01f, -0.08f), 0.012f, 0, horn, 4);
                    s.Box(hd + V(sx * 0.03f, 0.04f, 0.07f), V(0.035f, 0.016f, 0.04f), colD, 0.8f, 0.8f);
                }
                for (int q = 0; q < 4; q++) s.Frustum(n1.Lerp(chest, q / 4f) + V(0, 0.05f, -0.03f), 0.014f, 0, 0.045f, 4, horn);
            }
            foreach (float sx in Sides) { k.G.Blob(hd + V(sx * 0.045f, 0.02f, 0.065f), V(0.014f, 0.012f, 0.01f), Hex("#ffe23a"), 4, 2, 0, 5); s.Rod(hd + V(sx * 0.022f, -0.035f, 0.16f), hd + V(sx * 0.022f, -0.06f, 0.16f), 0.006f, 0, Pal.Ivory, 3); }
            k.G.Blob(mouth, V(0.04f, 0.035f, 0.05f), fire, 5, 3, 0.2f, 6);
            k.G.Frustum(mouth + V(0, -0.01f, 0.02f), 0.03f, 0, 0.1f, 5, Hex("#ffd84a"));
            Shoots(k, 5, "spell", mouth + V(0, 0, 0.05f), false, fire);
        }
        // the wings, half spread: knuckled, membranes of the owner's colour
        foreach (float sx in Sides) using (new ForceMat(GrimTex.Redscale))
            GSkinWing(k, sx, V(sx * gir * 0.6f, y + gir * 0.8f, 0.05f), 0.5f, 0.3f, 0.36f, col, team, Pal.Dk(team, 0.82f), 3, 0.022f);
        using (k.Part(Rg.Tail, V(0, y, -len * 0.85f)))
        {
            var t1 = V(0, y - 0.1f, -len - 0.2f);
            using (new ForceMat(GrimTex.Redscale))
                Loft(s, new[] { V(0, y, -len * 0.8f), V(0, y - 0.05f, -len - 0.08f), t1, t1 + V(0.05f, -0.06f, -0.07f), t1 + V(0.1f, -0.12f, -0.14f) },
                    new[] { E(gir * 0.6f, gir * 0.6f), E(0.05f, 0.05f), E(0.036f, 0.036f), E(0.024f, 0.024f), E(0.01f, 0.01f) }, new[] { col }, 8, 0.02f, 182);
            k.G.Blob(t1 + V(0.11f, -0.12f, -0.15f), V(0.03f, 0.04f, 0.03f), fire, 4, 3, 0.2f, 7);
        }
    }

    // ---------- the Ashari's Djinn ----------
    static void GDjinn(Kit k, Color team, RaceLook L)
    {
        var s = k.S; var skin = Hex("#5a58b8"); var skinL = Hex("#7a78d0"); var smoke = Hex("#8a84c8"); var smokeL = Hex("#b0a8e0"); var gold = Hex("#b08a3a"); var spell = Hex("#c07aff");
        using var _ = k.At(V(0, 0.02f, 0), 0, 1.0f);
        using var flyer = k.Group(Rg.Flyer, V(0, 0.8f, 0), 0.8f);
        // the smoke: a lofted spiral narrowing toward the ground, wisps peeling off it
        {
            int n = 9; var c = new Vector3[n]; var r = new Vector2[n]; var cl = new Color[n];
            for (int q = 0; q < n; q++)
            {
                float t = q / (float)(n - 1); int j = n - 1 - q;
                c[j] = V(Mathf.Sin(t * 4f) * 0.08f * t, 0.68f - t * 0.5f, -0.03f - t * 0.1f + Mathf.Cos(t * 4f) * 0.04f * t);
                float rr = 0.15f - 0.13f * t; r[j] = E(rr, rr * 0.9f); cl[j] = q % 2 == 0 ? smoke : smokeL;
            }
            using (new ForceMat(GrimTex.Dyed)) Loft(s, c, r, cl, 10, 0.12f, 191, false, false);
            for (int q = 0; q < 5; q++) { float a = q * 1.7f; k.G.Blob(V(Mathf.Cos(a) * 0.14f, 0.3f + 0.07f * q, Mathf.Sin(a) * 0.12f - 0.05f), V(0.03f, 0.02f, 0.03f), smokeL, 4, 2, 0.2f, 9 + q); }
        }
        // the body: a broad, bare chest, a sash of the owner's colour, gold armbands and a collar
        using (new ForceMat(GrimTex.Flesh))
        {
            Loft(s, new[] { V(0, 0.62f, 0), V(0, 0.7f, 0.0f), V(0, 0.8f, 0.01f), V(0, 0.9f, 0.0f), V(0, 0.96f, -0.01f), V(0, 0.99f, 0) },
                new[] { E(0.13f, 0.1f), E(0.11f, 0.085f), E(0.14f, 0.1f), E(0.17f, 0.1f), E(0.13f, 0.085f), E(0.05f, 0.045f) }, new[] { skin }, 12, 0, 192);
            foreach (float sx in Sides) s.Blob(V(sx * 0.06f, 0.86f, 0.07f), V(0.06f, 0.04f, 0.03f), skinL, 6, 3, 0, 2);
            s.Rod(V(0, 0.98f, 0), V(0, 1.03f, 0.005f), 0.035f, 0.032f, skin, 7);
        }
        s.Frustum(V(0, 0.64f, 0), 0.135f, 0.125f, 0.07f, 10, team, 0, null, 1, 0);
        s.Rod(V(-0.12f, 0.95f, 0.07f), V(0.1f, 0.7f, 0.09f), 0.022f, team, 5);
        using (new ForceMat(GrimTex.Iron)) s.Frustum(V(0, 0.96f, 0), 0.1f, 0.06f, 0.03f, 10, gold, 0, null, 1, 0);
        var hc = V(0, 1.08f, 0.01f);
        using (k.Part(Rg.Head, V(0, 0.98f, 0)))
        {
            using (new ForceMat(GrimTex.Flesh))
            {
                s.Blob(hc, V(0.07f, 0.078f, 0.075f), skin, 8, 4, 0, 3);
                s.Box(hc + V(0, 0.022f, 0.064f), V(0.1f, 0.015f, 0.02f), Pal.Dk(skin, 0.8f), 0.85f, 0.7f);
                s.Rod(hc + V(0, 0.02f, 0.07f), hc + V(0, -0.02f, 0.085f), 0.012f, 0.016f, skin, 4);
                foreach (float sx in Sides) s.Rod(hc + V(sx * 0.065f, 0, 0), hc + V(sx * 0.11f, 0.05f, -0.03f), 0.016f, 0, skin, 3);
            }
            // a turban of wound cloth, its jewel and plume; a long braided beard
            for (int q = 0; q < 3; q++) s.Frustum(hc + V(0, 0.04f + q * 0.03f, -0.01f), 0.09f - q * 0.012f, 0.085f - q * 0.014f, 0.032f, 10, q % 2 == 0 ? team : Pal.Dk(team, 0.82f), q * 0.3f);
            s.Frustum(hc + V(0, 0.13f, -0.01f), 0.045f, 0, 0.07f, 8, team);
            using (new ForceMat(GrimTex.Iron)) s.Blob(hc + V(0, 0.075f, 0.08f), V(0.02f, 0.024f, 0.012f), gold, 5, 3, 0, 4);
            k.G.Blob(hc + V(0, 0.075f, 0.09f), V(0.012f, 0.014f, 0.008f), Hex("#ff4a8a"), 4, 3, 0, 5);
            s.Rod(hc + V(0, 0.08f, 0.07f), hc + V(0.01f, 0.18f, 0.02f), 0.012f, 0, Hex("#e8e0c8"), 3);
            s.Frustum(hc + V(0, -0.17f, 0.05f), 0.006f, 0.035f, 0.11f, 6, Hex("#1a162e"));
            for (int q = 0; q < 3; q++) s.Frustum(hc + V(0, -0.14f + q * 0.03f, 0.05f), 0.016f + q * 0.006f, 0.016f + q * 0.006f, 0.008f, 6, gold, 0, null, 1, 0);
            foreach (float sx in Sides) k.G.Blob(hc + V(sx * 0.028f, 0.008f, 0.068f), V(0.013f, 0.009f, 0.007f), Hex("#fff4b0"), 4, 2, 0, 6);
        }
        var shL = V(-0.15f, 0.93f, 0); var shR = V(0.15f, 0.93f, 0);
        using (k.Part(Rg.ArmL, shL))
        {
            var hd = V(-0.25f, 1.14f, 0.08f);
            using (new ForceMat(GrimTex.Flesh)) { s.Blob(shL, V(0.06f, 0.055f, 0.06f), skin, 6, 3, 0, 2); GArm(k, shL, hd, 1.25f, skin, gold, skinL); }
            k.G.Blob(hd + V(0, 0.07f, 0), V(0.05f, 0.05f, 0.05f), spell, 6, 4, 0.1f, 7);
        }
        using (k.Part(Rg.ArmR, shR))
        {
            var hd = V(0.22f, 0.84f, 0.26f);
            using (new ForceMat(GrimTex.Flesh)) { s.Blob(shR, V(0.06f, 0.055f, 0.06f), skin, 6, 3, 0, 2); GArm(k, shR, hd, 1.25f, skin, gold, skinL); }
            Shoots(k, 5, "spell", hd + V(0, 0, 0.06f), false, spell);
        }
        for (int q = 0; q < 5; q++) { float a = q * 1.3f; k.G.Blob(V(Mathf.Cos(a) * 0.26f, 0.55f + 0.1f * q, Mathf.Sin(a) * 0.22f), V(0.015f, 0.015f, 0.015f), spell, 4, 2, 0, 10 + q); }
    }

    // ---------- the Barrowed's Bone Colossus ----------
    static void GBoneColossus(Kit k, Color team, RaceLook L)
    {
        var s = k.S; var bone = Hex("#d6cfb4"); var boneD = Hex("#a89e84"); var dark = Hex("#1a1612"); var eye = Hex("#c45aff"); var iron = Hex("#3a3a40");
        float lh = 0.4f; var hip = V(0, lh, 0);
        using var upper = k.Group(Rg.Upper, hip, lh);
        // a long bone with a knob at each end
        void LongBone(Vector3 a, Vector3 b, float r, Color c, int seed)
        {
            s.Rod(a, b, r, r * 0.85f, c, 6);
            s.Blob(a, V(r * 1.6f, r * 1.5f, r * 1.6f), c, 5, 3, 0.1f, seed); s.Blob(b, V(r * 1.5f, r * 1.4f, r * 1.5f), c, 5, 3, 0.1f, seed + 1);
        }
        foreach (float sx in Sides)
        {
            using var lg = k.Group(Rg.Leg, hip, lh); using var lp = k.Part(sx < 0 ? Rg.LegL : Rg.LegR, V(sx * 0.12f, lh, 0));
            var kn = V(sx * 0.15f, lh * 0.5f, 0.06f); var ft = V(sx * 0.14f, 0.05f, 0.0f);
            using (new ForceMat(GrimTex.Bone))
            {
                LongBone(V(sx * 0.11f, lh - 0.01f, 0), kn, 0.036f, bone, 1);
                LongBone(kn + V(0, -0.02f, 0), ft, 0.03f, bone, 3); s.Rod(kn + V(sx * 0.03f, -0.02f, 0), ft + V(sx * 0.03f, 0, 0), 0.016f, boneD, 4);
                // the foot: a fan of toe bones
                for (int q = -2; q <= 2; q++) s.Rod(ft, ft + V(q * 0.022f, -0.04f, 0.1f + 0.01f * (2 - Mathf.Abs(q))), 0.013f, 0.008f, boneD, 4);
                s.Rod(ft, ft + V(0, -0.04f, -0.06f), 0.016f, 0.01f, boneD, 4);
            }
            // greaves of iron strapped on, rusted
            s.Frustum(kn + V(0, -0.14f, 0), 0.05f, 0.045f, 0.1f, 8, iron);
        }
        using (new ForceMat(GrimTex.Bone))
        {
            // the pelvis, the spine bowed forward in vertebrae, ribs hung on it
            s.Blob(V(0, lh, 0), V(0.16f, 0.07f, 0.09f), boneD, 7, 3, 0.12f, 2);
            foreach (float sx in Sides) s.Blob(V(sx * 0.11f, lh + 0.04f, -0.01f), V(0.07f, 0.06f, 0.04f), bone, 6, 3, 0.1f, 3);
            var sp = new[] { V(0, lh, -0.02f), V(0, lh + 0.14f, -0.04f), V(0, lh + 0.28f, -0.02f), V(0, lh + 0.4f, 0.04f), V(0, lh + 0.48f, 0.12f) };
            for (int q = 0; q < sp.Length - 1; q++) for (int v = 0; v < 3; v++)
            {
                var p = sp[q].Lerp(sp[q + 1], v / 3f);
                s.Blob(p, V(0.04f, 0.024f, 0.04f), v % 2 == 0 ? bone : boneD, 6, 2, 0, q * 3 + v);
                s.Rod(p, p + V(0, 0.02f, -0.06f), 0.012f, 0.004f, boneD, 3);
            }
            for (int q = 0; q < 6; q++)
            {
                var b = sp[1].Lerp(sp[4], q / 5.5f); float w = 0.2f - Mathf.Abs(q - 2.5f) * 0.02f;
                foreach (float sx in Sides)
                {
                    var side = b + V(sx * w, -0.04f, 0.05f); var front = b + V(sx * 0.035f, -0.09f, 0.18f);
                    s.Rod(b, side, 0.015f, 0.013f, bone, 4); s.Rod(side, front, 0.013f, 0.01f, bone, 4);
                }
            }
            s.Rod(sp[2] + V(0, -0.06f, 0.18f), sp[4] + V(0, -0.1f, 0.18f), 0.02f, boneD, 4);
            // shoulders heaped with skulls
            foreach (float sx in Sides)
            {
                var c = V(sx * 0.2f, lh + 0.44f, 0.08f);
                s.Blob(c, V(0.09f, 0.07f, 0.09f), boneD, 7, 3, 0.18f, 4 + (int)sx);
                for (int q = 0; q < 3; q++)
                {
                    var sk = c + V(sx * (0.02f + 0.03f * q), 0.05f - 0.03f * q, 0.04f - 0.05f * q);
                    s.Blob(sk, V(0.04f, 0.04f, 0.045f), bone, 6, 3, 0, 6 + q);
                    foreach (float ex in Sides) s.Blob(sk + V(ex * 0.016f, 0.0f, 0.038f), V(0.011f, 0.011f, 0.006f), dark, 4, 2, 0, 7);
                }
            }
        }
        // grave-cloth of the owner's colour, torn, and chains wound about the ribs
        s.Box(V(0, lh - 0.1f, 0.1f), V(0.16f, 0.2f, 0.02f), team, 0.9f, 1);
        Fringe(s, V(-0.08f, lh - 0.2f, 0.11f), V(0.08f, lh - 0.2f, 0.11f), 5, 0.06f, team, 12);
        for (int q = 0; q < 8; q++) { float a = q * Mathf.Tau / 8; s.Frustum(V(Mathf.Cos(a) * 0.19f, lh + 0.2f + 0.01f * (q % 2), Mathf.Sin(a) * 0.14f + 0.06f), 0.014f, 0.014f, 0.01f, 5, iron, 0, null, 1, 0); }
        var sp4 = V(0, lh + 0.48f, 0.12f); var sp3 = V(0, lh + 0.4f, 0.04f);
        using (k.Part(Rg.Cape, sp3 + V(0, 0, -0.06f)))
        {
            s.Quad2(V(-0.15f, lh + 0.38f, -0.12f), V(0.15f, lh + 0.38f, -0.12f), V(0.16f, lh + 0.02f, -0.14f), V(-0.16f, lh + 0.02f, -0.14f), team);
            Fringe(s, V(-0.16f, lh + 0.02f, -0.14f), V(0.16f, lh + 0.02f, -0.14f), 7, 0.1f, team, 13);
        }
        var hc = sp4 + V(0, 0.08f, 0.1f);
        using (k.Part(Rg.Head, sp4))
        {
            using (new ForceMat(GrimTex.Bone))
            {
                // a great horned skull: the brow, deep sockets, the jaw hanging, ram's horns curling
                s.Blob(hc + V(0, 0.01f, -0.01f), V(0.085f, 0.085f, 0.09f), bone, 8, 4, 0, 8);
                s.Box(hc + V(0, 0.035f, 0.07f), V(0.13f, 0.03f, 0.04f), boneD, 0.85f, 0.7f);
                s.Blob(hc + V(0, -0.085f, 0.04f), V(0.06f, 0.03f, 0.07f), boneD, 6, 3, 0, 9);
                for (int q = -2; q <= 2; q++) { s.Box(hc + V(q * 0.017f, -0.045f, 0.085f), V(0.011f, 0.022f, 0.01f), Pal.Ivory); s.Box(hc + V(q * 0.017f, -0.075f, 0.09f), V(0.011f, 0.018f, 0.01f), Pal.Ivory); }
                foreach (float sx in Sides)
                {
                    Vector3 h0 = hc + V(sx * 0.07f, 0.05f, -0.02f), h1 = h0 + V(sx * 0.08f, 0.06f, -0.05f), h2 = h1 + V(sx * 0.05f, -0.02f, 0.06f), h3 = h2 + V(sx * -0.01f, -0.06f, 0.04f);
                    s.Rod(h0, h1, 0.026f, 0.022f, boneD, 5); s.Rod(h1, h2, 0.022f, 0.016f, boneD, 5); s.Rod(h2, h3, 0.016f, 0.004f, boneD, 4);
                }
            }
            foreach (float sx in Sides)
            {
                s.Blob(hc + V(sx * 0.034f, 0.008f, 0.075f), V(0.024f, 0.022f, 0.012f), dark, 4, 2, 0, 9);
                k.G.Blob(hc + V(sx * 0.034f, 0.008f, 0.083f), V(0.012f, 0.012f, 0.008f), eye, 4, 2, 0, 10);
            }
            s.Tri(hc + V(-0.012f, -0.015f, 0.09f), hc + V(0.012f, -0.015f, 0.09f), hc + V(0, -0.04f, 0.088f), dark);
        }
        foreach (float sx in Sides)
        {
            var sh = V(sx * 0.2f, lh + 0.4f, 0.06f); var el = V(sx * 0.3f, lh + 0.18f, 0.12f); var hd = V(sx * 0.3f, lh - 0.04f, 0.2f);
            using var arm = k.Part(sx > 0 ? Rg.ArmR : Rg.ArmL, sh);
            using (new ForceMat(GrimTex.Bone))
            {
                LongBone(sh, el, 0.034f, bone, 11);
                LongBone(el, hd, 0.026f, bone, 13); s.Rod(el + V(sx * 0.025f, 0, 0), hd + V(sx * 0.025f, 0, 0), 0.015f, boneD, 4);
                for (int q = 0; q < 4; q++) { var f = hd + V(sx * 0.018f * (q - 1.5f), -0.04f, 0.03f); s.Rod(hd, f, 0.012f, 0.01f, bone, 3); s.Rod(f, f + V(0, -0.05f, 0.03f), 0.01f, 0, bone, 3); }
                if (sx > 0) using (k.Rot(hd, 55, 0, -8))
                {
                    // a giant's thighbone for a club, a spiked iron collar on its head
                    LongBone(V(0, -0.06f, 0), V(0, 0.5f, 0), 0.035f, bone, 15);
                    s.Blob(V(0.03f, 0.53f, 0), V(0.075f, 0.065f, 0.065f), bone, 6, 3, 0.1f, 12); s.Blob(V(-0.035f, 0.5f, 0), V(0.055f, 0.05f, 0.05f), boneD, 5, 3, 0.1f, 13);
                }
            }
            if (sx > 0) using (k.Rot(hd, 55, 0, -8)) using (new ForceMat(GrimTex.Iron))
            {
                s.Frustum(V(0, 0.42f, 0), 0.05f, 0.05f, 0.04f, 8, iron, 0, null, 1, 0);
                for (int q = 0; q < 6; q++) { float a = q * Mathf.Tau / 6; s.Rod(V(Mathf.Cos(a) * 0.05f, 0.44f, Mathf.Sin(a) * 0.05f), V(Mathf.Cos(a) * 0.1f, 0.45f, Mathf.Sin(a) * 0.1f), 0.012f, 0, iron, 4); }
            }
        }
    }
}
