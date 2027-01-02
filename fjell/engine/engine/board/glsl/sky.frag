#version 450
#include "frame.glsl"
layout(location = 0) in vec2 vUv;
layout(location = 0) out vec4 outColor;
void main() {
    vec4 p = F.invViewProj * vec4(vUv * 2.0 - 1.0, 0.0, 1.0);
    vec3 dir = normalize(p.xyz / p.w - F.eye.xyz);
    vec3 c = skyColor(dir);
    if (dir.y < -0.01) { vec3 hit = F.eye.xyz + dir * ((0.05 - F.eye.y) / dir.y); c = cloudAt(hit.xz, F.eye.w); }   // below the board: the cloud sea
    outColor = vec4(c, 1.0);
}
