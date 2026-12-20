// Potential Graphic Change (a sample): new town models for the other ten peoples in the "Grim (textured)" mood: homes, the keep
// at each size, walls and their corner towers. Like GrimModels.cs, each part says what it is made of (MB.Force).
using System;
using Godot;
using static Meridian.Game.Map3D.GrimTex;

namespace Meridian.Game.Map3D;

public static partial class Cities
{
    /// The people whose town is being built (before Arch lends a later race an older people's shapes).
    static string grimRace = "";

    static bool GrimHome(Kit k, string race, Color team, Color teamD, int i, Rng g)
    {
        if (!Grim(race)) return false;
        switch (grimRace)
        {
            case "humans": ArdeniHome(k, team, teamD, i, g); break;
            case "drakkull": DrakkullHome(k, team, i, g); break;
            case "orcs": OrcHome(k, team, i); break;
            case "dwarves": DwarfHome(k, team, i); break;
            case "elves": ElfHome(k, team, i); break;
            case "darkelves": DarkHome(k, team, i); break;
            case "lizardfolk": LizHome(k, team, i); break;
            case "halflings": HalfHome(k, team, i); break;
            case "seaelves": SeaHome(k, team, i); break;
            case "ashari": AshHome(k, team, i); break;
            case "rimeborn": RimeHome(k, team, i); break;
            case "barrowed": BarHome(k, team, i); break;
            default: return false;
        }
        return true;
    }
    static bool GrimKeep(Kit k, string race, Color team, int tier, bool capital, ref Vector3 kp, out float top)
    {
        top = 0;
        if (!Grim(race)) return false;
        switch (grimRace)
        {
            case "humans": ArdeniKeep(k, team, tier, capital, ref kp, out top); break;
            case "drakkull": DrakkullKeep(k, team, tier, capital, ref kp, out top); break;
            case "orcs": OrcKeep(k, team, tier, capital, kp, out top); break;
            case "dwarves": DwarfKeep(k, team, tier, capital, kp, out top); break;
            case "elves": ElfKeep(k, team, tier, capital, kp, out top); break;
            case "darkelves": DarkKeep(k, team, tier, capital, kp, out top); break;
            case "lizardfolk": LizKeep(k, team, tier, capital, kp, out top); break;
            case "halflings": HalfKeep(k, team, tier, capital, kp, out top); break;
            case "seaelves": SeaKeep(k, team, tier, capital, kp, out top); break;
            case "ashari": AshKeep(k, team, tier, capital, kp, out top); break;
            case "rimeborn": RimeKeep(k, team, tier, capital, kp, out top); break;
            case "barrowed": BarKeep(k, team, tier, capital, kp, out top); break;
            default: return false;
        }
        return true;
    }
    static bool GrimWallRun(Kit k, string race, Color team, float len, float wh, bool gate)
    {
        if (!Grim(race)) return false;
        switch (grimRace)
        {
            case "humans": ArdeniWallRun(k, team, len, wh, gate); break;
            case "drakkull": DrakkullWallRun(k, team, len, wh, gate); break;
            case "orcs": OrcWall(k, team, len, wh, gate); break;
            case "dwarves": DwarfWall(k, team, len, wh, gate); break;
            case "elves": ElfWall(k, team, len, wh, gate); break;
            case "darkelves": DarkWall(k, team, len, wh, gate); break;
            case "lizardfolk": LizWall(k, team, len, wh, gate); break;
            case "halflings": HalfWall(k, team, len, wh, gate); break;
            case "seaelves": SeaWall(k, team, len, wh, gate); break;
            case "ashari": AshWall(k, team, len, wh, gate); break;
            case "rimeborn": RimeWall(k, team, len, wh, gate); break;
            case "barrowed": BarWall(k, team, len, wh, gate); break;
            default: return false;
        }
        return true;
    }
    static bool GrimCorner(Kit k, string race, Vector3 a, float wh, Color team, int i)
    {
        if (!Grim(race)) return false;
        switch (grimRace)
        {
            case "humans": ArdeniTurret(k, a, 0.08f, wh * 1.6f, team, TerracottaTeam, false, team); break;
            case "drakkull": DrakkullWallCorner(k, a, wh, team, i); break;
            case "orcs": OrcTower(k, a, wh * 2.2f, team, i % 2 == 0); break;
            case "dwarves": DwarfTower(k, a, 0.08f, wh * 1.7f, team, true); break;
            case "elves": ElfSpire(k, a, 0.045f, wh * 2.4f, team, i % 2 == 0); break;
            case "darkelves": DarkNeedle(k, a, 0.05f, wh * 2.8f, team, i % 2 == 0); break;
            case "lizardfolk": LizStep(k, a, 0.18f, 3, wh * 0.6f, team, false); break;
            case "halflings": HalfStump(k, a, 0.08f, wh * 1.3f, team, i); break;
            case "seaelves": SeaTower(k, a, 0.075f, wh * 1.8f, team, i % 2 == 0, false); break;
            case "ashari": AshTower(k, a, 0.08f, wh * 1.7f, team, false); break;
            case "rimeborn": RimeStone(k, a, wh * 2.4f, i, true); break;
            case "barrowed": BarObelisk(k, a, wh * 2.2f, i); break;
            default: return false;
        }
        return true;
    }

    // ---------- shared shapes ----------
    static void Pyr(MB m, Vector3 p, float w, float h, Color col) => m.Frustum(p, w * 0.7071f, 0, h, 4, col, Mathf.Pi / 4);
    static void Cone(MB m, Vector3 p, float r, float h, Color col, int n = 8) => m.Frustum(p, r, 0, h, n, col);
    static void Dome(MB m, Vector3 p, float r, Color col, float squash = 1) => m.Blob(p, V(r, r * squash, r), col, 9, 4, 0, 1, null, true);
    static void Glow(Kit k, Vector3 p, Vector3 s, Color col) => k.G.Box(p, s, col);
    static Vector3 Out(Vector3 a) => V(a.X, 0, a.Z).Normalized();

