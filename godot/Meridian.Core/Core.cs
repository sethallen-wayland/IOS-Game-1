// Port of src/engine/core.ts
namespace Meridian.Core;

public static partial class Engine
{
    public static string? raceOf(State s, int owner) => owner == NEUTRAL ? null : s.players[owner].race;
    public static string? ruleOf(State s, int owner) => owner == NEUTRAL ? null : RACES[s.players[owner].race].rule;
    public static bool hasTech(State s, int owner, string tech) => owner != NEUTRAL && s.players[owner].techs.Contains(tech);
    public static bool atWar(State s, int a, int b) => s.wars.Any((w) => (w.a == a && w.b == b) || (w.a == b && w.b == a));
    /// True when units of these two owners may fight: the wild is hostile to all, players only when at war.
    public static bool hostile(State s, int a, int b) => a != b && (a == NEUTRAL || b == NEUTRAL || atWar(s, a, b));
    public static bool hasPolicy(State s, int owner, string id) => owner != NEUTRAL && s.players[owner].policies.Contains(id);
    public static bool hasGov(State s, int owner, string id) => owner != NEUTRAL && s.players[owner].government == id;
    public static City? wonderCity(State s, string id) => s.cities.FirstOrDefault((c) => c.wonders != null && c.wonders.Contains(id));
    public static bool hasWonder(State s, int owner, string id)
    {
        var c = wonderCity(s, id);
        return c != null && c.owner == owner;
    }
    public static UnitDef unitDef(State s, Unit u) => unitDefFor(raceOf(s, u.owner), u.type);
    public static bool isMilitary(UnitDef d) => d.cls != "civilian";
    public static Unit? unitById(State s, int id) => s.units.FirstOrDefault((u) => u.id == id);
    public static City? cityById(State s, int id) => s.cities.FirstOrDefault((c) => c.id == id);
    public static City? cityAtI(State s, int i) => s.cities.FirstOrDefault((c) => idx(s, c.x, c.y) == i);
    public static City? cityAt(State s, int x, int y) => cityAtI(s, idx(s, x, y));
    public static List<Unit> unitsAtI(State s, int i) => s.units.Where((u) => idx(s, u.x, u.y) == i && u.carrier == null).ToList();
    public static Unit? militaryAtI(State s, int i) => s.units.FirstOrDefault((u) => idx(s, u.x, u.y) == i && u.carrier == null && u.type != "settler" && u.type != "builder");
    public static Unit? civilianAtI(State s, int i) => s.units.FirstOrDefault((u) => idx(s, u.x, u.y) == i && u.carrier == null && (u.type == "settler" || u.type == "builder"));

    // ---------- ships and what they carry ----------
    /// True for a unit carried aboard a ship.
    public static bool aboard(Unit u) => u.carrier != null;
    /// The units aboard a ship, in the order they were made.
    public static List<Unit> cargoOf(State s, Unit ship) { var o = new List<Unit>(); foreach (var u in s.units) if (u.carrier == ship.id) o.Add(u); return o; }
    public static int cargoCount(State s, Unit ship) { int n = 0; foreach (var u in s.units) if (u.carrier == ship.id) n++; return n; }
    public static int capacityOf(State s, Unit ship) => unitDef(s, ship).capacity;
    /// The ship a unit is aboard, or null.
    public static Unit? carrierOf(State s, Unit u) => u.carrier == null ? null : unitById(s, u.carrier.Value);
    /// True if this land unit could go aboard this ship (leaving distance and moves aside).
    public static bool canBoard(State s, Unit u, Unit? ship)
    {
        if (ship == null || ship == u || ship.owner != u.owner || u.owner == NEUTRAL || ship.carrier != null) return false;
        var sd = unitDef(s, ship);
        if (sd.cls != "naval" || sd.capacity <= 0) return false;
        var d = unitDef(s, u);
        if (d.cls == "naval" || d.flying || !string.IsNullOrEmpty(u.roams)) return false;
        return cargoCount(s, ship) < sd.capacity;
    }
    /// Moves a ship's cargo to the ship's tile, where the cargo also looks around.
    public static void carryCargo(State s, Unit ship)
    {
        foreach (var c in s.units)
        {
            if (c.carrier != ship.id) continue;
            c.x = ship.x; c.y = ship.y; c.embarked = false;
            if (c.owner != NEUTRAL) markExplored(s, c.owner, c.x, c.y, unitSight(s, c));
        }
    }

