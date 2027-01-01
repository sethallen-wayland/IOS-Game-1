#version 450
struct UiVertex { vec2 pos; vec2 uv; vec4 color; vec4 shape; };
layout(set = 0, binding = 0, std430) readonly buffer Verts { UiVertex v[]; };
layout(push_constant) uniform Size { vec2 size; } S;
layout(location = 0) out vec2 vUv;
layout(location = 1) out vec4 vCol;
layout(location = 2) out vec4 vShape;
void main() {
    UiVertex u = v[gl_VertexIndex];
    gl_Position = vec4(u.pos / S.size * 2.0 - 1.0, 0.0, 1.0);
    vUv = u.uv; vCol = u.color; vShape = u.shape;
}
