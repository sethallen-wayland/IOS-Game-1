#version 450
#include "frame.glsl"
layout(location = 0) in vec3 pos;
layout(location = 1) in vec3 normal;
layout(location = 2) in vec2 uv;
layout(location = 3) in vec4 rgba;
layout(location = 4) in float glow;
layout(location = 0) out vec3 wPos;
layout(location = 1) out vec3 wNrm;
layout(location = 2) out vec2 vUv;
layout(location = 3) out vec4 vCol;
layout(location = 4) out float vGlow;
void main() {
    Copy c = copies[gl_InstanceIndex];
    vec4 w = c.place * vec4(pos, 1.0);
    wPos = w.xyz;
    wNrm = normalize(mat3(c.place) * normal);
    vUv = uv;
    vec3 lin = pow(rgba.rgb, vec3(2.2));
    vCol = vec4(lin * c.tint.rgb, rgba.a * c.tint.a);
    vGlow = glow;
    gl_Position = F.viewProj * w;
}
