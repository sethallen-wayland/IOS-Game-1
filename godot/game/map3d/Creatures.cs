// The races' own great creatures and odd units: the Warbear, the Treant, the Rune Golem, the War Troll, the Cave Spider, the Bog
// Hydra, the Badger Riders, the Ember Wyrmling, the Tide Serpent, the Djinn, the Bone Colossus, the Banner Guard and the Mirage.
// Each is built in the figure's own frame (y = 0 the ground, the front toward +Z), rigged like the shared kit's people and beasts.
using System;
using System.Collections.Generic;
using Godot;
using Meridian.Core;

namespace Meridian.Game.Map3D;

public static partial class Figures
{
    /// Four legs under a body at height `y` (the shader swings each where it joins the body): `len` the half-length of the body,
    /// `gir` its half-width, `lr` how thick a leg is.
    static void Legs4(Kit k, float y, float len, float gir, float lr, Color col, Color foot, float spread = 0.66f, float footLen = 1.8f, float reach = 0.66f)
    {
        var s = k.S; var mid = V(0, y, 0);
        foreach (float sx in Sides) foreach (float sz in Sides)
        {
            using var lg = k.Group(Rg.BeastLeg, mid, y);
            var top = V(sx * gir * spread, y - 0.04f, sz * len * reach);
            using var lp = k.Part(sz > 0 ? (sx < 0 ? Rg.LegFL : Rg.LegFR) : (sx < 0 ? Rg.LegHL : Rg.LegHR), top);
            var ft = V(top.X * 1.05f, 0.04f, top.Z + 0.01f);
            s.Rod(top, ft, lr, lr * 0.8f, col, 6);
            s.BoxB(V(ft.X, 0, ft.Z + 0.015f), V(lr * 1.8f, 0.05f, lr * footLen), foot);
        }
    }
    /// A ring of rods about `c`, in the plane of `u` and `v`.
    static void Ring(MB m, Vector3 c, Vector3 u, Vector3 v, float r, float th, Color col, int n = 8)
    {
        for (int q = 0; q < n; q++)
        {
            float a0 = Mathf.Tau * q / n, a1 = Mathf.Tau * (q + 1) / n;
            m.Rod(c + (u * Mathf.Cos(a0) + v * Mathf.Sin(a0)) * r, c + (u * Mathf.Cos(a1) + v * Mathf.Sin(a1)) * r, th, col, 4);
        }
    }
    /// The same people, washed out to the pale blue of a conjured double.
    static RaceLook Ghostly(RaceLook L) => new RaceLook
    {
        id = L.id, skin = Hex("#cfe4ff"), hair = Hex("#a9c6ee"), tall = L.tall, wide = L.wide, legs = L.legs, torso = L.torso, head = L.head,
        beard = L.beard, ears = L.ears, tusks = L.tusks, snout = L.snout, horns = L.horns, eyes = L.eyes, barefoot = L.barefoot, tail = L.tail, wings = L.wings, hunch = L.hunch,
        cloth = Hex("#b9d4f4"), metal = Hex("#e4f0ff"), metalD = Hex("#a4c2e8"), leather = Hex("#8fb0dc"), tunic = Hex("#a9c6ee"), wood = Hex("#b0c8e8"),
        mount = L.mount, warMount = L.warMount, draught = L.draught,
    };
    /// The Mirage: a soldier of the caster's people, all of pale blue, with a shimmer about it.
    static void Mirage(Kit k, RaceLook L)
    {
        var pale = Ghostly(L);
        Humanoid(k, Hex("#bcdcff"), pale, new Opt { armour = Hex("#b4d0f2"), legs = Hex("#9fbde6"), helm = "helm", weapon = "sword", shield = "kite" });
        var glow = Hex("#9fd8ff");
        for (int q = 0; q < 7; q++)
        {
            float a = q * 2.1f, y = 0.12f + 0.11f * q;
            k.G.Blob(V(Mathf.Cos(a) * 0.24f, y, Mathf.Sin(a) * 0.2f), V(0.018f, 0.018f, 0.018f), glow, 4, 2, 0, q);
        }
    }

    /// The Rimeborn's Warbear: a great white bear in steel plate, a caparison in the owner's colour and a banner on its back.
    static void Warbear(Kit k, Color team, RaceLook L)
    {
        var s = k.S; var fur = Hex("#eef1f3"); var furD = Hex("#cfd8de"); var steel = L.metal; var steelD = L.metalD; var dark = Hex("#2e2e36");
        using var _ = k.At(V(0, 0, 0.0f), 0, 1.0f);
        if (GrimFig) { GWarbear(k, team, L); return; }
        float y = 0.42f, len = 0.33f, gir = 0.2f;
        var mid = V(0, y, 0);
        using var beast = k.Group(Rg.Beast, mid, y);
        s.Blob(V(0, y, -0.02f), V(gir, gir * 1.05f, len), fur, 8, 5, 0.06f, 1);
        s.Blob(V(0, y + 0.07f, len * 0.42f), V(gir * 1.02f, gir * 0.95f, len * 0.55f), fur, 8, 4, 0.08f, 2);
        s.Blob(V(0, y - 0.02f, -len * 0.62f), V(gir * 0.92f, gir * 0.92f, len * 0.45f), furD, 7, 4, 0.08f, 3);
        Legs4(k, y, len, gir, 0.075f, fur, dark, 0.62f, 1.6f, 0.7f);
        // claws on the fore paws
        foreach (float sx in Sides) for (int q = -1; q <= 1; q++) s.Rod(V(sx * gir * 0.65f + q * 0.03f, 0.03f, len * 0.7f + 0.1f), V(sx * gir * 0.65f + q * 0.035f, 0.0f, len * 0.7f + 0.15f), 0.012f, 0, Pal.Ivory, 3);
        // the caparison on its flanks, gold-hemmed, and the plate over its shoulders and back
        foreach (float sx in Sides)
        {
            s.Box(V(sx * (gir + 0.015f), y - 0.04f, -0.04f), V(0.022f, gir * 1.15f, len * 1.45f), team, 1, 1);
            s.Box(V(sx * (gir + 0.022f), y - 0.04f - gir * 0.56f, -0.04f), V(0.022f, 0.035f, len * 1.47f), Pal.Gold);
            s.Blob(V(sx * gir * 0.7f, y + 0.16f, len * 0.5f), V(0.1f, 0.075f, 0.11f), steel, 6, 3, 0, 4);
        }
        s.Blob(V(0, y + 0.1f, len * 0.05f), V(gir * 1.04f, 0.13f, len * 0.75f), steel, 8, 3, 0, 5, Pal.Lt(steel, 0.2f), true);
        for (int q = 0; q < 4; q++) s.Frustum(V(0, y + 0.21f, len * (0.45f - 0.28f * q)), 0.03f, 0, 0.08f, 4, steelD);
        // the neck and the head, helmed
        var chest = V(0, y + 0.08f, len * 0.8f);
        using (k.Part(Rg.Neck, chest))
        {
            var hd = V(0, y + 0.1f, len + 0.2f);
            s.Rod(chest, hd, 0.15f, 0.11f, fur, 7);
            using (k.Rot(chest + V(0, 0.01f, 0.06f), 80, 0, 0)) s.Frustum(V(0, -0.03f, 0), 0.155f, 0.15f, 0.06f, 9, steelD, 0, null, 1, 2);
            s.Blob(hd, V(0.115f, 0.105f, 0.12f), fur, 7, 4, 0.05f, 6);
            s.Rod(hd + V(0, -0.025f, 0.06f), hd + V(0, -0.05f, 0.22f), 0.07f, 0.045f, furD, 6);
            s.Blob(hd + V(0, -0.04f, 0.225f), V(0.03f, 0.025f, 0.02f), dark, 5, 2, 0, 7);
            s.Rod(hd + V(0, -0.08f, 0.08f), hd + V(0, -0.09f, 0.19f), 0.04f, 0.03f, furD, 5);
            foreach (float sx in Sides)
            {
                s.Blob(hd + V(sx * 0.085f, 0.09f, -0.04f), V(0.035f, 0.035f, 0.022f), fur, 5, 3, 0, 8);
                s.Blob(hd + V(sx * 0.05f, 0.035f, 0.1f), V(0.014f, 0.014f, 0.012f), dark, 4, 2, 0, 9);
                s.Box(hd + V(sx * 0.1f, 0.0f, 0.0f), V(0.02f, 0.08f, 0.1f), steel);
            }
            s.Blob(hd + V(0, 0.03f, -0.01f), V(0.12f, 0.1f, 0.12f), steel, 7, 3, 0, 10, null, true);
            s.Box(hd + V(0, 0.04f, 0.13f), V(0.05f, 0.03f, 0.18f), steel);
            s.Rod(hd + V(0, 0.12f, 0), hd + V(0, 0.22f, -0.04f), 0.025f, 0, steelD, 4);
            s.Rod(hd + V(0, 0.12f, -0.04f), hd + V(0, 0.2f, -0.16f), 0.03f, 0.018f, team, 4);
        }
        using (k.Part(Rg.Tail, V(0, y + 0.02f, -len * 0.98f))) s.Blob(V(0, y + 0.04f, -len - 0.06f), V(0.04f, 0.04f, 0.04f), fur, 5, 3, 0, 11);
        // a war banner strapped to its back
        s.Rod(V(-0.1f, y + 0.16f, -len * 0.55f), V(-0.1f, y + 0.72f, -len * 0.6f), 0.012f, Pal.DWood, 4);
        s.Flag(V(-0.1f, y + 0.72f, -len * 0.6f), V(-0.24f, 0, -0.02f), 0.16f, team, true);
    }

