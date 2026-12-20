// The races' fliers (unit type "skyrider"): one beast and rider for each race, hovering above the unit's base.
// Each is built like the drake rider (Dragon): in the hovering kit's own frame (y = 0 the ground, the front toward +Z), the whole
// of it in the flyer group (it hovers and banks about its middle), its wings beating at the shoulder (WingL, WingR), its neck and
// tail turning at their roots, its rider's head and arms as the shared kit's.
using System;
using Godot;
using Meridian.Core;

namespace Meridian.Game.Map3D;

public static partial class Figures
{
    static readonly float[] FlierSides = { -1f, 1f };

    /// Each race's flier. (A look without one of its own, the raiders', rides the drake.)
    static void Skyrider(Kit k, Color team, RaceLook L)
    {
        if (L.id is not ("humans" or "elves" or "dwarves" or "orcs" or "darkelves" or "lizardfolk" or "halflings" or "drakkull" or "seaelves" or "ashari" or "rimeborn" or "barrowed"))
        {
            Dragon(k, team, L); return;
        }
        using var _ = k.At(V(0, 0.08f, 0), 0, 1.0f);
        using var flyer = k.Group(Rg.Flyer, V(0, 0.8f, 0), 0.8f);
        if (GrimFig && L.id == "dwarves") { GGyrocopter(k, team, L); return; }
        if (GrimFig && L.id == "halflings") { GBalloon(k, team, L); return; }
        using var skin = new ForceMat(GrimFig ? FlierSkin(L.id) : MB.Force);
        if (GrimFig) GFlierGear(k, team, L);
        switch (L.id)
        {
            case "humans": FlierGriffon(k, team, L); break;
            case "elves": FlierEagle(k, team, L); break;
            case "dwarves": FlierGyrocopter(k, team, L); break;
            case "orcs": FlierWyvern(k, team, L); break;
            case "darkelves": FlierBat(k, team, L); break;
            case "lizardfolk": FlierPterosaur(k, team, L); break;
            case "halflings": FlierBalloon(k, team, L); break;
            case "drakkull": FlierElderDrake(k, team, L); break;
            case "seaelves": FlierAlbatross(k, team, L); break;
            case "ashari": FlierRoc(k, team, L); break;
            case "rimeborn": FlierOwl(k, team, L); break;
            case "barrowed": FlierBoneVulture(k, team, L); break;
        }
    }

    // ---------- shared parts of the fliers ----------

    /// A rider sitting astride at `seat`, at `sc` of a man's size, in the race's own head and headgear. `weapon`: lance, spear,
    /// trident, axe, bow, rock (thrown from the right hand), shield (a lance and a kite shield) or none (both hands forward).
    static void FlierRider(Kit k, Color team, RaceLook L, Vector3 seat, float sc, string helm, string weapon, bool armoured = true, bool legs = true)
    {
        var s = k.S;
        using var _ = k.At(seat, 0, sc);
        using var unforced = new ForceMat(0);
        Color arm = armoured ? L.metal : L.leather, cloth = L.cloth ?? L.tunic;
        float bh = 0.26f * (0.7f + 0.3f * L.tall) * L.torso, w = 0.2f * L.wide;
        if (GrimFig)
        {
            GFlierRiderBody(k, team, L, bh, w, arm, armoured, cloth, legs);
            if (L.cloth != null) s.Box(V(0, bh * 0.78f, -0.03f), V(w * 1.15f, bh * 0.26f, 0.15f), cloth, 0.9f, 1);
        }
        else
        {
        s.BoxB(V(0, 0, -0.01f), V(w, bh, 0.14f), arm, 1.15f, 1);
        s.Box(V(0, bh * 0.5f, 0.064f), V(w * 0.5f, bh * 0.6f, 0.02f), team);
        if (L.cloth != null) s.Box(V(0, bh * 0.75f, -0.02f), V(w * 1.2f, bh * 0.3f, 0.16f), cloth, 0.9f, 1);
        }
        if (legs && !GrimFig)
            foreach (float sx in FlierSides)
            {
                var knee = V(sx * (w * 0.5f + 0.07f), -0.05f, 0.12f);
                s.Rod(V(sx * w * 0.3f, 0.03f, 0.01f), knee, 0.05f, 0.045f, armoured ? L.metalD : cloth, 5);
                s.Rod(knee, knee + V(0, -0.17f, -0.05f), 0.045f, 0.035f, L.barefoot ? L.skin : L.leather, 5);
            }
        float hy = bh + 0.085f * L.head;
        using (k.Part(Rg.Head, V(0, bh, 0))) Head(k, L, V(0, hy, L.hunch ? 0.03f : 0), 0.08f * L.head, helm, team);
        if (L.tail) using (k.Part(Rg.Tail, V(0, 0.04f, -0.07f))) s.Rod(V(0, 0.04f, -0.07f), V(0, -0.1f, -0.32f), 0.04f, 0.01f, L.skin, 4);
        float sh = bh - 0.04f, ax = w * 0.55f;
        var hand = V(ax + 0.04f, sh - 0.12f, 0.12f);
        using (k.Part(Rg.ArmL, V(-ax, sh, 0)))
        {
            var lh = V(-ax - 0.04f, sh - 0.12f, 0.12f);
            if (weapon == "bow") lh = V(-ax - 0.1f, sh - 0.02f, 0.14f);
            FArm(k, L, V(-ax, sh, 0), lh, arm, armoured);
            if (weapon == "bow")
            {
                var g = lh + V(-0.02f, 0, 0.02f);
                s.Rod(g + V(0, 0.26f, -0.07f), g, 0.013f, L.wood, 4); s.Rod(g, g + V(0, -0.26f, -0.07f), 0.013f, L.wood, 4);
                s.Rod(g + V(0, 0.26f, -0.07f), g + V(0, -0.26f, -0.07f), 0.004f, Pal.Ivory, 3);
            }
            if (weapon == "shield")
                using (k.Rot(V(-ax - 0.08f, sh - 0.1f, 0.06f), 0, 0, 180))
                {
                    s.Box(V(0, 0, 0), V(0.03f, 0.24f, 0.18f), team, 1, 0.35f);
                    s.Box(V(-0.018f, 0.04f, 0), V(0.01f, 0.06f, 0.06f), L.metal);
                }
        }
        using (k.Part(Rg.ArmR, V(ax, sh, 0)))
        {
            if (weapon == "rock")
            {
                var up = V(ax + 0.05f, sh + 0.16f, -0.04f);
                FArm(k, L, V(ax, sh, 0), up, arm, armoured);
                using (k.Part(Rg.ArmAmmo, V(ax, sh, 0))) s.Blob(up + V(0, 0.05f, 0), V(0.06f, 0.055f, 0.06f), Hex("#8a8578"), 5, 3, 0.2f, 8);
                Shoots(k, 3, "rock", up + V(0, 0.05f, 0), false);
                return;
            }
            if (weapon == "bow") { FArm(k, L, V(ax, sh, 0), V(ax - 0.02f, sh - 0.04f, 0.06f), arm, armoured); return; }
            FArm(k, L, V(ax, sh, 0), hand, arm, armoured);
            if (weapon is "lance" or "shield")
            {
                Vector3 a = hand + V(0, -0.22f, -0.32f), b = hand + V(0.03f, 0.78f, 0.36f);
                s.Rod(a, b, 0.018f, L.id == "darkelves" ? Pal.Dark : Pal.LWood, 5);
                s.Rod(b, b + (b - a).Normalized() * 0.14f, 0.032f, 0, L.metal, 4);
                s.Tri2(a.Lerp(b, 0.95f), a.Lerp(b, 0.78f), a.Lerp(b, 0.86f) + V(0, 0.02f, -0.3f), team);
            }
            else if (weapon is "spear" or "trident")
            {
                Vector3 a = hand + V(0, -0.18f, -0.22f), b = hand + V(0.02f, 0.6f, 0.3f), d = (b - a).Normalized();
                s.Rod(a, b, 0.016f, L.id is "darkelves" or "barrowed" ? Pal.Dark : Pal.LWood, 4);
                s.Rod(b, b + d * 0.13f, 0.03f, 0, L.metal, 4);
                if (weapon == "trident")
                {
                    s.Rod(b + V(-0.06f, 0, 0), b + V(0.06f, 0, 0), 0.012f, L.metal, 3);
                    foreach (float sx in FlierSides) s.Rod(b + V(sx * 0.06f, 0, 0), b + V(sx * 0.06f, 0, 0) + d * 0.11f, 0.014f, 0, L.metal, 3);
                }
                s.Tri2(a.Lerp(b, 0.9f), a.Lerp(b, 0.74f), a.Lerp(b, 0.8f) + V(0, 0.02f, -0.2f), team);
            }
            else if (weapon == "axe")
            {
                Vector3 a = hand + V(0, -0.1f, -0.03f), b = hand + V(0, 0.42f, 0.08f);
                s.Rod(a, b, 0.018f, Pal.DWood, 4);
                var t = b + V(0, -0.04f, 0);
                s.Quad2(t + V(0, 0.03f, 0.02f), t + V(0, -0.1f, 0.02f), t + V(0, -0.16f, 0.17f), t + V(0, 0.08f, 0.17f), L.metal);
                s.Quad2(t + V(0, 0.02f, -0.02f), t + V(0, -0.08f, -0.02f), t + V(0, -0.11f, -0.12f), t + V(0, 0.05f, -0.12f), L.metalD);
            }
        }
    }

