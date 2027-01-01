// Building meshes in code: a colour type, and a builder of flat-shaded triangles that the board draws.
// Written to follow the Godot map's own builder (godot/game/map3d/Mb.cs), so the ground ports over shape for shape:
// a triangle is turned to face away from a point inside the solid it belongs to, when one is given.
using System.Numerics;

namespace Meridian.Fjell;

/// A colour as the art is written: sRGB, 0..1 (the board turns it linear).
public readonly struct Col
{
    public readonly float R, G, B, A;
    public Col(float r, float g, float b, float a = 1) { R = r; G = g; B = b; A = a; }
    public static Col Hex(string h)
    {
        h = h.TrimStart('#');
        uint v = Convert.ToUInt32(h, 16);
        return h.Length == 8 ? new Col(((v >> 24) & 255) / 255f, ((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f)
            : new Col(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f);
    }
    public Col Lerp(Col o, float t) => new(R + (o.R - R) * t, G + (o.G - G) * t, B + (o.B - B) * t, A + (o.A - A) * t);
    public Col Dk(float f = 0.75f) => new(R * f, G * f, B * f, A);
    public Col Lt(float f = 0.25f) => Lerp(new Col(1, 1, 1, A), f);
    public Col Alpha(float a) => new(R, G, B, a);
    public Col Mul(Col o) => new(R * o.R, G * o.G, B * o.B, A * o.A);
    public static readonly Col White = new(1, 1, 1);
    static uint B8(float f) => (uint)Math.Clamp(MathF.Round(f * 255), 0, 255);
    public uint Packed => B8(R) | (B8(G) << 8) | (B8(B) << 16) | (B8(A) << 24);
    /// As a copy's tint, which multiplies the linear colour.
    public (float r, float g, float b) Linear => (MathF.Pow(MathF.Max(R, 0), 2.2f), MathF.Pow(MathF.Max(G, 0), 2.2f), MathF.Pow(MathF.Max(B, 0), 2.2f));
}

/// A small steady run of numbers from a place, so the land looks the same every time it is built.
public sealed class Rng
{
    uint s;
    public Rng(int a, int b) { s = (uint)(a * 7919 + b * 104729 + 17); F(); F(); }
    public float F() { s = s * 1664525u + 1013904223u; return ((s >> 8) & 0xffff) / 65535f; }
    public float R(float a, float b) => a + (b - a) * F();
    public int I(int n) => (int)(F() * n * 0.9999f);
    public static float Hash(int a, int b, int c)
    {
        uint h = (uint)(a * 374761393 + b * 668265263 + c * 2147483647);
        h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
        return (h & 0xffffff) / 16777215f;
    }
}

public sealed class Mb
{
    public readonly List<Vertex> V = new();
    public readonly List<uint> I = new();
    /// Where the next shapes go (points are turned by it before they are kept).
    public Matrix4x4 X = Matrix4x4.Identity;
    /// Light of its own, on the next triangles (0 none).
    public float Glow;
    /// How much each triangle's colour wanders, so flat faces read apart.
    public float Jit = 0.03f;
    uint jit = 12345;
    float Rnd() { jit = jit * 1664525u + 1013904223u; return ((jit >> 8) & 0xffff) / 65535f; }

    public bool Empty => I.Count == 0;
    public void Clear() { V.Clear(); I.Clear(); X = Matrix4x4.Identity; Glow = 0; jit = 12345; }

    Vector3 P(Vector3 p) => Vector3.Transform(p, X);

    /// A triangle. With `outRef` it faces away from that point; without, it faces the side from which a, b, c run clockwise
    /// (as the Godot builder did).
    public void Tri(Vector3 a, Vector3 b, Vector3 c, Col col, Vector3? outRef = null)
    {
        a = P(a); b = P(b); c = P(c);
        var n = Vector3.Cross(c - a, b - a);
        if (n.LengthSquared() < 1e-14f) return;
        n = Vector3.Normalize(n);
        if (outRef is Vector3 o0)
        {
            var o = P(o0);
            if (Vector3.Dot(n, (a + b + c) / 3f - o) < 0) { (b, c) = (c, b); n = -n; }
        }
        float j = 1f + Jit * (Rnd() * 2 - 1);
        uint rgba = new Col(Math.Clamp(col.R * j, 0, 1), Math.Clamp(col.G * j, 0, 1), Math.Clamp(col.B * j, 0, 1), col.A).Packed;
        uint k = (uint)V.Count;
        // the board's front faces run counter-clockwise, so the corners go in as a, c, b
        V.Add(Vx(a, n, rgba)); V.Add(Vx(c, n, rgba)); V.Add(Vx(b, n, rgba));
        I.Add(k); I.Add(k + 1); I.Add(k + 2);
    }
    Vertex Vx(Vector3 p, Vector3 n, uint rgba) => new() { x = p.X, y = p.Y, z = p.Z, nx = n.X, ny = n.Y, nz = n.Z, u = p.X * 0.5f, v = p.Z * 0.5f, rgba = rgba, glow = Glow };

    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Col col, Vector3? o = null) { Tri(a, b, c, col, o); Tri(a, c, d, col, o); }
    public void Tri2(Vector3 a, Vector3 b, Vector3 c, Col col) { Tri(a, b, c, col); Tri(a, c, b, col); }

    public void Box(Vector3 ctr, Vector3 size, Col col, float topX = 1, float topZ = 1, Col? topCol = null, bool bottom = false)
    {
        var h = size / 2; var tc = topCol ?? col;
        Vector3 B(float x, float z) => ctr + new Vector3(x * h.X, -h.Y, z * h.Z);
        Vector3 T(float x, float z) => ctr + new Vector3(x * h.X * topX, h.Y, z * h.Z * topZ);
        Quad(T(-1, -1), T(1, -1), T(1, 1), T(-1, 1), tc, ctr);
        if (bottom) Quad(B(-1, -1), B(1, -1), B(1, 1), B(-1, 1), col, ctr);
        Quad(B(-1, 1), B(1, 1), T(1, 1), T(-1, 1), col, ctr);
        Quad(B(1, -1), B(-1, -1), T(-1, -1), T(1, -1), col, ctr);
        Quad(B(1, 1), B(1, -1), T(1, -1), T(1, 1), col, ctr);
        Quad(B(-1, -1), B(-1, 1), T(-1, 1), T(-1, -1), col, ctr);
    }
    public void BoxB(Vector3 b, Vector3 size, Col col, float topX = 1, float topZ = 1, Col? topCol = null) => Box(b + new Vector3(0, size.Y / 2, 0), size, col, topX, topZ, topCol);

    /// A cone cut short (or a prism, or a cone when r1 is 0), standing on b.
    public void Frustum(Vector3 b, float r0, float r1, float h, int n, Col col, float rot = 0, Col? topCol = null, float sz = 1f, int caps = 1)
    {
        var o = b + new Vector3(0, h * 0.4f, 0);
        for (int k = 0; k < n; k++)
        {
            float a0 = rot + MathF.Tau * k / n, a1 = rot + MathF.Tau * (k + 1) / n;
            var p0 = b + new Vector3(MathF.Cos(a0) * r0, 0, MathF.Sin(a0) * r0 * sz); var p1 = b + new Vector3(MathF.Cos(a1) * r0, 0, MathF.Sin(a1) * r0 * sz);
            var q0 = b + new Vector3(MathF.Cos(a0) * r1, h, MathF.Sin(a0) * r1 * sz); var q1 = b + new Vector3(MathF.Cos(a1) * r1, h, MathF.Sin(a1) * r1 * sz);
            if (r1 > 0.0001f) { Quad(p0, p1, q1, q0, col, o); if (caps > 0) Tri(b + new Vector3(0, h, 0), q0, q1, topCol ?? col, o); }
            else Tri(p0, p1, q0, col, o);
            if (caps > 1) Tri(b, p0, p1, col, o);
        }
    }
    /// A lumpy ball (or its top half), for rocks, bushes, crowns and hills.
    public void Blob(Vector3 c, Vector3 rad, Col col, int seg = 7, int rings = 4, float jit = 0.1f, int seed = 1, Col? topCol = null, bool half = false)
    {
        var g = new Rng(seed, seg * 31 + rings);
        int r0 = half ? rings / 2 : 0;
        var pts = new Vector3[rings + 1, seg];
        for (int r = 0; r <= rings; r++)
            for (int k = 0; k < seg; k++)
            {
                float la = MathF.PI * r / rings - MathF.PI / 2, lo = MathF.Tau * k / seg;
                float w = 1 + (r == 0 || r == rings ? 0 : g.R(-jit, jit));
                pts[r, k] = new Vector3(MathF.Cos(la) * MathF.Cos(lo) * rad.X * w, MathF.Sin(la) * rad.Y * w, MathF.Cos(la) * MathF.Sin(lo) * rad.Z * w);
            }
        for (int r = r0; r < rings; r++)
            for (int k = 0; k < seg; k++)
            {
                int k2 = (k + 1) % seg;
                var cc = topCol is Col tc && r >= rings - 2 ? tc : col;
                Vector3 a = c + pts[r, k], b = c + pts[r, k2], d = c + pts[r + 1, k], e = c + pts[r + 1, k2];
                if (half && r == r0) { a.Y = c.Y; b.Y = c.Y; }
                Quad(a, b, e, d, cc, c);
            }
    }
    public void Rod(Vector3 a, Vector3 b, float r0, float r1, Col col, int n = 4)
    {
        var d = Vector3.Normalize(b - a);
        var side = MathF.Abs(d.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX;
        var u = Vector3.Normalize(Vector3.Cross(d, side)); var w = Vector3.Cross(d, u);
        var mid = (a + b) / 2;
        for (int k = 0; k < n; k++)
        {
            float t0 = MathF.Tau * k / n, t1 = MathF.Tau * (k + 1) / n;
            var o0 = u * MathF.Cos(t0) + w * MathF.Sin(t0); var o1 = u * MathF.Cos(t1) + w * MathF.Sin(t1);
            if (r1 > 0.0001f) Quad(a + o0 * r0, a + o1 * r0, b + o1 * r1, b + o0 * r1, col, mid);
            else Tri(a + o0 * r0, a + o1 * r0, b, col, mid);
        }
    }
    public void Disc(Vector3 c, float r, int n, Col col, float rot = 0, float sz = 1)
    {
        var below = c - new Vector3(0, 1, 0);
        for (int k = 0; k < n; k++)
        {
            float a0 = rot + MathF.Tau * k / n, a1 = rot + MathF.Tau * (k + 1) / n;
            Tri(c, c + new Vector3(MathF.Cos(a0) * r, 0, MathF.Sin(a0) * r * sz), c + new Vector3(MathF.Cos(a1) * r, 0, MathF.Sin(a1) * r * sz), col, below);
        }
    }

    public int Upload(Surface surface = Surface.Solid, float rough = 0.85f) => Empty ? -1 : Eng.AddMesh(V.ToArray(), I.ToArray(), surface: surface, rough: rough);
}
