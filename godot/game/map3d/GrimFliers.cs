// The fliers in the textured (grim) mood: the same beasts and riders, life-like. Wings of single feathers (coverts, secondaries,
// fanned primaries) or of knuckled bone and sagging skin; lofted bodies; hooked beaks with a cere and a brow; scaled talons; a
// tooled saddle and a hanging caparison; the rider in the lofted body and jointed arms of the grim figures. Every part keeps the
// rig scope of the old one (WingL/WingR at the shoulder, Neck and Tail at their roots, the rider's Head and arms), so the beat,
// the banking and the attacks are unchanged. The beasts' own parts are forced to the skin materials (their painted colours kept,
// with the texture's grain), so a griffon's feathers never pick up a race's leather or cloth by a near colour.
using System;
using Godot;
using Meridian.Core;

namespace Meridian.Game.Map3D;

public static partial class Figures
{
    /// Everything added inside is of this textured material (0: back to the race's colour matching), restored at the end.
    readonly struct ForceMat : IDisposable
    {
        readonly int was;
        public ForceMat(int m) { was = MB.Force; MB.Force = m; }
        public void Dispose() => MB.Force = was;
    }

    /// Which skin each race's flier is made of, in the textured mood (0: the machines, matched by colour as the race's gear is).
    static int FlierSkin(string race) => race switch
    {
        "dwarves" or "halflings" => 0,
        "drakkull" => GrimTex.Redscale,
        "orcs" or "lizardfolk" => GrimTex.Scales,
        _ => GrimTex.Dyed,
    };

    /// A flier's body: a barrel lofted from tail to breast, the breast deep (a keel), where the old one was a lumpy ball.
    static void FBody(Kit k, Vector3 c, Vector3 r, Color col, Color? top = null, int seed = 1)
    {
        if (!GrimFig) { k.S.Blob(c, r, col, 8, 5, 0.04f, seed, top); return; }
        var s = k.S;
        using (k.Rot(c, 90, 0, 0))
        {
            Vector3 At(float z, float dy) => V(0, z, -dy);
            float L = r.Z, X = r.X, Y = r.Y;
            Loft(s, new[] { At(-L * 1.08f, 0.02f * Y), At(-L * 0.8f, 0.03f * Y), At(-L * 0.4f, 0), At(0, -0.04f * Y), At(L * 0.45f, -0.1f * Y), At(L * 0.82f, -0.05f * Y), At(L * 1.04f, 0.1f * Y) },
                new[] { E(X * 0.3f, Y * 0.28f), E(X * 0.72f, Y * 0.7f), E(X * 0.95f, Y * 0.92f), E(X * 1.0f, Y * 1.0f), E(X * 0.98f, Y * 1.08f), E(X * 0.8f, Y * 0.92f), E(X * 0.42f, Y * 0.48f) },
                new[] { Pal.Dk(col, 0.92f), col, col, top ?? col, col, col, Pal.Lt(col, 0.06f) }, 12, 0.025f, seed + 40, true, true, Mathf.Pi / 2);
        }
        // the back's ridge and the shoulders where the wings come out
        foreach (float sx in Sides) s.Blob(c + V(sx * r.X * 0.62f, r.Y * 0.55f, r.Z * 0.22f), V(r.X * 0.42f, r.Y * 0.38f, r.Z * 0.3f), col, 6, 3, 0.02f, seed + 3);
    }

    /// One feather (or a scale of plating): from `a` to `tip`, `w` wide across `side`, tapering to its point.
    static void Feather(MB s, Vector3 a, Vector3 tip, Vector3 side, float w, Color c)
    {
        Vector3 p0 = a - side * w * 0.5f, p1 = a + side * w * 0.5f, m = a.Lerp(tip, 0.7f);
        Vector3 p2 = m + side * w * 0.44f, p3 = m - side * w * 0.44f;
        s.Quad2(p0, p1, p2, p3, c); s.Tri2(p3, p2, tip, c);
    }
    static Color Jit(Color c, int i, int seed, float amt = 0.08f)
    {
        float h = MB.Hash(seed, i, 5) * 2 - 1;
        return h > 0 ? Pal.Lt(c, h * amt) : Pal.Dk(c, 1 + h * amt * 1.4f);
    }

    /// The grim feathered wing: the arm's leading edge, two rows of coverts, the long secondaries along the trailing edge, and the
    /// primaries fanned from the wrist, separate at their tips. `ragged`: half of them gone, the bones bare.
    static void GFeatherWing(Kit k, float sx, Vector3 root, float span, float chord, float lift, Color cover, Color mid, Color prim,
        int nPrim, bool ragged, Color? bone, float primLen)
    {
        var s = k.S;
        Vector3 Q(float x, float y, float z) => root + V(sx * x * span, y * lift, z * chord);
        using var wing = k.Part(sx < 0 ? Rg.WingL : Rg.WingR, root);
        Vector3 R0 = Q(0, 0.1f, 0.3f), E1 = Q(0.4f, 1.0f, 0.22f), W = Q(0.72f, 1.15f, 0.1f);
        Vector3 Arm(float t) => t < 0.55f ? R0.Lerp(E1, t / 0.55f) : E1.Lerp(W, (t - 0.55f) / 0.45f);
        float th = 0.032f * Mathf.Sqrt(span);
        var lead = bone ?? cover;
        // the leading edge: the arm in its sheath of feathers, the wrist's knuckle
        s.Rod(R0, E1, th * 1.4f, th * 1.1f, lead, 6); s.Rod(E1, W, th * 1.1f, th * 0.75f, lead, 6);
        s.Blob(E1, V(th * 1.3f, th * 1.2f, th * 1.3f), lead, 5, 3, 0, 2); s.Blob(W, V(th, th, th), lead, 5, 3, 0, 3);
        var back = V(0, 0, -1);
        int nSec = 10;
        // the secondaries, long, overlapping, along the trailing edge
        for (int i = 0; i < nSec; i++)
        {
            if (ragged && (i % 3 == 1)) continue;
            float t = (i + 0.5f) / nSec;
            var a = Arm(t) + V(0, -0.008f, -0.02f * chord);
            float len = chord * (0.98f - 0.28f * t) * (ragged ? 0.6f + 0.4f * MB.Hash(i, 3, 9) : 1f);
            var tip = a + V(sx * 0.03f * span * t, -0.05f * lift - 0.01f, -len);
            Feather(s, a, tip, V(sx, 0, 0), span * 0.78f / nSec * 1.45f, Jit(ragged ? prim : mid, i, 11));
        }
        // two rows of coverts over their roots
        for (int row = 0; row < 2; row++)
        {
            int n = row == 0 ? 9 : 7; float len = chord * (row == 0 ? 0.55f : 0.32f);
            for (int i = 0; i < n; i++)
            {
                if (ragged && (i + row) % 2 == 1) continue;
                float t = (i + 0.5f) / n * 0.95f;
                var a = Arm(t) + V(0, 0.006f + row * 0.006f, 0.01f);
                var tip = a + V(sx * 0.015f * span, -0.02f * lift + 0.004f, -len * (1 - 0.25f * t));
                Feather(s, a, tip, V(sx, 0, 0), span * 0.8f / n * 1.5f, Jit(row == 0 ? Pal.Lt(cover, 0.04f) : cover, i + row * 20, 12));
            }
        }
        // the primaries, fanned from the wrist, fingered at the tips
        int np = nPrim + 2;
        for (int i = 0; i < np; i++)
        {
            if (ragged && i % 2 == 1) continue;
            float t = i / (np - 1f);
            var b0 = W.Lerp(Arm(0.88f), t * 0.7f) + V(0, 0.002f * i, 0);
            var dir = (Q(Mathf.Lerp(1.0f, 0.8f, t), Mathf.Lerp(1.32f, 1.02f, t), Mathf.Lerp(0.0f, -0.98f, t)) - W);
            float len = primLen * (ragged ? 0.6f + 0.35f * MB.Hash(i, 4, 7) : 1f) * (1.02f - 0.15f * Mathf.Abs(t - 0.35f));
            var tip = b0 + dir * len * 1.15f;
            float w = span * 0.11f * (0.85f + 0.3f * (1 - t));
            Feather(s, b0, tip, (V(-dir.Z * sx, 0, dir.X * sx)).Normalized() * sx, w, Jit(prim, i, 13, 0.1f));
        }
        // the alula, a small thumb of feathers at the wrist
        Feather(s, W + V(0, 0.01f, 0.01f), W + V(sx * 0.1f * span, 0.03f * lift, 0.04f), V(0, 0, 1), 0.03f * span, Pal.Dk(cover, 0.85f));
    }

