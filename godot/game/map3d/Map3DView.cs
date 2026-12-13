// The 3D map of a match: the same state and the same `View` as the 2D map, shown as a low-poly model world under a tilted camera.
// This file: the scene, the camera, input and picking, and the chunks of ground. Units and cities are in Actors.cs, the lit tiles
// in Highlights.cs, and what stays flat (names, bars, numbers) in Overlay.cs.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game.Map3D;

public partial class Map3DView : Control, IMapView
{
    public event Action<int, int>? TileClicked;
    public event Action<int, int>? TileQuickClicked;
    public event Action<int, int>? TileHovered;

    public View View { get; }
    public State? State { get; private set; }
    public int Player => View.player;
    public bool KeyboardEnabled { get; set; } = true;
    public bool Fast { get; set; }
    public bool Reveal { get => View.reveal; set { View.reveal = value; if (State != null) Refresh(); } }
    public Control Node => this;

    /// Screen pixels per world unit at the point looked at, at zoom 1 (a tile is 2 units wide).
    const float PX = 50;
    const float FOV = 30;
    public const double ZOOM_MAX = 3.0;
    /// Tiles per side of a chunk of ground (one mesh, rebuilt when anything on it changes).
    const int CHUNK = 8;

    Node3D world = null!, chunkRoot = null!, actorRoot = null!;
    Camera3D cam = null!;
    DirectionalLight3D sun = null!;
    Godot.Environment env = null!;
    Node2D overlay = null!;
    MapCtx? ctx;
    Chunk[] chunks = Array.Empty<Chunk>();
    int chunksW, chunksH;
    int[] sig = Array.Empty<int>();
    bool lensB, lensR;
    float worldW, worldH;

    // camera: the point looked at is View.cam (in the 2D map's pixels); the rest follows from the zoom
    float yaw, yawGoal; int yawStep;
    float pitch, dist;
    Vector3 camPos; Basis camBasis = Basis.Identity;
    Vector3 viewMin, viewMax, viewMid;
    double zoomMin = 0.3;
    bool camDirty = true;
    /// Set by tests: a fixed tilt in degrees instead of the one that follows the zoom.
    public float? PitchOverride;

    // pointer state, as in the 2D map
    readonly Dictionary<int, Vector2> touches = new();
    double moved, pinch; bool tapOk, dragging;
    int hoverX = int.MinValue, hoverY = int.MinValue;

    public int LastBuilds; public double LastBuildMs;
    /// For tests: above 0, the map's clock goes forward by this many milliseconds a frame instead of following real time
    /// (so that a move or a strike can be looked at picture by picture).
    public static double StepMs;
    static double testNow = 1000;
    public static double Clock => StepMs > 0 ? testNow : MapView.Now;

    public Map3DView() : this(null) { }
    public Map3DView(View? shared)
    {
        View = shared ?? new View();
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        FocusMode = FocusModeEnum.Click;
    }

    public override void _Ready()
    {
        world = new Node3D { Name = "World" };
        AddChild(world);
        chunkRoot = new Node3D { Name = "Ground" }; world.AddChild(chunkRoot);
        actorRoot = new Node3D { Name = "Actors" }; world.AddChild(actorRoot);
        cam = new Camera3D { Name = "Camera", Fov = FOV, Near = 1f, Far = 400f, Current = true };
        world.AddChild(cam);
        BuildEnvironment();
        BuildHighlightNodes();
        overlay = new Node2D { Name = "Labels" };
        AddChild(overlay);
        overlay.Draw += DrawOverlay;
        Resized += () => { Settle(); camDirty = true; };
    }

    void BuildEnvironment()
    {
        var horizon = new Color("#cfe0ee"); var top = new Color("#5d93cf");
        var sky = new ProceduralSkyMaterial { SkyTopColor = top, SkyHorizonColor = horizon, GroundHorizonColor = horizon, GroundBottomColor = new Color("#9db4c8"), SunAngleMax = 0, SkyCurve = 0.2f };
        env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = sky },
            AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color("#b9cdea"), AmbientLightEnergy = 0.5f,
            TonemapMode = Godot.Environment.ToneMapper.Filmic, TonemapExposure = 0.92f, TonemapWhite = 1.6f,
            FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Depth, FogLightColor = new Color("#b9cfe0"), FogDepthBegin = 32, FogDepthEnd = 160, FogDensity = 0.35f, FogSkyAffect = 0f,
            GlowEnabled = true, GlowIntensity = 0.5f, GlowBloom = 0.02f, GlowHdrThreshold = 1.0f,
            AdjustmentEnabled = true, AdjustmentSaturation = 1.0f, AdjustmentContrast = 1.05f,
        };
        world.AddChild(new WorldEnvironment { Name = "Sky", Environment = env });
        sun = new DirectionalLight3D
        {
            Name = "Sun", RotationDegrees = new Vector3(-46, -38, 0), LightColor = new Color("#fff1d6"), LightEnergy = 1.05f, ShadowEnabled = true,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal, DirectionalShadowMaxDistance = 70,
        };
        world.AddChild(sun);
        world.AddChild(new DirectionalLight3D { Name = "Fill", RotationDegrees = new Vector3(-30, 140, 0), LightColor = new Color("#a9c4ff"), LightEnergy = 0.22f, ShadowEnabled = false });
    }

    // ---------- materials ----------
    static ShaderMaterial? solidMat, dimMat, spentMat;
    const string SOLID = @"
