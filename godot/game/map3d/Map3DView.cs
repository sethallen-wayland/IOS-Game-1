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
    /// For tests: how close the view may come (pictures of single figures are taken closer than a player can go).
    public static double ZoomLimit = ZOOM_MAX;
    /// Tiles per side of a chunk of ground (one mesh, rebuilt when anything on it changes).
    const int CHUNK = 8;

    Node3D world = null!, chunkRoot = null!, actorRoot = null!;
    Camera3D cam = null!;
    DirectionalLight3D sun = null!;
    DirectionalLight3D fill = null!;
    Godot.Environment env = null!; ProceduralSkyMaterial sky = null!;
    ColorRect vignette = null!; ShaderMaterial vignetteMat = null!;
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
    public float? PitchOverride { get => pitchOverride; set { pitchOverride = value; camDirty = true; camFresh = false; } }
    float? pitchOverride;

    // pointer state, as in the 2D map
    readonly Dictionary<int, Vector2> touches = new();
    double moved, pinch; bool tapOk, dragging;
    int hoverX = int.MinValue, hoverY = int.MinValue;

    public int LastBuilds; public double LastBuildMs;
    /// For measuring: how often the flat labels were drawn and the chunks placed, and how long the last drawing of the labels took.
    public int OverlayDraws, Placements; public double LastOverlayMs;
    /// For tests: above 0, the map's clock goes forward by this many milliseconds a frame instead of following real time
    /// (so that a move or a strike can be looked at picture by picture).
    public static double StepMs;
    static double testNow = 1000;
    /// For tests: holds the map's clock at this many milliseconds (pictures of one moment of a move can be taken again and again).
    public static void HoldClock(double ms) { testNow = ms; StepMs = 1e-9; }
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
        BuildMist();
        BuildHighlightNodes();
        // the mood's darkened corners: over the 3D picture, under the labels
        vignetteMat = new ShaderMaterial { Shader = new Shader { Code = VIGNETTE } };
        vignette = new ColorRect { Name = "Vignette", Material = vignetteMat, MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        vignette.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(vignette);
        ApplyMood();
        overlay = new Node2D { Name = "Labels" };
        AddChild(overlay);
        overlay.Draw += DrawOverlay;
        Resized += () => { Settle(); camDirty = true; };
        ApplyGfx();
        Gfx.Changed += OnGfx;
        Mood.Changed += OnMood;
    }
    public override void _ExitTree() { Gfx.Changed -= OnGfx; Mood.Changed -= OnMood; }

    /// What the level of graphics quality decides in the scene itself (the window's share is set in Gfx.cs).
    void ApplyGfx()
    {
        var L = Gfx.L; var md = Mood.Cur;
        // without shadows this renderer lights the scene in one pass where it otherwise takes two, and the picture comes out
        // darker and flatter: the sun, the exposure and the contrast are set to bring it back to the same look (fitted by eye and by numbers)
        bool sh = L.Shadows > 0;
        sun.ShadowEnabled = sh;
        // (the desktop renderers light the scene the same with or without shadows: nothing to make up for)
        if (Fwd) sh = true;
        sun.LightEnergy = sh ? md.SunEnergy : md.SunEnergyFlat ?? md.SunEnergy * (1.7f / 1.05f); env.TonemapExposure = sh ? md.Exposure : md.ExposureFlat ?? md.Exposure * (1.1f / 0.92f);
        env.AdjustmentBrightness = sh ? md.Brightness : md.BrightnessFlat ?? md.Brightness * 1.05f; env.AdjustmentContrast = sh ? md.Contrast : md.ContrastFlat ?? md.Contrast * (1.125f / 1.05f);
        env.GlowEnabled = L.Glow;
        // the sky is only ever seen through the hair-wide gaps between tiles (the camera always looks down): pale, they are the fine
        // lines round every tile. Without anti-aliasing those lines break into bright dashes on dark ground, so there the sky below is a mid grey
        bool aa = L.Msaa != Viewport.Msaa.Disabled;
        sky.GroundHorizonColor = aa ? md.Gap : md.GapFlat; sky.GroundBottomColor = aa ? md.GapBelow : md.GapFlat;
        ApplyLook(L, md);
        SetShaders(L);
    }
    /// What the mood decides in the scene itself: sky, sun and second light, haze, glow, the finished picture's curves, the darkened corners.
    /// (What it decides in the models is read while they are built.)
    void ApplyMood()
    {
        var md = Mood.Cur;
        sky.SkyTopColor = md.SkyTop; sky.SkyHorizonColor = md.SkyHorizon;
        env.AmbientLightColor = md.Ambient; env.AmbientLightEnergy = md.AmbientEnergy;
        env.TonemapWhite = md.White;
        env.FogLightColor = md.Haze; env.FogDensity = md.HazeDensity;
        env.GlowIntensity = md.GlowIntensity; env.GlowBloom = md.GlowBloom; env.GlowHdrThreshold = md.GlowThreshold;
        env.AdjustmentSaturation = md.PictureSaturation;
        env.AdjustmentColorCorrection = md.GradeAmount > 0 || Fwd ? GradeCurves(md) : null;
        sun.RotationDegrees = new Vector3(md.SunPitch, md.SunYaw, 0); sun.LightColor = md.Sun;
        fill.RotationDegrees = new Vector3(md.FillPitch, md.FillYaw, 0); fill.LightColor = md.Fill; fill.LightEnergy = md.FillEnergy;
        vignette.Visible = md.Vignette > 0;
        vignetteMat.SetShaderParameter("tint", md.VignetteColor); vignetteMat.SetShaderParameter("strength", md.Vignette); vignetteMat.SetShaderParameter("reach", md.VignetteReach);
        MoodParams();
    }
    const string VIGNETTE = @"
