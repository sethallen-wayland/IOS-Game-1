// The map lenses (after the Godot game's Lenses.cs): Settler (how good each explored tile is for a new city, with its score),
// Builder (tiles in the player's borders that can still be improved), Threat (where enemy units can go or strike next turn)
// and Dread (the Citadel's reach, blighted land and lairs). Keys 4 to 7 turn them on and off; choosing a settler or a
// builder turns on its lens until it is no longer chosen. Each lens tints tiles; nothing here changes the match.
using System.Numerics;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Fjell;

public sealed partial class Game
{
    static readonly string[] LensModes = { "settler", "builder", "threat", "dread" };
    static readonly Dictionary<string, string> LensName = new() { ["settler"] = "Settler lens: where to found a city", ["builder"] = "Builder lens: tiles that can be improved", ["threat"] = "Threat lens: where enemies can reach or strike", ["dread"] = "Dread lens: the Citadel, blight and lairs" };
    string? lensMode, lensBefore, autoLens; bool autoActive;
    int fillMesh = -1;
    Dictionary<int, (double score, string grade)>? siteCache; string siteSig = "";
    readonly Dictionary<int, uint> lensTint = new();
    string lensSig = "";

    void LensKeys()
    {
        for (int n = 4; n <= 7; n++)
            if (keysNow.Contains('0' + n)) { keysNow.Remove('0' + n); var k = LensModes[n - 4]; lensMode = lensMode == k ? null : k; autoActive = false; autoLens = null; Sfx.Tap(); lensSig = ""; }
        // a settler or builder chosen turns on its lens, and leaving it returns to the lens before
        string? want = selUnit is int id && unitById(s, id) is Unit u && u.owner == sight.player ? (u.type == "settler" ? "settler" : u.type == "builder" ? "builder" : null) : null;
        if (want != null) { if (lensMode != want) { if (!autoActive) lensBefore = lensMode; lensMode = want; autoLens = want; autoActive = true; } }
        else if (autoActive) { if (lensMode == autoLens) lensMode = lensBefore; autoActive = false; autoLens = null; }
    }

    void DrawLens()
    {
        if (!Human) return;
        LensKeys();
        if (lensMode == null) return;
        if (fillMesh < 0)
        {
            var m = new Mb { Jit = 0 };
            for (int k = 0; k < 6; k++) m.Tri(Vector3.Zero, Hex3.Cnr[(k + 1) % 6] * 0.97f, Hex3.Cnr[k] * 0.97f, Col.White, new Vector3(0, -1, 0));
            fillMesh = m.Upload(Surface.Unlit);
        }
        int known = 0; foreach (var e in s.players[sight.player].explored) if (e != 0) known++;
        string sig = $"{lensMode}|{s.turn}|{s.units.Count}|{s.cities.Count}|{known}|{s.log.Count}";
        if (sig != lensSig) { lensSig = sig; LensTint(); }
        var copies = new List<Copy>();
        foreach (var (i, col) in lensTint)
        {
            int x = i % s.w, y = i / s.w;
            var p = land.Nearest(Hex3.Centre(x, y), look); p.Y = Hex3.TopY(s.tiles[i]) + 0.025f;
            if (!models.View!.Value.Holds(p.X, p.Z, 1.2f)) continue;
            var k = Shapes.At(p.X, p.Y, p.Z);
            k.r = ((col >> 24) & 255) / 255f; k.g = ((col >> 16) & 255) / 255f; k.b = ((col >> 8) & 255) / 255f; k.a = (col & 255) / 255f;
            copies.Add(k);
        }
        Eng.Put(fillMesh, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(copies));
    }

    /// The lens's name, under the top bar, and the settler lens's scores over the good and fair sites.
    void LensLabels()
    {
        if (!Human || lensMode == null) return;
        string t = LensName[lensMode] + (autoActive ? "" : $"  ({Array.IndexOf(LensModes, lensMode) + 4} to close)");
        float tw = Eng.Width(t, fontSmall) + 24;
        if (casting == null)   // a spell being aimed has the line under the bar to itself
        {
            Eng.Box((scrW - tw) / 2, 64, tw, 26, 13, new Rgba(0.07f, 0.07f, 0.08f, 0.88f));
            Eng.Text((scrW - tw) / 2 + 12, 82, t, fontSmall, Gold);
        }
        if (lensMode != "settler" || siteCache == null || zoom < 0.7f) return;
        foreach (var (i, sc) in siteCache)
        {
            if (sc.grade == "poor") continue;
            var p = land.Nearest(Hex3.Centre(i % s.w, i / s.w), look); p.Y = Hex3.TopY(s.tiles[i]) + 0.05f;
            if (Project(p) is not Vector2 sp || sp.X < 0 || sp.Y < 90 || sp.X > scrW || sp.Y > scrH) continue;
            string n = $"{Math.Round(sc.score)}";
            float w = Eng.Width(n, fontSmall);
            Eng.Text(sp.X - w / 2 + 1, sp.Y + 6, n, fontSmall, new Rgba(0, 0, 0, 0.7f));
            Eng.Text(sp.X - w / 2, sp.Y + 5, n, fontSmall, new Rgba(1, 1, 1, 0.95f));
        }
    }

