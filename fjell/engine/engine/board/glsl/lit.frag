#version 450
#include "frame.glsl"
layout(location = 0) in vec3 wPos;
layout(location = 1) in vec3 wNrm;
layout(location = 2) in vec2 vUv;
layout(location = 3) in vec4 vCol;
layout(location = 4) in float vGlow;
layout(location = 0) out vec4 outColor;

float shadowAt(vec3 p, vec3 n) {
    vec4 s = F.shadowMat * vec4(p + n * 0.05, 1.0);
    s.xyz /= s.w;
    vec2 uv = s.xy * 0.5 + 0.5;
    if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0) return 1.0;
    float t = F.sunColor.w, sum = 0.0;
    for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) sum += texture(shadowMap, vec3(uv + vec2(x, y) * t, s.z - 0.0015));
    return sum / 9.0;
}
float waveHeight(vec2 p, float t) {
    return sin(p.x * 0.9 + t * 1.3) * 0.5 + sin(p.y * 1.3 - t * 1.1) * 0.35 + sin((p.x + p.y) * 2.3 + t * 2.1) * 0.15;
}
void main() {
    vec4 tex = texture(picture, vUv);
    if (D.surface == 3u && tex.a < 0.5) discard;
    vec3 base = vCol.rgb * pow(tex.rgb, vec3(2.2));
    float alpha = vCol.a * (D.surface == 3u ? 1.0 : tex.a);
    vec3 V = normalize(F.eye.xyz - wPos);
    vec3 N = normalize(wNrm);
    if (!gl_FrontFacing && D.surface == 3u) N = -N;
    vec3 c;
    if (D.surface == 2u) {
        c = base;
    } else {
        float rough = D.rough;
        if (D.surface == 1u) {
            float t = F.eye.w, e = 0.15;
            vec2 q = wPos.xz;
            float h = waveHeight(q, t);
            N = normalize(vec3(-(waveHeight(q + vec2(e, 0), t) - h) / e * 0.12, 1.0, -(waveHeight(q + vec2(0, e), t) - h) / e * 0.12));
            rough = 0.08;
        }
        vec3 L = F.sun.xyz;
        float sh = shadowAt(wPos, N);
        { vec2 cq = wPos.xz * 0.045 + vec2(F.eye.w * 0.018, F.eye.w * 0.011);   // shadows of passing clouds drifting over the land
          sh *= 1.0 - 0.32 * smoothstep(0.52, 0.78, vnoise(cq) * 0.65 + vnoise(cq * 2.3 + 5.1) * 0.35); }
        float nl = max(dot(N, L), 0.0);
        vec3 H = normalize(L + V);
        float a = rough * rough, nh = max(dot(N, H), 0.0), d = nh * nh * (a * a - 1.0) + 1.0;
        float spec = a * a / (3.14159 * d * d + 1e-4) * 0.25;
        vec3 f0 = mix(vec3(0.04), base, D.metal);
        float fres = pow(1.0 - max(dot(N, V), 0.0), 5.0);
        vec3 F0 = f0 + (1.0 - f0) * fres;
        vec3 diffuse = base * (1.0 - D.metal);
        vec3 amb = mix(F.ground.rgb, F.sky.rgb, N.y * 0.5 + 0.5);
        c = diffuse * (amb + F.sunColor.rgb * nl * sh) + F.sunColor.rgb * spec * F0 * nl * sh;
        if (D.surface == 1u) {
            vec3 R = reflect(-V, N);
            c = mix(c, skyColor(R), clamp(0.15 + fres * 0.85, 0.0, 1.0));
            alpha = max(alpha, 0.75 + fres * 0.25);
        }
    }
    c += vCol.rgb * vGlow * 2.0;
    if (F.misc.y > 0.5) {
        vec2 vu = (wPos.xz - F.veilRect.xy) * F.veilRect.zw;
        vec2 seen = texture(veil, vu).rg;
        float grey = dot(c, vec3(0.2126, 0.7152, 0.0722));
        c = mix(mix(vec3(grey) * vec3(0.36, 0.39, 0.46), c * 0.42, 0.3), c, seen.r);   // land seen before but not now: dim and cool, a little of its colour left
        c = mix(cloudAt(wPos.xz, F.eye.w), c, smoothstep(0.0, 0.55, seen.g));
    }
    float dist = length(F.eye.xyz - wPos);
    float fog = clamp((dist - F.fog.w) / max(F.fogEnd.x - F.fog.w, 1.0), 0.0, 1.0);
    c = mix(c, F.fog.rgb, fog * fog);
    outColor = vec4(c, alpha);
}