    /// The elves' Treant: a walking tree, its legs roots, its arms boughs, a crown of leaves, the owner's colour wound about it.
    static void Treant(Kit k, Color team, RaceLook L)
    {
        var s = k.S; var bark = Hex("#6e4c30"); var barkD = Hex("#4a3220"); var leaf = Hex("#4f8f3a"); var leafL = Hex("#78b04c"); var moss = Hex("#6a8f3a");
        using var _ = k.At(V(0, 0, 0), 0, 1.0f);
        if (GrimFig) { GTreant(k, team, L); return; }
        float lh = 0.3f; var hip = V(0, lh, 0);
        using var upper = k.Group(Rg.Upper, hip, lh);
        foreach (float sx in Sides)
        {
            using var lg = k.Group(Rg.Leg, hip, lh); using var lp = k.Part(sx < 0 ? Rg.LegL : Rg.LegR, V(sx * 0.08f, lh, 0));
            s.Rod(V(sx * 0.08f, lh + 0.04f, 0), V(sx * 0.13f, 0.05f, 0.02f), 0.075f, 0.06f, bark, 6);
            for (int q = 0; q < 3; q++) { float a = (q - 1) * 0.8f; s.Rod(V(sx * 0.13f, 0.06f, 0.02f), V(sx * 0.13f + Mathf.Sin(a) * 0.13f, 0.0f, 0.02f + Mathf.Cos(a) * 0.12f), 0.035f, 0.01f, barkD, 4); }
        }
        // the trunk, grooved, with a face in it
        s.Frustum(V(0, lh - 0.06f, 0), 0.17f, 0.13f, 0.6f, 8, bark, 0, barkD);
        for (int q = 0; q < 6; q++) { float a = q * Mathf.Tau / 6 + 0.3f; s.Box(V(Mathf.Cos(a) * 0.15f, lh + 0.24f, Mathf.Sin(a) * 0.15f), V(0.025f, 0.46f, 0.025f), barkD); }
        s.Blob(V(0.1f, lh + 0.12f, 0.1f), V(0.07f, 0.05f, 0.05f), moss, 5, 3, 0.2f, 3);
        s.Frustum(V(0, lh + 0.08f, 0), 0.172f, 0.165f, 0.055f, 9, team, 0, null, 1, 0);
        s.Rod(V(0.12f, lh + 0.14f, 0.09f), V(0.2f, lh - 0.04f, 0.12f), 0.025f, 0.008f, team, 3);
        using (k.Part(Rg.Head, V(0, lh + 0.5f, 0.1f)))
        {
            s.Box(V(0, lh + 0.44f, 0.135f), V(0.2f, 0.035f, 0.05f), barkD);
            foreach (float sx in Sides) k.G.Blob(V(sx * 0.05f, lh + 0.4f, 0.15f), V(0.022f, 0.018f, 0.012f), Hex("#ffd84a"), 4, 2, 0, 4);
            s.Box(V(0, lh + 0.29f, 0.14f), V(0.08f, 0.03f, 0.02f), Pal.Dark);
            // the crown: boughs and leaves
            foreach (var (x, z) in new[] { (-0.08f, 0.02f), (0.09f, -0.03f), (0f, -0.08f) }) s.Rod(V(x * 0.5f, lh + 0.5f, z * 0.5f), V(x * 1.8f, lh + 0.78f, z * 1.8f), 0.04f, 0.02f, bark, 4);
            var crown = new[] { V(0, 0.92f, -0.02f), V(-0.17f, 0.84f, 0.02f), V(0.17f, 0.85f, -0.02f), V(0, 0.84f, -0.18f), V(0.02f, 0.86f, 0.14f), V(-0.1f, 1.0f, -0.06f), V(0.1f, 0.98f, 0.04f) };
            for (int q = 0; q < crown.Length; q++) s.Blob(crown[q] + V(0, lh - 0.3f, 0), V(0.14f, 0.11f, 0.14f) * (q == 0 ? 1.25f : 1), q % 2 == 0 ? leaf : leafL, 6, 3, 0.2f, 20 + q);
        }
        // the bough arms, with twig fingers and a leaf or two
        foreach (float sx in Sides)
        {
            var sh = V(sx * 0.13f, lh + 0.42f, 0); var el = V(sx * 0.3f, lh + 0.26f, 0.06f); var hd = V(sx * 0.33f, lh + 0.04f, 0.14f);
            using var arm = k.Part(sx > 0 ? Rg.ArmR : Rg.ArmL, sh);
            s.Rod(sh, el, 0.055f, 0.045f, bark, 5); s.Rod(el, hd, 0.045f, 0.03f, bark, 5);
            for (int q = 0; q < 3; q++) s.Rod(hd, hd + V(sx * (0.02f + 0.03f * q), -0.1f + 0.02f * q, 0.04f * (q - 1)), 0.018f, 0, barkD, 3);
            s.Rod(el, el + V(sx * 0.08f, 0.14f, -0.02f), 0.02f, 0.008f, bark, 3);
            s.Blob(el + V(sx * 0.09f, 0.17f, -0.02f), V(0.06f, 0.05f, 0.06f), leafL, 5, 3, 0.2f, 30 + (int)sx);
        }
    }

