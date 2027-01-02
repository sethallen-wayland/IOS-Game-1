// What the game (C#, in Meridian.Fjell) may ask of the engine (C++, in this host), and what it is told each frame.
// The C# side mirrors this exactly in Meridian.Fjell/Api.cs: change both together, and raise MER_API_VERSION.
#pragma once
#include <stdint.h>
#define MER_API_VERSION 2

#ifdef __cplusplus
extern "C" {
#endif
typedef struct MerApi {
    int32_t version;
    void (*log)(const char* utf8);
    // The board: meshes given once, copies of them put each frame. Vertices are board::Vertex (48 bytes), copies board::Copy (80 bytes).
    int32_t (*addMesh)(const void* verts, int32_t nverts, const uint32_t* index, int32_t nindex, int32_t picture, int32_t surface, float rough, float metal);
    void (*dropMesh)(int32_t mesh);
    int32_t (*addPicture)(const uint8_t* rgba, int32_t w, int32_t h);
    void (*setVeil)(const uint8_t* rg, int32_t w, int32_t h, float originX, float originZ, float sizeX, float sizeZ);
    void (*put)(int32_t mesh, const void* copies, int32_t n);
    void (*camera)(const float* c);   // eye xyz, at xyz, fovY, near, far
    void (*light)(const float* l);    // 31 floats: see Light in host.cpp
    void (*quality)(int32_t samples, float shadowReach);
    // The flat layer, in points from the top left.
    int32_t (*face)(const char* ttfPath, float points);
    void (*picture)(const char* name, const uint8_t* rgba, int32_t w, int32_t h);
    void (*build)(void);              // after adding faces and pictures
    float (*textWidth)(const char* s, int32_t face);
    float (*lineHeight)(int32_t face);
    float (*ascent)(int32_t face);
    void (*text)(float x, float y, const char* s, int32_t face, const float* rgba);
    void (*box)(float x, float y, float w, float h, float round, const float* rgba);
    void (*ring)(float x, float y, float w, float h, float round, float edge, const float* rgba);
    void (*glow)(float x, float y, float w, float h, float spread, const float* rgba);
    void (*blend)(float x, float y, float w, float h, const float* left, const float* right);
    void (*fall)(float x, float y, float w, float h, const float* top, const float* bottom);
    void (*line)(float x0, float y0, float x1, float y1, float width, const float* rgba);
    void (*diamond)(float x, float y, float r, const float* rgba);
    void (*icon)(const char* name, float x, float y, float w, float h, const float* rgba);
    void (*clip)(float x, float y, float w, float h);
    void (*unclip)(void);
    // Sound: files are read once; play returns a voice that can be stopped or faded.
    int32_t (*sound)(const char* path);
    int32_t (*play)(int32_t sound, float gain, float pan, int32_t loop);
    void (*stop)(int32_t voice, float fade);
    void (*gain)(int32_t voice, float gain);
    // The window and the run
    void (*quit)(void);
    int32_t (*shot)(const char* pngPath);   // writes the last frame drawn
    void (*title)(const char* utf8);
    void (*fullscreen)(int32_t on);   // the window fills the screen (desktop-sized, so switching is instant), or not
} MerApi;

enum { MER_LEFT = 1, MER_RIGHT = 2, MER_MIDDLE = 4 };
enum { MER_KEY_LEFT = 1, MER_KEY_RIGHT = 2, MER_KEY_UP = 4, MER_KEY_DOWN = 8, MER_KEY_Q = 16, MER_KEY_E = 32 };
typedef struct MerInput {
    float width, height, scale;   // the window in points, and pixels per point
    float mouseX, mouseY, wheel;  // points; wheel: steps this frame, up positive
    int32_t buttons, pressed, released;   // MER_LEFT... held now; went down this frame; came up this frame
    int32_t keyCount;             // keys that went down this frame, as SDL key codes, with the modifiers held
    int32_t keys[16];
    int32_t mods;                 // 1 shift, 2 control, 4 alt, 8 command
    char text[64];                // typed this frame, UTF-8
    int32_t focused;
    int32_t held;                 // keys held down now: MER_KEY_LEFT... (arrows or WASD, Q and E)
    float pinch;                  // a trackpad pinch this frame: +0.1 spreads the fingers 10% (come nearer), negative pulls away
} MerInput;
#ifdef __cplusplus
}
#endif
