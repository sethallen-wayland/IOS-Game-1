// The interface's dresses: one for each world mood, so the frames around the map match the world inside them.
//   Grim:     soot, bone, tarnished bronze and embers; grained leather in forged iron; a fire glowing below.
//   Bright:   a cartographer's table: walnut wood, polished brass, gold and lacquer red; round corners; a sunlit sky.
//   Dusk:     the lantern hour: plum-dark velvet in warm brass, lantern amber and sunset orange; stars and fireflies.
//   Blighted: rot and witchlight: cracked green-black stone in verdigris, sickly lime and bruised purple; spores rising.
// Each dress tones the theme of every people (Theme.cs) toward its own colours, keeping enough of each people's hue that
// it still reads as itself. All dresses share the letters (Cinzel titles, Alegreya Sans text, SIL Open Font License, in
// art/ui/fonts) and GrimFrame, a StyleBox drawn by hand from the dress's colours, grain and shape.
// Text keeps the contrast Ui.Apply works out (at least 4.5 to 1), because the grounds are only ever darkened by the grain.
using System;
using System.Collections.Generic;
using Godot;

namespace Meridian.Game;

/// The look of the interface under one world mood (see GrimUi).
public sealed class Dress
{
    public string Id = "grim";
    /// The colours each theme is pulled toward: its grounds, text, frames, primary buttons and bright accents.
    public Color Ground = new("#15110d"), Ink = new("#ecdfc6"), Metal = new("#a07c4a"), Primary = new("#b5401c"), Accent = new("#e2a955");
    /// How far toward them (0 to 1), and how much of the result's saturation is kept.
    public float GroundPull = 0.62f, GroundKeep = 0.7f, AccentPull = 0.32f, PrimaryPull = 0.3f, MetalPull = 0.5f, MetalKeep = 0.85f;
    /// Corner shape: radius scale, cut straight or rounded, and the segments of a rounded corner.
    public float Radius = 0.7f; public bool Chamfer = true; public int CornerSegs = 1;
    /// The grain of the grounds: leather | wood | velvet | stone.
    public string Grain = "leather";
    /// The light along the foot of panels; the seam and the hover glow of primary buttons; the glow of an ordinary lit button.
    public Color FootLight = new(1f, 0.42f, 0.12f, 0.13f), Hot = new(1f, 0.72f, 0.35f), HotGlow = new(1f, 0.45f, 0.12f);
    /// Iron brackets and rivets on the corners of panels (otherwise a brass stud on each corner).
    public bool Brackets = true;
    /// The menu backdrop: sky from top to foot, the glow rising from below, the dark round the edges, and what drifts in it
    /// (embers | motes | fireflies | spores), with stars in the upper sky when Stars.
    public Color SkyTop = new("#0d0a08"), SkyLow = new("#3a1a0c"), Glow = new(1f, 0.42f, 0.12f, 0.3f), Vignette = new(0, 0, 0, 0.55f), Spark = new(1f, 0.6f, 0.2f);
    public string Motes = "embers"; public bool Stars; public int MoteCount = 46;
    /// How strongly the grain shows over the menu sky.
    public float SkyGrain = 0.2f;
    /// A sun's glow at the top of the menu sky (Bright).
    public Color Sun = new(0, 0, 0, 0);

