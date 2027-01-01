#version 450
#include "frame.glsl"
layout(location = 0) in vec3 pos;
layout(location = 2) in vec2 uv;
layout(location = 0) out vec2 vUv;
void main() {
    vUv = uv;
    gl_Position = F.shadowMat * (copies[gl_InstanceIndex].place * vec4(pos, 1.0));
}
