// Port of src/engine/index.ts (createGame; the re-exports need nothing in C#)
namespace Meridian.Core;

public static partial class Engine
{
    public static State createGame(GameConfig config)
    {
        if (!MAP_SIZES.TryGetValue(config.size, out var cfg) || cfg == null) throw new GameError("Unknown map size");
        if (cfg.h % 2 != 0) throw new GameError("Map height must be even: the hex rows must keep their parity across the seam");
        if (config.players.Count < 2 || config.players.Count > cfg.players) throw new GameError($"This map takes 2 to {cfg.players} players");
        long seed = unchecked((uint)config.seed);
        var s = new State
        {
            version = STATE_VERSION, seed = seed, rng = seed, size = config.size, map = config.map is "islands" or "truestart" ? config.map : "continent", w = cfg.w, h = cfg.h, maxTurns = cfg.turns,
            tiles = new List<Tile>(), units = new List<Unit>(), cities = new List<City>(), players = new List<Player>(), current = 0, turn = 1, nextId = 1, over = false, winner = null, log = new List<LogEntry>(),
            dark = new Dark { dread = 0, band = 0, losses = 0 }, found = new List<string>(), wars = new List<War>(), truces = new List<Truce>(), offers = new List<Offer>(), routes = new List<Route>(), warned = new List<string>(),
        };
        if (config.tag != null) s.tag = config.tag;
        if (config.endless) s.endless = true;
        var map = generateMap(s, config.players.Select((p) => p.race).ToList());
        List<int> starts = map.starts, towns = map.towns;
        List<int> blank() => new List<int>(new int[cfg.w * cfg.h]);
        for (int id = 0; id < config.players.Count; id++)
        {
            var p = config.players[id];
            s.players.Add(new Player
            {
                id = id, race = p.race, ai = p.ai, difficulty = p.difficulty, gold = 50, lore = 0, mana = 0, research = null, path = new List<string>(), boosts = RACE_BOOST.ContainsKey(p.race) ? new List<string> { RACE_BOOST[p.race] } : new List<string>(),
                // the Nerethi know Sailing from the start
                techs = RACES[p.race].rule == "tidal" ? new List<string> { "sailing" } : new List<string>(),
                stock = new JsMap<double> { ["horses"] = 0, ["iron"] = 0, ["starmetal"] = 0, ["crystal"] = 0 }, owed = new JsMap<double> { ["horses"] = 0, ["iron"] = 0, ["starmetal"] = 0, ["crystal"] = 0 }, @short = new List<string>(), alive = true, bonusFame = 0, explored = blank(), citiesFounded = 0, foughtTurn = 0, fallen = new List<FallenHero>(), casts = 0, culture = 0, policies = new List<string>(), government = "chiefdom", govTurn = 0,
                spells = new List<string>(), study = null, studyPts = 0, cooldown = new JsMap<int>(), taint = 0, mood = config.players.Select((_) => 0).ToList(),
            });
        }
        for (int id = 0; id < starts.Count; id++)
        {
            int i = starts[id];
            makeUnit(s, id, "settler", i % s.w, i / s.w);
            makeUnit(s, id, "warrior", i % s.w, i / s.w);
        }
        foreach (int i in towns)
        {
            var c = foundCity(s, NEUTRAL, i % s.w, i / s.w);
            var g = makeUnit(s, NEUTRAL, "warrior", c.x, c.y);
            g.fortified = 2;
        }
        initStates(s);
        // every realm begins at the First Circle
        foreach (var p in s.players) grantCircle(s, p.id, 1);
        scatterSites(s, starts, towns);
        contactRound(s);
        return s;
    }
}
