// Port of src/ui/icons.ts: small pictures for the things a realm earns, and one-colour pictures for map badges.
using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Meridian.Core;

namespace Meridian.Game;

public sealed class IconDef { public string color = ""; public string fill = ""; public string? line; }
/// `cut` is drawn in the badge's own colour.
public sealed class Glyph { public string? fill; public string? line; public string? cut; }

public static class Icons
{
    const string EDGE = "#17201c";
    /// Keys (IconKind): food | production | gold | lore | culture | mana | fame.
    public static readonly Dictionary<string, IconDef> ICONS = new()
    {
        // a green apple
        ["food"] = new() { color = "#7cc24e", fill = "M12 7.5c-4-2.3-8.5 0-8.5 5 0 5.2 4.3 9.5 8.5 8 4.2 1.5 8.5-2.8 8.5-8 0-5-4.5-7.3-8.5-5z", line = "M12 7.5c0-2.2 1-4 3.2-4.8" },
        // a hammer
        ["production"] = new() { color = "#e8923f", fill = "M3 9l6-6 5.5 5.5-2 2 8.5 8.5-3 3-8.5-8.5-1.5 1.500z", line = "M6.5 6.500l5 5" },
        // a coin
        ["gold"] = new() { color = "#f3c94a", fill = "M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18z", line = "M12 7.500a4.5 4.5 0 1 0 0 9 4.5 4.5 0 0 0 0-9z" },
        // an open book
        ["lore"] = new() { color = "#62b6ea", fill = "M2.5 6c3.2-1.6 6.3-1.6 9.5 0 3.2-1.6 6.3-1.6 9.5 0v13c-3.2-1.6-6.3-1.6-9.5 0-3.2-1.6-6.3-1.6-9.5 0z", line = "M12 6v13 M5.5 9.500c1.5-.5 2.7-.5 4 0 M5.5 13c1.5-.5 2.7-.5 4 0 M14.5 9.500c1.3-.5 2.5-.5 4 0 M14.5 13c1.3-.5 2.5-.5 4 0" },
        // a temple front
        ["culture"] = new() { color = "#e884b8", fill = "M12 2.500l9.5 5.500v2h-19v-2z M5 11h3v7H5z M10.5 11h3v7h-3z M16 11h3v7h-3z M3 18.500h18v3H3z" },
        // a cut crystal
        ["mana"] = new() { color = "#b684ea", fill = "M12 2l6.5 7.500L12 22 5.5 9.500z", line = "M5.5 9.500h13 M12 2l-2.5 7.500L12 22l2.5-12.500z" },
        // a laurel star
        ["fame"] = new() { color = "#f4ecd6", fill = "M12 2.500l2.8 6 6.5.8-4.8 4.5 1.3 6.500L12 17l-5.8 3.3 1.3-6.500L2.7 9.300l6.5-.800z" },
    };

    static readonly Dictionary<string, Path2D> paths = new();
    static Path2D path(string d) { if (!paths.TryGetValue(d, out var p)) paths[d] = p = new Path2D(d); return p; }

    /// Draws an icon on a canvas, centred on (x, y).
    public static void drawIcon(Canvas2D ctx, string kind, double x, double y, double size)
    {
        var d = ICONS[kind]; double k = size / 24;
        ctx.save();
        ctx.translate(x - size / 2, y - size / 2); ctx.scale(k, k);
        ctx.lineJoin = "round"; ctx.lineCap = "round";
        ctx.fillStyle = Palette.Icon(kind, d.color); ctx.strokeStyle = EDGE; ctx.lineWidth = size < 14 ? 1.1 : 1.8; // access: the safe colour of a yield
        ctx.fill(path(d.fill)); ctx.stroke(path(d.fill));
        if (d.line != null) { ctx.globalAlpha *= 0.75; ctx.lineWidth = size < 14 ? 1.6 : 1.4; ctx.stroke(path(d.line)); }
        ctx.restore();
    }
    /// Icons and amounts in a row, centred on (x, y): the yield of a tile on the map.
    public static void drawYields(Canvas2D ctx, (string kind, double n)[] parts, double x, double y)
    {
        var shown = new List<(string kind, double n)>();
        foreach (var q in parts) if (q.n > 0) shown.Add(q);
        if (shown.Count == 0) return;
        double w = shown.Count * 21 + 3;
        ctx.fillStyle = "rgba(16,25,27,0.82)";
        ctx.beginPath(); ctx.roundRect(x - w / 2, y - 8, w, 16, 8); ctx.fill();
        ctx.font = "700 11px -apple-system, \"Segoe UI\", sans-serif"; ctx.textAlign = "left"; ctx.textBaseline = "middle"; ctx.fillStyle = "#f6f0de";
        for (int k = 0; k < shown.Count; k++)
        {
            var (kind, n) = shown[k];
            double lx = x - w / 2 + 3 + k * 21;
            drawIcon(ctx, kind, lx + 6, y, 13);
            ctx.fillStyle = "#f6f0de";
            ctx.fillText(Js.Str(n), lx + 13, y + 0.5);
        }
    }

    static string N(double v) => v.ToString("R", CultureInfo.InvariantCulture);
    static string dot(double x, double y, double r) => $"M{N(x - r)} {N(y)}a{N(r)} {N(r)} 0 1 0 {N(2 * r)} 0a{N(r)} {N(r)} 0 1 0 {N(-2 * r)} 0z";
    public static readonly Dictionary<string, Glyph> GLYPHS = new()
    {
        // resources
        ["grain"] = new() { line = "M12 22V6 M12 10l-4.5-3.5 M12 10l4.5-3.5 M12 14.5l-4.5-3.5 M12 14.5l4.5-3.5 M12 19l-4.5-3.5 M12 19l4.5-3.5", fill = "M12 1.5l2 3-2 3-2-3z" },
        ["game"] = new() { fill = $"M12 12c-3 0-5.5 3-5.5 5.5 0 2.2 2.3 3 5.5 3s5.5-.8 5.5-3C17.5 15 15 12 12 12z {dot(5.5, 10, 2)} {dot(9.7, 5.5, 2)} {dot(14.3, 5.5, 2)} {dot(18.5, 10, 2)}" },
        ["fish"] = new() { fill = "M2.5 12c3-5.5 9.5-6.5 13.5-2.500L21.5 5v14L16 14.500c-4 4-10.5 3-13.5-2.500z", cut = dot(7.5, 11, 1.2) },
        ["stone"] = new() { fill = "M3 20l2.5-7 5.5-5 4 3.5 5.5 3.500L21 20z", cut = "M10.5 8.500l1 5.5-3 6h1.300l3-6-1-5z" },
        ["gems"] = new() { fill = "M6.5 4h11L22 9.5 12 21 2 9.500z", cut = "M3.5 9h17v1.300h-17z M8.5 4.500l2.8 15h1.400l2.8-15h-1.400L12 15 9.9 4.500z" },
        ["silk"] = new() { line = "M3.5 7.500c4-3.5 8 3.5 17 0 M3.5 12c4-3.5 8 3.5 17 0 M3.5 16.500c4-3.5 8 3.5 17 0" },
        ["wine"] = new() { fill = $"{dot(8, 9, 3)} {dot(16, 9, 3)} {dot(12, 9, 3)} {dot(10, 14.5, 3)} {dot(14, 14.5, 3)} {dot(12, 19.5, 2.6)}", line = "M12 6V2.500l3-1" },
        ["spice"] = new() { fill = "M5.5 7.500c0 8 5.5 13.5 14.5 13.5-5.5-2.5-8.5-7-8.5-13.500z", line = "M8.5 7.500c0-2.5 1-4 3.5-5" },
        ["pearls"] = new() { fill = $"{dot(12, 10, 5.5)} M2.5 15c3 6.5 16 6.5 19 0-3 2.5-16 2.5-19 0z", cut = dot(10.3, 8.3, 1.4) },
        ["incense"] = new() { line = "M12 19c0-3-3.5-3.5-1.5-7s-1.5-4 .5-8", fill = "M6 18.500h12L16.5 22h-9z" },
        ["horses"] = new() { line = "M6.5 21v-9.500a5.5 5.5 0 0 1 11 0V21", fill = "M4.5 19.500h4V22h-4z M15.5 19.500h4V22h-4z" },
        ["iron"] = new() { fill = "M2.5 6.500h14c0 3 2 4.5 5 4.500v2.500h-6.500L14 16.500h3.500V20h-11v-3.500H10l-1-3C5.5 13.5 2.5 11 2.5 6.500z" },
        ["starmetal"] = new() { fill = "M12 1.500l2.7 7.8 7.8 2.7-7.8 2.700L12 22.500l-2.7-7.800L1.5 12l7.8-2.700z" },
        ["crystal"] = new() { fill = "M10.5 2l5 7-5 13.5-5-13.500z M18 11l3.5 3.500L18 22l-2.3-4.500z", cut = "M10 4.500l-.8 15h1.200l.8-15z" },
        // improvements
        ["farm"] = new() { line = "M3.5 8c3-2.5 5.5 2.5 8.5 0s5.5 2.5 8.5 0 M3.5 13c3-2.5 5.5 2.5 8.5 0s5.5 2.5 8.5 0 M3.5 18c3-2.5 5.5 2.5 8.5 0s5.5 2.5 8.5 0" },
        ["mine"] = new() { line = "M5 20.500L15.5 9", fill = "M7.5 4c6-1 11 2 13 8.5-3-4-7-6-13-6z" },
        ["lumbercamp"] = new() { line = "M6.5 21L14 8", fill = "M11.5 4.500l8.5 2.500c.5 4-1.5 7-5.5 8.500z" },
        ["pasture"] = new() { line = "M2.5 9.500h19 M2.5 15.500h19 M7 5v16 M17 5v16" },
        ["camp"] = new() { fill = "M12 3.500L2.5 20.500h19z", cut = "M12 11l-3 9.500h6z" },
        ["quarry"] = new() { fill = "M2.5 21v-6h6.500V9.500h6.500V4h6v17z" },
        ["plantation"] = new() { fill = "M12 22c-5.5-2-8-6.5-8-11.5 0-3 1-5.5 2-6.5 5.500 0 9.500 2.500 11.500 6.500 1.500 3.500.500 9-5.500 11.500z", cut = "M7 6.500c3 4 4.500 9 4.500 15h1.200c0-6.500-1.700-11.500-4.700-15.500z" },
        ["boats"] = new() { fill = "M2.5 14.500h19L18 21H6z M11 12.500V2.500l8 10z" },
        ["well"] = new() { line = "M6 21v-8.500h12V21 M3.5 12.500h17 M8 12.500V5.500h8v7 M12 5.500v9", fill = "M10.5 14h3v3.500h-3z" },
        // places
        ["ruin"] = new() { fill = "M4 20.500V9l3.500-1.500V20.500z M10.500 20.500V4h3.500v5l-1.500 1.500 1.500 2v8z M17 20.500v-8l3.500 1.500v6.500z M2.500 20h19v2h-19z" },
        ["lair"] = new() { fill = "M12 2.500a8.500 8.500 0 0 0-8.500 8.500c0 3.200 1.500 5.500 3.500 6.800V21h10v-3.200c2-1.300 3.500-3.600 3.500-6.800A8.500 8.500 0 0 0 12 2.500z", cut = $"{dot(8.7, 11, 2)} {dot(15.3, 11, 2)} M11.3 14.500h1.400l.8 2.500h-3z M10 18.500h1v2.500h-1z M13 18.500h1v2.500h-1z" },
        // quarters without a yield of their own
        ["garrison"] = new() { fill = "M12 2.500l8 2.500v6.500c0 5-3.500 8.500-8 10-4.500-1.500-8-5-8-10V5z", cut = "M11.3 5.500h1.400v13h-1.400z M6.500 10.300h11v1.400h-11z" },
        ["harbour"] = new() { line = "M12 7.500V21 M5 14c0 4 3 7 7 7s7-3 7-7 M8.500 10.500h7", fill = dot(12, 5, 2.4) },
    };
    /// Draws a badge glyph centred on (x, y) in a box `size` wide. Returns false if there is no picture for the key.
    public static bool drawGlyph(Canvas2D ctx, string key, double x, double y, double size, string ink, string ground)
    {
        if (!GLYPHS.TryGetValue(key, out var g)) return false;
        ctx.save();
        ctx.translate(x - size / 2, y - size / 2); ctx.scale(size / 24, size / 24);
        ctx.lineCap = "round"; ctx.lineJoin = "round";
        if (g.fill != null) { ctx.fillStyle = ink; ctx.fill(path(g.fill)); }
        if (g.line != null) { ctx.strokeStyle = ink; ctx.lineWidth = 2.4; ctx.stroke(path(g.line)); }
        if (g.cut != null) { ctx.fillStyle = ground; ctx.fill(path(g.cut)); }
        ctx.restore();
        return true;
    }
    /// The yield a quarter stands for, where it has one: its badge shows that icon.
    public static readonly Dictionary<string, string> QUARTER_ICON = new() { ["academy"] = "lore", ["market"] = "gold", ["forge"] = "production", ["sanctum"] = "mana", ["plaza"] = "culture" };

