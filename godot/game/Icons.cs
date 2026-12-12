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
        ctx.fillStyle = d.color; ctx.strokeStyle = EDGE; ctx.lineWidth = size < 14 ? 1.1 : 1.8;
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
