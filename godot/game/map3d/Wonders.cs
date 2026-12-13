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
        k.S.Frustum(V(0, 0, 0), 0.34f, 0.32f, 0.03f, 8, Hex("#cfc6ae"));
        using var _ = k.At(V(0, 0.03f, 0));
        Works(k, 0.44f, id is "skyspire" or "greatwork" or "beacon" or "cloudforge" ? 1.3f : 0.8f, team);
    }
}
