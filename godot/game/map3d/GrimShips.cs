// Grim (textured): new ships. Planked hulls lofted from keel to sheer in strakes, a wale in the realm's colour, decks of planks and a
// rail; square sails that belly in the wind, with reef bands and the realm's stripes, yards, shrouds and stays. The galley a lean
// oared hull with a bronze ram and a stern awning; the trireme the same with a fighting deck of shields; the longship clinker-built
// with a dragon prow, a shield rail and a striped sail; the ironprow plated in iron with a long beak; the warship and the man-of-war
// high-castled, gun-ported, two and three masted. The tide serpent a scaled sea-drake with a sail of fin down its back. Oars, the
// muzzle and the serpent's neck move about the same pivots as before.
using System;
using Godot;

namespace Meridian.Game.Map3D;

public static partial class Figures
{
    static readonly Color Tar = new("#2a221c"), Bronze = new("#a06a2c");

    /// A planked hull (waterline y = 0, bow toward +Z): stations from stern to bow, each a section from keel to gunwale.
    /// Returns the deck height at the middle.
    static float GHull(Kit k, Color team, float len, float beam, float high, bool ports, bool clinker, Color? wood = null)
    {
        var s = k.S; var wd = wood ?? Pal.Wood;
        float[] zs = { -0.74f, -0.6f, -0.42f, -0.2f, 0.02f, 0.24f, 0.44f, 0.62f, 0.78f };
        float[] w = { 0.03f, 0.13f, 0.19f, 0.215f, 0.22f, 0.21f, 0.17f, 0.1f, 0.015f };
        float[] gy = { 0.36f, 0.24f, 0.17f, 0.145f, 0.135f, 0.145f, 0.17f, 0.24f, 0.38f };
        float[] ky = { 0.16f, -0.02f, -0.07f, -0.09f, -0.09f, -0.09f, -0.07f, -0.02f, 0.2f };
        float[] fx = { 0, 0.55f, 0.86f, 1.0f, 0.97f };
        float[] fy = { 0, 0.12f, 0.38f, 0.7f, 1.0f };
        int m = zs.Length, nj = fx.Length;
        Vector3 P(int i, int j, float sx) => V(sx * w[i] * beam * fx[j], ky[i] + (gy[i] * high - ky[i]) * fy[j], zs[i] * len);
        for (int i = 0; i < m - 1; i++)
        {
            var o = V(0, 0.06f, (zs[i] + zs[i + 1]) / 2 * len);
            foreach (float sx in Sides)
                for (int j = 0; j < nj - 1; j++)
                {
                    var col = j == nj - 2 ? team : j == 0 ? Tar : (j % 2 == 0 ? wd : Pal.Dk(wd, 0.82f));
                    var off = clinker && j > 0 ? V(sx * 0.006f, 0, 0) : V(0, 0, 0);
                    s.Quad(P(i, j, sx), P(i + 1, j, sx), P(i + 1, j + 1, sx) + off, P(i, j + 1, sx) + off, col, o);
                }
            // deck, a little below the sheer, and the rail along it
            float d0 = gy[i] * high - 0.045f, d1 = gy[i + 1] * high - 0.045f;
            foreach (float sx in Sides) s.Quad(V(sx * w[i] * beam * 0.95f, d0, zs[i] * len), V(sx * w[i + 1] * beam * 0.95f, d1, zs[i + 1] * len), V(0, d1, zs[i + 1] * len), V(0, d0, zs[i] * len), i % 2 == 0 ? Pal.LWood : Pal.Dk(Pal.LWood, 0.9f), V(0, -1, o.Z));
            foreach (float sx in Sides)
            {
                s.Rod(P(i, nj - 1, sx) + V(0, 0.012f, 0), P(i + 1, nj - 1, sx) + V(0, 0.012f, 0), 0.012f, Pal.DWood, 4);
                s.Rod(P(i, 3, sx) + V(sx * 0.01f, 0, 0), P(i + 1, 3, sx) + V(sx * 0.01f, 0, 0), 0.011f, Tar, 4);
                if (ports && i >= 2 && i <= 5) s.Box((P(i, 3, sx) + P(i + 1, 3, sx)) / 2 + V(sx * 0.012f, 0.035f, 0), V(0.02f, 0.045f, 0.05f), Grime);
            }
        }
        // stem and sternpost
        s.Rod(V(0, ky[m - 1], zs[m - 1] * len), V(0, gy[m - 1] * high + 0.04f, zs[m - 1] * len + 0.02f), 0.02f, Pal.DWood, 4);
        s.Rod(V(0, ky[0], zs[0] * len), V(0, gy[0] * high + 0.03f, zs[0] * len - 0.02f), 0.02f, Pal.DWood, 4);
        return gy[4] * high - 0.045f;
    }