    /// The grim skin wing: knuckled bones, a thumb claw at the elbow, the skin between the fingers sagging and scalloped,
    /// a hook at each finger's end.
    static void GSkinWing(Kit k, float sx, Vector3 root, float span, float lift, float depth, Color bone, Color m1, Color m2, int fingers, float th)
    {
        var s = k.S; float a = span / 0.98f;
        Vector3 Q(float x, float y, float z) => root + V(sx * x * a, y * lift, z * depth);
        using var wing = k.Part(sx < 0 ? Rg.WingL : Rg.WingR, root);
        Vector3 P0 = Q(0, 0.02f, 0.14f), P1 = Q(0.35f, 1.0f, 0), P2 = Q(0.68f, 0.72f, -0.07f), P4 = Q(0.02f, -0.1f, -0.42f);
        Vector3 F1 = Q(1.0f, 0.2f, -0.18f), C = Q(0.88f, -0.36f, -0.96f), F3 = Q(0.42f, -0.32f, -1.02f);
        var tips = new Vector3[fingers];
        for (int i = 0; i < fingers; i++)
        {
            float t = fingers == 1 ? 0 : i / (fingers - 1f);
            tips[i] = F1 * (1 - t) * (1 - t) + C * 2 * t * (1 - t) + F3 * t * t;
        }
        var claw = Pal.Dk(Pal.Ivory, 0.7f);
        s.Rod(P0, P1, th * 1.5f, th * 1.15f, bone, 6); s.Rod(P1, P2, th * 1.15f, th * 0.85f, bone, 6);
        s.Blob(P1, V(th * 1.4f, th * 1.4f, th * 1.4f), bone, 5, 3, 0.05f, 4); s.Blob(P2, V(th * 1.2f, th * 1.1f, th * 1.2f), bone, 5, 3, 0.05f, 5);
        // the thumb and its hooked claw
        s.Rod(P1, P1 + V(sx * 0.02f, 0.07f, 0.06f), th * 0.7f, th * 0.4f, bone, 4);
        s.Rod(P1 + V(sx * 0.02f, 0.07f, 0.06f), P1 + V(sx * 0.03f, 0.04f, 0.11f), th * 0.4f, 0, claw, 4);
        for (int i = 0; i < fingers; i++)
        {
            var mk = P2.Lerp(tips[i], 0.45f) + V(0, 0.01f, 0);
            s.Rod(P2, mk, th * 0.7f, th * 0.5f, bone, 5); s.Blob(mk, V(th * 0.55f, th * 0.55f, th * 0.55f), bone, 4, 2, 0, 6 + i);
            s.Rod(mk, tips[i], th * 0.5f, th * 0.18f, bone, 4);
            s.Rod(tips[i], tips[i] + (tips[i] - P2).Normalized() * 0.04f + V(0, -0.03f, 0), th * 0.25f, 0, claw, 3);
        }
        // the skin between the fingers: each panel in two strips, sagging below the bones, its trailing edge scalloped in
        void Panel(Vector3 hub, Vector3 ta, Vector3 tb, Color c)
        {
            var sag = V(0, -0.035f * lift - 0.012f, 0);
            var edge = ta.Lerp(tb, 0.5f).Lerp(hub, 0.24f) + sag * 0.5f;
            Vector3 ma = hub.Lerp(ta, 0.5f), mb = hub.Lerp(tb, 0.5f), mm = hub.Lerp(edge, 0.55f) + sag;
            s.Tri2(hub, ma, mm, c); s.Tri2(hub, mm, mb, Pal.Dk(c, 0.94f));
            s.Tri2(ma, ta, edge, Pal.Dk(c, 0.97f)); s.Tri2(ma, edge, mm, c); s.Tri2(mm, edge, mb, Pal.Dk(c, 0.92f)); s.Tri2(mb, edge, tb, c);
        }
        for (int i = 0; i + 1 < fingers; i++) Panel(P2, tips[i], tips[i + 1], i % 2 == 0 ? m1 : m2);
        var last = tips[fingers - 1];
        Panel(P1, P2, last, m2);
        var sc = last.Lerp(P4, 0.5f).Lerp(P0, 0.28f) + V(0, -0.02f, 0);
        s.Tri2(P0, P1, last, m1); s.Tri2(P0, last, sc, Pal.Dk(m1, 0.95f)); s.Tri2(P0, sc, P4, m1);
        // veins: thin ridges fanned through the membrane near the body
        for (int q = 0; q < 2; q++) s.Rod(P1.Lerp(P0, 0.3f + 0.3f * q), last.Lerp(sc, 0.3f + 0.4f * q), th * 0.22f, th * 0.1f, Pal.Dk(m1, 0.75f), 3);
    }

