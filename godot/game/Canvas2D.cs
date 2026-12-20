using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace Meridian.Game;

/// A linear gradient, as `ctx.createLinearGradient`. Coordinates are in the space current when it is used to fill.
public sealed class CanvasGradient
{
    internal double x0, y0, x1, y1;
    internal readonly List<(double t, Color c)> stops = new();
    public void addColorStop(double t, string css) => stops.Add((t, Canvas2D.ParseColor(css)));
    internal Color Sample(double t)
    {
        if (stops.Count == 0) return new Color(0, 0, 0, 0);
        if (t <= stops[0].t) return stops[0].c;
        for (int k = 1; k < stops.Count; k++)
        {
            if (t > stops[k].t) continue;
            var (ta, ca) = stops[k - 1]; var (tb, cb) = stops[k];
            float f = tb > ta ? (float)((t - ta) / (tb - ta)) : 1f;
            // canvas gradients blend premultiplied colours
            float a = ca.A + (cb.A - ca.A) * f;
            if (a <= 0) return new Color(cb.R, cb.G, cb.B, 0);
            float wa = ca.A * (1 - f) / a, wb = cb.A * f / a;
            return new Color(ca.R * wa + cb.R * wb, ca.G * wa + cb.G * wb, ca.B * wa + cb.B * wb, a);
        }
        return stops[^1].c;
    }
}

public sealed class TextMetrics { public double width; }

/// An SVG path (`new Path2D(d)` in the browser), flattened once and reused.
public sealed class Path2D
{
    internal sealed class Sub { public Vector2[] pts = Array.Empty<Vector2>(); public bool closed; }
    internal sealed class Poly { public Vector2[] pts = Array.Empty<Vector2>(); public int[] tris = Array.Empty<int>(); public float sign; }
    internal readonly List<Sub> subs = new();
    List<Poly>? polys;

    public Path2D(string d) { Parse(d); }

    /// The filled shape as simple polygons with their triangles, worked out once.
    internal List<Poly> Polys()
    {
        if (polys != null) return polys;
        polys = new List<Poly>();
        foreach (var sub in subs)
            foreach (var loop in Canvas2D.SimpleLoops(sub.pts, sub.pts.Length, 1e-4f))
            {
                float area = Canvas2D.SignedArea(loop, loop.Length);
                if (Math.Abs(area) < 1e-6f) continue;
                polys.Add(new Poly { pts = loop, tris = Canvas2D.Triangulate(loop), sign = area > 0 ? 1 : -1 });
            }
        return polys;
    }

    // ---- parsing ----
    string src = ""; int at;
    readonly List<Vector2> cur = new();
    void Parse(string d)
    {
        src = d; at = 0;
        double x = 0, y = 0, sx = 0, sy = 0, lcx = 0, lcy = 0;
        char cmd = ' ', prev = ' ';
        while (true)
        {
            SkipSep();
            if (at >= src.Length) break;
            char ch = src[at];
            if (char.IsLetter(ch)) { cmd = ch; at++; }
            else if (cmd == 'M') cmd = 'L';
            else if (cmd == 'm') cmd = 'l';
            else if (cmd == 'z' || cmd == 'Z' || cmd == ' ') { at++; continue; }
            bool rel = char.IsLower(cmd);
            switch (char.ToUpperInvariant(cmd))
            {
                case 'M':
                    End(false);
                    x = Num() + (rel ? x : 0); y = Num() + (rel ? y : 0); sx = x; sy = y;
                    cur.Add(V(x, y));
                    break;
                case 'L': x = Num() + (rel ? x : 0); y = Num() + (rel ? y : 0); Line(x, y, sx, sy); break;
                case 'H': x = Num() + (rel ? x : 0); Line(x, y, sx, sy); break;
                case 'V': y = Num() + (rel ? y : 0); Line(x, y, sx, sy); break;
                case 'C':
                case 'S':
                {
                    double ax, ay;
                    if (char.ToUpperInvariant(cmd) == 'C') { ax = Num() + (rel ? x : 0); ay = Num() + (rel ? y : 0); }
                    else if (prev == 'C' || prev == 'S') { ax = 2 * x - lcx; ay = 2 * y - lcy; }
                    else { ax = x; ay = y; }
                    double bx = Num() + (rel ? x : 0), by = Num() + (rel ? y : 0), ex = Num() + (rel ? x : 0), ey = Num() + (rel ? y : 0);
                    Start(x, y);
                    double len = Math.Sqrt((ax - x) * (ax - x) + (ay - y) * (ay - y)) + Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay)) + Math.Sqrt((ex - bx) * (ex - bx) + (ey - by) * (ey - by));
                    int n = Math.Clamp((int)Math.Ceiling(len / 1.4), 2, 12);
                    for (int k = 1; k <= n; k++)
                    {
                        double t = (double)k / n, u = 1 - t;
                        cur.Add(V(u * u * u * x + 3 * u * u * t * ax + 3 * u * t * t * bx + t * t * t * ex, u * u * u * y + 3 * u * u * t * ay + 3 * u * t * t * by + t * t * t * ey));
                    }
                    lcx = bx; lcy = by; x = ex; y = ey;
                    break;
                }
                case 'Q':
                {
                    double ax = Num() + (rel ? x : 0), ay = Num() + (rel ? y : 0), ex = Num() + (rel ? x : 0), ey = Num() + (rel ? y : 0);
                    Start(x, y);
                    for (int k = 1; k <= 8; k++) { double t = k / 8.0, u = 1 - t; cur.Add(V(u * u * x + 2 * u * t * ax + t * t * ex, u * u * y + 2 * u * t * ay + t * t * ey)); }
                    x = ex; y = ey;
                    break;
                }
                case 'A':
                {
                    double rx = Math.Abs(Num()), ry = Math.Abs(Num()), rot = Num() * Math.PI / 180;
                    bool large = Flag(), sweep = Flag();
                    double ex = Num() + (rel ? x : 0), ey = Num() + (rel ? y : 0);
                    Start(x, y);
                    Arc(x, y, rx, ry, rot, large, sweep, ex, ey);
                    x = ex; y = ey;
                    break;
                }
                case 'Z':
                    End(true); x = sx; y = sy;
                    break;
                default: at++; break;
            }
            prev = char.ToUpperInvariant(cmd);
        }
        End(false);
    }
    static Vector2 V(double x, double y) => new((float)x, (float)y);
    void Start(double x, double y) { if (cur.Count == 0) cur.Add(V(x, y)); }
    void Line(double x, double y, double sx, double sy) { if (cur.Count == 0) cur.Add(V(sx, sy)); cur.Add(V(x, y)); }
    void End(bool closed)
    {
        if (cur.Count > 1) subs.Add(new Sub { pts = cur.ToArray(), closed = closed });
        cur.Clear();
    }
    void Arc(double x0, double y0, double rx, double ry, double phi, bool large, bool sweep, double x1, double y1)
    {
        if (rx == 0 || ry == 0) { cur.Add(V(x1, y1)); return; }
        double cp = Math.Cos(phi), sp = Math.Sin(phi);
        double dx = (x0 - x1) / 2, dy = (y0 - y1) / 2;
        double xp = cp * dx + sp * dy, yp = -sp * dx + cp * dy;
        double l = xp * xp / (rx * rx) + yp * yp / (ry * ry);
        if (l > 1) { double q = Math.Sqrt(l); rx *= q; ry *= q; }
        double num = rx * rx * ry * ry - rx * rx * yp * yp - ry * ry * xp * xp, den = rx * rx * yp * yp + ry * ry * xp * xp;
        double co = den == 0 ? 0 : Math.Sqrt(Math.Max(0, num / den)) * (large == sweep ? -1 : 1);
        double cxp = co * rx * yp / ry, cyp = -co * ry * xp / rx;
        double cx = cp * cxp - sp * cyp + (x0 + x1) / 2, cy = sp * cxp + cp * cyp + (y0 + y1) / 2;
        double a0 = Math.Atan2((yp - cyp) / ry, (xp - cxp) / rx), a1 = Math.Atan2((-yp - cyp) / ry, (-xp - cxp) / rx);
        double da = a1 - a0;
        if (sweep && da < 0) da += 2 * Math.PI; else if (!sweep && da > 0) da -= 2 * Math.PI;
        int n = Math.Clamp((int)Math.Ceiling(Math.Abs(da) * Math.Max(rx, ry) / 1.4), 3, 16);
        for (int k = 1; k <= n; k++)
        {
            double a = a0 + da * k / n, ex = rx * Math.Cos(a), ey = ry * Math.Sin(a);
            cur.Add(k == n ? V(x1, y1) : V(cx + cp * ex - sp * ey, cy + sp * ex + cp * ey));
        }
    }
    void SkipSep() { while (at < src.Length && (src[at] == ' ' || src[at] == ',' || src[at] == '\n' || src[at] == '\t')) at++; }
    bool Flag() { SkipSep(); return at < src.Length && src[at++] == '1'; }
    double Num()
    {
        SkipSep();
        int from = at;
        if (at < src.Length && (src[at] == '-' || src[at] == '+')) at++;
        while (at < src.Length && char.IsDigit(src[at])) at++;
        if (at < src.Length && src[at] == '.') { at++; while (at < src.Length && char.IsDigit(src[at])) at++; }
        if (at == from) { at++; return 0; }
        return double.Parse(src.AsSpan(from, at - from), NumberStyles.Float, CultureInfo.InvariantCulture);
    }
}