shader_type spatial;
render_mode cull_back;
uniform vec3 tint = vec3(1.0);
uniform float grey = 0.0;
uniform float clouds = 1.0;
varying vec3 wp;
void vertex() {
    wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    // cloth and smoke: the colour's alpha between 0 and 1 says how much a corner moves in the wind
    float a = COLOR.a;
    float sw = (a > 0.02 && a < 0.98) ? (1.0 - a) : 0.0;
    if (sw > 0.0) {
        float ph = wp.x * 5.0 + wp.y * 4.0 + wp.z * 3.0;
        VERTEX.z += sin(TIME * 4.2 + ph) * 0.07 * sw;
        VERTEX.y += cos(TIME * 3.1 + ph * 0.7) * 0.03 * sw;
        VERTEX.x += sin(TIME * 2.3 + ph * 1.3) * 0.02 * sw;
    }
}
void fragment() {
    vec3 c = COLOR.rgb;
    float l = dot(c, vec3(0.3, 0.59, 0.11));
    c = mix(c, vec3(l), grey) * tint;
    float glow = step(COLOR.a, 0.02);
    // the shadows of slow clouds crossing the land
    vec2 q = wp.xz * 0.055 + vec2(TIME * 0.012, TIME * 0.007);
    float n = sin(q.x * 3.1 + sin(q.y * 2.3) * 1.6) * sin(q.y * 2.7 + sin(q.x * 1.9) * 1.4) + 0.45 * sin(q.x * 7.3 + q.y * 5.1);
    c *= 1.0 - 0.13 * clouds * smoothstep(0.25, 0.85, n);
    ALBEDO = c * (1.0 - glow);
    EMISSION = c * glow * 1.25;
    ROUGHNESS = 0.85;
    SPECULAR = 0.3;
}";
    const string WATER = @"