    // ---------- the Gorrakh (orcs): hide yurts and daub longhuts, a war-lodge behind a log palisade ----------
    static readonly Color OHide = new("#6a4a32"), OLog = new("#5a4030"), ODaub = new("#6a5640"), OBone = new("#d8ccb0"), OFire = new("#ff8a2a");
    static void OrcHome(Kit k, Color team, int i)
    {
        var m = k.S; int kind = i % 3; bool tr = i % 2 == 1; Color roof = tr ? team : OHide;
        if (kind != 1)
        {
            float r = kind == 2 ? 0.11f : 0.095f;
            using (Of(Daub)) m.Frustum(V(0, 0, 0), r, r * 0.95f, 0.07f, 9, ODaub, 0, null, 1, 0);
            using (Of(tr ? LeatherTeam : Leather)) { m.Frustum(V(0, 0.07f, 0), r * 1.2f, r * 0.35f, 0.08f, 9, roof, 0, null, 1, 0); m.Frustum(V(0, 0.15f, 0), r * 0.35f, r * 0.12f, 0.03f, 9, roof); }
            using (Of(Timber)) for (int q = 0; q < 5; q++) { float a = q * Mathf.Tau / 5 + 0.3f; m.Rod(V(Mathf.Cos(a) * r * 0.2f, 0.16f, Mathf.Sin(a) * r * 0.2f), V(Mathf.Cos(a) * r * 0.45f, 0.24f, Mathf.Sin(a) * r * 0.45f), 0.006f, OLog, 3); }
            m.Box(V(0, 0.035f, r * 0.96f), V(0.045f, 0.065f, 0.01f), Pal.Dark);
            using (Of(Bone)) foreach (float sx in Sides) m.Rod(V(sx * 0.035f, 0, r * 1.02f), V(sx * 0.05f, 0.09f, r * 1.15f), 0.01f, 0.002f, OBone, 4);
        }
        else
        {
            float w = 0.28f, d = 0.15f, h = 0.07f;
            using (Of(Daub)) m.BoxB(V(0, 0, 0), V(w, h, d), ODaub);
            using (Of(tr ? LeatherTeam : Leather)) m.Gable(V(0, h, 0), w * 1.15f, d * 1.45f, 0.11f, roof, ODaub);
            using (Of(Timber))
            {
                m.Rod(V(-w * 0.62f, h + 0.11f, 0), V(w * 0.62f, h + 0.11f, 0), 0.012f, OLog, 4);
                foreach (float sx in Sides) { m.Rod(V(sx * w * 0.6f, h + 0.06f, -0.04f), V(sx * w * 0.66f, h + 0.18f, 0.03f), 0.008f, OLog, 3); m.Rod(V(sx * w * 0.6f, h + 0.06f, 0.04f), V(sx * w * 0.66f, h + 0.18f, -0.03f), 0.008f, OLog, 3); }
            }
            using (Of(Bone)) m.Blob(V(w * 0.62f, h + 0.13f, 0), V(0.02f, 0.024f, 0.022f), OBone, 5, 3, 0, i);
            m.Box(V(0, 0.032f, d / 2 + 0.003f), V(0.045f, 0.064f, 0.01f), Pal.Dark);
        }
        if (i % 4 == 0) { m.Disc(V(0.15f, 0.014f, 0.12f), 0.035f, 6, Pal.Dark); Glow(k, V(0.15f, 0.025f, 0.12f), V(0.02f, 0.02f, 0.02f), OFire); Smoke(k, V(0.15f, 0.05f, 0.12f), 0.6f, new Color("#6a6460")); }
    }
    /// A watchtower of lashed logs: four legs, a platform with a rail, a hide cone.
    static void OrcTower(Kit k, Vector3 p, float h, Color team, bool flag)
    {
        var m = k.S; float s = 0.06f;
        using (Of(Timber))
        {
            foreach (float sx in Sides) foreach (float sz in Sides) m.Rod(p + V(sx * s * 1.3f, 0, sz * s * 1.3f), p + V(sx * s, h, sz * s), 0.013f, OLog, 4);
            m.Rod(p + V(-s * 1.2f, h * 0.45f, s * 1.2f), p + V(s * 1.2f, h * 0.7f, s * 1.2f), 0.007f, OLog, 3);
            m.BoxB(p + V(0, h, 0), V(s * 2.6f, 0.02f, s * 2.6f), OLog);
            foreach (float sz in Sides) m.Box(p + V(0, h + 0.05f, sz * s * 1.25f), V(s * 2.6f, 0.05f, 0.01f), OLog);
        }
        using (Of(Leather)) Cone(m, p + V(0, h + 0.09f, 0), s * 1.9f, 0.1f, OHide, 6);
        using (Of(Bone)) m.Blob(p + V(0, h + 0.2f, 0), V(0.018f, 0.022f, 0.018f), OBone, 5, 3, 0, 3);
        if (flag) Banner(k, p + V(s, h + 0.05f, s), team, 0.18f, 0.14f, 0.09f, OLog);
    }
    static void OrcKeep(Kit k, Color team, int tier, bool capital, Vector3 kp, out float top)
    {
        var m = k.S; float T = tier;
        float w = 0.5f + 0.08f * T, d = 0.24f + 0.03f * T, h = 0.14f + 0.03f * T;
        // the war-lodge: a long daub hall under a great hide roof, its gable ends crossed with tusks of timber
        using (Of(Daub)) m.BoxB(kp, V(w, h, d), ODaub);
        float rh = 0.2f + 0.04f * T;
        using (Of(LeatherTeam)) m.Gable(kp + V(0, h, 0), w * 1.12f, d * 1.5f, rh, team, ODaub);
        using (Of(Timber))
        {
            m.Rod(kp + V(-w * 0.6f, h + rh, 0), kp + V(w * 0.6f, h + rh, 0), 0.018f, OLog, 5);
            foreach (float sx in Sides) { m.Rod(kp + V(sx * w * 0.56f, h + rh * 0.5f, -0.06f), kp + V(sx * w * 0.6f, h + rh + 0.14f, 0.06f), 0.014f, OLog, 4); m.Rod(kp + V(sx * w * 0.56f, h + rh * 0.5f, 0.06f), kp + V(sx * w * 0.6f, h + rh + 0.14f, -0.06f), 0.014f, OLog, 4); }
            for (int q = 0; q < 6; q++) m.Rod(kp + V(-w * 0.45f + q * w * 0.18f, 0, d * 0.52f), kp + V(-w * 0.45f + q * w * 0.18f, h, d * 0.52f), 0.012f, OLog, 4);
        }
        m.Box(kp + V(0, 0.06f, d / 2 + 0.004f), V(0.09f, 0.12f, 0.01f), Pal.Dark);
        using (Of(Bone))
        {
            // a great skull over the door, tusks either side
            m.Blob(kp + V(0, h + 0.03f, d * 0.56f), V(0.04f, 0.045f, 0.04f), OBone, 6, 3, 0, 1);
            foreach (float sx in Sides) m.Rod(kp + V(sx * 0.06f, 0, d * 0.6f), kp + V(sx * 0.1f, 0.18f, d * 0.75f), 0.022f, 0, OBone, 5);
        }
        // the totem before it and the fire pit
        using (Of(Timber)) m.Rod(kp + V(-0.22f, 0, d * 0.9f), kp + V(-0.22f, 0.36f, d * 0.9f), 0.025f, 0.02f, OLog, 6);
        using (Of(Bone)) for (int q = 0; q < 3; q++) m.Blob(kp + V(-0.22f, 0.12f + q * 0.1f, d * 0.9f + 0.02f), V(0.025f, 0.03f, 0.025f), OBone, 5, 3, 0, q + 2);
        using (Of(Dyed)) m.Pennant(kp + V(-0.22f, 0.34f, d * 0.9f), kp + V(-0.22f, 0.24f, d * 0.9f), kp + V(-0.08f, 0.3f, d * 0.92f), team);
        using (Of(Stonewall)) m.Frustum(kp + V(0.2f, 0, d * 1.0f), 0.06f, 0.055f, 0.025f, 7, Pal.StoneD);
        k.G.Frustum(kp + V(0.2f, 0.025f, d * 1.0f), 0.04f, 0, 0.07f, 5, OFire); Smoke(k, kp + V(0.2f, 0.1f, d), 1.0f, new Color("#5a5450"));
        // watchtowers grow with the place
        OrcTower(k, kp + V(-w * 0.62f, 0, -d * 0.2f), 0.4f + 0.06f * T, team, !capital);
        if (tier >= 2) OrcTower(k, kp + V(w * 0.62f, 0, -d * 0.2f), 0.45f + 0.06f * T, team, false);
        if (tier >= 3)
        {
            // a second hall behind, and a rack of trophies
            using (Of(Daub)) m.BoxB(kp + V(0.1f, 0, -0.26f), V(0.32f, 0.12f, 0.16f), ODaub);
            using (Of(Leather)) m.Gable(kp + V(0.1f, 0.12f, -0.26f), 0.36f, 0.24f, 0.14f, OHide, ODaub);
        }
        top = h + rh + 0.2f;
    }
    static void OrcWall(Kit k, Color team, float len, float wh, bool gate)
    {
        var m = k.S; int n = (int)(len / 0.045f);
        using (Of(Timber))
            for (int q = 0; q < n; q++)
            {
                float x = -len / 2 + len * (q + 0.5f) / n; if (gate && Mathf.Abs(x) < 0.09f) continue;
                float hh = wh * (1.05f + 0.15f * ((q * 37) % 5) / 5f);
                m.Frustum(V(x, 0, 0), 0.024f, 0.022f, hh, 5, OLog, q, null, 1, 0); m.Frustum(V(x, hh, 0), 0.022f, 0, 0.05f, 5, OLog, q);
            }
        using (Of(Timber)) { m.Rod(V(-len / 2, wh * 0.4f, -0.03f), V(len / 2, wh * 0.4f, -0.03f), 0.008f, OLog, 3); m.Rod(V(-len / 2, wh * 0.8f, -0.03f), V(len / 2, wh * 0.8f, -0.03f), 0.008f, OLog, 3); }
        if (gate)
        {
            using (Of(Timber)) { foreach (float sx in Sides) m.Rod(V(sx * 0.1f, 0, 0), V(sx * 0.1f, wh * 1.9f, 0), 0.03f, OLog, 5); m.Rod(V(-0.14f, wh * 1.6f, 0.02f), V(0.14f, wh * 1.6f, 0.02f), 0.022f, OLog, 5); }
            using (Of(Bone)) m.Blob(V(0, wh * 1.75f, 0.04f), V(0.035f, 0.04f, 0.03f), OBone, 6, 3, 0, 1);
            using (Of(LeatherTeam)) m.Quad2(V(-0.08f, wh * 1.55f, 0.03f), V(0.08f, wh * 1.55f, 0.03f), V(0.07f, wh * 0.9f, 0.035f), V(-0.07f, wh * 0.9f, 0.035f), team);
        }
    }

    // ---------- Durn (dwarves): squat granite houses with slate caps, a hall cut into the rock, guarded by stone kings ----------
    static readonly Color DStone = new("#6a686c"), DStoneD = new("#4a484e"), DSlate = new("#3a3c44"), DForge = new("#ff7a2a"), DGold = new("#c8a040");
    static void DwarfHome(Kit k, Color team, int i)
    {
        var m = k.S; int kind = i % 3; bool tr = i % 2 == 0;
        if (kind == 1)
        {
            // dug into a mound: the turf over it, a stone face with a round-headed door
            using (Of(Turf)) m.Blob(V(0, 0, -0.03f), V(0.15f, 0.11f, 0.13f), new Color("#4a5236"), 9, 4, 0.08f, i, null, true);
            using (Of(Ashlar)) { m.BoxB(V(0, 0, 0.08f), V(0.17f, 0.09f, 0.04f), DStone); m.BoxB(V(0, 0.09f, 0.08f), V(0.19f, 0.016f, 0.05f), DStoneD); }
            m.Box(V(0, 0.035f, 0.102f), V(0.05f, 0.07f, 0.01f), Pal.Dark);
            using (Of(Iron)) m.Box(V(0, 0.035f, 0.107f), V(0.044f, 0.006f, 0.004f), DGold);
            Glow(k, V(0.055f, 0.05f, 0.102f), V(0.02f, 0.02f, 0.006f), new Color("#ffb860"));
        }
        else
        {
            float w = kind == 2 ? 0.2f : 0.22f, d = 0.18f, h = kind == 2 ? 0.08f : 0.1f;
            using (Of(Ashlar)) { m.BoxB(V(0, 0, 0), V(w * 1.06f, 0.025f, d * 1.06f), DStoneD); m.BoxB(V(0, 0.025f, 0), V(w, h, d), DStone, 0.94f, 0.94f); }
            float y = 0.025f + h;
            if (kind == 2) { using (Of(Ashlar)) m.BoxB(V(-w * 0.15f, y, -d * 0.1f), V(w * 0.6f, 0.07f, d * 0.7f), DStone, 0.94f, 0.94f); y += 0.07f; }
            using (Of(tr ? SlateTeam : Slate)) Pyr(m, V(kind == 2 ? -w * 0.15f : 0, y, kind == 2 ? -d * 0.1f : 0), (kind == 2 ? w * 0.7f : w * 1.15f) * 1.0f, 0.07f, tr ? team : DSlate);
            m.Box(V(0, 0.025f + 0.04f, d / 2 + 0.003f), V(0.05f, 0.08f, 0.01f), Pal.Dark);
            using (Of(Iron)) foreach (float sx in Sides) m.Box(V(sx * 0.03f, 0.025f + 0.04f, d / 2 + 0.006f), V(0.01f, 0.09f, 0.008f), DGold);
            Pane(k, V(w * 0.3f, 0.025f + h * 0.55f, d / 2 + 0.003f), V(0.03f, 0.03f, 0.008f));
            // a squat forge-chimney with its glow
            using (Of(Ashlar)) m.BoxB(V(-w * 0.32f, 0, -d * 0.3f), V(0.06f, h + 0.12f, 0.06f), DStoneD);
            Glow(k, V(-w * 0.32f, h + 0.12f, -d * 0.3f), V(0.035f, 0.006f, 0.035f), DForge);
            if (i % 2 == 0) Smoke(k, V(-w * 0.32f, h + 0.14f, -d * 0.3f), 0.8f, new Color("#6a6662"));
        }
    }
    static void DwarfTower(Kit k, Vector3 p, float s, float h, Color team, bool teamCap)
    {
        var m = k.S;
        using (Of(Ashlar))
        {
            m.BoxB(p, V(s * 2.4f, h, s * 2.4f), DStone, 0.88f, 0.88f);
            m.BoxB(p + V(0, h, 0), V(s * 2.4f, 0.03f, s * 2.4f), DStoneD);
            foreach (float sx in Sides) foreach (float sz in Sides) m.BoxB(p + V(sx * s * 0.95f, h + 0.03f, sz * s * 0.95f), V(s * 0.5f, 0.05f, s * 0.5f), DStone);
        }
        using (Of(teamCap ? SlateTeam : Slate)) Pyr(m, p + V(0, h + 0.03f, 0), s * 2.0f, s * 1.6f, teamCap ? team : DSlate);
        m.Box(p + V(0, h * 0.6f, s * 1.18f), V(0.012f, 0.05f, 0.008f), Pal.Dark);
    }
    static void DwarfKeep(Kit k, Color team, int tier, bool capital, Vector3 kp, out float top)
    {
        var m = k.S; float T = tier;
        // the mountain it is cut into
        using (Of(Rock)) { m.Blob(kp + V(0, 0, -0.12f), V(0.5f + 0.04f * T, 0.42f + 0.08f * T, 0.24f), Pal.Rock, 8, 4, 0.18f, 5, null, true); m.Blob(kp + V(-0.36f, 0, -0.02f), V(0.2f, 0.22f, 0.16f), Pal.RockD, 6, 3, 0.2f, 6, null, true); }
        // the carved front: stepped, each step with a cornice, a door three times a dwarf's height
        float w = 0.46f + 0.04f * T, y = 0; int steps = 2 + tier;
        using (Of(Ashlar))
            for (int q = 0; q < steps; q++)
            {
                float sw = w * (1 - 0.18f * q), sh = 0.13f + 0.02f * T;
                m.BoxB(kp + V(0, y, 0.06f - 0.04f * q), V(sw, sh, 0.18f), q % 2 == 0 ? DStone : DStoneD, 0.97f, 0.97f);
                m.BoxB(kp + V(0, y + sh, 0.06f - 0.04f * q), V(sw * 1.04f, 0.02f, 0.2f), DStoneD);
                y += sh + 0.02f;
            }
        using (Of(Slate)) Pyr(m, kp + V(0, y, 0.06f - 0.04f * steps), w * (1 - 0.18f * steps) * 1.2f, 0.12f, DSlate);
        var door = kp + V(0, 0, 0.152f);
        m.Box(door + V(0, 0.1f, 0), V(0.12f, 0.2f, 0.01f), Pal.Dark);
        using (Of(Iron)) { m.Box(door + V(0, 0.205f, 0.003f), V(0.15f, 0.018f, 0.008f), DGold); foreach (float sx in Sides) m.Box(door + V(sx * 0.068f, 0.1f, 0.003f), V(0.014f, 0.2f, 0.008f), DGold); }
        using (Of(Dyed)) m.Box(door + V(0, 0.3f, 0.002f), V(0.1f, 0.08f, 0.01f), team);
        // two stone kings guard it, hands on their axes
        foreach (float sx in Sides)
        {
            var sp = door + V(sx * 0.17f, 0, 0.04f);
            using (Of(Ashlar))
            {
                m.BoxB(sp, V(0.07f, 0.04f, 0.07f), DStoneD);
                m.Frustum(sp + V(0, 0.04f, 0), 0.032f, 0.026f, 0.13f, 6, DStone, 0, null, 1, 0);
                m.Blob(sp + V(0, 0.19f, 0), V(0.022f, 0.025f, 0.022f), DStone, 5, 3, 0, 3);
                m.Frustum(sp + V(0, 0.12f, 0.022f), 0.026f, 0.004f, 0.07f, 5, DStoneD, 0, null, 1, 0);   // the beard
            }
            using (Of(Iron)) m.Frustum(sp + V(0, 0.205f, 0), 0.026f, 0.012f, 0.025f, 6, DGold);
        }
        // forge stacks behind, glowing; towers at the flanks as it grows
        foreach (float sx in Sides) { using (Of(Ashlar)) m.BoxB(kp + V(sx * 0.18f, y - 0.1f, -0.1f), V(0.06f, 0.2f, 0.06f), DStoneD); Glow(k, kp + V(sx * 0.18f, y + 0.1f, -0.1f), V(0.04f, 0.006f, 0.04f), DForge); Smoke(k, kp + V(sx * 0.18f, y + 0.12f, -0.1f), 1f, new Color("#5a5652")); }
        DwarfTower(k, kp + V(-w * 0.62f, 0, 0.1f), 0.07f, 0.3f + 0.08f * T, team, true);
        if (tier >= 2) DwarfTower(k, kp + V(w * 0.62f, 0, 0.1f), 0.07f, 0.3f + 0.08f * T, team, true);
        if (!capital) Banner(k, kp + V(0, y + 0.1f, 0), team, 0.24f, 0.22f, 0.14f, DStoneD);
        top = y + 0.14f;
    }
    static void DwarfWall(Kit k, Color team, float len, float wh, bool gate)
    {
        var m = k.S; float th = 0.12f;
        using (Of(Ashlar))
        {
            m.BoxB(V(0, 0, 0), V(len, wh, th), DStone, 1, 0.85f);
            m.BoxB(V(0, wh, 0), V(len, 0.025f, th * 1.05f), DStoneD);
            int n = 6; for (int q = 0; q < n; q++) m.BoxB(V(-len / 2 + len * (q + 0.5f) / n, wh + 0.025f, th * 0.4f), V(len / n * 0.6f, 0.05f, 0.03f), DStone);
            for (int q = 1; q < 4; q++) m.BoxB(V(-len / 2 + len * q / 4, 0, th * 0.55f), V(0.05f, wh * 0.8f, 0.05f), DStoneD, 0.8f, 0.5f);
        }
        if (gate)
        {
            using (Of(Ashlar)) m.BoxB(V(0, 0, 0), V(0.28f, wh * 1.8f, th * 1.6f), DStone, 0.92f, 0.92f);
            using (Of(SlateTeam)) Pyr(m, V(0, wh * 1.8f, 0), 0.34f, 0.12f, team);
            m.Box(V(0, wh * 0.5f, th * 0.8f + 0.002f), V(0.11f, wh, 0.01f), Pal.Dark);
            using (Of(Iron)) m.Box(V(0, wh * 1.05f, th * 0.8f + 0.005f), V(0.14f, 0.016f, 0.006f), DGold);
        }
    }

