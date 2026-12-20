// Potential Graphic Change (a sample): new, more detailed town models for the Ardeni (humans) and the Drakkull, built for the
// "Grim (textured)" mood. Each part says what it is made of (MB.Force), so the texture set lands where it belongs.
using System;
using Godot;
using static Meridian.Game.Map3D.GrimTex;

namespace Meridian.Game.Map3D;

public static partial class Cities
{
    /// The peoples with their own models in the textured mood.
    static bool Grim(string race) => Mood.Cur.Textured && race is "humans" or "drakkull";

    /// What is built inside the scope is of this material, whatever its colour.
    struct Made : IDisposable { int was; public Made(int mat) { was = MB.Force; MB.Force = mat; } public void Dispose() => MB.Force = was; }
    static Made Of(int mat) => new Made(mat);

    static readonly Color Ember = new("#ff7a24"), EmberDim = new("#c8461a"), Basalt_ = new("#3a363c"), BasaltD = new("#2a272c"), Horn = new("#e8dcc0");

    // ---------- the Ardeni ----------

    /// A half-timbered house on a stone footing: the upper floor jettied out over the lower, a steep tiled roof, a stone chimney.
    static void ArdeniHome(Kit k, Color team, Color teamD, int i, Rng g)
    {
        var m = k.S; int kind = i % 3; bool teamRoof = i % 2 == 0;
        float w = kind == 1 ? 0.3f : 0.22f, d = kind == 1 ? 0.16f : 0.17f, h1 = 0.085f, h2 = kind == 2 ? 0.16f : 0.08f;
        Color roof = teamRoof ? (i % 4 == 0 ? team : teamD) : Pal.RoofT;
        using (Of(Stonewall)) m.BoxB(V(0, 0, 0), V(w * 1.04f, 0.028f, d * 1.06f), Pal.StoneD);
        float y = 0.028f;
        using (Of(Plaster)) m.BoxB(V(0, y, 0), V(w, h1, d), Pal.Wall);
        y += h1;
        // the jetty: the joists' ends under the overhang, and the upper floor out past the lower
        using (Of(Timber))
        {
            m.BoxB(V(0, y, 0), V(w * 1.12f, 0.014f, d * 1.14f), Pal.DWood);
            for (int q = 0; q < 5; q++) m.Box(V(-w * 0.44f + q * w * 0.22f, y - 0.006f, d * 0.55f), V(0.012f, 0.012f, 0.03f), Pal.DWood);
        }
        y += 0.014f;
        using (Of(Plaster)) m.BoxB(V(0, y, 0), V(w * 1.1f, h2, d * 1.12f), Pal.Wall);
        using (Of(Timber))
        {
            // corner posts and a rail between the floors
            foreach (float sx in Sides) foreach (float sz in Sides) { m.Box(V(sx * w * 0.5f, 0.028f + h1 / 2, sz * d * 0.5f), V(0.016f, h1, 0.016f), Pal.DWood); m.Box(V(sx * w * 0.55f, y + h2 / 2, sz * d * 0.56f), V(0.016f, h2, 0.016f), Pal.DWood); }
        }
        y += h2;
        // the roof: steep, its eaves well out over the walls, a ridge cap
        float rh = (kind == 2 ? 0.17f : 0.14f);
        using (Of(teamRoof ? TerracottaTeam : Terracotta)) m.Gable(V(0, y, 0), w * 1.32f, d * 1.5f, rh, roof, roof);
        using (Of(Plaster)) { m.Tri(V(-w * 0.55f, y, -d * 0.56f), V(-w * 0.55f, y, d * 0.56f), V(-w * 0.55f, y + rh * 0.92f, 0), Pal.Wall, V(0, y, 0)); m.Tri(V(w * 0.55f, y, -d * 0.56f), V(w * 0.55f, y, d * 0.56f), V(w * 0.55f, y + rh * 0.92f, 0), Pal.Wall, V(0, y, 0)); }
        using (Of(Timber)) m.Box(V(0, y + rh, 0), V(w * 1.34f, 0.014f, 0.022f), Pal.DWood);
        if (kind == 1)
        {
            // a dormer on the long cottage
            using (Of(Plaster)) m.BoxB(V(-w * 0.1f, y + rh * 0.2f, d * 0.4f), V(0.06f, 0.06f, 0.06f), Pal.Wall);
            using (Of(Terracotta)) m.Gable(V(-w * 0.1f, y + rh * 0.2f + 0.06f, d * 0.4f), 0.08f, 0.08f, 0.04f, Pal.RoofT, Pal.RoofT);
        }
        // the chimney, its cap, sometimes a thread of smoke
        using (Of(Stonewall)) { m.BoxB(V(w * 0.36f, y - 0.02f, -d * 0.18f), V(0.045f, rh + 0.08f, 0.045f), Pal.StoneD); m.BoxB(V(w * 0.36f, y + rh + 0.06f, -d * 0.18f), V(0.058f, 0.014f, 0.058f), Pal.StoneD); }
        if (i % 3 == 0) Smoke(k, V(w * 0.36f, y + rh + 0.08f, -d * 0.18f), 0.8f, new Color("#8a8884"));
        // the door, windows with shutters
        using (Of(Timber)) { m.Box(V(-w * 0.18f, 0.028f + 0.045f, d / 2 + 0.002f), V(0.042f, 0.09f, 0.01f), Pal.DWood); }
        foreach (float sx in new[] { 0.2f, -0.3f })
        {
            if (kind != 1 && sx < 0) continue;
            Pane(k, V(sx * w * 1.6f * 0.5f, y - h2 * 0.5f, d * 0.56f + 0.004f), V(0.03f, 0.04f, 0.008f));
            using (Of(Timber)) foreach (float side in Sides) m.Box(V(sx * w * 0.8f + side * 0.026f, y - h2 * 0.5f, d * 0.56f + 0.006f), V(0.014f, 0.044f, 0.006f), Pal.DWood);
        }
        Pane(k, V(w * 0.22f, 0.028f + h1 * 0.55f, d / 2 + 0.003f), V(0.03f, 0.035f, 0.008f));
    }

