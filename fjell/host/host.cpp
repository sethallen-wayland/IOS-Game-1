// Meridian on Fjell: this program opens the window, starts .NET with the game (Meridian.Fjell.dll), and gives it the
// engine through MerApi (api.h). The game runs in C#, beside the rules; each frame it puts the world on the board and
// draws its panels with the sketch, and this program draws them and plays the sounds.
//   meridian [--size=WxH] [--headless --frames=N --shot=out.png] [anything for the game]
#include "api.h"
#include "gesture.h"
#include "dotnet.h"
#include "sound.h"
#include "../engine/engine/board/board.h"
#include "../engine/engine/board/sketch.h"
#include <SDL.h>
#ifdef __APPLE__
#include <SDL_metal.h>
#else
#include <SDL_vulkan.h>
#include <unistd.h>
#ifndef __APPLE__
void gesture_start(void) {}
float gesture_pinch(void) { return 0; }
#endif
#endif
#include <chrono>
#include <cmath>
#include <cstdio>
#include <cstring>
#include <filesystem>
#include <string>
#define STB_IMAGE_WRITE_IMPLEMENTATION
#include "../engine/engine/third_party/stb_image_write.h"
namespace fs = std::filesystem;

namespace {
std::unique_ptr<board::Board> B; board::Sketch S; Sound snd; SDL_Window* win = nullptr;
board::Camera cam; board::Light light; bool quitting = false; float pixelScale = 1;
float4 col(const float* c) { return float4{c[0], c[1], c[2], c[3]}; }

// 31 floats, in this order. Api.cs writes the same.
void setLight(const float* f) {
    auto v3 = [&](int i) { return float3{f[i], f[i + 1], f[i + 2]}; };
    light.sun = v3(0); light.sunColor = v3(3); light.sky = v3(6); light.ground = v3(9); light.fogColor = v3(12); light.fogStart = f[15]; light.fogEnd = f[16];
    light.horizon = v3(17); light.zenith = v3(20); light.exposure = f[23]; light.time = f[24]; light.saturation = f[25]; light.contrast = f[26]; light.grade = v3(27);
}
std::string exeDir(const char* argv0) {
    char buf[4096]; ssize_t n = -1;
#ifdef __linux__
    n = readlink("/proc/self/exe", buf, sizeof buf - 1);
#endif
    if (n > 0) { buf[n] = 0; return fs::path(buf).parent_path().string(); }
    if (char* p = SDL_GetBasePath()) { std::string s = p; SDL_free(p); return s; }
    return fs::absolute(fs::path(argv0)).parent_path().string();
}
MerApi api() {
    MerApi a{}; a.version = MER_API_VERSION;
    a.log = [](const char* s) { fprintf(stderr, "%s\n", s); };
    a.addMesh = [](const void* v, int32_t nv, const uint32_t* ix, int32_t ni, int32_t pic, int32_t surf, float rough, float metal) -> int32_t {
        board::MeshData m; m.verts.assign(static_cast<const board::Vertex*>(v), static_cast<const board::Vertex*>(v) + nv); m.index.assign(ix, ix + ni);
        m.picture = pic; m.surface = board::Surface(surf); m.rough = rough; m.metal = metal; return B->addMesh(m); };
    a.dropMesh = [](int32_t m) { B->dropMesh(m); };
    a.addPicture = [](const uint8_t* p, int32_t w, int32_t h) -> int32_t { return B->addPicture(std::vector<uint8_t>(p, p + size_t(w) * size_t(h) * 4), w, h); };
    a.setVeil = [](const uint8_t* rg, int32_t w, int32_t h, float ox, float oz, float sx, float sz) { board::Veil v; v.rg.assign(rg, rg + size_t(w) * size_t(h) * 2); v.w = w; v.h = h; v.origin = {ox, oz}; v.size = {sx, sz}; B->setVeil(v); };
    a.put = [](int32_t m, const void* c, int32_t n) { B->put(m, static_cast<const board::Copy*>(c), size_t(n)); };
    a.camera = [](const float* c) { cam.eye = {c[0], c[1], c[2]}; cam.at = {c[3], c[4], c[5]}; cam.fovY = c[6]; cam.nearZ = c[7]; cam.farZ = c[8]; };
    a.light = setLight;
    a.quality = [](int32_t samples, float reach) { B->samples = samples; B->shadowReach = reach; };
    a.face = [](const char* p, float pts) -> int32_t { return S.face(p, pts); };
    a.picture = [](const char* n, const uint8_t* p, int32_t w, int32_t h) { S.picture(n, std::vector<uint8_t>(p, p + size_t(w) * size_t(h) * 4), w, h); };
    a.build = [] { S.build(*B, pixelScale); };
    a.textWidth = [](const char* s, int32_t f) { return S.width(s, f); };
    a.lineHeight = [](int32_t f) { return S.lineHeight(f); };
    a.ascent = [](int32_t f) { return S.ascent(f); };
    a.text = [](float x, float y, const char* s, int32_t f, const float* c) { S.letters(x, y, s, f, col(c)); };
    a.box = [](float x, float y, float w, float h, float r, const float* c) { S.box(x, y, w, h, r, col(c)); };
    a.ring = [](float x, float y, float w, float h, float r, float e, const float* c) { S.ring(x, y, w, h, r, e, col(c)); };
    a.glow = [](float x, float y, float w, float h, float sp, const float* c) { S.glow(x, y, w, h, sp, col(c)); };
    a.blend = [](float x, float y, float w, float h, const float* l, const float* r) { S.blend(x, y, w, h, col(l), col(r)); };
    a.fall = [](float x, float y, float w, float h, const float* t, const float* b) { S.fall(x, y, w, h, col(t), col(b)); };
    a.line = [](float x0, float y0, float x1, float y1, float w, const float* c) { S.line(float2{x0, y0}, float2{x1, y1}, w, col(c)); };
    a.diamond = [](float x, float y, float r, const float* c) { S.diamond(x, y, r, col(c)); };
    a.icon = [](const char* n, float x, float y, float w, float h, const float* c) { S.icon(n, x, y, w, h, col(c)); };
    a.clip = [](float x, float y, float w, float h) { S.clip(x, y, w, h); };
    a.unclip = [] { S.unclip(); };
    a.sound = [](const char* p) -> int32_t { return snd.load(p); };
    a.play = [](int32_t s, float g, float pan, int32_t loop) -> int32_t { return snd.play(s, g, pan, loop != 0); };
    a.stop = [](int32_t v, float f) { snd.stop(v, f); };
    a.gain = [](int32_t v, float g) { snd.gain(v, g); };
    a.quit = [] { quitting = true; };
    a.shot = [](const char* path) -> int32_t { int w, h; auto px = B->readBack(w, h); if (px.empty()) return 0; return stbi_write_png(path, w, h, 4, px.data(), w * 4) ? 1 : 0; };
    a.title = [](const char* t) { if (win) SDL_SetWindowTitle(win, t); };
    a.fullscreen = [](int32_t on) { if (win) SDL_SetWindowFullscreen(win, on ? SDL_WINDOW_FULLSCREEN_DESKTOP : 0); };
    return a;
}
}  // namespace

