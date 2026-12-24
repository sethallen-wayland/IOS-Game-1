// Port of src/ui/render.ts: the 2D map, drawn through Canvas2D exactly as the web version draws it on a canvas.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;
using static Meridian.Game.Icons;

namespace Meridian.Game;

public sealed class Camera { public double x; public double y; public double zoom = 1; }
public sealed class Effect { public int i; public string text = ""; public string color = ""; public double t0; }
public sealed class Lens
{
    public bool yields; public bool borders = true; public bool resources = true;
    /// The context lens on (ui-map): "settler" | "builder" | "threat" | "dread", or null. Its tiles are in View.tint.
    public string? mode;
}
public sealed class Pending { public int? unit; public int? city; }
public sealed class Making { public string text = ""; public bool idle; public bool noRoom; public bool fate; }
/// The attack being aimed at a city (the person has tapped it once): what the walls and the city would lose.
public sealed class CityBlow { public int city; public double toWalls; public double toCity; }
/// A city in combat: its health and its walls' are shown large, with what the aimed attack would take off.
public sealed class CityFight { public double loseWalls; public double loseCity; }
public sealed class View
{
    public Camera cam = new();
    public double width;
    public double height;
    public int player;
    public byte[] vis = Array.Empty<byte>();
    /// Tiles whose city, quarter and improvement are concealed (Halflings).
    public byte[]? hidden;
    public int? selected;
    public Dictionary<int, double>? moves;
    public HashSet<int> unitTargets = new();
    public HashSet<int> cityTargets = new();
    public Pending? pending;
    /// The way shown for the selected unit (tiles from its own to the destination), where it ends turns on the way (positions in
    /// `route`), the destination, and whether it is an order under way (else a preview). Not in the web version.
    public List<int>? route;
    public List<int>? routeStops;
    public int? routeEnd;
    public bool routeUnderWay;
    /// Quarter placement: tile to the adjacency bonus it would earn.
    public Dictionary<int, double>? spots;
    /// What the numbers on the spots count: a yield (its icon is drawn beside the number), "strength", or null.
    public string? spotsKind;
    public HashSet<int>? worked;
    public Lens lens = new();
    // ---- map extras (ui-map) ----
    /// The context lens's colour for each tile it marks (a CSS colour), and a short figure on some of them (a site's score).
    public Dictionary<int, string>? tint;
    public Dictionary<int, string>? tintText;
    /// The person's map pins for this match (kept in the profile, never in the match).
    public List<MapPin>? pins;
    public List<Effect> effects = new();
    /// The attack on a city the person is about to confirm, or null.
    public CityBlow? blow;
    public double now;
    /// What each of the player's cities is building, shown under its name.
    public Dictionary<int, Making>? building;
    /// Not in the web version: the viewer sees the whole map and every unit (testing and replays).
    public bool reveal;
    /// Not in the web version: how far past each edge of the view to draw, in view pixels, so a pan can slide the finished picture.
    public double pad;
}

public static class MapRender
{
    public const int TILE = 64;
    /// The map is seen from above and a little to the south: the ground is foreshortened, things on it stand upright.
    public const double TILT = 0.72;
    /// Tiles are pointy-top hexes, TILE wide (flat side to flat side) and HEX_H tall (point to point).
    /// Rows are ROW apart and odd rows sit half a tile to the right, as in the engine's grid.
    public static readonly double HEX_H = (TILE * 2) / Math.Sqrt(3);
    public static readonly double ROW = HEX_H * 0.75;
    /// Corner offsets from a tile's centre, clockwise from the top: N, NE, SE, S, SW, NW.
    public static readonly double[][] HEX = { new[] { 0, -HEX_H / 2 }, new[] { TILE / 2.0, -HEX_H / 4 }, new[] { TILE / 2.0, HEX_H / 4 }, new[] { 0, HEX_H / 2 }, new[] { -TILE / 2.0, HEX_H / 4 }, new[] { -TILE / 2.0, -HEX_H / 4 } };
    /// The two corners of the edge facing each neighbour, in the engine's neighbour order NW, NE, W, E, SW, SE.
    public static readonly int[][] EDGE = { new[] { 5, 0 }, new[] { 0, 1 }, new[] { 4, 5 }, new[] { 1, 2 }, new[] { 3, 4 }, new[] { 2, 3 } };
    /// Centre of tile (x, y) in world pixels. Coordinates need not be wrapped: a lap of the world adds exactly one world size.
    public static (double x, double y) tileCentre(int x, int y) => (x * TILE + ((y & 1) != 0 ? TILE : TILE / 2.0), y * ROW + HEX_H / 2);
    /// The k-th neighbour of (x, y), unwrapped, in the engine's order NW, NE, W, E, SW, SE.
    public static (int x, int y) hexNeighbor(int x, int y, int k)
    {
        int p = y & 1;
        return k == 0 ? (x + p - 1, y - 1) : k == 1 ? (x + p, y - 1) : k == 2 ? (x - 1, y) : k == 3 ? (x + 1, y) : k == 4 ? (x + p - 1, y + 1) : (x + p, y + 1);
    }
    /// The neighbour directions in order around a tile, clockwise from NW.
    static readonly int[] RING = { 0, 1, 3, 5, 4, 2 };
    /// Rivers and roads are drawn as lines between neighbouring tiles that carry them. Where three such tiles touch each
    /// other the lines would close a triangle; this says which one to leave out (the one opposite the tile with the lowest
    /// index), so a cluster is drawn as a branching line that still joins every tile.
    /// Where a river crosses the side between tiles i and n, as a share of that side's length from its middle (from -0.28 to 0.28),
    /// measured from the side's first corner to its second as tile i sees it. Tile n sees the same side the other way round,
    /// so it gets the opposite share: both draw the crossing at the same place.
    public static double riverShift(int i, int n) => (jit(Math.Min(i, n), Math.Max(i, n)) - 0.5) * 0.56 * (i < n ? 1 : -1);
    /// Where a river passes through the middle of a tile: well off centre, so that it winds.
    public static (double x, double y) riverHub(int i) => ((jit(i, 101) - 0.5) * 0.8, (jit(i, 103) - 0.5) * 0.8);
    public static bool spareLink(State s, int tx, int ty, int e, Func<Tile, bool> flag)
    {
        int i = idx(s, tx, ty); var (nx, ny) = hexNeighbor(tx, ty, e); int n = idx(s, nx, ny), r = Array.IndexOf(RING, e);
        foreach (int d in new[] { 1, 5 })
        {
            var (cx, cy) = hexNeighbor(tx, ty, RING[(r + d) % 6]);
            int c = idx(s, cx, cy);
            if (c < i && c < n && flag(s.tiles[c])) return true;
        }
        return false;
    }
    /// The tile under a world pixel (unwrapped): the hex whose centre is nearest.
    public static (int x, int y) tileAtPixel(double wx, double wy)
    {
        int r = Js.RoundI((wy - HEX_H / 2) / ROW);
        int bx = 0, by = 0; double best = double.PositiveInfinity;
        for (int ty = r - 1; ty <= r + 1; ty++)
        {
            double off = (ty & 1) != 0 ? TILE : TILE / 2.0;
            int tx = Js.RoundI((wx - off) / TILE);
            double dx = wx - (tx * TILE + off), dy = wy - (ty * ROW + HEX_H / 2);
            double d = dx * dx + dy * dy;
            if (d < best) { best = d; bx = tx; by = ty; }
        }
        return (bx, by);
    }
    /// Size of one lap of the world in world pixels.
    public static (double w, double h) worldSize(State s) => (s.w * TILE, s.h * ROW);

    public const string INK = "#18211c";
    const string PAPER = "#10191b";
    const string FOG = "#0e1719";
    public const string NEUTRAL_COLOR = "#8a8170";
    public static readonly Dictionary<string, string> TERRAIN = new()
    {
        ["grassland"] = "#7faf52", ["plains"] = "#b7b262", ["desert"] = "#dfc47c", ["tundra"] = "#b4c2bb", ["mountain"] = "#8f8778", ["coast"] = "#4ea6b6", ["ocean"] = "#2b6d92",
        ["glacier"] = "#e3edf1", ["packice"] = "#dbe9ef",
    };
    /// The flat colour of a featured tile when the map is zoomed far out.
    static readonly Dictionary<string, string> FEATURE_FILL = new() { ["forest"] = "#4a8a45", ["jungle"] = "#2f6d3a", ["oasis"] = "#5aa58a", ["ashfield"] = "#5c5552", ["blightmoor"] = "#5d4f68" };
    public static readonly Dictionary<string, int[]> RGB = TERRAIN.ToDictionary(k => k.Key, k => new[] { Convert.ToInt32(k.Value.Substring(1, 2), 16), Convert.ToInt32(k.Value.Substring(3, 2), 16), Convert.ToInt32(k.Value.Substring(5, 2), 16) });

    /// Small repeatable jitter so hand-drawn marks differ per tile but never flicker.
    public static double jit(int i, int k)
    {
        double v = Math.Sin(i * 127.1 + k * 311.7) * 43758.5453;
        return v - Math.Floor(v);
    }

    /// Path of a tile's hex. (px, py) is the top-left of the TILE-sized box around the tile's centre; `inset` pulls every side in.
    static void hexagon(Canvas2D ctx, double px, double py, double inset = 0)
    {
        double cx = px + TILE / 2, cy = py + TILE / 2, k = 1 - inset / (TILE / 2);
        ctx.beginPath();
        ctx.moveTo(cx + HEX[0][0] * k, cy + HEX[0][1] * k);
        for (int n = 1; n < 6; n++) ctx.lineTo(cx + HEX[n][0] * k, cy + HEX[n][1] * k);
        ctx.closePath();
    }
    /// Path of a strip just inside the edge facing neighbour `e`, between the fractions f0 and f1 of the way to the centre.
    static void edgeBand(Canvas2D ctx, double px, double py, int e, double f0, double f1)
    {
        double cx = px + TILE / 2, cy = py + TILE / 2, k0 = 1 - f0, k1 = 1 - f1; var a = HEX[EDGE[e][0]]; var b = HEX[EDGE[e][1]];
        ctx.beginPath();
        ctx.moveTo(cx + a[0] * k0, cy + a[1] * k0); ctx.lineTo(cx + b[0] * k0, cy + b[1] * k0);
        ctx.lineTo(cx + b[0] * k1, cy + b[1] * k1); ctx.lineTo(cx + a[0] * k1, cy + a[1] * k1);
        ctx.closePath();
    }