    void LensTint()
    {
        lensTint.Clear();
        int me = sight.player;
        switch (lensMode)
        {
            case "settler":
                foreach (var (i, sc) in SiteScores()) lensTint[i] = sc.grade == "good" ? 0x60cd6280u : sc.grade == "fair" ? 0xe8be486bu : 0xd65c4857u;
                break;
            case "builder":
                for (int i = 0; i < s.tiles.Count; i++)
                {
                    if (!sight.Known(i) || tileOwner(s, s.tiles[i]) != me) continue;
                    var jobs = BUILDER_JOBS.Where(j => j != "road" && jobBlock(s, me, i, j) == null).ToList();
                    if (jobs.Count > 0) lensTint[i] = jobs.Contains("repair") ? 0xf08c5080u : 0x50c4d673u;
                }
                break;
            case "threat":
            {
                var occ = occupancy(s);
                foreach (var e in s.units.ToList())
                {
                    if (e.carrier != null || isCivilian(e) || !hostile(s, e.owner, me)) continue;
                    int ei = idx(s, e.x, e.y);
                    if (!sight.Seen(ei) || !(sight.reveal || canSeeUnit(s, me, e))) continue;
                    var d = unitDef(s, e);
                    double was = e.moves; Dictionary<int, double> reach;
                    try { e.moves = d.move; reach = reachable(s, e, occ); } catch (Exception) { reach = new(); } finally { e.moves = was; }
                    reach[ei] = 0;
                    int r = d.ranged > 0 && d.range > 0 ? d.range : 1;
                    foreach (int i in reach.Keys) if (sight.Known(i)) lensTint[i] = 0xf0963c6bu;
                    foreach (int i in reach.Keys) foreach (int k in within(s, i % s.w, i / s.w, r))
                        if (sight.Known(k) && !reach.ContainsKey(k) && (!lensTint.TryGetValue(k, out var c0) || c0 != 0xf0963c6bu)) lensTint[k] = 0xe2403466u;
                }
                break;
            }
            case "dread":
                foreach (var c in s.cities)
                {
                    int ci = idx(s, c.x, c.y);
                    if (!sight.Known(ci)) continue;
                    if (c.dark) { foreach (int k in within(s, c.x, c.y, CITADEL_BLIGHT_REACH)) if (sight.Known(k)) lensTint.TryAdd(k, 0x783c964du); lensTint[ci] = 0x50146e99u; }
                    if ((c.blightedUntil ?? -1) >= s.turn) for (int i = 0; i < s.tiles.Count; i++) if (s.tiles[i].city == c.id && sight.Known(i)) lensTint[i] = 0x9646aa80u;
                }
                for (int i = 0; i < s.tiles.Count; i++) if (s.tiles[i].lair && sight.Known(i)) lensTint[i] = 0xc830308cu;
                break;
        }
    }

    /// City-site scores of the explored land, graded against the best site known (the computer's own weighing of sites).
    Dictionary<int, (double score, string grade)> SiteScores()
    {
        int me = sight.player;
        var explored = s.players[me].explored;
        int known = 0; foreach (var e in explored) if (e != 0) known++;
        string sig = $"{s.turn}|{s.cities.Count}|{known}|{s.players[me].techs.Count}";
        if (siteCache != null && sig == siteSig) return siteCache;
        var raw = new Dictionary<int, double>();
        var cap = capitalOf(s, me);
        string? rule = ruleOf(s, me);
        for (int i = 0; i < s.tiles.Count; i++)
        {
            if (!sight.Known(i)) continue;
            int x = i % s.w, y = i / s.w;
            if (foundBlock(s, me, x, y) != null) continue;
            double score = 0;
            foreach (int k in within(s, x, y, 2))
            {
                if (!sight.Known(k)) continue;
                var tk = s.tiles[k];
                if (tk.city != null) { score -= 1; continue; }
                var ty = tileYield(s, me, tk);
                score += ty.Get("food", 0) + ty.Get("production", 0) + ty.Get("gold", 0) * 0.5;
                if (!string.IsNullOrEmpty(tk.resource) && resourceVisible(s, me, tk)) score += RESOURCE_KIND[tk.resource!] == "luxury" ? 3 : 2;
                if (tk.volcano && dist(s, x, y, k % s.w, k / s.w) <= 1) score -= 4;
            }
            var t = s.tiles[i]; var near = neighbors(s, i);
            if (t.river || near.Any(n => s.tiles[n].river || s.tiles[n].feature == "oasis")) score += 5;
            if (rule == "tidal" && !near.Any(n => isWater(s.tiles[n]))) score -= 6;
            else if (near.Any(n => isWater(s.tiles[n]))) score += 1.5;
            if (rule == "flight" && within(s, x, y, 2).Any(k => s.tiles[k].terrain == "mountain")) score += 6;
            if (cap != null) score -= distanceLoss(dist(s, cap.x, cap.y, x, y)) * 3;
            raw[i] = score;
        }
        double best = raw.Count > 0 ? raw.Values.Max() : 0;
        siteCache = raw.ToDictionary(kv => kv.Key, kv => (kv.Value, best > 0 && kv.Value >= best * 0.82 ? "good" : best > 0 && kv.Value >= best * 0.6 ? "fair" : "poor"));
        siteSig = sig;
        return siteCache;
    }
}