    /// A round tower with a stone collar and a tall tiled cone, arrow slits and a finial.
    static void ArdeniTurret(Kit k, Vector3 p, float r, float h, Color roof, int roofMat, bool flag, Color team)
    {
        var m = k.S;
        using (Of(Stonewall))
        {
            m.Frustum(p, r * 1.12f, r, h, 10, Pal.Stone, 0, null, 1, 0);
            m.Frustum(p + V(0, h, 0), r * 1.22f, r * 1.22f, r * 0.35f, 10, Pal.StoneD);
            for (int q = 0; q < 10; q++) { float a = q * Mathf.Tau / 10; if (q % 2 == 0) m.BoxB(p + V(Mathf.Cos(a) * r * 1.16f, h + r * 0.35f, Mathf.Sin(a) * r * 1.16f), V(r * 0.36f, r * 0.3f, r * 0.36f), Pal.Stone); }
        }
        using (Of(roofMat)) m.Frustum(p + V(0, h + r * 0.4f, 0), r * 1.1f, 0, r * 2.8f, 10, roof);
        using (Of(Iron)) m.Rod(p + V(0, h + r * 3.1f, 0), p + V(0, h + r * 3.6f, 0), 0.008f, Pal.DSteel, 3);
        for (int q = 0; q < 2; q++) m.Box(p + V(0, h * (0.35f + 0.35f * q), r * 1.04f), V(r * 0.16f, r * 0.55f, 0.01f), Pal.Dark);
        if (flag) Banner(k, p + V(0, h + r * 3.0f, 0), team, 0.22f, 0.2f, 0.12f, Pal.DSteel);
    }