shader_type canvas_item;
uniform vec4 tint : source_color = vec4(0.0, 0.0, 0.0, 1.0);
uniform float strength = 0.0;
uniform float reach = 0.55;
void fragment() {
    vec2 d = (UV - 0.5) * vec2(1.0, 0.9);
    float r = length(d) / 0.672;
    COLOR = vec4(tint.rgb, strength * smoothstep(1.0 - reach, 1.08, r));
}";
    /// The curves of a mood that tones its shadows and its highlights: one curve per colour channel, as a strip of texture.
    static Texture GradeCurves(Mood md)
    {
        var g = new Gradient(); int n = 33;
        var offsets = new float[n]; var colors = new Color[n];
        float ls = md.GradeShadows.R * 0.3f + md.GradeShadows.G * 0.59f + md.GradeShadows.B * 0.11f, ll = md.GradeLights.R * 0.3f + md.GradeLights.G * 0.59f + md.GradeLights.B * 0.11f;
        for (int q = 0; q < n; q++)
        {
            float t0 = q / (float)(n - 1), t = Fwd ? FwdTone(t0) : t0, ws = (1 - t) * (1 - t) * 4 * t, wl = t * t * 4 * (1 - t), a = md.GradeAmount;
            offsets[q] = t0;
            colors[q] = new Color(Mathf.Clamp(t + a * (ws * (md.GradeShadows.R - ls) + wl * (md.GradeLights.R - ll)), 0, 1), Mathf.Clamp(t + a * (ws * (md.GradeShadows.G - ls) + wl * (md.GradeLights.G - ll)), 0, 1), Mathf.Clamp(t + a * (ws * (md.GradeShadows.B - ls) + wl * (md.GradeLights.B - ll)), 0, 1));
        }
        g.Offsets = offsets; g.Colors = colors;
        return new GradientTexture1D { Gradient = g, Width = 256 };
    }
    /// The mood changed (Mood.Use has already thrown the shared meshes and materials away): the scene takes the new light, and the
    /// ground, the cities and the units are built again in the new colours and shapes, the ground a few chunks a frame, in place.
    void OnMood()
    {
        ApplyMood(); ApplyGfx();
        if (farUnits != null) { farUnits.QueueFree(); farUnits = null; farOn = false; }
        ClearActors();
        foreach (var c in chunks)
        {
            if (c.built) c.have = c.want ^ 0x5bd1e995;
            foreach (var cp in c.copies) { cp.solid.MaterialOverride = SolidMat; cp.water.MaterialOverride = WaterMat; }
        }
        placeDirty = true; camDirty = true; camFresh = false; hlDirty = true;
        if (State != null) Refresh();
    }
    /// Everything built once and shared between maps that depends on the mood: thrown away, to be built again when next asked for.
    public static void ForgetBuilt()
    {
        PropMeshes.Forget(); Cities.Forget(); Figures.Forget();
        puffMesh = null; fortMesh = null;
        if (dimMat != null) { dimMat.SetShaderParameter("tint", V3(Mood.Cur.DimTint)); dimMat.SetShaderParameter("grey", Mood.Cur.DimGrey); }
        if (spentMat != null) { spentMat.SetShaderParameter("tint", V3(Mood.Cur.SpentTint)); spentMat.SetShaderParameter("grey", Mood.Cur.SpentGrey); }
        if (figSpentMat != null) { figSpentMat.SetShaderParameter("tint", V3(Mood.Cur.SpentTint)); figSpentMat.SetShaderParameter("grey", Mood.Cur.SpentGrey); }
        shotMeshes.Clear();
        shaderKind = -1;
        if (solidShader != null) SetShaders(Gfx.L);
        foreach (var m in new[] { solidMat, dimMat, spentMat, figMat, figSpentMat }) if (m != null) GrimTex.Bind(m);
        MoodParams();
    }
    static Vector3 V3(Color c) => new Vector3(c.R, c.G, c.B);
    /// For tests: one part of the picture on or off, whatever the level says ("glow", "shadows"), or the sun's strength.
    public void Try(string what, float v) { if (what == "glow") env.GlowEnabled = v > 0; else if (what == "shadows") sun.ShadowEnabled = v > 0; else if (what == "sun") sun.LightEnergy = v; else if (what == "exposure") env.TonemapExposure = v; else if (what == "tonemap") env.TonemapMode = (Godot.Environment.ToneMapper)(int)v; else if (what == "white") env.TonemapWhite = v; else if (what == "ambient") env.AmbientLightEnergy = v; else if (what == "fog") env.FogEnabled = v > 0; else if (what == "ssao") env.SsaoEnabled = v > 0; else if (what == "mist") { mistOff = v <= 0; PlaceMist(); } else if (what == "tonematch") { ToneMatch = v; ApplyMood(); } else if (what == "blend") { Mood.Cur.Blend = v; MoodParams(); } }
    void OnGfx()
    {
        ApplyGfx();
        // the ground is built again with the level's share of small props, a few chunks a frame, in place
        if (Gfx.L.SmallProps != builtProps) foreach (var c in chunks) if (c.built) c.have = c.want ^ 0x5bd1e995;
        foreach (var c in chunks) foreach (var cp in c.copies) for (int p = 0; p < cp.props.Length; p++) if (cp.props[p] != null) cp.props[p]!.CastShadow = Casts((Prop)p);
        placeDirty = true; camDirty = true; camFresh = false; hlDirty = true; actorsMoved = true;
        Rematerial();
    }
    /// The units take the material their level of quality asks for (figures that move part by part, or the plain one).
    public void Rematerial()
    {
        foreach (var a in actors.Values) { a.body.ExtraCullMargin = CULL; if (a.floaty != null) a.floaty.ExtraCullMargin = CULL; a.body.MaterialOverride = null; a.am = new Vector4(-1, 0, 0, 0); a.st = new Vector4(-1, 0, 0, 0); }
        if (State != null && ctx != null) SyncActors(false);
    }
    float builtProps = -1;
    static GeometryInstance3D.ShadowCastingSetting Casts(Prop p) => PropMeshes.Small(p) || (p == Prop.Cloud && !Gfx.L.CloudShadows) ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On;

    void BuildEnvironment()
    {
        var md = Mood.Cur;
        sky = new ProceduralSkyMaterial { SkyTopColor = md.SkyTop, SkyHorizonColor = md.SkyHorizon, GroundHorizonColor = md.Gap, GroundBottomColor = md.GapBelow, SunAngleMax = 0, SkyCurve = 0.2f };
        env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = sky },
            AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = md.Ambient, AmbientLightEnergy = md.AmbientEnergy,
            TonemapMode = Godot.Environment.ToneMapper.Filmic, TonemapExposure = md.Exposure, TonemapWhite = md.White,
            FogEnabled = true, FogMode = Godot.Environment.FogModeEnum.Depth, FogLightColor = md.Haze, FogDepthBegin = 32, FogDepthEnd = 160, FogDensity = md.HazeDensity, FogSkyAffect = 0f,
            GlowEnabled = true, GlowIntensity = md.GlowIntensity, GlowBloom = md.GlowBloom, GlowHdrThreshold = md.GlowThreshold,
            AdjustmentEnabled = true, AdjustmentSaturation = md.PictureSaturation, AdjustmentContrast = md.Contrast,
        };
        world.AddChild(new WorldEnvironment { Name = "Sky", Environment = env });
        sun = new DirectionalLight3D
        {
            Name = "Sun", RotationDegrees = new Vector3(md.SunPitch, md.SunYaw, 0), LightColor = md.Sun, LightEnergy = md.SunEnergy, ShadowEnabled = true,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Orthogonal, DirectionalShadowMaxDistance = 70,
        };
        world.AddChild(sun);
        fill = new DirectionalLight3D { Name = "Fill", RotationDegrees = new Vector3(md.FillPitch, md.FillYaw, 0), LightColor = md.Fill, LightEnergy = md.FillEnergy, ShadowEnabled = false };
        world.AddChild(fill);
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
    // What the figures' shader adds to the solid one: every corner of a figure says which part of the body it is and where that
    // part turns (UV: the pivot's x and y; UV2: its z, and the part + 32 x the group; CUSTOM0: the group's pivot and the figure's
    // leg length). Parts turn first, then the group they belong to leans, bobs and crouches. `am`: the walk's phase and strength,
    // the action (1 strike, 2 loose a bow, 3 throw, 4 flinch, 5 cast, 6 settle after a walk, 7 fire a machine) and how far through
    // it is. `st`: the unit's own number (so that no two stand alike), how dug in, how asleep, the gesture of being picked.
    const string FIGURE_HEAD = @"
