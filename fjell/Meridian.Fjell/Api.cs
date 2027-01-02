// The engine, as the game sees it: MerApi and MerInput from fjell/host/api.h, field for field. Change both together.
using System.Runtime.InteropServices;
using System.Text;

namespace Meridian.Fjell;

[StructLayout(LayoutKind.Sequential)]
public unsafe struct MerApi
{
    public int version;
    public delegate* unmanaged<byte*, void> log;
    public delegate* unmanaged<void*, int, uint*, int, int, int, float, float, int> addMesh;
    public delegate* unmanaged<int, void> dropMesh;
    public delegate* unmanaged<byte*, int, int, int> addPicture;
    public delegate* unmanaged<byte*, int, int, float, float, float, float, void> setVeil;
    public delegate* unmanaged<int, void*, int, void> put;
    public delegate* unmanaged<float*, void> camera;
    public delegate* unmanaged<float*, void> light;
    public delegate* unmanaged<int, float, void> quality;
    public delegate* unmanaged<byte*, float, int> face;
    public delegate* unmanaged<byte*, byte*, int, int, void> picture;
    public delegate* unmanaged<void> build;
    public delegate* unmanaged<byte*, int, float> textWidth;
    public delegate* unmanaged<int, float> lineHeight;
    public delegate* unmanaged<int, float> ascent;
    public delegate* unmanaged<float, float, byte*, int, float*, void> text;
    public delegate* unmanaged<float, float, float, float, float, float*, void> box;
    public delegate* unmanaged<float, float, float, float, float, float, float*, void> ring;
    public delegate* unmanaged<float, float, float, float, float, float*, void> glow;
    public delegate* unmanaged<float, float, float, float, float*, float*, void> blend;
    public delegate* unmanaged<float, float, float, float, float*, float*, void> fall;
    public delegate* unmanaged<float, float, float, float, float, float*, void> line;
    public delegate* unmanaged<float, float, float, float*, void> diamond;
    public delegate* unmanaged<byte*, float, float, float, float, float*, void> icon;
    public delegate* unmanaged<float, float, float, float, void> clip;
    public delegate* unmanaged<void> unclip;
    public delegate* unmanaged<byte*, int> sound;
    public delegate* unmanaged<int, float, float, int, int> play;
    public delegate* unmanaged<int, float, void> stop;
    public delegate* unmanaged<int, float, void> gain;
    public delegate* unmanaged<void> quit;
    public delegate* unmanaged<byte*, int> shot;
    public delegate* unmanaged<byte*, void> title;
    public delegate* unmanaged<int, void> fullscreen;
}

[StructLayout(LayoutKind.Sequential)]
public unsafe struct MerInput
{
    public float width, height, scale;
    public float mouseX, mouseY, wheel;
    public int buttons, pressed, released;
    public int keyCount;
    public fixed int keys[16];
    public int mods;
    public fixed byte text[64];
    public int focused;
    public int held;
    public float pinch;
    public const int LEFT = 1, RIGHT = 2, MIDDLE = 4;
    public const int KEY_LEFT = 1, KEY_RIGHT = 2, KEY_UP = 4, KEY_DOWN = 8, KEY_Q = 16, KEY_E = 32;
    public int Key(int i) => keys[i];
}

/// board::Vertex, 48 bytes.
[StructLayout(LayoutKind.Explicit, Size = 48)]
public struct Vertex
{
    [FieldOffset(0)] public float x; [FieldOffset(4)] public float y; [FieldOffset(8)] public float z;
    [FieldOffset(16)] public float nx; [FieldOffset(20)] public float ny; [FieldOffset(24)] public float nz;
    [FieldOffset(32)] public float u; [FieldOffset(36)] public float v;
    [FieldOffset(40)] public uint rgba;
    [FieldOffset(44)] public float glow;
}

/// board::Copy, 80 bytes: a place (column by column) and a tint.
[StructLayout(LayoutKind.Sequential)]
public unsafe struct Copy
{
    public fixed float m[16];
    public float r, g, b, a;
}

public enum Surface { Solid = 0, Water = 1, Unlit = 2, Cutout = 3 }

