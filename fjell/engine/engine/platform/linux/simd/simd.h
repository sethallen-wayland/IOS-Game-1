#pragma once
// Linux stand-in for the parts of Apple's <simd/simd.h> that Fjell uses. The vector types are clang's
// ext_vector_type, the same types Apple's header is built on, so sizes, alignment and swizzles match the Mac.
#include <cmath>
#include <cstdint>
#include <algorithm>

typedef float simd_float2 __attribute__((ext_vector_type(2)));
typedef float simd_float3 __attribute__((ext_vector_type(3)));
typedef float simd_float4 __attribute__((ext_vector_type(4)));
typedef int simd_int2 __attribute__((ext_vector_type(2)));
typedef int simd_int3 __attribute__((ext_vector_type(3)));
typedef int simd_int4 __attribute__((ext_vector_type(4)));
typedef unsigned simd_uint2 __attribute__((ext_vector_type(2)));
typedef unsigned simd_uint3 __attribute__((ext_vector_type(3)));
typedef unsigned simd_uint4 __attribute__((ext_vector_type(4)));
typedef unsigned short simd_ushort2 __attribute__((ext_vector_type(2)));
typedef unsigned short simd_ushort4 __attribute__((ext_vector_type(4)));
typedef unsigned char simd_uchar4 __attribute__((ext_vector_type(4)));
typedef short simd_short2 __attribute__((ext_vector_type(2)));
typedef short simd_short4 __attribute__((ext_vector_type(4)));
typedef unsigned short simd_half_bits;

struct simd_float2x2 { simd_float2 columns[2]; };
struct simd_float3x3 { simd_float3 columns[3]; };
struct simd_float4x4 { simd_float4 columns[4]; };
struct simd_quatf { simd_float4 vector; };

static const simd_float3x3 matrix_identity_float3x3 = {{{1, 0, 0}, {0, 1, 0}, {0, 0, 1}}};
static const simd_float4x4 matrix_identity_float4x4 = {{{1, 0, 0, 0}, {0, 1, 0, 0}, {0, 0, 1, 0}, {0, 0, 0, 1}}};