    /// A saddle and its cloth in the owner's colour, draped down both flanks, on a back whose top is at `at`.
    static void FlierSaddle(Kit k, Color team, Vector3 at, float w, float d, float drop = 0.12f, Color? trim = null)
    {
        if (GrimFig) { GSaddle(k, team, at, w, d, drop, trim); return; }
        var s = k.S;
        s.Box(at, V(w, 0.035f, d), team);
        foreach (float sx in FlierSides)
        {
            Vector3 a = at + V(sx * w / 2, 0, d / 2), b = at + V(sx * w / 2, 0, -d / 2);
            Vector3 c = b + V(sx * 0.03f, -drop, 0.01f), e = a + V(sx * 0.03f, -drop, -0.01f);
            s.Quad2(a, b, c, e, team);
            s.Rod(e, c, 0.01f, trim ?? Pal.Gold, 3);
        }
        s.Box(at + V(0, 0.03f, 0.0f), V(w * 0.6f, 0.04f, d * 0.6f), Pal.Leather, 0.9f, 0.9f);
    }

    /// A spread feathered wing on side `sx`, from `root` at the shoulder: `span` how far out it reaches, `chord` how deep it is
    /// at the body, `lift` how far the elbow is raised. Coverts and secondaries in `cover` and `mid`, the fanned primaries in `prim`.
    /// `ragged`: torn and gappy (a dead bird's), its bones showing in `bone`.
    static void FlierFeatherWing(Kit k, float sx, Vector3 root, float span, float chord, float lift, Color cover, Color mid, Color prim,
        int nPrim = 5, bool ragged = false, Color? bone = null, float primLen = 1f)
    {
        if (GrimFig) { GFeatherWing(k, sx, root, span, chord, lift, cover, mid, prim, nPrim, ragged, bone, primLen); return; }
        var s = k.S;
        Vector3 Q(float x, float y, float z) => root + V(sx * x * span, y * lift, z * chord);
        using var wing = k.Part(sx < 0 ? Rg.WingL : Rg.WingR, root);
        Vector3 R0 = Q(0, 0.1f, 0.35f), E = Q(0.4f, 1.0f, 0.25f), W = Q(0.72f, 1.15f, 0.12f);
        Vector3 Rb = Q(0, -0.1f, -0.65f), Eb = Q(0.4f, 0.8f, -0.8f), Wb = Q(0.72f, 1.0f, -0.55f);
        float th = 0.03f * Mathf.Sqrt(span);
        float bt = bone == null ? 1 : 0.55f;
        s.Rod(R0, E, th * 1.2f * bt, th * bt, bone ?? cover, 5); s.Rod(E, W, th * bt, th * 0.7f * bt, bone ?? cover, 5);
        s.Tri2(R0, E, Rb, cover); s.Tri2(E, W, Eb, cover);
        if (!ragged) { s.Tri2(E, Eb, Rb, mid); s.Tri2(W, Wb, Eb, mid); }
        else { s.Tri2(E, Eb.Lerp(Rb, 0.3f), Rb.Lerp(E, 0.3f), mid); s.Tri2(W, Wb, Eb.Lerp(W, 0.25f), mid); }
        // the secondaries' tips along the trailing edge
        int nSec = 5;
        for (int i = 0; i < nSec; i++)
        {
            if (ragged && i % 2 == 1) continue;
            Vector3 a = i < 3 ? Rb.Lerp(Eb, i / 3f) : Eb.Lerp(Wb, (i - 3) / 2f), b = i < 2 ? Rb.Lerp(Eb, (i + 1) / 3f) : i == 2 ? Eb : Eb.Lerp(Wb, (i - 2) / 2f);
            var tip = a.Lerp(b, 0.5f) + V(0, -0.01f, -0.13f * chord * (ragged ? 1.6f : 1f));
            s.Tri2(a, b, tip, ragged ? prim : mid);
        }
        // the primaries, fanned from the wrist
        for (int i = 0; i < nPrim; i++)
        {
            if (ragged && i % 2 == 1) continue;
            float t = nPrim == 1 ? 0 : i / (nPrim - 1f);
            float len = primLen * (ragged ? 0.75f + 0.25f * ((i * 7) % 3) / 2f : 1f);
            var tipAt = Q(Mathf.Lerp(1.0f, 0.82f, t), Mathf.Lerp(1.3f, 1.05f, t), Mathf.Lerp(-0.05f, -0.95f, t));
            var b0 = W.Lerp(Wb, t * 0.8f); var b1 = W.Lerp(Wb, Mathf.Min(1, t * 0.8f + 0.3f));
            var tip = b0.Lerp(b1, 0.5f) + (tipAt - b0.Lerp(b1, 0.5f)) * len;
            s.Tri2(b0, b1, tip, prim);
        }
    }