    /// The dwarves' Rune Golem: a giant of hewn stone, bronze-banded, its runes glowing.
    static void RuneGolem(Kit k, Color team, RaceLook L)
    {
        var s = k.S; var stone = Hex("#8e8c86"); var stoneD = Hex("#64625e"); var bronze = Hex("#c08a3a"); var rune = Hex("#6fe6ff");
        using var _ = k.At(V(0, 0, 0), 0, 1.12f);
        if (GrimFig) { GRuneGolem(k, team, L); return; }
        float lh = 0.26f; var hip = V(0, lh, 0);
        using var upper = k.Group(Rg.Upper, hip, lh);
        foreach (float sx in Sides)
        {
            using var lg = k.Group(Rg.Leg, hip, lh); using var lp = k.Part(sx < 0 ? Rg.LegL : Rg.LegR, V(sx * 0.1f, lh, 0));
            s.BoxB(V(sx * 0.1f, 0.0f, 0.01f), V(0.15f, 0.08f, 0.2f), stoneD);
            s.BoxB(V(sx * 0.1f, 0.06f, 0), V(0.13f, lh - 0.04f, 0.14f), stone, 1.1f, 1.1f);
            s.Box(V(sx * 0.1f, lh * 0.6f, 0), V(0.145f, 0.03f, 0.155f), bronze);
            k.G.Rod(V(sx * 0.1f, 0.1f, 0.072f), V(sx * 0.1f, lh * 0.5f, 0.072f), 0.008f, rune, 3);
        }
        s.BoxB(V(0, lh - 0.02f, 0), V(0.3f, 0.08f, 0.2f), stoneD);
        s.Box(V(0, lh + 0.03f, 0), V(0.32f, 0.04f, 0.22f), bronze);
        s.Box(V(0, lh - 0.06f, 0.115f), V(0.14f, 0.16f, 0.02f), team, 0.8f, 1);
        // the trunk: a block wider at the shoulders, with a rune carved in its breast
        s.BoxB(V(0, lh + 0.05f, 0), V(0.34f, 0.34f, 0.24f), stone, 1.3f, 1.05f, Pal.Lt(stone, 0.1f));
        var ch = V(0, lh + 0.24f, 0.123f);
        k.G.Rod(ch + V(0, -0.11f, 0), ch + V(0, 0.11f, 0), 0.009f, rune, 3);
        foreach (float sx in Sides) { k.G.Rod(ch + V(0, 0.07f, 0), ch + V(sx * 0.08f, 0.0f, 0), 0.008f, rune, 3); k.G.Rod(ch + V(0, -0.05f, 0), ch + V(sx * 0.08f, -0.11f, 0), 0.008f, rune, 3); }
        foreach (float sx in Sides) s.Blob(V(sx * 0.24f, lh + 0.38f, 0), V(0.11f, 0.09f, 0.12f), stoneD, 6, 3, 0.15f, 3 + (int)sx);
        // a squat head sunk between the shoulders, its brow banded, its beard of stone
        using (k.Part(Rg.Head, V(0, lh + 0.39f, 0.04f)))
        {
            s.BoxB(V(0, lh + 0.36f, 0.05f), V(0.15f, 0.14f, 0.14f), stone, 0.9f, 0.9f);
            s.Box(V(0, lh + 0.47f, 0.05f), V(0.165f, 0.03f, 0.155f), bronze);
            k.G.Box(V(0, lh + 0.43f, 0.122f), V(0.1f, 0.018f, 0.01f), rune);
            s.Frustum(V(0, lh + 0.2f, 0.13f), 0.015f, 0.08f, 0.17f, 4, stoneD, Mathf.Pi / 4);
        }
        // fists like boulders
        foreach (float sx in Sides)
        {
            var sh = V(sx * 0.23f, lh + 0.33f, 0); var hd = V(sx * 0.29f, lh + 0.0f, 0.06f);
            using var arm = k.Part(sx > 0 ? Rg.ArmR : Rg.ArmL, sh);
            s.Rod(sh, sh + V(sx * 0.03f, -0.14f, 0.02f), 0.06f, 0.055f, stoneD, 5);
            s.Box(hd + V(0, 0.1f, 0), V(0.12f, 0.2f, 0.12f), stone, 1.1f, 1.1f);
            s.Box(hd + V(0, 0.17f, 0), V(0.13f, 0.03f, 0.13f), bronze);
            s.Box(hd + V(0, -0.04f, 0.01f), V(0.15f, 0.12f, 0.15f), stoneD);
            k.G.Rod(hd + V(sx * 0.061f, 0.02f, 0), hd + V(sx * 0.061f, 0.14f, 0), 0.008f, rune, 3);
        }
    }

