// The context lenses of the map (ui-map): Settler (how good each explored tile is for a new city), Builder (tiles in the person's
// borders that can still be improved), Threat (where enemy units can go or strike next turn) and Dread (blighted cities, lairs and the
// Citadel's reach). Each works out a colour per tile into View.tint, which both maps draw. Nothing here changes the match: the
// lenses only ask the rules (foundBlock, jobBlock, reachable, tileYield ...).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

/// The lenses' settings, read by the match screen.
public static class Lenses
{
    /// Selecting a settler turns on the Settler lens, a builder the Builder lens; deselecting returns to the lens before.
    /// (A setting another worker exposes in the profile.)
    public static bool Auto = true;
    /// The context lenses, in the order of their keys (4 to 7; 1 to 3 are yields, borders and resources).
    public static readonly string[] MODES = { "settler", "builder", "threat", "dread" };
    public static readonly Dictionary<string, string> ICON = new() { ["settler"] = "settler", ["builder"] = "builder", ["threat"] = "attack", ["dread"] = "dread" };
}

/// What a tile is worth as a city site, and the reasons that weigh most.
public sealed class SiteScore
{
    public double score; public string grade = "poor"; public List<(double n, string text)> reasons = new();
}

public partial class MatchScreen
{
    /// The lens that was on before a settler or builder was selected (Lenses.Auto), and the lens that selection turned on.
    string? lensBefore, autoLens; bool autoActive;
    /// Settler scores of the explored tiles, worked out once for each state of the world (they need ~2,000 tile yields).
    Dictionary<int, SiteScore>? siteCache; string siteSig = "";
    /// Why a tile is marked by the lens on: for the hover card.
    readonly Dictionary<int, List<string>> lensWhy = new();

    /// Turns a context lens on (or off, given the one on, or null); a person's choice ends any automatic lens.
    void SetLensMode(string? mode)
    {
        lens.mode = lens.mode == mode ? null : mode;
        autoActive = false; autoLens = null;
        Sfx.tap();
        refresh();
    }
    /// For tests and the key handler: the lens on, by name (yields | borders | resources toggle; settler | builder | threat | dread select).
    public void PressLens(string k)
    {
        if (k == "yields") lens.yields = !lens.yields;
        else if (k == "borders") lens.borders = !lens.borders;
        else if (k == "resources") lens.resources = !lens.resources;
        else { SetLensMode(k); return; }
        Sfx.tap(); refreshBars(); Map.Repaint(); MinimapDirty();
    }
    public string? LensMode => lens.mode;
    public int LensTiles => Map.View.tint?.Count ?? 0;
    /// The best city site the person knows, as "x,y" (or "none"): for tests and pictures.
    public string BestSite { get { var all = SiteScores(); if (all.Count == 0) return "none"; int i = all.OrderByDescending((kv) => kv.Value.score).First().Key; return $"{i % s.w},{i / s.w}"; } }

    /// Switches the lens with the selection (settler and builder), when Lenses.Auto allows it.
    void AutoLens()
    {
        string? want = null;
        if (Lenses.Auto && sel?.kind == "unit" && unitById(s, sel.id) is Unit u && u.owner == ME)
            want = u.type == "settler" ? "settler" : u.type == "builder" ? "builder" : null;
        if (want != null)
        {
            if (lens.mode == want) return;
            if (!autoActive) lensBefore = lens.mode;
            lens.mode = want; autoLens = want; autoActive = true;
        }
        else if (autoActive)
        {
            if (lens.mode == autoLens) lens.mode = lensBefore;
            autoActive = false; autoLens = null;
        }
    }

