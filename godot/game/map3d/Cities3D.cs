// The cities of the 3D map: a settlement that grows with its size (hamlet, town, city, great city), walled when it has walls,
// roofed and flagged in its owner's colour; the capital marked by a great gilded tower; free towns plain; the dark Citadel apart.
using System;
using System.Collections.Generic;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game.Map3D;

public static class Cities
{
    static readonly Dictionary<string, ArrayMesh> cache = new();
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Color Hex(string h) => new Color(h);
    public static int CacheCount => cache.Count;

    /// 0 hamlet (to 3), 1 town (to 7), 2 city (to 12), 3 great city.
    public static int Tier(int size) => size <= 3 ? 0 : size <= 7 ? 1 : size <= 12 ? 2 : 3;
    public static string Key(State s, City c)
    {
        string col = c.owner != NEUTRAL ? RACES[s.players[c.owner].race].color : c.dark ? MapRender.DARK_COLOR : MapRender.NEUTRAL_COLOR;
        return $"{col}|{Tier(c.size)}|{(c.buildings.Contains("walls") ? 1 : 0)}|{(c.capital ? 1 : 0)}|{(c.dark ? 1 : 0)}|{(c.owner == NEUTRAL ? 1 : 0)}|{c.id % 3}";
    }
    public static ArrayMesh Get(State s, City c)
    {
        string key = Key(s, c);
        if (cache.TryGetValue(key, out var have)) return have;
        var k = new Kit();
        if (c.dark) Citadel(k);
        else
        {
            bool free = c.owner == NEUTRAL;
            var team = free ? Hex("#a89c84") : Pal.Team(RACES[s.players[c.owner].race].color);
            Town(k, team, Tier(c.size), c.buildings.Contains("walls"), c.capital, free, c.id % 3);
        }
        var mesh = k.S.Build();
        cache[key] = mesh;
        return mesh;
    }

    static void House(Kit k, Vector3 p, float yaw, float w, float d, float h, Color wall, Color roof)
    {
        using var _ = k.At(p, yaw); var m = k.S;
        m.BoxB(V(0, 0, 0), V(w, h, d), wall);
        m.Gable(V(0, h, 0), w * 1.16f, d * 1.25f, h * 0.85f, roof, wall);
        m.Box(V(0, h * 0.4f, d / 2), V(w * 0.2f, h * 0.8f, 0.012f), Pal.DWood);
        m.Box(V(w * 0.3f, h * 0.6f, d / 2), V(w * 0.14f, h * 0.3f, 0.012f), Hex("#5b7fa8"));
        m.BoxB(V(w * 0.28f, h, -d * 0.2f), V(w * 0.14f, h * 0.95f, w * 0.14f), Pal.StoneD);
    }
    static void Banner(Kit k, Vector3 b, Color team, float poleH, float len, float hh)
    {
        var m = k.S; m.Rod(b - V(0, 0.1f, 0), b + V(0, poleH, 0), 0.012f, Pal.DWood, 4);
        var t = b + V(0, poleH, 0);
        m.Tri2(t, t + V(len, -hh * 0.25f, 0.03f), t + V(0, -hh, 0), team); m.Tri2(t + V(len, -hh * 0.25f, 0.03f), t + V(len * 0.75f, -hh * 0.6f, 0.02f), t + V(0, -hh, 0), team);
        m.Tri2(t + V(len * 0.75f, -hh * 0.6f, 0.02f), t + V(len, -hh, 0.03f), t + V(0, -hh, 0), team);
        m.Blob(t + V(0, 0.02f, 0), V(0.022f, 0.022f, 0.022f), Pal.Gold, 4, 3, 0, 1);
    }
    static void Tower(Kit k, Vector3 p, float r, float h, Color roof, Color stone, bool flag = false, Color? team = null)
    {
        var m = k.S;
        m.Frustum(p, r * 1.08f, r * 0.95f, h, 8, stone, 0, null, 1, 0);
        m.Frustum(p + V(0, h, 0), r * 1.2f, r * 1.2f, r * 0.5f, 8, Pal.Dk(stone, 0.82f));
        m.Frustum(p + V(0, h + r * 0.5f, 0), r * 1.35f, 0, r * 2.3f, 8, roof);
        m.Box(p + V(0, h * 0.62f, r), V(r * 0.3f, r * 0.7f, 0.02f), Pal.Dark);
        if (flag) Banner(k, p + V(0, h + r * 2.6f, 0), team!.Value, 0.3f, 0.22f, 0.14f);
    }
    static void WallSeg(Kit k, Vector3 a, Vector3 b, float h, float th, bool gate, Color team, Color stone)
    {
        var d = b - a; float len = d.Length(); float yaw = Mathf.RadToDeg(Mathf.Atan2(-d.Z, d.X));
        using var _ = k.At((a + b) / 2, yaw); var m = k.S; var dk = Pal.Dk(stone, 0.82f);
        m.BoxB(V(0, 0, 0), V(len, h, th), stone, 1, 0.85f);
        m.BoxB(V(0, h, 0), V(len, 0.03f, th * 1.25f), dk);
        int n = 5; for (int i = 0; i < n; i++) m.BoxB(V(-len / 2 + len * (i + 0.5f) / n, h + 0.03f, -th * 0.45f), V(len / n * 0.5f, 0.055f, th * 0.35f), stone);
        if (gate)
        {
            m.BoxB(V(0, 0, 0), V(0.3f, h * 1.55f, th * 1.9f), stone); m.BoxB(V(0, h * 1.55f, 0), V(0.34f, 0.04f, th * 2.2f), dk);
            for (int i = 0; i < 3; i++) m.BoxB(V(-0.12f + 0.12f * i, h * 1.55f + 0.04f, -th), V(0.06f, 0.05f, 0.05f), stone);
            m.Box(V(0, h * 0.42f, -th * 0.96f), V(0.15f, h * 0.84f, 0.02f), Pal.DWood);
            m.Box(V(0, h * 1.22f, -th * 0.97f), V(0.12f, h * 0.42f, 0.015f), team);
        }
    }

