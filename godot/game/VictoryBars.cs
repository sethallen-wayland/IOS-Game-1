// The Realm panel's ways to win as bars (the panels group): for each victory, a bar for every realm you have met (unmet realms are
// left out, as on the scoreboard), yours lit, the leader marked, and your next step; then Fame the same way, and your Fame by its parts.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

public partial class MatchScreen
{
    /// The realms shown on the bars: yours first, then every living realm you have met.
    List<Player> VictoryRealms() => s.players.Where((p) => p.alive && (p.id == ME || hasMet(s, ME, p.id))).OrderBy((p) => p.id == ME ? 0 : 1).ThenBy((p) => p.id).ToList();

    /// One realm's bar: its colour and name, how far along, the figures, and a mark if it leads.
    Control VictoryBar(string kind, Player p, double have, double need, bool leads, bool open)
    {
        var race = RACES[p.race];
        bool me = p.id == ME;
        var name = Ui.Clip(me ? $"{race.name} ({T.panels.vic.you})" : race.name, 13, me ? Ui.Lit : Ui.Ink, me ? 700 : 400);
        name.CustomMinimumSize = new Vector2(Ui.Px(150), 0); name.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        Color fill = me ? Ui.Lit : Palette.PlayerColor(p.race).Lerp(Ui.Ink2, 0.25f);
        if (!open) fill = new Color(fill, 0.4f);
        var bar = new Bar(need > 0 ? Math.Min(1, have / need) : 0, fill, 0, me ? 9 : 7) { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        var fig = Ui.Text(kind == "fame" ? N(have) : T.panels.vic.have(have, need), 12.5, me ? Ui.Ink : Ui.Ink2, 700, false, false);
        fig.CustomMinimumSize = new Vector2(Ui.Px(52), 0); fig.HorizontalAlignment = HorizontalAlignment.Right;
        Control mark = leads ? Ui.Row(3, new IconView("star", 12, Ui.Gold, true), Ui.Text(T.panels.vic.leader, 11, Ui.Gold, 700, false, false)) : Ui.Spacer(false, Ui.Px(50));
        mark.CustomMinimumSize = new Vector2(Ui.Px(58), 0);
        var row = Ui.Row(8, new Dot(Palette.PlayerColor(p.race)), name, bar, fig, mark);
        row.Name = $"vic-{kind}-{p.race}";
        return row;
    }

    /// The ways to win, as bars, with your next step for each; Fame last, with its parts.
    IEnumerable<Control> VictorySection()
    {
        yield return Ui.H4(T.match.realm.victory, 2, "star");
        yield return Ui.Muted(T.panels.vic.info, 13);
        var realms = VictoryRealms();
        var pr = realms.ToDictionary((p) => p.id, (p) => victoryProgress(s, p.id));
        var me = pr[ME];
        var all = Ui.Col(10); all.Name = "victories";
        foreach (string k in EARLY_VICTORIES)
        {
            var mine = me[k];
            double need = k == "conquest" && !mine.open ? s.players.Count : mine.need;
            var box = new PanelContainer { Name = $"vic-{k}" };
            box.AddThemeStyleboxOverride("panel", Ui.Frame("plate", Ui.Card, Ui.Line, 8, 1, 10, 7));
            var col = Ui.Col(4);
            var head = Ui.Row(8, new IconView(k == "conquest" ? "attack" : k == "league" ? "state" : k == "dominion" ? "sprout" : "lore", 15, Ui.Trim, k != "lore"), Ui.Text(T.match.realm.kinds[k], 14, Ui.Ink, 700, true, false),
                Ui.Text(T.panels.vic.goal(k, need), 12.5, Ui.Ink2, 400, false, false));
            if (!mine.open) head.AddChild(Ui.Text($"· {(k == "league" ? T.panels.vic.closedLeague : T.panels.vic.closed)}", 12.5, Ui.Warn, 600, false, false));
            col.AddChild(head);
            int top = realms.Max((p) => pr[p.id][k].have);
            foreach (var p in realms)
            {
                var g = pr[p.id][k];
                col.AddChild(VictoryBar(k, p, g.have, k == "conquest" && !g.open ? need : g.need, top > (k == "conquest" ? 1 : 0) && g.have == top, mine.open));
            }
            col.AddChild(Ui.Named(Ui.Text(NextStep(k, mine), 12.5, Ui.Good.Lerp(Ui.Ink, 0.3f), 600), $"vic-{k}-next"));
            box.AddChild(col);
            all.AddChild(box);
        }
        // Fame: the most at the last turn wins
        {
            var box = new PanelContainer { Name = "vic-fame" };
            box.AddThemeStyleboxOverride("panel", Ui.Frame("plate", Ui.Card, Ui.Line, 8, 1, 10, 7));
            var col = Ui.Col(4);
            col.AddChild(Ui.Row(8, new IconView("fame", 15), Ui.Text(T.panels.vic.fame, 14, Ui.Ink, 700, true, false), Ui.Text(T.panels.vic.goal("fame", 0), 12.5, Ui.Ink2, 400, false, false)));
            var fames = realms.ToDictionary((p) => p.id, (p) => fame(s, p.id));
            double most = Math.Max(1, fames.Values.Max());
            foreach (var p in realms) col.AddChild(VictoryBar("fame", p, fames[p.id], most, fames[p.id] == fames.Values.Max() && fames[p.id] > 0, true));
            var lines = fameLines(s, ME).Where((l) => l.n != 0).ToList();
            var best = lines.Where((l) => l.n > 0).OrderByDescending((l) => l.n).FirstOrDefault();
            col.AddChild(Ui.Named(Ui.Text(T.panels.vic.nextFame(best != null ? T.panels.src.fame.GetValueOrDefault(best.label, best.label).Split(" (")[0] : T.panels.src.fame["population"].Split(" (")[0]), 12.5, Ui.Good.Lerp(Ui.Ink, 0.3f), 600), "vic-fame-next"));
            box.AddChild(col);
            all.AddChild(box);
        }
        yield return all;
        if (s.players.Any((p) => p.alive && p.id != ME && !hasMet(s, ME, p.id))) yield return Ui.Text(T.panels.vic.unmet, 12, Ui.Ink2);
        // your Fame by its parts
        yield return Ui.H4(T.panels.vic.fameBreakdown, 12, "fame");
        {
            var grid = new GridContainer { Columns = 4, Name = "fame-breakdown" };
            grid.AddThemeConstantOverride("h_separation", Ui.Px(16)); grid.AddThemeConstantOverride("v_separation", Ui.Px(3));
            foreach (var l in fameLines(s, ME).Where((l) => l.n != 0))
            {
                var name = Ui.Text(T.panels.src.fame.GetValueOrDefault(l.label, l.label), 12.5, Ui.Ink2, 400, false, false); name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                var v = Ui.Text(N(l.n), 12.5, l.n < 0 ? Ui.Warn : Ui.Ink, 700, false, false); v.HorizontalAlignment = HorizontalAlignment.Right; v.CustomMinimumSize = new Vector2(Ui.Px(36), 0);
                grid.AddChild(name); grid.AddChild(v);
            }
            if (grid.GetChildCount() % 4 != 0) { grid.AddChild(new Control()); grid.AddChild(new Control()); }
            var total = Ui.Text($"{T.panels.src.fameTotal} {N(fame(s, ME))}", 13.5, Ui.Lit, 700, false, false);
            grid.AddChild(total); grid.AddChild(new Control());
            yield return grid;
        }
    }

    /// What you would do next toward a victory.
    string NextStep(string kind, Progress mine)
    {
        var p = s.players[ME];
        var cap = s.cities.FirstOrDefault((c) => c.owner == ME && c.capital) ?? s.cities.FirstOrDefault((c) => c.owner == ME);
        switch (kind)
        {
            case "conquest":
            {
                if (!mine.open) return T.panels.vic.closedNote;
                var seats = s.cities.Where((c) => c.seat != null && c.owner != ME).ToList();
                if (!s.cities.Any((c) => c.seat == ME && c.owner == ME)) return T.panels.vic.nextConquestHold;
                // only first cities of realms met (and found): an unmet realm's city is neither named nor its people
                var known = seats.Where((c) => hasMet(s, ME, c.seat!.Value) && s.players[ME].explored[idx(s, c.x, c.y)] != 0).ToList();
                var target = cap == null ? known.FirstOrDefault() : known.OrderBy((c) => dist(s, cap.x, cap.y, c.x, c.y)).FirstOrDefault();
                if (target == null && seats.Count > 0) return T.panels.vic.nextConquestFind;
                return target != null ? T.panels.vic.nextConquest(target.name, RACES[s.players[target.seat!.Value].race].name) : T.panels.vic.nextConquestHold;
            }
            case "league":
            {
                var states = s.cities.Where((c) => c.state != null && c.owner == NEUTRAL && c.state.met.Contains(ME) && standing(s, c, ME) != "ally").OrderByDescending((c) => c.state!.influence[ME]).ToList();
                return states.Count > 0 ? T.panels.vic.nextLeague(states[0].name, states[0].state!.influence[ME], ALLY_AT) : T.panels.vic.nextLeagueNone;
            }
            case "dominion":
            {
                double left = mine.need - mine.have;
                return T.panels.vic.nextDominion(left);
            }
            default:
            {
                if (p.circle < CIRCLE_MAX) return T.panels.vic.nextLore(circleName(p.circle + 1), circleBlock(s, ME) ?? "It comes as your turn begins");
                double land = ASCEND_LAND - shapedCount(s, ME);
                return land > 0 ? T.panels.vic.nextLoreLand(land) : T.panels.vic.nextLoreWork;
            }
        }
    }

    /// For tests: the bars on the Realm panel's Overview, by victory, against the realms that should be shown.
    public string VictoryState()
    {
        if (shell?.Kind != "realm") return "realm not open";
        var realms = VictoryRealms();
        var parts = new List<string>();
        foreach (var k in EARLY_VICTORIES.Append("fame"))
        {
            var rows = shell.Body.FindChildren($"vic-{k}-*", "", true, false).Where((n) => !n.Name.ToString().EndsWith("-next")).Select((n) => n.Name.ToString()[(5 + k.Length)..]).ToList();
            parts.Add($"{k}: {rows.Count} rows ({string.Join(",", rows)})");
        }
        return $"met realms shown {realms.Count} ({string.Join(",", realms.Select((p) => p.race))}); {string.Join("; ", parts)}; next: {(shell.Body.FindChild("vic-conquest-next", true, false) as Label)?.Text}";
    }
}