    /// The grim bird's head: a lofted neck of ruffled feathers, a skull with a heavy brow, a hooked beak with its cere and gape.
    static void GBirdHead(Kit k, Vector3 neck0, Vector3 hc, float r, Color neck, Color head, Color beak, float beakLen, Color? eye, bool glow, float hook)
    {
        var s = k.S;
        using var _n = k.Part(Rg.Neck, neck0);
        var top = hc + V(0, -r * 0.35f, -r * 0.35f);
        Loft(s, new[] { neck0 + V(0, -r * 0.2f, -r * 0.1f), neck0.Lerp(top, 0.35f), neck0.Lerp(top, 0.7f), top },
            new[] { E(r * 1.55f, r * 1.5f), E(r * 1.25f, r * 1.25f), E(r * 1.0f, r * 1.05f), E(r * 0.85f, r * 0.9f) }, new[] { Pal.Dk(neck, 0.94f), neck, neck, head }, 10, 0.08f, 51, false);
        // a ruff of hackles where the neck meets the body
        for (int q = 0; q < 8; q++)
        {
            float an = Mathf.Tau * q / 8; var d = V(Mathf.Cos(an), 0, Mathf.Sin(an));
            var a0 = neck0.Lerp(top, 0.25f) + d * r * 1.25f;
            Feather(s, a0, a0 + d * r * 0.5f + V(0, -r * 0.8f, 0), V(-d.Z, 0, d.X), r * 0.7f, Jit(neck, q, 17));
        }
        s.Blob(hc, V(r * 0.88f, r * 0.92f, r * 1.12f), head, 8, 5, 0.03f, 6);
        // the brow, a shelf over each eye: the fierce look
        foreach (float sx in Sides)
        {
            var e = hc + V(sx * r * 0.66f, r * 0.16f, r * 0.46f);
            (glow ? k.G : s).Blob(e, V(r * 0.2f, r * 0.18f, r * 0.16f), eye ?? Hex("#c88a1a"), 5, 3, 0, 7);
            s.Blob(e + V(sx * r * 0.04f, 0, r * 0.02f), V(r * 0.09f, r * 0.09f, r * 0.06f), Grime, 4, 2, 0, 8);
            s.Box(e + V(-sx * r * 0.02f, r * 0.17f, r * 0.0f), V(r * 0.42f, r * 0.12f, r * 0.42f), Pal.Dk(head, 0.82f), 0.8f, 0.7f);
            // the cheek feathers swept back
            Feather(s, hc + V(sx * r * 0.72f, -r * 0.2f, r * 0.2f), hc + V(sx * r * 0.82f, -r * 0.15f, -r * 0.7f), V(0, 1, 0), r * 0.5f, Pal.Dk(head, 0.9f));
        }
        // the beak: the cere at its root, the upper mandible hooked over the lower
        Vector3 b0 = hc + V(0, -r * 0.08f, r * 0.82f), b1 = hc + V(0, -r * 0.22f, r * 0.8f + beakLen);
        s.Rod(b0 + V(0, 0, -r * 0.08f), b0 + V(0, 0, r * 0.08f), r * 0.52f, r * 0.5f, Pal.Lt(beak, 0.12f), 7);
        Loft(s, new[] { b0, b0.Lerp(b1, 0.35f) + V(0, r * 0.06f, 0), b0.Lerp(b1, 0.7f) + V(0, r * 0.04f, 0), b1 },
            new[] { E(r * 0.42f, r * 0.42f), E(r * 0.34f, r * 0.34f), E(r * 0.24f, r * 0.24f), E(r * 0.12f, r * 0.12f) }, new[] { beak }, 8, 0, 52, true, false, 0);
        if (hook > 0) s.Rod(b1, b1 + V(0, -r * hook * 1.1f, -r * 0.05f), r * 0.14f, r * 0.02f, Pal.Dk(beak, 0.8f), 5);
        s.Rod(b0 + V(0, -r * 0.3f, -r * 0.02f), b1 + V(0, -r * 0.22f, -beakLen * 0.18f), r * 0.3f, r * 0.1f, Pal.Dk(beak, 0.82f), 5);
        s.Rod(b0 + V(0, -r * 0.18f, 0), b0.Lerp(b1, 0.55f) + V(0, -r * 0.2f, 0), r * 0.05f, Grime, 3);
        foreach (float sx in Sides) s.Blob(b0 + V(sx * r * 0.14f, r * 0.05f, r * 0.1f), V(r * 0.05f, r * 0.04f, r * 0.06f), Grime, 4, 2, 0, 9);
    }

    /// The grim talons: a feathered thigh, the scaled shank, three jointed toes forward and one back, hooked claws.
    static void GTalons(Kit k, Vector3 hip, Vector3 foot, float r, Color leg, Color claw)
    {
        var s = k.S;
        var knee = hip.Lerp(foot, 0.4f);
        s.Blob(hip.Lerp(knee, 0.5f), V(r * 1.6f, r * 2.2f, r * 1.8f), leg, 6, 3, 0.08f, 3);
        s.Rod(knee, foot, r * 0.8f, r * 0.62f, Pal.Dk(leg, 0.9f), 6);
        for (int q = 1; q < 4; q++) s.Frustum(knee.Lerp(foot, q / 4f), r * 0.84f, r * 0.8f, r * 0.2f, 6, Pal.Dk(leg, 0.78f), 0, null, 1, 0);
        for (int i = -1; i <= 1; i++)
        {
            var j = foot + V(i * r * 1.0f, -r * 0.35f, r * 1.1f); var t = foot + V(i * r * 1.4f, -r * 0.9f, r * 2.0f);
            s.Rod(foot, j, r * 0.42f, r * 0.36f, Pal.Dk(leg, 0.85f), 4); s.Rod(j, t, r * 0.36f, r * 0.3f, Pal.Dk(leg, 0.85f), 4);
            s.Rod(t, t + V(i * r * 0.2f, -r * 0.6f, r * 0.35f), r * 0.28f, 0, claw, 4);
        }
        var bk = foot + V(0, -r * 0.4f, -r * 1.2f);
        s.Rod(foot, bk, r * 0.4f, r * 0.32f, Pal.Dk(leg, 0.85f), 4); s.Rod(bk, bk + V(0, -r * 0.55f, -r * 0.2f), r * 0.28f, 0, claw, 4);
    }