    public static readonly Dress Grim = new();
    public static readonly Dress Bright = new()
    {
        Id = "bright", Ground = new("#2a1d13"), Ink = new("#f6ecd6"), Metal = new("#c9a24e"), Primary = new("#b8392c"), Accent = new("#f2c45a"),
        GroundPull = 0.66f, GroundKeep = 0.9f, AccentPull = 0.45f, PrimaryPull = 0.35f, MetalPull = 0.6f, MetalKeep = 1f,
        Radius = 1f, Chamfer = false, CornerSegs = 5, Grain = "wood",
        FootLight = new(1f, 0.86f, 0.55f, 0.06f), Hot = new(1f, 0.85f, 0.7f), HotGlow = new(1f, 0.75f, 0.35f), Brackets = false,
        SkyTop = new("#14304f"), SkyLow = new("#b77a45"), Glow = new(1f, 0.8f, 0.45f, 0.22f), Vignette = new(0.03f, 0.06f, 0.12f, 0.5f), Spark = new(1f, 0.93f, 0.7f),
        Motes = "motes", MoteCount = 40, Sun = new(1f, 0.92f, 0.65f, 0.28f),
    };
    public static readonly Dress Dusk = new()
    {
        Id = "dusk", Ground = new("#161228"), Ink = new("#f1e6ee"), Metal = new("#b48c5a"), Primary = new("#c4542a"), Accent = new("#ffb85c"),
        GroundPull = 0.66f, GroundKeep = 0.85f, AccentPull = 0.5f, PrimaryPull = 0.5f, MetalPull = 0.55f, MetalKeep = 0.9f,
        Radius = 0.9f, Chamfer = true, CornerSegs = 2, Grain = "velvet",
        FootLight = new(1f, 0.62f, 0.25f, 0.12f), Hot = new(1f, 0.78f, 0.45f), HotGlow = new(1f, 0.55f, 0.2f),
        SkyTop = new("#0b0a20"), SkyLow = new("#a4482c"), Glow = new(1f, 0.5f, 0.22f, 0.3f), Vignette = new(0.03f, 0.02f, 0.1f, 0.6f), Spark = new(1f, 0.88f, 0.45f),
        Motes = "fireflies", Stars = true, MoteCount = 34,
    };
    public static readonly Dress Blighted = new()
    {
        Id = "blighted", Ground = new("#0e140f"), Ink = new("#e3e8d4"), Metal = new("#6f8f6a"), Primary = new("#6e3a80"), Accent = new("#b8d86a"),
        GroundPull = 0.66f, GroundKeep = 0.6f, AccentPull = 0.62f, PrimaryPull = 0.5f, MetalPull = 0.7f, MetalKeep = 0.8f,
        Radius = 0.6f, Chamfer = true, CornerSegs = 1, Grain = "stone",
        FootLight = new(0.5f, 1f, 0.4f, 0.1f), Hot = new(0.72f, 1f, 0.55f), HotGlow = new(0.55f, 0.95f, 0.4f),
        SkyTop = new("#08090f"), SkyLow = new("#16301f"), Glow = new(0.45f, 0.95f, 0.4f, 0.24f), Vignette = new(0.12f, 0.03f, 0.16f, 0.65f), Spark = new(0.75f, 1f, 0.55f),
        Motes = "spores", MoteCount = 52, SkyGrain = 0.07f,
    };
    /// The dress of a world mood.
    public static Dress For(Mood m) => m == Mood.Grim ? Grim : m == Mood.Dusk ? Dusk : m == Mood.Blighted ? Blighted : Bright;
}

public static class GrimUi
{
    /// The interface wears a dress (every mood has one). Kept as a switch so the plain look can come back in one place.
    public static bool On => true;
    public static bool IsGrim(Mood m) => true;
    /// The dress of the mood in use.
    public static Dress Cur => Dress.For(Mood.Cur);

