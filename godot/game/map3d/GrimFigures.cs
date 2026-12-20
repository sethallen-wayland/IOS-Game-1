// Textured models: the troops built life-like. In the textured mood a figure keeps its race, its kit and its moves (the same rig,
// the same pivots for legs, arms, head and cape), but its body is made the way the new towns are: true proportions (a smaller head
// on a neck), legs with thigh, knee, shin and boot, a torso that narrows at the waist, layered armour (mail skirt, breastplate,
// lamed pauldrons, gorget), belts and pouches, arms bent at the elbow with bracers and fists, faces with brow, nose and jaw,
// draped cloaks and robes, and plinths of dark stone. The colours are the race's own, so the texture set dresses them as before
// (GrimTex.Figures). Every other mood builds the figures as they were.
using System;
using Godot;

namespace Meridian.Game.Map3D;

public static partial class Figures
{
    /// Set while a figure is built in a textured mood: the life-like build.
    static bool GrimFig;
    static readonly Color Brass = new("#8a6a2e"), Grime = new("#2a2420");

    /// A lofted body: rings of `n` corners about each centre, each ring an ellipse (radius X across, Y front to back), joined in
    /// bands coloured `col` (one for every band, or one for all). `jit` roughens the rings (cloth, hems).
    static void Loft(MB s, Vector3[] c, Vector2[] r, Color[] col, int n, float jit = 0, int seed = 1, bool capTop = true, bool capBot = false, float rot = 0)
    {
        int m = c.Length; var p = new Vector3[m, n];
        for (int i = 0; i < m; i++)
            for (int j = 0; j < n; j++)
            {
                float a = rot + Mathf.Tau * (j + 0.5f) / n, f = 1 + jit * (MB.Hash(seed, i, j) * 2 - 1);
                p[i, j] = c[i] + new Vector3(Mathf.Cos(a) * r[i].X * f, 0, Mathf.Sin(a) * r[i].Y * f);
            }
        for (int i = 0; i < m - 1; i++)
        {
            var o = (c[i] + c[i + 1]) / 2; var cc = col[Math.Min(i, col.Length - 1)];
            for (int j = 0; j < n; j++) { int j2 = (j + 1) % n; s.Quad(p[i, j], p[i, j2], p[i + 1, j2], p[i + 1, j], cc, o); }
        }
        if (capTop) { var cc = col[col.Length - 1]; for (int j = 0; j < n; j++) s.Tri(c[m - 1], p[m - 1, j], p[m - 1, (j + 1) % n], cc, c[m - 1] - Vector3.Up); }
        if (capBot) for (int j = 0; j < n; j++) s.Tri(c[0], p[0, j], p[0, (j + 1) % n], col[0], c[0] + Vector3.Up);
    }
    static Vector2 E(float x, float z) => new(x, z);

    static bool IsMetal(RaceLook L, Color c) => c == L.metal || c == L.metalD;

    /// The plinth a figure stands on: a bevelled drum of dark dressed stone, a broad band of the realm's colour round its top and a
    /// ring of it let into the slate top (no earth on it: Seth found the old brown soil top muddy).
    static void GBase(Kit k, Color team, float r, int tier, bool civilian, bool hero)
    {
        var s = k.S; int n = civilian ? 6 : 20; float rot = civilian ? Mathf.Pi / 6 : 0;
        var stone = new Color("#46464c"); var slate = new Color("#5c5e66");
        using (new ForceMat(GrimTex.Stonewall))
        {
            s.Frustum(V(0, 0, 0), r * 1.02f, r * 0.98f, 0.035f, n, Pal.Dk(stone, 0.8f), rot);
            s.Frustum(V(0, 0.035f, 0), r * 0.98f, r * 0.95f, 0.025f, n, stone, rot);
        }
        // the realm's colour: a broad band round the top, so a side is told at a glance, and a ring inlaid in the top
        s.Frustum(V(0, 0.06f, 0), r * 0.95f, r * 0.92f, 0.016f, n, team, rot);
        s.Frustum(V(0, 0.06f, 0), r * 0.8f, r * 0.78f, 0.02f, n, Pal.Dk(team, 0.8f), rot, team);
        using (new ForceMat(GrimTex.Stonewall)) s.Frustum(V(0, 0.06f, 0), r * 0.66f, r * 0.64f, 0.024f, n, slate, rot, Pal.Lt(slate, 0.06f));
        if (hero) s.Frustum(V(0, 0, 0), r * 1.1f, r * 1.07f, 0.03f, 20, Brass);
        if (!civilian && tier > 1) for (int q = 0; q < tier; q++) s.Blob(V((q - (tier - 1) / 2f) * 0.08f, 0.05f, r * 0.99f), V(0.026f, 0.026f, 0.014f), Brass, 5, 3, 0, 1);
    }

