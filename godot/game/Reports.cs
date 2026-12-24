// The Reports panel (the panels group): every city in a table that sorts by any column and opens the city on a click; every unit
// with its health, place and state, filtered to those that need orders if asked, selected and looked at on a click; and the
// strategic stocks with what comes in, what is drawn and how long each lasts.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

public partial class MatchScreen
{
    string reportsTab = "cities", reportsSort = "name";
    bool reportsDesc, reportsIdleOnly;

    /// One row of a table: cells of fixed widths (units of the 1600 x 900 window), the first left-aligned, the rest right.
    static HBoxContainer ReportRow(IList<(Control cell, double width)> cells)
    {
        var row = Ui.Row(8);
        for (int k = 0; k < cells.Count; k++)
        {
            var (c, w) = cells[k];
            c.CustomMinimumSize = new Vector2(Ui.Px(w), c.CustomMinimumSize.Y);
            if (c is Label l) { l.HorizontalAlignment = k == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right; l.ClipText = true; l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; l.AutowrapMode = TextServer.AutowrapMode.Off; }
            c.SizeFlagsHorizontal = k == 0 ? SizeFlags.ExpandFill : SizeFlags.ShrinkEnd;
            row.AddChild(c);
        }
        return row;
    }
    static Label Cell(string text, Color? ink = null, int weight = 400) => Ui.Text(text, 13, ink ?? Ui.Ink, weight, false, false);

    void openReports(bool keep = false)
    {
        if (busy) return;
        casting = null;
        if (!keep) Sfx.tap();
        int scroll = keep && shell?.Kind == "reports" ? shell.Scroll.ScrollVertical : 0;
        var sh = MakeShell("reports", T.panels.reports.title, CloseBtn("close-reports", () => { closeOverlay(); refresh(); }), 900);
        var mineUnits = s.units.Where((u) => u.owner == ME).ToList();
        var cities = MyCities();
        sh.Top.AddChild(Ui.Named(Ui.Text(T.panels.reports.counts(cities.Count, mineUnits.Count, mineUnits.Count(canAct)), 12.5, Ui.Ink2, 400, false, false), "reports-counts"));
        sh.Top.AddChild(TabStrip("reports-tabs", reportsTab, T.panels.reports.tabs, (id) => id == "units" && mineUnits.Any(canAct) || id == "resources" && s.players[ME].@short.Count > 0,
            (id) => { reportsTab = id; Sfx.tap(); openReports(true); }));
        var body = new List<Control?>();
        if (reportsTab == "cities") body.AddRange(ReportCities(cities));
        else if (reportsTab == "units") body.AddRange(ReportUnits(mineUnits));
        else body.AddRange(ReportResources());
        Ui.Fill(sh.Body, body);
        ShowPanel(sh);
        if (keep) { void later() { GetTree().ProcessFrame -= later; if (IsInstanceValid(sh.Scroll)) sh.Scroll.ScrollVertical = scroll; } GetTree().ProcessFrame += later; }
    }

    /// A heading cell that sorts the table by its column (pressed again, the other way round).
    Control SortHead(string id, string label, double width, bool first)
    {
        bool on = reportsSort == id;
        var b = new Tap(on ? Ui.Card2.Lerp(Ui.Lit, 0.12f) : new Color(0, 0, 0, 0), on ? Ui.Lit : new Color(0, 0, 0, 0), 6, 4, 2, on ? 1 : 0, new Color(Ui.Ink, 0.07f)) { Name = $"rep-sort-{id}", TooltipText = T.panels.reports.sortTip };
        var text = Ui.Text(label + (on ? (reportsDesc ? " ▾" : " ▴") : ""), 11.5, on ? Ui.Lit : Ui.Ink2, 700, false, false);
        text.HorizontalAlignment = first ? HorizontalAlignment.Left : HorizontalAlignment.Right;
        b.AddChild(text);
        b.CustomMinimumSize = new Vector2(Ui.Px(width), 0);
        b.SizeFlagsHorizontal = first ? SizeFlags.ExpandFill : SizeFlags.ShrinkEnd;
        b.Pressed += () => { if (reportsSort == id) reportsDesc = !reportsDesc; else { reportsSort = id; reportsDesc = id != "name" && id != "build"; } openReports(true); };
        return b;
    }

