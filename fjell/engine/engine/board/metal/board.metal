// The board's shaders for Metal. Each one matches its twin in engine/board/glsl; change both together.
#include <metal_stdlib>
using namespace metal;

struct FrameData {
    float4x4 viewProj, shadowMat, invViewProj;
    float4 eye, sun, sunColor, sky, ground, fog, fogEnd, horizon, zenith, veilRect, grade, misc;
};
struct Copy { float4x4 place; float4 tint; };
struct DrawPush { uint surface; float rough, metal, pad; };
struct VIn {
    float3 pos [[attribute(0)]];
    float3 normal [[attribute(1)]];
    float2 uv [[attribute(2)]];
    float4 rgba [[attribute(3)]];
    float glow [[attribute(4)]];
};
struct VOut {
    float4 pos [[position]];
    float3 wPos; float3 wNrm; float2 uv; float4 col; float glow;
};
constexpr sampler repeatS(filter::linear, mip_filter::linear, address::repeat);
constexpr sampler clampS(filter::linear, address::clamp_to_edge);
constexpr sampler veilS(filter::linear, address::repeat);   // the world wraps both ways, and so does what has been seen of it
constexpr sampler shadowS(filter::linear, compare_func::less_equal, address::clamp_to_border, border_color::opaque_white);

static float3 skyColor(constant FrameData& F, float3 dir) {
    float up = clamp(dir.y, -0.2, 1.0);
    float3 c = mix(F.horizon.rgb, F.zenith.rgb, pow(max(up, 0.0), 0.55));
    c = mix(c, F.ground.rgb * 0.8, smoothstep(0.0, -0.2, up));
    float s = max(dot(dir, F.sun.xyz), 0.0);
    c += F.sunColor.rgb * (pow(s, 900.0) * 6.0 + pow(s, 12.0) * 0.08);
    return c;
}

// instance_id already counts from the draw's base instance, as gl_InstanceIndex does.
vertex VOut litVS(VIn v [[stage_in]], constant FrameData& F [[buffer(1)]], const device Copy* copies [[buffer(2)]], uint inst [[instance_id]]) {
    Copy c = copies[inst];
    VOut o; float4 w = c.place * float4(v.pos, 1.0);
    o.wPos = w.xyz;
    o.wNrm = normalize(float3x3(c.place[0].xyz, c.place[1].xyz, c.place[2].xyz) * v.normal);
    o.uv = v.uv;
    o.col = float4(pow(v.rgba.rgb, float3(2.2)) * c.tint.rgb, v.rgba.a * c.tint.a);
    o.glow = v.glow;
    o.pos = F.viewProj * w;
    return o;
}

static float shadowAt(constant FrameData& F, depth2d<float> map, float3 p, float3 n) {
    float4 s = F.shadowMat * float4(p + n * 0.05, 1.0);
    s.xyz /= s.w;
    float2 uv = float2(s.x * 0.5 + 0.5, 0.5 - s.y * 0.5);   // Metal's picture runs down from the top; its clip space runs up
    if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0) return 1.0;
    float t = F.sunColor.w, sum = 0.0;
    for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) sum += map.sample_compare(shadowS, uv + float2(x, y) * t, s.z - 0.0015);
    return sum / 9.0;
}
static float waveHeight(float2 p, float t) {
    return sin(p.x * 0.9 + t * 1.3) * 0.5 + sin(p.y * 1.3 - t * 1.1) * 0.35 + sin((p.x + p.y) * 2.3 + t * 2.1) * 0.15;
}