    /// The Ardeni keep: a square stone donjon with a battered foot and a corbelled parapet, round towers at its corners, a gatehouse
    /// before it, and from the size of a city a chapel with its spire.
    static void ArdeniKeep(Kit k, Color team, int tier, bool capital, ref Vector3 kp, out float top)
    {
        var m = k.S; float T = tier;
        float kw = 0.34f + 0.05f * T, kd = 0.3f + 0.04f * T, kh = 0.5f + 0.14f * T;
        using (Of(Stonewall))
        {
            m.Frustum(kp, kw * 0.78f, kw * 0.7f, 0.08f, 4, Pal.StoneD, Mathf.Pi / 4, null, 1, 0);   // the battered foot
            m.BoxB(kp + V(0, 0.06f, 0), V(kw, kh - 0.06f, kd), Pal.Stone, 0.96f, 0.96f);
            // string courses, the corbelled parapet and its merlons
            for (int q = 1; q <= 2; q++) m.BoxB(kp + V(0, kh * q / 3f, 0), V(kw * 1.02f, 0.015f, kd * 1.02f), Pal.StoneD);
            m.BoxB(kp + V(0, kh, 0), V(kw * 1.12f, 0.05f, kd * 1.12f), Pal.StoneD);
            for (int q = 0; q < 5; q++) foreach (float sz in Sides) m.BoxB(kp + V(-kw * 0.48f + q * kw * 0.24f, kh + 0.05f, sz * kd * 0.53f), V(kw * 0.12f, 0.06f, 0.03f), Pal.Stone);
            for (int q = 0; q < 4; q++) foreach (float sx in Sides) m.BoxB(kp + V(sx * kw * 0.53f, kh + 0.05f, -kd * 0.36f + q * kd * 0.24f), V(0.03f, 0.06f, kd * 0.12f), Pal.Stone);
        }
        // a pitched roof inside the parapet
        using (Of(Slate)) m.Gable(kp + V(0, kh + 0.04f, 0), kw * 0.86f, kd * 0.86f, 0.16f + 0.03f * T, Pal.StoneD, Pal.StoneD);
        // windows: slits below, a lit pair above, the arms of the house over the door
        for (int q = 0; q < 3; q++) m.Box(kp + V(-kw * 0.3f + q * kw * 0.3f, kh * 0.4f, kd / 2 + 0.004f), V(0.016f, 0.07f, 0.01f), Pal.Dark);
        foreach (float sx in Sides) Pane(k, kp + V(sx * kw * 0.2f, kh * 0.78f, kd / 2 + 0.004f), V(0.04f, 0.07f, 0.01f));
        using (Of(Dyed)) m.Box(kp + V(0, kh * 0.58f, kd / 2 + 0.005f), V(0.09f, 0.13f, 0.012f), team);
        // corner towers
        float tr = 0.07f + 0.008f * T, th = kh + 0.12f;
        foreach (float sx in Sides) ArdeniTurret(k, kp + V(sx * kw * 0.52f, 0, kd * 0.52f), tr, th, team, TerracottaTeam, sx > 0 && !capital, team);
        if (tier >= 2) foreach (float sx in Sides) ArdeniTurret(k, kp + V(sx * kw * 0.52f, 0, -kd * 0.52f), tr * 1.1f, th + 0.14f, Pal.RoofT, Terracotta, false, team);
        // the gatehouse: two half-round towers either side of an arch with its portcullis
        var gt = kp + V(0, 0, kd * 0.5f + 0.12f); float gh = 0.2f + 0.03f * T;
        using (Of(Stonewall))
        {
            m.BoxB(gt, V(0.16f, gh, 0.1f), Pal.Stone);
            m.BoxB(gt + V(0, gh, 0), V(0.18f, 0.025f, 0.12f), Pal.StoneD);
            for (int q = 0; q < 3; q++) m.BoxB(gt + V(-0.06f + q * 0.06f, gh + 0.025f, 0.045f), V(0.03f, 0.035f, 0.025f), Pal.Stone);
            foreach (float sx in Sides) { m.Frustum(gt + V(sx * 0.1f, 0, 0.02f), 0.05f, 0.045f, gh + 0.05f, 8, Pal.Stone, 0, null, 1, 0); m.Frustum(gt + V(sx * 0.1f, gh + 0.05f, 0.02f), 0.056f, 0.056f, 0.02f, 8, Pal.StoneD); }
        }
        m.Box(gt + V(0, gh * 0.36f, 0.052f), V(0.07f, gh * 0.72f, 0.01f), Pal.Dark);
        using (Of(Iron)) for (int q = 0; q < 4; q++) m.Box(gt + V(-0.024f + q * 0.016f, gh * 0.4f, 0.056f), V(0.005f, gh * 0.6f, 0.004f), Pal.DSteel);
        Torch(k, gt + V(-0.17f, 0, 0.08f), 0.7f); Torch(k, gt + V(0.17f, 0, 0.08f), 0.7f);
        if (tier >= 2)
        {
            // the chapel: a nave under a steep roof, and its spire
            var cp = kp + V(0.52f, 0, 0.1f);
            using (k.At(cp, -90))
            {
                using (Of(Stonewall)) m.BoxB(V(0, 0, 0), V(0.3f, 0.16f, 0.14f), Pal.Stone);
                using (Of(Slate)) m.Gable(V(0, 0.16f, 0), 0.32f, 0.18f, 0.12f, Pal.StoneD, Pal.Stone);
                using (Of(Stonewall)) m.BoxB(V(0.17f, 0, 0), V(0.09f, 0.34f, 0.09f), Pal.Stone);
                using (Of(Slate)) m.Frustum(V(0.17f, 0.34f, 0), 0.07f, 0, 0.3f, 4, Pal.StoneD, Mathf.Pi / 4);
                k.G.Box(V(0, 0.09f, 0.071f), V(0.03f, 0.06f, 0.006f), Hex("#ffc76a"));
            }
        }
        if (tier >= 3) ArdeniTurret(k, kp + V(-0.5f, 0, 0.14f), 0.085f, kh + 0.3f, team, TerracottaTeam, true, team);
        if (!capital) Banner(k, kp + V(0, kh + 0.2f, 0), team, 0.3f, 0.26f, 0.16f, Pal.DSteel);
        top = kh + 0.25f + 0.03f * T;
    }

