// The wonders of the 3D map: one landmark each, built where it stands (the origin is its foot, on the edge of its city's tile),
// tall enough to be found from far off. A wonder still being built is a half-raised shell in scaffolding.
using System;
using Godot;

namespace Meridian.Game.Map3D;

public static class Wonders
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Color Hex(string h) => new Color(h);
    static readonly float[] Sides = { -1f, 1f };

    public static void Build(Kit k, string id, Color team)
    {
        if (Mood.Cur.Textured && GrimWonders.Build(k, id, team)) return;   // the "Grim (textured)" mood has its own models
        var m = k.S; Color marble = Hex("#efeadc"), marbleD = Hex("#d3ccba");
        m.Frustum(V(0, 0, 0), 0.34f, 0.32f, 0.03f, 8, Hex("#cfc6ae"));
        switch (id)
        {
            case "gardens":
            {
                // Terraced Gardens: green steps climbing a stone hill, water falling down the front
                float y = 0.03f;
                for (int q = 0; q < 4; q++)
                {
                    float r = 0.3f - 0.065f * q, h = 0.15f;
                    m.Frustum(V(0, y, -0.02f * q), r, r * 0.96f, h, 8, q % 2 == 0 ? marble : marbleD, 0.3f * q, Hex("#5fae4a"));
                    for (int z = 0; z < 5; z++) { float a = z * 1.26f + q; var p = V(Mathf.Cos(a) * r * 0.82f, y + h, Mathf.Sin(a) * r * 0.82f - 0.02f * q); m.Blob(p + V(0, 0.03f, 0), V(0.05f, 0.05f, 0.05f), z % 2 == 0 ? Hex("#3f8f46") : Hex("#6fbf52"), 5, 3, 0.2f, z + q); if (z % 3 == 0) m.Blob(p + V(0.02f, 0.07f, 0.02f), V(0.02f, 0.02f, 0.02f), Hex("#e87ab0"), 4, 2, 0, z); }
                    y += h;
                }
                m.Rod(V(0, y, -0.08f), V(0, y + 0.2f, -0.08f), 0.02f, Hex("#7a5236"), 5); m.Blob(V(0, y + 0.3f, -0.08f), V(0.13f, 0.11f, 0.13f), Hex("#4f9a52"), 6, 3, 0.18f, 2, Hex("#6ab25e"));
                k.G.Box(V(0, 0.33f, 0.27f), V(0.06f, 0.6f, 0.012f), Hex("#8fe0ff")); k.G.Disc(V(0, 0.034f, 0.33f), 0.08f, 7, Hex("#8fe0ff"));
                Cities.Banner(k, V(0.2f, 0.03f, 0.22f), team, 0.5f, 0.2f, 0.13f);
                break;
            }
            case "records":
            {
                // Hall of Records: a pillared hall under a blue dome
                m.BoxB(V(0, 0.03f, 0), V(0.56f, 0.05f, 0.44f), marbleD); m.BoxB(V(0, 0.08f, 0), V(0.5f, 0.04f, 0.38f), marble);
                m.BoxB(V(0, 0.12f, -0.02f), V(0.36f, 0.3f, 0.26f), marble);
                for (int q = 0; q < 5; q++) { float x = -0.2f + q * 0.1f; m.Frustum(V(x, 0.12f, 0.16f), 0.022f, 0.02f, 0.3f, 6, Colors.White.Lerp(marble, 0.5f), 0, null, 1, 0); m.Frustum(V(x, 0.12f, -0.2f), 0.022f, 0.02f, 0.3f, 6, marble, 0, null, 1, 0); }
                m.BoxB(V(0, 0.42f, -0.02f), V(0.5f, 0.04f, 0.42f), marbleD);
                using (k.At(V(0, 0.46f, 0.12f), 0)) { m.Tri(V(-0.25f, 0, 0), V(0.25f, 0, 0), V(0, 0.12f, 0), Pal.Gold, V(0, 0, -1)); }
                m.Frustum(V(0, 0.46f, -0.04f), 0.15f, 0.14f, 0.1f, 8, marble, 0, null, 1, 0); m.Blob(V(0, 0.56f, -0.04f), V(0.15f, 0.16f, 0.15f), Hex("#3f6fae"), 8, 3, 0, 2, Hex("#5a8ac8"), true);
                m.Rod(V(0, 0.72f, -0.04f), V(0, 0.9f, -0.04f), 0.012f, Pal.Gold, 4); k.G.Blob(V(0, 0.92f, -0.04f), V(0.035f, 0.035f, 0.035f), Hex("#9ed4f5"), 5, 3, 0, 3);
                m.Box(V(0, 0.22f, 0.112f), V(0.08f, 0.18f, 0.012f), Hex("#4a3a2a")); foreach (float sx in Sides) m.Box(V(sx * 0.12f, 0.3f, 0.112f), V(0.05f, 0.16f, 0.012f), team);
                break;
            }
            case "beacon":
            {
                // Sea Beacon: a great banded lighthouse, its lamp always lit
                m.Frustum(V(0, 0.03f, 0), 0.22f, 0.18f, 0.14f, 8, Hex("#8f9096"), 0, null, 1, 0);
                float y = 0.17f;
                for (int q = 0; q < 5; q++) { float r0 = 0.15f - 0.014f * q, r1 = 0.15f - 0.014f * (q + 1); m.Frustum(V(0, y, 0), r0, r1, 0.24f, 8, q % 2 == 0 ? marble : team, 0, null, 1, 0); y += 0.24f; }
                m.Frustum(V(0, y, 0), 0.13f, 0.13f, 0.03f, 8, Hex("#5a5560")); for (int q = 0; q < 8; q++) { float a = q * Mathf.Tau / 8; m.Rod(V(Mathf.Cos(a) * 0.12f, y + 0.03f, Mathf.Sin(a) * 0.12f), V(Mathf.Cos(a) * 0.12f, y + 0.09f, Mathf.Sin(a) * 0.12f), 0.006f, Pal.Dark, 3); }
                k.G.Frustum(V(0, y + 0.03f, 0), 0.07f, 0.07f, 0.14f, 6, Hex("#fff0a0")); foreach (float a in new[] { 0.4f, 2.5f, 4.6f }) k.G.Tri2(V(0, y + 0.1f, 0), V(Mathf.Cos(a) * 0.5f, y + 0.16f, Mathf.Sin(a) * 0.5f), V(Mathf.Cos(a + 0.25f) * 0.5f, y + 0.04f, Mathf.Sin(a + 0.25f) * 0.5f), Hex("#fff6c8"));
                m.Frustum(V(0, y + 0.17f, 0), 0.11f, 0, 0.16f, 8, Hex("#b8402a")); m.Rod(V(0, y + 0.33f, 0), V(0, y + 0.45f, 0), 0.008f, Pal.Gold, 3);
                m.Box(V(0, 0.26f, 0.146f), V(0.05f, 0.12f, 0.012f), Pal.DWood);
                break;
            }
            case "anvil":
            {
                // Anvil of Ages: an anvil the size of a house, its face still hot, a hammer raised over it
                m.BoxB(V(0, 0.03f, 0), V(0.5f, 0.12f, 0.4f), Hex("#6e6a70"), 0.9f, 0.9f); m.BoxB(V(0, 0.15f, 0), V(0.3f, 0.1f, 0.24f), Hex("#4a474e"), 0.8f, 0.9f);
                m.BoxB(V(0, 0.25f, 0), V(0.16f, 0.2f, 0.16f), Hex("#3a373e")); m.BoxB(V(0, 0.45f, 0), V(0.52f, 0.16f, 0.24f), Hex("#4a474e"), 1.06f, 1f);
                using (k.Rot(V(0.26f, 0.53f, 0), 0, 0, -90)) m.Frustum(V(0, 0, 0), 0.08f, 0.02f, 0.2f, 6, Hex("#4a474e"));
                k.G.Box(V(0, 0.615f, 0), V(0.4f, 0.012f, 0.18f), Hex("#ff8a2a")); k.G.Box(V(0, 0.2f, 0.122f), V(0.1f, 0.06f, 0.01f), Hex("#ffd45a"));
                m.Rod(V(-0.3f, 0.03f, -0.12f), V(-0.12f, 1.0f, -0.02f), 0.03f, Hex("#7a5236"), 5); m.Box(V(-0.1f, 1.02f, -0.02f), V(0.26f, 0.16f, 0.16f), Hex("#8a8690")); foreach (float sx in Sides) m.Box(V(-0.1f + sx * 0.11f, 1.02f, -0.02f), V(0.04f, 0.18f, 0.18f), Pal.Gold);
                Cities.Smoke(k, V(0.05f, 0.66f, 0), 1.6f); Cities.Banner(k, V(0.24f, 0.03f, 0.18f), team, 0.5f, 0.2f, 0.13f);
                break;
            }
            case "moonwell":
            {
                // Moonwell: a pool of pale light in a ring of horned stones, a silver crescent over it
                m.Frustum(V(0, 0.03f, 0), 0.24f, 0.22f, 0.07f, 10, Hex("#b9b6c8"), 0, null, 1, 0); k.G.Disc(V(0, 0.095f, 0), 0.2f, 10, Hex("#bfe8ff")); k.G.Disc(V(0.03f, 0.1f, -0.02f), 0.09f, 7, Hex("#f4fbff"));
                for (int q = 0; q < 6; q++) { float a = q * Mathf.Tau / 6 + 0.3f; var p = V(Mathf.Cos(a) * 0.29f, 0.03f, Mathf.Sin(a) * 0.29f); using (k.Rot(p, -Mathf.Sin(a) * 14, 0, Mathf.Cos(a) * 14)) { m.Frustum(V(0, 0, 0), 0.04f, 0.022f, 0.42f + 0.1f * (q % 2), 4, Hex("#9a96b0"), a); k.G.Box(V(0, 0.22f, 0), V(0.05f, 0.03f, 0.05f), Hex("#9fd8ff")); } }
                Vector3 prev = default;
                for (int q = 0; q <= 8; q++) { float a = Mathf.DegToRad(-60 + 240f * q / 8); var p = V(Mathf.Cos(a) * 0.2f, 1.0f + Mathf.Sin(a) * 0.2f, -0.2f); if (q > 0) k.G.Rod(prev, p, 0.012f + 0.03f * Mathf.Sin(Mathf.Pi * (q - 0.5f) / 8), 0.012f + 0.03f * Mathf.Sin(Mathf.Pi * (q + 0.5f) / 8 > Mathf.Pi ? 0 : Mathf.Pi * (q + 0.5f) / 8), Hex("#e8f4ff"), 4); prev = p; }
                m.Rod(V(0, 0.03f, -0.24f), V(0, 0.8f, -0.2f), 0.026f, 0.016f, Hex("#9a96b0"), 5);
                m.Pennant(V(0, 0.6f, -0.21f), V(0, 0.44f, -0.22f), V(0.16f, 0.5f, -0.2f), team);
                break;
            }
            case "heroeshall":
            {
                // Hall of Heroes: a high-roofed hall, and before it a sword as tall as a tower, point down in the rock
                m.BoxB(V(0, 0.03f, -0.1f), V(0.5f, 0.2f, 0.3f), Hex("#b9a88a")); m.Gable(V(0, 0.23f, -0.1f), 0.56f, 0.4f, 0.34f, team, Hex("#b9a88a"));
                foreach (float sx in Sides) { m.Rod(V(sx * 0.28f, 0.2f, 0.08f), V(-sx * 0.04f, 0.68f, 0.08f), 0.016f, Pal.Gold, 4); m.BoxB(V(sx * 0.2f, 0.03f, 0.08f), V(0.05f, 0.24f, 0.05f), Hex("#8a7a60")); k.G.Frustum(V(sx * 0.2f, 0.27f, 0.08f), 0.03f, 0, 0.09f, 5, Hex("#ff9a2e")); }
                m.Box(V(0, 0.12f, 0.052f), V(0.1f, 0.18f, 0.012f), Hex("#3a2a1a"));
                m.Blob(V(0, 0.03f, 0.24f), V(0.12f, 0.1f, 0.1f), Hex("#8f9096"), 6, 3, 0.2f, 3, null, true);
                m.Box(V(0, 0.62f, 0.24f), V(0.07f, 1.0f, 0.02f), Hex("#e6ebf2"), 1, 1); m.Tri2(V(-0.035f, 0.12f, 0.24f), V(0.035f, 0.12f, 0.24f), V(0, 0.04f, 0.24f), Hex("#e6ebf2"));
                m.Box(V(0, 1.14f, 0.24f), V(0.3f, 0.045f, 0.05f), Pal.Gold); m.Rod(V(0, 1.14f, 0.24f), V(0, 1.36f, 0.24f), 0.022f, Hex("#6e4527"), 5); k.G.Blob(V(0, 1.4f, 0.24f), V(0.045f, 0.045f, 0.045f), Hex("#ffe08a"), 5, 3, 0, 2);
                break;
            }
            case "cloudforge":
            {
                // Cloud Forge: a smithy on a peak of its own, fire in its mouth, cloud round its shoulders
                var rock = Hex("#807c86");
                m.Frustum(V(0, 0, 0), 0.4f, 0.26f, 0.6f, 7, rock, 0.4f, null, 1, 0); m.Frustum(V(0.02f, 0.6f, 0), 0.26f, 0.17f, 0.5f, 7, Hex("#8f8b96"), 0.9f, null, 1, 0); m.Frustum(V(0.03f, 1.1f, 0), 0.17f, 0.2f, 0.08f, 7, Hex("#74707a"), 0.2f);
                m.Frustum(V(-0.2f, 0, 0.2f), 0.16f, 0, 0.55f, 5, Hex("#74707a"), 0.3f); m.Frustum(V(0.26f, 0, -0.14f), 0.14f, 0, 0.7f, 5, Hex("#74707a"), 1.1f);
                m.BoxB(V(0.03f, 1.18f, 0), V(0.24f, 0.16f, 0.2f), Hex("#4a474e")); m.Gable(V(0.03f, 1.34f, 0), 0.3f, 0.26f, 0.12f, team, Hex("#4a474e")); k.G.Box(V(0.03f, 1.24f, 0.102f), V(0.1f, 0.1f, 0.012f), Hex("#ff8a2a"));
                m.BoxB(V(0.12f, 1.34f, -0.04f), V(0.07f, 0.3f, 0.07f), Hex("#3a373e"), 0.8f, 0.8f); k.G.Disc(V(0.12f, 1.645f, -0.04f), 0.024f, 5, Hex("#ff9a2e")); Cities.Smoke(k, V(0.12f, 1.66f, -0.04f), 1.5f, Hex("#f4f1ea"));
                k.G.Box(V(-0.02f, 0.5f, 0.22f), V(0.03f, 0.5f, 0.012f), Hex("#ff7a1a")); k.G.Box(V(0.1f, 0.3f, 0.27f), V(0.025f, 0.3f, 0.012f), Hex("#ff9a2e"));
                m.Sway = 0.12f; for (int q = 0; q < 6; q++) { float a = q * 1.05f + 0.3f; m.Blob(V(Mathf.Cos(a) * 0.34f, 0.86f + 0.05f * (q % 3), Mathf.Sin(a) * 0.3f), V(0.16f, 0.07f, 0.12f), Hex("#fbfcff"), 6, 3, 0.15f, q + 20); } m.Sway = 0;
                break;
            }
            case "grandbazaar":
            {
                // Grand Bazaar: gilded domes over a court of striped awnings
                m.BoxB(V(0, 0.03f, 0), V(0.58f, 0.16f, 0.46f), Hex("#e6cf9a"), 0.96f, 0.96f);
                for (int q = 0; q < 6; q++) { float x = -0.25f + q * 0.1f; m.Quad2(V(x, 0.2f, 0.23f), V(x + 0.1f, 0.2f, 0.23f), V(x + 0.1f, 0.12f, 0.34f), V(x, 0.12f, 0.34f), q % 2 == 0 ? team : Pal.Cream); m.Box(V(x + 0.05f, 0.09f, 0.232f), V(0.06f, 0.1f, 0.012f), Hex("#5a3a22")); }
                m.Frustum(V(0, 0.19f, 0), 0.17f, 0.16f, 0.16f, 8, Hex("#efe0b4"), 0, null, 1, 0); m.Blob(V(0, 0.35f, 0), V(0.18f, 0.2f, 0.18f), Pal.Gold, 8, 3, 0, 2, Hex("#f6d468"), true); m.Rod(V(0, 0.55f, 0), V(0, 0.72f, 0), 0.012f, Pal.Gold, 4); m.Blob(V(0, 0.73f, 0), V(0.03f, 0.03f, 0.03f), Pal.Gold, 4, 3, 0, 1);
                foreach (float sx in Sides) foreach (float sz in Sides) { var p = V(sx * 0.23f, 0.19f, sz * 0.17f); m.Frustum(p, 0.06f, 0.055f, 0.1f, 6, Hex("#efe0b4"), 0, null, 1, 0); m.Blob(p + V(0, 0.1f, 0), V(0.065f, 0.08f, 0.065f), sx * sz > 0 ? Hex("#2f9a9a") : Hex("#d9643a"), 6, 3, 0, 3, null, true); }
                foreach (var (x, c) in new[] { (-0.2f, Hex("#d9482b")), (0f, Hex("#e3c35c")), (0.2f, Hex("#7b3fa0")) }) m.Blob(V(x, 0.05f, 0.4f), V(0.05f, 0.035f, 0.04f), c, 5, 2, 0.2f, 4, null, true);
                Cities.Banner(k, V(0.3f, 0.03f, 0.26f), team, 0.56f, 0.2f, 0.13f);
                break;
            }
            case "skyspire":
            {
                // Sky Spire: a needle to the clouds, rings of light turning about its head
                m.Frustum(V(0, 0.03f, 0), 0.2f, 0.14f, 0.2f, 8, marbleD, 0, null, 1, 0);
                m.Frustum(V(0, 0.23f, 0), 0.12f, 0.08f, 0.9f, 8, marble, 0, null, 1, 0); m.Frustum(V(0, 1.13f, 0), 0.11f, 0.1f, 0.04f, 8, Pal.Gold);
                m.Frustum(V(0, 1.17f, 0), 0.075f, 0.045f, 0.7f, 8, marble, 0, null, 1, 0); m.Frustum(V(0, 1.87f, 0), 0.075f, 0.065f, 0.03f, 8, Pal.Gold); m.Frustum(V(0, 1.9f, 0), 0.05f, 0, 0.34f, 8, team);
                foreach (float y in new[] { 0.6f, 0.9f, 1.45f }) k.G.Box(V(0, y, 0.1f - 0.022f * (y > 1.2f ? 2 : y > 0.8f ? 0.6f : 0)), V(0.03f, 0.1f, 0.012f), Hex("#9ff3ff"));
                foreach (var (y, r, tilt) in new[] { (1.5f, 0.2f, 18f), (1.72f, 0.15f, -24f) })
                    using (k.Rot(V(0, y, 0), tilt, 0, tilt * 0.5f)) for (int q = 0; q < 10; q++) { float a0 = q * Mathf.Tau / 10, a1 = (q + 1) * Mathf.Tau / 10; k.G.Rod(V(Mathf.Cos(a0) * r, 0, Mathf.Sin(a0) * r), V(Mathf.Cos(a1) * r, 0, Mathf.Sin(a1) * r), 0.012f, Hex("#9ff3ff"), 3); }
                k.G.Blob(V(0, 2.3f, 0), V(0.05f, 0.07f, 0.05f), Hex("#e8fbff"), 5, 3, 0, 2);
                foreach (float sx in Sides) m.Frustum(V(sx * 0.17f, 0.03f, 0.06f), 0.045f, 0.03f, 0.5f, 6, marbleD, 0, Pal.Gold);
                break;
            }
            case "greatwork":
            {
                // The Great Work: a golden engine of the heavens, a sun in a cage of rings
                m.Frustum(V(0, 0.03f, 0), 0.3f, 0.24f, 0.16f, 8, marbleD, 0, null, 1, 0); m.Frustum(V(0, 0.19f, 0), 0.2f, 0.16f, 0.14f, 8, marble, 0, null, 1, 0);
                for (int q = 0; q < 4; q++) { float a = q * Mathf.Pi / 2 + 0.78f; m.Rod(V(Mathf.Cos(a) * 0.16f, 0.33f, Mathf.Sin(a) * 0.16f), V(Mathf.Cos(a) * 0.3f, 1.0f, Mathf.Sin(a) * 0.3f), 0.022f, Pal.Gold, 4); m.Rod(V(Mathf.Cos(a) * 0.3f, 1.0f, Mathf.Sin(a) * 0.3f), V(Mathf.Cos(a) * 0.12f, 1.7f, Mathf.Sin(a) * 0.12f), 0.018f, Pal.Gold, 4); }
                k.G.Blob(V(0, 1.05f, 0), V(0.2f, 0.2f, 0.2f), Hex("#ffd45a"), 8, 5, 0, 3, Hex("#fff2b0")); k.G.Blob(V(0, 1.05f, 0), V(0.1f, 0.26f, 0.1f), Hex("#fff6d0"), 5, 3, 0, 4);
                foreach (var (r, tx, tz) in new[] { (0.36f, 0f, 0f), (0.33f, 62f, 20f), (0.3f, -58f, -30f) })
                    using (k.Rot(V(0, 1.05f, 0), tx, 0, tz)) for (int q = 0; q < 12; q++) { float a0 = q * Mathf.Tau / 12, a1 = (q + 1) * Mathf.Tau / 12; m.Rod(V(Mathf.Cos(a0) * r, 0, Mathf.Sin(a0) * r), V(Mathf.Cos(a1) * r, 0, Mathf.Sin(a1) * r), 0.016f, Pal.Gold, 4); }
                foreach (var (a, y, c) in new[] { (0.5f, 1.05f, Hex("#7fe8ff")), (2.8f, 1.2f, Hex("#ff9a8a")), (4.4f, 0.9f, Hex("#b0ff9a")) }) k.G.Blob(V(Mathf.Cos(a) * 0.36f, y, Mathf.Sin(a) * 0.36f), V(0.04f, 0.04f, 0.04f), c, 5, 3, 0, 5);
                m.Frustum(V(0, 1.7f, 0), 0.03f, 0, 0.5f, 6, Pal.Gold); k.G.Blob(V(0, 2.22f, 0), V(0.05f, 0.05f, 0.05f), Hex("#fff6d0"), 5, 3, 0, 6);
                foreach (float sx in Sides) Cities.Banner(k, V(sx * 0.28f, 0.03f, 0.2f), team, 0.6f, 0.22f * sx, 0.15f);
                break;
            }
            case "mirror":
            {
                // Mirror of the Sands: a great polished disc in a bronze yoke, on a sandstone pedestal in a court of sand and palms
                Color sand = Hex("#e2c58c"), sandD = Hex("#c9a465"), bronze = Hex("#b9833a");
                m.BoxB(V(0, 0.03f, 0), V(0.6f, 0.03f, 0.52f), sand); foreach (float sx in Sides) m.BoxB(V(sx * 0.28f, 0.06f, -0.12f), V(0.04f, 0.1f, 0.26f), sandD);
                m.BoxB(V(0, 0.06f, -0.24f), V(0.6f, 0.1f, 0.04f), sandD);
                m.BoxB(V(0, 0.06f, -0.02f), V(0.3f, 0.08f, 0.24f), sandD); m.BoxB(V(0, 0.14f, -0.02f), V(0.22f, 0.08f, 0.18f), sand); m.BoxB(V(0, 0.22f, -0.02f), V(0.1f, 0.2f, 0.1f), sandD, 0.8f, 0.8f);
                var mc = V(0, 0.7f, -0.02f); const float mr = 0.25f;
                foreach (float sx in Sides) { m.Rod(V(sx * 0.05f, 0.42f, -0.02f), V(sx * 0.28f, 0.48f, -0.02f), 0.018f, bronze, 4); m.Rod(V(sx * 0.28f, 0.48f, -0.02f), mc + V(sx * (mr + 0.03f), 0, 0), 0.018f, bronze, 4); m.Blob(mc + V(sx * (mr + 0.03f), 0, 0), V(0.028f, 0.028f, 0.028f), Pal.Gold, 5, 3, 0, 2); }
                using (k.Rot(mc, 76, 0, 0))
                {
                    k.G.Disc(V(0, 0.008f, 0), mr, 14, Hex("#dcebf6")); k.G.Disc(V(-0.06f, 0.012f, -0.06f), 0.09f, 8, Hex("#ffffff"));
                    for (int q = 0; q < 14; q++) { float a0 = q * Mathf.Tau / 14, a1 = (q + 1) * Mathf.Tau / 14; m.Rod(V(Mathf.Cos(a0) * mr, 0, Mathf.Sin(a0) * mr), V(Mathf.Cos(a1) * mr, 0, Mathf.Sin(a1) * mr), 0.022f, bronze, 4); }
                }
                using (k.Rot(mc, 256, 0, 0)) m.Disc(V(0, 0.006f, 0), mr, 14, bronze);
                foreach (var (x, z, s) in new[] { (-0.23f, 0.18f, 1f), (0.24f, 0.2f, 0.85f) })
                {
                    var top = V(x + 0.03f, 0.06f + 0.5f * s, z);
                    m.Rod(V(x, 0.06f, z), top, 0.016f, 0.011f, Hex("#8a6a42"), 4);
                    for (int q = 0; q < 5; q++) { float a = q * Mathf.Tau / 5 + 0.4f; m.Tri2(top, top + V(Mathf.Cos(a) * 0.14f * s, -0.05f, Mathf.Sin(a) * 0.14f * s), top + V(Mathf.Cos(a + 0.35f) * 0.1f * s, 0.01f, Mathf.Sin(a + 0.35f) * 0.1f * s), Hex("#4f9a42")); }
                }
                Cities.Banner(k, V(-0.27f, 0.16f, -0.24f), team, 0.45f, 0.18f, 0.12f);
                break;
            }
            case "emberthrone":
            {
                // Ember Throne: a throne of black basalt on a stepped dais, the rock split with glowing cracks, a brazier burning beside it
                Color bas = Hex("#2f2b2e"), basL = Hex("#45403f"), lava = Hex("#ff7a1a"), lavaL = Hex("#ffc04a");
                m.BoxB(V(0, 0.03f, 0), V(0.56f, 0.08f, 0.5f), basL, 0.96f, 0.96f); m.BoxB(V(0, 0.11f, -0.03f), V(0.44f, 0.08f, 0.38f), bas, 0.96f, 0.96f); m.BoxB(V(0, 0.19f, -0.06f), V(0.32f, 0.06f, 0.26f), basL);
                k.G.Box(V(0.05f, 0.07f, 0.251f), V(0.16f, 0.012f, 0.004f), lava); k.G.Box(V(-0.12f, 0.15f, 0.161f), V(0.1f, 0.01f, 0.004f), lava); k.G.Box(V(0.13f, 0.08f, 0.251f), V(0.012f, 0.06f, 0.004f), lavaL);
                // seat, arms and a tall spiked back
                m.BoxB(V(0, 0.25f, -0.02f), V(0.3f, 0.13f, 0.22f), bas, 1, 1, Hex("#7a2a1a")); foreach (float sx in Sides) { m.BoxB(V(sx * 0.17f, 0.25f, -0.03f), V(0.06f, 0.25f, 0.24f), basL); k.G.Blob(V(sx * 0.17f, 0.52f, 0.07f), V(0.03f, 0.03f, 0.03f), lavaL, 5, 3, 0, 2); }
                m.BoxB(V(0, 0.25f, -0.16f), V(0.34f, 0.5f, 0.07f), bas, 0.8f, 1f);
                for (int q = -2; q <= 2; q++) m.Frustum(V(q * 0.06f, 0.75f, -0.16f), 0.03f, 0, 0.1f + (2 - Math.Abs(q)) * 0.08f, 4, basL, Mathf.Pi / 4);
                k.G.Box(V(0, 0.55f, -0.123f), V(0.016f, 0.32f, 0.004f), lava); k.G.Box(V(-0.045f, 0.62f, -0.123f), V(0.07f, 0.012f, 0.004f), lava); k.G.Box(V(0.045f, 0.47f, -0.123f), V(0.08f, 0.012f, 0.004f), lavaL);
                k.G.Box(V(0, 0.31f, 0.091f), V(0.22f, 0.012f, 0.004f), lava); k.G.Box(V(-0.06f, 0.29f, 0.091f), V(0.012f, 0.05f, 0.004f), lava);
                // the brazier
                var br = V(0.2f, 0.03f, 0.16f);
                foreach (float a in new[] { 0.3f, 2.4f, 4.5f }) m.Rod(br + V(Mathf.Cos(a) * 0.06f, 0, Mathf.Sin(a) * 0.06f), br + V(0, 0.26f, 0), 0.01f, Pal.Dark, 3);
                m.Frustum(br + V(0, 0.24f, 0), 0.03f, 0.08f, 0.07f, 7, Hex("#5a4a3e")); k.G.Disc(br + V(0, 0.315f, 0), 0.07f, 7, lava);
                k.G.Frustum(br + V(0, 0.31f, 0), 0.06f, 0, 0.2f, 5, lava); k.G.Frustum(br + V(0.01f, 0.31f, 0.01f), 0.035f, 0, 0.13f, 4, lavaL);
                Cities.Smoke(k, br + V(0, 0.45f, 0), 1.1f, Hex("#8a8480"));
                Cities.Banner(k, V(-0.24f, 0.11f, 0.14f), team, 0.5f, 0.18f, 0.12f, Pal.Dark);
                break;
            }
            case "standingstones":
            {
                // Standing Stones: a ring of rough menhirs on the grass, two lintels laid across, a pale blue light at the heart
                Color st = Hex("#8d8f94"), stL = Hex("#a6a8ac");
                m.Frustum(V(0, 0.03f, 0), 0.32f, 0.32f, 0.01f, 12, Hex("#6f9a4e"));
                float[] hs = { 0.62f, 0.62f, 0.5f, 0.56f, 0.46f, 0.52f, 0.58f, 0.58f };
                var tops = new Vector3[8];
                for (int q = 0; q < 8; q++)
                {
                    float a = Mathf.DegToRad(-112.5f + q * 45), r = 0.26f; var p = V(Mathf.Cos(a) * r, 0.04f, Mathf.Sin(a) * r);
                    bool lint = q is 0 or 1 or 6 or 7; float tilt = lint ? 0 : 6 * ((q % 2) * 2 - 1);
                    using (k.Rot(p, -Mathf.Sin(a) * tilt, 0, Mathf.Cos(a) * tilt)) m.Frustum(V(0, 0, 0), 0.06f, 0.042f, hs[q], 4, q % 2 == 0 ? st : stL, -a + Mathf.Pi / 4, null, 0.55f);
                    tops[q] = p + V(0, hs[q], 0);
                }
                foreach (var (i, j) in new[] { (0, 1), (6, 7) })
                {
                    var mid = (tops[i] + tops[j]) / 2; float am = Mathf.RadToDeg(Mathf.Atan2(mid.Z, mid.X));
                    using (k.At(mid, -(am + 90))) m.BoxB(V(0, 0, 0), V(0.27f, 0.07f, 0.07f), stL, 0.96f, 0.9f);
                }
                m.BoxB(V(0, 0.04f, 0), V(0.12f, 0.06f, 0.08f), st, 0.9f, 0.9f);
                k.G.Disc(V(0, 0.045f, 0), 0.17f, 10, Hex("#5d8fc0")); k.G.Disc(V(0, 0.105f, 0), 0.05f, 6, Hex("#bfe8ff"));
                k.G.Frustum(V(0, 0.1f, 0), 0.03f, 0, 0.42f, 5, Hex("#9fd8ff")); k.G.Blob(V(0, 0.3f, 0), V(0.03f, 0.03f, 0.03f), Hex("#e8f8ff"), 5, 3, 0, 4);
                break;
            }
            case "sunpyramid":
            {
                // Sun Pyramid: a stepped pyramid of sandstone, a stair up its face, a shrine on top under a golden capstone
                Color sa = Hex("#dcb878"), saD = Hex("#c49a5a");
                float y = 0.03f;
                for (int q = 0; q < 5; q++) { float w = 0.6f - 0.1f * q; m.BoxB(V(0, y, 0), V(w, 0.12f, w), q % 2 == 0 ? sa : saD, 0.97f, 0.97f); m.Box(V(0, y + 0.06f, w / 2 + 0.012f), V(0.1f, 0.12f, 0.04f), Hex("#b5884a"), 1, 1, saD); y += 0.12f; }
                m.BoxB(V(0, y, 0), V(0.14f, 0.12f, 0.14f), sa); m.Box(V(0, y + 0.05f, 0.072f), V(0.05f, 0.08f, 0.01f), Pal.Dark);
                m.Frustum(V(0, y + 0.12f, 0), 0.12f, 0, 0.18f, 4, Pal.Gold, Mathf.Pi / 4); k.G.Blob(V(0, y + 0.33f, 0), V(0.035f, 0.035f, 0.035f), Hex("#fff0a0"), 5, 3, 0, 2);
                using (k.Rot(V(0, y - 0.24f, 0.21f), 78, 0, 0)) { k.G.Disc(V(0, 0, 0), 0.06f, 10, Hex("#ffd45a")); for (int q = 0; q < 8; q++) { float a = q * Mathf.Tau / 8; k.G.Tri2(V(Mathf.Cos(a) * 0.065f, 0, Mathf.Sin(a) * 0.065f), V(Mathf.Cos(a + 0.2f) * 0.065f, 0, Mathf.Sin(a + 0.2f) * 0.065f), V(Mathf.Cos(a + 0.1f) * 0.1f, 0, Mathf.Sin(a + 0.1f) * 0.1f), Hex("#ffd45a")); } }
                foreach (float sx in Sides) m.Pennant(V(sx * 0.07f, y + 0.26f, 0.07f), V(sx * 0.07f, y + 0.14f, 0.07f), V(sx * 0.2f, y + 0.2f, 0.07f), team);
                foreach (float sx in Sides) m.Rod(V(sx * 0.07f, y + 0.12f, 0.07f), V(sx * 0.07f, y + 0.27f, 0.07f), 0.006f, Pal.DWood, 3);
                break;
            }
            case "starfall":
            {
                // Starfall Observatory: a round tower under a slotted dome, a brass telescope out of the slot, a fallen star caught on top
                Color dome = Hex("#4d5c8c"), brass = Hex("#c89a44");
                m.Frustum(V(0, 0.03f, 0), 0.3f, 0.28f, 0.06f, 10, marbleD, 0, null, 1, 0); m.Frustum(V(0, 0.09f, 0), 0.23f, 0.21f, 0.6f, 10, marble, 0, null, 1, 0);
                m.Frustum(V(0, 0.69f, 0), 0.245f, 0.245f, 0.04f, 10, Pal.Gold);
                m.Blob(V(0, 0.73f, 0), V(0.23f, 0.24f, 0.23f), dome, 10, 4, 0, 1, Hex("#5d6ea2"), true);
                for (int q = 0; q < 5; q++) { float lat = 8 + q * 17; var p = V(0, 0.73f + Mathf.Sin(Mathf.DegToRad(lat)) * 0.24f, Mathf.Cos(Mathf.DegToRad(lat)) * 0.233f); using (k.Rot(p, -lat, 0, 0)) m.Box(V(0, 0, 0), V(0.07f, 0.075f, 0.01f), Hex("#14182a")); }
                m.Rod(V(0, 0.8f, 0.06f), V(0, 1.06f, 0.36f), 0.032f, 0.04f, brass, 6); m.Rod(V(0, 1.06f, 0.36f), V(0, 1.1f, 0.405f), 0.044f, brass, 6); k.G.Disc(V(0, 1.1f, 0.405f) + V(0, 0.001f, 0.001f), 0.03f, 6, Hex("#bfe8ff"));
                m.Rod(V(0, 0.97f, 0), V(0, 1.12f, 0), 0.012f, Pal.Gold, 4);
                var sc = V(0, 1.24f, 0);
                foreach (float yaw in new[] { 0f, 90f }) using (k.At(sc, yaw)) for (int q = 0; q < 5; q++)
                {
                    float a = Mathf.Pi / 2 + q * Mathf.Tau / 5, ai = a + Mathf.Pi / 5, ap = a - Mathf.Pi / 5;
                    var tip = V(Mathf.Cos(a) * 0.13f, Mathf.Sin(a) * 0.13f, 0); var i0 = V(Mathf.Cos(ap) * 0.05f, Mathf.Sin(ap) * 0.05f, 0); var i1 = V(Mathf.Cos(ai) * 0.05f, Mathf.Sin(ai) * 0.05f, 0);
                    k.G.Tri2(V(0, 0, 0), i0, tip, Hex("#d8f4ff")); k.G.Tri2(V(0, 0, 0), tip, i1, Hex("#a8dcff"));
                }
                k.G.Blob(sc, V(0.045f, 0.045f, 0.045f), Hex("#ffffff"), 6, 3, 0, 3);
                foreach (var (p, s) in new[] { (V(-0.3f, 1.05f, -0.1f), 0.02f), (V(0.28f, 1.3f, -0.05f), 0.016f), (V(-0.18f, 1.45f, 0.05f), 0.014f) }) k.G.Blob(p, V(s, s, s), Hex("#e8f8ff"), 4, 2, 0, 5);
                for (int q = 0; q < 3; q++) { float a = Mathf.DegToRad(60 + q * 30); k.G.Box(V(Mathf.Cos(a) * 0.222f, 0.45f, Mathf.Sin(a) * 0.222f), V(0.035f, 0.1f, 0.035f), Hex("#ffe9a8")); }
                m.Box(V(0, 0.17f, 0.215f), V(0.07f, 0.14f, 0.012f), Pal.DWood);
                Cities.Banner(k, V(0.26f, 0.09f, 0.2f), team, 0.5f, 0.18f, 0.12f);
                break;
            }
            case "ironbastion":
            {
                // Iron Bastion: a squat tower plated in dark iron, riveted bands round it, crenels on top and a turret above, forge-light in its slits
                Color iron = Hex("#4a4e57"), ironL = Hex("#666b76"), rivet = Hex("#a3a9b4");
                m.BoxB(V(0, 0.03f, 0), V(0.58f, 0.1f, 0.58f), Hex("#5a5c62"), 0.88f, 0.88f);
                m.Frustum(V(0, 0.13f, 0), 0.27f, 0.24f, 0.5f, 8, iron, Mathf.Pi / 8, null, 1, 0);
                foreach (float y in new[] { 0.2f, 0.42f })
                {
                    float r = 0.27f - (y - 0.13f) * 0.06f + 0.012f; m.Frustum(V(0, y, 0), r, r, 0.04f, 8, ironL, Mathf.Pi / 8, null, 1, 0);
                    for (int q = 0; q < 16; q++) { float a = q * Mathf.Tau / 16; m.Box(V(Mathf.Cos(a) * r * 0.96f, y + 0.02f, Mathf.Sin(a) * r * 0.96f), V(0.014f, 0.014f, 0.014f), rivet); }
                }
                m.Frustum(V(0, 0.63f, 0), 0.25f, 0.28f, 0.06f, 8, ironL, Mathf.Pi / 8);
                for (int q = 0; q < 8; q++) { float a = q * Mathf.Tau / 8 + Mathf.Pi / 8; using (k.At(V(Mathf.Cos(a) * 0.245f, 0.69f, Mathf.Sin(a) * 0.245f), -Mathf.RadToDeg(a) + 90)) m.BoxB(V(0, 0, 0), V(0.09f, 0.09f, 0.06f), iron); }
                m.Frustum(V(0, 0.69f, -0.02f), 0.12f, 0.11f, 0.36f, 8, iron, Mathf.Pi / 8, null, 1, 0); m.Frustum(V(0, 0.82f, -0.02f), 0.13f, 0.13f, 0.03f, 8, ironL, Mathf.Pi / 8);
                m.Frustum(V(0, 1.05f, -0.02f), 0.14f, 0, 0.22f, 8, team, Mathf.Pi / 8); m.Rod(V(0, 1.27f, -0.02f), V(0, 1.36f, -0.02f), 0.01f, Pal.Gold, 3);
                m.Box(V(0, 0.24f, 0.25f), V(0.12f, 0.2f, 0.03f), Hex("#1e1f24")); for (int q = -1; q <= 1; q++) m.Box(V(q * 0.035f, 0.24f, 0.268f), V(0.008f, 0.2f, 0.008f), rivet);
                m.Box(V(0, 0.35f, 0.268f), V(0.13f, 0.02f, 0.01f), Pal.Gold);
                foreach (var (a, y) in new[] { (1.15f, 0.52f), (1.99f, 0.52f), (1.57f, 0.92f), (0.6f, 0.34f), (2.55f, 0.34f) })
                {
                    float r = y > 0.8f ? 0.113f : 0.252f - (y - 0.13f) * 0.06f; k.G.Box(V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r - (y > 0.8f ? 0.02f : 0)), V(0.022f, 0.07f, 0.022f), Hex("#ff9a3a"));
                }
                Cities.Smoke(k, V(0.1f, 0.75f, -0.15f), 0.9f, Hex("#8a8a90"));
                Cities.Banner(k, V(-0.22f, 0.69f, -0.12f), team, 0.32f, 0.18f, 0.12f, Pal.Dark);
                break;
            }
            case "arcanenexus":
            {
                // Arcane Nexus: a dark spire ringed with runes, violet shards of crystal turning about it in the air
                Color dk = Hex("#3b3150"), vio = Hex("#9a5ae0"), glow = Hex("#d3a8ff");
                m.Frustum(V(0, 0.03f, 0), 0.3f, 0.29f, 0.05f, 12, Hex("#5a5068"), 0, null, 1, 0); m.Frustum(V(0, 0.08f, 0), 0.18f, 0.16f, 0.06f, 8, dk);
                for (int q = 0; q < 16; q++) { float a0 = q * Mathf.Tau / 16, a1 = (q + 1) * Mathf.Tau / 16; k.G.Rod(V(Mathf.Cos(a0) * 0.25f, 0.085f, Mathf.Sin(a0) * 0.25f), V(Mathf.Cos(a1) * 0.25f, 0.085f, Mathf.Sin(a1) * 0.25f), 0.008f, glow, 3); }
                for (int q = 0; q < 8; q++) { float a = q * Mathf.Tau / 8 + 0.2f; k.G.Box(V(Mathf.Cos(a) * 0.215f, 0.085f, Mathf.Sin(a) * 0.215f), V(0.03f, 0.006f, 0.012f), glow); }
                m.Frustum(V(0, 0.14f, 0), 0.09f, 0.035f, 1.0f, 6, dk, 0, null, 1, 0);
                foreach (float y in new[] { 0.36f, 0.66f, 0.92f }) { float r = 0.09f - 0.055f * (y - 0.14f) + 0.006f; m.Frustum(V(0, y, 0), r, r, 0.025f, 6, Pal.Gold); }
                k.G.Box(V(0, 0.5f, 0.072f), V(0.02f, 0.16f, 0.006f), glow);
                k.G.Frustum(V(0, 1.14f, 0), 0, 0.06f, 0.09f, 6, glow); k.G.Frustum(V(0, 1.23f, 0), 0.06f, 0, 0.22f, 6, glow); k.G.Blob(V(0, 1.24f, 0), V(0.03f, 0.03f, 0.03f), Hex("#ffffff"), 5, 3, 0, 2);
                foreach (var (a, y, s) in new[] { (0.3f, 0.45f, 1f), (1.35f, 0.8f, 0.8f), (2.4f, 0.55f, 0.9f), (3.5f, 0.95f, 0.75f), (4.5f, 0.4f, 1f), (5.5f, 0.7f, 0.85f) })
                {
                    var p = V(Mathf.Cos(a) * 0.27f, y, Mathf.Sin(a) * 0.27f);
                    using (k.Rot(p, 12 * Mathf.Sin(a * 3), 0, 15 * Mathf.Cos(a * 2))) { m.Frustum(V(0, -0.08f * s, 0), 0, 0.04f * s, 0.08f * s, 4, vio, a, glow); m.Frustum(V(0, 0, 0), 0.04f * s, 0, 0.15f * s, 4, Pal.Lt(vio, 0.2f), a); }
                    k.G.Blob(p, V(0.018f, 0.018f, 0.018f), glow, 4, 2, 0, 3);
                }
                using (k.Rot(V(0, 0.68f, 0), 16, 0, -8)) for (int q = 0; q < 14; q++) { float a0 = q * Mathf.Tau / 14, a1 = (q + 0.55f) * Mathf.Tau / 14; k.G.Rod(V(Mathf.Cos(a0) * 0.27f, 0, Mathf.Sin(a0) * 0.27f), V(Mathf.Cos(a1) * 0.27f, 0, Mathf.Sin(a1) * 0.27f), 0.005f, Hex("#b98aff"), 3); }
                Cities.Banner(k, V(0.24f, 0.08f, 0.2f), team, 0.45f, 0.18f, 0.12f, dk);
                break;
            }
            case "eternalforum":
            {
                // Eternal Forum: a round temple of marble columns under a golden dome, statues on plinths before its steps
                m.Frustum(V(0, 0.03f, 0), 0.32f, 0.31f, 0.05f, 16, marbleD, 0, null, 1, 0); m.Frustum(V(0, 0.08f, 0), 0.29f, 0.28f, 0.05f, 16, marble, 0, null, 1, 0);
                m.Frustum(V(0, 0.13f, 0), 0.17f, 0.17f, 0.42f, 12, marbleD, 0, null, 1, 0); m.Box(V(0, 0.24f, 0.17f), V(0.08f, 0.2f, 0.01f), Hex("#4a3a2a"));
                for (int q = 0; q < 12; q++) { float a = q * Mathf.Tau / 12 + Mathf.Pi / 12; var p = V(Mathf.Cos(a) * 0.245f, 0.13f, Mathf.Sin(a) * 0.245f); m.Frustum(p, 0.022f, 0.019f, 0.4f, 6, Colors.White.Lerp(marble, 0.5f), 0, null, 1, 0); m.BoxB(p + V(0, 0.38f, 0), V(0.05f, 0.025f, 0.05f), marble); }
                m.Frustum(V(0, 0.53f, 0), 0.28f, 0.28f, 0.06f, 16, marble, 0, marbleD); m.Frustum(V(0, 0.59f, 0), 0.26f, 0.26f, 0.018f, 16, Pal.Gold);
                m.Frustum(V(0, 0.608f, 0), 0.21f, 0.2f, 0.08f, 16, marbleD, 0, null, 1, 0);
                m.Blob(V(0, 0.68f, 0), V(0.2f, 0.2f, 0.2f), Pal.Gold, 12, 4, 0, 1, Hex("#f6d468"), true);
                m.Frustum(V(0, 0.87f, 0), 0.05f, 0.045f, 0.08f, 8, marble, 0, null, 1, 0); m.Blob(V(0, 0.95f, 0), V(0.05f, 0.04f, 0.05f), Pal.Gold, 6, 3, 0, 1, null, true); m.Rod(V(0, 0.98f, 0), V(0, 1.12f, 0), 0.01f, Pal.Gold, 4); m.Blob(V(0, 1.13f, 0), V(0.022f, 0.022f, 0.022f), Pal.Gold, 4, 3, 0, 2);
                foreach (float sx in Sides)
                {
                    var b = V(sx * 0.2f, 0.03f, 0.27f); m.BoxB(b, V(0.07f, 0.12f, 0.07f), marbleD); var st = b + V(0, 0.12f, 0);
                    m.Frustum(st, 0.03f, 0.02f, 0.13f, 6, Hex("#f6f2e8")); m.Blob(st + V(0, 0.15f, 0), V(0.022f, 0.025f, 0.022f), Hex("#f6f2e8"), 5, 3, 0, 1);
                    m.Rod(st + V(sx * 0.02f, 0.11f, 0), st + V(sx * 0.06f, 0.2f, 0.01f), 0.008f, Hex("#f6f2e8"), 3); k.G.Blob(st + V(sx * 0.062f, 0.21f, 0.01f), V(0.015f, 0.015f, 0.015f), Pal.Gold, 4, 2, 0, 2);
                }
                using (k.At(V(0, 0.565f, 0.28f), 0)) m.Box(V(0, 0, 0), V(0.12f, 0.03f, 0.008f), team);
                break;
            }
            case "admiralty":
            {
                // Grand Admiralty: a stone hall on the quay with an anchor over its door, its lighthouse tower behind, a ship's masts at the mooring
                Color stone = Hex("#cfc8b8"), stoneD = Hex("#a9a294"), sea = Hex("#3f7fae");
                m.BoxB(V(0, 0.03f, 0), V(0.62f, 0.03f, 0.56f), stoneD); m.Box(V(0.19f, 0.058f, 0.14f), V(0.22f, 0.006f, 0.24f), sea, 1, 1, Hex("#4f93c4"));
                m.BoxB(V(-0.08f, 0.06f, -0.04f), V(0.36f, 0.28f, 0.26f), stone); m.Gable(V(-0.08f, 0.34f, -0.04f), 0.4f, 0.3f, 0.14f, team, stone);
                m.Box(V(-0.08f, 0.1f, 0.092f), V(0.07f, 0.08f, 0.012f), Pal.DWood);
                foreach (float sx in Sides) { m.Box(V(-0.08f + sx * 0.13f, 0.2f, 0.092f), V(0.04f, 0.08f, 0.012f), Hex("#2a3550")); }
                // the anchor, in gold, over the door
                var an = V(-0.08f, 0.22f, 0.097f); Color ag = Pal.Gold; const float A = 1.5f;
                m.Box(an + V(0, 0.005f, 0) * A, V(0.012f, 0.1f, 0.006f) * A, ag); m.Box(an + V(0, 0.04f, 0) * A, V(0.06f, 0.01f, 0.006f) * A, ag); m.Box(an + V(0, 0.062f, 0) * A, V(0.022f, 0.022f, 0.006f) * A, ag);
                for (int q = 0; q < 6; q++) { float a0 = Mathf.Pi * (1.1f + 0.8f * q / 6), a1 = Mathf.Pi * (1.1f + 0.8f * (q + 1) / 6); m.Rod(an + V(Mathf.Cos(a0) * 0.045f, Mathf.Sin(a0) * 0.045f, 0) * A, an + V(Mathf.Cos(a1) * 0.045f, Mathf.Sin(a1) * 0.045f, 0) * A, 0.008f, ag, 3); }
                // the light tower at the back
                var tw = V(-0.16f, 0.06f, -0.17f);
                m.BoxB(tw, V(0.18f, 1.0f, 0.18f), stone, 0.82f, 0.82f); foreach (float y in new[] { 0.34f, 0.68f }) m.BoxB(tw + V(0, y, 0), V(0.17f - y * 0.03f, 0.03f, 0.17f - y * 0.03f), stoneD);
                m.BoxB(tw + V(0, 1.0f, 0), V(0.19f, 0.03f, 0.19f), stoneD); k.G.Frustum(tw + V(0, 1.03f, 0), 0.055f, 0.055f, 0.11f, 6, Hex("#fff0a0"));
                for (int q = 0; q < 4; q++) { float a = q * Mathf.Pi / 2 + Mathf.Pi / 4; m.Rod(tw + V(Mathf.Cos(a) * 0.075f, 1.03f, Mathf.Sin(a) * 0.075f), tw + V(Mathf.Cos(a) * 0.075f, 1.14f, Mathf.Sin(a) * 0.075f), 0.008f, Pal.Dark, 3); }
                m.Frustum(tw + V(0, 1.14f, 0), 0.11f, 0, 0.14f, 4, Hex("#2f5a8a"), Mathf.Pi / 4); m.Rod(tw + V(0, 1.28f, 0), tw + V(0, 1.38f, 0), 0.008f, Pal.Gold, 3);
                m.Box(tw + V(0, 0.84f, 0.077f), V(0.04f, 0.08f, 0.012f), Pal.Dark);
                // a ship at the mooring: hull and two masts with furled sails
                var sh = V(0.2f, 0.06f, 0.14f);
                m.Box(sh + V(0, 0.035f, 0), V(0.09f, 0.06f, 0.24f), Hex("#6e4527"), 1.3f, 1.08f); m.Box(sh + V(0, 0.067f, 0), V(0.1f, 0.006f, 0.24f), Pal.LWood);
                foreach (var (z, h) in new[] { (-0.05f, 0.72f), (0.06f, 0.6f) })
                {
                    m.Rod(sh + V(0, 0.07f, z), sh + V(0, h, z), 0.008f, 0.006f, Pal.DWood, 4);
                    foreach (float y in new[] { h * 0.55f, h * 0.85f }) { m.Rod(sh + V(-0.1f, y, z), sh + V(0.1f, y, z), 0.005f, Pal.DWood, 3); m.Quad2(sh + V(-0.09f, y - 0.005f, z), sh + V(0.09f, y - 0.005f, z), sh + V(0.08f, y - 0.1f, z + 0.015f), sh + V(-0.08f, y - 0.1f, z + 0.015f), Pal.Ivory); }
                    m.Pennant(sh + V(0, h + 0.06f, z), sh + V(0, h - 0.02f, z), sh + V(0.11f, h + 0.02f, z), team);
                }
                m.Rod(sh + V(0, 0.06f, -0.12f), V(0.06f, 0.06f, -0.04f), 0.004f, Pal.Ivory, 3);
                break;
            }
            default:
                m.Frustum(V(0, 0.03f, 0), 0.08f, 0.05f, 0.9f, 4, marble, Mathf.Pi / 4, null, 1, 0); m.Frustum(V(0, 0.93f, 0), 0.055f, 0, 0.12f, 4, Pal.Gold, Mathf.Pi / 4);
                break;
        }
    }

    /// A wonder (or anything else) half built: a shell of new stone in a cage of poles and planks, a crane over it. `size` is the
    /// width of the footprint; `high` how tall the finished thing will stand.
    public static void Works(Kit k, float size, float high, Color team)
    {
        var m = k.S; float w = size / 2;
        m.BoxB(V(0, 0, 0), V(size * 0.8f, high * 0.3f, size * 0.7f), Hex("#e3dccb"), 0.96f, 0.96f, Hex("#cfc6ae")); m.BoxB(V(-w * 0.3f, high * 0.3f, -w * 0.2f), V(size * 0.35f, high * 0.18f, size * 0.4f), Hex("#d8d0bc"));
        foreach (float sx in Sides) foreach (float sz in Sides) { m.Rod(V(sx * w, 0, sz * w * 0.9f), V(sx * w, high * 0.85f, sz * w * 0.9f), 0.014f, Pal.Wood, 4); }
        for (int q = 1; q <= 3; q++)
        {
            float y = high * 0.85f * q / 3.2f;
            foreach (float sz in Sides) { m.Rod(V(-w, y, sz * w * 0.9f), V(w, y, sz * w * 0.9f), 0.01f, Pal.LWood, 3); m.Rod(V(-w, y - high * 0.26f, sz * w * 0.9f), V(w, y, sz * w * 0.9f), 0.007f, Pal.Wood, 3); }
            foreach (float sx in Sides) m.Rod(V(sx * w, y, -w * 0.9f), V(sx * w, y, w * 0.9f), 0.01f, Pal.LWood, 3);
            m.Box(V(0, y + 0.012f, w * 0.9f), V(size, 0.012f, 0.07f), Pal.LWood, 1, 1, null, true);
        }
        // the crane, a block hanging from it
        m.Rod(V(w * 0.7f, 0, -w * 0.7f), V(w * 0.7f, high, -w * 0.7f), 0.018f, Pal.DWood, 4); m.Rod(V(w * 0.7f, high, -w * 0.7f), V(-w * 0.3f, high * 1.12f, w * 0.1f), 0.014f, Pal.DWood, 4);
        m.Rod(V(-w * 0.3f, high * 1.12f, w * 0.1f), V(-w * 0.3f, high * 0.72f, w * 0.1f), 0.004f, Pal.Ivory, 3); m.BoxB(V(-w * 0.3f, high * 0.62f, w * 0.1f), V(0.09f, 0.08f, 0.08f), Hex("#efeadc"));
        m.Pennant(V(w * 0.7f, high + 0.12f, -w * 0.7f), V(w * 0.7f, high + 0.02f, -w * 0.7f), V(w * 0.7f + 0.16f, high + 0.07f, -w * 0.68f), team);
        foreach (var (x, z) in new[] { (w * 1.1f, w * 0.6f), (-w * 1.1f, w * 0.7f) }) m.BoxB(V(x, 0, z), V(0.1f, 0.07f, 0.08f), Hex("#dedbd2"));
    }
    public static void Scaffold(Kit k, string id, Color team)
    {
        if (Mood.Cur.Textured && GrimWonders.Scaffold(k, id, team)) return;
        k.S.Frustum(V(0, 0, 0), 0.34f, 0.32f, 0.03f, 8, Hex("#cfc6ae"));
        using var _ = k.At(V(0, 0.03f, 0));
        Works(k, 0.44f, id is "skyspire" or "greatwork" or "beacon" or "cloudforge" or "starfall" or "arcanenexus" or "eternalforum" or "admiralty" ? 1.3f : id is "ironbastion" or "mirror" or "emberthrone" ? 1.0f : 0.8f, team);
    }
}
