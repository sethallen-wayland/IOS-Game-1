// Read by both the C++ side and the shaders, so the two always agree.
#ifndef FJELL_SHARED_H
#define FJELL_SHARED_H
#ifdef __METAL_VERSION__
#include <metal_stdlib>
using namespace metal;
#else
#include <simd/simd.h>
#include <cstdint>
using simd::float2; using simd::float3; using simd::float4; using simd::float4x4;
typedef uint32_t uint;
typedef uint16_t ushort;
typedef uint8_t uchar;
#endif

#ifdef __METAL_VERSION__
#define PAD_INIT
#else
#define PAD_INIT = 0
#endif
#define MAX_KINDS 160
#define MAX_LIGHTS 12
#define LODS 4         // fine, plain, far, and last the trees within arm's reach
#define LAMP_MAPS 4    // fires near the eye that cast shadows
#define LAMP_NEAR 0.12f
#define VIEWS 4        // the camera and three shadow cascades

struct Instance {
    float4 pos;        // xyz, scale
    float4 rot;        // yaw, lean x, lean z, random 0..1
    uint kind;
    uint pad0 PAD_INIT, pad1 PAD_INIT, pad2 PAD_INIT;
};
struct KindInfo {
    float4 reach;      // distance where each level of detail ends, then sphere radius (all at scale 1)
    float4 tint;       // colour, then how close a tree must be to show every twig
    float4 tint2;      // second colour, sphere centre height
    uint base[LODS];   // first slot of each level in the visible list
    uint tree;         // the third level is a flat picture
    uint first, sprays, big;  // its leaves in the list of sprays; big: an interior, lit corner by corner; a house has too many corners for that
    uint low[2];       // the same for the shadows, which only use the plain level and the far one
    uint pad0 PAD_INIT, pad1 PAD_INIT;
    float4 leaf;       // up to where every spray is drawn, how fast they thin out after that, light that comes through, share of the width a tree takes
};
// Leaves. A tree is a list of sprays; each is drawn as one of a few small solid shapes, finer the larger it looks.
struct Frond { float p[3]; float len; float d[3]; float width; float u[3]; uint look; float n[3]; uint pad; };  // root, way it grows, its upper side, normal of the crown; look: shape | ao << 8 | sway << 16 | brightness << 24
struct Lit { uint item, tint, tint2, light, keep0, keep1, add[4]; float y0, y1; };  // what a whole plant shares: colours, sun and sky that reach it, air at its foot and top
struct Job { uint lit, first; float want, grow; };                               // 64 sprays of one plant
struct Tuft { float p[3]; float len; uint d, u, n; float width; uint col, col2, light, keep, add0, add1, on, gone; };  // gone: how far the wind has moved it since the last picture
struct TuftArgs { uint indexCount, instanceCount, indexStart; int baseVertex; uint baseInstance; uint n, pad0, pad1; };  // 32 bytes: each is bound by itself, and the card wants multiples of 32
enum TuftShape { tSpruce, tPine, tBirch, tSprig, tFern, tHeather, tReed, tLitter, tPebble, tFlower, tMoss, tTwig, TUFT_SHAPES };
#define TUFT_TIERS 3       // close, near, far
#define TUFT_BATCH 64      // drawn at a time
#define TUFT_CAP 260000
#define JOB_CAP 16000
#define LIT_CAP 120000
#ifdef __METAL_VERSION__
#define TUFT_CONST constant
#else
#define TUFT_CONST static const
#endif
TUFT_CONST uint kTuftRoom[TUFT_TIERS] = {8000, 130000, 160000};  // most of one shape at each fineness. A spruce wood at full sharpness fills 84000 of the middle one
TUFT_CONST uint kTuftVerts[TUFT_TIERS] = {512, 64, 8};          // corners set aside for one
struct Light { float4 pos; float4 color; };  // xyz radius, rgb; w: which shadow map, plus how much of it to believe (0 to 0.99)