    /// The Ardeni walls: a curtain of coursed stone with a walk and merlons, round towers at the corners.
    static void ArdeniWallRun(Kit k, Color team, float len, float wh, bool gate)
    {
        var m = k.S; float th = 0.09f;
        using (Of(Stonewall))
        {
            m.BoxB(V(0, 0, 0), V(len, wh, th), Pal.Stone, 1, 0.9f);
            m.BoxB(V(0, wh, 0), V(len, 0.025f, th * 1.3f), Pal.StoneD);
            int n = 7; for (int q = 0; q < n; q++) m.BoxB(V(-len / 2 + len * (q + 0.5f) / n, wh + 0.025f, th * 0.5f), V(len / n * 0.55f, 0.05f, 0.025f), Pal.Stone);
            if (gate) { m.BoxB(V(0, 0, 0), V(0.26f, wh * 1.7f, th * 2.2f), Pal.Stone); m.BoxB(V(0, wh * 1.7f, 0), V(0.3f, 0.03f, th * 2.4f), Pal.StoneD); for (int q = 0; q < 3; q++) m.BoxB(V(-0.1f + 0.1f * q, wh * 1.7f + 0.03f, th * 1.1f), V(0.05f, 0.045f, 0.04f), Pal.Stone); }
        }
        if (gate) { m.Box(V(0, wh * 0.5f, th * 1.12f), V(0.12f, wh, 0.01f), Pal.Dark); using (Of(Dyed)) m.Box(V(0, wh * 1.35f, th * 1.13f), V(0.08f, wh * 0.45f, 0.01f), team); }
    }

    // ---------- the Drakkull ----------