    /// The grim tail: single long feathers fanned from the rump, the middle ones longest.
    static void GTailFan(Kit k, Vector3 root, float len, float w, Color c, Color? tip)
    {
        var s = k.S;
        using var _t = k.Part(Rg.Tail, root);
        int n = 9;
        for (int i = 0; i < n; i++)
        {
            float t = i / (n - 1f) * 2 - 1;
            var a = root + V(t * w * 0.3f, 0.004f * (n - Mathf.Abs(i - n / 2)), 0);
            var end = root + V(t * w, -0.03f - 0.01f * Mathf.Abs(t), -len * (1.02f - 0.12f * t * t));
            var side = V(1, 0, -t * 0.4f).Normalized();
            Feather(s, a, end, side, w * 0.36f, Jit(c, i, 19));
            if (tip is Color tc) Feather(s, a.Lerp(end, 0.72f) + V(0, 0.002f, 0), end + V(0, 0.002f, 0), side, w * 0.3f, tc);
        }
        // the coverts over the tail's root
        for (int i = -2; i <= 2; i++) Feather(s, root + V(i * w * 0.12f, 0.02f, 0.06f), root + V(i * w * 0.2f, 0.01f, -len * 0.4f), V(1, 0, 0), w * 0.28f, Pal.Dk(c, 0.9f));
    }

    /// The grim saddle: a seat with a high pommel and cantle, girth and breast straps, stirrups, and a caparison in the owner's
    /// colour hanging down both flanks with a fringed hem (the leather and the cloth are the race's own stuff).
    static void GSaddle(Kit k, Color team, Vector3 at, float w, float d, float drop, Color? trim)
    {
        var s = k.S; var lth = Pal.Leather; var lthD = Pal.Dk(Pal.Leather, 0.7f);
        using var _ = new ForceMat(0);
        // the caparison: a cloth over the back, falling in two skirts, its edge in the trim
        foreach (float sx in Sides)
        {
            Vector3 a = at + V(sx * w * 0.48f, 0.01f, d * 0.62f), b = at + V(sx * w * 0.48f, 0.01f, -d * 0.62f);
            Vector3 c = b + V(sx * 0.05f, -drop * 1.35f, -0.02f), e = a + V(sx * 0.05f, -drop * 1.35f, 0.02f);
            s.Quad2(a, b, c, e, team);
            s.Rod(e, c, 0.008f, trim ?? Brass, 4);
            for (int q = 0; q < 6; q++) { var f = e.Lerp(c, (q + 0.5f) / 6); s.Rod(f, f + V(sx * 0.004f, -0.03f, 0), 0.006f, 0.002f, trim ?? Brass, 3); }
        }
        s.Box(at + V(0, 0.005f, 0), V(w * 0.98f, 0.016f, d * 1.24f), team, 1, 1);
        // the seat, its pommel and cantle rising
        s.Box(at + V(0, 0.026f, 0), V(w * 0.62f, 0.028f, d * 0.8f), lth, 0.9f, 0.92f);
        s.Box(at + V(0, 0.05f, d * 0.36f), V(w * 0.42f, 0.05f, 0.03f), lthD, 0.7f, 1);
        s.Box(at + V(0, 0.06f, -d * 0.38f), V(w * 0.56f, 0.07f, 0.03f), lthD, 0.8f, 1);
        // the girth under the belly, the stirrups
        foreach (float sx in Sides)
        {
            s.Rod(at + V(sx * w * 0.5f, 0.0f, 0.02f), at + V(sx * w * 0.6f, -drop * 1.8f, 0.04f), 0.009f, lthD, 3);
            var st = at + V(sx * (w * 0.55f + 0.02f), -drop * 1.05f, 0.05f);
            s.Rod(at + V(sx * w * 0.32f, 0.02f, 0.03f), st, 0.005f, lthD, 3);
            s.Frustum(st + V(0, -0.012f, 0), 0.016f, 0.016f, 0.008f, 6, Pal.DSteel, 0, null, 1, 0);
            // a saddlebag behind the cantle
            s.Blob(at + V(sx * w * 0.36f, -0.02f, -d * 0.56f), V(0.035f, 0.045f, 0.05f), lthD, 6, 3, 0.08f, 3 + (int)(sx + 1));
        }
    }

    /// The rider's body in grim figures' style (lofted torso, tabard in the owner's colour, belt, legs with knee and boot), at the
    /// rider's own frame (y = 0 the seat).
    static void GFlierRiderBody(Kit k, Color team, RaceLook L, float bh, float w, Color arm, bool armoured, Color cloth, bool legs)
    {
        var s = k.S; var ww = w / 0.2f;
        Color trou = L.snout ? L.skin : Pal.Dk(cloth, 0.55f);
        Loft(s, new[] { V(0, 0, -0.01f), V(0, bh * 0.3f, -0.008f), V(0, bh * 0.72f, 0), V(0, bh, -0.005f), V(0, bh + 0.03f, -0.002f) },
            new[] { E(0.11f * ww, 0.08f), E(0.095f * ww, 0.072f), E(0.122f * ww, 0.085f), E(0.11f * ww, 0.07f), E(0.045f, 0.04f) }, new[] { arm }, 10, 0, 61);
        Loft(s, new[] { V(0, -0.06f, -0.01f), V(0, 0.02f, -0.01f) }, new[] { E(0.13f * ww, 0.1f), E(0.112f * ww, 0.082f) }, new[] { armoured ? L.metalD : Pal.Dk(arm, 0.8f) }, 12, 0.05f, 62, false);
        Loft(s, new[] { V(0, 0.005f, -0.01f), V(0, 0.035f, -0.01f) }, new[] { E(0.115f * ww, 0.085f), E(0.112f * ww, 0.083f) }, new[] { Pal.Dk(L.leather, 0.85f) }, 10, 0, 63, false);
        s.Box(V(0, bh * 0.45f, 0.078f), V(0.1f * ww, bh * 0.85f, 0.01f), team, 0.85f, 1);
        s.Rod(V(0, bh, -0.005f), V(0, bh + 0.06f, 0), 0.03f, 0.026f, L.skin, 6);
        if (armoured) foreach (float sx in Sides) for (int q = 0; q < 2; q++)
            s.Blob(V(sx * 0.12f * ww, bh - 0.01f - q * 0.03f, -0.005f), V(0.06f - 0.008f * q, 0.035f, 0.07f), q == 0 ? L.metal : Pal.Dk(L.metal, 0.82f), 7, 3, 0, 1, null, true);
        if (!legs) return;
        foreach (float sx in Sides)
        {
            var hp = V(sx * 0.07f * ww, 0.02f, 0.01f); var knee = V(sx * (w * 0.5f + 0.08f), -0.04f, 0.13f); var ank = knee + V(0, -0.17f, -0.05f);
            s.Rod(hp, knee, 0.048f, 0.038f, armoured ? L.metalD : trou, 6); s.Blob(knee, V(0.04f, 0.04f, 0.04f), armoured ? L.metal : trou, 5, 3, 0, 3);
            s.Rod(knee, ank, 0.036f, 0.03f, L.barefoot ? L.skin : Pal.Dk(L.leather, 0.8f), 6);
            if (!L.barefoot) s.Box(ank + V(0, -0.02f, 0.03f), V(0.05f, 0.04f, 0.1f), Pal.Dk(L.leather, 0.8f), 0.8f, 0.8f);
        }
    }
    /// A rider's arm: jointed in the grim mood, the old rod otherwise.
    static void FArm(Kit k, RaceLook L, Vector3 a, Vector3 b, Color arm, bool armoured)
    {
        if (!GrimFig) { k.S.Rod(a, b, 0.04f, 0.035f, arm); return; }
        GArm(k, a, b, 0.95f, arm, armoured ? L.metalD : Pal.Dk(L.leather, 0.85f), armoured ? L.metalD : L.skin);
    }

