// Rule checks for ships that carry units (state version 9): boarding, capacity, landing, cargo moving and sinking with its
// ship, the ocean closed to land units on their own, coastal embarking, saves, older saves, and computer players ferrying.
using Meridian.Core;
using static Meridian.Core.Engine;

public static partial class Checks
{
    /// Everything ocean, with the land given as rectangles (x0, y0, x1, y1), inclusive.
    static State Sea(params (int x0, int y0, int x1, int y1)[] land)
    {
        var s = World(null, 30, 24, true);
        foreach (var t in s.tiles) t.terrain = "ocean";
        foreach (var (x0, y0, x1, y1) in land) for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) T(s, x, y).terrain = "grassland";
        return s;
    }
    static int I(State s, int x, int y) => idx(s, x, y);
    static Act Move(Unit u, int x, int y) => new Act { type = "move", unit = u.id, x = x, y = y };

    static void Ships()
    {
        Test("ships: a ship told to explore sails off into unknown water, and keeps going turn after turn", () =>
        {
            var s = Sea((0, 0, 9, 23));
            C(s, 0, 4, 10); C(s, 1, 4, 3);
            Tech(s, 0, "sailing", "shipbuilding", "cartography");
            var p = s.players[0];
            for (int i = 0; i < p.explored.Count; i++) p.explored[i] = 0;
            var g = U(s, 0, "galley", 10, 10);
            int Known() => p.explored.Count((v) => v != 0);
            int before = Known();
            for (int turn = 0; turn < 6; turn++)
            {
                for (int step = 0; step < 8; step++)
                {
                    var a = Ai.exploreStep(s, g);
                    if (a == null) break;
                    Eq(canDo(s, a), null, $"turn {turn}: the explore step is a legal move");
                    True(isWater(s.tiles[idx(s, a.x, a.y)]), "a ship keeps to the water");
                    applyAction(s, a);
                }
                g.moves = unitDef(s, g).move;
            }
            True(Known() > before + 30, $"it has charted new water (known tiles {before} -> {Known()})");
        });
        Test("ships: without Cartography an exploring ship keeps to the coast", () =>
        {
            var s = Sea((0, 0, 9, 23));
            for (int y = 0; y < 24; y++) T(s, 10, y).terrain = "coast";
            C(s, 0, 4, 10); C(s, 1, 4, 3);
            Tech(s, 0, "sailing", "shipbuilding");
            var p = s.players[0];
            for (int i = 0; i < p.explored.Count; i++) p.explored[i] = 0;
            var g = U(s, 0, "galley", 10, 10);
            int moved = 0;
            for (int turn = 0; turn < 4; turn++)
            {
                for (int step = 0; step < 8; step++)
                {
                    var a = Ai.exploreStep(s, g);
                    if (a == null) break;
                    Eq(s.tiles[idx(s, a.x, a.y)].terrain, "coast", "only coast");
                    applyAction(s, a); moved++;
                }
                g.moves = unitDef(s, g).move;
            }
            True(moved > 0, "it moves along the coast");
        });
        Test("ships: a land unit boards its ship by moving onto it, for one move, and takes no room there", () =>
        {
            var s = Sea((0, 0, 9, 23));
            var g = U(s, 0, "galley", 10, 5); var w = U(s, 0, "warrior", 9, 5);
            Eq(capacityOf(s, g), 2, "a galley's room");
            Eq(UNITS["warship"].capacity, 3, "a warship's room"); Eq(UNITS["manofwar"].capacity, 4, "a man-of-war's room");
            True(reachable(s, w).ContainsKey(I(s, 10, 5)), "the ship's tile is open to the warrior, with no Sailing or Cartography");
            applyAction(s, Move(w, 10, 5));
            Eq(w.carrier, (int?)g.id, "aboard the galley"); Eq((w.x, w.y), (10, 5), "on the ship's tile"); Eq(w.moves, 1.0, "one move spent");
            Eq(w.embarked, false, "not embarked on its own");
            var occ = occupancy(s);
            True(occ.mil.TryGetValue(I(s, 10, 5), out var m) && m == g, "the ship alone holds the tile");
            Eq(cargoOf(s, g).Count, 1, "cargo");
            Refused(s, new Act { type = "disband", unit = g.id }, "Land what it carries first");
            Refused(s, new Act { type = "sleep", unit = w.id, guard = true }, "Units aboard a ship cannot fortify");
        });
        Test("ships: no more aboard than the ship has room for", () =>
        {
            var s = Sea((0, 0, 9, 23));
            var g = U(s, 0, "galley", 10, 5);
            var a = U(s, 0, "warrior", 9, 5); var b = U(s, 0, "archer", 9, 4); var c = U(s, 0, "spearman", 9, 6);
            Tech(s, 0, "archery", "bronze");
            applyAction(s, Move(a, 10, 5)); applyAction(s, Move(b, 10, 5));
            Eq(cargoCount(s, g), 2, "two aboard");
            True(!reachable(s, c).ContainsKey(I(s, 10, 5)), "a third cannot reach the full ship");
            Refused(s, Move(c, 10, 5), "That ship is full");
        });
        Test("ships: landing on a tile beside the ship ends the unit's move", () =>
        {
            var s = Sea((0, 0, 9, 23), (11, 0, 14, 23));
            var g = U(s, 0, "galley", 10, 5); var w = U(s, 0, "warrior", 9, 5);
            applyAction(s, Move(w, 10, 5));
            var r = reachable(s, w);
            True(r.Keys.All((i) => distI(s, i, I(s, 10, 5)) == 1), "only tiles beside the ship");
            True(r.ContainsKey(I(s, 11, 5)) && r.Values.All((v) => v == 0), "the far shore, ending the move");
            Refused(s, Move(w, 12, 5), "Land on a tile beside the ship");
            applyAction(s, Move(w, 11, 5));
            Eq(w.carrier, (int?)null, "ashore"); Eq(w.moves, 0.0, "no moves left"); Eq((w.x, w.y), (11, 5), "on the shore");
            Eq(cargoCount(s, g), 0, "the ship is empty");
        });
        Test("ships: what a ship carries moves with it, and sees from it", () =>
        {
            var s = Sea((0, 0, 3, 23));
            Tech(s, 0, "cartography");
            var g = U(s, 0, "galley", 4, 5); var w = U(s, 0, "warrior", 3, 5); var st = U(s, 0, "settler", 3, 6);
            applyAction(s, Move(w, 4, 5)); applyAction(s, Move(st, 4, 5));
            applyAction(s, Move(g, 8, 5));
            Eq((w.x, w.y, st.x, st.y), (8, 5, 8, 5), "both at the ship's new tile");
            True(s.players[0].explored[I(s, 10, 5)] == 1, "seen from the new tile");
            True(!reachable(s, w).ContainsKey(I(s, 9, 5)), "no stepping off onto the ocean");
            True(reachable(s, w).Count == 0, "nowhere to land in open sea");
        });
        Test("ships: units aboard go down with a sunk ship, and cannot fight or be fought", () =>
        {
            var s = Sea((0, 0, 9, 23));
            Tech(s, 1, "cartography"); s.wars.Add(new War { a = 0, b = 1, since = -99 });
            var g = U(s, 0, "galley", 10, 5); var w = U(s, 0, "warrior", 9, 5); var st = U(s, 0, "settler", 9, 6);
            C(s, 0, 2, 2);
            applyAction(s, Move(w, 10, 5)); applyAction(s, Move(st, 10, 5));
            s.current = 1;
            var foe = U(s, 1, "galley", 11, 5); var foeArcher = U(s, 1, "archer", 8, 3);
            Eq(attackBlock(s, foeArcher, w), "That unit is aboard a ship: attack the ship", "the cargo cannot be targeted");
            g.hp = 1;
            applyAction(s, new Act { type = "attack", unit = foe.id, target = g.id });
            True(unitById(s, g.id) == null, "the galley sank");
            True(unitById(s, w.id) == null && unitById(s, st.id) == null, "its cargo went down with it");
            True(Logs(s, 0, "went down with the Galley").Count == 1, "and the owner was told");
            s.current = 0;
            var g2 = U(s, 0, "galley", 10, 7); var a = U(s, 0, "warrior", 9, 7);
            applyAction(s, Move(a, 10, 7));
            var e = U(s, 1, "warrior", 9, 8);
            Eq(attackBlock(s, a, e), "Units aboard a ship cannot attack", "cargo does not attack");
        });
        Test("ships: a land unit never enters the ocean by itself, whatever it knows; coastal embarking still works", () =>
        {
            var s = Sea((0, 0, 9, 23));
            for (int y = 0; y < 24; y++) T(s, 10, y).terrain = "coast";
            Tech(s, 0, "sailing", "shipbuilding", "cartography", "navigation");
            var w = U(s, 0, "warrior", 9, 5);
            var r = reachable(s, w);
            True(r.ContainsKey(I(s, 10, 5)), "coast is open with Sailing");
            applyAction(s, Move(w, 10, 5));
            True(w.embarked, "embarked on the coast"); Eq(w.moves, 0.0, "embarking ends the move");
            w.moves = EMBARKED_MOVE;
            r = reachable(s, w);
            True(!r.Keys.Any((i) => s.tiles[i].terrain == "ocean"), "no ocean tile is reachable alone");
            Refused(s, Move(w, 11, 5), "Only a ship can carry a unit across the ocean");
            True(r.ContainsKey(I(s, 10, 6)), "along the coast is fine");
            // a lizardfolk unit walks the coast as ground but still needs a ship for the ocean
            var z = World(new[] { "lizardfolk", "elves" }, 30, 24, true);
            foreach (var t in z.tiles) t.terrain = "ocean";
            for (int x = 0; x <= 9; x++) for (int y = 0; y < 24; y++) T(z, x, y).terrain = "grassland";
            for (int y = 0; y < 24; y++) T(z, 10, y).terrain = "coast";
            Tech(z, 0, "sailing", "cartography");
            var l = U(z, 0, "warrior", 10, 5); l.moves = 2;
            True(!reachable(z, l).Keys.Any((i) => z.tiles[i].terrain == "ocean"), "lizardfolk: no ocean alone either");
            // without Sailing, the coast is closed too
            var n = Sea((0, 0, 9, 23)); for (int y = 0; y < 24; y++) T(n, 10, y).terrain = "coast";
            var nw = U(n, 0, "warrior", 9, 5);
            Refused(n, Move(nw, 10, 5), "Needs Sailing to embark");
            // a unit embarked on the coast boards a ship beside it, with no Cartography needed
            var g = U(s, 0, "galley", 11, 6); w.moves = EMBARKED_MOVE;
            True(reachable(s, w).ContainsKey(I(s, 11, 6)), "from the coast onto a ship at sea");
            applyAction(s, Move(w, 11, 6));
            Eq(w.carrier, (int?)g.id, "aboard"); Eq(w.embarked, false, "no longer embarked on its own");
            // and it may step off onto the coast again, embarking there
            w.moves = 2;
            applyAction(s, Move(w, 10, 6));
            True(w.carrier == null && w.embarked && w.moves == 0, "back on the coast, embarked, its move over");
        });
        Test("ships: a ship with cargo is saved and loaded whole", () =>
        {
            var s = Sea((0, 0, 9, 23));
            Tech(s, 0, "cartography");
            var g = U(s, 0, "warship", 10, 5); var w = U(s, 0, "warrior", 9, 5); var b = U(s, 0, "builder", 9, 6);
            applyAction(s, Move(w, 10, 5)); applyAction(s, Move(b, 10, 5));
            string text = Json.Text(s);
            True(text.Contains($"\"carrier\":{g.id}"), "the carrier is written");
            var back = Json.Parse<State>(text);
            Eq(Json.Text(back), text, "read back and written again, the same text");
            Eq(cargoOf(back, unitById(back, g.id)!).Select((u) => u.id).ToList().Count, 2, "two aboard after loading");
            applyAction(back, Move(unitById(back, g.id)!, 13, 5));
            True(unitById(back, w.id)!.x == 13 && unitById(back, b.id)!.x == 13, "and they sail with it");
        });
        Test("ships: a version 8 save loads, and a unit it left alone on the ocean may move off it but not further on", () =>
        {
            var s = Sea((0, 0, 9, 23));
            for (int y = 0; y < 24; y++) T(s, 10, y).terrain = "coast";
            Tech(s, 0, "sailing", "cartography");
            C(s, 0, 3, 3); C(s, 1, 6, 18);
            var w = U(s, 0, "warrior", 11, 5); w.embarked = true; w.moves = EMBARKED_MOVE;
            s.version = 8;
            string old = Json.Text(s);
            True(!old.Contains("carrier"), "a version 8 save has no carriers");
            var back = Json.Parse<State>(old);
            True(migrate(back), "it can be brought up to date");
            Eq(back.version, STATE_VERSION, "the version after loading");
            var u = unitById(back, w.id)!;
            Eq((u.x, u.y, u.embarked), (11, 5, true), "the unit is where it was");
            var r = reachable(back, u);
            True(r.ContainsKey(I(back, 10, 5)), "back to the coast");
            True(!r.Keys.Any((i) => back.tiles[i].terrain == "ocean"), "not further out");
            applyAction(back, new Act { type = "endTurn" }); applyAction(back, new Act { type = "endTurn" });
            Eq(back.turn, 2, "the loaded match plays on");
            var older = Json.Parse<State>(old); older.version = 7;
            True(!migrate(older), "a version 7 save is too old");
        });
        Test("ships: a city that breaks away puts its ship out on the water, with its cargo", () =>
        {
            var s = Sea((0, 0, 9, 23));
            var c = C(s, 0, 9, 5); C(s, 0, 2, 2);
            var g = U(s, 0, "galley", 9, 5); var w = U(s, 0, "warrior", 8, 5);
            applyAction(s, Move(w, 9, 5));
            breakAway(s, c, NEUTRAL);
            True(isWater(s.tiles[I(s, g.x, g.y)]), "the ship is on the water");
            Eq((w.x, w.y, w.carrier), (g.x, g.y, (int?)g.id), "its cargo with it");
        });
        Test("ships: any city on the sea coast builds ships without a Harbour; an inland or lakeside city needs one", () =>
        {
            var s = Sea((0, 0, 14, 23));
            Tech(s, 0, "sailing", "shipbuilding");
            var galley = new QueueItem { kind = "unit", id = "galley" };
            var coast = C(s, 0, 14, 4);
            Eq(itemBlock(s, coast, galley), null, "a city beside the sea, with no Harbour");
            True(spawnTile(s, coast, "galley") >= 0 && isWater(s.tiles[spawnTile(s, coast, "galley")]), "and its ship is put out on the water");
            var inland = C(s, 0, 5, 12);
            Eq(itemBlock(s, inland, galley), "Needs a coastal city", "an inland city");
            T(s, 4, 12).terrain = "coast";
            Eq(itemBlock(s, inland, galley), "Needs a coastal city", "a city beside a pond only");
            var near = C(s, 0, 11, 19);
            Eq(itemBlock(s, near, galley), "Needs a coastal city", "a city two tiles from the sea");
            T(s, 14, 19).terrain = "coast"; T(s, 14, 19).quarter = "harbour"; T(s, 14, 19).city = near.id;
            near.quarters.Add(new CityQuarter { type = "harbour", x = 14, y = 19 });
            Eq(itemBlock(s, near, galley), null, "the same city once it has a Harbour on the shore");
            Eq(spawnTile(s, near, "galley"), I(s, 14, 19), "and its ship comes out at the Harbour");
        });
        Test("ships: a melee ship attacks a coastal city and takes it once its defences are down, sailing into its harbour", () =>
        {
            var s = Sea((0, 0, 9, 23), (20, 0, 29, 23));
            s.wars.Add(new War { a = 0, b = 1, since = -99 });
            Tech(s, 0, "sailing", "shipbuilding", "cartography");
            C(s, 0, 21, 5); C(s, 1, 3, 20); var c = C(s, 1, 9, 10);
            var g = U(s, 0, "galley", 10, 10);
            var hit = new Act { type = "attackCity", unit = g.id, city = c.id };
            Eq(canDo(s, hit), null, "a Galley beside the city may attack it");
            double hp = c.hp;
            applyAction(s, hit);
            True(c.hp < hp, "and wears it down");
            Eq(c.owner, 1, "a city with defences left is not taken");
            c.hp = 0; g.attacksLeft = 1; g.moves = 4; g.moved = false; g.hp = 100;
            Eq(canDo(s, hit), null, "a Galley may storm a city with no defences left");
            applyAction(s, hit);
            Eq(c.owner, 0, "the ship takes the city");
            True(g.x == 9 && g.y == 10, "and moves into the city centre");
            g.moves = 4; g.moved = false;
            Eq(canDo(s, new Act { type = "move", unit = g.id, x = 10, y = 10 }), null, "from where it may sail out again next turn");
            var c2 = C(s, 1, 9, 17); c2.hp = 0; var tr = U(s, 0, "trireme", 10, 17);
            Eq(canDo(s, new Act { type = "attackCity", unit = tr.id, city = c2.id }), "The city has no defences left: take it with a melee unit", "a ranged ship cannot take a city");
        });
        Test("ships: a ship docks in its own coastal city and sails out again; never in another's city or on open land", () =>
        {
            var s = Sea((0, 0, 9, 23));
            Tech(s, 0, "sailing", "shipbuilding", "cartography");
            var home = C(s, 0, 9, 5); var other = C(s, 1, 9, 15);
            var g = U(s, 0, "galley", 10, 5);
            Eq(canDo(s, new Act { type = "move", unit = g.id, x = 9, y = 5 }), null, "into its own city");
            applyAction(s, new Act { type = "move", unit = g.id, x = 9, y = 5 });
            True(g.x == 9 && g.y == 5, "the ship stands on the city centre");
            True(g.moves > 0, "docking does not end its move");
            Eq(canDo(s, new Act { type = "move", unit = g.id, x = 8, y = 5 }), "Ships keep to the water", "but goes no further inland");
            Eq(canDo(s, new Act { type = "move", unit = g.id, x = 10, y = 6 }), null, "and may sail out again");
            var h = U(s, 0, "galley", 10, 15);
            True(canDo(s, new Act { type = "move", unit = h.id, x = 9, y = 15 }) != null, "not into another realm's city");
        });
        Test("ships: a computer player's melee ship takes a worn-down coastal city it is at war with", () =>
        {
            var s = Sea((0, 0, 9, 23), (20, 0, 29, 23));
            s.wars.Add(new War { a = 0, b = 1, since = -99 });
            s.players[0].ai = true; s.turn = 60;
            Tech(s, 0, "sailing", "shipbuilding", "cartography");
            C(s, 0, 21, 5); C(s, 1, 3, 20); var c = C(s, 1, 9, 10); c.hp = 0;
            foreach (var p in s.players) for (int i = 0; i < p.explored.Count; i++) p.explored[i] = 1;
            U(s, 0, "galley", 13, 10);
            for (int turn = 0; turn < 4 && c.owner != 0; turn++)
            {
                AiTurn(s);
                applyAction(s, new Act { type = "endTurn" });
                applyAction(s, new Act { type = "endTurn" });
                c.hp = Math.Min(c.hp, 0);
            }
            Eq(c.owner, 0, "the computer's Galley took the city");
        });
        Test("ships: a computer player ferries a settler to an island it cannot otherwise reach, and founds a city there", () =>
        {
            var s = Sea((2, 3, 6, 7), (15, 3, 21, 12), (26, 18, 28, 20));
            s.players[0].ai = true; s.players[1].ai = true;
            Tech(s, 0, "sailing", "shipbuilding", "cartography");
            C(s, 0, 4, 5); C(s, 1, 27, 19);
            foreach (var p in s.players) for (int i = 0; i < p.explored.Count; i++) p.explored[i] = 1;
            var st = U(s, 0, "settler", 5, 7); var g = U(s, 0, "galley", 7, 5);
            int loads = 0, landings = 0;
            for (int turn = 0; turn < 20 && !s.cities.Any((c) => c.owner == 0 && c.x >= 15); turn++)
            {
                foreach (var a in AiTurn(s))
                    if (a.type == "move" && a.unit == st.id && unitById(s, st.id) is Unit su) { if (su.carrier != null) loads++; else if (isWater(s.tiles[I(s, a.x, a.y)]) == false && su.x >= 14) landings++; }
                applyAction(s, new Act { type = "endTurn" });
                s.players[1].ai = false; applyAction(s, new Act { type = "endTurn" }); s.players[1].ai = true;
            }
            True(loads >= 1, $"the settler went aboard ({loads})");
            True(landings >= 1, $"and landed on the far island ({landings})");
            True(s.cities.Any((c) => c.owner == 0 && c.x >= 15 && c.x <= 21), "a city stands on the far island");
            Console.WriteLine($"       (founded on turn {s.turn})");
        });
        Test("ships: a computer player at war ferries soldiers to a rival's island", () =>
        {
            var s = Sea((2, 3, 6, 7), (15, 3, 21, 12));
            s.wars.Add(new War { a = 0, b = 1, since = -99 });
            s.players[0].ai = true; s.turn = 60; foreach (var pl in s.players) pl.circle = 2;
            Tech(s, 0, "sailing", "shipbuilding", "cartography", "bronze");
            C(s, 0, 4, 5); C(s, 1, 19, 8);
            foreach (var p in s.players) for (int i = 0; i < p.explored.Count; i++) p.explored[i] = 1;
            var army = new List<Unit>();
            foreach (var (x, y) in new[] { (3, 4), (5, 4), (3, 6), (5, 6), (2, 5), (6, 5), (4, 3), (4, 7), (3, 3) }) army.Add(U(s, 0, "spearman", x, y));
            U(s, 0, "galley", 7, 4); U(s, 0, "galley", 7, 6);
            int loads = 0, landed = 0; var aboard = new HashSet<int>();
            for (int turn = 0; turn < 16; turn++)
            {
                foreach (var a in AiTurn(s))
                {
                    if (a.type != "move" || unitById(s, a.unit) is not Unit mu || UNITS[mu.type].cls == "naval") continue;
                    if (mu.carrier != null) { loads++; aboard.Add(mu.id); }
                    else if (aboard.Remove(mu.id) && mu.x >= 14 && mu.x <= 22) landed++;
                }
                applyAction(s, new Act { type = "endTurn" });
                applyAction(s, new Act { type = "endTurn" });
            }
            True(loads >= 2, $"soldiers went aboard ({loads})");
            True(landed >= 2, $"and at least two landed on the rival's island ({landed})");
            Console.WriteLine($"       ({loads} boardings, {landed} landings on the far island in 16 turns; {s.units.Count((u) => u.owner == 0 && u.x >= 14 && u.x <= 22 && u.carrier == null)} of player 0's units stand there at the end)");
        });
    }
}