    /// The orcs' War Troll: a great hunched grey-green troll with a spiked club, a loincloth and armband in the owner's colour.
    static void WarTroll(Kit k, Color team, RaceLook L)
    {
        var s = k.S; var skin = Hex("#7f9a86"); var skinD = Hex("#5e7566"); var belly = Hex("#a3b49a"); var hair = Hex("#2e3230");
        using var _ = k.At(V(0, 0, 0), 0, 1.05f);
        if (GrimFig) { GWarTroll(k, team, L); return; }
        float lh = 0.28f; var hip = V(0, lh, 0);
        using var upper = k.Group(Rg.Upper, hip, lh);
        foreach (float sx in Sides)
        {
            using var lg = k.Group(Rg.Leg, hip, lh); using var lp = k.Part(sx < 0 ? Rg.LegL : Rg.LegR, V(sx * 0.11f, lh, 0));
            var kn = V(sx * 0.16f, lh * 0.5f, 0.05f);
            s.Rod(V(sx * 0.1f, lh + 0.02f, 0), kn, 0.08f, 0.065f, skin, 6); s.Rod(kn, V(sx * 0.15f, 0.04f, 0.0f), 0.065f, 0.055f, skin, 6);
            s.BoxB(V(sx * 0.15f, 0, 0.03f), V(0.12f, 0.05f, 0.17f), skinD);
        }
        s.Box(V(0, lh - 0.04f, 0.13f), V(0.18f, 0.2f, 0.02f), team, 0.8f, 1);
        s.Frustum(V(0, lh - 0.02f, 0), 0.17f, 0.17f, 0.05f, 8, L.leather, 0, null, 1, 0);
        // the hunched body: belly, chest and a hump over the shoulders
        s.Blob(V(0, lh + 0.18f, 0.03f), V(0.2f, 0.2f, 0.16f), skin, 8, 4, 0.05f, 1);
        s.Blob(V(0, lh + 0.13f, 0.1f), V(0.15f, 0.14f, 0.1f), belly, 7, 3, 0.05f, 2);
        s.Blob(V(0, lh + 0.34f, 0.04f), V(0.23f, 0.15f, 0.17f), skin, 8, 4, 0.06f, 3);
        s.Blob(V(0, lh + 0.4f, -0.06f), V(0.15f, 0.11f, 0.12f), skinD, 6, 3, 0.1f, 4);
        for (int q = 0; q < 4; q++) s.Rod(V(0, lh + 0.46f - q * 0.06f, -0.12f - q * 0.02f), V(0, lh + 0.52f - q * 0.07f, -0.2f - q * 0.02f), 0.025f, 0, hair, 3);
        // the head, low and thrust forward: long nose, tusks, ears, yellow eyes
        var hc = V(0, lh + 0.4f, 0.2f);
        using (k.Part(Rg.Head, V(0, lh + 0.38f, 0.12f)))
        {
            s.Blob(hc, V(0.09f, 0.085f, 0.09f), skin, 7, 4, 0.05f, 5);
            s.Box(hc + V(0, 0.045f, 0.065f), V(0.15f, 0.03f, 0.05f), skinD);
            s.Rod(hc + V(0, 0.0f, 0.07f), hc + V(0, -0.06f, 0.17f), 0.035f, 0.02f, skinD, 5);
            s.Box(hc + V(0, -0.06f, 0.05f), V(0.13f, 0.05f, 0.1f), skinD);
            foreach (float sx in Sides)
            {
                s.Rod(hc + V(sx * 0.05f, -0.06f, 0.09f), hc + V(sx * 0.07f, 0.0f, 0.12f), 0.018f, 0, Pal.Ivory, 4);
                s.Rod(hc + V(sx * 0.08f, 0.02f, 0), hc + V(sx * 0.19f, 0.06f, -0.05f), 0.035f, 0, skin, 4);
                k.G.Blob(hc + V(sx * 0.04f, 0.02f, 0.085f), V(0.014f, 0.011f, 0.01f), Hex("#ffd84a"), 4, 2, 0, 6);
            }
            s.Blob(hc + V(0, 0.07f, -0.03f), V(0.06f, 0.04f, 0.07f), hair, 5, 3, 0.2f, 7);
        }
        // long arms; the right swings a spiked club, the left bears the armband
        foreach (float sx in Sides)
        {
            var sh = V(sx * 0.22f, lh + 0.38f, 0.04f); var el = V(sx * 0.31f, lh + 0.16f, 0.1f); var hd = V(sx * 0.3f, lh - 0.06f, 0.17f);
            using var arm = k.Part(sx > 0 ? Rg.ArmR : Rg.ArmL, sh);
            s.Rod(sh, el, 0.075f, 0.06f, skin, 6); s.Rod(el, hd, 0.06f, 0.055f, skin, 6); s.Blob(hd, V(0.07f, 0.065f, 0.07f), skinD, 6, 3, 0.05f, 8);
            if (sx < 0) s.Rod(sh.Lerp(el, 0.45f), sh.Lerp(el, 0.7f), 0.082f, 0.072f, team, 6);
            else
            {
                s.Rod(sh.Lerp(el, 0.45f), sh.Lerp(el, 0.6f), 0.082f, 0.076f, L.leather, 6);
                using (k.Rot(hd, 18, 0, -28))
                {
                    s.Rod(V(0, -0.08f, 0), V(0, 0.3f, 0), 0.03f, 0.05f, L.wood, 5); s.Rod(V(0, 0.3f, 0), V(0, 0.62f, 0), 0.06f, 0.095f, Pal.Dk(L.wood, 0.85f), 6);
                    for (int q = 0; q < 7; q++) { float a = q * 2.3f, yy = 0.36f + 0.04f * q; s.Rod(V(Mathf.Cos(a) * 0.06f, yy, Mathf.Sin(a) * 0.06f), V(Mathf.Cos(a) * 0.15f, yy + 0.02f, Mathf.Sin(a) * 0.15f), 0.022f, 0, L.metal, 4); }
                }
            }
        }
    }

    /// The dark elves' Cave Spider: a great black spider with a rider in its saddle.
    static float CaveSpider(Kit k, Color team)
    {
        if (GrimFig) return GCaveSpider(k, team);
        var s = k.S; var body = Hex("#2a2433"); var bodyL = Hex("#3e3550"); var mark = Hex("#8a3ac0"); var leg = Hex("#231e2b");
        float y = 0.3f;
        var mid = V(0, y, 0);
        using var beast = k.Group(Rg.Beast, mid, y);
        s.Blob(V(0, y + 0.06f, -0.24f), V(0.2f, 0.17f, 0.24f), body, 8, 5, 0.04f, 1, bodyL);
        for (int q = 0; q < 3; q++) s.Box(V(0, y + 0.2f - q * 0.015f, -0.16f - q * 0.08f), V(0.12f - q * 0.025f, 0.03f, 0.04f), q == 1 ? team : mark);
        s.Blob(V(0, y, 0.08f), V(0.13f, 0.1f, 0.14f), body, 7, 4, 0.04f, 2, bodyL);
        s.Blob(V(0, y + 0.0f, 0.22f), V(0.075f, 0.065f, 0.06f), body, 6, 3, 0, 3);
        foreach (float sx in Sides)
        {
            s.Rod(V(sx * 0.03f, y - 0.04f, 0.26f), V(sx * 0.025f, y - 0.13f, 0.3f), 0.02f, 0, Pal.Ivory, 4);
            for (int q = 0; q < 2; q++) k.G.Blob(V(sx * (0.025f + 0.025f * q), y + 0.03f + 0.015f * q, 0.27f - 0.01f * q), V(0.015f, 0.015f, 0.01f), Hex("#ff3a5a"), 4, 2, 0, 4 + q);
        }
        // eight legs: high knees, feet spread wide
        foreach (float sx in Sides) for (int i = 0; i < 4; i++)
        {
            float z0 = 0.15f - i * 0.07f, spread = (i - 1.5f);
            var root = V(sx * 0.1f, y, z0); var knee = V(sx * 0.3f, y + 0.24f - Mathf.Abs(spread) * 0.03f, z0 + spread * -0.1f); var foot = V(sx * 0.46f, 0.01f, z0 + spread * -0.2f);
            using var lg = k.Group(Rg.BeastLeg, mid, y);
            using var lp = k.Part(i < 2 ? (sx < 0 ? Rg.LegFL : Rg.LegFR) : (sx < 0 ? Rg.LegHL : Rg.LegHR), root);
            s.Rod(root, knee, 0.03f, 0.024f, leg, 5); s.Rod(knee, foot, 0.024f, 0.01f, leg, 5);
            s.Blob(knee, V(0.03f, 0.03f, 0.03f), bodyL, 4, 2, 0, 9);
        }
        s.Box(V(0, y + 0.1f, 0.06f), V(0.2f, 0.035f, 0.2f), team);
        return y + 0.12f;
    }

