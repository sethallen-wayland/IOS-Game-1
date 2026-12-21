// The encyclopedia: a page for every unit, building, quarter, wonder, tech, tradition, policy card, government, spell, race,
// terrain, feature, resource and improvement, made from the rules' own tables (Meridian.Core/Data.cs and the races), with the real
// numbers for the person's people, and short pages on the rules themselves. Pages link to each other; the same links underline the
// game's words in the rich tooltips (RichTips.cs). The panel itself (openPedia) is at the end, as part of the match screen.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

/// One page: what it is (`Cat`), its name and picture, a line that sums it up, facts (a name and a value, the value linked),
/// paragraphs, and the pages it leads to.
public sealed class PediaEntry
{
    public string Id = "", Cat = "", Title = "", Icon = "compass", Summary = "";
    public bool Mono = true;
    public List<(string label, string value)> Facts = new();
    public List<string> Text = new();
    public List<string> Related = new();
    /// Words in other text that link here (besides the title).
    public List<string> Words = new();
}

public static class Pedia
{
    /// Every page, by id ("unit:warrior", "tech:bronze", "concept:loyalty" ...), in the order they are listed.
    public static readonly Dictionary<string, PediaEntry> Entries = new();
    public static readonly List<PediaEntry> Order = new();
    /// Words that link to a page, by their first letter (lower case), longest first: (word, page, whether case must match).
    public static Dictionary<char, List<(string word, string id, bool exact)>> Keywords { get; private set; } = new();
    static string builtFor = "";

    public static PediaEntry? Get(string id) => Entries.TryGetValue(id, out var e) ? e : null;
    static string N(double n) => Js.Str(n);
    static string Yields(JsMap<double>? y) => y == null ? "" : string.Join(", ", y.Where((kv) => kv.Value != 0).Select((kv) => $"{T.signed(kv.Value)} {T.match.yieldName[kv.Key].ToLowerInvariant()}"));

