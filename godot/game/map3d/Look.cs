// The desktop look of the 3D map (Forward+): what the renderer adds over the flat-shaded models. The ground's colours run softly
// into each other across tile edges, the water refracts its bed and foams where it meets the land, the figures are lit in soft
// bands with a light round their edges, a mist lies over the unknown and thins over land seen before, and the picture has
// ambient occlusion and soft-edged shadows. Each mood sets how much of each (Mood.cs, "the desktop renderer's extras").
using System;
using Godot;
using Meridian.Core;

namespace Meridian.Game.Map3D;

public partial class Map3DView
{
    /// The renderer in use is one of the Vulkan/Metal/D3D12 ones (Forward+ or Mobile), not the OpenGL Compatibility one.
    public static bool Fwd => RenderingServer.GetCurrentRenderingMethod() != "gl_compatibility";

    // ---------- each tile's ground colour and what the viewer knows of it, for the shaders ----------
    static ImageTexture? tileCol, tileVis; static Vector2 mapTiles = Vector2.One;
    /// Two small textures with one texel per tile: the colour its open top is painted (alpha 0: water or unknown, which take no
    /// part in the blending), and how much the viewer knows of it (1 in sight, 0.5 seen before, 0 unknown).
    void TileMaps()
    {
        var s = State; var c = ctx;
        if (s == null || c == null) return;
        int w = s.w, h = s.h, n = w * h;
        var col = new byte[n * 4]; var vis = new byte[n];
        for (int i = 0; i < n; i++)
        {
            var t = s.tiles[i];
            bool known = c.Known(i), seen = known && c.Seen(i);
            vis[i] = (byte)(seen ? 255 : known ? 128 : 0);
            if (!known || Hex3.Wet(t)) continue;
            var k = MB.Stored(TileBuilder.TopOf(t), !seen);
            col[i * 4] = (byte)Mathf.RoundToInt(k.R * 255); col[i * 4 + 1] = (byte)Mathf.RoundToInt(k.G * 255); col[i * 4 + 2] = (byte)Mathf.RoundToInt(k.B * 255); col[i * 4 + 3] = 255;
        }
        var ci = Image.CreateFromData(w, h, false, Image.Format.Rgba8, col);
        var vi = Image.CreateFromData(w, h, false, Image.Format.R8, vis);
        var size = new Vector2(w, h);
        if (tileCol == null || mapTiles != size) { tileCol = ImageTexture.CreateFromImage(ci); tileVis = ImageTexture.CreateFromImage(vi); }
        else { tileCol.Update(ci); tileVis!.Update(vi); }
        mapTiles = size;
        foreach (var m in new[] { solidMat, dimMat, spentMat, mistMat }) BindMaps(m);
    }
    static void BindMaps(ShaderMaterial? m)
    {
        if (m == null || tileCol == null) return;
        m.SetShaderParameter("tile_col", tileCol); m.SetShaderParameter("tile_vis", tileVis); m.SetShaderParameter("map_tiles", mapTiles);
    }

    /// What every material of the map takes from the mood (and the tile maps), set whenever one is made or the mood changes.
    static void MoodParams()
    {
        var md = Mood.Cur;
        foreach (var m in new[] { solidMat, dimMat, spentMat })
        {
            if (m == null) continue;
            m.SetShaderParameter("blend", md.Blend); m.SetShaderParameter("mottle", md.Mottle);
            BindMaps(m);
        }
        foreach (var m in new[] { figMat, figSpentMat })
        {
            if (m == null) continue;
            m.SetShaderParameter("rim_col", new Vector3(md.Rim.R, md.Rim.G, md.Rim.B)); m.SetShaderParameter("rim_amt", md.RimStrength); m.SetShaderParameter("toon", md.Toon);
        }
        if (waterShaderMat != null)
        {
            waterShaderMat.SetShaderParameter("sky_col", md.WaterSky); waterShaderMat.SetShaderParameter("clarity", md.Clarity); waterShaderMat.SetShaderParameter("caustics", md.Caustics);
        }
        if (mistMat != null)
        {
            mistMat.SetShaderParameter("mist", md.Mist); mistMat.SetShaderParameter("mist_top", md.MistTop);
            mistMat.SetShaderParameter("unknown_amt", md.MistUnknown); mistMat.SetShaderParameter("seen_amt", md.MistSeen);
            BindMaps(mistMat);
        }
    }