    /// Gear each race hangs on its flier in the grim mood (collars, trophies, quivers, pelts), not part of the beast's rig.
    static void GFlierGear(Kit k, Color team, RaceLook L)
    {
        var s = k.S; using var _ = new ForceMat(0);
        var iron = Hex("#4a4a50"); var lth = Pal.Dk(Pal.Leather, 0.75f);
        switch (L.id)
        {
            case "humans":
                // a steel peytral over the griffon's breast, a crest of the owner's colour on it
                s.Blob(V(0, 0.84f, 0.27f), V(0.15f, 0.12f, 0.06f), L.metal, 8, 3, 0, 5, null, false);
                s.Box(V(0, 0.84f, 0.33f), V(0.06f, 0.08f, 0.01f), team, 0.8f, 1);
                break;
            case "elves":
                // a quiver at the saddle's side
                s.Rod(V(0.16f, 0.84f, -0.14f), V(0.2f, 1.06f, -0.2f), 0.028f, 0.03f, L.leather, 6);
                for (int q = 0; q < 4; q++) s.Rod(V(0.19f + q * 0.008f, 1.05f, -0.2f), V(0.2f + q * 0.01f, 1.12f, -0.22f), 0.004f, Pal.Ivory, 3);
                break;
            case "orcs":
                // an iron collar of spikes round the wyvern's neck, skulls hung from the saddle, a chain
                s.Frustum(V(0, 0.86f, 0.22f), 0.1f, 0.095f, 0.04f, 10, iron, 0, null, 1, 1);
                for (int q = 0; q < 6; q++) { float an = Mathf.Tau * q / 6; s.Rod(V(Mathf.Cos(an) * 0.1f, 0.88f, 0.22f + Mathf.Sin(an) * 0.1f), V(Mathf.Cos(an) * 0.16f, 0.9f, 0.22f + Mathf.Sin(an) * 0.16f), 0.012f, 0, iron, 4); }
                foreach (float sx in Sides) { s.Blob(V(sx * 0.17f, 0.8f, -0.08f), V(0.03f, 0.034f, 0.034f), Pal.Ivory, 6, 3, 0.05f, 7); s.Blob(V(sx * 0.17f, 0.8f, -0.05f), V(0.02f, 0.01f, 0.01f), Grime, 4, 2, 0, 8); }
                break;
            case "darkelves":
                // a harness of straps studded with spikes
                foreach (float sx in Sides) s.Rod(V(sx * 0.1f, 0.94f, 0.12f), V(sx * 0.14f, 0.7f, 0.18f), 0.01f, lth, 3);
                for (int q = 0; q < 3; q++) s.Rod(V(0, 0.94f, -0.18f + q * 0.05f), V(0, 1.02f, -0.2f + q * 0.05f), 0.01f, 0, L.metal, 4);
                break;
            case "lizardfolk":
                // bone fetishes and feathers hung from the saddle
                foreach (float sx in Sides) for (int q = 0; q < 2; q++)
                {
                    var p = V(sx * 0.14f, 0.86f, -0.04f - q * 0.07f);
                    s.Rod(p, p + V(0, -0.08f, 0), 0.004f, lth, 3); s.Blob(p + V(0, -0.1f, 0), V(0.015f, 0.02f, 0.015f), Pal.Ivory, 4, 2, 0, q);
                    Feather(s, p + V(0, -0.08f, 0), p + V(sx * 0.02f, -0.16f, 0.01f), V(0, 0, 1), 0.025f, Hex("#c04a2a"));
                }
                break;
            case "drakkull":
                // plates of barding down the neck's root, chains to the saddle
                for (int q = 0; q < 3; q++) s.Blob(V(0, 0.92f + q * 0.03f, 0.24f + q * 0.05f), V(0.1f - q * 0.01f, 0.04f, 0.05f), L.metal, 7, 3, 0, q, null, true);
                foreach (float sx in Sides) s.Rod(V(sx * 0.1f, 0.94f, 0.08f), V(sx * 0.08f, 0.98f, 0.26f), 0.008f, iron, 3);
                break;
            case "seaelves":
                // a net of rope over the shoulders, shells on it
                foreach (float sx in Sides) for (int q = 0; q < 3; q++) s.Rod(V(sx * 0.04f * q, 0.93f, 0.1f), V(sx * (0.12f + 0.03f * q), 0.78f, 0.14f), 0.004f, Hex("#8a7450"), 3);
                foreach (float sx in Sides) s.Blob(V(sx * 0.12f, 0.84f, 0.12f), V(0.02f, 0.02f, 0.01f), Hex("#e8d8c8"), 5, 2, 0, 3);
                break;
            case "ashari":
                // tassels and bells along the caparison
                foreach (float sx in Sides) for (int q = 0; q < 4; q++) { var p = V(sx * 0.2f, 0.78f, 0.1f - q * 0.08f); s.Rod(p, p + V(0, -0.05f, 0), 0.004f, team, 3); s.Blob(p + V(0, -0.06f, 0), V(0.012f, 0.012f, 0.012f), Brass, 4, 2, 0, q); }
                break;
            case "rimeborn":
                // a shaggy pelt thrown over the owl's back behind the rider
                s.Blob(V(0, 0.96f, -0.18f), V(0.17f, 0.04f, 0.12f), Hex("#6a5a48"), 8, 3, 0.2f, 9);
                foreach (float sx in Sides) s.Blob(V(sx * 0.16f, 0.88f, -0.18f), V(0.04f, 0.08f, 0.1f), Hex("#6a5a48"), 6, 3, 0.25f, 10);
                break;
            case "barrowed":
                // chains, and a lantern of green ghost-fire swinging from the saddle
                foreach (float sx in Sides) s.Rod(V(sx * 0.12f, 0.95f, 0.0f), V(sx * 0.14f, 0.74f, 0.08f), 0.007f, iron, 3);
                s.Rod(V(0.14f, 0.94f, -0.14f), V(0.18f, 0.8f, -0.16f), 0.005f, iron, 3);
                s.Frustum(V(0.18f, 0.72f, -0.16f), 0.025f, 0.025f, 0.07f, 6, iron, 0, null, 1, 1);
                k.G.Blob(V(0.18f, 0.755f, -0.16f), V(0.018f, 0.025f, 0.018f), Hex("#8aff7a"), 5, 3, 0, 4);
                break;
        }
    }

