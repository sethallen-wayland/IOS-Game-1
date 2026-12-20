// Rule checks for the second step of the roster: the schools' casters, the new spells, and each race's special unit.
using Meridian.Core;
using static Meridian.Core.Engine;

public static partial class Checks
{
    static void Specials()
    {
        Test("casters: a Cleric heals beside it, a Seer sees what hides, a Warlock's wound does not heal, a Pyromancer's blast spreads", () =>
        {
            var s = World(); var w = U(s, 0, "warrior", 10, 10); w.hp = 50;
            double plain = unitHealing(s, w).amount;
            U(s, 0, "cleric", 11, 10);
            Eq(unitHealing(s, w).amount, plain + 15, "beside a Cleric");
            var hid = U(s, 1, "scout", 15, 10); hid.veiled = 99;
            foreach (var p in s.players) for (int i = 0; i < p.explored.Count; i++) p.explored[i] = 1;
            var seer = U(s, 0, "seer", 17, 10);
            True(canSeeUnit(s, 0, hid), "a Seer two tiles off sees the veiled scout");
            var wl = U(s, 0, "warlock", 10, 14); var e = U(s, 1, "warrior", 12, 14); e.hp = 100;
            applyAction(s, new Act { type = "attack", unit = wl.id, target = e.id });
            Eq(unitHealing(s, e).amount, 0.0, "the Warlock's mark");
            var py = U(s, 0, "pyromancer", 10, 18); var t1 = U(s, 1, "warrior", 12, 18); var t2 = U(s, 1, "warrior", 13, 18);
            applyAction(s, new Act { type = "attack", unit = py.id, target = t1.id });
            Eq(t2.hp, 90.0, "10 to the one beside");
        });
        Test("spells: Bless, Curse and Drain; Kindle the Forge; Fireball; Reveal; Mirage", () =>
        {
            var s = World(); var c = C(s, 0, 10, 10); C(s, 1, 25, 20); var p = s.players[0]; p.mana = 999; p.stock["crystal"] = 9;
            Tech(s, 0, "rites", "enchanting", "arcana");
            foreach (var d in SPELLS) p.spells.Add(d.id);
            foreach (var q in s.players) for (int i = 0; i < q.explored.Count; i++) q.explored[i] = 1;
            var w = U(s, 0, "warrior", 12, 10); w.hp = 60;
            p.casts = 0; applyAction(s, new Act { type = "cast", spell = "bless", x = 12, y = 10 });
            Eq(w.hp, 75.0, "Bless heals 15");
            var e = U(s, 1, "warrior", 13, 10);
            True(previewAttack(s, w, e).attLines.Any((l) => l.Item1 == "Blessed" && l.Item2 == BLESS_STRENGTH), "and +5");
            p.casts = 0; applyAction(s, new Act { type = "cast", spell = "curse", x = 13, y = 10 });
            True(previewAttack(s, w, e).defLines.Any((l) => l.Item1 == "Cursed"), "a cursed foe");
            p.casts = 0; applyAction(s, new Act { type = "cast", spell = "drain", x = 13, y = 10 });
            Eq((e.hp, w.hp), (80.0, 95.0), "Drain: 20 from the foe to yours beside it");
            p.casts = 0; applyAction(s, new Act { type = "cast", spell = "kindle", x = 10, y = 10 });
            True(cityYields(s, c).lines["production"].Any((l) => l.label == "Kindled forge"), "a kindled forge");
            var f = U(s, 1, "warrior", 12, 12); var f2 = U(s, 1, "warrior", 13, 12);
            p.casts = 0; applyAction(s, new Act { type = "cast", spell = "fireball", x = 12, y = 12 });
            Eq((f.hp, f2.hp), (75.0, 90.0), "Fireball: 25 on the tile, 10 beside");
            p.casts = 0; applyAction(s, new Act { type = "cast", spell = "mirage", x = 9, y = 10 });
            var m = s.units.First((u) => u.type == "mirage");
            True(m.owner == 0 && canDo(s, new Act { type = "attack", unit = m.id, target = e.id }) != null, "a mirage that cannot fight");
        });
        Test("fliers: every race has its own (Aeries); they cross any land, archers shoot them down, and they never take a city", () =>
        {
            foreach (var r in RACE_LIST) True(RACES[r].units.ContainsKey("skyrider"), $"{r} has a flier");
            Eq(unitDefFor("dwarves", "skyrider").name, "Steam Gyrocopter", "named by race");
            var s = World(); var c = C(s, 1, 15, 10, 2); c.hp = 5; Tech(s, 0, "aeries");
            var f = U(s, 0, "skyrider", 14, 10); True(unitDef(s, f).flying, "it flies");
            var pv = previewCityAttack(s, f, c);
            Eq((pv.kills, pv.toDefender), (false, 4.0), "it leaves the city at 1");
            var a = U(s, 1, "archer", 12, 12);
            True(previewAttack(s, a, f).attLines.Any((l) => l.Item1 == "Against fliers" && l.Item2 == VS_FLIERS), "archers +7 against fliers");
        });
        Test("specials: one race's own, at most two at a time, each with its rule", () =>
        {
            var s = World(new[] { "rimeborn", "humans" }); var c = C(s, 0, 10, 10); Tech(s, 0, "barding", "riding", "bronze");
            Eq(itemBlock(s, c, new QueueItem { kind = "unit", id = "wartroll" }), "Only the Gorrakh", "another race's special");
            Eq(itemBlock(s, c, new QueueItem { kind = "unit", id = "warbear" }), null, "its own");
            U(s, 0, "warbear", 12, 10); U(s, 0, "warbear", 12, 11);
            Eq(itemBlock(s, c, new QueueItem { kind = "unit", id = "warbear" }), $"At most {SPECIAL_LIMIT} Warbears at a time", "two at most");
            var bear = s.units.First((u) => u.type == "warbear"); T(s, bear.x, bear.y).terrain = "tundra";
            var e = U(s, 1, "warrior", 13, 10);
            True(previewAttack(s, bear, e).attLines.Any((l) => l.Item1 == "In the cold" && l.Item2 == 5), "+5 in the cold");
            var t = World(new[] { "orcs", "elves" }); var troll = U(t, 0, "wartroll", 10, 10); troll.hp = 50;
            True(unitHealing(t, troll).amount >= 20 + 10, "a War Troll heals 20 more, even in the field");
            var b = World(new[] { "barrowed", "elves" }); var col = U(b, 0, "bonecolossus", 10, 10); col.kills = 7; var x = U(b, 1, "warrior", 11, 10);
            True(previewAttack(b, col, x).attLines.Any((l) => l.Item1 == "Its slain" && l.Item2 == 10), "a Colossus grows with its kills, to +10");
            var d = World(new[] { "darkelves", "elves" }); var sp = U(d, 0, "cavespider", 10, 10); var v = U(d, 1, "warrior", 11, 10); v.hp = 100;
            applyAction(d, new Act { type = "attack", unit = sp.id, target = v.id });
            if (d.units.Contains(v)) { True(v.webbed, "webbed"); d.current = 1; d.turn++; startTurn(d, 1); Eq(v.moves, 0, "it starts its turn with no moves"); }
            var el = World(new[] { "elves", "humans" }); C(el, 0, 5, 5); var tr = U(el, 0, "treant", 6, 5); T(el, 6, 5).feature = null; T(el, 6, 5).terrain = "grassland";
            el.turn = 2; startTurn(el, 0);
            Eq(T(el, 6, 5).feature, "forest", "a Treant at rest plants a forest");
        });
    }
}
public static partial class Checks
{
    static void NoticeKinds()
    {
        Test("notices: every notice of a played match has a kind, and the new ones are told", () =>
        {
            var races = Balance.RacesFor("small", 2);
            var all = new List<LogEntry>();
            Balance.Play(4321, "small", races, (st, a) => { foreach (var l in st.log) if (l.turn == st.turn) all.Add(l); });
            var kinds = all.Where((l) => l.kind != null).GroupBy((l) => l.kind!).ToDictionary((g) => g.Key, (g) => g.Count());
            var plain = all.Where((l) => l.kind == "news").Select((l) => l.text).Distinct().Take(12).ToList();
            if (Environment.GetEnvironmentVariable("SHOW_NEWS") != null) foreach (var t in plain) Console.WriteLine("   news: " + t);
            True(all.All((l) => l.kind != null), "every notice has a kind");
            True(plain.Count == 0, $"none left uncatalogued (e.g. {string.Join(" | ", plain.Take(3))})");
            foreach (var k in new[] { "growth", "research", "production", "diplomacy" }) True(kinds.ContainsKey(k), $"{k} notices are told");
        });
    }
}