    /// A mast with square sails bellying forward, reef bands, yards, shrouds to the rails and a stay to the bow.
    static void GMast(Kit k, Color team, float z, float deck, float h, float yard, int sails, bool stripes, bool top, float beam)
    {
        var s = k.S;
        s.Rod(V(0, deck, z), V(0, h, z), 0.026f, 0.016f, Pal.Wood, 6);
        if (top) s.Frustum(V(0, h - 0.28f, z), 0.06f, 0.07f, 0.04f, 8, Pal.DWood);
        float y1 = h - 0.08f;
        for (int n = 0; n < sails; n++)
        {
            float sh = (h - deck - 0.22f) / sails * 0.84f, yw = yard * (1 - 0.2f * n);
            s.Rod(V(-yw, y1, z + 0.015f), V(yw, y1, z + 0.015f), 0.013f, 0.013f, Pal.DWood, 5);
            int cols = 5, rows = 3;
            Vector3 SP(int i, int j) { float u = i / (float)cols, v = j / (float)rows; return V(-yw * 0.96f + yw * 1.92f * u * (1 + 0.04f * v) - 0.04f * yw * v, y1 - sh * v, z + 0.025f + 0.13f * Mathf.Sin(Mathf.Pi * u) * Mathf.Sin(Mathf.Pi * (0.12f + 0.88f * v))); }
            for (int i = 0; i < cols; i++) for (int j = 0; j < rows; j++)
            {
                bool band = stripes && (i == 1 || i == 3);
                s.Quad2(SP(i, j), SP(i + 1, j), SP(i + 1, j + 1), SP(i, j + 1), band ? team : (j % 2 == 0 ? Pal.Cream : Pal.Dk(Pal.Cream, 0.92f)));
            }
            for (int i = 0; i < cols; i++) s.Rod(SP(i, 1) + V(0, 0, 0.004f), SP(i + 1, 1) + V(0, 0, 0.004f), 0.003f, Pal.Dk(Pal.Cream, 0.6f), 3);
            foreach (float sx in Sides) s.Rod(SP(sx < 0 ? 0 : cols, rows), V(sx * 0.2f * beam, deck + 0.04f, z - 0.02f), 0.003f, Rope, 3);
            y1 -= sh + 0.05f;
        }
        foreach (float sx in Sides) for (int q = 0; q < 3; q++) s.Rod(V(0, h - 0.12f, z), V(sx * 0.21f * beam, deck + 0.02f, z - 0.1f + q * 0.07f), 0.0035f, Tar, 3);
        Pennant(k, V(0, h + 0.1f, z), team, 0.24f, 0.09f, -1); s.Rod(V(0, h - 0.02f, z), V(0, h + 0.1f, z), 0.008f, Pal.Wood, 3);
    }
    /// The oars of a rowed ship, five a side, each one sweeping about its tholepin.
    static void GOars(Kit k, float y, float x, int n, float z0, float dz, float reach)
    {
        var s = k.S;
        for (int i = 0; i < n; i++)
        {
            float z = z0 + i * dz;
            foreach (float sx in Sides)
                using (k.Part(sx < 0 ? Rg.OarL : Rg.OarR, V(sx * x, y, z)))
                {
                    var tip = V(sx * (x + reach), -0.02f, z - 0.1f);
                    s.Rod(V(sx * (x - 0.04f), y + 0.01f, z), tip, 0.011f, Pal.LWood, 4);
                    s.Box(tip + V(sx * 0.03f, 0.004f, -0.01f), V(0.07f, 0.008f, 0.035f), Pal.LWood);
                }
        }
    }