/// Friendlier calls over MerApi, for the rest of the game.
public static unsafe class Eng
{
    public static MerApi* A;
    static byte[] Z(string s) { var b = new byte[Encoding.UTF8.GetByteCount(s) + 1]; Encoding.UTF8.GetBytes(s, 0, s.Length, b, 0); return b; }
    public static void Log(string s) { fixed (byte* p = Z(s)) A->log(p); }
    public static int AddMesh(Vertex[] v, uint[] ix, int picture = -1, Surface surface = Surface.Solid, float rough = 0.8f, float metal = 0)
    { fixed (Vertex* pv = v) fixed (uint* pi = ix) return A->addMesh(pv, v.Length, pi, ix.Length, picture, (int)surface, rough, metal); }
    public static void DropMesh(int m) => A->dropMesh(m);
    public static int AddPicture(byte[] rgba, int w, int h) { fixed (byte* p = rgba) return A->addPicture(p, w, h); }
    public static void SetVeil(byte[] rg, int w, int h, float ox, float oz, float sx, float sz) { fixed (byte* p = rg) A->setVeil(p, w, h, ox, oz, sx, sz); }
    public static void Put(int mesh, Span<Copy> copies) { if (copies.Length == 0) return; fixed (Copy* p = copies) A->put(mesh, p, copies.Length); }
    public static void Camera(float ex, float ey, float ez, float ax, float ay, float az, float fov, float near, float far)
    { float* c = stackalloc float[9] { ex, ey, ez, ax, ay, az, fov, near, far }; A->camera(c); }
    public static void Light(float[] l) { fixed (float* p = l) A->light(p); }
    public static void Quality(int samples, float shadowReach) => A->quality(samples, shadowReach);
    public static int Face(string path, float points) { fixed (byte* p = Z(path)) return A->face(p, points); }
    public static void Picture(string name, byte[] rgba, int w, int h) { fixed (byte* n = Z(name)) fixed (byte* p = rgba) A->picture(n, p, w, h); }
    public static void Build() => A->build();
    public static float Width(string s, int face) { fixed (byte* p = Z(s)) return A->textWidth(p, face); }
    public static float LineHeight(int face) => A->lineHeight(face);
    public static float Ascent(int face) => A->ascent(face);
    public static void Text(float x, float y, string s, int face, Rgba c) { fixed (byte* p = Z(s)) A->text(x, y, p, face, (float*)&c); }
    public static void Box(float x, float y, float w, float h, float round, Rgba c) => A->box(x, y, w, h, round, (float*)&c);
    public static void Ring(float x, float y, float w, float h, float round, float edge, Rgba c) => A->ring(x, y, w, h, round, edge, (float*)&c);
    public static void Glow(float x, float y, float w, float h, float spread, Rgba c) => A->glow(x, y, w, h, spread, (float*)&c);
    public static void Blend(float x, float y, float w, float h, Rgba l, Rgba r) => A->blend(x, y, w, h, (float*)&l, (float*)&r);
    public static void Fall(float x, float y, float w, float h, Rgba t, Rgba b) => A->fall(x, y, w, h, (float*)&t, (float*)&b);
    public static void Line(float x0, float y0, float x1, float y1, float width, Rgba c) => A->line(x0, y0, x1, y1, width, (float*)&c);
    public static void Diamond(float x, float y, float r, Rgba c) => A->diamond(x, y, r, (float*)&c);
    public static void Icon(string name, float x, float y, float w, float h, Rgba c) { fixed (byte* p = Z(name)) A->icon(p, x, y, w, h, (float*)&c); }
    public static void Clip(float x, float y, float w, float h) => A->clip(x, y, w, h);
    public static void Unclip() => A->unclip();
    public static int Sound(string path) { fixed (byte* p = Z(path)) return A->sound(p); }
    public static int Play(int sound, float gain = 1, float pan = 0, bool loop = false) => A->play(sound, gain, pan, loop ? 1 : 0);
    public static void Stop(int voice, float fade = 0) => A->stop(voice, fade);
    public static void Gain(int voice, float g) => A->gain(voice, g);
    public static void Quit() => A->quit();
    public static bool Shot(string path) { fixed (byte* p = Z(path)) return A->shot(p) != 0; }
    public static void Title(string t) { fixed (byte* p = Z(t)) A->title(p); }
    public static void Fullscreen(bool on) { if (A->fullscreen != null) A->fullscreen(on ? 1 : 0); }
}

[StructLayout(LayoutKind.Sequential)]
public struct Rgba
{
    public float r, g, b, a;
    public Rgba(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; }
    public Rgba With(float alpha) => new(r, g, b, a * alpha);
    public static Rgba Hex(uint rgb, float a = 1) => new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, a);
}
