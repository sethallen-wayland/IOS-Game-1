// The game on the Fjell engine. For now: a match of computer players, the land as coloured hexes, and a line of words,
// to see the rules, the board and the flat layer work together. The real map and panels replace this step by step.
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Fjell;

public sealed class Game
{
    State s = null!;
    int landMesh = -1, unitMesh = -1, cityMesh = -1, seaMesh = -1;
    int fontTitle, fontBody;
    double time;
    public const float R = 1f;                  // a hex's corner radius, in metres
    public static readonly float RowStep = 1.5f * R, ColStep = MathF.Sqrt(3) * R;

    public static (float x, float z) Centre(int col, int row) => ((col + 0.5f * (row & 1)) * ColStep, row * RowStep);

    public void Start()
    {
        long seed = long.Parse(Host.Arg("seed", "9000"));
        string size = Host.Arg("map", "duel");
        var races = size == "duel" ? new[] { "humans", "orcs" } : new[] { "humans", "orcs", "elves", "dwarves" };
        s = createGame(new GameConfig { seed = seed, size = size, players = races.Select(r => new PlayerConfig { race = r, ai = true }).ToList() });
        int turns = int.Parse(Host.Arg("turns", "0"));
        Ai.resetAiMemo();
        while (!s.over && s.turn < turns) applyAction(s, Ai.aiNextAction(s));
        Eng.Log($"Meridian.Fjell: {s.w}x{s.h} map, turn {s.turn}, {s.cities.Count} cities, {s.units.Count} units");

        string fonts = Path.Combine(Host.Resources, "art", "fonts");
        fontTitle = Eng.Face(Path.Combine(fonts, "Cinzel-700.ttf"), 22);
        fontBody = Eng.Face(Path.Combine(fonts, "AlegreyaSans-500.ttf"), 17);
        Eng.Build();
        BuildLand();
        unitMesh = Eng.AddMesh(Shapes.Box(0.35f, 0.5f, 0.35f, 0xffffffff).v, Shapes.Box(0.35f, 0.5f, 0.35f, 0xffffffff).i);
        var city = Shapes.Box(0.7f, 0.6f, 0.7f, 0xffffffff); cityMesh = Eng.AddMesh(city.v, city.i, rough: 0.6f);
        Eng.Quality(4, 60);
        Eng.Title("Meridian");
    }

    static uint Colour(Tile t)
    {
        uint c = t.terrain switch
        {
            "ocean" => 0x1f4b63, "coast" => 0x2f7487, "lake" => 0x3b7f8f, "grassland" => 0x5f8f3a, "plains" => 0x9a9a4e, "desert" => 0xd8c07a,
            "tundra" => 0x8a927a, "snow" or "glacier" or "packice" => 0xe8eef2, "mountain" => 0x7a7368, _ => 0x808080,
        };
        if (t.feature is "forest") c = 0x3b6a2c; else if (t.feature is "jungle") c = 0x2f6a34; else if (t.feature is "marsh") c = 0x5a6e4a;
        return c;
    }
    static bool Wet(Tile t) => t.terrain is "ocean" or "coast" or "lake";
    static float Height(Tile t) => Wet(t) ? -0.15f : t.terrain == "mountain" ? 0.9f : t.hills ? 0.35f : 0.05f;

    void BuildLand()
    {
        var v = new List<Vertex>(); var ix = new List<uint>();
        var wv = new List<Vertex>(); var wix = new List<uint>();
        for (int row = 0; row < s.h; row++)
            for (int col = 0; col < s.w; col++)
            {
                var t = s.tiles[row * s.w + col];
                var (cx, cz) = Centre(col, row);
                bool wet = Wet(t);
                var (vv, ii) = wet ? (wv, wix) : (v, ix);
                float y = wet ? -0.02f : Height(t);
                uint rgb = Colour(t), col32 = Shapes.Rgb(rgb);
                Shapes.Hex(vv, ii, cx, y, cz, R * 0.985f, col32, wet ? 0 : 0.6f);
            }
        landMesh = Eng.AddMesh(v.ToArray(), ix.ToArray());
        seaMesh = Eng.AddMesh(wv.ToArray(), wix.ToArray(), surface: Surface.Water);
    }

