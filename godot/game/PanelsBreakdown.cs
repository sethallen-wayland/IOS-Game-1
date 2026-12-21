// The top bar's tooltips taken apart (the panels group): gold, lore and mana by source, with upkeep and percentages; Fame by its
// parts; each strategic stock by where it comes in and what draws on it. The rules give the lines (Meridian.Core/Breakdown.cs),
// which always add up to the totals shown.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

public partial class MatchScreen
{
    /// The tooltip of a readout of the top bar: its total, then its lines by source.
    Control StatTip(Control line, string id, string label, double value, double? per)
    {
        return RichTips.Attach(line, () =>
        {
            float w = Ui.Px(330);
            var col = Ui.Col(4);
            if (id == "fame")
            {
                col.AddChild(Ui.Text(T.panels.src.fameHead(fame(s, ME)), 14, Ui.Lit, 700, false, false));
                var lines = fameLines(s, ME).Where((l) => l.n != 0).Select((l) => (T.panels.src.fame.GetValueOrDefault(l.label, l.label), l.n));
                col.AddChild(RichTips.Lines(lines, T.panels.src.fameTotal, fame(s, ME), (n) => N(n), w));
            }
            else
            {
                var b = incomeBreakdown(s, ME)[id];
                col.AddChild(Ui.Text(T.panels.src.head(label, value, b.total), 14, Ui.Lit, 700, false, false));
                col.AddChild(RichTips.Lines(b.lines.Select((l) => (T.panels.src.label(l.label), l.n)), T.panels.src.total, b.total, (n) => T.signed(n), w));
                if (b.byCity.Count > 1)
                {
                    col.AddChild(Ui.Text(T.panels.src.byCity, 11.5, Ui.Trim, 700, false, false));
                    col.AddChild(RichTips.Para(string.Join(" · ", b.byCity.Select((c) => T.panels.src.cityShare(c.label, c.n))), 12, Ui.Ink2, 400, null, w, false));
                }
            }
            col.AddChild(Ui.Margin(Ui.Text(T.panels.src.lockHint, 11, Ui.Ink2, 400), 0, 3, 0, 0));
            col.CustomMinimumSize = new Vector2(w, 0);
            return col;
        });
    }
    /// The tooltip of a stock: what is held, where it comes in, what draws on it, and how long it lasts.
    Control StockTip(Control line, string k, Player p, double inc, double draw)
    {
        return RichTips.Attach(line, () =>
        {
            float w = Ui.Px(330);
            var b = stockBreakdown(s, ME)[k];
            double have = p.stock.Get(k, 0), left = stockTurnsLeft(have, inc, draw);
            var col = Ui.Col(4, Ui.Text(T.panels.src.stockHead(RESOURCE_NAME[k], have), 14, Ui.Lit, 700, false, false));
            col.AddChild(Ui.Text(T.panels.src.comesIn, 11.5, Ui.Trim, 700, false, false));
            if (b.incomeLines.Count > 0) col.AddChild(RichTips.Lines(b.incomeLines.Select((l) => (l.label, l.n)), null, null, (n) => T.signed(n), w));
            else col.AddChild(Ui.Text(T.panels.src.nothingIn, 12, Ui.Ink2));
            col.AddChild(Ui.Text(T.panels.src.drawn, 11.5, Ui.Trim, 700, false, false));
            if (b.drawLines.Count > 0) col.AddChild(RichTips.Lines(b.drawLines.Select((l) => (l.label, -l.n)), null, null, (n) => T.signed(n), w));
            else col.AddChild(Ui.Text(T.panels.src.nothingDrawn, 12, Ui.Ink2));
            col.AddChild(Ui.Text(T.panels.src.net(inc, draw), 12.5, inc * SUPPLY_EVERY < draw ? Ui.Warn : Ui.Good, 600));
            col.AddChild(Ui.Text(T.panels.src.dry(double.IsFinite(left) && have > 0 ? Math.Ceiling(left) : null) + (p.@short.Contains(k) ? T.match.stockShort : ""), 12, Ui.Ink2));
            col.AddChild(Ui.Margin(Ui.Text(T.panels.src.lockHint, 11, Ui.Ink2, 400), 0, 3, 0, 0));
            col.CustomMinimumSize = new Vector2(w, 0);
            return col;
        });
    }

    /// For tests: every breakdown of the top bar, its lines added up against the total it shows.
    public string BreakdownCheck()
    {
        var parts = new List<string>();
        var inc = income(s, ME);
        var b = incomeBreakdown(s, ME);
        bool ok = true;
        void one(string name, double sum, double shown) { bool same = Math.Abs(sum - shown) < 1e-9; ok &= same; parts.Add($"{name} {N(sum)}={N(shown)}{(same ? "" : " MISMATCH")}"); }
        one("gold", b["gold"].lines.Sum((l) => l.n), inc.gold);
        one("lore", b["lore"].lines.Sum((l) => l.n), inc.lore);
        one("mana", b["mana"].lines.Sum((l) => l.n), inc.mana);
        one("culture", b["culture"].lines.Sum((l) => l.n), inc.culture);
        one("fame", fameLines(s, ME).Sum((l) => l.n), fame(s, ME));
        var sb = stockBreakdown(s, ME); var si = stockIncome(s, ME); var sd = stockDraw(s, ME);
        foreach (var k in STRATEGICS) { one($"{k}-in", sb[k].incomeLines.Sum((l) => l.n), si[k]); one($"{k}-draw", sb[k].drawLines.Sum((l) => l.n), sd[k]); }
        return $"{(ok ? "all add up" : "MISMATCH")}: {string.Join(", ", parts)}; gold lines: {string.Join("; ", b["gold"].lines.Select((l) => $"{T.panels.src.label(l.label)} {T.signed(l.n)}"))}";
    }
}