/// The part of the browser's canvas 2D API that the map drawing uses, on a Godot CanvasItem.
/// Call `Begin(item)` inside the item's draw, draw as on a canvas, then `End()`.
/// Shapes are gathered into one mesh with soft edges and sent in as few calls as possible; text goes through DrawString.
/// (The arithmetic is written out on plain floats: this is the hot loop of the map.)
public sealed class Canvas2D
{
    struct State
    {
        // the transform: x' = a x + c y + e, y' = b x + d y + f
        public float a, b, c, d, e, f;
        public Color fill, stroke;
        public string fillCss, strokeCss;
        public CanvasGradient? fillGrad;
        public double lineWidth, globalAlpha;
        public string lineCap, lineJoin, font, textAlign, textBaseline;
        public double[] dash;
        public int fontSize, fontWeight; public bool fontSerif;
    }
    sealed class Sub { public Vector2[] p = new Vector2[16]; public int n; public bool closed; }

    CanvasItem? ci;
    Rid rid;
    /// Screen pixels per unit of the item's own space: sets the width of the soft edge.
    public double pixelRatio = 1;
    /// Soft edges on shapes and lines.
    public bool antialias = true;
    /// What was sent to the renderer since Begin, for measuring.
    public int vertexCount, flushCount;
    public ulong flushUsec;

    State st;
    readonly Stack<State> saved = new();
    readonly List<Sub> subs = new();
    readonly List<Sub> pool = new();
    Sub? cur;
    Vector2 startPt; bool hasStart;

    Vector2[] vb = new Vector2[8192];
    Color[] cb = new Color[8192];
    int[] ib = new int[16384];
    int vn, inn;
    const int FLUSH_AT = 60000;

    public Canvas2D() { Reset(); }

    void Reset()
    {
        st = new State
        {
            a = 1, d = 1, fill = Colors.Black, stroke = Colors.Black, fillCss = "#000000", strokeCss = "#000000", lineWidth = 1, globalAlpha = 1,
            lineCap = "butt", lineJoin = "miter", font = "10px sans-serif", textAlign = "start", textBaseline = "alphabetic", dash = Array.Empty<double>(),
            fontSize = 10, fontWeight = 400,
        };
        saved.Clear();
        beginPath();
    }

    public void Begin(CanvasItem item, double pixelRatio = 1)
    {
        ci = item; rid = item.GetCanvasItem();
        this.pixelRatio = pixelRatio > 0 ? pixelRatio : 1;
        vn = inn = 0; vertexCount = flushCount = 0; flushUsec = 0;
        Reset();
    }
    public void End() { Flush(); ci = null; }

    /// Sends the gathered shapes to the renderer. Needed before anything else is drawn on the item between canvas calls.
    public void Flush()
    {
        if (inn > 0 && ci != null)
        {
            ulong t0 = Time.GetTicksUsec();
            RenderingServer.CanvasItemAddTriangleArray(rid, ib.AsSpan(0, inn).ToArray(), vb.AsSpan(0, vn).ToArray(), cb.AsSpan(0, vn).ToArray());
            flushUsec += Time.GetTicksUsec() - t0;
            vertexCount += vn; flushCount++;
        }
        vn = inn = 0;
    }

    // ---------- state ----------
    public string fillStyle { get => st.fillCss; set { if (!ReferenceEquals(value, st.fillCss)) { st.fillCss = value; st.fill = ParseColor(value); } st.fillGrad = null; } }
    public string strokeStyle { get => st.strokeCss; set { if (!ReferenceEquals(value, st.strokeCss)) { st.strokeCss = value; st.stroke = ParseColor(value); } } }
    /// `ctx.fillStyle = gradient`.
    public CanvasGradient? fillGradient { get => st.fillGrad; set => st.fillGrad = value; }
    /// The fill colour as a Godot colour, for colours worked out in code. (`fillStyle` then reads back as "".)
    public Color fillColor { get => st.fill; set { st.fill = value; st.fillGrad = null; st.fillCss = ""; } }
    public Color strokeColor { get => st.stroke; set { st.stroke = value; st.strokeCss = ""; } }
    public double lineWidth { get => st.lineWidth; set { if (value > 0) st.lineWidth = value; } }
    public double globalAlpha { get => st.globalAlpha; set { if (value >= 0 && value <= 1) st.globalAlpha = value; } }
    public string lineCap { get => st.lineCap; set => st.lineCap = value; }
    public string lineJoin { get => st.lineJoin; set => st.lineJoin = value; }
    public string textAlign { get => st.textAlign; set => st.textAlign = value; }
    public string textBaseline { get => st.textBaseline; set => st.textBaseline = value; }
    public void setLineDash(params double[] segments) => st.dash = segments.Length % 2 == 1 ? Concat(segments, segments) : segments;
    static double[] Concat(double[] a, double[] b) { var o = new double[a.Length + b.Length]; a.CopyTo(o, 0); b.CopyTo(o, a.Length); return o; }
    public CanvasGradient createLinearGradient(double x0, double y0, double x1, double y1) => new() { x0 = x0, y0 = y0, x1 = x1, y1 = y1 };

