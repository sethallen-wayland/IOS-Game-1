#version 450
#include "frame.glsl"
layout(location = 0) in vec2 vUv;
void main() {
    if (D.surface == 3u && texture(picture, vUv).a < 0.5) discard;
}