    /// The tone of the finished picture in the desktop renderer, brought to the one the art was made and approved in (the
    /// Compatibility renderer's): darker shadows and middle tones, brighter lights. (Measured: the same frames from both renderers,
    /// pixel for pixel, the median of one for each value of the other.)
    public static float FwdTone(float x)
    {
        float lin = x <= 0.04045f ? x / 12.92f : Mathf.Pow((x + 0.055f) / 1.055f, 2.4f);
        return Mathf.Clamp(Mathf.Lerp(x, 1.3f * lin - 0.012f, ToneMatch), 0, 1);
    }
    /// How far the desktop picture is brought to the Compatibility renderer's tone (1: all the way).
    public static float ToneMatch = 0.92f;

    // ---------- the mist over what is not in sight ----------
    MeshInstance3D mist = null!; bool mistOff;
    static ShaderMaterial? mistMat; static Shader? mistShader;
    static ShaderMaterial MistMat { get { if (mistMat == null) { mistShader ??= new Shader { Code = MIST.Replace("TIME", Gfx.L.Animated ? "TIME" : "0.0") }; mistMat = new ShaderMaterial { Shader = mistShader, RenderPriority = 1 }; MoodParams(); } return mistMat; } }
    /// How high the top of the mist lies.
    const float MistY = 0.75f;
    void BuildMist()
    {
        mist = new MeshInstance3D { Name = "Mist", Mesh = new PlaneMesh { Size = Vector2.One }, MaterialOverride = MistMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        world.AddChild(mist);
    }
    /// The mist's sheet follows the camera and is as large as the ground in view.
    void PlaceMist()
    {
        if (mist == null) return;
        float sz = Math.Max(viewMax.X - viewMin.X, viewMax.Z - viewMin.Z) + 12;
        mist.Transform = new Transform3D(Basis.Identity.Scaled(new Vector3(sz, 1, sz)), new Vector3(viewMid.X, MistY, viewMid.Z));
        mist.Visible = !View.reveal && !mistOff;
    }

    /// The parts of the picture only the desktop renderers have: ambient occlusion, soft-edged sun shadows, glow over a wider
    /// spread. (The Compatibility renderer ignores these settings.)
    void ApplyLook(GfxLevel L, Mood md)
    {
        env.SsaoEnabled = Fwd && L.Shadows > 0 && md.Occlusion > 0;
        env.SsaoIntensity = md.Occlusion; env.SsaoRadius = md.OcclusionRadius; env.SsaoPower = 1.6f; env.SsaoDetail = 0.6f; env.SsaoHorizon = 0.06f; env.SsaoSharpness = 0.98f;
        env.SsaoLightAffect = 0.08f; env.SsaoAOChannelAffect = 0;
        sun.LightAngularDistance = Fwd && L.Shadows == 2 ? md.SunSize : 0;
        sun.ShadowBlur = Fwd ? 1.2f : 1;
        // no reflections of the sky: it is a backdrop never seen (only through the gaps between tiles), and on every rough surface
        // its reflection lies as a pale film (the water draws the sky it shows itself)
        env.ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled;
        if (Fwd)
        {
            // glow from the finer levels only: a soft halo round what shines, not a haze over the whole picture
            env.GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Softlight;
            env.SetGlowLevel(0, 0); env.SetGlowLevel(1, 0.6f); env.SetGlowLevel(2, 1); env.SetGlowLevel(3, 0.6f); env.SetGlowLevel(4, 0.3f); env.SetGlowLevel(5, 0); env.SetGlowLevel(6, 0);
        }
    }

    // ---------- the shaders ----------
    /// The ground's part of the solid shader: a tile's top takes its neighbours' colours near its edges, along a ragged line, and
    /// varies a little across itself. The tiles are found from the world position (the layout of Hex3: rows DZ apart, odd rows
    /// one unit further east), so the meshes need nothing but a mark on the corners of tile tops (UV2.x).
    const string GROUND_HEAD = @"
uniform sampler2D tile_col : filter_nearest;
uniform vec2 map_tiles = vec2(1.0);
uniform float blend = 1.0;
uniform float mottle = 0.07;
varying float gnd;
float hh(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hh(i), hh(i + vec2(1.0, 0.0)), f.x), mix(hh(i + vec2(0.0, 1.0)), hh(i + vec2(1.0, 1.0)), f.x), f.y); }
float fbm(vec2 p) { return 0.5 * vn(p) + 0.3 * vn(p * 2.03 + 17.0) + 0.2 * vn(p * 4.01 + 31.0); }
vec3 ground(vec3 c, vec2 p) {
    vec2 q = p + (vec2(fbm(p * 0.9), fbm(p * 0.9 + 9.1)) - 0.5) * 0.8 * blend;
    float r0 = floor((p.y - 1.1547005) / 1.7320508 + 0.5);
    float best = 1e9, dmin = 1e9; vec3 own = c;
    vec3 cs[9]; float ds[9]; float al[9];
    int k = 0;
    for (int dr = -1; dr <= 1; dr++) {
        float r = r0 + float(dr); float off = mod(r, 2.0) > 0.5 ? 2.0 : 1.0;
        float c0 = floor((p.x - off) / 2.0 + 0.5);
        for (int dc = -1; dc <= 1; dc++) {
            float cc = c0 + float(dc);
            vec2 ctr = vec2(cc * 2.0 + off, r * 1.7320508 + 1.1547005);
            vec4 tc = texelFetch(tile_col, ivec2(int(mod(cc, map_tiles.x)), int(mod(r, map_tiles.y))), 0);
            float dp = dot(p - ctr, p - ctr), dq = dot(q - ctr, q - ctr);
            if (dp < best) { best = dp; own = tc.rgb; }
            cs[k] = tc.rgb; ds[k] = dq; al[k] = tc.a;
            if (tc.a > 0.5) dmin = min(dmin, dq);
            k++;
        }
    }
    vec3 sum = vec3(0.0); float sw = 0.0;
    for (int i = 0; i < 9; i++) { float w = al[i] * exp(-(ds[i] - dmin) * 2.6); sum += cs[i] * w; sw += w; }
    if (sw > 0.0) c += (sum / sw - own) * min(blend, 1.0);
    float m1 = fbm(p * 0.55 + 3.7) - 0.5, m2 = fbm(p * 1.7 + 11.0) - 0.5;
    return max(c * (1.0 + mottle * 2.0 * vec3(m1 + 0.3 * m2, m1, m1 - 0.5 * m2)), vec3(0.0));
}
";
    /// The figures' light: soft bands (as much as `toon` asks) and a narrow highlight, and a light round their edges.
    const string FIG_HEAD = @"