    /// A face and skull of the race, in place of the old ball (helmets and hair follow as before).
    static void GSkull(Kit k, RaceLook L, Vector3 c, float r)
    {
        var s = k.S; var skin = L.skin; var dk = Pal.Dk(skin, 0.8f);
        // the cranium, a little long front to back, and the jaw under the face
        s.Blob(c + V(0, r * 0.12f, -r * 0.06f), V(r * 0.93f, r * 0.95f, r * 1.04f), skin, 9, 6, 0.02f, 3);
        if (L.snout) return;
        bool orc = L.id == "orcs", dead = L.id == "barrowed";
        s.Blob(c + V(0, -r * 0.42f, r * 0.22f), V(r * (orc ? 0.86f : 0.7f), r * 0.55f, r * 0.72f), skin, 8, 4, 0.03f, 4);
        // brow, cheekbones, nose, the eyes in shadow
        s.Box(c + V(0, r * 0.2f, r * 0.84f), V(r * 1.2f, r * 0.16f, r * 0.2f), Pal.Dk(skin, 0.9f), 0.85f, 0.7f);
        foreach (float sx in Sides)
        {
            s.Blob(c + V(sx * r * 0.36f, r * 0.03f, r * 0.84f), V(r * 0.2f, r * 0.13f, r * 0.08f), dead ? new Color("#141018") : Pal.Dk(skin, 0.6f), 5, 2, 0, 5);
            s.Blob(c + V(sx * r * 0.52f, -r * 0.2f, r * 0.66f), V(r * 0.22f, r * 0.16f, r * 0.2f), skin, 5, 3, 0, 6);
        }
        if (dead) { s.Tri(c + V(-r * 0.1f, -r * 0.05f, r * 1.02f), c + V(r * 0.1f, -r * 0.05f, r * 1.02f), c + V(0, -r * 0.28f, r * 1.0f), new Color("#141018")); return; }
        s.Rod(c + V(0, r * 0.12f, r * 0.92f), c + V(0, -r * 0.22f, r * (orc ? 1.06f : 1.12f)), r * (orc ? 0.2f : 0.13f), r * (orc ? 0.24f : 0.17f), skin, 4);
        s.Box(c + V(0, -r * 0.48f, r * 0.9f), V(r * 0.5f, r * 0.05f, r * 0.08f), Pal.Dk(skin, 0.5f));
        if (!L.ears && !orc) foreach (float sx in Sides) s.Blob(c + V(sx * r * 0.92f, -r * 0.02f, 0), V(r * 0.12f, r * 0.24f, r * 0.17f), dk, 4, 3, 0, 7);
    }

    /// An arm from shoulder to fist, bent at the elbow, with a bracer (or a vambrace and gauntlet).
    static void GArm(Kit k, Vector3 sh, Vector3 hd, float W, Color sleeve, Color cuff, Color hand)
    {
        var s = k.S; var d = hd - sh; float len = d.Length();
        float side = sh.X >= 0 ? 1 : -1;
        if (len < 0.03f) { s.Blob(hd, V(0.03f, 0.034f, 0.032f), hand, 6, 3, 0.05f, 6); return; }
        var elbow = sh + d * 0.5f + V(side * 0.03f, -0.015f, -0.035f) * Mathf.Clamp(len / 0.2f, 0.3f, 1.2f);
        s.Blob(sh, V(0.05f, 0.048f, 0.05f) * W, sleeve, 6, 3, 0, 2);
        s.Rod(sh, elbow, 0.043f * W, 0.034f * W, sleeve, 6);
        s.Blob(elbow, V(0.034f, 0.034f, 0.034f) * W, sleeve, 5, 3, 0, 3);
        var dir = (hd - elbow).Normalized(); var wrist = hd - dir * 0.028f;
        s.Rod(elbow, wrist, 0.033f * W, 0.025f * W, sleeve, 6);
        s.Rod(elbow.Lerp(wrist, 0.4f), wrist + dir * 0.006f, 0.036f * W, 0.03f * W, cuff, 6);
        s.Blob(hd, V(0.03f, 0.033f, 0.032f), hand, 6, 3, 0.05f, 6);
        s.Rod(hd + V(side * 0.01f, 0.012f, 0.02f), hd + V(side * 0.004f, 0.024f, 0.036f), 0.01f, 0.008f, hand, 4);
    }