    public void save() => saved.Push(st);
    public void restore() { if (saved.Count > 0) st = saved.Pop(); }
    public void translate(double x, double y)
    {
        st.e += (float)(st.a * x + st.c * y); st.f += (float)(st.b * x + st.d * y);
    }
    public void scale(double x, double y)
    {
        st.a *= (float)x; st.b *= (float)x; st.c *= (float)y; st.d *= (float)y;
    }
    public void rotate(double angle) => transform(Math.Cos(angle), Math.Sin(angle), -Math.Sin(angle), Math.Cos(angle), 0, 0);
    public void setTransform(double a, double b, double c, double d, double e, double f)
    {
        st.a = (float)a; st.b = (float)b; st.c = (float)c; st.d = (float)d; st.e = (float)e; st.f = (float)f;
    }
    public void transform(double a, double b, double c, double d, double e, double f)
    {
        double na = st.a * a + st.c * b, nb = st.b * a + st.d * b, nc = st.a * c + st.c * d, nd = st.b * c + st.d * d, ne = st.a * e + st.c * f + st.e, nf = st.b * e + st.d * f + st.f;
        setTransform(na, nb, nc, nd, ne, nf);
    }
    public Transform2D getTransform() => new(st.a, st.b, st.c, st.d, st.e, st.f);

    // ---------- colours ----------
    static readonly Dictionary<string, Color> colors = new();
    public static Color ParseColor(string css)
    {
        if (colors.TryGetValue(css, out var c)) return c;
        string s = css.Trim();
        try
        {
            if (s.StartsWith('#'))
            {
                string h = s[1..];
                if (h.Length == 3 || h.Length == 4) { var b = new System.Text.StringBuilder(); foreach (char ch in h) b.Append(ch).Append(ch); h = b.ToString(); }
                int v(int k) => int.Parse(h.AsSpan(k, 2), NumberStyles.HexNumber);
                c = new Color(v(0) / 255f, v(2) / 255f, v(4) / 255f, h.Length >= 8 ? v(6) / 255f : 1f);
            }
            else if (s.StartsWith("rgb"))
            {
                var parts = s[(s.IndexOf('(') + 1)..s.LastIndexOf(')')].Split(new[] { ',', ' ', '/' }, StringSplitOptions.RemoveEmptyEntries);
                float f(int k) => float.Parse(parts[k].TrimEnd('%'), CultureInfo.InvariantCulture);
                c = new Color(f(0) / 255f, f(1) / 255f, f(2) / 255f, parts.Length > 3 ? (parts[3].EndsWith('%') ? f(3) / 100f : f(3)) : 1f);
            }
            else if (s == "transparent") c = new Color(0, 0, 0, 0);
            else c = Color.FromString(s, Colors.Black);
        }
        catch (Exception) { c = Colors.Black; }
        if (colors.Count > 4096) colors.Clear();
        colors[css] = c;
        return c;
    }

    // ---------- paths ----------
    Sub NewSub()
    {
        Sub s;
        if (pool.Count > 0) { s = pool[^1]; pool.RemoveAt(pool.Count - 1); } else s = new Sub();
        s.n = 0; s.closed = false;
        subs.Add(s);
        return s;
    }
    static void Push(Sub s, float x, float y)
    {
        if (s.n == s.p.Length) Array.Resize(ref s.p, s.n * 2);
        s.p[s.n].X = x; s.p[s.n].Y = y; s.n++;
    }
    /// The length in the item's space of one unit of the current space (the average over directions).
    double Scale() => Math.Sqrt(Math.Abs((double)st.a * st.d - (double)st.b * st.c));
    float Feather => (float)(1 / pixelRatio);

