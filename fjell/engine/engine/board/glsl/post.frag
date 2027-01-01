#version 450
#include "frame.glsl"
layout(set = 1, binding = 0) uniform sampler2D scene;
layout(location = 0) in vec2 vUv;
layout(location = 0) out vec4 outColor;
vec3 aces(vec3 x) { return clamp(x * (2.51 * x + 0.03) / (x * (2.43 * x + 0.59) + 0.14), 0.0, 1.0); }
void main() {
    vec3 c = texture(scene, vUv).rgb * F.sun.w;
    c *= F.grade.rgb;
    float l = dot(c, vec3(0.2126, 0.7152, 0.0722));
    c = max(mix(vec3(l), c, F.grade.w), 0.0);
    c = aces(c);
    c = clamp((c - 0.5) * F.misc.x + 0.5, 0.0, 1.0);
    c = pow(c, vec3(1.0 / 2.2));
    vec2 q = vUv - 0.5;
    c *= 1.0 - dot(q, q) * 0.35;
    outColor = vec4(c, 1.0);
}