    /// Makes the pages for a match: the numbers are those of the person's people (`race`). Made once per race, and afresh (`fresh`)
    /// when the encyclopedia opens, since some costs change as a match goes on.
    public static void Build(State s, int me, bool fresh = false)
    {
        string race = s.players[me].race;
        if (!fresh && builtFor == race && Entries.Count > 0) return;
        builtFor = race;
        Entries.Clear(); Order.Clear();
        void add(PediaEntry e) { if (Entries.ContainsKey(e.Id)) return; Entries[e.Id] = e; Order.Add(e); }
        string techName(string? id) => id != null && TECHS.TryGetValue(id, out var t) && t != null ? t.name : T.panels.pedia.none;
        var R = RACES[race];

        // ---- the rules ----
        foreach (var (id, title, words, text) in T.panels.pedia.concepts)
        {
            var paras = text();
            add(new PediaEntry { Id = $"concept:{id}", Cat = "concept", Title = title, Icon = "compass", Summary = paras[0], Text = paras.Skip(1).ToList(), Words = words.ToList() });
        }
        // ---- units ----
        foreach (var (type, b) in UNITS)
        {
            if (b.onlyRace != null && b.onlyRace != race && !b.special) continue;
            var d = unitDefFor(race, type);
            var e = new PediaEntry { Id = $"unit:{type}", Cat = "unit", Title = d.name, Icon = Icons.ForItem("unit", type), Summary = Y(d.note) ? d.note! : $"{T.match.cls.GetValueOrDefault(d.cls, d.cls)} · {T.match.tier(d.tier)}" };
            e.Facts.Add((T.panels.pedia.cls, T.match.cls.GetValueOrDefault(d.cls, d.cls)));
            if (d.strength > 0) e.Facts.Add((T.panels.pedia.strength, N(d.strength)));
            if (d.ranged > 0) e.Facts.Add((T.panels.pedia.ranged, T.panels.pedia.range(d.ranged, d.range)));
            e.Facts.Add((T.panels.pedia.moves, N(d.move)));
            e.Facts.Add((T.panels.pedia.sight, N(d.sight)));
            e.Facts.Add((T.panels.pedia.cost, T.panels.pedia.costProd(d.cost)));
            if (d.upkeep > 0) e.Facts.Add((T.panels.pedia.upkeep, T.panels.pedia.goldTurn(d.upkeep)));
            if ((d.manaUpkeep ?? 0) > 0) e.Facts.Add((T.panels.pedia.upkeep, T.panels.pedia.manaTurn(d.manaUpkeep!.Value)));
            if ((d.manaCost ?? 0) > 0) e.Facts.Add((T.panels.pedia.manaCost, N(d.manaCost!.Value)));
            if (d.needs != null && d.needs.Any((kv) => kv.Value > 0)) e.Facts.Add((T.panels.pedia.needs, string.Join(", ", d.needs.Where((kv) => kv.Value > 0).Select((kv) => $"{N(kv.Value)} {RESOURCE_NAME[kv.Key]}"))));
            if (d.tech != null) { e.Facts.Add((T.panels.pedia.tech, techName(d.tech))); e.Related.Add($"tech:{d.tech}"); }
            if (d.upgradesTo != null && UNITS.ContainsKey(d.upgradesTo)) { e.Facts.Add((T.panels.pedia.upgrades, unitDefFor(race, d.upgradesTo).name)); e.Related.Add($"unit:{d.upgradesTo}"); }
            if (d.needs != null) foreach (var kv in d.needs) if (kv.Value > 0) e.Related.Add($"res:{kv.Key}");
            if (b.special && b.onlyRace != null) { e.Text.Add(T.panels.pedia.onlyRace(RACES[b.onlyRace].name)); e.Related.Add($"race:{b.onlyRace}"); }
            foreach (var (rid, rd) in RACES)
                if (rid != race && rd.units.TryGetValue(type, out var o)) { e.Text.Add(T.panels.pedia.raceVersion(rd.name, o.name, o.note)); e.Related.Add($"race:{rid}"); }
            if (d.cls != "civilian") e.Related.Add("concept:combat");
            if (d.upkeep > 0) e.Related.Add("concept:upkeep");
            add(e);
        }
        // ---- quarters and buildings ----
        foreach (var q in QUARTER_LIST)
        {
            var d = QUARTERS[q];
            var e = new PediaEntry { Id = $"quarter:{q}", Cat = "quarter", Title = d.name, Icon = Icons.ForItem("quarter", q), Summary = Yields(d.@base) is string y && y != "" ? $"{y} · {d.adjacency}" : d.adjacency };
            e.Facts.Add((T.panels.pedia.cost, T.panels.pedia.costProd(d.cost)));
            e.Facts.Add((T.panels.pedia.tech, techName(d.tech))); e.Related.Add($"tech:{d.tech}");
            if (Yields(d.@base) != "") e.Facts.Add((T.panels.pedia.yields, Yields(d.@base)));
            e.Facts.Add((T.panels.pedia.adjacency, d.adjacency));
            var inIt = BUILDING_LIST.Where((b) => b.quarter == q).ToList();
            if (inIt.Count > 0) e.Facts.Add((T.panels.pedia.buildings, string.Join(", ", inIt.Select((b) => buildingDefFor(race, b.id).name))));
            foreach (var b in inIt) e.Related.Add($"building:{b.id}");
            add(e);
        }
        foreach (var bd in BUILDING_LIST)
        {
            var d = buildingDefFor(race, bd.id);
            var e = new PediaEntry { Id = $"building:{bd.id}", Cat = "building", Title = d.name, Icon = Icons.ForItem("building", bd.id), Summary = d.desc };
            e.Facts.Add((T.panels.pedia.cost, T.panels.pedia.costProd(d.cost)));
            e.Facts.Add((T.panels.pedia.tech, techName(d.tech))); e.Related.Add($"tech:{d.tech}");
            if (Yields(d.yields) != "") e.Facts.Add((T.panels.pedia.yields, Yields(d.yields)));
            if ((d.housing ?? 0) != 0) e.Facts.Add((T.panels.pedia.housing, T.signed(d.housing!.Value)));
            if ((d.contentment ?? 0) != 0) e.Facts.Add((T.panels.pedia.contentment, T.signed(d.contentment!.Value)));
            if (d.upkeep > 0) e.Facts.Add((T.panels.pedia.upkeep, T.panels.pedia.goldTurn(d.upkeep)));
            if (d.quarter != null) { e.Facts.Add((T.panels.pedia.quarter, QUARTERS[d.quarter].name)); e.Related.Add($"quarter:{d.quarter}"); }
            if (d.after != null && BUILDINGS.ContainsKey(d.after)) { e.Facts.Add((T.panels.pedia.after, buildingDefFor(race, d.after).name)); e.Related.Add($"building:{d.after}"); }
            foreach (var (rid, rd) in RACES)
                if (rid != race && rd.building.replaces == bd.id) { e.Text.Add(T.panels.pedia.raceBuilding(rd.name, rd.building.name, rd.building.desc)); e.Related.Add($"race:{rid}"); }
            add(e);
        }
        // ---- wonders ----
        foreach (var w in WONDERS.Append(GREAT_WORK))
        {
            var e = new PediaEntry { Id = $"wonder:{w.id}", Cat = "wonder", Title = w.name, Icon = Icons.ForItem("wonder", w.id), Summary = w.desc };
            e.Facts.Add((T.panels.pedia.cost, T.panels.pedia.costProd(w.cost)));
            e.Facts.Add((T.panels.pedia.tech, techName(w.tech))); e.Related.Add($"tech:{w.tech}");
            if (Yields(w.yields) != "") e.Facts.Add((T.panels.pedia.yields, Yields(w.yields)));
            if ((w.housing ?? 0) != 0) e.Facts.Add((T.panels.pedia.housing, T.signed(w.housing!.Value)));
            var place = new List<string>();
            if (w.coastal) place.Add(T.panels.pedia.placeCoast);
            if (w.mountain) place.Add(T.panels.pedia.placeMountain);
            if (w.oasis) place.Add(T.panels.pedia.placeOasis);
            if (w.volcano) place.Add(T.panels.pedia.placeVolcano);
            if (w.fields) place.Add(T.panels.pedia.placeFields);
            if (w.quarter != null) { place.Add(T.panels.pedia.placeBeside(QUARTERS[w.quarter].name)); e.Related.Add($"quarter:{w.quarter}"); }
            e.Facts.Add((T.panels.pedia.placed, place.Count > 0 ? string.Join("; ", place) : T.panels.pedia.placeAnywhere));
            if (w.id != GREAT_WORK.id) e.Facts.Add((T.panels.pedia.fame, T.panels.pedia.wonderFame(WONDER_FAME)));
            else e.Related.Add("concept:victories");
            add(e);
        }
        // ---- techs ----
        foreach (var t in TECH_LIST)
        {
            var e = new PediaEntry { Id = $"tech:{t.id}", Cat = "tech", Title = t.name, Icon = Icons.TECH_ICON.GetValueOrDefault(t.id, "flask"), Summary = t.unlocks };
            e.Facts.Add((T.panels.pedia.tier, $"{T.match.tier(t.tier)} · {AGES[Math.Clamp(t.tier - 1, 0, AGES.Length - 1)]}"));
            e.Facts.Add((T.panels.pedia.cost, T.panels.pedia.costLore(techCostFor(s, me, t.id))));
            if (t.requires.Count > 0) e.Facts.Add((T.panels.pedia.requires, string.Join(", ", t.requires.Select((r) => TECHS[r].name))));
            var next = TECH_LIST.Where((x) => x.requires.Contains(t.id)).ToList();
            if (next.Count > 0) e.Facts.Add((T.panels.pedia.leadsTo, string.Join(", ", next.Select((x) => x.name))));
            var un = Unlocks(race, t.id);
            if (un.Count > 0) e.Facts.Add((T.panels.pedia.unlocks, string.Join(", ", un.Select((u) => u.name))));
            if (BOOSTS_TEXT(t.id) is string bt) e.Facts.Add((T.panels.pedia.boost, bt));
            foreach (var r in t.requires) e.Related.Add($"tech:{r}");
            foreach (var u in un) if (u.id != null) e.Related.Add(u.id);
            foreach (var x in next) e.Related.Add($"tech:{x.id}");
            add(e);
        }
        // ---- traditions, governments, policies ----
        foreach (var t in TRADITION_LIST)
        {
            var e = new PediaEntry { Id = $"trad:{t.id}", Cat = "trad", Title = t.name, Icon = Icons.TRADITION_ICON.GetValueOrDefault(t.id, "records"), Summary = t.unlocks };
            e.Facts.Add((T.panels.pedia.tier, T.match.tier(t.tier)));
            e.Facts.Add((T.panels.pedia.cost, T.panels.pedia.costCulture(traditionCostFor(s, me, t.id))));
            if (t.requires.Count > 0) e.Facts.Add((T.panels.pedia.requires, string.Join(", ", t.requires.Where((r) => TRADITIONS.ContainsKey(r)).Select((r) => TRADITIONS[r].name))));
            var govs = GOVERNMENTS.Where((g) => g.tradition == t.id).ToList();
            if (govs.Count > 0) e.Facts.Add((T.panels.pedia.governments, string.Join(", ", govs.Select((g) => g.name))));
            var pols = POLICIES.Where((p) => p.tradition == t.id).ToList();
            if (pols.Count > 0) e.Facts.Add((T.panels.pedia.policies, string.Join(", ", pols.Select((p) => p.name))));
            if (BOOSTS_TEXT(t.id) is string bt) e.Facts.Add((T.panels.pedia.boost, bt));
            foreach (var r in t.requires) if (TRADITIONS.ContainsKey(r)) e.Related.Add($"trad:{r}");
            foreach (var g in govs) e.Related.Add($"gov:{g.id}");
            foreach (var p in pols) e.Related.Add($"policy:{p.id}");
            add(e);
        }
        foreach (var g in GOVERNMENTS)
        {
            var e = new PediaEntry { Id = $"gov:{g.id}", Cat = "gov", Title = g.name, Icon = "government", Summary = g.desc };
            e.Facts.Add((T.panels.pedia.cost, g.cost));
            e.Facts.Add((T.panels.pedia.slots, T.panels.pedia.slotCount(g.martial, g.economic, g.civic, g.wild)));
            e.Facts.Add((T.panels.pedia.tier, T.match.tier(g.tier)));
            if (g.tradition != null && TRADITIONS.ContainsKey(g.tradition)) { e.Facts.Add((T.panels.pedia.given, TRADITIONS[g.tradition].name)); e.Related.Add($"trad:{g.tradition}"); }
            e.Related.Add("concept:turmoil");
            add(e);
        }
        foreach (var p in POLICIES)
        {
            var e = new PediaEntry { Id = $"policy:{p.id}", Cat = "policy", Title = p.name, Icon = "policy", Summary = p.desc };
            e.Facts.Add((T.panels.pedia.slot, T.match.realm.slotName.GetValueOrDefault(p.slot, p.slot)));
            if (p.tradition != null && TRADITIONS.ContainsKey(p.tradition)) { e.Facts.Add((T.panels.pedia.given, TRADITIONS[p.tradition].name)); e.Related.Add($"trad:{p.tradition}"); }
            if (p.legacyOf != null && GOVERNMENT_BY_ID.ContainsKey(p.legacyOf)) { e.Facts.Add((T.panels.pedia.legacy, GOVERNMENT_BY_ID[p.legacyOf].name)); e.Related.Add($"gov:{p.legacyOf}"); }
            add(e);
        }
        // ---- spells ----
        foreach (var sp in SPELLS)
        {
            var e = new PediaEntry { Id = $"spell:{sp.id}", Cat = "spell", Title = sp.name, Icon = Icons.ForSpell(sp.id, sp.school), Summary = sp.desc };
            e.Facts.Add((T.panels.pedia.school, SCHOOL_BY_ID.TryGetValue(sp.school, out var sc) && sc != null ? sc.name : sp.school));
            e.Facts.Add((T.panels.pedia.tier, T.match.tier(sp.tier)));
            e.Facts.Add((T.panels.pedia.mana, N(sp.cost)));
            if (sp.crystal > 0) e.Facts.Add((T.panels.pedia.crystal, N(sp.crystal)));
            if (sp.dread > 0) e.Facts.Add((T.panels.pedia.dread, N(sp.dread)));
            e.Facts.Add((T.panels.pedia.cooldown, T.panels.pedia.turnsN(sp.cooldown)));
            e.Facts.Add((T.panels.pedia.target, T.panels.pedia.targets.GetValueOrDefault(sp.target, sp.target)));
            e.Facts.Add((T.panels.pedia.tech, techName(sp.tech))); e.Related.Add($"tech:{sp.tech}");
            if (sp.dread > 0) e.Related.Add("concept:dread");
            add(e);
        }
        // ---- races ----
        foreach (var rid in RACE_LIST)
        {
            var rd = RACES[rid];
            var e = new PediaEntry { Id = $"race:{rid}", Cat = "race", Title = rd.name, Icon = $"em-{rid}", Summary = rd.ruleText };
            if (rd.units.Count > 0) e.Facts.Add((T.panels.pedia.units, string.Join(", ", rd.units.Select((kv) => kv.Value.name))));
            e.Facts.Add((T.panels.pedia.building, $"{rd.building.name} ({rd.building.desc})"));
            foreach (var (k, o) in rd.units) e.Text.Add($"{o.name}: {o.note}.");
            foreach (var (k, d) in UNITS) if (d.special && d.onlyRace == rid) { e.Text.Add($"{d.name}: {d.note}"); e.Related.Add($"unit:{k}"); }
            foreach (var k in rd.units.Keys) e.Related.Add($"unit:{k}");
            e.Related.Add($"building:{rd.building.replaces}");
            add(e);
        }
        // ---- the land ----
        foreach (var (k, name) in T.match.terrain)
        {
            var y = tileYield(s, me, new Tile { terrain = k });
            var e = new PediaEntry { Id = $"terrain:{k}", Cat = "terrain", Title = name, Icon = "land", Summary = T.match.biomeNote.GetValueOrDefault(k, Yields(y) is string ys && ys != "" ? ys : T.panels.pedia.none) };
            e.Facts.Add((T.panels.pedia.yields, Yields(y) is string yy && yy != "" ? yy : T.panels.pedia.none));
            add(e);
        }
        foreach (var (k, name) in T.match.feature)
        {
            var y = tileYield(s, me, new Tile { terrain = k == "reef" ? "coast" : k == "oasis" ? "desert" : "grassland", feature = k });
            var e = new PediaEntry { Id = $"feature:{k}", Cat = "feature", Title = name, Icon = k == "forest" ? "lumbercamp" : "land", Summary = T.match.biomeNote.GetValueOrDefault(k, Yields(y)) };
            e.Facts.Add((T.panels.pedia.yields, Yields(y) is string yy && yy != "" ? yy : T.panels.pedia.none));
            add(e);
        }
        foreach (var (k, name) in RESOURCE_NAME)
        {
            string kind = RESOURCE_KIND[k], imp = RESOURCE_IMPROVEMENT[k];
            var e = new PediaEntry { Id = $"res:{k}", Cat = "res", Title = name, Icon = k, Mono = false, Summary = T.match.key.kindNote.GetValueOrDefault(kind, "") };
            e.Facts.Add((T.panels.pedia.kind, T.panels.pedia.resourceKind(kind)));
            e.Facts.Add((T.panels.pedia.improvement, IMPROVEMENTS[imp].name)); e.Related.Add($"imp:{imp}");
            if (RESOURCE_REVEAL.TryGetValue(k, out var rv) && rv != null) { e.Facts.Add((T.panels.pedia.reveal, techName(rv))); e.Related.Add($"tech:{rv}"); }
            if (kind == "strategic")
            {
                e.Related.Add("concept:stocks");
                var users = UNITS.Where((kv) => kv.Value.needs != null && kv.Value.needs.Get(k, 0) > 0 && raceCanTrain(race, kv.Key)).Select((kv) => kv.Key).ToList();
                if (users.Count > 0) e.Facts.Add((T.panels.pedia.units, string.Join(", ", users.Select((u) => unitDefFor(race, u).name))));
                foreach (var u in users) e.Related.Add($"unit:{u}");
            }
            add(e);
        }
        foreach (var (k, d) in IMPROVEMENTS)
        {
            var e = new PediaEntry { Id = $"imp:{k}", Cat = "imp", Title = d.name, Icon = k, Mono = false, Summary = Yields(d.yields) };
            e.Facts.Add((T.panels.pedia.yields, Yields(d.yields)));
            if ((d.housing ?? 0) != 0) e.Facts.Add((T.panels.pedia.housing, T.signed(d.housing!.Value)));
            e.Facts.Add((T.panels.pedia.tech, techName(d.tech))); e.Related.Add($"tech:{d.tech}");
            foreach (var (rk, ri) in RESOURCE_IMPROVEMENT) if (ri == k) e.Related.Add($"res:{rk}");
            add(e);
        }
        foreach (var e in Order) e.Related = e.Related.Where((r) => r != e.Id && Entries.ContainsKey(r)).Distinct().ToList();

        // ---- the words that link: names as written, the rules' words in any case ----
        var kw = new List<(string word, string id, bool exact)>();
        var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var e in Order)
        {
            bool concept = e.Cat == "concept";
            foreach (var w in new[] { e.Title }.Concat(e.Words))
            {
                if (w.Length < 4 || taken.Contains(w)) continue;
                taken.Add(w);
                kw.Add((w, e.Id, !concept));
            }
        }
        Keywords = kw.OrderByDescending((k) => k.word.Length).GroupBy((k) => char.ToLowerInvariant(k.word[0])).ToDictionary((g) => g.Key, (g) => g.ToList());
    }
    static bool Y(string? x) => !string.IsNullOrEmpty(x);
    static string? BOOSTS_TEXT(string id) => BOOST_BY_ID.TryGetValue(id, out var b) ? b.text : null;

    /// What a tech brings, each with its page and picture: units, buildings, quarters, wonders, improvements, resources it reveals,
    /// and the tier of spells it opens to study.
    public static List<(string name, string icon, string? id, bool mono)> Unlocks(string race, string tech)
    {
        var l = new List<(string, string, string?, bool)>();
        foreach (var (type, b) in UNITS)
        {
            if (!raceCanTrain(race, type)) continue;
            var d = unitDefFor(race, type);
            if (d.tech == tech && d.spellTier == null) l.Add((d.name, Icons.ForItem("unit", type), $"unit:{type}", true));
        }
        foreach (var q in QUARTER_LIST) if (QUARTERS[q].tech == tech) l.Add((QUARTERS[q].name, Icons.ForItem("quarter", q), $"quarter:{q}", true));
        foreach (var b in BUILDING_LIST) { var d = buildingDefFor(race, b.id); if (d.tech == tech) l.Add((d.name, Icons.ForItem("building", b.id), $"building:{b.id}", true)); }
        foreach (var w in WONDERS.Append(GREAT_WORK)) if (w.tech == tech) l.Add((w.name, Icons.ForItem("wonder", w.id), $"wonder:{w.id}", true));
        foreach (var (k, d) in IMPROVEMENTS) if (d.tech == tech) l.Add((d.name, k, $"imp:{k}", false));
        foreach (var (k, t) in RESOURCE_REVEAL) if (t == tech) l.Add((RESOURCE_NAME[k], k, $"res:{k}", false));
        foreach (var (tier, t) in TIER_TECH) if (t == tech) l.Add((T.panels.tech.spellTier(tier), "spells", null, true));
        return l;
    }

    /// The small card of a page, for a word's tooltip: picture, name and kind, what it is, and its first facts.
    public static Control? TipFor(string id)
    {
        var e = Get(id);
        if (e == null) return null;
        float w = Ui.Px(330);
        var head = Ui.Row(7, new IconView(e.Icon, 20, e.Mono ? Ui.Lit : null, e.Mono), Ui.Text(e.Title, 14, Ui.Lit, 700, true, false),
            Ui.Text(T.panels.pedia.cat1.GetValueOrDefault(e.Cat, e.Cat), 11.5, Ui.Ink2, 400, false, false));
        var col = Ui.Col(4, head);
        if (e.Summary != "") col.AddChild(RichTips.Para(e.Summary, 12.5, Ui.Ink, 400, e.Id, w));
        var facts = e.Facts.Take(6).ToList();
        if (facts.Count > 0) col.AddChild(FactGrid(facts, e.Id, w, 12));
        col.AddChild(Ui.Text(T.panels.pedia.tipFoot, 11, Ui.Ink2, 400, false, false));
        return col;
    }
    /// Facts as two columns: the name quiet, the value linked.
    public static Control FactGrid(List<(string label, string value)> facts, string self, float width, double size = 13)
    {
        var grid = new GridContainer { Columns = 2, MouseFilter = Control.MouseFilterEnum.Ignore };
        grid.AddThemeConstantOverride("h_separation", Ui.Px(12)); grid.AddThemeConstantOverride("v_separation", Ui.Px(2));
        float lw = Ui.Px(size * 7.5);
        foreach (var (label, value) in facts)
        {
            var l = Ui.Text(label, size, Ui.Ink2, 600, false, false); l.CustomMinimumSize = new Vector2(lw, 0); l.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
            grid.AddChild(l);
            grid.AddChild(RichTips.Para(value, size, Ui.Ink, 400, self, width - lw - Ui.Px(12)));
        }
        return grid;
    }
    /// Pages whose name, kind or summary holds the words searched for (all of them), names first.
    public static List<PediaEntry> Search(string query)
    {
        var words = query.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0) return Order.ToList();
        bool hit(PediaEntry e, string w) => e.Title.Contains(w, StringComparison.OrdinalIgnoreCase) || T.panels.pedia.cat1.GetValueOrDefault(e.Cat, "").Contains(w, StringComparison.OrdinalIgnoreCase)
            || e.Summary.Contains(w, StringComparison.OrdinalIgnoreCase) || e.Words.Any((x) => x.Contains(w, StringComparison.OrdinalIgnoreCase));
        return Order.Where((e) => words.All((w) => hit(e, w))).OrderBy((e) => e.Title.StartsWith(words[0], StringComparison.OrdinalIgnoreCase) ? 0 : e.Title.Contains(words[0], StringComparison.OrdinalIgnoreCase) ? 1 : 2).ToList();
    }
}

