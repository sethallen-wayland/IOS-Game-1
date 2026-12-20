// Potential Graphic Change (a sample): the wonders rebuilt for the "Grim (textured)" mood. Each is heavier, older and more
// worn than its bright counterpart in Wonders.cs (which the other moods keep): weathered marble and megaliths, gilt rubbed
// through to the bronze, verdigris, soot and fire. Every part says what it is made of, so the texture set lands where it
// belongs whatever the realm's own building materials are. Four materials are the wonders' own (ids 77 to 80, at the top
// of the range so that other additions can take 71 to 76): see art/grim/source/gen_wonders.py.
using System;
using Godot;
using static Meridian.Game.Map3D.GrimTex;

namespace Meridian.Game.Map3D;

public static partial class GrimTex
{
    public const int Marble = 77, Gilt = 78, Verdigris = 79, Megalith = 80;
    /// The id of the first of the wonders' materials.
    const int WonderFirst = Marble;
    // (properties, not fields: the other part of the class reads them while its own fields are being set up)
    static string[] WonderNames => new[] { "marble", "gilt", "verdigris", "megalith" };
    static (int layer, float scale, float real, float depth)[] WonderDefs => new[]
    {
        (0, 2.2f, 1.45f, 1.3f), (0, 3.0f, 1.35f, 1.0f), (0, 3.0f, 1.4f, 1.1f), (0, 1.5f, 1.3f, 1.5f),
    };
}