    /// A leathery wing on side `sx` (the drake's, a bat's, a wyvern's): `fingers` long finger-bones from the wrist, the skin
    /// between them scalloped; `span` how far out, `lift` how high the elbow is raised, `depth` how far back it reaches.
    static void FlierSkinWing(Kit k, float sx, Vector3 root, float span, float lift, float depth, Color bone, Color m1, Color m2, int fingers = 3, float th = 0.035f)
    {
        if (GrimFig) { GSkinWing(k, sx, root, span, lift, depth, bone, m1, m2, fingers, th); return; }
        var s = k.S; float a = span / 0.98f;
        Vector3 Q(float x, float y, float z) => root + V(sx * x * a, y * lift, z * depth);
        using var wing = k.Part(sx < 0 ? Rg.WingL : Rg.WingR, root);
        Vector3 P0 = Q(0, 0.02f, 0.14f), P1 = Q(0.35f, 1.0f, 0), P2 = Q(0.68f, 0.7f, -0.07f), P4 = Q(0.02f, -0.1f, -0.4f);
        Vector3 F1 = Q(0.98f, 0.18f, -0.18f), C = Q(0.86f, -0.34f, -0.94f), F3 = Q(0.42f, -0.3f, -1.0f);
        var tips = new Vector3[fingers];
        for (int i = 0; i < fingers; i++)
        {
            float t = fingers == 1 ? 0 : i / (fingers - 1f);
            tips[i] = F1 * (1 - t) * (1 - t) + C * 2 * t * (1 - t) + F3 * t * t;
        }
        s.Rod(P0, P1, th * 1.2f, th, bone, 5); s.Rod(P1, P2, th, th * 0.75f, bone, 5); s.Rod(P1, P1 + V(sx * 0.01f, 0.08f, 0.04f), th * 0.6f, 0, Pal.Ivory, 4);
        for (int i = 0; i < fingers; i++) s.Rod(P2, tips[i], th * 0.55f, th * 0.2f, bone, 4);
        for (int i = 0; i + 1 < fingers; i++)
        {
            var mid = tips[i].Lerp(tips[i + 1], 0.5f).Lerp(P2, 0.2f);
            s.Tri2(P2, tips[i], mid, i % 2 == 0 ? m1 : m2); s.Tri2(P2, mid, tips[i + 1], i % 2 == 0 ? m1 : m2);
        }
        var last = tips[fingers - 1];
        s.Tri2(P1, P2, last, m1); s.Tri2(P0, P1, last, m2);
        var sc = last.Lerp(P4, 0.5f).Lerp(P0, 0.25f);
        s.Tri2(P0, last, sc, m1); s.Tri2(P0, sc, P4, m1);
    }

    /// A bird's neck and head, turning at `neck0`: a hooked beak `beakLen` long.
    static void FlierBirdHead(Kit k, Vector3 neck0, Vector3 hc, float r, Color neck, Color head, Color beak, float beakLen, Color? eye = null, bool glow = false, float hook = 0.45f)
    {
        if (GrimFig) { GBirdHead(k, neck0, hc, r, neck, head, beak, beakLen, eye, glow, hook); return; }
        var s = k.S;
        using var _n = k.Part(Rg.Neck, neck0);
        s.Rod(neck0, hc + V(0, -r * 0.3f, -r * 0.3f), r * 1.2f, r * 0.85f, neck, 6);
        s.Blob(hc, V(r * 0.9f, r, r * 1.15f), head, 7, 4, 0.03f, 6);
        Vector3 b0 = hc + V(0, -r * 0.1f, r * 0.75f), b1 = hc + V(0, -r * 0.3f, r * 0.75f + beakLen);
        s.Rod(b0, b1, r * 0.48f, r * 0.2f, beak, 5);
        s.Rod(b0 + V(0, -r * 0.25f, 0), b1 + V(0, -r * 0.15f, -beakLen * 0.15f), r * 0.32f, r * 0.12f, Pal.Dk(beak, 0.85f), 4);
        if (hook > 0) s.Rod(b1, b1 + V(0, -r * hook, -r * 0.1f), r * 0.2f, r * 0.03f, beak, 4);
        foreach (float sx in FlierSides)
        {
            var e = hc + V(sx * r * 0.7f, r * 0.22f, r * 0.45f);
            (glow ? k.G : s).Blob(e, V(r * 0.24f, r * 0.2f, r * 0.2f), eye ?? Pal.Dark, 4, 3, 0, 7);
            s.Rod(e + V(-sx * r * 0.1f, r * 0.2f, r * 0.25f), e + V(sx * r * 0.12f, r * 0.24f, -r * 0.2f), r * 0.14f, r * 0.08f, Pal.Dk(head, 0.8f), 3);
        }
    }

    /// A bird's fanned tail, turning at `root`.
    static void FlierTailFan(Kit k, Vector3 root, float len, float w, Color c, Color? tip = null)
    {
        if (GrimFig) { GTailFan(k, root, len, w, c, tip); return; }
        var s = k.S;
        using var _t = k.Part(Rg.Tail, root);
        Vector3 l = root + V(-w, -0.03f, -len * 0.92f), m = root + V(0, -0.04f, -len), r = root + V(w, -0.03f, -len * 0.92f);
        Vector3 rl = root + V(-w * 0.35f, 0, 0), rr = root + V(w * 0.35f, 0, 0);
        s.Tri2(rl, l, m, c); s.Tri2(rr, m, r, c); s.Tri2(rl, m, rr, c);
        if (tip is Color t)
        {
            s.Tri2(l, m, l.Lerp(rl, 0.25f), t); s.Tri2(m, r, r.Lerp(rr, 0.25f), t);
            s.Tri2(l.Lerp(rl, 0.25f), m, r.Lerp(rr, 0.25f), t);
        }
    }

    /// A leg tucked up under a flier, from `hip` to `foot`, with three claws forward and one back.
    static void FlierTalons(Kit k, Vector3 hip, Vector3 foot, float r, Color leg, Color claw)
    {
        if (GrimFig) { GTalons(k, hip, foot, r, leg, claw); return; }
        var s = k.S;
        s.Rod(hip, foot, r, r * 0.7f, leg, 5);
        for (int i = -1; i <= 1; i++) s.Rod(foot, foot + V(i * r * 1.1f, -r * 0.6f, r * 1.8f), r * 0.45f, 0, claw, 3);
        s.Rod(foot, foot + V(0, -r * 0.5f, -r * 1.4f), r * 0.45f, 0, claw, 3);
    }

    // ---------- the twelve ----------

    /// The humans' Griffon Knight: an eagle's fore-half on a lion's hind-quarters, a knight with lance and kite shield.
    static void FlierGriffon(Kit k, Color team, RaceLook L)
    {
        var s = k.S;
        Color lion = Hex("#c99a56"), lionD = Hex("#a87a40"), white = Hex("#f2ecdc"), brown = Hex("#8a5a30"), beak = Hex("#f0b83a");
        // the lion behind, the eagle's breast before
        s.Blob(V(0, 0.79f, -0.1f), V(0.15f, 0.14f, 0.24f), lion, 8, 5, 0.04f, 1, Pal.Lt(lion, 0.1f));
        s.Blob(V(0, 0.82f, 0.14f), V(0.15f, 0.16f, 0.18f), white, 8, 5, 0.05f, 2);
        FlierBirdHead(k, V(0, 0.88f, 0.26f), V(0, 1.02f, 0.4f), 0.078f, white, white, beak, 0.11f);
        // the eagle's forelegs, talons out; the lion's hind legs tucked
        foreach (float sx in FlierSides)
        {
            FlierTalons(k, V(sx * 0.09f, 0.72f, 0.2f), V(sx * 0.12f, 0.58f, 0.32f), 0.03f, beak, Pal.Dark);
            s.Rod(V(sx * 0.1f, 0.74f, -0.22f), V(sx * 0.14f, 0.6f, -0.14f), 0.06f, 0.04f, lion, 5);
            s.Rod(V(sx * 0.14f, 0.6f, -0.14f), V(sx * 0.13f, 0.56f, -0.3f), 0.04f, 0.03f, lion, 4);
            s.Blob(V(sx * 0.13f, 0.56f, -0.32f), V(0.035f, 0.03f, 0.045f), lionD, 4, 3, 0, 5);
            FlierFeatherWing(k, sx, V(sx * 0.12f, 0.9f, 0.08f), 1.02f, 0.42f, 0.2f, brown, Hex("#b0874e"), white, 5);
        }
        // the lion's tail, its tuft dark
        using (k.Part(Rg.Tail, V(0, 0.8f, -0.32f)))
        {
            s.Rod(V(0, 0.8f, -0.32f), V(0.04f, 0.72f, -0.56f), 0.03f, 0.025f, lion, 4); s.Rod(V(0.04f, 0.72f, -0.56f), V(0.1f, 0.78f, -0.74f), 0.025f, 0.02f, lion, 4);
            s.Blob(V(0.11f, 0.79f, -0.78f), V(0.04f, 0.04f, 0.06f), Hex("#5a3a22"), 5, 3, 0.1f, 4);
        }
        FlierSaddle(k, team, V(0, 0.94f, -0.02f), 0.26f, 0.24f);
        FlierRider(k, team, L, V(0, 0.97f, -0.03f), 0.62f, "plume", "shield");
    }