uniform vec3 rim_col = vec3(1.0);
uniform float rim_amt = 0.5;
uniform float toon = 0.5;
";
    const string FIG_RIM = @"
    EMISSION += rim_col * pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 4.0) * rim_amt * (1.0 - 0.6 * grey);
";
    const string FIG_LIGHT = @"
void light() {
    float nl = dot(NORMAL, LIGHT);
    float band = 0.18 * smoothstep(-0.12, 0.02, nl) + 0.52 * smoothstep(0.08, 0.2, nl) + 0.3 * smoothstep(0.55, 0.68, nl);
    float d = mix(clamp(nl, 0.0, 1.0), band, toon);
    DIFFUSE_LIGHT += d * ATTENUATION * LIGHT_COLOR / PI;
    vec3 hv = normalize(LIGHT + VIEW);
    float sp = pow(clamp(dot(NORMAL, hv), 0.0, 1.0), mix(8.0, 90.0, 1.0 - ROUGHNESS));
    sp = mix(sp, smoothstep(0.45, 0.55, sp), toon);
    SPECULAR_LIGHT += sp * (1.0 - ROUGHNESS) * 0.7 * SPECULAR_AMOUNT * ATTENUATION * LIGHT_COLOR / PI;
}
";
    /// The scene's distance from the camera behind a point of the screen (the depth buffer's value made linear), in either renderer.
    const string SCENE_DIST = @"
