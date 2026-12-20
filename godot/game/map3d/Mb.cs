// The mesh builder of the 3D map: every model in the game is made of flat-shaded triangles added through this.
using System;
using System.Collections.Generic;
using Godot;

namespace Meridian.Game.Map3D;

/// The parts of a figure that move by themselves (the vertex shader of the figures turns each about its pivot), and the groups
/// they belong to (which lean, bob and crouch as one). Stored per corner: see `Rig`.
public static class Rg
{
    public const int None = 0, LegL = 1, LegR = 2, ArmR = 3, ArmL = 4, Head = 5, Cape = 6, LegFL = 7, LegFR = 8, LegHL = 9, LegHR = 10, Neck = 11, Tail = 12,
        WingL = 13, WingR = 14, Sling = 15, Wheel = 16, Pull = 17, Arrow = 18, OarL = 22, OarR = 23,
        /// (as ArmR and Sling, but gone from the moment of release until the next is ready: a javelin, the stone in the cup)
        ArmAmmo = 20, SlingAmmo = 21;
    public const int Upper = 1, Leg = 2, Beast = 3, Rider = 4, BeastLeg = 5, Flyer = 6, Machine = 7, Ship = 8, Robed = 9;
}
/// What a figure's corners carry besides place, facing and colour, for the shader that moves them: the part and its pivot, the
/// group, its pivot and a length of the figure (leg length: how far a crouch drops). Only figures have one; the rest of the map does not.
public sealed class Rig
{
    public readonly List<Vector2> A = new(), B = new(); public readonly List<float> Cu = new();
    public int part, group; public Vector3 pivot, gpivot; public float size;
    /// For the parts that are pulled (a bowstring): how much of the pull a corner takes, by where it is (in the mesh's space).
    public Func<Vector3, float>? weight;
    /// Above 0: everything added belongs to this group and no part (a figure sitting in a boat does not walk).
    public int locked;
    public void Add(Vector3 at)
    {
        var p = pivot;
        if (weight != null) p *= weight(at);
        A.Add(new Vector2(p.X, p.Y)); B.Add(new Vector2(p.Z, part + 32 * group));
        Cu.Add(gpivot.X); Cu.Add(gpivot.Y); Cu.Add(gpivot.Z); Cu.Add(size);
    }
}

/// Gathers flat-shaded, vertex-coloured triangles. `X` places what is added next; `Fog` dims and greys it (land out of sight);
/// `Glow` makes it shine by itself (stored as alpha 0: the map's shader reads that).
public class MB
{
    public readonly List<Vector3> V, N;
    public readonly List<Color> C;
    /// The surface material of each corner (0: none, the plain painted look; 1.. a layer of the textured moods' texture set, see GrimTex).
    public readonly List<float> M;
    /// Per corner: 1 where it is the open top of a land tile, whose colour the map's shader runs softly into its neighbours' (see Map3DView.TileMaps).
    public readonly List<float> Gd;
    /// Above 0: what is added next is the open top of a land tile.
    public float Ground;
    /// Above 0: what is added next is of this material (unless MatMap matches its colour).
    public int Mat;
    /// While set (a race's figures or town being built in a textured mood): colours near one of these are given its material.
    public static (Color c, int mat)[]? MatMap;
    /// While set: what faces straight up takes this material instead (paving under a tower is not its wall).
    public static Dictionary<int, int>? FloorSwap;
    /// Above 0 (in a textured mood): everything added is of this material, whatever else says (the textured models' own parts).
    public static int Force;
    int MatOf(Color raw)
    {
        if (Force > 0 && Mood.Cur.Textured) return Force;
        if (MatMap == null || !Mood.Cur.Textured) return Mat;
        int best = Mat; float bd = 0.16f;
        foreach (var (c, m) in MatMap)
        {
            // brightness counts for less than hue: darker and lighter shades of a colour are the same stuff
            float lr = raw.R * 0.3f + raw.G * 0.59f + raw.B * 0.11f, lc = c.R * 0.3f + c.G * 0.59f + c.B * 0.11f;
            float dr = (raw.R - lr) - (c.R - lc), dg = (raw.G - lr) - (c.G - lc), db = (raw.B - lr) - (c.B - lc);
            float d = Mathf.Sqrt(dr * dr + dg * dg + db * db) + Mathf.Abs(lr - lc) * 0.9f;
            if (d < bd) { bd = d; best = m; }
        }
        return best;
    }
    public Transform3D X = Transform3D.Identity;
    public float Jit = 0.035f;
    public bool Fog, Glow, Burnt;
    /// What is added is in its final colours already: the mood's general treatment is left off (highlights, plain white models that are tinted later).
    public bool NoGrade;
    /// Above 0: what is added next moves in the wind by this much (stored in the colour's alpha, between the solid 1 and the glowing 0).
    public float Sway;
    /// Set for figures: every corner is tagged with the part of the body it belongs to.
    public Rig? R;
    uint rs = 12345;
    float Rnd() { rs = rs * 1664525u + 1013904223u; return ((rs >> 8) & 0xffff) / 65535f; }