    public void beginPath()
    {
        for (int k = 0; k < subs.Count; k++) pool.Add(subs[k]);
        subs.Clear(); cur = null; hasStart = false;
    }
    public void moveTo(double x, double y)
    {
        cur = NewSub();
        Push(cur, (float)(st.a * x + st.c * y + st.e), (float)(st.b * x + st.d * y + st.f));
        hasStart = false;
    }
    void LineToDev(float x, float y)
    {
        if (cur == null)
        {
            cur = NewSub();
            if (hasStart) Push(cur, startPt.X, startPt.Y);
            else { Push(cur, x, y); return; }
        }
        Push(cur, x, y);
    }
    public void lineTo(double x, double y) => LineToDev((float)(st.a * x + st.c * y + st.e), (float)(st.b * x + st.d * y + st.f));
    public void closePath()
    {
        if (cur == null || cur.n == 0) return;
        cur.closed = true;
        startPt = cur.p[0]; hasStart = true;
        cur = null;
    }
    public void rect(double x, double y, double w, double h)
    {
        moveTo(x, y); lineTo(x + w, y); lineTo(x + w, y + h); lineTo(x, y + h); closePath();
    }
    public void arc(double x, double y, double r, double a0, double a1, bool ccw = false) => ellipse(x, y, r, r, 0, a0, a1, ccw);
    public void ellipse(double x, double y, double rx, double ry, double rot, double a0, double a1, bool ccw = false)
    {
        double tau = Math.PI * 2, sweep = a1 - a0;
        if (!ccw) { if (sweep >= tau) sweep = tau; else { sweep %= tau; if (sweep < 0) sweep += tau; } }
        else { if (sweep <= -tau) sweep = -tau; else { sweep %= tau; if (sweep > 0) sweep -= tau; } }
        int n = ArcSteps(Math.Max(rx, ry), Math.Abs(sweep), 0.12);
        // step round the ellipse by rotating a vector, rather than a sine and cosine for every point
        double da = sweep / n, cs = Math.Cos(da), sn = Math.Sin(da), ux = Math.Cos(a0), uy = Math.Sin(a0);
        double cr = 1, sr = 0;
        if (rot != 0) { cr = Math.Cos(rot); sr = Math.Sin(rot); }
        for (int k = 0; k <= n; k++)
        {
            double ex = rx * ux, ey = ry * uy;
            double wx = x + cr * ex - sr * ey, wy = y + sr * ex + cr * ey;
            LineToDev((float)(st.a * wx + st.c * wy + st.e), (float)(st.b * wx + st.d * wy + st.f));
            double nx = ux * cs - uy * sn; uy = ux * sn + uy * cs; ux = nx;
        }
    }
    /// How many straight pieces an arc needs to look round at its size on screen.
    int ArcSteps(double r, double sweep, double tolerance)
    {
        double rdev = r * Scale() * pixelRatio;
        double step = rdev <= 0.3 ? 1.6 : 2 * Math.Acos(Math.Max(-1, 1 - tolerance / rdev));
        return Math.Clamp((int)Math.Ceiling(sweep / Math.Max(0.05, step)), 2, 96);
    }
    Vector2 Last(double fx, double fy)
    {
        if (cur != null && cur.n > 0) return cur.p[cur.n - 1];
        if (cur == null && hasStart) { LineToDev(startPt.X, startPt.Y); return startPt; }
        Vector2 p; p.X = (float)(st.a * fx + st.c * fy + st.e); p.Y = (float)(st.b * fx + st.d * fy + st.f);
        LineToDev(p.X, p.Y); return p;
    }
    static double Dist(double ax, double ay, double bx, double by) => Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));
    public void quadraticCurveTo(double cx, double cy, double x, double y)
    {
        Vector2 a = Last(cx, cy);
        double qx = st.a * cx + st.c * cy + st.e, qy = st.b * cx + st.d * cy + st.f, ex = st.a * x + st.c * y + st.e, ey = st.b * x + st.d * y + st.f;
        double len = (Dist(a.X, a.Y, qx, qy) + Dist(qx, qy, ex, ey)) * pixelRatio;
        int n = Math.Clamp((int)Math.Ceiling(len / 3) + 1, 3, 24);
        for (int k = 1; k <= n; k++)
        {
            double t = (double)k / n, u = 1 - t;
            LineToDev((float)(a.X * u * u + qx * 2 * u * t + ex * t * t), (float)(a.Y * u * u + qy * 2 * u * t + ey * t * t));
        }
    }
    public void bezierCurveTo(double c1x, double c1y, double c2x, double c2y, double x, double y)
    {
        Vector2 a = Last(c1x, c1y);
        double px = st.a * c1x + st.c * c1y + st.e, py = st.b * c1x + st.d * c1y + st.f, qx = st.a * c2x + st.c * c2y + st.e, qy = st.b * c2x + st.d * c2y + st.f;
        double ex = st.a * x + st.c * y + st.e, ey = st.b * x + st.d * y + st.f;
        double len = (Dist(a.X, a.Y, px, py) + Dist(px, py, qx, qy) + Dist(qx, qy, ex, ey)) * pixelRatio;
        int n = Math.Clamp((int)Math.Ceiling(len / 3) + 1, 3, 32);
        for (int k = 1; k <= n; k++)
        {
            double t = (double)k / n, u = 1 - t;
            LineToDev((float)(a.X * u * u * u + px * 3 * u * u * t + qx * 3 * u * t * t + ex * t * t * t), (float)(a.Y * u * u * u + py * 3 * u * u * t + qy * 3 * u * t * t + ey * t * t * t));
        }
    }
    public void roundRect(double x, double y, double w, double h, double r) => roundRect(x, y, w, h, r, r, r, r);
    /// Radii in the browser's order: top left, top right, bottom right, bottom left.
    public void roundRect(double x, double y, double w, double h, double[] r)
    {
        if (r.Length == 1) roundRect(x, y, w, h, r[0], r[0], r[0], r[0]);
        else if (r.Length == 2) roundRect(x, y, w, h, r[0], r[1], r[0], r[1]);
        else if (r.Length == 3) roundRect(x, y, w, h, r[0], r[1], r[2], r[1]);
        else roundRect(x, y, w, h, r[0], r[1], r[2], r[3]);
    }
    public void roundRect(double x, double y, double w, double h, double tl, double tr, double br, double bl)
    {
        double k = Math.Min(1, Math.Min(w / Math.Max(1e-9, Math.Max(tl + tr, bl + br)), h / Math.Max(1e-9, Math.Max(tl + bl, tr + br))));
        tl *= k; tr *= k; br *= k; bl *= k;
        const double q = Math.PI / 2;
        moveTo(x + tl, y);
        lineTo(x + w - tr, y); if (tr > 0) ellipse(x + w - tr, y + tr, tr, tr, 0, -q, 0);
        lineTo(x + w, y + h - br); if (br > 0) ellipse(x + w - br, y + h - br, br, br, 0, 0, q);
        lineTo(x + bl, y + h); if (bl > 0) ellipse(x + bl, y + h - bl, bl, bl, 0, q, 2 * q);
        lineTo(x, y + tl); if (tl > 0) ellipse(x + tl, y + tl, tl, tl, 0, 2 * q, 3 * q);
        closePath();
    }

    // ---------- mesh ----------
    void Need(int verts, int indices)
    {
        if (vn + verts > FLUSH_AT) Flush();
        if (vn + verts > vb.Length) { int n = Math.Max(vb.Length * 2, vn + verts); Array.Resize(ref vb, n); Array.Resize(ref cb, n); }
        if (inn + indices > ib.Length) Array.Resize(ref ib, Math.Max(ib.Length * 2, inn + indices));
    }
    void Quad(int a, int b, int c, int d)
    {
        int[] q = ib; int k = inn;
        q[k] = a; q[k + 1] = b; q[k + 2] = c; q[k + 3] = a; q[k + 4] = c; q[k + 5] = d;
        inn = k + 6;
    }

    internal static float SignedArea(Vector2[] p, int n)
    {
        float a = 0;
        for (int i = 0, j = n - 1; i < n; j = i++) a += p[j].X * p[i].Y - p[i].X * p[j].Y;
        return a / 2;
    }
    static bool IsConvex(Vector2[] p, int n)
    {
        int sign = 0;
        float ax = p[n - 2].X, ay = p[n - 2].Y, bx = p[n - 1].X, by = p[n - 1].Y;
        for (int i = 0; i < n; i++)
        {
            float cx = p[i].X, cy = p[i].Y;
            float cr = (bx - ax) * (cy - by) - (by - ay) * (cx - bx);
            if (cr > 1e-7f) { if (sign < 0) return false; sign = 1; }
            else if (cr < -1e-7f) { if (sign > 0) return false; sign = -1; }
            ax = bx; ay = by; bx = cx; by = cy;
        }
        return true;
    }
    /// Splits an outline that touches itself (two circles in one path, say) into loops that do not.
    internal static List<Vector2[]> SimpleLoops(Vector2[] src, int n, float eps)
    {
        var o = new List<Vector2[]>();
        var stack = new List<Vector2>(n);
        float e2 = eps * eps;
        for (int i = 0; i < n; i++)
        {
            var p = src[i];
            if (stack.Count > 0 && stack[^1].DistanceSquaredTo(p) <= e2) continue;
            int hit = -1;
            for (int k = stack.Count - 2; k >= 0; k--) if (stack[k].DistanceSquaredTo(p) <= e2) { hit = k; break; }
            if (hit >= 0)
            {
                if (stack.Count - hit >= 3) o.Add(stack.GetRange(hit, stack.Count - hit).ToArray());
                stack.RemoveRange(hit + 1, stack.Count - hit - 1);
            }
            else stack.Add(p);
        }
        if (stack.Count >= 3) o.Add(stack.ToArray());
        return o;
    }
    /// Triangle indexes for a simple polygon; a plain fan when Godot cannot work one out.
    internal static int[] Triangulate(Vector2[] p)
    {
        int n = p.Length;
        if (n < 3) return Array.Empty<int>();
        if (!IsConvex(p, n))
        {
            int[] t = Geometry2D.TriangulatePolygon(p);
            if (t.Length >= 3) return t;
        }
        var fan = new int[(n - 2) * 3];
        for (int i = 0; i < n - 2; i++) { fan[i * 3] = 0; fan[i * 3 + 1] = i + 1; fan[i * 3 + 2] = i + 2; }
        return fan;
    }

    // the gradient in use, as numbers ready for each corner
    float gia, gib, gic, gid, gie, gif;
    void GradSetup()
    {
        double det = (double)st.a * st.d - (double)st.b * st.c;
        if (Math.Abs(det) < 1e-12) det = 1e-12;
        gia = (float)(st.d / det); gib = (float)(-st.b / det); gic = (float)(-st.c / det); gid = (float)(st.a / det);
        gie = (float)((st.c * (double)st.f - st.d * (double)st.e) / det); gif = (float)((st.b * (double)st.e - st.a * (double)st.f) / det);
    }
    Color GradAt(CanvasGradient g, float x, float y)
    {
        float ux = gia * x + gic * y + gie, uy = gib * x + gid * y + gif;
        double dx = g.x1 - g.x0, dy = g.y1 - g.y0, d2 = dx * dx + dy * dy;
        double t = d2 <= 0 ? 0 : ((ux - g.x0) * dx + (uy - g.y0) * dy) / d2;
        var c = g.Sample(t < 0 ? 0 : t > 1 ? 1 : t);
        c.A *= (float)st.globalAlpha;
        return c;
    }

    /// One simple polygon in the item's space. `tris` may be given when already known (Path2D); otherwise it must be convex.
    void EmitPoly(Vector2[] p, int n, int[]? tris, float sign)
    {
        if (n < 3) return;
        var g = st.fillGrad;
        Color col = st.fill; col.A *= (float)st.globalAlpha;
        if (g == null && col.A <= 0) return;
        if (g != null) GradSetup();
        bool fan = tris == null;
        bool centre = fan && g != null;
        float f = antialias ? Feather * 0.5f : 0;
        Need(2 * n + 1, (fan ? n * 3 : tris!.Length) + n * 6);
        Vector2[] v = vb; Color[] cc = cb;
        int b0 = vn, o0 = b0 + n;
        float ax = p[n - 1].X, ay = p[n - 1].Y, bx = p[0].X, by = p[0].Y;
        float ex = bx - ax, ey = by - ay, el = MathF.Sqrt(ex * ex + ey * ey);
        float n0x = el > 0 ? ey / el * sign : 0, n0y = el > 0 ? -ex / el * sign : 0;
        float sx = 0, sy = 0;
        for (int i = 0; i < n; i++)
        {
            int j = i + 1 == n ? 0 : i + 1;
            float cx = p[j].X, cy = p[j].Y;
            Color c = g != null ? GradAt(g, bx, by) : col;
            if (f > 0)
            {
                ex = cx - bx; ey = cy - by; el = MathF.Sqrt(ex * ex + ey * ey);
                float n1x = el > 0 ? ey / el * sign : 0, n1y = el > 0 ? -ex / el * sign : 0;
                float d = 1 + n0x * n1x + n0y * n1y, mx, my;
                if (d < 0.2f) { mx = (n0x + n1x) * 2.5f; my = (n0y + n1y) * 2.5f; if (d < 1e-4f) { mx += n0x; my += n0y; } }
                else { mx = (n0x + n1x) / d; my = (n0y + n1y) / d; }
                v[b0 + i].X = bx - mx * f; v[b0 + i].Y = by - my * f; cc[b0 + i] = c;
                c.A = 0;
                v[o0 + i].X = bx + mx * f; v[o0 + i].Y = by + my * f; cc[o0 + i] = c;
                n0x = n1x; n0y = n1y;
            }
            else { v[b0 + i].X = bx; v[b0 + i].Y = by; cc[b0 + i] = c; }
            sx += bx; sy += by;
            bx = cx; by = cy;
        }
        vn = f > 0 ? o0 + n : o0;
        int[] q = ib; int k = inn;
        if (fan)
        {
            if (centre)
            {
                int cv = vn++;
                v[cv].X = sx / n; v[cv].Y = sy / n; cc[cv] = GradAt(g!, sx / n, sy / n);
                for (int i = 0; i < n; i++) { q[k++] = cv; q[k++] = b0 + i; q[k++] = b0 + (i + 1 == n ? 0 : i + 1); }
            }
            else for (int i = 1; i < n - 1; i++) { q[k++] = b0; q[k++] = b0 + i; q[k++] = b0 + i + 1; }
        }
        else for (int i = 0; i < tris!.Length; i++) q[k++] = b0 + tris[i];
        if (f > 0)
            for (int i = 0; i < n; i++)
            {
                int j = i + 1 == n ? 0 : i + 1;
                q[k] = b0 + i; q[k + 1] = b0 + j; q[k + 2] = o0 + j; q[k + 3] = b0 + i; q[k + 4] = o0 + j; q[k + 5] = o0 + i;
                k += 6;
            }
        inn = k;
    }
    Vector2[] clean = new Vector2[64];
    static bool Same(in Vector2 a, in Vector2 b, float eps2) { float dx = a.X - b.X, dy = a.Y - b.Y; return dx * dx + dy * dy < eps2; }
    /// Fills one outline given in the item's space.
    void FillOutline(Vector2[] src, int count)
    {
        if (clean.Length < count) clean = new Vector2[count * 2];
        int n = 0;
        for (int i = 0; i < count; i++) { if (n > 0 && Same(clean[n - 1], src[i], 1e-8f)) continue; clean[n++] = src[i]; }
        while (n > 1 && Same(clean[n - 1], clean[0], 1e-8f)) n--;
        if (n < 3) return;
        if (IsConvex(clean, n))
        {
            float area = SignedArea(clean, n);
            if (Math.Abs(area) < 1e-7f) return;
            EmitPoly(clean, n, null, area > 0 ? 1 : -1);
            return;
        }
        foreach (var loop in SimpleLoops(clean, n, 1e-3f))
        {
            float area = SignedArea(loop, loop.Length);
            if (Math.Abs(area) < 1e-7f) continue;
            if (IsConvex(loop, loop.Length)) EmitPoly(loop, loop.Length, null, area > 0 ? 1 : -1);
            else EmitPoly(loop, loop.Length, Triangulate(loop), area > 0 ? 1 : -1);
        }
    }

    public void fill()
    {
        for (int k = 0; k < subs.Count; k++) FillOutline(subs[k].p, subs[k].n);
    }
    public void fill(Path2D path)
    {
        float det = st.a * st.d - st.b * st.c;
        foreach (var poly in path.Polys())
        {
            int n = poly.pts.Length;
            if (clean.Length < n) clean = new Vector2[n * 2];
            for (int i = 0; i < n; i++)
            {
                float x = poly.pts[i].X, y = poly.pts[i].Y;
                clean[i].X = st.a * x + st.c * y + st.e; clean[i].Y = st.b * x + st.d * y + st.f;
            }
            EmitPoly(clean, n, poly.tris, det < 0 ? -poly.sign : poly.sign);
        }
    }
    public void fillRect(double x, double y, double w, double h)
    {
        double x1 = x + w, y1 = y + h;
        clean[0].X = (float)(st.a * x + st.c * y + st.e); clean[0].Y = (float)(st.b * x + st.d * y + st.f);
        clean[1].X = (float)(st.a * x1 + st.c * y + st.e); clean[1].Y = (float)(st.b * x1 + st.d * y + st.f);
        clean[2].X = (float)(st.a * x1 + st.c * y1 + st.e); clean[2].Y = (float)(st.b * x1 + st.d * y1 + st.f);
        clean[3].X = (float)(st.a * x + st.c * y1 + st.e); clean[3].Y = (float)(st.b * x + st.d * y1 + st.f);
        float area = SignedArea(clean, 4);
        if (Math.Abs(area) < 1e-7f) return;
        EmitPoly(clean, 4, null, area > 0 ? 1 : -1);
    }
    readonly Vector2[] rectPts = new Vector2[4];
    public void strokeRect(double x, double y, double w, double h)
    {
        rectPts[0].X = (float)x; rectPts[0].Y = (float)y; rectPts[1].X = (float)(x + w); rectPts[1].Y = (float)y;
        rectPts[2].X = (float)(x + w); rectPts[2].Y = (float)(y + h); rectPts[3].X = (float)x; rectPts[3].Y = (float)(y + h);
        if (st.stroke.A * st.globalAlpha <= 0) return;
        if (up.Length < 8) up = new Vector2[64];
        Array.Copy(rectPts, up, 4);
        StrokeUser(up, 4, true);
    }

    // ---------- strokes ----------
    Vector2[] up = new Vector2[64];
    Vector2[] off = new Vector2[64];
    readonly List<Vector2> piece = new();

    public void stroke()
    {
        if (st.stroke.A * st.globalAlpha <= 0) return;
        GradSetup(); // the inverse of the transform: back to the space the line's width is measured in
        for (int k = 0; k < subs.Count; k++)
        {
            var s = subs[k];
            if (s.n < 2) continue;
            if (up.Length < s.n + 1) up = new Vector2[s.n * 2 + 2];
            int n = 0;
            Vector2[] src = s.p, u = up;
            for (int i = 0; i < s.n; i++)
            {
                float x = src[i].X, y = src[i].Y;
                float ux = gia * x + gic * y + gie, uy = gib * x + gid * y + gif;
                if (n > 0) { float dx = u[n - 1].X - ux, dy = u[n - 1].Y - uy; if (dx * dx + dy * dy < 1e-10f) continue; }
                u[n].X = ux; u[n].Y = uy; n++;
            }
            StrokeUser(up, n, s.closed);
        }
    }
    public void stroke(Path2D path)
    {
        if (st.stroke.A * st.globalAlpha <= 0) return;
        foreach (var s in path.subs)
        {
            int n = s.pts.Length;
            if (up.Length < n + 1) up = new Vector2[n * 2 + 2];
            int m = 0;
            for (int i = 0; i < n; i++) { if (m > 0 && Same(up[m - 1], s.pts[i], 1e-10f)) continue; up[m++] = s.pts[i]; }
            StrokeUser(up, m, s.closed);
        }
    }
    /// Strokes a line given in the current space (so that its width follows the current transform, as on a canvas).
    void StrokeUser(Vector2[] u, int n, bool closed)
    {
        // a ring that was drawn without closePath (a full circle) still joins up
        if (!closed && n > 3 && Same(u[n - 1], u[0], 1e-8f)) closed = true;
        if (closed) while (n > 1 && Same(u[n - 1], u[0], 1e-8f)) n--;
        if (n < 2) return;
        if (st.dash.Length == 0) { StrokeLine(u, n, closed && n > 2); return; }
        // dashes: walk the line, cutting it into pieces
        int total = closed ? n + 1 : n;
        int di = 0; double left = st.dash[0]; bool on = true;
        double sum = 0; foreach (double d in st.dash) sum += d;
        if (sum <= 0) { StrokeLine(u, n, closed && n > 2); return; }
        piece.Clear(); piece.Add(u[0]);
        for (int i = 1; i < total; i++)
        {
            Vector2 a = u[i - 1], b = u[i % n];
            double len = Dist(a.X, a.Y, b.X, b.Y), done = 0;
            while (len - done > left)
            {
                done += left;
                float t = (float)(done / len);
                Vector2 q; q.X = a.X + (b.X - a.X) * t; q.Y = a.Y + (b.Y - a.Y) * t;
                if (on) { piece.Add(q); EmitPiece(); }
                piece.Clear(); piece.Add(q);
                di = (di + 1) % st.dash.Length; left = st.dash[di]; on = !on;
            }
            left -= len - done;
            if (on) piece.Add(b); else { piece.Clear(); piece.Add(b); }
        }
        if (on) EmitPiece();
    }
    Vector2[] pieceBuf = new Vector2[64];
    void EmitPiece()
    {
        if (piece.Count < 2) return;
        if (pieceBuf.Length < piece.Count) pieceBuf = new Vector2[piece.Count * 2];
        piece.CopyTo(pieceBuf);
        StrokeLine(pieceBuf, piece.Count, false);
    }

    void StrokeLine(Vector2[] u, int n, bool closed)
    {
        float hw = (float)(st.lineWidth / 2);
        double wdev = st.lineWidth * Scale() * pixelRatio;
        bool thick = wdev >= 2.2;
        bool round = st.lineJoin == "round", roundCap = st.lineCap == "round";
        Color col = st.stroke; col.A *= (float)st.globalAlpha;
        Color clear = col; clear.A = 0;
        float f = antialias ? Feather * 0.5f : 0;
        if (off.Length < n + 2) off = new Vector2[n * 2 + 2];
        // square and (for hair lines) round ends reach half a width further
        Vector2 first = u[0], last = u[n - 1];
        if (!closed && (st.lineCap == "square" || (roundCap && !thick)))
        {
            float dx = u[1].X - first.X, dy = u[1].Y - first.Y, l = MathF.Sqrt(dx * dx + dy * dy);
            if (l > 0) { u[0].X = first.X - dx / l * hw; u[0].Y = first.Y - dy / l * hw; }
            dx = last.X - u[n - 2].X; dy = last.Y - u[n - 2].Y; l = MathF.Sqrt(dx * dx + dy * dy);
            if (l > 0) { u[n - 1].X = last.X + dx / l * hw; u[n - 1].Y = last.Y + dy / l * hw; }
        }
        float limit = round ? 1.25f : (st.lineJoin == "bevel" ? 1.05f : 10f);
        // the direction of the piece arriving at each point, and of the one leaving it
        float pdx = 0, pdy = 0;
        if (closed) { pdx = u[0].X - u[n - 1].X; pdy = u[0].Y - u[n - 1].Y; float l = MathF.Sqrt(pdx * pdx + pdy * pdy); if (l > 0) { pdx /= l; pdy /= l; } }
        for (int i = 0; i < n; i++)
        {
            bool hasPrev = closed || i > 0, hasNext = closed || i < n - 1;
            float ndx = pdx, ndy = pdy;
            if (hasNext)
            {
                int j = i + 1 == n ? 0 : i + 1;
                ndx = u[j].X - u[i].X; ndy = u[j].Y - u[i].Y;
                float l = MathF.Sqrt(ndx * ndx + ndy * ndy); if (l > 0) { ndx /= l; ndy /= l; }
            }
            if (!hasPrev) { pdx = ndx; pdy = ndy; }
            // normals (y, -x); the join leans along their sum
            float d = 1 + pdy * ndy + pdx * ndx, mx, my;
            if (d < 1e-4f) { mx = ndy; my = -ndx; }
            else
            {
                mx = (pdy + ndy) / d; my = -(pdx + ndx) / d;
                float len = MathF.Sqrt(mx * mx + my * my);
                if (len > limit) { float k = (len > 10f && !round ? 1f : limit) / len; mx *= k; my *= k; }
            }
            off[i].X = mx * hw; off[i].Y = my * hw;
            // a round join on a real corner: a disc fills the outside of the turn
            if (round && thick && hasPrev && hasNext && d < 1.75f) Disc(u[i].X, u[i].Y, hw, 0, Math.PI * 2, col);
            pdx = ndx; pdy = ndy;
        }
        int rows = closed ? n + 1 : n;
        Need(rows * 4 + 8, rows * 18 + 36);
        int b0 = vn;
        Vector2[] v = vb; Color[] cc = cb;
        float ma = st.a, mb = st.b, mc = st.c, md = st.d, me = st.e, mf = st.f;
        int w = b0;
        // a hair line (thinner than the soft edge all along) is one ridge: three corners across instead of four
        bool hair = f > 0 && hw * 1.3f * MathF.Sqrt(ma * ma + mb * mb + mc * mc + md * md) <= f;
        for (int r = 0; r < rows; r++)
        {
            int i = r == n ? 0 : r;
            float ux = u[i].X, uy = u[i].Y, ox = off[i].X, oy = off[i].Y;
            float cx = ma * ux + mc * uy + me, cy = mb * ux + md * uy + mf;
            float hx = ma * ox + mc * oy, hy = mb * ox + md * oy;
            float hd = MathF.Sqrt(hx * hx + hy * hy);
            float nx = hd > 1e-9f ? hx / hd : 0, ny = hd > 1e-9f ? hy / hd : 0;
            Color c = col;
            float inner = hd - f, outer = hd + f;
            if (inner < 0) { inner = 0; c.A = col.A * (2 * hd / (hd + f)); }
            v[w].X = cx + nx * outer; v[w].Y = cy + ny * outer; cc[w] = clear;
            if (hair)
            {
                v[w + 1].X = cx; v[w + 1].Y = cy; cc[w + 1] = c;
                v[w + 2].X = cx - nx * outer; v[w + 2].Y = cy - ny * outer; cc[w + 2] = clear;
                w += 3;
                continue;
            }
            v[w + 1].X = cx + nx * inner; v[w + 1].Y = cy + ny * inner; cc[w + 1] = c;
            v[w + 2].X = cx - nx * inner; v[w + 2].Y = cy - ny * inner; cc[w + 2] = c;
            v[w + 3].X = cx - nx * outer; v[w + 3].Y = cy - ny * outer; cc[w + 3] = clear;
            w += 4;
        }
        vn = w;
        if (hair)
        {
            for (int r = 0; r < rows - 1; r++)
            {
                int a = b0 + r * 3, b = a + 3;
                Quad(a, b, b + 1, a + 1); Quad(a + 1, b + 1, b + 2, a + 2);
            }
            u[0] = first; u[n - 1] = last;
            return;
        }
        for (int r = 0; r < rows - 1; r++)
        {
            int a = b0 + r * 4, b = a + 4;
            Quad(a, b, b + 1, a + 1); Quad(a + 1, b + 1, b + 2, a + 2); Quad(a + 2, b + 2, b + 3, a + 3);
        }
        if (!closed && f > 0 && thick)
        {
            // soften the cut ends
            for (int e = 0; e < 2; e++)
            {
                int a = b0 + (e == 0 ? 0 : (rows - 1) * 4);
                float ux = e == 0 ? u[0].X - u[1].X : u[n - 1].X - u[n - 2].X, uy = e == 0 ? u[0].Y - u[1].Y : u[n - 1].Y - u[n - 2].Y;
                float dx = ma * ux + mc * uy, dy = mb * ux + md * uy, l = MathF.Sqrt(dx * dx + dy * dy);
                if (l <= 0) continue;
                dx = dx / l * 2 * f; dy = dy / l * 2 * f;
                int o = vn;
                for (int k = 0; k < 4; k++) { v[o + k].X = v[a + k].X + dx; v[o + k].Y = v[a + k].Y + dy; cc[o + k] = clear; }
                vn += 4;
                Quad(a, o, o + 1, a + 1); Quad(a + 1, o + 1, o + 2, a + 2); Quad(a + 2, o + 2, o + 3, a + 3);
            }
        }
        if (!closed && thick && roundCap)
        {
            double a0 = Math.Atan2(u[0].Y - u[1].Y, u[0].X - u[1].X), a1 = Math.Atan2(u[n - 1].Y - u[n - 2].Y, u[n - 1].X - u[n - 2].X);
            Disc(u[0].X, u[0].Y, hw, a0 - Math.PI / 2, a0 + Math.PI / 2, col);
            Disc(u[n - 1].X, u[n - 1].Y, hw, a1 - Math.PI / 2, a1 + Math.PI / 2, col);
        }
        u[0] = first; u[n - 1] = last;
    }
    /// A filled sector of a circle given in the current space: round line ends and joins.
    void Disc(float x, float y, float r, double a0, double a1, Color col)
    {
        int n = Math.Max(3, ArcSteps(r, a1 - a0, 0.15));
        float f = antialias ? Feather * 0.5f : 0;
        Need(2 * n + 3, n * 9);
        Vector2[] v = vb; Color[] cc = cb;
        float ma = st.a, mb = st.b, mc = st.c, md = st.d;
        float cx = ma * x + mc * y + st.e, cy = mb * x + md * y + st.f;
        int cv = vn++;
        v[cv].X = cx; v[cv].Y = cy; cc[cv] = col;
        int b0 = vn;
        Color clear = col; clear.A = 0;
        double da = (a1 - a0) / n, cs = Math.Cos(da), sn = Math.Sin(da), ux = Math.Cos(a0) * r, uy = Math.Sin(a0) * r;
        for (int k = 0; k <= n; k++)
        {
            float px = (float)(ma * ux + mc * uy), py = (float)(mb * ux + md * uy);
            float l = MathF.Sqrt(px * px + py * py), dx = l > 0 ? px / l * f : 0, dy = l > 0 ? py / l * f : 0;
            int w = b0 + k * 2;
            v[w].X = cx + px - dx; v[w].Y = cy + py - dy; cc[w] = col;
            v[w + 1].X = cx + px + dx; v[w + 1].Y = cy + py + dy; cc[w + 1] = clear;
            double nx = ux * cs - uy * sn; uy = ux * sn + uy * cs; ux = nx;
        }
        vn = b0 + (n + 1) * 2;
        for (int k = 0; k < n; k++)
        {
            int a = b0 + k * 2, b = a + 2;
            ib[inn++] = cv; ib[inn++] = a; ib[inn++] = b;
            Quad(a, b, b + 1, a + 1);
        }
    }

    // ---------- text ----------
    public string font
    {
        get => st.font;
        set { if (ReferenceEquals(value, st.font)) return; st.font = value; ParseFont(value); }
    }
    static readonly Dictionary<string, (int size, int weight, bool serif)> fontSpecs = new();
    void ParseFont(string css)
    {
        if (!fontSpecs.TryGetValue(css, out var spec))
        {
            int weight = 400, size = 10;
            var parts = css.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            int k = 0;
            for (; k < parts.Length; k++)
            {
                string q = parts[k];
                if (q.EndsWith("px")) { if (double.TryParse(q.AsSpan(0, q.Length - 2), NumberStyles.Float, CultureInfo.InvariantCulture, out double px)) size = Math.Max(1, (int)Math.Round(px)); k++; break; }
                if (q == "bold") weight = 700;
                else if (int.TryParse(q, out int w)) weight = w;
            }
            string family = string.Join(' ', parts, Math.Min(k, parts.Length), Math.Max(0, parts.Length - k)).ToLowerInvariant();
            bool serif = family.Contains("georgia") || (family.Contains("serif") && !family.Contains("sans-serif")) || family.Contains("times");
            fontSpecs[css] = spec = (size, weight, serif);
        }
        st.fontSize = spec.size; st.fontWeight = spec.weight; st.fontSerif = spec.serif;
    }
    static readonly Dictionary<int, Font> fonts = new();
    /// The font the canvas would use for a CSS weight and a serif or sans-serif family. Shared by the whole interface.
    public static Font FontFor(bool serif, int weight)
    {
        if (GrimUi.On && GrimUi.Font(serif, weight) is Font grim) return grim;
        int key = weight * 2 + (serif ? 1 : 0);
        if (fonts.TryGetValue(key, out var f)) return f;
        var sf = new SystemFont
        {
            FontNames = serif ? new[] { "Georgia", "Times New Roman", "Liberation Serif", "DejaVu Serif", "serif" } : new[] { "SF Pro Text", "Segoe UI", "Helvetica Neue", "Roboto", "Inter", "Liberation Sans", "sans-serif" },
            FontWeight = weight,
            Hinting = TextServer.Hinting.Light,
            SubpixelPositioning = TextServer.SubpixelPositioning.Auto,
            AllowSystemFallback = true,
        };
        fonts[key] = sf;
        return sf;
    }
    static readonly Dictionary<(int, string), double> widths = new();
    public TextMetrics measureText(string text)
    {
        int fontKey = st.fontWeight * 2 + (st.fontSerif ? 1 : 0) + st.fontSize * 4096 + (GrimUi.On ? 1 << 28 : 0);
        if (!widths.TryGetValue((fontKey, text), out double w))
        {
            var f = FontFor(st.fontSerif, st.fontWeight);
            // measured large and scaled down, so the width is not rounded to the pixel grid of a small size
            const int K = 4;
            w = f.GetStringSize(text, HorizontalAlignment.Left, -1, st.fontSize * K).X / K;
            if (widths.Count > 4096) widths.Clear();
            widths[(fontKey, text)] = w;
        }
        return new TextMetrics { width = w };
    }
    public void fillText(string text, double x, double y) => Text(text, x, y, false);
    public void strokeText(string text, double x, double y) => Text(text, x, y, true);
    void Text(string text, double x, double y, bool outline)
    {
        if (ci == null || text.Length == 0) return;
        Color col = outline ? st.stroke : st.fill; col.A *= (float)st.globalAlpha;
        if (col.A <= 0) return;
        Flush();
        var f = FontFor(st.fontSerif, st.fontWeight);
        int fontSize = st.fontSize;
        double s = Scale();
        bool plain = Math.Abs(st.b) < 1e-4 && Math.Abs(st.c) < 1e-4 && st.a > 0 && Math.Abs(st.a - st.d) < 1e-3 * st.a;
        // drawn at the size it has on screen, so the letters are sharp at any zoom
        int fs = plain ? Math.Max(1, (int)Math.Round(fontSize * s)) : fontSize;
        float r = plain ? (float)(fontSize * s / fs) : 1f;
        float w = f.GetStringSize(text, HorizontalAlignment.Left, -1, fs).X;
        float asc = f.GetAscent(fs), desc = f.GetDescent(fs);
        float ox = st.textAlign == "center" ? -w / 2 : (st.textAlign == "right" || st.textAlign == "end") ? -w : 0;
        // the browser's "middle" is the middle of the em box: the font's ascent and descent scaled to add up to one em
        float em = asc + desc > 0 ? fs / (asc + desc) : 1;
        float oy = st.textBaseline switch { "middle" => (asc - desc) * em / 2, "top" or "hanging" => asc * em, "bottom" or "ideographic" => -desc * em, _ => 0 };
        float px = (float)(st.a * x + st.c * y + st.e), py = (float)(st.b * x + st.d * y + st.f);
        Transform2D t;
        if (plain)
        {
            float pr = (float)pixelRatio;
            t = new Transform2D(r, 0, 0, r, Mathf.Round(px * pr) / pr, Mathf.Round(py * pr) / pr);
            ox = Mathf.Round(ox); oy = Mathf.Round(oy);
        }
        else t = new Transform2D(st.a, st.b, st.c, st.d, px, py);
        ci.DrawSetTransformMatrix(t);
        if (outline) ci.DrawStringOutline(f, new Vector2(ox, oy), text, HorizontalAlignment.Left, -1, fs, Math.Max(1, (int)Math.Round(st.lineWidth / 2 * (plain ? s / r : 1))), col);
        else ci.DrawString(f, new Vector2(ox, oy), text, HorizontalAlignment.Left, -1, fs, col);
        ci.DrawSetTransformMatrix(Transform2D.Identity);
    }
}
