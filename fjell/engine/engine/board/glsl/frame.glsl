// What every board shader knows about the picture being drawn. Mirrors FrameData in board_vk.cpp.
layout(set = 0, binding = 0, std140) uniform Frame {
    mat4 viewProj, shadowMat, invViewProj;
    vec4 eye;        // xyz, w: seconds
    vec4 sun;        // towards the sun, w: exposure
    vec4 sunColor;   // w: shadow texel size
    vec4 sky, ground;
    vec4 fog;        // rgb, w: start
    vec4 fogEnd;     // x: end
    vec4 horizon, zenith;
    vec4 veilRect;   // origin x, z, 1/size x, 1/size z
    vec4 grade;      // rgb, w: saturation
    vec4 misc;       // x: contrast, y: veil on, z: 1/width, w: 1/height
} F;
struct Copy { mat4 place; vec4 tint; };
layout(set = 0, binding = 1, std430) readonly buffer Copies { Copy copies[]; };
layout(set = 0, binding = 2) uniform sampler2DShadow shadowMap;
layout(set = 0, binding = 3) uniform sampler2D veil;
layout(set = 1, binding = 0) uniform sampler2D picture;
layout(push_constant) uniform Draw { uint surface; float rough, metal; float pad; } D;

vec3 skyColor(vec3 dir) {
    float up = clamp(dir.y, -0.2, 1.0);
    vec3 c = mix(F.horizon.rgb, F.zenith.rgb, pow(max(up, 0.0), 0.55));
    c = mix(c, F.ground.rgb * 0.8, smoothstep(0.0, -0.2, up));
    float s = max(dot(dir, F.sun.xyz), 0.0);
    c += F.sunColor.rgb * (pow(s, 900.0) * 6.0 + pow(s, 12.0) * 0.08);
    return c;
}

float hash2(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float vnoise(vec2 p) {
    vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash2(i), hash2(i + vec2(1, 0)), f.x), mix(hash2(i + vec2(0, 1)), hash2(i + vec2(1, 1)), f.x), f.y);
}
// Land never seen: a slow sea of cloud, lit from above, that hides the shapes beneath it.
vec3 cloudAt(vec2 p, float t) {
    vec2 q = p * 0.11 + vec2(t * 0.012, t * 0.007);
    float n = vnoise(q) * 0.5 + vnoise(q * 2.1 + 3.7) * 0.28 + vnoise(q * 4.3 - 1.3) * 0.14 + vnoise(q * 8.9 + 7.1) * 0.08;
    return mix(vec3(0.11, 0.13, 0.17), vec3(0.42, 0.45, 0.52), smoothstep(0.25, 0.85, n));
}