    /// The elves' Eagle Rider: a great golden eagle, a slender elf archer.
    static void FlierEagle(Kit k, Color team, RaceLook L)
    {
        var s = k.S;
        Color body = Hex("#6a4528"), nape = Hex("#d0a256"), wing = Hex("#5a3a22"), wingM = Hex("#7a5432"), prim = Hex("#2e2218"), beak = Hex("#e8b030");
        FBody(k, V(0, 0.8f, 0), V(0.14f, 0.13f, 0.3f), body, Pal.Lt(body, 0.12f), 1);
        s.Blob(V(0, 0.75f, 0.12f), V(0.11f, 0.1f, 0.16f), Pal.Lt(body, 0.15f), 7, 4, 0.05f, 2);
        FlierBirdHead(k, V(0, 0.86f, 0.24f), V(0, 0.99f, 0.42f), 0.075f, nape, nape, beak, 0.1f);
        foreach (float sx in FlierSides)
        {
            FlierTalons(k, V(sx * 0.07f, 0.72f, -0.08f), V(sx * 0.09f, 0.6f, -0.18f), 0.028f, beak, Pal.Dark);
            FlierFeatherWing(k, sx, V(sx * 0.11f, 0.88f, 0.06f), 1.15f, 0.42f, 0.24f, wing, wingM, prim, 6);
        }
        FlierTailFan(k, V(0, 0.8f, -0.28f), 0.3f, 0.14f, wingM, Hex("#f0ead8"));
        FlierSaddle(k, team, V(0, 0.93f, -0.02f), 0.24f, 0.22f, 0.1f, Pal.Lt(L.metal, 0.2f));
        FlierRider(k, team, L, V(0, 0.95f, -0.03f), 0.6f, "cap", "bow", false);
    }

    /// The dwarves' Steam Gyrocopter: a wooden car with a brass boiler, a rotor above, a tail rotor behind, a gun in its nose.
    static void FlierGyrocopter(Kit k, Color team, RaceLook L)
    {
        var s = k.S;
        Color brass = Hex("#d0a44a"), brassD = Hex("#9a7430"), wood = L.wood, iron = Hex("#4a4a50");
        // the car: a wooden tub banded in brass, the owner's stripe along it
        s.Blob(V(0, 0.72f, 0.04f), V(0.19f, 0.13f, 0.34f), wood, 9, 4, 0.02f, 1, Pal.Lt(wood, 0.15f));
        s.Frustum(V(0, 0.75f, 0.04f), 0.195f, 0.195f, 0.05f, 10, team, 0, null, 1.8f, 0);
        foreach (float z in new[] { -0.14f, 0.22f }) s.Frustum(V(0, 0.68f, z), 0.18f, 0.18f, 0.03f, 9, brass, 0, null, 0.6f, 0);
        // the boiler behind the pilot, its stack, a puff of steam
        s.Frustum(V(0, 0.76f, -0.16f), 0.1f, 0.1f, 0.2f, 8, brass);
        s.Blob(V(0, 0.96f, -0.16f), V(0.1f, 0.06f, 0.1f), brassD, 7, 3, 0, 2);
        foreach (float y in new[] { 0.8f, 0.9f }) s.Frustum(V(0, y, -0.16f), 0.106f, 0.106f, 0.015f, 8, iron, 0, null, 1, 0);
        s.Rod(V(0.06f, 0.95f, -0.22f), V(0.07f, 1.12f, -0.24f), 0.025f, iron, 5);
        s.Blob(V(0.08f, 1.18f, -0.26f), V(0.05f, 0.04f, 0.05f), Hex("#e8e8e8"), 5, 3, 0.2f, 3);
        s.Blob(V(0.1f, 1.24f, -0.3f), V(0.035f, 0.03f, 0.035f), Hex("#f2f2f2"), 5, 3, 0.2f, 4);
        // the mast and the rotor
        var hub = V(0, 1.3f, -0.04f);
        s.Rod(V(0, 0.96f, -0.06f), hub, 0.025f, brassD, 5);
        foreach (float sx in FlierSides) s.Rod(V(sx * 0.1f, 0.76f, -0.02f), V(0, 1.12f, -0.05f), 0.012f, iron, 3);
        s.Blob(hub, V(0.05f, 0.04f, 0.05f), brass, 6, 3, 0, 5);
        for (int q = 0; q < 4; q++)
            using (k.At(hub, 20 + q * 90, 1))
            {
                s.Box(V(0.36f, 0.005f, 0), V(0.64f, 0.016f, 0.075f), q % 2 == 0 ? Pal.LWood : team);
                s.Box(V(0.66f, 0.006f, 0), V(0.05f, 0.018f, 0.08f), brass);
            }
        // the tail boom, its fin in the owner's colour, the tail rotor spinning as it goes
        s.Rod(V(0, 0.74f, -0.24f), V(0, 0.84f, -0.72f), 0.04f, 0.025f, wood, 5);
        s.Tri2(V(0, 0.84f, -0.6f), V(0, 1.02f, -0.78f), V(0, 0.84f, -0.78f), team);
        s.Tri2(V(-0.12f, 0.83f, -0.7f), V(0.12f, 0.83f, -0.7f), V(0, 0.84f, -0.6f), brassD);
        var tr = V(0.04f, 0.88f, -0.76f);
        using (k.Part(Rg.Wheel, tr))
        {
            s.Box(tr, V(0.012f, 0.28f, 0.035f), Pal.LWood); s.Box(tr, V(0.012f, 0.035f, 0.28f), Pal.LWood);
            s.Blob(tr + V(0.01f, 0, 0), V(0.02f, 0.025f, 0.025f), brass, 4, 3, 0, 6);
        }
        // the gun in the nose
        var muzzle = V(0, 0.7f, 0.5f);
        s.Rod(V(0, 0.72f, 0.28f), muzzle, 0.045f, 0.035f, brass, 6);
        s.Frustum(muzzle + V(0, -0.04f, 0), 0.045f, 0.045f, 0.02f, 6, brassD, 0, null, 1, 0);
        // landing skids
        foreach (float sx in FlierSides)
        {
            s.Rod(V(sx * 0.15f, 0.54f, -0.24f), V(sx * 0.15f, 0.54f, 0.3f), 0.016f, iron, 4);
            s.Rod(V(sx * 0.15f, 0.54f, 0.3f), V(sx * 0.15f, 0.58f, 0.36f), 0.016f, iron, 4);
            foreach (float z in new[] { -0.12f, 0.18f }) s.Rod(V(sx * 0.15f, 0.54f, z), V(sx * 0.1f, 0.66f, z), 0.013f, iron, 3);
        }
        FlierRider(k, team, L, V(0, 0.78f, 0.08f), 0.6f, "cap", "none", false, false);
        // the pilot's goggles
        float r = 0.08f * L.head * 0.6f, bh = 0.26f * (0.7f + 0.3f * L.tall) * L.torso * 0.6f;
        foreach (float sx in FlierSides) s.Blob(V(sx * r * 0.45f, 0.78f + bh + 0.085f * L.head * 0.6f + r * 0.25f, 0.08f + r * 0.85f), V(r * 0.32f, r * 0.3f, r * 0.2f), brass, 5, 3, 0, 9);
        Shoots(k, 7, "ball", muzzle, false);
    }