    // ---------- the Sylvan (elves): pale stone spires among living trees, a great tree at the heart ----------
    static readonly Color EStone = new("#b8b2a4"), ELeaf = new("#6a8a40"), ELeafD = new("#4e6a30"), EBark = new("#4a3a2a"), ELamp = new("#c8ffd0"), ERoof = new("#6a5a30");
    static void ElfSpire(Kit k, Vector3 p, float r, float h, Color team, bool teamRoof)
    {
        var m = k.S;
        using (Of(Whitestone))
        {
            m.Frustum(p, r * 1.25f, r, h, 8, EStone, 0, null, 1, 0);
            m.Frustum(p + V(0, h * 0.62f, 0), r * 1.35f, r * 1.35f, 0.012f, 8, EStone);
            m.Frustum(p + V(0, h, 0), r * 1.4f, r * 1.3f, 0.016f, 8, EStone);
        }
        using (Of(teamRoof ? LeafroofTeam : Leafroof)) { m.Frustum(p + V(0, h + 0.016f, 0), r * 1.45f, r * 0.6f, r * 1.2f, 8, teamRoof ? team : ERoof, 0, null, 1, 0); Cone(m, p + V(0, h + 0.016f + r * 1.2f, 0), r * 0.6f, r * 3.2f, teamRoof ? team : ERoof); }
        using (Of(Iron)) m.Rod(p + V(0, h + r * 4.3f, 0), p + V(0, h + r * 5.4f, 0), 0.005f, DGold, 3);
        Glow(k, p + V(0, h * 0.8f, r * 1.0f), V(r * 0.5f, r * 1.4f, 0.006f), ELamp);
    }
    static void ElfTree(Kit k, Vector3 p, float h, float crown, int seed)
    {
        var m = k.S;
        using (Of(Bark))
        {
            m.Frustum(p, h * 0.12f, h * 0.06f, h * 0.7f, 7, EBark, seed, null, 1, 0);
            for (int q = 0; q < 5; q++) { float a = q * Mathf.Tau / 5 + seed; m.Rod(p + V(0, h * 0.12f, 0), p + V(Mathf.Cos(a) * h * 0.22f, 0, Mathf.Sin(a) * h * 0.22f), h * 0.05f, h * 0.01f, EBark, 4); }
            for (int q = 0; q < 3; q++) { float a = q * 2.1f + seed; m.Rod(p + V(0, h * 0.55f, 0), p + V(Mathf.Cos(a) * crown * 0.6f, h * 0.8f, Mathf.Sin(a) * crown * 0.6f), h * 0.035f, h * 0.012f, EBark, 4); }
        }
        using (Of(Leaves))
        {
            m.Blob(p + V(0, h * 0.85f, 0), V(crown, crown * 0.55f, crown), ELeaf, 9, 4, 0.2f, seed, ELeafD);
            for (int q = 0; q < 3; q++) { float a = q * 2.1f + seed + 1; m.Blob(p + V(Mathf.Cos(a) * crown * 0.7f, h * 0.78f, Mathf.Sin(a) * crown * 0.7f), V(crown * 0.5f, crown * 0.32f, crown * 0.5f), ELeafD, 7, 3, 0.2f, seed + q); }
        }
    }
    static void ElfHome(Kit k, Color team, int i)
    {
        var m = k.S; int kind = i % 3; bool tr = i % 2 == 0;
        if (kind == 0) { ElfSpire(k, V(0, 0, 0), 0.05f, 0.18f, team, tr); using (Of(Whitestone)) { m.Frustum(V(0.07f, 0, 0.02f), 0.06f, 0.055f, 0.08f, 8, EStone, 0, null, 1, 0); } using (Of(tr ? LeafroofTeam : Leafroof)) m.Blob(V(0.07f, 0.08f, 0.02f), V(0.07f, 0.05f, 0.07f), tr ? team : ERoof, 8, 3, 0, 1, null, true); }
        else if (kind == 1)
        {
            // a house high in a tree: a pod of stone round the trunk, a stair winding up
            ElfTree(k, V(0, 0, 0), 0.3f, 0.12f, i);
            using (Of(Whitestone)) m.Frustum(V(0, 0.12f, 0), 0.07f, 0.075f, 0.06f, 8, EStone, 0, null, 1, 0);
            using (Of(tr ? LeafroofTeam : Leafroof)) m.Frustum(V(0, 0.18f, 0), 0.095f, 0.04f, 0.04f, 8, tr ? team : ERoof);
            using (Of(Timber)) for (int q = 0; q < 6; q++) { float a = q * 0.8f; m.Box(V(Mathf.Cos(a) * 0.08f, 0.02f * q, Mathf.Sin(a) * 0.08f), V(0.03f, 0.006f, 0.02f), Pal.DWood); }
            Glow(k, V(0, 0.15f, 0.073f), V(0.02f, 0.03f, 0.006f), ELamp);
        }
        else
        {
            // a low hall with curved walls and a leaf-shingled dome
            using (Of(Whitestone)) m.Frustum(V(0, 0, 0), 0.11f, 0.1f, 0.07f, 10, EStone, 0, null, 1, 0);
            using (Of(tr ? LeafroofTeam : Leafroof)) m.Blob(V(0, 0.07f, 0), V(0.115f, 0.09f, 0.115f), tr ? team : ERoof, 10, 4, 0, 1, null, true);
            using (Of(Iron)) m.Rod(V(0, 0.15f, 0), V(0, 0.2f, 0), 0.005f, DGold, 3);
            m.Box(V(0, 0.03f, 0.102f), V(0.035f, 0.06f, 0.01f), Pal.Dark);
            Glow(k, V(0.06f, 0.04f, 0.085f), V(0.02f, 0.025f, 0.006f), ELamp);
        }
    }
    static void ElfKeep(Kit k, Color team, int tier, bool capital, Vector3 kp, out float top)
    {
        var m = k.S; float T = tier, h = 0.7f + 0.16f * T, crown = 0.3f + 0.04f * T;
        // the heart-tree, a walk of pale stone round its trunk, spires at its feet
        ElfTree(k, kp, h, crown, 3);
        using (Of(Whitestone)) { m.Frustum(kp + V(0, h * 0.32f, 0), h * 0.16f, h * 0.16f, 0.015f, 12, EStone); m.Frustum(kp + V(0, 0, 0), h * 0.2f, h * 0.18f, 0.04f, 12, EStone, 0, null, 1, 0); }
        for (int q = 0; q < 12; q++) { float a = q * Mathf.Tau / 12; Glow(k, kp + V(Mathf.Cos(a) * h * 0.16f, h * 0.32f + 0.03f, Mathf.Sin(a) * h * 0.16f), V(0.01f, 0.012f, 0.01f), ELamp); }
        int n = 2 + tier;
        for (int q = 0; q < n; q++)
        {
            float a = Mathf.Pi * (0.15f + 0.7f * q / Mathf.Max(1, n - 1)) ; var sp = kp + V(Mathf.Cos(a) * 0.3f, 0, Mathf.Sin(a) * 0.22f + 0.06f);
            ElfSpire(k, sp, 0.05f + 0.005f * T, 0.3f + 0.06f * T + 0.06f * (q % 2), team, q % 2 == 0);
        }
        // an arched bridge from the walk to the tallest spire
        using (Of(Whitestone)) m.Rod(kp + V(0, h * 0.32f, 0), kp + V(Mathf.Cos(Mathf.Pi * 0.15f) * 0.3f, h * 0.3f, Mathf.Sin(Mathf.Pi * 0.15f) * 0.22f + 0.06f), 0.012f, EStone, 4);
        if (!capital) Banner(k, kp + V(0.2f, 0, 0.2f), team, 0.5f, 0.22f, 0.14f, EStone);
        top = h * 1.05f;
    }
    static void ElfWall(Kit k, Color team, float len, float wh, bool gate)
    {
        var m = k.S; float th = 0.06f;
        using (Of(Whitestone))
        {
            int n = 4;
            for (int q = 0; q < n; q++)
            {
                float x0 = -len / 2 + len * q / n, sw = len / n;
                if (gate && q is 1 or 2) continue;
                m.BoxB(V(x0 + sw / 2, 0, 0), V(sw, wh * 0.75f, th), EStone);
                // each bay rises in a gentle arch
                m.Frustum(V(x0 + sw / 2, wh * 0.75f, 0), sw * 0.5f, sw * 0.3f, wh * 0.18f, 6, EStone, 0, null, 0.25f, 1);
            }
        }
        using (Of(Leaves)) m.Blob(V(0, 0, -th * 1.2f), V(len * 0.5f, wh * 0.6f, 0.05f), ELeafD, 10, 3, 0.25f, 4, ELeaf, true);
        if (gate)
        {
            using (Of(Whitestone)) foreach (float sx in Sides) m.Frustum(V(sx * 0.12f, 0, 0), 0.03f, 0.022f, wh * 1.9f, 8, EStone, 0, null, 1, 0);
            using (Of(Whitestone)) { m.Rod(V(-0.12f, wh * 1.8f, 0), V(0, wh * 2.3f, 0), 0.016f, EStone, 4); m.Rod(V(0.12f, wh * 1.8f, 0), V(0, wh * 2.3f, 0), 0.016f, EStone, 4); }
            using (Of(Dyed)) m.Pennant(V(0, wh * 2.2f, 0.01f), V(0, wh * 1.5f, 0.01f), V(0.03f, wh * 1.2f, 0.02f), team);
        }
    }

