// The minimap (after the Godot game's Minimap.cs): the whole world in the bottom-right corner as the player's realm knows it,
// land in its colours, realms' lands tinted theirs, cities as marks, and a frame round what the camera shows. A click or a
// drag on it moves the camera there. Runs of one colour along a row are drawn as one box, and the colours are worked out
// again only every few frames.
using System.Numerics;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Fjell;

public sealed partial class Game
{
    Rgba[] miniCol = Array.Empty<Rgba>();
    int miniAge = 999;
    bool miniDrag;
    public bool MinimapShown = true;

    (float x, float y, float w, float h) MiniRect()
    {
        float w = Math.Min(280, scrW * 0.2f), h = w * (s.h * Hex3.DZ) / (s.w * 2f);
        return (scrW - w - 16, scrH - h - 16, w, h);
    }

    void MiniColours()
    {
        int n = s.w * s.h;
        if (miniCol.Length != n) miniCol = new Rgba[n];
        var unknown = new Rgba(0.27f, 0.3f, 0.36f);   // the cloud over unexplored land
        for (int i = 0; i < n; i++)
        {
            if (!sight.Known(i)) { miniCol[i] = unknown; continue; }
            var t = s.tiles[i];
            Col c = Hex3.Wet(t) ? (t.terrain == "ocean" ? Col.Hex("#2a78b8") : Col.Hex("#5aa8d8")) : TileBuilder.TopOf(t);
            if (tileOwner(s, t) is int o) c = c.Lerp(Pal.Realm(s, o), 0.45f);
            if (!sight.Seen(i)) c = c.Dk(0.6f);
            miniCol[i] = new Rgba(c.R, c.G, c.B, 1);
        }
    }

    /// True while the pointer works the minimap (so the map under it takes no clicks).
    void DrawMinimap()
    {
        if (!MinimapShown || s.w == 0) return;
        var (x, y, w, h) = MiniRect();
        uiRects.Add((x - 4, y - 4, w + 8, h + 8));
        if (++miniAge > 20 || miniCol.Length != s.w * s.h) { MiniColours(); miniAge = 0; }
        Eng.Glow(x - 4, y - 4, w + 8, h + 8, 12, new Rgba(0, 0, 0, 0.4f));
        Eng.Box(x - 4, y - 4, w + 8, h + 8, 8, PanelBg);
        Eng.Ring(x - 4, y - 4, w + 8, h + 8, 8, 1, Edge);
        Eng.Clip(x, y, w, h);
        float tw = w / (s.w + 0.5f), th = h / s.h;
        for (int ty = 0; ty < s.h; ty++)
        {
            float ox = (ty & 1) != 0 ? tw / 2 : 0;
            int run = 0;
            for (int tx = 1; tx <= s.w; tx++)
            {
                if (tx < s.w && Same(miniCol[ty * s.w + tx], miniCol[ty * s.w + run])) continue;
                Eng.Box(x + ox + run * tw, y + ty * th, (tx - run) * tw + 0.5f, th + 0.5f, 0, miniCol[ty * s.w + run]);
                run = tx;
            }
        }
        foreach (var c in s.cities)
        {
            int i = idx(s, c.x, c.y);
            if (sight.CityShown(i) == null) continue;
            float cx = x + (c.x + ((c.y & 1) != 0 ? 0.5f : 0) + 0.5f) * tw, cy = y + (c.y + 0.5f) * th;
            var col = Pal.Realm(s, c.owner);
            Eng.Box(cx - 3, cy - 3, 6, 6, 3, new Rgba(0.05f, 0.05f, 0.06f));
            Eng.Box(cx - 2, cy - 2, 4, 4, 2, c.capital ? new Rgba(1, 0.9f, 0.5f) : Rg(col));
        }
        // the frame round what the camera shows (the ground box, wrapped into the map)
        var v = Sight(scrW, scrH);
        float fx0 = ((v.X0 + 1.5f) / (s.w * 2f)) * w, fx1 = ((v.X1 - 1.5f) / (s.w * 2f)) * w;
        float fy0 = ((v.Z0 + 5f) / (s.h * Hex3.DZ)) * h, fy1 = ((v.Z1 - 1.5f) / (s.h * Hex3.DZ)) * h;
        float shiftX = MathF.Floor(fx0 / w) * w, shiftY = MathF.Floor(fy0 / h) * h;
        for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++)
        {
            float bx0 = fx0 - shiftX - a * w, bx1 = fx1 - shiftX - a * w, by0 = fy0 - shiftY - b * h, by1 = fy1 - shiftY - b * h;
            Eng.Ring(x + bx0, y + by0, bx1 - bx0, by1 - by0, 2, 1.5f, new Rgba(1, 1, 1, 0.9f));
        }
        DrawPinsOnMinimap(x, y, tw, th);
        Eng.Unclip();
        // a click or drag moves the camera
        miniDrag = leftDown && pressX >= x && pressY >= y && pressX < x + w && pressY < y + h;
        if (miniDrag)
        {
            float gx = Math.Clamp((mx - x) / w, 0, 1) * s.w * 2f, gz = Math.Clamp((my - y) / h, 0, 1) * s.h * Hex3.DZ;
            look = new Vector3(gx, 0, gz);
            clickUsed = true;
        }
    }
    static bool Same(Rgba a, Rgba b) => a.r == b.r && a.g == b.g && a.b == b.b;
}
