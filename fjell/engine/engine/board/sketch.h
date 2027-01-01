#pragma once
// The flat layer for the board: words, panels, lines and small pictures, in points, into a UiFrame.
// The same shapes as engine/app/ui.mm, so both look alike, but letters come from any TrueType file, drawn
// by stb_truetype on every platform, so a game brings its own faces and they look the same on the Mac and on Linux.
#include "../render/uiframe.h"
#include <map>
#include <string>
#include <vector>

namespace board {
class Board;
class Sketch {
public:
    // A face: a .ttf file at a size in points. Returns its number, or -1 if the file cannot be read.
    int face(const std::string& ttfPath, float points);
    // After adding faces (or changing scale, pixels per point): lays out the letters and gives the picture to the board.
    void build(Board& b, float scale);
    // Small pictures by name, packed into one sheet: call before build.
    void picture(const std::string& name, const std::vector<uint8_t>& rgba, int w, int h);

    void begin(float2 points) { out.verts.clear(); out.size = points; clips.clear(); }
    const UiFrame& end() { return out; }

    float width(const std::string& s, int face) const;
    float lineHeight(int face) const;    // from one line's base to the next
    float ascent(int face) const;
    void letters(float x, float y, const std::string& s, int face, float4 c);   // y is the line the letters stand on
    void box(float x, float y, float w, float h, float r, float4 c) { shape(x, y, w, h, 0, r, 0, c, c); }
    void ring(float x, float y, float w, float h, float r, float edge, float4 c) { shape(x, y, w, h, 0, r, edge, c, c); }
    void glow(float x, float y, float w, float h, float spread, float4 c) { shape(x, y, w, h, spread, spread * 0.8f, -spread, c, c); }
    void blend(float x, float y, float w, float h, float4 l, float4 r) { shape(x, y, w, h, 0, 0, 0, l, r); }
    void fall(float x, float y, float w, float h, float4 top, float4 bottom);
    void line(float2 a, float2 b, float w, float4 c);
    void diamond(float x, float y, float r, float4 c);
    void icon(const std::string& name, float x, float y, float w, float h, float4 tint);
    bool has(const std::string& name) const { return icons.count(name) > 0; }
    void clip(float x, float y, float w, float h);
    void unclip() { if (!clips.empty()) clips.pop_back(); }
    float scale = 2;

private:
    struct Glyph { float2 at{0, 0}, size{0, 0}, off{0, 0}; float step = 0; };
    struct Face { std::string path; float points = 16; std::vector<uint8_t> file; std::map<uint32_t, Glyph> glyphs; float ascent = 0, descent = 0, gap = 0; };
    std::vector<Face> faces; float atlas = 2048;
    struct Pic { std::vector<uint8_t> rgba; int w = 0, h = 0; };
    std::map<std::string, Pic> pics; std::map<std::string, float4> icons; float sheetW = 1, sheetH = 1;
    std::vector<float4> clips; UiFrame out;
    const Glyph* glyph(int f, uint32_t u) const;
    void quad(float2 a, float2 b, float2 ua, float2 ub, float4 left, float4 right, float4 shape);
    void shape(float x, float y, float w, float h, float grow, float round, float edge, float4 left, float4 right);
};
uint32_t nextLetter(const std::string& s, size_t& i);   // UTF-8
}  // namespace board
