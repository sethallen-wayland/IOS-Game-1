// Rule checks for the breakdowns the top bar's tooltips and the Reports panel show: their lines always add up to the totals the
// rules pay out (income, the strategic stocks' income and draw, and Fame), in small worlds and through whole matches.
using Meridian.Core;
using static Meridian.Core.Engine;

public static partial class Checks
{
    /// Every breakdown of a player against the rules' own totals; the first difference is a failure.
    static void BreakdownsAddUp(State s, int pid, string where)
    {
        var inc = income(s, pid);
        var b = incomeBreakdown(s, pid);
        void same(double got, double want, string what) { if (Math.Abs(got - want) > 1e-9) throw new Fail($"{where}, player {pid}: {what} lines add up to {Js.Str(got)}, the rules give {Js.Str(want)}"); }
        same(b["gold"].lines.Sum((l) => l.n), inc.gold, "gold"); same(b["gold"].total, inc.gold, "gold total");
        same(b["lore"].lines.Sum((l) => l.n), inc.lore, "lore");
        same(b["culture"].lines.Sum((l) => l.n), inc.culture, "culture");
        same(b["mana"].lines.Sum((l) => l.n), inc.mana, "mana");
        double cityGold = s.cities.Where((c) => c.owner == pid).Sum((c) => cityYields(s, c).total["gold"]);
        same(b["gold"].byCity.Sum((l) => l.n), cityGold, "gold by city");
        var si = stockIncome(s, pid); var sd = stockDraw(s, pid); var sb = stockBreakdown(s, pid);
        foreach (var k in STRATEGICS)
        {
            same(sb[k].incomeLines.Sum((l) => l.n), si[k], $"{k} income");
            same(sb[k].drawLines.Sum((l) => l.n), sd[k], $"{k} draw");
        }
        same(fameLines(s, pid).Sum((l) => l.n), fame(s, pid), "fame");
    }

    static void Breakdowns()
    {
        Test("breakdowns: gold is taken apart into city lines, unit upkeep and building upkeep that add up to income", () =>
        {
            var s = World(peace: true);
            var a = C(s, 0, 5, 5, 4); var b = C(s, 0, 12, 5, 2);
            a.buildings.Add("granary"); a.buildings.Add("monument");
            U(s, 0, "warrior", 6, 6); U(s, 0, "archer", 7, 6);
            var inc = incomeBreakdown(s, 0);
            Eq(LineOf(inc["gold"].lines, "@unitUpkeep"), -(unitDefFor("humans", "warrior").upkeep + unitDefFor("humans", "archer").upkeep), "unit upkeep");
            double bu = buildingDefFor("humans", "granary").upkeep + buildingDefFor("humans", "monument").upkeep;
            Eq(LineOf(inc["gold"].lines, "@buildingUpkeep"), bu != 0 ? -bu : null, "building upkeep");
            Eq(inc["gold"].byCity.Count, 2, "two cities");
            BreakdownsAddUp(s, 0, "a small realm");
        });
        Test("breakdowns: a realm that pays upkeep in mana shows it as one mana line, and heroes' gifts as another", () =>
        {
            var s = World(new[] { "darkelves", "humans" }, peace: true);
            C(s, 0, 5, 5, 3);
            U(s, 0, "warrior", 6, 6);
            var inc = incomeBreakdown(s, 0);
            Eq(LineOf(inc["gold"].lines, "@unitUpkeep"), null, "no gold upkeep");
            True(LineOf(inc["mana"].lines, "@manaUpkeep") is double m && m < 0, "upkeep paid in mana");
            BreakdownsAddUp(s, 0, "the Nyxari");
        });
        Test("breakdowns: discontent and weariness make one line of percentages, and the lines still add up", () =>
        {
            var s = World(peace: false);
            C(s, 0, 5, 5, 9); C(s, 0, 12, 5, 7);
            s.players[0].weariness = 400;
            var inc = incomeBreakdown(s, 0);
            True(inc["gold"].lines.Any((l) => l.label == "@percent"), "a line for the percentages");
            BreakdownsAddUp(s, 0, "a weary realm");
        });
        Test("breakdowns: strategic stocks come in by city and Armoury and are drawn by unit type and Foundry", () =>
        {
            var s = World(peace: true);
            Tech(s, 0, "herding", "bronze", "riding");
            var c = C(s, 0, 5, 5, 3);
            var t = T(s, 6, 5); t.resource = "horses"; t.improvement = "pasture";
            U(s, 0, "horseman", 7, 7); U(s, 0, "horseman", 8, 7);
            var sb = stockBreakdown(s, 0);
            Eq(LineOf(sb["horses"].incomeLines, c.name), 1.0, "the city's pasture");
            Eq(LineOf(sb["horses"].drawLines, unitDefFor("humans", "horseman").name), 2.0, "two horsemen");
            BreakdownsAddUp(s, 0, "horses");
        });
        Test("breakdowns: through a whole match every realm's breakdowns add up to its totals every 25 turns", () =>
        {
            var races = Balance.RacesFor("small", 5);
            int checkedAt = 0;
            Balance.Play(4242, "small", races, (st, a) =>
            {
                if (a.type != "endTurn" || st.turn % 25 != 0 || st.current != 0) return;
                foreach (var p in st.players) if (p.alive) BreakdownsAddUp(st, p.id, $"turn {st.turn}");
                checkedAt++;
            }, untilTurn: 300);
            True(checkedAt >= 5, $"checked at {checkedAt} points");
        });
    }
}
