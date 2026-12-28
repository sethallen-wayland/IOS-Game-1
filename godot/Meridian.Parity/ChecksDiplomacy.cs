// Rule checks for the sixth phase: reasons for war, alliances, emergencies, and city-states' own bonuses.
using Meridian.Core;
using static Meridian.Core.Engine;

public static partial class Checks
{
    static void Diplomacy()
    {
        Test("casus belli: a war without cause costs regard with everyone who knows you, and weariness; a wrong remembered is cause", () =>
        {
            var s = Met();
            applyAction(s, new Act { type = "declareWar", player = 1 });
            True(s.memories.Any((m) => m.holder == 2 && m.of == 0 && m.kind == "surprise"), "a third realm remembers the surprise");
            Eq(s.players[0].weariness, WEARY_SURPRISE, "weariness at once");
            True(Logs(s, 0, "without cause").Count == 1, "told");
            var t = Met();
            remember(t, 0, 1, "blight", OPINION_BLIGHT);
            Eq(casusBelli(t, 0, 1), "they blighted your land", "the cause");
            applyAction(t, new Act { type = "declareWar", player = 1 });
            True(!t.memories.Any((m) => m.kind == "surprise") && t.players[0].weariness == 0, "no surprise with cause");
        });
        Test("alliances: need a pact and +50 regard; grow over 30 turns; research allies share boosts; war ends them", () =>
        {
            var s = Met(); s.players[1].ai = true;
            Eq(canDo(s, new Act { type = "ally", player = 1, job = "research" }), "An alliance needs a pact first", "a pact first");
            signPact(s, 0, 1);
            True(canDo(s, new Act { type = "ally", player = 1, job = "research" })!.Contains($"+{ALLIANCE_AT}"), "and regard");
            remember(s, 1, 0, "settled", 60);
            applyAction(s, new Act { type = "ally", player = 1, job = "research" });
            var x = allianceOf(s, 0, 1)!;
            Eq((x.kind, allianceLevel(s, x)), ("research", 1), "made, at level 1");
            var cap = s.cities.First((c) => c.owner == 0); cap.capital = true;
            True(cityYields(s, cap).lines["lore"].Any((l) => l.label == "Research alliance" && l.n == 2), "+2 lore at level 1");
            s.turn += 2 * ALLIANCE_STEP; Eq(allianceLevel(s, x), 3, "level 3 after 30 turns");
            Tech(s, 1, "masonry"); boostRound(s, 0);
            True(!boosted(s, 0, "masonry"), "techs come with the Circles now: what the ally knows is not boosted");
            True(pactUntil(s, 0, 1) > s.turn + 1000, "the pact holds while allied");
            applyAction(s, new Act { type = "declareWar", player = 1 });
            True(allianceOf(s, 0, 1) == null && s.memories.Any((m) => m.holder == 1 && m.kind == "broke"), "war ends it, and breaks the pact");
        });
        Test("alliances: soldiers of a military ally beside a defender support it", () =>
        {
            var s = Met(); s.wars.Add(new War { a = 0, b = 2, since = 1 });
            s.alliances.Add(new Alliance { a = 0, b = 1, kind = "military", since = s.turn });
            var d = U(s, 0, "warrior", 10, 10); U(s, 1, "warrior", 11, 10); var e = U(s, 2, "warrior", 9, 10);
            Eq(LineOf(previewAttack(s, e, d).defLines.Select((l) => new Line(l.Item1, l.Item2)).ToList(), "Allied support"), ALLY_SUPPORT, "+3");
            s.wars.Add(new War { a = 1, b = 2, since = 1 });
            Eq(LineOf(previewAttack(s, d, e).attLines.Select((l) => new Line(l.Item1, l.Item2)).ToList(), "Military alliance"), 1.0, "+1 a level against a common enemy");
        });
        Test("emergencies: taking a capital calls one; joiners fight at +3 and share Fame if the taker loses a city", () =>
        {
            var s = Met(); s.wars.Add(new War { a = 1, b = 2, since = 1 });
            var cap = s.cities.First((c) => c.owner == 2); cap.capital = true;
            var u = U(s, 1, "warrior", cap.x - 1, cap.y);
            captureCity(s, cap, u);
            Eq(s.emergencies.Count, 1, "called");
            Eq(casusBelli(s, 0, 1), "an emergency has been called on them", "cause for anyone");
            applyAction(s, new Act { type = "declareWar", player = 1 });
            True(!s.memories.Any((m) => m.kind == "surprise"), "joining is no surprise");
            var mine = U(s, 0, "warrior", 15, 15); var theirs = U(s, 1, "warrior", 16, 15);
            True(previewAttack(s, mine, theirs).attLines.Any((l) => l.Item1 == "Coalition" && l.Item2 == EMERGENCY_STRENGTH), "+3 for the coalition");
            var taken = s.cities.First((c) => c.owner == 1 && c != cap); taken.owner = 0;
            double before = s.players[0].bonusFame;
            s.turn = s.emergencies[0].until + 1; emergencyRound(s);
            Eq(s.players[0].bonusFame - before, EMERGENCY_FAME, "Fame for the joiner");
        });
        Test("city-states: each has a bonus of its own for its ally, kept by a version 15 save", () =>
        {
            var s = createGame(new GameConfig { seed = 9, size = "small", players = new List<PlayerConfig> { new() { race = "humans", ai = true }, new() { race = "elves", ai = true } } });
            var states = cityStates(s);
            True(states.Count > 0 && states.All((c) => STATE_BONUSES.ContainsKey(c.state!.bonus)), "every city-state has one");
            var hb = states[0]; hb.state!.bonus = "harbourmasters"; hb.state.influence[0] = 80; settleAlly(hb);
            Tech(s, 0, "trade");
            Eq(routeCapacity(s, 0), 2, "Harbourmasters: +1 route");
            s.version = 15; foreach (var c in states) c.state!.bonus = "";
            True(migrate(s) && states.All((c) => c.state!.bonus != ""), "given on load");
        });
    }
}