    /// The legs: thigh, knee, shin, boot (or bare, clawed feet), each one swinging at the hip as before.
    static void GLegs(Kit k, RaceLook L, Opt o, Vector3 hip, float lh, float tw, float td, bool metal)
    {
        var s = k.S; bool scaly = L.snout;
        Color trou = scaly ? L.skin : o.legs == Pal.DWood ? Pal.Dk(L.cloth ?? L.tunic, 0.55f) : o.legs;
        if (o.bare && !scaly) trou = L.id == "barrowed" ? L.skin : Pal.Dk(L.leather, 0.9f);
        Color boot = Pal.Dk(L.leather, 0.8f);
        foreach (float sx in Sides)
        {
            using var lg = k.Group(Rg.Leg, hip, lh); using var lp = k.Part(sx < 0 ? Rg.LegL : Rg.LegR, V(sx * tw * 0.26f, lh, 0));
            var top = V(sx * tw * 0.27f, lh + 0.02f, 0); var knee = V(sx * tw * 0.3f, lh * 0.5f, 0.014f); var ankle = V(sx * tw * 0.3f, lh * 0.11f, -0.004f);
            s.Rod(top, knee, tw * 0.22f, tw * 0.15f, trou, 6);
            s.Blob(knee, V(tw * 0.15f, tw * 0.15f, tw * 0.15f), trou, 5, 3, 0, 2);
            s.Rod(knee, ankle, tw * 0.15f, tw * 0.1f, trou, 6);
            if (metal) { s.Blob(knee + V(0, 0, 0.02f), V(tw * 0.15f, tw * 0.13f, tw * 0.1f), L.metal, 5, 3, 0, 3); s.Rod(knee.Lerp(ankle, 0.15f) + V(0, 0, 0.012f), ankle + V(0, lh * 0.08f, 0.012f), tw * 0.13f, tw * 0.115f, L.metalD, 6); }
            if (L.barefoot)
            {
                s.Blob(ankle + V(0, -lh * 0.04f, 0.035f), V(tw * 0.15f, lh * 0.07f, td * 0.5f), L.skin, 6, 3, 0, 4);
                for (int q = -1; q <= 1; q++) s.Rod(ankle + V(q * tw * 0.07f, -lh * 0.06f, td * 0.4f), ankle + V(q * tw * 0.09f, -lh * 0.1f, td * (scaly ? 0.72f : 0.6f)), tw * 0.035f, 0, scaly ? Pal.Ivory : L.skin, 3);
            }
            else
            {
                s.Rod(ankle - V(0, lh * 0.08f, 0), knee.Lerp(ankle, 0.3f), tw * 0.13f, tw * 0.16f, boot, 6);
                s.Frustum(knee.Lerp(ankle, 0.32f), tw * 0.17f, tw * 0.165f, lh * 0.05f, 6, Pal.Dk(boot, 0.85f));
                s.Box(V(ankle.X, lh * 0.04f, 0.03f), V(tw * 0.25f, lh * 0.09f, td * 1.1f), boot, 0.8f, 0.78f);
                s.Blob(V(ankle.X, lh * 0.035f, td * 0.55f + 0.03f), V(tw * 0.12f, lh * 0.05f, td * 0.18f), boot, 5, 3, 0, 4);
            }
        }
    }

