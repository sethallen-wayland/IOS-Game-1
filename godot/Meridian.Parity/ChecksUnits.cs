// Rule checks for the fifth phase: promotion trees, and corps and armies.
using Meridian.Core;
using static Meridian.Core.Engine;

public static partial class Checks
{
    static void Units()
    {
        Test("promotions: seven a class, as a tree of two, then two after each, then a capstone", () =>
        {
            foreach (var (cls, set) in PROMOS)
            {
                Eq(set.Count, 7, $"{cls} has seven");
                Eq(set.Count((p) => p.tier == 1), 2, $"{cls}: two at level 1");
                foreach (var one in set.Where((p) => p.tier == 1)) Eq(set.Count((p) => p.tier == 2 && p.after == one.id), 2, $"{cls}: two after {one.id}");
                Eq(set.Count((p) => p.tier == 3), 1, $"{cls}: one capstone");
            }
            var s = World(); var w = U(s, 0, "warrior", 10, 10);
            w.xp = 15; Eq(string.Join(",", promoChoices(s, w).Select((p) => p.id)), "shieldwall,battlecry", "level 1");
            w.promos.Add("battlecry"); w.xp = 45;
            Eq(string.Join(",", promoChoices(s, w).Select((p) => p.id)), "stormer,cleave", "level 2 follows Battle cry");
            w.promos.Add("cleave"); w.xp = 90;
            Eq(string.Join(",", promoChoices(s, w).Select((p) => p.id)), "juggernaut", "level 3, the capstone");
        });
        Test("promotions: the capstones' own rules: hit and run, breacher, phalanx", () =>
        {
            var s = World(); Tech(s, 0, "riding");
            var h = U(s, 0, "horseman", 10, 10); var e = U(s, 1, "warrior", 11, 10); e.hp = 100;
            h.promos.AddRange(new[] { "charge", "rout", "hitandrun" });
            double before = h.moves;
            applyAction(s, new Act { type = "attack", unit = h.id, target = e.id });
            True(h.moves > 0, "a hit-and-run rider can move on");
            var c = C(s, 1, 20, 10); c.walls = 100;
            var cat = U(s, 0, "catapult", 18, 10);
            double plain = previewCityAttack(s, cat, c).toWalls;
            cat.promos.AddRange(new[] { "grapeshot", "shatter", "breacher" });
            True(previewCityAttack(s, cat, c).toWalls >= Math.Min(100, plain * 2 - 1), "a breacher takes twice the walls");
            var sp = U(s, 1, "spearman", 10, 16); U(s, 1, "warrior", 11, 16); var a = U(s, 0, "warrior", 9, 16);
            double sup = previewAttack(s, a, sp).defLines.First((l) => l.Item1 == "Support").Item2;
            sp.promos.AddRange(new[] { "holdfast", "brace", "phalanx" });
            Eq(previewAttack(s, a, sp).defLines.First((l) => l.Item1 == "Support").Item2, sup * 2, "a phalanx doubles its support");
        });
        Test("corps: two of a type beside each other join as a corps (Drill), three as an army (Tactics)", () =>
        {
            var s = World(); var a = U(s, 0, "warrior", 10, 10); var b = U(s, 0, "warrior", 11, 10); var c = U(s, 0, "warrior", 10, 11);
            Eq(canDo(s, new Act { type = "merge", unit = a.id, target = b.id }), "Corps need Drill", "closed");
            Tech(s, 0, "drill");
            double up = upkeep(s, 0).gold;
            a.hp = 60; applyAction(s, new Act { type = "merge", unit = a.id, target = b.id });
            Eq((b.corps, b.hp, s.units.Contains(a)), (1, 80.0, false), "a corps, their health shared");
            Eq(upkeep(s, 0).gold, up, "upkeep for both");
            var e = U(s, 1, "warrior", 12, 10);
            True(previewAttack(s, b, e).attLines.Any((l) => l.Item1 == "Corps" && l.Item2 == CORPS_STRENGTH), "+8 as a corps");
            Eq(canDo(s, new Act { type = "merge", unit = c.id, target = b.id }), "Armies need Tactics", "an army needs Tactics");
            Tech(s, 0, "tactics"); applyAction(s, new Act { type = "merge", unit = c.id, target = b.id });
            True(previewAttack(s, b, e).attLines.Any((l) => l.Item1 == "Army" && l.Item2 == ARMY_STRENGTH), "+14 as an army");
            var d = U(s, 0, "warrior", 9, 10);
            Eq(canDo(s, new Act { type = "merge", unit = d.id, target = b.id }), "Already an army", "no more");
            var arch = U(s, 0, "archer", 9, 11);
            Eq(canDo(s, new Act { type = "merge", unit = arch.id, target = d.id }), "Only units of one type can join", "one type");
        });
    }
}
