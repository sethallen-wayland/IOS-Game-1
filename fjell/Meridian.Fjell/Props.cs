// The small things scattered by the hundred (trees, rocks, tufts, reeds, cloud), each kind one mesh drawn as many copies.
// These meshes are stand-ins, the Godot map's simple shapes (godot/game/map3d/Props3D.cs), until the Blender models replace them
// kind by kind.
using System.Numerics;

namespace Meridian.Fjell;

public enum Prop { Conifer, ConiferSnow, Broadleaf, Jungle, DeadTree, Rock, Tuft, Cactus, Reed, Cloud, Count }

/// One scattered thing: where it stands, which way it faces, its size, and a tint over its own colours.
public readonly record struct PropCopy(Prop Kind, Vector3 At, float Yaw, float Scale, Col Tint, float Squash);

public sealed class Props
{
    readonly int[] mesh = new int[(int)Prop.Count * 2];
    readonly int[] farMesh = new int[(int)Prop.Count];
    readonly List<Copy>[] copies = new List<Copy>[(int)Prop.Count * 2];
    public int Count { get; private set; }

    /// The Blender model that stands for each kind (in art/models), where there is one yet.
    public static string File(Prop k) => k switch
    {
        Prop.Conifer => "conifer", Prop.ConiferSnow => "conifer_snow", Prop.Broadleaf => "broadleaf", Prop.Jungle => "jungle_tree",
        Prop.DeadTree => "dead_tree", Prop.Rock => "rock", Prop.Tuft => "tuft", Prop.Cactus => "cactus", Prop.Reed => "reed", _ => "cloud",
    };
    public static string Dir => Path.Combine(Host.Resources, "art", "models");
    public readonly HashSet<Prop> FromBlender = new();

    public Props()
    {
        for (int k = 0; k < copies.Length; k++) copies[k] = new();
        for (int k = 0; k < (int)Prop.Count; k++)
        {
            farMesh[k] = mesh[k + (int)Prop.Count] = -1;
            string far = Path.Combine(Dir, File((Prop)k) + "_far.glb");
            if (System.IO.File.Exists(far)) { var fd = Model.Load(far); farMesh[k] = mesh[k + (int)Prop.Count] = Eng.AddMesh(fd.V, fd.I, rough: 0.85f); }
            string path = Path.Combine(Dir, File((Prop)k) + ".glb");
            if (System.IO.File.Exists(path))
            {
                var d = Model.Load(path);
                mesh[k] = Eng.AddMesh(d.V, d.I, rough: 0.85f);
                FromBlender.Add((Prop)k);
            }
            else mesh[k] = Make((Prop)k);
        }
    }

    /// The trees shorter than the Godot shapes stood, so a wood does not bury the units in it.
    static float Size(Prop k) => k is Prop.Conifer or Prop.ConiferSnow or Prop.Broadleaf or Prop.DeadTree or Prop.Jungle ? 0.85f : 1;

    public unsafe void Add(List<PropCopy> list, Vector3 off, View v)
    {
        float far2 = v.Near * v.Near;
        foreach (var p in list)
        {
            float wx = p.At.X + off.X, wz = p.At.Z + off.Z;
            if (!v.Holds(wx, wz, p.Kind == Prop.Cloud ? 2.5f : 1f)) continue;
            float dx = wx - v.Eye.X, dy = p.At.Y - v.Eye.Y, dz = wz - v.Eye.Z;
            int slot = (int)p.Kind + (dx * dx + dy * dy + dz * dz > far2 && farMesh[(int)p.Kind] >= 0 ? (int)Prop.Count : 0);
            float s = p.Scale * Size(p.Kind), cy = MathF.Cos(p.Yaw), sy = MathF.Sin(p.Yaw);
            var c = new Copy();
            c.m[0] = cy * s; c.m[2] = -sy * s;
            c.m[5] = s * p.Squash;
            c.m[8] = sy * s; c.m[10] = cy * s;
            c.m[12] = p.At.X + off.X; c.m[13] = p.At.Y + off.Y; c.m[14] = p.At.Z + off.Z; c.m[15] = 1;
            var (r, g, b) = p.Tint.Linear; c.r = r; c.g = g; c.b = b; c.a = 1;
            copies[slot].Add(c);
        }
    }
    /// Puts this frame's copies, then forgets them.
    public string Census() => string.Join(" ", Enumerable.Range(0, mesh.Length).Where(k => copies[k].Count > 0).Select(k => $"{(Prop)(k % (int)Prop.Count)}{(k >= (int)Prop.Count ? "(far)" : "")}:{copies[k].Count}"));
    public void Flush()
    {
        if (Environment.GetEnvironmentVariable("MERIDIAN_CENSUS") == "1") Eng.Log("props " + Census());
        Count = 0;
        for (int k = 0; k < mesh.Length; k++)
        {
            if (mesh[k] >= 0) Eng.Put(mesh[k], System.Runtime.InteropServices.CollectionsMarshal.AsSpan(copies[k]));
            Count += copies[k].Count; copies[k].Clear();
        }
    }

