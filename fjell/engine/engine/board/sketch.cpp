#include "sketch.h"
#include "board.h"
#include <algorithm>
#include <cmath>
#include <fstream>
#define STB_TRUETYPE_IMPLEMENTATION
#define STBTT_STATIC
#include "../third_party/stb_truetype.h"

namespace board {

uint32_t nextLetter(const std::string& s, size_t& i) {
    unsigned char c = static_cast<unsigned char>(s[i++]);
    if (c < 0x80) return c;
    int more = c >= 0xf0 ? 3 : c >= 0xe0 ? 2 : c >= 0xc0 ? 1 : 0; uint32_t u = c & (0x3f >> more);
    while (more-- > 0 && i < s.size()) u = (u << 6) | (static_cast<unsigned char>(s[i++]) & 0x3f);
    return u;
}

int Sketch::face(const std::string& path, float points) {
    std::ifstream f(path, std::ios::binary);
    std::vector<uint8_t> bytes((std::istreambuf_iterator<char>(f)), std::istreambuf_iterator<char>());
    if (bytes.empty()) return -1;
    Face F; F.path = path; F.points = points; F.file = std::move(bytes);
    faces.push_back(std::move(F)); return int(faces.size()) - 1;
}

void Sketch::picture(const std::string& name, const std::vector<uint8_t>& rgba, int w, int h) { pics[name] = {rgba, w, h}; }

// Letters first: every face's Latin, Latin-1, general punctuation and arrows, rows packed left to right.
void Sketch::build(Board& b, float s) {
    scale = s; const int A = int(atlas);
    std::vector<uint8_t> px(size_t(A) * size_t(A), 0);
    int x = 1, y = 1, row = 0;
    std::vector<uint32_t> set; for (uint32_t u = 32; u < 383; u++) set.push_back(u);
    for (uint32_t u : {0x2013u, 0x2014u, 0x2018u, 0x2019u, 0x201cu, 0x201du, 0x2022u, 0x2026u, 0x2190u, 0x2191u, 0x2192u, 0x2193u, 0x2212u, 0x00d7u, 0x2605u, 0x2606u, 0x25b2u, 0x25bcu, 0x2713u, 0x2717u}) set.push_back(u);
    for (Face& F : faces) {
        stbtt_fontinfo info; if (!stbtt_InitFont(&info, F.file.data(), stbtt_GetFontOffsetForIndex(F.file.data(), 0))) continue;
        float px_ = F.points * scale, k = stbtt_ScaleForMappingEmToPixels(&info, px_);
        int asc, desc, gap; stbtt_GetFontVMetrics(&info, &asc, &desc, &gap); F.ascent = float(asc) * k; F.descent = float(-desc) * k; F.gap = float(gap) * k;
        F.glyphs.clear();
        for (uint32_t u : set) {
            int g = stbtt_FindGlyphIndex(&info, int(u)); if (!g && u != 32) continue;
            int adv, lsb; stbtt_GetGlyphHMetrics(&info, g, &adv, &lsb);
            int x0, y0, x1, y1; stbtt_GetGlyphBitmapBox(&info, g, k, k, &x0, &y0, &x1, &y1);
            int w = x1 - x0, h = y1 - y0; Glyph G; G.step = float(adv) * k; G.off = {float(x0), float(y0)}; G.size = {float(w), float(h)};
            if (w > 0 && h > 0) {
                if (x + w + 1 >= A) { x = 1; y += row + 1; row = 0; }
                if (y + h + 1 >= A) break;   // the picture is full: the rest are left out
                stbtt_MakeGlyphBitmap(&info, &px[size_t(y) * size_t(A) + size_t(x)], w, h, A, k, k, g);
                G.at = {float(x), float(y)}; x += w + 1; row = std::max(row, h);
            }
            F.glyphs[u] = G;
        }
    }
    b.setFont(px, A, A);
    // Then the small pictures, in one sheet, tallest first
    if (!pics.empty()) {
        std::vector<std::pair<std::string, const Pic*>> order; for (auto& [n, p] : pics) order.push_back({n, &p});
        std::sort(order.begin(), order.end(), [](auto& a, auto& b_) { return a.second->h > b_.second->h; });
        int SW = 2048, sx = 0, sy = 0, srow = 0; icons.clear();
        for (auto& [n, p] : order) { if (sx + p->w > SW) { sx = 0; sy += srow + 2; srow = 0; } icons[n] = {float(sx), float(sy), float(sx + p->w), float(sy + p->h)}; sx += p->w + 2; srow = std::max(srow, p->h); }
        int SH = sy + srow + 2; std::vector<uint8_t> sheet(size_t(SW) * size_t(SH) * 4, 0);
        for (auto& [n, p] : order) { float4 r = icons[n]; for (int yy = 0; yy < p->h; yy++) memcpy(&sheet[(size_t(r.y) + size_t(yy)) * size_t(SW) * 4 + size_t(r.x) * 4], &p->rgba[size_t(yy) * size_t(p->w) * 4], size_t(p->w) * 4); }
        // The shader divides by alpha: store colours multiplied by it.
        for (size_t i = 0; i < sheet.size(); i += 4) { float a = sheet[i + 3] / 255.f; for (int c = 0; c < 3; c++) sheet[i + size_t(c)] = uint8_t(std::lround(sheet[i + size_t(c)] * a)); }
        sheetW = float(SW); sheetH = float(SH); b.setSheet(sheet, SW, SH);
    }
}

const Sketch::Glyph* Sketch::glyph(int f, uint32_t u) const {
    if (f < 0 || f >= int(faces.size())) return nullptr;
    auto i = faces[size_t(f)].glyphs.find(u); if (i != faces[size_t(f)].glyphs.end()) return &i->second;
    i = faces[size_t(f)].glyphs.find('?'); return i != faces[size_t(f)].glyphs.end() ? &i->second : nullptr;
}
float Sketch::width(const std::string& s, int f) const { float w = 0; for (size_t i = 0; i < s.size();) if (auto* g = glyph(f, nextLetter(s, i))) w += g->step; return w / scale; }
float Sketch::lineHeight(int f) const { if (f < 0 || f >= int(faces.size())) return 16; const Face& F = faces[size_t(f)]; return (F.ascent + F.descent + F.gap) / scale; }
float Sketch::ascent(int f) const { if (f < 0 || f >= int(faces.size())) return 12; return faces[size_t(f)].ascent / scale; }
void Sketch::letters(float x, float y, const std::string& s, int f, float4 c) {
    if (c.w <= 0) return; if (!clips.empty() && (y < clips.back().y - 6 || y - 80 > clips.back().w)) return;
    for (size_t i = 0; i < s.size();) {
        const Glyph* g = glyph(f, nextLetter(s, i)); if (!g) continue;
        if (g->size.x > 0) { float2 p{std::round(x * scale) + g->off.x, std::round(y * scale) + g->off.y}; quad(p / scale, (p + g->size) / scale, g->at / atlas, (g->at + g->size) / atlas, c, c, float4{-1, 0, 0, 0}); }
        x += g->step / scale;
    }
}
void Sketch::clip(float x, float y, float w, float h) { float4 c{x, y, x + w, y + h}; if (!clips.empty()) { float4 o = clips.back(); c = float4{std::max(c.x, o.x), std::max(c.y, o.y), std::min(c.z, o.z), std::min(c.w, o.w)}; } clips.push_back(c); }
void Sketch::quad(float2 a, float2 b, float2 ua, float2 ub, float4 l, float4 r, float4 sh) {
    if (!clips.empty()) {
        float4 c = clips.back(); float2 lo{std::max(a.x, c.x), std::max(a.y, c.y)}, hi{std::min(b.x, c.z), std::min(b.y, c.w)}; if (lo.x >= hi.x || lo.y >= hi.y) return;
        if (lo.x != a.x || lo.y != a.y || hi.x != b.x || hi.y != b.y) { float2 s = b - a, d = ub - ua, p = (lo - a) / s, q = (hi - a) / s; float4 cl = l + (r - l) * p.x, cr = l + (r - l) * q.x; ub = ua + d * q; ua = ua + d * p; a = lo; b = hi; l = cl; r = cr; }
    }
    float2 p[4] = {a, float2{b.x, a.y}, float2{a.x, b.y}, b}, u[4] = {ua, float2{ub.x, ua.y}, float2{ua.x, ub.y}, ub};
    for (int k : {0, 1, 2, 2, 1, 3}) out.verts.push_back({p[k], u[k], k & 1 ? r : l, sh});
}
void Sketch::shape(float x, float y, float w, float h, float grow, float round, float edge, float4 l, float4 r) {
    if (w <= 0 || h <= 0 || (l.w <= 0 && r.w <= 0)) return; float2 half{w / 2 + grow, h / 2 + grow}; float m = edge < 0 ? grow : round > 0 ? 0.5f : 0;
    quad(float2{x - m, y - m}, float2{x + w + m, y + h + m}, float2{-w / 2 - m, -h / 2 - m}, float2{w / 2 + m, h / 2 + m}, l, r,
         float4{edge < 0 ? half.x : w / 2, edge < 0 ? half.y : h / 2, std::min(edge < 0 ? round + grow : round, std::min(w, h) / 2 + (edge < 0 ? grow : 0)), edge});
}
void Sketch::line(float2 a, float2 b, float w, float4 c) {
    float2 d = b - a; float l = simd::length(d); if (l < 1e-4f) return; d /= l; float2 s{-d.y, d.x}, mid = (a + b) / 2;
    if (!clips.empty()) { float4 q = clips.back(); if (mid.x < q.x || mid.x > q.z || mid.y < q.y || mid.y > q.w) return; }
    float hx = l / 2 + w / 2, hy = w / 2, ex = hx + 0.7f, ey = hy + 0.7f; float2 u[4] = {float2{-ex, -ey}, float2{ex, -ey}, float2{-ex, ey}, float2{ex, ey}};
    for (int k : {0, 1, 2, 2, 1, 3}) out.verts.push_back({mid + d * u[k].x + s * u[k].y, u[k], c, float4{hx, hy, std::min(hy, 1.f), 0}});
}
void Sketch::diamond(float x, float y, float r, float4 c) {
    float h = r * 0.7071f, e = h + 0.7f; float2 u[4] = {float2{-e, -e}, float2{e, -e}, float2{-e, e}, float2{e, e}};
    for (int k : {0, 1, 2, 2, 1, 3}) out.verts.push_back({float2{x, y} + float2{u[k].x - u[k].y, u[k].x + u[k].y} * 0.7071f, u[k], c, float4{h, h, 0.8f, 0}});
}
void Sketch::fall(float x, float y, float w, float h, float4 t, float4 b) {
    float2 p[4] = {float2{x, y}, float2{x + w, y}, float2{x, y + h}, float2{x + w, y + h}}, u[4] = {float2{-w / 2, -h / 2}, float2{w / 2, -h / 2}, float2{-w / 2, h / 2}, float2{w / 2, h / 2}};
    for (int k : {0, 1, 2, 2, 1, 3}) out.verts.push_back({p[k], u[k], k > 1 ? b : t, float4{w / 2, h / 2, 0, 0}});
}
void Sketch::icon(const std::string& n, float x, float y, float w, float h, float4 tint) {
    auto i = icons.find(n); if (i == icons.end()) return; float4 r = i->second;
    quad(float2{x, y}, float2{x + w, y + h}, float2{(r.x + 0.5f) / sheetW, (r.y + 0.5f) / sheetH}, float2{(r.z - 0.5f) / sheetW, (r.w - 0.5f) / sheetH}, tint, tint, float4{-2, 0, 0, 0});
}
}  // namespace board
