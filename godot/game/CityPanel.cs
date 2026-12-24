// The city panel (match.ts openCity / renderCity): yields with where they come from, growth, the build queue, and everything that can be built.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

public partial class MatchScreen
{
    void openCity(int id)
    {
        var c = cityById(s, id);
        if (c == null || c.owner != ME) return;
        // the panel is put up first: refresh() draws it when it sees `panelCity`
        var sh = MakeShell("city", c.name, CityHeadButtons(c, CloseBtn("close-city", () => { closeOverlay(); refresh(); })), 520, true); // panels: previous and next city
        ShowPanel(sh);
        panelCity = id; sel = Sel.City(id); clearPending(); casting = null;
        refresh();
    }

    static string lineList(List<Line> lines) => string.Join(", ", lines.Select((l) => $"{l.label} {T.signed(l.n)}"));

    void renderCity()
    {
        var c = panelCity == null ? null : cityById(s, panelCity.Value);
        var sh = shell;
        if (c == null || c.owner != ME || sh == null || sh.Kind != "city") { closeOverlay(); return; }
        var p = s.players[ME];
        var y = cityYields(s, c);
        bool mine = myTurn();
        bool ringed = besieged(s, c); // a besieged city builds at half speed and cannot grow (Turn.cs): the turns shown say so
        double prod = Math.Max(1, ringed ? Math.Floor(y.total.Get("production", 0) / 2) : y.total.Get("production", 0));
        double turnsFor(QueueItem item, double ahead = 0) => Math.Max(1, Math.Ceiling((itemCost(s, c, item) - c.progress.Get(itemKey(item), 0) + ahead) / prod));
        var top = new List<Control?>();
        var kids = new List<Control?>();
        var figs = Figures(Fig("people", $"{T.match.size} {c.size}", $"{T.match.size} {c.size}"), Health("shield", c.hp, cityMaxHp(c), defences(c)), Fig("strength", N(cityStrength(s, c).Sum((l) => l.Item2)), T.match.cityStrength(cityStrength(s, c).Sum((l) => l.Item2))));
        if (wallMaxHp(s, c) > 0) figs.AddChild(Health("walls", c.walls, wallMaxHp(s, c), T.match.wallHealth(c.walls, wallMaxHp(s, c))));
        if (c.capital) figs.AddChild(Fig("star", T.match.capital, T.match.capital, Ui.Lit));
        if (c.hp < cityMaxHp(c)) figs.AddChild(Ui.Text(underAttack(s, c) ? T.match.noRepairs : T.match.repairs(cityRepair(s, c)), 12.5, Ui.Ink2, 400, false, false));
        figs.Name = "city-figures";
        top.Add(figs);
        top.Add(LastBuiltLine(c)); // panels
        // yields with a breakdown
        var yields = Ui.Grid(6); yields.Name = "yields";
        foreach (string k in YIELDS)
        {
            bool on = shownYield == k;
            var b = new Tap(on ? Ui.Lit : Ui.Face, on ? Ui.Lit : Ui.Edge, 9, 2, 5) { Name = $"yield-{k}", SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, Ui.Px(52)), TooltipText = T.match.yieldName[k] };
            var name = Ui.Text(T.match.yieldName[k].ToUpperInvariant(), 9.5, on ? Ui.LitInk : Ui.Ink2, 600, false, false); name.HorizontalAlignment = HorizontalAlignment.Center;
            var val = Ui.Row(4, new IconView(k, 18, on ? Ui.LitInk : null, on), Ui.Text(N(y.total.Get(k, 0)), 16.5, on ? Ui.LitInk : Ui.Ink, 700, false, false)); val.Alignment = BoxContainer.AlignmentMode.Center;
            var col = Ui.Col(1, val, name); col.Alignment = BoxContainer.AlignmentMode.Center;
            b.AddChild(col);
            b.Pressed += () => { shownYield = shownYield == k ? null : k; renderCity(); };
            yields.AddChild(b);
        }
        top.Add(Ui.Margin(yields, 0, 4, 0, 2));
        if (shownYield != null)
        {
            var lines = Ui.Col(1);
            Control line(string label, string value)
            {
                var v = Ui.Text(value, 13, Ui.Ink, 700, false, false);
                return Ui.Row(8, Ui.Text(label, 13), v);
            }
            foreach (var l in y.lines[shownYield]) lines.AddChild(line(l.label, T.signed(l.n)));
            foreach (var l in y.percentLines) lines.AddChild(line(l.label, $"{T.signed(l.n)}%"));
            if (lines.GetChildCount() == 0) lines.AddChild(Ui.Muted("—"));
            var box = new PanelContainer { Name = "breakdown" };
            box.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Well, Ui.Line, 8, 1, 10, 6));
            box.AddChild(lines);
            top.Add(box);
        }
        else top.Add(Ui.Note(T.match.city.breakdown));
        // growth, housing, contentment, culture: each a picture, a line and a bar
        var hs = housing(s, c);
        double net = y.total.Get("food", 0) - 2 * c.size;
        double eff = ringed ? Math.Min(0, net) : c.size >= hs.total ? 0 : c.size >= hs.total - 1 ? Math.Floor(Math.Max(0, net) / 2) : net;
        double? grow = eff > 0 ? Math.Max(1, Math.Ceiling((growthNeeded(c) - c.food) / eff)) : null;
        var meters = Ui.Grid(2); meters.Name = "meters";
        meters.AddThemeConstantOverride("h_separation", Ui.Px(18)); meters.AddThemeConstantOverride("v_separation", Ui.Px(9));
        meters.AddChild(Ui.Meter("growth", T.match.city.growth(c.food, growthNeeded(c), net, grow), c.food / Math.Max(1, growthNeeded(c)), Ui.C(Icons.ICONS["food"].color)));
        string hLine = T.match.city.housing(c.size, hs.total) + (c.size >= hs.total ? $" — {T.match.city.full}" : c.size >= hs.total - 1 ? $" — {T.match.city.crowded}" : "");
        meters.AddChild(Ui.Meter("housing", hLine, c.size / Math.Max(1, hs.total), c.size >= hs.total ? Ui.Warn : Ui.Ink2, c.size >= hs.total ? Ui.Warn : null, lineList(hs.lines)));
        if (ruleOf(s, ME) == "restless") meters.AddChild(Ui.Meter("contentment", T.match.city.orcs + (y.percent != 0 ? $" · {T.match.city.percent(y.percent)}" : ""), 1, Ui.Good));
        else
        {
            var cn = y.content;
            meters.AddChild(Ui.Meter("contentment", T.match.city.content(cn.need, cn.supply) + (y.unrest ? $" — {T.match.city.unrest}" : cn.balance < 0 ? $" — {T.match.city.percent(y.percent)}" : ""),
                cn.need > 0 ? cn.supply / cn.need : 1, cn.balance < 0 ? Ui.Warn : Ui.Good, cn.balance < 0 ? Ui.Warn : null, cn.lines.Count > 0 ? lineList(cn.lines) : null));
        }
        meters.AddChild(Ui.Meter("culture", T.match.city.culture(c.culture, cultureNeeded(c), Math.Max(1, Math.Ceiling((cultureNeeded(c) - c.culture) / Math.Max(1, y.total.Get("culture", 0))))), c.culture / Math.Max(1, cultureNeeded(c)), Ui.C(Icons.ICONS["culture"].color)));
        kids.Add(Ui.Margin(meters, 0, 4, 0, 0));
        // under siege: what it costs and who holds the ring
        if (c.siege is int sg && sg > 0 && c.siegeBy is int sb)
            kids.Add(Ui.Named(Ui.Margin(Ui.Row(9, new IconView("walls", 18, Ui.Warn, true) { SizeFlagsVertical = SizeFlags.ShrinkBegin },
                Ui.Expand(Ui.Text(T.siege.panelBesieged(sg, knownName(s, ME, sb)), 12.5, Ui.Warn, 600))), 0, 6, 0, 0), "city-siege"));
        {
            // loyalty: where it stands, what moves it, and what follows
            var ly = loyaltyLines(s, c);
            bool leaving = !c.capital && c.loyalty < LOYALTY_BRINK;
            Color tone = y.restless ? Ui.Warn : ly.total < 0 ? Ui.Todo : Ui.Good;
            var head = Ui.Row(7, y.restless ? Ui.Named(Ui.Tag(T.match.restlessTag, Ui.C("#c2452f"), Colors.White), "restless-tag") : null,
                Ui.Text(T.match.city.loyalty(Math.Floor(c.loyalty), ly.total), 12.5, y.restless ? Ui.Warn : Ui.Ink));
            string src = ly.lines.Count > 0 ? lineList(ly.lines) : T.match.city.loyaltySteady;
            string after = ly.total < 0 ? $" · {(c.capital ? T.match.city.capitalStays : T.match.city.breaksAt)}" : "";
            var col = Ui.Col(3, head, new Bar(c.loyalty / 100, tone, 0, 5), Ui.Text(src + after, 12, Ui.Ink2),
                leaving || y.restless ? Ui.Text(leaving ? $"{T.match.city.leaving} · {T.match.city.restless}" : T.match.city.restless, 12.5, Ui.Warn, 600) : null);
            col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            var icon = new IconView(y.restless ? "restless" : "loyalty", 18, y.restless ? Ui.Warn : Ui.Ink2, true) { SizeFlagsVertical = SizeFlags.ShrinkBegin };
            kids.Add(Ui.Named(Ui.Margin(Ui.Row(9, icon, col), 0, 6, 0, 0), "city-loyalty"));
        }
        // focus
        kids.Add(Ui.H4(T.match.city.focus, 14, "people"));
        var seg = Ui.Row(6); seg.Name = "focus";
        foreach (var (f, label) in T.match.city.focuses)
        {
            var b = Ui.Icon(f, $"focus-{f}", f == "balanced" ? T.match.city.focusBalanced : T.match.city.focusTip(label), () => { if (act(new Act { type = "focus", city = c.id, focus = f })) refresh(); }, label, "tile", c.focus == f ? "on" : "plain");
            b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            seg.AddChild(b);
        }
        kids.Add(seg);
        // queue
        kids.Add(Ui.H4(T.match.city.queue, 14, "production"));
        if (c.queue.Count == 0) kids.Add(Ui.Note(T.match.city.empty));
        double ahead = 0;
        for (int k = 0; k < c.queue.Count; k++)
        {
            var item = c.queue[k];
            double cost = itemCost(s, c, item), have = c.progress.Get(itemKey(item), 0);
            string? wait = k == 0 ? waitBlock(s, c, item) : null;
            double turns = turnsFor(item, ahead);
            ahead += Math.Max(0, cost - have);
            Button btn(string glyph, string id, string tip, Act a, bool on = true)
            {
                var b = Ui.Icon(glyph, id, tip, () => { if (act(a)) refresh(); }, null, "mini");
                b.Disabled = !on || !mine;
                return b;
            }
            kids.Add(PediaLink(QRow($"queue-{k}", itemName(s, c, item), $"{T.match.city.progress(have, cost)} · {(Y(wait) ? wait : T.match.turns(turns))}", Icons.ForItem(item.kind, item.id), have / Math.Max(1, cost),
                btn("up", $"up-{k}", T.match.tip.queueUp, new Act { type = "reorder", city = c.id, from = k, to = k - 1 }, k > 0),
                btn("down", $"down-{k}", T.match.tip.queueDown, new Act { type = "reorder", city = c.id, from = k, to = k + 1 }, k < c.queue.Count - 1),
                btn("close", $"remove-{k}", T.match.tip.queueRemove, new Act { type = "unqueue", city = c.id, index = k })), PediaOfItem(item.kind, item.id)));
            if (k == 0 && rushCost(s, c) is double rc)
            {
                Control rush(bool mana)
                {
                    var a = new Act { type = "rush", city = c.id, mana = mana };
                    string? why = canDo(s, a);
                    var rb = Ui.Btn(mana ? T.match.city.rushMana(rc) : T.match.city.rush(rc), "act", () => { if (Y(why)) { toast(why!); return; } if (act(a)) refresh(); }, mana ? "rush-mana" : "rush", why);
                    rb.CustomMinimumSize = new Vector2(0, Ui.Px(34)); rb.AddThemeFontSizeOverride("font_size", Ui.Fs(13));
                    return Ui.Off(rb, Y(why));
                }
                kids.Add(Ui.Margin(Ui.Flow(rush(false), p.race == "darkelves" ? rush(true) : null), 0, 2, 0, 2));
            }
        }
        // what can be built
        Tap option(QueueItem item, string sub, string id, Action? onPick = null)
        {
            string? why = c.queue.Count >= 5 ? T.match.city.queueFull : itemBlock(s, c, item);
            return PediaLink(Option(id, itemName(s, c, item), why, sub, Y(why), () =>
            {
                if (!mine) return;
                if (Y(why)) { toast(why!); return; }
                if (onPick != null) { onPick(); return; }
                if (act(new Act { type = "queue", city = c.id, item = item })) refresh();
            }, Icons.ForItem(item.kind, item.id), Y(why) ? null : WithBuy(item, CostLine(itemCost(s, c, item), T.match.turns(turnsFor(item, ahead))))), PediaOfItem(item.kind, item.id));
        }
        // units and buildings may also be bought outright, without the queue
        Control WithBuy(QueueItem item, Control line)
        {
            if (item.kind != "unit" && item.kind != "building" || item.id == "settler") return line;
            var a = new Act { type = "buy", city = c.id, item = item };
            string? no = canDo(s, a);
            double price = buyCost(s, c, item);
            // a small coin button: the price alone, the rest in its tooltip
            var b = new Tap(Ui.Face, Y(no) ? Ui.Line : Ui.Gold.Lerp(Ui.PanelBg, 0.4f), 7, 6, 2) { Name = $"buy-{item.id}", TooltipText = Y(no) ? no : T.match.city.buyTip(price), SizeFlagsHorizontal = SizeFlags.ShrinkEnd, SizeFlagsVertical = SizeFlags.ShrinkCenter };
            b.AddChild(Ui.Row(3, new IconView("gold", 11), Ui.Text(N(price), 11.5, Y(no) ? Ui.Ink2 : Ui.Gold, 700, false, false)));
            b.Pressed += () => { if (!mine) return; if (Y(no)) { toast(no!); return; } Sfx.tap(); if (act(a)) refresh(); };
            Ui.Off(b, Y(no));
            var row = Ui.Row(4, line, Ui.Spacer(true), b);
            return row;
        }
        bool known(string? tech) => !Y(tech) || p.techs.Contains(tech!);
        string unitSub(string t)
        {
            var d = unitDefFor(p.race, t);
            var parts = new List<string> { d.cls == "civilian" ? (t == "settler" ? T.match.city.settlerNote : T.match.city.builderNote) : T.match.city.unitLine(T.match.cls[d.cls], d.strength, d.ranged, d.move) };
            if (d.needs != null) foreach (string k in STRATEGICS) if (d.needs.Get(k, 0) != 0) parts.Add($"{N(d.needs[k])} {RESOURCE_NAME[k].ToLowerInvariant()}");
            if (d.manaCost is double mc && mc != 0) parts.Add($"{N(mc)} {T.match.mana.ToLowerInvariant()}");
            if (Y(d.note)) parts.Add(d.note!);
            return string.Join(" · ", parts);
        }
        var units = UNITS.Keys.Where((t) => raceCanTrain(p.race, t) && (known(UNITS[t].tech) || (t == "drakerider" && p.race == "drakkull")) && (!UNITS[t].hero || c.capital))
            .Where((t) => !(UNITS[t].upgradesTo != null && known(UNITS[UNITS[t].upgradesTo!].tech) && !Y(itemBlock(s, c, new QueueItem { kind = "unit", id = UNITS[t].upgradesTo! })) && UNITS[t].cls != "scout")).ToList();
        // the build list runs quarters and buildings first (what a city is usually asked to build), then wonders, units and the trade route
        var unitKids = new List<Control?>(); var wonderKids = new List<Control?>(); var routeKids = new List<Control?>();
        if (p.race == "drakkull") unitKids.Add(Ui.Tip(T.match.city.drakes(drakeCount(s, ME), drakeLimit(s, ME), within(s, c.x, c.y, 2).Any((i) => s.tiles[i].terrain == "mountain"), known("riding")), false, "drake-tip"));
        unitKids.Add(Ui.H4(T.match.city.units, 14, "attack"));
        unitKids.Add(Ui.Grid(2, units.Select((t) => (Control?)option(new QueueItem { kind = "unit", id = t }, unitSub(t), $"build-{t}")).ToArray()));
        var wonders = WONDERS.Append(GREAT_WORK).Where((w) => known(w.tech) && wonderCity(s, w.id) == null && !c.queue.Any((x) => x.kind == "wonder" && x.id == w.id)).ToList();
        bool hasWonders = c.wonders != null && c.wonders.Count > 0;
        if (wonders.Count > 0 || hasWonders)
        {
            // each wonder stands on a tile of its own that meets its rule; a city may hold any number
            wonderKids.Add(Ui.H4(T.match.city.wonders, 14, "wonder"));
            if (hasWonders) wonderKids.Add(Ui.Muted($"{T.match.city.built}: {string.Join(", ", c.wonders!.Select((id) => WONDER_BY_ID[id].name))}", 13.5));
            if (wonders.Count > 0)
            {
                wonderKids.Add(Ui.Muted(T.match.city.wonderTile, 13.5));
                wonderKids.Add(Ui.Grid(2, wonders.Select((w) =>
                {
                    var free = wonderSpots(s, c, w.id);
                    var item = new QueueItem { kind = "wonder", id = w.id, x = free.Count > 0 ? free[0] % s.w : null, y = free.Count > 0 ? free[0] / s.w : null };
                    string anchor = w.quarter != null ? T.match.city.besideQuarter(QUARTERS[w.quarter].name) : w.id == GREAT_WORK.id ? "" : T.match.city.landmark;
                    return (Control?)option(item, anchor != "" ? $"{w.desc} · {anchor}" : w.desc, $"build-{w.id}", () =>
                    {
                        placing = (c.id, $"wonder:{w.id}"); casting = null;
                        int keep = c.id;
                        closeOverlay(); sel = Sel.City(keep); centre(c.x, c.y);
                        refresh();
                    });
                }).ToArray()));
            }
        }
        if (p.techs.Contains("trade"))
        {
            routeKids.Add(Ui.H4($"{T.match.city.route} · {T.match.realm.routeCount(routesOf(s, ME).Count, routeCapacity(s, ME))}", 14, "route"));
            var r = routeFrom(s, c.id);
            if (r != null)
            {
                var ry = routeYield(s, r); var to = cityById(s, r.to)!;
                var end = Ui.Icon("close", "end-route", T.match.realm.endRouteTip, () => { if (act(new Act { type = "unroute", from = c.id })) refresh(); }, null, "mini");
                end.Disabled = !mine;
                routeKids.Add(QRow("route", T.match.city.routeTo(to.name), ry.raided ? T.match.realm.raided : T.match.realm.routeYield(ry, r.until), "route", null, end));
            }
            else
            {
                var targets = Js.Sorted(routeTargets(s, ME, c).Select((t) => (t, y: routeYield(s, new Route { owner = ME, from = c.id, to = t.id, toOwner = t.owner, until = 0 }))), (a, b) => b.y.gold + b.y.lore + b.y.food + b.y.production - a.y.gold - a.y.lore - a.y.food - a.y.production).Take(6).ToList();
                if (targets.Count > 0)
                    routeKids.Add(Ui.Grid(2, targets.Select((q) => (Control?)Option($"route-{q.t.id}", q.t.name, T.match.realm.routeGives(q.y),
                        q.t.state != null ? $"{STATE_KINDS[q.t.state.kind].name} city-state · +1 influence a turn" : raceName(q.t.owner), false,
                        () => { if (!mine) return; if (act(new Act { type = "route", from = c.id, to = q.t.id })) refresh(); }, "route")).ToArray()));
                else routeKids.Add(Ui.Note(T.match.city.noRoutes));
            }
        }
        var repairs = c.quarters.Where((q) => q.pillaged).ToList();
        if (repairs.Count > 0)
        {
            kids.Add(Ui.H4(T.match.city.repairs, 14, "repair"));
            kids.Add(Ui.Grid(2, repairs.Select((q) => (Control?)option(new QueueItem { kind = "repair", id = q.type }, "", $"repair-{q.type}")).ToArray()));
        }
        int limit = quarterLimit(s, c);
        var quarters = QUARTER_LIST.Where((q) => known(QUARTERS[q].tech) && !c.quarters.Any((x) => x.type == q) && !c.queue.Any((x) => x.kind == "quarter" && x.id == q)).ToList();
        kids.Add(Ui.H4($"{T.match.city.quarters} · {T.match.city.quarterLimit(c.quarters.Count + c.queue.Count((x) => x.kind == "quarter"), limit)}", 14, "city"));
        if (c.quarters.Count > 0) kids.Add(Ui.Muted($"{T.match.city.built}: {string.Join(", ", c.quarters.Select((q) => QUARTERS[q.type].name + (q.pillaged ? $" ({T.match.pillaged})" : "")))}", 13.5));
        if (quarters.Count > 0)
            kids.Add(Ui.Grid(2, quarters.Select((q) =>
            {
                var d = QUARTERS[q];
                var free = quarterSpots(s, c, q);
                var item = new QueueItem { kind = "quarter", id = q, x = free.Count > 0 ? free[0] % s.w : c.x, y = free.Count > 0 ? free[0] / s.w : c.y };
                string basis = string.Join(", ", d.@base.Select((kv) => $"+{N(kv.Value)} {T.match.yieldName[kv.Key].ToLowerInvariant()}"));
                if (basis == "") basis = T.match.city.garrisonNote;
                return (Control?)option(item, $"{basis} · {(d.adjacency == "none" ? T.match.city.noAdjacency : d.adjacency)}", $"build-{q}", () =>
                {
                    if (free.Count == 0) { toast(T.match.city.noSpots); return; }
                    placing = (c.id, q); casting = null;
                    int keep = c.id;
                    closeOverlay(); sel = Sel.City(keep); centre(c.x, c.y);
                    refresh();
                });
            }).ToArray()));
        else kids.Add(Ui.Note(T.match.city.nothing));
        var buildings = BUILDING_LIST.Where((b) => known(b.tech) && !c.buildings.Contains(b.id) && !c.queue.Any((x) => x.kind == "building" && x.id == b.id)).ToList();
        kids.Add(Ui.H4(T.match.city.buildings, 14, "walls"));
        if (c.buildings.Count > 0) kids.Add(Ui.Muted($"{T.match.city.built}: {string.Join(", ", c.buildings.Select((b) => buildingDefFor(p.race, b).name))}", 13.5));
        if (buildings.Count > 0) kids.Add(Ui.Grid(2, buildings.Select((b) => (Control?)option(new QueueItem { kind = "building", id = b.id }, buildingDefFor(p.race, b.id).desc, $"build-{b.id}")).ToArray()));
        else kids.Add(Ui.Note(T.match.city.nothing));
        Ui.Fill(sh.Top, top);
        kids.AddRange(wonderKids); kids.AddRange(unitKids); kids.AddRange(routeKids);
        Ui.Fill(sh.Body, kids);
    }
}