    public MB() { V = new(); N = new(); C = new(); M = new(); Gd = new(); }
    /// A second pen on the same mesh (used for the glowing parts).
    public MB(MB shared, bool glow) { V = shared.V; N = shared.N; C = shared.C; M = shared.M; Gd = shared.Gd; Glow = glow; Jit = 0.02f; }

    public static Color Hex(string h) => new Color(h);
    public static float Hash(int a, int b, int c)
    {
        unchecked { uint h = (uint)(a * 374761393 + b * 668265263 + c * 2147483647); h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xffffff) / (float)0xffffff; }
    }
    /// Land that is known but not in sight: greyer, darker, a little blue (how much of each is the mood's).
    public static Color FogTint(Color c)
    {
        var md = Mood.Cur; float keep = md.VeilKeep, rest = 1 - keep;
        float g = c.R * 0.3f + c.G * 0.59f + c.B * 0.11f;
        return new Color((c.R * keep + g * rest) * md.VeilMul.R + md.VeilAdd.R, (c.G * keep + g * rest) * md.VeilMul.G + md.VeilAdd.G, (c.B * keep + g * rest) * md.VeilMul.B + md.VeilAdd.B, c.A);
    }
    /// Something pillaged: charred.
    public static Color BurntTint(Color c)
    {
        float g = c.R * 0.3f + c.G * 0.59f + c.B * 0.11f;
        return new Color((c.R * 0.35f + g * 0.65f) * 0.5f + 0.2f, (c.G * 0.35f + g * 0.65f) * 0.45f + 0.17f, (c.B * 0.35f + g * 0.65f) * 0.42f + 0.15f, c.A);
    }
    /// The stored form of a colour (part of the way from display to linear values: the look the samples were approved with).
    public static Color Store(Color c) { var l = c.Lerp(c.SrgbToLinear(), 0.6f); l.A = c.A; return l; }
    /// A colour as `Tri` would store it (without its small random shade): the mood's treatment, the veil, the stored form.
    public static Color Stored(Color col, bool fog)
    {
        if (Mood.Cur.Grades) col = Mood.Cur.Grade(col);
        if (fog) col = FogTint(col);
        return Store(new Color(Mathf.Clamp(col.R, 0, 1), Mathf.Clamp(col.G, 0, 1), Mathf.Clamp(col.B, 0, 1), 1));
    }

    public void Tri(Vector3 a, Vector3 b, Vector3 c, Color col, Vector3? outRef = null)
    {
        a = X * a; b = X * b; c = X * c;
        var n = (c - a).Cross(b - a);
        if (n.LengthSquared() < 1e-12f) return;
        n = n.Normalized();
        if (outRef.HasValue)
        {
            var o = X * outRef.Value;
            if (n.Dot((a + b + c) / 3f - o) < 0) { (b, c) = (c, b); n = -n; }
        }
        int mi = Glow ? 0 : MatOf(col);
        if (FloorSwap != null && n.Y > 0.85f && FloorSwap.TryGetValue(mi, out int fl)) mi = fl;
        float mat = mi;
        if (!NoGrade && Mood.Cur.Grades) col = Mood.Cur.Grade(col);
        if (Burnt) col = BurntTint(col);
        if (Fog) col = FogTint(col);
        float j = 1f + Jit * (Rnd() * 2 - 1);
        var cc = Store(new Color(Mathf.Clamp(col.R * j, 0, 1), Mathf.Clamp(col.G * j, 0, 1), Mathf.Clamp(col.B * j, 0, 1), col.A));
        if (Glow) cc.A = 0; else if (Sway > 0) cc.A = 1 - Mathf.Clamp(Sway, 0.03f, 0.9f);
        V.Add(a); V.Add(b); V.Add(c); N.Add(n); N.Add(n); N.Add(n); C.Add(cc); C.Add(cc); C.Add(cc); M.Add(mat); M.Add(mat); M.Add(mat); float gd = Glow ? 0 : Ground; Gd.Add(gd); Gd.Add(gd); Gd.Add(gd);
        if (R != null) { R.Add(a); R.Add(b); R.Add(c); }
    }
    /// A two-sided triangle of cloth: each corner moves in the wind by its own amount (0 where it is held).
    public void Cloth(Vector3 a, Vector3 b, Vector3 c, Color col, float wa, float wb, float wc)
    {
        a = X * a; b = X * b; c = X * c;
        var n = (c - a).Cross(b - a);
        if (n.LengthSquared() < 1e-12f) return;
        n = n.Normalized();
        float mat = MatOf(col);
        if (!NoGrade && Mood.Cur.Grades) col = Mood.Cur.Grade(col);
        if (Burnt) col = BurntTint(col);
        if (Fog) col = FogTint(col);
        var cc = Store(new Color(Mathf.Clamp(col.R, 0, 1), Mathf.Clamp(col.G, 0, 1), Mathf.Clamp(col.B, 0, 1), col.A));
        Color W(float w) => new Color(cc.R, cc.G, cc.B, w <= 0 ? 1 : 1 - Mathf.Clamp(w, 0.03f, 0.9f));
        V.Add(a); V.Add(b); V.Add(c); N.Add(n); N.Add(n); N.Add(n); C.Add(W(wa)); C.Add(W(wb)); C.Add(W(wc));
        V.Add(a); V.Add(c); V.Add(b); N.Add(-n); N.Add(-n); N.Add(-n); C.Add(W(wa)); C.Add(W(wc)); C.Add(W(wb));
        for (int q = 0; q < 6; q++) { M.Add(mat); Gd.Add(0); }
        if (R != null) { R.Add(a); R.Add(b); R.Add(c); R.Add(a); R.Add(c); R.Add(b); }
    }
    /// A flag flying from `top` (the upper end of its hoist) along `fly`, `h` deep; swallow-tailed or square.
    public void Flag(Vector3 top, Vector3 fly, float h, Color col, bool swallow)
    {
        int n = 3; var down = new Vector3(0, -h, 0);
        for (int q = 0; q < n; q++)
        {
            float u0 = q / (float)n, u1 = (q + 1) / (float)n;
            Vector3 a = top + fly * u0, b = top + fly * u1, c = b + down, d = a + down;
            if (swallow && q == n - 1) { var m = top + fly * (u0 + (u1 - u0) * 0.4f) + down * 0.5f; Cloth(a, b, m, col, u0 * 0.8f, u1 * 0.8f, u1 * 0.7f); Cloth(a, m, d, Pal.Dk(col, 0.92f), u0 * 0.8f, u1 * 0.7f, u0 * 0.8f); Cloth(d, m, c, col, u0 * 0.8f, u1 * 0.7f, u1 * 0.8f); }
            else { Cloth(a, b, c, q % 2 == 0 ? col : Pal.Dk(col, 0.93f), u0 * 0.8f, u1 * 0.8f, u1 * 0.8f); Cloth(a, c, d, q % 2 == 0 ? col : Pal.Dk(col, 0.93f), u0 * 0.8f, u1 * 0.8f, u0 * 0.8f); }
        }
    }
    /// A pennant: held along a-b, its point free.
    public void Pennant(Vector3 a, Vector3 b, Vector3 tip, Color col) => Cloth(a, b, tip, col, 0, 0, 0.7f);
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col, Vector3? o = null) { Tri(a, b, c, col, o); Tri(a, c, d, col, o); }
    public void Tri2(Vector3 a, Vector3 b, Vector3 c, Color col) { Tri(a, b, c, col); Tri(a, c, b, col); }
    public void Quad2(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col) { Tri2(a, b, c, col); Tri2(a, c, d, col); }

    public void Box(Vector3 ctr, Vector3 size, Color col, float topX = 1, float topZ = 1, Color? topCol = null, bool bottom = false)
    {
        var h = size / 2;
        Vector3 P(int sx, int sy, int sz) => ctr + new Vector3(sx * h.X * (sy > 0 ? topX : 1), sy * h.Y, sz * h.Z * (sy > 0 ? topZ : 1));
        Quad(P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), P(-1, 1, 1), topCol ?? col, ctr);
        if (bottom) Quad(P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), col, ctr);
        Quad(P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), col, ctr);
        Quad(P(-1, -1, -1), P(1, -1, -1), P(1, 1, -1), P(-1, 1, -1), col, ctr);
        Quad(P(1, -1, -1), P(1, -1, 1), P(1, 1, 1), P(1, 1, -1), col, ctr);
        Quad(P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), col, ctr);
    }
    /// A box standing on a point.
    public void BoxB(Vector3 b, Vector3 size, Color col, float topX = 1, float topZ = 1, Color? topCol = null) => Box(b + new Vector3(0, size.Y / 2, 0), size, col, topX, topZ, topCol);

    /// A cone, cylinder or anything between, standing on `b`. `caps`: 0 none, 1 top only, 2 both (things seen only from above need no underside).
    public void Frustum(Vector3 b, float r0, float r1, float h, int n, Color col, float rot = 0, Color? topCol = null, float sz = 1f, int caps = 1)
    {
        var o = b + new Vector3(0, h / 2, 0);
        for (int k = 0; k < n; k++)
        {
            float a0 = rot + Mathf.Tau * k / n, a1 = rot + Mathf.Tau * (k + 1) / n;
            var d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0) * sz); var d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1) * sz);
            var up = new Vector3(0, h, 0);
            if (r1 <= 0.0001f) Tri(b + d0 * r0, b + d1 * r0, b + up, col, o);
            else if (r0 <= 0.0001f) Tri(b + up + d0 * r1, b + up + d1 * r1, b, col, o);
            else Quad(b + d0 * r0, b + d1 * r0, b + up + d1 * r1, b + up + d0 * r1, col, o);
            if (r1 > 0.0001f && caps >= 1) Tri(b + up, b + up + d0 * r1, b + up + d1 * r1, topCol ?? col, o);
            if (r0 > 0.0001f && caps >= 2) Tri(b, b + d0 * r0, b + d1 * r0, col, o);
        }
    }

    public void Blob(Vector3 c, Vector3 rad, Color col, int seg = 7, int rings = 4, float jit = 0.1f, int seed = 1, Color? topCol = null, bool half = false)
    {
        var pts = new Vector3[rings + 1, seg];
        for (int i = 0; i <= rings; i++)
            for (int j = 0; j < seg; j++)
            {
                float lat = half ? Mathf.Pi / 2 * i / rings : -Mathf.Pi / 2 + Mathf.Pi * i / rings, lon = Mathf.Tau * (j + (i % 2) * 0.5f) / seg;
                var d = new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));
                float r = (i == 0 || i == rings) ? 1f : 1f + jit * (Hash(seed, i, j) * 2 - 1);
                if (half && i == 0) r = 1f + jit * (Hash(seed, i, j) * 2 - 1);
                pts[i, j] = c + new Vector3(d.X * rad.X, d.Y * rad.Y, d.Z * rad.Z) * r;
            }
        for (int i = 0; i < rings; i++)
            for (int j = 0; j < seg; j++)
            {
                int j2 = (j + 1) % seg;
                var cc = (topCol.HasValue && i >= rings / 2) ? topCol.Value : col;
                if (i == 0 && !half) Tri(pts[0, 0], pts[1, j], pts[1, j2], cc, c);
                else if (i == rings - 1) Tri(pts[i, j], pts[i, j2], pts[rings, 0], cc, c);
                else { Tri(pts[i, j], pts[i, j2], pts[i + 1, j], cc, c); Tri(pts[i, j2], pts[i + 1, j2], pts[i + 1, j], cc, c); }
            }
    }

    public void Rod(Vector3 a, Vector3 b, float r0, float r1, Color col, int n = 4)
    {
        var dir = (b - a).Normalized();
        var u = dir.Cross(Mathf.Abs(dir.Y) < 0.9f ? Vector3.Up : Vector3.Right).Normalized(); var v = dir.Cross(u);
        var o = (a + b) / 2;
        for (int k = 0; k < n; k++)
        {
            float a0 = Mathf.Tau * (k + 0.5f) / n, a1 = Mathf.Tau * (k + 1.5f) / n;
            var d0 = u * Mathf.Cos(a0) + v * Mathf.Sin(a0); var d1 = u * Mathf.Cos(a1) + v * Mathf.Sin(a1);
            if (r1 <= 0.0001f) Tri(a + d0 * r0, a + d1 * r0, b, col, o); else Quad(a + d0 * r0, a + d1 * r0, b + d1 * r1, b + d0 * r1, col, o);
            Tri(a, a + d0 * r0, a + d1 * r0, col, o);
            if (r1 > 0.0001f) Tri(b, b + d0 * r1, b + d1 * r1, col, o);
        }
    }
    public void Rod(Vector3 a, Vector3 b, float r, Color col, int n = 4) => Rod(a, b, r, r, col, n);

    /// A gable roof, ridge along X.
    public void Gable(Vector3 b, float w, float d, float h, Color col, Color endCol)
    {
        var o = b + new Vector3(0, h * 0.3f, 0);
        Vector3 A = b + new Vector3(-w / 2, 0, -d / 2), B = b + new Vector3(w / 2, 0, -d / 2), Cc = b + new Vector3(w / 2, 0, d / 2), D = b + new Vector3(-w / 2, 0, d / 2);
        Vector3 R0 = b + new Vector3(-w / 2, h, 0), R1 = b + new Vector3(w / 2, h, 0);
        Quad(A, B, R1, R0, col, o); Quad(D, Cc, R1, R0, col, o);
        Tri(A, D, R0, endCol, o); Tri(B, Cc, R1, endCol, o);
    }
    /// A flat disc lying on the ground.
    public void Disc(Vector3 c, float r, int n, Color col, float rot = 0, float sz = 1)
    {
        for (int k = 0; k < n; k++)
        {
            float a0 = rot + Mathf.Tau * k / n, a1 = rot + Mathf.Tau * (k + 1) / n;
            Tri(c, c + new Vector3(Mathf.Cos(a0) * r, 0, Mathf.Sin(a0) * r * sz), c + new Vector3(Mathf.Cos(a1) * r, 0, Mathf.Sin(a1) * r * sz), col, c - Vector3.Up);
        }
    }

    public int Triangles => V.Count / 3;
    public ArrayMesh Build()
    {
        var m = new ArrayMesh();
        AddSurface(m);
        return m;
    }
    public bool AddSurface(ArrayMesh m)
    {
        if (V.Count == 0) return false;
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max);
        arr[(int)Mesh.ArrayType.Vertex] = V.ToArray(); arr[(int)Mesh.ArrayType.Normal] = N.ToArray(); arr[(int)Mesh.ArrayType.Color] = C.ToArray();
        bool mats = false; foreach (float f in M) if (f > 0) { mats = true; break; }
        if (R != null && R.A.Count == V.Count)
        {
            // a figure's material rides in UV2.y above its part and group (which stay below 1024)
            var b2 = R.B.ToArray();
            if (mats && M.Count == V.Count) for (int i = 0; i < b2.Length; i++) b2[i].Y += 1024 * M[i];
            arr[(int)Mesh.ArrayType.TexUV] = R.A.ToArray(); arr[(int)Mesh.ArrayType.TexUV2] = b2; arr[(int)Mesh.ArrayType.Custom0] = R.Cu.ToArray();
            m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr, null, null, (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbaFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift));
            return true;
        }
        if (mats && M.Count == V.Count)
        {
            // everything else: the material in UV.x, and a mark in UV.y (so that meshes whose UV means something else are left alone)
            var uv = new Vector2[V.Count]; for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(M[i], -7);
            arr[(int)Mesh.ArrayType.TexUV] = uv;
        }
        bool ground = false; foreach (float f in Gd) if (f > 0) { ground = true; break; }
        if (ground && Gd.Count == V.Count)
        {
            // the open tops of land tiles: a mark in UV2.x
            var uv2 = new Vector2[V.Count]; for (int i = 0; i < uv2.Length; i++) uv2[i] = new Vector2(Gd[i], 0);
            arr[(int)Mesh.ArrayType.TexUV2] = uv2;
        }
        m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr);
        return true;
    }
}