    // ---------- the dark elves: needles of black glass capped in iron, violet light in their slits ----------
    static readonly Color KStone = new("#1e1a24"), KIron = new("#2a2a30"), KGlow = new("#b070ff"), KGlowD = new("#7a3ac8");
    static void DarkNeedle(Kit k, Vector3 p, float r, float h, Color team, bool teamCap)
    {
        var m = k.S;
        using (Of(Obsidian)) { m.Frustum(p, r * 1.4f, r, h, 6, KStone, 0, null, 1, 0); m.Frustum(p + V(0, h, 0), r * 1.5f, r * 1.2f, 0.02f, 6, KStone); }
        using (Of(teamCap ? BlackironTeam : Blackiron)) Cone(m, p + V(0, h + 0.02f, 0), r * 1.3f, r * 5f, teamCap ? team : KIron, 6);
        using (Of(Blackiron)) for (int q = 0; q < 3; q++) { float a = q * Mathf.Tau / 3; m.Rod(p + V(Mathf.Cos(a) * r * 1.3f, h * 0.7f, Mathf.Sin(a) * r * 1.3f), p + V(Mathf.Cos(a) * r * 3f, h * 0.85f, Mathf.Sin(a) * r * 3f), r * 0.25f, 0, KIron, 3); }
        for (int q = 0; q < 2; q++) Glow(k, p + V(0, h * (0.35f + 0.3f * q), r * 1.15f), V(r * 0.3f, h * 0.12f, 0.006f), q == 0 ? KGlowD : KGlow);
    }
    static void DarkHome(Kit k, Color team, int i)
    {
        var m = k.S; int kind = i % 3; bool tr = i % 2 == 1;
        if (kind == 2) { DarkNeedle(k, V(-0.05f, 0, 0), 0.04f, 0.2f, team, tr); DarkNeedle(k, V(0.06f, 0, 0.02f), 0.035f, 0.15f, team, !tr); using (Of(Obsidian)) m.Box(V(0, 0.13f, 0.01f), V(0.11f, 0.014f, 0.025f), KStone); return; }
        float w = kind == 0 ? 0.12f : 0.18f, h = kind == 0 ? 0.18f : 0.1f;
        using (Of(Obsidian)) { m.BoxB(V(0, 0, 0), V(w * 1.1f, 0.02f, w * 1.1f), KStone); m.BoxB(V(0, 0.02f, 0), V(w, h, w * 0.9f), KStone, 0.85f, 0.85f); }
        using (Of(tr ? BlackironTeam : Blackiron)) Pyr(m, V(0, 0.02f + h, 0), w * 1.05f, kind == 0 ? 0.2f : 0.12f, tr ? team : KIron);
        using (Of(Blackiron)) foreach (float sx in Sides) m.Rod(V(sx * w * 0.5f, 0.02f + h, w * 0.45f), V(sx * w * 0.75f, 0.06f + h, w * 0.65f), 0.008f, 0, KIron, 3);
        m.Box(V(0, 0.055f, w * 0.45f + 0.002f), V(0.035f, 0.07f, 0.01f), Pal.Dark);
        Glow(k, V(0, 0.02f + h * 0.7f, w * 0.45f + 0.003f), V(0.02f, 0.04f, 0.006f), KGlow);
    }
    static void DarkKeep(Kit k, Color team, int tier, bool capital, Vector3 kp, out float top)
    {
        var m = k.S; float T = tier, h = 0.6f + 0.15f * T;
        using (Of(Duskpave)) m.Frustum(kp, 0.36f, 0.32f, 0.05f, 6, KStone, 0, null, 1, 1);
        var c = kp + V(0, 0.05f, 0);
        DarkNeedle(k, c, 0.09f + 0.01f * T, h, team, true);
        int n = 3 + tier;
        for (int q = 0; q < n; q++)
        {
            float a = q * Mathf.Tau / n + 0.4f; var sp = c + V(Mathf.Cos(a) * 0.24f, 0, Mathf.Sin(a) * 0.2f);
            DarkNeedle(k, sp, 0.045f, h * (0.45f + 0.12f * (q % 3)), team, q % 2 == 0);
            // a curved flying bridge from each needle to the great one
            using (Of(Obsidian)) m.Rod(sp + V(0, h * 0.4f, 0), c + V(Mathf.Cos(a) * 0.08f, h * 0.55f, Mathf.Sin(a) * 0.08f), 0.01f, KStone, 4);
        }
        // the crescent gate and the eye over everything
        var gt = kp + V(0, 0, 0.34f);
        using (Of(Obsidian)) for (int q = 0; q < 7; q++) { float a0 = Mathf.Pi * q / 7, a1 = Mathf.Pi * (q + 1) / 7; m.Rod(gt + V(Mathf.Cos(a0) * 0.1f, Mathf.Sin(a0) * 0.16f, 0), gt + V(Mathf.Cos(a1) * 0.1f, Mathf.Sin(a1) * 0.16f, 0), 0.016f, KStone, 4); }
        Glow(k, gt + V(0, 0.06f, 0), V(0.08f, 0.12f, 0.004f), KGlowD);
        k.G.Blob(c + V(0, h + 0.2f, 0), V(0.035f, 0.05f, 0.035f), KGlow, 6, 3, 0, 1);
        if (!capital) Banner(k, c + V(0.14f, h * 0.6f, 0.06f), team, 0.2f, 0.2f, 0.12f, KIron);
        top = h + 0.5f;
    }
    static void DarkWall(Kit k, Color team, float len, float wh, bool gate)
    {
        var m = k.S; float th = 0.08f;
        using (Of(Obsidian)) { m.BoxB(V(0, 0, 0), V(len, wh, th), KStone, 1, 0.8f); m.BoxB(V(0, wh, 0), V(len, 0.018f, th * 0.9f), KStone); }
        using (Of(Blackiron)) { int n = 10; for (int q = 0; q < n; q++) m.Frustum(V(-len / 2 + len * (q + 0.5f) / n, wh + 0.018f, 0), 0.02f, 0, 0.08f + 0.04f * (q % 2), 3, KIron, q); }
        for (int q = 0; q < 3; q++) Glow(k, V(-len * 0.3f + q * len * 0.3f, wh * 0.55f, th * 0.42f), V(0.012f, 0.04f, 0.004f), KGlowD);
        if (gate)
        {
            using (Of(Obsidian)) foreach (float sx in Sides) m.Frustum(V(sx * 0.12f, 0, 0), 0.05f, 0.03f, wh * 2.2f, 6, KStone, 0, null, 1, 0);
            m.Box(V(0, wh * 0.5f, th * 0.52f), V(0.13f, wh, 0.01f), Pal.Dark);
            using (Of(BlackironTeam)) m.Box(V(0, wh * 1.3f, th * 0.53f), V(0.09f, wh * 0.5f, 0.01f), team);
        }
    }

