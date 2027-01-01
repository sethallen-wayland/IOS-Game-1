#version 450
#include "frame.glsl"
layout(location = 0) in vec2 vUv;
layout(location = 0) out vec4 outColor;
void main() {
    vec4 p = F.invViewProj * vec4(vUv * 2.0 - 1.0, 0.0, 1.0);
    vec3 dir = normalize(p.xyz / p.w - F.eye.xyz);
    outColor = vec4(skyColor(dir), 1.0);
}
