// Reads the models made in Blender (fjell/art/blender): glTF binaries of flat-coloured, low-poly meshes.
// Every mesh of every node is put together into one board mesh, the node's place applied, each material's colour written into
// its vertices (the board's vertices carry colour; there are no textures) and its emission into their glow.
using System.Numerics;
using System.Text.Json;

namespace Meridian.Fjell;

public static class Model
{
    /// A model: its own colours, and apart from them the parts in the realm's colour (materials named "team...": their colour, white or a grey
    /// for a darker shade, is tinted by each copy), so one model serves every realm.
    public sealed class Data
    {
        public Vertex[] V = Array.Empty<Vertex>(); public uint[] I = Array.Empty<uint>();
        public Vertex[] TeamV = Array.Empty<Vertex>(); public uint[] TeamI = Array.Empty<uint>();
        public Vector3 Min, Max;
        public bool HasTeam => TeamI.Length > 0;
    }

    public static Data Load(string path)
    {
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length < 20 || BitConverter.ToUInt32(bytes, 0) != 0x46546C67) throw new InvalidDataException($"{path}: not a glTF binary");
        int jsonLen = BitConverter.ToInt32(bytes, 12);
        using var doc = JsonDocument.Parse(new ReadOnlyMemory<byte>(bytes, 20, jsonLen));
        int binAt = 20 + jsonLen + 8, binLen = bytes.Length > 20 + jsonLen + 8 ? BitConverter.ToInt32(bytes, 20 + jsonLen) : 0;
        var g = doc.RootElement;
        var bin = new ReadOnlyMemory<byte>(bytes, binAt, binLen);
        var mainV = new List<Vertex>(); var mainI = new List<uint>();
        var teamV = new List<Vertex>(); var teamI = new List<uint>();

        var materials = new List<(Col col, float glow, bool team)>();
        if (g.TryGetProperty("materials", out var mats))
            foreach (var m in mats.EnumerateArray())
            {
                var c = new Col(1, 1, 1);
                if (m.TryGetProperty("pbrMetallicRoughness", out var pbr) && pbr.TryGetProperty("baseColorFactor", out var bc))
                    c = new Col(ToSrgb(bc[0].GetSingle()), ToSrgb(bc[1].GetSingle()), ToSrgb(bc[2].GetSingle()), bc[3].GetSingle());
                float glow = 0;
                if (m.TryGetProperty("emissiveFactor", out var ef))
                {
                    float e = MathF.Max(ef[0].GetSingle(), MathF.Max(ef[1].GetSingle(), ef[2].GetSingle()));
                    if (m.TryGetProperty("extensions", out var ex) && ex.TryGetProperty("KHR_materials_emissive_strength", out var es)) e *= es.GetProperty("emissiveStrength").GetSingle();
                    glow = e;
                }
                bool team = m.TryGetProperty("name", out var nm) && (nm.GetString() ?? "").StartsWith("team", StringComparison.Ordinal);
                materials.Add((c, glow, team));
            }