static float hash2(float2 p) { return fract(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
static float vnoise(float2 p) {
    float2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash2(i), hash2(i + float2(1, 0)), f.x), mix(hash2(i + float2(0, 1)), hash2(i + float2(1, 1)), f.x), f.y);
}
// Land never seen: a slow sea of cloud, lit from above, that hides the shapes beneath it.
static float3 cloudAt(float2 p, float t) {
    float2 q = p * 0.11 + float2(t * 0.012, t * 0.007);
    float n = vnoise(q) * 0.5 + vnoise(q * 2.1 + 3.7) * 0.28 + vnoise(q * 4.3 - 1.3) * 0.14 + vnoise(q * 8.9 + 7.1) * 0.08;
    return mix(float3(0.11, 0.13, 0.17), float3(0.42, 0.45, 0.52), smoothstep(0.25, 0.85, n));
}
fragment float4 litFS(VOut in [[stage_in]], bool front [[front_facing]], constant FrameData& F [[buffer(1)]], constant DrawPush& D [[buffer(3)]],
                      depth2d<float> shadowMap [[texture(0)]], texture2d<float> veil [[texture(1)]], texture2d<float> picture [[texture(2)]]) {
    float4 tex = picture.sample(repeatS, in.uv);
    if (D.surface == 3u && tex.a < 0.5) discard_fragment();
    float3 base = in.col.rgb * pow(tex.rgb, float3(2.2));
    float alpha = in.col.a * (D.surface == 3u ? 1.0 : tex.a);
    float3 V = normalize(F.eye.xyz - in.wPos);
    float3 N = normalize(in.wNrm);
    if (!front && D.surface == 3u) N = -N;
    float3 c;
    if (D.surface == 2u) {
        c = base;
    } else {
        float rough = D.rough;
        if (D.surface == 1u) {
            float t = F.eye.w, e = 0.15;
            float2 q = in.wPos.xz;
            float h = waveHeight(q, t);
            N = normalize(float3(-(waveHeight(q + float2(e, 0), t) - h) / e * 0.12, 1.0, -(waveHeight(q + float2(0, e), t) - h) / e * 0.12));
            rough = 0.08;
        }
        float3 L = F.sun.xyz;
        float sh = shadowAt(F, shadowMap, in.wPos, N);
        { float2 cq = in.wPos.xz * 0.045 + float2(F.eye.w * 0.018, F.eye.w * 0.011);   // shadows of passing clouds drifting over the land
          sh *= 1.0 - 0.32 * smoothstep(0.52, 0.78, vnoise(cq) * 0.65 + vnoise(cq * 2.3 + 5.1) * 0.35); }
        float nl = max(dot(N, L), 0.0);
        float3 H = normalize(L + V);
        float a = rough * rough, nh = max(dot(N, H), 0.0), d = nh * nh * (a * a - 1.0) + 1.0;
        float spec = a * a / (3.14159 * d * d + 1e-4) * 0.25;
        float3 f0 = mix(float3(0.04), base, D.metal);
        float fres = pow(1.0 - max(dot(N, V), 0.0), 5.0);
        float3 F0 = f0 + (1.0 - f0) * fres;
        float3 diffuse = base * (1.0 - D.metal);
        float3 amb = mix(F.ground.rgb, F.sky.rgb, N.y * 0.5 + 0.5);
        c = diffuse * (amb + F.sunColor.rgb * nl * sh) + F.sunColor.rgb * spec * F0 * nl * sh;
        if (D.surface == 1u) {
            float3 R = reflect(-V, N);
            c = mix(c, skyColor(F, R), clamp(0.15 + fres * 0.85, 0.0, 1.0));
            alpha = max(alpha, 0.75 + fres * 0.25);
        }
    }
    c += in.col.rgb * in.glow * 2.0;
    if (F.misc.y > 0.5) {
        float2 vu = (in.wPos.xz - F.veilRect.xy) * F.veilRect.zw;
        float2 seen = veil.sample(veilS, vu).rg;
        float grey = dot(c, float3(0.2126, 0.7152, 0.0722));
        c = mix(mix(float3(grey) * float3(0.36, 0.39, 0.46), c * 0.42, 0.3), c, seen.r);   // land seen before but not now: dim and cool, a little of its colour left
        c = mix(cloudAt(in.wPos.xz, F.eye.w), c, smoothstep(0.0, 0.55, seen.g));
    }
    float dist = length(F.eye.xyz - in.wPos);
    float fog = clamp((dist - F.fog.w) / max(F.fogEnd.x - F.fog.w, 1.0), 0.0, 1.0);
    c = mix(c, F.fog.rgb, fog * fog);
    return float4(c, alpha);
}

