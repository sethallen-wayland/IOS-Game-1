// Rule checks for buying outright, casters opened by the magic tree, and regard from a long peace.
using Meridian.Core;
using static Meridian.Core.Engine;

public static partial class Checks
{
    static void More()
    {
        Test("buy: a unit or building bought outright, at three times its production, without the queue", () =>
        {
            var s = World(peace: true); var c = C(s, 0, 10, 10); var p = s.players[0]; Tech(s, 0, "farming", "irrigation");
            c.queue.Add(new QueueItem { kind = "unit", id = "warrior" }); c.progress["unit:warrior"] = 7;
            var w = new QueueItem { kind = "unit", id = "warrior" };
            double cost = buyCost(s, c, w);
            Eq(cost, itemCost(s, c, w) * 3, "the price");
            p.gold = cost - 1; True(canDo(s, new Act { type = "buy", city = c.id, item = w }) != null, "not enough gold");
            p.gold = cost; int before = s.units.Count;
            applyAction(s, new Act { type = "buy", city = c.id, item = w });
            Eq((s.units.Count, p.gold, c.queue.Count, c.progress.Get("unit:warrior", 0)), (before + 1, 0.0, 1, 7.0), "a warrior now; the queued one keeps its work");
            c.queue.Add(new QueueItem { kind = "building", id = "granary" }); c.progress["building:granary"] = 20;
            var g = new QueueItem { kind = "building", id = "granary" };
            Eq(buyCost(s, c, g), (itemCost(s, c, g) - 20) * 3, "work done counts toward a building's price");
            p.gold = 10000; applyAction(s, new Act { type = "buy", city = c.id, item = g });
            True(c.buildings.Contains("granary") && !c.queue.Any((q) => q.id == "granary"), "built, and off the queue");
            True(canDo(s, new Act { type = "buy", city = c.id, item = new QueueItem { kind = "quarter", id = "academy", x = 11, y = 10 } }) != null, "quarters are not bought");
            True(canDo(s, new Act { type = "buy", city = c.id, item = new QueueItem { kind = "unit", id = "settler" } }) != null, "nor settlers");
        });
        Test("casters: each school's caster comes with a tier 2 spell of its school, the Archmage with tier 3 of any, not with techs", () =>
        {
            var s = World(); var c = C(s, 0, 10, 10); var p = s.players[0]; p.mana = 500;
            Tech(s, 0, TECH_LIST.Select((t) => t.id).ToArray());
            Eq(itemBlock(s, c, new QueueItem { kind = "unit", id = "mage" }), "Study a tier 2 Flame spell first", "every tech, no spell");
            Eq(itemBlock(s, c, new QueueItem { kind = "unit", id = "cleric" }), "Study a tier 2 Life spell first", "each school's caster its own");
            p.spells.Add(SPELLS.First((d) => d.tier == 2 && d.school == "flame").id);
            Eq(itemBlock(s, c, new QueueItem { kind = "unit", id = "mage" }), null, "a tier 2 spell");
            Eq(itemBlock(s, c, new QueueItem { kind = "unit", id = "archmage" }), "Study a tier 3 spell first", "the Archmage waits");
            p.spells.Add(SPELLS.First((d) => d.tier == 3).id);
            Eq(itemBlock(s, c, new QueueItem { kind = "unit", id = "archmage" }), null, "a tier 3 spell");
        });
        Test("opinion: realms that keep the peace come to trust each other, unless a war between them is remembered", () =>
        {
            var s = Met(); s.wars.Clear(); s.turn = 60;
            Eq(LineOf(opinionLines(s, 0, 1), OPINION_PEACE_LABEL), Math.Min(OPINION_PEACE_CAP, Math.Floor(60 / OPINION_PEACE_TURNS)), "a long peace");
            remember(s, 1, 0, "war", OPINION_WAR);
            Eq(LineOf(opinionLines(s, 0, 1), OPINION_PEACE_LABEL), null, "not while a war is remembered");
        });
    }
}