        void Node(int n, Matrix4x4 parent)
        {
            var node = g.GetProperty("nodes")[n];
            var local = Matrix4x4.Identity;
            if (node.TryGetProperty("matrix", out var mx)) { var a = new float[16]; for (int k = 0; k < 16; k++) a[k] = mx[k].GetSingle(); local = new Matrix4x4(a[0], a[1], a[2], a[3], a[4], a[5], a[6], a[7], a[8], a[9], a[10], a[11], a[12], a[13], a[14], a[15]); }
            else
            {
                var sc = node.TryGetProperty("scale", out var s) ? new Vector3(s[0].GetSingle(), s[1].GetSingle(), s[2].GetSingle()) : Vector3.One;
                var r = node.TryGetProperty("rotation", out var q) ? new Quaternion(q[0].GetSingle(), q[1].GetSingle(), q[2].GetSingle(), q[3].GetSingle()) : Quaternion.Identity;
                var t = node.TryGetProperty("translation", out var tr) ? new Vector3(tr[0].GetSingle(), tr[1].GetSingle(), tr[2].GetSingle()) : Vector3.Zero;
                local = Matrix4x4.CreateScale(sc) * Matrix4x4.CreateFromQuaternion(r) * Matrix4x4.CreateTranslation(t);
            }
            var world = local * parent;
            if (node.TryGetProperty("mesh", out var mi)) Mesh(g.GetProperty("meshes")[mi.GetInt32()], world);
            if (node.TryGetProperty("children", out var ch)) foreach (var c in ch.EnumerateArray()) Node(c.GetInt32(), world);
        }
        void Mesh(JsonElement mesh, Matrix4x4 at)
        {
            Matrix4x4.Invert(at, out var inv); var nrmM = Matrix4x4.Transpose(inv);
            foreach (var p in mesh.GetProperty("primitives").EnumerateArray())
            {
                if (p.TryGetProperty("mode", out var mode) && mode.GetInt32() != 4) continue;
                var attr = p.GetProperty("attributes");
                var pos = Floats(g, bin, attr.GetProperty("POSITION").GetInt32(), out int pc);
                var nrm = attr.TryGetProperty("NORMAL", out var na) ? Floats(g, bin, na.GetInt32(), out _) : null;
                float[]? col = null; int colN = 0;
                if (attr.TryGetProperty("COLOR_0", out var ca)) col = Floats(g, bin, ca.GetInt32(), out colN);
                var (mc, glow, team) = p.TryGetProperty("material", out var pm) && pm.GetInt32() < materials.Count ? materials[pm.GetInt32()] : (new Col(1, 1, 1), 0f, false);
                var outV = team ? teamV : mainV; var outI = team ? teamI : mainI;
                uint baseV = (uint)outV.Count; int count = pos.Length / 3;
                for (int k = 0; k < count; k++)
                {
                    var v3 = Vector3.Transform(new Vector3(pos[k * 3], pos[k * 3 + 1], pos[k * 3 + 2]), at);
                    var n3 = nrm != null ? Vector3.Normalize(Vector3.TransformNormal(new Vector3(nrm[k * 3], nrm[k * 3 + 1], nrm[k * 3 + 2]), nrmM)) : Vector3.UnitY;
                    var c = mc;
                    if (col != null) c = c.Mul(new Col(ToSrgb(col[k * colN]), ToSrgb(col[k * colN + 1]), ToSrgb(col[k * colN + 2]), colN > 3 ? col[k * colN + 3] : 1));
                    outV.Add(new Vertex { x = v3.X, y = v3.Y, z = v3.Z, nx = n3.X, ny = n3.Y, nz = n3.Z, u = v3.X * 0.5f, v = v3.Z * 0.5f, rgba = c.Packed, glow = glow });
                }
                if (p.TryGetProperty("indices", out var ia)) foreach (uint i in Indices(g, bin, ia.GetInt32())) outI.Add(baseV + i);
                else for (uint i = 0; i < count; i++) outI.Add(baseV + i);
            }
        }
        int scene = g.TryGetProperty("scene", out var sc0) ? sc0.GetInt32() : 0;
        foreach (var n in g.GetProperty("scenes")[scene].GetProperty("nodes").EnumerateArray()) Node(n.GetInt32(), Matrix4x4.Identity);

        var d = new Data { V = mainV.ToArray(), I = mainI.ToArray(), TeamV = teamV.ToArray(), TeamI = teamI.ToArray() };
        d.Min = new Vector3(float.MaxValue); d.Max = new Vector3(float.MinValue);
        foreach (var v in d.V.Concat(d.TeamV)) { var p = new Vector3(v.x, v.y, v.z); d.Min = Vector3.Min(d.Min, p); d.Max = Vector3.Max(d.Max, p); }
        return d;
    }

    static float ToSrgb(float c) => c <= 0.0031308f ? c * 12.92f : 1.055f * MathF.Pow(c, 1 / 2.4f) - 0.055f;

    static (ReadOnlyMemory<byte> data, int stride, int count, int comp, int type, bool norm) View(JsonElement g, ReadOnlyMemory<byte> bin, int accessor)
    {
        var a = g.GetProperty("accessors")[accessor];
        var bv = g.GetProperty("bufferViews")[a.GetProperty("bufferView").GetInt32()];
        int off = (bv.TryGetProperty("byteOffset", out var bo) ? bo.GetInt32() : 0) + (a.TryGetProperty("byteOffset", out var ao) ? ao.GetInt32() : 0);
        int stride = bv.TryGetProperty("byteStride", out var bs) ? bs.GetInt32() : 0;
        int comp = a.GetProperty("type").GetString() switch { "SCALAR" => 1, "VEC2" => 2, "VEC3" => 3, "VEC4" => 4, _ => 16 };
        int type = a.GetProperty("componentType").GetInt32();
        bool norm = a.TryGetProperty("normalized", out var nz) && nz.GetBoolean();
        return (bin[off..], stride, a.GetProperty("count").GetInt32(), comp, type, norm);
    }
    static int Size(int type) => type switch { 5120 or 5121 => 1, 5122 or 5123 => 2, _ => 4 };
    static float[] Floats(JsonElement g, ReadOnlyMemory<byte> bin, int accessor, out int comp)
    {
        var (data, stride, count, c, type, norm) = View(g, bin, accessor);
        comp = c; int es = Size(type); if (stride == 0) stride = es * c;
        var span = data.Span; var r = new float[count * c];
        for (int k = 0; k < count; k++)
            for (int j = 0; j < c; j++)
            {
                int o = k * stride + j * es;
                r[k * c + j] = type switch
                {
                    5126 => BitConverter.ToSingle(span[o..]),
                    5121 => span[o] / (norm ? 255f : 1f),
                    5123 => BitConverter.ToUInt16(span[o..]) / (norm ? 65535f : 1f),
                    _ => 0,
                };
            }
        return r;
    }
    static IEnumerable<uint> Indices(JsonElement g, ReadOnlyMemory<byte> bin, int accessor)
    {
        var (data, stride, count, _, type, _) = View(g, bin, accessor);
        int es = Size(type); if (stride == 0) stride = es;
        var r = new uint[count]; var span = data.Span;
        for (int k = 0; k < count; k++) r[k] = type switch { 5121 => span[k * stride], 5123 => BitConverter.ToUInt16(span[(k * stride)..]), _ => BitConverter.ToUInt32(span[(k * stride)..]) };
        return r;
    }
}