struct SOut { float4 pos [[position]]; float2 uv; };
vertex SOut shadowVS(VIn v [[stage_in]], constant FrameData& F [[buffer(1)]], const device Copy* copies [[buffer(2)]], uint inst [[instance_id]]) {
    SOut o; o.uv = v.uv; o.pos = F.shadowMat * (copies[inst].place * float4(v.pos, 1.0)); return o;
}
fragment void shadowFS(SOut in [[stage_in]], constant DrawPush& D [[buffer(3)]], texture2d<float> picture [[texture(2)]]) {
    if (D.surface == 3u && picture.sample(repeatS, in.uv).a < 0.5) discard_fragment();
}

struct FOut { float4 pos [[position]]; float2 uv; };
// The same corner order as full.vert: uv (0,0) is the top left of the picture, as in Vulkan.
vertex FOut fullVS(uint i [[vertex_id]]) {
    float2 p = float2((i << 1) & 2, i & 2);
    FOut o; o.uv = p; o.pos = float4(p.x * 2.0 - 1.0, 1.0 - p.y * 2.0, 0.0, 1.0); return o;
}
fragment float4 skyFS(FOut in [[stage_in]], constant FrameData& F [[buffer(1)]]) {
    float4 p = F.invViewProj * float4(in.uv.x * 2.0 - 1.0, 1.0 - in.uv.y * 2.0, 0.0, 1.0);
    float3 dir = normalize(p.xyz / p.w - F.eye.xyz);
    float3 c = skyColor(F, dir);
    if (dir.y < -0.01) { float3 hit = F.eye.xyz + dir * ((0.05 - F.eye.y) / dir.y); c = cloudAt(hit.xz, F.eye.w); }   // below the board: the cloud sea
    return float4(c, 1.0);
}
static float3 aces(float3 x) { return clamp(x * (2.51 * x + 0.03) / (x * (2.43 * x + 0.59) + 0.14), 0.0, 1.0); }
fragment float4 postFS(FOut in [[stage_in]], constant FrameData& F [[buffer(1)]], texture2d<float> scene [[texture(0)]]) {
    float3 c = scene.sample(clampS, in.uv).rgb * F.sun.w;
    c *= F.grade.rgb;
    float l = dot(c, float3(0.2126, 0.7152, 0.0722));
    c = max(mix(float3(l), c, F.grade.w), 0.0);
    c = aces(c);
    c = clamp((c - 0.5) * F.misc.x + 0.5, 0.0, 1.0);
    c = pow(c, float3(1.0 / 2.2));
    float2 q = in.uv - 0.5;
    c *= 1.0 - dot(q, q) * 0.35;
    return float4(c, 1.0);
}

struct UiVertex { float2 pos; float2 uv; float4 color; float4 shape; };
struct UOut { float4 pos [[position]]; float2 uv; float4 col; float4 shape; };
vertex UOut uiVS(const device UiVertex* v [[buffer(0)]], constant float2& size [[buffer(1)]], uint i [[vertex_id]]) {
    UOut o; o.pos = float4(v[i].pos / size * float2(2, -2) + float2(-1, 1), 0, 1); o.uv = v[i].uv; o.col = v[i].color; o.shape = v[i].shape; return o;
}
fragment float4 uiFS(UOut in [[stage_in]], texture2d<float> font [[texture(0)]], texture2d<float> art [[texture(1)]]) {
    float4 s = in.shape;
    if (s.x == -1) return float4(in.col.rgb, in.col.a * font.sample(clampS, in.uv).r);
    if (s.x == -2) { float4 c = art.sample(clampS, in.uv); return float4(c.rgb / max(c.a, 1e-3) * in.col.rgb, c.a * in.col.a); }
    if (s.x <= -3) return in.col;
    float px = max(fwidth(in.uv.x), 1e-4);
    float2 q = abs(in.uv) - s.xy + s.z; float d = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - s.z, a;
    if (s.w < 0) { a = smoothstep(0.0, 1.0, saturate(d / (s.w * 2))); } else { a = saturate(0.5 - d / px); if (s.w > 0) a *= saturate(0.5 + (d + s.w) / px); }
    return float4(in.col.rgb, in.col.a * a);
}
fragment float4 copyFS(FOut in [[stage_in]], texture2d<float> pic [[texture(0)]]) { return pic.sample(clampS, in.uv); }
