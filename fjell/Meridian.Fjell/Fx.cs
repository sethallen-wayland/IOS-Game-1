// What makes a blow felt: after anything changes the board (the player's own order, or the other realms' turns), the
// health of every unit and city is compared with before. A blow shows as a flash and a red number rising from the one
// struck, healing as a green one, a unit that falls as a burst of the realm's colour, and walls knocked down as a grey
// number. The player's own attacker lunges at what it hits. Only what the player can see now is shown.
using System.Numerics;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Fjell;

public sealed partial class Game
{
    record struct Fx(Vector3 at, double t0, string text, Rgba col, int kind);   // kind 0: number, 1: hit flash, 2: fall burst, 3: spell glow, 4: land shaped
    readonly List<Fx> fxs = new();
    readonly Dictionary<int, (Vector3 to, double t0)> lunges = new();
    Dictionary<int, (double hp, int x, int y, int owner, string type)> fxUnits = new();
    /// Units that just fell: drawn a moment longer, sinking into the ground as they shrink away.
    readonly List<(string type, int owner, int x, int y, double t0)> fallen = new();
    Dictionary<int, (double hp, double walls, int x, int y, int owner)> fxCities = new();
    string?[] fxShaped = Array.Empty<string?>();

    void FxBefore()
    {
        fxUnits = s.units.ToDictionary(u => u.id, u => (u.hp, u.x, u.y, u.owner, u.type));
        fxCities = s.cities.ToDictionary(c => c.id, c => (c.hp, c.walls, c.x, c.y, c.owner));
        fxShaped = s.tiles.Select(t => t.shaped).ToArray();
    }

    Vector3 FxAt(int x, int y, float up)
    {
        int i = idx(s, x, y);
        var p = land.Nearest(Hex3.Centre(x, y), look); p.Y = Hex3.TopY(s.tiles[i]) + up; return p;
    }