uniform float clock = 0.0;
instance uniform vec4 am = vec4(0.0);
instance uniform vec4 st = vec4(0.0);
mat3 rx(float a) { float c = cos(a), s = sin(a); return mat3(vec3(1.0, 0.0, 0.0), vec3(0.0, c, s), vec3(0.0, -s, c)); }
mat3 ry(float a) { float c = cos(a), s = sin(a); return mat3(vec3(c, 0.0, -s), vec3(0.0, 1.0, 0.0), vec3(s, 0.0, c)); }
mat3 rz(float a) { float c = cos(a), s = sin(a); return mat3(vec3(c, s, 0.0), vec3(-s, c, 0.0), vec3(0.0, 0.0, 1.0)); }
";
    const string FIGURE_BODY = @"
    float code = UV2.y;
    if (code > 0.5) {
        float gf = floor((code + 0.5) / 32.0);
        int grp = int(gf); int part = int(code - gf * 32.0 + 0.5);
        vec3 pv = vec3(UV.x, UV.y, UV2.x); vec3 gp = CUSTOM0.xyz; float sz = CUSTOM0.w;
        vec3 v = VERTEX; vec3 n = NORMAL;
        float ph = am.x, amt = am.y, k = am.w; int act = int(am.z + 0.5);
        float sd = st.x * 6.2832, fort = st.y, slp = st.z, rdy = st.w, awake = 1.0 - slp;
        float t = clock, still = 1.0 - amt;
        // standing: breath, a shift of weight, now and then a look about or a hitch of the weapon (each unit in its own time)
        float breath = sin(t * (1.9 - 0.9 * slp) + sd * 3.0);
        float shift = sin(t * 0.55 + sd * 5.0) * still;
        float lk = sin(t * 0.31 + sd * 11.0);
        float look = sign(lk) * smoothstep(0.55, 0.9, abs(lk)) * awake * still;
        float fidget = smoothstep(0.75, 1.0, sin(t * 0.23 + sd * 17.0)) * awake * still;
        // an action: the wind-up, the blow (or the shot's kick), what is drawn back, what has left the hand
        float wind = 0.0, hit = 0.0, pull = 0.0, gone = 0.0, flinch = 0.0, fire = 0.0, settle = 0.0;
        // (8: a strike with a spear or pike, levelled and driven straight at the foe rather than brought down on it)
        float thrust = act == 8 ? smoothstep(0.0, 0.22, k) * (1.0 - smoothstep(0.72, 1.0, k)) : 0.0;
        if (act == 1 || act == 8) { wind = smoothstep(0.0, 0.3, k) * (1.0 - smoothstep(0.32, 0.5, k)); hit = smoothstep(0.32, 0.5, k) * (1.0 - smoothstep(0.6, 1.0, k)); }
        else if (act == 2) { pull = smoothstep(0.05, 0.5, k) * step(k, 0.55); gone = step(0.55, k) * step(k, 0.9); hit = 0.2 * smoothstep(0.55, 0.6, k) * (1.0 - smoothstep(0.6, 0.9, k)); }
        else if (act == 3) { wind = smoothstep(0.0, 0.4, k) * (1.0 - smoothstep(0.42, 0.56, k)); hit = smoothstep(0.42, 0.56, k) * (1.0 - smoothstep(0.65, 1.0, k)); gone = step(0.52, k) * step(k, 0.93); }
        else if (act == 4) flinch = sin(min(k * 5.0, 1.0) * 1.5708) * (1.0 - k);
        else if (act == 5) { wind = smoothstep(0.0, 0.45, k) * (1.0 - smoothstep(0.5, 0.62, k)); hit = smoothstep(0.5, 0.62, k) * (1.0 - smoothstep(0.7, 1.0, k)); }
        else if (act == 6) settle = sin(k * 3.1416) * (1.0 - k);
        else if (act == 7) { wind = smoothstep(0.0, 0.28, k) * step(k, 0.3); fire = smoothstep(0.3, 0.42, k) * (1.0 - smoothstep(0.7, 1.0, k)); pull = fire; gone = step(0.36, k) * step(k, 0.95); }
        bool ammo = part == 20 || part == 21;
        if (part == 20) part = 3; else if (part == 21) part = 15;
        float ax = 0.0, ay = 0.0, az = 0.0;
        float sw = sin(ph) * amt;
        if (part == 1) ax = -0.55 * sw;
        else if (part == 2) ax = 0.55 * sw;
        else if (part == 3 && act == 8) ax = 1.4 * thrust - 0.34 * hit + 0.1 * wind - 0.16 * sw * (1.0 - thrust);
        else if (part == 3) ax = -0.16 * sw - 0.12 * fidget - 0.5 * rdy - 0.95 * wind + 1.15 * hit + 0.22 * fort + 0.15 * slp;
        else if (part == 4) ax = 0.3 * sw - 0.75 * fort - 0.45 * flinch + 0.15 * hit + 0.1 * slp - (act == 5 ? 0.8 * wind + 0.5 * hit : 0.0);
        else if (part == 5) { ay = 0.6 * look; ax = 0.45 * slp + 0.12 * fort - 0.25 * flinch + 0.12 * hit - 0.1 * rdy; }
        else if (part == 6) ax = 0.04 + 0.035 * sin(t * 2.3 + sd) + amt * (0.38 + 0.1 * sin(ph * 2.0)) + 0.4 * hit + 0.3 * flinch;
        else if (part >= 7 && part <= 10) {
            float o = part == 7 ? 0.0 : part == 8 ? 0.7 : part == 9 ? 3.1416 : 3.84;
            ax = -0.6 * amt * sin(ph + o);
            if (part <= 8) ax += -0.55 * wind - 0.3 * rdy;
            if (part == 7) ax -= 0.32 * smoothstep(0.9, 1.0, sin(t * 0.37 + sd * 7.0)) * abs(sin(t * 4.0)) * awake * still;
        }
        else if (part == 11) {
            ax = 0.1 * amt * sin(ph + 1.0) + 0.5 * slp - 0.3 * rdy - 0.25 * wind + 0.35 * hit - 0.3 * flinch + 0.2 * fort;
            if (grp == 6) ay = 0.3 * look; else ax += 0.5 * smoothstep(0.7, 0.95, sin(t * 0.19 + sd * 23.0)) * awake * still;
        }
        else if (part == 12) ay = 0.35 * sin(t * 1.7 + sd * 9.0) * (0.25 + 0.75 * smoothstep(0.2, 0.9, sin(t * 0.27 + sd * 31.0))) + 0.25 * sw;
        else if (part == 13 || part == 14) {
            float f = grp == 6 ? 0.1 + 0.36 * sin(t * (5.0 - 2.0 * slp) + ph + sd) * (1.0 - 0.6 * slp) + 0.5 * wind - 0.5 * hit
                : 0.07 * sin(t * 1.3 + sd) + 0.35 * amt * sin(ph) + 0.4 * wind + 0.3 * rdy;
            az = part == 14 ? f : -f;
        }
        else if (part == 15) ax = -0.2 * wind + 1.2 * fire;
        else if (part == 16) ax = ph;
        else if (part == 22 || part == 23) { float sg = part == 22 ? -1.0 : 1.0; ay = sg * 0.4 * amt * sin(ph); az = sg * 0.14 * amt * cos(ph); }
        if (part == 17 || part == 18) v += pv * pull;
        else if (part != 0) { mat3 m = ry(ay) * rx(ax) * rz(az); v = pv + m * (v - pv); n = m * n; }
        // the levelled spear is drawn back, then driven forward its own length
        if (part == 3 && act == 8) { v.z += 0.28 * thrust - 0.2 * wind + 0.42 * hit; v.y -= 0.05 * thrust; }
        if ((part == 18 || ammo) && gone > 0.5) v = gp;
        float lean = 0.0, roll = 0.0, twist = 0.0; vec3 mv = vec3(0.0);
        if (grp == 1 || grp == 2) {
            // on two legs: the legs shorten to crouch, the rest comes down with them and leans about the hip
            float c = min(0.42, 0.3 * fort + 0.12 * slp + 0.08 * wind + 0.1 * settle);
            if (grp == 2) { float ground = gp.y - sz; v.y = ground + (v.y - ground) * (1.0 - c); }
            else {
                v.y += (v.y - gp.y) * 0.02 * breath * (1.0 + slp);
                lean = 0.16 * amt + 0.32 * hit - 0.24 * wind + 0.12 * fort + 0.3 * slp - 0.38 * flinch - 0.1 * settle + 0.015 * breath - 0.1 * rdy;
                roll = 0.045 * shift + 0.05 * sw;
                twist = 0.1 * sw - 0.35 * hit + 0.3 * wind;
                mv.y = -c * sz + amt * 0.06 * sz * (abs(cos(ph)) - 0.6) + 0.05 * sz * rdy;
            }
        }
        else if (grp >= 3 && grp <= 5) {
            // a beast and who rides it: it rocks about its middle as it bounds, rears to strike, sinks to rest
            float len = grp == 4 ? sz * 2.7 : sz;
            float c = 0.14 * slp + 0.07 * fort;
            float bob = amt * 0.05 * len * sin(ph + 1.2);
            float pitch = amt * 0.07 * cos(ph + 0.3) - 0.3 * wind + 0.12 * hit - 0.18 * rdy - 0.12 * flinch;
            if (grp == 5) { float ground = gp.y - sz; v.y = ground + (v.y - ground) * (1.0 - c); mv.y = bob; lean = pitch; }
            else if (grp == 3) { v.y += (v.y - gp.y) * 0.015 * breath; mv.y = bob - c * len; lean = pitch; }
            else { lean = pitch + 0.14 * amt + 0.3 * hit - 0.2 * wind + 0.3 * slp - 0.35 * flinch - 0.08 * rdy; mv.y = bob - c * len; mv.z = sin(pitch) * sz; roll = 0.03 * shift; }
        }
        else if (grp == 6) {
            // on the wing: it hovers, noses down to travel, stoops to strike, settles to sleep
            mv.y = 0.07 * sin(t * 2.1 + sd) * (1.0 - 0.7 * slp) + sz * (0.12 * wind - 0.3 * hit - 0.42 * slp - 0.08 * fort + 0.08 * rdy);
            mv.z = 0.25 * hit * sz;
            lean = 0.22 * amt - 0.3 * wind + 0.5 * hit - 0.3 * flinch + 0.04 * sin(t * 1.3 + sd * 2.0);
            roll = 0.06 * sin(t * 0.9 + sd * 4.0) + 0.25 * flinch;
        }
        else if (grp == 7) { mv.z = -0.07 * fire; lean = -0.05 * fire + 0.03 * wind; mv.y = amt * 0.012 * sin(ph * 3.0); roll = 0.05 * flinch * sin(k * 20.0); }
        else if (grp == 8) {
            // afloat: it rolls and lifts with the water, pitches as it makes way, heels to its own guns and to a hit
            float w = sin(t * 1.3 + sd);
            roll = w * 0.035 + 0.1 * fire * sin(k * 9.0) + 0.14 * flinch;
            lean = w * 0.021 + amt * (0.05 * sin(ph) - 0.045) + 0.1 * hit - 0.05 * wind;
            mv.y = sin(t * 1.7 + sd * 2.0) * 0.012;
        }
        else if (grp == 9) {
            // robed: no legs to see; it sways, glides, and bows into its casting
            v.y = gp.y + (v.y - gp.y) * (1.0 - 0.1 * fort - 0.1 * slp + 0.012 * breath);
            lean = 0.12 * amt + 0.2 * hit - 0.14 * wind + 0.14 * slp - 0.22 * flinch + 0.05 * fort;
            roll = 0.04 * shift + 0.04 * sw;
            mv.y = amt * 0.02 * abs(sin(ph)) + 0.03 * wind;
        }
        if (grp != 0) { mat3 m = ry(twist) * rx(lean) * rz(roll); v = gp + m * (v - gp) + mv; n = m * n; }
        VERTEX = v; NORMAL = n;
    }
