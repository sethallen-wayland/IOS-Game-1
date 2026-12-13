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
        var sh = MakeShell("city", c.name, Ui.Btn(T.match.close, "act", closeOverlay, "close-city"), 520, true);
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
        double prod = Math.Max(1, y.total.Get("production", 0));
        double turnsFor(QueueItem item, double ahead = 0) => Math.Max(1, Math.Ceiling((itemCost(s, c, item) - c.progress.Get(itemKey(item), 0) + ahead) / prod));
        var top = new List<Control?>();
        var kids = new List<Control?>();
        top.Add(Ui.Stats($"{T.match.size} {c.size}{(c.capital ? $" · {T.match.capital}" : "")} · {defences(c)}"));
        // yields with a breakdown
        var yields = Ui.Grid(6); yields.Name = "yields";
        foreach (string k in YIELDS)
        {
            bool on = shownYield == k;
            var b = new Tap(on ? Ui.Light : Ui.Face, Ui.Edge, 8, 2, 4) { Name = $"yield-{k}", SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, Ui.Px(48)) };
            var name = Ui.Text(T.match.yieldName[k].ToUpperInvariant(), 9, on ? Ui.C("#4a5653") : Ui.Ink2, 500, false, false); name.HorizontalAlignment = HorizontalAlignment.Center;
            var val = Ui.Row(3, new IconView(k, 16), Ui.Text(N(y.total.Get(k, 0)), 16, on ? Ui.LightInk : Ui.Ink, 700, false, false)); val.Alignment = BoxContainer.AlignmentMode.Center;
            var col = Ui.Col(1, name, val); col.Alignment = BoxContainer.AlignmentMode.Center;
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
            box.AddThemeStyleboxOverride("panel", Ui.Box(Ui.Card, Ui.Line, 8, 1, 10, 6));
            box.AddChild(lines);
            top.Add(box);
        }
        else top.Add(Ui.Note(T.match.city.breakdown));
        // growth, housing, contentment, culture
        var hs = housing(s, c);
        double net = y.total.Get("food", 0) - 2 * c.size;
        double eff = c.size >= hs.total ? 0 : c.size >= hs.total - 1 ? Math.Floor(Math.Max(0, net) / 2) : net;
        double? grow = eff > 0 ? Math.Max(1, Math.Ceiling((growthNeeded(c) - c.food) / eff)) : null;
        kids.Add(Ui.Stats(T.match.city.growth(c.food, growthNeeded(c), net, grow)));
        string hLine = $"{T.match.city.housing(c.size, hs.total)} ({lineList(hs.lines)})";
        kids.Add(Ui.Stats(hLine + (c.size >= hs.total ? $" — {T.match.city.full}" : c.size >= hs.total - 1 ? $" — {T.match.city.crowded}" : ""), c.size >= hs.total ? Ui.Warn : null));
        if (ruleOf(s, ME) == "restless") kids.Add(Ui.Stats(T.match.city.orcs + (y.percent != 0 ? $" · {T.match.city.percent(y.percent)}" : "")));
        else
        {
            var cn = y.content;
            string src = cn.lines.Count > 0 ? $" ({lineList(cn.lines)})" : "";
            kids.Add(Ui.Stats($"{T.match.city.content(cn.need, cn.supply)}{src}" + (y.unrest ? $" — {T.match.city.unrest}" : cn.balance < 0 ? $" — {T.match.city.percent(y.percent)}" : ""), cn.balance < 0 ? Ui.Warn : null));
        }
        kids.Add(Ui.Stats(T.match.city.culture(c.culture, cultureNeeded(c), Math.Max(1, Math.Ceiling((cultureNeeded(c) - c.culture) / Math.Max(1, y.total.Get("culture", 0)))))));
        // focus
        kids.Add(Ui.H4(T.match.city.focus));
        var seg = Ui.Row(6); seg.Name = "focus";
        foreach (var (f, label) in T.match.city.focuses)
        {
            var b = Ui.Btn(label, c.focus == f ? "light" : "act", () => { if (act(new Act { type = "focus", city = c.id, focus = f })) refresh(); }, $"focus-{f}");
            b.SizeFlagsHorizontal = SizeFlags.ExpandFill; b.CustomMinimumSize = new Vector2(0, Ui.Px(40)); b.AddThemeFontSizeOverride("font_size", Ui.Px(13.5));
            foreach (string st in new[] { "normal", "hover", "pressed" }) if (b.GetThemeStylebox(st) is StyleBoxFlat sb) sb.SetCornerRadiusAll(Ui.Px(10));
            seg.AddChild(b);
        }
        kids.Add(seg);
        // queue
        kids.Add(Ui.H4(T.match.city.queue));
        if (c.queue.Count == 0) kids.Add(Ui.Note(T.match.city.empty));
        double ahead = 0;
        for (int k = 0; k < c.queue.Count; k++)
        {
            var item = c.queue[k];
            double cost = itemCost(s, c, item), have = c.progress.Get(itemKey(item), 0);
            string? wait = k == 0 ? waitBlock(s, c, item) : null;
            double turns = turnsFor(item, ahead);
            ahead += Math.Max(0, cost - have);
            Button btn(string label, string id, Act a, bool on = true)
            {
                var b = Ui.Btn(label, "mini", () => { if (act(a)) refresh(); }, id);
                b.Disabled = !on || !mine;
                return b;
            }
            kids.Add(QRow($"queue-{k}", itemName(s, c, item), $"{T.match.city.progress(have, cost)} · {(Y(wait) ? wait : T.match.turns(turns))}",
                btn("↑", $"up-{k}", new Act { type = "reorder", city = c.id, from = k, to = k - 1 }, k > 0),
                btn("↓", $"down-{k}", new Act { type = "reorder", city = c.id, from = k, to = k + 1 }, k < c.queue.Count - 1),
                btn("✕", $"remove-{k}", new Act { type = "unqueue", city = c.id, index = k })));
            if (k == 0 && rushCost(s, c) is double rc)
            {
                Control rush(bool mana)
                {
                    var a = new Act { type = "rush", city = c.id, mana = mana };
                    string? why = canDo(s, a);
                    return Ui.Off(Ui.Btn(mana ? T.match.city.rushMana(rc) : T.match.city.rush(rc), "act", () => { if (Y(why)) { toast(why!); return; } if (act(a)) refresh(); }, mana ? "rush-mana" : "rush"), Y(why));
                }
                kids.Add(Ui.Margin(Ui.Flow(rush(false), p.race == "darkelves" ? rush(true) : null), 0, 2, 0, 2));
            }
        }
        // what can be built
        Tap option(QueueItem item, string sub, string id, Action? onPick = null)
        {
            string? why = c.queue.Count >= 5 ? T.match.city.queueFull : itemBlock(s, c, item);
            return Option(id, itemName(s, c, item), Y(why) ? why : $"{N(itemCost(s, c, item))} · {T.match.turns(turnsFor(item, ahead))}", sub, Y(why), () =>
            {
                if (!mine) return;
                if (Y(why)) { toast(why!); return; }
                if (onPick != null) { onPick(); return; }
                if (act(new Act { type = "queue", city = c.id, item = item })) refresh();
            });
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
        if (p.race == "drakkull") kids.Add(Ui.Tip(T.match.city.drakes(drakeCount(s, ME), drakeLimit(s, ME), within(s, c.x, c.y, 2).Any((i) => s.tiles[i].terrain == "mountain"), known("riding")), false, "drake-tip"));
        kids.Add(Ui.H4(T.match.city.units));
        kids.Add(Ui.Grid(2, units.Select((t) => (Control?)option(new QueueItem { kind = "unit", id = t }, unitSub(t), $"build-{t}")).ToArray()));
        var wonders = WONDERS.Append(GREAT_WORK).Where((w) => known(w.tech) && wonderCity(s, w.id) == null && !c.queue.Any((x) => x.kind == "wonder" && x.id == w.id)).ToList();
        bool hasWonders = c.wonders != null && c.wonders.Count > 0;
        if (wonders.Count > 0 || hasWonders)
        {
            kids.Add(Ui.H4(T.match.city.wonders));
            if (hasWonders) kids.Add(Ui.Muted($"{T.match.city.built}: {string.Join(", ", c.wonders!.Select((id) => WONDER_BY_ID[id].name))}", 13.5));
            if (wonders.Count > 0) kids.Add(Ui.Grid(2, wonders.Select((w) => (Control?)option(new QueueItem { kind = "wonder", id = w.id }, w.desc, $"build-{w.id}")).ToArray()));
        }
        if (p.techs.Contains("trade"))
        {
            kids.Add(Ui.H4($"{T.match.city.route} · {T.match.realm.routeCount(routesOf(s, ME).Count, routeCapacity(s, ME))}"));
            var r = routeFrom(s, c.id);
            if (r != null)
            {
                var ry = routeYield(s, r); var to = cityById(s, r.to)!;
                var end = Ui.Btn("✕", "mini", () => { if (act(new Act { type = "unroute", from = c.id })) refresh(); }, "end-route", T.match.realm.endRoute);
                end.Disabled = !mine;
                kids.Add(QRow("route", T.match.city.routeTo(to.name), ry.raided ? T.match.realm.raided : T.match.realm.routeYield(ry.gold, ry.lore, r.until), end));
            }
            else
            {
                var targets = Js.Sorted(routeTargets(s, ME, c).Select((t) => (t, y: routeYield(s, new Route { owner = ME, from = c.id, to = t.id, toOwner = t.owner, until = 0 }))), (a, b) => b.y.gold + b.y.lore - a.y.gold - a.y.lore).Take(6).ToList();
                if (targets.Count > 0)
                    kids.Add(Ui.Grid(2, targets.Select((q) => (Control?)Option($"route-{q.t.id}", q.t.name, $"+{N(q.y.gold)} gold{(q.y.lore != 0 ? $", +{N(q.y.lore)} lore" : "")}",
                        q.t.state != null ? $"{STATE_KINDS[q.t.state.kind].name} city-state · +1 influence a turn" : raceName(q.t.owner), false,
                        () => { if (!mine) return; if (act(new Act { type = "route", from = c.id, to = q.t.id })) refresh(); })).ToArray()));
                else kids.Add(Ui.Note(T.match.city.noRoutes));
            }
        }
        var repairs = c.quarters.Where((q) => q.pillaged).ToList();
        if (repairs.Count > 0)
        {
            kids.Add(Ui.H4(T.match.city.repairs));
            kids.Add(Ui.Grid(2, repairs.Select((q) => (Control?)option(new QueueItem { kind = "repair", id = q.type }, "", $"repair-{q.type}")).ToArray()));
        }
        int limit = quarterLimit(s, c);
        var quarters = QUARTER_LIST.Where((q) => known(QUARTERS[q].tech) && !c.quarters.Any((x) => x.type == q) && !c.queue.Any((x) => x.kind == "quarter" && x.id == q)).ToList();
        kids.Add(Ui.H4($"{T.match.city.quarters} · {T.match.city.quarterLimit(c.quarters.Count + c.queue.Count((x) => x.kind == "quarter"), limit)}"));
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
        kids.Add(Ui.H4(T.match.city.buildings));
        if (c.buildings.Count > 0) kids.Add(Ui.Muted($"{T.match.city.built}: {string.Join(", ", c.buildings.Select((b) => buildingDefFor(p.race, b).name))}", 13.5));
        if (buildings.Count > 0) kids.Add(Ui.Grid(2, buildings.Select((b) => (Control?)option(new QueueItem { kind = "building", id = b.id }, buildingDefFor(p.race, b.id).desc, $"build-{b.id}")).ToArray()));
        else kids.Add(Ui.Note(T.match.city.nothing));
        Ui.Fill(sh.Top, top);
        Ui.Fill(sh.Body, kids);
    }
}
