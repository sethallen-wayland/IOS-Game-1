// Rule checks for the seventh phase: momentum, and golden and lean ages.
using Meridian.Core;
using static Meridian.Core.Engine;

public static partial class Checks
{
    static void Ages()
    {
        Test("ages: milestones gather momentum, half again in a lean age", () =>
        {
            var s = World(); var p = s.players[0];
            C(s, 0, 10, 10);
            Eq(p.momentum, MOMENTUM_CITY, "a city founded");
            p.era = "lean"; C(s, 0, 20, 10);
            Eq(p.momentum, MOMENTUM_CITY + MOMENTUM_CITY * LEAN_MOMENTUM, "half again in a lean age");
        });
        Test("ages: momentum decides the next age; golden raises loyalty and contentment and takes a dedication; lean lowers loyalty", () =>
        {
            var s = World(); var a = C(s, 0, 10, 10); var b = C(s, 1, 20, 10);
            s.players[0].momentum = goldenAt(1); s.players[1].momentum = 0;
            eraRound(s, 1);
            Eq((s.players[0].era, s.players[1].era, s.players[0].momentum), ("golden", "lean", 0.0), "golden and lean, momentum spent");
            True(loyaltyLines(s, a).lines.Any((l) => l.label == "Golden age" && l.n == GOLDEN_LOYALTY), "golden loyalty");
            True(loyaltyLines(s, b).lines.Any((l) => l.label == "Lean age" && l.n == -LEAN_LOYALTY), "lean loyalty");
            True(contentment(s, 0)[a.id].lines.Any((l) => l.label == "Golden age"), "golden contentment");
            s.current = 1; Eq(canDo(s, new Act { type = "dedicate", job = "inquiry" }), "Only in a golden age", "no dedication in a lean age");
            s.current = 0;
            applyAction(s, new Act { type = "dedicate", job = "glory" });
            Eq(canDo(s, new Act { type = "dedicate", job = "inquiry" }), "This age is dedicated already", "one a golden age");
            var w = U(s, 0, "warrior", 12, 12); var e = U(s, 1, "warrior", 13, 12);
            True(previewAttack(s, w, e).attLines.Any((l) => l.Item1 == "Glory" && l.Item2 == DEDICATE_GLORY), "Glory");
            True(cityYields(s, a).percentLines.Any((l) => l.label == "Golden age" && l.n == GOLDEN_YIELD), "golden: more of every yield");
            True(!cityYields(s, b).percentLines.Any((l) => l.label == "Golden age"), "not in a lean age");
        });
        Test("ages: a golden age straight after another needs more momentum", () =>
        {
            var s = World(); C(s, 0, 10, 10); C(s, 1, 20, 10);
            Eq(goldenNeed(s, 0, 1), goldenAt(1), "first golden age: the plain threshold");
            s.players[0].era = "golden"; s.players[1].era = "normal";
            True(goldenNeed(s, 0, 1) > goldenAt(1), "golden again: more");
            s.players[0].momentum = goldenAt(1); s.players[1].momentum = goldenAt(1);
            eraRound(s, 1);
            Eq((s.players[0].era, s.players[1].era), ("normal", "golden"), "the plain threshold is not enough twice running");
            s.players[1].momentum = goldenNeed(s, 1, 2);
            eraRound(s, 2);
            Eq(s.players[1].era, "golden", "enough for a second golden age in a row");
        });
        Test("ages: a version 16 save begins in a normal age", () =>
        {
            var s = World(); s.version = 16; s.players[0].era = null!;
            True(migrate(s) && s.players[0].era == "normal", "normal");
        });
    }
}