    /// The halflings' war badger, broad and low, black and grey with a white-striped face.
    static float Badger(Kit k, Color team)
    {
        if (GrimFig) return GBadger(k, team);
        var s = k.S; var col = Hex("#6e6c72"); var dark = Hex("#26262c"); var white = Hex("#ecebe6");
        float y = 0.27f, len = 0.29f, gir = 0.17f;
        var mid = V(0, y, 0);
        using var beast = k.Group(Rg.Beast, mid, y);
        s.Blob(V(0, y, 0), V(gir, gir * 0.9f, len), col, 8, 4, 0.08f, 1, Pal.Lt(col, 0.15f));
        s.Blob(V(0, y - 0.05f, 0.02f), V(gir * 0.85f, gir * 0.6f, len * 0.9f), dark, 7, 3, 0.05f, 2);
        Legs4(k, y, len, gir, 0.05f, dark, dark, 0.7f, 2.0f, 0.66f);
        foreach (float sx in Sides) for (int q = -1; q <= 1; q++) s.Rod(V(sx * gir * 0.72f + q * 0.02f, 0.03f, len * 0.66f + 0.07f), V(sx * gir * 0.72f + q * 0.022f, 0.0f, len * 0.66f + 0.12f), 0.01f, 0, Pal.Ivory, 3);
        var chest = V(0, y + 0.02f, len * 0.75f);
        using (k.Part(Rg.Neck, chest))
        {
            var hd = V(0, y + 0.02f, len + 0.1f);
            s.Rod(chest, hd, 0.11f, 0.085f, col, 6);
            s.Rod(hd, hd + V(0, -0.05f, 0.16f), 0.08f, 0.025f, white, 6);
            foreach (float sx in Sides)
            {
                s.Rod(hd + V(sx * 0.045f, 0.035f, -0.04f), hd + V(sx * 0.03f, -0.025f, 0.13f), 0.03f, 0.012f, dark, 4);
                s.Blob(hd + V(sx * 0.07f, 0.06f, -0.05f), V(0.025f, 0.025f, 0.015f), white, 4, 2, 0, 3);
                s.Blob(hd + V(sx * 0.035f, 0.025f, 0.06f), V(0.012f, 0.012f, 0.01f), Pal.Dark, 4, 2, 0, 4);
            }
            s.Blob(hd + V(0, -0.05f, 0.165f), V(0.022f, 0.018f, 0.015f), Pal.Dark, 4, 2, 0, 5);
        }
        using (k.Part(Rg.Tail, V(0, y + 0.02f, -len))) s.Rod(V(0, y + 0.02f, -len), V(0, y - 0.02f, -len - 0.1f), 0.04f, 0.015f, col, 4);
        s.Box(V(0, y + gir * 0.88f, 0), V(gir * 2.0f, 0.03f, len * 0.8f), team);
        return y + gir * 0.9f;
    }

    /// The lizardfolk's Bog Hydra: a heavy swamp beast on four short legs, three snake necks rising from its shoulders.
    static void BogHydra(Kit k, Color team, RaceLook L)
    {
        var s = k.S; var col = Hex("#4f7a4a"); var colD = Hex("#38583a"); var belly = Hex("#c9c48a"); var spine = Hex("#e8a020");
        using var _ = k.At(V(0, 0, -0.05f), 0, 1.0f);
        if (GrimFig) { GBogHydra(k, team, L); return; }
        float y = 0.3f, len = 0.3f, gir = 0.22f;
        var mid = V(0, y, 0);
        using var beast = k.Group(Rg.Beast, mid, y);
        s.Blob(V(0, y, 0), V(gir, gir * 0.85f, len), col, 8, 5, 0.06f, 1, colD);
        s.Blob(V(0, y - 0.08f, 0.02f), V(gir * 0.85f, gir * 0.55f, len * 0.9f), belly, 7, 3, 0.04f, 2);
        Legs4(k, y, len, gir, 0.06f, col, colD, 0.78f, 1.8f, 0.6f);
        for (int q = 0; q < 5; q++) s.Tri2(V(0, y + gir * 0.82f, len * (0.6f - 0.3f * q)), V(0, y + gir * 0.82f + 0.09f, len * (0.45f - 0.3f * q)), V(0, y + gir * 0.8f, len * (0.3f - 0.3f * q)), spine);
        s.Box(V(0, y + gir * 0.78f, 0.02f), V(gir * 1.6f, 0.03f, len * 0.5f), team, 0.9f, 1);
        using (k.Part(Rg.Tail, V(0, y, -len * 0.9f))) { var t1 = V(0.06f, y * 0.5f, -len - 0.2f); s.Rod(V(0, y, -len * 0.8f), t1, gir * 0.6f, 0.06f, col, 6); s.Rod(t1, t1 + V(0.14f, -y * 0.4f, -0.14f), 0.06f, 0.01f, col, 5); }
        // three necks, the middle one tallest, each with a snake's head and a frill in the owner's colour
        using var neck = k.Part(Rg.Neck, V(0, y + 0.1f, len * 0.7f));
        foreach (int i in new[] { -1, 0, 1 })
        {
            float hgt = i == 0 ? 0.92f : 0.74f;
            var p0 = V(i * 0.1f, y + 0.08f, len * 0.7f); var p1 = V(i * 0.2f, y + 0.3f, len + 0.02f); var p2 = V(i * 0.26f, hgt - 0.08f, len + 0.06f - Mathf.Abs(i) * 0.02f); var hd = V(i * 0.26f, hgt, len + 0.12f);
            s.Rod(p0, p1, 0.08f, 0.065f, col, 6); s.Rod(p1, p2, 0.065f, 0.05f, col, 6); s.Rod(p2, hd, 0.05f, 0.048f, col, 6);
            s.Rod(p1 + V(0, -0.02f, 0.04f), p2 + V(0, -0.01f, 0.035f), 0.04f, 0.03f, belly, 4);
            s.Blob(hd, V(0.058f, 0.05f, 0.07f), col, 6, 3, 0, 3 + i);
            s.Rod(hd + V(0, 0.0f, 0.04f), hd + V(0, -0.015f, 0.15f), 0.045f, 0.025f, col, 5);
            s.Rod(hd + V(0, -0.04f, 0.04f), hd + V(0, -0.07f, 0.13f), 0.03f, 0.015f, belly, 4);
            foreach (float sx in Sides)
            {
                k.G.Blob(hd + V(sx * 0.038f, 0.025f, 0.05f), V(0.013f, 0.012f, 0.01f), Hex("#ffd84a"), 4, 2, 0, 5);
                s.Tri2(hd + V(sx * 0.03f, 0.02f, -0.02f), hd + V(sx * 0.13f, 0.08f, -0.08f), hd + V(sx * 0.05f, -0.05f, -0.06f), team);
            }
            s.Rod(hd + V(0, -0.03f, 0.13f), hd + V(0, -0.08f, 0.16f), 0.008f, Hex("#c4364a"), 3);
        }
    }