    IEnumerable<Control> ReportCities(List<City> cities)
    {
        if (cities.Count == 0) { yield return Ui.Note(T.panels.reports.noCities); yield break; }
        double[] W = { 150, 46, 64, 58, 58, 58, 66, 170, 74 };
        var cm = contentment(s, ME);
        var rows = cities.Select((c) =>
        {
            var y = cityYields(s, c, cm);
            var hs = housing(s, c);
            double net = y.total.Get("food", 0) - 2 * c.size;
            bool ringed = besieged(s, c); // under siege: no growth, half production (Turn.cs)
            double eff = ringed ? Math.Min(0, net) : c.size >= hs.total ? 0 : c.size >= hs.total - 1 ? Math.Floor(Math.Max(0, net) / 2) : net;
            double? grow = eff > 0 ? Math.Max(1, Math.Ceiling((growthNeeded(s, c) - c.food) / eff)) : null;
            double prod = Math.Max(1, ringed ? Math.Floor(y.total.Get("production", 0) / 2) : y.total.Get("production", 0));
            var item = c.queue.Count > 0 ? c.queue[0] : null;
            double? left = item != null ? Math.Max(1, Math.Ceiling((itemCost(s, c, item) - c.progress.Get(itemKey(item), 0)) / prod)) : null;
            return (c, y, net, grow, item, left, build: item != null ? itemName(s, c, item) : "", capped: c.size >= hs.total && net > 0 && !ringed);
        }).ToList();
        IComparable key((City c, CityYields y, double net, double? grow, QueueItem? item, double? left, string build, bool capped) r) => reportsSort switch
        {
            "size" => r.c.size, "food" => r.net, "production" => r.y.total.Get("production", 0), "gold" => r.y.total.Get("gold", 0), "lore" => r.y.total.Get("lore", 0),
            "grow" => r.grow ?? 9999, "build" => r.build, "left" => r.left ?? 9999, _ => r.c.name,
        };
        rows = (reportsDesc ? rows.OrderByDescending(key) : rows.OrderBy(key)).ThenBy((r) => r.c.id).ToList();
        var cols = T.panels.reports.cityCols;
        var head = Ui.Row(8); head.Name = "rep-head";
        for (int k = 0; k < cols.Length; k++) head.AddChild(SortHead(cols[k].id, cols[k].label, W[k], k == 0));
        yield return Ui.Margin(head, Ui.Px(9), 0, Ui.Px(9), 2);
        foreach (var r in rows)
        {
            var c = r.c;
            var t = new Tap(Ui.Face, Ui.Edge, 6, 9, 5) { Name = $"rep-city-{c.id}", TooltipText = T.panels.reports.cityTip(c.name), SizeFlagsHorizontal = SizeFlags.ExpandFill };
            var name = Ui.Row(5, c.capital ? new IconView("star", 12, Ui.Lit, true) : null, Cell(c.name, Ui.Ink, 700));
            name.GetChild<Control>(name.GetChildCount() - 1).SizeFlagsHorizontal = SizeFlags.ExpandFill;
            Label yl(string k) => Cell(N(r.y.total.Get(k, 0)));
            var row = ReportRow(new (Control, double)[]
            {
                (name, W[0]), (Cell(N(c.size)), W[1]), (Cell(T.signed(r.net), r.net < 0 ? Ui.Warn : Ui.Ink), W[2]), (yl("production"), W[3]), (yl("gold"), W[4]), (yl("lore"), W[5]),
                (Cell(r.grow != null ? T.match.turns(r.grow.Value) : r.capped ? T.panels.reports.housing : T.panels.reports.never, r.grow == null && r.capped ? Ui.Warn : Ui.Ink2), W[6]),
                (Cell(r.item != null ? r.build : T.panels.reports.nothing, r.item != null ? Ui.Ink : Ui.Warn), W[7]),
                (Cell(r.left != null ? T.match.turns(r.left.Value) : T.panels.reports.never, Ui.Ink2), W[8]),
            });
            t.AddChild(row);
            int id = c.id;
            t.Pressed += () => { centre(c.x, c.y); openCity(id); };
            yield return t;
        }
    }