    static void GShip(Kit k, string type, Color team)
    {
        var s = k.S;
        if (type == "tideserpent") { GTideSerpent(k, team); return; }
        if (type is "galley" or "trireme" or "longship" or "ironprow")
        {
            bool iron = type == "ironprow", lng = type == "longship";
            float sc = lng ? 1.06f : iron ? 1.1f : 0.98f;
            using var _ = k.At(V(0, 0, 0), 0, sc);
            float deck = GHull(k, team, iron ? 1.05f : 1, iron ? 1.15f : 1, iron ? 1.15f : 1, false, lng);
            GOars(k, 0.13f, iron ? 0.24f : 0.2f, 5, -0.36f, 0.18f, 0.3f);
            if (lng)
            {
                // the dragon prow and curled stern, shields along the rail
                Vector3 prev = V(0, 0.36f, 0.78f);
                for (int q = 1; q <= 4; q++) { var p = V(0, 0.36f + q * 0.1f, 0.78f + q * 0.04f - q * q * 0.006f); s.Rod(prev, p, 0.032f - q * 0.003f, Pal.DWood, 6); prev = p; }
                s.Blob(prev + V(0, 0.02f, 0.04f), V(0.04f, 0.045f, 0.07f), Pal.DWood, 6, 3, 0, 2); s.Rod(prev + V(0, 0.01f, 0.08f), prev + V(0, -0.01f, 0.15f), 0.03f, 0.015f, Pal.DWood, 5);
                foreach (float sx in Sides) { k.G.Blob(prev + V(sx * 0.03f, 0.04f, 0.07f), V(0.008f, 0.008f, 0.006f), Hex("#ffb347"), 4, 2, 0, 3); s.Rod(prev + V(sx * 0.02f, 0.06f, 0.0f), prev + V(sx * 0.04f, 0.13f, -0.06f), 0.012f, 0, Pal.Ivory, 3); }
                prev = V(0, 0.36f, -0.74f);
                for (int q = 1; q <= 4; q++) { float a = q * 0.6f; var p = V(0, 0.36f + Mathf.Sin(a) * 0.14f + q * 0.03f, -0.74f - Mathf.Cos(a) * 0.05f - q * 0.02f + 0.06f); s.Rod(prev, p, 0.03f - q * 0.004f, Pal.DWood, 6); prev = p; }
                for (int i = 0; i < 5; i++) foreach (float sx in Sides) using (k.Rot(V(sx * 0.225f, 0.17f, -0.36f + i * 0.18f + 0.09f), 0, 0, -sx * 90))
                {
                    s.Frustum(V(0, 0, 0), 0.068f, 0.064f, 0.016f, 10, i % 2 == 0 ? team : Pal.Cream); s.Blob(V(0, 0.016f, 0), V(0.018f, 0.012f, 0.018f), Iron, 5, 2, 0, 1, null, true);
                    s.Frustum(V(0, 0.016f, 0), 0.07f, 0.07f, 0.006f, 10, Iron, 0, null, 1, 0);
                }
                GMast(k, team, 0.05f, deck, 1.12f, 0.46f, 1, true, false, 1);
                return;
            }
            if (iron)
            {
                // iron plates along the hull, a long iron beak, a plated castle aft
                foreach (float sx in Sides) for (int i = 0; i < 6; i++) { s.Box(V(sx * 0.245f, 0.08f, -0.46f + i * 0.18f), V(0.018f, 0.1f, 0.16f), Iron); s.Blob(V(sx * 0.255f, 0.11f, -0.46f + i * 0.18f), V(0.008f, 0.008f, 0.008f), Pal.Dk(Iron, 0.7f), 4, 2, 0, 1); }
                s.Rod(V(0, 0.05f, 0.78f), V(0, 0.0f, 1.12f), 0.07f, 0, Iron, 6); foreach (float sx in Sides) s.Rod(V(0, 0.03f, 0.95f), V(sx * 0.07f, 0.03f, 0.88f), 0.016f, 0, Iron, 4);
                s.BoxB(V(0, deck, -0.5f), V(0.28f, 0.2f, 0.26f), Iron, 0.92f, 0.92f, Pal.DWood);
                for (int q = -1; q <= 1; q++) s.BoxB(V(q * 0.09f, deck + 0.2f, -0.5f + 0.12f), V(0.05f, 0.05f, 0.03f), Iron);
                s.Box(V(0, deck + 0.1f, -0.5f + 0.132f), V(0.1f, 0.08f, 0.008f), team);
                GMast(k, team, 0.1f, deck, 1.22f, 0.44f, 1, true, false, 1.15f);
                return;
            }
            // galley and trireme: a bronze ram, a curled stern, an awning aft
            s.Rod(V(0, 0.04f, 0.76f), V(0, 0.0f, 0.95f), 0.04f, 0, Bronze, 6); foreach (float sx in Sides) s.Rod(V(0, 0.03f, 0.84f), V(sx * 0.05f, 0.03f, 0.8f), 0.012f, 0, Bronze, 4);
            foreach (float sx in Sides) k.G.Blob(V(sx * 0.07f, 0.24f, 0.62f), V(0.016f, 0.016f, 0.008f), Hex("#e6e2d0"), 5, 3, 0, 2);
            Vector3 pv = V(0, 0.36f, -0.74f);
            for (int q = 1; q <= 4; q++) { float a = q * 0.7f; var p = V(0, 0.36f + Mathf.Sin(a) * 0.16f, -0.74f - Mathf.Cos(a) * 0.06f + 0.02f * q); s.Rod(pv, p, 0.026f - q * 0.004f, Pal.DWood, 6); pv = p; }
            foreach (float sx in Sides) foreach (float z in new[] { -0.58f, -0.4f }) s.Rod(V(sx * 0.14f, 0.18f, z), V(sx * 0.12f, 0.36f, z), 0.008f, Pal.DWood, 3);
            s.Quad2(V(-0.15f, 0.36f, -0.6f), V(0.15f, 0.36f, -0.6f), V(0.15f, 0.36f, -0.38f), V(-0.15f, 0.36f, -0.38f), team);
            if (type == "trireme")
            {
                s.BoxB(V(0, deck, 0.3f), V(0.26f, 0.08f, 0.3f), Pal.Wood, 1, 1, Pal.LWood);
                foreach (float sx in Sides) for (int i = 0; i < 3; i++) using (k.Rot(V(sx * 0.135f, deck + 0.12f, 0.2f + i * 0.1f), 0, 0, -sx * 90)) s.Frustum(V(0, 0, 0), 0.045f, 0.042f, 0.012f, 9, i % 2 == 0 ? team : Bronze);
                Shoots(k, 2, "arrow", V(0, 0.4f, 0.4f), false);
            }
            GMast(k, team, 0.05f, deck, 1.04f, 0.42f, 1, true, false, 1);
            return;
        }
        bool big = type == "manofwar";
        float len = big ? 1.22f : 1.08f, beam = big ? 1.4f : 1.2f, high = big ? 1.75f : 1.35f;
        float dk = GHull(k, team, len, beam, high, true, false);
        if (big) foreach (float sx in Sides) for (int i = 0; i < 5; i++) s.Box(V(sx * 0.265f * beam * 0.98f, 0.21f * high * 0.6f + 0.02f, -0.36f + i * 0.17f), V(0.02f, 0.04f, 0.05f), Grime);
        // the castles: a high stern with its windows and lanterns, a forecastle, the beakhead
        float aftH = big ? 0.3f : 0.2f;
        s.BoxB(V(0, dk - 0.01f, -0.5f * len), V(0.3f * beam, aftH, 0.32f), Pal.Wood, 1.06f, 1.04f, Pal.LWood);
        s.Box(V(0, dk + aftH - 0.04f, -0.5f * len - 0.162f), V(0.3f * beam, 0.05f, 0.012f), team);
        for (int q = 0; q < 3; q++) s.Box(V((q - 1) * 0.075f * beam, dk + aftH * 0.45f, -0.5f * len - 0.163f), V(0.04f, 0.05f, 0.008f), Hex("#ffe08a"));
        foreach (float sx in Sides) foreach (float z in new[] { -0.42f, -0.62f }) s.BoxB(V(sx * 0.15f * beam, dk + aftH - 0.01f, z * len), V(0.02f, 0.05f, 0.02f), Pal.DWood);
        foreach (float sx in Sides) { s.Rod(V(sx * 0.1f * beam, dk + aftH, -0.68f * len), V(sx * 0.1f * beam, dk + aftH + 0.1f, -0.7f * len), 0.006f, Iron, 3); k.G.Blob(V(sx * 0.1f * beam, dk + aftH + 0.12f, -0.7f * len), V(0.02f, 0.028f, 0.02f), Hex("#ffd27a"), 5, 3, 0, 2); }
        s.BoxB(V(0, dk - 0.01f, 0.48f * len), V(0.24f * beam, big ? 0.15f : 0.1f, 0.24f), Pal.Wood, 1.04f, 1.04f, Pal.LWood);
        s.Rod(V(0, dk + 0.08f, 0.7f * len), V(0, dk + 0.32f, 1.04f * len), 0.022f, 0.012f, Pal.Wood, 5);
        s.Tri2(V(0, dk + 0.3f, 1.0f * len), V(0, dk + (big ? 1.1f : 0.9f), 0.36f * len), V(0, dk + 0.2f, 0.42f * len), Pal.Cream);
        s.Rod(V(0, 0.06f, 0.74f * len), V(0, 0.2f, 0.86f * len), 0.03f, Pal.Gold, 5); s.Blob(V(0, 0.24f, 0.88f * len), V(0.04f, 0.05f, 0.05f), Pal.Gold, 5, 3, 0, 4);
        if (big) { GMast(k, team, 0.34f * len, dk, 1.5f, 0.36f, 2, false, true, beam); GMast(k, team, -0.04f * len, dk, 1.8f, 0.44f, 3, true, true, beam); GMast(k, team, -0.42f * len, dk + aftH, 1.42f, 0.28f, 2, false, false, beam); }
        else { GMast(k, team, 0.3f * len, dk, 1.3f, 0.36f, 2, true, true, beam); GMast(k, team, -0.2f * len, dk, 1.44f, 0.4f, 2, false, true, beam); }
        // the guns run out along the deck
        foreach (float sx in Sides) for (int i = 0; i < (big ? 4 : 3); i++) using (k.Rot(V(sx * 0.2f * beam, dk + 0.04f, -0.2f + i * 0.16f), 0, 0, -sx * 90)) s.Frustum(V(0, 0, 0), 0.02f, 0.016f, 0.09f, 6, Iron, 0, Grime);
        Shoots(k, 7, "ball", V(0, dk + 0.02f, 0.1f * len), false);
    }