typedef int32_t (*StartFn)(const MerApi*, const char* args);
typedef int32_t (*FrameFn)(double dt, const MerInput* in);

int main(int argc, char** argv) {
    int W = 1600, H = 900, frames = -1; bool headless = false; std::string shotPath, args;
    for (int i = 1; i < argc; i++) {
        std::string a = argv[i];
        if (a.rfind("--size=", 0) == 0) sscanf(a.c_str() + 7, "%dx%d", &W, &H);
        else if (a == "--headless") headless = true;
        else if (a.rfind("--frames=", 0) == 0) frames = atoi(a.c_str() + 9);
        else if (a.rfind("--shot=", 0) == 0) shotPath = a.substr(7);
        if (!args.empty()) args += '\n';
        args += a;
    }
    std::string dir = exeDir(argv[0]);
#ifdef __APPLE__
    std::string res = fs::exists(fs::path(dir) / ".." / "Resources") ? (fs::path(dir) / ".." / "Resources").string() : dir;
    std::string shaders = (fs::path(res) / "shaders").string();
#else
    std::string res = dir, shaders = (fs::path(dir) / "shaders").string();
#endif
    if (headless) SDL_SetHint(SDL_HINT_VIDEODRIVER, "dummy");
    if (SDL_Init(SDL_INIT_VIDEO | SDL_INIT_EVENTS | SDL_INIT_GAMECONTROLLER) != 0) { fprintf(stderr, "SDL: %s\n", SDL_GetError()); return 1; }
    if (!headless) {
#ifdef __APPLE__
        Uint32 flags = SDL_WINDOW_METAL | SDL_WINDOW_RESIZABLE | SDL_WINDOW_ALLOW_HIGHDPI;
#else
        Uint32 flags = SDL_WINDOW_VULKAN | SDL_WINDOW_RESIZABLE | SDL_WINDOW_ALLOW_HIGHDPI;
#endif
        win = SDL_CreateWindow("Meridian", SDL_WINDOWPOS_CENTERED, SDL_WINDOWPOS_CENTERED, W, H, flags);
        if (!win) { fprintf(stderr, "window: %s\n", SDL_GetError()); return 1; }
    }
    std::string err;
    B = board::Board::make(win, shaders, err);
    if (!B) { fprintf(stderr, "board: %s\n", err.c_str()); return 1; }
    if (headless) SDL_SetHint(SDL_HINT_AUDIODRIVER, "dummy");
    if (!snd.open(err)) fprintf(stderr, "sound: %s (playing silently)\n", err.c_str());
    Dotnet net; std::string dll = (fs::path(res) / "game" / "Meridian.Fjell.dll").string();
    if (!net.start(dll, dir, err)) { fprintf(stderr, ".NET: %s\n", err.c_str()); return 1; }
    auto start = (StartFn)net.method("Meridian.Fjell.Host, Meridian.Fjell", "Start", err);
    auto frame = (FrameFn)net.method("Meridian.Fjell.Host, Meridian.Fjell", "Frame", err);
    if (!start || !frame) { fprintf(stderr, ".NET: %s\n", err.c_str()); return 1; }
    if (win) { int pw, ph; SDL_GetWindowSize(win, &W, &H);
#ifdef __APPLE__
        SDL_Metal_GetDrawableSize(win, &pw, &ph);
#else
        SDL_Vulkan_GetDrawableSize(win, &pw, &ph);
#endif
        pixelScale = float(pw) / float(W); }
    else if (const char* s = getenv("MERIDIAN_SCALE")) pixelScale = float(atof(s));
    if (win) gesture_start();
    MerApi A = api();
    if (start(&A, (res + "\n" + args).c_str()) != 0) { fprintf(stderr, "the game would not start\n"); return 1; }

    auto last = std::chrono::steady_clock::now(); int drawn = 0;
    while (!quitting) {
        MerInput in{}; in.focused = 1;
        SDL_Event e;
        while (SDL_PollEvent(&e)) {
            switch (e.type) {
            case SDL_QUIT: quitting = true; break;
            case SDL_MOUSEBUTTONDOWN: in.pressed |= e.button.button == SDL_BUTTON_LEFT ? MER_LEFT : e.button.button == SDL_BUTTON_RIGHT ? MER_RIGHT : MER_MIDDLE; break;
            case SDL_MOUSEBUTTONUP: in.released |= e.button.button == SDL_BUTTON_LEFT ? MER_LEFT : e.button.button == SDL_BUTTON_RIGHT ? MER_RIGHT : MER_MIDDLE; break;
            case SDL_MOUSEWHEEL: in.wheel += e.wheel.preciseY; break;
#ifndef __APPLE__
            case SDL_MULTIGESTURE: if (e.mgesture.numFingers == 2) in.pinch += e.mgesture.dDist * 4; break;   // a touchpad's pinch, where SDL sees one
#endif
            case SDL_KEYDOWN: if (in.keyCount < 16) in.keys[in.keyCount++] = e.key.keysym.sym; break;
            case SDL_TEXTINPUT: strncat(in.text, e.text.text, sizeof in.text - strlen(in.text) - 1); break;
            case SDL_WINDOWEVENT: if (e.window.event == SDL_WINDOWEVENT_FOCUS_LOST) in.focused = 0; break;
            }
        }
        in.pinch += gesture_pinch();
        int mx = 0, my = 0; Uint32 b = SDL_GetMouseState(&mx, &my);
        in.buttons = (b & SDL_BUTTON_LMASK ? MER_LEFT : 0) | (b & SDL_BUTTON_RMASK ? MER_RIGHT : 0) | (b & SDL_BUTTON_MMASK ? MER_MIDDLE : 0);
        SDL_Keymod m = SDL_GetModState(); in.mods = (m & KMOD_SHIFT ? 1 : 0) | (m & KMOD_CTRL ? 2 : 0) | (m & KMOD_ALT ? 4 : 0) | (m & KMOD_GUI ? 8 : 0);
        const Uint8* k = SDL_GetKeyboardState(nullptr);
        in.held = (k[SDL_SCANCODE_LEFT] || k[SDL_SCANCODE_A] ? MER_KEY_LEFT : 0) | (k[SDL_SCANCODE_RIGHT] || k[SDL_SCANCODE_D] ? MER_KEY_RIGHT : 0)
            | (k[SDL_SCANCODE_UP] || k[SDL_SCANCODE_W] ? MER_KEY_UP : 0) | (k[SDL_SCANCODE_DOWN] || k[SDL_SCANCODE_S] ? MER_KEY_DOWN : 0)
            | (k[SDL_SCANCODE_Q] ? MER_KEY_Q : 0) | (k[SDL_SCANCODE_E] ? MER_KEY_E : 0);
        if (win) SDL_GetWindowSize(win, &W, &H);
        in.width = float(W); in.height = float(H); in.scale = pixelScale; in.mouseX = float(mx); in.mouseY = float(my);
        auto now = std::chrono::steady_clock::now(); double dt = std::chrono::duration<double>(now - last).count(); last = now;
        if (frames >= 0) dt = 1.0 / 60;   // a scripted run moves at a steady pace, whatever the machine
        B->begin(int(std::lround(W * pixelScale)), int(std::lround(H * pixelScale)));
        S.begin(float2{float(W), float(H)});
        if (frame(dt, &in) == 0) quitting = true;
        B->draw(cam, light, S.end());
        drawn++;
        if (frames >= 0 && drawn >= frames) {
            if (!shotPath.empty()) { int w, h; auto px = B->readBack(w, h); if (!px.empty()) stbi_write_png(shotPath.c_str(), w, h, 4, px.data(), w * 4); auto st = B->stats(); fprintf(stderr, "wrote %s (%dx%d) on %s, %d triangles, %.0f ms\n", shotPath.c_str(), w, h, st.gpu.c_str(), st.triangles, st.gpuMs); }
            break;
        }
    }
    B.reset(); if (win) SDL_DestroyWindow(win); SDL_Quit();
    return 0;
}