    // ---------- the lizardfolk: stilt huts of palm thatch, a stepped temple of carved sandstone ----------
    static readonly Color LSand = new("#7a6648"), LSandD = new("#5e4e36"), LThatch = new("#5a4a28"), LWood = new("#4a3a26"), LFire = new("#ffa040"), LVine = new("#34421e");
    static void LizHome(Kit k, Color team, int i)
    {
        var m = k.S; int kind = i % 3; bool tr = i % 2 == 0;
        if (kind == 2) { LizStep(k, V(0, 0, 0), 0.2f, 2, 0.05f, team, false); using (Of(tr ? PalmthatchTeam : Palmthatch)) Cone(m, V(0, 0.1f, 0), 0.07f, 0.08f, tr ? team : LThatch, 6); return; }
        float r = kind == 0 ? 0.08f : 0.1f, ph = 0.05f;
        using (Of(Timber))
        {
            for (int q = 0; q < 6; q++) { float a = q * Mathf.Tau / 6; m.Rod(V(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), V(Mathf.Cos(a) * r * 0.9f, ph, Mathf.Sin(a) * r * 0.9f), 0.008f, LWood, 4); }
            m.Frustum(V(0, ph, 0), r * 1.15f, r * 1.15f, 0.012f, 8, LWood);
            m.Frustum(V(0, ph + 0.012f, 0), r * 0.9f, r * 0.85f, 0.06f, 8, LWood, 0, null, 1, 0);
            for (int q = 0; q < 4; q++) m.Box(V(0, q * 0.014f, r * 1.25f + q * 0.012f), V(0.04f, 0.005f, 0.015f), LWood);
        }
        using (Of(tr ? PalmthatchTeam : Palmthatch)) { m.Frustum(V(0, ph + 0.07f, 0), r * 1.45f, r * 0.4f, 0.07f, 8, tr ? team : LThatch, 0, null, 1, 0); Cone(m, V(0, ph + 0.14f, 0), r * 0.4f, 0.06f, tr ? team : LThatch); }
        m.Box(V(0, ph + 0.04f, r * 0.88f), V(0.03f, 0.05f, 0.01f), Pal.Dark);
    }
    /// A stepped block: each step smaller, a stair up the front.
    static void LizStep(Kit k, Vector3 p, float w, int steps, float sh, Color team, bool stair)
    {
        var m = k.S; float y = 0;
        using (Of(Sandstone))
            for (int q = 0; q < steps; q++)
            {
                float sw = w * (1 - 0.2f * q);
                m.BoxB(p + V(0, y, 0), V(sw, sh, sw), q % 2 == 0 ? LSand : LSandD, 0.96f, 0.96f);
                y += sh;
            }
        if (stair) using (Of(Sandstone)) for (int q = 0; q < steps * 3; q++) m.BoxB(p + V(0, q * sh / 3, w * 0.5f - q * w * 0.2f / 3 * 0.5f + 0.02f), V(w * 0.22f, sh / 3, 0.04f), LSandD);
        using (Of(Leaves)) m.Blob(p + V(w * 0.4f, 0, w * 0.3f), V(0.04f, sh * steps * 0.8f, 0.03f), LVine, 5, 3, 0.3f, 2);
    }
    static void LizKeep(Kit k, Color team, int tier, bool capital, Vector3 kp, out float top)
    {
        var m = k.S; float T = tier; int steps = 3 + tier; float w = 0.6f + 0.04f * T, sh = 0.08f;
        LizStep(k, kp, w, steps, sh, team, true);
        float y = steps * sh, tw = w * (1 - 0.2f * steps) + 0.04f;
        // the shrine on top: pillars and a roof of palm thatch, a fire before it
        using (Of(Sandstone)) foreach (float sx in Sides) foreach (float sz in Sides) m.BoxB(kp + V(sx * tw * 0.4f, y, sz * tw * 0.4f), V(0.03f, 0.12f, 0.03f), LSand);
        using (Of(PalmthatchTeam)) Pyr(m, kp + V(0, y + 0.12f, 0), tw * 1.3f, 0.16f, team);
        k.G.Frustum(kp + V(0, y, 0), 0.03f, 0, 0.08f, 5, LFire);
        // braziers on the corners of the first step, serpents up the stair's sides
        float y1 = sh, w1 = w * 0.8f;
        foreach (float sx in Sides) foreach (float sz in Sides) { using (Of(Iron)) m.Frustum(kp + V(sx * w1 * 0.45f, y1, sz * w1 * 0.45f), 0.012f, 0.03f, 0.04f, 5, Pal.Dark, 0, null, 1, 0); k.G.Frustum(kp + V(sx * w1 * 0.45f, y1 + 0.04f, sz * w1 * 0.45f), 0.025f, 0, 0.05f, 5, LFire); }
        using (Of(Sandstone)) foreach (float sx in Sides)
            {
                var b = kp + V(sx * w * 0.14f, 0, w * 0.52f);
                m.Rod(b, b + V(0, y * 0.5f, -w * 0.2f), 0.018f, LSandD, 5); m.Rod(b + V(0, y * 0.5f, -w * 0.2f), b + V(0, y * 0.95f, -w * 0.34f), 0.016f, LSandD, 5);
                m.Blob(b + V(0, 0.03f, 0.02f), V(0.03f, 0.022f, 0.04f), LSandD, 5, 3, 0, 1);
            }
        if (tier >= 2) foreach (float sx in Sides) LizStep(k, kp + V(sx * w * 0.7f, 0, 0.1f), 0.2f, 3, 0.06f, team, false);
        if (!capital) Banner(k, kp + V(tw * 0.5f, y, 0), team, 0.24f, 0.2f, 0.13f, LWood);
        top = y + 0.3f;
    }
    static void LizWall(Kit k, Color team, float len, float wh, bool gate)
    {
        var m = k.S; float th = 0.09f;
        using (Of(Sandstone))
        {
            m.BoxB(V(0, 0, 0), V(len, wh, th), LSand, 1, 0.85f);
            int n = 6; for (int q = 0; q < n; q++) { float x = -len / 2 + len * (q + 0.5f) / n; m.BoxB(V(x, wh, 0), V(len / n * 0.6f, 0.03f, th * 0.8f), LSandD); m.BoxB(V(x, wh + 0.03f, 0), V(len / n * 0.35f, 0.03f, th * 0.6f), LSand); }
        }
        using (Of(Leaves)) for (int q = 0; q < 3; q++) m.Blob(V(-len * 0.35f + q * len * 0.33f, wh * 0.6f, th * 0.5f), V(0.05f, wh * 0.5f, 0.02f), LVine, 5, 3, 0.3f, q);
        if (gate)
        {
            LizStep(k, V(-0.15f, 0, 0), 0.12f, 3, wh * 0.6f, team, false); LizStep(k, V(0.15f, 0, 0), 0.12f, 3, wh * 0.6f, team, false);
            using (Of(Sandstone)) m.BoxB(V(0, wh * 1.3f, 0), V(0.34f, 0.05f, th), LSandD);
            using (Of(PalmthatchTeam)) m.Box(V(0, wh * 1.1f, th * 0.52f), V(0.09f, wh * 0.35f, 0.01f), team);
        }
    }

    // ---------- the halflings: homes dug under turf mounds with round doors, thatched cottages, a manor and its windmill ----------
    static readonly Color HStone = new("#6e6454"), HThatch = new("#6a5430"), HTurf = new("#4a5a2e"), HHedge = new("#3a4a22"), HWood = new("#5a4028");
    static void HalfHome(Kit k, Color team, int i)
    {
        var m = k.S; int kind = i % 3; bool tr = i % 2 == 0;
        if (kind != 1)
        {
            float r = kind == 0 ? 0.14f : 0.12f;
            using (Of(Turf)) m.Blob(V(0, 0, -0.03f), V(r, r * 0.65f, r * 0.85f), HTurf, 10, 4, 0.06f, i, null, true);
            using (Of(Fieldstone)) { m.Frustum(V(0, 0.045f, r * 0.62f), 0.055f, 0.055f, 0.02f, 12, HStone, 0, null, 1, 1); }
            using (k.Rot(V(0, 0.045f, r * 0.64f), 90, 0, 0))
            {
                using (Of(Fieldstone)) m.Frustum(V(0, 0, 0), 0.058f, 0.058f, 0.02f, 12, HStone);
                using (Of(Dyed)) m.Frustum(V(0, 0.02f, 0), 0.04f, 0.04f, 0.004f, 12, tr ? team : new Color("#3a5a2a"));
            }
            Glow(k, V(0.08f, 0.04f, r * 0.55f), V(0.025f, 0.025f, 0.006f), new Color("#ffd080"));
            using (Of(Fieldstone)) { m.BoxB(V(-r * 0.4f, r * 0.4f, -0.05f), V(0.03f, 0.08f, 0.03f), HStone); }
            if (i % 2 == 0) Smoke(k, V(-r * 0.4f, r * 0.4f + 0.08f, -0.05f), 0.6f, new Color("#8a8680"));
            using (Of(Leaves)) m.Blob(V(r * 0.7f, 0, r * 0.5f), V(0.04f, 0.03f, 0.04f), HHedge, 5, 3, 0.2f, i, new Color("#8a5a6a"));
        }
        else
        {
            float w = 0.22f, d = 0.15f, h = 0.08f;
            using (Of(Fieldstone)) m.BoxB(V(0, 0, 0), V(w, h, d), HStone);
            using (Of(tr ? ThatchTeam : Thatch)) { m.Gable(V(0, h - 0.01f, 0), w * 1.2f, d * 1.55f, 0.13f, tr ? team : HThatch, HStone); m.Rod(V(-w * 0.6f, h + 0.12f, 0), V(w * 0.6f, h + 0.12f, 0), 0.016f, tr ? team : HThatch, 6); }
            m.Box(V(0, 0.035f, d / 2 + 0.003f), V(0.04f, 0.07f, 0.01f), HWood);
            Pane(k, V(w * 0.28f, h * 0.55f, d / 2 + 0.003f), V(0.03f, 0.03f, 0.008f));
            using (Of(Fieldstone)) m.BoxB(V(w * 0.45f, 0, 0), V(0.04f, h + 0.14f, 0.05f), HStone);
        }
    }
    static void HalfStump(Kit k, Vector3 p, float r, float h, Color team, int i)
    {
        var m = k.S;
        using (Of(Fieldstone)) m.Frustum(p, r * 1.1f, r, h, 9, HStone, i, null, 1, 0);
        using (Of(i % 2 == 0 ? ThatchTeam : Thatch)) { m.Frustum(p + V(0, h, 0), r * 1.35f, r * 0.5f, r * 0.8f, 9, i % 2 == 0 ? team : HThatch, 0, null, 1, 0); Cone(m, p + V(0, h + r * 0.8f, 0), r * 0.5f, r * 0.6f, i % 2 == 0 ? team : HThatch, 9); }
        Glow(k, p + V(0, h * 0.6f, r * 1.02f), V(0.02f, 0.025f, 0.006f), new Color("#ffd080"));
    }
    static void HalfKeep(Kit k, Color team, int tier, bool capital, Vector3 kp, out float top)
    {
        var m = k.S; float T = tier;
        // the manor: a long fieldstone hall under deep thatch, a wing at the side
        float w = 0.44f + 0.06f * T, d = 0.2f, h = 0.12f + 0.02f * T;
        using (Of(Fieldstone)) { m.BoxB(kp, V(w, h, d), HStone); m.BoxB(kp + V(w * 0.4f, 0, d * 0.6f), V(0.16f, h, 0.18f), HStone); }
        using (Of(ThatchTeam)) { m.Gable(kp + V(0, h - 0.01f, 0), w * 1.12f, d * 1.6f, 0.17f, team, HStone); m.Gable(kp + V(w * 0.4f, h - 0.01f, d * 0.6f), 0.2f, 0.26f, 0.13f, team, HStone); }
        m.Box(kp + V(-0.05f, 0.05f, d / 2 + 0.003f), V(0.06f, 0.1f, 0.01f), HWood);
        for (int q = 0; q < 3; q++) Pane(k, kp + V(-w * 0.35f + q * 0.1f, h * 0.6f, d / 2 + 0.003f), V(0.035f, 0.035f, 0.008f));
        foreach (float sx in Sides) using (Of(Fieldstone)) m.BoxB(kp + V(sx * w * 0.3f, h, -d * 0.1f), V(0.04f, 0.16f, 0.04f), HStone);
        Smoke(k, kp + V(-w * 0.3f, h + 0.18f, -d * 0.1f), 0.8f, new Color("#8a8680"));
        // the windmill
        var wm = kp + V(-w * 0.62f, 0, 0.05f); float mh = 0.32f + 0.06f * T;
        using (Of(Fieldstone)) m.Frustum(wm, 0.08f, 0.06f, mh, 10, HStone, 0, null, 1, 0);
        using (Of(Thatch)) Cone(m, wm + V(0, mh, 0), 0.075f, 0.1f, HThatch, 10);
        var hub = wm + V(0, mh - 0.02f, 0.075f);
        using (Of(Timber)) for (int q = 0; q < 4; q++)
            {
                float a = q * Mathf.Tau / 4 + 0.3f; var tip = hub + V(Mathf.Cos(a) * 0.2f, Mathf.Sin(a) * 0.2f, 0);
                m.Rod(hub, tip, 0.006f, HWood, 3);
                var side = V(-Mathf.Sin(a), Mathf.Cos(a), 0) * 0.035f;
                using (Of(Canvas)) m.Quad2(hub + (tip - hub) * 0.3f, tip, tip + side, hub + (tip - hub) * 0.3f + side, new Color("#8a7a60"));
            }
        // the garden: hedges, a pond
        using (Of(Leaves)) for (int q = 0; q < 4; q++) m.Blob(kp + V(0.1f + q * 0.08f, 0, d * 1.3f), V(0.04f, 0.035f, 0.03f), HHedge, 5, 3, 0.2f, q, new Color("#8a6a3a"));
        if (tier >= 2)
        {
            // a bell tower with a clock
            var bt = kp + V(w * 0.5f, 0, -0.08f);
            using (Of(Fieldstone)) m.BoxB(bt, V(0.09f, 0.34f + 0.05f * T, 0.09f), HStone);
            using (Of(ThatchTeam)) Pyr(m, bt + V(0, 0.34f + 0.05f * T, 0), 0.13f, 0.12f, team);
            Glow(k, bt + V(0, 0.27f + 0.05f * T, 0.047f), V(0.04f, 0.04f, 0.004f), new Color("#f0e0b0"));
        }
        if (!capital) Banner(k, kp + V(0.05f, h + 0.17f, 0), team, 0.2f, 0.18f, 0.12f, HWood);
        top = h + 0.36f;
    }
    static void HalfWall(Kit k, Color team, float len, float wh, bool gate)
    {
        var m = k.S;
        using (Of(Fieldstone)) m.BoxB(V(0, 0, 0.03f), V(len, wh * 0.5f, 0.06f), HStone, 1, 0.8f);
        using (Of(Leaves)) m.Blob(V(0, wh * 0.4f, -0.02f), V(len * 0.5f, wh * 0.55f, 0.06f), HHedge, 12, 3, 0.25f, 3, new Color("#4a5a2a"), true);
        if (gate)
        {
            using (Of(Timber)) { foreach (float sx in Sides) m.Rod(V(sx * 0.1f, 0, 0.05f), V(sx * 0.1f, wh * 1.4f, 0.05f), 0.014f, HWood, 4); m.Rod(V(-0.1f, wh * 1.4f, 0.05f), V(0.1f, wh * 1.4f, 0.05f), 0.012f, HWood, 4); }
            using (Of(ThatchTeam)) m.Gable(V(0, wh * 1.4f, 0.05f), 0.26f, 0.1f, 0.06f, team, HWood);
        }
    }