    // ---------- the interface's own glyphs ----------
    // One style: solid shapes in a single ink, with lines of one weight where a shape is a line, in a 24 x 24 box.
    // `cut` is detail inside a solid shape, drawn as a dark (or, on dark ink, light) veil so that it reads on any ground.
    static string box(double x, double y, double w, double h) => $"M{N(x)} {N(y)}h{N(w)}v{N(h)}h{N(-w)}z";
    static string poly(params double[] q) { var sb = new System.Text.StringBuilder(); for (int k = 0; k < q.Length; k += 2) sb.Append(k == 0 ? "M" : "L").Append(N(q[k])).Append(' ').Append(N(q[k + 1])); return sb.Append('z').ToString(); }
    /// A cog: `teeth` square teeth between the radii r0 and r1.
    static string gear(double cx, double cy, double r0, double r1, int teeth)
    {
        var q = new List<double>();
        for (int k = 0; k < teeth; k++)
        {
            double a = k * Math.PI * 2 / teeth, w = Math.PI / teeth;
            foreach (var (da, r) in new[] { (-w * 0.5, r0), (-w * 0.32, r1), (w * 0.32, r1), (w * 0.5, r0) }) { q.Add(cx + r * Math.Cos(a + da)); q.Add(cy + r * Math.Sin(a + da)); }
        }
        return poly(q.ToArray());
    }
    /// A teardrop with its point at the top (a small flame, an ear of grain): `r` is the radius of its round end.
    static string tear(double cx, double top, double r) =>
        $"M{N(cx)} {N(top)}c{N(r * 0.35)} {N(r * 1.3)} {N(r)} {N(r * 1.7)} {N(r)} {N(r * 2.7)}a{N(r)} {N(r)} 0 0 1 {N(-2 * r)} 0c0 {N(-r)} {N(r * 0.65)} {N(-r * 1.4)} {N(r)} {N(-r * 2.7)}z";
    /// A star of `n` sharp points between the radii r0 and r1.
    static string burst(double cx, double cy, double r0, double r1, int n)
    {
        var q = new List<double>();
        for (int k = 0; k < n * 2; k++) { double a = k * Math.PI / n - Math.PI / 2, r = k % 2 == 0 ? r1 : r0; q.Add(Math.Round(cx + r * Math.Cos(a), 2)); q.Add(Math.Round(cy + r * Math.Sin(a), 2)); }
        return poly(q.ToArray());
    }
    const string LEAF = "M4 20C4 10 10 4 20 4c0 10-6 16-16 16z";
    const string HEX = "M12 2.8l8 4.6v9.2l-8 4.6-8-4.600V7.400z";
    const string SHIELD = "M12 2.5l8 2.5v6.5c0 5-3.5 8.5-8 10-4.5-1.5-8-5-8-10V5z";
    const string HEART = "M12 20.5C5.5 15.5 3 12.3 3 8.8 3 6 5.1 4 7.7 4c1.700 0 3.300.9 4.300 2.400C13 4.900 14.600 4 16.300 4 18.900 4 21 6 21 8.800c0 3.500-2.500 6.700-9 11.700z";
    const string STAR = "M12 2.5l2.8 6 6.5.8-4.8 4.5 1.3 6.5L12 17l-5.8 3.3 1.3-6.5L2.7 9.3l6.5-.8z";
    const string SPARK = "M12 2l2.2 7.3L21.5 12l-7.3 2.7L12 22l-2.2-7.300L2.500 12l7.300-2.700z";
    const string BOOK = "M2.5 7c3.2-1.5 6.3-1.5 9.5 0 3.2-1.5 6.3-1.5 9.5 0v13c-3.2-1.5-6.3-1.5-9.5 0-3.2-1.5-6.3-1.5-9.5 0z";
    const string HORSE = "M7.5 19.5l1.300-6L5 11.500l3.800-6.500L9.500 2l2.500 2.500c4.500.5 7.500 4 7.500 9v6z";
    const string WINGS = "M2 6c5 0 8 1.500 10 5 2-3.500 5-5 10-5-1 3-1.500 5-1 8-2-1.500-3.500-1.500-4.500 0-.800-1.500-2-1.500-3 0-.500 2-1 3.500-1.500 5-.500-1.500-1-3-1.500-5-1-1.500-2.200-1.500-3 0-1-1.500-2.500-1.500-4.500 0 .500-3 0-5-1-8z";
    const string FLAME = "M12 2c1.500 3.500 5.500 6 5.500 11a5.500 5.500 0 0 1-11 0c0-2 1-3.500 2-4.500.300 1.500 1 2.500 2 3 .500-3 .500-6 1.500-9.500z";
    const string TENT = "M12 2l9.5 8h-19z M4.5 11.500h3V21h-3z M10.500 11.500h3V21h-3z M16.500 11.500h3V21h-3z";
    const string SPIRE = "M12 1.500l3 7V21H9V8.500z M5 14l3-2v9H5z M19 14l-3-2v9h3z";
    const string TOWER = "M10 8h4l1.500 13h-7z M9 5h6v2.500H9z M10.500 2h3v2.500h-3z";
    const string CRESCENT = "M19.500 14.800A8 8 0 1 1 9.200 4.500a6.500 6.500 0 0 0 10.300 10.300z";
    public static readonly Dictionary<string, Glyph> UI = new()
    {
        // ---- the frame of the screen ----
        ["menu"] = new() { line = "M4 7h16 M4 12h16 M4 17h16" },
        ["bell"] = new() { fill = "M12 3a6 6 0 0 0-6 6v4.500L4 17v1.500h16V17l-2-3.500V9a6 6 0 0 0-6-6z M9.800 20a2.300 2.300 0 0 0 4.400 0z" },
        ["close"] = new() { line = "M6 6l12 12 M18 6L6 18" },
        ["check"] = new() { line = "M5 12.500l4.500 4.500L19 7" },
        ["lock"] = new() { fill = box(5.5, 10.5, 13, 10.5), line = "M8.500 10.500V8a3.500 3.500 0 0 1 7 0v2.500", cut = dot(12, 15.5, 1.7) },
        ["up"] = new() { line = "M12 19V6 M6.500 11.500L12 6l5.500 5.500" },
        ["down"] = new() { line = "M12 5v13 M6.500 12.500L12 18l5.500-5.500" },
        ["back"] = new() { line = "M14.500 5.500L8 12l6.500 6.500" },
        ["hourglass"] = new() { fill = $"{box(6, 3, 12, 2)} {box(6, 19, 12, 2)} M7.5 6h9L12 12z M12 12l4.500 6h-9z" },
        ["play"] = new() { fill = "M7 4.500l12 7.500-12 7.500z" },
        ["gearwheel"] = new() { fill = gear(12, 12, 6.8, 9.6, 8), cut = dot(12, 12, 3) },
        ["compass"] = new() { fill = dot(12, 12, 9.5), cut = "M15.800 8.200l-2.300 5.300-5.300 2.300 2.300-5.300z" },
        // ---- what a unit or a city has ----
        ["heart"] = new() { fill = HEART },
        ["moves"] = new() { line = "M5 6l6 6-6 6 M13 6l6 6-6 6" },
        ["strength"] = new() { line = "M19.500 4.500L9 15 M6.200 12.200l5.600 5.600 M8.500 15.500L5 19" },
        ["ranged"] = new() { line = "M7 4C17 6 17 18 7 20 M7 4v16 M3 12h16 M15.500 8.500L19 12l-3.500 3.500" },
        ["shield"] = new() { fill = SHIELD },
        ["star"] = new() { fill = STAR },
        ["house"] = new() { fill = "M12 3l9.500 8.500h-2.500v9h-14v-9H2.500z", cut = box(10, 14, 4, 6.5) },
        ["smile"] = new() { fill = dot(12, 12, 9.5), cut = $"{dot(8.7, 10, 1.3)} {dot(15.3, 10, 1.3)} M7.500 13.500c1 2.500 2.700 3.700 4.500 3.700s3.500-1.200 4.500-3.700l-1.200-.500c-.800 1.900-2 2.900-3.300 2.900s-2.500-1-3.300-2.900z" },
        ["people"] = new() { fill = $"{dot(12, 7.5, 3.8)} M4.500 21c0-4.500 3.300-7.500 7.500-7.500s7.500 3 7.500 7.500z" },
        ["sprout"] = new() { line = "M12 21v-9", fill = "M12 12C12 7.500 8.500 5 4 5c0 4.500 3.500 7 8 7z M12 14c0-4 3-6.500 8-6.500 0 4-3 6.500-8 6.500z" },
        ["flask"] = new() { fill = "M9 3h6v1.800h-1v5l5.500 9c.600 1-.100 2.200-1.300 2.200H5.800c-1.200 0-1.900-1.200-1.300-2.200l5.500-9v-5H9z", cut = "M8.300 15h7.400l1.800 3.200H6.500z" },
        ["scales"] = new() { line = "M12 3.500V20 M7 20h10 M5 7h14", fill = "M2.500 13l2.500-6 2.500 6a2.500 2.500 0 0 1-5 0z M16.500 13l2.500-6 2.500 6a2.500 2.500 0 0 1-5 0z" },
        ["bolt"] = new() { fill = "M13.500 2L5 13.500h5.500L9.500 22 19 9.500h-6z" },
        ["route"] = new() { line = "M4 17c4-11 12-11 16 0", fill = $"{dot(4, 17, 2.4)} {dot(20, 17, 2.4)}" },
        // ---- loyalty, supply and rule ----
        // a hanging banner with a heart; a barrel, and one struck through; a crown cracked down the middle; a barred ring; a warning lozenge
        ["loyalty"] = new() { fill = "M5 3h14v13.500l-7 5-7-5z", cut = "M12 15c-3.200-2.400-4.500-3.900-4.500-5.700 0-1.400 1.100-2.500 2.400-2.500.800 0 1.600.400 2.100 1.200.500-.800 1.300-1.200 2.100-1.200 1.300 0 2.400 1.100 2.400 2.500 0 1.800-1.300 3.300-4.500 5.700z" },
        ["supply"] = new() { fill = "M7 3h10c1.700 3 2.500 6 2.500 9s-.800 6-2.500 9H7c-1.700-3-2.500-6-2.500-9S5.300 6 7 3z", cut = $"{box(5, 7.6, 14, 1.4)} {box(5, 15, 14, 1.4)}" },
        ["illsupplied"] = new() { line = "M7.500 3.500h9c1.500 2.800 2.200 5.600 2.200 8.500s-.700 5.700-2.200 8.500h-9C6 17.700 5.300 14.900 5.300 12S6 6.300 7.500 3.500z M3.500 20.500l17-17" },
        ["turmoil"] = new() { fill = $"M3 7.500l5 4.500 4-7.500 4 7.500 5-4.500-2 10H5z {box(5, 19.2, 14, 2.3)}", cut = "M12.300 4.500l-2.300 5.500 2.600 1.800-2.100 5.700 1.300 4 1.200-.300-1-3.600 2.400-6.400-2.600-1.800 1.700-4.100z" },
        ["closed"] = new() { line = $"{dot(12, 12, 8.5)} M6 6l12 12" },
        ["restless"] = new() { fill = poly(12, 1.5, 22.5, 12, 12, 22.5, 1.5, 12), cut = $"{box(10.9, 6.5, 2.2, 7.5)} {dot(12, 17.2, 1.4)}" },
        // ---- the map's lenses ----
        ["realm"] = new() { fill = $"M3 7.500l5 4.500 4-7.500 4 7.500 5-4.500-2 10H5z {box(5, 19.2, 14, 2.3)}" },
        ["lens-yields"] = new() { line = HEX, fill = $"{dot(9, 10.3, 1.8)} {dot(15, 10.3, 1.8)} {dot(12, 15, 1.8)}" },
        ["lens-borders"] = new() { line = "M13.600 3.700l4.800 2.800 M20 9.200v5.600 M18.400 17.500l-4.800 2.800 M10.400 20.300l-4.800-2.800 M4 14.800V9.200 M5.600 6.500l4.800-2.800", fill = "M9.800 7.500h1.600v9.500H9.800z M11.400 7.500l5.100 2.700-5.100 2.700z" },
        ["lens-resources"] = new() { fill = "M6.500 4h11L22 9.500 12 21 2 9.500z", cut = "M3.500 9h17v1.300h-17z M8.500 4.500l2.800 15h1.400l2.800-15h-1.400L12 15 9.900 4.500z" },
        ["spells"] = new() { fill = $"M10 4l1.900 6.100L18 12l-6.100 1.900L10 20l-1.900-6.100L2 12l6.100-1.900z M18.500 2.500l.9 2.600 2.600.9-2.600.9-.9 2.600-.9-2.600-2.600-.9 2.600-.9z" },
        // ---- orders ----
        ["found"] = new() { line = "M7 21V3.500", fill = $"M7 4h11.500l-3 4 3 4H7z {box(3.5, 20, 9, 1.8)}" },
        ["sleep"] = new() { fill = CRESCENT, line = "M14.500 3.500H19l-4.500 4.500H19" },
        ["fortify"] = new() { fill = SHIELD, cut = "M7.500 8.500l4.500 3.500 4.500-3.500v2.600l-4.500 3.500-4.500-3.500z" },
        ["skip"] = new() { fill = "M4 5.500l8 6.500-8 6.500z M12 5.500l8 6.500-8 6.500z" },
        ["swap"] = new() { line = "M5 8.500h13 M14.500 5L18 8.500 14.500 12 M19 15.500H6 M9.500 12L6 15.500 9.500 19" },
        ["disband"] = new() { fill = dot(12, 12, 9.5), cut = box(7, 10.8, 10, 2.4) },
        ["rest"] = new() { fill = HEART, cut = "M11 8h2v2.500h2.500v2H13V15h-2v-2.500H8.500v-2H11z" },
        ["wake"] = new() { fill = dot(12, 12, 4.5), line = "M12 2.500v3 M12 18.500v3 M2.500 12h3 M18.500 12h3 M5.300 5.300l2.100 2.100 M16.600 16.600l2.100 2.100 M5.300 18.700l2.100-2.100 M16.600 7.400l2.100-2.100" },
        ["explore"] = new() { fill = dot(12, 12, 9.5), cut = "M15.800 8.200l-2.300 5.300-5.300 2.300 2.300-5.300z" },
        ["stop"] = new() { fill = dot(12, 12, 9.5), cut = box(8.5, 8.5, 7, 7) },
        // landing from a ship: a hull, and an arrow stepping off it onto the shore
        ["land"] = new() { fill = "M1.500 15h11l-2.200 5H3.800z", line = "M7 12.500V7.500h9.500 M13.500 4.500l3 3-3 3 M16.500 7.500V20 M14 20h8" },
        ["pillage"] = new() { fill = FLAME, cut = "M12 14c1 1.200 1.800 2 1.800 3.300a1.800 1.800 0 0 1-3.600 0c0-1.300.800-2.100 1.800-3.300z" },
        ["upgrade"] = new() { line = "M6 12.500l6-6 6 6 M6 18.500l6-6 6 6" },
        ["attack"] = new() { line = "M5 4.500L16 15.500 M19 4.500L8 15.500 M13.500 18.500l5-5 M10.500 18.500l-5-5 M17 17l2.500 2.500 M7 17l-2.500 2.500" },
        ["road"] = new() { fill = "M9 3h6l4 18H5z", cut = $"{box(11.4, 5, 1.2, 3)} {box(11.3, 10.5, 1.4, 3.5)} {box(11.2, 16.5, 1.6, 3.5)}" },
        ["repair"] = new() { fill = "M20.500 7a5 5 0 0 1-6.800 4.700L6.500 19A1.800 1.800 0 0 1 4 16.500l7.300-7.200A5 5 0 0 1 17 3.500l-3 3 .500 3 3 .500z" },
        ["buytile"] = new() { line = HEX, fill = "M11 8h2v3h3v2h-3v3h-2v-3H8v-2h3z" },
        ["city"] = new() { fill = "M3 21v-9h2.500v-2h2v2h2V6L12 3l2.500 3v6h2v-2h2v2H21v9z", cut = box(10.7, 16, 2.6, 5) },
        ["promote"] = new() { fill = "M12 3l7 5v3.500l-7-5-7 5V8z M12 10.500l7 5V19l-7-5-7 5v-3.500z" },
        ["gift"] = new() { fill = $"{box(4, 9, 16, 3.5)} {box(5.5, 13.5, 13, 7.5)}", line = "M12 9C10 4 5.500 5 7 8 M12 9c2-5 6.500-4 5-1", cut = box(11, 9, 2, 12) },
        // ---- units ----
        ["warrior"] = new() { line = "M9.500 2.500V22", fill = "M9.500 8l5.500-4c3.200 1.200 5 3.700 5 6.700s-1.800 5.500-5 6.700l-5.500-4z" },
        ["swordsman"] = new() { fill = $"M12 2l2 3v10h-4V5z {box(7, 15, 10, 2)} {box(11, 17, 2, 3.5)} {dot(12, 21.2, 1.3)}" },
        ["champion"] = new() { fill = SHIELD, cut = $"{box(11.2, 6, 1.6, 10.5)} {box(8.8, 13, 6.4, 1.6)}" },
        ["spearman"] = new() { line = "M9 22V9", fill = "M9 1.500l3 5-3 4-3-4z M10.500 11.500h9l-2.500 2.500 2.500 2.500h-9z" },
        ["pikeman"] = new() { line = "M6 21L16.500 5 M18 21L7.500 5", fill = "M18 2.500l.300 4.500-3.800-2.400z M6 2.500l-.300 4.500 3.800-2.400z" },
        ["archer"] = new() { line = "M7 4C17 6 17 18 7 20 M7 4v16 M3 12h16 M15.500 8.500L19 12l-3.500 3.500" },
        ["crossbowman"] = new() { line = "M12 5v16 M4.500 10c3-4.500 12-4.500 15 0 M4.500 10l7.500 3.500 7.500-3.500 M9.500 21h5", fill = "M12 1.500l2.400 4h-4.800z" },
        ["horseman"] = new() { fill = HORSE, cut = dot(10.8, 8.8, 1.1) },
        ["knight"] = new() { fill = $"{HORSE} {box(4.5, 20, 16, 2)}", cut = dot(10.8, 8.8, 1.1), line = "M21 2.500l-4 4" },
        ["catapult"] = new() { line = "M3 19h18 M6.500 19l5.500-7 5.500 7 M12 12L5.500 5.500", fill = $"{dot(5, 5, 2.6)} {dot(7, 20, 2)} {dot(17, 20, 2)}" },
        ["trebuchet"] = new() { line = "M3 21h18 M7.500 21L12 10l4.500 11 M4.500 5.500L19 13", fill = $"{box(16.5, 12.5, 5, 5)} {dot(4.5, 5.5, 2.2)}" },
        ["scout"] = new() { fill = "M2 12c3-5 6.500-7 10-7s7 2 10 7c-3 5-6.500 7-10 7s-7-2-10-7z", cut = dot(12, 12, 3.7) },
        ["ranger"] = new() { line = "M5.500 18.500L18 6", fill = "M20.500 3.500l-1 6.300-5.300-5.300z M3 21l1-5 4 4z" },
        ["mage"] = new() { line = "M8 22L13.500 8.500", fill = $"{dot(15, 5.5, 3.4)} M5 4l.800 2.200L8 7l-2.200.800L5 10l-.800-2.200L2 7l2.200-.800z" },
        ["archmage"] = new() { fill = "M12 1.500l5 13.500H7z M2.500 17c5.500-2.800 13.500-2.800 19 0v3c-5.500-2.300-13.500-2.300-19 0z", cut = "M12 7l.9 2 2.100.300-1.500 1.500.4 2.100-1.900-1-1.900 1 .4-2.100L9 9.300l2.100-.300z" },
        ["galley"] = new() { fill = $"M2 13h20l-3 5.500H5z {box(6.5, 3, 11, 6.5)}", line = "M12 9.500V13 M3 22c2-1.400 4-1.400 6 0s4 1.400 6 0 4-1.400 6 0" },
        ["warship"] = new() { fill = "M2 15.500h20l-3 5.500H5z M11 2.500v11.500H4.500z M13 5.500V14h6z" },
        ["manofwar"] = new() { fill = $"M2 16h20l-2.500 5.500h-15z {box(4.5, 8, 5, 6.5)} {box(10.5, 3, 5.5, 11.5)} {box(17, 8.5, 4.5, 6)}" },
        ["settler"] = new() { fill = $"M3 9.500c0-3 2.500-5.500 6-5.500h6c3.500 0 6 2.500 6 5.500V15H3z {dot(7.5, 18, 3)} {dot(16.5, 18, 3)}", cut = $"{dot(7.5, 18, 1.1)} {dot(16.5, 18, 1.1)} {box(8.8, 4.5, 1, 10)} {box(14.2, 4.5, 1, 10)}" },
        ["builder"] = new() { line = "M17.500 3.500l3 3 M19 5L9.500 14.500", fill = "M4 20c0-3 1.500-6 4.500-7.500l3 3C10 18.500 7 20 4 20z" },
        ["drakerider"] = new() { fill = WINGS },
        ["warlord"] = new() { fill = "M6 21v-8c0-4 2.500-6.500 6-6.500s6 2.500 6 6.500v8l-3-1.500V14H9v5.500z M3 3c0 4 1.500 6.500 4.500 7.500l1-2C6.500 8 5 6 5 3z M21 3c0 4-1.500 6.500-4.500 7.500l-1-2C17.500 8 19 6 19 3z" },
        ["pathfinder"] = new() { fill = "M12 2l2.500 7.500L22 12l-7.500 2.500L12 22l-2.500-7.500L2 12l7.500-2.500z", cut = dot(12, 12, 1.7) },
        ["sage"] = new() { fill = "M2.500 10c3.200-1.500 6.300-1.500 9.500 0 3.200-1.500 6.300-1.500 9.500 0v11c-3.200-1.500-6.300-1.500-9.500 0-3.200-1.500-6.300-1.500-9.500 0z M12 1l1.100 2.300 2.500.400-1.800 1.800.4 2.500L12 6.800 9.800 8l.4-2.500-1.800-1.800 2.500-.400z", cut = box(11.4, 10, 1.2, 11) },
        // ---- quarters (garrison and harbour are among the map's badges) ----
        ["academy"] = new() { fill = BOOK, cut = $"{box(11.4, 7, 1.2, 13)} M5 10.500c1.500-.6 3-.6 4.500 0v1.200c-1.500-.6-3-.6-4.500 0z M14.500 10.500c1.500-.6 3-.6 4.500 0v1.200c-1.500-.6-3-.6-4.500 0z" },
        ["market"] = new() { fill = $"M3 4h18l1 5a2.500 2.500 0 0 1-5 0 2.500 2.500 0 0 1-5 0 2.500 2.500 0 0 1-5 0 2.500 2.500 0 0 1-5 0z {box(4.5, 13, 15, 8)}", cut = box(10, 15.5, 4, 5.5) },
        ["forge"] = new() { fill = "M2.500 6.500h14c0 3 2 4.500 5 4.500v2.500H15L14 16.500h3.500V20h-11v-3.500H10l-1-3C5.500 13.500 2.500 11 2.500 6.500z" },
        ["sanctum"] = new() { fill = "M12 2l6.500 7.500L12 22 5.500 9.500z", cut = "M5.900 9.100h12.200v1.100H5.900z M11.400 3.500h1.200V20h-1.200z" },
        ["plaza"] = new() { fill = $"M3 16h18l-2 5H5z {box(10.6, 9, 2.8, 7)} {dot(12, 6, 1.7)}", line = "M12 8.500c-3-4.500-6.500-2-6.500 1.500 M12 8.500c3-4.500 6.500-2 6.500 1.500" },
        // ---- buildings ----
        ["granary"] = new() { fill = "M5 21V9.500C5 6 8 3 12 3s7 3 7 6.500V21z", cut = $"{box(10, 14.5, 4, 6.5)} {box(5, 9.6, 14, 1.2)}" },
        ["monument"] = new() { fill = $"M12 2l2.500 3.500 1 12.500h-7l1-12.500z {box(6, 19, 12, 2.5)}" },
        ["walls"] = new() { fill = "M3 21V7h3.500v3H10V7h4v3h3.500V7H21v14z", cut = "M10 21v-5.500a2 2 0 0 1 4 0V21z" },
        ["watermill"] = new() { line = $"{dot(12, 10.5, 7.5)} M12 3v15 M4.500 10.500h15 M6.700 5.200l10.600 10.600 M17.300 5.200L6.700 15.800 M3 21.500c2-1.500 4-1.500 6 0s4 1.500 6 0 4-1.500 6 0" },
        ["deepmine"] = new() { fill = $"M3 10h18l-2 7.500H5z {dot(8, 20, 2)} {dot(16, 20, 2)} M5.500 9l2.500-4 2.500 4z M11 9l3.500-5.500L18 9z" },
        ["tavern"] = new() { fill = $"{box(5, 7.5, 11, 13)} M4 7a2.600 2.600 0 0 1 4-2 3 3 0 0 1 5 0 2.600 2.600 0 0 1 4 2v1.500H4z", line = "M16 10.500h2.500a2 2 0 0 1 2 2v2.500a2 2 0 0 1-2 2H16", cut = $"{box(8, 11, 1.3, 7)} {box(11.7, 11, 1.3, 7)}" },
        ["aqueduct"] = new() { fill = "M2 5.500h20V21h-3v-6a3 3 0 0 0-6 0v6h-2v-6a3 3 0 0 0-6 0v6H2z" },
        ["library"] = new() { fill = $"{box(3.5, 4, 4, 16.5)} {box(9, 4, 4, 16.5)} M14.800 6.600l3.800-1 3.600 14-3.800 1z {box(2.5, 20.5, 19.5, 1.5)}" },
        ["college"] = new() { fill = "M12 4L1.500 9 12 14l10.500-5z M6 12.800v4c2 2.300 10 2.300 12 0v-4l-6 2.900z", line = "M21.500 9.500v6" },
        ["bazaar"] = new() { fill = TENT },
        ["countinghouse"] = new() { fill = $"{box(3, 17.5, 8, 3.5)} {box(3, 13, 8, 3.5)} {box(13, 17.5, 8, 3.5)} {box(13, 13, 8, 3.5)} {box(13, 8.5, 8, 3.5)} {box(13, 4, 8, 3.5)}" },
        ["workshop"] = new() { fill = gear(12, 12, 6.8, 9.6, 8), cut = dot(12, 12, 3) },
        ["foundry"] = new() { fill = "M3.500 4h13l-1.500 7h-10z M19.500 10c1 1.500 1.500 2.300 1.500 3.200a1.500 1.500 0 0 1-3 0c0-.9.500-1.700 1.500-3.200z M5 17h11l1.500 4h-14z", line = "M16.500 5.500h3" },
        ["shrine"] = new() { fill = $"M12 2.500c2 2.500 3 4 3 5.500a3 3 0 0 1-6 0c0-1.500 1-3 3-5.500z {box(5, 13, 14, 2.5)} {box(7, 16.5, 10, 4.5)}" },
        ["spire"] = new() { fill = SPIRE },
        ["theatre"] = new() { fill = "M4 4c5 1.500 11 1.500 16 0v8c0 5-3.500 9-8 9s-8-4-8-9z", cut = "M7 9.500c1-1 2.500-1 3.500 0-1 1-2.500 1-3.500 0z M13.500 9.500c1-1 2.500-1 3.500 0-1 1-2.500 1-3.500 0z M8 14.500c2.500 2 5.500 2 8 0-1 3-2.500 4-4 4s-3-1-4-4z" },
        ["greathall"] = new() { fill = $"M3 21V11l9-6 9 6v10z {box(11.3, 1, 1.4, 4.5)} M12.700 1l4 1.300-4 1.300z", cut = "M9.500 21v-5.500a2.500 2.500 0 0 1 5 0V21z" },
        ["barracks"] = new() { line = "M7 22V2.500", fill = "M8.500 3.500h11.500v10l-5.700-2.800-5.800 2.800z" },
        ["armoury"] = new() { fill = "M12 2.500c-4.500 0-7.500 3.500-7.500 8V19l4 2.500V15h7v6.500l4-2.500v-8.500c0-4.500-3-8-7.500-8z", cut = $"{box(7, 10, 10, 2)} {box(11.2, 10, 1.6, 5)}" },
        ["lighthouse"] = new() { fill = TOWER, line = "M4 3.500l3 1.500 M4 9l3-1.500 M20 3.500l-3 1.500 M20 9l-3-1.500" },
        ["shipyard"] = new() { line = "M3 11h18 M3 11c0 5.500 4 9 9 9s9-3.500 9-9 M12 4v16 M7.500 11v7.300 M16.500 11v7.300" },
        // ---- wonders ----
        ["gardens"] = new() { fill = $"{dot(12, 7.5, 5)} {box(11, 12, 2, 4)} {box(6, 16, 12, 2.4)} {box(3, 19, 18, 2.5)}" },
        ["records"] = new() { fill = $"{box(5, 5, 14, 14)} {box(3, 3, 18, 2.6)} {box(3, 18.4, 18, 2.6)}", cut = $"{box(8, 8, 8, 1.3)} {box(8, 11.3, 8, 1.3)} {box(8, 14.6, 5, 1.3)}" },
        ["beacon"] = new() { fill = "M12 1.500c1.500 3 4 4.500 4 8a4 4 0 0 1-8 0c0-1.500.500-2.500 1.500-3.500.300 1 .800 1.500 1.500 2 0-2.500.300-4 1-6.500z M5 15h14l-2 3.500H7z M10.500 18.500h3V22h-3z" },
        ["anvil"] = new() { fill = "M3 9.500h12.500c0 2.500 1.500 3.500 4.500 3.500v2h-5.500l-1 2.500h3V21h-10v-3.500h3l-1-2.500C6 15 3 13 3 9.500z M12 1l1 2.200 2.400.300-1.700 1.700.400 2.400-2.100-1.100-2.100 1.100.400-2.400-1.700-1.700 2.400-.300z" },
        ["moonwell"] = new() { fill = "M16 9A6 6 0 1 1 9 2.500 4.800 4.800 0 0 0 16 9z M4 14.500h16l-2 7H6z", cut = "M6.500 16.500h11v1.200h-11z" },
        ["heroeshall"] = new() { fill = $"M7 3h10v5a5 5 0 0 1-10 0z {box(11, 13, 2, 4)} {box(7.5, 17.5, 9, 3.5)}", line = "M7 5H4c0 3 1 4.500 3.500 5 M17 5h3c0 3-1 4.500-3.500 5" },
        ["cloudforge"] = new() { fill = "M6.500 13a4 4 0 0 1 .800-7.900A5.500 5.500 0 0 1 17.800 6a3.600 3.600 0 0 1-.300 7z M12.500 14L8.500 19h3l-1 3.500L15 17h-3l1-3z" },
        ["grandbazaar"] = new() { fill = $"M12 4l9.500 7h-19z M4.500 12.500h3V21h-3z M10.500 12.500h3V21h-3z M16.500 12.500h3V21h-3z M12 .5l.7 1.500 1.600.200-1.200 1.100.300 1.600-1.400-.800-1.400.800.300-1.600-1.200-1.100 1.600-.200z" },
        ["skyspire"] = new() { fill = $"M12 5l2.500 6V21h-5V11z M6 15l2.500-1.500V21H6z M18 15l-2.500-1.500V21H18z M12 .5l.8 1.700 1.900.300-1.400 1.300.3 1.900-1.600-.9-1.600.9.3-1.900-1.400-1.300 1.900-.300z" },
        ["greatwork"] = new() { fill = dot(12, 12, 5), line = $"{dot(12, 12, 9.3)} M12 .8v2 M12 21.200v2 M.8 12h2 M21.200 12h2" },
        ["mirror"] = new() { fill = $"{dot(12, 9, 7)} {box(10.8, 15.5, 2.4, 3.5)} {box(6, 19, 12, 2.5)}", cut = "M8 8.5a4.5 4.5 0 0 1 3.5-3.6v1.600a3 3 0 0 0-2 2z" },
        ["emberthrone"] = new() { fill = $"M6 4.500l1.500-3 1.500 3 1.500-3L12 4.500l1.500-3 1.500 3 1.500-3 1.500 3V13H6z {box(3.5, 13, 17, 3)} {box(5, 16, 2.6, 5.5)} {box(16.4, 16, 2.6, 5.5)}", cut = "M11.200 6l2.200 2.400-1.500 1.400 1.400 2.200h-1.300L10.700 9.800l1.400-1.400-2-2.400z" },
        ["standingstones"] = new() { fill = $"{box(5.5, 9.5, 4, 11.5)} {box(14.5, 9.5, 4, 11.5)} {box(4.5, 6, 15, 3)} M1 21l.6-7.500 2.400-.8.400 8.300z M23 21l-.6-7.500-2.400-.8-.4 8.300z {dot(12, 17.500, 1.600)}" },
        ["sunpyramid"] = new() { fill = $"M9.500 7h5v3.500H17V14h2.500v3.500H22V21H2v-3.500h2.500V14H7v-3.500h2.500z M12 1.500l3 4.500H9z", cut = $"{box(11, 10.500, 2, 10.500)}" },
        ["starfall"] = new() { fill = $"M4 12.500a8 7.500 0 0 1 16 0z {box(5, 12.500, 14, 8.500)} M4.500 .5l1 2.500 2.500 1-2.500 1-1 2.500-1-2.500-2.500-1 2.500-1z", line = "M13.500 9l6.500-6", cut = "M11 6h2v6.500h-2z M10.500 21v-3.500a1.500 1.500 0 0 1 3 0V21z" },
        ["ironbastion"] = new() { fill = "M4 3h3.200v3h2.400V3h4.800v3h2.400V3H20v18H4z", cut = $"{box(4, 10, 16, 1.300)} {box(4, 14.500, 16, 1.300)} M9.500 21v-3a2.500 2.500 0 0 1 5 0v3z" },
        ["arcanenexus"] = new() { fill = $"M12 1.500l2 4.500v14h-4V6z M5 6.500l2 3-2 3-2-3z M19 6.500l2 3-2 3-2-3z M6.500 14.500l1.500 2.200-1.500 2.200L5 16.700z M17.500 14.500l1.500 2.200-1.500 2.200-1.500-2.200z {box(4, 20, 16, 2)}" },
        ["eternalforum"] = new() { fill = $"M5 10a7 6.500 0 0 1 14 0z {box(11.300, 1, 1.400, 3)} {box(3.500, 10, 17, 2)} {box(5, 12.500, 2, 6)} {box(9, 12.500, 2, 6)} {box(13, 12.500, 2, 6)} {box(17, 12.500, 2, 6)} {box(3, 19, 18, 2.500)}" },
        ["admiralty"] = new() { fill = $"{dot(12, 3.800, 2.200)} M2.800 15.500l1.700-3.200 1.700 3.200z M17.800 15.500l1.700-3.200 1.700 3.200z", cut = dot(12, 3.800, 0.900), line = "M12 6v15 M7.500 9h9 M4.500 14.500c0 4 3.300 6.500 7.500 6.500s7.500-2.500 7.500-6.500" },
        // ---- research that has no picture among the things it opens ----
        ["runes"] = new() { fill = "M7 3h10l3 5v13H4V8z", cut = $"{box(11.3, 7, 1.4, 10.5)} M12 9.500l3.500-2 .700 1.200-3.500 2z M12 13.500l3.500-2 .700 1.200-3.500 2z" },
        ["irrigation"] = new() { fill = "M12 2c3 4 4.500 6 4.500 8a4.500 4.500 0 0 1-9 0c0-2 1.500-4 4.500-8z", line = "M3 17.500c3-2 6 2 9 0s6 2 9 0 M3 21.500c3-2 6 2 9 0s6 2 9 0" },
        ["target"] = new() { line = $"{dot(12, 12, 8)} M12 1.500v5 M12 17.500v5 M1.500 12h5 M17.500 12h5", fill = dot(12, 12, 2.6) },
        // ---- magic: a picture for each school, and one for each spell under "sp-" and its id (ForSpell) ----
        // a leaf with its vein; a flame of three tongues; an eye under rays; a disc with a darker disc across it
        ["school-life"] = new() { fill = LEAF, cut = "M6.3 16.800L16.800 6.300l.900.900L7.200 17.700z" },
        ["school-flame"] = new() { fill = "M12 1.500c1 3.500 5.500 6 5.500 11.500 0 .800-.100 1.500-.400 2.200 1-.700 1.700-1.800 2-3.200 1.200 1.500 1.900 3.300 1.900 5 0 3.300-4 5.500-9 5.500s-9-2.200-9-5.500c0-2.500 1.200-4.500 2.800-6 .200 1.500.800 2.600 1.700 3.300C7.300 9.500 9.500 5.500 12 1.500z", cut = "M12 13c1.500 1.800 2.600 3 2.600 4.800a2.600 2.600 0 0 1-5.200 0c0-1.800 1.100-3 2.600-4.800z" },
        ["school-sight"] = new() { fill = "M2 14c3-5 6.500-7 10-7s7 2 10 7c-3 5-6.500 7-10 7s-7-2-10-7z", cut = dot(12, 14, 3.4), line = "M12 1.500v2.500 M5.500 3l1.300 2.200 M18.500 3l-1.300 2.200" },
        ["school-shadow"] = new() { fill = dot(12, 12, 9.5), cut = dot(14.3, 9.7, 6.3) },
        // Life: a healer's cross; a tied sheaf; a leaf inside a turning arrow; a sheltering arch with a heart; a halo over a star
        ["sp-mend"] = new() { fill = "M9.300 3h5.400v6.300H21v5.400h-6.300V21H9.300v-6.300H3V9.300h6.300z" },
        ["sp-harvest"] = new() { line = "M12 21.500V10 M12 21.500L6.500 10.500 M12 21.500l5.500-11", fill = $"{tear(12, 2, 2.7)} {tear(5.6, 3.6, 2.5)} {tear(18.4, 3.6, 2.5)} {box(8.6, 15.2, 6.8, 2.4)}" },
        ["sp-regrowth"] = new() { line = "M19.500 12.500a7.500 7.500 0 1 1-2.600-6.200 M17.500 2.300v4.500H13", fill = "M12 8c2.600 1.300 3.800 3.200 3.800 4.900 0 1.900-1.600 3.300-3.800 3.900-2.200-.600-3.800-2-3.800-3.900C8.200 11.200 9.400 9.300 12 8z" },
        ["sp-sanctuary"] = new() { fill = "M3 21.500V13a9 9 0 0 1 18 0v8.500z", cut = "M12 19c-3.300-2.500-4.700-4.100-4.700-6 0-1.500 1.200-2.600 2.500-2.600.900 0 1.700.500 2.200 1.300.500-.800 1.300-1.300 2.200-1.300 1.300 0 2.500 1.100 2.500 2.600 0 1.900-1.400 3.500-4.700 6z" },
        ["sp-hallow"] = new() { line = "M5.500 5a6.500 2.400 0 1 0 13 0a6.500 2.400 0 1 0-13 0z", fill = "M12 9l1.900 5.100L19 16l-5.100 1.900L12 23l-1.900-5.100L5 16l5.100-1.900z" },
        // Flame: a flame with a bolt in it; an arrow with the wind behind it; three flames in a row; a falling stone; a horn that sounds
        ["sp-firebolt"] = new() { fill = FLAME, cut = "M13 8.500l-3.200 5.300h2.300l-.800 4.200 3.500-5.700h-2.400z" },
        ["sp-haste"] = new() { fill = "M12.500 4.500l9.500 7.500-9.500 7.500v-4.700H8.500V9.200h4z", line = "M2 8.500h4.500 M2 15.500h4.500 M3.500 12h2" },
        ["sp-flamewall"] = new() { fill = $"{tear(5.5, 5.5, 2.7)} {tear(12, 2, 3.3)} {tear(18.5, 5.500, 2.7)} {box(2.5, 19.5, 19, 2.5)}" },
        ["sp-meteor"] = new() { fill = poly(3.5, 14.5, 7.5, 11, 12.5, 11.5, 14, 16, 11, 20.5, 5.5, 20.5), line = "M13.500 9.500L21 2 M17 13.500l4.500-4.500 M9.500 7.500L14 3" },
        ["sp-warcall"] = new() { fill = $"{poly(2.5, 9.5, 5.5, 9.5, 14.5, 4.5, 14.5, 19.5, 5.5, 14.5, 2.5, 14.5)} {box(5.5, 15, 3, 5.5)}", line = "M17.500 9c1.300 1.700 1.300 4.300 0 6 M20 6.500c2.600 3.200 2.600 7.800 0 11" },
        // Sight: a spyglass; an eye struck through; a seeing-stone on its stand; a coil that draws the mind; an eye in a triangle
        ["sp-farsight"] = new() { fill = $"{poly(2.5, 16.5, 12.5, 8.8, 15.2, 12.300, 5.2, 20)} {poly(13.5, 6.200, 17.500, 3.200, 21.800, 8.800, 17.800, 11.800)}", line = "M8 18.500L6 22.500 M8 18.500l3.500 3.500" },
        ["sp-veil"] = new() { line = "M2.500 12c3-4.500 6-6.500 9.500-6.500s6.500 2 9.500 6.500c-3 4.500-6 6.500-9.500 6.500S5.500 16.500 2.500 12z M4.500 21L19.500 3", fill = dot(12, 12, 2.7) },
        ["sp-scry"] = new() { fill = $"{dot(12, 10, 7.7)} M6 21.500l2.300-4h7.400l2.300 4z", cut = "M7.800 8.500c.800-2 2.400-3.200 4.400-3.300v1.400c-1.400.100-2.500 1-3.100 2.400z" },
        ["sp-sway"] = new() { line = "M12 12a1.500 1.500 0 0 1 3 0a3.500 3.500 0 0 1-7 0a5.500 5.500 0 0 1 11 0a7.500 7.500 0 0 1-15 0" },
        ["sp-foresight"] = new() { line = "M12 2.500L22 20.500H2z", fill = "M6.500 15c1.800-2.600 3.600-3.700 5.500-3.700s3.700 1.100 5.500 3.700c-1.800 2.600-3.600 3.700-5.500 3.700S8.300 17.600 6.500 15z", cut = dot(12, 15, 1.7) },
        // Shadow: bare branches; a spirit driven off; a stone over a grave; a leaf eaten through; strings from a hand above
        ["sp-wither"] = new() { line = "M12 22V8.500 M12 13.500L7.500 9.500 M12 10.500l4.500-4.500 M12 17l4.500-2.800 M7.500 9.500V5.500 M7.500 9.500H4 M16.500 6V2.500 M16.500 6H20" },
        ["sp-banish"] = new() { fill = "M4.500 21.500V10.500a7.500 7.500 0 0 1 15 0v11l-2.500-2.200-2.500 2.200-2.500-2.200-2.500 2.200-2.500-2.200z", cut = $"{dot(9.300, 10.500, 1.6)} {dot(14.700, 10.500, 1.6)}" },
        ["sp-raisethrall"] = new() { fill = $"M6.500 19.500V9a5.500 5.500 0 0 1 11 0v10.500z {box(2.5, 19.5, 19, 2.5)}", cut = "M11.200 6.500h1.600v2.700h2.700v1.600h-2.700v5.200h-1.600v-5.200H8.500V9.200h2.700z" },
        ["sp-blight"] = new() { fill = LEAF, cut = $"{dot(10.3, 10.6, 1.7)} {dot(14.2, 13.6, 1.9)} {dot(9.6, 15.3, 1.3)} {dot(14.5, 8.8, 1.1)}" },
        ["sp-dominion"] = new() { line = "M3.500 3.500h17 M6.500 3.500v8 M12 3.500v10.500 M17.500 3.500v8", fill = $"{dot(6.5, 14, 2.6)} {dot(12, 16.5, 2.6)} {dot(17.5, 14, 2.6)} {box(10.5, 1.5, 3, 3)}" },
        // ---- between realms, and the dark: what they think of you; a purse of gold; two rings joined; a baleful star; a drop gone bad ----
        ["opinion"] = new() { fill = "M3 3.500h18v12.500h-9.500L6 21v-5H3z", cut = "M12 14c-2.800-2.100-4-3.500-4-5.100 0-1.300 1-2.300 2.100-2.300.800 0 1.500.400 1.900 1.100.400-.700 1.100-1.100 1.900-1.100 1.100 0 2.100 1 2.100 2.300 0 1.600-1.200 3-4 5.100z" },
        ["giftgold"] = new() { fill = "M8.500 2.500h7l-1.800 4c4.300 1.500 6.800 5 6.800 8.700 0 3.800-3.400 6.300-8.500 6.300s-8.500-2.500-8.500-6.300c0-3.700 2.500-7.200 6.800-8.700z", cut = $"{box(8.8, 6.300, 6.400, 1.300)} {dot(12, 14.300, 2.6)}" },
        ["pact"] = new() { line = $"{dot(8.3, 12, 5.6)} {dot(15.7, 12, 5.6)}" },
        ["dread"] = new() { fill = burst(12, 12, 5.8, 11, 8), cut = "M12 6.800c1.700 1.700 2.400 3.400 2.400 5.200s-.700 3.500-2.400 5.200c-1.700-1.700-2.400-3.400-2.400-5.200s.700-3.500 2.400-5.200z" },
        ["taint"] = new() { fill = "M12 2c3.800 4.800 7 8.500 7 12.700a7 7 0 0 1-14 0C5 10.500 8.200 6.800 12 2z", cut = "M12.800 8.500l-2.900 4.700 2.500 1.400-1.900 5 1 .400 3-6-2.500-1.400 1.800-3.600z" },
        // ---- the emblems of the twelve peoples, and of no one in particular ----
        ["em-humans"] = new() { fill = "M6 3h3v2.500h1.500V3h3v2.500H15V3h3v6l-2 2v7h2v3H6v-3h2v-7L6 9z" },
        ["em-elves"] = new() { fill = "M12 2c5 3 8 7 8 11 0 4-3.500 7-8 9-4.500-2-8-5-8-9 0-4 3-8 8-11z", cut = "M11.400 6h1.200v14h-1.200z M12 12l4-3 .700.9-4 3z M12 15.500l-4-3-.700.9 4 3z" },
        ["em-dwarves"] = new() { fill = $"{box(4.5, 3, 15, 7.5)} {box(10.5, 10.5, 3, 11)}" },
        ["em-orcs"] = new() { fill = "M4 4c0 8 2 13 7 16-1-5-1-9 0-13-3 0-5-1-7-3z M20 4c0 8-2 13-7 16 1-5 1-9 0-13 3 0 5-1 7-3z" },
        ["em-darkelves"] = new() { fill = $"{CRESCENT} M16 3l.9 2.400 2.400.900-2.400.900-.900 2.400-.900-2.400-2.400-.900 2.400-.900z" },
        ["em-lizardfolk"] = new() { fill = "M12 3c3 2 4.500 4 4.500 6.500a4.500 4.500 0 0 1-9 0C7.500 7 9 5 12 3z M6.500 12c3 2 4.500 4 4.500 6.500a4.500 4.500 0 0 1-9 0c0-2.500 1.500-4.500 4.500-6.500z M17.500 12c3 2 4.500 4 4.500 6.500a4.500 4.500 0 0 1-9 0c0-2.500 1.500-4.500 4.500-6.500z" },
        ["em-halflings"] = new() { fill = "M5 9c0-3.500 3-5.500 7-5.500s7 2 7 5.500v1.500H5z M6.500 12h11c0 5-2.500 8.500-5.500 10-3-1.500-5.500-5-5.500-10z", line = "M12 3.500v-2" },
        ["em-drakkull"] = new() { fill = WINGS },
        // two waves, one over the other
        ["em-seaelves"] = new() { fill = "M2 10c3-3.500 5.500-3.500 7.500 0s4.500 3.500 6.500 0 4-3.500 6 0v3.200c-2-3.500-4-3.500-6 0s-4.500 3.500-6.500 0S5 9.700 2 13.200z M2 16.500c3-3.500 5.500-3.500 7.500 0s4.500 3.500 6.500 0 4-3.500 6 0v3.200c-2-3.500-4-3.500-6 0s-4.500 3.500-6.500 0S5 16.200 2 19.700z" },
        // a sun over the dunes
        ["em-ashari"] = new() { fill = "M12 3.500a4.500 4.500 0 1 1 0 9 4.500 4.500 0 0 1 0-9z M2 21c3.500-5.500 7.500-6 11-2.500 3-3 6.500-2.500 9 2.500z" },
        // a crystal of ice
        ["em-rimeborn"] = new() { fill = "M12 8.500l3 1.750v3.500L12 15.500l-3-1.750v-3.500z", line = "M12 2v20 M3.300 7l17.400 10 M3.300 17L20.700 7" },
        // a skull
        ["em-barrowed"] = new() { fill = "M12 3c4.400 0 8 3 8 7.500 0 2.500-1 4-2.500 5V19h-11v-3.500C5 14.500 4 13 4 10.500 4 6 7.600 3 12 3z", cut = "M8.300 9.200h2.800v3H8.300z M12.900 9.200h2.800v3h-2.800z M10.500 16h1v3h-1z M12.500 16h1v3h-1z" },
        // ---- panels: the Reports panel (a ledger with columns) and the encyclopedia (a closed book with a clasp) ----
        ["reports"] = new() { fill = "M4 3h16v18H4z", cut = "M7 7h4v1.600H7z M13 7h4v1.600h-4z M7 11h4v1.600H7z M13 11h4v1.600h-4z M7 15h4v1.600H7z M13 15h4v1.600h-4z" },
        ["pedia"] = new() { fill = "M5 3h11.500a2.500 2.500 0 0 1 2.500 2.500V21H7.500A2.500 2.500 0 0 1 5 18.500z", cut = "M7.500 17.200h9.800v1.800H7.500z M9 6h6v1.500H9z M9 9h6v1.500H9z" },
    };
    /// Glyphs that stand for another: the same picture under a second name.
    static readonly Dictionary<string, string> ALIAS = new()
    {
        ["fame"] = "star", ["strike"] = "ranged", ["cancel"] = "close", ["clear"] = "lumbercamp", ["blight"] = "dread", ["manage"] = "city", ["rush"] = "bolt", ["research"] = "flask",
        ["turns"] = "hourglass", ["settings"] = "gearwheel", ["size"] = "people", ["housing"] = "house", ["contentment"] = "smile", ["growth"] = "sprout",
        ["balanced"] = "scales", ["study"] = "sage", ["wonder"] = "greatwork", ["policy"] = "records", ["outrider"] = "horseman", ["horsearcher"] = "archer", ["cataphract"] = "knight", ["paladin"] = "knight",
        ["batteringram"] = "catapult", ["siegetower"] = "walls", ["ballista"] = "crossbowman", ["scorpion"] = "crossbowman", ["bombard"] = "trebuchet",
        ["longship"] = "galley", ["ironprow"] = "warship", ["trireme"] = "galley", ["apothecary"] = "heart", ["mint"] = "gold", ["observatory"] = "compass", ["government"] = "realm", ["state"] = "city", ["defence"] = "shield",
    };
    /// What stands for each research: the most telling of the things it opens (a picture of its own where none of them would do).
    public static readonly Dictionary<string, string> TRADITION_ICON = new()
    {
        ["codeoflaws"] = "scales", ["craftsmanship"] = "workshop", ["oraltradition"] = "monument", ["foreigntrade"] = "route", ["statecraft"] = "realm",
        ["militarytraining"] = "barracks", ["mysticism"] = "sanctum", ["commercecharter"] = "market", ["recordedhistory"] = "records", ["feudalism"] = "walls",
        ["siegedoctrine"] = "catapult", ["guildlaw"] = "forge", ["dramapoetry"] = "theatre", ["diplomaticservice"] = "pact", ["imperium"] = "greathall",
        ["mercantilism"] = "countinghouse", ["higharcana"] = "spire", ["bureaucracy"] = "library", ["grandstrategy"] = "target", ["enlightenment"] = "star",
    };
    public static readonly Dictionary<string, string> TECH_ICON = new()
    {
        ["farming"] = "farm", ["wheel"] = "road", ["carpentry"] = "lumbercamp", ["mathematics"] = "scales", ["herbalism"] = "heart", ["coinage"] = "gold",
        ["stirrups"] = "horseman", ["barding"] = "knight", ["horsearchery"] = "archer", ["searaiding"] = "galley", ["astronomy"] = "compass", ["bastions"] = "walls",
        ["chivalry"] = "knight", ["thunderpowder"] = "trebuchet", ["deephulls"] = "warship", ["logistics"] = "moves", ["herding"] = "pasture", ["mining"] = "mine", ["foraging"] = "game", ["sailing"] = "boats", ["runes"] = "runes", ["woodcraft"] = "lumbercamp", ["rites"] = "sanctum",
        ["bronze"] = "spearman", ["archery"] = "archer", ["masonry"] = "walls", ["trade"] = "market", ["riding"] = "horseman", ["storytelling"] = "monument", ["shipbuilding"] = "galley", ["irrigation"] = "irrigation",
        ["ironworking"] = "swordsman", ["engineering"] = "aqueduct", ["guilds"] = "workshop", ["scholarship"] = "library", ["enchanting"] = "mage", ["drill"] = "garrison", ["cartography"] = "explore", ["brewing"] = "tavern",
        ["steel"] = "knight", ["siegecraft"] = "trebuchet", ["crossbows"] = "crossbowman", ["banking"] = "countinghouse", ["academies"] = "college", ["starmetal"] = "starmetal", ["navigation"] = "warship", ["theatre"] = "theatre",
        ["plate"] = "champion", ["arcana"] = "archmage", ["foundries"] = "foundry", ["greathalls"] = "greathall", ["ballistics"] = "target", ["admiralty"] = "manofwar", ["tactics"] = "pikeman", ["loreofages"] = "hourglass",
    };
    /// The picture for a spell: its own ("sp-" and its id), else its school's, else the general one for spells.
    public static string ForSpell(string? id, string? school = null) =>
        id != null && UI.ContainsKey("sp-" + id) ? "sp-" + id : ForSchool(school);
    public static string ForSchool(string? school) => school != null && UI.ContainsKey("school-" + school) ? "school-" + school : "spells";
    /// The name of the picture for something a city can make (a unit, building, quarter, wonder or repair).
    public static string ForItem(string kind, string id) => kind == "repair" ? "repair" : Has(id) ? id : kind == "wonder" ? "wonder" : kind == "unit" ? "warrior" : "city";