    /// A Drakkull home: a squat round house of basalt under a tall scaled cone, horns of bone swept back from it, an ember window.
    static void DrakkullHome(Kit k, Color team, int i, Rng g)
    {
        var m = k.S; int kind = i % 3; float r = kind == 1 ? 0.1f : 0.085f, h = 0.1f + 0.02f * (i % 2);
        using (Of(Basalt))
        {
            m.Frustum(V(0, 0, 0), r * 1.2f, r * 1.05f, 0.03f, 7, BasaltD, 0.2f, null, 1, 0);
            m.Frustum(V(0, 0.03f, 0), r * 1.05f, r * 0.92f, h, 7, Basalt_, 0.2f, null, 1, 0);
            m.Frustum(V(0, 0.03f + h, 0), r * 1.15f, r * 1.15f, 0.02f, 7, BasaltD, 0.2f);
        }
        float y = 0.05f + h; bool teamRoof = i % 3 == 2;
        // the cone, in two steps so it sweeps up to a point
        using (Of(teamRoof ? ScaleTeam : Scaletile))
        {
            var rc = teamRoof ? team : new Color("#b8402a");
            m.Frustum(V(0, y, 0), r * 1.45f, r * 0.7f, 0.08f, 7, rc, 0.2f, null, 1, 0);
            m.Frustum(V(0, y + 0.08f, 0), r * 0.7f, 0, kind == 2 ? 0.2f : 0.14f, 7, rc, 0.2f);
        }
        using (Of(Bone))
        {
            foreach (float sx in Sides)
            {
                var b0 = V(sx * r * 0.5f, y + 0.07f, 0); var b1 = b0 + V(sx * 0.05f, 0.07f, -0.03f); var b2 = b1 + V(sx * 0.01f, 0.06f, -0.06f);
                m.Rod(b0, b1, 0.012f, 0.008f, Horn, 4); m.Rod(b1, b2, 0.008f, 0, Horn, 4);
            }
            if (kind == 1) m.Blob(V(0, y + 0.03f, r * 1.05f), V(0.022f, 0.026f, 0.02f), Horn, 5, 3, 0, i);   // a skull over the door
        }
        m.Box(V(0, 0.03f + h * 0.4f, r * 0.98f), V(0.04f, h * 0.8f, 0.01f), Pal.Dark);
        k.G.Box(V(r * 0.72f, 0.03f + h * 0.6f, r * 0.68f), V(0.022f, 0.03f, 0.01f), Ember);
        if (kind == 0) { using (Of(Iron)) m.Frustum(V(r * 1.4f, 0, r * 0.6f), 0.012f, 0.028f, 0.05f, 5, Pal.Dark, 0, null, 1, 0); k.G.Frustum(V(r * 1.4f, 0.05f, r * 0.6f), 0.022f, 0, 0.05f, 5, Ember); }
    }

    /// A Drakkull spire: basalt in tapering tiers with a ledge at each, a ring of spikes, ember slits, a scaled spire on top.
    static void DrakkullSpire(Kit k, Vector3 p, float r, float h, Color team, bool flag, bool teamRoof)
    {
        var m = k.S; int tiers = 3; float y = 0;
        using (Of(Basalt))
        {
            for (int q = 0; q < tiers; q++)
            {
                float r0 = r * (1.25f - 0.18f * q), r1 = r * (1.1f - 0.18f * q), hh = h * (q == 0 ? 0.42f : 0.29f);
                m.Frustum(p + V(0, y, 0), r0, r1, hh, 8, q % 2 == 0 ? Basalt_ : BasaltD, 0.1f * q, null, 1, 0);
                y += hh;
                m.Frustum(p + V(0, y, 0), r1 * 1.2f, r1 * 1.1f, 0.025f, 8, BasaltD, 0.1f * q);
                y += 0.025f;
            }
        }
        using (Of(Bone))
            for (int q = 0; q < 8; q++)
            {
                float a = q * Mathf.Tau / 8 + 0.2f, rr = r * 0.8f;
                var b = p + V(Mathf.Cos(a) * rr, y - 0.02f, Mathf.Sin(a) * rr);
                m.Rod(b, b + V(Mathf.Cos(a) * r * 0.5f, r * 0.9f, Mathf.Sin(a) * r * 0.5f), r * 0.14f, 0, Horn, 4);
            }
        for (int q = 0; q < 3; q++) k.G.Box(p + V(0, h * (0.25f + 0.24f * q), r * (1.18f - 0.18f * q)), V(r * 0.18f, h * 0.08f, 0.01f), q == 2 ? EmberDim : Ember);
        using (Of(teamRoof ? ScaleTeam : Scaletile))
        {
            var rc = teamRoof ? team : new Color("#b8402a");
            m.Frustum(p + V(0, y, 0), r * 0.85f, r * 0.45f, r * 0.9f, 8, rc, 0.2f, null, 1, 0);
            m.Frustum(p + V(0, y + r * 0.9f, 0), r * 0.45f, 0, r * 2.2f, 8, rc, 0.2f);
        }
        if (flag) Banner(k, p + V(0, y + r * 3.1f, 0), team, 0.24f, 0.24f, 0.14f, BasaltD);
    }