    static void Town(Kit k, Color team, int tier, bool walls, bool capital, bool free, int variant)
    {
        var m = k.S; var g = new Rng(tier * 7 + variant, 11);
        Color stone = Pal.Stone, wallC = Pal.Wall, roofB = Hex("#c8643c"), roofC = Hex("#b5552f"), teamD = Pal.Dk(team, 0.85f);
        // the ground: a dirt yard for a hamlet, paving for a town
        m.Disc(V(0, 0.012f, 0), tier == 0 ? 0.74f : 0.86f, 6, tier == 0 ? Hex("#b9a276") : Hex("#cdbb94"), Mathf.Pi / 6);
        if (walls)
        {
            float rr = 0.84f, wh = 0.2f + 0.03f * tier; var vs = new Vector3[6];
            for (int i = 0; i < 6; i++) { float a = Mathf.Pi / 6 + Mathf.Pi / 3 * i; vs[i] = V(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr); }
            for (int i = 0; i < 6; i++)
            {
                WallSeg(k, vs[i], vs[(i + 1) % 6], wh, 0.09f, false, team, stone);
                Tower(k, vs[i], 0.095f, wh * 1.55f, team, stone);
            }
            // the gate, on the south side
            using (k.At((vs[0] + vs[1]) / 2, 0))
            {
                var d = vs[1] - vs[0]; float yaw = Mathf.RadToDeg(Mathf.Atan2(-d.Z, d.X));
                using (k.At(V(0, 0, 0), yaw + 180))
                {
                    m.BoxB(V(0, 0, 0), V(0.3f, wh * 1.6f, 0.19f), stone); m.BoxB(V(0, wh * 1.6f, 0), V(0.34f, 0.04f, 0.22f), Pal.StoneD);
                    for (int i = 0; i < 3; i++) m.BoxB(V(-0.12f + 0.12f * i, wh * 1.6f + 0.04f, -0.08f), V(0.06f, 0.05f, 0.05f), stone);
                    m.Box(V(0, wh * 0.45f, -0.097f), V(0.16f, wh * 0.9f, 0.02f), Pal.DWood);
                    m.Box(V(0, wh * 1.25f, -0.098f), V(0.12f, wh * 0.4f, 0.015f), team);
                }
            }
        }
        else if (tier >= 1)
        {
            // an open town: a low fence round the back
            for (int i = 0; i < 9; i++)
            {
                float a0 = Mathf.Pi * (1.0f + i / 9f), a1 = Mathf.Pi * (1.0f + (i + 1) / 9f);
                var a = V(Mathf.Cos(a0) * 0.84f, 0, Mathf.Sin(a0) * 0.8f); var b = V(Mathf.Cos(a1) * 0.84f, 0, Mathf.Sin(a1) * 0.8f);
                m.Rod(a, a + V(0, 0.1f, 0), 0.014f, Pal.DWood, 4); m.Rod(a + V(0, 0.07f, 0), b + V(0, 0.07f, 0), 0.009f, Pal.Wood, 3);
            }
        }
        // the seat of the place, at the back
        var kp = V(-0.04f, 0, -0.3f);
        if (tier == 0)
        {
            House(k, kp + V(0, 0, 0.02f), 0, 0.42f, 0.28f, 0.22f, wallC, team);
            Banner(k, kp + V(0.3f, 0, 0.1f), team, 0.62f, 0.26f, 0.17f);
        }
        else
        {
            float kw = 0.34f + 0.05f * tier, kh = 0.4f + 0.12f * tier, kd = 0.3f + 0.04f * tier;
            m.BoxB(kp, V(kw, kh, kd), stone, 0.92f, 0.92f); m.BoxB(kp + V(0, kh, 0), V(kw + 0.02f, 0.05f, kd + 0.02f), Pal.StoneD);
            foreach (float sx in new[] { -1f, 0, 1f }) foreach (float sz in new[] { -1f, 1f }) m.BoxB(kp + V(sx * kw * 0.42f, kh + 0.05f, sz * kd * 0.44f), V(0.07f, 0.06f, 0.06f), stone);
            m.Box(kp + V(0, kh * 0.6f, kd / 2 + 0.002f), V(0.1f, kh * 0.5f, 0.02f), team); m.Box(kp + V(0, 0.1f, kd / 2 + 0.003f), V(0.09f, 0.2f, 0.02f), Pal.DWood);
            Tower(k, kp + V(0, kh, 0), 0.11f + 0.01f * tier, 0.26f + 0.1f * tier, team, stone, !capital, team);
            if (tier >= 2) { Tower(k, kp + V(kw / 2, 0, kd / 2), 0.08f, kh + 0.1f, team, stone); Tower(k, kp + V(-kw / 2, 0, kd / 2), 0.08f, kh + 0.1f, team, stone); }
            if (tier >= 3) { Tower(k, kp + V(kw / 2, 0, -kd / 2), 0.085f, kh + 0.22f, team, stone); Tower(k, kp + V(-kw / 2, 0, -kd / 2), 0.085f, kh + 0.22f, team, stone); }
            if (capital)
            {
                // the capital: a gilded spire over everything, and the realm's great banner
                float ty = kh + 0.26f + 0.1f * tier + 0.2f;
                m.Frustum(kp + V(0, ty, 0), 0.06f, 0.045f, 0.3f, 6, stone, 0, null, 1, 0);
                m.Frustum(kp + V(0, ty + 0.3f, 0), 0.085f, 0, 0.24f, 6, Pal.Gold);
                k.G.Blob(kp + V(0, ty + 0.58f, 0), V(0.035f, 0.035f, 0.035f), Hex("#ffe08a"), 5, 3, 0, 1);
                Banner(k, kp + V(0, ty + 0.14f, 0), team, 0.34f, 0.34f, 0.22f);
            }
        }
        if (capital && tier == 0) { m.Frustum(kp + V(-0.3f, 0, 0.05f), 0.07f, 0.06f, 0.5f, 6, stone, 0, null, 1, 0); m.Frustum(kp + V(-0.3f, 0.5f, 0.05f), 0.095f, 0, 0.2f, 6, Pal.Gold); }
        // houses: more with every step in size, most roofed in the owner's colour
        var spots = new (float x, float z, float yaw)[]
        {
            (-0.5f, 0.1f, 25), (0.44f, -0.26f, -70), (0.08f, 0.44f, -5), (-0.3f, 0.44f, 10), (0.44f, 0.12f, -20),
            (-0.56f, -0.24f, 80), (0.3f, 0.5f, 30), (-0.12f, 0.12f, 0), (0.6f, -0.02f, -85), (-0.62f, 0.3f, 60), (0.16f, 0.16f, 45),
        };
        int count = free ? 3 + tier * 2 : new[] { 3, 5, 8, 11 }[tier];
        for (int i = 0; i < count && i < spots.Length; i++)
        {
            var sp = spots[(i + variant * 2) % spots.Length];
            float sc = (tier == 0 ? 1.05f : 0.92f) * g.R(0.88f, 1.08f);
            Color roof = free ? (i % 2 == 0 ? Hex("#9a8f7a") : Hex("#b8ab90")) : i % 3 == 2 ? (i % 2 == 0 ? roofB : roofC) : (i % 2 == 0 ? team : teamD);
            House(k, V(sp.x, 0, sp.z), sp.yaw + g.R(-8, 8), 0.24f * sc, 0.18f * sc, (0.14f + 0.02f * (i % 3)) * sc, i % 4 == 3 ? Hex("#e6d3ae") : wallC, roof);
        }
        if (tier >= 1) { m.Frustum(V(0.1f, 0, 0.26f), 0.05f, 0.05f, 0.05f, 7, Pal.StoneD); k.G.Disc(V(0.1f, 0.052f, 0.26f), 0.038f, 7, Hex("#7fd4ee")); }
        if (free)
        {
            // a free town: a domed hall instead of a lord's banner
            m.Blob(kp + V(0, tier == 0 ? 0.36f : 0.4f + 0.12f * tier + 0.05f, 0), V(0.14f, 0.12f, 0.14f), Hex("#d9c9a0"), 8, 3, 0, 2, null, true);
        }
    }

