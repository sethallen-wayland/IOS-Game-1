// Rule checks for move orders that last more than one turn (goto, Unit.dest): routes over several turns, stopping when the way is
// shut or an enemy comes beside, other orders clearing it, the ocean refused to land units, saves, and a deterministic route.
using Meridian.Core;
using static Meridian.Core.Engine;

public static partial class Checks
{
    static Act Goto(Unit u, int x, int y) => new Act { type = "goto", unit = u.id, x = x, y = y, on = true };
    static void SeeAll(State s) { foreach (var p in s.players) for (int i = 0; i < p.explored.Count; i++) p.explored[i] = 1; }
    /// Ends player 0's turn and player 1's, back to player 0.
    static void Round(State s)
    {
        // each realm keeps a city out of the way, so that no one is out of the match
        for (int pid = 0; pid < 2; pid++)
            if (!s.cities.Any((c) => c.owner == pid)) { int x = 27, y = pid == 0 ? 21 : 2; T(s, x, y).terrain = "grassland"; C(s, pid, x, y); }
        applyAction(s, new Act { type = "endTurn" }); applyAction(s, new Act { type = "endTurn" });
    }
    /// What the screen does for a unit under way at the start of its owner's turn: stop with the reason, or go on (and say why if
    /// it ended short). Returns the reason it stopped, or null.
    static string? GoOn(State s, Unit u)
    {
        if (u.dest == null) return null;
        int to = u.dest.Value;
        var why = gotoHalt(s, u, to);
        if (why != null) { applyAction(s, new Act { type = "goto", unit = u.id, on = false }); return why; }
        applyAction(s, Goto(u, to % s.w, to / s.w));
        if (s.units.Contains(u) && u.dest == null && idx(s, u.x, u.y) != to) return gotoHalt(s, u, to);
        return null;
    }