    /// The drakkull's Ember Wyrmling: a small red drake on all fours, wings half spread, fire in its throat.
    static void EmberWyrmling(Kit k, Color team, RaceLook L)
    {
        var s = k.S; var col = Hex("#b8442a"); var colD = Hex("#7a2a1c"); var belly = Hex("#f0c070"); var horn = Hex("#e8dcc0"); var fire = Hex("#ff7a1a");
        using var _ = k.At(V(0, 0, -0.04f), 0, 1.0f);
        if (GrimFig) { GEmberWyrmling(k, team, L); return; }
        float y = 0.34f, len = 0.24f, gir = 0.12f;
        var mid = V(0, y, 0);
        using var beast = k.Group(Rg.Beast, mid, y);
        s.Blob(V(0, y, 0), V(gir, gir * 1.05f, len), col, 7, 4, 0.04f, 1, colD);
        s.Blob(V(0, y - gir * 0.35f, 0.02f), V(gir * 0.8f, gir * 0.75f, len * 0.9f), belly, 6, 3, 0, 2);
        for (int q = 0; q < 4; q++) k.G.Blob(V((q % 2 == 0 ? 1 : -1) * 0.05f, y - 0.07f, len * (0.5f - 0.3f * q)), V(0.02f, 0.012f, 0.03f), Hex("#ffa040"), 4, 2, 0, 3 + q);
        Legs4(k, y, len, gir, 0.04f, col, colD, 0.75f, 2.0f, 0.62f);
        for (int q = 0; q < 4; q++) s.Frustum(V(0, y + gir * 0.95f, len * (0.6f - 0.35f * q)), 0.022f, 0, 0.06f, 4, horn);
        // the neck rearing up, the head with its horns and the fire at its jaws
        var chest = V(0, y + 0.04f, len * 0.75f); var n1 = V(0, y + 0.22f, len + 0.08f); var hd = V(0, y + 0.32f, len + 0.18f);
        var mouth = hd + V(0, -0.05f, 0.2f);
        using (k.Part(Rg.Neck, chest))
        {
            s.Rod(chest, n1, 0.075f, 0.06f, col, 5); s.Rod(n1, hd, 0.06f, 0.055f, col, 5);
            s.Blob(hd, V(0.065f, 0.06f, 0.075f), col, 6, 3, 0, 4);
            s.Rod(hd + V(0, 0.0f, 0.04f), hd + V(0, -0.03f, 0.19f), 0.05f, 0.03f, col, 5);
            s.Rod(hd + V(0, -0.045f, 0.03f), hd + V(0, -0.075f, 0.16f), 0.035f, 0.02f, belly, 4);
            foreach (float sx in Sides)
            {
                s.Rod(hd + V(sx * 0.04f, 0.04f, -0.02f), hd + V(sx * 0.08f, 0.13f, -0.15f), 0.022f, 0, horn, 4);
                k.G.Blob(hd + V(sx * 0.045f, 0.02f, 0.06f), V(0.016f, 0.014f, 0.012f), Hex("#ffe23a"), 4, 2, 0, 5);
            }
            k.G.Blob(mouth, V(0.04f, 0.035f, 0.05f), fire, 5, 3, 0.2f, 6);
            k.G.Frustum(mouth + V(0, -0.01f, 0.02f), 0.03f, 0, 0.1f, 5, Hex("#ffd84a"));
            Shoots(k, 5, "spell", mouth + V(0, 0, 0.05f), false, fire);
        }
        // the wings, half spread, the owner's colour in their membranes
        foreach (float sx in Sides)
        {
            using var wg = k.Part(sx < 0 ? Rg.WingL : Rg.WingR, V(sx * gir * 0.6f, y + gir * 0.8f, 0.05f));
            Vector3 a = V(sx * gir * 0.6f, y + gir * 0.8f, len * 0.3f), b = V(sx * 0.32f, y + 0.34f, -0.02f), c = V(sx * 0.48f, y + 0.24f, -0.1f), d = V(sx * 0.3f, y + 0.05f, -len * 0.9f), e = V(sx * gir * 0.5f, y + gir * 0.6f, -len * 0.5f);
            s.Rod(a, b, 0.022f, 0.016f, col, 4); s.Rod(b, c, 0.016f, 0.01f, col, 4);
            s.Tri2(a, b, d, team); s.Tri2(b, c, d, Pal.Dk(team, 0.85f)); s.Tri2(a, d, e, Pal.Dk(team, 0.8f));
        }
        using (k.Part(Rg.Tail, V(0, y, -len * 0.85f)))
        {
            var t1 = V(0, y - 0.1f, -len - 0.2f); s.Rod(V(0, y, -len * 0.8f), t1, gir * 0.6f, 0.035f, col, 5); s.Rod(t1, t1 + V(0.1f, -0.12f, -0.14f), 0.035f, 0.01f, col, 4);
            k.G.Blob(t1 + V(0.11f, -0.12f, -0.15f), V(0.03f, 0.04f, 0.03f), fire, 4, 3, 0.2f, 7);
        }
    }

    /// The sea elves' Tide Serpent, coiled through the water (the waterline at y = 0, the head toward +Z).
    static void TideSerpent(Kit k, Color team)
    {
        var s = k.S; var col = Hex("#2f8a8f"); var colD = Hex("#1f5a66"); var belly = Hex("#d6e6c0"); var foam = Hex("#e6f4f6");
        // the coils, each an arch out of the water and back, smaller toward the tail
        for (int c = 0; c < 3; c++)
        {
            float zc = -0.56f + c * 0.3f, r = 0.15f + 0.02f * c, th = 0.06f + 0.014f * c, x = (c % 2 == 0 ? 0.05f : -0.05f);
            Vector3 prev = default;
            for (int q = 0; q <= 6; q++)
            {
                float a = Mathf.Pi * q / 6;
                var p = V(x, -0.04f + Mathf.Sin(a) * (r + 0.05f), zc - Mathf.Cos(a) * r);
                if (q > 0) s.Rod(prev, p, th, th, q % 2 == 0 ? col : colD, 6);
                prev = p;
            }
            s.Tri2(V(x, r + 0.02f, zc - 0.07f), V(x, r + 0.16f, zc - 0.02f), V(x, r + 0.04f, zc + 0.07f), c == 1 ? team : Pal.Lt(team, 0.2f));
            foreach (float e in Sides) s.Disc(V(x, 0.005f, zc + e * r), th * 1.6f, 7, foam);
        }
        s.Tri2(V(0.05f, 0.0f, -0.74f), V(0.05f, 0.14f, -0.86f), V(0.05f, -0.02f, -0.9f), team);
        // the neck rising from the sea, the crest along it in the owner's colour
        using var neck = k.Part(Rg.Neck, V(0, 0, 0.32f));
        var pts = new[] { V(0, -0.05f, 0.3f), V(0, 0.28f, 0.4f), V(0, 0.58f, 0.42f), V(0, 0.8f, 0.5f) };
        for (int q = 0; q < 3; q++) s.Rod(pts[q], pts[q + 1], 0.1f - q * 0.015f, 0.085f - q * 0.015f, col, 7);
        for (int q = 0; q < 3; q++) s.Rod(pts[q] + V(0, 0, 0.06f), pts[q + 1] + V(0, 0, 0.05f), 0.06f - q * 0.01f, 0.05f - q * 0.01f, belly, 4);
        s.Disc(V(0, 0.005f, 0.32f), 0.16f, 8, foam);
        for (int q = 0; q < 5; q++) { var p = pts[0].Lerp(pts[3], 0.15f + q * 0.18f); s.Tri2(p + V(0, 0.04f, -0.07f), p + V(0, 0.16f, -0.18f), p + V(0, -0.08f, -0.09f), team); }
        var hd = pts[3] + V(0, 0.04f, 0.04f);
        s.Blob(hd, V(0.08f, 0.07f, 0.1f), col, 7, 4, 0.03f, 1);
        s.Rod(hd + V(0, 0.0f, 0.06f), hd + V(0, -0.02f, 0.24f), 0.065f, 0.03f, col, 6);
        s.Rod(hd + V(0, -0.06f, 0.04f), hd + V(0, -0.1f, 0.2f), 0.04f, 0.02f, belly, 5);
        foreach (float sx in Sides)
        {
            s.Rod(hd + V(sx * 0.05f, -0.03f, 0.12f), hd + V(sx * 0.04f, -0.08f, 0.13f), 0.01f, 0, Pal.Ivory, 3);
            k.G.Blob(hd + V(sx * 0.055f, 0.035f, 0.07f), V(0.018f, 0.015f, 0.014f), Hex("#9ff3ff"), 4, 2, 0, 2);
            s.Tri2(hd + V(sx * 0.06f, 0.02f, -0.02f), hd + V(sx * 0.2f, 0.12f, -0.12f), hd + V(sx * 0.08f, -0.06f, -0.08f), team);
        }
        s.Tri2(hd + V(0, 0.06f, 0.06f), hd + V(0, 0.22f, -0.1f), hd + V(0, 0.05f, -0.12f), Pal.Gold);
    }

