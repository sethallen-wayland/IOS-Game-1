// What both backends of the board share: the camera's matrices and the light's view.
#include "board.h"
#include <cmath>

namespace board {

float4x4 lookAt(float3 eye, float3 at, float3 up) {
    float3 f = simd::normalize(at - eye), s = simd::normalize(simd::cross(f, up)), u = simd::cross(s, f);
    return simd_matrix(simd_make_float4(s.x, u.x, -f.x, 0), simd_make_float4(s.y, u.y, -f.y, 0), simd_make_float4(s.z, u.z, -f.z, 0),
                       simd_make_float4(-simd::dot(s, eye), -simd::dot(u, eye), simd::dot(f, eye), 1));
}

float4x4 Camera::view() const {
    float3 f = simd::normalize(at - eye), u = up;
    if (std::fabs(simd::dot(f, simd::normalize(u))) > 0.999f) u = float3{0, 0, -1};
    return lookAt(eye, at, u);
}

// Reversed depth: 1 at the near plane, 0 at the far one, so that distant land keeps its precision.
float4x4 Camera::proj(float aspect) const {
    float f = 1.0f / std::tan(fovY * 0.5f), n = nearZ, fr = farZ;
    return simd_matrix(simd_make_float4(f / aspect, 0, 0, 0), simd_make_float4(0, f, 0, 0), simd_make_float4(0, 0, n / (fr - n), -1),
                       simd_make_float4(0, 0, fr * n / (fr - n), 0));
}

// The sun's view of a square `reach` metres across around `at`, depth 0 nearest the sun.
float4x4 sunView(float3 sun, float3 at, float reach, int mapSize) {
    float3 s = simd::normalize(sun);
    float3 up = std::fabs(s.y) > 0.99f ? float3{0, 0, -1} : float3{0, 1, 0};
    float4x4 v = lookAt(at + s * reach * 2, at, up);
    float r = reach, nz = 0, fz = reach * 4;
    float4x4 o = simd_matrix(simd_make_float4(1 / r, 0, 0, 0), simd_make_float4(0, 1 / r, 0, 0), simd_make_float4(0, 0, -1 / (fz - nz), 0),
                             simd_make_float4(0, 0, -nz / (fz - nz), 1));
    float4x4 m = simd_mul(o, v);
    // Step the world's origin in whole texels, so shadows do not crawl as the camera moves.
    float4 p = simd_mul(m, simd_make_float4(0, 0, 0, 1));
    float half = float(mapSize) / 2;
    float sx = std::round(p.x * half) / half - p.x, sy = std::round(p.y * half) / half - p.y;
    m.columns[3].x += sx; m.columns[3].y += sy;
    return m;
}

}  // namespace board