shader_type spatial;
render_mode cull_back, depth_draw_opaque, shadows_disabled;
varying vec3 wp;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
float wave(vec2 p, float t) {
    return sin(p.x * 1.7 + t * 0.9 + sin(p.y * 1.3 + t * 0.5) * 1.5) * sin(p.y * 2.1 - t * 0.7 + sin(p.x * 1.9 - t * 0.3) * 1.2);
}
void fragment() {
    vec3 c = COLOR.rgb; float a = COLOR.a;
    // white strips are foam and ripples: they come and go; the rest is water with slow bands of light
    float white = smoothstep(0.8, 0.95, min(c.r, min(c.g, c.b)));
    float w = wave(wp.xz, TIME);
    float w2 = wave(wp.xz * 2.3 + 7.0, TIME * 1.3);
    c = mix(c * (1.0 + 0.16 * w + 0.07 * w2) + vec3(0.03, 0.05, 0.06) * smoothstep(0.5, 1.0, w * w2 + 0.5 * w), c, white);
    float foam = 0.55 + 0.45 * sin(TIME * 1.3 + wp.x * 2.6 + wp.z * 2.1 + w * 2.0);
    a *= mix(1.0, foam, white);
    vec3 nrm = normalize(vec3(0.07 * (w - w2), 1.0, 0.07 * (w + w2)));
    NORMAL = normalize((VIEW_MATRIX * vec4(nrm, 0.0)).xyz);
    ALBEDO = c;
    ALPHA = a;
    ROUGHNESS = 0.14;
    METALLIC = 0.15;
    SPECULAR = 0.8;
}";
    static ShaderMaterial? waterShaderMat;
    public static ShaderMaterial WaterMat => waterShaderMat ??= new ShaderMaterial { Shader = new Shader { Code = WATER } };
    static ShaderMaterial Solid(Vector3 tint, float grey)
    {
        var m = new ShaderMaterial { Shader = solidShader ??= new Shader { Code = SOLID } };
        m.SetShaderParameter("tint", tint); m.SetShaderParameter("grey", grey);
        return m;
    }
    static Shader? solidShader;
    /// Everything solid on the map: vertex colours, flat shading, glow where the colour's alpha is 0.
    public static ShaderMaterial SolidMat => solidMat ??= Solid(Vector3.One, 0);
    /// The same, for things out of sight (cities under the haze).
    public static ShaderMaterial DimMat => dimMat ??= Solid(new Vector3(0.6f, 0.64f, 0.7f), 0.6f);
    /// The same, for the player's units that have nothing left to do this turn.
    public static ShaderMaterial SpentMat => spentMat ??= Solid(new Vector3(0.72f, 0.72f, 0.74f), 0.5f);

    // ---------- public API ----------

    public void SetState(State s, int player)
    {
        State = s; View.player = player;
        View.cam.zoom = Math.Min(1.1, Math.Max(0.6, Size.X / (7.5 * MapRender.TILE)));
        object? first = (object?)s.cities.FirstOrDefault((c) => c.owner == player && c.capital) ?? (object?)s.cities.FirstOrDefault((c) => c.owner == player) ?? s.units.FirstOrDefault((u) => u.owner == player);
        NewWorld();
        if (first is City fc) CenterOn(fc.x, fc.y); else if (first is Unit fu) CenterOn(fu.x, fu.y);
        Refresh();
    }
    public void Attach(State s, int player)
    {
        State = s; View.player = player;
        NewWorld();
        Settle();
        Refresh();
    }
    /// Throws away everything built for another match (or another size of map).
    void NewWorld()
    {
        var s = State!;
        worldW = s.w * 2f; worldH = s.h * Hex3.DZ;
        foreach (var c in chunks) c.Free();
        chunksW = (s.w + CHUNK - 1) / CHUNK; chunksH = (s.h + CHUNK - 1) / CHUNK;
        chunks = new Chunk[chunksW * chunksH];
        for (int cy = 0; cy < chunksH; cy++) for (int cx = 0; cx < chunksW; cx++)
            chunks[cy * chunksW + cx] = new Chunk(cx * CHUNK, cy * CHUNK, Math.Min(s.w, cx * CHUNK + CHUNK), Math.Min(s.h, cy * CHUNK + CHUNK));
        sig = new int[s.w * s.h];
        ClearActors();
        zoomMin = 0.3;
        camDirty = true;
    }
    public void Refresh()
    {
        var s = State;
        if (s == null) return;
        MapView.Recompute(s, View);
        ctx = new MapCtx(s, View);
        Signatures();
        SyncActors(true);
        hlDirty = true; overlayDirty = true;
    }
    public void Repaint()
    {
        if (State == null || ctx == null) return;
        if (View.lens.borders != lensB || View.lens.resources != lensR) Signatures();
        SyncActors(false);
        hlDirty = true; overlayDirty = true;
    }
    void Signatures()
    {
        var s = State!; var c = ctx!;
        lensB = View.lens.borders; lensR = View.lens.resources;
        for (int i = 0; i < sig.Length; i++) sig[i] = c.Signature(i);
        foreach (var ch in chunks)
        {
            var h = new HashCode();
            for (int y = ch.y0 - 1; y <= ch.y1; y++) for (int x = ch.x0 - 1; x <= ch.x1; x++) h.Add(sig[idx(s, x, y)]);
            ch.want = h.ToHashCode();
        }
        camDirty = true;
    }
    public void CenterOn(int x, int y)
    {
        var c = MapRender.tileCentre(x, y); View.cam.x = c.x; View.cam.y = c.y;
        Settle();
    }
    public void SetZoom(double zoom) { View.cam.zoom = zoom; Settle(); }
    public void AddEffect(int tile, string text, string color, double delayMs = 0) => View.effects.Add(new Effect { i = tile, text = text, color = color, t0 = Clock + delayMs });
    /// Turns the view by steps of a sixth of a circle (0 is north up).
    public void Rotate(int steps) { yawStep += steps; yawGoal = yawStep * Mathf.Pi / 3; if (Fast) yaw = yawGoal; camDirty = true; }
    public string Stats
    {
        get
        {
            long tris = 0; int built = 0, shown = 0;
            foreach (var c in chunks) { if (c.built) { built++; tris += c.tris; } shown += c.copies.Count((q) => q.root.Visible); }
            return $"3D map: {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} draw calls, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)} triangles, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalObjectsInFrame)} objects in the frame; "
                + $"{shown} chunks shown of {built} built ({chunks.Length} in all, {tris} triangles of ground built), {actors.Count} units, {cityActors.Count} cities; zoom {View.cam.zoom:F2}, camera {dist:F1} away at {Mathf.RadToDeg(pitch):F0} degrees";
        }
    }

    // ---------- camera ----------

    Vector3 Target => new Vector3((float)View.cam.x * Hex3.S, 0, (float)View.cam.y * Hex3.S);
    float TanHalf => Mathf.Tan(Mathf.DegToRad(FOV / 2));
    float Aspect => Size.Y > 0 ? Size.X / Size.Y : 16f / 9f;

    /// Where the camera stands for a zoom (the tilt eases from steep when far to lower when close).
    void Pose(double zoom, float yawNow, out Vector3 offset, out Basis basis, out float d, out float p)
    {
        float t = Mathf.Clamp((float)((zoom - 0.55) / 1.6), 0, 1); t = t * t * (3 - 2 * t);
        p = PitchOverride is float po ? Mathf.DegToRad(po) : Mathf.DegToRad(Mathf.Lerp(57, 43, t));
        d = (Math.Max(100f, Size.Y) / 2) / TanHalf / (PX * (float)zoom);
        var back = new Vector3(Mathf.Sin(yawNow) * Mathf.Cos(p), Mathf.Sin(p), Mathf.Cos(yawNow) * Mathf.Cos(p));
        offset = back * d;
        var right = new Vector3(Mathf.Cos(yawNow), 0, -Mathf.Sin(yawNow));
        var up = back.Cross(right).Normalized();
        basis = new Basis(right, up, back);
    }
    /// The size on the ground of what a camera pose shows (its corners' bounding box, about the point looked at).
    Vector2 Extent(double zoom, float yawNow)
    {
        Pose(zoom, yawNow, out var off, out var b, out _, out _);
        float th = TanHalf, a = Aspect; float minX = 1e9f, maxX = -1e9f, minZ = 1e9f, maxZ = -1e9f;
        foreach (var (sx, sy) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
        {
            var dir = b * new Vector3(sx * a * th, sy * th, -1);
            float k = dir.Y < -1e-4f ? -off.Y / dir.Y : 1e6f;
            var g = off + dir * k;
            minX = Math.Min(minX, g.X); maxX = Math.Max(maxX, g.X); minZ = Math.Min(minZ, g.Z); maxZ = Math.Max(maxZ, g.Z);
        }
        return new Vector2(maxX - minX, maxZ - minZ);
    }
    /// Keeps the zoom within its limits (never so far out that the wrapping world would show twice) and the camera inside one lap of the world.
    void Settle()
    {
        var s = State; var c = View.cam;
        if (s == null) return;
        // the furthest zoom at which the view still fits in one lap of the world
        double lo = 0.25, hi = ZOOM_MAX;
        for (int k = 0; k < 18; k++)
        {
            double mid = (lo + hi) / 2; var e = Extent(mid, yawGoal);
            if (e.X <= worldW * 0.92f && e.Y <= worldH * 0.92f) hi = mid; else lo = mid;
        }
        zoomMin = hi;
        c.zoom = Math.Min(ZOOM_MAX, Math.Max(zoomMin, c.zoom));
        double W = s.w * MapRender.TILE, H = s.h * MapRender.ROW;
        c.x = ((c.x % W) + W) % W;
        c.y = ((c.y % H) + H) % H;
        camDirty = true;
        // at once, so that whoever asks where a tile is on screen straight after moving the view is told the truth
        if (cam != null && IsInsideTree()) UpdateCamera();
    }
    /// Below this zoom the map is drawn in its far form. NoLod (for measuring) turns that off.
    public static bool NoLod; float FarZoom => NoLod ? -1 : 0.52f;
    void UpdateCamera()
    {
        Pose(View.cam.zoom, yaw, out var off, out camBasis, out dist, out pitch);
        camPos = Target + off;
        cam.Transform = new Transform3D(camBasis, camPos);
        sun.DirectionalShadowMaxDistance = Math.Max(40, dist * 2.1f);
        // shadows thin out as the camera climbs and are gone before the far models come in: nothing pops
        float sh = Mathf.Clamp(((float)View.cam.zoom - FarZoom) / 0.22f, 0, 1);
        sun.ShadowOpacity = NoLod ? 1 : sh; // (the light keeps its shadow pass: without one this renderer lights the scene differently; far things just stop casting)
        env.FogDepthBegin = dist * 1.15f; env.FogDepthEnd = dist * 4.5f;
        // the ground in view (and a margin for what stands tall or lies low)
        float minX = 1e9f, maxX = -1e9f, minZ = 1e9f, maxZ = -1e9f;
        foreach (var at in new[] { Vector2.Zero, new Vector2(Size.X, 0), Size, new Vector2(0, Size.Y) })
        {
            var g = Ground(at, 0);
            minX = Math.Min(minX, g.X); maxX = Math.Max(maxX, g.X); minZ = Math.Min(minZ, g.Z); maxZ = Math.Max(maxZ, g.Z);
        }
        viewMin = new Vector3(minX - 2.5f, 0, minZ - 2.5f); viewMax = new Vector3(maxX + 2.5f, 0, maxZ + 3.5f);
        viewMid = (viewMin + viewMax) / 2;
    }
    /// The ray through a point of the control.
    void Ray(Vector2 at, out Vector3 from, out Vector3 dir)
    {
        float th = TanHalf;
        float nx = (2 * at.X / Math.Max(1, Size.X) - 1) * Aspect * th, ny = (1 - 2 * at.Y / Math.Max(1, Size.Y)) * th;
        from = camPos; dir = (camBasis * new Vector3(nx, ny, -1)).Normalized();
    }
    /// Where the ray through a point of the control meets the level y.
    Vector3 Ground(Vector2 at, float y)
    {
        Ray(at, out var from, out var dir);
        float k = dir.Y < -1e-4f ? (y - from.Y) / dir.Y : 1e5f;
        return from + dir * k;
    }
    /// Where a point of the world is in the control.
    public Vector2 Project(Vector3 p)
    {
        var l = camBasis.Inverse() * (p - camPos);
        float z = Math.Max(0.01f, -l.Z), th = TanHalf;
        return new Vector2((l.X / z / (Aspect * th) + 1) / 2 * Size.X, (1 - l.Y / z / th) / 2 * Size.Y);
    }
    /// The copy of a point of the wrapping world that is nearest the middle of the view.
    Vector3 Near(Vector3 p)
    {
        p.X = viewMid.X + Wrap(p.X - viewMid.X, worldW); p.Z = viewMid.Z + Wrap(p.Z - viewMid.Z, worldH);
        return p;
    }
    static float Wrap(float d, float size) { d = ((d % size) + size) % size; return d > size / 2 ? d - size : d; }
    /// The middle of a tile's top, in the copy of the world the view shows.
    Vector3 TileTop(int x, int y)
    {
        var p = Near(Hex3.Centre(x, y));
        if (State != null && ctx != null) p.Y = ctx.Top(idx(State, x, y));
        return p;
    }

    public Vector2 TileToScreen(int x, int y) => Project(TileTop(x, y));
    public Vector2 TilePoint(int x, int y, int corner, double f)
    {
        var p = TileTop(x, y);
        if (corner >= 0) p += Hex3.Cnr[corner] * (float)f;
        return Project(p);
    }
    static readonly float[] LEVELS = { 1.05f, 0.62f, 0.2f, 0.14f, Hex3.CloudY, 0.04f, 0f, Hex3.WaterY };
    /// The tile under a point of the control: the first ground the ray meets, taking the steps in height (and the peaks) into account.
    public (int x, int y) TileAt(Vector2 at)
    {
        var s = State;
        (int x, int y) flat() { var g = Ground(at, 0); return MapRender.tileAtPixel(g.X / Hex3.S, g.Z / Hex3.S); }
        if (s == null || ctx == null) return flat();
        foreach (float h in LEVELS)
        {
            var g = Ground(at, h);
            var (tx, ty) = MapRender.tileAtPixel(g.X / Hex3.S, g.Z / Hex3.S);
            int i = idx(s, tx, ty);
            if (h > 0.25f)
            {
                // a peak stands in the way
                if (!ctx.Known(i) || s.tiles[i].terrain != "mountain") continue;
                var c = Hex3.Centre(tx, ty); float dx = g.X - c.X, dz = g.Z - (c.Z - 0.12f), r = h > 1 ? 0.22f : 0.4f;
                if (dx * dx + dz * dz < r * r) return (wrapX(s, tx), wrapY(s, ty));
                continue;
            }
            if (ctx.Top(i) >= h - 0.001f) return (wrapX(s, tx), wrapY(s, ty));
        }
        var f = flat();
        return (wrapX(s, f.x), wrapY(s, f.y));
    }

    void PanBy(Vector2 from, Vector2 to)
    {
        var a = Ground(from, 0); var b = Ground(to, 0);
        View.cam.x += (a.X - b.X) / Hex3.S; View.cam.y += (a.Z - b.Z) / Hex3.S;
        Settle();
    }
    /// Zooms keeping the ground under `at` where it is.
    void ZoomAt(double factor, Vector2 at)
    {
        var before = Ground(at, 0);
        View.cam.zoom *= factor;
        Settle(); UpdateCamera();
        var after = Ground(at, 0);
        View.cam.x += (before.X - after.X) / Hex3.S; View.cam.y += (before.Z - after.Z) / Hex3.S;
        Settle();
    }

    // ---------- input ----------

    public override void _GuiInput(InputEvent e)
    {
        if (State == null) return;
        switch (e)
        {
            case InputEventMouseButton mb:
                if (mb.ButtonIndex == MouseButton.Left)
                {
                    if (mb.Pressed) { dragging = true; moved = 0; tapOk = touches.Count <= 1; }
                    else
                    {
                        if (dragging && tapOk && moved <= 10 && touches.Count <= 1) { var (x, y) = TileAt(mb.Position); TileClicked?.Invoke(x, y); }
                        dragging = false;
                    }
                    AcceptEvent();
                }
                else if (mb.ButtonIndex == MouseButton.Right && mb.Pressed) { var (x, y) = TileAt(mb.Position); TileQuickClicked?.Invoke(x, y); AcceptEvent(); }
                else if (mb.Pressed && (mb.ButtonIndex == MouseButton.WheelUp || mb.ButtonIndex == MouseButton.WheelDown))
                {
                    ZoomAt(mb.ButtonIndex == MouseButton.WheelUp ? 1.1 : 0.9, mb.Position);
                    AcceptEvent();
                }
                break;
            case InputEventMouseMotion mm:
                if ((mm.ButtonMask & MouseButtonMask.Middle) != 0)
                {
                    // dragging with the middle button turns the view, a step at a time
                    turnDrag += mm.Relative.X;
                    if (Math.Abs(turnDrag) > 90) { Rotate(turnDrag > 0 ? -1 : 1); turnDrag = 0; }
                }
                else if (dragging && (mm.ButtonMask & MouseButtonMask.Left) != 0)
                {
                    if (touches.Count < 2)
                    {
                        moved += Math.Abs(mm.Relative.X) + Math.Abs(mm.Relative.Y);
                        if (moved > 10) PanBy(mm.Position - mm.Relative, mm.Position);
                    }
                }
                else
                {
                    dragging = false;
                    Hover(mm.Position);
                }
                break;
            case InputEventScreenTouch st:
                if (st.Pressed)
                {
                    touches[st.Index] = st.Position;
                    if (touches.Count >= 2) { tapOk = false; pinch = Spread(); }
                }
                else
                {
                    touches.Remove(st.Index);
                    if (touches.Count < 2) pinch = 0;
                }
                break;
            case InputEventScreenDrag sd:
                if (!touches.ContainsKey(sd.Index)) break;
                if (touches.Count == 2)
                {
                    var was = Middle();
                    touches[sd.Index] = sd.Position;
                    double d = Spread(); var mid = Middle();
                    if (pinch > 0 && d > 0) ZoomAt(d / pinch, mid);
                    PanBy(was, mid);
                    pinch = d;
                }
                else touches[sd.Index] = sd.Position;
                break;
            case InputEventMagnifyGesture mg:
                ZoomAt(mg.Factor, mg.Position); AcceptEvent();
                break;
            case InputEventPanGesture pg:
                PanBy(Size / 2, Size / 2 - pg.Delta * 12); AcceptEvent();
                break;
        }
    }
    double turnDrag;
    double Spread() { var p = touches.Values.Take(2).ToArray(); return p.Length < 2 ? 0 : p[0].DistanceTo(p[1]); }
    Vector2 Middle() { var p = touches.Values.Take(2).ToArray(); return p.Length < 2 ? (p.Length == 1 ? p[0] : Size / 2) : (p[0] + p[1]) / 2; }
    void Hover(Vector2 at)
    {
        var (x, y) = TileAt(at);
        if (x == hoverX && y == hoverY) return;
        hoverX = x; hoverY = y;
        TileHovered?.Invoke(x, y);
    }
    bool KeysFree()
    {
        if (!KeyboardEnabled || State == null || !IsVisibleInTree()) return false;
        var focus = GetViewport()?.GuiGetFocusOwner();
        return focus is not (LineEdit or TextEdit);
    }
    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is not InputEventKey k || !k.Pressed || !KeysFree() || k.CtrlPressed || k.MetaPressed || k.AltPressed) return;
        if (!k.Echo && (k.Keycode == Key.Q || k.Keycode == Key.E)) { Rotate(k.Keycode == Key.Q ? 1 : -1); GetViewport().SetInputAsHandled(); return; }
        bool plus = k.Keycode == Key.Plus || k.Keycode == Key.Equal || k.Keycode == Key.KpAdd || k.Unicode == '+' || k.Unicode == '=';
        bool minus = k.Keycode == Key.Minus || k.Keycode == Key.KpSubtract || k.Unicode == '-' || k.Unicode == '_';
        if (!plus && !minus) return;
        var at = GetLocalMousePosition();
        if (!new Rect2(Vector2.Zero, Size).HasPoint(at)) at = Size / 2;
        ZoomAt(plus ? 1.1 : 0.9, at);
        GetViewport().SetInputAsHandled();
    }
    static bool Held(Key a, Key b) => Input.IsPhysicalKeyPressed(a) || Input.IsPhysicalKeyPressed(b);

    // ---------- every frame ----------

    public override void _Process(double delta)
    {
        var s = State;
        if (s == null || ctx == null || !IsVisibleInTree() || Size.Y < 2) return;
        if (StepMs > 0) testNow += StepMs;
        if (KeysFree())
        {
            float kx = (Held(Key.Right, Key.D) ? 1 : 0) - (Held(Key.Left, Key.A) ? 1 : 0), ky = (Held(Key.Down, Key.S) ? 1 : 0) - (Held(Key.Up, Key.W) ? 1 : 0);
            if (kx != 0 || ky != 0)
            {
                // along the screen's own directions, at a speed that suits the zoom
                float step = (float)(900 * delta) / (PX * (float)View.cam.zoom);
                var right = new Vector3(Mathf.Cos(yaw), 0, -Mathf.Sin(yaw)); var down = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw));
                var d = (right * kx + down * ky) * step;
                View.cam.x += d.X / Hex3.S; View.cam.y += d.Z / Hex3.S;
                Settle();
            }
        }
        if (yaw != yawGoal)
        {
            yaw = Mathf.MoveToward(yaw, yawGoal, (float)delta * 5f);
            camDirty = true;
        }
        double now = Clock;
        var fx = View.effects;
        for (int i = fx.Count - 1; i >= 0; i--) if (now - fx[i].t0 > 900) { fx.RemoveAt(i); overlayDirty = true; }

        bool camMoved = camDirty;
        if (camDirty) { camDirty = false; UpdateCamera(); overlayDirty = true; }
        bool building = PlaceChunks(camMoved);
        if (building) camDirty = true;
        bool moving = Animate(now, camMoved);
        if (camMoved || hlDirty) { if (hlDirty || viewMid.DistanceTo(hlBuiltAt) > 3) RebuildHighlights(); }
        PulseHighlights(now);
        if (overlayDirty || moving || fx.Count > 0) { overlayDirty = false; overlay.QueueRedraw(); }
    }

    // ---------- the ground, in chunks ----------

    sealed class Copy
    {
        public Node3D root = null!; public MeshInstance3D solid = null!, water = null!;
        public MultiMeshInstance3D?[] props = new MultiMeshInstance3D?[(int)Prop.Count]; public MeshInstance3D? farProps;
    }
    sealed class Chunk
    {
        public readonly int x0, y0, x1, y1;
        public readonly float minX, maxX, minZ, maxZ;
        public int want, have; public bool built; public int tris;
        public ArrayMesh? solid, water; public readonly MultiMesh?[] props = new MultiMesh?[(int)Prop.Count]; public List<(Transform3D at, Color tint)>[]? lists; public ArrayMesh? farMesh;
        public readonly List<Copy> copies = new();
        public Chunk(int x0, int y0, int x1, int y1)
        {
            this.x0 = x0; this.y0 = y0; this.x1 = x1; this.y1 = y1;
            minX = x0 * 2f - 0.3f; maxX = x1 * 2f + 1.3f; minZ = y0 * Hex3.DZ - 0.3f; maxZ = (y1 - 1) * Hex3.DZ + 2 * Hex3.R + 0.3f;
        }
        public void Free() { foreach (var c in copies) c.root.QueueFree(); copies.Clear(); }
    }

    readonly List<(float d, Chunk c)> todo = new();
    /// Shows each chunk wherever the wrapping world puts it in view, and builds (a few per frame, nearest first) the ones that are new or changed.
    bool PlaceChunks(bool camMoved)
    {
        todo.Clear();
        bool detail = View.cam.zoom >= 0.8;
        // from high up: trees as a few triangles each, and no shadows (they have faded out by then; see UpdateCamera)
        bool far = View.cam.zoom < FarZoom;
        foreach (var c in chunks)
        {
            int n = 0;
            int kx0 = Mathf.CeilToInt((viewMin.X - c.maxX) / worldW), kx1 = Mathf.FloorToInt((viewMax.X - c.minX) / worldW);
            int kz0 = Mathf.CeilToInt((viewMin.Z - c.maxZ) / worldH), kz1 = Mathf.FloorToInt((viewMax.Z - c.minZ) / worldH);
            for (int kz = kz0; kz <= kz1; kz++) for (int kx = kx0; kx <= kx1; kx++)
            {
                if (n >= c.copies.Count) c.copies.Add(NewCopy(c));
                var cp = c.copies[n++];
                cp.root.Position = new Vector3(kx * worldW, 0, kz * worldH);
                cp.root.Visible = c.built;
                for (int p = 0; p < cp.props.Length; p++) if (cp.props[p] != null) cp.props[p]!.Visible = !far && (detail || !PropMeshes.Small((Prop)p));
                if (far && c.built)
                {
                    c.farMesh ??= BakeFar(c);
                    if (cp.farProps == null) { cp.farProps = new MeshInstance3D { MaterialOverride = SolidMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; cp.root.AddChild(cp.farProps); }
                    if (cp.farProps.Mesh != c.farMesh) cp.farProps.Mesh = c.farMesh;
                }
                if (cp.farProps != null) cp.farProps.Visible = far;
                cp.solid.CastShadow = far ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On;
            }
            for (int q = n; q < c.copies.Count; q++) c.copies[q].root.Visible = false;
            if (n > 0 && (!c.built || c.have != c.want))
            {
                float dx = Wrap((c.minX + c.maxX) / 2 - viewMid.X, worldW), dz = Wrap((c.minZ + c.maxZ) / 2 - viewMid.Z, worldH);
                todo.Add((dx * dx + dz * dz, c));
            }
        }
        if (todo.Count == 0) return false;
        todo.Sort((a, b) => a.d.CompareTo(b.d));
        ulong t0 = Time.GetTicksUsec(); int done = 0;
        foreach (var (_, c) in todo)
        {
            Build(c); done++;
            if ((Time.GetTicksUsec() - t0) / 1000.0 > (Fast ? 40 : 14)) break;
        }
        LastBuilds = done; LastBuildMs = (Time.GetTicksUsec() - t0) / 1000.0;
        return true; // placed again at the next frame: what was built now is shown then
    }
    Copy NewCopy(Chunk c)
    {
        var cp = new Copy { root = new Node3D() };
        cp.solid = new MeshInstance3D { Mesh = c.solid, MaterialOverride = SolidMat };
        cp.water = new MeshInstance3D { Mesh = c.water, MaterialOverride = WaterMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        cp.root.AddChild(cp.solid); cp.root.AddChild(cp.water);
        for (int p = 0; p < c.props.Length; p++) if (c.props[p] != null) AddProps(cp, c, p);
        chunkRoot.AddChild(cp.root);
        return cp;
    }
    void AddProps(Copy cp, Chunk c, int p)
    {
        var mi = new MultiMeshInstance3D { Multimesh = c.props[p], MaterialOverride = SolidMat };
        if (PropMeshes.Small((Prop)p)) mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        cp.props[p] = mi; cp.root.AddChild(mi);
    }
    void Build(Chunk c)
    {
        var kit = new Kit(); var props = new PropList();
        var tb = new TileBuilder(ctx!, kit, props);
        for (int y = c.y0; y < c.y1; y++) for (int x = c.x0; x < c.x1; x++) tb.Tile(x, y);
        c.solid = kit.S.Build(); c.water = kit.W.Build();
        c.tris = kit.S.Triangles + kit.W.Triangles;
        for (int p = 0; p < c.props.Length; p++)
        {
            var list = props.items[p];
            if (list.Count == 0) { c.props[p] = null; continue; }
            var mesh = PropMeshes.Get((Prop)p);
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = mesh, InstanceCount = list.Count };
            for (int q = 0; q < list.Count; q++) { mm.SetInstanceTransform(q, list[q].at); mm.SetInstanceColor(q, list[q].tint); }
            c.props[p] = mm;
            c.tris += list.Count * (mesh.GetFaces().Length / 3);
        }
        foreach (var cp in c.copies)
        {
            cp.solid.Mesh = c.solid; cp.water.Mesh = c.water;
            for (int p = 0; p < c.props.Length; p++)
            {
                if (c.props[p] == null) { if (cp.props[p] != null) { cp.props[p]!.QueueFree(); cp.props[p] = null; } }
                else if (cp.props[p] == null) AddProps(cp, c, p);
                else cp.props[p]!.Multimesh = c.props[p];
            }
        }
        c.lists = props.items; c.farMesh = null;
        c.have = c.want; c.built = true;
    }
    /// All of a chunk's trees as one mesh of far models: one thing to draw where there were several.
    static ArrayMesh BakeFar(Chunk c)
    {
        var vs = new List<Vector3>(); var ns = new List<Vector3>(); var cs = new List<Color>();
        for (int p = 0; p < (int)Prop.Count; p++)
        {
            var list = c.lists![p];
            if (list.Count == 0 || PropMeshes.Small((Prop)p)) continue;
            var arr = PropMeshes.GetFar((Prop)p).SurfaceGetArrays(0);
            var v = arr[(int)Mesh.ArrayType.Vertex].AsVector3Array(); var n = arr[(int)Mesh.ArrayType.Normal].AsVector3Array(); var col = arr[(int)Mesh.ArrayType.Color].AsColorArray();
            foreach (var (at, tint) in list)
            {
                var nb = at.Basis.Inverse().Transposed();
                for (int q = 0; q < v.Length; q++) { vs.Add(at * v[q]); ns.Add((nb * n[q]).Normalized()); var k = col[q]; cs.Add(new Color(k.R * tint.R, k.G * tint.G, k.B * tint.B, k.A)); }
            }
        }
        var m = new ArrayMesh();
        if (vs.Count == 0) return m;
        var o = new Godot.Collections.Array(); o.Resize((int)Mesh.ArrayType.Max);
        o[(int)Mesh.ArrayType.Vertex] = vs.ToArray(); o[(int)Mesh.ArrayType.Normal] = ns.ToArray(); o[(int)Mesh.ArrayType.Color] = cs.ToArray();
        m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, o);
        return m;
    }
}
