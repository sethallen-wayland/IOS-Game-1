// Rule checks for the four later races: the Nerethi, the Ashari, the Rimeborn and the Barrowed.
using Meridian.Core;
using static Meridian.Core.Engine;

public static partial class Checks
{
    static void NewRaces()
    {
        // ---------- Nerethi ----------
        Test("sea elves: they know Sailing from the start and step aboard without stopping", () =>
        {
            var g = createGame(new GameConfig { seed = 21, size = "duel", players = new List<PlayerConfig> { new() { race = "seaelves", ai = true }, new() { race = "humans", ai = true } } });
            True(g.players[0].techs.Contains("sailing") && !g.players[1].techs.Contains("sailing"), "Sailing for the Nerethi alone");
            var s = World(new[] { "seaelves", "humans" });
            Tech(s, 0, "sailing"); Tech(s, 1, "sailing");
            for (int x = 6; x <= 8; x++) T(s, x, 5).terrain = "coast";
            C(s, 0, 2, 12, 3); C(s, 1, 20, 18, 3);
            var elf = U(s, 0, "warrior", 5, 5); var man = U(s, 1, "warrior", 5, 9);
            True(!stepCost(s, elf, unitDef(s, elf), idx(s, 5, 5), idx(s, 6, 5))!.stop, "boarding does not end an Elf's move");
            True(stepCost(s, man, unitDef(s, man), idx(s, 5, 5), idx(s, 6, 5))!.stop, "it ends anyone else's");
            elf.x = 6; elf.embarked = true;
            True(!stepCost(s, elf, unitDef(s, elf), idx(s, 6, 5), idx(s, 5, 5))!.stop, "nor does landing");
            applyAction(s, new Act { type = "endTurn" }); applyAction(s, new Act { type = "endTurn" });
            Eq(elf.moves, (double)(EMBARKED_MOVE + 1), "one more move at sea");
        });
        Test("sea elves: the sea feeds their cities, and inland ones go hungry", () =>
        {
            var s = World(new[] { "seaelves", "humans" });
            var hc = C(s, 0, 14, 14, 3); T(s, 15, 14).terrain = "coast"; T(s, 15, 14).city = hc.id;
            Eq(tileYield(s, 0, T(s, 15, 14))["production"], 0.0, "no production from the coast before Shipbuilding");
            Tech(s, 0, "shipbuilding");
            Eq(tileYield(s, 0, T(s, 15, 14))["production"], 1.0, "coast gives production once Shipbuilding is known");
            Eq(tileYield(s, 1, new Tile { terrain = "coast" })["production"], 0.0, "not for others");
            var inland = C(s, 0, 8, 8, 3);
            True(cityYields(s, inland).lines["food"].Any((l) => l.label == "Far from the sea" && l.n == -1), "an inland city loses a food");
            T(s, 21, 8).terrain = "coast";
            var shore = C(s, 0, 20, 8, 3);
            True(!cityYields(s, shore).lines["food"].Any((l) => l.label == "Far from the sea"), "a shore city does not");
        });
        Test("sea elves: reefs and pack ice never stop their ships, a Harbour gains twice from a reef, and the Reefguard holds the shore", () =>
        {
            var s = World(new[] { "seaelves", "humans" });
            for (int x = 3; x <= 12; x++) T(s, x, 5).terrain = "coast";
            Tech(s, 0, "sailing", "shipbuilding");
            var w = U(s, 0, "galley", 4, 5); var d = unitDef(s, w);
            Eq(d.name, "Wavecutter", "their galley");
            T(s, 5, 5).feature = "reef"; T(s, 6, 5).terrain = "packice";
            True(!stepCost(s, w, d, idx(s, 4, 5), idx(s, 5, 5))!.stop, "a reef does not stop it");
            True(stepCost(s, w, d, idx(s, 5, 5), idx(s, 6, 5)) != null, "pack ice does not bar it");
            var c = C(s, 0, 9, 7, 6);
            int at = idx(s, 10, 6);
            T(s, 10, 6).terrain = "coast";
            double before = adjacency(s, c, "harbour", at);
            var reefSpot = neighbors(s, at).First((n) => n != idx(s, 9, 7));
            s.tiles[reefSpot].terrain = "coast"; s.tiles[reefSpot].feature = "reef";
            Eq(adjacency(s, c, "harbour", at), (int)before + 2, "a reef beside a Nerethi Harbour");
            var a = U(s, 1, "warrior", 15, 15); var guard = U(s, 0, "spearman", 16, 15);
            Eq(unitDef(s, guard).name, "Reefguard", "their spearman");
            True(!previewAttack(s, a, guard).defLines.Any((l) => l.Item1 == "Holding the shore"), "no bonus inland");
            T(s, 17, 15).terrain = "coast";
            True(previewAttack(s, a, guard).defLines.Any((l) => l.Item1 == "Holding the shore" && l.Item2 == 6), "+6 beside water");
        });

        // ---------- Ashari ----------
        Test("ashari: desert and oasis feed them, their routes pay more and reach farther, walls cost more", () =>
        {
            var s = World(new[] { "ashari", "humans" });
            var dy = tileYield(s, 0, new Tile { terrain = "desert" });
            Eq((dy["food"], dy["gold"]), (1.0, 1.0), "desert for the Ashari");
            Eq(tileYield(s, 1, new Tile { terrain = "desert" })["food"], 0.0, "desert for others");
            Eq(tileYield(s, 0, new Tile { terrain = "desert", feature = "oasis" })["gold"], 2.0, "an oasis for the Ashari");
            Eq(tileYield(s, 1, new Tile { terrain = "desert", feature = "oasis" })["gold"], 1.0, "an oasis for others");
            var a = C(s, 0, 4, 8, 3); var b = C(s, 0, 19, 8, 3); var h = C(s, 1, 4, 18, 3); var h2 = C(s, 1, 19, 18, 3);
            Tech(s, 0, "trade"); Tech(s, 1, "trade");
            Eq(routeBlock(s, 0, a, b), null, "15 tiles is within an Ashari route's reach");
            Eq(routeBlock(s, 1, h, h2), "Too far: routes reach 12 tiles, from the city or a trading post", "but not a Human one");
            var r0 = new Route { owner = 0, from = a.id, to = b.id, toOwner = 0 }; var r1 = new Route { owner = 1, from = h.id, to = h2.id, toOwner = 1 };
            Eq(routeYield(s, r0).gold, Math.Floor(routeYield(s, r1).gold * CARAVAN_ROUTE_GOLD), "a quarter more gold");
            Eq(buildingDefFor("ashari", "walls").cost, 120.0, "their walls");
            Eq(buildingDefFor("humans", "walls").cost, 80.0, "anyone else's");
        });
        Test("ashari: the Dune strider needs no horses and the Mirage archer hides in desert", () =>
        {
            var s = World(new[] { "ashari", "humans" });
            var ds = unitDefFor("ashari", "horseman");
            True(ds.name == "Dune strider" && (ds.needs == null || ds.needs.Count == 0), "no horses");
            var arch = U(s, 0, "archer", 10, 10); U(s, 1, "warrior", 12, 10);
            T(s, 10, 10).terrain = "desert";
            True(!canSeeUnit(s, 1, arch), "unseen in desert from 2 tiles");
            T(s, 10, 10).terrain = "grassland";
            True(canSeeUnit(s, 1, arch), "seen on grass");
        });

        // ---------- Rimeborn ----------
        Test("rimeborn: giants are stronger and dearer, in melee and spear only", () =>
        {
            Eq((unitDefFor("rimeborn", "warrior").strength, unitDefFor("rimeborn", "warrior").cost), (30.0, 44.0), "the Rimehand (a tenth dearer)");
            Eq(unitDefFor("rimeborn", "swordsman").strength, UNITS["swordsman"].strength + 6, "a swordsman");
            Eq(unitDefFor("rimeborn", "spearman").strength, UNITS["spearman"].strength + 6, "a spearman");
            Eq(unitDefFor("rimeborn", "archer").strength, UNITS["archer"].strength, "an archer is not a giant");
            Eq(unitDefFor("rimeborn", "warlord").strength, UNITS["warlord"].strength, "nor is a hero");
            var sh = unitDefFor("rimeborn", "catapult");
            Eq((sh.name, sh.tech), ("Stonehurler", (string?)"bronze"), "their catapult comes with Bronze working");
        });
        Test("rimeborn: they work tundra and glacier and walk on glacier", () =>
        {
            var s = World(new[] { "rimeborn", "humans" });
            var t = tileYield(s, 0, new Tile { terrain = "tundra" }); Eq((t["food"], t["production"]), (2.0, 1.0), "tundra");
            var g = tileYield(s, 0, new Tile { terrain = "glacier" }); Eq((g["food"], g["production"]), (1.0, 2.0), "glacier");
            var w = U(s, 0, "warrior", 5, 5); T(s, 6, 5).terrain = "glacier";
            Eq(stepCost(s, w, unitDef(s, w), idx(s, 5, 5), idx(s, 6, 5))!.cost, 2.0, "glacier costs 2");
        });
        Test("rimeborn: the Stonehurler hits cities harder, and a Frostwall slows the enemies at its foot", () =>
        {
            var s = World(new[] { "rimeborn", "humans" });
            var c = C(s, 1, 10, 10, 3);
            var sh = U(s, 0, "catapult", 12, 10);
            True(previewCityAttack(s, sh, c).attLines.Any((l) => l.Item1 == "Against a city" && l.Item2 == 10), "+10 against a city");
            var fort = C(s, 0, 20, 10, 3); fort.buildings.Add("walls");
            var foe = U(s, 1, "warrior", 21, 10); var far = U(s, 1, "warrior", 24, 10);
            applyAction(s, new Act { type = "endTurn" });
            Eq((foe.moves, far.moves), (1.0, 2.0), "one move less beside the Frostwall");
        });

        // ---------- Barrowed ----------
        Test("barrowed: cities grow on less food", () =>
        {
            var s = World(new[] { "barrowed", "humans" });
            var c = C(s, 0, 8, 8, 4); var h = C(s, 1, 18, 8, 4);
            Eq(growthNeeded(s, c), (int)Math.Ceiling(growthNeeded(c) * 0.75), "a quarter less food");
            Eq(growthNeeded(s, h), growthNeeded(h), "others as before");
        });
        Test("barrowed: a fallen soldier feeds its city, and an enemy falling beside them feeds their mana", () =>
        {
            var s = World(new[] { "barrowed", "humans" });
            var c = C(s, 0, 4, 4, 3); C(s, 1, 24, 18, 3);
            c.queue.Clear(); c.queue.Add(new QueueItem { kind = "building", id = "granary" });
            var mine = U(s, 0, "spearman", 10, 10); mine.hp = 1;
            var foe = U(s, 1, "swordsman", 11, 10);
            fightUnit(s, foe, mine);
            Eq(c.progress.Get("building:granary", 0), Math.Floor(unitDefFor("barrowed", "spearman").cost / 3), "a third of its cost");
            var near = U(s, 0, "warrior", 15, 15); var enemy = U(s, 1, "warrior", 16, 15); enemy.hp = 1;
            var other = U(s, 0, "warrior", 17, 15);
            double mana = s.players[0].mana;
            fightUnit(s, other, enemy);
            Eq(s.players[0].mana - mana, Math.Floor(UNITS["warrior"].cost / 10), "a tenth of the enemy's cost");
        });
        Test("barrowed: a Bonecaller raises a Risen beside where an enemy falls, once a turn, never on the tile itself", () =>
        {
            var s = World(new[] { "barrowed", "humans" });
            C(s, 0, 4, 4, 3); C(s, 1, 24, 18, 3);
            var caller = U(s, 0, "warlock", 10, 10);
            var att = U(s, 0, "swordsman", 12, 10);
            var foe = U(s, 1, "warrior", 11, 10); foe.hp = 1;
            fightUnit(s, att, foe);
            var risen = s.units.Where((u) => u.owner == 0 && u.type == "warrior").ToList();
            Eq(risen.Count, 1, "a Risen");
            Eq(unitDef(s, risen[0]).name, "Risen", "of the Barrowed");
            True(!(att.x == risen[0].x && att.y == risen[0].y), "not where the attacker stands");
            var foe2 = U(s, 1, "warrior", 9, 10); foe2.hp = 1; att.attacksLeft = 1;
            var att2 = U(s, 0, "swordsman", 8, 10);
            fightUnit(s, att2, foe2);
            Eq(s.units.Count((u) => u.owner == 0 && u.type == "warrior"), 1, "only once a turn");
        });
        Test("gorrakh: every foe they slay, raiders included, gives a quarter of its cost in lore and in culture; no one else gains", () =>
        {
            var s = World(new[] { "orcs", "humans" });
            var raider = U(s, NEUTRAL, "warrior", 10, 10); raider.roams = "raider";
            double lore = s.players[0].lore, culture = s.players[0].culture, hl = s.players[1].lore;
            unitSlain(s, raider, 0);
            double worth = Math.Max(SPOILS_MIN, Math.Round(unitDef(s, raider).cost * SPOILS_SHARE));
            True(worth >= 5, "worth something");
            Eq((s.players[0].lore - lore, s.players[0].culture - culture), (worth, worth), "a raider slain by the Gorrakh");
            var foe = U(s, 0, "warrior", 12, 10);
            unitSlain(s, foe, 1);
            Eq(s.players[1].lore, hl, "the Ardeni gain nothing");
        });
        Test("drakkull: a city near a mountain makes +1 production, and one beside a mountain +1 gold", () =>
        {
            var s = World(new[] { "drakkull", "humans" });
            var c = C(s, 0, 8, 8, 3);
            double before = cityYields(s, c).total["gold"];
            T(s, 10, 8).terrain = "mountain";
            Eq(cityYields(s, c).lines["production"].Any(l => l.label == "Mountain roost"), true, "the roost, 2 tiles away");
            Eq(cityYields(s, c).lines["gold"].Any(l => l.label == "Dragon hoard"), false, "no hoard 2 tiles away");
            T(s, 9, 8).terrain = "mountain";
            Eq(cityYields(s, c).lines["gold"].Any(l => l.label == "Dragon hoard"), true, "the hoard beside a mountain");
            True(cityYields(s, c).total["gold"] >= before + 1, "+1 gold");
        });
        Test("ardeni: each quarter gives +1 housing, to no one else", () =>
        {
            var s = World(new[] { "humans", "elves" });
            var c = C(s, 0, 8, 8, 4); var e = C(s, 1, 20, 8, 4);
            double before = housing(s, c).total, other = housing(s, e).total;
            foreach (var (city, x) in new[] { (c, 9), (e, 21) }) { T(s, x, 8).quarter = "market"; city.quarters.Add(new CityQuarter { type = "market", x = x, y = 8 }); }
            Eq(housing(s, c).total, before + 1, "an Ardeni city");
            Eq(housing(s, e).total, other, "anyone else's");
        });
        Test("barrowed: they heal only at home, on their moorland (marsh or tundra) or beside a Mage", () =>
        {
            var s = World(new[] { "barrowed", "humans" });
            C(s, 0, 4, 4, 3);
            var u = U(s, 0, "warrior", 15, 15); u.hp = 50;
            Eq(unitHealing(s, u).amount, 0.0, "abroad");
            T(s, 15, 15).feature = "marsh";
            True(unitHealing(s, u).amount > 0, "on marsh");
            T(s, 15, 15).feature = null; T(s, 15, 15).terrain = "tundra";
            True(unitHealing(s, u).amount > 0, "on tundra");
            T(s, 15, 15).terrain = "grassland"; U(s, 0, "mage", 16, 15);
            True(unitHealing(s, u).amount > 0, "beside a Mage");
            var home = U(s, 0, "warrior", 5, 4); home.hp = 50;
            True(unitHealing(s, home).amount > 0, "at home");
        });
        Test("barrowed: marsh and tundra give them +1 production; their cities are never blighted", () =>
        {
            var s = World(new[] { "barrowed", "humans" });
            var c = C(s, 0, 8, 8, 3); var h = C(s, 1, 20, 8, 3);
            var m = tileYield(s, 0, new Tile { terrain = "grassland", feature = "marsh" }); var hm = tileYield(s, 1, new Tile { terrain = "grassland", feature = "marsh" });
            Eq((m["production"] - hm["production"], m["mana"] - hm["mana"]), (1.0, 0.0), "marsh");
            var t = tileYield(s, 0, new Tile { terrain = "tundra" }); var ht = tileYield(s, 1, new Tile { terrain = "tundra" });
            Eq((t["production"] - ht["production"], t["mana"] - ht["mana"]), (1.0, 0.0), "tundra");
            Eq(blightCity(s, c, "by a test"), false, "a Barrowed city cannot be blighted");
            Eq(blightCity(s, h, "by a test"), true, "anyone else's can");
            Eq(jobBlock(s, 0, idx(s, 9, 8), "blight"), "Unknown improvement", "no builder sours the land any more");
        });

        // ---------- starts ----------
        Test("new races: each starts on its own ground, on continents and on islands", () =>
        {
            foreach (var map in new[] { "continent", "islands" })
            for (int seed = 1; seed <= 10; seed++)
            {
                var races = new List<string> { "seaelves", "ashari", "rimeborn", "barrowed" };
                var s = createGame(new GameConfig { seed = seed * 7, size = "small", map = map, players = races.Select((r) => new PlayerConfig { race = r, ai = true }).ToList() });
                foreach (var u in s.units.Where((x) => x.type == "settler"))
                {
                    string race = s.players[u.owner].race; int i = idx(s, u.x, u.y);
                    var near = within(s, u.x, u.y, 2).Where((k) => k != i).Select((k) => s.tiles[k]).ToList();
                    if (race == "seaelves") True(neighbors(s, i).Any((n) => isWater(s.tiles[n])), $"{map} seed {seed}: the Nerethi on the shore");
                    if (race == "ashari") True(near.Count((t) => t.terrain == "desert") >= 3 && near.Any((t) => t.feature == "oasis"), $"{map} seed {seed}: the Ashari by desert and an oasis");
                    if (race == "rimeborn") True(near.Count((t) => t.terrain == "tundra") >= 3, $"{map} seed {seed}: the Rimeborn by tundra");
                }
            }
        });
    }
}