    /// Works out the tiles of the lens on into the view (called from refresh).
    void UpdateLensTint()
    {
        AutoLens();
        var v = Map.View;
        lensWhy.Clear();
        if (lens.mode == null) { v.tint = null; v.tintText = null; return; }
        var tint = new Dictionary<int, string>(); var text = new Dictionary<int, string>();
        var explored = s.players[ME].explored;
        bool known(int i) => Map.Reveal || (i < explored.Count && explored[i] != 0);
        void why(int i, string t) { if (!lensWhy.TryGetValue(i, out var l)) lensWhy[i] = l = new List<string>(); if (!l.Contains(t)) l.Add(t); }
        switch (lens.mode)
        {
            case "settler":
            {
                foreach (var (i, sc) in SiteScores())
                {
                    tint[i] = sc.grade == "good" ? "rgba(96,205,98,0.5)" : sc.grade == "fair" ? "rgba(232,190,72,0.42)" : "rgba(214,92,72,0.34)";
                    if (sc.grade != "poor") text[i] = N(Math.Round(sc.score));
                }
                break;
            }
            case "builder":
            {
                for (int i = 0; i < s.tiles.Count; i++)
                {
                    if (!known(i) || tileOwner(s, s.tiles[i]) != ME) continue;
                    var jobs = BuildJobs(i);
                    if (jobs.Count == 0) continue;
                    tint[i] = jobs.Contains("repair") ? "rgba(240,140,80,0.5)" : "rgba(80,196,214,0.45)";
                    why(i, T.mapx.canBuild(string.Join(", ", jobs.Select(JobName))));
                }
                break;
            }
            case "threat":
            {
                var occ = occupancy(s);
                foreach (var e in s.units.ToList())
                {
                    if (e.carrier != null || isCivilian(e) || !hostile(s, e.owner, ME)) continue;
                    int ei = idx(s, e.x, e.y);
                    if (!Map.Reveal && (vis.Length <= ei || vis[ei] == 0 || !canSeeUnit(s, ME, e))) continue;
                    var d = unitDef(s, e);
                    string who = $"{unitSide(e)} {d.name}";
                    // where it could stand next turn, with its moves whole again
                    double was = e.moves;
                    Dictionary<int, double> reach;
                    try { e.moves = d.move; reach = reachable(s, e, occ); }
                    catch (Exception) { reach = new Dictionary<int, double>(); }
                    finally { e.moves = was; }
                    reach[ei] = 0;
                    int r = d.ranged > 0 && d.range > 0 ? d.range : 1;
                    foreach (int i in reach.Keys)
                    {
                        if (!known(i)) continue;
                        tint[i] = "rgba(240,150,60,0.42)"; why(i, T.mapx.threatReach(who));
                    }
                    foreach (int i in reach.Keys)
                        foreach (int k in within(s, i % s.w, i / s.w, r))
                        {
                            if (!known(k) || reach.ContainsKey(k)) continue;
                            if (!tint.TryGetValue(k, out var was2) || was2 != "rgba(240,150,60,0.42)") tint[k] = "rgba(226,64,52,0.4)";
                            why(k, T.mapx.threatStrike(who));
                        }
                }
                break;
            }
            case "dread":
            {
                foreach (var c in s.cities)
                {
                    int ci = idx(s, c.x, c.y);
                    if (!known(ci)) continue;
                    if (c.dark)
                    {
                        foreach (int k in within(s, c.x, c.y, CITADEL_BLIGHT_REACH)) if (known(k)) { tint.TryAdd(k, "rgba(120,60,150,0.3)"); why(k, T.mapx.citadelReach); }
                        tint[ci] = "rgba(80,20,110,0.6)"; why(ci, T.mapx.citadelHere);
                    }
                    if ((c.blightedUntil ?? -1) >= s.turn)
                        for (int i = 0; i < s.tiles.Count; i++)
                            if (s.tiles[i].city == c.id && known(i)) { tint[i] = "rgba(150,70,170,0.5)"; why(i, T.mapx.blighted(c.blightedUntil!.Value)); }
                }
                for (int i = 0; i < s.tiles.Count; i++)
                    if (s.tiles[i].lair && known(i)) { tint[i] = "rgba(200,48,48,0.55)"; why(i, T.mapx.lairHere); }
                break;
            }
        }
        v.tint = tint; v.tintText = text.Count > 0 ? text : null;
    }

    /// The jobs a builder of the person's could do on a tile now (not roads, which go anywhere).
    List<string> BuildJobs(int i) => BUILDER_JOBS.Where((j) => j != "road" && jobBlock(s, ME, i, j) == null).ToList();
    static string JobName(string j) => T.match.job.TryGetValue(j, out var jn) ? jn : IMPROVEMENTS.TryGetValue(j, out var d) && d != null ? d.name : j;