    /// Brings a match saved by an older version up to this one. Returns false if it is too old to be read.
    public static bool migrate(State s)
    {
        if (s.version == STATE_VERSION) return true;
        // version 9 added ships that carry units (Unit.carrier, absent and so null in older saves). A unit left on the ocean
        // by itself stays where it is until it moves: it may move off the ocean, not further onto it.
        if (s.version == 8) { s.version = 9; foreach (var u in s.units) u.dest = null; }
        // version 10 added biomes (Tile.volcano, the new terrains and features, Dark.blighted). An older map simply has none.
        if (s.version == 9) s.version = 10;
        // version 11 made walls a layer of their own (City.walls). An older save kept them as city health over 200.
        if (s.version == 10)
        {
            s.version = 11;
            foreach (var c in s.cities)
            {
                c.walls = c.buildings.Contains("walls") ? Math.Clamp(c.hp - 200, 0, WALL_HP) : 0;
                c.hp = Math.Min(c.hp, 200);
            }
        }
        // version 12 brought traditions, and made governments slots for policy cards. A realm keeps its government and the
        // cards it had, with the traditions (and those before them) that open them; cards that do not fit are put away.
        if (s.version == 11)
        {
            s.version = 12;
            foreach (var p in s.players)
            {
                if (p.id == NEUTRAL) continue;
                p.traditions ??= new(); p.tradPath ??= new(); p.legacies ??= new();
                var want = p.policies.Where((x) => POLICY_BY_ID.ContainsKey(x)).Select((x) => POLICY_BY_ID[x].tradition!).ToList();
                if (string.IsNullOrEmpty(p.government)) p.government = "chiefdom";
                else if (GOVERNMENT_BY_ID[p.government].tradition is string gt) want.Add(gt);
                void grant(string t) { if (p.traditions.Contains(t)) return; foreach (var r in TRADITIONS[t].requires) grant(r); p.traditions.Add(t); }
                foreach (var t in want) grant(t);
                var had = p.policies.Where((x) => POLICY_BY_ID.ContainsKey(x)).ToList();
                p.policies = new();
                var slots = slotsOf(s, p.id);
                foreach (var x in had) if (cardsFit(slots, p.policies.Append(x))) p.policies.Add(x);
            }
        }
        // version 13 brought boosts (Player.boosts) and The Wheel. A realm that could build roads keeps that.
        if (s.version == 12)
        {
            s.version = 13;
            foreach (var p in s.players)
            {
                p.boosts ??= new();
                if (RACE_BOOST.TryGetValue(p.race, out var rb) && !p.techs.Contains(rb)) p.boosts.Add(rb);
                if (p.techs.Contains("engineering") && !p.techs.Contains("wheel")) p.techs.Add("wheel");
            }
        }
        // version 14 reworked trade: routes have paths (laid out now) and cities hold trading posts (none yet).
        if (s.version == 13)
        {
            s.version = 14;
            foreach (var c in s.cities) c.posts ??= new();
            foreach (var r in s.routes) { var a = cityById(s, r.from); var b = cityById(s, r.to); r.path = a != null && b != null ? routePath(s, a, b) : new(); }
        }
        // version 15 brought promotion trees (old promotions keep their ids) and corps (Unit.corps, 0 in an older save).
        if (s.version == 14) s.version = 15;
        // version 16 brought casus belli, alliances, emergencies and the city-states' own bonuses.
        if (s.version == 15)
        {
            s.version = 16;
            s.alliances ??= new(); s.emergencies ??= new();
            foreach (var c in s.cities) if (c.state != null && string.IsNullOrEmpty(c.state.bonus)) c.state.bonus = stateBonus(c);
        }
        // version 19 brought blessings, curses, webs and kills on units, kindled forges and Reveal: none yet in an older save.
        // (it is read below, after version 18 is reached)
        // version 17 brought momentum and golden and lean ages, since taken out again.
        if (s.version == 16) s.version = 17;
        // version 18 put wonders on tiles of their own (Tile.wonder), one to a city. Wonders already raised are given a tile each
        // where one is free (a city that holds several keeps them), and wonders in a queue take one as they are finished.
        if (s.version == 17)
        {
            s.version = 18;
            foreach (var c in s.cities)
                foreach (var id in c.wonders ?? new List<string>())
                    if (c.owner != NEUTRAL && bestWonderSpot(s, c, id) is int wi) s.tiles[wi].wonder = id;
        }
        if (s.version == 18) s.version = 19;
        // version 20 gave notices their kinds and realms a list of those they have met (filled now, so nobody is told again).
        if (s.version == 19)
        {
            s.version = 20;
            foreach (var p in s.players) { p.metRealms = s.players.Where((o) => o.id != p.id && seenCityMet(s, p.id, o.id)).Select((o) => o.id).ToList(); }
            foreach (var l in s.log) l.kind ??= noticeKind(l.text);
        }
        // version 21 took blightmoor off the map (blight now falls on cities): any left becomes bare ground.
        if (s.version == 20)
        {
            s.version = 21;
            foreach (var t in s.tiles) if (t.feature == "blightmoor") t.feature = null;
        }
        // version 22 made meeting a realm a matter of contact (units, land or cities in sight, war), kept in metRealms on both
        // sides, and keeps which realms each has been introduced to (greeted). Those already met count as greeted; anyone met by
        // the old rule but not yet told is met now and told.
        if (s.version == 21)
        {
            s.version = 22;
            foreach (var p in s.players) { p.metRealms ??= new(); p.metOn ??= new(); p.greeted = p.metRealms.ToList(); }
            contactRound(s);
        }
        // version 23 brought denouncements, envoys at other courts, gold paid each turn under deals, and whole deals waiting for
        // an answer (Deal.terms). An older match has none of them.
        if (s.version == 22)
        {
            s.version = 23;
            s.denounces ??= new(); s.embassies ??= new(); s.payments ??= new();
        }
        // version 24 brought sieges and the fate of captured cities (City.fateFor, takenFrom, siege, siegeBy): an older match has
        // none under way.
        if (s.version == 23) s.version = 24;
        // version 25 is the wizard realm: Circles of Power in place of the tech tree, and shaped land. An older match's realms
        // stand at the highest tier they had reached half of, and know everything up to it.
        if (s.version == 24)
        {
            s.version = 25;
            foreach (var p in s.players)
            {
                int k = 1;
                for (int tier = 2; tier <= CIRCLE_MAX; tier++)
                {
                    var all = TECH_LIST.Where((t) => t.tier == tier).ToList();
                    if (all.Count((t) => p.techs.Contains(t.id)) * 2 >= all.Count) k = tier;
                }
                grantCircle(s, p.id, k);
                p.research = null; p.path.Clear();
            }
        }
        // version 26 cut traditions, governments and policy cards, and made the age of the world follow the Circles. A realm
        // of an older match keeps its race's school as its path.
        if (s.version == 25)
        {
            s.version = 26;
            foreach (var p in s.players)
            {
                p.traditions.Clear(); p.tradition = null; p.tradPath.Clear(); p.policies.Clear(); p.government = "chiefdom"; p.turmoilUntil = null;
                p.school ??= AFFINITY.Get(p.race, "life");
            }
            s.worldAge = age(s);
        }
        return s.version == STATE_VERSION;
    }
    public static bool isCivilian(Unit u) => u.type == "settler" || u.type == "builder";