    /// The torso, waist, skirts, belt, tabard and collar; and the neck.
    static void GTorso(Kit k, RaceLook L, Opt o, Color armour, Color team, float lh, float th, float tw, float td, float sy, bool metal)
    {
        var s = k.S; float hz = L.hunch ? 0.04f : 0;
        float yW = lh + th * 0.3f, yC = lh + th * 0.72f;
        // skirt first (it hangs from under the belt to the knee): mail, or the tunic's
        Color skirt = metal ? L.metalD : o.bare ? Pal.Dk(L.leather, 0.9f) : Pal.Dk(armour, 0.82f);
        if (!o.bare) Loft(s, new[] { V(0, lh * 0.5f, 0.01f), V(0, lh * 0.78f, 0), V(0, lh + 0.03f, 0) }, new[] { E(tw * 0.6f, td * 0.72f), E(tw * 0.55f, td * 0.64f), E(tw * 0.5f, td * 0.56f) }, new[] { skirt }, 12, 0.05f, 3, false);
        // the body
        Loft(s, new[] { V(0, lh - 0.01f, 0), V(0, yW, 0.004f), V(0, yC, 0.012f + hz * 0.6f), V(0, sy + 0.005f, hz), V(0, sy + 0.035f, hz + 0.005f) },
            new[] { E(tw * 0.5f, td * 0.55f), E(tw * 0.43f, td * 0.5f), E(tw * 0.57f, td * 0.6f), E(tw * 0.5f, td * 0.5f), E(tw * 0.2f, td * 0.26f) },
            new[] { armour }, 10, 0, 1);
        if (o.bare)
        {
            // the bare chest: muscle, and a loincloth in the realm's colour
            Color lit = Pal.Lt(L.skin, 0.12f);
            foreach (float sx in Sides) s.Blob(V(sx * tw * 0.22f, yC, td * 0.48f + hz * 0.6f), V(tw * 0.24f, th * 0.15f, td * 0.16f), lit, 6, 3, 0, 4);
            for (int q = 0; q < 3; q++) s.Box(V(0, yW + th * 0.08f * q - 0.01f, td * 0.48f), V(tw * 0.34f, 0.006f, 0.01f), Pal.Dk(L.skin, 0.75f));
            s.Box(V(0, lh - lh * 0.22f, td * 0.56f), V(tw * 0.5f, lh * 0.5f, 0.014f), team, 0.8f, 1); s.Box(V(0, lh - lh * 0.22f, -td * 0.56f), V(tw * 0.5f, lh * 0.5f, 0.014f), Pal.Dk(team, 0.8f), 0.8f, 1);
            foreach (float sx in Sides) s.Rod(V(sx * tw * 0.45f, sy + 0.02f, td * 0.3f), V(-sx * tw * 0.42f, lh + 0.05f, td * 0.56f), 0.012f, L.leather, 3);
        }
        else if (metal)
        {
            // a breastplate over the mail, a ridge down its middle, a fauld of plates under it
            Loft(s, new[] { V(0, yW - 0.01f, 0.006f), V(0, yC, 0.016f + hz * 0.6f), V(0, sy - 0.01f, hz + 0.004f) }, new[] { E(tw * 0.47f, td * 0.56f), E(tw * 0.6f, td * 0.66f), E(tw * 0.5f, td * 0.54f) }, new[] { L.metal }, 10, 0, 2, false);
            s.Box(V(0, (yW + sy) / 2, td * 0.66f + hz * 0.5f), V(0.012f, sy - yW - 0.02f, 0.012f), Pal.Lt(L.metal, 0.2f));
            for (int q = 0; q < 2; q++) Loft(s, new[] { V(0, lh - 0.005f - q * 0.035f, 0.004f), V(0, lh + 0.03f - q * 0.035f, 0.004f) }, new[] { E(tw * (0.56f + q * 0.03f), td * (0.64f + q * 0.03f)), E(tw * 0.5f, td * 0.58f) }, new[] { q == 0 ? L.metal : Pal.Dk(L.metal, 0.85f) }, 10, 0, 4, false);
        }
        else
        {
            // a jerkin: a stitched seam and a collar of the cloth under it
            s.Box(V(0, (yW + sy) / 2, td * 0.6f + hz * 0.5f), V(0.008f, sy - yW, 0.01f), Pal.Dk(armour, 0.6f));
        }
        // belt, buckle, pouch and knife
        Loft(s, new[] { V(0, lh + 0.012f, 0.002f), V(0, lh + 0.05f, 0.002f) }, new[] { E(tw * 0.53f, td * 0.6f), E(tw * 0.5f, td * 0.58f) }, new[] { Pal.Dk(L.leather, 0.85f) }, 10, 0, 5, false);
        s.Box(V(0, lh + 0.031f, td * 0.6f), V(0.04f, 0.034f, 0.012f), Brass);
        s.Blob(V(-tw * 0.46f, lh - 0.005f, td * 0.25f), V(0.032f, 0.04f, 0.022f), L.leather, 5, 3, 0.1f, 8);
        if (!o.bare) s.Rod(V(tw * 0.42f, lh + 0.03f, -td * 0.3f), V(tw * 0.45f, lh - 0.08f, -td * 0.4f), 0.012f, 0.006f, Grime, 4);
        // the realm's colours: a tabard, hanging front and back over the skirt
        if (o.tabard && !o.bare)
        {
            float y0 = lh * 0.48f, y1 = sy - 0.02f;
            s.Box(V(0, (y0 + y1) / 2, td * 0.66f + hz * 0.4f), V(tw * 0.36f, y1 - y0, 0.012f), team, 1.3f, 1);
            s.Box(V(0, (y0 + y1) / 2, -td * 0.62f), V(tw * 0.36f, y1 - y0, 0.012f), Pal.Dk(team, 0.85f), 1.3f, 1);
            for (int q = 0; q < 3; q++) s.Tri2(V((q - 1) * tw * 0.12f - tw * 0.06f, y0, td * 0.665f + hz * 0.4f), V((q - 1) * tw * 0.12f + tw * 0.06f, y0, td * 0.665f + hz * 0.4f), V((q - 1) * tw * 0.12f, y0 - 0.025f - 0.01f * (q % 2), td * 0.665f + hz * 0.4f), team);
            s.Box(V(0, lh + th * 0.5f, td * 0.68f + hz * 0.45f), V(tw * 0.2f, tw * 0.2f, 0.006f), Pal.Dk(team, 0.55f));
        }
        if (o.apron) s.Box(V(0, lh + th * 0.05f, td * 0.64f), V(tw * 0.7f, th * 1.15f, 0.016f), L.leather, 0.9f, 1);
        // collar or gorget
        if (metal) s.Frustum(V(0, sy - 0.015f, hz), tw * 0.32f, tw * 0.22f, 0.05f, 10, L.metalD, 0, null, 1, 0);
        else if (!o.bare) s.Frustum(V(0, sy - 0.01f, hz), tw * 0.3f, tw * 0.22f, 0.035f, 9, Pal.Dk(L.cloth ?? L.tunic, 0.7f), 0, null, 1, 0);
        s.Rod(V(0, sy, hz), V(0, sy + 0.07f, hz + 0.01f), tw * 0.14f, tw * 0.12f, L.skin, 6);
    }

