// Rule checks for the biomes: jungle, oasis, volcano and ashfield, glacier and pack ice, reef, blightmoor.
using Meridian.Core;
using static Meridian.Core.Engine;

public static partial class Checks
{
    static void Biomes()
    {
        Test("glacier: only the Rimeborn found cities on it, and anyone may march into a city standing there", () =>
        {
            var s = World(new[] { "rimeborn", "humans" }, 30, 24, true);
            T(s, 10, 10).terrain = "glacier"; T(s, 20, 10).terrain = "glacier";
            var rime = U(s, 0, "settler", 10, 10);
            s.current = 1;
            var man = U(s, 1, "settler", 20, 10);
            Refused(s, new Act { type = "found", unit = man.id }, "Only the Rimeborn can settle on a glacier");
            s.current = 0;
            applyAction(s, new Act { type = "found", unit = rime.id });
            var c = s.cities.Single((x) => x.owner == 0);
            Eq((c.x, c.y), (10, 10), "a Rimeborn city on the ice");
            var w = U(s, 1, "warrior", 11, 10);
            True(stepCost(s, w, unitDef(s, w), idx(s, 11, 10), idx(s, 10, 10)) != null, "the city's tile can be entered");
            T(s, 12, 12).terrain = "glacier";
            Eq(stepCost(s, w, unitDef(s, w), idx(s, 11, 11), idx(s, 12, 12)), (StepCost?)null, "open glacier is still closed to others");
        });
        Test("true start: the known world is the same in every match, and each people starts in its own homeland", () =>
        {
            State make(long seed, List<string> races) => createGame(new GameConfig { seed = seed, size = "small", map = "truestart", players = races.Select(r => new PlayerConfig { race = r, ai = true }).ToList() });
            var a = make(3, new() { "humans", "ashari", "rimeborn", "seaelves" });
            var b = make(91, new() { "orcs", "dwarves", "lizardfolk", "elves" });
            Eq(a.map, "truestart", "the world kept");
            // away from the starts and city-states (whose land is fitted to them), every tile is the same
            var fitted = new HashSet<int>();
            foreach (var s in new[] { a, b }) foreach (var c in s.units.Select((u) => (u.x, u.y)).Concat(s.cities.Select((c) => (c.x, c.y)))) foreach (int k in within(s, c.x, c.y, 5)) fitted.Add(k);
            bool sameLand = Enumerable.Range(0, a.tiles.Count).Where((i) => !fitted.Contains(i)).All((i) => a.tiles[i].terrain == b.tiles[i].terrain && a.tiles[i].hills == b.tiles[i].hills);
            True(fitted.Count < a.tiles.Count * 4 / 5, "much of the world is compared");
            True(sameLand, "the same seas and lands, whatever the seed (only the land round a start is fitted)");
            foreach (var s in new[] { a, b })
                foreach (var p in s.players)
                {
                    var u = s.units.First((e) => e.owner == p.id);
                    var (hx, hy) = HOMELANDS[p.race];
                    double fx = (hx + 0.5) * s.w / 48.0, fy = (hy + 0.5) * s.h / 30.0;
                    True(dist(s, u.x, u.y, (int)fx, (int)fy) <= 6, $"the {p.race} start in their homeland");
                }
            var ash = a.players.First((p) => p.race == "ashari"); var au = a.units.First((e) => e.owner == ash.id);
            True(within(a, au.x, au.y, 2).Count((k) => a.tiles[k].terrain == "desert") >= 3, "the Ashari among their deserts");
        });
        Test("biomes: each new biome gives its own yield", () =>
        {
            var s = World();
            JsMap<double> y(Action<Tile> set) { var t = new Tile { terrain = "grassland" }; set(t); return tileYield(s, 0, t); }
            var j = y(t => t.feature = "jungle"); Eq((j["food"], j["production"]), (2.0, 0.0), "jungle");
            var o = y(t => { t.terrain = "desert"; t.feature = "oasis"; }); Eq((o["food"], o["gold"]), (3.0, 1.0), "oasis");
            var a = y(t => t.feature = "ashfield"); Eq((a["food"], a["production"]), (0.0, 2.0), "ashfield");
            var r = y(t => { t.terrain = "coast"; t.feature = "reef"; }); Eq((r["food"], r["gold"], r["production"]), (1.0, 1.0, 1.0), "reef");
            var b = y(t => t.feature = "blightmoor"); Eq((b["food"], b["production"], b["mana"]), (0.0, 0.0, 1.0), "blightmoor");
            Eq(y(t => { t.feature = "blightmoor"; t.improvement = "farm"; })["food"], 0.0, "a farm on blightmoor");
            Eq(y(t => { t.terrain = "mountain"; t.volcano = true; })["production"], 3.0, "a volcano");
            var g = y(t => t.terrain = "glacier"); Eq(g["food"] + g["production"] + g["gold"], 0.0, "glacier");
            Eq(tileYield(World(new[] { "dwarves", "humans" }), 0, new Tile { terrain = "mountain", volcano = true })["production"], 4.0, "a volcano worked by Dwarves");
        });
        Test("biomes: glacier and pack ice block, jungle and blightmoor slow, an oasis does not", () =>
        {
            var s = World();
            var w = U(s, 0, "warrior", 5, 5); var d = unitDef(s, w); int from = idx(s, 5, 5), to = idx(s, 6, 5);
            T(s, 6, 5).terrain = "glacier";
            True(stepCost(s, w, d, from, to) == null, "glacier");
            Eq(canDo(s, new Act { type = "move", unit = w.id, x = 6, y = 5 }), "No one can cross a glacier on foot", "the reason");
            T(s, 6, 5).terrain = "grassland"; T(s, 6, 5).feature = "jungle";
            Eq(stepCost(s, w, d, from, to)!.cost, 2.0, "jungle");
            T(s, 6, 5).feature = "blightmoor"; Eq(stepCost(s, w, d, from, to)!.cost, 2.0, "blightmoor");
            T(s, 6, 5).feature = "oasis"; Eq(stepCost(s, w, d, from, to)!.cost, 1.0, "oasis");
            var f = World(new[] { "drakkull", "humans" }); var r = U(f, 0, "drakerider", 5, 5);
            T(f, 6, 5).terrain = "glacier";
            True(stepCost(f, r, unitDef(f, r), idx(f, 5, 5), idx(f, 6, 5)) != null, "a flier crosses glacier");
        });
        Test("biomes: a reef stops boats until Navigation; pack ice keeps ships out until Admiralty", () =>
        {
            var s = World();
            for (int x = 3; x <= 9; x++) T(s, x, 5).terrain = "coast";
            Tech(s, 0, "sailing", "shipbuilding");
            var g = U(s, 0, "galley", 4, 5); var d = unitDef(s, g);
            T(s, 5, 5).feature = "reef";
            True(stepCost(s, g, d, idx(s, 4, 5), idx(s, 5, 5))!.stop, "the reef stops the galley");
            True(!reachable(s, g).ContainsKey(idx(s, 6, 5)), "so it cannot pass");
            Tech(s, 0, "navigation");
            True(!stepCost(s, g, d, idx(s, 4, 5), idx(s, 5, 5))!.stop, "not with Navigation");
            T(s, 6, 5).terrain = "packice";
            True(stepCost(s, g, d, idx(s, 5, 5), idx(s, 6, 5)) == null, "pack ice");
            Tech(s, 0, "admiralty");
            True(stepCost(s, g, d, idx(s, 5, 5), idx(s, 6, 5)) != null, "pack ice with Admiralty");
        });
        Test("biomes: a ship behind a reef and a soldier in jungle defend better; an oasis gives no cover", () =>
        {
            var s = World();
            T(s, 5, 5).terrain = "coast"; T(s, 6, 5).terrain = "coast"; T(s, 5, 5).feature = "reef";
            var ship = U(s, 1, "galley", 5, 5); var raider = U(s, 0, "galley", 6, 5);
            True(previewAttack(s, raider, ship).defLines.Any(l => l.Item1 == "Behind the reef"), "behind the reef");
            var a = U(s, 0, "warrior", 10, 10); var b = U(s, 1, "warrior", 11, 10);
            T(s, 11, 10).feature = "jungle";
            True(previewAttack(s, a, b).defLines.Any(l => l.Item1 == "Rough ground"), "jungle is rough ground");
            T(s, 11, 10).terrain = "desert"; T(s, 11, 10).feature = "oasis";
            True(!previewAttack(s, a, b).defLines.Any(l => l.Item1 == "Rough ground"), "an oasis is not");
        });
        Test("biomes: quarters gain from volcano, glacier, blightmoor and oasis", () =>
        {
            var s = World();
            var c = C(s, 0, 8, 8, 6);
            int at = idx(s, 9, 8);
            var around = neighbors(s, at).Where(n => n != idx(s, 8, 8)).Take(3).ToList();
            void ring(Action<Tile> f) { foreach (int n in around) f(s.tiles[n]); }
            ring(t => { t.terrain = "mountain"; t.volcano = true; });
            Eq(adjacency(s, c, "forge", at), 6, "Forge by three volcanoes");
            ring(t => { t.terrain = "glacier"; t.volcano = false; });
            Eq(adjacency(s, c, "academy", at), 3, "Academy by three glaciers");
            ring(t => { t.terrain = "grassland"; t.feature = "blightmoor"; });
            Eq(adjacency(s, c, "sanctum", at), 3, "Sanctum by three blightmoors");
            ring(t => { t.terrain = "desert"; t.feature = "oasis"; });
            Eq(adjacency(s, c, "market", at), 3, "Market by three oases");
        });
        Test("biomes: an oasis is fresh water and enriches trade routes", () =>
        {
            var s = World();
            var c = C(s, 0, 8, 8, 3); var d = C(s, 0, 16, 8, 3);
            True(!hasFreshWater(s, c), "no water yet");
            var route = new Route { owner = 0, from = c.id, to = d.id, toOwner = 0 };
            double before = routeYield(s, route).gold;
            T(s, 9, 8).terrain = "desert"; T(s, 9, 8).feature = "oasis";
            True(hasFreshWater(s, c), "fresh water from the oasis");
            Eq(routeYield(s, route).gold, before + 1, "the route's gold");
        });
        Test("biomes: the Mirror of the Sands needs an oasis and the Ember Throne a volcano", () =>
        {
            var s = World();
            var c = C(s, 0, 8, 8, 4);
            Tech(s, 0, "trade", "ironworking");
            Eq(itemBlock(s, c, new QueueItem { kind = "wonder", id = "mirror" }), "Needs an oasis in the city’s borders", "the Mirror");
            Eq(itemBlock(s, c, new QueueItem { kind = "wonder", id = "emberthrone" }), "Needs a volcano within 2 tiles", "the Throne");
            T(s, 9, 8).terrain = "desert"; T(s, 9, 8).feature = "oasis";
            T(s, 10, 8).terrain = "mountain"; T(s, 10, 8).volcano = true;
            Eq(itemBlock(s, c, new QueueItem { kind = "wonder", id = "mirror" }), null, "the Mirror by an oasis");
            Eq(itemBlock(s, c, new QueueItem { kind = "wonder", id = "emberthrone" }), null, "the Throne by a volcano");
            c.wonders = new List<string> { "mirror" };
            True(visibleTiles(s, 0)[idx(s, 13, 8)] == 1, "the Mirror's city sees 5 tiles");
        });
        Test("biomes: builders clear jungle but not oasis, reef, ash or blightmoor", () =>
        {
            var s = World();
            C(s, 0, 8, 8, 3);
            Tech(s, 0, "woodcraft", "farming", "mining");
            var t = T(s, 9, 8); int i = idx(s, 9, 8);
            t.feature = "jungle";
            Eq(jobBlock(s, 0, i, "clear"), null, "clear jungle");
            Eq(jobBlock(s, 0, i, "lumbercamp"), null, "lumber camp in jungle");
            t.feature = "oasis"; Eq(jobBlock(s, 0, i, "clear"), "An oasis cannot be cleared", "clear an oasis");
            Eq(jobBlock(s, 0, i, "farm"), "An oasis cannot be built on", "farm an oasis");
            t.feature = "blightmoor"; Eq(jobBlock(s, 0, i, "clear"), "Only Regrowth heals blightmoor", "clear blightmoor");
            Eq(jobBlock(s, 0, i, "farm"), "Blightmoor smothers anything built here", "farm blightmoor");
            t.feature = "ashfield"; Eq(jobBlock(s, 0, i, "clear"), "Ash cannot be cleared", "clear ash");
            Eq(jobBlock(s, 0, i, "farm"), null, "farm on ash");
        });
        Test("biomes: jungle fever abroad (not at home, not for Elves), blightmoor harm that never kills", () =>
        {
            var s = World(new[] { "humans", "elves" });
            C(s, 0, 4, 4, 3);
            var abroad = U(s, 0, "warrior", 14, 14); var home = U(s, 0, "warrior", 5, 4); var elf = U(s, 1, "warrior", 16, 14);
            foreach (var u in new[] { abroad, home, elf }) T(s, u.x, u.y).feature = "jungle";
            Eq((groundHarm(s, abroad), groundHarm(s, home), groundHarm(s, elf)), (5.0, 0.0, 0.0), "fever");
            var v = U(s, 0, "warrior", 20, 10); T(s, 20, 10).feature = "blightmoor";
            Eq(groundHarm(s, v), 5.0, "blightmoor");
            v.hp = 3; Eq(groundHarm(s, v), 2.0, "never below 1 health");
        });
        Test("biomes: a volcano erupts, hurting units, wrecking improvements and spreading ash", () =>
        {
            for (long seed = 1; seed < 400; seed++)
            {
                var s = World();
                s.rng = seed;
                C(s, 1, 20, 15, 2);
                var c = C(s, 0, 4, 10, 4); c.wonders = new List<string> { "emberthrone" };
                T(s, 10, 10).terrain = "mountain"; T(s, 10, 10).volcano = true;
                T(s, 11, 10).improvement = "farm";
                var u = U(s, 0, "warrior", 9, 10);
                biomeRound(s);
                if (u.hp == 100) continue;
                Eq(u.hp, 70.0, "the unit's health");
                True(T(s, 11, 10).pillaged, "the farm is wrecked");
                Eq(T(s, 11, 10).feature, "ashfield", "ash falls");
                return;
            }
            throw new Fail("never erupted");
        });
        Test("biomes: blightmoor spreads as dread crosses a threshold and heals as it ebbs", () =>
        {
            var s = World();
            T(s, 10, 10).lair = true;
            s.dark.dread = 30; s.dark.band = 1;
            biomeRound(s);
            Eq(s.tiles.Count(t => t.feature == "blightmoor"), 2, "two tiles sour");
            biomeRound(s);
            Eq(s.tiles.Count(t => t.feature == "blightmoor"), 2, "only once per threshold");
            s.dark.dread = 10;
            biomeRound(s);
            Eq(s.tiles.Count(t => t.feature == "blightmoor"), 1, "one heals");
        });
        Test("biomes: Wither turns land to blightmoor and Regrowth heals it", () =>
        {
            var s = World(new[] { "darkelves", "elves" });
            C(s, 0, 4, 4, 3); C(s, 1, 9, 4, 3);
            var enemy = T(s, 8, 4); enemy.improvement = "farm";
            Mage(s, 0, "wither");
            Eq(castBlock(s, 0, "wither", 8, 4), null, "Wither may be cast");
            castSpell(s, 0, "wither", 8, 4);
            Eq(enemy.feature, "blightmoor", "the land sours");
            Mage(s, 1, "regrowth");
            Eq(castBlock(s, 1, "regrowth", 8, 4), null, "Regrowth may be cast");
            castSpell(s, 1, "regrowth", 8, 4);
            Eq((enemy.feature, enemy.pillaged), ((string?)null, false), "healed and mended");
        });
        Test("races and biomes: Wood Elves treat jungle as forest", () =>
        {
            var s = World(new[] { "elves", "humans" });
            C(s, 0, 8, 8, 4);
            Tech(s, 0, "woodcraft", "farming", "rites");
            var t = T(s, 9, 8); int i = idx(s, 9, 8); t.feature = "jungle";
            Eq(jobBlock(s, 0, i, "clear"), "The Sylvaren never clear jungle", "jungle is never cleared");
            Eq(jobBlock(s, 0, i, "farm"), null, "a farm inside the jungle");
        });
        Test("races and biomes: Lizardfolk work jungle and reefs better", () =>
        {
            var s = World(new[] { "lizardfolk", "humans" });
            var j = tileYield(s, 0, new Tile { terrain = "grassland", feature = "jungle" });
            Eq((j["food"], j["production"]), (2.0, 1.0), "jungle for Lizardfolk");
            var r = tileYield(s, 0, new Tile { terrain = "coast", feature = "reef" });
            Eq((r["food"], r["production"]), (2.0, 1.0), "a reef for Lizardfolk");
            var h = tileYield(s, 1, new Tile { terrain = "grassland", feature = "jungle" });
            Eq(h["production"], 0.0, "jungle for anyone else");
        });
        Test("races and biomes: Orcs take no fever and no blight", () =>
        {
            var s = World(new[] { "orcs", "humans" });
            var a = U(s, 0, "warrior", 10, 10); T(s, 10, 10).feature = "jungle";
            var b = U(s, 0, "warrior", 12, 10); T(s, 12, 10).feature = "blightmoor";
            Eq((groundHarm(s, a), groundHarm(s, b)), (0.0, 0.0), "no harm");
        });
        Test("races and biomes: an eruption passes over a Drake rider", () =>
        {
            for (long seed = 1; seed < 400; seed++)
            {
                var s = World(new[] { "drakkull", "humans" });
                s.rng = seed;
                T(s, 10, 10).terrain = "mountain"; T(s, 10, 10).volcano = true;
                var d = U(s, 0, "drakerider", 9, 10); var w = U(s, 0, "warrior", 11, 10);
                biomeRound(s);
                if (w.hp == 100) continue;
                Eq(d.hp, 100.0, "the drake is untouched");
                return;
            }
            throw new Fail("never erupted");
        });
        Test("orcs: an idle Orc realm sends a soldier after a raider nearby, and a busy one does not", () =>
        {
            int Gap(int lastFight)
            {
                var s = World(new[] { "orcs", "humans" });
                C(s, 0, 8, 8, 3); C(s, 1, 24, 18, 3);
                foreach (var p in s.players) for (int i = 0; i < p.explored.Count; i++) p.explored[i] = 1;
                var w = U(s, 0, "warrior", 8, 8);
                var r = U(s, NEUTRAL, "warrior", 11, 8); r.roams = "raider";
                s.turn = 30; s.players[0].foughtTurn = lastFight;
                AiTurn(s);
                return dist(s, w.x, w.y, r.x, r.y);
            }
            True(Gap(10) < 3, "after 20 turns without a fight the guard goes out to meet the raider");
            Eq(Gap(29), 3, "fresh from a fight, it stays at its post");
        });
        Test("biomes: a version 9 save loads and plays on", () =>
        {
            var s = createGame(new GameConfig { seed = 11, size = "duel", players = new List<PlayerConfig> { new() { race = "humans", ai = true }, new() { race = "orcs", ai = true } } });
            s.version = 9;
            var back = Json.Parse<State>(Json.Text(s));
            True(migrate(back), "it can be brought up to date");
            Eq(back.version, STATE_VERSION, "the version after loading");
            var eight = Json.Parse<State>(Json.Text(s)); eight.version = 8;
            True(migrate(eight) && eight.version == STATE_VERSION, "a version 8 save too");
        });
        Test("biomes: every biome appears on generated maps (continents and islands), no start beside a volcano, none blighted at the start", () =>
        {
            var seen = new HashSet<string>();
            foreach (var (seed, size, map) in new[] { (3L, "standard", "continent"), (5L, "small", "continent"), (9L, "large", "continent"), (4L, "standard", "islands"), (6L, "large", "islands") })
            {
                var races = Balance.RacesFor(size, (int)seed);
                var s = createGame(new GameConfig { seed = seed, size = size, map = map, players = races.Select(r => new PlayerConfig { race = r, ai = true }).ToList() });
                True(s.map == map, $"seed {seed} makes a {map} map ({size})");
                foreach (var t in s.tiles) { if (t.feature != null) seen.Add(t.feature); if (t.volcano) seen.Add("volcano"); seen.Add(t.terrain); }
                True(!s.tiles.Any(t => t.feature == "blightmoor"), $"no blightmoor at the start ({size} {map})");
                foreach (var u in s.units.Where(k => k.type == "settler"))
                    True(!within(s, u.x, u.y, 2).Any(k => s.tiles[k].volcano), $"a start beside a volcano ({size} {map})");
            }
            foreach (var b in new[] { "jungle", "oasis", "ashfield", "reef", "volcano", "glacier", "packice" }) True(seen.Contains(b), $"{b} appears");
        });
    }
}