    /// Player who owns the borders a tile lies in, or null.
    public static int? tileOwner(State s, Tile t)
    {
        return t.city == null ? null : cityById(s, t.city.Value)?.owner;
    }
    public static int ageLength(State s) => Math.Max(1, (int)Math.Floor(s.maxTurns / 5.0));
    /// The age of the world: it moves on when the first realm rises to each new Circle (the Second Circle brings the second age).
    public static int age(State s) => Math.Clamp(s.players.Where((p) => p.alive).Select((p) => p.circle).DefaultIfEmpty(1).Max() - 1, 0, 4);
    public static bool isWater(Tile t) => t.terrain == "coast" || t.terrain == "ocean" || t.terrain == "packice";
    public static bool isLand(Tile t) => !isWater(t);
    public static bool isOpenLand(Tile t) => !isWater(t) && t.terrain != "mountain" && t.terrain != "glacier";
    /// Forest and jungle: woodland for lumber, hiding and the Elves' rule.
    public static bool isWoods(Tile t) => t.feature == "forest" || t.feature == "jungle";
    /// Ground that slows a march and shelters a defender.
    public static bool isRough(Tile t) => t.hills || t.feature == "forest" || t.feature == "jungle" || t.feature == "marsh";

    public static bool resourceVisible(State s, int owner, Tile t)
    {
        if (string.IsNullOrEmpty(t.resource)) return false;
        RESOURCE_REVEAL.TryGetValue(t.resource, out var tech);
        return string.IsNullOrEmpty(tech) || hasTech(s, owner, tech);
    }