    // ---------- the two machines and the drake ----------

    /// The dwarves' gyrocopter in the grim mood: an iron-ribbed timber hull, riveted plates, a soot-black boiler and stack, a
    /// four-bladed rotor, the tail rotor, a heavy gun in the nose.
    static void GGyrocopter(Kit k, Color team, RaceLook L)
    {
        var s = k.S; Color iron = Hex("#4a4a50"), ironD = Hex("#33333a"), wood = Pal.Wood, brass = Hex("#9a7a3a");
        using (k.Rot(V(0, 0.72f, 0.04f), 90, 0, 0))
        {
            Vector3 At(float z, float dy) => V(0, z, -dy);
            Loft(s, new[] { At(-0.36f, 0.03f), At(-0.26f, 0), At(0, -0.01f), At(0.22f, 0), At(0.34f, 0.03f), At(0.4f, 0.04f) },
                new[] { E(0.08f, 0.07f), E(0.17f, 0.13f), E(0.2f, 0.15f), E(0.18f, 0.14f), E(0.12f, 0.1f), E(0.06f, 0.05f) }, new[] { wood }, 12, 0.01f, 71, true, true, Mathf.Pi / 2);
        }
        foreach (float z in new[] { -0.22f, -0.06f, 0.1f, 0.26f }) s.Frustum(V(0, 0.72f - 0.005f, z), 0.2f - Mathf.Abs(z) * 0.18f, 0.2f - Mathf.Abs(z) * 0.18f, 0.025f, 12, iron, 0, null, 0.68f, 0);
        s.Frustum(V(0, 0.79f, 0.04f), 0.2f, 0.2f, 0.035f, 12, team, 0, null, 1.7f, 0);
        // rivets along the bands
        foreach (float sx in Sides) for (int q = 0; q < 5; q++) s.Blob(V(sx * 0.195f, 0.72f, -0.22f + q * 0.12f), V(0.01f, 0.01f, 0.01f), ironD, 4, 2, 0, q);
        // the boiler, its stack sooted, steam rising
        s.Frustum(V(0, 0.76f, -0.18f), 0.11f, 0.11f, 0.22f, 10, ironD);
        foreach (float y in new[] { 0.8f, 0.88f, 0.96f }) s.Frustum(V(0, y, -0.18f), 0.116f, 0.116f, 0.014f, 10, brass, 0, null, 1, 0);
        s.Blob(V(0, 0.98f, -0.18f), V(0.11f, 0.05f, 0.11f), ironD, 8, 3, 0, 2);
        s.Rod(V(0.06f, 0.98f, -0.24f), V(0.07f, 1.16f, -0.26f), 0.03f, 0.034f, Grime, 6);
        s.Blob(V(0.08f, 1.22f, -0.28f), V(0.06f, 0.05f, 0.06f), Hex("#9a9a98"), 6, 3, 0.25f, 3);
        s.Blob(V(0.11f, 1.3f, -0.33f), V(0.045f, 0.04f, 0.045f), Hex("#b8b8b4"), 5, 3, 0.25f, 4);
        // the mast and rotor
        var hub = V(0, 1.3f, -0.04f);
        s.Rod(V(0, 0.96f, -0.06f), hub, 0.028f, iron, 6);
        foreach (float sx in Sides) foreach (float sz in Sides) s.Rod(V(sx * 0.12f, 0.78f, -0.04f + sz * 0.08f), V(0, 1.12f, -0.05f), 0.01f, iron, 3);
        s.Frustum(hub + V(0, -0.02f, 0), 0.05f, 0.04f, 0.05f, 8, brass);
        for (int q = 0; q < 4; q++)
            using (k.At(hub, 20 + q * 90, 1))
            {
                s.Box(V(0.36f, 0.005f, 0), V(0.64f, 0.016f, 0.07f), wood, 1, 0.8f);
                s.Box(V(0.36f, 0.015f, 0.025f), V(0.64f, 0.006f, 0.02f), q % 2 == 0 ? iron : team);
                s.Box(V(0.66f, 0.006f, 0), V(0.06f, 0.02f, 0.08f), iron);
            }
        // the tail boom of timber and iron, its fin, the tail rotor
        s.Rod(V(0, 0.74f, -0.3f), V(0, 0.84f, -0.74f), 0.045f, 0.026f, wood, 6);
        foreach (float t in new[] { 0.3f, 0.6f }) s.Frustum(V(0, 0.74f + 0.1f * t, -0.3f - 0.44f * t), 0.042f - 0.016f * t, 0.042f - 0.016f * t, 0.02f, 6, iron, 0, null, 1, 0);
        s.Quad2(V(0, 0.84f, -0.6f), V(0, 1.04f, -0.74f), V(0, 1.04f, -0.8f), V(0, 0.84f, -0.8f), team);
        s.Rod(V(0, 0.84f, -0.6f), V(0, 1.04f, -0.74f), 0.008f, iron, 3);
        var tr = V(0.04f, 0.88f, -0.78f);
        using (k.Part(Rg.Wheel, tr))
        {
            s.Box(tr, V(0.012f, 0.28f, 0.035f), wood); s.Box(tr, V(0.012f, 0.035f, 0.28f), wood);
            s.Blob(tr + V(0.01f, 0, 0), V(0.022f, 0.025f, 0.025f), iron, 4, 3, 0, 6);
        }
        // the gun in the nose: a banded barrel on a pintle
        var muzzle = V(0, 0.7f, 0.54f);
        s.Rod(V(0, 0.72f, 0.3f), muzzle, 0.05f, 0.04f, ironD, 8);
        foreach (float t in new[] { 0.2f, 0.6f, 0.95f }) s.Frustum(V(0, 0.72f, 0.3f).Lerp(muzzle, t) + V(0, -0.046f, 0), 0.05f, 0.05f, 0.02f, 8, brass, 0, null, 1, 0);
        // the skids
        foreach (float sx in Sides)
        {
            s.Rod(V(sx * 0.16f, 0.54f, -0.26f), V(sx * 0.16f, 0.54f, 0.32f), 0.018f, iron, 5);
            s.Rod(V(sx * 0.16f, 0.54f, 0.32f), V(sx * 0.16f, 0.59f, 0.38f), 0.018f, iron, 5);
            foreach (float z in new[] { -0.14f, 0.2f }) s.Rod(V(sx * 0.16f, 0.54f, z), V(sx * 0.1f, 0.66f, z), 0.014f, iron, 4);
        }
        FlierRider(k, team, L, V(0, 0.78f, 0.08f), 0.6f, "cap", "none", false, false);
        float r = 0.08f * L.head * 0.6f, bh = 0.26f * (0.7f + 0.3f * L.tall) * L.torso * 0.6f;
        foreach (float sx in Sides) s.Frustum(V(sx * r * 0.45f, 0.78f + bh + 0.085f * L.head * 0.6f + r * 0.25f - r * 0.15f, 0.08f + r * 0.78f), r * 0.3f, r * 0.3f, r * 0.3f, 6, brass);
        Shoots(k, 7, "ball", muzzle, false);
    }

