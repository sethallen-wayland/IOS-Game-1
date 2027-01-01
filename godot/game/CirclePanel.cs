// The Circles of Power: the top bar's button and the panel that took the research tree's place. A realm rises through
// five Circles, each paid for in lore and in land shaped to its school, and each opens a whole tier of crafts at once.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

public partial class MatchScreen
{
    /// The colour each school's shaped land is drawn in, on the map and in the panels.
    public static readonly Dictionary<string, string> SCHOOL_INK = new() { ["life"] = "#6fd36a", ["flame"] = "#ff8a3d", ["sight"] = "#8fd0ff", ["shadow"] = "#b07cff" };

    /// The top bar's Circle button: the Circle the realm stands in and how far it is from the next.
    Tap CircleBtn(double lorePerTurn)
    {
        var p = s.players[ME];
        bool top = p.circle >= CIRCLE_MAX;
        int next = Math.Min(CIRCLE_MAX, p.circle + 1);
        double cost = top ? 1 : CIRCLE_COST[next];
        int land = shapedCount(s, ME), needLand = top ? ASCEND_LAND : CIRCLE_LAND[next];
        string text = top ? T.circles.fifth
            : land < needLand ? T.circles.landShort(needLand - land)
            : T.match.turns(Math.Max(1, Math.Ceiling((cost - p.lore) / Math.Max(1, lorePerTurn))));
        var btn = new Tap(Ui.Face, Ui.Edge, 10, 9, 4, 1) { Name = "tech", Disabled = busy, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 0.8f, CustomMinimumSize = new Vector2(0, Ui.Px(48)), TooltipText = T.circles.tip(circleName(p.circle), SCHOOL_BY_ID[schoolOf(s, ME)].name) };
        var head = Ui.Text(circleName(p.circle).ToUpperInvariant(), 10, Ui.Ink2, 600, false, false);
        var body = Ui.Clip(text, 13, Ui.Ink, 700);
        var col = Ui.Col(0, head, body); col.Alignment = BoxContainer.AlignmentMode.Center; col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        if (!top) col.AddChild(Ui.Margin(new Bar(Math.Min(p.lore / cost, Math.Min(1, land / (double)Math.Max(1, needLand))), Ui.C(SCHOOL_INK[schoolOf(s, ME)]), 0, 4), 0, 2, 0, 0));
        btn.AddChild(Ui.Row(7, new IconView("lore", 20, Ui.Ink, true), col));
        btn.Pressed += openCircles;
        Ui.Off(btn, busy);
        return btn;
    }

    /// The top bar's magic button, where the traditions button stood: the spell being studied and how long it will take.
    Tap MagicBtn()
    {
        var p = s.players[ME];
        bool idle = p.study == null && openStudies(s, ME).Count > 0;
        string text = p.study != null ? T.match.turns(studyTurns(s, ME, p.study)) : idle ? T.circles.chooseSpell : T.circles.noSpell;
        var btn = new Tap(Ui.Face, idle && myTurn() ? Ui.Lit : Ui.Edge, 10, 9, 4, idle && myTurn() ? 2 : 1) { Name = "traditions", Disabled = busy, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 0.8f, CustomMinimumSize = new Vector2(0, Ui.Px(48)), TooltipText = (p.study != null ? SPELL_BY_ID[p.study].name + "\n" : "") + T.circles.magicTip };
        var head = Ui.Text(T.circles.magic.ToUpperInvariant(), 10, Ui.Ink2, 600, false, false);
        var body = Ui.Clip(text, 13, idle && myTurn() ? Ui.Lit : Ui.Ink, 700);
        var col = Ui.Col(0, head, body); col.Alignment = BoxContainer.AlignmentMode.Center; col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        if (p.study != null) col.AddChild(Ui.Margin(new Bar(p.studyPts / Math.Max(1, studyCost(s, ME, p.study)), Ui.C(Icons.ICONS["mana"].color), 0, 4), 0, 2, 0, 0));
        btn.AddChild(Ui.Row(7, new IconView("mana", 20, Ui.Ink, true), col));
        btn.Pressed += openSpellTree;
        Ui.Off(btn, busy);
        return btn;
    }