    /// The dark power's seat: black rock, crooked spires, a sick light.
    static void Citadel(Kit k)
    {
        var m = k.S;
        Color rock = Hex("#2e2a36"), rockL = Hex("#453d52"), glow = Hex("#c45aff"), red = Hex("#a02a4a");
        m.Disc(V(0, 0.012f, 0), 0.9f, 6, Hex("#231f2b"), Mathf.Pi / 6);
        // a ring of fangs for a wall
        for (int i = 0; i < 18; i++)
        {
            float a = Mathf.Tau * i / 18; if (i == 4 || i == 5) continue;
            var b = V(Mathf.Cos(a) * 0.84f, 0, Mathf.Sin(a) * 0.8f);
            using (k.Rot(b, Mathf.Sin(a) * 12, a * 57, -Mathf.Cos(a) * 12)) m.Frustum(V(0, 0, 0), 0.1f, 0, 0.34f + 0.12f * (i % 3), 4, i % 2 == 0 ? rock : rockL, 0.6f);
        }
        // the keep: stacked blocks narrowing to a crown of spikes
        var kp = V(0, 0, -0.2f);
        m.Frustum(kp, 0.42f, 0.32f, 0.5f, 6, rock, 0.3f, null, 1, 0);
        m.Frustum(kp + V(0, 0.5f, 0), 0.36f, 0.26f, 0.08f, 6, rockL, 0.3f);
        m.Frustum(kp + V(0, 0.58f, 0), 0.24f, 0.17f, 0.6f, 6, rock, 0.8f, null, 1, 0);
        m.Frustum(kp + V(0, 1.18f, 0), 0.24f, 0.2f, 0.07f, 6, rockL, 0.8f);
        for (int i = 0; i < 6; i++) { float a = Mathf.Tau * i / 6 + 0.8f; using (k.Rot(kp + V(Mathf.Cos(a) * 0.19f, 1.22f, Mathf.Sin(a) * 0.19f), Mathf.Sin(a) * 22, 0, -Mathf.Cos(a) * 22)) m.Frustum(V(0, 0, 0), 0.055f, 0, 0.36f, 4, rock); }
        m.Frustum(kp + V(0, 1.22f, 0), 0.1f, 0, 0.7f, 5, rock);
        k.G.Blob(kp + V(0, 1.98f, 0), V(0.06f, 0.09f, 0.06f), glow, 5, 3, 0.1f, 2);
        // slits of light, and a gate like a mouth
        foreach (float a in new[] { 0.3f + Mathf.Pi / 2, 0.3f + Mathf.Pi / 2 + 1.05f, 0.3f + Mathf.Pi / 2 - 1.05f })
            k.G.Box(kp + V(Mathf.Cos(a) * 0.2f, 0.9f, Mathf.Sin(a) * 0.2f), V(0.05f, 0.18f, 0.05f), glow);
        k.G.Box(kp + V(0, 0.16f, 0.36f), V(0.16f, 0.3f, 0.04f), Hex("#7a2ad0"));
        m.Tri(kp + V(-0.12f, 0.34f, 0.37f), kp + V(0.12f, 0.34f, 0.37f), kp + V(0, 0.5f, 0.36f), rockL, kp);
        // side towers
        foreach (var (x, z, h) in new[] { (-0.5f, 0.1f, 0.8f), (0.52f, 0.0f, 0.95f), (0.3f, -0.56f, 0.7f), (-0.36f, -0.56f, 0.6f) })
        {
            m.Frustum(V(x, 0, z), 0.13f, 0.09f, h, 5, rock, x, null, 1, 0);
            m.Frustum(V(x, h, z), 0.13f, 0, 0.36f, 5, rockL, x);
            k.G.Box(V(x, h * 0.7f, z + 0.1f), V(0.035f, 0.1f, 0.03f), glow);
        }
        // banners the colour of old blood, and a fire that gives no warmth
        foreach (float sx in new[] { -1f, 1f })
        {
            var b = V(sx * 0.3f, 0, 0.56f);
            m.Rod(b, b + V(0, 0.7f, 0), 0.016f, rock, 4);
            m.Quad2(b + V(0, 0.68f, 0), b + V(sx * 0.2f, 0.68f, 0.02f), b + V(sx * 0.2f, 0.4f, 0.02f), b + V(0, 0.34f, 0), red);
        }
        m.Frustum(V(0, 0, 0.5f), 0.09f, 0.11f, 0.1f, 6, rockL, 0, null, 1, 0);
        k.G.Frustum(V(0, 0.1f, 0.5f), 0.075f, 0, 0.26f, 5, Hex("#8a3aff")); k.G.Frustum(V(0.02f, 0.1f, 0.5f), 0.04f, 0, 0.16f, 4, Hex("#e0a8ff"));
    }
}
