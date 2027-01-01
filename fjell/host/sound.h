#pragma once
// A small mixer on SDL's audio: sounds read once from .wav or .ogg, played as voices that can loop, fade and stop.
#include <cstdint>
#include <string>
struct Sound {
    bool open(std::string& err);        // false where there is no sound device: everything else still works, silently
    int load(const std::string& path);  // -1 if it cannot be read
    int play(int sound, float gain, float pan, bool loop);
    void stop(int voice, float fade);
    void gain(int voice, float g);
    ~Sound();
};