    /// What a unit is doing, as the Reports panel says it.
    string UnitState(Unit u)
    {
        if (u.carrier != null) return "aboard";
        if (canAct(u)) return "orders";
        if (u.dest != null) return "moving";
        if (u.exploring) return "exploring";
        if (u.fortified > 0) return "fortified";
        if (u.asleep) return u.resting ? "resting" : "asleep";
        return "done";
    }
    IEnumerable<Control> ReportUnits(List<Unit> units)
    {
        var filter = Ui.Btn((reportsIdleOnly ? "✓ " : "") + T.panels.reports.needsOrders, reportsIdleOnly ? "lens-on" : "lens", () => { reportsIdleOnly = !reportsIdleOnly; Sfx.tap(); openReports(true); }, "rep-needs-orders");
        filter.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        yield return filter;
        var list = units.Where((u) => !reportsIdleOnly || canAct(u)).OrderBy((u) => canAct(u) ? 0 : 1).ThenBy((u) => unitDef(s, u).cls == "civilian" ? 1 : 0).ThenBy((u) => unitDef(s, u).name).ThenBy((u) => u.id).ToList();
        if (list.Count == 0) { yield return Ui.Note(T.panels.reports.noUnits); yield break; }
        double[] W = { 260, 150, 200, 150 };
        var cols = T.panels.reports.unitCols;
        var head = ReportRow(cols.Select((c, k) => ((Control)Ui.Text(c.label, 11.5, Ui.Ink2, 700, false, false), W[k])).ToList());
        yield return Ui.Margin(head, Ui.Px(9), 4, Ui.Px(9), 2);
        var mineCities = s.cities.Where((c) => c.owner == ME).ToList();
        foreach (var u in list)
        {
            var d = unitDef(s, u);
            string st = UnitState(u);
            var near = mineCities.OrderBy((c) => dist(s, c.x, c.y, u.x, u.y)).FirstOrDefault();
            string where = T.panels.reports.at(u.x, u.y, near != null && dist(s, near.x, near.y, u.x, u.y) <= 4 ? near.name : null);
            var t = new Tap(Ui.Face, st == "orders" ? Ui.Lit.Lerp(Ui.PanelBg, 0.3f) : Ui.Edge, 6, 9, 4) { Name = $"rep-unit-{u.id}", TooltipText = T.panels.reports.unitTip, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            var name = Ui.Row(6, new IconView(Icons.ForItem("unit", u.type), 16, Ui.Ink2, true), Cell(d.name + (u.corps > 0 ? (u.corps == 2 ? " ◆◆" : " ◆") : ""), Ui.Ink, 700));
            double f = u.hp / 100;
            Color hc = f > 0.6 ? Ui.Good : f > 0.3 ? Ui.Todo : Ui.Warn;
            var hp = Ui.Row(5, new Bar(f, hc, 70, 6), Cell(N(u.hp)));
            var row = ReportRow(new (Control, double)[] { (name, W[0]), (hp, W[1]), (Cell(where, Ui.Ink2), W[2]), (Cell(T.panels.reports.states[st], st == "orders" ? Ui.Lit : Ui.Ink2, st == "orders" ? 700 : 400), W[3]) });
            t.AddChild(row);
            PediaLink(t, $"unit:{u.type}");
            int id = u.id;
            t.Pressed += () => { closeOverlay(); centre(u.x, u.y); select(Sel.Unit(id)); };
            yield return t;
        }
    }

    IEnumerable<Control> ReportResources()
    {
        var p = s.players[ME];
        var sb = stockBreakdown(s, ME);
        double[] W = { 220, 90, 110, 110, 130 };
        var cols = T.panels.reports.resCols;
        var head = ReportRow(cols.Select((c, k) => ((Control)Ui.Text(c.label, 11.5, Ui.Ink2, 700, false, false), W[k])).ToList());
        yield return Ui.Margin(head, Ui.Px(9), 4, Ui.Px(9), 2);
        foreach (var k in STRATEGICS)
        {
            var b = sb[k];
            double have = p.stock.Get(k, 0), left = stockTurnsLeft(have, b.income, b.draw);
            bool empty = p.@short.Contains(k), down = b.income * SUPPLY_EVERY < b.draw;
            var t = new PanelContainer { Name = $"rep-res-{k}" };
            t.AddThemeStyleboxOverride("panel", Ui.Frame("plate", Ui.Face, empty ? Ui.Warn : Ui.Edge, 6, 1, 9, 5));
            var name = Ui.Row(6, new IconView(k, 16, empty ? Ui.Warn : Ui.Ink2, true), Cell(RESOURCE_NAME[k], Ui.Ink, 700));
            var row = ReportRow(new (Control, double)[]
            {
                (name, W[0]), (Cell(N(have), empty ? Ui.Warn : Ui.Ink, 700), W[1]), (Cell(T.signed(b.income), Ui.Good), W[2]),
                (Cell(b.draw > 0 ? $"−{N(b.draw)} / 5" : "0", down ? Ui.Warn : Ui.Ink2), W[3]),
                (Cell(T.panels.reports.turnsLeft(double.IsFinite(left) && have > 0 ? Math.Ceiling(left) : null), down ? Ui.Warn : Ui.Ink2), W[4]),
            });
            var col = Ui.Col(3, row);
            var src = new List<string>();
            if (b.incomeLines.Count > 0) src.Add($"{T.panels.src.comesIn}: {string.Join(", ", b.incomeLines.Select((l) => $"{l.label} {T.signed(l.n)}"))}");
            if (b.drawLines.Count > 0) src.Add($"{T.panels.src.drawn}: {string.Join(", ", b.drawLines.Select((l) => $"{l.label} ×{N(l.n)}"))}");
            if (src.Count > 0) col.AddChild(RichTips.Para(string.Join(" · ", src), 12, Ui.Ink2, 400, null, Ui.Px(800)));
            t.AddChild(col);
            PediaLink(t, $"res:{k}");
            yield return t;
        }
        yield return Ui.Margin(Ui.Note(T.panels.reports.resNote), 0, 6, 0, 0);
    }

    /// For tests: what the Reports panel lists against what the realm holds.
    public string ReportsState()
    {
        if (shell?.Kind != "reports") return "reports not open";
        var body = shell.Body;
        int cityRows = body.FindChildren("rep-city-*", "", true, false).Count, unitRows = body.FindChildren("rep-unit-*", "", true, false).Count, resRows = body.FindChildren("rep-res-*", "", true, false).Count;
        var order = body.FindChildren("rep-city-*", "", true, false).OfType<Control>().Select((c) => cityById(s, int.Parse(c.Name.ToString()[9..]))?.name ?? "?");
        return $"tab {reportsTab}, sort {reportsSort}{(reportsDesc ? " desc" : "")}: city rows {cityRows} of {s.cities.Count((c) => c.owner == ME)}, unit rows {unitRows} of {s.units.Count((u) => u.owner == ME)} ({s.units.Count((u) => u.owner == ME && canAct(u))} need orders, filter {(reportsIdleOnly ? "on" : "off")}), resource rows {resRows}; order: {string.Join(", ", order)}";
    }
}