public partial class MatchScreen
{
    // ---------- the encyclopedia panel ----------
    string? pediaAt;
    string pediaQuery = "";
    readonly List<string> pediaBack = new();
    RichTipLayer? richTips;

    /// Right-clicking the control opens the page `id` (the shared way every icon and card leads to its entry).
    TC PediaLink<TC>(TC c, string id) where TC : Control
    {
        if (c.MouseFilter == MouseFilterEnum.Ignore) c.MouseFilter = MouseFilterEnum.Pass;
        c.GuiInput += (e) =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } && Pedia.Get(id) != null) { c.AcceptEvent(); richTips?.CloseAll(); openPedia(id); }
        };
        c.SetMeta("pedia", id);
        return c;
    }
    /// The page of something a city makes.
    static string PediaOfItem(string kind, string id) => kind switch { "unit" => $"unit:{id}", "building" => $"building:{id}", "quarter" or "repair" => $"quarter:{id}", "wonder" => $"wonder:{id}", _ => "" };

    void openPedia(string? id = null)
    {
        Pedia.Build(s, ME, shell?.Kind != "pedia");
        Sfx.tap();
        if (id != null && pediaAt != null && id != pediaAt && shell?.Kind == "pedia") pediaBack.Add(pediaAt);
        if (id != null) pediaAt = id;
        pediaAt ??= "concept:combat";
        var back = Ui.Icon("back", "pedia-back", T.panels.pedia.back, () => { if (pediaBack.Count == 0) return; pediaAt = pediaBack[^1]; pediaBack.RemoveAt(pediaBack.Count - 1); openPedia(); }, null, "bar");
        back.Disabled = pediaBack.Count == 0;
        var sh = MakeShell("pedia", T.panels.pedia.title, Ui.Row(8, back, CloseBtn("close-pedia", () => { closeOverlay(); refresh(); })), 1040);
        var search = new LineEdit { Name = "pedia-search", PlaceholderText = T.panels.pedia.search, Text = pediaQuery, CustomMinimumSize = new Vector2(Ui.Px(260), Ui.Px(32)), ClearButtonEnabled = true };
        search.AddThemeFontSizeOverride("font_size", Ui.Fs(13.5));
        sh.Head.AddChild(search); sh.Head.MoveChild(search, 1);
        // the list at the left, the page at the right, each scrolling on its own
        var list = Ui.Col(1); list.Name = "pedia-list";
        var listScroll = new ScrollContainer { Name = "pedia-listscroll", CustomMinimumSize = new Vector2(Ui.Px(270), 0), SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        listScroll.AddChild(list); list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var page = Ui.Col(8); page.Name = "pedia-article"; page.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var pageScroll = new ScrollContainer { Name = "pedia-pagescroll", SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        pageScroll.AddChild(Ui.Margin(page, Ui.Px(14), 4, Ui.Px(10), 10));
        ((Control)pageScroll.GetChild(0)).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var well = new PanelContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        well.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Paper2, Ui.Line, 8, 1, 6, 6));
        well.AddChild(listScroll);
        var split = Ui.Row(10, well, pageScroll); split.SizeFlagsVertical = SizeFlags.ExpandFill;
        var holder = sh.Scroll.GetParent();
        holder.RemoveChild(sh.Scroll); sh.Scroll.QueueFree();
        holder.AddChild(split);
        sh.Top.AddChild(Ui.Text(T.panels.pedia.rightClick, 12, Ui.Ink2, 400, false, false));
        ShowPanel(sh);
        sh.Wanted = new Vector2(Ui.Px(1040), Size.Y - Ui.Px(40));
        PlacePanel();
        void fillList()
        {
            Ui.Clear(list);
            var found = Pedia.Search(pediaQuery);
            string? cat = null;
            list.AddChild(Ui.Named(Ui.Text(pediaQuery.Trim() == "" ? "" : found.Count == 0 ? T.panels.pedia.noMatch : T.panels.pedia.results(found.Count), 12, Ui.Ink2, 400, false, false), "pedia-count"));
            foreach (var e in pediaQuery.Trim() == "" ? found.OrderBy((x) => Array.IndexOf(T.panels.pedia.cats.Keys.ToArray(), x.Cat)).ToList() : found)
            {
                if (pediaQuery.Trim() == "" && e.Cat != cat) { cat = e.Cat; list.AddChild(Ui.H4(T.panels.pedia.cats.GetValueOrDefault(cat, cat), 10)); }
                bool on = e.Id == pediaAt;
                var row = new Tap(on ? Ui.Card2.Lerp(Ui.Lit, 0.16f) : new Color(0, 0, 0, 0), on ? Ui.Lit : new Color(0, 0, 0, 0), 6, 6, 3, on ? 1 : 0, new Color(Ui.Ink, 0.07f)) { Name = $"pe-{e.Id.Replace(':', '-')}" };
                row.AddChild(Ui.Row(7, new IconView(e.Icon, 15, e.Mono ? (on ? Ui.Lit : Ui.Ink2) : null, e.Mono), Ui.Clip(e.Title, 13, on ? Ui.Ink : Ui.Ink2, on ? 700 : 400)));
                string eid = e.Id;
                row.Pressed += () => { if (pediaAt != eid) { pediaBack.Add(pediaAt!); pediaAt = eid; } fillPage(); fillList(); };
                list.AddChild(row);
            }
        }
        void fillPage()
        {
            back.Disabled = pediaBack.Count == 0;
            Ui.Clear(page);
            var e = Pedia.Get(pediaAt!) ?? Pedia.Order[0];
            float w = Math.Max(Ui.Px(360), sh.Wanted!.Value.X - Ui.Px(270) - Ui.Px(90));
            var title = Ui.Text(e.Title, 24, Ui.Lit, 700, true, false); title.Name = "pedia-title";
            page.AddChild(Ui.Row(12, IconTile(e.Icon, 52, e.Mono ? Ui.Lit : null), Ui.Col(2, title, Ui.Text(T.panels.pedia.cat1.GetValueOrDefault(e.Cat, e.Cat), 13, Ui.Ink2, 600, false, false))));
            page.AddChild(new Ornament());
            Control para(string text, double size = 14, Color? ink = null) { var p = RichTips.Para(text, size, ink ?? Ui.Ink, 400, e.Id, w); richTips?.Hook(p); return p; }
            if (e.Summary != "") page.AddChild(para(e.Summary, 15));
            if (e.Facts.Count > 0)
            {
                var g = Pedia.FactGrid(e.Facts, e.Id, w, 13.5);
                foreach (var l in g.FindChildren("*", "RichTextLabel", true, false).OfType<RichTextLabel>()) richTips?.Hook(l);
                var box = new PanelContainer(); box.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Card, Ui.Line, 8, 1, 12, 8));
                box.AddChild(g);
                page.AddChild(box);
            }
            foreach (var t in e.Text) page.AddChild(para(t, 13.5, Ui.Ink2));
            if (e.Related.Count > 0)
            {
                page.AddChild(Ui.H4(T.panels.pedia.seeAlso, 10));
                var flow = Ui.Flow(); flow.Name = "pedia-related";
                foreach (var r in e.Related)
                {
                    var re = Pedia.Get(r)!;
                    var chip = new Tap(Ui.Face, Ui.Edge, 8, 8, 4) { Name = $"pl-{r.Replace(':', '-')}", TooltipText = T.panels.pedia.cat1.GetValueOrDefault(re.Cat, re.Cat) };
                    chip.AddChild(Ui.Row(5, new IconView(re.Icon, 14, re.Mono ? Ui.Ink2 : null, re.Mono), Ui.Text(re.Title, 12.5, Ui.Ink, 600, false, false)));
                    string rid = r;
                    chip.Pressed += () => { pediaBack.Add(pediaAt!); pediaAt = rid; fillPage(); fillList(); };
                    flow.AddChild(chip);
                }
                page.AddChild(flow);
            }
            pageScroll.ScrollVertical = 0;
        }
        pediaFill = () => { fillPage(); fillList(); };
        search.TextChanged += (t) => { pediaQuery = t; fillList(); var first = Pedia.Search(t).FirstOrDefault(); listScroll.ScrollVertical = 0; };
        search.TextSubmitted += (t) => { var first = Pedia.Search(t).FirstOrDefault(); if (first != null) { if (pediaAt != first.Id) pediaBack.Add(pediaAt!); pediaAt = first.Id; fillPage(); fillList(); } };
        fillPage(); fillList();
        // the chosen entry in view in the list
        void later() { GetTree().ProcessFrame -= later; if (!IsInstanceValid(list)) return; var at = list.FindChild($"pe-{pediaAt!.Replace(':', '-')}", false, false) as Control; if (at != null) listScroll.ScrollVertical = (int)Math.Max(0, at.Position.Y - Ui.Px(120)); }
        GetTree().ProcessFrame += later;
    }
    Action? pediaFill;
    /// For tests: the page shown and the entries listed.
    public string PediaState() => shell?.Kind != "pedia" ? "pedia not open" : $"page {pediaAt} \"{Pedia.Get(pediaAt ?? "")?.Title}\"; listed {(FindChild("pedia-list", true, false) as Node)?.GetChildren().OfType<Tap>().Count()}; query \"{pediaQuery}\"";
    /// For tests: follows the first link in the page's text (or the link to `id`), as a click on it would.
    public string PediaFollow(string? id)
    {
        if (shell?.Kind != "pedia") return "pedia not open";
        var page = FindChild("pedia-article", true, false);
        var links = page?.FindChildren("*", "RichTextLabel", true, false).OfType<RichTextLabel>().SelectMany((l) => RichTipLayer.Links(l.Text)).Distinct().ToList() ?? new();
        if (links.Count == 0) return "no links on the page";
        string to = id is { Length: > 0 } ? links.FirstOrDefault((l) => l == id) ?? "" : links[0];
        if (to == "") return $"no link to {id}; links: {string.Join(" ", links)}";
        string from = pediaAt ?? "";
        pediaBack.Add(from); pediaAt = to; pediaFill?.Invoke();
        return $"followed {from} -> {to} \"{Pedia.Get(to)?.Title}\" (links on the page: {links.Count})";
    }
}