    /// The Ashari's Djinn (what hovers; its base is built by Get): a blue-violet spirit, a man's body above, smoke below.
    static void Djinn(Kit k, Color team, RaceLook L)
    {
        if (GrimFig) { GDjinn(k, team, L); return; }
        var s = k.S; var skin = Hex("#6a66d8"); var skinL = Hex("#8f8cf0"); var smoke = Hex("#a49ae8"); var smokeL = Hex("#c9c0f4"); var gold = Pal.Gold; var spell = Hex("#c07aff");
        using var _ = k.At(V(0, 0.02f, 0), 0, 1.0f);
        using var flyer = k.Group(Rg.Flyer, V(0, 0.8f, 0), 0.8f);
        // the smoke tail, curling down toward the ground
        int n = 7;
        for (int q = 0; q < n; q++)
        {
            float t = q / (float)(n - 1);
            var c = V(Mathf.Sin(t * 3.2f) * 0.07f * t, 0.66f - t * 0.44f, -0.03f - t * 0.1f);
            s.Blob(c, V(0.15f - 0.11f * t, 0.085f, 0.13f - 0.09f * t), q % 2 == 0 ? smoke : smokeL, 6, 3, 0.15f, 1 + q);
        }
        k.G.Blob(V(0.07f, 0.2f, -0.13f), V(0.035f, 0.03f, 0.035f), smokeL, 4, 2, 0, 9);
        // the body: broad shoulders, a sash in the owner's colour, gold at the wrists
        s.BoxB(V(0, 0.68f, 0), V(0.22f, 0.3f, 0.15f), skin, 1.35f, 1.1f, skinL);
        s.Frustum(V(0, 0.66f, 0), 0.13f, 0.13f, 0.06f, 8, team, 0, null, 1, 0);
        s.Rod(V(-0.1f, 0.94f, 0.08f), V(0.08f, 0.71f, 0.08f), 0.025f, team, 4);
        s.Box(V(0, 0.84f, 0.078f), V(0.12f, 0.08f, 0.01f), skinL);
        // the head: a turban with a jewel, a pointed beard, glowing eyes
        var hc = V(0, 1.07f, 0.01f);
        using (k.Part(Rg.Head, V(0, 0.98f, 0)))
        {
            s.Blob(hc, V(0.075f, 0.082f, 0.075f), skin, 7, 4, 0, 3);
            s.Blob(hc + V(0, 0.07f, -0.01f), V(0.095f, 0.065f, 0.095f), team, 7, 3, 0.08f, 4);
            s.Frustum(hc + V(0, 0.1f, -0.01f), 0.05f, 0, 0.08f, 6, team);
            k.G.Blob(hc + V(0, 0.07f, 0.09f), V(0.018f, 0.022f, 0.012f), Hex("#ff4a8a"), 4, 3, 0, 5);
            s.Frustum(hc + V(0, -0.16f, 0.05f), 0, 0.035f, 0.1f, 5, Hex("#1e1a3a"));
            foreach (float sx in Sides)
            {
                k.G.Blob(hc + V(sx * 0.03f, 0.01f, 0.068f), V(0.014f, 0.01f, 0.008f), Hex("#fff4b0"), 4, 2, 0, 6);
                s.Rod(hc + V(sx * 0.07f, 0, 0), hc + V(sx * 0.11f, 0.04f, -0.03f), 0.018f, 0, skin, 3);
            }
        }
        // the left hand raised with a glow in it; the right thrust forward, casting
        var shL = V(-0.15f, 0.93f, 0); var shR = V(0.15f, 0.93f, 0);
        using (k.Part(Rg.ArmL, shL))
        {
            var el = V(-0.26f, 0.98f, 0.04f); var hd = V(-0.25f, 1.14f, 0.08f);
            s.Rod(shL, el, 0.05f, 0.042f, skin, 5); s.Rod(el, hd, 0.042f, 0.036f, skin, 5); s.Rod(el.Lerp(hd, 0.55f), el.Lerp(hd, 0.85f), 0.045f, gold, 5);
            k.G.Blob(hd + V(0, 0.07f, 0), V(0.05f, 0.05f, 0.05f), spell, 6, 4, 0.1f, 7);
        }
        using (k.Part(Rg.ArmR, shR))
        {
            var el = V(0.24f, 0.82f, 0.1f); var hd = V(0.22f, 0.84f, 0.26f);
            s.Rod(shR, el, 0.05f, 0.042f, skin, 5); s.Rod(el, hd, 0.042f, 0.036f, skin, 5); s.Rod(el.Lerp(hd, 0.55f), el.Lerp(hd, 0.85f), 0.045f, gold, 5);
            s.Blob(hd, V(0.035f, 0.035f, 0.035f), skinL, 5, 3, 0, 8);
            Shoots(k, 5, "spell", hd + V(0, 0, 0.06f), false, spell);
        }
        for (int q = 0; q < 5; q++) { float a = q * 1.3f; k.G.Blob(V(Mathf.Cos(a) * 0.26f, 0.55f + 0.1f * q, Mathf.Sin(a) * 0.22f), V(0.015f, 0.015f, 0.015f), spell, 4, 2, 0, 10 + q); }
    }