    public static void pushLog(State s, string text, int? x = null, int? y = null, int? player = null, bool alert = false, string? kind = null)
    {
        s.log.Add(new LogEntry { turn = s.turn, text = text, x = x, y = y, player = player, alert = alert, kind = kind ?? noticeKind(text) });
        if (s.log.Count > 240) Js.Splice(s.log, 0, s.log.Count - 240);
    }

    /// One notice for one or several places: "X is restless", or "3 cities are restless: X, Y, Z". Points at the first.
    public static void pushGroup(State s, int pid, IReadOnlyList<City> places, Func<string, string> one, Func<int, string, string> many, bool alert = false)
    {
        if (places.Count == 0 || pid == NEUTRAL) return;
        string text = places.Count == 1 ? one(places[0].name) : many(places.Count, string.Join(", ", places.Select((p) => p.name)));
        pushLog(s, text, places[0].x, places[0].y, pid, alert);
    }
    /// A notice that counts up when it happens again in the same turn, rather than repeating: `one` the first time, `many(n)` after.
    public static void pushCounted(State s, int pid, System.Text.RegularExpressions.Regex key, string one, Func<int, string> many, int? x = null, int? y = null)
    {
        if (pid == NEUTRAL) return;
        var e = s.log.FirstOrDefault((l) => l.turn == s.turn && l.player == pid && key.IsMatch(l.text));
        if (e == null) { pushLog(s, one, x, y, pid); return; }
        var m = System.Text.RegularExpressions.Regex.Match(e.text, "^([0-9]+)");
        int n = (m.Success ? int.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) : 1) + 1;
        e.text = many(n);
    }

    // ---------- promotions ----------
    public static int levelEarned(Unit u) => XP_LEVELS.Count((x) => u.xp >= x);
    public static bool promoOwed(Unit u) => u.promos.Count < levelEarned(u);
    /// The promotions a unit may choose from right now.
    public static List<PromoDef> promoChoices(State s, Unit u)
    {
        if (!promoOwed(u)) return new List<PromoDef>();
        if (!PROMOS.TryGetValue(unitDef(s, u).cls, out var set) || set == null) return new List<PromoDef>();
        // the next level of the tree: at level 2, what follows a promotion already taken
        int n = u.promos.Count;
        return set.Where((p) => p.tier == n + 1 && !u.promos.Contains(p.id) && (p.after == null || u.promos.Contains(p.after))).ToList();
    }
    public static double corpsStrength(Unit u) => u.corps == 2 ? ARMY_STRENGTH : u.corps == 1 ? CORPS_STRENGTH : 0;
    /// Why `u` may not join `into` to make a corps (Drill) or an army (Tactics), or null: two units of one type, side by side,
    /// the joiner with a move left and not itself a corps.
    public static string? mergeBlock(State s, Unit? u, Unit? into)
    {
        if (u == null || into == null || u == into || u.owner != into.owner) return "Choose a unit of yours to join";
        if (u.type != into.type) return "Only units of one type can join";
        var d = unitDef(s, u);
        if (isCivilian(u) || d.hero || d.cls == "naval") return "Only soldiers can form a corps";
        if (u.corps > 0) return "A corps cannot join another";
        if (into.corps >= 2) return "Already an army";
        if (into.corps == 1 && !hasTech(s, u.owner, "tactics")) return "Armies need Tactics";
        if (into.corps == 0 && !hasTech(s, u.owner, "drill")) return "Corps need Drill";
        if (u.carrier != null || into.carrier != null || u.embarked || into.embarked) return "Not at sea";
        if (dist(s, u.x, u.y, into.x, into.y) > 1) return "Must stand beside it";
        if (u.moves <= 0) return "No moves left";
        return null;
    }
    /// `u` joins `into`: one unit, stronger, with the better experience, their health shared and their upkeep both.
    public static void merge(State s, Unit u, Unit into)
    {
        into.corps++;
        into.hp = Math.Round((u.hp + into.hp) / 2);
        into.xp = Math.Max(u.xp, into.xp);
        if (u.promos.Count > into.promos.Count) into.promos = new List<string>(u.promos);
        into.fortified = 0;
        removeUnit(s, u);
        pushLog(s, $"{unitDef(s, into).name} {(into.corps == 2 ? "army" : "corps")} formed", into.x, into.y, into.owner);
    }
    public static bool promoSpecial(Unit u, string key) => u.promos.Any((id) => PROMO_BY_ID.TryGetValue(id, out var p) && p != null && p.special == key);
    public static double promoSum(Unit u, string key)
    {
        double n = 0;
        foreach (var id in u.promos) n += (PROMO_BY_ID.TryGetValue(id, out var p) && p != null ? p.Num(key) : null) ?? 0;
        if (u.items != null) foreach (var id in u.items) n += (ARTIFACT_BY_ID.TryGetValue(id, out var a) && a != null ? a.Num(key) : null) ?? 0;
        return n;
    }
    public static string cityName(State s, int owner)
    {
        var p = s.players[owner];
        IList<string> names = RACES[p.race].cities;
        int n = p.citiesFounded++;
        return n < names.Count ? names[n] : $"{names[n % names.Count]} {Js.Str(Math.Floor(n / (double)names.Count) + 1)}";
    }
    public static double cityMaxHp(City c) => 200;
    /// The most health a city's walls can have: WALL_HP with walls, 0 without.
    public static double wallMaxHp(City c) => c.buildings.Contains("walls") ? WALL_HP : 0;
    /// Walls' full health for their owner: more with Bastions.
    public static double wallMaxHp(State s, City c) => wallMaxHp(c) + (c.buildings.Contains("walls") && c.owner != NEUTRAL && hasTech(s, c.owner, "bastions") ? BASTION_WALLS : 0)
        + (c.buildings.Contains("walls") && c.owner != NEUTRAL && hasWonder(s, c.owner, "ironbastion") ? IRON_BASTION_WALLS : 0);
    /// How whole a city's walls are, 0 (broken) to 1 (whole), for the bar over its name plate; null where the city has no walls.
    public static double? wallShare(State s, City c)
    {
        double max = wallMaxHp(s, c);
        return max > 0 ? Math.Clamp(c.walls / max, 0, 1) : null;
    }
}