    static readonly uint[] Owners = { 0xd8b24a, 0xb23a2e, 0x3f7fc0, 0x5aa04a, 0x9a5ac0, 0x40b0b0 };

    public bool Frame(double dt, in MerInput input)
    {
        time += dt;
        // The land, once
        Span<Copy> one = stackalloc Copy[1]; one[0] = Shapes.At(0, 0, 0);
        Eng.Put(landMesh, one); Eng.Put(seaMesh, one);
        var units = new List<Copy>(); var cities = new List<Copy>();
        foreach (var c in s.cities) { var (x, z) = Centre(c.x, c.y); var k = Shapes.At(x, Height(tileAt(s, c.x, c.y)), z); Shapes.Tint(ref k, Owners[((c.owner % Owners.Length) + Owners.Length) % Owners.Length]); cities.Add(k); }
        foreach (var u in s.units) { var (x, z) = Centre(u.x, u.y); var k = Shapes.At(x + 0.3f, Height(tileAt(s, u.x, u.y)), z + 0.2f); Shapes.Tint(ref k, Owners[((u.owner % Owners.Length) + Owners.Length) % Owners.Length]); units.Add(k); }
        Eng.Put(cityMesh, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(cities));
        Eng.Put(unitMesh, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(units));

        // Look at the first player's capital, or the middle of the map
        var home = s.cities.FirstOrDefault(c => c.owner == 0);
        var (ax, az) = home != null ? Centre(home.x, home.y) : Centre(s.w / 2, s.h / 2);
        Eng.Camera(ax + 2, 16, az + 14, ax, 0, az, 0.75f, 0.5f, 600);
        Eng.Light(Sky.Day((float)time));

        // A line of words
        float W = input.width;
        Eng.Fall(0, 0, W, 56, new Rgba(0.05f, 0.05f, 0.06f, 0.92f), new Rgba(0.05f, 0.05f, 0.06f, 0.70f));
        Eng.Line(0, 56, W, 56, 1, new Rgba(0.93f, 0.74f, 0.41f, 0.6f));
        Eng.Text(24, 36, "MERIDIAN", fontTitle, new Rgba(0.93f, 0.74f, 0.41f));
        var p = s.players[0];
        string line = $"Turn {s.turn}   ·   {s.cities.Count(c => c.owner == 0)} cities   ·   {p.gold:0} gold   ·   Circle {p.circle}";
        Eng.Text(200, 35, line, fontBody, new Rgba(0.93f, 0.92f, 0.88f));
        return true;
    }
}

public static class Sky
{
    /// A clear day: 31 numbers in the order MerApi.light reads them.
    public static float[] Day(float time) => new float[]
    {
        0.45f, 0.75f, 0.35f,    3.0f, 2.85f, 2.55f,    0.42f, 0.52f, 0.70f,    0.22f, 0.20f, 0.16f,
        0.62f, 0.70f, 0.80f,    80, 420,    0.72f, 0.80f, 0.90f,    0.30f, 0.48f, 0.78f,
        1.0f, time, 1.05f, 1.05f,    1, 1, 1,    0,
    };
}