    /// The halflings' war balloon in the grim mood: a patched canvas envelope in the owner's colour and undyed gores, a rope net
    /// over it, an iron burner, a wicker basket hung with sandbags and stones.
    static void GBalloon(Kit k, Color team, RaceLook L)
    {
        var s = k.S; Color wicker = Hex("#8a6a40"), rope = Hex("#8a7450"), cream = Hex("#c8bca0");
        const int n = 14; float y0 = 0.98f, H = 0.62f, R = 0.37f;
        float[] us = { 0, 0.1f, 0.22f, 0.36f, 0.5f, 0.62f, 0.74f, 0.85f, 0.93f, 1 };
        float Rad(float u) => u < 0.6f ? 0.07f + (R - 0.07f) * Mathf.Sin(u / 0.6f * Mathf.Pi / 2) : R * Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow((u - 0.6f) / 0.4f, 2)));
        using (new ForceMat(GrimTex.CanvasTeam))
            for (int i = 0; i < n; i++)
            {
                float a0 = Mathf.Tau * i / n, a1 = Mathf.Tau * (i + 1) / n; var col = i % 2 == 0 ? team : cream;
                for (int j = 0; j + 1 < us.Length; j++)
                {
                    float ua = us[j], ub = us[j + 1], ra = Rad(ua), rb = Rad(ub), ya = y0 + H * ua, yb = y0 + H * ub;
                    // a patch here and there, a shade off
                    var c = MB.Hash(i, j, 77) > 0.86f ? Pal.Dk(col, 0.8f) : col;
                    Vector3 p00 = V(Mathf.Cos(a0) * ra, ya, Mathf.Sin(a0) * ra), p01 = V(Mathf.Cos(a1) * ra, ya, Mathf.Sin(a1) * ra);
                    Vector3 p10 = V(Mathf.Cos(a0) * rb, yb, Mathf.Sin(a0) * rb), p11 = V(Mathf.Cos(a1) * rb, yb, Mathf.Sin(a1) * rb);
                    s.Quad2(p00, p01, p11, p10, c);
                }
            }
        // the rope net: lines down the seams and rings round
        for (int i = 0; i < n; i += 2)
        {
            float a = Mathf.Tau * i / n;
            for (int j = 2; j + 1 < us.Length; j++)
            {
                float ua = us[j], ub = us[j + 1];
                s.Rod(V(Mathf.Cos(a) * (Rad(ua) + 0.006f), y0 + H * ua, Mathf.Sin(a) * (Rad(ua) + 0.006f)), V(Mathf.Cos(a) * (Rad(ub) + 0.006f), y0 + H * ub, Mathf.Sin(a) * (Rad(ub) + 0.006f)), 0.005f, rope, 3);
            }
        }
        foreach (float u in new[] { 0.36f, 0.62f }) s.Frustum(V(0, y0 + H * u - 0.006f, 0), Rad(u) + 0.008f, Rad(u) + 0.008f, 0.012f, n, rope, 0, null, 1, 0);
        s.Frustum(V(0, y0 + H - 0.02f, 0), 0.07f, 0.04f, 0.04f, 8, Hex("#4a4a50"));
        // the burner, its flame
        s.Frustum(V(0, 0.84f, 0), 0.05f, 0.065f, 0.07f, 8, Hex("#33333a"));
        k.G.Blob(V(0, 0.95f, 0), V(0.04f, 0.07f, 0.04f), Hex("#ffa63a"), 5, 3, 0.2f, 4);
        // the basket: woven, rimmed in leather, hung with sandbags
        using (new ForceMat(GrimTex.Thatch))
        {
            s.Frustum(V(0, 0.42f, 0), 0.19f, 0.21f, 0.24f, 8, wicker, Mathf.Pi / 8);
            for (int i = 0; i < 4; i++) s.Frustum(V(0, 0.45f + i * 0.05f, 0), 0.2f + i * 0.003f, 0.2f + i * 0.003f, 0.012f, 8, Pal.Dk(wicker, 0.75f), Mathf.Pi / 8, null, 1, 0);
        }
        s.Frustum(V(0, 0.65f, 0), 0.215f, 0.215f, 0.02f, 8, Pal.Leather, Mathf.Pi / 8, null, 1, 0);
        for (int q = 0; q < 4; q++)
        {
            float a = Mathf.Pi / 4 + q * Mathf.Pi / 2;
            s.Rod(V(Mathf.Cos(a) * 0.19f, 0.66f, Mathf.Sin(a) * 0.19f), V(Mathf.Cos(a) * 0.06f, y0 + 0.01f, Mathf.Sin(a) * 0.06f), 0.006f, rope, 3);
            s.Rod(V(Mathf.Cos(a) * 0.21f, 0.6f, Mathf.Sin(a) * 0.21f), V(Mathf.Cos(a) * 0.22f, 0.52f, Mathf.Sin(a) * 0.22f), 0.004f, rope, 3);
            using (new ForceMat(GrimTex.Sackcloth)) s.Blob(V(Mathf.Cos(a) * 0.225f, 0.48f, Mathf.Sin(a) * 0.225f), V(0.03f, 0.04f, 0.03f), Hex("#a89070"), 5, 3, 0.1f, q);
        }
        s.Rod(V(0.14f, 0.66f, -0.14f), V(0.14f, 0.88f, -0.14f), 0.008f, Pal.DWood, 3);
        Pennant(k, V(0.14f, 0.88f, -0.14f), team, 0.16f, 0.07f, 1);
        FlierRider(k, team, L, V(0, 0.54f, 0.03f), 0.62f, "cap", "rock", false, false);
    }

    /// The drake rider in the grim mood: a lofted, scaled drake, horned and spined, skin wings in the owner's colour; the rider
    /// in the race's own guise with a lance.
    static void GDragon(Kit k, Color team, RaceLook L)
    {
        var s = k.S; var body = Hex("#4a4462"); var belly = Hex("#b8a678"); var bodyL = Hex("#625a80"); var horn = Hex("#d8ccb0");
        using var _ = k.At(V(0, 0.08f, 0), 0, 1.0f);
        using var flyer = k.Group(Rg.Flyer, V(0, 0.8f, 0), 0.8f);
        using (new ForceMat(GrimTex.Scales))
        {
            FBody(k, V(0, 0.8f, 0), V(0.16f, 0.15f, 0.28f), body, bodyL);
            FBody(k, V(0, 0.74f, 0.04f), V(0.12f, 0.09f, 0.22f), belly);
            for (int i = 0; i < 6; i++) s.Frustum(V(0, 0.64f + 0.004f * i, -0.16f + i * 0.07f), 0.1f - 0.004f * Mathf.Abs(i - 3), 0.1f, 0.012f, 8, Pal.Dk(belly, 0.85f), 0, null, 1.3f, 0);
            using (k.Part(Rg.Neck, V(0, 0.84f, 0.2f)))
            {
                Loft(s, new[] { V(0, 0.82f, 0.2f), V(0, 0.94f, 0.3f), V(0, 1.04f, 0.38f), V(0, 1.12f, 0.44f) },
                    new[] { E(0.1f, 0.1f), E(0.085f, 0.085f), E(0.07f, 0.07f), E(0.064f, 0.068f) }, new[] { body }, 10, 0.03f, 81, false);
                // the head: a wedge of skull, brow ridges, the jaw open a little, teeth
                s.Blob(V(0, 1.14f, 0.48f), V(0.07f, 0.06f, 0.08f), body, 8, 4, 0.03f, 4);
                s.Rod(V(0, 1.13f, 0.5f), V(0, 1.09f, 0.72f), 0.058f, 0.032f, bodyL, 7);
                s.Rod(V(0, 1.07f, 0.5f), V(0, 1.0f, 0.68f), 0.045f, 0.022f, belly, 6);
                for (int i = 0; i < 4; i++) foreach (float sx in Sides) s.Rod(V(sx * 0.028f, 1.06f, 0.56f + i * 0.04f), V(sx * 0.026f, 1.03f, 0.56f + i * 0.04f), 0.006f, 0, Pal.Ivory, 3);
                foreach (float sx in Sides)
                {
                    s.Rod(V(sx * 0.04f, 1.17f, 0.5f), V(sx * 0.06f, 1.16f, 0.62f), 0.02f, 0.012f, Pal.Dk(body, 0.8f), 4);
                    s.Rod(V(sx * 0.05f, 1.18f, 0.46f), V(sx * 0.11f, 1.3f, 0.32f), 0.026f, 0.018f, horn, 5); s.Rod(V(sx * 0.11f, 1.3f, 0.32f), V(sx * 0.12f, 1.38f, 0.22f), 0.018f, 0, horn, 4);
                    s.Rod(V(sx * 0.06f, 1.1f, 0.46f), V(sx * 0.12f, 1.08f, 0.36f), 0.016f, 0, horn, 4);
                    k.G.Blob(V(sx * 0.05f, 1.15f, 0.56f), V(0.016f, 0.014f, 0.02f), Hex("#ffd23a"), 4, 3, 0, 3);
                }
                for (int i = 0; i < 4; i++) s.Frustum(V(0, 1.12f - i * 0.05f, 0.42f - i * 0.06f), 0.018f, 0, 0.06f, 4, horn);
                k.G.Blob(V(0, 1.01f, 0.76f), V(0.03f, 0.03f, 0.06f), Hex("#ff9a2e"), 5, 3, 0.2f, 4);
            }
            foreach (float sx in Sides)
            {
                // hind legs: a thigh, the hock, a clawed foot; forelegs smaller
                s.Blob(V(sx * 0.14f, 0.74f, -0.12f), V(0.07f, 0.09f, 0.1f), body, 6, 3, 0, 5);
                s.Rod(V(sx * 0.15f, 0.72f, -0.12f), V(sx * 0.21f, 0.6f, -0.06f), 0.06f, 0.04f, body, 6); s.Rod(V(sx * 0.21f, 0.6f, -0.06f), V(sx * 0.21f, 0.52f, 0.06f), 0.04f, 0.024f, body, 5);
                for (int i = -1; i <= 1; i++) s.Rod(V(sx * 0.21f, 0.52f, 0.06f), V(sx * 0.21f + i * 0.025f, 0.5f, 0.12f), 0.012f, 0, horn, 3);
                s.Rod(V(sx * 0.12f, 0.76f, 0.17f), V(sx * 0.18f, 0.64f, 0.24f), 0.048f, 0.032f, body, 6); s.Rod(V(sx * 0.18f, 0.64f, 0.24f), V(sx * 0.18f, 0.58f, 0.32f), 0.032f, 0.018f, body, 5);
            }
            using (k.Part(Rg.Tail, V(0, 0.8f, -0.22f)))
            {
                Loft(s, new[] { V(0, 0.8f, -0.22f), V(0, 0.76f, -0.4f), V(0.03f, 0.7f, -0.56f), V(0.1f, 0.64f, -0.72f), V(0.2f, 0.6f, -0.84f) },
                    new[] { E(0.1f, 0.1f), E(0.08f, 0.08f), E(0.06f, 0.06f), E(0.04f, 0.04f), E(0.015f, 0.015f) }, new[] { body }, 8, 0.02f, 82);
                s.Tri2(V(0.2f, 0.6f, -0.84f), V(0.32f, 0.7f, -0.92f), V(0.3f, 0.52f, -0.94f), team);
                for (int i = 0; i < 4; i++) s.Frustum(V(0.02f * i, 0.84f - i * 0.04f, -0.3f - i * 0.12f), 0.016f, 0, 0.05f, 4, horn);
            }
            for (int i = 0; i < 5; i++) { float z = -0.18f + i * 0.08f; s.Frustum(V(0, 0.93f - Mathf.Abs(z) * 0.2f, z), 0.022f, 0, 0.07f, 4, horn); }
        }
        foreach (float sx in Sides) using (new ForceMat(GrimTex.Scales)) FlierSkinWing(k, sx, V(sx * 0.1f, 0.9f, 0.06f), 1.05f, 0.24f, 0.66f, body, team, Pal.Dk(team, 0.82f), 4, 0.035f);
        GSaddle(k, team, V(0, 0.95f, 0.02f), 0.26f, 0.2f, 0.12f, null);
        FlierRider(k, team, L, V(0, 0.98f, 0.02f), 0.6f, "plume", "lance");
    }
}