/// Three pens: solid, glowing (the same mesh as solid) and water (a mesh of its own, see-through).
public class Kit
{
    public readonly MB S, G, W = new();
    public Kit() { S = new MB(); G = new MB(S, true); W.Jit = 0.02f; }
    public struct Scope : IDisposable { public Kit K; public Transform3D Old; public void Dispose() { K.S.X = Old; K.G.X = Old; K.W.X = Old; } }
    public Scope Push(Transform3D t) { var s = new Scope { K = this, Old = S.X }; S.X = S.X * t; G.X = S.X; W.X = S.X; return s; }
    public Scope At(Vector3 p, float yawDeg = 0, float scale = 1) => Push(new Transform3D(Basis.FromEuler(new Vector3(0, Mathf.DegToRad(yawDeg), 0)).Scaled(Vector3.One * scale), p));
    public Scope Rot(Vector3 p, float xd, float yd, float zd) => Push(new Transform3D(Basis.FromEuler(new Vector3(Mathf.DegToRad(xd), Mathf.DegToRad(yd), Mathf.DegToRad(zd))), p));
    public Scope Stretch(Vector3 p, Vector3 scale) => Push(new Transform3D(Basis.Identity.Scaled(scale), p));
    /// From here on what is built is a figure that moves: its corners are tagged (see Rig).
    public void Rigged() { S.R = G.R = new Rig(); }
    public struct RigScope : IDisposable
    {
        public Rig? R; public int part, group; public Vector3 pivot, gpivot; public float size; public Func<Vector3, float>? weight; public int locked;
        public void Dispose() { if (R == null) return; R.part = part; R.group = group; R.pivot = pivot; R.gpivot = gpivot; R.size = size; R.weight = weight; R.locked = locked; }
    }
    RigScope Save() { var r = S.R; return r == null ? default : new RigScope { R = r, part = r.part, group = r.group, pivot = r.pivot, gpivot = r.gpivot, size = r.size, weight = r.weight, locked = r.locked }; }
    /// What is added until the scope ends is this part, turning about `pivot` (a point of the figure as it is being built here).
    public RigScope Part(int part, Vector3 pivot)
    {
        var sc = Save(); var r = S.R;
        if (r != null && r.locked == 0) { r.part = part; r.pivot = S.X * pivot; r.weight = null; }
        return sc;
    }
    /// A part that is pulled along `by` (a direction and distance here), each corner by its weight.
    public RigScope Pulled(int part, Vector3 by, Func<Vector3, float>? weight = null)
    {
        var sc = Save(); var r = S.R;
        if (r != null && r.locked == 0) { r.part = part; r.pivot = S.X.Basis * by; r.weight = weight; }
        return sc;
    }
    /// What is added until the scope ends belongs to this group, which moves about `pivot`; `size` is the figure's length for it (see Rg).
    public RigScope Group(int group, Vector3 pivot, float size)
    {
        var sc = Save(); var r = S.R;
        if (r != null && r.locked == 0) { r.group = group; r.gpivot = S.X * pivot; r.size = size * S.X.Basis.Scale.Y; r.part = Rg.None; r.pivot = r.gpivot; r.weight = null; }
        return sc;
    }
    /// Everything added until the scope ends is one rigid thing of this group (whatever its builders say).
    public RigScope Locked(int group, Vector3 pivot, float size)
    {
        var sc = Group(group, pivot, size); var r = S.R;
        if (r != null) r.locked = group;
        return sc;
    }
    /// A point of the figure as it is being built here, in the finished mesh.
    public Vector3 World(Vector3 p) => S.X * p;
    public bool Fog { set { S.Fog = G.Fog = W.Fog = value; } get => S.Fog; }
    /// The material of what is added next (0: by colour, or none).
    public int Mat { set { S.Mat = G.Mat = value; } get => S.Mat; }
    public bool Burnt { set { S.Burnt = G.Burnt = value; } get => S.Burnt; }
    public float Jit { set { S.Jit = value; } }
}

