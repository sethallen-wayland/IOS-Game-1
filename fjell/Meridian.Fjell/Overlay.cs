// What stays flat over the map, drawn at the places the camera puts them (after the Godot map's Overlay.cs): each city's
// name plate with its size, health and walls and, for the player's own, what it is making; and units' health, sleep and a
// promotion waiting. Where plates would overlap, the more important stays whole (the player's own, capitals, then nearer
// the middle of the screen) and the rest fade back.
using System.Numerics;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Fjell;

public sealed partial class Game
{
    readonly List<(Unit u, Vector3 at)> shownUnits = new();
    readonly List<(City c, Vector3 at)> shownCities = new();
    readonly List<(City c, Vector2 sp, float w, float rank)> plates = new();
    readonly List<(float x0, float y0, float x1, float y1)> keptPlates = new();

    /// Where a point of the world falls on the screen (null behind the eye).
    Vector2? Project(Vector3 w)
    {
        var f = Vector3.Normalize(look - eye);
        var r = Vector3.Normalize(Vector3.Cross(f, Vector3.UnitY));
        var u = Vector3.Cross(r, f);
        var v = w - eye; float z = Vector3.Dot(v, f), t = MathF.Tan(fovY / 2);
        if (z < 0.5f) return null;
        float nx = Vector3.Dot(v, r) / (z * t * scrW / scrH), ny = Vector3.Dot(v, u) / (z * t);
        return new Vector2((nx + 1) / 2 * scrW, (1 - ny) / 2 * scrH);
    }

    static Rgba Rg(Col c, float a = 1) => new(c.R, c.G, c.B, a);

    void DrawOverlay()
    {
        float k = Math.Clamp(0.78f + 0.36f * zoom, 0.95f, 1.5f);
        bool inView(Vector2 p) => p.X > -80 && p.Y > 60 && p.X < scrW + 80 && p.Y < scrH + 80;

        // units: health, sleep, a promotion waiting
        foreach (var (u, at) in shownUnits)
        {
            if (Project(at + new Vector3(0, 0, 0.55f)) is not Vector2 foot || !inView(foot)) continue;
            if (u.hp < 100)
            {
                float bw = 34 * k, bh = 6 * k;
                Eng.Box(foot.X - bw / 2 - 1, foot.Y + 2, bw + 2, bh + 2, 2, new Rgba(0.06f, 0.09f, 0.1f, 0.9f));
                var hc = u.hp > 60 ? Rgba.Hex(0x5f9e4a) : u.hp > 30 ? Rgba.Hex(0xd6a21f) : Rgba.Hex(0xc2452f);
                Eng.Box(foot.X - bw / 2, foot.Y + 3, bw * (float)Math.Max(0, u.hp) / 100, bh, 2, hc);
            }
            if (u.owner != sight.player) continue;
            int due = (u.xp >= 15 ? 1 : 0) + (u.xp >= 45 ? 1 : 0) + (u.xp >= 90 ? 1 : 0);
            if ((u.asleep || u.promos.Count < due) && Project(at + new Vector3(0, 1.05f, 0)) is Vector2 head)
            {
                if (u.asleep) { float tw = Eng.Width("z z", fontSmall); Eng.Text(head.X - tw / 2 + 1, head.Y + 1, "z z", fontSmall, new Rgba(0.06f, 0.1f, 0.1f, 0.85f)); Eng.Text(head.X - tw / 2, head.Y, "z z", fontSmall, new Rgba(0.91f, 0.93f, 0.94f)); }
                else Eng.Diamond(head.X, head.Y - 6, 7 * k, Rgba.Hex(0xd9a514));
            }
        }

        // cities: name plates, the important ones whole, the rest faint
        plates.Clear(); keptPlates.Clear();
        var mid = new Vector2(scrW / 2, scrH / 2);
        foreach (var (c, at) in shownCities)
        {
            if (Project(at + new Vector3(0, 0, 0.98f)) is not Vector2 sp || !inView(sp)) continue;
            float w = Math.Max(60, Eng.Width(c.name, fontSmall) + 52);
            bool fight = c.hp < cityMaxHp(c) || (c.walls > 0 && c.walls < wallMaxHp(s, c));
            float rank = (fight ? 2e6f : 0) + (c.owner == sight.player ? 1e6f : 0) + (c.capital ? 5e5f : 0) - Vector2.Distance(sp, mid);
            plates.Add((c, sp, w, rank));
        }
        plates.Sort((a, b) => b.rank.CompareTo(a.rank));
        var order = new List<(City c, Vector2 sp, float w, bool faint)>();
        foreach (var (c, sp, w, _) in plates)
        {
            float x0 = sp.X - w / 2, y0 = sp.Y - 12, x1 = sp.X + w / 2, y1 = sp.Y + 34;
            bool hit = keptPlates.Any(r => x0 < r.x1 && x1 > r.x0 && y0 < r.y1 && y1 > r.y0);
            if (!hit) keptPlates.Add((x0, y0, x1, y1));
            order.Add((c, sp, w, hit));
        }
        for (int pass = 0; pass < 2; pass++)
            for (int oi = order.Count - 1; oi >= 0; oi--)
            {
                var (c, sp, w, faint) = order[oi];
                if (faint != (pass == 0)) continue;
                Plate(c, sp, w, faint ? 0.35f : 1f, !faint);
            }
    }