    /// The orcs' Wyvern Rider: a two-legged green-brown wyvern on bat's wings, a barbed tail, an orc with an axe.
    static void FlierWyvern(Kit k, Color team, RaceLook L)
    {
        var s = k.S;
        Color body = Hex("#5e6a34"), bodyL = Hex("#7e8a4a"), belly = Hex("#b8a874"), mem = Hex("#b08848"), memD = Hex("#94703a"), horn = Hex("#d8ccb0");
        FBody(k, V(0, 0.8f, 0), V(0.15f, 0.14f, 0.27f), body, bodyL, 1);
        s.Blob(V(0, 0.73f, 0.04f), V(0.11f, 0.09f, 0.22f), belly, 7, 4, 0, 2);
        using (k.Part(Rg.Neck, V(0, 0.84f, 0.2f)))
        {
            s.Rod(V(0, 0.84f, 0.2f), V(0, 0.98f, 0.38f), 0.1f, 0.075f, body, 6); s.Rod(V(0, 0.98f, 0.36f), V(0, 1.06f, 0.46f), 0.075f, 0.07f, body, 6);
            // a long head, its jaw hanging open
            s.Rod(V(0, 1.08f, 0.42f), V(0, 1.04f, 0.72f), 0.08f, 0.035f, bodyL, 5);
            s.Rod(V(0, 1.02f, 0.46f), V(0, 0.95f, 0.68f), 0.05f, 0.02f, belly, 4);
            foreach (float sx in FlierSides)
            {
                s.Rod(V(sx * 0.05f, 1.12f, 0.46f), V(sx * 0.1f, 1.18f, 0.3f), 0.028f, 0.008f, horn, 4);
                s.Rod(V(sx * 0.06f, 1.08f, 0.4f), V(sx * 0.13f, 1.04f, 0.3f), 0.022f, 0, horn, 4);
                k.G.Blob(V(sx * 0.05f, 1.1f, 0.54f), V(0.018f, 0.016f, 0.02f), Hex("#ffd23a"), 4, 3, 0, 3);
            }
            for (int i = 0; i < 3; i++) s.Rod(V(0.03f, 1.02f, 0.56f + i * 0.04f), V(0.03f, 0.99f, 0.56f + i * 0.04f), 0.008f, 0, Pal.Ivory, 3);
        }
        // its two legs, clawed
        foreach (float sx in FlierSides)
        {
            s.Rod(V(sx * 0.11f, 0.76f, -0.1f), V(sx * 0.17f, 0.62f, -0.02f), 0.065f, 0.045f, body, 5);
            FlierTalons(k, V(sx * 0.17f, 0.62f, -0.02f), V(sx * 0.16f, 0.52f, 0.06f), 0.035f, body, horn);
            FlierSkinWing(k, sx, V(sx * 0.1f, 0.9f, 0.04f), 1.05f, 0.2f, 0.7f, body, mem, memD, 3);
        }
        // the tail and its barb
        using (k.Part(Rg.Tail, V(0, 0.8f, -0.22f)))
        {
            s.Rod(V(0, 0.8f, -0.22f), V(0, 0.74f, -0.5f), 0.09f, 0.06f, body, 6); s.Rod(V(0, 0.74f, -0.5f), V(-0.06f, 0.66f, -0.74f), 0.06f, 0.03f, body, 5);
            s.Rod(V(-0.06f, 0.66f, -0.74f), V(-0.14f, 0.64f, -0.9f), 0.03f, 0.015f, body, 4);
            var b = V(-0.14f, 0.64f, -0.9f);
            s.Tri2(b, b + V(-0.1f, 0.02f, -0.06f), b + V(-0.05f, 0, -0.18f), horn); s.Tri2(b, b + V(0.05f, 0.01f, -0.1f), b + V(-0.05f, 0, -0.18f), horn);
        }
        for (int i = 0; i < 4; i++) { float z = -0.42f + i * 0.09f; s.Frustum(V(0, 0.93f - Mathf.Abs(z) * 0.25f, z), 0.022f, 0, 0.06f, 4, horn); }
        FlierSaddle(k, team, V(0, 0.94f, 0.02f), 0.26f, 0.22f);
        // a war-banner on a pole behind the rider, hung with a skull
        s.Rod(V(-0.08f, 0.92f, -0.12f), V(-0.08f, 1.42f, -0.14f), 0.012f, Pal.DWood, 4);
        s.Flag(V(-0.08f, 1.42f, -0.14f), V(0, 0, -0.26f), 0.16f, team, true);
        FlierRider(k, team, L, V(0, 0.96f, 0.0f), 0.62f, "helm", "axe", false);
    }

    /// The dark elves' Nightwing: a giant black bat, its ears high and its eyes red, a dark elf with a spear.
    static void FlierBat(Kit k, Color team, RaceLook L)
    {
        var s = k.S;
        Color fur = Hex("#3a3040"), furL = Hex("#54465c"), skin = Hex("#4a3a50"), mem = Hex("#2c2434"), memD = Hex("#3c2e48"), bone = Hex("#5c4c66");
        FBody(k, V(0, 0.8f, 0), V(0.15f, 0.14f, 0.24f), fur, furL, 1);
        using (k.Part(Rg.Neck, V(0, 0.84f, 0.18f)))
        {
            var hc = V(0, 0.92f, 0.3f);
            s.Blob(hc, V(0.11f, 0.1f, 0.1f), fur, 7, 4, 0.1f, 2, furL);
            s.Rod(hc + V(0, -0.02f, 0.06f), hc + V(0, -0.04f, 0.16f), 0.06f, 0.035f, skin, 5);
            s.Blob(hc + V(0, -0.02f, 0.165f), V(0.035f, 0.025f, 0.015f), Hex("#2a2030"), 5, 3, 0, 3);
            foreach (float sx in FlierSides)
            {
                // the great ears
                Vector3 e0 = hc + V(sx * 0.07f, 0.06f, 0.0f);
                s.Tri2(e0 + V(-sx * 0.03f, 0, 0.03f), e0 + V(sx * 0.06f, 0.0f, -0.03f), e0 + V(sx * 0.07f, 0.2f, -0.04f), skin);
                s.Tri2(e0 + V(-sx * 0.02f, 0.01f, 0.035f), e0 + V(sx * 0.05f, 0.01f, -0.0f), e0 + V(sx * 0.06f, 0.16f, -0.02f), Hex("#7a5a6a"));
                k.G.Blob(hc + V(sx * 0.05f, 0.02f, 0.09f), V(0.018f, 0.018f, 0.012f), Hex("#ff3a4a"), 4, 3, 0, 4);
                s.Rod(hc + V(sx * 0.02f, -0.06f, 0.14f), hc + V(sx * 0.02f, -0.1f, 0.14f), 0.008f, 0, Pal.Ivory, 3);
            }
        }
        foreach (float sx in FlierSides)
        {
            FlierSkinWing(k, sx, V(sx * 0.1f, 0.88f, 0.06f), 1.05f, 0.18f, 0.66f, bone, mem, memD, 4, 0.03f);
            s.Rod(V(sx * 0.08f, 0.72f, -0.16f), V(sx * 0.11f, 0.64f, -0.32f), 0.03f, 0.02f, skin, 4);
            s.Rod(V(sx * 0.11f, 0.64f, -0.32f), V(sx * 0.11f, 0.6f, -0.36f), 0.015f, 0, Pal.Ivory, 3);
        }
        FlierSaddle(k, team, V(0, 0.93f, -0.02f), 0.26f, 0.22f, 0.12f, Hex("#b0a8c8"));
        FlierRider(k, team, L, V(0, 0.95f, -0.03f), 0.6f, "helm", "spear");
    }