/// The models uploaded to the board, by name (art/models/NAME.glb), each as its own mesh and its realm-coloured mesh.
public sealed class Models
{
    readonly Dictionary<string, (int main, int team, Model.Data data)?> have = new();
    readonly Dictionary<int, List<Copy>> batch = new();
    public (int main, int team, Model.Data data)? Get(string name)
    {
        if (have.TryGetValue(name, out var m)) return m;
        string path = Path.Combine(Props.Dir, name + ".glb");
        (int, int, Model.Data)? r = null;
        if (File.Exists(path))
        {
            var d = Model.Load(path);
            r = (Eng.AddMesh(d.V, d.I, rough: 0.85f), d.HasTeam ? Eng.AddMesh(d.TeamV, d.TeamI, rough: 0.7f) : -1, d);
        }
        else Eng.Log($"Meridian.Fjell: no model {path}");
        have[name] = r;
        return r;
    }
    /// This frame's view: beyond its Near a model with a plain version (NAME_far.glb) uses it. Unset, always the detailed one.
    public View? View;
    readonly Dictionary<string, string?> farName = new();
    string? Far(string name)
    {
        if (!farName.TryGetValue(name, out var f)) farName[name] = f = File.Exists(Path.Combine(Props.Dir, name + "_far.glb")) ? name + "_far" : null;
        return f;
    }
    /// Puts a copy of the model this frame (sent with Flush): its own colours, and its realm's parts tinted `team`.
    /// `lean` tips the copy by that angle about the world axis `leanAxis` (after its yaw): a lunge, a stagger, a fall.
    public unsafe bool Put(string name, Vector3 at, float yaw, float scale, Col team, float squash = 1, Vector3 leanAxis = default, float lean = 0)
    {
        if (View is { } v && !v.Close(at) && Far(name) is { } f) name = f;
        if (Get(name) is not { } m) return false;
        var c = new Copy();
        if (lean != 0 && leanAxis.LengthSquared() > 1e-6f)
        {
            var r = Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateFromAxisAngle(Vector3.Normalize(leanAxis), lean);
            c.m[0] = r.M11 * scale; c.m[1] = r.M12 * scale; c.m[2] = r.M13 * scale;
            float sq = scale * squash; c.m[4] = r.M21 * sq; c.m[5] = r.M22 * sq; c.m[6] = r.M23 * sq;
            c.m[8] = r.M31 * scale; c.m[9] = r.M32 * scale; c.m[10] = r.M33 * scale;
        }
        else
        {
            float cy = MathF.Cos(yaw), sy = MathF.Sin(yaw);
            c.m[0] = cy * scale; c.m[2] = -sy * scale; c.m[5] = scale * squash; c.m[8] = sy * scale; c.m[10] = cy * scale;
        }
        c.m[12] = at.X; c.m[13] = at.Y; c.m[14] = at.Z; c.m[15] = 1; c.r = c.g = c.b = c.a = 1;
        Add(m.main, c);
        if (m.team >= 0) { var (r, g, b) = team.Linear; c.r = r; c.g = g; c.b = b; Add(m.team, c); }
        return true;
    }
    void Add(int mesh, Copy c) { if (!batch.TryGetValue(mesh, out var l)) batch[mesh] = l = new(); l.Add(c); }
    public void Flush()
    {
        foreach (var (mesh, list) in batch) { Eng.Put(mesh, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(list)); list.Clear(); }
    }
}