    /// One city's plate: its realm's colour, the size in a disc at the left, the name, and under it the health (and walls)
    /// when hurt, and for the player's own city what it is making and in how many turns.
    void Plate(City c, Vector2 sp, float w, float alpha, bool whole)
    {
        var col = Pal.Realm(s, c.owner);
        float h = 24, x = sp.X - w / 2, y = sp.Y - 12;
        Eng.Box(x - 1, y - 1, w + 2, h + 2, 7, new Rgba(0.05f, 0.06f, 0.07f, 0.85f * alpha));
        Eng.Box(x, y, w, h, 6, Rg(col.Dk(0.55f), 0.92f * alpha));
        Eng.Box(x, y, w, 3, 2, Rg(col, alpha));
        Eng.Box(x + 3, y + 3, 18, 18, 9, new Rgba(0.96f, 0.94f, 0.88f, alpha));
        string n = c.size.ToString();
        Eng.Text(x + 12 - Eng.Width(n, fontSmall) / 2, y + 17, n, fontSmall, new Rgba(0.1f, 0.1f, 0.12f, alpha));
        Eng.Text(x + 28, y + 17, c.name, fontSmall, new Rgba(0.97f, 0.95f, 0.9f, alpha));
        if (c.capital) Eng.Diamond(x + w - 12, y + 12, 5, Rgba.Hex(0xd9a514, alpha));
        if (!whole) return;
        float by = y + h + 3;
        double maxHp = cityMaxHp(c), wmax = wallMaxHp(s, c);
        if (c.hp < maxHp || (wmax > 0 && c.walls < wmax))
        {
            Eng.Box(x, by, w, 7, 2, new Rgba(0.06f, 0.09f, 0.1f, 0.9f));
            var hc = c.hp > maxHp * 0.6 ? Rgba.Hex(0x5f9e4a) : c.hp > maxHp * 0.3 ? Rgba.Hex(0xd6a21f) : Rgba.Hex(0xc2452f);
            Eng.Box(x + 1, by + 1, (w - 2) * (float)Math.Clamp(c.hp / maxHp, 0, 1), 5, 2, hc);
            by += 8;
            if (wmax > 0)
            {
                Eng.Box(x, by, w, 6, 2, new Rgba(0.06f, 0.09f, 0.1f, 0.9f));
                Eng.Box(x + 1, by + 1, (w - 2) * (float)Math.Clamp(c.walls / wmax, 0, 1), 4, 2, Rgba.Hex(0x9aa6b4));
                by += 7;
            }
        }
        if (c.owner == sight.player)
        {
            string what;
            if (c.queue.Count == 0) what = "Choose what to build";
            else
            {
                var it = c.queue[0];
                var yl = cityYields(s, c);
                double prod = Math.Max(1, besieged(s, c) ? Math.Floor(yl.total.Get("production", 0) / 2) : yl.total.Get("production", 0));
                double left = Math.Max(1, Math.Ceiling((itemCost(s, c, it) - c.progress.Get(itemKey(it), 0)) / prod));
                what = $"{itemName(s, c, it)} · {left:0}";
            }
            float tw = Eng.Width(what, fontSmall) + 14;
            Eng.Box(sp.X - tw / 2, by + 1, tw, 19, 5, new Rgba(0.05f, 0.06f, 0.07f, 0.8f));
            Eng.Text(sp.X - tw / 2 + 7, by + 15, what, fontSmall, c.queue.Count == 0 ? Bad : Ink);
        }
    }
}