    void FxAfter(Act? a = null)
    {
        bool seen(int x, int y) => sight.Seen(idx(s, x, y));
        var red = new Rgba(1f, 0.42f, 0.32f); var green = new Rgba(0.55f, 0.95f, 0.5f); var grey = new Rgba(0.85f, 0.85f, 0.8f);
        int n = 0, hits = 0, falls = 0;
        foreach (var u in s.units)
        {
            if (!fxUnits.TryGetValue(u.id, out var b) || !seen(u.x, u.y)) continue;
            double d = u.hp - b.hp;
            if (Math.Abs(d) < 0.5) continue;
            var at = FxAt(u.x, u.y, 0.9f);
            double t = time + 0.08 * (n++ % 6);
            fxs.Add(new Fx(at, t, (d < 0 ? "-" : "+") + Math.Round(Math.Abs(d)), d < 0 ? red : green, 0));
            if (d < 0) { fxs.Add(new Fx(FxAt(u.x, u.y, 0.35f), t, "", red, 1)); hits++; shakes[u.id] = t + 0.14; }
        }
        foreach (var (id, b) in fxUnits)
        {
            if (unitById(s, id) != null || !seen(b.x, b.y)) continue;
            if (a != null && a.type is "found" && a.unit == id) continue;   // a settler that founded a city has not fallen
            if (b.hp <= 0.5) continue;
            fxs.Add(new Fx(FxAt(b.x, b.y, 0.4f), time, "", Rg(Pal.Realm(s, b.owner)), 2));
            fxs.Add(new Fx(FxAt(b.x, b.y, 0.9f), time, "Defeated", red, 0)); falls++;
            fallen.Add((b.type, b.owner, b.x, b.y, time));
        }
        foreach (var c in s.cities)
        {
            if (!fxCities.TryGetValue(c.id, out var b) || !seen(c.x, c.y)) continue;
            double dw = c.walls - b.walls, dh = c.hp - b.hp;
            if (dw < -0.5) fxs.Add(new Fx(FxAt(c.x, c.y, 1.5f), time, "-" + Math.Round(-dw) + " walls", grey, 0));
            if (dh < -0.5) { fxs.Add(new Fx(FxAt(c.x, c.y, 1.25f), time + 0.1, "-" + Math.Round(-dh), red, 0)); fxs.Add(new Fx(FxAt(c.x, c.y, 0.5f), time, "", red, 1)); }
        }
        var gold = new Rgba(1f, 0.84f, 0.45f);
        foreach (var c in s.cities)
        {
            if (!seen(c.x, c.y)) continue;
            if (!fxCities.TryGetValue(c.id, out var b)) { fxs.Add(new Fx(FxAt(c.x, c.y, 0.3f), time, "", gold, 3)); fxs.Add(new Fx(FxAt(c.x, c.y, 1.4f), time, c.name, gold, 0)); }
            else if (b.owner != c.owner) { fxs.Add(new Fx(FxAt(c.x, c.y, 0.5f), time, "", Rg(Pal.Realm(s, c.owner)), 2)); fxs.Add(new Fx(FxAt(c.x, c.y, 1.5f), time, "Captured", c.owner == sight.player ? gold : red, 0)); }
        }
        // land newly shaped (a city's Working, a Circle's sweep, a border push) glows in its school's colour as it turns
        if (fxShaped.Length == s.tiles.Count)
        {
            int glows = 0;
            for (int i = 0; i < s.tiles.Count && glows < 24; i++)
            {
                var sh = s.tiles[i].shaped;
                if (sh == null || sh == fxShaped[i] || !sight.Seen(i)) continue;
                var col = sh switch { "life" => new Rgba(0.5f, 0.95f, 0.45f), "flame" => new Rgba(1f, 0.5f, 0.25f), "sight" => new Rgba(0.6f, 0.8f, 1f), _ => new Rgba(0.65f, 0.4f, 0.9f) };
                fxs.Add(new Fx(FxAt(i % s.w, i / s.w, 0.2f), time + 0.05 * glows, "", col, 4)); glows++;
            }
        }
        if (a != null && a.type is "attack" or "attackCity" && unitById(s, a.unit) is Unit att)
            lunges[att.id] = (FxAt(a.x, a.y, 0), time);
        if (a != null && a.type is "cast" && seen(a.x, a.y))
            fxs.Add(new Fx(FxAt(a.x, a.y, 0.4f), time, "", new Rgba(0.75f, 0.6f, 1f), 3));
        if (a == null) { if (hits > 0) Sfx.Attack("melee"); if (falls > 0) Sfx.Death(); }   // the other realms' blows, heard as the turn opens
        if (fxs.Count > 80) fxs.RemoveRange(0, fxs.Count - 80);
    }

    /// An attacker leans toward what it struck for a moment, then settles back.
    readonly Dictionary<int, double> shakes = new();
    /// How far each unit leans this frame (set by Lunge, used once by the draw): about which world axis, and by how much.
    readonly Dictionary<int, (Vector3 axis, float angle)> leanNow = new();
    Vector3 Lunge(int id, Vector3 at)
    {
        // a unit struck reels from the blow: a quick shudder that dies away
        if (shakes.TryGetValue(id, out var sh0))
        {
            float k = (float)(time - sh0) / 0.4f;
            if (k >= 1) shakes.Remove(id);
            else if (k > 0) { float a = MathF.Sin(k * 38) * 0.07f * (1 - k); at += new Vector3(a, 0, a * 0.5f); leanNow[id] = (new Vector3(1, 0, -0.4f), MathF.Sin(k * 30) * 0.22f * (1 - k)); }   // and rocks on its feet
        }
        if (!lunges.TryGetValue(id, out var l)) return at;
        float t = (float)(time - l.t0) / 0.35f;
        if (t >= 1) { lunges.Remove(id); return at; }
        var d = l.to - at; d.Y = 0;
        if (d.Length() > 0.01f) { d = Vector3.Normalize(d); walkFace[id] = (MathF.Atan2(d.X, d.Z), time); }   // turns to face its blow
        // it rears back a little, then throws its weight into the blow
        float lean = t < 0.3f ? -MathF.Sin(t / 0.3f * MathF.PI) * 0.18f : MathF.Sin((t - 0.3f) / 0.7f * MathF.PI) * 0.42f;
        leanNow[id] = (Vector3.Cross(Vector3.UnitY, d), lean);
        return at + d * (MathF.Sin(t * MathF.PI) * 0.45f);
    }