    static CanvasGradient? SHADE;
    /// Light from the upper left: every tile gets the same soft bevel.
    static CanvasGradient shade(Canvas2D ctx)
    {
        if (SHADE != null) return SHADE;
        var g = ctx.createLinearGradient(0, -5, TILE, TILE + 5);
        g.addColorStop(0, "rgba(255,255,235,0.22)"); g.addColorStop(0.45, "rgba(255,255,235,0)"); g.addColorStop(1, "rgba(10,25,30,0.24)");
        return SHADE = g;
    }
    static void trees(Canvas2D ctx, int i, double px, double py)
    {
        var list = new List<(double x, double y)>();
        for (int k = 0; k < 6; k++) list.Add((px + 12 + jit(i, k) * 40, py + 22 + jit(i, k + 9) * 34));
        Js.Sort(list, (a, b) => a.y - b.y);
        foreach (var (x, y) in list)
        {
            ctx.fillStyle = "rgba(10,25,15,0.3)";
            ctx.beginPath(); ctx.ellipse(x + 3, y + 1, 7, 2.6, 0, 0, Math.PI * 2); ctx.fill();
            ctx.fillStyle = "#5a4126"; ctx.fillRect(x - 1, y - 5, 2.4, 6);
            ctx.fillStyle = "#245a31";
            ctx.beginPath(); ctx.moveTo(x - 7, y - 4); ctx.lineTo(x, y - 17); ctx.lineTo(x + 7, y - 4); ctx.closePath(); ctx.fill();
            ctx.fillStyle = "#2f7340";
            ctx.beginPath(); ctx.moveTo(x - 5.5, y - 10); ctx.lineTo(x, y - 21); ctx.lineTo(x + 5.5, y - 10); ctx.closePath(); ctx.fill();
            ctx.fillStyle = "#4c9a52";
            ctx.beginPath(); ctx.moveTo(x - 5.5, y - 10); ctx.lineTo(x, y - 21); ctx.lineTo(x - 0.5, y - 10); ctx.closePath(); ctx.fill();
        }
    }
    /// Broad, round-crowned jungle trees.
    static void jungle(Canvas2D ctx, int i, double px, double py)
    {
        var list = new List<(double x, double y)>();
        for (int k = 0; k < 6; k++) list.Add((px + 12 + jit(i, k) * 40, py + 22 + jit(i, k + 9) * 34));
        list.Sort((a, b) => a.y.CompareTo(b.y));
        foreach (var (x, y) in list)
        {
            ctx.fillStyle = "rgba(10,25,15,0.3)";
            ctx.beginPath(); ctx.ellipse(x + 3, y + 1, 8, 2.8, 0, 0, Math.PI * 2); ctx.fill();
            ctx.fillStyle = "#4a3720"; ctx.fillRect(x - 1, y - 8, 2.4, 9);
            ctx.fillStyle = "#17502a";
            ctx.beginPath(); ctx.ellipse(x, y - 11, 8, 6, 0, 0, Math.PI * 2); ctx.fill();
            ctx.fillStyle = "#2b7a3a";
            ctx.beginPath(); ctx.ellipse(x - 2, y - 13, 5, 4, 0, 0, Math.PI * 2); ctx.fill();
        }
    }
    /// A palm by the water.
    static void palm(Canvas2D ctx, double x, double y)
    {
        ctx.strokeStyle = "#6b4e2a"; ctx.lineWidth = 2;
        ctx.beginPath(); ctx.moveTo(x, y); ctx.quadraticCurveTo(x + 2, y - 7, x + 1, y - 13); ctx.stroke();
        ctx.strokeStyle = "#2f7d3a"; ctx.lineWidth = 2.2;
        foreach (var (dx, dy) in new[] { (-7.0, -1.0), (7.0, -1.0), (-5.0, 4.0), (5.0, 4.0) }) { ctx.beginPath(); ctx.moveTo(x + 1, y - 13); ctx.quadraticCurveTo(x + 1 + dx / 2, y - 16, x + 1 + dx, y - 13 + dy); ctx.stroke(); }
        ctx.lineWidth = 1.2;
    }
    /// Paints a tile's ground, or with `tall` only what stands up from it (peaks and trees).
    static void drawTerrain(Canvas2D ctx, Tile t, int i, double ox, double oy, bool tall = false)
    {
        ctx.translate(ox, oy);
        paintTerrain(ctx, t, i, 0, 0, tall);
        ctx.translate(-ox, -oy);
    }
    static void paintTerrain(Canvas2D ctx, Tile t, int i, double px, double py, bool tall)
    {
        if (!tall)
        {
            ctx.fillStyle = TERRAIN[t.terrain];
            hexagon(ctx, px, py, -0.4); ctx.fill();
            ctx.fillGradient = shade(ctx); ctx.fill();
        }
        ctx.strokeStyle = INK;
        ctx.lineWidth = 1.2;
        ctx.lineCap = "round";
        ctx.lineJoin = "round";
        if (t.terrain == "mountain")
        {
            if (tall) for (int k = 0; k < 2; k++)
            {
                double x = px + 6 + k * 20 + jit(i, k) * 6, y = py + 52 - k * 5, w = 30, hgt = 34 - k * 4;
                ctx.fillStyle = "rgba(10,20,22,0.25)";
                ctx.beginPath(); ctx.ellipse(x + w / 2 + 4, y, w / 2 + 3, 4, 0, 0, Math.PI * 2); ctx.fill();
                ctx.fillStyle = "#b3aa98";
                ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x + w / 2, y - hgt); ctx.lineTo(x + w / 2 + 3, y); ctx.closePath(); ctx.fill();
                ctx.fillStyle = "#6a6459";
                ctx.beginPath(); ctx.moveTo(x + w / 2, y - hgt); ctx.lineTo(x + w, y); ctx.lineTo(x + w / 2 + 3, y); ctx.closePath(); ctx.fill();
                ctx.fillStyle = "#f6f4ee";
                ctx.beginPath(); ctx.moveTo(x + w / 2, y - hgt); ctx.lineTo(x + w / 2 - 5, y - hgt + 11); ctx.lineTo(x + w / 2 - 1, y - hgt + 8); ctx.lineTo(x + w / 2 + 2, y - hgt + 12); ctx.lineTo(x + w / 2 + 5.5, y - hgt + 10); ctx.closePath(); ctx.fill();
                ctx.globalAlpha = 0.55; ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x + w / 2, y - hgt); ctx.lineTo(x + w, y); ctx.stroke(); ctx.globalAlpha = 1;
                if (t.volcano)
                {
                    ctx.fillStyle = "#e0542a";
                    ctx.beginPath(); ctx.ellipse(x + w / 2, y - hgt + 2, 4, 2.5, 0, 0, Math.PI * 2); ctx.fill();
                    ctx.fillStyle = "rgba(70,60,60,0.45)";
                    ctx.beginPath(); ctx.ellipse(x + w / 2 + 4, y - hgt - 8, 6, 4, 0, 0, Math.PI * 2); ctx.fill();
                    ctx.beginPath(); ctx.ellipse(x + w / 2 + 9, y - hgt - 15, 5, 3.5, 0, 0, Math.PI * 2); ctx.fill();
                }
            }
            if (!tall && t.volcano) { ctx.fillStyle = "rgba(60,30,25,0.35)"; hexagon(ctx, px, py, 4); ctx.fill(); }
            return;
        }
        if (t.terrain == "packice")
        {
            if (tall) return;
            ctx.fillStyle = "#eef6f9"; ctx.globalAlpha = 0.8;
            for (int k = 0; k < 4; k++) { double x = px + 12 + jit(i, k) * 34, y = py + 16 + jit(i, k + 6) * 36; ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x + 9, y - 3); ctx.lineTo(x + 14, y + 3); ctx.lineTo(x + 4, y + 6); ctx.closePath(); ctx.fill(); }
            ctx.globalAlpha = 1;
            return;
        }
        if (t.terrain == "glacier")
        {
            if (tall) return;
            ctx.strokeStyle = "#8fb3c4"; ctx.globalAlpha = 0.7;
            for (int k = 0; k < 3; k++) { double x = px + 12 + jit(i, k) * 30, y = py + 18 + k * 12 + jit(i, k + 5) * 5; ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x + 6, y + 3); ctx.lineTo(x + 12, y - 1); ctx.lineTo(x + 18, y + 2); ctx.stroke(); }
            ctx.globalAlpha = 1;
            return;
        }
        if (t.terrain == "coast" || t.terrain == "ocean")
        {
            if (tall) return;
            if (t.feature == "reef")
            {
                for (int k = 0; k < 7; k++)
                {
                    double x = px + 12 + jit(i, k + 40) * 38, y = py + 16 + jit(i, k + 50) * 34;
                    ctx.fillStyle = k % 3 == 0 ? "#e8826e" : k % 3 == 1 ? "#f0c08a" : "#d9667f";
                    ctx.globalAlpha = 0.75; ctx.beginPath(); ctx.arc(x, y, 2.2, 0, Math.PI * 2); ctx.fill();
                }
                ctx.globalAlpha = 1;
            }
            ctx.strokeStyle = "#ffffff";
            ctx.globalAlpha = t.terrain == "ocean" ? 0.16 : 0.3;
            for (int k = 0; k < 2; k++)
            {
                double x = px + 12 + jit(i, k) * 22, y = py + 22 + k * 20 + jit(i, k + 4) * 6;
                ctx.beginPath(); ctx.moveTo(x, y); ctx.quadraticCurveTo(x + 5, y - 5, x + 10, y); ctx.quadraticCurveTo(x + 15, y + 5, x + 20, y); ctx.stroke();
            }
            ctx.globalAlpha = 1;
            return;
        }
        if (tall)
        {
            if (t.feature == "forest") trees(ctx, i, px, py);
            if (t.feature == "jungle") jungle(ctx, i, px, py);
            if (t.feature == "oasis") { palm(ctx, px + 18 + jit(i, 1) * 6, py + 30); palm(ctx, px + 40 + jit(i, 2) * 6, py + 26); }
            return;
        }
        if (t.terrain == "desert")
        {
            ctx.strokeStyle = "#a8894a"; ctx.globalAlpha = 0.55;
            for (int k = 0; k < 3; k++) { double x = px + 12 + jit(i, k) * 26, y = py + 18 + k * 12 + jit(i, k + 5) * 5; ctx.beginPath(); ctx.moveTo(x, y); ctx.quadraticCurveTo(x + 7, y - 4, x + 14, y); ctx.stroke(); }
            ctx.globalAlpha = 1;
        }
        if (t.terrain == "tundra")
        {
            ctx.globalAlpha = 0.6; ctx.fillStyle = "#f2f6f4";
            for (int k = 0; k < 3; k++) { double x = px + 14 + jit(i, k) * 30, y = py + 16 + k * 13 + jit(i, k + 3) * 5; ctx.beginPath(); ctx.ellipse(x, y, 8, 3, 0, 0, Math.PI * 2); ctx.fill(); }
            ctx.globalAlpha = 1;
        }
        if (t.terrain == "grassland" || t.terrain == "plains")
        {
            ctx.strokeStyle = t.terrain == "grassland" ? "#4f7f33" : "#8a8440"; ctx.globalAlpha = 0.5;
            for (int k = 0; k < 4; k++) { double x = px + 12 + jit(i, k + 20) * 40, y = py + 14 + jit(i, k + 30) * 38; ctx.beginPath(); ctx.moveTo(x - 2, y); ctx.lineTo(x - 3, y - 4); ctx.moveTo(x, y); ctx.lineTo(x, y - 5); ctx.moveTo(x + 2, y); ctx.lineTo(x + 3, y - 4); ctx.stroke(); }
            ctx.globalAlpha = 1;
        }
        ctx.strokeStyle = INK;
        if (t.hills)
        {
            for (int k = 0; k < 3; k++)
            {
                double x = px + 10 + jit(i, k) * 26, y = py + 28 + k * 11;
                ctx.fillStyle = "rgba(255,255,230,0.2)";
                ctx.beginPath(); ctx.ellipse(x + 8, y, 12, 9, 0, Math.PI, 0); ctx.fill();
                ctx.fillStyle = "rgba(20,30,20,0.2)";
                ctx.beginPath(); ctx.ellipse(x + 12, y, 8, 7, 0, Math.PI, 0); ctx.fill();
                ctx.globalAlpha = 0.45; ctx.beginPath(); ctx.ellipse(x + 8, y, 12, 9, 0, Math.PI, 0); ctx.stroke(); ctx.globalAlpha = 1;
            }
        }
        if (t.feature == "forest")
        {
            ctx.fillStyle = "rgba(20,60,30,0.28)"; hexagon(ctx, px, py, 5); ctx.fill();
        }
        else if (t.feature == "jungle")
        {
            ctx.fillStyle = "rgba(10,70,30,0.38)"; hexagon(ctx, px, py, 5); ctx.fill();
        }
        else if (t.feature == "oasis")
        {
            ctx.fillStyle = "#3f9fb5";
            ctx.beginPath(); ctx.ellipse(px + 32, py + 36, 13, 7, 0, 0, Math.PI * 2); ctx.fill();
            ctx.fillStyle = "rgba(80,150,60,0.5)";
            ctx.beginPath(); ctx.ellipse(px + 32, py + 36, 17, 10, 0, 0, Math.PI * 2); ctx.fill();
        }
        else if (t.feature == "ashfield")
        {
            ctx.fillStyle = "rgba(45,40,42,0.5)"; hexagon(ctx, px, py, 4); ctx.fill();
            ctx.fillStyle = "#c4532b"; ctx.globalAlpha = 0.7;
            for (int k = 0; k < 4; k++) { ctx.beginPath(); ctx.arc(px + 14 + jit(i, k + 60) * 34, py + 18 + jit(i, k + 70) * 32, 1.4, 0, Math.PI * 2); ctx.fill(); }
            ctx.globalAlpha = 1;
        }
        else if (t.feature == "blightmoor")
        {
            ctx.fillStyle = "rgba(70,55,85,0.55)"; hexagon(ctx, px, py, 4); ctx.fill();
            ctx.strokeStyle = "#2a2230"; ctx.globalAlpha = 0.8;
            for (int k = 0; k < 4; k++)
            {
                double x = px + 15 + jit(i, k + 80) * 34, y = py + 24 + jit(i, k + 90) * 26;
                ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x + 1, y - 9); ctx.moveTo(x + 1, y - 5); ctx.lineTo(x + 5, y - 8); ctx.stroke();
            }
            ctx.globalAlpha = 1;
        }
        else if (t.feature == "marsh")
        {
            ctx.fillStyle = "rgba(40,110,120,0.4)";
            hexagon(ctx, px, py, 6); ctx.fill();
            ctx.strokeStyle = "#1f4a3a"; ctx.globalAlpha = 0.8;
            for (int k = 0; k < 4; k++)
            {
                double x = px + 15 + jit(i, k) * 34, y = py + 24 + jit(i, k + 9) * 26;
                ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(x, y - 8); ctx.moveTo(x - 3, y); ctx.lineTo(x - 5, y - 6); ctx.moveTo(x + 3, y); ctx.lineTo(x + 5, y - 6); ctx.stroke();
            }
            ctx.globalAlpha = 1;
        }
    }

    public static readonly Dictionary<string, string> RES_CODE = new()
    {
        ["grain"] = "Gr", ["game"] = "Ga", ["fish"] = "Fi", ["stone"] = "St", ["gems"] = "Ge", ["silk"] = "Si", ["wine"] = "Wi", ["spice"] = "Sp", ["pearls"] = "Pe", ["incense"] = "In",
        ["horses"] = "Ho", ["iron"] = "Ir", ["starmetal"] = "Sm", ["crystal"] = "Cr",
    };
    public static readonly Dictionary<string, string> RES_COLOR = new() { ["bonus"] = "#5d8a3c", ["luxury"] = "#8a4f9e", ["strategic"] = "#5b6470" };
    public static readonly Dictionary<string, string> IMP_CODE = new() { ["farm"] = "F", ["mine"] = "M", ["lumbercamp"] = "L", ["pasture"] = "P", ["camp"] = "C", ["quarry"] = "Q", ["plantation"] = "Pl", ["boats"] = "B", ["well"] = "W" };

    public static void badge(Canvas2D ctx, double x, double y, string text, string fill, string ink, bool square = false)
    {
        ctx.fillStyle = fill; ctx.strokeStyle = INK; ctx.lineWidth = 1.3;
        ctx.beginPath();
        if (square) ctx.roundRect(x - 9, y - 8, 18, 16, 3); else ctx.arc(x, y, 9.5, 0, Math.PI * 2);
        ctx.fill(); ctx.stroke();
        if (drawGlyph(ctx, text, x, y, 13, ink, fill)) return;
        ctx.fillStyle = ink; ctx.font = "700 10px -apple-system, \"Segoe UI\", sans-serif"; ctx.textAlign = "center"; ctx.textBaseline = "middle";
        ctx.fillText(text, x, y + 0.5);
    }
    /// The sign over a quarter: the icon of what it makes.
    public static void quarterSign(Canvas2D ctx, string type, double x, double y)
    {
        ctx.fillStyle = "rgba(16,25,27,0.85)"; ctx.beginPath(); ctx.arc(x, y, 10, 0, Math.PI * 2); ctx.fill();
        if (QUARTER_ICON.TryGetValue(type, out var k)) drawIcon(ctx, k, x, y, 14); else drawGlyph(ctx, type, x, y, 13, "#f2ead6", "#10191b");
    }
    public static void slash(Canvas2D ctx, double x, double y)
    {
        ctx.strokeStyle = "#b3261e"; ctx.lineWidth = 3; ctx.beginPath(); ctx.moveTo(x - 9, y + 9); ctx.lineTo(x + 9, y - 9); ctx.stroke();
    }

    public static readonly Dictionary<string, string> GLYPH = new()
    {
        ["champion"] = "swordsman", ["pikeman"] = "spearman", ["crossbowman"] = "archer", ["trebuchet"] = "catapult", ["ranger"] = "scout", ["archmage"] = "mage", ["galley"] = "warship", ["manofwar"] = "warship", ["warlord"] = "swordsman", ["pathfinder"] = "archer", ["sage"] = "mage",
        // the later roster borrows the nearest picture
        ["outrider"] = "horseman", ["horsearcher"] = "horseman", ["cataphract"] = "knight", ["paladin"] = "knight", ["badgerriders"] = "horseman",
        ["batteringram"] = "catapult", ["siegetower"] = "catapult", ["bombard"] = "catapult", ["ballista"] = "catapult", ["scorpion"] = "catapult",
        ["cleric"] = "mage", ["highpriest"] = "mage", ["pyromancer"] = "mage", ["seer"] = "mage", ["oracle"] = "mage", ["warlock"] = "mage", ["necromancer"] = "mage", ["djinn"] = "mage",
        ["mirage"] = "warrior", ["warbear"] = "warrior", ["wartroll"] = "warrior", ["boghydra"] = "warrior", ["cavespider"] = "warrior", ["treant"] = "spearman", ["bannerguard"] = "spearman",
        ["runegolem"] = "swordsman", ["bonecolossus"] = "swordsman", ["emberwyrmling"] = "drakerider", ["skyrider"] = "drakerider",
        ["longship"] = "warship", ["ironprow"] = "warship", ["trireme"] = "warship", ["tideserpent"] = "warship",
    };
    /// Pictograms for unit tokens, drawn around (0,0) in a 24px box.
    static void glyph(Canvas2D ctx, string type)
    {
        ctx.beginPath();
        switch (GLYPH.TryGetValue(type, out var alias) ? alias : type)
        {
            case "warrior": // axe
                ctx.moveTo(-5, 9); ctx.lineTo(4, -8); ctx.stroke();
                ctx.beginPath(); ctx.moveTo(4, -8); ctx.quadraticCurveTo(12, -6, 8, 2); ctx.lineTo(1, -3); ctx.closePath(); ctx.fill();
                break;
            case "settler": // wagon
                ctx.rect(-8, -6, 16, 8); ctx.stroke();
                ctx.beginPath(); ctx.arc(-8, -6, 8, -Math.PI / 2, 0); ctx.stroke();
                ctx.beginPath(); ctx.arc(-5, 6, 3, 0, Math.PI * 2); ctx.arc(5, 6, 3, 0, Math.PI * 2); ctx.fill();
                break;
            case "archer":
                ctx.arc(-3, 0, 10, -Math.PI / 2.4, Math.PI / 2.4); ctx.stroke();
                ctx.beginPath(); ctx.moveTo(-9, 0); ctx.lineTo(9, 0); ctx.moveTo(5, -3.5); ctx.lineTo(9, 0); ctx.lineTo(5, 3.5); ctx.stroke();
                break;
            case "spearman":
                ctx.moveTo(0, 10); ctx.lineTo(0, -5); ctx.stroke();
                ctx.beginPath(); ctx.moveTo(0, -11); ctx.lineTo(4, -4); ctx.lineTo(-4, -4); ctx.closePath(); ctx.fill();
                break;
            case "horseman": // horseshoe
                ctx.arc(0, -1, 7.5, Math.PI * 0.85, Math.PI * 0.15); ctx.lineTo(6.5, 8); ctx.moveTo(-7.2, 2.5); ctx.lineTo(-6.5, 8); ctx.stroke();
                break;
            case "swordsman":
                ctx.moveTo(0, -10); ctx.lineTo(0, 6); ctx.moveTo(-5, 3); ctx.lineTo(5, 3); ctx.moveTo(0, 6); ctx.lineTo(0, 10); ctx.stroke();
                break;
            case "catapult":
                ctx.moveTo(-9, 8); ctx.lineTo(9, 8); ctx.moveTo(-6, 8); ctx.lineTo(0, -1); ctx.lineTo(6, 8); ctx.moveTo(0, -1); ctx.lineTo(-8, -8); ctx.stroke();
                ctx.beginPath(); ctx.arc(-8, -8, 2.8, 0, Math.PI * 2); ctx.fill();
                break;
            case "knight": // shield
                ctx.moveTo(-7, -9); ctx.lineTo(7, -9); ctx.lineTo(7, 1); ctx.quadraticCurveTo(7, 8, 0, 11); ctx.quadraticCurveTo(-7, 8, -7, 1); ctx.closePath(); ctx.stroke();
                ctx.beginPath(); ctx.moveTo(0, -9); ctx.lineTo(0, 10); ctx.moveTo(-7, -1); ctx.lineTo(7, -1); ctx.stroke();
                break;
            case "warship":
                ctx.moveTo(-10, 3); ctx.quadraticCurveTo(0, 13, 10, 3); ctx.closePath(); ctx.fill();
                ctx.beginPath(); ctx.moveTo(0, 2); ctx.lineTo(0, -11); ctx.lineTo(8, -1); ctx.lineTo(0, -1); ctx.stroke();
                break;
            case "scout": // eye
                ctx.moveTo(-10, 0); ctx.quadraticCurveTo(0, -10, 10, 0); ctx.quadraticCurveTo(0, 10, -10, 0); ctx.stroke();
                ctx.beginPath(); ctx.arc(0, 0, 3, 0, Math.PI * 2); ctx.fill();
                break;
            case "mage": // star
                for (int k = 0; k < 10; k++) { double r = k % 2 != 0 ? 4 : 10, a = -Math.PI / 2 + (k * Math.PI) / 5; ctx.lineTo(Math.Cos(a) * r, Math.Sin(a) * r); }
                ctx.closePath(); ctx.fill();
                break;
            case "builder": // hammer
                ctx.moveTo(-6, 9); ctx.lineTo(3, -3); ctx.stroke();
                ctx.beginPath(); ctx.moveTo(-3, -8); ctx.lineTo(8, -1); ctx.lineTo(5, 3); ctx.lineTo(-6, -4); ctx.closePath(); ctx.fill();
                break;
            case "drakerider": // wings
                ctx.moveTo(-11, -6); ctx.quadraticCurveTo(-4, -4, 0, 6); ctx.quadraticCurveTo(4, -4, 11, -6); ctx.quadraticCurveTo(6, 2, 0, 9); ctx.quadraticCurveTo(-6, 2, -11, -6); ctx.closePath(); ctx.fill();
                break;
        }
    }

    /// A lit rim and soft shine so tokens read as raised pieces.
    static void gloss(Canvas2D ctx, bool square)
    {
        var g = ctx.createLinearGradient(0, -19, 0, 19);
        g.addColorStop(0, "rgba(255,255,255,0.34)"); g.addColorStop(0.5, "rgba(255,255,255,0)"); g.addColorStop(1, "rgba(0,0,0,0.28)");
        ctx.save();
        ctx.fillGradient = g;
        ctx.beginPath(); if (square) ctx.roundRect(-16, -16, 32, 32, 6); else ctx.arc(0, 0, 18, 0, Math.PI * 2); ctx.fill();
        ctx.strokeStyle = "rgba(255,255,255,0.5)"; ctx.lineWidth = 1;
        ctx.beginPath(); if (square) ctx.roundRect(-15, -15, 30, 30, 5.5); else ctx.arc(0, 0, 16.6, 0, Math.PI * 2); ctx.stroke();
        ctx.restore();
    }
    public const string DARK_COLOR = "#2a1838", RAIDER_COLOR = "#6e3b22";
    public static RaceDef? raceOfOwner(State s, int owner) => owner == NEUTRAL ? null : RACES[s.players[owner].race];

    static void drawUnit(Canvas2D ctx, State s, Unit u, double px, double py, bool mine, bool inCity)
    {
        bool civ = isCivilian(u);
        double cx = px + TILE / 2, cy = py + TILE / 2, scale = 1;
        if (civ) { cx -= 15; cy += 13; scale = 0.62; } else if (inCity) { cx += 14; cy -= 15; scale = 0.78; }
        var race = raceOfOwner(s, u.owner);
        bool spent = mine && u.moves <= 0 && (civ || u.attacksLeft <= 0);
        ctx.save();
        ctx.translate(cx, cy); ctx.scale(scale, scale);
        if (u.embarked)
        {
            ctx.fillStyle = "#6b4f2e";
            ctx.beginPath(); ctx.moveTo(-23, 6); ctx.quadraticCurveTo(0, 30, 23, 6); ctx.closePath(); ctx.fill();
        }
        ctx.fillStyle = "rgba(5,12,14,0.4)";
        ctx.beginPath(); ctx.ellipse(1, 20, 17, 5.5, 0, 0, Math.PI * 2); ctx.fill();
        ctx.fillStyle = race != null ? Palette.Player(race.id) : u.roams == "thrall" ? DARK_COLOR : !string.IsNullOrEmpty(u.roams) ? RAIDER_COLOR : NEUTRAL_COLOR;
        ctx.strokeStyle = INK;
        ctx.lineWidth = 2;
        if (UNITS[u.type].hero) { ctx.save(); ctx.strokeStyle = "#d9a514"; ctx.lineWidth = 3; ctx.beginPath(); ctx.arc(0, 0, 22.5, 0, Math.PI * 2); ctx.stroke(); ctx.restore(); }
        ctx.beginPath();
        if (civ) ctx.roundRect(-17, -17, 34, 34, 7); else ctx.arc(0, 0, 19, 0, Math.PI * 2);
        ctx.fill(); ctx.stroke();
        gloss(ctx, civ);
        ctx.strokeStyle = ctx.fillStyle = race != null ? Palette.Ink(race.id) : "#f4efe2";
        ctx.lineWidth = 2.4; ctx.lineCap = "round"; ctx.lineJoin = "round";
        glyph(ctx, u.type);
        int tier = UNITS[u.type].tier;
        if (!civ && tier > 1) for (int k = 0; k < tier; k++) { ctx.beginPath(); ctx.arc((k - (tier - 1) / 2.0) * 6, 14, 1.8, 0, Math.PI * 2); ctx.fill(); }
        if (u.fortified > 0 && !civ) { ctx.strokeStyle = INK; ctx.lineWidth = 1.5; ctx.setLineDash(3, 3); ctx.beginPath(); ctx.arc(0, 0, 22.5, 0, Math.PI * 2); ctx.stroke(); ctx.setLineDash(); }
        if (spent) { ctx.fillStyle = "rgba(16,25,27,0.5)"; ctx.beginPath(); ctx.arc(0, 0, 21, 0, Math.PI * 2); ctx.fill(); }
        if (mine && u.promos.Count < new[] { 15, 45, 90 }.Count((x) => u.xp >= x))
        {
            ctx.fillStyle = "#d9a514"; ctx.strokeStyle = INK; ctx.lineWidth = 1.2;
            ctx.beginPath(); ctx.moveTo(14, -22); ctx.lineTo(20, -12); ctx.lineTo(8, -12); ctx.closePath(); ctx.fill(); ctx.stroke();
        }
        if (u.hp < 100)
        {
            ctx.fillStyle = INK; ctx.fillRect(-16, 23, 32, 6);
            ctx.fillStyle = u.hp > 60 ? "#5f9e4a" : u.hp > 30 ? "#d6a21f" : "#c2452f";
            ctx.fillRect(-15, 24, (30 * Math.Max(0, u.hp)) / 100, 4);
        }
        if (UNITS[u.type].capacity > 0) { int n = cargoCount(s, u); if (n > 0) cargoBadge(ctx, -19, -19, n, (race != null ? Palette.Player(race.id) : NEUTRAL_COLOR)); }
        ctx.restore();
    }
    /// How many units a ship carries: a small tag with that many heads (up to four) and the number.
    public static void cargoBadge(Canvas2D ctx, double x, double y, int n, string colour)
    {
        double w = 12 + 6 * Math.Min(n, 4);
        ctx.fillStyle = "#f4efe2"; ctx.strokeStyle = INK; ctx.lineWidth = 1.5;
        ctx.beginPath(); ctx.roundRect(x - w / 2, y - 7, w, 14, 5); ctx.fill(); ctx.stroke();
        ctx.fillStyle = colour; ctx.strokeStyle = INK; ctx.lineWidth = 1;
        for (int k = 0; k < Math.Min(n, 4); k++)
        {
            double hx = x - w / 2 + 6 + k * 6;
            ctx.beginPath(); ctx.arc(hx, y - 1.5, 2.3, 0, Math.PI * 2); ctx.fill(); ctx.stroke();
            ctx.beginPath(); ctx.roundRect(hx - 2.4, y + 1.2, 4.8, 3.8, 1.5); ctx.fill();
        }
        ctx.fillStyle = INK; ctx.font = "700 10px Georgia, serif"; ctx.textAlign = "center"; ctx.textBaseline = "middle";
        ctx.fillText(n.ToString(), x + w / 2 - 4.5, y + 0.5);
    }

    /// Whether a city is in combat, as the viewer sees it: it was hit this turn or last, or the selected unit can attack it now.
    /// Then its plate shows the city's and the walls' health large, with numbers, and what an aimed attack would take off.
    public static CityFight? fightFor(State s, View v, City c)
    {
        bool aimed = v.blow != null && v.blow.city == c.id;
        if (!aimed && !underAttack(s, c) && !v.cityTargets.Contains(c.id)) return null;
        return new CityFight { loseWalls = aimed ? v.blow!.toWalls : 0, loseCity = aimed ? v.blow!.toCity : 0 };
    }

    static void drawCity(Canvas2D ctx, State s, City c, double px, double py, Making? making, CityFight? fight = null)
    {
        var race = raceOfOwner(s, c.owner);
        string color = race != null ? Palette.Player(race.id) : c.dark ? DARK_COLOR : NEUTRAL_COLOR;
        ctx.save();
        ctx.strokeStyle = INK; ctx.lineWidth = 1.8; ctx.lineJoin = "round";
        if (c.buildings.Contains("walls"))
        {
            ctx.fillStyle = "#b9ad98";
            ctx.fillRect(px + 8, py + 30, TILE - 16, 20); ctx.strokeRect(px + 8, py + 30, TILE - 16, 20);
            for (int k = 0; k < 5; k++) { ctx.fillRect(px + 8 + k * 10.4, py + 24, 6.5, 7); ctx.strokeRect(px + 8 + k * 10.4, py + 24, 6.5, 7); }
        }
        int houses = Math.Min(4, 1 + c.size / 3);
        for (int k = 0; k < houses; k++)
        {
            double hx = px + 9 + k * 10.5, hy = py + 35 - (k % 2) * 6, hw = 11, hh = 12;
            ctx.fillStyle = "rgba(5,12,14,0.3)"; ctx.fillRect(hx + 2, hy + 3, hw, hh);
            ctx.fillStyle = "#f5ecd6"; ctx.fillRect(hx, hy, hw, hh); ctx.strokeRect(hx, hy, hw, hh);
            ctx.fillStyle = color;
            ctx.beginPath(); ctx.moveTo(hx - 2, hy); ctx.lineTo(hx + hw / 2, hy - 9); ctx.lineTo(hx + hw + 2, hy); ctx.closePath(); ctx.fill(); ctx.stroke();
        }
        ctx.restore();
        cityBanner(ctx, s, c, px, py, making, true, fight);
    }
    /// The number on a tile a quarter could stand on: what it would give there, with the yield's icon where it is a yield.
    public static void spotNumber(Canvas2D ctx, double n, string? kind, double x, double y, bool halo)
    {
        string text = "+" + Js.Str(n);
        bool icon = kind != null && Icons.ICONS.ContainsKey(kind);
        ctx.font = "700 20px Georgia, serif"; ctx.textAlign = "center"; ctx.textBaseline = "middle";
        double w = ctx.measureText(text).width, tx = icon ? x - 9 : x;
        if (halo) { ctx.lineWidth = 4; ctx.strokeStyle = "rgba(255,246,214,0.9)"; ctx.strokeText(text, tx, y); }
        ctx.fillStyle = INK; ctx.fillText(text, tx, y);
        if (icon) Icons.drawIcon(ctx, kind!, tx + w / 2 + 10, y, 17);
    }
    /// The name plate under a city, with its size, health and capital star.
    public static void cityBanner(Canvas2D ctx, State s, City c, double px, double py, Making? making = null, bool star = true, CityFight? fight = null)
    {
        var race = raceOfOwner(s, c.owner);
        string color = race != null ? Palette.Player(race.id) : c.dark ? DARK_COLOR : NEUTRAL_COLOR;
        ctx.save();
        ctx.strokeStyle = INK; ctx.lineWidth = 1.8; ctx.lineJoin = "round";
        ctx.font = "600 11px Georgia, \"Times New Roman\", serif";
        double w = Math.Max(44, ctx.measureText(c.name).width + 30);
        double lx = px + TILE / 2 - w / 2, ly = py + TILE - 13;
        ctx.fillStyle = "rgba(0,0,0,0.35)";
        ctx.beginPath(); ctx.roundRect(lx + 1, ly + 2, w, 15, 7.5); ctx.fill();
        ctx.fillStyle = "rgba(18,28,30,0.94)";
        ctx.beginPath(); ctx.roundRect(lx, ly, w, 15, 7.5); ctx.fill(); ctx.stroke();
        ctx.fillStyle = color;
        ctx.beginPath(); ctx.roundRect(lx, ly, 19, 15, new[] { 7.5, 0, 0, 7.5 }); ctx.fill(); ctx.stroke();
        ctx.fillStyle = race != null ? Palette.Ink(race.id) : "#fff";
        ctx.textAlign = "center"; ctx.textBaseline = "middle";
        ctx.fillText(Js.Str(c.size), lx + 9.5, ly + 8);
        ctx.fillStyle = "#f2ead6";
        ctx.fillText(c.name, lx + 19 + (w - 19) / 2, ly + 8);
        double max = cityMaxHp(c);
        if (fight != null) combatBars(ctx, s, c, px + TILE / 2, ly - 4, fight);
        else if (c.hp < max)
        {
            ctx.fillStyle = INK; ctx.fillRect(lx + 4, ly - 7, w - 8, 6);
            ctx.fillStyle = c.hp > max * 0.6 ? "#5f9e4a" : c.hp > max * 0.3 ? "#d6a21f" : "#c2452f";
            ctx.fillRect(lx + 5, ly - 6, ((w - 10) * Math.Max(0, c.hp)) / max, 4);
        }
        if (fight == null && wallShare(s, c) is double wf) wallBar(ctx, lx + 2, c.hp < max ? ly - 17 : ly - 10, w - 4, wf);
        if (making != null)
        {
            ctx.font = "600 10px system-ui, sans-serif";
            double mw = ctx.measureText(making.text).width + 14, mx = px + TILE / 2 - mw / 2, my = ly + 17;
            ctx.lineWidth = 1.2;
            ctx.fillStyle = making.idle ? "#e2b64a" : "rgba(18,28,30,0.9)";
            ctx.beginPath(); ctx.roundRect(mx, my, mw, 13, 6.5); ctx.fill(); ctx.stroke();
            ctx.fillStyle = making.idle ? "#2a2110" : "#cfd8cf";
            ctx.fillText(making.text, px + TILE / 2, my + 7);
            ctx.lineWidth = 1.8;
        }
        if (making is { fate: true })
        {
            // a city just taken whose fate waits for the person: a gold tag under its plate, until they keep, sack, burn or return it
            string text = T.siege.fatePlate;
            ctx.font = "700 10px system-ui, sans-serif"; ctx.textAlign = "center"; ctx.textBaseline = "middle";
            double fw = ctx.measureText(text).width + 14, fx = px + TILE / 2 - fw / 2, fy = ly + 32;
            ctx.lineWidth = 1.2; ctx.strokeStyle = INK;
            ctx.fillStyle = "#e8bd58";
            ctx.beginPath(); ctx.roundRect(fx, fy, fw, 13, 6.5); ctx.fill(); ctx.stroke();
            ctx.fillStyle = "#2a1c08";
            ctx.fillText(text, px + TILE / 2, fy + 7);
            ctx.lineWidth = 1.8;
        }
        if (c.siege is int sg && sg > 0)
        {
            // a besieged city: an amber tag under its plate (under what it is making, for your own), with the turns of siege
            string text = T.siege.besieged(sg);
            ctx.font = "700 10px system-ui, sans-serif"; ctx.textAlign = "center"; ctx.textBaseline = "middle";
            double sw = ctx.measureText(text).width + 14, sx = px + TILE / 2 - sw / 2, sy = ly + (making != null ? (making.fate ? 47 : 32) : 17);
            ctx.lineWidth = 1.2; ctx.strokeStyle = INK;
            ctx.fillStyle = "#d6a21f";
            ctx.beginPath(); ctx.roundRect(sx, sy, sw, 13, 6.5); ctx.fill(); ctx.stroke();
            ctx.fillStyle = "#2a1c08";
            ctx.fillText(text, px + TILE / 2, sy + 7);
            ctx.lineWidth = 1.8;
        }
        if (cityRestless(c))
        {
            // a restless city: a red mark at the end of its plate
            ctx.fillStyle = "#c2452f"; ctx.strokeStyle = INK; ctx.lineWidth = 1.4;
            ctx.beginPath(); ctx.arc(lx + w - 1, ly + 1, 7.5, 0, Math.PI * 2); ctx.fill(); ctx.stroke();
            ctx.fillStyle = "#fff"; ctx.font = "700 12px system-ui, sans-serif"; ctx.textAlign = "center"; ctx.textBaseline = "middle";
            ctx.fillText("!", lx + w - 1, ly + 1.5);
        }
        if (making is { noRoom: true })
        {
            // no housing left: an amber house at the start of the plate, over the size
            double hx = lx + 1, hy = ly + 1;
            ctx.fillStyle = "#e0a63a"; ctx.strokeStyle = INK; ctx.lineWidth = 1.4;
            ctx.beginPath(); ctx.arc(hx, hy, 7.5, 0, Math.PI * 2); ctx.fill(); ctx.stroke();
            ctx.fillStyle = "#2a2110";
            ctx.beginPath(); ctx.moveTo(hx - 4.5, hy + 0.2); ctx.lineTo(hx, hy - 4.3); ctx.lineTo(hx + 4.5, hy + 0.2); ctx.closePath(); ctx.fill();
            ctx.fillRect(hx - 3, hy, 6, 4);
            ctx.lineWidth = 1.8;
        }
        if (c.capital && star)
        {
            ctx.fillStyle = "#d9a514"; ctx.lineWidth = 1;
            ctx.beginPath();
            for (int k = 0; k < 10; k++) { double r = k % 2 != 0 ? 3 : 7, a = -Math.PI / 2 + (k * Math.PI) / 5; ctx.lineTo(px + 14 + Math.Cos(a) * r, py + 14 + Math.Sin(a) * r); }
            ctx.closePath(); ctx.fill(); ctx.stroke();
        }
        ctx.restore();
    }

    /// A shield, the city's own health (the "shield" figure of the city panel), as a path for the canvas; made when first drawn.
    static Path2D? shieldGlyph;
    static Path2D SHIELD_GLYPH => shieldGlyph ??= new Path2D("M12 2l8 3v6.500c0 5-3.500 8.500-8 10.500-4.500-2-8-5.500-8-10.500V5z");

    /// The large health readout over a city in combat, its bottom edge at y: a dark plate with a row for the walls (if any) over
    /// a row for the city, each a picture, a bar and the numbers. What an aimed attack would take off is shown as a pale striped
    /// end of the bar and the number it would leave, so the person sees the blow before confirming it.
    public static void combatBars(Canvas2D ctx, State s, City c, double cx, double y, CityFight f)
    {
        var m = Mood.Cur;
        double wallMax = wallMaxHp(s, c), cityMax = cityMaxHp(c);
        int rows = wallMax > 0 ? 2 : 1;
        const double W = 138, RH = 15;
        double h = rows * RH + 6, x = cx - W / 2, top = y - h;
        ctx.save();
        ctx.fillStyle = "rgba(0,0,0,0.35)";
        ctx.beginPath(); ctx.roundRect(x + 1, top + 2, W, h, 6); ctx.fill();
        ctx.fillStyle = "rgba(18,28,30,0.95)"; ctx.strokeStyle = INK; ctx.lineWidth = 1.8;
        ctx.beginPath(); ctx.roundRect(x, top, W, h, 6); ctx.fill(); ctx.stroke();
        // a thin rim in the mood's warning red: this city is in a fight
        ctx.strokeStyle = "#c2452f"; ctx.lineWidth = 1.2;
        ctx.beginPath(); ctx.roundRect(x + 2, top + 2, W - 4, h - 4, 4.5); ctx.stroke();
        double ry = top + 3;
        if (wallMax > 0)
        {
            double share = Math.Clamp(c.walls / wallMax, 0, 1);
            bool low = share <= 0.3;
            ctx.save();
            ctx.translate(x + 5, ry + 1); ctx.scale(13 / 24.0, 13 / 24.0);
            ctx.lineJoin = "round"; ctx.fillStyle = low ? "#e0664c" : "#" + m.Wall.ToHtml(false); ctx.strokeStyle = INK; ctx.lineWidth = 2.6;
            ctx.stroke(WALL_GLYPH.fill); ctx.fill(WALL_GLYPH.fill);
            ctx.fillStyle = INK; ctx.fill(WALL_GLYPH.cut);
            ctx.restore();
            healthRow(ctx, x + 21, ry + 3, c.walls, wallMax, f.loseWalls, low ? "#c2452f" : "#" + m.Stone.ToHtml(false), low ? null : "#" + m.StoneDark.ToHtml(false));
            ry += RH;
        }
        {
            double share = Math.Clamp(c.hp / cityMax, 0, 1);
            string col = share > 0.6 ? "#5f9e4a" : share > 0.3 ? "#d6a21f" : "#c2452f";
            ctx.save();
            ctx.translate(x + 5, ry + 1); ctx.scale(13 / 24.0, 13 / 24.0);
            ctx.lineJoin = "round"; ctx.fillStyle = col; ctx.strokeStyle = INK; ctx.lineWidth = 2.6;
            ctx.stroke(SHIELD_GLYPH); ctx.fill(SHIELD_GLYPH);
            ctx.restore();
            healthRow(ctx, x + 21, ry + 3, c.hp, cityMax, f.loseCity, col, null);
        }
        ctx.restore();
    }
    /// One row of combatBars: a bar 9 high from x, and the numbers after it ("60/100", or "60 → 35" while an attack is aimed).
    static void healthRow(Canvas2D ctx, double x, double y, double have, double max, double lose, string fill, string? joint)
    {
        const double BW = 70, BH = 9;
        have = Math.Clamp(have, 0, max);
        double after = Math.Max(0, have - lose);
        ctx.fillStyle = INK; ctx.fillRect(x, y, BW, BH);
        ctx.fillStyle = "rgba(255,255,255,0.12)"; ctx.fillRect(x + 1, y + 1, BW - 2, BH - 2);
        double fw = (BW - 2) * have / max, aw = (BW - 2) * after / max;
        ctx.fillStyle = fill; ctx.fillRect(x + 1, y + 1, aw, BH - 2);
        if (joint != null && aw > 0)
        {
            ctx.fillStyle = joint;
            ctx.fillRect(x + 1, y + 4.1, aw, 0.9);
            for (double jx = x + 5; jx < x + aw - 1; jx += 6) ctx.fillRect(jx, y + 1, 0.9, 3.1);
            for (double jx = x + 8; jx < x + aw - 1; jx += 6) ctx.fillRect(jx, y + 5, 0.9, 3);
        }
        if (fw > aw)
        {
            // the part the aimed blow would take: pale, striped
            ctx.fillStyle = "#f3e3b4"; ctx.fillRect(x + 1 + aw, y + 1, fw - aw, BH - 2);
            ctx.fillStyle = "#c2452f";
            for (double sx = x + 1 + aw; sx < x + 1 + fw; sx += 4) ctx.fillRect(sx, y + 1, 1.6, BH - 2);
        }
        ctx.font = "700 10px system-ui, sans-serif"; ctx.textAlign = "left"; ctx.textBaseline = "middle";
        if (lose > 0)
        {
            ctx.fillStyle = "#f2ead6"; ctx.fillText($"{Js.Str(Math.Round(have))}", x + BW + 5, y + BH / 2 + 0.5);
            double tw = ctx.measureText($"{Js.Str(Math.Round(have))}").width;
            ctx.fillStyle = "#f0a58f"; ctx.fillText($"\u2192{Js.Str(Math.Round(after))}", x + BW + 7 + tw, y + BH / 2 + 0.5);
        }
        else
        {
            ctx.fillStyle = "#f2ead6"; ctx.fillText($"{Js.Str(Math.Round(have))}/{Js.Str(max)}", x + BW + 5, y + BH / 2 + 0.5);
        }
    }

    /// The walls' picture (the "walls" glyph of Icons.cs), as paths for the canvas; made when first drawn.
    static (Path2D fill, Path2D cut)? wallGlyph;
    static (Path2D fill, Path2D cut) WALL_GLYPH => wallGlyph ??= (new Path2D("M3 21V7h3.500v3H10V7h4v3h3.500V7H21v14z"), new Path2D("M10 21v-5.500a2 2 0 0 1 4 0V21z"));
    /// The walls' health over a city's plate: the walls' picture, then a strip of stone in the mood's own colours, coursed like
    /// masonry, with merlons on top so it reads as walls and not as the city's own health. It goes red once the walls are nearly down.
    public static void wallBar(Canvas2D ctx, double x, double y, double w, double share)
    {
        var m = Mood.Cur;
        string stone = "#" + m.Stone.ToHtml(false), joint = "#" + m.StoneDark.ToHtml(false);
        share = Math.Clamp(share, 0, 1);
        ctx.save();
        // the walls' picture (the same one as in the city's panel), in the mood's wall colour
        ctx.save();
        ctx.translate(x - 1, y - 2); ctx.scale(12 / 24.0, 12 / 24.0);
        ctx.lineJoin = "round"; ctx.fillStyle = share > 0.3 ? "#" + m.Wall.ToHtml(false) : "#e0664c"; ctx.strokeStyle = INK; ctx.lineWidth = 2.6;
        ctx.stroke(WALL_GLYPH.fill); ctx.fill(WALL_GLYPH.fill);
        ctx.fillStyle = INK; ctx.fill(WALL_GLYPH.cut);
        ctx.restore();
        double bx = x + 13, bw = w - 13;
        ctx.fillStyle = INK;
        ctx.fillRect(bx, y, bw, 8);
        foreach (double mx in new[] { bx, bx + bw / 2 - 2.5, bx + bw - 5 }) ctx.fillRect(mx, y - 3, 5, 3.5);
        ctx.fillStyle = "rgba(255,255,255,0.14)";
        ctx.fillRect(bx + 1, y + 1, bw - 2, 6);
        double fw = (bw - 2) * share;
        ctx.fillStyle = share > 0.3 ? stone : "#c2452f";
        ctx.fillRect(bx + 1, y + 1, fw, 6);
        if (share > 0.3)
        {
            // courses and joints: a line along the middle, and staggered joints above and below it
            ctx.fillStyle = joint;
            ctx.fillRect(bx + 1, y + 3.6, fw, 0.9);
            for (double jx = bx + 5; jx < bx + fw - 1; jx += 6) ctx.fillRect(jx, y + 1, 0.9, 2.6);
            for (double jx = bx + 8; jx < bx + fw - 1; jx += 6) ctx.fillRect(jx, y + 4.5, 0.9, 2.5);
        }
        ctx.restore();
    }

    static void drawQuarter(Canvas2D ctx, Tile t, string color, string ink, double px, double py)
    {
        double x = px + TILE / 2, y = py + TILE / 2 + 2;
        ctx.strokeStyle = INK; ctx.lineWidth = 1.8; ctx.lineJoin = "round";
        ctx.fillStyle = t.pillaged ? "#b7ab95" : "#f5ecd6";
        ctx.fillRect(x - 15, y - 6, 30, 20); ctx.strokeRect(x - 15, y - 6, 30, 20);
        ctx.fillStyle = t.pillaged ? "#8f8674" : color;
        ctx.beginPath(); ctx.moveTo(x - 19, y - 6); ctx.lineTo(x, y - 22); ctx.lineTo(x + 19, y - 6); ctx.closePath(); ctx.fill(); ctx.stroke();
        quarterSign(ctx, t.quarter!, x, y + 4);
        ctx.fillStyle = ink;
        if (t.pillaged) slash(ctx, x, y);
    }

    delegate void EachTile(int tx, int ty, int i, double px, double py);

    /// Draws the map. The canvas must already be begun on the item that shows it; `v.width` and `v.height` are that item's size.
    public static void draw(Canvas2D ctx, State s, View v)
    {
        var p = s.players[v.player];
        ctx.setTransform(1, 0, 0, 1, 0, 0);
        ctx.fillStyle = FOG;
        ctx.fillRect(-v.pad, -v.pad, v.width + 2 * v.pad, v.height + 2 * v.pad);
        double z = v.cam.zoom;
        ctx.setTransform(z, 0, 0, z * TILT, (v.width / 2) - v.cam.x * z, (v.height / 2) - v.cam.y * z * TILT);
        // Draws something standing on a tile: full height, feet on the tile's lower edge.
        void up(double py, Action f)
        {
            ctx.save(); ctx.translate(0, py + TILE); ctx.scale(1, 1 / TILT); ctx.translate(0, -(py + TILE));
            f(); ctx.restore();
        }

        double hw = v.width / 2 + v.pad, hh = v.height / 2 + v.pad;
        // one column to the left for the shifted odd rows; rows above for banners hanging down, a row below for things standing tall
        int x0 = Js.FloorI((v.cam.x - hw / v.cam.zoom) / TILE) - 1, x1 = Js.FloorI((v.cam.x + hw / v.cam.zoom) / TILE);
        int y0 = Js.FloorI((v.cam.y - hh / v.cam.zoom / TILT) / ROW) - 2, y1 = Js.FloorI((v.cam.y + hh / v.cam.zoom / TILT) / ROW) + 1;
        var owners = new Dictionary<int, int>();
        foreach (var c in s.cities) owners[c.id] = c.owner;
        bool known(int i) => v.reveal || p.explored[i] == 1;
        bool seen(int i) => v.reveal || v.vis[i] != 0;
        bool veiledAt(int i) => v.hidden != null && v.hidden[i] != 0;
        int? ownerAt(int tx, int ty)
        {
            int i = idx(s, tx, ty);
            var t = s.tiles[i];
            if (t.city == null || !known(i) || veiledAt(i)) return null;
            return owners.TryGetValue(t.city.Value, out int o) ? o : null;
        }
        string colorOf(int o) => o == NEUTRAL ? NEUTRAL_COLOR : Palette.Player(s.players[o].race);
        void each(EachTile f)
        {
            for (int ty = y0; ty <= y1; ty++) for (int tx = x0; tx <= x1; tx++) f(tx, ty, idx(s, tx, ty), tx * TILE + ((ty & 1) != 0 ? TILE / 2.0 : 0), ty * ROW + (HEX_H - TILE) / 2);
        }
        bool detail = v.cam.zoom >= 0.45;

        bool isWet(Tile t) => t.terrain == "coast" || t.terrain == "ocean" || t.terrain == "packice";
        each((tx, ty, i, px, py) =>
        {
            if (!known(i))
            {
                if (!detail) return;
                ctx.fillStyle = (ty & 1) != 0 ? "#131f22" : "#152327";
                hexagon(ctx, px, py, 1); ctx.fill();
                return;
            }
            var t = s.tiles[i];
            if (detail) drawTerrain(ctx, t, i, px, py);
            else { ctx.fillStyle = t.feature != null && FEATURE_FILL.TryGetValue(t.feature, out var ff) ? ff : t.volcano ? "#6e5048" : TERRAIN[t.terrain]; hexagon(ctx, px, py, -0.4); ctx.fill(); }
            bool wet = isWet(t);
            // each side takes a little of the ground beyond it, so terrains meet softly (land with land, water with water)
            if (detail) for (int e = 0; e < 6; e++)
            {
                var (nx, ny) = hexNeighbor(tx, ty, e);
                int ni = idx(s, nx, ny); var nt = s.tiles[ni];
                if (!known(ni) || nt.terrain == t.terrain || isWet(nt) != wet) continue;
                ctx.fillStyle = TERRAIN[nt.terrain];
                ctx.globalAlpha = 0.26; edgeBand(ctx, px, py, e, 0, 0.2); ctx.fill();
                edgeBand(ctx, px, py, e, 0, 0.1); ctx.fill();
                ctx.globalAlpha = 1;
            }
            int? o = ownerAt(tx, ty);
            if (o != null && v.lens.borders)
            {
                ctx.fillStyle = colorOf(o.Value);
                ctx.globalAlpha = wet ? 0.08 : 0.16; hexagon(ctx, px, py); ctx.fill(); ctx.globalAlpha = 1;
            }
            ctx.strokeStyle = "rgba(8,20,22,0.22)"; ctx.lineWidth = 1;
            hexagon(ctx, px, py, 0.5); ctx.stroke();
            if (detail && wet) for (int e = 0; e < 6; e++)
            {
                var (nx, ny) = hexNeighbor(tx, ty, e);
                int ni = idx(s, nx, ny);
                if (!known(ni) || isWet(s.tiles[ni])) continue;
                if (e < 2)
                {
                    // the land behind (NW, NE) stands above the water: a bank and a line of surf
                    ctx.fillStyle = "#5b4a33"; edgeBand(ctx, px, py, e, 0, 0.2); ctx.fill();
                    ctx.fillStyle = "rgba(10,30,40,0.3)"; edgeBand(ctx, px, py, e, 0.2, 0.34); ctx.fill();
                    ctx.fillStyle = "rgba(255,255,255,0.55)"; edgeBand(ctx, px, py, e, 0.2, 0.25); ctx.fill();
                }
                else
                {
                    // beside and in front of the water only the surf shows
                    ctx.fillStyle = "rgba(255,255,255,0.4)"; edgeBand(ctx, px, py, e, 0.03, 0.09); ctx.fill();
                }
            }
        });
        var cityAtI = new Dictionary<int, City>();
        foreach (var c in s.cities) cityAtI[idx(s, c.x, c.y)] = c;
        // rivers and roads
        void link(bool river, Action style)
        {
            style();
            Func<Tile, bool> flag = river ? (t) => t.river : (t) => t.road;
            each((tx, ty, i, px, py) =>
            {
                if (!known(i) || !flag(s.tiles[i])) return;
                double cx = px + TILE / 2, cy = py + TILE / 2;
                bool linked = false, mouth = false; int ends = 0;
                for (int e = 0; e < 6; e++) { var (nx, ny) = hexNeighbor(tx, ty, e); if (flag(s.tiles[idx(s, nx, ny)])) ends++; }
                var crossings = new List<(double x, double y, double mx, double my)>();
                // each tile lays the half that lies on it: from its centre to the middle of the side facing the neighbour
                for (int e = 0; e < 6; e++)
                {
                    var (nx, ny) = hexNeighbor(tx, ty, e);
                    int n = idx(s, nx, ny);
                    var nt = s.tiles[n];
                    if (flag(nt)) { linked = true; if (spareLink(s, tx, ty, e, flag)) continue; }
                    // a river reaches the sea once, where it ends; a road runs into any city beside it
                    else if (river ? !isWet(nt) || mouth || ends > 1 : !cityAtI.ContainsKey(n)) continue;
                    else if (river) mouth = true;
                    linked = true;
                    var a = HEX[EDGE[e][0]]; var b = HEX[EDGE[e][1]];
                    double mx = (a[0] + b[0]) / 2, my = (a[1] + b[1]) / 2;
                    if (!river) { ctx.beginPath(); ctx.moveTo(cx, cy); ctx.lineTo(cx + mx, cy + my); ctx.stroke(); continue; }
                    // a river winds: it crosses the side off its middle, square to it, and bends toward a point off the tile's centre
                    double sh = riverShift(i, n);
                    crossings.Add((cx + mx + (b[0] - a[0]) * sh, cy + my + (b[1] - a[1]) * sh, mx, my));
                }
                if (crossings.Count == 2)
                {
                    // in one side and out another: an S through the tile, square to both sides
                    var (ax, ay, amx, amy) = crossings[0]; var (bx, by, bmx, bmy) = crossings[1];
                    ctx.beginPath(); ctx.moveTo(ax, ay); ctx.bezierCurveTo(ax - amx * 0.55, ay - amy * 0.55, bx - bmx * 0.55, by - bmy * 0.55, bx, by); ctx.stroke();
                }
                else
                {
                    // a spring, a fork or a meeting: each arm bends in toward a point off the centre
                    var (hx, hy) = riverHub(i);
                    foreach (var (ex, ey, mx, my) in crossings) { ctx.beginPath(); ctx.moveTo(ex, ey); ctx.quadraticCurveTo(ex - mx * 0.55, ey - my * 0.55, cx + hx * TILE / 2, cy + hy * TILE / 2); ctx.stroke(); }
                }
                if (!linked) { ctx.beginPath(); ctx.moveTo(cx - 12, cy + 4); ctx.lineTo(cx + 12, cy - 4); ctx.stroke(); }
            });
        }
        link(true, () => { ctx.strokeStyle = "#3f9fc0"; ctx.lineWidth = 7; ctx.lineCap = "round"; ctx.setLineDash(); });
        link(false, () => { ctx.strokeStyle = "#d9c08a"; ctx.lineWidth = 3.5; ctx.lineCap = "round"; ctx.setLineDash(2, 7); });
        ctx.setLineDash();

        if (detail) each((tx, ty, i, px, py) => { if (known(i) && !cityAtI.ContainsKey(i) && string.IsNullOrEmpty(s.tiles[i].quarter)) up(py, () => drawTerrain(ctx, s.tiles[i], i, px, py, true)); });
        // resources, improvements, quarters, borders
        each((tx, ty, i, px, py) =>
        {
            if (!known(i)) return;
            var t = s.tiles[i];
            bool concealed = veiledAt(i);
            int? o = ownerAt(tx, ty);
            if (detail && !cityAtI.ContainsKey(i)) up(py, () =>
            {
                if (!string.IsNullOrEmpty(t.quarter) && !concealed && o != null) { var r = o == NEUTRAL ? null : RACES[s.players[o.Value].race]; drawQuarter(ctx, t, r != null ? Palette.Player(r.id) : NEUTRAL_COLOR, r != null ? Palette.Ink(r.id) : "#fff", px, py); }
                if (!string.IsNullOrEmpty(t.resource) && v.lens.resources && resourceVisible(s, v.player, t))
                    badge(ctx, px + TILE - 19, py + 19, t.resource!, RES_COLOR[RESOURCE_KIND[t.resource!]], "#fff");
                if (t.ruin) badge(ctx, px + 17, py + TILE - 17, "ruin", "#d8cfc0", INK);
                if (t.lair) badge(ctx, px + 17, py + TILE - 17, "lair", RAIDER_COLOR, "#fff");
                if (!string.IsNullOrEmpty(t.improvement) && !concealed)
                {
                    badge(ctx, px + 19, py + 19, t.improvement!, t.pillaged ? "#b7ab95" : "#fffaf0", INK, true);
                    if (t.pillaged) slash(ctx, px + 19, py + 19);
                }
            });
            if (v.lens.yields && detail && seen(i)) up(py, () =>
            {
                var shown = t;
                if (veiledAt(i)) shown = new Tile { terrain = t.terrain, hills = t.hills, feature = t.feature, river = t.river, resource = t.resource, road = t.road, pillaged = t.pillaged, city = t.city, ruin = t.ruin, lair = t.lair };
                var y = veiledAt(i) ? tileYield(s, v.player, shown) : tileYieldAt(s, v.player, i);
                drawYields(ctx, new[] { ("food", y.Get("food", 0)), ("production", y.Get("production", 0)), ("gold", y.Get("gold", 0)), ("mana", y.Get("mana", 0)) }, px + TILE / 2, py + TILE - 14);
            });
            if (o == null || !v.lens.borders) return;
            ctx.strokeStyle = colorOf(o.Value);
            ctx.lineWidth = 3.5; ctx.lineCap = "round";
            // the sides that face a tile of another owner, or of none
            double cx = px + TILE / 2, cy = py + TILE / 2, k = 1 - 2 / (TILE / 2.0);
            bool mine(int e) { var (nx, ny) = hexNeighbor(tx, ty, e); return ownerAt(nx, ny) == o; }
            // the side of this tile between corner c and the next one clockwise
            int sideAfter(int c) { for (int e = 0; e < 6; e++) if (EDGE[e][0] == c) return e; return -1; }
            // where the border turns off onto the next tile of the realm: on to the middle of the line's step across the side the
            // two tiles share (the tile beyond draws the other half), so the line runs on without a notch
            void joint(int c, int toward)
            {
                var v = HEX[c]; var w = HEX[toward];
                ctx.moveTo(cx + v[0] * k, cy + v[1] * k);
                ctx.lineTo(cx + v[0] + (w[0] - v[0]) * 0.5 * (1 - k), cy + v[1] + (w[1] - v[1]) * 0.5 * (1 - k));
            }
            ctx.beginPath();
            for (int e = 0; e < 6; e++)
            {
                if (mine(e)) continue;
                int ca = EDGE[e][0], cb = EDGE[e][1];
                var a = HEX[ca]; var b = HEX[cb];
                ctx.moveTo(cx + a[0] * k, cy + a[1] * k); ctx.lineTo(cx + b[0] * k, cy + b[1] * k);
                int before = (ca + 5) % 6, after = (cb + 1) % 6;
                if (mine(sideAfter(before))) joint(ca, before);
                if (mine(sideAfter(cb))) joint(cb, after);
            }
            // access: with the colour-blind-safe colours each realm's border has its own pattern (Palette.Pattern)
            int pat = o.Value == NEUTRAL ? 0 : Palette.Pattern(s.players[o.Value].race);
            if (pat > 0) ctx.setLineDash(pat == 1 ? new double[] { 14, 6 } : pat == 2 ? new double[] { 6, 5 } : new double[] { 1.5, 5.5 });
            ctx.stroke();
            if (pat > 0) ctx.setLineDash();
        });
        each((tx, ty, i, px, py) =>
        {
            if (cityAtI.TryGetValue(i, out var c) && known(i) && !veiledAt(i))
                up(py, () => drawCity(ctx, s, c, px, py, v.building != null && v.building.TryGetValue(c.id, out var mk) ? mk : null, fightFor(s, v, c)));
        });
        // haze over land that is known but not in sight
        ctx.fillStyle = "rgba(8,16,20,0.38)";
        each((tx, ty, i, px, py) => { if (known(i) && !seen(i)) { hexagon(ctx, px, py); ctx.fill(); } });
        // ui-map: the context lens's tint, and its figures (a site's score)
        if (v.tint != null) each((tx, ty, i, px, py) =>
        {
            if (!v.tint.TryGetValue(i, out var css)) return;
            ctx.fillStyle = css; hexagon(ctx, px, py, 3); ctx.fill();
            if (v.tintText != null && detail && v.tintText.TryGetValue(i, out var txt))
                up(py, () => { ctx.font = "700 13px Georgia, serif"; ctx.textAlign = "center"; ctx.textBaseline = "middle"; ctx.lineWidth = 3; ctx.strokeStyle = PAPER; ctx.fillStyle = "#fff6dc"; ctx.strokeText(txt, px + TILE / 2, py + TILE * 0.78); ctx.fillText(txt, px + TILE / 2, py + TILE * 0.78); });
        });
        // worked tiles, moves and placement spots
        if (v.worked != null) each((tx, ty, i, px, py) =>
        {
            if (!v.worked.Contains(i)) return;
            ctx.fillStyle = "rgba(255,252,240,0.85)"; ctx.strokeStyle = INK; ctx.lineWidth = 1.5;
            ctx.beginPath(); ctx.arc(px + TILE / 2, py + TILE / 2, 6, 0, Math.PI * 2); ctx.fill(); ctx.stroke();
        });
        if (v.moves != null) each((tx, ty, i, px, py) =>
        {
            if (!v.moves.ContainsKey(i)) return;
            ctx.fillStyle = "rgba(255,255,255,0.24)"; hexagon(ctx, px, py, 4); ctx.fill();
            ctx.fillStyle = "rgba(255,255,255,0.92)";
            ctx.beginPath(); ctx.arc(px + TILE / 2, py + TILE / 2, 4.5, 0, Math.PI * 2); ctx.fill();
        });
        if (v.spots != null) each((tx, ty, i, px, py) =>
        {
            if (!v.spots.TryGetValue(i, out double n)) return;
            ctx.fillStyle = "rgba(240,199,94,0.55)"; hexagon(ctx, px, py, 4); ctx.fill();
            ctx.strokeStyle = INK; ctx.lineWidth = 2; hexagon(ctx, px, py, 4); ctx.stroke();
            ctx.fillStyle = INK; ctx.font = "700 20px Georgia, serif"; ctx.textAlign = "center"; ctx.textBaseline = "middle";
            if (n >= 0) up(py, () => spotNumber(ctx, n, v.spotsKind, px + TILE / 2, py + TILE / 2, false));
        });
        drawRoute(ctx, s, v);
        // units
        var mil = new Dictionary<int, Unit>(); var civ = new Dictionary<int, Unit>();
        // (units aboard a ship are not drawn: the ship shows how many it carries)
        foreach (var u in s.units) if (u.carrier == null && (v.reveal || canSeeUnit(s, v.player, u))) (isCivilian(u) ? civ : mil)[idx(s, u.x, u.y)] = u;
        double pulse = 0.5 + 0.5 * Math.Sin(v.now / 220);
        each((tx, ty, i, px, py) =>
        {
            if (!seen(i)) return;
            bool inCity = cityAtI.ContainsKey(i);
            bool veiled = inCity && veiledAt(i);
            Unit? c = veiled ? null : civ.GetValueOrDefault(i), m = veiled ? null : mil.GetValueOrDefault(i);
            if (c != null || m != null) up(py, () =>
            {
                if (c != null) drawUnit(ctx, s, c, px, py, c.owner == v.player, inCity);
                if (m != null) drawUnit(ctx, s, m, px, py, m.owner == v.player, inCity);
                if (m != null && v.unitTargets.Contains(m.id))
                {
                    bool hot = v.pending?.unit == m.id;
                    ctx.strokeStyle = hot ? "#8c1c1c" : "#c2452f"; ctx.lineWidth = hot ? 5 : 3 + pulse;
                    ctx.beginPath(); ctx.arc(px + TILE / 2 + (inCity ? 14 : 0), py + TILE / 2 + (inCity ? -15 : 0), inCity ? 20 : 25, 0, Math.PI * 2); ctx.stroke();
                }
            });
            if (cityAtI.TryGetValue(i, out var city) && v.cityTargets.Contains(city.id))
            {
                bool hot = v.pending?.city == city.id;
                ctx.strokeStyle = hot ? "#8c1c1c" : "#c2452f"; ctx.lineWidth = hot ? 5 : 3 + pulse;
                hexagon(ctx, px, py, 3); ctx.stroke();
            }
        });
        if (v.selected != null) each((tx, ty, i, px, py) =>
        {
            if (i != v.selected) return;
            ctx.strokeStyle = INK; ctx.lineWidth = 6; hexagon(ctx, px, py, 2.5); ctx.stroke();
            ctx.strokeStyle = "#ffd866"; ctx.lineWidth = 3; hexagon(ctx, px, py, 2.5); ctx.stroke();
        });
        // ui-map: the person's map pins
        if (v.pins != null && v.pins.Count > 0)
        {
            var at = new Dictionary<int, MapPin>();
            foreach (var pin in v.pins) at[idx(s, pin.x, pin.y)] = pin;
            each((tx, ty, i, px, py) => { if (at.TryGetValue(i, out var pin)) up(py, () => MapPins.Draw(ctx, pin, px + TILE / 2, py + TILE / 2)); });
        }
        // floating numbers
        ctx.textAlign = "center"; ctx.textBaseline = "middle";
        foreach (var e in v.effects)
        {
            double k = (v.now - e.t0) / 900;
            if (k < 0 || k > 1) continue;
            each((tx, ty, i, px, py) =>
            {
                if (i != e.i) return;
                ctx.globalAlpha = 1 - k * k;
                ctx.font = "700 22px Georgia, serif";
                ctx.lineWidth = 4; ctx.strokeStyle = PAPER; ctx.fillStyle = e.color;
                up(py, () => { ctx.strokeText(e.text, px + TILE / 2, py + 8 - k * 26); ctx.fillText(e.text, px + TILE / 2, py + 8 - k * 26); });
            });
        }
        ctx.globalAlpha = 1;
    }

    /// The copy of a tile's centre nearest the camera, in world pixels, and its unwrapped tile coordinates.
    static (int x, int y) nearestCopy(State s, View v, int i)
    {
        int x = i % s.w, y = i / s.w;
        var (cx, cy) = tileCentre(x, y);
        x += (int)Math.Round((v.cam.x - cx) / (s.w * TILE)) * s.w;
        // whole laps only, and an even number of rows, so the rows keep their offset
        int ly = (int)Math.Round((v.cam.y - cy) / (s.h * ROW));
        if ((s.h & 1) == 0) y += ly * s.h;
        return (x, y);
    }
    /// The way shown for the selected unit: one line from tile to tile (gold for an order under way, white for a preview), a dot where
    /// it ends each turn, and a ring on the destination. One path, drawn only while a unit with a way is selected.
    static void drawRoute(Canvas2D ctx, State s, View v)
    {
        if (v.routeEnd == null) return;
        var pts = new List<(double x, double y)>();
        var stopsAt = new List<(double x, double y)>();
        (int x, int y) endAt;
        if (v.route != null && v.route.Count > 1)
        {
            var (x, y) = nearestCopy(s, v, v.route[0]);
            pts.Add(tileCentre(x, y));
            for (int k = 1; k < v.route.Count; k++)
            {
                int n = v.route[k];
                for (int e = 0; e < 6; e++) { var (nx, ny) = hexNeighbor(x, y, e); if (idx(s, nx, ny) == n) { x = nx; y = ny; break; } }
                pts.Add(tileCentre(x, y));
                if (v.routeStops != null && v.routeStops.Contains(k) && k < v.route.Count - 1) stopsAt.Add(pts[^1]);
            }
            endAt = (x, y);
        }
        else endAt = nearestCopy(s, v, v.routeEnd.Value);
        string ink = v.routeUnderWay ? "#ffd866" : "#ffffff";
        ctx.lineCap = "round"; ctx.lineJoin = "round";
        if (pts.Count > 1)
        {
            ctx.beginPath(); ctx.moveTo(pts[0].x, pts[0].y);
            for (int k = 1; k < pts.Count; k++) ctx.lineTo(pts[k].x, pts[k].y);
            ctx.setLineDash(); ctx.strokeStyle = "rgba(8,20,22,0.55)"; ctx.lineWidth = 7; ctx.stroke();
            if (!v.routeUnderWay) ctx.setLineDash(10, 8);
            ctx.strokeStyle = ink; ctx.lineWidth = 3.5; ctx.stroke();
            ctx.setLineDash();
        }
        foreach (var (px, py) in stopsAt)
        {
            ctx.beginPath(); ctx.arc(px, py, 6, 0, Math.PI * 2);
            ctx.fillStyle = ink; ctx.fill(); ctx.strokeStyle = INK; ctx.lineWidth = 2; ctx.stroke();
        }
        var (ex, ey) = tileCentre(endAt.x, endAt.y);
        ctx.beginPath(); ctx.arc(ex, ey, 15, 0, Math.PI * 2);
        ctx.strokeStyle = INK; ctx.lineWidth = 7; ctx.stroke();
        ctx.strokeStyle = ink; ctx.lineWidth = 4; ctx.stroke();
        ctx.beginPath(); ctx.arc(ex, ey, 5, 0, Math.PI * 2); ctx.fillStyle = ink; ctx.fill();
    }

    public static string unitLabel(State s, Unit u) => unitDef(s, u).name;
    public static string resourceLabel(string r) => RESOURCE_NAME[r];

    // ---- in place of the page's tokenCanvas(): a unit token drawn on a canvas, or straight into any CanvasItem ----

    /// A unit token centred on (x, y), `size` across (the token itself fills 40/44 of that, as in the web version).
    public static void token(Canvas2D ctx, string type, string color, string ink, double x, double y, double size = 44)
    {
        ctx.save();
        ctx.translate(x - size / 2, y - size / 2);
        ctx.scale(size / 44, size / 44);
        ctx.translate(22, 22);
        ctx.setLineDash();
        ctx.fillStyle = color; ctx.strokeStyle = INK; ctx.lineWidth = 2; ctx.lineJoin = "miter";
        ctx.beginPath(); ctx.arc(0, 0, 19, 0, Math.PI * 2); ctx.fill(); ctx.stroke();
        gloss(ctx, false);
        ctx.strokeStyle = ctx.fillStyle = ink; ctx.lineWidth = 2.4; ctx.lineCap = "round"; ctx.lineJoin = "round";
        glyph(ctx, type);
        ctx.restore();
    }
    static readonly Canvas2D shared = new();
    /// Screen pixels per unit of an item's space, for crisp edges.
    public static double PixelRatio(CanvasItem item)
    {
        var vp = item.GetViewport();
        double k = vp != null ? vp.GetFinalTransform().Scale.X : 1;
        k *= item.GetGlobalTransformWithCanvas().Scale.X;
        return k > 0.01 ? k : 1;
    }
    /// A unit token as a small picture, for menus: call from the item's `_Draw`.
    public static void DrawToken(CanvasItem item, Vector2 centre, string type, string color, string ink, double size = 44)
    {
        shared.Begin(item, PixelRatio(item));
        token(shared, type, color, ink, centre.X, centre.Y, size);
        shared.End();
    }
    /// A map badge (resource, improvement, ruin, lair) as a small picture, for the key to the map: call from the item's `_Draw`.
    public static void DrawBadge(CanvasItem item, Vector2 centre, string key, string fill, string ink, bool square = false, double scale = 1)
    {
        shared.Begin(item, PixelRatio(item));
        shared.translate(centre.X, centre.Y); shared.scale(scale, scale);
        badge(shared, 0, 0, key, fill, ink, square);
        shared.End();
    }
}