    /// Pauldrons of overlapping lames (and the orcs' and dark elves' spikes).
    static void GPauldrons(Kit k, RaceLook L, float tw, float sy, float W)
    {
        var s = k.S;
        foreach (float sx in Sides)
        {
            for (int q = 0; q < 3; q++)
                s.Blob(V(sx * tw * (0.6f + 0.05f * q), sy + 0.03f - 0.03f * q, 0), V((0.088f - 0.008f * q) * W, 0.045f, (0.1f - 0.006f * q) * W), q % 2 == 0 ? L.metal : Pal.Dk(L.metal, 0.82f), 7, 3, 0, 1 + q, null, true);
            s.Rod(V(sx * tw * 0.5f, sy + 0.04f, 0.04f), V(sx * tw * 0.74f, sy + 0.03f, 0.05f), 0.008f, Pal.Dk(L.leather, 0.7f), 3);
            if (L.id == "orcs" || L.id == "darkelves" || L.id == "barrowed") for (int q = 0; q < 2; q++) s.Rod(V(sx * tw * (0.66f + 0.08f * q), sy + 0.06f, -0.02f + 0.04f * q), V(sx * tw * (0.86f + 0.1f * q), sy + 0.17f, -0.02f + 0.04f * q), 0.02f, 0, L.metalD, 4);
        }
    }

    /// A cloak hung from the shoulders, falling in folds to the calves.
    static void GCape(Kit k, float lh, float th, float tw, float td, float sy, Color col, bool hood)
    {
        var s = k.S; int n = 6;
        Vector3 Top(int i) { float u = i / (float)n; return V((u - 0.5f) * tw * 1.15f, sy + 0.01f, -td * 0.55f - 0.04f * Mathf.Sin(Mathf.Pi * u)); }
        Vector3 Mid(int i) { float u = i / (float)n; return V((u - 0.5f) * tw * 1.55f, lh + th * 0.3f, -td * 0.75f - 0.05f * Mathf.Sin(Mathf.Pi * u) + (i % 2 == 0 ? 0.022f : -0.018f)); }
        Vector3 Bot(int i) { float u = i / (float)n; return V((u - 0.5f) * tw * 1.85f, lh * 0.28f + 0.03f * MB.Hash(i, 4, 4), -td * 0.95f - 0.06f * Mathf.Sin(Mathf.Pi * u) + (i % 2 == 0 ? 0.035f : -0.03f)); }
        for (int i = 0; i < n; i++)
        {
            var c1 = i % 2 == 0 ? col : Pal.Dk(col, 0.86f);
            s.Quad2(Top(i), Top(i + 1), Mid(i + 1), Mid(i), c1);
            s.Quad2(Mid(i), Mid(i + 1), Bot(i + 1), Bot(i), c1);
        }
        // clasps at the shoulders, and the hood lying on the back
        foreach (float sx in Sides) s.Blob(V(sx * tw * 0.4f, sy, td * 0.15f), V(0.022f, 0.022f, 0.016f), Brass, 5, 3, 0, 2);
        if (hood) s.Blob(V(0, sy + 0.02f, -td * 0.7f), V(tw * 0.42f, 0.06f, 0.06f), Pal.Dk(col, 0.8f), 6, 3, 0.1f, 5);
    }