    bool attackPreviewShown;
    double bannerT0 = -99; int bannerAge = -1, bannerCircle = -1; string? bannerBig, bannerSmall; float bannerLife = 2.2f;
    /// A new turn: its number and the age of the world, large across the top, fading after a moment. A new age of the world,
    /// or a new Circle of Power for the player, takes the banner instead, for longer.
    void NewTurnBanner()
    {
        bannerT0 = time; bannerLife = 2.2f;
        bannerBig = $"Turn {s.turn}"; bannerSmall = "The " + AGES[Math.Clamp(s.worldAge, 0, AGES.Length - 1)];
        int circle = s.players[sight.player].circle;
        if (bannerAge >= 0 && s.worldAge > bannerAge) { bannerBig = "A New Age Dawns"; bannerSmall = "The " + AGES[Math.Clamp(s.worldAge, 0, AGES.Length - 1)]; bannerLife = 4f; Sfx.Learn(); }
        else if (bannerCircle >= 0 && circle > bannerCircle) { bannerBig = $"Circle {circle}"; bannerSmall = "Your realm rises to the " + circleName(circle); bannerLife = 4f; Sfx.Learn(); }
        bannerAge = s.worldAge; bannerCircle = circle;
    }
    int? newFoe; (string name, int by)? lostCity;
    /// A realm that went to war on the player during the other realms' turns takes the banner: it should not pass unseen.
    void WarBanner()
    {
        if (lostCity is var (cn, by))   // a city lost outweighs a war declared
        {
            bannerT0 = time; bannerLife = 4.5f; bannerBig = "City Lost";
            bannerSmall = by >= 0 && by < s.players.Count ? $"{cn} has fallen to {knownName(s, sight.player, by)}" : $"{cn} is lost";
            Sfx.Captured(); lostCity = null; newFoe = null; return;
        }
        if (newFoe is not int f) return;
        bannerT0 = time; bannerLife = 4.5f;
        bannerBig = "War"; bannerSmall = $"{Cap(knownName(s, sight.player, f))} {(hasMet(s, sight.player, f) ? "have" : "has")} declared war on you";
        Sfx.Attack("siege");
        newFoe = null;
    }
    void DrawTurnBanner()
    {
        float t = (float)(time - bannerT0), life = bannerLife;
        if (!prefs.banner || bannerBig == null || t < 0 || t > life || s.over || menuOpen || (!Welcomed() && s.turn <= 3) || FreshContact() != null) return;
        float a = t < 0.25f ? t / 0.25f : Math.Clamp((life - t) / 0.7f, 0, 1);
        string big = bannerBig, small = bannerSmall ?? "";
        float bw = Eng.Width(big, fontBig), sw = Eng.Width(small, fontHead), y = 190 - (1 - a) * 12;
        Eng.Glow(scrW / 2 - bw / 2 - 40, y - 60, bw + 80, 90, 60, new Rgba(0.03f, 0.03f, 0.04f, 0.55f * a));
        Eng.Text(scrW / 2 - bw / 2 + 2, y + 2, big, fontBig, new Rgba(0, 0, 0, 0.6f * a));
        Eng.Text(scrW / 2 - bw / 2, y, big, fontBig, big is "War" or "City Lost" ? new Rgba(0.92f, 0.36f, 0.28f, a) : new Rgba(0.93f, 0.74f, 0.41f, a));
        Eng.Text(scrW / 2 - sw / 2, y + 30, small, fontHead, new Rgba(0.93f, 0.92f, 0.88f, 0.9f * a));
    }