    /// The Drakkull keep: a black basalt fortress on a crag, a great spire and its lesser ones, the drake's roost on a buttress
    /// with a drake at rest there, a lava channel glowing round its foot.
    static void DrakkullKeep(Kit k, Color team, int tier, bool capital, ref Vector3 kp, out float top)
    {
        var m = k.S; float T = tier, h = 0.8f + 0.18f * T;
        // the crag it is cut from
        using (Of(Basalt))
        {
            m.Frustum(kp, 0.42f, 0.32f, 0.12f, 7, BasaltD, 0.4f, null, 1, 0);
            foreach (var (x, z, s2) in new[] { (-0.36f, 0.12f, 0.3f), (0.38f, -0.06f, 0.36f), (0.08f, -0.38f, 0.28f), (-0.24f, -0.3f, 0.22f) }) m.Frustum(kp + V(x, 0, z), 0.12f, 0.02f, s2, 5, Basalt_, x);
        }
        // the lava at its foot, glowing out of the cracks
        for (int q = 0; q < 9; q++) { float a = 0.3f + q * Mathf.Tau / 9; k.G.Box(kp + V(Mathf.Cos(a) * 0.4f, 0.01f, Mathf.Sin(a) * 0.37f), V(0.07f, 0.008f, 0.018f), q % 2 == 0 ? Ember : EmberDim); }
        var c = kp + V(0, 0.12f, 0);
        DrakkullSpire(k, c, 0.14f + 0.01f * T, h, team, !capital, false);
        DrakkullSpire(k, c + V(-0.28f, -0.05f, 0.14f), 0.08f, h * 0.55f, team, false, true);
        if (tier >= 2) DrakkullSpire(k, c + V(0.3f, -0.05f, 0.16f), 0.085f, h * 0.62f, team, false, true);
        if (tier >= 3) DrakkullSpire(k, c + V(-0.12f, -0.05f, -0.3f), 0.09f, h * 0.7f, team, false, false);
        // the roost: a buttress out to one side, a ring of bone, and from a city up the drake on it
        var rp = c + V(0.3f, h * 0.38f, -0.18f);
        using (Of(Basalt)) { m.Frustum(c + V(0.3f, -0.12f, -0.18f), 0.1f, 0.13f, h * 0.38f + 0.12f, 6, Basalt_, 0.3f, null, 1, 0); m.Frustum(rp, 0.15f, 0.15f, 0.025f, 7, BasaltD); }
        using (Of(Bone)) for (int q = 0; q < 7; q++) { float a = q * Mathf.Tau / 7; m.Rod(rp + V(Mathf.Cos(a) * 0.13f, 0.02f, Mathf.Sin(a) * 0.13f), rp + V(Mathf.Cos(a) * 0.17f, 0.11f, Mathf.Sin(a) * 0.17f), 0.014f, 0, Horn, 4); }
        if (tier >= 2)
        {
            var dc = new Color("#6e2a24");
            using (Of(Scales))
            {
                m.Blob(rp + V(0, 0.08f, 0), V(0.07f, 0.06f, 0.11f), dc, 6, 3, 0.05f, 2);
                m.Rod(rp + V(0, 0.1f, 0.08f), rp + V(0, 0.22f, 0.16f), 0.035f, 0.028f, dc, 5); m.Rod(rp + V(0, 0.22f, 0.16f), rp + V(0, 0.2f, 0.26f), 0.032f, 0.014f, dc, 4);
                m.Rod(rp + V(0, 0.08f, -0.09f), rp + V(0.08f, 0.02f, -0.24f), 0.028f, 0.008f, dc, 4);
            }
            using (Of(Dyed)) foreach (float sx in Sides) m.Tri2(rp + V(sx * 0.05f, 0.12f, 0.05f), rp + V(sx * 0.24f, 0.27f, -0.08f), rp + V(sx * 0.11f, 0.05f, -0.18f), team);
            using (Of(Bone)) foreach (float sx in Sides) m.Rod(rp + V(sx * 0.024f, 0.24f, 0.15f), rp + V(sx * 0.05f, 0.31f, 0.08f), 0.01f, 0, Horn, 3);
            k.G.Blob(rp + V(0, 0.2f, 0.27f), V(0.012f, 0.01f, 0.012f), Ember, 4, 2, 0, 1);
        }
        // the gate: a pointed arch between two horned piers, braziers either side
        var gt = kp + V(0, 0, 0.36f);
        using (Of(Basalt))
            foreach (float sx in Sides) { m.Frustum(gt + V(sx * 0.1f, 0, 0), 0.045f, 0.03f, 0.26f, 5, Basalt_, sx, null, 1, 0); }
        using (Of(Bone)) foreach (float sx in Sides) m.Rod(gt + V(sx * 0.1f, 0.24f, 0), gt + V(sx * 0.03f, 0.36f, 0.02f), 0.02f, 0, Horn, 4);
        m.Tri(gt + V(-0.07f, 0, 0.02f), gt + V(0.07f, 0, 0.02f), gt + V(0, 0.22f, 0.02f), Pal.Dark, gt + V(0, 0.1f, -1));
        k.G.Tri(gt + V(-0.04f, 0, 0.025f), gt + V(0.04f, 0, 0.025f), gt + V(0, 0.1f, 0.025f), EmberDim, gt + V(0, 0.05f, -1));
        foreach (float sx in Sides) { using (Of(Iron)) m.Frustum(gt + V(sx * 0.2f, 0, 0.04f), 0.016f, 0.04f, 0.09f, 5, Pal.Dark, 0, null, 1, 0); k.G.Frustum(gt + V(sx * 0.2f, 0.09f, 0.04f), 0.034f, 0, 0.09f, 5, Ember); }
        Smoke(k, c + V(-0.28f, h * 0.55f + 0.1f, 0.14f), 1.0f, new Color("#5a5450"));
        kp = c; top = h + 0.14f * 3.1f + 0.1f;
    }

