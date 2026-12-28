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