float scene_dist(sampler2D dt, vec2 uv, mat4 invp) {
    float d = textureLod(dt, uv, 0.0).r;
#if CURRENT_RENDERER == RENDERER_COMPATIBILITY
    vec3 ndc = vec3(uv, d) * 2.0 - 1.0;
#else
    vec3 ndc = vec3(uv * 2.0 - 1.0, d);
#endif
    vec4 v = invp * vec4(ndc, 1.0);
    return -v.z / v.w;
}
";
    /// Clear water: small waves in four trains bend the light, the bed is seen through it (bent too) and dims and takes the
    /// water's colour with depth, light ripples over a shallow bed, the sky shows at a glancing angle, and foam rises where the
    /// water meets anything standing in it. The white strips (surf, ripples) come and go as before.
    const string WATER_CLEAR = @"
shader_type spatial;
render_mode cull_back, depth_draw_never, shadows_disabled;
uniform sampler2D screen_tex : hint_screen_texture, filter_linear_mipmap, repeat_disable;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
uniform vec3 sky_col : source_color = vec3(0.81, 0.9, 0.96);
uniform float clarity = 1.0;
uniform float caustics = 0.5;
varying vec3 wp;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
" + SCENE_DIST + @"
float wave(vec2 p, float t) {
    return sin(p.x * 1.7 + t * 0.9 + sin(p.y * 1.3 + t * 0.5) * 1.5) * sin(p.y * 2.1 - t * 0.7 + sin(p.x * 1.9 - t * 0.3) * 1.2);
}
vec3 waves(vec2 p, float t) {
    vec4 dx = vec4(0.8, -0.6, 0.31, -0.95), dz = vec4(0.6, 0.8, -0.95, 0.31);
    vec4 k = vec4(1.9, 2.7, 4.3, 6.1), sp = vec4(1.1, 0.9, 1.7, 2.1), am = vec4(0.05, 0.036, 0.02, 0.013);
    vec4 ph = k * (dx * p.x + dz * p.y) + sp * t;
    vec4 cs = am * k * cos(ph);
    return normalize(vec3(-dot(cs, dx), 1.0, -dot(cs, dz)));
}
float caustic(vec2 p, float t) {
    vec2 q = p * 2.4;
    float v = sin(q.x + sin(q.y * 1.3 + t * 0.8) * 1.2 + t * 0.6) + sin(q.y * 1.1 + sin(q.x * 1.7 - t * 0.7) * 1.1 - t * 0.5);
    return pow(clamp(1.0 - abs(v * 0.5), 0.0, 1.0), 6.0);
}
void fragment() {
    vec3 c = COLOR.rgb; float a = COLOR.a;
    float white = smoothstep(0.8, 0.95, min(c.r, min(c.g, c.b)));
    float w = wave(wp.xz, TIME);
    float w2 = wave(wp.xz * 2.3 + 7.0, TIME * 1.3);
    vec3 nrm = waves(wp.xz, TIME);
    NORMAL = normalize((VIEW_MATRIX * vec4(nrm, 0.0)).xyz);
    ROUGHNESS = 0.2;
    METALLIC = 0.0;
    SPECULAR = 0.55;
    if (white > 0.01) {
        // surf and ripples: see-through strips that come and go
        float foam = 0.55 + 0.45 * sin(TIME * 1.3 + wp.x * 2.6 + wp.z * 2.1 + w * 2.0);
        ALBEDO = c;
        ALPHA = a * mix(1.0, foam, white);
    } else {
        float here = -VERTEX.z;
        float depth = max(scene_dist(depth_tex, SCREEN_UV, INV_PROJECTION_MATRIX) - here, 0.0);
        vec2 duv = nrm.xz * 0.03 * clamp(depth * 2.5, 0.0, 1.0);
        if (scene_dist(depth_tex, SCREEN_UV + duv, INV_PROJECTION_MATRIX) < here) duv = vec2(0.0);
        vec3 below = textureLod(screen_tex, SCREEN_UV + duv, 0.0).rgb;
        below *= 1.0 + caustics * caustic(wp.xz, TIME) * exp(-depth * 2.2);
        // the bed is seen through the water's colour
        vec3 tint = c / max(max(c.r, max(c.g, c.b)), 0.02);
        // how much of the water's own colour covers the bed: more with depth, less the clearer the mood's water
        float op = clamp(a * (0.5 + 0.62 * (1.0 - exp(-depth * 2.4 / max(clarity, 0.05)))), 0.0, 1.0);
        vec3 body = c * (1.0 + 0.12 * w + 0.05 * w2) + vec3(0.03, 0.05, 0.06) * smoothstep(0.5, 1.0, w * w2 + 0.5 * w);
        float fr = 0.03 + 0.6 * pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 4.0);
        // foam where the water is shallowest: along the foot of whatever stands in it
        float edge = 1.0 - smoothstep(0.0, 0.09 + 0.05 * w, depth);
        float froth = edge * (0.55 + 0.45 * sin(TIME * 1.7 + wp.x * 3.1 + wp.z * 2.3 + w * 2.5));
        ALBEDO = mix(body * op, vec3(0.9), froth);
        EMISSION = (below * mix(vec3(1.0), tint, 0.4 + 0.5 * op) * (1.0 - op) * (1.0 - fr) + sky_col * fr * 0.55) * (1.0 - froth);
        ALPHA = 1.0;
    }
}";
    /// The mist of the unknown and the veil over land seen before: each tile's thickness, spread softly over its neighbours along
    /// a slowly drifting ragged line, thicker where the ground lies further below the sheet.
    const string MIST = @"
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
uniform sampler2D tile_vis : filter_nearest;
uniform vec2 map_tiles = vec2(1.0);
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
uniform vec3 mist : source_color = vec3(0.15, 0.2, 0.23);
uniform vec3 mist_top : source_color = vec3(0.3, 0.36, 0.4);
uniform float unknown_amt = 0.9;
uniform float seen_amt = 0.2;
varying vec3 wp;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
" + SCENE_DIST + @"
float hh(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hh(i), hh(i + vec2(1.0, 0.0)), f.x), mix(hh(i + vec2(0.0, 1.0)), hh(i + vec2(1.0, 1.0)), f.x), f.y); }
float fbm(vec2 p) { return 0.5 * vn(p) + 0.3 * vn(p * 2.03 + 17.0) + 0.2 * vn(p * 4.01 + 31.0); }
float thickness(vec2 p) {
    float r0 = floor((p.y - 1.1547005) / 1.7320508 + 0.5);
    float sw = 0.0, sf = 0.0;
    for (int dr = -1; dr <= 1; dr++) {
        float r = r0 + float(dr); float off = mod(r, 2.0) > 0.5 ? 2.0 : 1.0;
        float c0 = floor((p.x - off) / 2.0 + 0.5);
        for (int dc = -1; dc <= 1; dc++) {
            float cc = c0 + float(dc);
            vec2 d = p - vec2(cc * 2.0 + off, r * 1.7320508 + 1.1547005);
            float v = texelFetch(tile_vis, ivec2(int(mod(cc, map_tiles.x)), int(mod(r, map_tiles.y))), 0).r;
            float f = v > 0.75 ? 0.0 : v > 0.25 ? seen_amt : unknown_amt;
            float w = exp(-dot(d, d) * 1.25);
            sw += w; sf += w * f;
        }
    }
    return sf / max(sw, 1e-4);
}
void fragment() {
    vec2 p = wp.xz;
    vec2 q = p + (vec2(fbm(p * 0.45 + TIME * 0.03), fbm(p * 0.45 + 7.3 - TIME * 0.025)) - 0.5) * 1.3;
    float f = thickness(q);
    float n = fbm(p * 0.3 + vec2(TIME * 0.018, TIME * 0.011)), n2 = fbm(p * 0.9 - vec2(TIME * 0.035, -TIME * 0.01));
    float here = -VERTEX.z;
    float deep = clamp((scene_dist(depth_tex, SCREEN_UV, INV_PROJECTION_MATRIX) - here) * 0.9, 0.0, 1.0);
    ALBEDO = mix(mist, mist_top, smoothstep(0.35, 0.8, n2 * 0.6 + n * 0.5));
    ALPHA = clamp(f * (0.78 + 0.45 * (n - 0.5) + 0.25 * (n2 - 0.5)) * deep, 0.0, 1.0);
}";
}