    /// The robe of a caster: long and heavy, a mantle over the shoulders, a rope at the waist, its hem worn ragged.
    static void GRobe(Kit k, RaceLook L, Color robe, Color trim, Color team, bool school, bool great)
    {
        var s = k.S; float w = L.wide;
        Loft(s, new[] { V(0, 0.0f, 0.01f), V(0, 0.14f, 0.005f), V(0, 0.3f, 0), V(0, 0.42f, 0.008f), V(0, 0.5f, 0), V(0, 0.555f, 0.004f) },
            new[] { E(0.205f * w, 0.19f), E(0.165f * w, 0.15f), E(0.115f * w, 0.1f), E(0.135f * w, 0.115f), E(0.125f * w, 0.1f), E(0.05f, 0.05f) },
            new[] { robe, robe, robe, robe, Pal.Dk(robe, 0.9f) }, 14, 0.035f, 11);
        Loft(s, new[] { V(0, 0.0f, 0.01f), V(0, 0.045f, 0.008f) }, new[] { E(0.212f * w, 0.197f), E(0.195f * w, 0.18f) }, new[] { trim }, 14, 0.035f, 11, false);
        // the open front, in the trim
        s.Box(V(0, 0.24f, 0.115f), V(0.04f, 0.44f, 0.012f), school ? trim : Pal.Dk(robe, 0.7f), 0.6f, 1);
        // rope belt, its ends hanging
        Loft(s, new[] { V(0, 0.29f, 0), V(0, 0.31f, 0) }, new[] { E(0.122f * w, 0.106f), E(0.12f * w, 0.104f) }, new[] { L.leather }, 10, 0, 12, false);
        s.Rod(V(0.04f, 0.3f, 0.1f), V(0.05f, 0.14f, 0.13f), 0.008f, L.leather, 3); s.Rod(V(0.06f, 0.3f, 0.1f), V(0.08f, 0.17f, 0.12f), 0.008f, L.leather, 3);
        s.Blob(V(-0.11f, 0.26f, 0.06f), V(0.03f, 0.04f, 0.022f), L.leather, 5, 3, 0.1f, 13);
        // the mantle in the realm's colour, falling to the elbows
        Loft(s, new[] { V(0, 0.36f, 0.0f), V(0, 0.46f, 0), V(0, 0.53f, 0.002f), V(0, 0.565f, 0.004f) }, new[] { E(0.175f * w, 0.16f), E(0.16f * w, 0.14f), E(0.12f * w, 0.1f), E(0.06f, 0.06f) },
            new[] { team, team, Pal.Dk(team, 0.85f) }, 12, 0.06f, 14);
        if (great) Loft(s, new[] { V(0, 0.355f, 0), V(0, 0.375f, 0) }, new[] { E(0.178f * w, 0.163f), E(0.174f * w, 0.158f) }, new[] { trim }, 12, 0.06f, 14, false);
    }
    /// A robe's arm: a wide sleeve, the hand out of it.
    static void RobeArm(Kit k, Vector3 a, Vector3 b, Color robe, Color skin)
    {
        var s = k.S;
        if (!GrimFig) { s.Rod(a, b, 0.045f, 0.04f, robe); return; }
        var d = (b - a).Normalized();
        s.Blob(a, V(0.045f, 0.045f, 0.045f), robe, 6, 3, 0, 2);
        s.Rod(a, b - d * 0.02f, 0.034f, 0.048f, robe, 7);
        s.Rod(b - d * 0.04f, b - d * 0.012f, 0.05f, 0.052f, Pal.Dk(robe, 0.7f), 7);
    }

