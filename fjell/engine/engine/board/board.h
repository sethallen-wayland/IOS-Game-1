#pragma once
// The board: a lit, shadowed scene of meshes seen from above, for strategy games played on a map.
// It knows nothing about any game. A game gives it meshes and pictures once, then each frame the copies of
// them to stand in the world, the camera and the light, and the flat layer of words and panels over it.
// Two backends draw it: Metal on the Mac (board.mm) and Vulkan elsewhere (board_vk.cpp).
#include <cstdint>
#include <memory>
#include <string>
#include <vector>
#include <simd/simd.h>
#include "../render/uiframe.h"

namespace board {
using simd::float2;
using simd::float3;
using simd::float4;
using simd::float4x4;

// 48 bytes. Colour multiplies the mesh's picture; `glow` is light of its own (0 none, 1 as bright as the colour).
struct Vertex {
    float3 pos;        // 16 bytes with padding
    float3 normal;     // 16
    float2 uv;         // 8
    uint32_t rgba;     // 0xAABBGGRR, sRGB
    float glow = 0;
};
static_assert(sizeof(Vertex) == 48, "board::Vertex is shared with the shaders");

enum Surface : uint32_t {
    Solid = 0,      // lit, casts and takes shadow
    Water = 1,      // lit, moving waves, reflects the sky; takes shadow, casts none
    Unlit = 2,      // its own colour, no shadow: marks, rings, highlights
    Cutout = 3,     // as Solid, but texels with alpha under one half are holes (leaves, banners)
};
struct MeshData {
    std::vector<Vertex> verts;
    std::vector<uint32_t> index;
    int picture = -1;               // from addPicture, or -1 for plain white
    Surface surface = Solid;
    float rough = 0.8f, metal = 0.0f;
};
// One copy of a mesh in the world. The tint multiplies its colour; tint.a below 1 fades it (drawn after the solid ones).
struct Copy {
    float4x4 place;
    float4 tint{1, 1, 1, 1};
};
struct Light {
    float3 sun{0.4f, 0.8f, 0.3f};   // towards the sun
    float3 sunColor{3.2f, 3.0f, 2.7f};
    float3 sky{0.45f, 0.55f, 0.75f}, ground{0.25f, 0.22f, 0.18f};   // light from above and from below
    float3 fogColor{0.62f, 0.70f, 0.80f};
    float fogStart = 60, fogEnd = 400;  // metres from the eye
    float3 horizon{0.70f, 0.78f, 0.88f}, zenith{0.28f, 0.45f, 0.75f};
    float exposure = 1, time = 0;       // seconds, for waves
    float saturation = 1, contrast = 1;
    float3 grade{1, 1, 1};              // colour of the whole picture
};
// What the player has seen: a picture laid over the ground from `origin` across `size` metres, repeated beyond (the world wraps). Red is what can be seen now,
// green what has been seen before. Where green is 0 the world is dark; where red is 0 it is dimmed and greyed.
struct Veil {
    std::vector<uint8_t> rg; int w = 0, h = 0;
    float2 origin{0, 0}, size{1, 1};
};
struct Camera {
    float3 eye{0, 30, 30}, at{0, 0, 0}, up{0, 1, 0};
    float fovY = 0.7f, nearZ = 0.5f, farZ = 2000;
    float4x4 view() const;
    float4x4 proj(float aspect) const;    // depth runs 1 at the near plane to 0 at the far one
};
struct Stats { double gpuMs = 0; int meshes = 0, copies = 0, triangles = 0; std::string gpu; };

class Board {
public:
    // `window` is a platform window (an SDL_Window*) to draw into, or null to draw only into pictures for reading back.
    static std::unique_ptr<Board> make(void* window, const std::string& shaderDir, std::string& err);
    virtual ~Board() = default;
    virtual int addMesh(const MeshData& m) = 0;                  // the handle to draw it by
    virtual void dropMesh(int mesh) = 0;
    virtual int addPicture(const std::vector<uint8_t>& rgba, int w, int h, bool srgb = true) = 0;   // mipmapped, repeating
    virtual void setFont(const std::vector<uint8_t>& alpha, int w, int h) = 0;   // the letters of the flat layer (engine/app/ui)
    virtual void setSheet(const std::vector<uint8_t>& rgba, int w, int h) = 0;   // its small pictures
    virtual void setVeil(const Veil& v) = 0;

    // One frame: everything to stand in the world, by mesh; then draw. `size` is the picture in pixels.
    virtual void begin(int width, int height) = 0;
    virtual void put(int mesh, const Copy* copies, size_t n) = 0;
    virtual void draw(const Camera& c, const Light& l, const UiFrame& ui) = 0;
    virtual std::vector<uint8_t> readBack(int& w, int& h) = 0;   // the last frame, RGBA, top row first
    virtual Stats stats() const = 0;
    float shadowReach = 120;   // metres around the point looked at that cast shadows
    int samples = 4;           // edge smoothing: 1, 2 or 4
};
}  // namespace board