    // ---------- the sea elves: salt-white stone, blue-tiled domes, a lighthouse over the palace ----------
    static readonly Color SStone = new("#a8a8a2"), STile = new("#2a4a6e"), SLight = new("#fff0b0");
    static void SeaTower(Kit k, Vector3 p, float r, float h, Color team, bool teamDome, bool lamp)
    {
        var m = k.S;
        using (Of(Seastone)) { m.Frustum(p, r * 1.15f, r, h, 10, SStone, 0, null, 1, 0); m.Frustum(p + V(0, h, 0), r * 1.3f, r * 1.3f, 0.02f, 10, SStone); }
        if (lamp) { k.G.Frustum(p + V(0, h + 0.02f, 0), r * 0.8f, r * 0.8f, r * 0.9f, 8, SLight); using (Of(teamDome ? BluetileTeam : Bluetile)) Dome(m, p + V(0, h + 0.02f + r * 0.9f, 0), r * 1.05f, teamDome ? team : STile, 1.2f); }
        else using (Of(teamDome ? BluetileTeam : Bluetile)) Dome(m, p + V(0, h + 0.02f, 0), r * 1.1f, teamDome ? team : STile, 1.3f);
        using (Of(Iron)) m.Rod(p + V(0, h + r * 2.3f, 0), p + V(0, h + r * 3.2f, 0), 0.005f, DGold, 3);
    }
    static void SeaHome(Kit k, Color team, int i)
    {
        var m = k.S; int kind = i % 3; bool tr = i % 2 == 0;
        if (kind == 1) { SeaTower(k, V(0, 0, 0), 0.06f, 0.16f, team, tr, false); using (Of(Seastone)) m.BoxB(V(0.08f, 0, 0), V(0.1f, 0.07f, 0.1f), SStone); return; }
        float w = 0.17f, h = kind == 2 ? 0.13f : 0.09f;
        using (Of(Seastone)) { m.BoxB(V(0, 0, 0), V(w, h, w), SStone); m.BoxB(V(0, h, 0), V(w * 1.06f, 0.012f, w * 1.06f), SStone); }
        using (Of(tr ? BluetileTeam : Bluetile)) Dome(m, V(kind == 2 ? -w * 0.2f : 0, h + 0.012f, 0), w * (kind == 2 ? 0.32f : 0.46f), tr ? team : STile, 1.1f);
        m.Box(V(0, 0.035f, w / 2 + 0.003f), V(0.035f, 0.07f, 0.01f), STile);
        Pane(k, V(w * 0.3f, h * 0.65f, w / 2 + 0.003f), V(0.025f, 0.035f, 0.008f));
    }
    static void SeaKeep(Kit k, Color team, int tier, bool capital, Vector3 kp, out float top)
    {
        var m = k.S; float T = tier; float w = 0.46f + 0.05f * T, d = 0.3f, h = 0.16f + 0.03f * T;
        using (Of(Seastone))
        {
            m.BoxB(kp, V(w * 1.08f, 0.04f, d * 1.1f), SStone);
            m.BoxB(kp + V(0, 0.04f, 0), V(w, h, d), SStone);
            m.BoxB(kp + V(0, 0.04f + h, 0), V(w * 1.04f, 0.018f, d * 1.04f), SStone);
            // a colonnade along the front
            for (int q = 0; q < 7; q++) m.Frustum(kp + V(-w * 0.45f + q * w * 0.15f, 0.04f, d * 0.56f), 0.014f, 0.012f, h, 6, SStone, 0, null, 1, 0);
            m.BoxB(kp + V(0, 0.04f + h, d * 0.56f), V(w, 0.016f, 0.04f), SStone);
        }
        float y = 0.058f + h;
        using (Of(BluetileTeam)) Dome(m, kp + V(0, y, 0), 0.15f + 0.02f * T, team, 1.25f);
        using (Of(Iron)) m.Rod(kp + V(0, y + 0.18f + 0.025f * T, 0), kp + V(0, y + 0.3f + 0.025f * T, 0), 0.007f, DGold, 3);
        foreach (float sx in Sides) using (Of(Bluetile)) Dome(m, kp + V(sx * w * 0.36f, y, 0), 0.07f, STile, 1.2f);
        // the lighthouse
        SeaTower(k, kp + V(-w * 0.6f, 0, -0.05f), 0.07f, 0.5f + 0.12f * T, team, false, true);
        if (tier >= 2) SeaTower(k, kp + V(w * 0.6f, 0, -0.05f), 0.06f, 0.36f + 0.08f * T, team, true, false);
        if (!capital) Banner(k, kp + V(0, y + 0.3f, 0), team, 0.2f, 0.2f, 0.13f, SStone);
        top = y + 0.36f;
    }
    static void SeaWall(Kit k, Color team, float len, float wh, bool gate)
    {
        var m = k.S; float th = 0.08f;
        using (Of(Seastone))
        {
            m.BoxB(V(0, 0, 0), V(len, wh, th), SStone, 1, 0.9f);
            int n = 8; for (int q = 0; q < n; q++) m.Blob(V(-len / 2 + len * (q + 0.5f) / n, wh, 0), V(len / n * 0.32f, 0.03f, th * 0.45f), SStone, 6, 2, 0, q, null, true);
        }
        if (gate)
        {
            SeaTower(k, V(-0.14f, 0, 0), 0.05f, wh * 1.6f, team, true, false); SeaTower(k, V(0.14f, 0, 0), 0.05f, wh * 1.6f, team, true, false);
            m.Box(V(0, wh * 0.45f, th * 0.52f), V(0.12f, wh * 0.9f, 0.01f), Pal.Dark);
        }
    }