namespace simd_detail {
inline float dot3(simd_float3 a, simd_float3 b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
inline simd_float3 cross3(simd_float3 a, simd_float3 b) { return simd_float3{a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x}; }
}

// make
inline simd_float2 simd_make_float2(float x, float y) { return simd_float2{x, y}; }
inline simd_float2 simd_make_float2(simd_float3 v) { return v.xy; }
inline simd_float2 simd_make_float2(simd_float4 v) { return v.xy; }
inline simd_float3 simd_make_float3(float x, float y, float z) { return simd_float3{x, y, z}; }
inline simd_float3 simd_make_float3(simd_float2 v, float z) { return simd_float3{v.x, v.y, z}; }
inline simd_float3 simd_make_float3(simd_float4 v) { return v.xyz; }
inline simd_float4 simd_make_float4(float x, float y, float z, float w) { return simd_float4{x, y, z, w}; }
inline simd_float4 simd_make_float4(simd_float3 v, float w) { return simd_float4{v.x, v.y, v.z, w}; }
inline simd_float4 simd_make_float4(simd_float2 a, simd_float2 b) { return simd_float4{a.x, a.y, b.x, b.y}; }
inline simd_float4 simd_make_float4(simd_float2 a, float z, float w) { return simd_float4{a.x, a.y, z, w}; }

// matrices
inline simd_float3x3 simd_matrix(simd_float3 a, simd_float3 b, simd_float3 c) { return simd_float3x3{{a, b, c}}; }
inline simd_float4x4 simd_matrix(simd_float4 a, simd_float4 b, simd_float4 c, simd_float4 d) { return simd_float4x4{{a, b, c, d}}; }
inline simd_float4x4 simd_matrix_from_rows(simd_float4 a, simd_float4 b, simd_float4 c, simd_float4 d) {
    return simd_float4x4{{{a.x, b.x, c.x, d.x}, {a.y, b.y, c.y, d.y}, {a.z, b.z, c.z, d.z}, {a.w, b.w, c.w, d.w}}};
}
inline simd_float3x3 simd_matrix_from_rows(simd_float3 a, simd_float3 b, simd_float3 c) {
    return simd_float3x3{{{a.x, b.x, c.x}, {a.y, b.y, c.y}, {a.z, b.z, c.z}}};
}
inline simd_float4x4 simd_diagonal_matrix(simd_float4 d) { return simd_float4x4{{{d.x, 0, 0, 0}, {0, d.y, 0, 0}, {0, 0, d.z, 0}, {0, 0, 0, d.w}}}; }
inline simd_float3x3 simd_diagonal_matrix(simd_float3 d) { return simd_float3x3{{{d.x, 0, 0}, {0, d.y, 0}, {0, 0, d.z}}}; }
inline simd_float4 simd_mul(simd_float4x4 m, simd_float4 v) { return m.columns[0] * v.x + m.columns[1] * v.y + m.columns[2] * v.z + m.columns[3] * v.w; }
inline simd_float3 simd_mul(simd_float3x3 m, simd_float3 v) { return m.columns[0] * v.x + m.columns[1] * v.y + m.columns[2] * v.z; }
inline simd_float4 simd_mul(simd_float4 v, simd_float4x4 m) {
    return simd_float4{simd_detail::dot3(v.xyz, m.columns[0].xyz) + v.w * m.columns[0].w, simd_detail::dot3(v.xyz, m.columns[1].xyz) + v.w * m.columns[1].w,
                       simd_detail::dot3(v.xyz, m.columns[2].xyz) + v.w * m.columns[2].w, simd_detail::dot3(v.xyz, m.columns[3].xyz) + v.w * m.columns[3].w};
}
inline simd_float4x4 simd_mul(simd_float4x4 a, simd_float4x4 b) { simd_float4x4 r; for (int i = 0; i < 4; i++) r.columns[i] = simd_mul(a, b.columns[i]); return r; }
inline simd_float3x3 simd_mul(simd_float3x3 a, simd_float3x3 b) { simd_float3x3 r; for (int i = 0; i < 3; i++) r.columns[i] = simd_mul(a, b.columns[i]); return r; }
inline simd_float4x4 simd_transpose(simd_float4x4 m) { return simd_matrix_from_rows(m.columns[0], m.columns[1], m.columns[2], m.columns[3]); }
inline simd_float3x3 simd_transpose(simd_float3x3 m) { return simd_matrix_from_rows(m.columns[0], m.columns[1], m.columns[2]); }
inline float simd_determinant(simd_float3x3 m) { return simd_detail::dot3(m.columns[0], simd_detail::cross3(m.columns[1], m.columns[2])); }
inline float simd_determinant(simd_float4x4 m) {
    const float* a = reinterpret_cast<const float*>(&m); // column-major, 4 floats per column
    auto e = [&](int r, int c) { return a[c * 4 + r]; };
    float s0 = e(0,0)*e(1,1)-e(1,0)*e(0,1), s1 = e(0,0)*e(1,2)-e(1,0)*e(0,2), s2 = e(0,0)*e(1,3)-e(1,0)*e(0,3);
    float s3 = e(0,1)*e(1,2)-e(1,1)*e(0,2), s4 = e(0,1)*e(1,3)-e(1,1)*e(0,3), s5 = e(0,2)*e(1,3)-e(1,2)*e(0,3);
    float c5 = e(2,2)*e(3,3)-e(3,2)*e(2,3), c4 = e(2,1)*e(3,3)-e(3,1)*e(2,3), c3 = e(2,1)*e(3,2)-e(3,1)*e(2,2);
    float c2 = e(2,0)*e(3,3)-e(3,0)*e(2,3), c1 = e(2,0)*e(3,2)-e(3,0)*e(2,2), c0 = e(2,0)*e(3,1)-e(3,0)*e(2,1);
    return s0 * c5 - s1 * c4 + s2 * c3 + s3 * c2 - s4 * c1 + s5 * c0;
}
inline simd_float4x4 simd_inverse(simd_float4x4 m) {
    float a[16]; for (int c = 0; c < 4; c++) for (int r = 0; r < 4; r++) a[c * 4 + r] = m.columns[c][r];
    float inv[16];
    inv[0] = a[5]*a[10]*a[15]-a[5]*a[11]*a[14]-a[9]*a[6]*a[15]+a[9]*a[7]*a[14]+a[13]*a[6]*a[11]-a[13]*a[7]*a[10];
    inv[4] = -a[4]*a[10]*a[15]+a[4]*a[11]*a[14]+a[8]*a[6]*a[15]-a[8]*a[7]*a[14]-a[12]*a[6]*a[11]+a[12]*a[7]*a[10];
    inv[8] = a[4]*a[9]*a[15]-a[4]*a[11]*a[13]-a[8]*a[5]*a[15]+a[8]*a[7]*a[13]+a[12]*a[5]*a[11]-a[12]*a[7]*a[9];
    inv[12] = -a[4]*a[9]*a[14]+a[4]*a[10]*a[13]+a[8]*a[5]*a[14]-a[8]*a[6]*a[13]-a[12]*a[5]*a[10]+a[12]*a[6]*a[9];
    inv[1] = -a[1]*a[10]*a[15]+a[1]*a[11]*a[14]+a[9]*a[2]*a[15]-a[9]*a[3]*a[14]-a[13]*a[2]*a[11]+a[13]*a[3]*a[10];
    inv[5] = a[0]*a[10]*a[15]-a[0]*a[11]*a[14]-a[8]*a[2]*a[15]+a[8]*a[3]*a[14]+a[12]*a[2]*a[11]-a[12]*a[3]*a[10];
    inv[9] = -a[0]*a[9]*a[15]+a[0]*a[11]*a[13]+a[8]*a[1]*a[15]-a[8]*a[3]*a[13]-a[12]*a[1]*a[11]+a[12]*a[3]*a[9];
    inv[13] = a[0]*a[9]*a[14]-a[0]*a[10]*a[13]-a[8]*a[1]*a[14]+a[8]*a[2]*a[13]+a[12]*a[1]*a[10]-a[12]*a[2]*a[9];
    inv[2] = a[1]*a[6]*a[15]-a[1]*a[7]*a[14]-a[5]*a[2]*a[15]+a[5]*a[3]*a[14]+a[13]*a[2]*a[7]-a[13]*a[3]*a[6];
    inv[6] = -a[0]*a[6]*a[15]+a[0]*a[7]*a[14]+a[4]*a[2]*a[15]-a[4]*a[3]*a[14]-a[12]*a[2]*a[7]+a[12]*a[3]*a[6];
    inv[10] = a[0]*a[5]*a[15]-a[0]*a[7]*a[13]-a[4]*a[1]*a[15]+a[4]*a[3]*a[13]+a[12]*a[1]*a[7]-a[12]*a[3]*a[5];
    inv[14] = -a[0]*a[5]*a[14]+a[0]*a[6]*a[13]+a[4]*a[1]*a[14]-a[4]*a[2]*a[13]-a[12]*a[1]*a[6]+a[12]*a[2]*a[5];
    inv[3] = -a[1]*a[6]*a[11]+a[1]*a[7]*a[10]+a[5]*a[2]*a[11]-a[5]*a[3]*a[10]-a[9]*a[2]*a[7]+a[9]*a[3]*a[6];
    inv[7] = a[0]*a[6]*a[11]-a[0]*a[7]*a[10]-a[4]*a[2]*a[11]+a[4]*a[3]*a[10]+a[8]*a[2]*a[7]-a[8]*a[3]*a[6];
    inv[11] = -a[0]*a[5]*a[11]+a[0]*a[7]*a[9]+a[4]*a[1]*a[11]-a[4]*a[3]*a[9]-a[8]*a[1]*a[7]+a[8]*a[3]*a[5];
    inv[15] = a[0]*a[5]*a[10]-a[0]*a[6]*a[9]-a[4]*a[1]*a[10]+a[4]*a[2]*a[9]+a[8]*a[1]*a[6]-a[8]*a[2]*a[5];
    float det = a[0] * inv[0] + a[1] * inv[4] + a[2] * inv[8] + a[3] * inv[12];
    float k = det != 0 ? 1.f / det : 0.f; simd_float4x4 r;
    for (int c = 0; c < 4; c++) for (int rr = 0; rr < 4; rr++) r.columns[c][rr] = inv[c * 4 + rr] * k;
    return r;
}
inline simd_float3x3 simd_inverse(simd_float3x3 m) {
    simd_float3 a = m.columns[0], b = m.columns[1], c = m.columns[2];
    simd_float3 r0 = simd_detail::cross3(b, c), r1 = simd_detail::cross3(c, a), r2 = simd_detail::cross3(a, b);
    float det = simd_detail::dot3(a, r0), k = det != 0 ? 1.f / det : 0.f;
    return simd_matrix_from_rows(r0 * k, r1 * k, r2 * k);
}
inline bool simd_almost_equal_elements(simd_float4x4 a, simd_float4x4 b, float tol) {
    for (int c = 0; c < 4; c++) for (int r = 0; r < 4; r++) if (std::fabs(a.columns[c][r] - b.columns[c][r]) > tol) return false;
    return true;
}

// quaternions (x, y, z imaginary; w real)
inline simd_quatf simd_quaternion(float ix, float iy, float iz, float r) { return simd_quatf{simd_float4{ix, iy, iz, r}}; }
inline simd_quatf simd_quaternion(simd_float4 v) { return simd_quatf{v}; }
inline simd_quatf simd_quaternion(float angle, simd_float3 axis) {
    float l = std::sqrt(simd_detail::dot3(axis, axis)); simd_float3 u = l > 0 ? axis / l : simd_float3{0, 0, 1};
    float s = std::sin(angle * 0.5f); return simd_quatf{simd_float4{u.x * s, u.y * s, u.z * s, std::cos(angle * 0.5f)}};
}
inline float simd_length(simd_quatf q) { return std::sqrt(q.vector.x * q.vector.x + q.vector.y * q.vector.y + q.vector.z * q.vector.z + q.vector.w * q.vector.w); }
inline simd_quatf simd_normalize(simd_quatf q) { float l = simd_length(q); return simd_quatf{l > 0 ? q.vector / l : simd_float4{0, 0, 0, 1}}; }
inline simd_quatf operator*(simd_quatf a, simd_quatf b) {
    simd_float3 av = a.vector.xyz, bv = b.vector.xyz; float aw = a.vector.w, bw = b.vector.w;
    simd_float3 v = aw * bv + bw * av + simd_detail::cross3(av, bv);
    return simd_quatf{simd_float4{v.x, v.y, v.z, aw * bw - simd_detail::dot3(av, bv)}};
}
inline simd_quatf simd_mul(simd_quatf a, simd_quatf b) { return a * b; }
inline simd_quatf operator+(simd_quatf a, simd_quatf b) { return simd_quatf{a.vector + b.vector}; }
inline simd_quatf operator-(simd_quatf a, simd_quatf b) { return simd_quatf{a.vector - b.vector}; }
inline simd_quatf operator-(simd_quatf a) { return simd_quatf{-a.vector}; }
inline simd_quatf operator*(simd_quatf a, float s) { return simd_quatf{a.vector * s}; }
inline simd_quatf operator*(float s, simd_quatf a) { return simd_quatf{a.vector * s}; }
inline simd_quatf simd_conjugate(simd_quatf q) { return simd_quatf{simd_float4{-q.vector.x, -q.vector.y, -q.vector.z, q.vector.w}}; }
inline simd_quatf simd_inverse(simd_quatf q) { float n = simd_length(q); n *= n; simd_quatf c = simd_conjugate(q); return simd_quatf{n > 0 ? c.vector / n : c.vector}; }
inline simd_float3 simd_act(simd_quatf q, simd_float3 v) {
    simd_float3 u = q.vector.xyz; float s = q.vector.w;
    return 2.f * simd_detail::dot3(u, v) * u + (s * s - simd_detail::dot3(u, u)) * v + 2.f * s * simd_detail::cross3(u, v);
}
inline simd_float3 simd_imag(simd_quatf q) { return q.vector.xyz; }
inline float simd_real(simd_quatf q) { return q.vector.w; }
inline float simd_angle(simd_quatf q) { float l = std::sqrt(simd_detail::dot3(q.vector.xyz, q.vector.xyz)); return 2.f * std::atan2(l, q.vector.w); }
inline simd_float3 simd_axis(simd_quatf q) { simd_float3 v = q.vector.xyz; float l = std::sqrt(simd_detail::dot3(v, v)); return l > 0 ? v / l : simd_float3{1, 0, 0}; }
inline simd_float3x3 simd_matrix3x3(simd_quatf q) {
    float x = q.vector.x, y = q.vector.y, z = q.vector.z, w = q.vector.w;
    return simd_float3x3{{{1 - 2 * (y * y + z * z), 2 * (x * y + z * w), 2 * (x * z - y * w)},
                          {2 * (x * y - z * w), 1 - 2 * (x * x + z * z), 2 * (y * z + x * w)},
                          {2 * (x * z + y * w), 2 * (y * z - x * w), 1 - 2 * (x * x + y * y)}}};
}
inline simd_float4x4 simd_matrix4x4(simd_quatf q) {
    simd_float3x3 m = simd_matrix3x3(q);
    return simd_float4x4{{simd_make_float4(m.columns[0], 0), simd_make_float4(m.columns[1], 0), simd_make_float4(m.columns[2], 0), simd_float4{0, 0, 0, 1}}};
}
inline simd_quatf simd_quaternion(simd_float3x3 m) {
    simd_float3 X = m.columns[0], Y = m.columns[1], Z = m.columns[2];
    float t = X.x + Y.y + Z.z;
    if (t >= 0) { float r = 2 * std::sqrt(1 + t), k = 1 / r; return simd_quaternion((Y.z - Z.y) * k, (Z.x - X.z) * k, (X.y - Y.x) * k, r / 4); }
    if (X.x >= Y.y && X.x >= Z.z) { float r = 2 * std::sqrt(1 - Y.y - Z.z + X.x), k = 1 / r; return simd_quaternion(r / 4, (X.y + Y.x) * k, (Z.x + X.z) * k, (Y.z - Z.y) * k); }
    if (Y.y >= Z.z) { float r = 2 * std::sqrt(1 - X.x - Z.z + Y.y), k = 1 / r; return simd_quaternion((X.y + Y.x) * k, r / 4, (Y.z + Z.y) * k, (Z.x - X.z) * k); }
    float r = 2 * std::sqrt(1 - X.x - Y.y + Z.z), k = 1 / r; return simd_quaternion((Z.x + X.z) * k, (Y.z + Z.y) * k, r / 4, (X.y - Y.x) * k);
}
inline simd_quatf simd_quaternion(simd_float4x4 m) { return simd_quaternion(simd_matrix(m.columns[0].xyz, m.columns[1].xyz, m.columns[2].xyz)); }
// The turn that takes unit vector `from` to unit vector `to`.
inline simd_quatf simd_quaternion(simd_float3 from, simd_float3 to) {
    float d = simd_detail::dot3(from, to);
    if (d >= 1 - 1e-6f) return simd_quaternion(0.f, 0.f, 0.f, 1.f);
    if (d <= -1 + 1e-6f) {
        simd_float3 a = std::fabs(from.x) < 0.9f ? simd_float3{1, 0, 0} : simd_float3{0, 1, 0};
        simd_float3 ax = simd_detail::cross3(from, a); return simd_quaternion(float(M_PI), ax);
    }
    simd_float3 c = simd_detail::cross3(from, to); float s = std::sqrt((1 + d) * 2);
    return simd_quaternion(c.x / s, c.y / s, c.z / s, s / 2);
}
inline simd_quatf simd_slerp(simd_quatf a, simd_quatf b, float t) {
    float d = a.vector.x * b.vector.x + a.vector.y * b.vector.y + a.vector.z * b.vector.z + a.vector.w * b.vector.w;
    simd_float4 bv = b.vector; if (d < 0) { d = -d; bv = -bv; }
    if (d > 0.9995f) { simd_float4 r = a.vector + (bv - a.vector) * t; return simd_normalize(simd_quatf{r}); }
    float th = std::acos(d), s = std::sin(th);
    return simd_quatf{a.vector * (std::sin((1 - t) * th) / s) + bv * (std::sin(t * th) / s)};
}
inline simd_quatf simd_slerp_longest(simd_quatf a, simd_quatf b, float t) { return simd_slerp(a, b, t); }

inline simd_float3 simd_normalize(simd_float3 v) { float l = std::sqrt(simd_detail::dot3(v, v)); return l > 0 ? v / l : v; }
inline simd_float4 simd_normalize(simd_float4 v) { float l = std::sqrt(v.x * v.x + v.y * v.y + v.z * v.z + v.w * v.w); return l > 0 ? v / l : v; }
inline simd_float2 simd_normalize(simd_float2 v) { float l = std::sqrt(v.x * v.x + v.y * v.y); return l > 0 ? v / l : v; }

namespace simd {
typedef ::simd_float2 float2; typedef ::simd_float3 float3; typedef ::simd_float4 float4;
typedef ::simd_int2 int2; typedef ::simd_int3 int3; typedef ::simd_int4 int4;
typedef ::simd_uint2 uint2; typedef ::simd_uint3 uint3; typedef ::simd_uint4 uint4;
typedef ::simd_uchar4 uchar4; typedef ::simd_ushort2 ushort2; typedef ::simd_ushort4 ushort4;
typedef ::simd_short2 short2; typedef ::simd_short4 short4;
typedef ::simd_quatf quatf;
struct float3x3 : ::simd_float3x3 {
    float3x3() : ::simd_float3x3{{{1, 0, 0}, {0, 1, 0}, {0, 0, 1}}} {}
    float3x3(const ::simd_float3x3& m) : ::simd_float3x3(m) {}
    float3x3(float3 a, float3 b, float3 c) : ::simd_float3x3{{a, b, c}} {}
    float3& operator[](int i) { return columns[i]; }
    const float3& operator[](int i) const { return columns[i]; }
};
struct float4x4 : ::simd_float4x4 {
    float4x4() : ::simd_float4x4{{{1, 0, 0, 0}, {0, 1, 0, 0}, {0, 0, 1, 0}, {0, 0, 0, 1}}} {}
    float4x4(const ::simd_float4x4& m) : ::simd_float4x4(m) {}
    explicit float4x4(float d) : ::simd_float4x4{{{d, 0, 0, 0}, {0, d, 0, 0}, {0, 0, d, 0}, {0, 0, 0, d}}} {}
    float4x4(float4 a, float4 b, float4 c, float4 d) : ::simd_float4x4{{a, b, c, d}} {}
    explicit float4x4(::simd_quatf q) : ::simd_float4x4(simd_matrix4x4(q)) {}
    float4& operator[](int i) { return columns[i]; }
    const float4& operator[](int i) const { return columns[i]; }
};
#define FJ_SIMD_F(name, expr1) \
    inline float name(float x) { return expr1(x); } \
    inline float2 name(float2 v) { return float2{expr1(v.x), expr1(v.y)}; } \
    inline float3 name(float3 v) { return float3{expr1(v.x), expr1(v.y), expr1(v.z)}; } \
    inline float4 name(float4 v) { return float4{expr1(v.x), expr1(v.y), expr1(v.z), expr1(v.w)}; }
FJ_SIMD_F(abs, std::fabs) FJ_SIMD_F(floor, std::floor) FJ_SIMD_F(ceil, std::ceil) FJ_SIMD_F(exp, std::exp) FJ_SIMD_F(sqrt, std::sqrt)
FJ_SIMD_F(round, std::round) FJ_SIMD_F(trunc, std::trunc) FJ_SIMD_F(log, std::log) FJ_SIMD_F(sin, std::sin) FJ_SIMD_F(cos, std::cos)
#undef FJ_SIMD_F
inline float fract(float x) { return x - std::floor(x); }
inline float2 fract(float2 v) { return v - floor(v); }
inline float3 fract(float3 v) { return v - floor(v); }
inline float4 fract(float4 v) { return v - floor(v); }
inline float dot(float2 a, float2 b) { return a.x * b.x + a.y * b.y; }
inline float dot(float3 a, float3 b) { return simd_detail::dot3(a, b); }
inline float dot(float4 a, float4 b) { return a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w; }
inline float3 cross(float3 a, float3 b) { return simd_detail::cross3(a, b); }
inline float length_squared(float2 v) { return dot(v, v); }
inline float length_squared(float3 v) { return dot(v, v); }
inline float length_squared(float4 v) { return dot(v, v); }
inline float length(float2 v) { return std::sqrt(dot(v, v)); }
inline float length(float3 v) { return std::sqrt(dot(v, v)); }
inline float length(float4 v) { return std::sqrt(dot(v, v)); }
inline float distance(float2 a, float2 b) { return length(a - b); }
inline float distance(float3 a, float3 b) { return length(a - b); }
inline float distance_squared(float3 a, float3 b) { return length_squared(a - b); }
inline float2 normalize(float2 v) { return v / length(v); }
inline float3 normalize(float3 v) { return v / length(v); }
inline float4 normalize(float4 v) { return v / length(v); }
inline float min(float a, float b) { return std::fmin(a, b); }
inline float max(float a, float b) { return std::fmax(a, b); }
inline float2 min(float2 a, float2 b) { return float2{std::fmin(a.x, b.x), std::fmin(a.y, b.y)}; }
inline float3 min(float3 a, float3 b) { return float3{std::fmin(a.x, b.x), std::fmin(a.y, b.y), std::fmin(a.z, b.z)}; }
inline float4 min(float4 a, float4 b) { return float4{std::fmin(a.x, b.x), std::fmin(a.y, b.y), std::fmin(a.z, b.z), std::fmin(a.w, b.w)}; }
inline float2 max(float2 a, float2 b) { return float2{std::fmax(a.x, b.x), std::fmax(a.y, b.y)}; }
inline float3 max(float3 a, float3 b) { return float3{std::fmax(a.x, b.x), std::fmax(a.y, b.y), std::fmax(a.z, b.z)}; }
inline float4 max(float4 a, float4 b) { return float4{std::fmax(a.x, b.x), std::fmax(a.y, b.y), std::fmax(a.z, b.z), std::fmax(a.w, b.w)}; }
inline int2 min(int2 a, int2 b) { return int2{std::min(a.x, b.x), std::min(a.y, b.y)}; }
inline int2 max(int2 a, int2 b) { return int2{std::max(a.x, b.x), std::max(a.y, b.y)}; }
inline float clamp(float x, float a, float b) { return min(max(x, a), b); }
inline float2 clamp(float2 x, float2 a, float2 b) { return min(max(x, a), b); }
inline float3 clamp(float3 x, float3 a, float3 b) { return min(max(x, a), b); }
inline float4 clamp(float4 x, float4 a, float4 b) { return min(max(x, a), b); }
inline float2 clamp(float2 x, float a, float b) { return min(max(x, float2(a)), float2(b)); }
inline float3 clamp(float3 x, float a, float b) { return min(max(x, float3(a)), float3(b)); }
inline float4 clamp(float4 x, float a, float b) { return min(max(x, float4(a)), float4(b)); }
inline float mix(float a, float b, float t) { return a + (b - a) * t; }
inline float2 mix(float2 a, float2 b, float t) { return a + (b - a) * t; }
inline float3 mix(float3 a, float3 b, float t) { return a + (b - a) * t; }
inline float4 mix(float4 a, float4 b, float t) { return a + (b - a) * t; }
inline float2 mix(float2 a, float2 b, float2 t) { return a + (b - a) * t; }
inline float3 mix(float3 a, float3 b, float3 t) { return a + (b - a) * t; }
inline float4 mix(float4 a, float4 b, float4 t) { return a + (b - a) * t; }
inline float reduce_max(float2 v) { return std::fmax(v.x, v.y); }
inline float reduce_max(float3 v) { return std::fmax(v.x, std::fmax(v.y, v.z)); }
inline float reduce_max(float4 v) { return std::fmax(std::fmax(v.x, v.y), std::fmax(v.z, v.w)); }
inline float reduce_min(float2 v) { return std::fmin(v.x, v.y); }
inline float reduce_min(float3 v) { return std::fmin(v.x, std::fmin(v.y, v.z)); }
inline float reduce_min(float4 v) { return std::fmin(std::fmin(v.x, v.y), std::fmin(v.z, v.w)); }
inline float reduce_add(float2 v) { return v.x + v.y; }
inline float reduce_add(float3 v) { return v.x + v.y + v.z; }
inline float reduce_add(float4 v) { return v.x + v.y + v.z + v.w; }
template <class V> inline bool all(V v) { for (int i = 0; i < int(sizeof(V) / sizeof(v[0])); i++) { if (i >= 4) break; if (!v[i]) return false; } return true; }
template <class V> inline bool any(V v) { for (int i = 0; i < int(sizeof(V) / sizeof(v[0])); i++) { if (i >= 4) break; if (v[i]) return true; } return false; }
inline float4x4 inverse(const float4x4& m) { return simd_inverse(m); }
inline float4x4 transpose(const float4x4& m) { return simd_transpose(m); }
inline quatf normalize(quatf q) { return simd_normalize(q); }
inline float3 act(quatf q, float3 v) { return simd_act(q, v); }
inline quatf slerp(quatf a, quatf b, float t) { return simd_slerp(a, b, t); }
}  // namespace simd
inline simd::float4x4 operator*(const simd::float4x4& a, const simd::float4x4& b) { return simd_mul(a, b); }
inline simd_float4 operator*(const simd::float4x4& a, simd_float4 v) { return simd_mul(a, v); }
inline simd::float3x3 operator*(const simd::float3x3& a, const simd::float3x3& b) { return simd_mul(a, b); }
inline simd_float3 operator*(const simd::float3x3& a, simd_float3 v) { return simd_mul(a, v); }
inline bool operator==(const simd_float4x4& a, const simd_float4x4& b) { return simd_almost_equal_elements(a, b, 0); }
