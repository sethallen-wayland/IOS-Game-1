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
            True(previewAttack(s, w, e).attLines.Any((l) => l.Item1 == "Glory" && l.Item2 == 3), "Glory: +3");
        });
        Test("ages: a version 16 save begins in a normal age", () =>
        {
            var s = World(); s.version = 16; s.players[0].era = null!;
            True(migrate(s) && s.players[0].era == "normal", "normal");
        });
    }
}