    // ---------- the Ashari: sun-baked adobe, awnings of striped cloth, a domed palace and its minarets ----------
    static readonly Color AAdobe = new("#8a6c4a"), AAdobeD = new("#6e5238"), ACloth = new("#7a6a50");
    static void AshTower(Kit k, Vector3 p, float r, float h, Color team, bool minaret)
    {
        var m = k.S;
        using (Of(Adobe))
        {
            m.Frustum(p, r * 1.3f, r * (minaret ? 0.7f : 1f), h, 10, AAdobe, 0, null, 1, 0);
            m.Frustum(p + V(0, h, 0), r * 1.2f, r * 1.2f, 0.02f, 10, AAdobeD);
            if (!minaret) for (int q = 0; q < 8; q++) { float a = q * Mathf.Tau / 8; m.Blob(p + V(Mathf.Cos(a) * r * 1.05f, h + 0.02f, Mathf.Sin(a) * r * 1.05f), V(r * 0.22f, r * 0.4f, r * 0.22f), AAdobe, 5, 2, 0, q, null, true); }
            else { m.Frustum(p + V(0, h + 0.02f, 0), r * 0.7f, r * 0.6f, r * 1.4f, 8, AAdobe, 0, null, 1, 0); }
        }
        if (minaret) using (Of(CanvasTeam)) { m.Blob(p + V(0, h + 0.02f + r * 1.4f, 0), V(r * 0.75f, r * 0.9f, r * 0.75f), team, 8, 4, 0, 1, null, true); Cone(m, p + V(0, h + 0.02f + r * 2.2f, 0), r * 0.25f, r * 0.8f, team, 6); }
        m.Box(p + V(0, h * 0.7f, r * 1.0f), V(r * 0.3f, r * 0.6f, 0.006f), Pal.Dark);
    }
    static void AshHome(Kit k, Color team, int i)
    {
        var m = k.S; int kind = i % 3; bool tr = i % 2 == 0;
        float w = 0.17f, d = 0.15f, h = kind == 2 ? 0.08f : 0.1f;
        using (Of(Adobe)) { m.BoxB(V(0, 0, 0), V(w, h, d), AAdobe, 0.97f, 0.97f); m.BoxB(V(0, h, 0), V(w * 0.98f, 0.02f, d * 0.98f), AAdobeD); }
        if (kind == 1) using (Of(Adobe)) Dome(m, V(0, h, 0), w * 0.38f, AAdobe);
        if (kind == 2) { using (Of(Adobe)) { m.BoxB(V(-w * 0.2f, h + 0.02f, -d * 0.15f), V(w * 0.55f, 0.07f, d * 0.6f), AAdobe); m.BoxB(V(w * 0.3f, h, -d * 0.3f), V(0.04f, 0.14f, 0.04f), AAdobeD); } }
        // an awning of cloth on poles over the door
        using (Of(Timber)) foreach (float sx in Sides) m.Rod(V(sx * 0.05f, 0, d / 2 + 0.07f), V(sx * 0.05f, 0.07f, d / 2 + 0.07f), 0.005f, Pal.DWood, 3);
        using (Of(tr ? CanvasTeam : Canvas)) m.Quad2(V(-0.065f, 0.085f, d / 2), V(0.065f, 0.085f, d / 2), V(0.065f, 0.07f, d / 2 + 0.08f), V(-0.065f, 0.07f, d / 2 + 0.08f), tr ? team : ACloth);
        m.Box(V(0, 0.03f, d / 2 + 0.003f), V(0.035f, 0.06f, 0.01f), Pal.Dark);
        m.Box(V(w * 0.3f, h * 0.65f, d / 2 + 0.003f), V(0.022f, 0.03f, 0.008f), Pal.Dark);
    }
    static void AshKeep(Kit k, Color team, int tier, bool capital, Vector3 kp, out float top)
    {
        var m = k.S; float T = tier; float w = 0.44f + 0.05f * T, d = 0.32f, h = 0.16f + 0.03f * T;
        using (Of(Adobe))
        {
            m.BoxB(kp, V(w, h, d), AAdobe, 0.95f, 0.95f);
            m.BoxB(kp + V(0, h, 0), V(w * 0.95f, 0.025f, d * 0.95f), AAdobeD);
            for (int q = 0; q < 9; q++) foreach (float sz in Sides) m.Blob(kp + V(-w * 0.44f + q * w * 0.11f, h + 0.025f, sz * d * 0.46f), V(0.014f, 0.025f, 0.012f), AAdobe, 5, 2, 0, q, null, true);
            m.Frustum(kp + V(0, h + 0.025f, 0), 0.15f + 0.02f * T, 0.14f + 0.02f * T, 0.06f, 12, AAdobe, 0, null, 1, 0);
        }
        // the great onion dome in the realm's colour
        float dy = h + 0.085f, dr = 0.16f + 0.02f * T;
        using (Of(CanvasTeam)) { m.Blob(kp + V(0, dy, 0), V(dr, dr * 1.15f, dr), team, 12, 5, 0, 1, null, true); Cone(m, kp + V(0, dy + dr * 1.05f, 0), dr * 0.35f, dr * 0.9f, team, 10); }
        using (Of(Iron)) m.Rod(kp + V(0, dy + dr * 1.9f, 0), kp + V(0, dy + dr * 2.3f, 0), 0.006f, DGold, 3);
        // a pointed gate, minarets at the corners
        m.Tri(kp + V(-0.07f, 0, d / 2 + 0.003f), kp + V(0.07f, 0, d / 2 + 0.003f), kp + V(0, 0.16f, d / 2 + 0.003f), Pal.Dark, kp + V(0, 0.05f, -1));
        foreach (float sx in Sides) AshTower(k, kp + V(sx * w * 0.55f, 0, d * 0.45f), 0.04f, 0.4f + 0.1f * T, team, true);
        if (tier >= 2) foreach (float sx in Sides) AshTower(k, kp + V(sx * w * 0.55f, 0, -d * 0.45f), 0.04f, 0.32f + 0.1f * T, team, true);
        // a pavilion in the court before it
        using (Of(CanvasTeam)) Cone(m, kp + V(0.3f, 0.06f, d * 1.0f), 0.08f, 0.1f, team, 8);
        using (Of(Timber)) for (int q = 0; q < 4; q++) { float a = q * Mathf.Tau / 4 + 0.4f; m.Rod(kp + V(0.3f + Mathf.Cos(a) * 0.06f, 0, d + Mathf.Sin(a) * 0.06f), kp + V(0.3f + Mathf.Cos(a) * 0.06f, 0.07f, d + Mathf.Sin(a) * 0.06f), 0.004f, Pal.DWood, 3); }
        top = dy + dr * 2.3f;
    }
    static void AshWall(Kit k, Color team, float len, float wh, bool gate)
    {
        var m = k.S; float th = 0.1f;
        using (Of(Adobe))
        {
            m.BoxB(V(0, 0, 0), V(len, wh, th), AAdobe, 1, 0.75f);
            int n = 9; for (int q = 0; q < n; q++) m.Blob(V(-len / 2 + len * (q + 0.5f) / n, wh, 0), V(0.02f, 0.035f, 0.02f), AAdobe, 5, 2, 0, q, null, true);
            for (int q = 0; q < 5; q++) m.Rod(V(-len * 0.4f + q * len * 0.2f, wh * 0.7f, th * 0.3f), V(-len * 0.4f + q * len * 0.2f, wh * 0.7f, th * 0.55f), 0.005f, Pal.DWood, 3);
        }
        if (gate)
        {
            using (Of(Adobe)) m.BoxB(V(0, 0, 0), V(0.3f, wh * 1.7f, th * 1.3f), AAdobe, 0.92f, 0.92f);
            m.Tri(V(-0.06f, 0, th * 0.62f), V(0.06f, 0, th * 0.62f), V(0, wh * 1.3f, th * 0.62f), Pal.Dark, V(0, 0.1f, -1));
            using (Of(CanvasTeam)) m.Box(V(0, wh * 1.5f, th * 0.62f), V(0.14f, 0.04f, 0.006f), team);
        }
    }

    // ---------- the Rimeborn: frost-rimed longhouses with prows of carved timber, a great hall in a ring of standing stones ----------
    static readonly Color RStone = new("#4a525a"), RRoof = new("#4a4038"), RRune = new("#9ae0ff"), RWood = new("#3a3028");
    static void RimeStone(Kit k, Vector3 p, float h, int i, bool rune)
    {
        var m = k.S; float lean = ((i * 37) % 7 - 3) * 1.5f;
        using (k.Rot(p, lean, i * 40f, -lean * 0.5f)) using (Of(Froststone)) m.BoxB(V(0, -0.02f, 0), V(0.08f, h, 0.05f), RStone, 0.8f, 0.85f);
        if (rune) Glow(k, p + V(0, h * 0.55f, 0.03f), V(0.012f, h * 0.3f, 0.004f), RRune);
    }
    static void RimeHome(Kit k, Color team, int i)
    {
        var m = k.S; int kind = i % 3; bool tr = kind == 2;
        if (kind == 1)
        {
            using (Of(Froststone)) m.Frustum(V(0, 0, 0), 0.1f, 0.095f, 0.05f, 9, RStone, 0, null, 1, 0);
            using (Of(Snow)) m.Blob(V(0, 0.05f, 0), V(0.105f, 0.08f, 0.105f), new Color("#c8d2d8"), 9, 4, 0.06f, i, null, true);
            m.Box(V(0, 0.025f, 0.098f), V(0.035f, 0.05f, 0.01f), Pal.Dark);
            Smoke(k, V(0, 0.13f, 0), 0.6f, new Color("#9a9a9a"));
            return;
        }
        float w = 0.28f, d = 0.15f, h = 0.05f;
        using (Of(Froststone)) m.BoxB(V(0, 0, 0), V(w, h, d), RStone);
        using (Of(tr ? IceroofTeam : Iceroof)) m.Gable(V(0, h, 0), w * 1.05f, d * 1.5f, 0.15f, tr ? team : RRoof, RStone);
        using (Of(Timber))
            foreach (float sx in Sides)
            {
                // the crossed prows at the gable ends, carved as dragons' heads
                var top = V(sx * w * 0.52f, h + 0.15f, 0);
                m.Rod(top + V(0, -0.04f, -0.03f), top + V(sx * 0.03f, 0.06f, 0.04f), 0.008f, RWood, 4); m.Rod(top + V(0, -0.04f, 0.03f), top + V(sx * 0.03f, 0.06f, -0.04f), 0.008f, RWood, 4);
                m.Blob(top + V(sx * 0.035f, 0.065f, 0.045f), V(0.012f, 0.01f, 0.02f), RWood, 4, 2, 0, 1);
            }
        m.Box(V(w * 0.52f, 0.035f, 0), V(0.01f, 0.06f, 0.04f), Pal.Dark);
        Smoke(k, V(-w * 0.1f, h + 0.15f, 0), 0.6f, new Color("#9a9a9a"));
    }
    static void RimeKeep(Kit k, Color team, int tier, bool capital, Vector3 kp, out float top)
    {
        var m = k.S; float T = tier; float w = 0.5f + 0.08f * T, d = 0.24f + 0.03f * T, h = 0.1f + 0.02f * T, rh = 0.26f + 0.05f * T;
        using (Of(Froststone)) { m.BoxB(kp, V(w * 1.04f, 0.03f, d * 1.06f), RStone); m.BoxB(kp + V(0, 0.03f, 0), V(w, h, d), RStone); }
        using (Of(IceroofTeam)) m.Gable(kp + V(0, 0.03f + h, 0), w * 1.08f, d * 1.55f, rh, team, RStone);
        using (Of(Timber))
        {
            m.Rod(kp + V(-w * 0.56f, 0.03f + h + rh, 0), kp + V(w * 0.56f, 0.03f + h + rh, 0), 0.012f, RWood, 4);
            foreach (float sx in Sides)
            {
                var tp = kp + V(sx * w * 0.54f, 0.03f + h + rh, 0);
                m.Rod(tp + V(0, -0.06f, -0.05f), tp + V(sx * 0.05f, 0.1f, 0.07f), 0.014f, RWood, 4); m.Rod(tp + V(0, -0.06f, 0.05f), tp + V(sx * 0.05f, 0.1f, -0.07f), 0.014f, RWood, 4);
                m.Blob(tp + V(sx * 0.055f, 0.11f, 0.075f), V(0.02f, 0.016f, 0.034f), RWood, 5, 2, 0, 1);
            }
            // a great door in the long side, posts carved either side
            foreach (float sx in Sides) m.Rod(kp + V(sx * 0.06f, 0, d / 2 + 0.01f), kp + V(sx * 0.06f, 0.03f + h + 0.04f, d / 2 + 0.01f), 0.012f, RWood, 4);
        }
        m.Box(kp + V(0, 0.07f, d / 2 + 0.004f), V(0.09f, 0.12f, 0.01f), Pal.Dark);
        // the ring of standing stones, runes alight
        int n = 7 + tier * 2; float rx = w * 0.75f, rz = d * 1.6f + 0.05f;
        for (int q = 0; q < n; q++) { float a = Mathf.Pi * (1.05f + 0.9f * q / (n - 1)); RimeStone(k, kp + V(Mathf.Cos(a) * rx, 0, Mathf.Sin(a) * rz * 0.6f - 0.02f), 0.18f + 0.04f * (q % 2) + 0.02f * T, q, q % 2 == 0); }
        // a watch cairn, ice crystals glinting
        using (Of(Froststone)) { m.Frustum(kp + V(w * 0.62f, 0, 0.12f), 0.09f, 0.05f, 0.3f + 0.08f * T, 6, RStone, 0, null, 1, 0); }
        k.G.Frustum(kp + V(w * 0.62f, 0.3f + 0.08f * T, 0.12f), 0.04f, 0, 0.1f, 5, RRune);
        if (tier >= 2) foreach (float sx in Sides) Crystal(k, kp + V(sx * w * 0.3f, 0, d * 0.9f), 0.12f, 0.025f, RRune, sx * 10);
        if (!capital) Banner(k, kp + V(-w * 0.3f, 0.03f + h + rh * 0.5f, 0), team, 0.24f, 0.2f, 0.13f, RWood);
        top = h + rh + 0.15f;
    }
    static void Crystal(Kit k, Vector3 p, float h, float r, Color col, float lean)
    {
        using var _ = k.Rot(p, lean, 0, lean * 0.6f);
        k.G.Frustum(V(0, 0, 0), r, r * 0.8f, h * 0.7f, 5, col, 0, null, 1, 0);
        k.G.Frustum(V(0, h * 0.7f, 0), r * 0.8f, 0, h * 0.3f, 5, Pal.Lt(col, 0.35f));
    }
    static void RimeWall(Kit k, Color team, float len, float wh, bool gate)
    {
        var m = k.S; int n = (int)(len / 0.075f);
        for (int q = 0; q < n; q++)
        {
            float x = -len / 2 + len * (q + 0.5f) / n; if (gate && Mathf.Abs(x) < 0.1f) continue;
            using (k.Rot(V(x, 0, 0), ((q * 13) % 5 - 2) * 1.5f, 0, 0)) using (Of(Froststone)) m.BoxB(V(0, -0.02f, 0), V(0.07f, wh * (1.0f + 0.3f * (q % 3) / 3f), 0.08f), RStone, 0.85f, 0.85f);
        }
        using (Of(Snow)) m.Blob(V(0, 0, -0.04f), V(len * 0.5f, wh * 0.35f, 0.05f), new Color("#c8d2d8"), 10, 2, 0.2f, 2, null, true);
        if (gate)
        {
            // a trilithon
            foreach (float sx in Sides) using (Of(Froststone)) m.BoxB(V(sx * 0.1f, 0, 0), V(0.06f, wh * 1.6f, 0.08f), RStone, 0.9f, 0.9f);
            using (Of(Froststone)) m.BoxB(V(0, wh * 1.6f, 0), V(0.3f, 0.05f, 0.09f), RStone);
            Glow(k, V(0, wh * 1.62f + 0.025f, 0.046f), V(0.08f, 0.012f, 0.004f), RRune);
            using (Of(IceroofTeam)) m.Box(V(0, wh * 1.25f, 0.045f), V(0.09f, wh * 0.4f, 0.006f), team);
        }
    }