public static class GrimWonders
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Color Hex(string h) => new Color(h);
    static readonly float[] Sides = { -1f, 1f };

    struct Made : IDisposable { readonly int was; public Made(int mat) { was = MB.Force; MB.Force = mat; } public void Dispose() => MB.Force = was; }
    static Made Of(int mat) => new Made(mat);
    /// Painted colour only (clouds, water, smoke): no texture at all.
    struct Bare : IDisposable
    {
        readonly Kit k; readonly int force, mat;
        public Bare(Kit k) { this.k = k; force = MB.Force; mat = k.Mat; MB.Force = 0; k.Mat = 0; }
        public void Dispose() { MB.Force = force; k.Mat = mat; }
    }

    // the painted colours under the textures (they matter where a material keeps some of the paint)
    static readonly Color MarbleC = Hex("#c9c1b0"), MarbleD = Hex("#a59d8c"), GiltC = Hex("#b8913e"), BronzeC = Hex("#5e8a74"),
        StoneC = Hex("#8a867c"), StoneD = Hex("#6a665e"), Soot = Hex("#2a2622"), Fire = Hex("#ff8a2a"), FireL = Hex("#ffc85a"),
        Coal = Hex("#ff5a1a"), Wood = Hex("#4a3424"), WoodD = Hex("#2e2016"), IronC = Hex("#5e5e64"), Leaf = Hex("#3e4e2a"),
        Water = Hex("#2e4450"), Ghost = Hex("#9fd0e8"), GhostL = Hex("#dff4ff");

    /// Builds the wonder's textured model; false where there is none (the plain one is used).
    public static bool Build(Kit k, string id, Color team)
    {
        var map = MB.MatMap; var floors = MB.FloorSwap; int force = MB.Force;
        MB.MatMap = null; MB.FloorSwap = null;
        try
        {
            switch (id)
            {
                case "standingstones": StandingStones(k, team); break;
                case "sunpyramid": SunPyramid(k, team); break;
                case "gardens": Gardens(k, team); break;
                case "mirror": Mirror(k, team); break;
                case "records": Records(k, team); break;
                case "beacon": Beacon(k, team); break;
                case "anvil": Anvil(k, team); break;
                case "moonwell": Moonwell(k, team); break;
                case "heroeshall": HeroesHall(k, team); break;
                case "cloudforge": CloudForge(k, team); break;
                case "emberthrone": EmberThrone(k, team); break;
                case "grandbazaar": Bazaar(k, team); break;
                case "skyspire": SkySpire(k, team); break;
                case "starfall": Starfall(k, team); break;
                case "ironbastion": IronBastion(k, team); break;
                case "arcanenexus": Nexus(k, team); break;
                case "eternalforum": Forum(k, team); break;
                case "admiralty": Admiralty(k, team); break;
                case "greatwork": GreatWork(k, team); break;
                default: return false;
            }
            return true;
        }
        finally { MB.MatMap = map; MB.FloorSwap = floors; MB.Force = force; }
    }

    /// Half built, in the grim way: old stone footings, a raw shell of the wonder's own stone, a cage of tarred poles, a crane.
    public static bool Scaffold(Kit k, string id, Color team)
    {
        var map = MB.MatMap; var floors = MB.FloorSwap; int force = MB.Force;
        MB.MatMap = null; MB.FloorSwap = null;
        try
        {
            var m = k.S;
            int stone = id switch
            {
                "sunpyramid" or "mirror" or "grandbazaar" => Sandstone, "standingstones" or "moonwell" => Megalith,
                "emberthrone" or "cloudforge" or "ironbastion" or "anvil" => Fieldstone, "arcanenexus" => Obsidian,
                "heroeshall" => Timber, "beacon" or "admiralty" => Seastone, _ => Marble,
            };
            float high = id is "skyspire" or "greatwork" or "beacon" or "cloudforge" or "starfall" or "arcanenexus" or "eternalforum" or "admiralty" ? 1.3f
                : id is "ironbastion" or "mirror" or "emberthrone" ? 1.0f : 0.8f;
            using (Of(Flagstone)) m.Frustum(V(0, 0, 0), 0.36f, 0.34f, 0.03f, 8, StoneD);
            using var _ = k.At(V(0, 0.03f, 0));
            float w = 0.24f;
            // the shell: courses of new stone, ragged at the top, a doorway left open
            using (Of(stone))
            {
                m.BoxB(V(0, 0, 0), V(0.4f, high * 0.22f, 0.36f), MarbleC, 0.97f, 0.97f);
                m.BoxB(V(-0.06f, high * 0.22f, -0.04f), V(0.26f, high * 0.14f, 0.26f), MarbleC);
                m.BoxB(V(0.1f, high * 0.36f, -0.08f), V(0.1f, high * 0.1f, 0.12f), MarbleD);
                foreach (var (x, z, r) in new[] { (0.3f, 0.22f, 0f), (-0.32f, 0.2f, 20f), (0.26f, -0.26f, 40f) })
                    using (k.At(V(x, 0, z), r)) { m.BoxB(V(0, 0, 0), V(0.09f, 0.05f, 0.06f), MarbleD); m.BoxB(V(0.01f, 0.05f, 0), V(0.08f, 0.045f, 0.055f), MarbleC); }
            }
            using (Of(Timber)) m.Box(V(0, high * 0.07f, 0.181f), V(0.07f, high * 0.14f, 0.01f), WoodD);
            // the cage of poles, its ledgers and braces, planks at each lift
            using (Of(Timber))
            {
                foreach (float sx in Sides) foreach (float sz in Sides) m.Rod(V(sx * w, 0, sz * w * 0.85f), V(sx * w, high * 0.8f, sz * w * 0.85f), 0.012f, Wood, 4);
                for (int q = 1; q <= 3; q++)
                {
                    float y = high * 0.8f * q / 3.2f;
                    foreach (float sz in Sides) { m.Rod(V(-w, y, sz * w * 0.85f), V(w, y, sz * w * 0.85f), 0.008f, Wood, 3); m.Rod(V(-w, y - high * 0.24f, sz * w * 0.85f), V(w, y, sz * w * 0.85f), 0.006f, WoodD, 3); }
                    foreach (float sx in Sides) m.Rod(V(sx * w, y, -w * 0.85f), V(sx * w, y, w * 0.85f), 0.008f, Wood, 3);
                    m.Box(V(0, y + 0.01f, w * 0.85f), V(w * 2.1f, 0.01f, 0.06f), Wood, 1, 1, null, true);
                }
                // the treadwheel crane
                m.Rod(V(w * 0.8f, 0, -w * 0.8f), V(w * 0.8f, high * 1.05f, -w * 0.8f), 0.016f, WoodD, 4);
                m.Rod(V(w * 0.8f, high * 1.05f, -w * 0.8f), V(-w * 0.4f, high * 1.18f, w * 0.1f), 0.012f, WoodD, 4);
                using (k.Rot(V(w * 1.2f, 0.07f, -w * 0.2f), 0, 0, 90)) m.Frustum(V(0, -0.025f, 0), 0.07f, 0.07f, 0.05f, 10, Wood, 0, null, 1, 2);
            }
            using (Of(Leather)) m.Rod(V(-w * 0.4f, high * 1.18f, w * 0.1f), V(-w * 0.4f, high * 0.7f, w * 0.1f), 0.004f, Hex("#3a2a1a"), 3);
            using (Of(stone)) m.BoxB(V(-w * 0.4f, high * 0.6f, w * 0.1f), V(0.08f, 0.08f, 0.07f), MarbleC);
            using (Of(Dyed)) m.Pennant(V(w * 0.8f, high * 1.05f + 0.12f, -w * 0.8f), V(w * 0.8f, high * 1.05f + 0.02f, -w * 0.8f), V(w * 0.8f + 0.16f, high * 1.05f + 0.07f, -w * 0.78f), team);
            Brazier(k, V(-0.3f, 0, 0.26f), 0.7f);
            return true;
        }
        finally { MB.MatMap = map; MB.FloorSwap = floors; MB.Force = force; }
    }

    // ---------- shared pieces ----------

    /// A round or many-sided stepped base of worn flags.
    static void Steps(Kit k, float r, int n, int steps, float h, int mat, Color col, float rot = 0)
    {
        using (Of(mat)) for (int q = 0; q < steps; q++) k.S.Frustum(V(0, q * h, 0), r - q * 0.03f, r - q * 0.03f - 0.004f, h, n, q % 2 == 0 ? col : Pal.Dk(col, 0.9f), rot, null, 1, 0);
    }
    /// An iron fire-basket on three legs, burning.
    static void Brazier(Kit k, Vector3 p, float s = 1)
    {
        var m = k.S;
        using (Of(Iron))
        {
            foreach (float a in new[] { 0.3f, 2.4f, 4.5f }) m.Rod(p + V(Mathf.Cos(a) * 0.05f, 0, Mathf.Sin(a) * 0.05f) * s, p + V(0, 0.2f, 0) * s, 0.008f * s, IronC, 3);
            m.Frustum(p + V(0, 0.18f, 0) * s, 0.025f * s, 0.065f * s, 0.06f * s, 7, IronC, 0, Soot);
        }
        k.G.Disc(p + V(0, 0.243f, 0) * s, 0.055f * s, 7, Coal);
        k.G.Frustum(p + V(0, 0.24f, 0) * s, 0.05f * s, 0, 0.16f * s, 5, Fire); k.G.Frustum(p + V(0.008f, 0.24f, 0.004f) * s, 0.028f * s, 0, 0.1f * s, 4, FireL);
        using (new Bare(k)) Cities.Smoke(k, p + V(0, 0.38f, 0) * s, 0.7f * s, Hex("#8a8682"));
    }
    /// A fluted column with a base and a capital.
    static void Column(Kit k, Vector3 p, float r, float h, int mat = Marble, Color? col = null)
    {
        var m = k.S; var c = col ?? MarbleC;
        using (Of(mat))
        {
            m.BoxB(p, V(r * 2.6f, r * 0.6f, r * 2.6f), Pal.Dk(c, 0.92f));
            m.Frustum(p + V(0, r * 0.6f, 0), r * 1.15f, r, r * 0.4f, 10, c, 0, null, 1, 0);
            m.Frustum(p + V(0, r, 0), r, r * 0.86f, h - r * 2.2f, 10, c, 0, null, 1, 0);
            m.Frustum(p + V(0, h - r * 1.2f, 0), r * 0.86f, r * 1.3f, r * 0.6f, 10, c, 0, null, 1, 0);
            m.BoxB(p + V(0, h - r * 0.6f, 0), V(r * 2.8f, r * 0.6f, r * 2.8f), Pal.Dk(c, 0.95f));
        }
    }
    /// A robed figure of stone on a plinth, one arm raised.
    static void Statue(Kit k, Vector3 p, float s, int mat, Color col, float yaw = 0, bool raise = true)
    {
        var m = k.S;
        using (Of(mat))
        using (k.At(p, yaw, s))
        {
            m.BoxB(V(0, 0, 0), V(0.11f, 0.1f, 0.11f), Pal.Dk(col, 0.85f)); m.BoxB(V(0, 0.1f, 0), V(0.13f, 0.015f, 0.13f), Pal.Dk(col, 0.8f));
            m.Frustum(V(0, 0.115f, 0), 0.045f, 0.028f, 0.16f, 7, col); m.Frustum(V(0, 0.27f, 0), 0.03f, 0.024f, 0.04f, 6, col);
            m.Blob(V(0, 0.335f, 0.004f), V(0.022f, 0.027f, 0.023f), col, 6, 3, 0.05f, 2);
            m.Rod(V(-0.03f, 0.27f, 0), V(-0.04f, 0.16f, 0.02f), 0.011f, col, 4);
            if (raise) m.Rod(V(0.03f, 0.28f, 0), V(0.07f, 0.4f, 0.01f), 0.011f, col, 4); else m.Rod(V(0.03f, 0.27f, 0), V(0.045f, 0.17f, 0.02f), 0.011f, col, 4);
            m.Frustum(V(0, 0.115f, 0.01f), 0.05f, 0.04f, 0.04f, 7, Pal.Dk(col, 0.9f));
        }
    }
    static void Banner(Kit k, Vector3 b, Color team, float poleH, float len = 0.18f, float hh = 0.12f)
    {
        var m = k.S;
        using (Of(Timber)) m.Rod(b - V(0, 0.04f, 0), b + V(0, poleH, 0), 0.01f, WoodD, 4);
        using (Of(Dyed)) m.Flag(b + V(0, poleH, 0), V(len, 0, 0.03f), hh, team, true);
        using (Of(Iron)) m.Frustum(b + V(0, poleH, 0), 0.012f, 0, 0.04f, 4, IronC);
    }
    /// Fallen and cut stones lying about.
    static void Rubble(Kit k, Vector3 p, int n, int mat, Color col, int seed, float spread = 0.08f)
    {
        var g = new Rng(seed, 77);
        using (Of(mat)) for (int q = 0; q < n; q++)
        {
            var at = p + V(g.R(-spread, spread), 0, g.R(-spread, spread));
            using (k.At(at, g.R(0, 90))) k.S.BoxB(V(0, 0, 0), V(g.R(0.025f, 0.05f), g.R(0.018f, 0.035f), g.R(0.025f, 0.045f)), Pal.Dk(col, g.R(0.8f, 1f)));
        }
    }
    /// A ring of something (rods laid round a circle).
    static void Ring(MB m, Vector3 c, float r, float t, int n, Color col, int sides = 4)
    {
        for (int q = 0; q < n; q++) { float a0 = q * Mathf.Tau / n, a1 = (q + 1) * Mathf.Tau / n; m.Rod(c + V(Mathf.Cos(a0) * r, 0, Mathf.Sin(a0) * r), c + V(Mathf.Cos(a1) * r, 0, Mathf.Sin(a1) * r), t, col, sides); }
    }
    /// Battlements round a circle.
    static void Crenels(Kit k, Vector3 c, float r, float h, int n, Color col, float rot = 0)
    {
        for (int q = 0; q < n; q++) { float a = rot + q * Mathf.Tau / n; using (k.At(c + V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), -Mathf.RadToDeg(a) + 90)) k.S.BoxB(V(0, 0, 0), V(r * Mathf.Tau / n * 0.55f, h, h * 0.8f), col); }
    }
    /// A cypress or a palm, for the gardens and courts.
    static void Cypress(Kit k, Vector3 p, float h)
    {
        using (Of(Bark)) k.S.Rod(p, p + V(0, h * 0.25f, 0), 0.012f, WoodD, 4);
        using (Of(Pinefoliage)) { k.S.Blob(p + V(0, h * 0.55f, 0), V(0.045f, h * 0.45f, 0.045f), Hex("#2a3a22"), 6, 4, 0.15f, (int)(p.X * 100)); }
    }
    static void Palm(Kit k, Vector3 p, float s, int seed)
    {
        var m = k.S; var top = p + V(0.03f * s, 0.5f * s, 0);
        using (Of(Bark)) { m.Rod(p, p + V(0.012f, 0.25f, 0) * s, 0.018f * s, 0.014f * s, Wood, 5); m.Rod(p + V(0.012f, 0.25f, 0) * s, top, 0.014f * s, 0.01f * s, Wood, 5); }
        using (Of(Leaves))
            for (int q = 0; q < 7; q++)
            {
                float a = q * Mathf.Tau / 7 + seed; var mid = top + V(Mathf.Cos(a) * 0.08f, 0.03f, Mathf.Sin(a) * 0.08f) * s; var tip = top + V(Mathf.Cos(a) * 0.16f, -0.06f, Mathf.Sin(a) * 0.16f) * s;
                var side = V(-Mathf.Sin(a), 0, Mathf.Cos(a)) * 0.03f * s;
                m.Tri2(top, mid + side, mid - side, Leaf); m.Tri2(mid + side, tip, mid - side, Pal.Dk(Leaf, 0.85f));
            }
    }

    // ---------- the wonders ----------

    static void StandingStones(Kit k, Color team)
    {
        var m = k.S;
        using (Of(Turf)) m.Frustum(V(0, 0, 0), 0.4f, 0.39f, 0.03f, 14, Hex("#4a5a30"));
        using (Of(Mossflag)) m.Frustum(V(0, 0.03f, 0), 0.2f, 0.2f, 0.008f, 10, StoneD);
        var g = new Rng(5, 31);
        float[] hs = { 0.66f, 0.7f, 0.5f, 0.58f, 0.44f, 0.6f, 0.38f, 0.54f, 0.62f, 0.68f };
        var tops = new Vector3[10];
        using (Of(Megalith))
        {
            for (int q = 0; q < 10; q++)
            {
                float a = Mathf.DegToRad(-90 - 18 + q * 36), r = 0.29f; var p = V(Mathf.Cos(a) * r, 0.03f, Mathf.Sin(a) * r);
                bool lint = q is 0 or 1 or 5 or 6; float tilt = lint ? 0 : g.R(-9, 9);
                bool fallen = q == 4;
                if (fallen) { using (k.Rot(p + V(0.06f, 0.03f, 0.05f), 0, -Mathf.RadToDeg(a), 84)) Stone(k, hs[q], 0.07f, q); tops[q] = p; continue; }
                using (k.Rot(p, -Mathf.Sin(a) * tilt, Mathf.RadToDeg(-a), Mathf.Cos(a) * tilt)) Stone(k, hs[q], 0.075f, q);
                tops[q] = p + V(0, hs[q], 0);
            }
            foreach (var (i, j) in new[] { (0, 1), (5, 6) })
            {
                float y = Mathf.Min(tops[i].Y, tops[j].Y); var a = tops[i]; var b = tops[j]; a.Y = b.Y = y;
                var mid = (a + b) / 2; float am = Mathf.RadToDeg(Mathf.Atan2(b.Z - a.Z, b.X - a.X));
                using (k.At(mid, -am)) m.BoxB(V(0, -0.012f, 0), V((b - a).Length() + 0.1f, 0.075f, 0.075f), StoneC, 0.94f, 0.85f);
            }
            // the altar slab and the small stones round it
            m.BoxB(V(0, 0.03f, 0), V(0.16f, 0.06f, 0.1f), StoneD, 0.92f, 0.9f);
            m.BoxB(V(0, 0.09f, 0), V(0.18f, 0.02f, 0.12f), StoneC);
            for (int q = 0; q < 7; q++) { float a = q * Mathf.Tau / 7 + 0.4f; m.Blob(V(Mathf.Cos(a) * 0.4f, 0.03f, Mathf.Sin(a) * 0.37f), V(0.025f, 0.02f, 0.025f), StoneD, 5, 2, 0.3f, q + 40, null, true); }
        }
        // offerings and an old fire, a pale light over the altar
        using (Of(Bone)) { m.Blob(V(-0.04f, 0.115f, 0.01f), V(0.014f, 0.012f, 0.016f), Pal.Ivory, 5, 3, 0.1f, 3); m.Rod(V(0.02f, 0.112f, -0.02f), V(0.06f, 0.112f, 0.02f), 0.005f, Pal.Ivory, 3); }
        k.G.Disc(V(0, 0.112f, 0), 0.05f, 8, Ghost);
        k.G.Frustum(V(0, 0.11f, 0), 0.02f, 0, 0.4f, 5, Pal.Dk(Ghost, 0.8f)); k.G.Blob(V(0, 0.3f, 0), V(0.018f, 0.018f, 0.018f), GhostL, 5, 3, 0, 4);
        using (Of(Ash)) m.Disc(V(0.16f, 0.034f, 0.18f), 0.05f, 7, Soot);
        Banner(k, V(-0.2f, 0.03f, 0.3f), team, 0.32f);
    }
    /// A rough-split standing stone: thick at the shoulders, uneven, leaning a little.
    static void Stone(Kit k, float h, float w, int seed)
    {
        var m = k.S; var g = new Rng(seed, 9);
        m.Frustum(V(0, 0, 0), w, w * 1.08f, h * 0.55f, 5, StoneC, g.R(0, 1), null, 0.6f, 0);
        m.Frustum(V(g.R(-0.008f, 0.008f), h * 0.55f, 0), w * 1.08f, w * 0.8f, h * 0.38f, 5, StoneD, g.R(0, 1), null, 0.6f, 0);
        m.Frustum(V(0, h * 0.93f, 0), w * 0.8f, w * 0.45f, h * 0.07f, 5, StoneD, g.R(0, 1), null, 0.6f, 1);
    }

    static void SunPyramid(Kit k, Color team)
    {
        var m = k.S; Color sa = Hex("#a88a5e"), saD = Hex("#8a6e48");
        using (Of(Sand)) m.BoxB(V(0, 0, 0), V(0.74f, 0.03f, 0.74f), Hex("#8a7e68"));
        float y = 0.03f;
        using (Of(Keepstone))
            for (int q = 0; q < 6; q++)
            {
                float w = 0.66f - 0.1f * q, h = 0.1f;
                m.BoxB(V(0, y, 0), V(w, h, w), q % 2 == 0 ? sa : saD, 0.95f, 0.95f);
                using (Of(Megalith)) m.BoxB(V(0, y + h - 0.016f, 0), V(w * 0.97f, 0.02f, w * 0.97f), Pal.Dk(sa, 0.85f));   // a weathered cornice
                y += h;
            }
        // the stair up the face, with balustrades of serpents
        using (Of(Sandstone))
        {
            for (int q = 0; q < 12; q++) { float sy = 0.03f + q * 0.05f, sz = 0.33f - q * 0.0235f; m.BoxB(V(0, sy, sz - 0.04f), V(0.1f, 0.05f, 0.08f), Pal.Dk(sa, 0.9f)); }
            foreach (float sx in Sides) m.Rod(V(sx * 0.065f, 0.04f, 0.34f), V(sx * 0.065f, y + 0.02f, 0.05f), 0.016f, saD, 4);
            foreach (float sx in Sides) m.Blob(V(sx * 0.065f, 0.06f, 0.35f), V(0.025f, 0.03f, 0.03f), saD, 5, 3, 0.1f, 7);
        }
        // the shrine on top, its doorway dark, gilt capstone and the sun disc over the door
        using (Of(Keepstone))
        {
            m.BoxB(V(0, y, -0.01f), V(0.16f, 0.12f, 0.14f), sa);
            m.BoxB(V(0, y + 0.12f, -0.01f), V(0.19f, 0.025f, 0.17f), saD);
            foreach (float sx in Sides) m.BoxB(V(sx * 0.055f, y, 0.066f), V(0.03f, 0.12f, 0.02f), saD);
        }
        m.Box(V(0, y + 0.045f, 0.061f), V(0.05f, 0.09f, 0.006f), Soot);
        using (Of(Gilt))
        {
            m.Frustum(V(0, y + 0.145f, -0.01f), 0.1f, 0, 0.16f, 4, GiltC, Mathf.Pi / 4);
            using (k.Rot(V(0, y + 0.135f, 0.075f), 90, 0, 0)) { m.Disc(V(0, 0, 0), 0.04f, 10, GiltC); for (int q = 0; q < 10; q++) { float a = q * Mathf.Tau / 10; m.Tri2(V(Mathf.Cos(a) * 0.04f, 0, Mathf.Sin(a) * 0.04f), V(Mathf.Cos(a + 0.25f) * 0.04f, 0, Mathf.Sin(a + 0.25f) * 0.04f), V(Mathf.Cos(a + 0.12f) * 0.07f, 0, Mathf.Sin(a + 0.12f) * 0.07f), GiltC); } }
        }
        k.G.Blob(V(0, y + 0.32f, -0.01f), V(0.025f, 0.025f, 0.025f), FireL, 5, 3, 0, 2);
        foreach (float sx in Sides) Brazier(k, V(sx * 0.1f, y, 0.08f), 0.45f);
        foreach (float sx in Sides) Brazier(k, V(sx * 0.3f, 0.03f, 0.33f), 0.6f);
        foreach (float sx in Sides) Banner(k, V(sx * 0.19f, y - 0.1f * 2, 0.16f), team, 0.18f, 0.12f, 0.08f);
    }

    static void Gardens(Kit k, Color team)
    {
        var m = k.S; Color st = Hex("#9a9280");
        using (Of(Flagstone)) m.Frustum(V(0, 0, 0), 0.38f, 0.37f, 0.03f, 10, StoneD);
        float y = 0.03f;
        for (int q = 0; q < 4; q++)
        {
            float r = 0.32f - 0.07f * q, h = 0.15f, z = -0.02f * q;
            using (Of(Keepstone))
            {
                m.Frustum(V(0, y, z), r, r * 0.97f, h, 10, st, 0.3f * q, null, 1, 0);
                m.Frustum(V(0, y + h, z), r * 0.99f, r * 0.99f, 0.016f, 10, Pal.Dk(st, 0.85f), 0.3f * q, null, 1, 1);
            }
            // dark arches round each terrace
            for (int a = 0; a < 10; a++)
            {
                float ang = 0.3f * q + (a + 0.5f) * Mathf.Tau / 10, rr = r * 0.97f * Mathf.Cos(Mathf.Pi / 10) + 0.002f;
                if (Mathf.Sin(ang) < -0.3f) continue;
                using (k.At(V(Mathf.Cos(ang) * rr, y + 0.02f, z + Mathf.Sin(ang) * rr), -Mathf.RadToDeg(ang) + 90))
                { m.Box(V(0, 0.045f, 0), V(r * 0.22f, 0.09f, 0.006f), Soot); m.Blob(V(0, 0.09f, 0), V(r * 0.11f, 0.03f, 0.004f), Soot, 6, 2, 0, 1, null, true); }
            }
            // earth on the terrace, overgrown, vines hanging over the edge
            using (Of(Jungleearth)) m.Frustum(V(0, y + h + 0.016f, z), r * 0.9f, r * 0.88f, 0.006f, 10, Hex("#3a3020"));
            var g = new Rng(q, 12);
            using (Of(Leaves))
                for (int v = 0; v < 9; v++)
                {
                    float a = v * Mathf.Tau / 9 + q; var p = V(Mathf.Cos(a) * r * 0.84f, y + h + 0.02f, z + Mathf.Sin(a) * r * 0.84f);
                    m.Blob(p + V(0, 0.025f, 0), V(0.045f, 0.035f, 0.045f), v % 2 == 0 ? Leaf : Pal.Dk(Leaf, 0.8f), 6, 3, 0.25f, v + q * 10);
                    if (Mathf.Sin(a) > -0.2f && v % 2 == 0) { var e = V(Mathf.Cos(a) * r * 1.0f, y + h, z + Mathf.Sin(a) * r * 1.0f); m.Box(e + V(0, -0.05f, 0), V(0.035f, 0.1f + 0.04f * g.F(), 0.008f), Pal.Dk(Leaf, 0.75f)); }
                }
            y += h;
        }
        // the crown: a grove of dark cypresses round an old fig
        foreach (var (x, z) in new[] { (-0.05f, -0.14f), (0.06f, -0.13f), (0f, -0.2f) }) Cypress(k, V(x, y + 0.016f, z), 0.3f);
        using (Of(Bark)) m.Rod(V(0.02f, y, -0.06f), V(0.0f, y + 0.18f, -0.08f), 0.018f, WoodD, 5);
        using (Of(Leaves)) m.Blob(V(0, y + 0.24f, -0.08f), V(0.11f, 0.08f, 0.1f), Leaf, 7, 4, 0.25f, 3);
        // the water: an aqueduct channel down the front and a dark pool at the foot
        using (Of(Keepstone)) { m.BoxB(V(0, 0.03f, 0.25f), V(0.07f, y - 0.03f, 0.04f), Pal.Dk(st, 0.9f)); m.Frustum(V(0, 0.03f, 0.36f), 0.08f, 0.08f, 0.03f, 8, st); }
        using (new Bare(k)) { m.Box(V(0, (y + 0.03f) / 2, 0.274f), V(0.04f, y - 0.03f, 0.008f), Hex("#5a7a88")); m.Disc(V(0, 0.062f, 0.36f), 0.068f, 8, Water); }
        Banner(k, V(0.26f, 0.03f, 0.26f), team, 0.46f);
        Brazier(k, V(-0.26f, 0.03f, 0.27f), 0.6f);
    }

    static void Mirror(Kit k, Color team)
    {
        var m = k.S; Color sa = Hex("#a88a5e"), saD = Hex("#8a6e48");
        using (Of(Sand)) m.BoxB(V(0, 0, 0), V(0.7f, 0.03f, 0.62f), Hex("#857a66"));
        using (Of(Sandstone))
        {
            m.BoxB(V(0, 0.03f, -0.02f), V(0.38f, 0.07f, 0.3f), saD, 0.96f, 0.96f); m.BoxB(V(0, 0.1f, -0.02f), V(0.28f, 0.07f, 0.22f), sa, 0.96f, 0.96f);
            m.BoxB(V(0, 0.17f, -0.02f), V(0.12f, 0.24f, 0.12f), saD, 0.8f, 0.8f);
            // a pair of obelisks at the back corners
            foreach (float sx in Sides) { m.BoxB(V(sx * 0.27f, 0.03f, -0.22f), V(0.07f, 0.04f, 0.07f), saD); m.BoxB(V(sx * 0.27f, 0.07f, -0.22f), V(0.05f, 0.5f, 0.05f), sa, 0.65f, 0.65f); }
        }
        using (Of(Gilt)) foreach (float sx in Sides) m.Frustum(V(sx * 0.27f, 0.57f, -0.22f), 0.023f, 0, 0.05f, 4, GiltC, Mathf.Pi / 4);
        var mc = V(0, 0.72f, -0.02f); const float mr = 0.26f;
        using (Of(Verdigris))
        {
            m.Frustum(V(0, 0.41f, -0.02f), 0.06f, 0.04f, 0.04f, 8, BronzeC);
            foreach (float sx in Sides) { m.Rod(V(sx * 0.03f, 0.44f, -0.02f), V(sx * 0.29f, 0.5f, -0.02f), 0.02f, BronzeC, 5); m.Rod(V(sx * 0.29f, 0.5f, -0.02f), mc + V(sx * (mr + 0.03f), 0, 0), 0.02f, BronzeC, 5); }
        }
        using (Of(Gilt)) foreach (float sx in Sides) m.Blob(mc + V(sx * (mr + 0.03f), 0, 0), V(0.03f, 0.03f, 0.03f), GiltC, 6, 3, 0, 2);
        using (k.Rot(mc, 74, 0, 0))
        {
            k.G.Disc(V(0, 0.01f, 0), mr * 0.95f, 16, Hex("#c8d8e0")); k.G.Disc(V(-0.05f, 0.013f, -0.06f), 0.1f, 9, Hex("#f4f8f0"));
            using (Of(Gilt)) Ring(m, V(0, 0, 0), mr, 0.024f, 16, GiltC, 5);
            using (Of(Verdigris)) { m.Disc(V(0, -0.004f, 0), mr * 1.02f, 16, BronzeC); using (k.Rot(V(0, -0.004f, 0), 180, 0, 0)) m.Disc(V(0, 0, 0), mr * 1.02f, 16, BronzeC); }
        }
                Palm(k, V(-0.27f, 0.03f, 0.2f), 1f, 1); Palm(k, V(0.28f, 0.03f, 0.22f), 0.85f, 3);
        Banner(k, V(-0.16f, 0.17f, 0.11f), team, 0.3f);
        Brazier(k, V(0.15f, 0.17f, 0.1f), 0.45f);
    }

    static void Records(Kit k, Color team)
    {
        var m = k.S;
        Steps(k, 0.36f, 8, 3, 0.03f, Marble, MarbleD, Mathf.Pi / 8);
        float y = 0.09f;
        using (Of(Marble))
        {
            m.BoxB(V(0, y, -0.04f), V(0.36f, 0.3f, 0.26f), MarbleC);
            // the stair before the portico
            for (int q = 0; q < 3; q++) m.BoxB(V(0, y - 0.03f * (q + 1), 0.2f + 0.03f * q), V(0.28f, 0.03f, 0.04f), MarbleD);
        }
        for (int q = 0; q < 6; q++) { float x = -0.2f + q * 0.08f; Column(k, V(x, y, 0.15f), 0.018f, 0.3f); }
        foreach (float x in new[] { -0.2f, 0.2f }) for (int q = 0; q < 3; q++) Column(k, V(x, y, 0.07f - q * 0.1f), 0.018f, 0.3f);
        m.Box(V(0, y + 0.1f, 0.091f), V(0.08f, 0.2f, 0.006f), Soot);
        using (Of(Timber)) m.Box(V(0, y + 0.08f, 0.094f), V(0.06f, 0.16f, 0.006f), WoodD);
        using (Of(Marble))
        {
            m.BoxB(V(0, y + 0.3f, 0.0f), V(0.48f, 0.04f, 0.38f), MarbleD);
            m.BoxB(V(0, y + 0.34f, 0.0f), V(0.46f, 0.025f, 0.36f), MarbleC);
            using (k.At(V(0, y + 0.365f, 0.09f), 90)) m.Gable(V(0, 0, 0), 0.2f, 0.46f, 0.12f, MarbleD, MarbleC);
        }
        // a relief in the pediment, in gilt
        using (Of(Gilt)) using (k.At(V(0, y + 0.385f, 0.181f), 0)) { m.Box(V(0, 0.015f, 0), V(0.05f, 0.03f, 0.006f), GiltC); m.Blob(V(0, 0.04f, 0), V(0.012f, 0.012f, 0.004f), GiltC, 5, 2, 0, 1); }
        // the drum and the leaden dome, a bronze lantern on top
        using (Of(Marble)) { m.Frustum(V(0, y + 0.36f, -0.08f), 0.15f, 0.14f, 0.12f, 12, MarbleC, 0, null, 1, 0); }
        for (int q = 0; q < 12; q++) { float a = q * Mathf.Tau / 12; if (Mathf.Sin(a) < 0) continue; using (k.At(V(Mathf.Cos(a) * 0.142f, y + 0.42f, -0.08f + Mathf.Sin(a) * 0.142f), -Mathf.RadToDeg(a) + 90)) m.Box(V(0, 0, 0), V(0.02f, 0.06f, 0.005f), Soot); }
        using (Of(Verdigris)) m.Blob(V(0, y + 0.48f, -0.08f), V(0.155f, 0.17f, 0.155f), BronzeC, 12, 4, 0, 2, null, true);
        using (Of(Verdigris))
        {
            for (int q = 0; q < 8; q++) { float a = q * Mathf.Tau / 8; m.Rod(V(Mathf.Cos(a) * 0.155f, y + 0.48f, -0.08f + Mathf.Sin(a) * 0.155f), V(Mathf.Cos(a) * 0.03f, y + 0.645f, -0.08f + Mathf.Sin(a) * 0.03f), 0.006f, BronzeC, 3); }
            m.Frustum(V(0, y + 0.64f, -0.08f), 0.035f, 0.03f, 0.06f, 6, BronzeC); m.Frustum(V(0, y + 0.7f, -0.08f), 0.04f, 0, 0.06f, 6, BronzeC);
            m.Rod(V(0, y + 0.76f, -0.08f), V(0, y + 0.86f, -0.08f), 0.006f, BronzeC, 3);
        }
        k.G.Box(V(0, y + 0.67f, -0.08f), V(0.04f, 0.03f, 0.04f), FireL);
        foreach (float sx in Sides) { Statue(k, V(sx * 0.27f, 0.03f, 0.27f), 0.85f, Marble, MarbleC, sx * -20, sx > 0); Brazier(k, V(sx * 0.13f, 0.03f, 0.31f), 0.5f); }
        foreach (float sx in Sides) using (Of(Dyed)) m.Box(V(sx * 0.12f, y + 0.18f, 0.095f), V(0.045f, 0.14f, 0.006f), team);
    }

    static void Beacon(Kit k, Color team)
    {
        var m = k.S; Color sea = Hex("#8a8c88"), seaD = Hex("#6a6e6c");
        // a rock in the surf for a footing
        using (Of(Megalith)) { m.Blob(V(0, 0.02f, 0), V(0.36f, 0.12f, 0.33f), StoneD, 9, 3, 0.18f, 4, null, true); m.Blob(V(0.26f, 0.02f, 0.18f), V(0.1f, 0.07f, 0.09f), StoneC, 6, 3, 0.25f, 5, null, true); }
        using (Of(Seastone))
        {
            m.Frustum(V(0, 0.1f, 0), 0.24f, 0.21f, 0.12f, 8, seaD, Mathf.Pi / 8, null, 1, 0);
            Crenels(k, V(0, 0.22f, 0), 0.22f, 0.04f, 12, seaD, Mathf.Pi / 8);
            float y = 0.22f;
            for (int q = 0; q < 4; q++)
            {
                float r0 = 0.16f - 0.016f * q, r1 = 0.16f - 0.016f * (q + 1), h = 0.27f;
                m.Frustum(V(0, y, 0), r0, r1, h, 8, q % 2 == 0 ? sea : seaD, Mathf.Pi / 8, null, 1, 0);
                m.Frustum(V(0, y + h - 0.02f, 0), r1 + 0.012f, r1 + 0.012f, 0.025f, 8, seaD, Mathf.Pi / 8, null, 1, 0);
                // buttresses on the lower stages
                if (q < 2) for (int b = 0; b < 4; b++) { float a = b * Mathf.Pi / 2 + Mathf.Pi / 4; using (k.At(V(Mathf.Cos(a) * r0 * 0.95f, y, Mathf.Sin(a) * r0 * 0.95f), -Mathf.RadToDeg(a) + 90)) m.BoxB(V(0, 0, 0.015f), V(0.04f, h * 0.85f, 0.05f), seaD, 1, 0.3f); }
                y += h;
            }
            // the gallery on corbels, with a parapet
            m.Frustum(V(0, y - 0.04f, 0), 0.1f, 0.15f, 0.04f, 8, seaD, Mathf.Pi / 8);
            m.Frustum(V(0, y, 0), 0.15f, 0.15f, 0.02f, 8, sea, Mathf.Pi / 8);
            Crenels(k, V(0, y + 0.02f, 0), 0.14f, 0.035f, 12, seaD);
        }
        float top = 0.22f + 0.27f * 4 + 0.02f;
        // the lantern: an iron cage round a great fire, a bronze cap
        using (Of(Iron)) for (int q = 0; q < 6; q++) { float a = q * Mathf.Tau / 6; m.Rod(V(Mathf.Cos(a) * 0.08f, top, Mathf.Sin(a) * 0.08f), V(Mathf.Cos(a) * 0.08f, top + 0.15f, Mathf.Sin(a) * 0.08f), 0.007f, IronC, 3); }
        k.G.Frustum(V(0, top, 0), 0.065f, 0.02f, 0.16f, 6, Fire); k.G.Frustum(V(0, top, 0), 0.04f, 0, 0.13f, 5, FireL);
        k.G.Disc(V(0, top + 0.002f, 0), 0.075f, 8, Coal);
        foreach (float a in new[] { 0.5f, 2.6f, 4.7f }) k.G.Tri2(V(0, top + 0.08f, 0), V(Mathf.Cos(a) * 0.55f, top + 0.14f, Mathf.Sin(a) * 0.55f), V(Mathf.Cos(a + 0.22f) * 0.55f, top + 0.02f, Mathf.Sin(a + 0.22f) * 0.55f), Hex("#ffd890") * new Color(1, 1, 1, 0.5f));
        using (Of(Verdigris)) { m.Frustum(V(0, top + 0.15f, 0), 0.11f, 0.02f, 0.12f, 8, BronzeC, Mathf.Pi / 8); m.Rod(V(0, top + 0.27f, 0), V(0, top + 0.36f, 0), 0.007f, BronzeC, 3); }
        using (new Bare(k)) Cities.Smoke(k, V(0.02f, top + 0.3f, 0), 1.1f, Hex("#8a8682"));
        // the door and slit windows up the shaft, a banner from the gallery
        using (Of(Timber)) m.Box(V(0, 0.27f, 0.165f), V(0.05f, 0.09f, 0.01f), WoodD);
        foreach (float yy in new[] { 0.46f, 0.72f, 0.98f }) k.G.Box(V(0, yy, 0.16f - (yy - 0.22f) * 0.06f), V(0.016f, 0.05f, 0.006f), Hex("#ffb060"));
        using (Of(Dyed)) m.Cloth(V(0.1f, top - 0.02f, 0.1f), V(0.04f, top - 0.02f, 0.14f), V(0.08f, top - 0.24f, 0.13f), team, 0, 0, 0.5f);
        Banner(k, V(-0.2f, 0.22f, 0.12f), team, 0.25f);
    }

    static void Anvil(Kit k, Color team)
    {
        var m = k.S;
        using (Of(Rock))
        {
            m.BoxB(V(0, 0, 0), V(0.64f, 0.06f, 0.56f), Hex("#5a5654"), 0.97f, 0.97f);
            m.BoxB(V(0, 0.06f, 0), V(0.42f, 0.1f, 0.32f), Hex("#4a4644"), 0.95f, 0.95f);
        }
        using (Of(Iron))
        {
            // the anvil: foot, waist, face and horn
            m.BoxB(V(0, 0.16f, 0), V(0.34f, 0.08f, 0.24f), IronC, 0.85f, 0.85f);
            m.BoxB(V(0, 0.24f, 0), V(0.16f, 0.16f, 0.15f), IronC, 1.25f, 1.2f);
            m.BoxB(V(0, 0.4f, 0), V(0.5f, 0.12f, 0.22f), IronC, 1.04f, 1f);
            using (k.Rot(V(0.26f, 0.49f, 0), 0, 0, -90)) m.Frustum(V(0, 0, 0), 0.075f, 0.012f, 0.22f, 8, IronC);
            m.BoxB(V(-0.29f, 0.43f, 0), V(0.08f, 0.09f, 0.18f), IronC, 0.8f, 1f);
        }
        // the face still glowing, a sword half-forged on it, hot cracks
        k.G.Box(V(0.02f, 0.525f, 0), V(0.36f, 0.006f, 0.16f), Hex("#c83a10"));
        k.G.Box(V(0.04f, 0.53f, 0.01f), V(0.28f, 0.008f, 0.03f), Hex("#ffb040")); k.G.Box(V(-0.12f, 0.53f, 0.01f), V(0.03f, 0.01f, 0.07f), Hex("#ff7a20"));
        k.G.Box(V(0, 0.3f, 0.081f), V(0.012f, 0.1f, 0.004f), Coal);
        // the hammer, raised over it on a great haft, its head banded in gilt
        using (Of(Timber)) m.Rod(V(-0.32f, 0.06f, -0.14f), V(-0.1f, 1.02f, -0.04f), 0.028f, 0.022f, Wood, 6);
        using (Of(Iron)) { m.Box(V(-0.08f, 1.06f, -0.04f), V(0.3f, 0.16f, 0.16f), IronC); foreach (float sx in Sides) m.Box(V(-0.08f + sx * 0.17f, 1.06f, -0.04f), V(0.04f, 0.19f, 0.19f), IronC); }
        using (Of(Gilt)) foreach (float sx in Sides) m.Box(V(-0.08f + sx * 0.1f, 1.06f, -0.04f), V(0.025f, 0.17f, 0.17f), GiltC);
        // chains from the haft down to rings in the plinth
        using (Of(Iron)) foreach (var (a, b) in new[] { (V(-0.2f, 0.55f, -0.09f), V(-0.2f, 0.16f, 0.15f)), (V(-0.16f, 0.7f, -0.07f), V(0.1f, 0.16f, -0.16f)) })
            for (int q = 0; q < 8; q++) { var p = a.Lerp(b, q / 7f) + V(0, -Mathf.Sin(q / 7f * Mathf.Pi) * 0.05f, 0); m.Blob(p, V(0.012f, 0.012f, 0.012f), IronC, 4, 2, 0, q); }
        // two furnaces on the corners, open-mouthed, smoking
        foreach (float sx in Sides)
        {
            var f = V(sx * 0.25f, 0.06f, -0.2f);
            using (Of(Fieldstone)) { m.Frustum(f, 0.09f, 0.07f, 0.2f, 7, StoneD, 0, null, 1, 0); m.Frustum(f + V(0, 0.2f, 0), 0.04f, 0.032f, 0.18f, 6, StoneD); }
            k.G.Box(f + V(0, 0.06f, 0.075f), V(0.06f, 0.07f, 0.01f), Fire);
            using (new Bare(k)) Cities.Smoke(k, f + V(0, 0.4f, 0), 1.2f, Hex("#8a8682"));
        }
        k.G.Disc(V(0, 0.062f, 0.21f), 0.08f, 8, Hex("#802a10"));
        Banner(k, V(0.28f, 0.06f, 0.2f), team, 0.48f);
    }

    static void Moonwell(Kit k, Color team)
    {
        var m = k.S;
        using (Of(Mossflag)) m.Frustum(V(0, 0, 0), 0.38f, 0.37f, 0.03f, 12, StoneD);
        using (Of(Marble)) { m.Frustum(V(0, 0.03f, 0), 0.21f, 0.2f, 0.07f, 12, MarbleD, 0, null, 1, 0); m.Frustum(V(0, 0.1f, 0), 0.215f, 0.215f, 0.015f, 12, MarbleC); }
        k.G.Disc(V(0, 0.09f, 0), 0.185f, 12, Hex("#6aa8c8")); k.G.Disc(V(0.03f, 0.093f, -0.03f), 0.09f, 9, Hex("#c8ecff"));
        // horned stones leaning in round the pool, each with a glowing rune
        using (Of(Megalith))
            for (int q = 0; q < 7; q++)
            {
                float a = q * Mathf.Tau / 7 + 0.25f; var p = V(Mathf.Cos(a) * 0.3f, 0.03f, Mathf.Sin(a) * 0.3f);
                using (k.Rot(p, -Mathf.Sin(a) * 16, -Mathf.RadToDeg(a), Mathf.Cos(a) * 16))
                {
                    float h = 0.4f + 0.1f * (q % 3);
                    m.Frustum(V(0, 0, 0), 0.05f, 0.035f, h * 0.7f, 5, StoneC, 0, null, 0.6f, 0);
                    m.Rod(V(0, h * 0.7f, 0), V(-0.04f, h, 0), 0.035f, 0.004f, StoneD, 5);
                    k.G.Box(V(0.03f, h * 0.4f, 0), V(0.004f, 0.05f, 0.02f), Ghost);
                }
            }
        // a pillar at the back holding up a crescent of pale light
        using (Of(Megalith)) { m.Rod(V(0, 0.03f, -0.27f), V(0, 0.82f, -0.22f), 0.03f, 0.018f, StoneD, 6); }
        Vector3 prev = default;
        for (int q = 0; q <= 10; q++)
        {
            float a = Mathf.DegToRad(-60 + 240f * q / 10); var p = V(Mathf.Cos(a) * 0.2f, 1.0f + Mathf.Sin(a) * 0.2f, -0.21f);
            float t = Mathf.Sin(Mathf.Pi * q / 10f) * 0.03f + 0.008f;
            if (q > 0) k.G.Rod(prev, p, t, Hex("#dfeefa"), 5);
            prev = p;
        }
        using (Of(Verdigris)) Ring(m, V(0, 0.82f, -0.22f), 0.04f, 0.008f, 8, BronzeC);
        k.G.Frustum(V(0, 0.1f, 0), 0.06f, 0, 0.5f, 6, Pal.Dk(Ghost, 0.5f) * new Color(1, 1, 1, 0.5f));
        using (Of(Dyed)) m.Pennant(V(0.02f, 0.62f, -0.235f), V(0.02f, 0.44f, -0.24f), V(0.18f, 0.52f, -0.22f), team);
    }

    static void HeroesHall(Kit k, Color team)
    {
        var m = k.S;
        using (Of(Flagstone)) m.BoxB(V(0, 0, -0.06f), V(0.66f, 0.04f, 0.5f), StoneD);
        using (Of(Fieldstone)) m.BoxB(V(0, 0.04f, -0.14f), V(0.54f, 0.06f, 0.3f), StoneC);
        using (Of(Timber))
        {
            m.BoxB(V(0, 0.1f, -0.14f), V(0.5f, 0.18f, 0.26f), Wood);
            // posts and carved gable-ends crossing in dragon heads
            for (int q = 0; q < 6; q++) foreach (float sz in Sides) m.Box(V(-0.23f + q * 0.092f, 0.19f, -0.14f + sz * 0.135f), V(0.022f, 0.18f, 0.016f), WoodD);
            foreach (float sx in Sides)
            {
                m.Rod(V(sx * 0.29f, 0.28f, -0.14f + 0.17f), V(sx * 0.33f, 0.52f, -0.14f - 0.04f), 0.012f, WoodD, 4);
                m.Rod(V(sx * 0.29f, 0.28f, -0.14f - 0.17f), V(sx * 0.33f, 0.52f, -0.14f + 0.04f), 0.012f, WoodD, 4);
            }
            m.Box(V(0, 0.15f, -0.002f), V(0.09f, 0.15f, 0.012f), WoodD);
        }
        using (Of(SlateTeam)) m.Gable(V(0, 0.28f, -0.14f), 0.62f, 0.42f, 0.24f, Pal.Dk(team, 0.7f), Wood);
        using (Of(Timber)) { m.Tri(V(-0.25f, 0.28f, -0.27f), V(-0.25f, 0.28f, -0.01f), V(-0.25f, 0.5f, -0.14f), Wood, V(0, 0.3f, -0.14f)); m.Tri(V(0.25f, 0.28f, -0.27f), V(0.25f, 0.28f, -0.01f), V(0.25f, 0.5f, -0.14f), Wood, V(0, 0.3f, -0.14f)); m.Box(V(0, 0.52f, -0.14f), V(0.64f, 0.018f, 0.02f), WoodD); }
        // shields of the fallen along the walls
        for (int q = 0; q < 5; q++) { float x = -0.18f + q * 0.09f; using (Of(q % 2 == 0 ? Dyed : Leather)) using (k.Rot(V(x, 0.22f, -0.002f), 90, 0, 0)) m.Disc(V(0, 0, 0), 0.03f, 8, q % 2 == 0 ? team : Hex("#5a3a22")); using (Of(Iron)) m.Blob(V(x, 0.22f, 0.002f), V(0.008f, 0.008f, 0.004f), IronC, 4, 2, 0, q); }
        // the sword in the rock: a blade as tall as a tower, a gilt guard, a leather grip, a pommel stone that glows
        using (Of(Megalith)) { m.Blob(V(0, 0.04f, 0.22f), V(0.16f, 0.13f, 0.13f), StoneD, 8, 3, 0.25f, 3, null, true); m.Blob(V(0.09f, 0.04f, 0.27f), V(0.07f, 0.06f, 0.06f), StoneC, 6, 3, 0.25f, 4, null, true); }
        using (Of(Iron))
        {
            m.Box(V(0, 0.66f, 0.22f), V(0.08f, 1.0f, 0.022f), Hex("#7a7e84"), 0.9f, 1f);
            m.Box(V(0, 0.66f, 0.232f), V(0.012f, 1.0f, 0.004f), Hex("#5a5e64"));
        }
        using (Of(Gilt)) { m.Box(V(0, 1.18f, 0.22f), V(0.34f, 0.05f, 0.06f), GiltC); foreach (float sx in Sides) m.Blob(V(sx * 0.17f, 1.18f, 0.22f), V(0.03f, 0.035f, 0.035f), GiltC, 5, 3, 0, 2); }
        using (Of(Leather)) m.Rod(V(0, 1.2f, 0.22f), V(0, 1.42f, 0.22f), 0.025f, Hex("#3a2616"), 6);
        using (Of(Gilt)) m.Blob(V(0, 1.45f, 0.22f), V(0.04f, 0.04f, 0.04f), GiltC, 6, 3, 0, 4);
        k.G.Blob(V(0, 1.45f, 0.255f), V(0.016f, 0.016f, 0.01f), Hex("#ff6040"), 5, 3, 0, 5);
        foreach (float sx in Sides) Brazier(k, V(sx * 0.24f, 0.04f, 0.14f), 0.7f);
        Banner(k, V(-0.3f, 0.04f, 0.0f), team, 0.5f);
    }

    static void CloudForge(Kit k, Color team)
    {
        var m = k.S;
        using (Of(Rock))
        {
            m.Frustum(V(0, 0, 0), 0.42f, 0.26f, 0.6f, 7, StoneD, 0.4f, null, 1, 0);
            m.Frustum(V(0.02f, 0.6f, 0), 0.26f, 0.17f, 0.5f, 7, StoneC, 0.9f, null, 1, 0);
            m.Frustum(V(0.03f, 1.1f, 0), 0.17f, 0.21f, 0.08f, 7, StoneD, 0.2f);
            m.Frustum(V(-0.22f, 0, 0.2f), 0.17f, 0, 0.6f, 5, StoneD, 0.3f); m.Frustum(V(0.27f, 0, -0.14f), 0.15f, 0, 0.78f, 5, StoneD, 1.1f);
            m.Frustum(V(0.18f, 0, 0.24f), 0.1f, 0, 0.35f, 5, StoneC, 2.1f);
        }
        // a stair cut up the rock, with an iron rail
        using (Of(Ashlar)) for (int q = 0; q < 10; q++) { float a = q * 0.38f + 1.2f, r = 0.3f - q * 0.012f, y = 0.1f + q * 0.1f; using (k.At(V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), -Mathf.RadToDeg(a))) m.BoxB(V(0, 0, 0), V(0.08f, 0.02f, 0.06f), StoneC); }
        // the forge-hall on the summit: dressed stone, a slate roof in the realm's colour, a door full of fire
        using (Of(Ashlar)) { m.BoxB(V(0.03f, 1.18f, 0), V(0.26f, 0.17f, 0.22f), StoneC); foreach (float sx in Sides) m.BoxB(V(0.03f + sx * 0.13f, 1.18f, 0.11f), V(0.04f, 0.19f, 0.04f), StoneD); }
        using (Of(SlateTeam)) m.Gable(V(0.03f, 1.35f, 0), 0.32f, 0.28f, 0.13f, Pal.Dk(team, 0.7f), StoneC);
        k.G.Box(V(0.03f, 1.25f, 0.112f), V(0.1f, 0.12f, 0.008f), Fire); k.G.Box(V(0.03f, 1.23f, 0.114f), V(0.05f, 0.06f, 0.008f), FireL);
        using (Of(Ashlar)) { m.BoxB(V(0.12f, 1.35f, -0.05f), V(0.07f, 0.32f, 0.07f), StoneD, 0.8f, 0.8f); }
        k.G.Disc(V(0.12f, 1.672f, -0.05f), 0.024f, 5, Fire);
        using (new Bare(k)) Cities.Smoke(k, V(0.12f, 1.7f, -0.05f), 1.6f, Hex("#8a8682"));
        // molten runoff down the rock
        k.G.Box(V(-0.02f, 0.62f, 0.215f), V(0.025f, 0.5f, 0.01f), Hex("#e05a14")); k.G.Box(V(0.1f, 0.32f, 0.27f), V(0.02f, 0.34f, 0.01f), Fire);
        k.G.Disc(V(0.06f, 0.012f, 0.36f), 0.07f, 7, Hex("#a03a10"));
        // a collar of cloud about its shoulders, grey with smoke
        using (new Bare(k))
        {
            m.Sway = 0.12f;
            for (int q = 0; q < 14; q++) { float a = q * 0.45f + 0.3f, r = 0.3f + 0.05f * (q % 3); m.Blob(V(Mathf.Cos(a) * r, 0.84f + 0.04f * (q % 4), Mathf.Sin(a) * r * 0.9f), V(0.1f, 0.055f, 0.08f) * (0.8f + 0.12f * (q % 3)), Hex("#ecebe8"), 8, 4, 0.08f, q + 20); }
            m.Sway = 0;
        }
        Banner(k, V(-0.08f, 1.18f, 0.08f), team, 0.3f);
    }

    static void EmberThrone(Kit k, Color team)
    {
        var m = k.S; Color bas = Hex("#3a3436"), basL = Hex("#4e4846");
        using (Of(Rock))
        {
            m.BoxB(V(0, 0, 0), V(0.62f, 0.06f, 0.56f), basL, 0.97f, 0.97f);
            m.BoxB(V(0, 0.06f, -0.03f), V(0.48f, 0.07f, 0.42f), bas, 0.96f, 0.96f);
            m.BoxB(V(0, 0.13f, -0.06f), V(0.34f, 0.06f, 0.28f), basL);
        }
        k.G.Box(V(0.05f, 0.04f, 0.281f), V(0.18f, 0.01f, 0.004f), Fire); k.G.Box(V(-0.14f, 0.1f, 0.181f), V(0.1f, 0.008f, 0.004f), Fire); k.G.Box(V(0.14f, 0.05f, 0.281f), V(0.01f, 0.05f, 0.004f), FireL);
        using (Of(Rock))
        {
            // the seat, the arms ending in claws, the tall back crowned in black spikes
            m.BoxB(V(0, 0.19f, -0.04f), V(0.3f, 0.12f, 0.22f), bas);
            foreach (float sx in Sides) { m.BoxB(V(sx * 0.17f, 0.19f, -0.05f), V(0.06f, 0.22f, 0.24f), basL); m.Frustum(V(sx * 0.17f, 0.41f, 0.06f), 0.03f, 0, 0.07f, 4, bas); }
            m.BoxB(V(0, 0.19f, -0.18f), V(0.36f, 0.56f, 0.08f), bas, 0.8f, 1f);
        }
        using (Of(Obsidian)) for (int q = -3; q <= 3; q++) m.Frustum(V(q * 0.05f, 0.74f, -0.18f), 0.026f, 0, 0.12f + (3 - Math.Abs(q)) * 0.07f, 4, basL, Mathf.Pi / 4);
        using (Of(Dyed)) m.Box(V(0, 0.315f, -0.04f), V(0.2f, 0.012f, 0.16f), Pal.Dk(team, 0.7f));
        k.G.Box(V(0, 0.48f, -0.138f), V(0.014f, 0.34f, 0.004f), Fire); k.G.Box(V(-0.05f, 0.56f, -0.138f), V(0.08f, 0.01f, 0.004f), Fire); k.G.Box(V(0.05f, 0.42f, -0.138f), V(0.09f, 0.01f, 0.004f), FireL);
        // a skull at the foot of the throne, chains, braziers either side, a pool of lava in the dais
        using (Of(Bone)) { m.Blob(V(-0.1f, 0.2f, 0.1f), V(0.02f, 0.018f, 0.022f), Pal.Ivory, 5, 3, 0.05f, 2); }
        using (Of(Iron)) foreach (float sx in Sides) for (int q = 0; q < 6; q++) m.Blob(V(sx * (0.2f + q * 0.012f), 0.3f - q * 0.045f, 0.06f + q * 0.025f), V(0.01f, 0.01f, 0.01f), IronC, 4, 2, 0, q);
        foreach (float sx in Sides) Brazier(k, V(sx * 0.24f, 0.06f, 0.18f), 0.75f);
        Banner(k, V(-0.27f, 0.06f, -0.2f), team, 0.5f);
        Banner(k, V(0.27f, 0.06f, -0.2f), team, 0.5f);
    }

    static void Bazaar(Kit k, Color team)
    {
        var m = k.S; Color ad = Hex("#9a7e5e");
        using (Of(Brickpave)) m.BoxB(V(0, 0, 0), V(0.72f, 0.03f, 0.6f), Hex("#7a5e44"));
        using (Of(Adobe))
        {
            m.BoxB(V(0, 0.03f, -0.06f), V(0.58f, 0.18f, 0.36f), ad, 0.97f, 0.97f);
            foreach (float sx in Sides) foreach (float sz in Sides) m.Frustum(V(sx * 0.27f, 0.03f, -0.06f + sz * 0.17f), 0.045f, 0.04f, 0.24f, 8, Pal.Dk(ad, 0.9f), 0, null, 1, 0);
            m.Frustum(V(0, 0.21f, -0.08f), 0.17f, 0.16f, 0.12f, 12, ad, 0, null, 1, 0);
            // a minaret
            m.Frustum(V(-0.22f, 0.21f, -0.18f), 0.04f, 0.035f, 0.5f, 8, ad, 0, null, 1, 0); m.Frustum(V(-0.22f, 0.66f, -0.18f), 0.055f, 0.055f, 0.02f, 8, Pal.Dk(ad, 0.8f));
        }
        for (int q = 0; q < 12; q++) { float a = q * Mathf.Tau / 12; if (Mathf.Sin(a) < -0.2f) continue; using (k.At(V(Mathf.Cos(a) * 0.162f, 0.26f, -0.08f + Mathf.Sin(a) * 0.162f), -Mathf.RadToDeg(a) + 90)) m.Box(V(0, 0, 0), V(0.024f, 0.05f, 0.005f), Soot); }
        using (Of(Gilt)) { m.Blob(V(0, 0.33f, -0.08f), V(0.17f, 0.2f, 0.17f), GiltC, 12, 4, 0, 2, null, true); m.Rod(V(0, 0.53f, -0.08f), V(0, 0.66f, -0.08f), 0.01f, GiltC, 4); m.Blob(V(0, 0.67f, -0.08f), V(0.025f, 0.025f, 0.025f), GiltC, 5, 3, 0, 1); }
        using (Of(Bluetile)) { m.Blob(V(-0.22f, 0.68f, -0.18f), V(0.045f, 0.06f, 0.045f), Hex("#3a5a6a"), 8, 3, 0, 3, null, true); foreach (float sx in Sides) foreach (float sz in Sides) m.Blob(V(sx * 0.27f, 0.27f, -0.06f + sz * 0.17f), V(0.05f, 0.06f, 0.05f), sx * sz > 0 ? Hex("#3a5a6a") : Hex("#6a3a2a"), 8, 3, 0, 3, null, true); }
        // arched shopfronts along the front, striped awnings over them in the realm's colour
        for (int q = 0; q < 5; q++)
        {
            float x = -0.22f + q * 0.11f;
            m.Box(V(x, 0.1f, 0.122f), V(0.06f, 0.11f, 0.006f), Soot);
            using (Of(q % 2 == 0 ? CanvasTeam : Canvas)) m.Quad2(V(x - 0.05f, 0.2f, 0.124f), V(x + 0.05f, 0.2f, 0.124f), V(x + 0.055f, 0.13f, 0.22f), V(x - 0.055f, 0.13f, 0.22f), q % 2 == 0 ? team : Hex("#b8a888"));
            using (Of(Timber)) foreach (float sx in Sides) m.Rod(V(x + sx * 0.05f, 0.03f, 0.22f), V(x + sx * 0.05f, 0.13f, 0.22f), 0.005f, WoodD, 3);
        }
        // goods in the court: crates, sacks, jars and a spread carpet
        var g = new Rng(3, 3);
        for (int q = 0; q < 6; q++)
        {
            var p = V(-0.26f + q * 0.1f + g.R(-0.02f, 0.02f), 0.03f, 0.27f + g.R(-0.02f, 0.02f));
            if (q % 3 == 0) using (Of(Timber)) m.BoxB(p, V(0.05f, 0.04f, 0.04f), Wood);
            else if (q % 3 == 1) using (Of(Sackcloth)) m.Blob(p + V(0, 0.02f, 0), V(0.025f, 0.03f, 0.022f), Hex("#8a7a5a"), 6, 3, 0.15f, q);
            else using (Of(Terracotta)) { m.Frustum(p, 0.015f, 0.025f, 0.03f, 7, Hex("#8a4a2a")); m.Frustum(p + V(0, 0.03f, 0), 0.025f, 0.01f, 0.03f, 7, Hex("#8a4a2a")); }
        }
        using (Of(Dyed)) m.Box(V(0.04f, 0.033f, 0.2f), V(0.16f, 0.004f, 0.08f), Pal.Dk(team, 0.85f));
        Banner(k, V(0.32f, 0.03f, 0.25f), team, 0.55f);
        Brazier(k, V(-0.32f, 0.03f, 0.2f), 0.6f);
    }

    static void SkySpire(Kit k, Color team)
    {
        var m = k.S;
        Steps(k, 0.3f, 8, 2, 0.03f, Marble, MarbleD, Mathf.Pi / 8);
        using (Of(Marble))
        {
            m.Frustum(V(0, 0.06f, 0), 0.21f, 0.15f, 0.22f, 8, MarbleD, Mathf.Pi / 8, null, 1, 0);
            // flying buttresses from four piers to the shaft
            for (int q = 0; q < 4; q++)
            {
                float a = q * Mathf.Pi / 2 + Mathf.Pi / 4; var b = V(Mathf.Cos(a) * 0.26f, 0.06f, Mathf.Sin(a) * 0.26f);
                m.BoxB(b, V(0.05f, 0.5f, 0.05f), MarbleC, 0.7f, 0.7f); m.Frustum(b + V(0, 0.5f, 0), 0.03f, 0, 0.12f, 4, MarbleD, Mathf.Pi / 4);
                m.Rod(b + V(0, 0.44f, 0), V(Mathf.Cos(a) * 0.08f, 0.7f, Mathf.Sin(a) * 0.08f), 0.016f, MarbleD, 4);
            }
        }
        using (Of(Keepstone))
        {
            m.Frustum(V(0, 0.28f, 0), 0.12f, 0.085f, 0.88f, 8, StoneC, Mathf.Pi / 8, null, 1, 0);
            m.Frustum(V(0, 1.17f, 0), 0.075f, 0.045f, 0.7f, 8, StoneC, Mathf.Pi / 8, null, 1, 0);
        }
        using (Of(Gilt)) { foreach (float y in new[] { 0.5f, 0.82f, 1.15f }) { float r = 0.12f - 0.035f * (y - 0.28f) / 0.88f + 0.006f; m.Frustum(V(0, y, 0), r + 0.004f, r, 0.025f, 8, GiltC, Mathf.Pi / 8); } m.Frustum(V(0, 1.87f, 0), 0.06f, 0.05f, 0.03f, 8, GiltC); m.Frustum(V(0, 1.9f, 0), 0.045f, 0, 0.36f, 8, GiltC, Mathf.Pi / 8); }
        // tall glowing lancets up the shaft
        foreach (float y in new[] { 0.62f, 0.95f, 1.4f }) k.G.Box(V(0, y, 0.1f - 0.035f * (y - 0.28f) / 0.88f - (y > 1.2f ? 0.02f : 0)), V(0.025f, 0.12f, 0.006f), Hex("#8ad0e8"));
        // rings of light turning about its head, and a star at the tip
        foreach (var (y, r, tilt) in new[] { (1.5f, 0.21f, 18f), (1.72f, 0.15f, -24f) })
            using (k.Rot(V(0, y, 0), tilt, 0, tilt * 0.5f)) Ring(k.G, V(0, 0, 0), r, 0.01f, 14, Hex("#9fe0f0"), 3);
        k.G.Blob(V(0, 2.3f, 0), V(0.04f, 0.06f, 0.04f), Hex("#e8fbff"), 5, 3, 0, 2);
        foreach (float sx in Sides) { Brazier(k, V(sx * 0.17f, 0.06f, 0.24f), 0.55f); }
        Banner(k, V(-0.28f, 0.06f, 0.02f), team, 0.6f);
    }

    static void Starfall(Kit k, Color team)
    {
        var m = k.S;
        Steps(k, 0.33f, 12, 2, 0.03f, Marble, MarbleD);
        using (Of(Keepstone))
        {
            m.Frustum(V(0, 0.06f, 0), 0.24f, 0.21f, 0.6f, 12, StoneC, 0, null, 1, 0);
            for (int q = 0; q < 6; q++) { float a = q * Mathf.Tau / 6 + 0.26f; using (k.At(V(Mathf.Cos(a) * 0.22f, 0.06f, Mathf.Sin(a) * 0.22f), -Mathf.RadToDeg(a) + 90)) m.BoxB(V(0, 0, 0.02f), V(0.05f, 0.5f, 0.06f), StoneD, 1, 0.4f); }
        }
        using (Of(Marble)) { m.Frustum(V(0, 0.66f, 0), 0.24f, 0.25f, 0.05f, 12, MarbleD); }
        using (Of(Gilt)) Ring(m, V(0, 0.71f, 0), 0.248f, 0.01f, 16, GiltC, 4);
        using (Of(Iron)) m.Blob(V(0, 0.71f, 0), V(0.23f, 0.24f, 0.23f), Hex("#8a949e"), 12, 4, 0, 1, null, true);
        // the slot in the dome, a verdigris telescope out of it
        for (int q = 0; q < 5; q++) { float lat = 8 + q * 17; var p = V(0, 0.71f + Mathf.Sin(Mathf.DegToRad(lat)) * 0.24f, Mathf.Cos(Mathf.DegToRad(lat)) * 0.234f); using (k.Rot(p, -lat, 0, 0)) m.Box(V(0, 0, 0), V(0.07f, 0.075f, 0.01f), Hex("#101218")); }
        using (Of(Verdigris))
        {
            m.Rod(V(0, 0.8f, 0.05f), V(0, 1.08f, 0.38f), 0.036f, 0.044f, BronzeC, 8); m.Rod(V(0, 1.08f, 0.38f), V(0, 1.12f, 0.43f), 0.05f, BronzeC, 8);
            foreach (float t in new[] { 0.3f, 0.7f }) { var p = V(0, 0.8f, 0.05f).Lerp(V(0, 1.08f, 0.38f), t); m.Rod(p - V(0, 0, 0.01f), p + V(0, 0, 0.01f), 0.05f, BronzeC, 8); }
        }
        k.G.Disc(V(0, 1.122f, 0.432f), 0.034f, 8, Hex("#bfe8ff"));
        // the fallen star, caught in an iron claw over the dome
        using (Of(Iron)) { m.Rod(V(0, 0.94f, -0.02f), V(0, 1.14f, -0.02f), 0.012f, IronC, 4); foreach (float a in new[] { 0.3f, 2.4f, 4.5f }) m.Rod(V(0, 1.14f, -0.02f), V(Mathf.Cos(a) * 0.06f, 1.24f, -0.02f + Mathf.Sin(a) * 0.06f), 0.007f, IronC, 3); }
        var sc = V(0, 1.24f, -0.02f);
        foreach (float yaw in new[] { 0f, 60f, 120f }) using (k.At(sc, yaw)) for (int q = 0; q < 5; q++)
        {
            float a = Mathf.Pi / 2 + q * Mathf.Tau / 5, ai = a + Mathf.Pi / 5, ap = a - Mathf.Pi / 5;
            var tip = V(Mathf.Cos(a) * 0.12f, Mathf.Sin(a) * 0.12f, 0); var i0 = V(Mathf.Cos(ap) * 0.045f, Mathf.Sin(ap) * 0.045f, 0); var i1 = V(Mathf.Cos(ai) * 0.045f, Mathf.Sin(ai) * 0.045f, 0);
            k.G.Tri2(V(0, 0, 0), i0, tip, Hex("#c8ecff")); k.G.Tri2(V(0, 0, 0), tip, i1, Hex("#90c8f0"));
        }
        k.G.Blob(sc, V(0.04f, 0.04f, 0.04f), Hex("#ffffff"), 6, 3, 0, 3);
        for (int q = 0; q < 4; q++) { float a = Mathf.DegToRad(40 + q * 33); k.G.Box(V(Mathf.Cos(a) * 0.213f, 0.42f, Mathf.Sin(a) * 0.213f), V(0.03f, 0.08f, 0.03f), Hex("#ffd890")); }
        using (Of(Timber)) m.Box(V(0, 0.14f, 0.22f), V(0.07f, 0.13f, 0.012f), WoodD);
        Brazier(k, V(0.24f, 0.06f, 0.2f), 0.55f);
        Banner(k, V(-0.27f, 0.06f, 0.18f), team, 0.5f);
    }

    static void IronBastion(Kit k, Color team)
    {
        var m = k.S;
        using (Of(Flagstone)) m.BoxB(V(0, 0, 0), V(0.66f, 0.04f, 0.66f), StoneD, 0.96f, 0.96f);
        using (Of(Rock)) m.Frustum(V(0, 0.04f, 0), 0.31f, 0.28f, 0.1f, 8, Hex("#4a4644"), Mathf.Pi / 8, null, 1, 0);
        using (Of(Iron))
        {
            m.Frustum(V(0, 0.14f, 0), 0.27f, 0.24f, 0.5f, 8, IronC, Mathf.Pi / 8, null, 1, 0);
            m.Frustum(V(0, 0.64f, 0), 0.25f, 0.29f, 0.06f, 8, IronC, Mathf.Pi / 8);
            Crenels(k, V(0, 0.7f, 0), 0.26f, 0.09f, 8, IronC, Mathf.Pi / 8);
            m.Frustum(V(0, 0.7f, -0.02f), 0.12f, 0.11f, 0.36f, 8, IronC, Mathf.Pi / 8, null, 1, 0);
            m.Frustum(V(0, 1.03f, -0.02f), 0.13f, 0.13f, 0.03f, 8, IronC, Mathf.Pi / 8);
            // spikes along the parapet
            for (int q = 0; q < 8; q++) { float a = q * Mathf.Tau / 8; using (k.Rot(V(Mathf.Cos(a) * 0.29f, 0.67f, Mathf.Sin(a) * 0.29f), Mathf.Sin(a) * 50, 0, -Mathf.Cos(a) * 50)) m.Frustum(V(0, 0, 0), 0.012f, 0, 0.08f, 4, IronC); }
        }
        using (Of(Iron))
            foreach (float y in new[] { 0.22f, 0.44f })
            {
                float r = 0.27f - (y - 0.14f) * 0.06f + 0.01f; m.Frustum(V(0, y, 0), r, r, 0.035f, 8, Hex("#5a5a5e"), Mathf.Pi / 8, null, 1, 0);
                for (int q = 0; q < 16; q++) { float a = q * Mathf.Tau / 16; m.Box(V(Mathf.Cos(a) * r * 0.97f, y + 0.017f, Mathf.Sin(a) * r * 0.97f), V(0.014f, 0.014f, 0.014f), Hex("#8a8a8e")); }
            }
        using (Of(SlateTeam)) { m.Frustum(V(0, 1.06f, -0.02f), 0.15f, 0, 0.24f, 8, Pal.Dk(team, 0.8f), Mathf.Pi / 8); }
        using (Of(Iron)) m.Rod(V(0, 1.3f, -0.02f), V(0, 1.4f, -0.02f), 0.008f, IronC, 3);
        // the gate: a portcullis in a deep arch, its teeth just off the ground
        m.Box(V(0, 0.25f, 0.248f), V(0.13f, 0.22f, 0.01f), Soot);
        using (Of(Iron)) { for (int q = -2; q <= 2; q++) m.Box(V(q * 0.026f, 0.25f, 0.258f), V(0.007f, 0.22f, 0.007f), IronC); foreach (float yy in new[] { 0.2f, 0.3f }) m.Box(V(0, yy, 0.258f), V(0.13f, 0.007f, 0.007f), IronC); }
        // forge-light in its slits, smoke from the turret
        foreach (var (a, y) in new[] { (1.15f, 0.52f), (1.99f, 0.52f), (1.57f, 0.9f), (0.6f, 0.34f), (2.55f, 0.34f) })
        {
            float r = y > 0.8f ? 0.112f : 0.252f - (y - 0.14f) * 0.06f; k.G.Box(V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r - (y > 0.8f ? 0.02f : 0)), V(0.02f, 0.07f, 0.02f), Fire);
        }
        using (new Bare(k)) Cities.Smoke(k, V(0.1f, 0.78f, -0.16f), 1.0f, Hex("#8a8682"));
        Banner(k, V(-0.2f, 0.7f, -0.14f), team, 0.34f);
        foreach (float sx in Sides) Brazier(k, V(sx * 0.22f, 0.04f, 0.3f), 0.55f);
    }

    static void Nexus(Kit k, Color team)
    {
        var m = k.S; Color dk = Hex("#2a2236"), vio = Hex("#6a3aa0"), glow = Hex("#c8a0ff");
        using (Of(Duskpave)) m.Frustum(V(0, 0, 0), 0.34f, 0.33f, 0.04f, 12, Hex("#2e2a36"), 0, null, 1, 0);
        using (Of(Obsidian)) { m.Frustum(V(0, 0.04f, 0), 0.2f, 0.17f, 0.06f, 8, dk); m.Frustum(V(0, 0.1f, 0), 0.1f, 0.035f, 1.04f, 6, dk, 0, null, 1, 0); }
        // a ring of rune-stones round the dais, the circle between them glowing
        using (Of(Obsidian)) for (int q = 0; q < 8; q++) { float a = q * Mathf.Tau / 8 + 0.2f; using (k.At(V(Mathf.Cos(a) * 0.28f, 0.04f, Mathf.Sin(a) * 0.28f), -Mathf.RadToDeg(a) + 90)) { m.BoxB(V(0, 0, 0), V(0.05f, 0.12f + 0.04f * (q % 2), 0.03f), dk, 0.6f, 0.8f); k.G.Box(V(0, 0.06f, 0.016f), V(0.012f, 0.05f, 0.003f), glow); } }
        Ring(k.G, V(0, 0.045f, 0), 0.24f, 0.006f, 20, glow, 3);
        using (Of(Gilt)) foreach (float y in new[] { 0.36f, 0.66f, 0.92f }) { float r = 0.1f - 0.063f * (y - 0.1f) + 0.006f; m.Frustum(V(0, y, 0), r, r, 0.025f, 6, GiltC); }
        k.G.Box(V(0, 0.5f, 0.078f), V(0.016f, 0.18f, 0.005f), glow);
        k.G.Frustum(V(0, 1.12f, 0), 0, 0.055f, 0.09f, 6, glow); k.G.Frustum(V(0, 1.21f, 0), 0.055f, 0, 0.22f, 6, glow); k.G.Blob(V(0, 1.23f, 0), V(0.03f, 0.03f, 0.03f), Hex("#ffffff"), 5, 3, 0, 2);
        // shards of black crystal turning about it, lit within
        foreach (var (a, y, s) in new[] { (0.3f, 0.45f, 1f), (1.35f, 0.8f, 0.8f), (2.4f, 0.55f, 0.9f), (3.5f, 0.95f, 0.75f), (4.5f, 0.4f, 1f), (5.5f, 0.7f, 0.85f) })
        {
            var p = V(Mathf.Cos(a) * 0.27f, y, Mathf.Sin(a) * 0.27f);
            using (Of(Obsidian)) using (k.Rot(p, 12 * Mathf.Sin(a * 3), 0, 15 * Mathf.Cos(a * 2))) { m.Frustum(V(0, -0.08f * s, 0), 0, 0.04f * s, 0.08f * s, 4, vio, a); m.Frustum(V(0, 0, 0), 0.04f * s, 0, 0.16f * s, 4, vio, a); }
            k.G.Blob(p, V(0.016f, 0.016f, 0.016f), glow, 4, 2, 0, 3);
        }
        using (k.Rot(V(0, 0.68f, 0), 16, 0, -8)) for (int q = 0; q < 14; q++) { float a0 = q * Mathf.Tau / 14, a1 = (q + 0.55f) * Mathf.Tau / 14; k.G.Rod(V(Mathf.Cos(a0) * 0.27f, 0, Mathf.Sin(a0) * 0.27f), V(Mathf.Cos(a1) * 0.27f, 0, Mathf.Sin(a1) * 0.27f), 0.005f, Hex("#9a6ae0"), 3); }
        Banner(k, V(0.26f, 0.04f, 0.2f), team, 0.45f);
    }

    static void Forum(Kit k, Color team)
    {
        var m = k.S;
        Steps(k, 0.37f, 16, 3, 0.03f, Marble, MarbleD);
        using (Of(Marble)) { m.Frustum(V(0, 0.09f, 0), 0.17f, 0.17f, 0.42f, 12, MarbleD, 0, null, 1, 0); }
        m.Box(V(0, 0.19f, 0.172f), V(0.08f, 0.2f, 0.008f), Soot);
        using (Of(Verdigris)) m.Box(V(0, 0.17f, 0.176f), V(0.06f, 0.16f, 0.006f), BronzeC);
        for (int q = 0; q < 12; q++) { float a = q * Mathf.Tau / 12 + Mathf.Pi / 12; Column(k, V(Mathf.Cos(a) * 0.255f, 0.09f, Mathf.Sin(a) * 0.255f), 0.019f, 0.42f); }
        using (Of(Marble))
        {
            m.Frustum(V(0, 0.51f, 0), 0.29f, 0.29f, 0.05f, 16, MarbleD, 0, MarbleC);
            m.Frustum(V(0, 0.56f, 0), 0.27f, 0.25f, 0.03f, 16, MarbleC);
            m.Frustum(V(0, 0.59f, 0), 0.21f, 0.2f, 0.07f, 16, MarbleD, 0, null, 1, 0);
        }
        // a dome of old bronze gone green, ribbed, with a gilt lantern
        using (Of(Verdigris)) { m.Blob(V(0, 0.66f, 0), V(0.205f, 0.2f, 0.205f), BronzeC, 16, 4, 0, 1, null, true); for (int q = 0; q < 8; q++) { float a = q * Mathf.Tau / 8; m.Rod(V(Mathf.Cos(a) * 0.205f, 0.66f, Mathf.Sin(a) * 0.205f), V(Mathf.Cos(a) * 0.04f, 0.85f, Mathf.Sin(a) * 0.04f), 0.008f, BronzeC, 3); } }
        using (Of(Gilt)) { m.Frustum(V(0, 0.85f, 0), 0.045f, 0.04f, 0.08f, 8, GiltC, 0, null, 1, 0); m.Blob(V(0, 0.93f, 0), V(0.045f, 0.035f, 0.045f), GiltC, 6, 3, 0, 1, null, true); m.Rod(V(0, 0.96f, 0), V(0, 1.1f, 0), 0.008f, GiltC, 4); m.Blob(V(0, 1.11f, 0), V(0.02f, 0.02f, 0.02f), GiltC, 4, 3, 0, 2); }
        k.G.Box(V(0, 0.885f, 0), V(0.05f, 0.04f, 0.05f), FireL);
        foreach (float sx in Sides) { Statue(k, V(sx * 0.21f, 0.0f, 0.36f), 1.1f, Marble, MarbleC, sx * -15, sx < 0); Brazier(k, V(sx * 0.33f, 0, 0.18f), 0.6f); }
        using (Of(Dyed)) using (k.At(V(0, 0.535f, 0.29f), 0)) m.Box(V(0, 0, 0), V(0.14f, 0.035f, 0.008f), team);
        Rubble(k, V(-0.3f, 0, -0.26f), 4, Marble, MarbleC, 9);
    }

    static void Admiralty(Kit k, Color team)
    {
        var m = k.S; Color st = Hex("#8a8c88"), stD = Hex("#6a6e6c");
        using (Of(Flagstone)) m.BoxB(V(0, 0, 0), V(0.7f, 0.04f, 0.6f), stD);
        using (new Bare(k)) m.Box(V(0.19f, 0.043f, 0.14f), V(0.26f, 0.004f, 0.3f), Water, 1, 1, Hex("#33505e"));
        using (Of(Seastone)) { m.BoxB(V(0.19f, 0.0f, -0.02f), V(0.3f, 0.045f, 0.03f), stD); m.BoxB(V(0.335f, 0.0f, 0.14f), V(0.03f, 0.045f, 0.3f), stD); }
        using (Of(Seastone))
        {
            m.BoxB(V(-0.1f, 0.04f, -0.04f), V(0.34f, 0.28f, 0.28f), st);
            foreach (float sx in Sides) m.BoxB(V(-0.1f + sx * 0.175f, 0.04f, 0.1f), V(0.04f, 0.3f, 0.04f), stD);
        }
        using (Of(SlateTeam)) m.Gable(V(-0.1f, 0.32f, -0.04f), 0.4f, 0.34f, 0.15f, Pal.Dk(team, 0.75f), st);
        using (Of(Timber)) m.Box(V(-0.1f, 0.1f, 0.102f), V(0.07f, 0.12f, 0.012f), WoodD);
        foreach (float sx in Sides) Cities.Pane(k, V(-0.1f + sx * 0.11f, 0.22f, 0.101f), V(0.035f, 0.06f, 0.006f));
        // the anchor over the door, in old bronze
        var an = V(-0.1f, 0.23f, 0.104f); const float A = 1.5f;
        using (Of(Verdigris))
        {
            m.Box(an + V(0, 0.005f, 0) * A, V(0.012f, 0.1f, 0.006f) * A, BronzeC); m.Box(an + V(0, 0.04f, 0) * A, V(0.06f, 0.01f, 0.006f) * A, BronzeC);
            for (int q = 0; q < 6; q++) { float a0 = Mathf.Pi * (1.1f + 0.8f * q / 6), a1 = Mathf.Pi * (1.1f + 0.8f * (q + 1) / 6); m.Rod(an + V(Mathf.Cos(a0) * 0.045f, Mathf.Sin(a0) * 0.045f, 0) * A, an + V(Mathf.Cos(a1) * 0.045f, Mathf.Sin(a1) * 0.045f, 0) * A, 0.008f, BronzeC, 3); }
        }
        // the light tower behind
        var tw = V(-0.18f, 0.04f, -0.2f);
        using (Of(Seastone))
        {
            m.BoxB(tw, V(0.19f, 1.0f, 0.19f), st, 0.8f, 0.8f);
            foreach (float y in new[] { 0.34f, 0.68f }) m.BoxB(tw + V(0, y, 0), V(0.18f - y * 0.03f, 0.03f, 0.18f - y * 0.03f), stD);
            m.BoxB(tw + V(0, 1.0f, 0), V(0.2f, 0.03f, 0.2f), stD);
            for (int q = 0; q < 8; q++) { float a = q * Mathf.Tau / 8; if (q % 2 == 0) m.BoxB(tw + V(Mathf.Cos(a) * 0.085f, 1.03f, Mathf.Sin(a) * 0.085f), V(0.035f, 0.04f, 0.035f), stD); }
        }
        k.G.Frustum(tw + V(0, 1.03f, 0), 0.05f, 0.02f, 0.12f, 6, Fire); k.G.Frustum(tw + V(0, 1.03f, 0), 0.03f, 0, 0.09f, 5, FireL);
        using (Of(Iron)) for (int q = 0; q < 4; q++) { float a = q * Mathf.Pi / 2 + Mathf.Pi / 4; m.Rod(tw + V(Mathf.Cos(a) * 0.06f, 1.03f, Mathf.Sin(a) * 0.06f), tw + V(Mathf.Cos(a) * 0.06f, 1.14f, Mathf.Sin(a) * 0.06f), 0.007f, IronC, 3); }
        using (Of(Lead)) m.Frustum(tw + V(0, 1.14f, 0), 0.1f, 0, 0.14f, 4, Hex("#4a5258"), Mathf.Pi / 4);
        using (Of(Iron)) m.Rod(tw + V(0, 1.28f, 0), tw + V(0, 1.38f, 0), 0.007f, IronC, 3);
        k.G.Box(tw + V(0, 0.84f, 0.097f), V(0.03f, 0.06f, 0.006f), Hex("#ffb060"));
        using (new Bare(k)) Cities.Smoke(k, tw + V(0, 1.2f, 0), 0.8f, Hex("#8a8682"));
        // a dark-hulled ship at the mooring, sails furled, the realm's colours at the masthead
        var sh = V(0.19f, 0.045f, 0.14f);
        using (Of(Timber)) { m.Box(sh + V(0, 0.03f, 0), V(0.09f, 0.06f, 0.26f), Hex("#3a2818"), 1.3f, 1.08f); m.Box(sh + V(0, 0.062f, 0), V(0.1f, 0.006f, 0.26f), Wood); m.Rod(sh + V(0, 0.06f, 0.13f), sh + V(0, 0.12f, 0.24f), 0.006f, WoodD, 3); }
        foreach (var (z, h) in new[] { (-0.05f, 0.72f), (0.06f, 0.6f) })
        {
            using (Of(Timber)) m.Rod(sh + V(0, 0.06f, z), sh + V(0, h, z), 0.008f, 0.006f, WoodD, 4);
            foreach (float y in new[] { h * 0.55f, h * 0.85f })
            {
                using (Of(Timber)) m.Rod(sh + V(-0.1f, y, z), sh + V(0.1f, y, z), 0.005f, WoodD, 3);
                using (Of(Sackcloth)) m.Quad2(sh + V(-0.09f, y - 0.005f, z), sh + V(0.09f, y - 0.005f, z), sh + V(0.08f, y - 0.09f, z + 0.015f), sh + V(-0.08f, y - 0.09f, z + 0.015f), Hex("#a89c84"));
            }
            using (Of(Dyed)) m.Pennant(sh + V(0, h + 0.06f, z), sh + V(0, h - 0.02f, z), sh + V(0.11f, h + 0.02f, z), team);
        }
        using (Of(Leather)) m.Rod(sh + V(0, 0.06f, -0.13f), V(0.06f, 0.05f, -0.02f), 0.004f, Hex("#3a2a1a"), 3);
        using (Of(Timber)) foreach (float x in new[] { -0.3f, -0.26f }) m.BoxB(V(x, 0.04f, 0.24f), V(0.035f, 0.035f, 0.035f), Wood);
    }

    static void GreatWork(Kit k, Color team)
    {
        var m = k.S;
        Steps(k, 0.36f, 8, 2, 0.03f, Marble, MarbleD, Mathf.Pi / 8);
        using (Of(Marble)) { m.Frustum(V(0, 0.06f, 0), 0.26f, 0.21f, 0.15f, 8, MarbleD, Mathf.Pi / 8, null, 1, 0); m.Frustum(V(0, 0.21f, 0), 0.18f, 0.15f, 0.12f, 8, MarbleC, Mathf.Pi / 8, null, 1, 0); }
        using (Of(Gilt)) Ring(m, V(0, 0.33f, 0), 0.15f, 0.012f, 8, GiltC, 4);
        // four bronze arms climb to hold the sun, and then close above it
        using (Of(Verdigris))
            for (int q = 0; q < 4; q++)
            {
                float a = q * Mathf.Pi / 2 + 0.78f;
                m.Rod(V(Mathf.Cos(a) * 0.15f, 0.33f, Mathf.Sin(a) * 0.15f), V(Mathf.Cos(a) * 0.32f, 1.0f, Mathf.Sin(a) * 0.32f), 0.024f, 0.018f, BronzeC, 5);
                m.Rod(V(Mathf.Cos(a) * 0.32f, 1.0f, Mathf.Sin(a) * 0.32f), V(Mathf.Cos(a) * 0.1f, 1.7f, Mathf.Sin(a) * 0.1f), 0.018f, 0.012f, BronzeC, 5);
                m.Blob(V(Mathf.Cos(a) * 0.32f, 1.0f, Mathf.Sin(a) * 0.32f), V(0.03f, 0.03f, 0.03f), BronzeC, 5, 3, 0, q);
            }
        k.G.Blob(V(0, 1.05f, 0), V(0.19f, 0.19f, 0.19f), Hex("#ff9a30"), 10, 5, 0, 3, Hex("#ffd27a")); k.G.Blob(V(0, 1.05f, 0), V(0.1f, 0.26f, 0.1f), Hex("#fff0c0"), 6, 3, 0, 4);
        using (Of(Gilt))
            foreach (var (r, tx, tz) in new[] { (0.36f, 0f, 0f), (0.33f, 62f, 20f), (0.3f, -58f, -30f) })
                using (k.Rot(V(0, 1.05f, 0), tx, 0, tz)) { Ring(m, V(0, 0, 0), r, 0.016f, 16, GiltC, 4); for (int q = 0; q < 8; q++) { float a = q * Mathf.Tau / 8; m.Box(V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), V(0.03f, 0.03f, 0.03f), GiltC); } }
        foreach (var (a, y, c) in new[] { (0.5f, 1.05f, Hex("#7fd8f0")), (2.8f, 1.2f, Hex("#ff8a7a")), (4.4f, 0.9f, Hex("#a8f08a")) }) k.G.Blob(V(Mathf.Cos(a) * 0.36f, y, Mathf.Sin(a) * 0.36f), V(0.035f, 0.035f, 0.035f), c, 5, 3, 0, 5);
        using (Of(Gilt)) m.Frustum(V(0, 1.7f, 0), 0.03f, 0, 0.5f, 6, GiltC);
        k.G.Blob(V(0, 2.22f, 0), V(0.045f, 0.045f, 0.045f), Hex("#fff0c0"), 5, 3, 0, 6);
        foreach (float sx in Sides) { Banner(k, V(sx * 0.3f, 0.06f, 0.22f), team, 0.6f, 0.2f * sx); Brazier(k, V(sx * 0.18f, 0.06f, 0.3f), 0.55f); }
    }
}