struct Frame {
    float4x4 viewProj, invViewProj, view;   // from the eye, not from the world's corner, so nothing shakes far from it: use project()
    float4x4 cascade[3];
    float4 cascadeFar;    // xyz, 1 / shadow map size
    float4 camPos;        // w: seconds
    float4 sunDir;        // towards the light in use; w: 1 when it is the sun
    float4 sunColor;      // w: how much of the sky is night
    float4 trueSun;       // real sun direction; w: hour
    float4 moon;          // moon direction; w: exposure
    float4 ambUp, ambSun, ambFar, ambDown;
    float4 fog;           // haze density, mist density, mist height, wetness
    float4 wind;          // xz direction, strength, clouds amount
    float4 world;         // size, water level, height range, water clarity
    float4 bounds;        // the whole world runs from x to y, both ways; z: how far trees of the wilds are drawn; w: how far the valley's are
    float4 reach;         // how far from the eye each layer of the land is complete, metres; the last one always is
    float4 dome;          // where the clouds are looked at from, xz; first item that is not of the wilds; layers of land
    float4 view2;         // width, height, 1/width, 1/height
    float4 cloud;         // blend, thickness, aurora, stars
    float4 grass;         // colour, height
    float4 grass2;        // dry colour, density
    float4 room;          // indoors: corner xz, then 1 / size; z is 0 outdoors
    float4 beam;          // light the air catches: how much, and how far to look
    float4 pane;          // indoors: the light that windows let in; w: how dark it is to the eye, 0 to 1
    float4 grade;         // colours of the finished picture: red, green, blue, strength
    float4 planes[6];
    Light lights[MAX_LIGHTS];
    int lightCount;
    float pixel;          // tan(fov/2) * 2 / height
    float tanHalf, aspect;
    float4x4 steady, before;  // without the frame's tiny shift: this picture's view, and the last one's
    float4 shift;         // that shift, as a share of the picture; z: 1 when there is no earlier picture to build on; w: this picture's dither, or 0
    float4 fall;          // weather: how hard it falls, the height above which it is snow, gloom, veil of cloud
    float4 gale;          // how far the wind has carried things near the ground, and the clouds
    float4 breeze;        // wind in metres a second, its speed where the eye is, how far it has blown in all
    float4 ground;        // wet, pools, the deepest settled snow, how patchy the rain is
    float4 settled[2];    // new snow at eight heights, from the water to the top of the land
    float4 bolt;          // lightning: where it struck, and its light now
    float4 roof;          // the picture of roofs from above: corner xz, 1 / size or 0 for none, height it is taken from
    float4 ago;           // the last picture: its seconds, and how far the wind near the ground had carried things by then
    float4 lens;          // x: how much of its own movement a tangle of needles is smeared along
};
struct Patch { float4 rect; float4 morph; };      // origin xz, size, vertex spacing; start, end
struct Blade { float4 pos; float4 info; float4 look; uint n, keep, add0, add1; uint lean, was; float2 on; };  // xyz height; yaw, width, random, shade; colour, light; way the ground faces, air; how the wind bends it, now and a picture ago; the snow and the wet on it
struct CullArgs { float4 planes[6]; float4 eye; uint count; uint view; float lodScale; float minPixel; uint start; };  // start: where this view's part of the visible list begins
struct MeshVertex { float p[3]; float n[3]; float uv[2]; uint mat; };  // mat: layer | ao << 8 | sway << 16 | kind << 24
struct SkinVertex { float p[3]; float n[3]; float uv[2]; ushort bone[4]; uchar weight[4]; uchar color[4]; float q[2]; };  // color.a: what it is made of; q: metres across and along cloth and hair, or a place on the face
struct BodyDraw { float4x4 place; float4 info; };          // hurt, random, held in front of the eye, wetness
struct BodySkin { float4 color; float4 glow; float rough, metal; uint has; float cut; };  // has: 1 colour picture, 2 normal, 4 roughness and metal
struct UiVertex { float2 pos; float2 uv; float4 color; float4 shape; };  // shape: half its width and height in points, how round, and the width of its edge (0 filled, below 0 soft). -1 letters, -2 a small picture, -3 the map, -4 the thing being looked at
#endif
