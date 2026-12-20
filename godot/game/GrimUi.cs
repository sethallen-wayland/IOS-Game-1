// The interface's grim dress: what the menus, bars and panels wear while the world has the Grim mood (Mood.Grim), so the
// frames around the map match the worn, fire-lit world inside them. It follows the mood, not the Textures setting: with
// textures off the Grim world keeps its grim light and models, and so does its interface.
//   - colours: each theme (Theme.cs) pulled toward soot, bone, tarnished bronze and embers, keeping enough of its own hue
//     that every people still reads as itself;
//   - letters: Cinzel (carved capitals) for titles, Alegreya Sans for everything else, both SIL Open Font License,
//     in art/ui/fonts;
//   - frames: GrimFrame, a StyleBox drawn by hand: a ground of grained, smoke-stained leather, a forged iron rim with a
//     bevel, brackets and rivets on the corners of panels, an ember glow along the foot of panels, and ember-forged
//     primary buttons. Corners are cut, never rounded.
// Text keeps the contrast Ui.Apply works out (at least 4.5 to 1), because the grounds here are only ever darker.
using System;
using System.Collections.Generic;
using Godot;

namespace Meridian.Game;

public static class GrimUi
{
    /// The interface wears the grim dress: the world's mood is Grim.
    public static bool On => IsGrim(Mood.Cur);
    public static bool IsGrim(Mood m) => m == Mood.Grim;

    // ---------- colours ----------
    static readonly Color Soot = new("#15110d"), Bone = new("#ecdfc6"), Bronze = new("#a07c4a"), Ember = new("#b5401c"), Brass = new("#e2a955");
    static readonly Dictionary<string, UiTheme> toned = new();
    /// A theme in the grim dress: the same people, its colours moved toward soot, bone, bronze and fire; corners cut, frames heavy.
    public static UiTheme Tone(UiTheme t)
    {
        if (toned.TryGetValue(t.Id, out var g)) return g;
        Color mix(Color a, Color b, float k) => a.Lerp(b, k);
        Color mute(Color c, float keep) { c.ToHsv(out float h, out float s, out float v); return Color.FromHsv(h, s * keep, v); }
        g = new UiTheme
        {
            Id = t.Id,
            Base = mute(mix(t.Base, Soot, 0.62f), 0.7f),
            Accent = mute(mix(t.Accent, Brass, t == UiTheme.Neutral ? 0.6f : 0.32f), 0.85f),
            Primary = mute(mix(t.Primary, Ember, t == UiTheme.Neutral ? 0.7f : 0.3f), 0.9f),
            Ink = mix(t.Ink, Bone, 0.7f),
            Trim = mute(mix(t.Trim, Bronze, 0.5f), 0.85f),
            Radius = 0.7f, Chamfer = true, Frame = Math.Max(2, t.Frame), Emblem = t.Emblem, Lift = t.Lift * 0.85f,
        };
        toned[t.Id] = g;
        return g;
    }

    // ---------- letters ----------
    static readonly Dictionary<int, Font> fonts = new();
    static FontFile? Load(string file)
    {
        string path = "res://art/ui/fonts/" + file;
        try
        {
            if (ResourceLoader.Exists(path)) return GD.Load<FontFile>(path);
            var bytes = FileAccess.GetFileAsBytes(path);
            if (bytes.Length == 0) return null;
            return new FontFile { Data = bytes };
        }
        catch { return null; }
    }
    /// The grim letters of a weight; null if the files are missing (the system's letters are used then).
    public static Font? Font(bool serif, int weight)
    {
        int key = weight * 2 + (serif ? 1 : 0);
        if (fonts.TryGetValue(key, out var f)) return f;
        string name = serif ? "Cinzel-" + (weight > 600 ? 700 : 600) : "AlegreyaSans-" + (weight >= 700 ? 800 : weight >= 600 ? 700 : weight >= 500 ? 500 : 400);
        var main = Load(name + ".ttf");
        if (main == null) return null;
        var ext = Load(name + "-ext.ttf");
        // the files themselves are shared; each weight gets its own settings and fallbacks
        var v = new FontVariation { BaseFont = main };
        var chain = new Godot.Collections.Array<Font>();
        if (ext != null) chain.Add(ext);
        chain.Add(new SystemFont { FontNames = serif ? new[] { "Georgia", "Liberation Serif", "DejaVu Serif", "serif" } : new[] { "Segoe UI", "Roboto", "Liberation Sans", "sans-serif" }, FontWeight = weight });
        main.Fallbacks = chain;
        main.Hinting = TextServer.Hinting.Light;
        main.SubpixelPositioning = TextServer.SubpixelPositioning.Auto;
        main.GenerateMipmaps = false;
        fonts[key] = v;
        return v;
    }