";
    static ShaderMaterial? figMat, figSpentMat; static Shader? figShader;
    static Shader FigShader { get { if (figShader == null) SetShaders(Gfx.L); return figShader!; } }
    static ShaderMaterial Fig(Vector3 tint, float grey)
    {
        var m = new ShaderMaterial { Shader = FigShader };
        m.SetShaderParameter("tint", tint); m.SetShaderParameter("grey", grey);
        GrimTex.Bind(m);
        var md = Mood.Cur;
        m.SetShaderParameter("rim_col", new Vector3(md.Rim.R, md.Rim.G, md.Rim.B)); m.SetShaderParameter("rim_amt", md.RimStrength); m.SetShaderParameter("toon", md.Toon);
        return m;
    }
    /// The solid material for figures that move part by part, and the same for the player's units with nothing left to do.
    public static ShaderMaterial FigMat => figMat ??= Fig(Vector3.One, 0);
    public static ShaderMaterial FigSpentMat => figSpentMat ??= Fig(V3(Mood.Cur.SpentTint), Mood.Cur.SpentGrey);
    static ShaderMaterial? waterShaderMat;
    public static ShaderMaterial WaterMat { get { if (waterShaderMat == null) { waterShaderMat = new ShaderMaterial { Shader = WaterShader }; MoodParams(); } return waterShaderMat; } }
    static ShaderMaterial Solid(Vector3 tint, float grey)
    {
        var m = new ShaderMaterial { Shader = SolidShader };
        m.SetShaderParameter("tint", tint); m.SetShaderParameter("grey", grey);
        GrimTex.Bind(m);
        m.SetShaderParameter("blend", Mood.Cur.Blend); m.SetShaderParameter("mottle", Mood.Cur.Mottle);
        BindMaps(m);
        return m;
    }
    static Shader? solidShader, waterShader; static int shaderKind = -1;
    static Shader SolidShader { get { if (solidShader == null) SetShaders(Gfx.L); return solidShader!; } }
    static Shader WaterShader { get { if (waterShader == null) SetShaders(Gfx.L); return waterShader!; } }
    /// The two shaders in the form a level of quality asks for. Still: nothing in them reads the clock, so a board on which nothing
    /// happens need not be drawn again. Opaque water: one surface in the sea bed's blended colour, no blending pass (and no foam strips).
    static void SetShaders(GfxLevel L)
    {
        var md = Mood.Cur;
        int kind = (L.Animated ? 1 : 0) | (L.ClearWater ? 2 : 0);
        solidShader ??= new Shader(); waterShader ??= new Shader(); figShader ??= new Shader(); mistShader ??= new Shader();
        if (kind == shaderKind) return;
        shaderKind = kind;
        string clock = L.Animated ? "TIME" : "0.0";
        // the mood's numbers are written into the shaders (the bright look's are the ones in the text above, left as they are)
        static string F(float v) => v.ToString("0.0###", System.Globalization.CultureInfo.InvariantCulture);
        static string Vec(Color c) => $"vec3({F(c.R)}, {F(c.G)}, {F(c.B)})";
        string solid = SOLID, water = L.ClearWater ? WATER_CLEAR : WATER, flat = "ALBEDO = mix((a > 0.8 ? vec3(0.17, 0.44, 0.61) : vec3(0.85, 0.78, 0.6)) * dimk, c, a);", dim = "(a > 0.8 ? 0.8 : 0.86)";
        if (md != Mood.Bright)
        {
            solid = solid.Replace("0.13 * clouds", F(md.CloudShadow) + " * clouds").Replace("glow * 1.25", "glow * " + F(md.Emission));
            water = water.Replace("vec3(0.03, 0.05, 0.06)", Vec(md.WaterGlint));
            flat = flat.Replace("vec3(0.17, 0.44, 0.61)", Vec(md.FlatDeep)).Replace("vec3(0.85, 0.78, 0.6)", Vec(md.FlatShallow));
            static float Top(Color c) => Math.Max(c.R, Math.Max(c.G, c.B));
            dim = $"(a > 0.8 ? {F(Top(MB.Store(md.WaterDeep)) / 0.85f)} : {F(Top(MB.Store(md.WaterShallow)) / 0.85f)})";
        }
        string fig = solid;
        if (md.Textured)
        {
            // Potential Graphic Change: the texture set (GrimTex) on the solid and figure shaders
            const string lit = "    ALBEDO = c * (1.0 - glow);";
            const string after = "    ROUGHNESS = 0.85;\n    SPECULAR = 0.3;";
            solid = solid.Replace("varying vec3 wp;", GrimTex.Head + "varying vec3 wp;");
            fig = solid.Replace(lit, GrimTex.Fragment(true) + lit).Replace(after, "    ROUGHNESS = rough;\n    METALLIC = metal;\n    SPECULAR = 0.45;");
            solid = solid.Replace("    float a = COLOR.a;", GrimTex.SolidVertex + "    float a = COLOR.a;").Replace(lit, GrimTex.Fragment(false) + lit).Replace(after, "    ROUGHNESS = rough;\n    METALLIC = metal;\n    SPECULAR = 0.45;");
        }
        // the figures: banded light and a light round their edges; the ground: tile tops that run into each other
        fig = fig.Replace("varying vec3 wp;", FIG_HEAD + "varying vec3 wp;").Replace("\n    ROUGHNESS = ", FIG_RIM + "    ROUGHNESS = ") + FIG_LIGHT;
        solid = solid.Replace("varying vec3 wp;", GROUND_HEAD + "varying vec3 wp;")
            .Replace("    wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;\n", "    wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;\n    gnd = UV2.x;\n")
            .Replace("    vec3 c = COLOR.rgb;\n    float l = dot", "    vec3 c = COLOR.rgb;\n    if (gnd > 0.5) c = ground(c, wp.xz);\n    float l = dot");
        // (what shines by itself comes out brighter in the desktop renderer than in the one its colours were chosen in)
        if (Fwd) { solid = solid.Replace("EMISSION = c * glow * ", "EMISSION = c * glow * 0.7 * "); fig = fig.Replace("EMISSION = c * glow * ", "EMISSION = c * glow * 0.7 * "); }
        solidShader.Code = solid.Replace("TIME", clock);
        mistShader.Code = MIST.Replace("TIME", clock);
        string figBody = md.Textured ? GrimTex.FigureVertex + FIGURE_BODY.Replace("float code = UV2.y;", "float code = UV2.y - matv * 1024.0;") : FIGURE_BODY;
        figShader.Code = fig.Replace("TIME", clock).Replace("varying vec3 wp;", FIGURE_HEAD + "varying vec3 wp;").Replace("void vertex() {", "void vertex() {" + figBody);
        string w = water.Replace("TIME", clock);
        if (!L.ClearWater) w = w.Replace("ALBEDO = c;", "if (a < 0.6) discard; float dimk = clamp(max(COLOR.r, max(COLOR.g, COLOR.b)) / " + dim + ", 0.0, 1.0); " + flat).Replace("ALPHA = a;", "");
        waterShader.Code = w;
    }
    /// Everything solid on the map: vertex colours, flat shading, glow where the colour's alpha is 0.
    public static ShaderMaterial SolidMat => solidMat ??= Solid(Vector3.One, 0);
    /// The same, for things out of sight (cities under the haze).
    public static ShaderMaterial DimMat => dimMat ??= Solid(V3(Mood.Cur.DimTint), Mood.Cur.DimGrey);
    /// The same, for the player's units that have nothing left to do this turn.
    public static ShaderMaterial SpentMat => spentMat ??= Solid(V3(Mood.Cur.SpentTint), Mood.Cur.SpentGrey);

    // ---------- public API ----------

    public void SetState(State s, int player)
    {
        State = s; View.player = player;
        View.cam.zoom = Math.Min(1.1, Math.Max(0.6, Size.X * Access.UiScale / (7.5 * MapRender.TILE)));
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
        zoomMin = 0.3; zoomMinFor = default;
        camDirty = true; placeDirty = true;
    }
    public void Refresh()
    {
        var s = State;
        if (s == null) return;
        MapView.Recompute(s, View);
        ctx = new MapCtx(s, View);
        TileMaps();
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
        placeDirty = true;
    }
    public void CenterOn(int x, int y)
    {
        var c = MapRender.tileCentre(x, y); View.cam.x = c.x; View.cam.y = c.y;
        Settle();
    }
    public void SetZoom(double zoom) { View.cam.zoom = zoom; Settle(); }
    public void AddEffect(int tile, string text, string color, double delayMs = 0)
    {
        // (a loss is shown as the blow lands: MatchScreen calls Strike first, which knows when that is)
        double at = Clock + delayMs, blow = Fast || !Rigs || color != "#b3261e" ? 0 : BlowAt(tile);
        View.effects.Add(new Effect { i = tile, text = text, color = color, t0 = Math.Max(at, blow) });
    }
    /// Turns the view by steps of a sixth of a circle (0 is north up).
    public void Rotate(int steps) { yawStep += steps; yawGoal = yawStep * Mathf.Pi / 3; if (Fast) yaw = yawGoal; camDirty = true; camFresh = false; }
    public string Stats
    {
        get
        {
            long tris = 0; int built = 0, shown = 0;
            foreach (var c in chunks) { if (c.built) { built++; tris += c.tris; } shown += c.copies.Count((q) => q.root.Visible); }
            return $"3D map: {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)} draw calls, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame)} triangles, {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalObjectsInFrame)} objects in the frame; "
                + $"{shown} chunks shown of {built} built ({chunks.Length} in all, {tris} triangles of ground built), {actors.Count} units, {cityActors.Count} cities; zoom {View.cam.zoom:F2}, camera {dist:F1} away at {Mathf.RadToDeg(pitch):F0} degrees; labels drawn {OverlayDraws} times, last in {LastOverlayMs:F2} ms; chunks placed {Placements} times";
        }
    }

    /// A line for the diagnostics overlay.
    public string Brief
    {
        get
        {
            int built = 0, shown = 0;
            foreach (var c in chunks) { if (c.built) built++; foreach (var q in c.copies) if (q.root.Visible) shown++; }
            return $"3D: {shown} chunks shown, {built} of {chunks.Length} built · {actors.Count} units, {cityActors.Count} cities in sight · camera {dist:F0} away at {Mathf.RadToDeg(pitch):F0}°";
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
        // (access: the control's size is in interface units; times the interface's size it is the window's, so the world is
        // drawn the same at any interface size)
        d = (Math.Max(100f, Size.Y * Access.UiScale) / 2) / TanHalf / (PX * (float)zoom);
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
        foreach (var (sx, sy) in CORNERS)
        {
            var dir = b * new Vector3(sx * a * th, sy * th, -1);
            float k = dir.Y < -1e-4f ? -off.Y / dir.Y : 1e6f;
            var g = off + dir * k;
            minX = Math.Min(minX, g.X); maxX = Math.Max(maxX, g.X); minZ = Math.Min(minZ, g.Z); maxZ = Math.Max(maxZ, g.Z);
        }
        return new Vector2(maxX - minX, maxZ - minZ);
    }
    static readonly (float, float)[] CORNERS = { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) };
    (Vector2 size, float yaw, float w, float h, float pitch) zoomMinFor;
    /// Keeps the zoom within its limits (never so far out that the wrapping world would show twice) and the camera inside one lap of the world.
    void Settle()
    {
        var s = State; var c = View.cam;
        if (s == null) return;
        // the furthest zoom at which the view still fits in one lap of the world
        // (it depends on the window, the turn of the view and the world only: worked out again when one of those changes, not at every move)
        var key = (Size, yawGoal, worldW, worldH, PitchOverride ?? -1f);
        if (key != zoomMinFor)
        {
            zoomMinFor = key;
            double lo = 0.25, hi = ZOOM_MAX;
            for (int k = 0; k < 18; k++)
            {
                double mid = (lo + hi) / 2; var e = Extent(mid, yawGoal);
                if (e.X <= worldW * 0.92f && e.Y <= worldH * 0.92f) hi = mid; else lo = mid;
            }
            zoomMin = hi;
        }
        c.zoom = Math.Min(ZoomLimit, Math.Max(zoomMin, c.zoom));
        double W = s.w * MapRender.TILE, H = s.h * MapRender.ROW;
        c.x = ((c.x % W) + W) % W;
        c.y = ((c.y % H) + H) % H;
        camDirty = true;
        // at once, so that whoever asks where a tile is on screen straight after moving the view is told the truth
        if (cam != null && IsInsideTree()) { UpdateCamera(); camFresh = true; }
    }
    /// The camera was put in place since the view last changed (by Settle): the frame need not do it again.
    bool camFresh;
    /// Below this zoom the map is drawn in its far form. NoLod (for measuring) turns that off.
    public static bool NoLod; float FarZoom => NoLod ? -1 : Gfx.L.FarZoom;
    void UpdateCamera()
    {
        Pose(View.cam.zoom, yaw, out var off, out camBasis, out dist, out pitch);
        camPos = Target + off;
        cam.Transform = new Transform3D(camBasis, camPos);
        sun.DirectionalShadowMaxDistance = Math.Max(Gfx.L.Shadows == 2 ? 40 : 30, dist * Gfx.L.ShadowReach);
        // shadows thin out as the camera climbs and are gone before the far models come in: nothing pops
        float sh = Mathf.Clamp(((float)View.cam.zoom - FarZoom) / 0.22f, 0, 1);
        sun.ShadowOpacity = (NoLod ? 1 : sh) * Mood.Cur.ShadowOpacity; // (the light keeps its shadow pass: without one this renderer lights the scene differently; far things just stop casting)
        env.FogDepthBegin = dist * Mood.Cur.HazeBegin; env.FogDepthEnd = dist * Mood.Cur.HazeEnd;
        // the ground in view (and a margin for what stands tall or lies low)
        float minX = 1e9f, maxX = -1e9f, minZ = 1e9f, maxZ = -1e9f;
        for (int q = 0; q < 4; q++)
        {
            var g = Ground(new Vector2(q == 1 || q == 2 ? Size.X : 0, q >= 2 ? Size.Y : 0), 0);
            minX = Math.Min(minX, g.X); maxX = Math.Max(maxX, g.X); minZ = Math.Min(minZ, g.Z); maxZ = Math.Max(maxZ, g.Z);
        }
        viewMin = new Vector3(minX - 2.5f, 0, minZ - 2.5f); viewMax = new Vector3(maxX + 2.5f, 0, maxZ + 3.5f);
        viewMid = (viewMin + viewMax) / 2;
        PlaceMist();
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
        if (Input.IsAnythingPressed() && KeysFree())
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
            camDirty = true; camFresh = false;
        }
        double now = Clock;
        var fx = View.effects;
        for (int i = fx.Count - 1; i >= 0; i--) if (now - fx[i].t0 > 900) { fx.RemoveAt(i); overlayDirty = true; }

        bool camMoved = camDirty;
        if (camDirty) { camDirty = false; if (!camFresh) UpdateCamera(); camFresh = false; overlayDirty = true; }
        // (everything below does nothing on a frame in which neither the camera nor the state moved and nothing is in motion)
        bool building = (camMoved || placeDirty) && PlaceChunks();
        bool moving = Animate(now, camMoved);
        if (camMoved || hlDirty) { if (hlDirty || viewMid.DistanceTo(hlBuiltAt) > 3) RebuildHighlights(); }
        if (overlayDirty || moving || fx.Count > 0) { overlayDirty = false; overlay.QueueRedraw(); }
        if (camMoved || building || moving || fx.Count > 0) Perf.Poke();
    }

    // ---------- the ground, in chunks ----------

    sealed class Copy
    {
        public Node3D root = null!; public MeshInstance3D solid = null!, water = null!; public Vector3 at; public bool farShadow;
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
    static readonly Comparison<(float d, Chunk c)> NEAREST = (a, b) => a.d.CompareTo(b.d);
    /// The camera may move this far (in world units) before the chunks are placed again: they are placed for a view that much larger.
    const float SLACK = 1.5f;
    bool placeDirty = true, placedFar, placedDetail; Vector3 placedMin, placedMax;
    /// Shows each chunk wherever the wrapping world puts it in view, and builds (a few per frame, nearest first) the ones that are new or changed.
    /// Called only when the camera moved or the ground changed; and then does nothing while the view is still inside what was placed for.
    bool PlaceChunks()
    {
        bool detail = View.cam.zoom >= Gfx.L.DetailZoom;
        // from high up: trees as a few triangles each, and no shadows (they have faded out by then; see UpdateCamera)
        bool far = View.cam.zoom < FarZoom;
        if (!placeDirty && far == placedFar && detail == placedDetail
            && viewMin.X >= placedMin.X && viewMin.Z >= placedMin.Z && viewMax.X <= placedMax.X && viewMax.Z <= placedMax.Z
            && viewMin.X - placedMin.X < 4 * SLACK && viewMin.Z - placedMin.Z < 4 * SLACK && placedMax.X - viewMax.X < 4 * SLACK && placedMax.Z - viewMax.Z < 4 * SLACK) return false;
        placeDirty = false; placedFar = far; placedDetail = detail; Placements++;
        Vector3 vMin = placedMin = viewMin - new Vector3(SLACK, 0, SLACK), vMax = placedMax = viewMax + new Vector3(SLACK, 0, SLACK);
        todo.Clear();
        foreach (var c in chunks)
        {
            int n = 0;
            int kx0 = Mathf.CeilToInt((vMin.X - c.maxX) / worldW), kx1 = Mathf.FloorToInt((vMax.X - c.minX) / worldW);
            int kz0 = Mathf.CeilToInt((vMin.Z - c.maxZ) / worldH), kz1 = Mathf.FloorToInt((vMax.Z - c.minZ) / worldH);
            for (int kz = kz0; kz <= kz1; kz++) for (int kx = kx0; kx <= kx1; kx++)
            {
                if (n >= c.copies.Count) c.copies.Add(NewCopy(c));
                var cp = c.copies[n++];
                var at = new Vector3(kx * worldW, 0, kz * worldH);
                if (cp.at != at) { cp.at = at; cp.root.Position = at; }
                cp.root.Visible = c.built;
                for (int p = 0; p < cp.props.Length; p++) if (cp.props[p] != null) cp.props[p]!.Visible = !far && (detail || !PropMeshes.Small((Prop)p));
                if (far && c.built)
                {
                    c.farMesh ??= BakeFar(c);
                    if (cp.farProps == null) { cp.farProps = new MeshInstance3D { MaterialOverride = SolidMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; cp.root.AddChild(cp.farProps); }
                    if (cp.farProps.Mesh != c.farMesh) cp.farProps.Mesh = c.farMesh;
                }
                if (cp.farProps != null) cp.farProps.Visible = far;
                if (cp.farShadow != far) { cp.farShadow = far; cp.solid.CastShadow = far ? GeometryInstance3D.ShadowCastingSetting.Off : GeometryInstance3D.ShadowCastingSetting.On; }
            }
            for (int q = n; q < c.copies.Count; q++) c.copies[q].root.Visible = false;
            if (n > 0 && (!c.built || c.have != c.want))
            {
                float dx = Wrap((c.minX + c.maxX) / 2 - viewMid.X, worldW), dz = Wrap((c.minZ + c.maxZ) / 2 - viewMid.Z, worldH);
                todo.Add((dx * dx + dz * dz, c));
            }
        }
        if (todo.Count == 0) return false;
        todo.Sort(NEAREST);
        ulong t0 = Time.GetTicksUsec(); int done = 0;
        foreach (var (_, c) in todo)
        {
            Build(c); done++;
            if ((Time.GetTicksUsec() - t0) / 1000.0 > (Fast ? 40 : 14)) break;
        }
        LastBuilds = done; LastBuildMs = (Time.GetTicksUsec() - t0) / 1000.0;
        placeDirty = true;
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
        mi.CastShadow = Casts((Prop)p);
        cp.props[p] = mi; cp.root.AddChild(mi);
    }
    void Build(Chunk c)
    {
        var kit = new Kit(); var props = new PropList();
        float keep = builtProps = Gfx.L.SmallProps;
        var tb = new TileBuilder(ctx!, kit, props);
        for (int y = c.y0; y < c.y1; y++) for (int x = c.x0; x < c.x1; x++) tb.Tile(x, y);
        c.solid = kit.S.Build(); c.water = kit.W.Build();
        c.tris = kit.S.Triangles + kit.W.Triangles;
        for (int p = 0; p < c.props.Length; p++)
        {
            var list = props.items[p];
            // the level's share of the grass, pebbles and reeds (always the same ones of a tile)
            if (keep < 1 && PropMeshes.Small((Prop)p)) { int at = 0; list.RemoveAll((_) => MB.Hash(c.x0 * 131 + at++, c.y0, 40 + p) >= keep); }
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