    /// A rider's body, legs and arms (the old box and rods), astride at the saddle.
    static void GRiderBody(Kit k, Color team, RaceLook L, bool knight, Color arm, float bh)
    {
        var s = k.S; float w = L.wide; bool metal = knight;
        Color trou = L.snout ? L.skin : Pal.Dk(L.cloth ?? L.tunic, 0.55f);
        Loft(s, new[] { V(0, 0.5f, -0.02f), V(0, 0.5f + bh * 0.3f, -0.018f), V(0, 0.5f + bh * 0.72f, -0.01f), V(0, 0.5f + bh, -0.015f), V(0, 0.5f + bh + 0.03f, -0.012f) },
            new[] { E(0.11f * w, 0.08f), E(0.095f * w, 0.072f), E(0.122f * w, 0.085f), E(0.11f * w, 0.07f), E(0.045f, 0.04f) }, new[] { arm }, 10, 0, 21);
        Loft(s, new[] { V(0, 0.42f, -0.02f), V(0, 0.5f + 0.02f, -0.02f) }, new[] { E(0.135f * w, 0.11f), E(0.112f * w, 0.082f) }, new[] { metal ? L.metalD : Pal.Dk(arm, 0.8f) }, 12, 0.05f, 22, false);
        Loft(s, new[] { V(0, 0.505f, -0.02f), V(0, 0.535f, -0.02f) }, new[] { E(0.115f * w, 0.085f), E(0.112f * w, 0.083f) }, new[] { Pal.Dk(L.leather, 0.85f) }, 10, 0, 23, false);
        s.Box(V(0, 0.5f + bh * 0.45f, 0.07f), V(0.1f * w, bh * 0.85f, 0.01f), team, 0.85f, 1);
        if (metal) foreach (float sx in Sides) for (int q = 0; q < 2; q++) s.Blob(V(sx * 0.12f * w, 0.5f + bh - 0.01f - q * 0.03f, -0.015f), V(0.06f - 0.008f * q, 0.035f, 0.07f), q == 0 ? L.metal : Pal.Dk(L.metal, 0.82f), 7, 3, 0, 1, null, true);
        s.Rod(V(0, 0.5f + bh, -0.012f), V(0, 0.5f + bh + 0.06f, -0.005f), 0.03f, 0.026f, L.skin, 6);
        // the legs astride: thigh forward and out, shin down, boot in the stirrup
        foreach (float sx in Sides)
        {
            var hp = V(sx * 0.07f, 0.52f, 0); var knee = V(sx * 0.17f, 0.42f, 0.1f); var ank = V(sx * 0.17f, 0.24f, 0.05f);
            s.Rod(hp, knee, 0.045f, 0.036f, metal ? L.metalD : trou, 6); s.Blob(knee, V(0.036f, 0.036f, 0.036f), metal ? L.metal : trou, 5, 3, 0, 3);
            s.Rod(knee, ank, 0.034f, 0.03f, L.barefoot ? L.skin : Pal.Dk(L.leather, 0.8f), 6);
            if (!L.barefoot) s.Box(ank + V(0, -0.02f, 0.03f), V(0.05f, 0.04f, 0.1f), Pal.Dk(L.leather, 0.8f), 0.8f, 0.8f);
            s.Rod(ank + V(0, 0.0f, 0.0f), ank + V(0, -0.05f, 0.0f), 0.004f, Pal.DSteel, 3);
        }
    }
}