    static Glyph? Find(string key)
    {
        if (UI.TryGetValue(key, out var g) || GLYPHS.TryGetValue(key, out g)) return g;
        return ALIAS.TryGetValue(key, out var a) && a != key ? Find(a) : null;
    }
    /// Whether there is a picture under this name: a glyph of the interface, a map badge, or a yield.
    public static bool Has(string key) => Find(key) != null || ICONS.ContainsKey(key);
    /// Every name that can be drawn, for the sheet that shows them all.
    public static IEnumerable<string> AllKeys() { foreach (string k in ICONS.Keys) yield return k; foreach (string k in UI.Keys) yield return k; foreach (string k in GLYPHS.Keys) yield return k; }

    /// A picture centred on `at`, `size` wide, inside an item's `_Draw`. Yields are drawn in their own colours unless `ink` is given
    /// with `mono`; everything else is one solid colour (`ink`).
    public static void Draw(CanvasItem item, string key, Vector2 at, double size, Color ink, bool mono = false)
    {
        var g = mono ? Find(key) : null;
        if (g == null && ICONS.TryGetValue(key, out var d))
        {
            shared.Begin(item, MapRender.PixelRatio(item));
            drawYield(shared, d, at.X, at.Y, size, mono ? "#" + ink.ToHtml(true) : null);
            shared.End();
            return;
        }
        g ??= Find(key);
        if (g == null) return;
        string css = "#" + ink.ToHtml(true);
        // detail inside the shape: a veil of the opposite lightness
        string veil = UiTheme.Luminance(ink) > 0.35 ? $"rgba(8,12,14,{N(0.62 * ink.A)})" : $"rgba(255,255,255,{N(0.7 * ink.A)})";
        shared.Begin(item, MapRender.PixelRatio(item));
        shared.save();
        shared.translate(at.X - size / 2, at.Y - size / 2); shared.scale(size / 24, size / 24);
        shared.lineCap = "round"; shared.lineJoin = "round";
        if (g.fill != null) { shared.fillStyle = css; shared.fill(path(g.fill)); }
        if (g.line != null) { shared.strokeStyle = css; shared.lineWidth = size < 15 ? 2.5 : 2.1; shared.stroke(path(g.line)); }
        if (g.cut != null) { shared.fillStyle = veil; shared.fill(path(g.cut)); }
        shared.restore();
        shared.End();
    }
    /// A yield as the interface shows it: a flat shape in the yield's colour with its detail in a darker line, and no outline.
    static void drawYield(Canvas2D ctx, IconDef d, double x, double y, double size, string? ink)
    {
        ctx.save();
        ctx.translate(x - size / 2, y - size / 2); ctx.scale(size / 24, size / 24);
        ctx.lineJoin = "round"; ctx.lineCap = "round";
        ctx.fillStyle = ink ?? d.color; ctx.fill(path(d.fill));
        if (d.line != null) { ctx.strokeStyle = "rgba(12,18,20,0.6)"; ctx.lineWidth = size < 15 ? 1.9 : 1.6; ctx.stroke(path(d.line)); }
        ctx.restore();
    }