    static Vector3 V(float x, float y, float z) => new(x, y, z);
    static int Make(Prop kind)
    {
        var m = new Mb();
        Col trunk = Col.Hex("#7a5236"), dwood = Col.Hex("#5e3f2a");
        switch (kind)
        {
            case Prop.Conifer:
            case Prop.ConiferSnow:
            {
                var c1 = Pal.Conifer; bool snow = kind == Prop.ConiferSnow;
                m.Frustum(V(0, 0, 0), 0.05f, 0.04f, 0.2f, 5, dwood, 0, null, 1, 0);
                m.Frustum(V(0, 0.14f, 0), 0.3f, 0.13f, 0.32f, 6, snow ? Col.Hex("#3f7a5a") : c1, 0, null, 1, 0);
                m.Frustum(V(0, 0.4f, 0), 0.23f, 0.09f, 0.3f, 6, snow ? c1.Lt(0.5f) : c1.Lt(0.08f), 0.5f, null, 1, 0);
                m.Frustum(V(0, 0.65f, 0), 0.15f, 0, 0.36f, 6, snow ? Pal.Snow : c1.Lt(0.16f), 1f, null, 1, 0);
                break;
            }
            case Prop.Broadleaf:
            case Prop.Jungle:
            {
                var c1 = kind == Prop.Jungle ? Col.Hex("#2f6e34") : Pal.Broadleaf;
                m.Rod(V(0, 0, 0), V(0, 0.45f, 0), 0.045f, 0.035f, trunk, 5);
                m.Blob(V(0, 0.66f, 0), V(0.3f, 0.3f, 0.3f), c1, 6, 4, 0.16f, 5, c1.Lt(0.14f));
                m.Blob(V(0.1f, 0.48f, 0.06f), V(0.2f, 0.17f, 0.2f), c1.Dk(0.9f), 5, 3, 0.16f, 9);
                break;
            }
            case Prop.DeadTree:
            {
                var w = Col.Hex("#5a5048"); var top = V(0.04f, 0.5f, -0.01f);
                m.Rod(V(0, 0, 0), V(-0.02f, 0.26f, 0.01f), 0.05f, 0.04f, w, 5); m.Rod(V(-0.02f, 0.26f, 0.01f), top, 0.04f, 0.028f, w, 5);
                m.Rod(top, V(0.2f, 0.78f, 0.05f), 0.026f, 0, w, 4); m.Rod(top, V(-0.14f, 0.86f, -0.06f), 0.026f, 0, w, 4);
                break;
            }
            case Prop.Rock: m.Blob(V(0, 0.3f, 0), V(1, 0.65f, 0.8f), Pal.Rock.Lerp(Pal.RockD, 0.4f), 5, 3, 0.28f, 77); break;
            case Prop.Tuft:
                for (int i = 0; i < 3; i++) { float a = i * 2.1f; m.Frustum(V(MathF.Cos(a) * 0.03f, 0, MathF.Sin(a) * 0.03f), 0.022f, 0, 0.07f + 0.02f * i, 3, Col.White, a); }
                break;
            case Prop.Cactus:
            {
                float h = 0.36f; var cc = Col.Hex("#5e9b56");
                m.Frustum(V(0, 0, 0), 0.05f, 0.045f, h, 6, cc, 0, null, 1, 0); m.Frustum(V(0, h, 0), 0.045f, 0, 0.04f, 6, cc);
                m.Rod(V(0, h * 0.45f, 0), V(0.1f, h * 0.5f, 0), 0.03f, 0.03f, cc, 5); m.Rod(V(0.1f, h * 0.5f, 0), V(0.1f, h * 0.8f, 0), 0.03f, 0.02f, cc, 5);
                m.Rod(V(0, h * 0.3f, 0), V(-0.09f, h * 0.35f, 0), 0.03f, 0.03f, cc, 5); m.Rod(V(-0.09f, h * 0.35f, 0), V(-0.09f, h * 0.62f, 0), 0.03f, 0.02f, cc, 5);
                break;
            }
            case Prop.Reed:
                for (int i = 0; i < 4; i++)
                {
                    float a = i * 1.7f; var b = V(MathF.Cos(a) * 0.04f, 0, MathF.Sin(a) * 0.04f); var tip = b + V(MathF.Cos(a) * 0.03f, 0.2f + 0.04f * i, MathF.Sin(a) * 0.03f);
                    m.Rod(b, tip, 0.008f, 0.008f, Col.Hex("#5d8a3e"), 3);
                    if (i % 2 == 0) m.Rod(tip, tip + V(0, 0.06f, 0), 0.016f, 0.016f, Col.Hex("#6b4a2c"), 4);
                }
                break;
            case Prop.Cloud:
            {
                Col c0 = Col.Hex("#dfe7ec"), top = Col.Hex("#f4f8fa");
                m.Blob(V(0, 0.2f, 0), V(1, 0.5f, 0.9f), c0, 7, 4, 0.14f, 21, top);
                m.Blob(V(0.6f, 0.1f, 0.3f), V(0.6f, 0.34f, 0.55f), c0, 6, 3, 0.14f, 22, top);
                m.Blob(V(-0.55f, 0.1f, -0.2f), V(0.55f, 0.3f, 0.5f), c0, 6, 3, 0.14f, 23, top);
                break;
            }
        }
        return m.Upload(Surface.Solid, 0.85f);
    }
}