    // ---------- colours ----------
    static readonly Dictionary<string, UiTheme> toned = new();
    /// A theme in a dress: the same people, its colours moved toward the dress's.
    public static UiTheme Tone(UiTheme t, Dress? dress = null)
    {
        var d = dress ?? Cur;
        string key = d.Id + "/" + t.Id;
        if (toned.TryGetValue(key, out var g)) return g;
        Color mix(Color a, Color b, float k) => a.Lerp(b, k);
        Color mute(Color c, float keep) { c.ToHsv(out float h, out float s, out float v); return Color.FromHsv(h, Math.Clamp(s * keep, 0, 1), v); }
        bool plain = t == UiTheme.Neutral;
        g = new UiTheme
        {
            Id = t.Id,
            Base = mute(mix(t.Base, d.Ground, d.GroundPull), d.GroundKeep),
            Accent = mute(mix(t.Accent, d.Accent, plain ? 0.6f : d.AccentPull), 0.88f),
            Primary = mute(mix(t.Primary, d.Primary, plain ? 0.7f : d.PrimaryPull), 0.92f),
            Ink = mix(t.Ink, d.Ink, 0.7f),
            Trim = mute(mix(t.Trim, d.Metal, d.MetalPull), d.MetalKeep),
            Radius = d.Radius, Chamfer = d.Chamfer, Frame = Math.Max(2, t.Frame), Emblem = t.Emblem, Lift = t.Lift * 0.85f,
        };
        toned[key] = g;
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
    static readonly Dictionary<string, ImageTexture> grains = new();
    public const int GRAIN = 1024;
    /// The grain of the dress in use.
    public static Texture2D Grain => GrainOf(Cur.Grain);
    /// A large greyscale grain, drawn once per kind: leather (pores, creases, smoke stains), wood (long streaks and rings),
    /// velvet (a soft nap with faint folds), stone (cracks between slabs, damp stains). Values sit between about 0.55 and 1, so it
    /// only ever darkens the colour it is laid under. Big enough that no panel needs it repeated.
    public static Texture2D GrainOf(string kind)
    {
        if (grains.TryGetValue(kind, out var have)) return have;
        int N = GRAIN;
        byte[] Noise(FastNoiseLite n, int w = 0, int h = 0)
        {
            var img = n.GetImage(w > 0 ? w : N, h > 0 ? h : N, false, false, true);
            if (w > 0 && (w != N || h != N)) img.Resize(N, N, Image.Interpolation.Bilinear);
            img.Convert(Image.Format.L8);
            return img.GetData();
        }
        var rng = new Random(5);
        float J() => (float)(rng.NextDouble() - 0.5);
        var o = new byte[N * N];
        switch (kind)
        {
            case "wood":
            {
                // streaks: noise drawn narrow and stretched eight times across; rings: bands of a slow noise
                byte[] streak = Noise(new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.Perlin, Seed = 21, Frequency = 0.03f, FractalType = FastNoiseLite.FractalTypeEnum.Fbm, FractalOctaves = 4 }, N / 8, N);
                byte[] rings = Noise(new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth, Seed = 4, Frequency = 0.012f }, N / 6, N);
                byte[] stain = Noise(new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth, Seed = 9, Frequency = 0.003f, FractalType = FastNoiseLite.FractalTypeEnum.Fbm, FractalOctaves = 3 });
                for (int i = 0; i < o.Length; i++)
                {
                    float st = streak[i] / 255f, rg = rings[i] / 255f * 9f, sn = stain[i] / 255f;
                    float band = Mathf.Abs(rg - Mathf.Floor(rg) - 0.5f) * 2;
                    float v = 0.95f - 0.16f * st - 0.09f * Mathf.SmoothStep(0.75f, 1f, band) - 0.08f * sn + J() * 0.03f;
                    o[i] = (byte)Math.Clamp((int)(v * 255), 150, 255);
                }
                break;
            }
            case "velvet":
            {
                byte[] nap = Noise(new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.Perlin, Seed = 13, Frequency = 0.08f, FractalType = FastNoiseLite.FractalTypeEnum.Fbm, FractalOctaves = 2 });
                byte[] folds = Noise(new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth, Seed = 6, Frequency = 0.005f, FractalType = FastNoiseLite.FractalTypeEnum.Fbm, FractalOctaves = 4 });
                for (int i = 0; i < o.Length; i++)
                {
                    float n = nap[i] / 255f, f = folds[i] / 255f;
                    float v = 0.93f - 0.07f * n - 0.17f * Mathf.SmoothStep(0.25f, 0.9f, f) + J() * 0.07f;
                    o[i] = (byte)Math.Clamp((int)(v * 255), 150, 255);
                }
                break;
            }
            case "stone":
            {
                // the distance to the nearest cell edge: dark thin cracks where it is small
                byte[] cells = Noise(new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.Cellular, Seed = 17, Frequency = 0.022f, CellularReturnType = FastNoiseLite.CellularReturnTypeEnum.Distance2Sub, FractalType = FastNoiseLite.FractalTypeEnum.None });
                byte[] pits = Noise(new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.Perlin, Seed = 2, Frequency = 0.09f, FractalType = FastNoiseLite.FractalTypeEnum.Fbm, FractalOctaves = 3 });
                byte[] damp = Noise(new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth, Seed = 31, Frequency = 0.004f, FractalType = FastNoiseLite.FractalTypeEnum.Fbm, FractalOctaves = 5 });
                for (int i = 0; i < o.Length; i++)
                {
                    float c = cells[i] / 255f, p = pits[i] / 255f, dm = damp[i] / 255f;
                    float crack = 1 - Mathf.SmoothStep(0.0f, 0.09f, c);
                    float v = 0.95f - 0.16f * crack - 0.1f * p - 0.2f * Mathf.SmoothStep(0.35f, 0.9f, dm) + J() * 0.05f;
                    o[i] = (byte)Math.Clamp((int)(v * 255), 140, 255);
                }
                break;
            }
            default: // leather
            {
                byte[] a = Noise(new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.Cellular, Seed = 7, Frequency = 0.06f, CellularReturnType = FastNoiseLite.CellularReturnTypeEnum.Distance2Sub });
                byte[] b = Noise(new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth, Seed = 3, Frequency = 0.004f, FractalType = FastNoiseLite.FractalTypeEnum.Fbm, FractalOctaves = 5 });
                byte[] c = Noise(new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.Perlin, Seed = 11, Frequency = 0.02f, FractalType = FastNoiseLite.FractalTypeEnum.Ridged, FractalOctaves = 3 });
                for (int i = 0; i < o.Length; i++)
                {
                    float p = a[i] / 255f, st = b[i] / 255f, f = c[i] / 255f;
                    float v = 0.95f - 0.15f * p - 0.2f * Mathf.SmoothStep(0.3f, 0.85f, st) - 0.07f * f + J() * 0.06f;
                    o[i] = (byte)Math.Clamp((int)(v * 255), 140, 255);
                }
                break;
            }
        }
        var tex = ImageTexture.CreateFromImage(Image.CreateFromData(N, N, false, Image.Format.L8, o));
        grains[kind] = tex;
        return tex;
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
    /// The dress it was made in: its grain, corner shape and lights.
    public Dress D = GrimUi.Cur;

    public GrimFrame() { }
    public GrimFrame(string kind, Color bg, Color border, Color trim, float cut, float rim, int padX, int padY)
    {
        Kind = kind; Bg = bg; Border = border; Trim = trim; Cut = cut; Rim = rim;
        ContentMarginLeft = ContentMarginRight = padX + (kind == "panel" ? rim : 0);
        ContentMarginTop = ContentMarginBottom = padY + (kind == "panel" ? rim : 0);
    }

    /// The outline of a frame: corners cut (one segment) or rounded (more). Always the same number of points for a given number
    /// of segments (a corner of half a pixel where there is none), so outlines of different sizes pair up point by point.
    static Vector2[] Corners(Rect2 r, float cut, float inset, int segs)
    {
        if (segs <= 1) return Octagon(r, cut, inset);
        r = r.Grow(-inset);
        float c = Math.Max(0.5f, Math.Min(cut - inset * 0.3f, Math.Min(r.Size.X, r.Size.Y) / 2 - 0.5f));
        var pts = new Vector2[4 * (segs + 1)];
        Vector2[] centres = { new(r.End.X - c, r.Position.Y + c), new(r.End.X - c, r.End.Y - c), new(r.Position.X + c, r.End.Y - c), new(r.Position.X + c, r.Position.Y + c) };
        int k = 0;
        for (int q = 0; q < 4; q++)
            for (int i = 0; i <= segs; i++)
            {
                float a = -Mathf.Pi / 2 + q * Mathf.Pi / 2 + Mathf.Pi / 2 * i / segs;
                pts[k++] = centres[q] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * c;
            }
        return pts;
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
    void Grained(Rid ci, Vector2[] pts, Rect2 r, Color top, Color bottom)
    {
        var tex = GrimUi.GrainOf(D.Grain);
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
        Vector2[] Shape(float inset) => round ? Disc(mid, rad - inset) : Corners(r, Kind == "bar" ? 0 : Cut, inset, Kind == "bar" ? 1 : D.CornerSegs);

        // the soft shadow under it
        if (Shadow > 0)
        {
            var off = new Vector2(0, ShadowY);
            int steps = 5;
            for (int k = steps; k >= 1; k--)
            {
                float g = Shadow * k / steps;
                var pts = round ? Disc(mid + off, rad + g) : Corners(r.Grow(g), Cut + g * 0.6f, 0, D.CornerSegs);
                for (int i = 0; i < pts.Length; i++) pts[i] += round ? Vector2.Zero : off;
                Poly(ci, pts, new Color(0, 0, 0, 0.16f * a));
            }
        }
        // a glow round it (lit)
        if (Glow.A > 0)
        {
            var outer = round ? Disc(mid, rad + 7) : Corners(r.Grow(7), Cut + 4, 0, D.CornerSegs);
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
                Band(ci, Shape(Rim), inner, new Color(D.Hot, 0.35f * a), new Color(D.Hot, 0));
                Outline(ci, shape, Border.A > 0 ? Border : Bg.Darkened(0.6f), Rim + 0.5f);
                TopLight(ci, r, round, new Color(D.Hot.Lerp(Colors.White, 0.4f), 0.45f * a));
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
                    new[] { new Color(D.FootLight, 0), new Color(D.FootLight, 0), new Color(D.FootLight, D.FootLight.A * a), new Color(D.FootLight, D.FootLight.A * a) });
                // the forged rim: a dark line outside, the metal, a lit edge inside
                Band(ci, shape, Shape(Rim), Trim.Darkened(0.05f), Trim.Darkened(0.45f));
                Outline(ci, shape, new Color(0, 0, 0, 0.85f * a), 1);
                Outline(ci, Shape(Rim), new Color(Brighter(Trim, 1.25f), 0.35f * a), 1);
                if (D.Brackets) Brackets(ci, r); else Studs(ci, r);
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
    /// A round brass stud set into each corner of a panel (dresses without brackets).
    void Studs(Rid ci, Rect2 r)
    {
        float k = Math.Max(Rim * 0.5f + 1, Math.Min(Cut * 0.3f + Rim * 0.5f, 7));
        foreach (var at in new[] { r.Position + new Vector2(k, k), new Vector2(r.End.X - k, r.Position.Y + k), r.End - new Vector2(k, k), new Vector2(r.Position.X + k, r.End.Y - k) })
            Rivet(ci, at, Math.Max(2.2f, Rim * 0.9f));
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

/// The menu pages' ground in the dress of the mood: its sky, a glow rising from below (a fire, a low sun, witchlight), a dark
/// vignette, stars where the dress has them, and what drifts through it: embers rising, dust motes floating in sunlight,
/// fireflies wandering and blinking, spores drifting up and swaying.
public partial class EmberBackdrop : Control
{
    struct Spark { public float x, y, v, r, phase, life, drift; }
    readonly List<Spark> sparks = new();
    readonly List<Vector3> stars = new();
    readonly Random rng = new(17);
    Dress? made;
    float clock;
    public EmberBackdrop() { MouseFilter = MouseFilterEnum.Ignore; }
    float R() => (float)rng.NextDouble();
    Spark Make(Dress d, bool anywhere) => d.Motes switch
    {
        "motes" => new() { x = R(), y = anywhere ? R() : 1.02f, v = 0.004f + R() * 0.01f, r = 0.7f + R() * 1.4f, phase = R() * 6.3f, life = 0.6f + R() * 0.4f, drift = 0.01f + R() * 0.02f },
        "fireflies" => new() { x = R(), y = 0.45f + R() * 0.55f, v = 0, r = 1.1f + R() * 1.2f, phase = R() * 6.3f, life = 1, drift = 0.02f + R() * 0.03f },
        "spores" => new() { x = R(), y = anywhere ? R() : 1.02f, v = 0.008f + R() * 0.018f, r = 1f + R() * 2.2f, phase = R() * 6.3f, life = 0.5f + R() * 0.5f, drift = 0.015f + R() * 0.02f },
        _ => new() { x = R(), y = anywhere ? R() : 1.02f, v = 0.02f + R() * 0.05f, r = 0.8f + R() * 1.8f, phase = R() * 6.3f, life = 0.35f + R() * 0.65f, drift = 0.012f },
    };
    void Remake(Dress d)
    {
        made = d; sparks.Clear(); stars.Clear();
        for (int i = 0; i < d.MoteCount; i++) sparks.Add(Make(d, true));
        if (d.Stars) for (int i = 0; i < 140; i++) { float y = R(); stars.Add(new Vector3(R(), y * y * 0.55f, R() * 6.3f)); }
    }
    public override void _Process(double delta)
    {
        if (!IsVisibleInTree()) return;
        var d = GrimUi.Cur;
        if (d != made) Remake(d);
        float dt = (float)delta; clock += dt;
        for (int i = 0; i < sparks.Count; i++)
        {
            var s = sparks[i];
            s.phase += dt * (d.Motes == "fireflies" ? 0.9f : 1.3f);
            if (d.Motes == "fireflies") { s.x += Mathf.Cos(s.phase * 0.7f) * s.drift * dt; s.y += Mathf.Sin(s.phase * 1.1f) * s.drift * 0.6f * dt; }
            else s.y -= s.v * dt;
            sparks[i] = d.Motes != "fireflies" && s.y < 1 - s.life ? Make(d, false) : s;
        }
        QueueRedraw();
    }
    public override void _Draw()
    {
        var size = Size; if (size.X <= 0) return;
        var d = GrimUi.Cur;
        if (d != made) Remake(d);
        var ci = GetCanvasItem();
        // the sky
        RenderingServer.CanvasItemAddPolygon(ci, new[] { Vector2.Zero, new Vector2(size.X, 0), size, new Vector2(0, size.Y) }, new[] { d.SkyTop, d.SkyTop, d.SkyLow, d.SkyLow });
        // the grain over it, faint
        float big = Math.Max(size.X, size.Y);
        DrawTextureRect(GrimUi.GrainOf(d.Grain), new Rect2(Vector2.Zero, new Vector2(big, big)), false, new Color(1, 1, 1, d.SkyGrain));
        // stars, twinkling
        foreach (var st in stars)
        {
            float tw = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(clock * 0.8f + st.Z * 3));
            float fade = 1 - st.Y / 0.55f;
            DrawCircle(new Vector2(st.X * size.X, st.Y * size.Y), st.Z > 5.6f ? 1.4f : 0.9f, new Color(1f, 0.96f, 0.9f, 0.75f * tw * fade));
        }
        // a sun's glow at the top
        if (d.Sun.A > 0) Fan(ci, new Vector2(size.X / 2, -size.Y * 0.1f), size.X * 0.55f, size.Y * 0.6f, d.Sun, 0, Mathf.Pi);
        // the glow from below
        Fan(ci, new Vector2(size.X / 2, size.Y * 1.08f), size.X * 0.62f, size.Y * 0.62f, d.Glow, Mathf.Pi, Mathf.Pi);
        // the dark round the edges
        float e = Math.Min(size.X, size.Y) * 0.35f; var clear = new Color(d.Vignette, 0); var dark = d.Vignette;
        RenderingServer.CanvasItemAddPolygon(ci, new[] { Vector2.Zero, new Vector2(size.X, 0), new Vector2(size.X, e), new Vector2(0, e) }, new[] { dark, dark, clear, clear });
        RenderingServer.CanvasItemAddPolygon(ci, new[] { Vector2.Zero, new Vector2(e, 0), new Vector2(e, size.Y), new Vector2(0, size.Y) }, new[] { dark, clear, clear, dark });
        RenderingServer.CanvasItemAddPolygon(ci, new[] { new Vector2(size.X - e, 0), new Vector2(size.X, 0), size, new Vector2(size.X - e, size.Y) }, new[] { clear, dark, dark, clear });
        // what drifts
        foreach (var s in sparks)
        {
            float fade, sway = Mathf.Sin(s.phase) * s.drift;
            if (d.Motes == "fireflies") fade = Mathf.Pow(Mathf.Max(0, Mathf.Sin(s.phase * 1.7f)), 3);
            else { float age = Mathf.Clamp((1.02f - s.y) / s.life, 0, 1); fade = Mathf.Sin(age * Mathf.Pi); }
            var at = new Vector2((s.x + sway) * size.X, s.y * size.Y);
            var c = d.Spark;
            switch (d.Motes)
            {
                case "motes": DrawCircle(at, s.r * 3f, new Color(c, 0.05f * fade)); DrawCircle(at, s.r * 0.8f, new Color(c, 0.45f * fade)); break;
                case "fireflies": DrawCircle(at, s.r * 5f, new Color(c, 0.12f * fade)); DrawCircle(at, s.r, new Color(c.Lightened(0.3f), 0.95f * fade)); break;
                case "spores": DrawCircle(at, s.r * 2.2f, new Color(c, 0.08f * fade)); DrawArc(at, s.r, 0, Mathf.Tau, 10, new Color(c, 0.5f * fade), 1, true); break;
                default: { float age = Mathf.Clamp((1.02f - s.y) / s.life, 0, 1); var hot = new Color(c.R, c.G * (0.9f + 0.3f * (1 - age)), c.B, 0.85f * fade); DrawCircle(at, s.r * 2.6f, new Color(hot, hot.A * 0.18f)); DrawCircle(at, s.r, hot); break; }
            }
        }
    }
    /// A half-ellipse of light, `col` at its centre fading to nothing at its rim, from angle `from` through `span`.
    static void Fan(Rid ci, Vector2 centre, float rx, float ry, Color col, float from, float span)
    {
        int n = 40; var rim = new Color(col, 0);
        Vector2 P(int i) { float t = from + span * i / n; return centre + new Vector2(Mathf.Cos(t) * rx, Mathf.Sin(t) * ry); }
        for (int i = 0; i < n; i++) RenderingServer.CanvasItemAddPolygon(ci, new[] { centre, P(i), P(i + 1) }, new[] { col, rim, rim });
    }
}