/// The one palette everything is painted from. The first lines are the same in every mood (and take the mood's general treatment
/// when they are used); the rest are the mood's named colours, set whenever the mood changes (in the form the mesh builder wants: `Mood.Raw`).
public static class Pal
{
    static Color H(string h) => new Color(h);
    public static readonly Color Steel = H("#b4bcc8"), DSteel = H("#737b88");
    public static readonly Color Skin = H("#e6b08c"), Fair = H("#f3d2b8"), Leather = H("#6e4527"), Gold = H("#e8b93a"), Ivory = H("#efe6cf"), Cream = H("#f1e7cd");
    public static readonly Color Dark = H("#2a2b33");
    public static Color Wood, DWood, LWood;
    public static Color Grass, Plains, Desert, Tundra, Forest, Hill, HillPlains, HillDesert, HillTundra, Mtn, Marsh,
        Soil, SoilD, SoilDesert, SoilTundra, Sand, Deep, Rock, RockD, Snow, PeakFoot, PeakFootCold, SnowDrift, DeadGrass,
        Road, RoadD, River, RiverBank, Stone, StoneD, RoofT, Wall, Window, WindowLight, TorchFlame, TorchPool,
        Conifer, ConiferSnowy, Broadleaf, Trunk, DeadWood, Cactus, Reed, ReedHead, Bush, MarshRim, MarshPool, MarshGlint,
        Surf, UnknownA, UnknownB, UnknownSide, UnknownSoil, Cloud, CloudTop, CloudTop2, Crow;
    /// The biomes: fixed colours, put through the mood's grading like the rest.
    public static Color Jungle, Glacier, GlacierD, Ice, Ash, AshD, Ember, Basalt, BasaltD, Lava, Blight, BlightD, BlightGlow, Oasis, Palm, Coral, Coral2, Coral3;
    static Pal() => Apply(Mood.Cur);
    public static void Apply(Mood m)
    {
        Color R(Color c) => m.Raw(c);
        Wood = R(m.Wood); DWood = R(m.WoodDark); LWood = R(m.WoodLight);
        Grass = R(m.Grass); Plains = R(m.Plains); Desert = R(m.Desert); Tundra = R(m.Tundra); Forest = R(m.Forest); Hill = R(m.Hill);
        HillPlains = R(m.HillPlains); HillDesert = R(m.HillDesert); HillTundra = R(m.HillTundra); Mtn = R(m.Mountain); Marsh = R(m.Marsh);
        Soil = R(m.Soil); SoilD = R(m.SoilDeep); SoilDesert = R(m.SoilDesert); SoilTundra = R(m.SoilTundra); Sand = R(m.Sand); Deep = R(m.SeaBed);
        Rock = R(m.Rock); RockD = R(m.RockDark); Snow = R(m.Snow); PeakFoot = R(m.PeakFoot); PeakFootCold = R(m.PeakFootCold); SnowDrift = R(m.SnowDrift); DeadGrass = R(m.DeadGrass);
        Road = R(m.Road); RoadD = R(m.RoadDark); River = R(m.River); RiverBank = R(m.RiverBank);
        Stone = R(m.Stone); StoneD = R(m.StoneDark); RoofT = R(m.RoofTile); Wall = R(m.Wall); Window = R(m.Window); WindowLight = R(m.WindowLight);
        TorchFlame = R(m.TorchFlame); TorchPool = R(m.TorchPool);
        Conifer = R(m.Conifer); ConiferSnowy = R(m.ConiferSnowy); Broadleaf = R(m.Broadleaf); Trunk = R(m.Trunk); DeadWood = R(m.DeadWood);
        Cactus = R(m.Cactus); Reed = R(m.Reed); ReedHead = R(m.ReedHead); Bush = R(m.Bush); MarshRim = R(m.MarshRim); MarshPool = R(m.MarshPool); MarshGlint = R(m.MarshGlint);
        Surf = R(m.Surf); UnknownA = R(m.UnknownA); UnknownB = R(m.UnknownB); UnknownSide = R(m.UnknownSide); UnknownSoil = R(m.UnknownSoil);
        Cloud = R(m.Cloud); CloudTop = R(m.CloudTop); CloudTop2 = R(m.CloudTop2); Crow = R(m.Crow);
        Jungle = R(H(m.Textured ? "#33502f" : "#3f7a3a")); Glacier = R(H("#e2eef3")); GlacierD = R(H("#a9c8d6")); Ice = R(H("#f2f8fb"));
        Ash = R(H("#5b5455")); AshD = R(H("#3b3537")); Ember = R(H("#ff6a2a")); Basalt = R(H("#4a3e3b")); BasaltD = R(H("#2e2624")); Lava = R(H("#ff5a1f"));
        Blight = R(H("#6b5a72")); BlightD = R(H("#3f3446")); BlightGlow = R(H("#9be37a")); Oasis = R(H("#3fa3bd")); Palm = R(H("#3f8f45"));
        Coral = R(H("#ef7f6b")); Coral2 = R(H("#f3c27f")); Coral3 = R(H("#d9607f"));
    }
    public static Color Dk(Color c, float f = 0.75f) => new Color(c.R * f, c.G * f, c.B * f, c.A);
    public static Color Lt(Color c, float f = 0.25f) => c.Lerp(Colors.White, f);
    /// A race's colour as paint for a model (the flat interface colours are a little dull under the map's light; each mood has its own way with them).
    public static Color Team(string hex) => Mood.Cur.Raw(Mood.Cur.TeamShown(hex));
}

/// A small repeatable random source, seeded per tile or per thing.
public class Rng
{
    uint s;
    public Rng(int a, int b) { s = (uint)(a * 7919 + b * 104729 + 17); F(); F(); }
    public float F() { s = s * 1664525u + 1013904223u; return ((s >> 8) & 0xffff) / 65535f; }
    public float R(float a, float b) => a + (b - a) * F();
    public int I(int n) => (int)(F() * n * 0.9999f);
}