    /// The tide serpent: a scaled sea-drake, coils arching out of the sea, a sail of fin down its back, a frilled head and open jaws.
    static void GTideSerpent(Kit k, Color team)
    {
        var s = k.S; int was = MB.Force; MB.Force = GrimTex.Scales;
        try { GTideSerpentBody(k, team); } finally { MB.Force = was; }
    }
    static void GTideSerpentBody(Kit k, Color team)
    {
        var s = k.S; var col = Hex("#2a7a80"); var colD = Hex("#1a4c58"); var belly = Hex("#c8d8b0"); var foam = Hex("#e6f4f6"); var fin = Hex("#5aa0a0");
        for (int c = 0; c < 3; c++)
        {
            float zc = -0.56f + c * 0.3f, r = 0.15f + 0.02f * c, th = 0.062f + 0.015f * c, x = (c % 2 == 0 ? 0.05f : -0.05f);
            Vector3 prev = default;
            for (int q = 0; q <= 8; q++)
            {
                float a = Mathf.Pi * q / 8;
                var p = V(x, -0.04f + Mathf.Sin(a) * (r + 0.05f), zc - Mathf.Cos(a) * r);
                if (q > 0)
                {
                    s.Rod(prev, p, th, th, q % 2 == 0 ? col : colD, 8);
                    var mid = (prev + p) / 2; var outw = (mid - V(x, -0.04f, zc)).Normalized();
                    s.Rod(prev - outw * th * 0.55f, p - outw * th * 0.55f, th * 0.6f, belly, 5);
                    var tip = mid + outw * (th + 0.07f); s.Tri2(prev + outw * th * 0.8f, p + outw * th * 0.8f, tip, q % 2 == 0 ? fin : Pal.Dk(fin, 0.8f));
                }
                prev = p;
            }
            foreach (float e in Sides) { s.Disc(V(x, 0.005f, zc + e * r), th * 1.8f, 8, foam); for (int q = 0; q < 4; q++) s.Blob(V(x + Mathf.Cos(q * 1.6f) * th * 1.6f, 0.01f, zc + e * r + Mathf.Sin(q * 1.6f) * th * 1.6f), V(0.02f, 0.012f, 0.02f), foam, 4, 2, 0, q); }
        }
        // the tail fluke
        s.Tri2(V(0.05f, 0.0f, -0.74f), V(0.05f, 0.18f, -0.9f), V(0.05f, 0.04f, -0.86f), team); s.Tri2(V(0.05f, 0.0f, -0.74f), V(0.05f, -0.02f, -0.94f), V(0.05f, 0.04f, -0.86f), Pal.Dk(team, 0.8f));
        using var neck = k.Part(Rg.Neck, V(0, 0, 0.32f));
        var pts = new[] { V(0, -0.05f, 0.28f), V(0, 0.24f, 0.4f), V(0, 0.48f, 0.5f), V(0, 0.66f, 0.62f), V(0, 0.74f, 0.74f) };
        for (int q = 0; q < 4; q++) { s.Rod(pts[q], pts[q + 1], 0.105f - q * 0.016f, 0.09f - q * 0.016f, col, 8); s.Rod(pts[q] + V(0, 0, 0.06f - q * 0.008f), pts[q + 1] + V(0, 0, 0.05f - q * 0.008f), 0.065f - q * 0.01f, 0.055f - q * 0.01f, belly, 6); }
        for (int q = 0; q < 12; q++) { var p = pts[0].Lerp(pts[3], q / 12f); s.Rod(p + V(0, 0, 0.1f - q * 0.004f), p + V(0, 0.03f, 0.1f - q * 0.004f), 0.03f, 0.03f, Pal.Dk(belly, 0.85f), 4); }
        s.Disc(V(0, 0.005f, 0.32f), 0.18f, 10, foam);
        // the sail of fin down the back of the neck, in the realm's colour between its spines
        for (int q = 0; q < 6; q++)
        {
            var p0 = pts[0].Lerp(pts[3], 0.1f + q * 0.15f); var p1 = pts[0].Lerp(pts[3], 0.25f + q * 0.15f);
            var t0 = p0 + V(0, 0.08f, -0.2f + q * 0.012f); var t1 = p1 + V(0, 0.08f, -0.2f + (q + 1) * 0.012f);
            s.Rod(p0 + V(0, 0, -0.06f), t0, 0.01f, 0, Pal.Ivory, 3);
            s.Quad2(p0 + V(0, 0, -0.06f), p1 + V(0, 0, -0.06f), t1, t0, q % 2 == 0 ? team : Pal.Dk(team, 0.82f));
        }
        // the head: skull, open jaws with teeth, frills and gills, eyes that glow
        var hd = pts[4] + V(0, 0.02f, 0.02f);
        s.Blob(hd, V(0.085f, 0.075f, 0.11f), col, 8, 4, 0.03f, 1);
        s.Rod(hd + V(0, 0.01f, 0.06f), hd + V(0, 0.0f, 0.26f), 0.065f, 0.032f, col, 7);
        s.Rod(hd + V(0, -0.06f, 0.04f), hd + V(0, -0.13f, 0.22f), 0.045f, 0.022f, belly, 6);
        for (int q = 0; q < 5; q++) foreach (float sx in Sides) { s.Rod(hd + V(sx * 0.035f, -0.02f, 0.1f + q * 0.03f), hd + V(sx * 0.035f, -0.05f, 0.1f + q * 0.03f), 0.007f, 0, Pal.Ivory, 3); s.Rod(hd + V(sx * 0.03f, -0.08f - q * 0.012f, 0.09f + q * 0.03f), hd + V(sx * 0.03f, -0.05f - q * 0.012f, 0.09f + q * 0.03f), 0.006f, 0, Pal.Ivory, 3); }
        foreach (float sx in Sides)
        {
            k.G.Blob(hd + V(sx * 0.06f, 0.035f, 0.07f), V(0.02f, 0.016f, 0.015f), Hex("#9ff3ff"), 4, 2, 0, 2);
            s.Rod(hd + V(sx * 0.055f, 0.05f, 0.08f), hd + V(sx * 0.05f, 0.07f, 0.0f), 0.014f, Pal.Dk(col, 0.7f), 4);
            for (int q = 0; q < 3; q++) s.Tri2(hd + V(sx * 0.07f, 0.04f - q * 0.04f, -0.03f), hd + V(sx * (0.22f - q * 0.03f), 0.12f - q * 0.08f, -0.14f), hd + V(sx * 0.08f, -0.0f - q * 0.04f, -0.08f), q == 1 ? team : fin);
            for (int q = 0; q < 3; q++) s.Box(hd + V(sx * 0.08f, -0.05f, -0.03f - q * 0.025f), V(0.006f, 0.05f, 0.008f), Pal.Dk(colD, 0.8f));
        }
        s.Rod(hd + V(0, 0.07f, 0.04f), hd + V(0, 0.2f, -0.12f), 0.02f, 0, Pal.Gold, 4);
        // a harness: a collar of hide in the realm's colour, a pennant on it
        s.Frustum(pts[2] + V(0, -0.03f, 0), 0.095f, 0.09f, 0.05f, 10, team, 0, null, 1, 0);
        s.Rod(pts[2] + V(0.08f, 0, 0), pts[2] + V(0.1f, 0.3f, -0.04f), 0.008f, Pal.DWood, 3); Pennant(k, pts[2] + V(0.1f, 0.3f, -0.04f), team, 0.2f, 0.1f, 1);
    }
}