    /// The lizardfolk's Skyfang: a pterosaur, its beak long and its crest swept back, wings of skin on one long finger.
    static void FlierPterosaur(Kit k, Color team, RaceLook L)
    {
        var s = k.S;
        Color body = Hex("#4a7a6c"), bodyL = Hex("#6a9a84"), belly = Hex("#d8c890"), mem = Hex("#c0844a"), memD = Hex("#9a6236"), crest = Hex("#e8602a"), beak = Hex("#e0c070");
        FBody(k, V(0, 0.8f, 0), V(0.12f, 0.11f, 0.24f), body, bodyL, 1);
        s.Blob(V(0, 0.75f, 0.03f), V(0.09f, 0.07f, 0.18f), belly, 7, 4, 0, 2);
        using (k.Part(Rg.Neck, V(0, 0.84f, 0.18f)))
        {
            s.Rod(V(0, 0.84f, 0.18f), V(0, 0.98f, 0.36f), 0.065f, 0.05f, body, 6);
            var hc = V(0, 1.02f, 0.4f);
            s.Blob(hc, V(0.06f, 0.06f, 0.08f), body, 6, 4, 0, 3, bodyL);
            // the long beak, and the crest swept back from the skull
            s.Rod(hc + V(0, 0, 0.05f), hc + V(0, -0.07f, 0.42f), 0.05f, 0.008f, beak, 5);
            s.Rod(hc + V(0, -0.03f, 0.05f), hc + V(0, -0.09f, 0.36f), 0.035f, 0.006f, Pal.Dk(beak, 0.85f), 4);
            s.Tri2(hc + V(0, 0.04f, 0.06f), hc + V(0, 0.2f, -0.22f), hc + V(0, 0.02f, -0.06f), crest);
            s.Tri2(hc + V(0, 0.04f, 0.06f), hc + V(0, 0.12f, -0.26f), hc + V(0, 0.02f, -0.06f), Pal.Dk(crest, 0.8f));
            foreach (float sx in FlierSides) s.Blob(hc + V(sx * 0.045f, 0.015f, 0.03f), V(0.014f, 0.014f, 0.014f), Hex("#ffd84a"), 4, 3, 0, 4);
        }
        foreach (float sx in FlierSides)
        {
            FlierSkinWing(k, sx, V(sx * 0.09f, 0.86f, 0.08f), 1.2f, 0.22f, 0.45f, body, mem, memD, 1, 0.03f);
            s.Rod(V(sx * 0.06f, 0.74f, -0.14f), V(sx * 0.12f, 0.68f, -0.34f), 0.03f, 0.018f, body, 4);
        }
        using (k.Part(Rg.Tail, V(0, 0.8f, -0.22f))) s.Rod(V(0, 0.8f, -0.22f), V(0, 0.77f, -0.4f), 0.04f, 0.008f, body, 4);
        FlierSaddle(k, team, V(0, 0.9f, -0.02f), 0.22f, 0.22f, 0.1f);
        FlierRider(k, team, L, V(0, 0.92f, -0.03f), 0.6f, "cap", "spear", false);
    }