    /// The Circles panel: where the realm stands, what the next Circle asks, what each Circle opens, and the road to Ascendancy.
    void openCircles()
    {
        if (busy) return;
        casting = null;
        Sfx.tap();
        var p = s.players[ME];
        string school = schoolOf(s, ME);
        Color ink = Ui.C(SCHOOL_INK[school]);
        var sh = MakeShell("tech", T.circles.title, CloseBtn("close-tech", closeOverlay), 640);
        int land = shapedCount(s, ME);
        double lorePer = Math.Max(1, income(s, ME).lore);

        // where the realm stands
        var stand = Ui.Row(10, new IconView("lore", 30, ink, true), Ui.Col(2,
            Ui.Text(T.circles.standing(circleName(p.circle)), 18, Ui.Lit, 700, true, false),
            Ui.Text(T.circles.school(SCHOOL_BY_ID[school].name, SCHOOL_BY_ID[school].desc), 13, Ui.Ink2)));
        stand.Name = "circle-now";
        sh.Body.AddChild(stand);
        sh.Body.AddChild(Ui.Text(T.circles.shapingHow(SCHOOL_BY_ID[school].name, T.circles.shapeEffect[school]), 13, Ui.Ink));
        if (p.school2 != null) sh.Body.AddChild(Ui.Text(T.circles.secondNow(SCHOOL_BY_ID[p.school2].name, T.circles.shapeEffect[p.school2]), 13, Ui.Ink));

        // choosing a path: the first at the start, the second at the Third Circle
        bool choosing = p.school == null || (p.school2 == null && p.circle >= SECOND_PATH_CIRCLE);
        if (choosing)
        {
            sh.Body.AddChild(Ui.H4(p.school == null ? T.circles.pickHead : T.circles.pickSecondHead));
            sh.Body.AddChild(Ui.Muted(p.school == null ? T.circles.pickHow(SCHOOL_BY_ID[AFFINITY[p.race]].name) : T.circles.pickSecondHow, 12.5));
            var grid = new List<Control>();
            foreach (var sc in SCHOOLS)
            {
                if (Y(pathBlock(s, ME, sc.id))) continue;
                var boon = PATH_BOON[sc.id];
                bool race = AFFINITY[p.race] == sc.id;
                var tap = new Tap(Ui.Well, Ui.C(SCHOOL_INK[sc.id]), 9, 10, 8, race ? 2 : 1) { Name = $"path-{sc.id}", SizeFlagsHorizontal = SizeFlags.ExpandFill };
                tap.AddChild(Ui.Col(3,
                    Ui.Text(sc.name + (race ? T.circles.raceMark : ""), 15, Ui.C(SCHOOL_INK[sc.id]), 700, true, false),
                    Ui.Text(T.circles.pathCard(sc.desc, T.circles.shapeEffect[sc.id], N(boon.n), T.match.yieldName[boon.yield].ToLowerInvariant()), 12, Ui.Ink)));
                string id = sc.id;
                tap.Pressed += () => { if (act(new Act { type = "path", job = id })) { openCircles(); refreshBars(); } };
                grid.Add(tap);
            }
            var g = Ui.Grid(2, grid.ToArray()); g.Name = "paths";
            sh.Body.AddChild(g);
        }

        // the next Circle
        if (p.circle < CIRCLE_MAX)
        {
            int next = p.circle + 1;
            sh.Body.AddChild(Ui.H4(T.circles.nextHead(circleName(next))));
            double cost = CIRCLE_COST[next];
            sh.Body.AddChild(Need("circle-lore", "lore", T.circles.loreLine(Math.Floor(p.lore), cost, Math.Max(0, Math.Ceiling((cost - p.lore) / lorePer))), p.lore / cost, Ui.C(Icons.ICONS["lore"].color)));
            sh.Body.AddChild(Need("circle-land", "city", T.circles.landLine(land, CIRCLE_LAND[next]), land / (double)CIRCLE_LAND[next], ink));
            sh.Body.AddChild(Ui.Muted(T.circles.rises, 12));
        }

        // Workings: a city shapes its next tile now, for mana
        {
            double cost = shapeCost(s, ME);
            sh.Body.AddChild(Ui.H4(T.circles.workHead));
            sh.Body.AddChild(Ui.Muted(T.circles.workHow(cost, p.shapedOn == s.turn), 12.5));
            int k = 0;
            foreach (var c in s.cities.Where((c) => c.owner == ME).OrderByDescending((c) => c.capital).ThenBy((c) => c.id))
            {
                string? why = shapeBlock(s, ME, c);
                int done = cityTiles(s, c).Count((i) => s.tiles[i].shaped != null);
                var line = Ui.Row(8, Ui.Expand(Ui.Text(T.circles.workCity(c.name, done, (int)Math.Max(1, Math.Ceiling((shapeNeeded(s, c) - c.shaping) / Math.Max(1, shapePower(s, c))))), 13, Ui.Ink)),
                    Ui.Btn(T.circles.workBtn(cost), why == null ? "act" : "quiet", () => { if (act(new Act { type = "shape", city = c.id })) { openCircles(); refreshBars(); } }, $"shape-{c.id}"));
                if (why != null) line.TooltipText = why;
                sh.Body.AddChild(Ui.Margin(line, 0, 2));
                if (++k >= 12) break;
            }
        }

        // what each Circle opens
        sh.Body.AddChild(Ui.H4(T.circles.listHead));
        for (int k = 1; k <= CIRCLE_MAX; k++)
        {
            bool have = p.circle >= k, now = p.circle == k;
            var opens = circleOpens(k).Select((t) => t.unlocks).Where((u) => !string.IsNullOrEmpty(u));
            var row = Ui.Col(2,
                Ui.Row(6, new IconView(have ? "check" : "lock", 13, have ? ink : Ui.Ink2, true),
                    Ui.Text(circleName(k) + (k > 1 ? T.circles.costs(CIRCLE_COST[k], CIRCLE_LAND[k]) : ""), 14, now ? Ui.Lit : have ? Ui.Ink : Ui.Ink2, 700, false, false)),
                Ui.Text(string.Join(" · ", opens), 12, have ? Ui.Ink2 : new Color(Ui.Ink2, 0.75f)));
            var box = new PanelContainer { Name = $"circle-{k}" };
            box.AddThemeStyleboxOverride("panel", Ui.Box(now ? new Color(ink, 0.10f) : Ui.Well, now ? ink : Ui.Line, 9, now ? 2 : 1, 10, 7));
            box.AddChild(row);
            sh.Body.AddChild(Ui.Margin(box, 0, 3));
        }

        // Ascendancy
        sh.Body.AddChild(Ui.H4(T.circles.ascendHead));
        sh.Body.AddChild(Ui.Text(T.circles.ascendHow(ASCEND_LAND), 13, Ui.Ink));
        sh.Body.AddChild(Need("ascend-land", "city", T.circles.landLine(land, ASCEND_LAND), land / (double)ASCEND_LAND, ink));
        ShowPanel(sh);
    }

    /// One requirement as a line with a bar under it.
    static Control Need(string name, string icon, string text, double frac, Color fill)
    {
        var col = Ui.Col(3, Ui.Row(6, new IconView(icon, 14, fill, true), Ui.Text(text, 13, Ui.Ink, 600, false, false)), new Bar(Math.Clamp(frac, 0, 1), fill, 0, 6));
        col.Name = name;
        return Ui.Margin(col, 0, 4, 0, 2);
    }
}