public static class Shapes
{
    public static uint Rgb(uint rgb, float a = 1) => ((rgb >> 16) & 255) | (((rgb >> 8) & 255) << 8) | ((rgb & 255) << 16) | ((uint)MathF.Round(a * 255) << 24);
    public static unsafe Copy At(float x, float y, float z, float scale = 1)
    {
        var c = new Copy(); c.m[0] = scale; c.m[5] = scale; c.m[10] = scale; c.m[12] = x; c.m[13] = y; c.m[14] = z; c.m[15] = 1; c.r = c.g = c.b = c.a = 1; return c;
    }
    public static void Tint(ref Copy c, uint rgb) { c.r = ((rgb >> 16) & 255) / 255f; c.g = ((rgb >> 8) & 255) / 255f; c.b = (rgb & 255) / 255f; }
    static Vertex V(float x, float y, float z, float nx, float ny, float nz, uint col) => new() { x = x, y = y, z = z, nx = nx, ny = ny, nz = nz, u = x * 0.5f, v = z * 0.5f, rgba = col };
    /// A hexagonal column: its top at y, sides down to `depth` below.
    public static void Hex(List<Vertex> v, List<uint> ix, float cx, float y, float cz, float r, uint col, float depth)
    {
        uint b = (uint)v.Count;
        v.Add(V(cx, y, cz, 0, 1, 0, col));
        for (int k = 0; k < 6; k++) { float a = MathF.PI / 180 * (60 * k - 30); v.Add(V(cx + r * MathF.Cos(a), y, cz + r * MathF.Sin(a), 0, 1, 0, col)); }
        for (uint k = 0; k < 6; k++) { ix.Add(b); ix.Add(b + 1 + (k + 1) % 6); ix.Add(b + 1 + k); }
        if (depth <= 0) return;
        uint dark = (col & 0xff000000) | (uint)(((col & 0xff) * 0.7f)) | ((uint)(((col >> 8) & 0xff) * 0.7f) << 8) | ((uint)(((col >> 16) & 0xff) * 0.7f) << 16);
        for (int k = 0; k < 6; k++)
        {
            float a0 = MathF.PI / 180 * (60 * k - 30), a1 = MathF.PI / 180 * (60 * (k + 1) - 30), am = (a0 + a1) / 2;
            float nx = MathF.Cos(am), nz = MathF.Sin(am); uint s0 = (uint)v.Count;
            v.Add(V(cx + r * MathF.Cos(a0), y, cz + r * MathF.Sin(a0), nx, 0, nz, dark)); v.Add(V(cx + r * MathF.Cos(a1), y, cz + r * MathF.Sin(a1), nx, 0, nz, dark));
            v.Add(V(cx + r * MathF.Cos(a1), y - depth, cz + r * MathF.Sin(a1), nx, 0, nz, dark)); v.Add(V(cx + r * MathF.Cos(a0), y - depth, cz + r * MathF.Sin(a0), nx, 0, nz, dark));
            ix.Add(s0); ix.Add(s0 + 1); ix.Add(s0 + 2); ix.Add(s0); ix.Add(s0 + 2); ix.Add(s0 + 3);
        }
    }
    public static (Vertex[] v, uint[] i) Box(float w, float h, float d, uint col)
    {
        var v = new List<Vertex>(); var ix = new List<uint>();
        void Q(float ax, float ay, float az, float bx, float by, float bz, float cx, float cy, float cz, float dx, float dy, float dz, float nx, float ny, float nz)
        { uint k = (uint)v.Count; v.Add(V(ax, ay, az, nx, ny, nz, col)); v.Add(V(bx, by, bz, nx, ny, nz, col)); v.Add(V(cx, cy, cz, nx, ny, nz, col)); v.Add(V(dx, dy, dz, nx, ny, nz, col)); ix.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 }); }
        float x = w / 2, z = d / 2;
        Q(-x, 0, z, x, 0, z, x, h, z, -x, h, z, 0, 0, 1); Q(x, 0, -z, -x, 0, -z, -x, h, -z, x, h, -z, 0, 0, -1);
        Q(x, 0, z, x, 0, -z, x, h, -z, x, h, z, 1, 0, 0); Q(-x, 0, -z, -x, 0, z, -x, h, z, -x, h, -z, -1, 0, 0);
        Q(-x, h, z, x, h, z, x, h, -z, -x, h, -z, 0, 1, 0);
        return (v.ToArray(), ix.ToArray());
    }
}