    // ---------- the grain of the grounds ----------
    static ImageTexture? grain;
    public const int GRAIN = 1024;
    /// A large greyscale grain (pores and creases of leather under smoke stains), drawn once. Values sit between about 0.7 and 1,
    /// so it only ever darkens the colour it is laid under. Big enough that no panel needs it repeated.
    public static Texture2D Grain
    {
        get
        {
            if (grain != null) return grain;
            var pores = new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.Cellular, Seed = 7, Frequency = 0.06f, CellularReturnType = FastNoiseLite.CellularReturnTypeEnum.Distance2Sub };
            var stains = new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth, Seed = 3, Frequency = 0.004f, FractalType = FastNoiseLite.FractalTypeEnum.Fbm, FractalOctaves = 5 };
            var fibre = new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.Perlin, Seed = 11, Frequency = 0.02f, FractalType = FastNoiseLite.FractalTypeEnum.Ridged, FractalOctaves = 3 };
            byte[] a = pores.GetImage(GRAIN, GRAIN, false, false, true).GetData(), b = stains.GetImage(GRAIN, GRAIN, false, false, true).GetData(), c = fibre.GetImage(GRAIN, GRAIN, false, false, true).GetData();
            int step(byte[] d) => d.Length / (GRAIN * GRAIN);
            int sa = step(a), sb = step(b), sc = step(c);
            var o = new byte[GRAIN * GRAIN];
            var rng = new Random(5);
            for (int i = 0; i < o.Length; i++)
            {
                float p = a[i * sa] / 255f, s = b[i * sb] / 255f, f = c[i * sc] / 255f;
                float v = 0.95f - 0.15f * p - 0.2f * Mathf.SmoothStep(0.3f, 0.85f, s) - 0.07f * f + (float)(rng.NextDouble() - 0.5) * 0.06f;
                o[i] = (byte)Math.Clamp((int)(v * 255), 140, 255);
            }
            grain = ImageTexture.CreateFromImage(Image.CreateFromData(GRAIN, GRAIN, false, Image.Format.L8, o));
            return grain;
        }
    }
}

/// A frame of the grim dress, drawn by hand (see GrimUi). Kinds: panel (a big frame: grain, rim, brackets, rivets, ember glow),
/// plate (a button or card face: grain and a bevel), primary (an ember-forged plate), well (a sunken ground), bar (the top bar:
/// a rim along its foot only). A plate whose corner radius is at least half its height is drawn as a disc (round picture buttons).
public partial class GrimFrame : StyleBox
{
    public Color Bg = new("#221b15"), Border = new("#000000"), Trim = new("#8a6a3e");
    public string Kind = "plate";
    /// How far each corner is cut (pixels), the width of the rim, and of the soft shadow under the frame.
    public float Cut = 6, Rim = 1, Shadow, ShadowY;
    /// The glow of a frame that is lit (hover on a primary button; the selected thing): drawn round it.
    public Color Glow = new(0, 0, 0, 0);

    public GrimFrame() { }
    public GrimFrame(string kind, Color bg, Color border, Color trim, float cut, float rim, int padX, int padY)
    {
        Kind = kind; Bg = bg; Border = border; Trim = trim; Cut = cut; Rim = rim;
        ContentMarginLeft = ContentMarginRight = padX + (kind == "panel" ? rim : 0);
        ContentMarginTop = ContentMarginBottom = padY + (kind == "panel" ? rim : 0);
    }