    // ---------- the Barrowed: crypts under lead roofs, barrows with stone doors, a black cathedral over a great barrow ----------
    static readonly Color BStone = new("#3a3a36"), BLead = new("#4a4e50"), BSoul = new("#8affb0"), BSoulD = new("#3ac880"), BTurf = new("#2e2a22");
    static void BarObelisk(Kit k, Vector3 p, float h, int i)
    {
        var m = k.S;
        using (Of(Cryptstone)) { m.BoxB(p, V(0.08f, 0.03f, 0.08f), BStone); m.BoxB(p + V(0, 0.03f, 0), V(0.05f, h, 0.05f), BStone, 0.6f, 0.6f); Pyr(m, p + V(0, h + 0.03f, 0), 0.03f, 0.05f, BStone); }
        Glow(k, p + V(0, h * 0.7f, 0.028f), V(0.012f, 0.03f, 0.004f), i % 2 == 0 ? BSoul : BSoulD);
    }
    static void BarHome(Kit k, Color team, int i)
    {
        var m = k.S; int kind = i % 3; bool tr = i % 2 == 0;
        if (kind == 1)
        {
            using (Of(Blight)) m.Blob(V(0, 0, -0.02f), V(0.14f, 0.08f, 0.12f), BTurf, 9, 4, 0.08f, i, null, true);
            using (Of(Cryptstone)) { foreach (float sx in Sides) m.BoxB(V(sx * 0.03f, 0, 0.1f), V(0.02f, 0.06f, 0.025f), BStone); m.BoxB(V(0, 0.06f, 0.1f), V(0.09f, 0.018f, 0.03f), BStone); }
            m.Box(V(0, 0.03f, 0.11f), V(0.04f, 0.06f, 0.01f), Pal.Dark);
            Glow(k, V(0, 0.02f, 0.113f), V(0.025f, 0.02f, 0.004f), BSoulD);
            return;
        }
        float w = kind == 0 ? 0.14f : 0.2f, d = kind == 0 ? 0.16f : 0.13f, h = kind == 0 ? 0.08f : 0.1f;
        using (Of(Cryptstone)) { m.BoxB(V(0, 0, 0), V(w * 1.1f, 0.02f, d * 1.1f), BStone); m.BoxB(V(0, 0.02f, 0), V(w, h, d), BStone); }
        using (Of(tr ? LeadTeam : Lead)) m.Gable(V(0, 0.02f + h, 0), w * 1.12f, d * 1.25f, kind == 2 ? 0.16f : 0.08f, tr ? team : BLead, BStone);
        if (kind == 0) using (Of(Cryptstone)) foreach (float sx in Sides) m.Frustum(V(sx * w * 0.36f, 0.02f, d * 0.56f), 0.012f, 0.012f, h, 6, BStone, 0, null, 1, 0);
        if (kind == 2) { using (Of(Cryptstone)) m.BoxB(V(-w * 0.42f, 0, 0), V(0.05f, 0.24f, 0.05f), BStone); using (Of(Lead)) Pyr(m, V(-w * 0.42f, 0.24f, 0), 0.07f, 0.12f, BLead); }
        using (Of(Iron)) m.Box(V(0, 0.02f + h * 0.4f, d / 2 + 0.003f), V(0.04f, h * 0.8f, 0.01f), new Color("#2a2a2a"));
        Glow(k, V(0, 0.02f + h * 0.95f, d / 2 + 0.004f), V(0.025f, 0.025f, 0.004f), BSoul);
    }
    static void BarKeep(Kit k, Color team, int tier, bool capital, Vector3 kp, out float top)
    {
        var m = k.S; float T = tier;
        // the great barrow behind, its door glowing
        using (Of(Blight)) m.Blob(kp + V(0, 0, -0.2f), V(0.42f, 0.2f + 0.03f * T, 0.2f), BTurf, 10, 4, 0.06f, 7, null, true);
        // the cathedral: a long nave, its steep lead roof, buttresses, a rose window, a spire at the west end
        float w = 0.42f + 0.05f * T, d = 0.18f, h = 0.2f + 0.04f * T;
        using (Of(Cryptstone))
        {
            m.BoxB(kp + V(0, 0, 0.05f), V(w, h, d), BStone);
            for (int q = 0; q < 5; q++) foreach (float sz in Sides) { var b = kp + V(-w * 0.4f + q * w * 0.2f, 0, 0.05f + sz * d * 0.5f); m.BoxB(b + V(0, 0, sz * 0.05f), V(0.025f, h * 0.7f, 0.05f), BStone, 0.6f, 0.4f); m.Rod(b + V(0, h * 0.7f, sz * 0.06f), b + V(0, h * 0.95f, 0), 0.008f, BStone, 3); }
        }
        using (Of(LeadTeam)) m.Gable(kp + V(0, h, 0.05f), w * 1.04f, d * 1.2f, 0.22f + 0.03f * T, team, BStone);
        for (int q = 0; q < 4; q++) Glow(k, kp + V(-w * 0.3f + q * w * 0.2f, h * 0.55f, 0.05f + d * 0.5f + 0.003f), V(0.02f, h * 0.45f, 0.004f), BSoulD);
        var sp = kp + V(-w * 0.55f, 0, 0.05f); float sh = 0.45f + 0.12f * T;
        using (Of(Cryptstone)) { m.BoxB(sp, V(0.13f, sh, 0.13f), BStone, 0.9f, 0.9f); foreach (float sx in Sides) foreach (float sz in Sides) m.Frustum(sp + V(sx * 0.06f, sh, sz * 0.06f), 0.012f, 0, 0.07f, 4, BStone); }
        using (Of(Lead)) Pyr(m, sp + V(0, sh, 0), 0.12f, 0.3f + 0.05f * T, BLead);
        using (k.Rot(sp + V(0, sh * 0.75f, 0.066f), 90, 0, 0)) k.G.Frustum(V(0, 0, 0), 0.035f, 0.035f, 0.004f, 10, BSoul);
        m.Tri(kp + V(w * 0.5f + 0.002f, 0, 0.0f), kp + V(w * 0.5f + 0.002f, 0, 0.1f), kp + V(w * 0.5f + 0.002f, 0.14f, 0.05f), Pal.Dark, kp + V(0, 0.05f, 0.05f));
        // the graves
        var gr = new Rng(tier, 9);
        using (Of(Cryptstone)) for (int q = 0; q < 6 + tier * 2; q++) { var at = kp + V(gr.R(-0.3f, 0.35f), 0, gr.R(0.2f, 0.34f)); using (k.Rot(at, gr.R(-12, 12), gr.R(-20, 20), 0)) m.BoxB(V(0, 0, 0), V(0.035f, 0.05f, 0.012f), BStone); }
        if (tier >= 3) { BarObelisk(k, kp + V(w * 0.62f, 0, 0.2f), 0.3f, 0); BarObelisk(k, kp + V(-w * 0.2f, 0, 0.32f), 0.24f, 1); }
        if (!capital) Banner(k, sp + V(0.07f, sh, 0.07f), team, 0.16f, 0.16f, 0.12f, BStone);
        top = sh + 0.35f + 0.05f * T;
    }
    static void BarWall(Kit k, Color team, float len, float wh, bool gate)
    {
        var m = k.S; float th = 0.08f;
        using (Of(Cryptstone)) { m.BoxB(V(0, 0, 0), V(len, wh * 0.7f, th), BStone, 1, 0.85f); m.BoxB(V(0, wh * 0.7f, 0), V(len, 0.02f, th * 1.1f), BStone); }
        using (Of(Iron)) { int n = 16; for (int q = 0; q < n; q++) { float x = -len / 2 + len * (q + 0.5f) / n; m.Rod(V(x, wh * 0.72f, 0), V(x, wh * 1.15f, 0), 0.004f, new Color("#2a2a2a"), 3); m.Frustum(V(x, wh * 1.15f, 0), 0.008f, 0, 0.02f, 4, new Color("#2a2a2a")); } m.Rod(V(-len / 2, wh * 1.05f, 0), V(len / 2, wh * 1.05f, 0), 0.003f, new Color("#2a2a2a"), 3); }
        if (gate)
        {
            foreach (float sx in Sides) { using (Of(Cryptstone)) m.BoxB(V(sx * 0.12f, 0, 0), V(0.06f, wh * 1.6f, 0.06f), BStone); using (Of(Bone)) m.Blob(V(sx * 0.12f, wh * 1.66f, 0), V(0.022f, 0.026f, 0.022f), OBone, 5, 3, 0, 1); }
            using (Of(Iron)) for (int q = 0; q < 7; q++) m.Rod(V(-0.08f + q * 0.027f, 0, th * 0.5f), V(-0.08f + q * 0.027f, wh * 1.3f, th * 0.5f), 0.004f, new Color("#2a2a2a"), 3);
            using (Of(LeadTeam)) m.Box(V(0, wh * 1.45f, th * 0.5f), V(0.12f, 0.04f, 0.008f), team);
            Glow(k, V(0, wh * 0.4f, -0.02f), V(0.12f, wh * 0.6f, 0.004f), BSoulD);
        }
    }
}