    /// Pointing at something the chosen unit can strike: the odds, side by side, before the blow is struck.
    bool DrawAttackPreview()
    {
        if (!MyTurn || selUnit is not int id || unitById(s, id) is not Unit u || u.owner != sight.player || u.moves <= 0 || OverUi(mx, my)) return false;
        if (TileAt(mx, my) is not (int x, int y) || !sight.Seen(idx(s, x, y))) return false;
        var foe = s.units.FirstOrDefault(o => o.x == x && o.y == y && o.owner != u.owner && o.carrier == null && canDo(s, new Act { type = "attack", unit = u.id, target = o.id }) == null);
        var fort = foe == null ? s.cities.FirstOrDefault(c => c.x == x && c.y == y && c.owner != u.owner && canDo(s, new Act { type = "attackCity", unit = u.id, city = c.id }) == null) : null;
        if (foe == null && fort == null) return false;
        Preview pv; string them;
        if (foe != null) { pv = previewAttack(s, u, foe); them = unitDefFor(s.players[foe.owner >= 0 ? foe.owner : 0].race, foe.type).name; if (foe.owner < 0) them = unitDef(s, foe).name; }
        else { pv = previewCityAttack(s, u, fort!); them = fort!.name; }
        var rows = new List<(string t, int face, Rgba c)>();
        rows.Add(($"{UnitName(u)}  {pv.attStr:0}   vs   {pv.defStr:0}  {them}", fontBody, Ink));
        string dmg = pv.toWalls > 0 ? $"Walls take {pv.toWalls:0}" : $"{Cap(them)} takes {pv.toDefender:0}";
        if (!pv.ranged) dmg += $"   ·   you take {pv.toAttacker:0}"; else dmg += "   ·   no blow back (ranged)";
        rows.Add((dmg, fontSmall, Ink));
        if (pv.kills) rows.Add((fort != null ? "The city falls to you" : "It will be destroyed", fontSmall, new Rgba(0.55f, 0.95f, 0.5f)));
        else if (pv.dies) rows.Add(("Your unit would fall", fontSmall, new Rgba(1f, 0.42f, 0.32f)));
        foreach (var (t, v) in pv.attLines.Skip(1).Take(4)) rows.Add(($"+ {t}: {v:+0;-0}", fontSmall, new Rgba(0.75f, 0.88f, 1f)));
        foreach (var (t, v) in pv.defLines.Skip(1).Take(4)) rows.Add(($"  {them}: {t} {v:+0;-0}", fontSmall, new Rgba(1f, 0.75f, 0.65f)));
        float w = rows.Max(r => Eng.Width(r.t, r.face)) + 36, h = 30 + rows.Sum(r => Eng.LineHeight(r.face));
        float px = Math.Min(mx + 22, scrW - w - 10), py = Math.Min(my + 18, scrH - h - 10);
        Eng.Box(px, py, w, h, 8, new Rgba(0.07f, 0.07f, 0.08f, 0.95f));
        Eng.Box(px, py, w, 3, 2, pv.kills ? new Rgba(0.55f, 0.95f, 0.5f) : pv.dies ? new Rgba(1f, 0.42f, 0.32f) : Gold);
        float cy = py + 10;
        foreach (var (t, face, c) in rows) { cy += Eng.LineHeight(face); Eng.Text(px + 18, cy, t, face, c); }
        return true;
    }