    /// The halflings' War Balloon: an envelope striped in the owner's colour, a wicker basket, a halfling dropping stones.
    static void FlierBalloon(Kit k, Color team, RaceLook L)
    {
        var s = k.S;
        Color cream = Hex("#f1e7cd"), wicker = Hex("#b08450"), wickerD = Hex("#8a6238"), rope = Hex("#d8c8a0");
        // the envelope: a lathe of gores in alternate colours
        const int n = 12; float y0 = 0.98f, H = 0.6f, R = 0.36f;
        float[] us = { 0, 0.12f, 0.28f, 0.45f, 0.6f, 0.72f, 0.84f, 0.93f, 1 };
        float Rad(float u) => u < 0.6f ? 0.07f + (R - 0.07f) * Mathf.Sin(u / 0.6f * Mathf.Pi / 2) : R * Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow((u - 0.6f) / 0.4f, 2)));
        for (int i = 0; i < n; i++)
        {
            float a0 = Mathf.Tau * i / n, a1 = Mathf.Tau * (i + 1) / n; var col = i % 2 == 0 ? team : cream;
            for (int j = 0; j + 1 < us.Length; j++)
            {
                float ua = us[j], ub = us[j + 1], ra = Rad(ua), rb = Rad(ub), ya = y0 + H * ua, yb = y0 + H * ub;
                Vector3 p00 = V(Mathf.Cos(a0) * ra, ya, Mathf.Sin(a0) * ra), p01 = V(Mathf.Cos(a1) * ra, ya, Mathf.Sin(a1) * ra);
                Vector3 p10 = V(Mathf.Cos(a0) * rb, yb, Mathf.Sin(a0) * rb), p11 = V(Mathf.Cos(a1) * rb, yb, Mathf.Sin(a1) * rb);
                s.Quad2(p00, p01, p11, p10, col);
            }
        }
        // a band of rope netting at the waist, a crown on top
        s.Frustum(V(0, y0 + H * 0.45f - 0.01f, 0), Rad(0.45f) + 0.006f, Rad(0.45f) + 0.006f, 0.02f, n, wickerD, 0, null, 1, 0);
        s.Frustum(V(0, y0 + H - 0.02f, 0), 0.06f, 0.03f, 0.05f, 6, Pal.Gold);
        // the burner and its flame
        s.Frustum(V(0, 0.86f, 0), 0.05f, 0.06f, 0.05f, 6, Hex("#4a4a50"));
        k.G.Blob(V(0, 0.95f, 0), V(0.035f, 0.06f, 0.035f), Hex("#ffa63a"), 5, 3, 0.2f, 4);
        // the basket and its ropes, sandbags on its sides
        s.BoxB(V(0, 0.5f, 0), V(0.28f, 0.16f, 0.28f), wicker, 1.05f, 1.05f);
        s.Frustum(V(0, 0.66f, 0), 0.2f, 0.2f, 0.02f, 4, wickerD, Mathf.Pi / 4, null, 1, 0);
        for (int i = 0; i < 3; i++) s.Frustum(V(0, 0.52f + i * 0.045f, 0), 0.202f, 0.202f, 0.01f, 4, wickerD, Mathf.Pi / 4, null, 1, 0);
        foreach (float sx in FlierSides) foreach (float sz in FlierSides)
        {
            s.Rod(V(sx * 0.13f, 0.66f, sz * 0.13f), V(sx * 0.05f, y0 + 0.01f, sz * 0.05f), 0.007f, rope, 3);
            s.Blob(V(sx * 0.15f, 0.56f, sz * 0.06f), V(0.025f, 0.035f, 0.025f), Hex("#c8b080"), 5, 3, 0.1f, 5);
        }
        // a pennant from the basket's corner
        s.Rod(V(0.13f, 0.66f, -0.13f), V(0.13f, 0.86f, -0.13f), 0.008f, Pal.DWood, 3);
        Pennant(k, V(0.13f, 0.86f, -0.13f), team, 0.16f, 0.07f, 1);
        FlierRider(k, team, L, V(0, 0.54f, 0.03f), 0.62f, "cap", "rock", false, false);
    }

    /// The drakkull's Elder Drake: an old, great drake, dark-scaled, crowned with horns, its rider in the race's own guise.
    static void FlierElderDrake(Kit k, Color team, RaceLook L)
    {
        var s = k.S; var body = Hex("#3a2c40"); var belly = Hex("#c89a58"); var bodyL = Hex("#5c4662"); var horn = Hex("#e6d8b8");
        using var big = k.At(V(0, -0.14f, 0), 0, 1.16f);
        var neckAt = V(0, 0.84f, 0.2f);
        FBody(k, V(0, 0.8f, 0), V(0.17f, 0.16f, 0.3f), body, bodyL, 1);
        s.Blob(V(0, 0.72f, 0.03f), V(0.13f, 0.1f, 0.24f), belly, 7, 4, 0, 2);
        using (k.Part(Rg.Neck, neckAt))
        {
            s.Rod(V(0, 0.84f, 0.2f), V(0, 1.0f, 0.36f), 0.11f, 0.085f, body, 6); s.Rod(V(0, 0.98f, 0.34f), V(0, 1.12f, 0.44f), 0.085f, 0.075f, body, 6);
            s.Rod(V(0, 1.12f, 0.4f), V(0, 1.04f, 0.72f), 0.09f, 0.045f, bodyL, 5);
            s.Rod(V(0, 1.04f, 0.45f), V(0, 0.96f, 0.68f), 0.06f, 0.03f, belly, 4);
            foreach (float sx in FlierSides)
            {
                // two pairs of horns, the great pair sweeping back and up
                s.Rod(V(sx * 0.05f, 1.17f, 0.44f), V(sx * 0.12f, 1.28f, 0.28f), 0.035f, 0.025f, horn, 4);
                s.Rod(V(sx * 0.12f, 1.28f, 0.28f), V(sx * 0.15f, 1.4f, 0.2f), 0.025f, 0, horn, 4);
                s.Rod(V(sx * 0.07f, 1.12f, 0.42f), V(sx * 0.17f, 1.12f, 0.3f), 0.022f, 0, horn, 4);
                // the spikes along the jaw
                for (int i = 0; i < 3; i++) s.Rod(V(sx * 0.06f, 1.0f, 0.5f + i * 0.06f), V(sx * 0.1f, 0.95f, 0.47f + i * 0.06f), 0.012f, 0, horn, 3);
                k.G.Blob(V(sx * 0.064f, 1.125f, 0.54f), V(0.02f, 0.02f, 0.025f), Hex("#ff8a1a"), 4, 3, 0, 3);
            }
            for (int i = 0; i < 3; i++) s.Frustum(V(0, 1.14f - i * 0.03f, 0.38f - i * 0.08f), 0.02f, 0, 0.07f, 4, horn);
            k.G.Blob(V(0, 0.98f, 0.77f), V(0.04f, 0.04f, 0.08f), Hex("#ff6a1e"), 5, 3, 0.2f, 4);
        }
        foreach (float sx in FlierSides)
        {
            s.Rod(V(sx * 0.13f, 0.76f, -0.12f), V(sx * 0.21f, 0.6f, -0.04f), 0.07f, 0.045f, body, 5); s.Rod(V(sx * 0.21f, 0.6f, -0.04f), V(sx * 0.21f, 0.53f, 0.08f), 0.045f, 0.02f, body, 4);
            s.Rod(V(sx * 0.12f, 0.76f, 0.17f), V(sx * 0.18f, 0.62f, 0.24f), 0.055f, 0.035f, body, 5); s.Rod(V(sx * 0.18f, 0.62f, 0.24f), V(sx * 0.18f, 0.57f, 0.32f), 0.035f, 0.015f, body, 4);
            FlierSkinWing(k, sx, V(sx * 0.1f, 0.9f, 0.04f), 1.05f, 0.22f, 0.66f, body, team, Pal.Dk(team, 0.85f), 4, 0.035f);
        }
        using (k.Part(Rg.Tail, V(0, 0.8f, -0.22f)))
        {
            s.Rod(V(0, 0.8f, -0.22f), V(0, 0.74f, -0.48f), 0.11f, 0.07f, body, 6); s.Rod(V(0, 0.74f, -0.48f), V(0.07f, 0.64f, -0.7f), 0.07f, 0.045f, body, 5);
            s.Rod(V(0.07f, 0.64f, -0.7f), V(0.2f, 0.6f, -0.86f), 0.045f, 0.012f, body, 5);
            s.Tri2(V(0.2f, 0.6f, -0.86f), V(0.32f, 0.7f, -0.94f), V(0.32f, 0.52f, -0.96f), horn);
        }
        for (int i = 0; i < 6; i++) { float z = -0.5f + i * 0.09f; s.Frustum(V(0, 0.94f - Mathf.Abs(z) * 0.25f, z), 0.03f, 0, 0.1f, 4, horn); }
        FlierSaddle(k, team, V(0, 0.96f, 0.04f), 0.28f, 0.2f, 0.14f);
        FlierRider(k, team, L, V(0, 0.98f, 0.03f), 0.58f, "plume", "lance");
    }

    /// The sea elves' Storm Albatross: a long-winged seabird, white beneath and dark above, a sea elf with a trident.
    static void FlierAlbatross(Kit k, Color team, RaceLook L)
    {
        var s = k.S;
        Color white = Hex("#f4f4f0"), wing = Hex("#4a505c"), wingM = Hex("#5e6672"), prim = Hex("#2a2e36"), beak = Hex("#e8c89a");
        FBody(k, V(0, 0.8f, 0), V(0.13f, 0.12f, 0.3f), white, null, 1);
        FlierBirdHead(k, V(0, 0.84f, 0.26f), V(0, 0.94f, 0.42f), 0.068f, white, white, beak, 0.16f, null, false, 0.25f);
        foreach (float sx in FlierSides)
        {
            FlierFeatherWing(k, sx, V(sx * 0.1f, 0.86f, 0.06f), 1.4f, 0.3f, 0.12f, wing, wingM, prim, 4, false, null, 0.8f);
            s.Rod(V(sx * 0.05f, 0.72f, -0.18f), V(sx * 0.07f, 0.7f, -0.32f), 0.025f, 0.02f, Hex("#c8a8a0"), 4);
            s.Blob(V(sx * 0.07f, 0.7f, -0.34f), V(0.035f, 0.01f, 0.04f), Hex("#c8a8a0"), 4, 3, 0, 6);
        }
        FlierTailFan(k, V(0, 0.8f, -0.28f), 0.16f, 0.08f, white, Hex("#3a3e48"));
        FlierSaddle(k, team, V(0, 0.92f, -0.02f), 0.24f, 0.22f, 0.1f, Pal.Lt(L.metal, 0.2f));
        // a streamer from the saddle's cantle
        s.Rod(V(0, 0.92f, -0.13f), V(0, 1.18f, -0.16f), 0.01f, L.metalD, 3);
        Pennant(k, V(0, 1.18f, -0.16f), team, 0.24f, 0.08f, -1);
        FlierRider(k, team, L, V(0, 0.94f, -0.03f), 0.6f, "helm", "trident");
    }

    /// The Ashari's Roc Rider: a huge sandy-gold bird of prey, a rider veiled and robed in the desert way.
    static void FlierRoc(Kit k, Color team, RaceLook L)
    {
        var s = k.S;
        Color gold = Hex("#d0a050"), goldL = Hex("#e6c27a"), brown = Hex("#8a5a2a"), dark = Hex("#5a3a1c"), head = Hex("#f0e0b8"), beak = Hex("#4a4040");
        using var big = k.At(V(0, -0.1f, 0), 0, 1.12f);
        FBody(k, V(0, 0.8f, 0), V(0.16f, 0.15f, 0.3f), gold, goldL, 1);
        s.Blob(V(0, 0.74f, 0.1f), V(0.12f, 0.1f, 0.18f), goldL, 7, 4, 0.06f, 2);
        FlierBirdHead(k, V(0, 0.88f, 0.24f), V(0, 1.02f, 0.42f), 0.082f, goldL, head, beak, 0.12f, Hex("#ffb02a"), true, 0.55f);
        // a crest of feathers behind the head
        using (k.Part(Rg.Neck, V(0, 0.88f, 0.24f)))
            for (int i = -1; i <= 1; i++) s.Tri2(V(i * 0.03f, 1.06f, 0.38f), V(i * 0.03f, 1.0f, 0.36f), V(i * 0.06f, 1.1f, 0.22f), brown);
        foreach (float sx in FlierSides)
        {
            FlierTalons(k, V(sx * 0.08f, 0.72f, -0.06f), V(sx * 0.1f, 0.58f, -0.14f), 0.035f, Hex("#e8b040"), Pal.Dark);
            FlierFeatherWing(k, sx, V(sx * 0.12f, 0.9f, 0.06f), 1.1f, 0.46f, 0.2f, gold, brown, dark, 6);
        }
        FlierTailFan(k, V(0, 0.8f, -0.28f), 0.32f, 0.16f, brown, dark);
        FlierSaddle(k, team, V(0, 0.95f, -0.02f), 0.28f, 0.24f, 0.14f);
        FlierRider(k, team, L, V(0, 0.97f, -0.03f), 0.6f, "helm", "lance");
    }

    /// The Rimeborn's Frost Owl: a great white owl, round-headed and gold-eyed, a giant-kin rider with an axe.
    static void FlierOwl(Kit k, Color team, RaceLook L)
    {
        var s = k.S;
        Color white = Hex("#eef2f4"), grey = Hex("#c8d2da"), speck = Hex("#6a7884"), beak = Hex("#3a3a40");
        FBody(k, V(0, 0.8f, 0), V(0.18f, 0.17f, 0.26f), white, null, 1);
        for (int i = 0; i < 8; i++) s.Blob(V(((i * 37) % 7 - 3) * 0.035f, 0.92f + (i % 3) * 0.01f, -0.18f + (i * 0.05f) % 0.3f), V(0.02f, 0.008f, 0.02f), speck, 4, 2, 0, i);
        // the round head with its pale face and golden eyes
        using (k.Part(Rg.Neck, V(0, 0.88f, 0.18f)))
        {
            var hc = V(0, 1.0f, 0.28f);
            s.Blob(hc, V(0.13f, 0.12f, 0.12f), white, 8, 5, 0.04f, 2);
            s.Blob(hc + V(0, -0.01f, 0.09f), V(0.11f, 0.095f, 0.04f), Hex("#f8f8f6"), 7, 4, 0, 3);
            foreach (float sx in FlierSides)
            {
                k.G.Blob(hc + V(sx * 0.045f, 0.015f, 0.12f), V(0.03f, 0.03f, 0.015f), Hex("#ffc42a"), 6, 3, 0, 4);
                s.Blob(hc + V(sx * 0.045f, 0.015f, 0.133f), V(0.014f, 0.014f, 0.006f), Pal.Dark, 4, 2, 0, 5);
                s.Tri2(hc + V(sx * 0.06f, 0.09f, 0.02f), hc + V(sx * 0.11f, 0.08f, -0.02f), hc + V(sx * 0.11f, 0.17f, -0.03f), grey);
            }
            s.Rod(hc + V(0, -0.01f, 0.13f), hc + V(0, -0.06f, 0.15f), 0.016f, 0, beak, 4);
        }
        foreach (float sx in FlierSides)
        {
            FlierTalons(k, V(sx * 0.08f, 0.7f, 0.0f), V(sx * 0.1f, 0.58f, -0.06f), 0.04f, white, beak);
            FlierFeatherWing(k, sx, V(sx * 0.14f, 0.9f, 0.04f), 1.0f, 0.5f, 0.18f, white, grey, Hex("#a8b6c2"), 6);
        }
        FlierTailFan(k, V(0, 0.8f, -0.24f), 0.2f, 0.14f, grey, speck);
        FlierSaddle(k, team, V(0, 0.97f, -0.04f), 0.3f, 0.24f, 0.13f);
        FlierRider(k, team, L, V(0, 0.99f, -0.06f), 0.6f, "helm", "axe");
    }

    /// The Barrowed's Bone Vulture: the bones of a great vulture in rags of feather, green fire in its skull and ribs, a dead rider.
    static void FlierBoneVulture(Kit k, Color team, RaceLook L)
    {
        var s = k.S;
        Color bone = Hex("#d8d0b4"), boneD = Hex("#a8a088"), rag = Hex("#3a3438"), ragD = Hex("#2a2428"), green = Hex("#8aff7a");
        // the spine and ribs, a ghost-fire inside
        s.Rod(V(0, 0.9f, -0.28f), V(0, 0.9f, 0.22f), 0.035f, 0.03f, bone, 5);
        for (int i = 0; i < 5; i++)
        {
            float z = -0.14f + i * 0.08f;
            foreach (float sx in FlierSides)
            {
                s.Rod(V(0, 0.9f, z), V(sx * 0.13f, 0.82f, z + 0.02f), 0.016f, 0.014f, bone, 3);
                s.Rod(V(sx * 0.13f, 0.82f, z + 0.02f), V(sx * 0.05f, 0.7f, z + 0.05f), 0.014f, 0.01f, boneD, 3);
            }
        }
        s.Rod(V(0, 0.7f, -0.12f), V(0, 0.68f, 0.24f), 0.025f, boneD, 4);
        k.G.Blob(V(0, 0.8f, 0.04f), V(0.06f, 0.06f, 0.1f), green, 5, 3, 0.2f, 3);
        s.Blob(V(0, 0.86f, -0.28f), V(0.09f, 0.05f, 0.07f), bone, 6, 3, 0.1f, 4);
        // the bare neck and the skull
        using (k.Part(Rg.Neck, V(0, 0.9f, 0.22f)))
        {
            s.Rod(V(0, 0.9f, 0.22f), V(0, 1.0f, 0.3f), 0.025f, bone, 4); s.Rod(V(0, 1.0f, 0.3f), V(0, 1.02f, 0.4f), 0.025f, bone, 4);
            s.Blob(V(0, 0.94f, 0.26f), V(0.07f, 0.05f, 0.05f), ragD, 6, 3, 0.25f, 5);
            var hc = V(0, 1.02f, 0.44f);
            s.Blob(hc, V(0.055f, 0.055f, 0.07f), bone, 6, 4, 0.05f, 6);
            s.Rod(hc + V(0, 0, 0.05f), hc + V(0, -0.03f, 0.2f), 0.035f, 0.012f, bone, 4);
            s.Rod(hc + V(0, -0.03f, 0.2f), hc + V(0, -0.08f, 0.18f), 0.012f, 0, boneD, 3);
            foreach (float sx in FlierSides) k.G.Blob(hc + V(sx * 0.035f, 0.015f, 0.03f), V(0.018f, 0.018f, 0.018f), green, 4, 3, 0, 7);
        }
        foreach (float sx in FlierSides)
        {
            FlierFeatherWing(k, sx, V(sx * 0.1f, 0.9f, 0.04f), 1.1f, 0.44f, 0.22f, rag, ragD, ragD, 6, true, bone);
            s.Rod(V(sx * 0.06f, 0.72f, -0.18f), V(sx * 0.09f, 0.6f, -0.24f), 0.016f, bone, 3);
            s.Rod(V(sx * 0.09f, 0.6f, -0.24f), V(sx * 0.09f, 0.58f, -0.16f), 0.01f, 0, boneD, 3);
        }
        // tail feathers, torn
        using (k.Part(Rg.Tail, V(0, 0.88f, -0.3f)))
            for (int i = -1; i <= 1; i++) s.Tri2(V(i * 0.03f, 0.88f, -0.3f), V(i * 0.03f + 0.04f, 0.88f, -0.3f), V(i * 0.07f, 0.84f, -0.5f - 0.04f * (i & 1)), rag);
        FlierSaddle(k, Pal.Dk(team, 0.85f), V(0, 0.95f, -0.04f), 0.24f, 0.22f, 0.14f, boneD);
        FlierRider(k, team, L, V(0, 0.97f, -0.05f), 0.6f, "helm", "spear");
    }
}