    /// City-site scores of the explored land, graded against the best site known (the computer's own weighing, with its reasons).
    Dictionary<int, SiteScore> SiteScores()
    {
        var explored = s.players[ME].explored;
        int known = 0; foreach (var e in explored) if (e != 0) known++;
        string sig = $"{s.turn}|{s.cities.Count}|{known}|{Map.Reveal}|{s.players[ME].techs.Count}";
        if (siteCache != null && sig == siteSig) return siteCache;
        var all = new Dictionary<int, SiteScore>();
        for (int i = 0; i < s.tiles.Count; i++)
        {
            if (!Map.Reveal && (i >= explored.Count || explored[i] == 0)) continue;
            var sc = Site(i);
            if (sc != null) all[i] = sc;
        }
        double best = all.Count > 0 ? all.Values.Max((x) => x.score) : 0;
        foreach (var sc in all.Values) sc.grade = best > 0 && sc.score >= best * 0.82 ? "good" : best > 0 && sc.score >= best * 0.6 ? "fair" : "poor";
        siteSig = sig; siteCache = all;
        return all;
    }
    /// One tile as a city site, or null where no city may be founded (Engine.foundBlock). Mirrors the computer's weighing of sites.
    SiteScore? Site(int i)
    {
        int x = i % s.w, y = i / s.w;
        if (foundBlock(s, ME, x, y) != null) return null;
        var explored = s.players[ME].explored;
        double yields = 0, gold = 0, res = 0, claimed = 0, volcano = 0;
        foreach (int k in within(s, x, y, 2))
        {
            if (!Map.Reveal && (k >= explored.Count || explored[k] == 0)) continue;
            var tk = s.tiles[k];
            if (tk.city != null) { claimed -= 1; continue; }
            var ty = tileYield(s, ME, tk);
            yields += ty.Get("food", 0) + ty.Get("production", 0); gold += ty.Get("gold", 0) * 0.5;
            if (!string.IsNullOrEmpty(tk.resource) && resourceVisible(s, ME, tk)) res += RESOURCE_KIND[tk.resource!] == "luxury" ? 3 : 2;
            if (tk.volcano && dist(s, x, y, k % s.w, k / s.w) <= 1) volcano -= 4;
        }
        var sc = new SiteScore();
        void add(double n, string text) { if (n != 0) { sc.score += n; sc.reasons.Add((n, text)); } }
        add(yields, T.mapx.rFood(yields)); add(gold, T.mapx.rGold(gold)); add(res, T.mapx.rRes(res)); add(claimed, T.mapx.rClaimed(claimed)); add(volcano, T.mapx.rVolcano(volcano));
        var t = s.tiles[i]; var near = neighbors(s, i);
        if (t.river || near.Any((n) => s.tiles[n].river || s.tiles[n].feature == "oasis")) add(5, T.mapx.rWater);
        var rule = ruleOf(s, ME);
        if (rule == "tidal" && !near.Any((n) => isWater(s.tiles[n]))) add(-6, T.mapx.rNoCoast);
        else if (near.Any((n) => isWater(s.tiles[n]))) add(1.5, T.mapx.rCoast);
        if (rule == "flight" && within(s, x, y, 2).Any((k) => s.tiles[k].terrain == "mountain")) add(6, T.mapx.rPeaks);
        var cap = capitalOf(s, ME);
        if (cap != null)
        {
            int far = dist(s, cap.x, cap.y, x, y);
            double loss = distanceLoss(far) * 3 + (far > LOYAL_REACH && s.players[ME].government == "monarchy" ? 3 : 0);
            add(-loss, T.mapx.rFar(-loss));
        }
        sc.reasons.Sort((a, b) => Math.Abs(b.n).CompareTo(Math.Abs(a.n)));
        return sc;
    }
    /// The settler lens's word on a tile, for the hover card: its grade and score, and the three reasons that weigh most.
    List<string> SiteLines(int i)
    {
        var lines = new List<string>();
        var all = SiteScores();
        if (all.TryGetValue(i, out var sc))
        {
            lines.Add(T.mapx.siteScore(T.mapx.grade[sc.grade], Math.Round(sc.score)));
            lines.AddRange(sc.reasons.Take(3).Select((r) => r.text));
        }
        else
        {
            var why = foundBlock(s, ME, i % s.w, i / s.w);
            if (why != null) lines.Add(T.mapx.cannotSettle(why));
        }
        return lines;
    }
    /// What the lens on says about a tile, for the hover card.
    List<string> LensLines(int i) => lens.mode == "settler" ? SiteLines(i) : lensWhy.TryGetValue(i, out var l) ? l.Take(3).ToList() : new List<string>();

    /// The lens buttons for the context lenses and the pins, after the three of the tray (MatchScreen.refreshBars).
    IEnumerable<Control> ContextLensButtons()
    {
        int key = 4;
        foreach (string k in Lenses.MODES)
        {
            bool on = lens.mode == k;
            string what = T.mapx.lensWhat[k];
            if (k == "dread") what += $" · {T.mapx.dreadNow(Math.Floor(s.dark.dread))}";
            yield return Ui.Icon(Lenses.ICON[k], $"lens-{k}", T.mapx.lensTip(T.mapx.lens[k], what, on, key++), () => SetLensMode(k), null, "round", on ? "on" : "quiet");
        }
        yield return Ui.Icon("target", "lens-pins", T.mapx.lensTip(T.mapx.lens["pins"], T.mapx.lensWhat["pins"], pinsPanel?.Visible == true, 8).Replace(" (8)", ""), () => TogglePins(), null, "round", pinsPanel?.Visible == true ? "on" : "quiet");
    }

    // keys: map
    /// The lens keys: 1 yields, 2 borders, 3 resources, 4 settler, 5 builder, 6 threat, 7 dread. Returns false for other keys.
    bool MapKey(Key key)
    {
        int n = key switch { Key.Key1 or Key.Kp1 => 1, Key.Key2 or Key.Kp2 => 2, Key.Key3 or Key.Kp3 => 3, Key.Key4 or Key.Kp4 => 4, Key.Key5 or Key.Kp5 => 5, Key.Key6 or Key.Kp6 => 6, Key.Key7 or Key.Kp7 => 7, _ => 0 };
        if (n == 0) return false;
        PressLens(n switch { 1 => "yields", 2 => "borders", 3 => "resources", _ => Lenses.MODES[n - 4] });
        return true;
    }
}