    /// The Drakkull walls: rough basalt with a fringe of bone spikes, squat horned towers at the corners.
    static void DrakkullWallRun(Kit k, Color team, float len, float wh, bool gate)
    {
        var m = k.S; float th = 0.1f;
        using (Of(Basalt)) { m.BoxB(V(0, 0, 0), V(len, wh, th), Basalt_, 1, 0.8f); m.BoxB(V(0, wh, 0), V(len, 0.02f, th * 0.9f), BasaltD); }
        using (Of(Bone)) for (int q = 0; q < 9; q++) m.Frustum(V(-len / 2 + len * (q + 0.5f) / 9, wh + 0.02f, 0), 0.022f, 0, 0.09f + 0.03f * (q % 2), 4, Horn);
        if (gate)
        {
            using (Of(Basalt)) foreach (float sx in Sides) m.Frustum(V(sx * 0.13f, 0, 0), 0.06f, 0.04f, wh * 1.8f, 5, Basalt_, sx, null, 1, 0);
            m.Tri(V(-0.08f, 0, th * 0.52f), V(0.08f, 0, th * 0.52f), V(0, wh * 1.2f, th * 0.52f), Pal.Dark, V(0, 0.1f, -1));
            using (Of(Dyed)) m.Box(V(0, wh * 1.35f, th * 0.55f), V(0.08f, wh * 0.4f, 0.01f), team);
        }
    }
    static void DrakkullWallCorner(Kit k, Vector3 a, float wh, Color team, int i)
    {
        var m = k.S;
        using (Of(Basalt)) { m.Frustum(a, 0.11f, 0.07f, wh * 1.6f, 6, Basalt_, i, null, 1, 0); m.Frustum(a + V(0, wh * 1.6f, 0), 0.09f, 0.09f, 0.025f, 6, BasaltD, i); }
        using (Of(Bone)) m.Rod(a + V(0, wh * 1.5f, 0), a + V(a.X * 0.14f, wh * 2.7f, a.Z * 0.14f), 0.035f, 0, Horn, 4);
        k.G.Box(a + V(0, wh * 0.9f, 0.1f), V(0.02f, 0.04f, 0.01f), Ember);
    }
}