    static Vector2[] Octagon(Rect2 r, float cut, float inset = 0)
    {
        r = r.Grow(-inset);
        // always eight points (a cut of half a pixel where there is none), so outlines of different sizes pair up point by point
        float c = Math.Max(0.5f, Math.Min(cut - inset * 0.41f, Math.Min(r.Size.X, r.Size.Y) / 2 - 0.5f));
        float x0 = r.Position.X, y0 = r.Position.Y, x1 = r.End.X, y1 = r.End.Y;
        return new[] { new Vector2(x0 + c, y0), new Vector2(x1 - c, y0), new Vector2(x1, y0 + c), new Vector2(x1, y1 - c), new Vector2(x1 - c, y1), new Vector2(x0 + c, y1), new Vector2(x0, y1 - c), new Vector2(x0, y0 + c) };
    }
    static Vector2[] Disc(Vector2 at, float r, int n = 32)
    {
        var p = new Vector2[n];
        for (int i = 0; i < n; i++) { float a = Mathf.Tau * i / n; p[i] = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; }
        return p;
    }
    static Color[] Fill(int n, Color c) { var a = new Color[n]; Array.Fill(a, c); return a; }
    /// A band between two outlines of the same number of points, coloured from `outer` to `inner`: rims, shades, glows.
    static void Band(Rid ci, Vector2[] outer, Vector2[] inner, Color co, Color cin)
    {
        int n = Math.Min(outer.Length, inner.Length);
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            RenderingServer.CanvasItemAddPolygon(ci, new[] { outer[i], outer[j], inner[j], inner[i] }, new[] { co, co, cin, cin });
        }
    }
    static void Poly(Rid ci, Vector2[] pts, Color c) => RenderingServer.CanvasItemAddPolygon(ci, pts, Fill(pts.Length, c));
    /// A shape filled with the grain under `top` fading to `bottom`.
    static void Grained(Rid ci, Vector2[] pts, Rect2 r, Color top, Color bottom)
    {
        var tex = GrimUi.Grain;
        float n = GrimUi.GRAIN, sx = Math.Max(n, r.Size.X + 2), sy = Math.Max(n, r.Size.Y + 2);
        // a place in the grain that depends on where the frame is, so neighbouring frames do not look stamped
        float ox = Mathf.PosMod(r.Position.X * 7.3f + r.Size.Y * 3.1f, Math.Max(1, n - r.Size.X - 2)), oy = Mathf.PosMod(r.Position.Y * 5.7f + r.Size.X * 2.3f, Math.Max(1, n - r.Size.Y - 2));
        var uv = new Vector2[pts.Length]; var col = new Color[pts.Length];
        for (int i = 0; i < pts.Length; i++)
        {
            var q = pts[i] - r.Position;
            uv[i] = new Vector2((q.X + ox) / sx, (q.Y + oy) / sy);
            col[i] = top.Lerp(bottom, r.Size.Y > 0 ? Mathf.Clamp(q.Y / r.Size.Y, 0, 1) : 0);
        }
        RenderingServer.CanvasItemAddPolygon(ci, pts, col, uv, tex.GetRid());
    }
    static Color Brighter(Color c, float k) => new(Math.Min(1, c.R * k), Math.Min(1, c.G * k), Math.Min(1, c.B * k), c.A);

    public override void _Draw(Rid ci, Rect2 r)
    {
        if (r.Size.X < 1 || r.Size.Y < 1) return;
        float a = Bg.A;
        bool round = Kind is "plate" or "primary" && Cut * 2 >= r.Size.Y - 1 && Math.Abs(r.Size.X - r.Size.Y) < 2;
        Vector2 mid = r.GetCenter(); float rad = Math.Min(r.Size.X, r.Size.Y) / 2;
        Vector2[] Shape(float inset) => round ? Disc(mid, rad - inset) : Octagon(r, Kind == "bar" ? 0 : Cut, inset);

        // the soft shadow under it
        if (Shadow > 0)
        {
            var off = new Vector2(0, ShadowY);
            int steps = 5;
            for (int k = steps; k >= 1; k--)
            {
                float g = Shadow * k / steps;
                var pts = round ? Disc(mid + off, rad + g) : Octagon(r.Grow(g), Cut + g * 0.6f);
                for (int i = 0; i < pts.Length; i++) pts[i] += round ? Vector2.Zero : off;
                Poly(ci, pts, new Color(0, 0, 0, 0.16f * a));
            }
        }
        // a glow round it (lit)
        if (Glow.A > 0)
        {
            var outer = round ? Disc(mid, rad + 7) : Octagon(r.Grow(7), Cut + 4);
            Band(ci, outer, Shape(0), new Color(Glow, 0), Glow);
        }

        var shape = Shape(0);
        switch (Kind)
        {
            case "primary":
            {
                // forged in the fire: dark at the top, hot toward the foot, a bright seam under the rim
                Grained(ci, shape, r, Bg.Darkened(0.28f), Brighter(Bg, 1.22f));
                var inner = Shape(Rim + 1);
                Band(ci, Shape(Rim), inner, new Color(1f, 0.72f, 0.35f, 0.35f * a), new Color(1f, 0.6f, 0.3f, 0));
                Outline(ci, shape, Border.A > 0 ? Border : Bg.Darkened(0.6f), Rim + 0.5f);
                TopLight(ci, r, round, new Color(1f, 0.85f, 0.6f, 0.45f * a));
                break;
            }
            case "well":
                Grained(ci, shape, r, Bg.Darkened(0.12f), Bg);
                Band(ci, shape, Shape(Math.Min(6, r.Size.Y / 3)), new Color(0, 0, 0, 0.45f * a), new Color(0, 0, 0, 0));
                if (Border.A > 0) Outline(ci, shape, new Color(Border, Border.A * 0.8f), 1);
                break;
            case "bar":
            {
                Grained(ci, shape, r, Brighter(Bg, 1.12f), Bg.Darkened(0.15f));
                // the iron strip along its foot, with rivets
                float y = r.End.Y, h = Math.Max(3, Rim + 2);
                Poly(ci, new[] { new Vector2(r.Position.X, y - h), new Vector2(r.End.X, y - h), new Vector2(r.End.X, y), new Vector2(r.Position.X, y) }, Trim.Darkened(0.45f));
                Poly(ci, new[] { new Vector2(r.Position.X, y - h), new Vector2(r.End.X, y - h), new Vector2(r.End.X, y - h + 1), new Vector2(r.Position.X, y - h + 1) }, Brighter(Trim, 1.1f));
                for (float x = 40; x < r.End.X; x += 160) Rivet(ci, new Vector2(r.Position.X + x, y - h / 2), h * 0.55f);
                break;
            }
            case "panel":
            {
                Grained(ci, shape, r, Brighter(Bg, 1.08f), Bg.Darkened(0.1f));
                // smoke darkening toward the rim, and the warmth of a fire below
                float edge = Math.Min(28, Math.Min(r.Size.X, r.Size.Y) / 4);
                Band(ci, Shape(Rim), Shape(Rim + edge), new Color(0, 0, 0, 0.42f * a), new Color(0, 0, 0, 0));
                float gh = Math.Min(90, r.Size.Y * 0.35f);
                var gr = new Rect2(r.Position.X + Rim, r.End.Y - Rim - gh, r.Size.X - Rim * 2, gh);
                RenderingServer.CanvasItemAddPolygon(ci, new[] { gr.Position, new Vector2(gr.End.X, gr.Position.Y), gr.End, new Vector2(gr.Position.X, gr.End.Y) },
                    new[] { new Color(1f, 0.45f, 0.15f, 0), new Color(1f, 0.45f, 0.15f, 0), new Color(1f, 0.42f, 0.12f, 0.13f * a), new Color(1f, 0.42f, 0.12f, 0.13f * a) });
                // the forged rim: a dark line outside, the metal, a lit edge inside
                Band(ci, shape, Shape(Rim), Trim.Darkened(0.05f), Trim.Darkened(0.45f));
                Outline(ci, shape, new Color(0, 0, 0, 0.85f * a), 1);
                Outline(ci, Shape(Rim), new Color(Brighter(Trim, 1.25f), 0.35f * a), 1);
                Brackets(ci, r);
                break;
            }
            default: // plate
            {
                Grained(ci, shape, r, Brighter(Bg, 1.12f), Bg.Darkened(0.14f));
                if (Rim > 1) Band(ci, shape, Shape(Rim), Trim.Darkened(0.15f), Trim.Darkened(0.5f));
                Outline(ci, shape, Border.A > 0 ? new Color(Border, Border.A * a) : new Color(0, 0, 0, 0.7f * a), 1);
                TopLight(ci, r, round, new Color(1, 0.92f, 0.78f, 0.13f * a));
                break;
            }
        }
    }
    static void Outline(Rid ci, Vector2[] pts, Color c, float w)
    {
        var line = new Vector2[pts.Length + 1];
        Array.Copy(pts, line, pts.Length); line[^1] = pts[0];
        RenderingServer.CanvasItemAddPolyline(ci, line, Fill(line.Length, c), w, true);
    }
    /// The catch of light along the upper edge of a plate.
    void TopLight(Rid ci, Rect2 r, bool round, Color c)
    {
        if (round)
        {
            Vector2 m = r.GetCenter(); float rad = Math.Min(r.Size.X, r.Size.Y) / 2 - Rim - 0.5f;
            var arc = new Vector2[13];
            for (int i = 0; i <= 12; i++) { float t = Mathf.Pi * (1.15f + 0.7f * i / 12f); arc[i] = m + new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * rad; }
            RenderingServer.CanvasItemAddPolyline(ci, arc, Fill(arc.Length, c), 1, true);
            return;
        }
        float cut = Math.Min(Cut, r.Size.Y / 2), y = r.Position.Y + Rim + 0.5f;
        RenderingServer.CanvasItemAddLine(ci, new Vector2(r.Position.X + cut + 1, y), new Vector2(r.End.X - cut - 1, y), c, 1);
    }
    void Rivet(Rid ci, Vector2 at, float r)
    {
        Poly(ci, Disc(at + new Vector2(0, 0.8f), r + 0.6f, 12), new Color(0, 0, 0, 0.6f));
        Poly(ci, Disc(at, r, 12), Trim.Darkened(0.1f));
        Poly(ci, Disc(at - new Vector2(r * 0.3f, r * 0.3f), r * 0.45f, 8), new Color(Brighter(Trim, 1.5f), 0.8f));
    }
    /// Iron brackets over the corners of a panel, each with a rivet.
    void Brackets(Rid ci, Rect2 r)
    {
        float L = Math.Min(34, Math.Min(r.Size.X, r.Size.Y) / 4), w = Rim + 3, c = Cut;
        if (L < 10) return;
        var metal = Brighter(Trim, 1.1f); var dark = new Color(0, 0, 0, 0.75f);
        for (int k = 0; k < 4; k++)
        {
            bool right = k is 1 or 2, low = k >= 2;
            float sx = right ? -1 : 1, sy = low ? -1 : 1;
            var o = new Vector2(right ? r.End.X : r.Position.X, low ? r.End.Y : r.Position.Y);
            Vector2 P(float x, float y) => o + new Vector2(sx * x, sy * y);
            // an L along the two edges with its corner cut like the frame's
            var pts = new[] { P(c, 0), P(L, 0), P(L, w), P(w + c * 0.4f, w), P(w, w + c * 0.4f), P(w, L), P(0, L), P(0, c) };
            if (right != low) Array.Reverse(pts);
            Poly(ci, pts, metal);
            Outline(ci, pts, dark, 1);
            Rivet(ci, P(w * 0.5f + 3.5f, w * 0.5f + 3.5f), 2.4f);
        }
    }
}

