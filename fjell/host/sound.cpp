#include "sound.h"
#include <SDL.h>
#include <algorithm>
#include <cmath>
#include <mutex>
#include <vector>
#define STB_VORBIS_NO_PUSHDATA_API
#include "../engine/engine/third_party/stb_vorbis.c"

namespace {
constexpr int kRate = 48000;
struct Clip { std::vector<float> lr; };   // interleaved stereo at kRate
struct Voice { int clip = -1; double at = 0; float gain = 1, pan = 0, fade = 0, level = 1; bool loop = false, live = false; int id = 0; };
std::vector<Clip> clips; std::vector<Voice> voices; std::mutex lock; SDL_AudioDeviceID device = 0; int nextId = 1;

void mix(void*, Uint8* stream, int bytes) {
    float* out = reinterpret_cast<float*>(stream); int frames = bytes / 8; std::fill(out, out + frames * 2, 0.f);
    std::lock_guard<std::mutex> g(lock);
    for (Voice& v : voices) {
        if (!v.live) continue; const Clip& c = clips[size_t(v.clip)]; size_t n = c.lr.size() / 2; if (!n) { v.live = false; continue; }
        float l = v.gain * std::sqrt(0.5f * (1 - v.pan)) * 1.41421f, r = v.gain * std::sqrt(0.5f * (1 + v.pan)) * 1.41421f;
        for (int i = 0; i < frames; i++) {
            size_t k = size_t(v.at); if (k >= n) { if (v.loop) { v.at -= double(n); k = size_t(v.at); } else { v.live = false; break; } }
            if (v.fade > 0) { v.level -= 1.f / (v.fade * kRate); if (v.level <= 0) { v.live = false; break; } }
            out[i * 2] += c.lr[k * 2] * l * v.level; out[i * 2 + 1] += c.lr[k * 2 + 1] * r * v.level; v.at += 1;
        }
    }
    for (int i = 0; i < frames * 2; i++) out[i] = std::tanh(out[i]);   // never clip harshly
}
// Whatever rate and channels the file has, into stereo at kRate.
std::vector<float> resample(const float* in, size_t frames, int channels, int rate) {
    std::vector<float> lr; double step = double(rate) / kRate; size_t outN = size_t(double(frames) / step);
    lr.resize(outN * 2);
    for (size_t i = 0; i < outN; i++) {
        double p = double(i) * step; size_t a = size_t(p), b = std::min(a + 1, frames - 1); float t = float(p - double(a));
        for (int ch = 0; ch < 2; ch++) { int s = std::min(ch, channels - 1); lr[i * 2 + size_t(ch)] = in[a * size_t(channels) + size_t(s)] * (1 - t) + in[b * size_t(channels) + size_t(s)] * t; }
    }
    return lr;
}
}  // namespace

bool Sound::open(std::string& err) {
    if (SDL_InitSubSystem(SDL_INIT_AUDIO) != 0) { err = SDL_GetError(); return false; }
    SDL_AudioSpec want{}, have{}; want.freq = kRate; want.format = AUDIO_F32SYS; want.channels = 2; want.samples = 1024; want.callback = mix;
    device = SDL_OpenAudioDevice(nullptr, 0, &want, &have, 0);
    if (!device) { err = SDL_GetError(); return false; }
    SDL_PauseAudioDevice(device, 0); return true;
}
int Sound::load(const std::string& path) {
    std::vector<float> lr;
    std::string ext = path.size() > 4 ? path.substr(path.size() - 4) : "";
    if (ext == ".ogg") {
        int ch = 0, rate = 0; short* pcm = nullptr; int n = stb_vorbis_decode_filename(path.c_str(), &ch, &rate, &pcm);
        if (n <= 0 || !pcm) return -1;
        std::vector<float> f(size_t(n) * size_t(ch)); for (size_t i = 0; i < f.size(); i++) f[i] = pcm[i] / 32768.f; ::free(pcm);
        lr = resample(f.data(), size_t(n), ch, rate);
    } else {
        SDL_AudioSpec spec; Uint8* buf = nullptr; Uint32 len = 0; if (!SDL_LoadWAV(path.c_str(), &spec, &buf, &len)) return -1;
        SDL_AudioCVT cvt; SDL_BuildAudioCVT(&cvt, spec.format, spec.channels, spec.freq, AUDIO_F32SYS, spec.channels, spec.freq);
        cvt.len = int(len); std::vector<Uint8> work(size_t(len) * size_t(std::max(cvt.len_mult, 1))); memcpy(work.data(), buf, len); cvt.buf = work.data(); SDL_ConvertAudio(&cvt); SDL_FreeWAV(buf);
        size_t frames = size_t(cvt.len_cvt) / 4 / spec.channels; lr = resample(reinterpret_cast<float*>(work.data()), frames, spec.channels, spec.freq);
    }
    std::lock_guard<std::mutex> g(lock); clips.push_back({std::move(lr)}); return int(clips.size()) - 1;
}
int Sound::play(int s, float gain, float pan, bool loop) {
    if (s < 0 || s >= int(clips.size())) return 0;
    std::lock_guard<std::mutex> g(lock); Voice v; v.clip = s; v.gain = gain; v.pan = std::clamp(pan, -1.f, 1.f); v.loop = loop; v.live = true; v.id = nextId++;
    for (Voice& o : voices) if (!o.live) { o = v; return v.id; }
    if (voices.size() < 64) voices.push_back(v); return v.id;
}
void Sound::stop(int id, float fade) { std::lock_guard<std::mutex> g(lock); for (Voice& v : voices) if (v.id == id && v.live) { if (fade <= 0) v.live = false; else v.fade = fade; } }
void Sound::gain(int id, float gn) { std::lock_guard<std::mutex> g(lock); for (Voice& v : voices) if (v.id == id) v.gain = gn; }
Sound::~Sound() { if (device) SDL_CloseAudioDevice(device); }
