// Rule checks for the realm: the civics are gone (the cards still work inside the rules), paths of magic, Workings and ages.
using Meridian.Core;
using static Meridian.Core.Engine;

public static partial class Checks
{
    static void Realm()
    {
        Test("realm: traditions, governments and policy cards are gone; culture only grows borders", () =>
        {
            var s = createGame(new GameConfig { seed = 5, size = "duel", players = new List<PlayerConfig> { new() { race = "humans" }, new() { race = "elves", ai = true } } });
            var p = s.players[0];
            Eq((p.government, p.policies.Count, p.traditions.Count), ("chiefdom", 0, 0), "a new realm has none");
            Refused(s, new Act { type = "tradition", tradition = "codeoflaws" }, GONE_CIVICS);
            Refused(s, new Act { type = "govern", government = "monarchy" }, GONE_CIVICS);
            Refused(s, new Act { type = "slot", policy = "levy" }, GONE_CIVICS);
            Refused(s, new Act { type = "research", tech = "bronze" }, GONE_RESEARCH);
            p.culture = 500; s.turn = 2; startTurn(s, 0);
            Eq(p.traditions.Count, 0, "culture completes nothing");
            True(!s.log.Any((l) => l.player == 0 && l.text.Contains("tradition")), "and nobody is asked to choose a tradition");
        });
        Test("paths: the first path is chosen once; a second comes with the Third Circle; spells are studied only on a path", () =>
        {
            var s = World(new[] { "humans", "elves" }); C(s, 0, 5, 5); Tech(s, 0, "rites");
            var p = s.players[0];
            Eq(schoolOf(s, 0), "sight", "before choosing, the race's school stands in");
            Refused(s, new Act { type = "study", spell = "mend" }, "Life is not your path");
            applyAction(s, new Act { type = "path", job = "life" });
            Eq((p.school, schoolOf(s, 0)), ("life", "life"), "chosen");
            Eq(canDo(s, new Act { type = "study", spell = "mend" }), null, "Life spells open");
            Refused(s, new Act { type = "study", spell = "farsight" }, "Sight is not your path");
            Refused(s, new Act { type = "path", job = "flame" }, "A second path opens with the Third Circle");
            p.circle = 3;
            Refused(s, new Act { type = "path", job = "life" }, "Already your path");
            applyAction(s, new Act { type = "path", job = "flame" });
            Eq(p.school2, "flame", "a second path");
            Refused(s, new Act { type = "path", job = "shadow" }, "Your realm already walks two paths");
            var c = s.cities.First((x) => x.owner == 0);
            var y = cityYields(s, c);
            True(y.lines["food"].Any((l) => l.label == "Path of Life") && y.lines["production"].Any((l) => l.label == "Path of Flame"), "each path gives every city its boon");
            Eq(shapeSchool(s, c), "life", "the first tile to the first path");
            shapeTile(s, nextShape(s, c), "life");
            Eq(shapeSchool(s, c), "flame", "and the next to the second");
        });
        Test("workings: a city shapes its next tile at once for mana, once a turn", () =>
        {
            var s = World(new[] { "dwarves", "elves" }); var c = C(s, 0, 5, 5); var p = s.players[0]; p.school = "flame";
            p.mana = 10;
            Refused(s, new Act { type = "shape", city = c.id }, $"Needs {Js.Str(shapeCost(s, 0))} mana");
            p.mana = 100; int before = shapedCount(s, 0);
            applyAction(s, new Act { type = "shape", city = c.id });
            Eq(shapedCount(s, 0), before + 1, "a tile shaped");
            Eq(p.mana, 100 - shapeCost(s, 0), "paid for");
            Refused(s, new Act { type = "shape", city = c.id }, "Your realm has shaped land at will this turn already");
        });
        Test("borders: a city whose land is all shaped presses into a weaker rival's borders", () =>
        {
            var s = World(new[] { "dwarves", "elves" }); var c = C(s, 0, 5, 5); var o = C(s, 1, 10, 5);
            s.players[0].school = "flame"; s.players[1].school = "life";
            foreach (int i in within(s, 5, 5, 2)) s.tiles[i].city = c.id;
            foreach (int i in within(s, 10, 5, 2)) s.tiles[i].city = o.id;
            foreach (int i in cityTiles(s, c)) if (shapeable(s, c, i)) shapeTile(s, i, "flame");
            Eq(nextShape(s, c), -1, "its own land is all shaped");
            int t = pushTarget(s, c);
            True(t >= 0 && s.tiles[t].city == o.id && dist(s, 10, 5, t % s.w, t / s.w) >= 2, "a rival tile, not beside the rival city");
            // a rival with as much shaped land holds it back
            var theirs = cityTiles(s, o).Where((i) => shapeable(s, o, i)).Take(cityShaped(s, c) - PUSH_LEAD + 1).ToList();
            foreach (int i in theirs) shapeTile(s, i, "life");
            Eq(pushTarget(s, c), -1, "a rival that keeps up is not pushed");
            foreach (int i in theirs) s.tiles[i].shaped = null;
            c.shaping = 1000; shapeRound(s, 0);
            Eq((s.tiles[t].city, s.tiles[t].shaped), ((int?)c.id, "flame"), "the tile is taken and shaped");
            True(s.log.Any((l) => l.player == 1 && l.text.StartsWith($"The shaped land of {c.name} has taken a tile from {o.name}")), "the rival is told");
            // a Working presses too
            s.players[0].mana = 500;
            int next = pushTarget(s, c);
            if (next >= 0) { applyAction(s, new Act { type = "shape", city = c.id }); Eq(s.tiles[next].city, (int?)c.id, "a Working takes a tile"); }
        });
        Test("dominion: holding shaped land over a share of the world wins", () =>
        {
            var s = World(new[] { "dwarves", "elves" }); var c = C(s, 0, 5, 5); C(s, 1, 20, 5);
            int need = dominionNeed(s);
            Eq(victoryProgress(s, 0)["dominion"].need, need, "the need is a share of the land");
            int n = 0;
            foreach (int i in Enumerable.Range(0, s.tiles.Count))
            {
                var tt = s.tiles[i];
                if (n >= need || isWater(tt) || tt.terrain == "mountain" || tt.terrain == "glacier" || (tt.city != null && tt.city != c.id)) continue;
                tt.city = c.id; tt.shaped = "sight"; n++;
            }
            Eq(shapedCount(s, 0), need, "enough shaped land");
            checkVictory(s, 0);
            Eq((s.over, s.winner, s.victory), (true, (int?)0, "dominion"), "a Dominion victory");
        });
        Test("ages: the age of the world moves on when the first realm rises to each Circle, and its leaders are honoured", () =>
        {
            var s = createGame(new GameConfig { seed = 5, size = "duel", players = new List<PlayerConfig> { new() { race = "humans", ai = true }, new() { race = "elves", ai = true } } });
            Eq((age(s), s.worldAge), (0, 0), "the Quiet Age to begin with");
            s.turn = 100; Eq(age(s), 0, "turns alone do not move it");
            s.players[1].circle = 3; endTurn(s); endTurn(s);
            Eq((age(s), s.worldAge), (2, 2), "a realm in the Third Circle brings the third age");
            True(s.log.Any((l) => l.text == $"A new age dawns: the {AGES[2]}"), "told");
        });
        Test("realm: the cards do what they say", () =>
        {
            var s = World(); var p = s.players[0]; p.government = "chiefdom";
            var c = C(s, 0, 5, 5, 3); c.capital = true; var far = C(s, 0, 25, 5, 3);
            var q = new QueueItem { kind = "unit", id = "warrior" };
            double plain = itemCost(s, c, q);
            p.policies.Add("levy"); Eq(itemCost(s, c, q), Math.Max(1, Js.Round(plain * 0.8)), "Levy: soldiers 20% cheaper");
            double str = cityStrength(s, c).Sum((l) => l.Item2);
            p.policies.Add("garrison"); Eq(cityStrength(s, c).Sum((l) => l.Item2), str + 6, "Garrison duty: +6 for a city");
            double sup = contentment(s, 0)[c.id].supply;
            p.policies.Add("festivals"); Eq(contentment(s, 0)[c.id].supply, sup + 1, "Festivals: +1 contentment");
            True(loyaltyLines(s, far).lines.Any((l) => l.label == "Far from the capital"), "a far city loses loyalty");
            p.government = "empire";
            True(!loyaltyLines(s, far).lines.Any((l) => l.label == "Far from the capital"), "but not in an Empire");
            double lore = cityYields(s, c).total["lore"];
            p.policies.Add("scholars"); Eq(cityYields(s, c).total["lore"], lore + 1, "Scholars: +1 lore");
            p.weariness = 0; double rate = wearyRate(s, 0); p.policies.Add("ironwill"); Eq(wearyRate(s, 0), rate / 2, "Iron will halves weariness");
        });
        Test("realm: a version 11 save loads, and the civics it held are cleared", () =>
        {
            var s = World(); s.version = 11; var p = s.players[0];
            p.government = "monarchy"; p.policies.AddRange(new[] { "tradition", "commerce", "discipline", "learning" });
            s.players[1].government = null;
            True(migrate(s) && s.version == STATE_VERSION, "migrated");
            // version 26 cut the civics: whatever an old save held is cleared, and its realms walk their race's path
            Eq((p.government, p.policies.Count, p.traditions.Count, s.players[1].government), ("chiefdom", 0, 0, "chiefdom"), "civics cleared");
            Eq(p.school, AFFINITY[p.race], "the race's school becomes its path");
        });
    }
}