    void DrawFx()
    {
        DrawTurnBanner();
        attackPreviewShown = DrawAttackPreview();
        if (!attackPreviewShown && pathTip is (int pt, string ptxt) && selUnit != null)
        {
            var pp = FxAt(pt % s.w, pt / s.w, 0.15f);
            if (Project(pp) is Vector2 ps)
            {
                float tw = Eng.Width(ptxt, fontSmall) + 18;
                Eng.Box(ps.X - tw / 2, ps.Y + 14, tw, 24, 12, new Rgba(0.06f, 0.08f, 0.1f, 0.88f));
                Eng.Text(ps.X - tw / 2 + 9, ps.Y + 31, ptxt, fontSmall, new Rgba(0.75f, 0.88f, 1f));
            }
        }
        if (!prefs.effects3d) { fxs.Clear(); return; }
        for (int k = fxs.Count - 1; k >= 0; k--)
        {
            var f = fxs[k];
            float t = (float)(time - f.t0), life = f.kind == 0 ? 1.6f : f.kind == 4 ? 1.5f : 0.6f;
            if (t > life) { fxs.RemoveAt(k); continue; }
            if (t < 0) continue;
            if (Project(f.at + new Vector3(0, f.kind == 0 ? t * 0.55f : 0, 0)) is not Vector2 p) continue;
            float fade = f.kind == 0 ? Math.Clamp((life - t) / 0.5f, 0, 1) : 1 - t / life;
            switch (f.kind)
            {
                case 0:
                {
                                        var fnt = f.text.Length <= 4 ? fontTitle : fontBody;
                    float w = Eng.Width(f.text, fnt);
                    Eng.Text(p.X - w / 2 + 2, p.Y + 2, f.text, fnt, new Rgba(0, 0, 0, 0.75f * fade));
                    Eng.Text(p.X - w / 2, p.Y, f.text, fnt, new Rgba(f.col.r, f.col.g, f.col.b, fade));
                    break;
                }
                case 1:
                {
                    float r = 10 + t / life * 44;
                    Eng.Glow(p.X - 18, p.Y - 18, 36, 36, 40 * (1 - t / life) + 10, new Rgba(1f, 0.75f, 0.35f, fade));
                    Eng.Box(p.X - 9, p.Y - 9, 18, 18, 8.5f, new Rgba(1f, 0.97f, 0.85f, 0.9f * (1 - t / life)));
                    Eng.Ring(p.X - r, p.Y - r * 0.6f, r * 2, r * 1.2f, r * 0.6f, 3, new Rgba(1f, 0.95f, 0.8f, 0.9f * fade));
                    break;
                }
                case 2:
                {
                    for (int j = 0; j < 8; j++)
                    {
                        float a = j / 8f * MathF.Tau + 0.3f, d = 8 + t / life * 60, r = 7 * (1 - t / life) + 2;
                        Eng.Box(p.X + MathF.Cos(a) * d - r, p.Y + MathF.Sin(a) * d * 0.6f - r - t * 20, r * 2, r * 2, r, new Rgba(f.col.r, f.col.g, f.col.b, fade));
                    }
                    float rr = 10 + t / life * 40;
                    Eng.Ring(p.X - rr, p.Y - rr * 0.6f, rr * 2, rr * 1.2f, rr * 0.6f, 3, new Rgba(0.95f, 0.95f, 0.9f, 0.8f * fade));
                    break;
                }
                case 4:
                {
                    float r = 26 + t / life * 30;
                    Eng.Glow(p.X - r, p.Y - r * 0.55f, r * 2, r * 1.1f, r * 0.9f, new Rgba(f.col.r, f.col.g, f.col.b, 0.55f * fade));
                    break;
                }
                case 3:
                {
                    float r = 20 + t / life * 50;
                    Eng.Glow(p.X - r * 0.5f, p.Y - r * 0.3f, r, r * 0.6f, r * 0.8f, new Rgba(f.col.r, f.col.g, f.col.b, 0.6f * fade));
                    Eng.Ring(p.X - r, p.Y - r * 0.6f, r * 2, r * 1.2f, r * 0.6f, 2.5f, new Rgba(1f, 0.95f, 1f, 0.8f * fade));
                    for (int j = 0; j < 6; j++)
                    {
                        float a = j / 6f * MathF.Tau + t * 3, d = r * 0.8f;
                        Eng.Diamond(p.X + MathF.Cos(a) * d, p.Y + MathF.Sin(a) * d * 0.6f - t * 30, 5, new Rgba(1f, 0.95f, 1f, fade));
                    }
                    break;
                }
            }
        }
    }
}
