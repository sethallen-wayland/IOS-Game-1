// A close look at one model on a patch of ground, for the picture taken as each new model is finished:
//   meridian --model=conifer [--ground=grassland] [--count=5] [--zoom=5]
using System.Numerics;

namespace Meridian.Fjell;

public sealed class Showcase
{
    readonly string name; readonly int model, team = -1, ground, water; readonly int fontTitle, fontBody;
    readonly List<Copy> copies = new();
    readonly Vector3 look; readonly float zoom;
    readonly Model.Data data;
    double time;
    readonly (float r, float g, float b) teamTint;

    public Showcase(string name, int fontTitle, int fontBody)
    {
        this.name = name; this.fontTitle = fontTitle; this.fontBody = fontBody;
        data = Model.Load(Path.Combine(Props.Dir, name + ".glb"));
        model = Eng.AddMesh(data.V, data.I, rough: 0.85f);
        if (data.HasTeam) team = Eng.AddMesh(data.TeamV, data.TeamI, rough: 0.7f);
        teamTint = Col.Hex(Host.Arg("team", "#c0392b")).Linear;
        // near enough that the model fills the middle of the picture, whatever its size
        var ext = data.Max - data.Min; float big = MathF.Max(ext.Y, MathF.Max(ext.X, ext.Z) * 0.7f);
        zoom = Host.Arg("zoom", "") is { Length: > 0 } z ? float.Parse(z, System.Globalization.CultureInfo.InvariantCulture) : Math.Clamp(5.3f / MathF.Max(big, 0.05f), 2, 40);

        // seven tiles of ground, the middle one a little raised, and a sea on one side
        var m = new Mb(); var w = new Mb(); w.Jit = 0;
        string land = Host.Arg("ground", "grassland");
        Col top = land switch { "tundra" => Pal.Tundra, "desert" => Pal.Desert, "plains" => Pal.Plains, "snow" => Pal.Glacier, _ => Pal.Grass };
        for (int y = -2; y <= 2; y++)
            for (int x = -3; x <= 3; x++)
            {
                var p = Hex3.Centre(x, y);
                bool sea = y == -2 || (y == -1 && x > 1) || (land == "sea" && Math.Abs(x) + Math.Abs(y) <= 1);
                if (sea) { Prism(m, p, -0.36f, Pal.Sand); Prism(w, p, Hex3.WaterY, Pal.WaterShallow, 0); continue; }
                Prism(m, p, x == 0 && y == 0 ? 0.02f : 0, top);
            }
        ground = m.Upload(); water = w.Upload(Surface.Water, 0.1f);

        // the model in the middle, and a few more about it at other sizes and turns
        int count = int.Parse(Host.Arg("count", "5"));
        var rng = new Rng(7, 11);
        look = Hex3.Centre(0, 0) + new Vector3(0, (data.Max.Y - data.Min.Y) * 0.35f, 0);
        for (int k = 0; k < count; k++)
        {
            float spread = MathF.Max(data.Max.X - data.Min.X, data.Max.Z - data.Min.Z) * 1.1f + 0.05f;
            Vector3 at = k == 0 ? Hex3.Centre(0, 0) + new Vector3(0, land == "sea" ? Hex3.WaterY : 0.02f, 0) : Hex3.Centre(0, 0) + new Vector3(MathF.Cos(k * 2.4f) * spread * (1 + 0.15f * k), 0.02f, MathF.Sin(k * 2.4f) * spread * (0.9f + 0.12f * k));
            float s = k == 0 ? 1 : rng.R(0.6f, 0.9f), yaw = rng.R(0, MathF.Tau);
            copies.Add(Place(at, yaw, s));
        }
    }
    static unsafe Copy Place(Vector3 at, float yaw, float s)
    {
        var c = new Copy(); float cy = MathF.Cos(yaw), sy = MathF.Sin(yaw);
        c.m[0] = cy * s; c.m[2] = -sy * s; c.m[5] = s; c.m[8] = sy * s; c.m[10] = cy * s;
        c.m[12] = at.X; c.m[13] = at.Y; c.m[14] = at.Z; c.m[15] = 1; c.r = c.g = c.b = c.a = 1;
        return c;
    }
    static void Prism(Mb m, Vector3 p, float y, Col top, float depth = 0.3f)
    {
        var up = new Vector3(0, y, 0); var o = p + new Vector3(0, y - 0.5f, 0);
        for (int n = 0; n < 6; n++)
        {
            Vector3 a = p + Hex3.Cnr[n] * 0.985f + up, b = p + Hex3.Cnr[(n + 1) % 6] * 0.985f + up;
            m.Tri(p + up, a, b, top, o);
            if (depth > 0) m.Quad(a, b, b - new Vector3(0, depth, 0), a - new Vector3(0, depth, 0), top.Dk(0.8f), o);
        }
    }

    public bool Frame(double dt, in MerInput input)
    {
        time += dt;
        Span<Copy> one = stackalloc Copy[1]; one[0] = Shapes.At(0, 0, 0);
        Eng.Put(ground, one); if (water >= 0) Eng.Put(water, one);
        Eng.Put(model, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(copies));
        if (team >= 0)
        {
            var tinted = copies.Select(c => { c.r = teamTint.r; c.g = teamTint.g; c.b = teamTint.b; return c; }).ToArray();
            Eng.Put(team, tinted);
        }
        // a three-quarter view from the south-east, a little lower than the map's
        const float fov = 30 * MathF.PI / 180; float pitch = 38 * MathF.PI / 180, yaw = 0.5f;
        float d = MathF.Max(100f, input.height / MathF.Max(input.scale, 1)) / 2 / MathF.Tan(fov / 2) / (50 * zoom);
        var eye = look + new Vector3(MathF.Sin(yaw) * MathF.Cos(pitch), MathF.Sin(pitch), MathF.Cos(yaw) * MathF.Cos(pitch)) * d;
        Eng.Camera(eye.X, eye.Y, eye.Z, look.X, look.Y, look.Z, fov, MathF.Min(0.3f, d * 0.2f), 200f);
        Eng.Light(Sky.Day((float)time));
        var size = data.Max - data.Min;
        Eng.Fall(0, 0, input.width, 56, new Rgba(0.05f, 0.05f, 0.06f, 0.92f), new Rgba(0.05f, 0.05f, 0.06f, 0.70f));
        Eng.Text(24, 36, name.Replace('_', ' ').ToUpperInvariant(), fontTitle, new Rgba(0.93f, 0.74f, 0.41f));
        Eng.Text(24 + Eng.Width(name.ToUpperInvariant(), fontTitle) + 28, 35, $"Blender model  ·  {data.I.Length / 3} triangles  ·  {size.Y:0.00} tall  ·  drawn by Fjell ({(OperatingSystem.IsMacOS() ? "Metal" : "Vulkan")})", fontBody, new Rgba(0.93f, 0.92f, 0.88f));
        return true;
    }
}