    /// One of the interface's single-ink pictures (as Draw with an ink) onto a canvas already begun, centred on (x, y): map pins (ui-map).
    public static void drawMono(Canvas2D ctx, string key, double x, double y, double size, string css)
    {
        var g = Find(key);
        if (g == null) return;
        ctx.save();
        ctx.translate(x - size / 2, y - size / 2); ctx.scale(size / 24, size / 24);
        ctx.lineCap = "round"; ctx.lineJoin = "round";
        if (g.fill != null) { ctx.fillStyle = css; ctx.fill(path(g.fill)); }
        if (g.line != null) { ctx.strokeStyle = css; ctx.lineWidth = size < 15 ? 2.5 : 2.1; ctx.stroke(path(g.line)); }
        if (g.cut != null) { ctx.fillStyle = "rgba(255,255,255,0.7)"; ctx.fill(path(g.cut)); }
        ctx.restore();
    }

    // ---- in place of the page's icon(): pictures drawn straight into any CanvasItem, inside its draw ----
    static readonly Canvas2D shared = new();
    /// A yield icon centred on `at`, `size` wide (the page's `icon(kind, size)`). Call from the item's `_Draw`.
    public static void DrawIcon(CanvasItem item, string kind, Vector2 at, double size = 14)
    {
        if (!ICONS.ContainsKey(kind)) return;
        shared.Begin(item, MapRender.PixelRatio(item));
        drawIcon(shared, kind, at.X, at.Y, size);
        shared.End();
    }
    /// A badge glyph (resource, improvement, ruin, lair, quarter) centred on `at`. Returns false if there is no picture for the key.
    public static bool DrawGlyph(CanvasItem item, string key, Vector2 at, double size, string ink, string ground)
    {
        if (!GLYPHS.ContainsKey(key)) return false;
        shared.Begin(item, MapRender.PixelRatio(item));
        drawGlyph(shared, key, at.X, at.Y, size, ink, ground);
        shared.End();
        return true;
    }
}