    /// The Barrowed's Bone Colossus: a hunched giant of bones, skulls set in its shoulders, a tattered cloth of the owner's colour.
    static void BoneColossus(Kit k, Color team, RaceLook L)
    {
        var s = k.S; var bone = Hex("#e6dfc8"); var boneD = Hex("#b8ae94"); var dark = Hex("#2a2620"); var eye = Hex("#c45aff");
        using var _ = k.At(V(0, 0, 0), 0, 1.05f);
        if (GrimFig) { GBoneColossus(k, team, L); return; }
        float lh = 0.4f; var hip = V(0, lh, 0);
        using var upper = k.Group(Rg.Upper, hip, lh);
        foreach (float sx in Sides)
        {
            using var lg = k.Group(Rg.Leg, hip, lh); using var lp = k.Part(sx < 0 ? Rg.LegL : Rg.LegR, V(sx * 0.12f, lh, 0));
            var kn = V(sx * 0.15f, lh * 0.5f, 0.06f); var ft = V(sx * 0.14f, 0.04f, 0.0f);
            s.Rod(V(sx * 0.1f, lh, 0), kn, 0.04f, 0.03f, bone, 5); s.Blob(kn, V(0.045f, 0.045f, 0.045f), boneD, 5, 3, 0, 1);
            s.Rod(kn, ft, 0.032f, 0.028f, bone, 5); s.Rod(kn + V(sx * 0.03f, 0, 0), ft + V(sx * 0.03f, 0, 0), 0.018f, boneD, 4);
            s.BoxB(V(ft.X, 0, ft.Z + 0.03f), V(0.1f, 0.04f, 0.15f), boneD);
        }
        s.Blob(V(0, lh, 0), V(0.15f, 0.07f, 0.1f), boneD, 6, 3, 0.1f, 2);
        s.Box(V(0, lh - 0.1f, 0.1f), V(0.16f, 0.2f, 0.02f), team, 0.9f, 1);
        // the spine bowed forward and the ribs hung on it
        var sp = new[] { V(0, lh, -0.02f), V(0, lh + 0.14f, -0.04f), V(0, lh + 0.28f, -0.02f), V(0, lh + 0.4f, 0.04f), V(0, lh + 0.48f, 0.12f) };
        for (int q = 0; q < sp.Length - 1; q++) s.Rod(sp[q], sp[q + 1], 0.035f, 0.035f, boneD, 5);
        foreach (var p in sp) s.Blob(p, V(0.045f, 0.03f, 0.045f), bone, 5, 2, 0, 3);
        for (int q = 0; q < 4; q++)
        {
            var b = sp[1].Lerp(sp[4], q / 3.5f); float w = 0.18f - Mathf.Abs(q - 1.5f) * 0.025f;
            foreach (float sx in Sides) { var side = b + V(sx * w, -0.03f, 0.06f); var front = b + V(sx * 0.04f, -0.07f, 0.17f); s.Rod(b, side, 0.016f, bone, 3); s.Rod(side, front, 0.016f, 0.012f, bone, 3); }
        }
        s.Rod(sp[2] + V(0, -0.06f, 0.18f), sp[4] + V(0, -0.1f, 0.18f), 0.02f, boneD, 3);
        using (k.Part(Rg.Cape, sp[3] + V(0, 0, -0.06f))) { s.Box(V(0, lh + 0.2f, -0.12f), V(0.3f, 0.36f, 0.02f), team, 0.8f, 1); for (int q = 0; q < 4; q++) s.Tri2(V(-0.12f + q * 0.08f, lh + 0.02f, -0.12f), V(-0.08f + q * 0.08f, lh + 0.02f, -0.12f), V(-0.1f + q * 0.08f, lh - 0.08f, -0.12f), team); }
        // the shoulders: two skulls set in heaps of bone
        foreach (float sx in Sides)
        {
            var c = V(sx * 0.2f, lh + 0.44f, 0.08f);
            s.Blob(c, V(0.08f, 0.07f, 0.09f), boneD, 6, 3, 0.15f, 4 + (int)sx);
            s.Blob(c + V(sx * 0.02f, 0.05f, 0.04f), V(0.05f, 0.05f, 0.055f), bone, 6, 3, 0, 6);
            foreach (float ex in Sides) s.Blob(c + V(sx * 0.02f + ex * 0.02f, 0.055f, 0.09f), V(0.013f, 0.013f, 0.008f), dark, 4, 2, 0, 7);
        }
        // the head: a great horned skull thrust forward, eyes burning
        var hc = sp[4] + V(0, 0.08f, 0.1f);
        using (k.Part(Rg.Head, sp[4]))
        {
            s.Blob(hc, V(0.085f, 0.085f, 0.09f), bone, 7, 4, 0, 8);
            s.Box(hc + V(0, -0.08f, 0.04f), V(0.1f, 0.05f, 0.09f), boneD);
            for (int q = -2; q <= 2; q++) s.Box(hc + V(q * 0.018f, -0.055f, 0.088f), V(0.012f, 0.02f, 0.01f), Pal.Ivory);
            foreach (float sx in Sides)
            {
                s.Blob(hc + V(sx * 0.035f, 0.01f, 0.075f), V(0.025f, 0.022f, 0.012f), dark, 4, 2, 0, 9);
                k.G.Blob(hc + V(sx * 0.035f, 0.01f, 0.085f), V(0.012f, 0.012f, 0.008f), eye, 4, 2, 0, 10);
                s.Rod(hc + V(sx * 0.07f, 0.05f, -0.02f), hc + V(sx * 0.16f, 0.12f, -0.06f), 0.025f, 0.018f, boneD, 4);
                s.Rod(hc + V(sx * 0.16f, 0.12f, -0.06f), hc + V(sx * 0.15f, 0.22f, 0.0f), 0.018f, 0, boneD, 4);
            }
        }
        // long arms of bone; the right drags a giant's thighbone for a club
        foreach (float sx in Sides)
        {
            var sh = V(sx * 0.2f, lh + 0.4f, 0.06f); var el = V(sx * 0.3f, lh + 0.18f, 0.12f); var hd = V(sx * 0.3f, lh - 0.04f, 0.2f);
            using var arm = k.Part(sx > 0 ? Rg.ArmR : Rg.ArmL, sh);
            s.Rod(sh, el, 0.035f, 0.03f, bone, 5); s.Blob(el, V(0.04f, 0.04f, 0.04f), boneD, 5, 3, 0, 11);
            s.Rod(el, hd, 0.028f, 0.024f, bone, 5); s.Rod(el + V(sx * 0.025f, 0, 0), hd + V(sx * 0.025f, 0, 0), 0.016f, boneD, 4);
            for (int q = 0; q < 3; q++) s.Rod(hd, hd + V(sx * 0.02f * (q - 1), -0.07f, 0.04f), 0.012f, 0, bone, 3);
            if (sx > 0) using (k.Rot(hd, 55, 0, -8))
            {
                s.Rod(V(0, -0.06f, 0), V(0, 0.5f, 0), 0.032f, 0.04f, bone, 5);
                s.Blob(V(0.02f, 0.53f, 0), V(0.075f, 0.06f, 0.06f), bone, 6, 3, 0.1f, 12); s.Blob(V(-0.03f, 0.5f, 0), V(0.05f, 0.05f, 0.05f), boneD, 5, 3, 0.1f, 13);
            }
        }
    }

    /// The humans' Banner Guard: a heavy soldier under a great standard in the owner's colour.
    static void BannerGuard(Kit k, Color team, RaceLook L) =>
        Humanoid(k, team, L, new Opt { armour = L.metal, helm = "plume", weapon = "warbanner", shield = "kite", pauldrons = true, bulk = 1.1f, size = 1.04f });
}