    static void Gotos()
    {
        Test("goto: a route over several turns is followed each turn until the unit arrives", () =>
        {
            var s = World(null, 30, 24, true); SeeAll(s);
            var w = U(s, 0, "warrior", 2, 5);
            var plan = routeTo(s, w, 12, 5);
            Eq(plan.why, (string?)null, "a route");
            Eq(plan.tiles.Count, 11, "the tiles, ends included"); Eq(plan.turns, 4, "turns before it arrives (2 moves a turn)");
            True(!reachable(s, w).ContainsKey(I(s, 12, 5)), "not reachable this turn");
            applyAction(s, Goto(w, 12, 5));
            Eq((w.x, w.y, w.dest), (4, 5, (int?)I(s, 12, 5)), "two tiles on, still under way");
            int rounds = 0;
            while (w.dest != null && rounds < 10) { Round(s); Eq(GoOn(s, w), (string?)null, "no stop"); rounds++; }
            Eq((w.x, w.y), (12, 5), "arrived"); Eq(w.dest, (int?)null, "the order is done"); Eq(rounds, 4, "turns it took after the first");
        });
        Test("goto: through rough ground the route counts the cost, and a unit with no moves left waits for the next turn", () =>
        {
            var s = World(null, 30, 24, true); SeeAll(s);
            for (int x = 5; x <= 8; x++) T(s, x, 5).feature = "forest";
            var w = U(s, 0, "warrior", 4, 5); w.moves = 0;
            var plan = routeTo(s, w, 9, 5);
            Eq(plan.why, (string?)null, "a route");
            True(plan.stops.Contains(0), "it waits where it stands first");
            applyAction(s, Goto(w, 9, 5));
            Eq((w.x, w.y), (4, 5), "nothing moved yet");
            int rounds = 0; while (w.dest != null && rounds < 10) { Round(s); GoOn(s, w); rounds++; }
            Eq((w.x, w.y), (9, 5), "arrived"); Eq(rounds, plan.turns, "as many turns as were foretold");
        });
        Test("goto: the order stops, with the reason, when the way is shut and there is no other", () =>
        {
            var s = World(null, 30, 24, true); SeeAll(s);
            foreach (var tl in s.tiles) tl.terrain = "mountain";
            for (int x = 0; x <= 20; x++) T(s, x, 5).terrain = "grassland";
            var w = U(s, 0, "warrior", 1, 5);
            applyAction(s, Goto(w, 15, 5));
            Eq((w.x, w.y), (3, 5), "under way");
            U(s, 1, "warrior", 10, 5); // a realm at peace, standing in the only way
            Round(s);
            Eq(GoOn(s, w), ROUTE_NONE, "the reason");
            Eq(w.dest, (int?)null, "no order left"); Eq((w.x, w.y), (3, 5), "it did not move");
            Refused(s, Goto(w, 15, 5), ROUTE_NONE);
        });
        Test("goto: the order stops when an enemy soldier stands beside the unit, which never attacks by itself", () =>
        {
            var s = World(null, 30, 24); SeeAll(s);
            var w = U(s, 0, "warrior", 2, 5);
            applyAction(s, Goto(w, 14, 5));
            var foe = U(s, 1, "warrior", 5, 5);
            Round(s);
            foe.x = 5; foe.y = 5; // (it stays put)
            Eq(GoOn(s, w), ROUTE_ENEMY, "stopped for the enemy");
            Eq(w.dest, (int?)null, "no order left"); True(s.units.Contains(foe) && foe.hp == 100, "the enemy was not attacked");
            // an enemy that comes beside the unit partway through its moves stops it there
            // (in a one-tile pass between mountains, so the way cannot swing wide of the enemy)
            var s2 = World(null, 30, 24); SeeAll(s2);
            for (int x = 3; x <= 9; x++) { T(s2, x, 4).terrain = "mountain"; T(s2, x, 6).terrain = "mountain"; }
            T(s2, 5, 4).terrain = "grassland";
            var h = U(s2, 0, "horseman", 2, 5); Tech(s2, 0, "riding");
            U(s2, 1, "warrior", 5, 4);
            applyAction(s2, Goto(h, 14, 5));
            True(h.dest == null && distI(s2, I(s2, h.x, h.y), I(s2, 5, 4)) == 1, $"stopped beside the enemy at {h.x},{h.y}");
            Eq(gotoHalt(s2, h, I(s2, 14, 5)), ROUTE_ENEMY, "and the screen can say why");
        });
        Test("goto: any other order clears it (move, fortify, sleep, explore, stop), and a unit under way does not take orders aboard", () =>
        {
            foreach (var other in new[] { "move", "fortify", "sleep", "explore", "stop", "rest" })
            {
                var s = World(null, 30, 24, true); SeeAll(s);
                var w = U(s, 0, "warrior", 2, 5); w.hp = 60;
                applyAction(s, Goto(w, 14, 5)); Round(s);
                True(w.dest != null, "under way");
                Act a = other switch
                {
                    "move" => Move(w, w.x + 1, w.y),
                    "fortify" => new Act { type = "sleep", unit = w.id, guard = true },
                    "sleep" => new Act { type = "sleep", unit = w.id },
                    "explore" => new Act { type = "explore", unit = w.id, on = true },
                    "rest" => new Act { type = "rest", unit = w.id },
                    _ => new Act { type = "goto", unit = w.id, on = false },
                };
                applyAction(s, a);
                Eq(w.dest, (int?)null, $"cleared by {other}");
            }
            var s3 = Sea((0, 0, 9, 23)); SeeAll(s3);
            var g = U(s3, 0, "galley", 10, 5); var c = U(s3, 0, "warrior", 9, 5);
            applyAction(s3, Move(c, 10, 5));
            Refused(s3, Goto(c, 2, 2), ROUTE_ABOARD);
            Refused(s3, new Act { type = "goto", unit = c.id, on = false }, "No move order to stop");
        });
        Test("goto: a place reached only across the ocean is refused with the reason; coastal water is crossed by embarking; ships sail there", () =>
        {
            var s = Sea((0, 0, 6, 23), (14, 0, 20, 23)); SeeAll(s);
            Tech(s, 0, "sailing", "cartography");
            var w = U(s, 0, "warrior", 5, 5);
            Refused(s, Goto(w, 16, 5), ROUTE_OCEAN);
            // coast between: embarking crosses it
            for (int x = 7; x <= 13; x++) T(s, x, 5).terrain = "coast";
            var plan = routeTo(s, w, 16, 5);
            Eq(plan.why, (string?)null, "across the coast");
            True(plan.tiles.Any((i) => s.tiles[i].terrain == "coast"), "over the water");
            int rounds = 0; applyAction(s, Goto(w, 16, 5)); while (w.dest != null && rounds < 12) { Round(s); GoOn(s, w); rounds++; }
            Eq((w.x, w.y, w.embarked), (16, 5, false), "landed on the far shore");
            // a ship over the ocean
            var s2 = Sea((0, 0, 3, 23)); SeeAll(s2);
            var g = U(s2, 0, "galley", 4, 5);
            Refused(s2, Goto(g, 20, 5), "Needs Cartography to sail the ocean");
            Tech(s2, 0, "cartography");
            var gp = routeTo(s2, g, 20, 5); Eq(gp.why, (string?)null, "the ship's route");
            True(gp.tiles.All((i) => isWater(s2.tiles[i])), "all on the water");
            Refused(s2, Goto(g, 1, 5), ROUTE_NONE);
            Refused(s2, Goto(g, 4, 5), "Already there");
            s2.players[0].explored[I(s2, 25, 5)] = 0;
            Refused(s2, Goto(g, 25, 5), "That land is unexplored");
        });
        Test("goto: across coastal water without Sailing, the reason is Sailing", () =>
        {
            var s = Sea((0, 0, 6, 23), (14, 0, 20, 23)); SeeAll(s);
            for (int x = 7; x <= 13; x++) T(s, x, 5).terrain = "coast";
            var w = U(s, 0, "warrior", 5, 5);
            Refused(s, Goto(w, 16, 5), ROUTE_SAILING);
        });
        Test("goto: the order is kept in a save, version 9 saves without it load, and a version 8 save has none", () =>
        {
            var s = World(null, 30, 24, true); SeeAll(s);
            var w = U(s, 0, "warrior", 2, 5);
            applyAction(s, Goto(w, 14, 5));
            string text = Json.Text(s);
            var back = Json.Parse<State>(text);
            True(migrate(back), "loads");
            Eq(unitById(back, w.id)!.dest, (int?)I(s, 14, 5), "the destination");
            Eq(Hash(back), Hash(s), "the same world");
            Round(back); Eq(GoOn(back, unitById(back, w.id)!), (string?)null, "goes on after loading");
            Eq(unitById(back, w.id)!.x, 6, "two more tiles");
            var plain = Json.Parse<State>(text.Replace($"\"dest\":{I(s, 14, 5)},", ""));
            True(!text.Replace($"\"dest\":{I(s, 14, 5)},", "").Contains("\"dest\""), "a save from before the order");
            True(migrate(plain), "loads"); Eq(unitById(plain, w.id)!.dest, (int?)null, "no order");
            var old = Json.Parse<State>(text); old.version = 8;
            True(migrate(old), "a version 8 save loads"); Eq(unitById(old, w.id)!.dest, (int?)null, "with no order");
        });
        Test("goto: the route is deterministic, and finding it changes nothing", () =>
        {
            var s = createGame(new GameConfig { seed = 77, size = "small", players = new() { new() { race = "humans" }, new() { race = "orcs", ai = true } } });
            SeeAll(s);
            var u = s.units.First((x) => x.owner == 0 && !isCivilian(x));
            string before = Hash(s);
            var land = Enumerable.Range(0, s.tiles.Count).Where((i) => isLand(s.tiles[i]) && distI(s, i, I(s, u.x, u.y)) >= 6).ToList();
            int found = 0;
            foreach (int i in land.Take(40))
            {
                var a = routeTo(s, u, i % s.w, i / s.w);
                var b = routeTo(Json.Parse<State>(Json.Text(s)), u, i % s.w, i / s.w);
                var c = routeTo(s, u, i % s.w, i / s.w);
                Eq(string.Join(",", a.tiles) + "|" + string.Join(",", a.stops) + "|" + a.turns + "|" + a.why, string.Join(",", c.tiles) + "|" + string.Join(",", c.stops) + "|" + c.turns + "|" + c.why, "the same twice");
                Eq(string.Join(",", a.tiles) + "|" + a.turns + "|" + a.why, string.Join(",", b.tiles) + "|" + b.turns + "|" + b.why, "the same on a copy");
                if (a.why == null) { found++; for (int k = 1; k < a.tiles.Count; k++) Eq(distI(s, a.tiles[k - 1], a.tiles[k]), 1, "each step to a neighbour"); }
            }
            True(found > 0, "some routes found");
            Eq(Hash(s), before, "the state unchanged");
            Console.WriteLine($"       ({found} of {Math.Min(40, land.Count)} far tiles routed)");
        });
    }
}
