#version 450
// The same shapes as uiFS in engine/shaders/post.metal.
layout(set = 0, binding = 1) uniform sampler2D font;
layout(set = 0, binding = 2) uniform sampler2D art;
layout(location = 0) in vec2 vUv;
layout(location = 1) in vec4 vCol;
layout(location = 2) in vec4 vShape;
layout(location = 0) out vec4 outColor;
void main() {
    vec4 s = vShape;
    if (s.x == -1.0) { outColor = vec4(vCol.rgb, vCol.a * texture(font, vUv).r); return; }
    if (s.x == -2.0) { vec4 c = texture(art, vUv); outColor = vec4(c.rgb / max(c.a, 1e-3) * vCol.rgb, c.a * vCol.a); return; }
    if (s.x <= -3.0) { outColor = vCol; return; }
    float px = max(fwidth(vUv.x), 1e-4);
    vec2 q = abs(vUv) - s.xy + s.z;
    float d = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - s.z, a;
    if (s.w < 0.0) a = smoothstep(0.0, 1.0, clamp(d / (s.w * 2.0), 0.0, 1.0));
    else { a = clamp(0.5 - d / px, 0.0, 1.0); if (s.w > 0.0) a *= clamp(0.5 + (d + s.w) / px, 0.0, 1.0); }
    outColor = vec4(vCol.rgb, vCol.a * a);
}