/// The menu pages' ground in the grim dress: near-black with the warmth of a fire rising from below and a few embers drifting up.
public partial class EmberBackdrop : Control
{
    struct Spark { public float x, y, v, r, phase, life; }
    readonly List<Spark> sparks = new();
    readonly Random rng = new(17);
    public EmberBackdrop() { MouseFilter = MouseFilterEnum.Ignore; }
    Spark Make(bool anywhere) => new()
    {
        x = (float)rng.NextDouble(), y = anywhere ? (float)rng.NextDouble() : 1.02f, v = 0.02f + (float)rng.NextDouble() * 0.05f,
        r = 0.8f + (float)rng.NextDouble() * 1.8f, phase = (float)rng.NextDouble() * 6.3f, life = 0.35f + (float)rng.NextDouble() * 0.65f,
    };
    public override void _Ready() { for (int i = 0; i < 46; i++) sparks.Add(Make(true)); }
    public override void _Process(double delta)
    {
        if (!IsVisibleInTree()) return;
        for (int i = 0; i < sparks.Count; i++)
        {
            var s = sparks[i];
            s.y -= s.v * (float)delta; s.phase += (float)delta * 1.3f;
            sparks[i] = s.y < 1 - s.life ? Make(false) : s;
        }
        QueueRedraw();
    }
    public override void _Draw()
    {
        var size = Size; if (size.X <= 0) return;
        var ci = GetCanvasItem();
        // the ground: soot, a little warmer low down
        Color top = Ui.Paper2.Darkened(0.35f), low = Ui.Paper2.Lerp(new Color("#3a1a0c"), 0.55f);
        RenderingServer.CanvasItemAddPolygon(ci, new[] { Vector2.Zero, new Vector2(size.X, 0), size, new Vector2(0, size.Y) }, new[] { top, top, low, low });
        // the grain over it, faint
        DrawTextureRect(GrimUi.Grain, new Rect2(Vector2.Zero, new Vector2(Math.Max(size.X, size.Y), Math.Max(size.X, size.Y))), false, new Color(1, 1, 1, 0.22f));
        // the glow of the fire: a wide ellipse of warm light from the foot of the screen
        int n = 40; var centre = new Vector2(size.X / 2, size.Y * 1.08f); float rx = size.X * 0.62f, ry = size.Y * 0.62f;
        var ring = new Vector2[n + 1]; var cols = new Color[n + 1];
        ring[0] = centre; cols[0] = new Color(1f, 0.42f, 0.12f, 0.30f);
        var pts = new List<Vector2> { centre }; var cs = new List<Color> { cols[0] };
        for (int i = 0; i <= n; i++) { float t = Mathf.Pi + Mathf.Pi * i / n; pts.Add(centre + new Vector2(Mathf.Cos(t) * rx, Mathf.Sin(t) * ry)); cs.Add(new Color(1f, 0.35f, 0.1f, 0)); }
        for (int i = 1; i < pts.Count - 1; i++) RenderingServer.CanvasItemAddPolygon(ci, new[] { pts[0], pts[i], pts[i + 1] }, new[] { cs[0], cs[i], cs[i + 1] });
        // a dark vignette round the edges
        float e = Math.Min(size.X, size.Y) * 0.35f; var clear = new Color(0, 0, 0, 0); var dark = new Color(0, 0, 0, 0.55f);
        RenderingServer.CanvasItemAddPolygon(ci, new[] { Vector2.Zero, new Vector2(size.X, 0), new Vector2(size.X, e), new Vector2(0, e) }, new[] { dark, dark, clear, clear });
        RenderingServer.CanvasItemAddPolygon(ci, new[] { Vector2.Zero, new Vector2(e, 0), new Vector2(e, size.Y), new Vector2(0, size.Y) }, new[] { dark, clear, clear, dark });
        RenderingServer.CanvasItemAddPolygon(ci, new[] { new Vector2(size.X - e, 0), new Vector2(size.X, 0), size, new Vector2(size.X - e, size.Y) }, new[] { clear, dark, dark, clear });
        // embers
        foreach (var s in sparks)
        {
            float age = Mathf.Clamp((1.02f - s.y) / s.life, 0, 1), fade = Mathf.Sin(age * Mathf.Pi);
            var at = new Vector2((s.x + Mathf.Sin(s.phase) * 0.012f) * size.X, s.y * size.Y);
            var hot = new Color(1f, 0.55f + 0.3f * (1 - age), 0.2f, 0.85f * fade);
            DrawCircle(at, s.r * 2.6f, new Color(hot, hot.A * 0.18f));
            DrawCircle(at, s.r, hot);
        }
    }
}