public static partial class Figures
{
    /// A beast's barrel and legs, life-like: a body lofted from rump to chest (haunch and shoulder showing), legs with a joint, and
    /// hooves or clawed paws. Each leg still swings where it joins the body, and the body rocks about its middle.
    static void GBeastBody(Kit k, string kind, Color col, float y, float len, float gir, float lr, Vector3 mid)
    {
        var s = k.S; bool paws = kind is "wolf" or "panther" or "drake" or "lizard"; var belly = Pal.Lt(col, 0.12f);
        using (k.Rot(V(0, y, 0), 90, 0, 0))
        {
            // (in here local Y runs along the beast to its head, local Z downward)
            Vector3 At(float z, float dy) => V(0, z, -dy);
            Loft(s, new[] { At(-len * 1.08f, 0.03f), At(-len * 0.82f, 0.035f), At(-len * 0.45f, 0.02f), At(-len * 0.05f, -0.005f), At(len * 0.45f, 0.01f), At(len * 0.8f, 0.03f), At(len * 1.0f, 0.05f) },
                new[] { E(gir * 0.4f, gir * 0.5f), E(gir * 0.92f, gir * 1.0f), E(gir * 0.95f, gir * 1.04f), E(gir * 0.88f, gir * 1.0f), E(gir * 0.92f, gir * 1.08f), E(gir * 0.78f, gir * 0.98f), E(gir * 0.45f, gir * 0.6f) },
                new[] { col }, 10, 0.02f, 31, true, true, Mathf.Pi / 2);
        }
        if (paws) s.Blob(V(0, y - gir * 0.5f, 0.02f), V(gir * 0.7f, gir * 0.55f, len * 0.85f), belly, 7, 3, 0, 2);
        foreach (float sx in Sides) foreach (float sz in Sides)
        {
            using var lg = k.Group(Rg.BeastLeg, mid, y);
            var root = V(sx * gir * 0.62f, y - 0.03f, sz * len * 0.68f);
            using var lp = k.Part(sz > 0 ? (sx < 0 ? Rg.LegFL : Rg.LegFR) : (sx < 0 ? Rg.LegHL : Rg.LegHR), root);
            bool hind = sz < 0;
            // the muscle where the leg joins (shoulder, haunch), the upper leg, the joint (knee, hock), the cannon, the hoof or paw
            s.Blob(root + V(sx * 0.01f, 0.02f, hind ? -0.01f : 0.01f), V(lr * 1.7f, y * 0.28f, lr * (hind ? 2.4f : 2.0f)), col, 6, 3, 0, 3);
            var joint = V(sx * gir * 0.66f, y * 0.45f, sz * len * 0.7f + (hind ? -0.045f : 0.02f));
            var fet = V(sx * gir * 0.67f, y * 0.12f, sz * len * 0.72f + (hind ? -0.01f : 0.01f));
            s.Rod(root, joint, lr * 1.35f, lr * 0.85f, col, 6);
            s.Blob(joint, V(lr * 0.85f, lr * 0.95f, lr * 0.95f), col, 5, 3, 0, 4);
            s.Rod(joint, fet, lr * 0.72f, lr * 0.62f, col, 6);
            if (paws)
            {
                s.Blob(fet + V(0, -y * 0.06f, 0.02f), V(lr * 1.0f, y * 0.07f, lr * 1.4f), Pal.Dk(col, 0.85f), 6, 3, 0, 5);
                for (int q = -1; q <= 1; q++) s.Rod(fet + V(q * lr * 0.5f, -y * 0.1f, lr * 1.1f), fet + V(q * lr * 0.6f, -y * 0.12f, lr * 1.9f), lr * 0.22f, 0, Pal.Ivory, 3);
            }
            else
            {
                s.Rod(fet, fet + V(0, -y * 0.06f, 0.006f), lr * 0.62f, lr * 0.72f, kind is "horse" or "pony" ? Pal.Dk(col, 0.7f) : col, 6);
                s.Frustum(V(fet.X, 0, fet.Z + 0.008f), lr * 0.85f, lr * 0.72f, y * 0.07f, 7, Grime);
            }
        }
    }
    /// A horse's (pony's, elk's, ox's) neck and head, life-like; returns where the poll is (ears, antlers and horns grow from it).
    static Vector3 GHorseHead(Kit k, string kind, Color col, Color mane, float y, float len, float up, RaceLook L)
    {
        var s = k.S;
        var n0 = V(0, y + 0.03f, len * 0.72f); var n1 = V(0, y + up, len + 0.09f);
        s.Rod(n0, n1, 0.095f, 0.058f, col, 8);
        s.Blob(n0.Lerp(n1, 0.35f) + V(0, -0.02f, 0.02f), V(0.075f, 0.09f, 0.07f), col, 6, 3, 0, 2);
        // the skull, long, to the muzzle; jaw, nostrils, eyes
        var muz = n1 + V(0, -0.11f, 0.19f);
        s.Blob(n1 + V(0, 0.0f, 0.02f), V(0.05f, 0.055f, 0.06f), col, 6, 3, 0, 3);
        s.Rod(n1 + V(0, 0.01f, 0.02f), muz, 0.048f, 0.034f, col, 7);
        s.Blob(n1 + V(0, -0.05f, 0.02f), V(0.045f, 0.045f, 0.055f), Pal.Dk(col, 0.92f), 6, 3, 0, 4);
        s.Blob(muz, V(0.036f, 0.034f, 0.034f), kind == "ox" ? Pal.Lt(col, 0.2f) : Pal.Dk(col, 0.6f), 6, 3, 0, 5);
        foreach (float sx in Sides) { s.Blob(n1 + V(sx * 0.04f, 0.0f, 0.06f), V(0.012f, 0.012f, 0.01f), Grime, 4, 2, 0, 6); s.Blob(muz + V(sx * 0.016f, 0.004f, 0.026f), V(0.008f, 0.008f, 0.005f), Grime, 4, 2, 0, 7); }
        // bridle
        s.Rod(n1 + V(-0.045f, 0.03f, 0.0f), n1 + V(-0.04f, -0.07f, 0.12f), 0.006f, Pal.Dk(L.leather, 0.7f), 3); s.Rod(n1 + V(0.045f, 0.03f, 0.0f), n1 + V(0.04f, -0.07f, 0.12f), 0.006f, Pal.Dk(L.leather, 0.7f), 3);
        s.Frustum(muz + V(0, -0.025f, -0.05f), 0.04f, 0.04f, 0.012f, 7, Pal.Dk(L.leather, 0.7f), 0, null, 1, 0);
        // the mane, a ragged crest down the neck
        if (kind is "horse" or "pony")
            for (int q = 0; q < 6; q++)
            {
                var p = n1.Lerp(n0, q / 6f) + V(0, 0.045f - q * 0.004f, -0.035f); var p2 = n1.Lerp(n0, (q + 1) / 6f) + V(0, 0.045f, -0.035f);
                s.Tri2(p, p2, p.Lerp(p2, 0.5f) + V(q % 2 == 0 ? 0.035f : -0.035f, -0.06f, -0.03f), mane);
                s.Tri2(p, p2, p.Lerp(p2, 0.5f) + V(0, 0.03f, -0.02f), Pal.Dk(mane, 0.85f));
            }
        if (kind == "pony") s.Blob(n1 + V(0, 0.06f, 0.04f), V(0.04f, 0.03f, 0.05f), mane, 5, 3, 0.2f, 7);
        return n1;
    }
}
