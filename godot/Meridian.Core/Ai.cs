// Port of src/ai/ai.ts: the computer players.
using static Meridian.Core.Engine;

namespace Meridian.Core;

public static partial class Ai
{
    // ---------- per-turn working memory (never stored in the match) ----------
    private sealed class Memo
    {
        // key: `${s.seed}:${s.turn}:${s.current}:${s.tag ?? ''}`, held as its parts
        public long keySeed;
        public int keyTurn;
        public int keyCurrent;
        public string keyTag = "";
        /// Policy cards slotted or taken out this turn: none is moved twice, so a card whose worth shifts as it moves cannot
        /// go in and out for ever.
        public HashSet<string> cardsMoved = new();
        public uint rng;
        public HashSet<int> done = new();
        public HashSet<int> moved = new();
        public HashSet<int> cityDone = new();
        public List<(int id, string want)>? focus;
        public Dictionary<(int target, string walk, bool sea), short[]> fields = new();
        /// `target` is undefined in the TypeScript until `targetSet`.
        public bool targetSet;
        public City? target;
        public Dictionary<int, int> goals = new();
        /// Per player: where each of its explorers is headed this turn.
        public Dictionary<int, Dictionary<int, int>> exploreGoals = new();
        public Dictionary<int, int>? garrisons;
        public int guard;
        public bool bought;
        public bool spelled;
        public bool gifted;
        public Dictionary<int, double>? ops;
        public bool realmed;
        public (JsMap<double> inc, JsMap<double> draw)? supply;
        public Dictionary<int, Loyalty>? loyal;
        public LoyaltyCache? loyalCache;
        /// Settlers whose goal lies across the sea.
        public HashSet<int> overseas = new();
        /// Ferrying: which ship each waiting unit is to board, and the shore tile where it waits.
        public Dictionary<int, int>? riders;
        public Dictionary<int, int> pickup = new();
        /// Soldiers sent along with a settler bound over the sea, and where to.
        public Dictionary<int, int> escorts = new();
        /// Ships' steps to a tile (by target), and to the water off a goal's shore (by goal).
        public Dictionary<int, short[]> shipFields = new();
        public Dictionary<int, short[]> drops = new();
        /// Water the realm's ships can reach this turn (from its ships and its sea cities), or null when it has none.
        public bool reachSet;
        public bool[]? reach;
    }
    static Memo? memo = null;
    static readonly Dictionary<string, int> noSite = new();
    /// Per settler (siteKey:unit): the site over the sea it set out for, kept until it is founded or taken.
    static readonly Dictionary<string, int> seaSites = new();
    /// How much better than the best site at home a site over the sea must be, for the time and risk of the crossing.
    const double SEA_MARGIN = -4;
    public static void resetAiMemo() { memo = null; noSite.Clear(); wantFerry.Clear(); seaSites.Clear(); }

    /// Truthiness of a string (or of a `string | null` reason).
    static bool Tr(string? x) => !string.IsNullOrEmpty(x);
    static string siteKey(State s, int pid) => s.seed.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" + pid.ToString(System.Globalization.CultureInfo.InvariantCulture);

    static Memo getMemo(State s)
    {
        string tag = s.tag ?? "";
        if (memo == null || memo.keySeed != s.seed || memo.keyTurn != s.turn || memo.keyCurrent != s.current || memo.keyTag != tag)
        {
            // (s.seed ^ (s.turn * 2654435761) ^ (s.current * 97)) >>> 0
            uint rng = unchecked((uint)(unchecked((int)s.seed) ^ unchecked((int)(long)(s.turn * 2654435761.0)) ^ unchecked((int)(long)(s.current * 97.0))));
            memo = new Memo { keySeed = s.seed, keyTurn = s.turn, keyCurrent = s.current, keyTag = tag, rng = rng };
        }
        return memo;
    }
    static double aiRand(Memo m)
    {
        m.rng = unchecked(m.rng + 0x6d2b79f5u);
        int t = unchecked((int)m.rng);
        t = unchecked((t ^ (int)((uint)t >> 15)) * (t | 1));
        t ^= unchecked(t + (t ^ (int)((uint)t >> 7)) * (t | 61));
        return (uint)(t ^ (int)((uint)t >> 14)) / 4294967296.0;
    }
    /// Best candidate; Easy players pick loosely among the top three.
    static T? choose<T>(State s, Memo m, List<(double v, T x)> list) where T : class
    {
        if (list.Count == 0) return null;
        Js.Sort(list, (a, b) => b.v - a.v);
        if (s.players[s.current].difficulty == "easy") return list[(int)Math.Floor(aiRand(m) * Math.Min(3, list.Count))].x;
        return list[0].x;
    }

    // ---------- path distance ----------
    static string walkOf(State s, int pid) => ruleOf(s, pid) == "mountains" ? "dwarf" : ruleOf(s, pid) == "amphibious" ? "lizard" : ruleOf(s, pid) == "giants" ? "giant" : "land";
    /// Steps from every tile to `target` over ground this race can walk (with `sea`, and coastal water a land unit may embark on:
    /// never the ocean, which is crossed only aboard a ship); -1 where it cannot.
    static short[] field(State s, Memo m, int target, string walk, bool sea = false)
    {
        var key = (target, walk, sea);
        if (m.fields.TryGetValue(key, out var f)) return f;
        f = new short[s.w * s.h];
        Array.Fill(f, (short)-1);
        f[target] = 0;
        var frontier = new List<int> { target };
        while (frontier.Count > 0)
        {
            var next = new List<int>();
            foreach (int c in frontier) foreach (int n in neighbors(s, c))
            {
                if (f[n] >= 0) continue;
                var t = s.tiles[n];
                bool ok = isOpenLand(t) || (walk == "dwarf" && t.terrain == "mountain") || (walk == "lizard" && t.terrain == "coast") || (walk == "giant" && t.terrain == "glacier")
                    || (sea && isWater(t) && t.terrain != "ocean" && t.terrain != "packice");
                if (!ok) continue;
                f[n] = unchecked((short)(f[c] + 1)); next.Add(n);
            }
            frontier = next;
        }
        if (m.fields.Count > 60) m.fields.Clear();
        m.fields[key] = f;
        return f;
    }
    /// The reachable tile that brings a unit nearest a goal, or null if staying is best.
    static Act? stepToward(State s, Memo m, Unit u, int goal, Occupancy occ, double keep = 0)
    {
        var d = unitDef(s, u);
        int here = idx(s, u.x, u.y);
        int gx = goal % s.w, gy = goal / s.w;
        short[]? f = d.flying ? null : field(s, m, goal, walkOf(s, u.owner));
        // no way by land: take to the boats
        bool sea = f != null && (f[here] < 0 || u.embarked) && hasTech(s, u.owner, "sailing");
        if (sea) f = field(s, m, goal, walkOf(s, u.owner), true);
        double score(int i)
        {
            int raw = f != null ? f[i] : dist(s, i % s.w, i / s.w, gx, gy);
            if (raw < 0) return 9999;
            return Math.Abs(raw - keep);
        }
        int best = here; double bv = score(here);
        foreach (var kv in reachable(s, u, occ))
        {
            int i = kv.Key; double left = kv.Value;
            if (!d.flying && !sea && i != goal && isWater(s.tiles[i]) && !(walkOf(s, u.owner) == "lizard" && s.tiles[i].terrain == "coast")) continue;
            if (boards(s, occ, u, i)) continue;
            double v = score(i) - left * 0.01;
            if (v < bv - 1e-9) { bv = v; best = i; }
        }
        return best == here ? null : new Act { type = "move", unit = u.id, x = best % s.w, y = best / s.w };
    }

    // ---------- research ----------
    static readonly Dictionary<string, double> TECH_WEIGHT = new()
    {
        { "farming", 3.2 }, { "wheel", 1.2 }, { "carpentry", 1.4 }, { "mathematics", 1.6 }, { "herbalism", 1.6 }, { "coinage", 2.4 },
        { "stirrups", 1.6 }, { "barding", 1.8 }, { "horsearchery", 1.2 }, { "searaiding", 0.5 }, { "astronomy", 2.6 }, { "bastions", 1.8 },
        { "chivalry", 2.0 }, { "aeries", 1.8 }, { "thunderpowder", 2.0 }, { "deephulls", 0.4 }, { "logistics", 1.6 }, { "mining", 2.6 }, { "runes", 2.6 }, { "herding", 1.6 }, { "foraging", 1.6 }, { "woodcraft", 1.3 }, { "sailing", 0.8 }, { "rites", 1.5 },
        { "bronze", 3 }, { "archery", 3 }, { "masonry", 2.2 }, { "trade", 2.8 }, { "riding", 2.4 }, { "storytelling", 2.2 }, { "shipbuilding", 0.7 }, { "irrigation", 2.8 },
        { "ironworking", 3.4 }, { "engineering", 3 }, { "guilds", 3.2 }, { "scholarship", 3.6 }, { "enchanting", 1.8 }, { "drill", 1.6 }, { "cartography", 0.5 }, { "brewing", 2.8 },
        { "steel", 3.4 }, { "siegecraft", 2.4 }, { "crossbows", 3 }, { "banking", 3 }, { "academies", 3.6 }, { "starmetal", 2 }, { "navigation", 0.4 }, { "theatre", 2.2 },
        { "plate", 3 }, { "arcana", 2.2 }, { "foundries", 3 }, { "greathalls", 2.4 }, { "ballistics", 1.4 }, { "admiralty", 0.3 }, { "tactics", 2.4 }, { "loreofages", 3 },
    };
    /// A city on open water (more than a pond beside it), where ships could be built and put to use.
    static bool seaCity(State s, City c) { int n = 0; foreach (int i in within(s, c.x, c.y, 2)) if (isWater(s.tiles[i])) n++; return n >= 5; }
    static string? pickResearch(State s, Memo m)
    {
        var p = s.players[s.current];
        bool magic = p.race == "darkelves" || p.race == "drakkull";
        var cities = citiesOf(s, p.id);
        double seaShare = cities.Count == 0 ? 0 : (double)cities.Count((c) => seaCity(s, c)) / cities.Count;
        bool shipyards = cities.Any((c) => shipCity(s, c));
        // on an island world, or once its settlers or soldiers have waited for a ship, the sea is the only way on
        bool seafaring = s.map == "islands" || ferryWanted(s, p.id);
        var list = new List<(double v, string x)>();
        foreach (string id in availableTechs(s, p.id))
        {
            double w = TECH_WEIGHT.TryGetValue(id, out var tw) ? tw : 1;
            if (magic && (id == "rites" || id == "enchanting" || id == "arcana")) w += 2;
            if (p.race == "drakkull" && (id == "herding" || id == "riding")) w += 2.5;
            if (p.race == "orcs" && (id == "bronze" || id == "ironworking" || id == "riding")) w += 1;
            // the later races lean to what their own units and rules ask for
            if (p.race == "seaelves" && (id == "shipbuilding" || id == "cartography" || id == "navigation")) w += 1.5;
            if (p.race == "ashari" && (id == "trade" || id == "guilds")) w += 1.5;
            if (p.race == "rimeborn" && (id == "bronze" || id == "masonry")) w += 1.5;
            if (p.race == "barrowed" && (id == "rites" || id == "enchanting")) w += 1.5;
            // a realm on the sea learns to sail and build ships, and better ships once it has a coastal city to build them in
            if (seafaring)
            {
                if (id == "sailing" || id == "shipbuilding" || id == "cartography") w += 6;
                if (id == "navigation") w += 2;
            }
            else if (seaShare > 0)
            {
                if (id == "sailing" || id == "shipbuilding") w += 1.5 + 3 * seaShare;
                if (shipyards && (id == "cartography" || id == "navigation")) w += 1.5 + 1.5 * seaShare;
                if (shipyards && id == "admiralty") w += 1 + seaShare;
            }
            // a realm hemmed in on its shore, with land to settle or take across the sea, learns to build and sail ships
            if (ferryWanted(s, p.id) && (id == "sailing" || id == "shipbuilding" || id == "cartography")) w += 3;
            list.Add((w / Math.Pow(techCostFor(s, p.id, id), 0.75), id));
        }
        return choose(s, m, list);
    }

    // ---------- study ----------
    /// The school the race leans to first, as far as it is open; then the cheapest open spell, leaning to what the moment calls for.
    static string? pickStudy(State s, Memo m)
    {
        int pid = s.current; var p = s.players[pid];
        var open = openStudies(s, pid);
        if (open.Count == 0) return null;
        string lean = AFFINITY.Get(p.race, "");
        bool warring = s.wars.Any((w) => w.a == pid || w.b == pid);
        bool darkening = !s.dark.fallen && (s.dark.dread >= STUDY_DREAD_HIGH || mostTainted(s) == pid);
        // its own school first, unless that school is Shadow and the world is already dark enough
        var own = open.FirstOrDefault((d) => d.school == lean);
        if (own != null && !(own.school == "shadow" && own.dread > 0 && darkening)) return own.id;
        double weigh(SpellDef d) => (d.school == "life" && !s.dark.fallen && (s.dark.dread >= 50 || p.taint >= 10) ? 15 : 0) + (d.school == "flame" && warring ? 10 : 0)
            + (d.school == "shadow" && darkening ? -40 : 0);
        return choose(s, m, open.Select((d) => (v: weigh(d) - studyCost(s, pid, d.id), x: d.id)).ToList());
    }
    /// Dread at which a computer player turns away from studying and casting what feeds it.
    const double STUDY_DREAD_HIGH = 60;
    const double CAST_DREAD_HIGH = 70;
    /// What this player thinks of another, worked out once a turn.
    static double regard(State s, Memo m, int of)
    {
        m.ops ??= new Dictionary<int, double>();
        if (!m.ops.TryGetValue(of, out double v)) { v = opinion(s, s.current, of); m.ops[of] = v; }
        return v;
    }

    // ---------- cities ----------
    // a race's special leads its line (at most 2 are trained: itemBlock sees to that)
    static readonly string[] MELEE_LINE = { "warbear", "wartroll", "runegolem", "bonecolossus", "boghydra", "treant", "bannerguard", "cavespider", "champion", "swordsman", "warrior" };
    static readonly string[] RANGED_LINE = { "emberwyrmling", "crossbowman", "archer" };
    static readonly string[] ANTICAV_LINE = { "pikeman", "spearman" };
    static readonly string[] CAV_LINE = { "skyrider", "drakerider", "badgerriders", "paladin", "knight", "cataphract", "outrider", "horseman" };
    static readonly string[] SIEGE_LINE = { "bombard", "trebuchet", "catapult", "batteringram" };
    static readonly string[] ARCANE_LINE = { "djinn", "archmage", "pyromancer", "necromancer", "highpriest", "oracle", "mage", "warlock", "cleric", "seer" };
    static readonly string[] NAVAL_LINE = { "tideserpent", "manofwar", "ironprow", "warship", "longship", "galley" };

    /// Whether this player's stocks could keep one more unit of this type supplied: income covers the draw, or the store would last 20 turns.
    static bool sustains(State s, Memo m, int pid, string type)
    {
        var p = s.players[pid];
        var needs = unitDefFor(p.race, type).needs;
        if (needs == null) return true;
        m.supply ??= (stockIncome(s, pid), stockDraw(s, pid));
        var sup = m.supply.Value;
        foreach (var kv in needs)
        {
            string r = kv.Key; double n = kv.Value;
            if (n <= 0) continue;
            double draw = sup.draw[r] + 1;
            if (sup.inc[r] * SUPPLY_EVERY >= draw) continue;
            if ((p.stock[r] - n) * SUPPLY_EVERY < 20 * draw) return false;
        }
        return true;
    }
    static string? bestOf(State s, City c, string[] line, Memo? m = null)
    {
        foreach (string t in line) if (!Tr(itemBlock(s, c, new QueueItem { kind = "unit", id = t })) && (m == null || sustains(s, m, c.owner, t))) return t;
        return null;
    }
    /// What moves a city's loyalty this turn, worked out once a turn.
    static Loyalty loyaltyOf(State s, Memo m, City c)
    {
        m.loyal ??= new Dictionary<int, Loyalty>(); m.loyalCache ??= loyaltyCache();
        if (!m.loyal.TryGetValue(c.id, out var l)) { l = loyaltyLines(s, c, m.loyalCache); m.loyal[c.id] = l; }
        return l;
    }
    /// True when a city's loyalty is falling, or already low: it wants a garrison, a Plaza, a Tavern, more culture.
    static bool wavering(State s, Memo m, City c)
    {
        if (c.capital && c.loyalty >= 30) return false;
        return c.loyalty < 60 || loyaltyOf(s, m, c).total < 0;
    }
    static readonly Dictionary<string, double> QUARTER_WEIGHT = new() { { "academy", 5 }, { "market", 4 }, { "forge", 4.5 }, { "sanctum", 2 }, { "plaza", 3 }, { "garrison", 1.5 }, { "harbour", 2 } };

    static List<Unit> armyOf(State s, int pid)
    {
        var o = new List<Unit>();
        foreach (var u in s.units) if (u.owner == pid && !isCivilian(u)) o.Add(u);
        return o;
    }
    static List<Unit> enemiesNear(State s, int pid, int x, int y, int r)
    {
        var o = new List<Unit>();
        foreach (var u in s.units)
            if (hostile(s, u.owner, pid) && !isCivilian(u) && dist(s, u.x, u.y, x, y) <= r && !(u.owner == NEUTRAL && !Tr(u.roams))) o.Add(u);
        return o;
    }
    /// The player's cities, in order: s.cities.filter((c) => c.owner === pid).
    static List<City> citiesOf(State s, int pid)
    {
        var o = new List<City>();
        foreach (var c in s.cities) if (c.owner == pid) o.Add(c);
        return o;
    }
    /// mine.slice().sort(by distance to u)[0]: the first of the nearest cities (a stable sort keeps the earliest of equals).
    static City? nearestCity(State s, List<City> mine, Unit u)
    {
        City? best = null; int bd = 0;
        foreach (var c in mine)
        {
            int dd = dist(s, c.x, c.y, u.x, u.y);
            if (best == null || dd < bd) { best = c; bd = dd; }
        }
        return best;
    }
    /// An unknown size gives undefined in the TypeScript, and every `<` against it is false: 0 behaves the same here.
    /// How many cities a realm means to hold. On an island world the home island fills first and the rest lie over the sea, worth a few more.
    static int cityTarget(State s) => (s.size switch { "duel" => 5, "small" => 6, "standard" => 7, "large" => 8, _ => 0 }) + (s.map == "islands" ? 2 : 0);

    /// Dread at which a computer player keeps one soldier more, before the Citadel has even risen.
    const double AI_DREAD_GUARD = 40;
    static QueueItem? chooseBuild(State s, Memo m, City c)
    {
        int pid = c.owner; var p = s.players[pid];
        var mine = citiesOf(s, pid);
        var army = armyOf(s, pid);
        int queued(Func<QueueItem, bool> f)
        {
            int n = 0;
            foreach (var x in mine) foreach (var q in x.queue) if (f(q)) n++;
            return n;
        }
        int count(string t)
        {
            int n = 0;
            foreach (var u in s.units) if (u.owner == pid && u.type == t) n++;
            return n + queued((q) => q.kind == "unit" && q.id == t);
        }
        bool threatened = enemiesNear(s, pid, c.x, c.y, 3).Count > 0;
        bool ok(QueueItem item) => !Tr(itemBlock(s, c, item));
        QueueItem? unit(string? t) => Tr(t) && ok(new QueueItem { kind = "unit", id = t! }) ? new QueueItem { kind = "unit", id = t! } : null;
        var inc = income(s, pid);
        int a = age(s);
        int soldiers = army.Count + queued((q) => q.kind == "unit" && unitDefFor(p.race, q.id).cls != "civilian");
        bool shaky = wavering(s, m, c);

        // 1. someone to hold the walls
        if (soldiers < mine.Count || (threatened && soldiers < mine.Count + 2)) return unit(bestOf(s, c, RANGED_LINE, m)) ?? unit(bestOf(s, c, MELEE_LINE, m)) ?? unit(bestOf(s, c, ANTICAV_LINE, m));
        if (threatened && ok(new QueueItem { kind = "building", id = "walls" })) return new QueueItem { kind = "building", id = "walls" };
        if (a == 0 && s.turn < 45 && count("scout") < 1 && mine.Count <= 2) return unit("scout");
        // 2. spread
        string key = siteKey(s, pid);
        if (mine.Count < cityTarget(s) && c.size >= 2 && count("settler") < (p.difficulty == "hard" ? 2 : 1) && (noSite.TryGetValue(key, out var ns) ? ns : 0) < s.turn && soldiers >= mine.Count)
            return unit("settler");
        // 3. work the land
        if (count("builder") < Math.Ceiling(mine.Count / 2.0) && builderGoal(s, pid, c) >= 0) return unit("builder");
        // 4. a quarter when the city is big enough
        int queuedQuarters = 0;
        foreach (var q in c.queue) if (q.kind == "quarter") queuedQuarters++;
        // the Ardeni may hold a quarter for every 2 people: past their first, they raise one only while the city still grows,
        // and see to their granary first, so the quarters do not starve the city of growth
        bool roomToGrow = true;
        if (ruleOf(s, pid) == "quarters" && c.quarters.Count + queuedQuarters >= 1)
        {
            var granary = new QueueItem { kind = "building", id = "granary" };
            if (!c.buildings.Contains("granary") && ok(granary) && !c.queue.Any((q) => q.kind == "building" && q.id == "granary")) return granary;
            double surplus = cityYields(s, c).total["food"] - 2 * c.size;
            roomToGrow = surplus >= ARDENI_QUARTER_FOOD && c.size < housing(s, c).total;
        }
        if (roomToGrow && c.quarters.Count + queuedQuarters < quarterLimit(s, c))
        {
            var qlist = new List<(double v, QueueItem x)>();
            foreach (string type in QUARTER_LIST)
            {
                var probe = new QueueItem { kind = "quarter", id = type, x = 0, y = 0 };
                var spots = quarterSpots(s, c, type);
                if (spots.Count == 0) continue;
                double w = QUARTER_WEIGHT[type];
                if (type == "sanctum") w += p.race == "darkelves" ? 4 : p.race == "drakkull" ? 2 : 0;
                if (type == "market" && inc.gold < 5) w += 5;
                if (type == "garrison" && p.race == "orcs") w += 2;
                // a city on open water wants a harbour for its trade and food, the first of the realm most of all
                // (ships need none on the coast, so a harbour is no longer the way to a ferry)
                if (type == "harbour" && seaCity(s, c)) w += mine.Any((x) => activeQuarter(x, "harbour")) ? 2 : 4;
                // on an island world, or one whose only way to build ships is a harbour, the first is wanted in any city with room
                else if (type == "harbour" && (s.map == "islands" || !mine.Any((x) => shipCity(s, x)))) w += mine.Any((x) => activeQuarter(x, "harbour") || x.queue.Any((q) => q.kind == "quarter" && q.id == "harbour")) ? 1 : s.map == "islands" ? 4 : ferryWanted(s, pid) ? 8 : 0;
                // a Plaza steadies a city whose loyalty is slipping
                if (type == "plaza" && shaky) w += 6;
                int bi = spots[0]; double bv = -1;
                foreach (int i in spots)
                {
                    var t = s.tiles[i];
                    var ty = tileYield(s, pid, t);
                    double v = adjacency(s, c, type, i) * 2 - (ty["food"] + ty["production"]) * 0.3 + (ruleOf(s, pid) == "forest" && isWoods(t) ? 1.5 : 0);
                    // what the quarter does for the land around it, and the land for it
                    if (type == "garrison") v += garrisonAdjacency(s, i) * 0.4;
                    if (type == "forge" || type == "garrison") foreach (int n in neighbors(s, i))
                    {
                        string? k = s.tiles[n].improvement;
                        if (tileOwner(s, s.tiles[n]) == pid && (type == "forge" ? k == "mine" || k == "quarry" : k == "pasture")) v += 1;
                    }
                    if (v > bv) { bv = v; bi = i; }
                }
                probe.x = bi % s.w; probe.y = bi / s.w;
                if (ok(probe)) qlist.Add((w + bv, probe));
            }
            var qq = choose(s, m, qlist);
            if (qq != null) return qq;
        }
        CityQuarter? repair = null;
        foreach (var q in c.quarters) if (q.pillaged) { repair = q; break; }
        if (repair != null && ok(new QueueItem { kind = "repair", id = repair.type })) return new QueueItem { kind = "repair", id = repair.type };
        // 5. buildings by value for cost
        var y = cityYields(s, c);
        bool pressed = shaky && loyaltyOf(s, m, c).pressure.Count > 0;
        bool crowded = c.size >= housing(s, c).total - 1;
        var list = new List<(double v, QueueItem x)>();
        foreach (var b in BUILDING_LIST)
        {
            var item = new QueueItem { kind = "building", id = b.id };
            if (!ok(item)) continue;
            var d = buildingDefFor(p.race, b.id);
            double v = 0;
            var yl = d.yields;
            double ylGold = yl != null ? yl.Get("gold", 0) : 0;
            if (yl != null)
                v += yl.Get("food", 0) * 3 + yl.Get("production", 0) * 3.5 + ylGold * 2.5 + yl.Get("lore", 0) * 3.5 + yl.Get("culture", 0) * 1.5 + yl.Get("mana", 0) * (p.race == "darkelves" ? 3 : 1.2);
            if (d.housing is double dh && dh != 0) v += crowded ? dh * 4 : dh * 0.5;
            if (d.contentment is double dc && dc != 0) v += ruleOf(s, pid) == "restless" ? dc : y.content.balance < 0 ? dc * 8 : shaky ? dc * 6 : dc;
            // culture answers a rival's culture pressing on the city
            if (pressed && yl != null && yl.Get("culture", 0) != 0) v += yl.Get("culture", 0) * 3;
            if (b.id == "walls") v += threatened ? 20 : a >= 1 ? 3 : 0.5;
            if (b.id == "barracks") v += p.race == "drakkull" ? 5 : 2;
            if (b.id == "apothecary") v += s.wars.Any((w) => w.a == c.owner || w.b == c.owner) ? 4 : 0.5;
            if (b.id == "armoury") v += 3;
            if (b.id == "lighthouse" || b.id == "shipyard") v += 1;
            if (inc.gold < 1 && d.upkeep > 0 && ylGold == 0) continue;
            if (inc.gold < 4 && d.upkeep > 0 && ylGold == 0) v *= 0.5;
            if (inc.gold < 4 && ylGold != 0) v *= 2;
            if (v > 0) list.Add(((v / d.cost) * 100, item));
        }
        // a wonder for the cities best placed to raise one: the two best producers not already raising one (each wonder needs its
        // quarter beside it, which itemBlock checks)
        bool raising(City x) => x.queue.Any((q) => q.kind == "wonder" && q.id != GREAT_WORK.id);
        if (y.total["production"] >= 7 && !raising(c) && mine.Count((x) => x != c && !raising(x) && cityYields(s, x).total["production"] > y.total["production"]) < 2)
        {
            foreach (var w in WONDERS)
            {
                var item = new QueueItem { kind = "wonder", id = w.id };
                if (!ok(item)) continue;
                var yl = w.yields;
                double v = yl.Get("food", 0) * 3 + yl.Get("production", 0) * 3.5 + yl.Get("gold", 0) * 2.5 + yl.Get("lore", 0) * 3.5 + yl.Get("culture", 0) * 1.5 + yl.Get("mana", 0) * 1.5 + 10;
                list.Add(((v / w.cost) * 100, item));
            }
        }
        // 6. the army
        // dread near its height, or the Citadel standing, calls for one soldier more
        int darkNeed = !s.dark.fallen && (s.dark.city != null || s.dark.dread >= AI_DREAD_GUARD) ? 1 : 0;
        // a war on a rival's seat of power calls for a bigger army, and engines to break its walls
        var aim = pickTarget(s, m);
        bool campaign = aim != null && aim.seat != null && aim.owner != NEUTRAL && atWar(s, pid, aim.owner);
        double want = Js.Round(2 + mine.Count * 1.4 + a * (conqueror(p) ? 3 : 1.5) + (p.difficulty == "hard" ? 2 : p.difficulty == "easy" ? -1 : 0)) + darkNeed + (campaign ? 2 : 0);
        if (soldiers < want && inc.gold >= 1)
        {
            int cls(string k)
            {
                int cn = 0;
                foreach (var u in army) if (unitDef(s, u).cls == k) cn++;
                return cn;
            }
            double n = Math.Max(1, army.Count);
            var picks = new (double gap, string? t)[]
            {
                (0.4 - cls("melee") / n, bestOf(s, c, MELEE_LINE, m)),
                (0.3 - cls("ranged") / n, bestOf(s, c, RANGED_LINE, m)),
                (0.12 - cls("anticav") / n, bestOf(s, c, ANTICAV_LINE, m)),
                (0.15 - cls("cavalry") / n + (p.race == "drakkull" ? 0.2 : 0), bestOf(s, c, CAV_LINE, m)),
                ((a >= 1 ? 0.12 : 0) + (campaign && aim!.buildings.Contains("walls") ? 0.12 : 0) - cls("siege") / n, bestOf(s, c, SIEGE_LINE, m)),
                ((p.mana > 40 && inc.mana >= 3 ? 0.12 : -1) - cls("arcane") / n, bestOf(s, c, ARCANE_LINE, m)),
            };
            foreach (var (gap, t) in picks) if (Tr(t) && gap > -0.5) list.Add((9 + gap * 10 + (soldiers < want / 2 ? 6 : 0), new QueueItem { kind = "unit", id = t! }));
        }
        // heroes, as soon as the age allows another
        if (c.capital && (mine.Count >= 2 || s.turn > 20))
        {
            string[] order = inc.mana >= 2 || p.race == "darkelves" ? new[] { "sage", "warlord", "pathfinder" } : new[] { "warlord", "pathfinder", "sage" };
            string? hero = null;
            foreach (string t in order) if (ok(new QueueItem { kind = "unit", id = t })) { hero = t; break; }
            if (Tr(hero)) list.Add((13, new QueueItem { kind = "unit", id = hero! }));
        }
        // 7. a few ships for a city on the coast (or with a harbour)
        if (inc.gold >= 2 && shipCity(s, c))
        {
            int navy = 0;
            foreach (var u in s.units) if (u.owner == pid && unitDef(s, u).cls == "naval") navy++;
            navy += queued((q) => q.kind == "unit" && unitDefFor(p.race, q.id).cls == "naval");
            string? ship = bestOf(s, c, NAVAL_LINE, m);
            // two ships for each harbour and one for every other city on the sea, more at war, up to eight
            bool warring = s.wars.Any((w) => w.a == pid || w.b == pid);
            int harbourCities = mine.Count((x) => activeQuarter(x, "harbour")), seaCities = mine.Count((x) => seaCity(s, x));
            int fleet = Math.Min(8, 2 * harbourCities + Math.Max(0, seaCities - harbourCities) + (threatened ? 1 : 0) + (warring ? 2 : 0));
            if (Tr(ship) && navy < fleet) list.Add((navy == 0 ? 14 : navy < fleet / 2 ? 11 : 9, new QueueItem { kind = "unit", id = ship! }));
            // a ship to carry settlers or soldiers across the sea, when they wait for one
            else if (Tr(ship) && ferryWanted(s, pid) && navy < 2 + mine.Count / 3) list.Add((15, new QueueItem { kind = "unit", id = ship! }));
        }
        return choose(s, m, list);
    }

    /// The owned tile near a city most worth a builder's charge, or -1.
    static int builderGoal(State s, int pid, City c)
    {
        int best = -1; double bv = 0;
        foreach (int i in within(s, c.x, c.y, 3))
        {
            double v = jobValue(s, pid, i).v;
            if (v > bv) { bv = v; best = i; }
        }
        return best;
    }
    static (double v, string? job) jobValue(State s, int pid, int i)
    {
        var t = s.tiles[i];
        if (t.city == null || tileOwner(s, t) != pid || Tr(t.quarter)) return (0, null);
        if (Tr(t.improvement)) return t.pillaged ? (7, "repair") : (0, null);
        if (isWater(t)) return Tr(t.resource) && RESOURCE_IMPROVEMENT[t.resource!] == "boats" && !Tr(jobBlock(s, pid, i, "boats")) ? (5, "boats") : (0, null);
        string? res = Tr(t.resource) && resourceVisible(s, pid, t) ? t.resource : null;
        if (Tr(res))
        {
            string job = RESOURCE_IMPROVEMENT[res!];
            if (!Tr(jobBlock(s, pid, i, job))) return (RESOURCE_KIND[res!] == "bonus" ? 5 : RESOURCE_KIND[res!] == "luxury" ? (luxuries(s, pid).Contains(res!) ? 4 : 8) : 7, job);
            if (Tr(t.feature) && !Tr(jobBlock(s, pid, i, "clear")) && hasTech(s, pid, TECHS[IMPROVEMENT_TECH(job)].id)) return (3, "clear");
            return (0, null);
        }
        if (!Tr(jobBlock(s, pid, i, "farm"))) return (3 + synergy(s, pid, i, "farm"), "farm");
        if (!Tr(jobBlock(s, pid, i, "mine"))) return (3 + synergy(s, pid, i, "mine"), "mine");
        if (!Tr(jobBlock(s, pid, i, "lumbercamp"))) return (2 + synergy(s, pid, i, "lumbercamp"), "lumbercamp");
        return (0, null);
    }
    /// What an improvement here would gain from, or give to, the improvements and quarters around it.
    static double synergy(State s, int pid, int i, string job)
    {
        var t = s.tiles[i];
        var near = neighbors(s, i);
        if (job == "farm")
        {
            // farms side by side: each farm with two farm neighbours yields more
            int farms = near.Count((n) => s.tiles[n].improvement == "farm");
            return farms >= 2 ? 1.5 : farms == 1 ? 0.6 : 0;
        }
        if (job == "mine" || job == "quarry") return near.Any((n) => s.tiles[n].quarter == "forge") ? 1.5 : 0;
        if (job == "lumbercamp") return hasTech(s, pid, "engineering") && (t.river || near.Any((n) => s.tiles[n].river)) ? 1.5 : 0;
        if (job == "pasture") return near.Any((n) => s.tiles[n].quarter == "garrison") ? 1.5 : 0;
        return 0;
    }
    static string IMPROVEMENT_TECH(string job) => job switch
    {
        "farm" => "farming", "mine" => "mining", "lumbercamp" => "woodcraft", "pasture" => "herding", "camp" => "foraging",
        "quarry" => "mining", "plantation" => "trade", "boats" => "sailing", "well" => "rites", _ => "farming",
    };

    static Act? cityPhase(State s, Memo m)
    {
        int pid = s.current; var p = s.players[pid];
        var mine = citiesOf(s, pid);
        if (m.focus == null)
        {
            // decide every city's focus once, before any change moves the income it is judged by
            var inc = income(s, pid);
            m.focus = new List<(int id, string want)>(mine.Count);
            foreach (var c in mine) m.focus.Add((c.id, inc.gold < 0 && p.gold < 40 ? "gold" : c.size < 4 ? "food" : c.size >= housing(s, c).total ? "production" : "balanced"));
        }
        while (m.focus.Count > 0)
        {
            var (id, want) = m.focus[0];
            m.focus.RemoveAt(0);
            City? c = null;
            foreach (var x in mine) if (x.id == id) { c = x; break; }
            if (c != null && c.focus != want) return new Act { type = "focus", city = id, focus = want };
        }
        foreach (var c in mine)
        {
            if (m.cityDone.Contains(c.id)) continue;
            if (canStrike(c))
            {
                var list = new List<(double v, Unit x)>();
                foreach (var u in s.units)
                {
                    if (Tr(strikeBlock(s, c, u))) continue;
                    var pv = previewStrike(s, c, u);
                    list.Add((pv.toDefender + (pv.kills ? 100 : 0), u));
                }
                if (list.Count > 0)
                {
                    Js.Sort(list, (a, b) => b.v - a.v);
                    return new Act { type = "strike", city = c.id, target = list[0].x.id };
                }
            }
            // the Great Work wins the match: it goes to the front of the best city's queue
            var gw = new Act { type = "queue", city = c.id, item = new QueueItem { kind = "wonder", id = GREAT_WORK.id }, front = true };
            if (!Tr(canDo(s, gw)) && !mine.Any((x) => x != c && !Tr(canDo(s, new Act { type = "queue", city = x.id, item = new QueueItem { kind = "wonder", id = GREAT_WORK.id }, front = true })) && cityYields(s, x).total["production"] > cityYields(s, c).total["production"])) return gw;
            if (c.queue.Count < 2)
            {
                var item = chooseBuild(s, m, c);
                if (item != null && !Tr(canDo(s, new Act { type = "queue", city = c.id, item = item }))) return new Act { type = "queue", city = c.id, item = item };
            }
            if (c.queue.Count > 0)
            {
                double? cost = rushCost(s, c);
                var item = c.queue[0];
                bool urgent = enemiesNear(s, pid, c.x, c.y, 3).Count > 0;
                bool useMana = p.race == "darkelves" && cost != null && p.mana - cost.Value >= 60;
                double spare = p.gold - (urgent ? 20 : p.difficulty == "hard" ? 120 : 180);
                if (cost != null && (useMana || cost.Value <= spare) && !Tr(waitBlock(s, c, item)) && !(item.kind == "unit" && upkeep(s, pid).gold > 0 && income(s, pid).gold < 2 && !urgent))
                {
                    var act = new Act { type = "rush", city = c.id, mana = useMana };
                    if (!Tr(canDo(s, act))) return act;
                }
            }
            m.cityDone.Add(c.id);
        }
        if (!m.bought && p.gold >= (p.difficulty == "hard" ? 160 : 220))
        {
            // spare gold claims a resource the borders have not reached
            m.bought = true;
            Act? best = null; double bp = p.gold - 120;
            foreach (var c in mine) foreach (int i in within(s, c.x, c.y, 3))
            {
                var t = s.tiles[i];
                if (t.city != null || !Tr(t.resource) || !resourceVisible(s, pid, t)) continue;
                int x = i % s.w, y = i / s.w;
                if (Tr(claimBlock(s, c, x, y))) continue;
                double price = tilePrice(s, c, i);
                if (price <= bp) { bp = price; best = new Act { type = "buyTile", city = c.id, x = x, y = y }; }
            }
            if (best != null && !Tr(canDo(s, best))) return best;
        }
        return null;
    }

    // ---------- units ----------
    static double siteScore(State s, int pid, int i)
    {
        int x = i % s.w, y = i / s.w;
        if (Tr(foundBlock(s, pid, x, y))) return double.NegativeInfinity;
        double v = 0;
        foreach (int k in within(s, x, y, 2))
        {
            var tk = s.tiles[k];
            if (tk.city != null) { v -= 1; continue; }
            var ty = tileYield(s, pid, tk);
            v += ty["food"] + ty["production"] + ty["gold"] * 0.5;
            if (Tr(tk.resource) && resourceVisible(s, pid, tk)) v += RESOURCE_KIND[tk.resource!] == "luxury" ? 3 : 2;
            // a volcano next door may bury the fields
            if (tk.volcano && dist(s, x, y, k % s.w, k / s.w) <= 1) v -= 4;
        }
        var t = s.tiles[i];
        if (t.river || neighbors(s, i).Any((n) => s.tiles[n].river || s.tiles[n].feature == "oasis")) v += 5;
        // the Nerethi go hungry away from the shore
        if (ruleOf(s, pid) == "tidal" && !neighbors(s, i).Any((n) => isWater(s.tiles[n]))) v -= 6;
        else if (neighbors(s, i).Any((n) => isWater(s.tiles[n]))) v += 1.5;
        if (ruleOf(s, pid) == "flight" && within(s, x, y, 2).Any((k) => s.tiles[k].terrain == "mountain")) v += 6;
        // a city far from the capital is hard to keep loyal, harder still under a king
        var cap = capitalOf(s, pid);
        if (cap != null)
        {
            int far = dist(s, cap.x, cap.y, x, y);
            v -= distanceLoss(far) * 3 + (far > LOYAL_REACH && s.players[pid].government == "monarchy" ? 3 : 0);
        }
        return v;
    }
    static Act? settlerAction(State s, Memo m, Unit u, Occupancy occ)
    {
        int pid = u.owner;
        int here = idx(s, u.x, u.y);
        bool first = !s.cities.Any((c) => c.owner == pid);
        if (first && !Tr(foundBlock(s, pid, u.x, u.y))) return new Act { type = "found", unit = u.id };
        int goal = settlerGoal(s, m, u);
        if (goal < 0) return null;
        if (goal == here) return u.moves > 0 ? new Act { type = "found", unit = u.id } : null;
        // a site across the sea: a ship takes the settler there
        if (m.overseas.Contains(u.id)) return ferryRide(s, m, u, occ, goal);
        return m.moved.Contains(u.id) ? null : stepToward(s, m, u, goal, occ);
    }
    /// Where a settler is bound: the best site it can walk to, or reach by boat along the coast, or failing those a site across
    /// the sea that the realm's ships can reach (then marked in `m.overseas`); -1 for none. Worked out once a turn.
    static int settlerGoal(State s, Memo m, Unit u)
    {
        int pid = u.owner;
        int here = idx(s, u.x, u.y);
        bool first = !s.cities.Any((c) => c.owner == pid);
        int goal;
        if (!m.goals.TryGetValue(u.id, out goal))
        {
            var f = field(s, m, here, walkOf(s, pid));
            double bv = double.NegativeInfinity; goal = -1;
            foreach (int i in within(s, u.x, u.y, first ? 4 : 9))
            {
                if (f[i] < 0 || f[i] > 14) continue;
                if (enemiesNear(s, pid, i % s.w, i / s.w, 2).Count > 0) continue;
                double v = siteScore(s, pid, i) - f[i] * 0.6;
                if (v > bv) { bv = v; goal = i; }
            }
            if (goal < 0 && !first && hasTech(s, pid, "sailing"))
            {
                var fs = field(s, m, here, walkOf(s, pid), true);
                foreach (int i in within(s, u.x, u.y, 12))
                {
                    if (fs[i] < 0 || fs[i] > 20 || isWater(s.tiles[i])) continue;
                    if (enemiesNear(s, pid, i % s.w, i / s.w, 2).Count > 0) continue;
                    double v = siteScore(s, pid, i) - fs[i] * 0.8;
                    if (v > bv) { bv = v; goal = i; }
                }
            }
            if (!first)
            {
                // a site over the sea it is already bound for, while it is still free
                string sk = siteKey(s, pid) + ":" + u.id.ToString(System.Globalization.CultureInfo.InvariantCulture);
                int kept = seaSites.TryGetValue(sk, out var ks) ? ks : -1;
                if (kept >= 0 && (double.IsNegativeInfinity(siteScore(s, pid, kept)) || enemiesNear(s, pid, kept % s.w, kept / s.w, 2).Count > 0)) kept = -1;
                if (kept >= 0 && f[kept] >= 0) goal = kept;
                else if (kept >= 0 && byShip(s, m, kept)) { goal = kept; m.overseas.Add(u.id); }
                else
                {
                    seaSites.Remove(sk);
                    // else a better site over the sea than any at home, once there is a ship to take it there, or a city to build one;
                    // or any site over the sea when there is none at home
                    bool ferry = goal < 0 || hasTransport(s, pid) || s.cities.Any((c) => c.owner == pid && shipCity(s, c));
                    var (og, ov) = ferry ? overseasSite(s, m, u) : (-1, double.NegativeInfinity);
                    if (og >= 0 && (goal < 0 || ov > bv + SEA_MARGIN)) { goal = og; m.overseas.Add(u.id); seaSites[sk] = og; }
                }
            }
            m.goals[u.id] = goal;
            if (goal < 0 || (m.overseas.Contains(u.id) && !hasTransport(s, pid))) noSite[siteKey(s, pid)] = s.turn + 15;
        }
        return goal;
    }
    static Act? builderAction(State s, Memo m, Unit u, Occupancy occ)
    {
        int pid = u.owner;
        int here = idx(s, u.x, u.y);
        if (u.moves <= 0) return null;
        int goal;
        if (!m.goals.TryGetValue(u.id, out goal))
        {
            var f = field(s, m, here, walkOf(s, pid));
            double bv = 0; goal = -1;
            var taken = new HashSet<int>(m.goals.Values);
            foreach (var c in s.cities)
            {
                if (c.owner != pid || dist(s, c.x, c.y, u.x, u.y) > 12) continue;
                foreach (int i in within(s, c.x, c.y, 3))
                {
                    int far = f[i];
                    if (far < 0 && isWater(s.tiles[i])) foreach (int n in neighbors(s, i)) if (f[n] >= 0 && (far < 0 || f[n] + 2 < far)) far = f[n] + 2;
                    if (far < 0 || taken.Contains(i)) continue;
                    if (occ.civ.ContainsKey(i) && i != here) continue;
                    double v = jobValue(s, pid, i).v - far * 0.4;
                    if (v > bv) { bv = v; goal = i; }
                }
            }
            m.goals[u.id] = goal;
        }
        if (goal < 0) return null;
        if (goal == here)
        {
            string? job = jobValue(s, pid, here).job;
            return Tr(job) && !Tr(jobBlock(s, pid, here, job!)) ? new Act { type = "work", unit = u.id, job = job } : null;
        }
        return m.moved.Contains(u.id) ? null : stepToward(s, m, u, goal, occ);
    }

    /// The city this player's army marches on, if any.
    static City? pickTarget(State s, Memo m)
    {
        if (m.targetSet) return m.target;
        int pid = s.current; var p = s.players[pid];
        var mine = citiesOf(s, pid);
        m.targetSet = true; m.target = null;
        if (mine.Count == 0) return null;
        string walk = walkOf(s, pid);
        int a = age(s);
        int fighters = armyOf(s, pid).Count - mine.Count;
        bool restless = ruleOf(s, pid) == "restless" && s.turn - p.foughtTurn >= 10;
        bool busy = s.wars.Any((w) => w.a == pid || w.b == pid);
        var cap = capitalOf(s, pid);
        // a rival one step from winning is everyone's business
        var threat = new HashSet<int>();
        foreach (var o in s.players)
        {
            if (o.id == pid || !o.alive) continue;
            var pr = victoryProgress(s, o.id);
            if (EARLY_VICTORIES.Any((k) => nearVictory(k, pr[k]))) threat.Add(o.id);
        }
        // a feared leader this player dislikes, already at war with someone else: that war may be joined without the usual army check
        bool leagued(int o) => o != NEUTRAL && s.feared.Contains(o) && regard(s, m, o) < 0 && s.wars.Any((w) => (w.a == o || w.b == o) && w.a != pid && w.b != pid);
        bool tainted = mostTainted(s) == pid;
        int seatsHeld = mine.Count((c) => c.seat != null);
        double bv = 0;
        foreach (var c in s.cities)
        {
            if (c.owner == pid || p.explored[idx(s, c.x, c.y)] == 0) continue;
            if (c.owner != NEUTRAL)
            {
                var o = s.players[c.owner];
                if (p.difficulty == "easy" && !o.ai && c.capital && a < 2) continue;
                if (a < 1) continue;
                if (!atWar(s, pid, c.owner))
                {
                    // a pact is kept, and no war is started on a realm well thought of, unless it is about to win
                    if (!threat.Contains(c.owner) && (pactUntil(s, pid, c.owner) != 0 || regard(s, m, c.owner) > 40)) continue;
                    // one war at a time: a rival at peace is a target only when no war is on and none is barred; a feared leader may be leagued against all the same
                    if ((busy && !threat.Contains(c.owner) && !leagued(c.owner)) || Tr(declareBlock(s, pid, c.owner))) continue;
                }
            }
            else if (c.state != null && standing(s, c, pid) != "none") continue;
            var f = field(s, m, idx(s, c.x, c.y), walk);
            double near = double.PositiveInfinity;
            foreach (var o in mine) { int d = f[idx(s, o.x, o.y)]; if (d >= 0 && d < near) near = d; }
            if (double.IsPositiveInfinity(near) && a >= 1 && hasTech(s, pid, "sailing"))
            {
                var fs = field(s, m, idx(s, c.x, c.y), walk, true);
                foreach (var o in mine) { int d = fs[idx(s, o.x, o.y)]; if (d >= 0 && d * 1.5 + 4 < near) near = d * 1.5 + 4; }
            }
            // across the sea, aboard the realm's ships
            if (double.IsPositiveInfinity(near) && a >= 1 && shipCanLand(s, m, idx(s, c.x, c.y)))
                foreach (var o in mine) { double d = dist(s, o.x, o.y, c.x, c.y) * (threat.Contains(c.owner) || s.feared.Contains(c.owner) ? 1.2 : 1.6) + (threat.Contains(c.owner) || s.feared.Contains(c.owner) ? 4 : 8); if (d < near) near = d; }
            if (double.IsPositiveInfinity(near)) continue;
            bool walls = c.buildings.Contains("walls");
            bool disliked = c.owner != NEUTRAL && regard(s, m, c.owner) < TRADE_OPINION;
            // war comes sooner on a realm disliked
            int need = (c.state != null ? 5 + a : c.owner == NEUTRAL ? 3 : 4 + a) + (walls ? 2 : 0) - (restless ? 1 : 0) - (p.difficulty == "hard" ? 1 : 0) - (disliked && !atWar(s, pid, c.owner) ? 1 : 0) - (conqueror(p) && c.owner != NEUTRAL ? 1 : 0);
            if (fighters < need && !(leagued(c.owner) && fighters >= 2)) continue;
            // a seat of power is a step towards Conquest: worth the march, kept however far it lies, and more so in a war already on
            bool seat = c.seat != null && c.owner != NEUTRAL;
            double seatWorth = !seat ? 1 : (atWar(s, pid, c.owner) ? SEAT_AT_WAR * (seatsHeld > 1 ? 1.3 : 1) : SEAT_AT_PEACE) * (conqueror(p) ? 1.4 : 1);
            // a war being won is seen through: the beaten realm's cities come before a city-state's or a raider camp
            if (c.owner != NEUTRAL && atWar(s, pid, c.owner) && armyStrength(s, pid) >= PRESS_EDGE * armyStrength(s, c.owner)) seatWorth *= 1.6;
            // a restless city is a weak one; a city far from our capital will be hard to hold
            double hold = c.dark || cap == null || seat ? 1 : 1 - 0.1 * Math.Min(3, distanceLoss(dist(s, cap.x, cap.y, c.x, c.y)));
            double v = (20 + c.size * 2 + (c.capital ? 6 : 0)) / Math.Pow(near + 4, 1.4) / (walls ? 1.5 : 1) * (c.dark ? 1.8 * (thrallTide(s) ? 1.3 : 1) * (tainted ? 1.2 : 1) : c.state != null ? 0.5 : 1) * (threat.Contains(c.owner) ? 2 : 1)
              * (cityRestless(c) ? 1.3 : 1) * hold * (disliked ? 1.1 : 1) * seatWorth;
            if (v > bv) { bv = v; m.target = c; }
        }
        return m.target;
    }
    /// How much more a rival's seat of power is worth as a target than another city its size: in a war already on, and when choosing a war.
    const double SEAT_AT_WAR = 2.2, SEAT_AT_PEACE = 1.4;
    /// The peoples who mean to win by Conquest: a bigger army from the first age on, war sooner, and rivals' seats of power their first aim.
    static bool conqueror(Player p) => p.race == "orcs" || p.race == "drakkull";
    /// True when this player's war on `o` is going its way: its army is at least as strong as theirs and it marches on one of their cities.
    static bool pressing(State s, Memo m, int pid, int o)
    {
        var t = pickTarget(s, m);
        return t != null && t.owner == o && armyStrength(s, pid) >= PRESS_EDGE * armyStrength(s, o);
    }
    const double PRESS_EDGE = 1.0;
    static Dictionary<int, int> assignGarrisons(State s, Memo m)
    {
        if (m.garrisons != null) return m.garrisons;
        int pid = s.current;
        var g = new Dictionary<int, int>();
        var free = new List<Unit>();
        foreach (var u in armyOf(s, pid)) { var d = unitDef(s, u); if (d.cls != "scout" && d.cls != "naval" && d.cls != "siege" && !d.flying) free.Add(u); }
        // cities whose loyalty is slipping are manned first
        var order = s.cities.Where((c) => c.owner == pid).ToList();
        var shaky = order.Where((c) => wavering(s, m, c)).ToList();
        foreach (var c in shaky.Concat(order.Where((c) => !shaky.Contains(c))).ToList())
        {
            Unit? best = null; double bd = 99;
            foreach (var u in free)
            {
                if (g.ContainsKey(u.id)) continue;
                double d = dist(s, u.x, u.y, c.x, c.y) - (unitDef(s, u).cls == "ranged" ? 0.5 : 0);
                if (d < bd) { bd = d; best = u; }
            }
            if (best != null && bd <= 8) g[best.id] = idx(s, c.x, c.y);
        }
        m.garrisons = g;
        return g;
    }

    static Act? bestAttack(State s, Unit u, City? target, bool hold)
    {
        var d = unitDef(s, u);
        if (u.attacksLeft <= 0 || u.embarked) return null;
        double range = unitRange(s, u);
        Act? best = null; double bv = 0;
        foreach (var e in s.units)
        {
            if (!hostile(s, e.owner, u.owner) || isCivilian(e) || dist(s, u.x, u.y, e.x, e.y) > range) continue;
            if (Tr(attackBlock(s, u, e))) continue;
            var pv = previewAttack(s, u, e);
            if (pv.dies) continue;
            if (hold && !pv.ranged && !pv.kills) continue; // a garrison does not leave its post for a trade of blows
            if (hold && !pv.ranged) continue;
            double v = pv.toDefender * (pv.kills ? 2.5 : 1) - pv.toAttacker * (u.hp < 50 ? 1.6 : 1) + (pv.ranged ? 10 : 0);
            if (v > bv) { bv = v; best = new Act { type = "attack", unit = u.id, target = e.id }; }
        }
        foreach (var c in s.cities)
        {
            if (c.owner == u.owner || dist(s, u.x, u.y, c.x, c.y) > range) continue;
            if (target != c && !(c.hp <= 0 && d.ranged == 0)) continue;
            if (Tr(cityAttackBlock(s, u, c)) || hold) continue;
            var pv = previewCityAttack(s, u, c);
            if (pv.dies) continue;
            // (damage to walls counts too: siege engines and archers break them; blades are wasted on them)
            double dealt = pv.toDefender + pv.toWalls;
            // a city this realm already has under siege is left to starve behind its walls: blades wait for them to fall
            if (!pv.ranged && !pv.kills && c.siegeBy == u.owner && c.walls > 0) continue;
            if (!pv.ranged && !pv.kills && (u.hp - pv.toAttacker < 30 || pv.toAttacker > dealt * 2.5)) continue;
            double v = pv.kills ? 500 : 12 + dealt - pv.toAttacker * 0.5;
            if (v > bv) { bv = v; best = new Act { type = "attackCity", unit = u.id, city = c.id }; }
        }
        return best;
    }

    static readonly List<City> NO_CITIES = new();
    /// Turns without a fight after which an Orc realm's idle soldiers go looking for one (the penalty starts at RESTLESS_AFTER).
    const int ORC_BRAWL_AFTER = 9;
    /// The nearest raider or thrall this unit's owner can see, or raider lair it has found, within `reach` tiles: -1 if none.
    static int brawlSite(State s, Unit u, int reach)
    {
        int best = -1, bd = reach + 1;
        foreach (var e in s.units)
        {
            if (e.roams == null || !canSeeUnit(s, u.owner, e)) continue;
            int dd = dist(s, e.x, e.y, u.x, u.y);
            if (dd < bd) { bd = dd; best = idx(s, e.x, e.y); }
        }
        for (int i = 0; i < s.tiles.Count; i++)
        {
            if (!s.tiles[i].lair || s.players[u.owner].explored[i] == 0) continue;
            int dd = dist(s, i % s.w, i / s.w, u.x, u.y);
            if (dd < bd) { bd = dd; best = i; }
        }
        return best;
    }
    static Act? soldierAction(State s, Memo m, Unit u, Occupancy occ)
    {
        int pid = u.owner; var p = s.players[pid];
        var d = unitDef(s, u);
        int here = idx(s, u.x, u.y);
        // upgradeCost(s, u)! : a null cost counts as 0 in the TypeScript's subtraction
        if (!Tr(upgradeBlock(s, u)) && p.gold - (upgradeCost(s, u) ?? 0) >= 60 && sustains(s, m, pid, d.upgradesTo!)) return new Act { type = "upgrade", unit = u.id };
        int? post = assignGarrisons(s, m).TryGetValue(u.id, out var pg) ? pg : null;
        var target = pickTarget(s, m);
        var atk = bestAttack(s, u, target, post == here);
        if (atk != null) return atk;
        if (u.moves <= 0 || m.moved.Contains(u.id))
        {
            if (u.moves > 0 && !Tr(pillageBlock(s, u))) return new Act { type = "pillage", unit = u.id };
            return null;
        }
        // Orcs grow restless without a fight: with no war to wage, a healthy soldier goes looking for raiders, thralls or a lair
        // (one on guard only makes a short sortie, and goes back to its post after)
        if (target == null && ruleOf(s, pid) == "restless" && s.turn - p.foughtTurn >= ORC_BRAWL_AFTER && d.cls != "scout" && d.cls != "siege" && u.hp >= 60)
        {
            int brawl = brawlSite(s, u, post != null ? 4 : 10);
            if (brawl >= 0) { var step = stepToward(s, m, u, brawl, occ, 1); if (step != null) return step; }
        }
        if (post != null) return post == here ? null : stepToward(s, m, u, post.Value, occ);
        // a guard for a settler crossing the sea
        planFerries(s, m);
        if (m.escorts.TryGetValue(u.id, out int eg) && m.riders!.ContainsKey(u.id)) return ferryRide(s, m, u, occ, eg);
        if (!Tr(pillageBlock(s, u)) && (d.freePillage || u.hp < 80)) return new Act { type = "pillage", unit = u.id };
        var mine = citiesOf(s, pid);
        var home = nearestCity(s, mine, u);
        // the wounded fall back
        if (u.hp < 40 && home != null) return dist(s, home.x, home.y, u.x, u.y) <= 1 ? null : stepToward(s, m, u, idx(s, home.x, home.y), occ, 1);
        // on the march to a rival's city in a war being won, the soldier keeps to it: the garrisons see to raiders at home, and ruins can wait
        bool marching = target != null && target.owner != NEUTRAL && atWar(s, pid, target.owner) && pressing(s, m, pid, target.owner) && dist(s, u.x, u.y, target.x, target.y) <= 16;
        // defend the realm
        Unit? foe = null; int fd = 99;
        if (d.cls != "scout") foreach (var c in mine) foreach (var e in enemiesNear(s, pid, c.x, c.y, 4))
        {
            int dd = dist(s, e.x, e.y, u.x, u.y);
            if (dd < fd && dd <= (marching ? 3 : 10)) { fd = dd; foe = e; }
        }
        // ruins are worth a detour, and a lair near home is worth clearing
        int site = foe != null || marching ? -1 : nearSite(s, m, u, d.cls != "scout" && u.hp >= 60 ? mine : NO_CITIES);
        if (site >= 0 && !enemiesNear(s, pid, site % s.w, site / s.w, 1).Any((e) => Tr(e.roams)))
        {
            var step = stepToward(s, m, u, site, occ);
            if (step != null) return step;
        }
        if (d.cls == "scout" || (mine.Count == 0 && target == null)) return explore(s, m, u, occ);
        if (foe != null) return stepToward(s, m, u, idx(s, foe.x, foe.y), occ, d.ranged > 0 ? 2 : 1);
        if (target != null)
        {
            int ti = idx(s, target.x, target.y);
            var garrisons = assignGarrisons(s, m);
            int armyCount = 0, close = 0;
            foreach (var x in armyOf(s, pid))
            {
                // the march waits only for soldiers who can join it: not ships, not the wounded falling back, not those who cannot get there by land
                var xd = unitDef(s, x);
                if (garrisons.ContainsKey(x.id) || xd.cls == "scout" || xd.cls == "naval" || x.hp < 40 || dist(s, x.x, x.y, target.x, target.y) > 14 || !overLand(s, m, x, ti)) continue;
                armyCount++;
                if (dist(s, x.x, x.y, target.x, target.y) <= 5) close++;
            }
            bool ready = close >= Math.Max(2, Math.Ceiling(armyCount * 0.6)) || target.hp < 100;
            int dd = dist(s, u.x, u.y, target.x, target.y);
            // a target across the sea: a ship takes the soldier there
            if (!d.flying && !overLand(s, m, u, ti)) return ferryRide(s, m, u, occ, ti);
            double keep = d.ranged > 0 ? Math.Min(2, (double)unitRange(s, u)) : 1;
            if (dd > 4 || ready) return stepToward(s, m, u, ti, occ, dd > 4 && !ready ? 4 : keep);
            return null;
        }
        if (age(s) == 0 && u.type != "catapult")
        {
            // early on, spare soldiers look around near home
            int far = home != null ? dist(s, home.x, home.y, u.x, u.y) : 0;
            if (far <= 6) return explore(s, m, u, occ, home);
        }
        if (home != null && dist(s, home.x, home.y, u.x, u.y) > 2) return stepToward(s, m, u, idx(s, home.x, home.y), occ, 2);
        return null;
    }
    static Act? navalAction(State s, Memo m, Unit u, Occupancy occ)
    {
        int pid = u.owner; var p = s.players[pid];
        if (!Tr(upgradeBlock(s, u)) && p.gold - (upgradeCost(s, u) ?? 0) >= 60) return new Act { type = "upgrade", unit = u.id };
        bool laden = cargoCount(s, u) > 0;
        // ships join the war on a coastal city: ranged ones batter it, melee ones storm it once it is worn down
        var target = pickTarget(s, m);
        bool coastal(City c) => neighbors(s, idx(s, c.x, c.y)).Any((n) => sailable(s, pid, s.tiles[n]));
        if (target != null && !coastal(target)) target = null;
        // else a city at war worn down to nothing nearby, which a melee ship could take
        if (target == null && !isRangedAttacker(unitDef(s, u)))
        {
            int bd = 9;
            foreach (var c in s.cities)
            {
                if (c.owner == pid || c.hp > 0 || !atWar(s, pid, c.owner) || p.explored[idx(s, c.x, c.y)] == 0 || !coastal(c)) continue;
                int dd = dist(s, u.x, u.y, c.x, c.y);
                if (dd < bd) { bd = dd; target = c; }
            }
        }
        var atk = laden ? null : bestAttack(s, u, target, false);
        if (atk != null) return atk;
        if (ferryDuty(s, m, u, occ, out var job)) return job;
        if (u.moves <= 0 || m.moved.Contains(u.id)) return null;
        var mine = citiesOf(s, pid);
        var home = nearestCity(s, mine, u);
        var e = p.explored;
        double range = unitRange(s, u);
        // hunt what threatens the coast, else chart unknown water, else stay near home
        Unit? foe = null; int fd = 99;
        foreach (var c in mine) foreach (var x in enemiesNear(s, pid, c.x, c.y, 5))
        {
            int dd = dist(s, x.x, x.y, u.x, u.y);
            if (dd < fd && dd <= 12 && (isWater(s.tiles[idx(s, x.x, x.y)]) || range > 1)) { fd = dd; foe = x; }
        }
        // with no foe at sea, a healthy ship sails for the coastal city its realm is at war with
        bool besiege = foe == null && target != null && !laden && u.hp >= 60 && dist(s, u.x, u.y, target.x, target.y) <= 16;
        int best = -1; double bv = foe != null ? -Math.Abs(fd - range) : besiege ? -dist(s, u.x, u.y, target!.x, target.y) : 0;
        foreach (var kv in reachable(s, u, occ))
        {
            int i = kv.Key;
            if (!isWater(s.tiles[i])) continue; // a ship docks in a city of its own only when it is told to
            int x = i % s.w, y = i / s.w;
            double v;
            if (foe != null) v = -Math.Abs(dist(s, x, y, foe.x, foe.y) - range);
            else if (besiege) v = -dist(s, x, y, target!.x, target.y);
            else
            {
                v = aiRand(m) * 0.5;
                foreach (int k in within(s, x, y, 2)) if (e[k] == 0) v += 1;
                if (v < 1) v = home != null && dist(s, home.x, home.y, u.x, u.y) > 4 ? 0.9 - dist(s, home.x, home.y, x, y) * 0.01 : 0;
            }
            if (v > bv + 1e-9) { bv = v; best = i; }
        }
        return best < 0 ? null : new Act { type = "move", unit = u.id, x = best % s.w, y = best / s.w };
    }
    /// The nearest known ruin within 6 tiles, or a known lair within 6 tiles that lies within 7 of one of `cities`; else -1.
    static int nearSite(State s, Memo m, Unit u, List<City> cities)
    {
        var e = s.players[u.owner].explored;
        int here = idx(s, u.x, u.y);
        bool flying = unitDef(s, u).flying;
        int best = -1, bd = 99;
        foreach (int i in within(s, u.x, u.y, 6))
        {
            var t = s.tiles[i];
            if (i == here || e[i] == 0 || !(t.ruin || t.lair)) continue;
            int x = i % s.w, y = i / s.w;
            if (!t.ruin && !cities.Any((c) => dist(s, c.x, c.y, x, y) <= 7)) continue;
            if (!flying && field(s, m, i, walkOf(s, u.owner))[here] < 0) continue;
            // a guard this soldier would lose to is left for someone stronger
            Unit? guard = null;
            foreach (var g in s.units) if (g.x == x && g.y == y && g.owner != u.owner && !isCivilian(g)) { guard = g; break; }
            if (guard != null && !hostile(s, guard.owner, u.owner)) continue;
            if (guard != null)
            {
                var pv = previewAttack(s, u, guard);
                if (pv.dies || pv.toDefender < pv.toAttacker) continue;
            }
            int dd = dist(s, u.x, u.y, x, y) + (t.ruin ? 0 : 2);
            if (dd < bd) { bd = dd; best = i; }
        }
        return best;
    }
    static readonly Dictionary<string, string[]> POLICY_ORDER = new()
    {
        { "orcs", new[] { "tradition", "frontier", "discipline", "commerce" } }, { "drakkull", new[] { "tradition", "frontier", "learning", "discipline" } },
        { "darkelves", new[] { "tradition", "learning", "masons", "commerce" } }, { "halflings", new[] { "commerce", "caravans", "tradition", "patronage" } },
        { "seaelves", new[] { "commerce", "learning", "tradition", "frontier" } }, { "ashari", new[] { "commerce", "caravans", "frontier", "tradition" } },
        { "rimeborn", new[] { "discipline", "tradition", "frontier", "learning" } }, { "barrowed", new[] { "tradition", "discipline", "learning", "frontier" } },
    };
    static readonly Dictionary<string, string> GOV_OF = new() { { "orcs", "warhost" }, { "drakkull", "warhost" }, { "darkelves", "magocracy" }, { "dwarves", "monarchy" }, { "elves", "monarchy" },
        { "seaelves", "monarchy" }, { "ashari", "republic" }, { "rimeborn", "monarchy" }, { "barrowed", "magocracy" } };
    /// Government, policies, war and peace, gifts and trade routes.
    /// What a government is worth to this player: its bonus less its cost, with a lean to the race's old habit.
    static double govScore(State s, int pid, string g)
    {
        var p = s.players[pid];
        var mine = s.cities.Where((c) => c.owner == pid).ToList();
        double n = mine.Count;
        var cap = capitalOf(s, pid);
        bool warlike = s.wars.Any((w) => w.a == pid) || p.race == "orcs" || p.race == "drakkull";
        double v = GOV_OF.TryGetValue(p.race, out var habit) && habit == g ? 6 : 0;
        switch (g)
        {
            case "monarchy":
                {
                    // the capital's gain, less the loyalty lost in every far city
                    var far = cap != null ? mine.Where((c) => dist(s, cap.x, cap.y, c.x, c.y) > LOYAL_REACH).ToList() : new List<City>();
                    v += 24 - far.Aggregate(0.0, (k, c) => k + (c.loyalty < 60 ? 9 : 5));
                    break;
                }
            case "republic":
                // gold and lore everywhere; dearer soldiers, and discontent in a war of its own making (orcs do not care)
                v += 6 * n - 1.5 * n * (warlike ? 1 : 0.4) - (warlike && p.race != "orcs" ? 3 * n : 0);
                break;
            case "warhost":
                // food and production everywhere and cheaper soldiers; a lore lost in every city
                v += 6.5 * n - 3.5 * n + (warlike ? 2 * n : 0.8 * n) + 2;
                break;
            case "magocracy":
                // mana, lore and a cast; a production lost in every city
                v += n * (p.race == "darkelves" || p.race == "barrowed" ? 3 : 1.2) + (p.race == "darkelves" || p.race == "barrowed" ? 7 : 3);
                break;
            case "empire":
                {
                    // no loyalty lost for distance, cheaper soldiers; a gold lost in every city
                    var far = cap != null ? mine.Count((c) => dist(s, cap.x, cap.y, c.x, c.y) > LOYAL_REACH) : 0;
                    v += 6 * far + (warlike ? 2 * n : 0.8 * n) - 1.5 * n + 4;
                    break;
                }
            case "commonwealth":
                v += 6 + 3 * (routesOf(s, pid).Count + 2) - (warlike ? 1.5 * n : 0.5 * n);
                break;
            case "arcanum":
                v += n * (p.race == "darkelves" || p.race == "barrowed" ? 4 : 2) + 5;
                break;
            default: break;
        }
        // the slots it gives are worth what can be put in them
        var gd = GOVERNMENT_BY_ID[g];
        v += (warlike ? 4 : 2.5) * gd.martial + 4 * (gd.economic + gd.civic) + 5 * gd.wild;
        return v;
    }
    /// What a policy card is worth to this player now.
    static double policyScore(State s, int pid, string id)
    {
        var p = s.players[pid];
        var mine = s.cities.Where((c) => c.owner == pid).ToList();
        double n = mine.Count;
        bool war = s.wars.Any((w) => w.a == pid || w.b == pid);
        int lean = POLICY_ORDER.TryGetValue(p.race, out var po) ? Array.IndexOf(po, id) : -1;
        double v = lean >= 0 ? 3 - lean * 0.5 : 0;
        int with(string q) => mine.Count((c) => activeQuarter(c, q));
        switch (id)
        {
            case "tradition": v += 9; break;
            case "frontier": v += age(s) < 2 ? 1 * Math.Max(0, cityTarget(s) - n) : 0; break;
            case "commerce": v += 2 + 5 * with("market") + (income(s, pid).gold < 3 ? 8 : 0); break;
            case "learning": v += 2 + 7 * with("academy"); break;
            case "discipline": v += 3 + (war ? 6 : 0); break;
            case "masons": v += 8 + 2 * mine.Aggregate(0.0, (k, c) => k + (c.wonders?.Count ?? 0)); break;
            case "patronage": v += 3 + 3 * cityStates(s).Count((c) => standing(s, c, pid) != "none"); break;
            case "caravans": v += 4 + 2.5 * (routesOf(s, pid).Count + 1); break;
            case "levy": v += 2 + (war ? 8 : 0) + (p.race == "orcs" || p.race == "drakkull" ? 3 : 0); break;
            case "veterans": v += 3 + (war ? 5 : 0); break;
            case "garrison": v += 3 + (war ? 6 : 1); break;
            case "ironwill": v += p.weariness / 4 + (war ? 3 : 0); break;
            case "sappers": v += war ? 7 : 0; break;
            case "raiders": v += war ? 4 : 0; break;
            case "granaries": v += 2.5 * mine.Count((c) => c.size <= 4); break;
            case "harbourdues": v += 5 * with("harbour"); break;
            case "guilds": v += 2 + 5 * with("forge"); break;
            case "manasprings": v += 1 + 4 * with("sanctum") * (p.race == "darkelves" || p.race == "barrowed" ? 1.5 : 1); break;
            case "festivals": v += 2 + 2.5 * mine.Count((c) => c.loyalty < 80) + n; break;
            case "commonlaw": v += 2 + 3 * mine.Count((c) => c.loyalty < 70); break;
            case "scholars": v += 3 * n; break;
            case "pageantry": v += 2 + 5 * with("plaza"); break;
            default: v += 10 + n; break; // legacies
        }
        return v;
    }
    /// What following a tradition is worth: the best card it opens, the government it opens, and any slot it adds.
    static double traditionScore(State s, int pid, string id)
    {
        var p = s.players[pid];
        double v = 0;
        foreach (var c in POLICIES.Where((x) => x.tradition == id)) v = Math.Max(v, policyScore(s, pid, c.id));
        foreach (var g in GOVERNMENTS.Where((x) => x.tradition == id)) v = Math.Max(v, govScore(s, pid, g.id) - govScore(s, pid, p.government ?? "chiefdom"));
        if (TRADITION_SLOTS.Any((t) => t.tradition == id)) v = Math.Max(v, 16);
        // the way to the realm's habitual government is worth a lead
        if (GOV_OF.TryGetValue(p.race, out var habit) && habit != p.government && traditionPath(s, pid, GOVERNMENT_BY_ID[habit].tradition!).Contains(id)) v += 10;
        // the way to a better tradition counts for something
        foreach (var t in TRADITION_LIST.Where((x) => x.requires.Contains(id))) v += 2;
        return v - TRADITIONS[id].tier + (boosted(s, pid, id) ? 3 : 0);
    }
    /// The cards this player would hold if it could choose them all afresh: the best that fit, best first.
    static List<string> bestCards(State s, int pid)
    {
        var slots = slotsOf(s, pid);
        var pick = new List<string>();
        var open = POLICIES.Where((x) => cardOpen(s, pid, x.id)).Select((x) => (v: policyScore(s, pid, x.id), x: x.id)).ToList();
        Js.Sort(open, (a, b) => b.v - a.v);
        foreach (var (_, x) in open) if (cardsFit(slots, pick.Append(x))) pick.Add(x);
        return pick;
    }
    static Act? realmPhase(State s, Memo m)
    {
        if (m.realmed) return null;
        int pid = s.current; var p = s.players[pid];
        Act? ok(Act a) => Tr(canDo(s, a)) ? null : a;
        if (string.IsNullOrEmpty(p.tradition) && p.tradPath.Count == 0)
        {
            var list = availableTraditions(s, pid).Select((t) => (v: traditionScore(s, pid, t), x: t)).ToList();
            Js.Sort(list, (a, b) => b.v - a.v);
            if (list.Count > 0) return new Act { type = "tradition", tradition = list[0].x };
        }
        if (!inTurmoil(s, pid))
        {
            var list = GOVERNMENTS.Where((g) => string.IsNullOrEmpty(governBlock(s, pid, g.id)) || g.id == (p.government ?? "chiefdom")).Select((g) => (v: govScore(s, pid, g.id), x: g.id)).ToList();
            Js.Sort(list, (a, b) => b.v - a.v);
            int nowAt = list.FindIndex((g) => g.x == (p.government ?? "chiefdom"));
            // leaving the Chiefdom costs nothing; any later change brings turmoil: only for a clear gain, in peace, with every city steady
            bool calm = !s.wars.Any((w) => w.a == pid || w.b == pid) && s.cities.All((c) => c.owner != pid || c.loyalty >= 70);
            bool free = (p.government ?? "chiefdom") == "chiefdom";
            if (list.Count > 0 && list[0].x != (p.government ?? "chiefdom") && (free || nowAt < 0 || (calm && list[0].v >= list[nowAt].v + 14))) return new Act { type = "govern", government = list[0].x };
        }
        {
            // cards: fill an empty slot with the best that fits; on a free turn, swap out what the best set would not keep
            var best = bestCards(s, pid);
            if (freeSwap(s, pid)) { var drop = p.policies.FirstOrDefault((x) => !best.Contains(x) && !m.cardsMoved.Contains(x)); if (drop != null) { m.cardsMoved.Add(drop); return new Act { type = "unslot", policy = drop }; } }
            var add = best.FirstOrDefault((x) => !p.policies.Contains(x) && !m.cardsMoved.Contains(x) && string.IsNullOrEmpty(slotBlock(s, pid, x)));
            if (add != null) { m.cardsMoved.Add(add); return new Act { type = "slot", policy = add }; }
        }
        // an emergency on a realm this one does not like, with an army to send: join it
        foreach (var e in s.emergencies)
        {
            if (e.until < s.turn || e.target == pid || atWar(s, pid, e.target) || !hasMet(s, pid, e.target) || regard(s, m, e.target) >= 0) continue;
            if (s.units.Count((u) => u.owner == pid && !isCivilian(u)) < 4 || armyStrength(s, pid) < 0.6 * armyStrength(s, e.target)) continue;
            var a = ok(new Act { type = "declareWar", player = e.target });
            if (a != null) return a;
        }
        // war: declared when the army has picked a rival's city. With time to spare (no cause yet, and the rival is neither about to
        // win nor feared), the formal way: denounce them first, and declare once the denouncement gives cause.
        var target = pickTarget(s, m);
        if (target != null && target.owner != NEUTRAL && !atWar(s, pid, target.owner))
        {
            int o = target.owner;
            bool urgent = s.feared.Contains(o) || EARLY_VICTORIES.Any((k) => nearVictory(k, victoryProgress(s, o)[k]));
            bool waiting = false;
            if (!urgent && causeKind(s, pid, o) == null)
            {
                var d = ok(new Act { type = "denounce", player = o });
                if (d != null) return d;
                waiting = denounceCauseIn(s, pid, o) > 0;
            }
            if (!waiting)
            {
                var a = ok(new Act { type = "declareWar", player = o });
                if (a != null) return a;
            }
        }
        // peace: a long war going nowhere, or one being lost
        foreach (var w in s.wars)
        {
            int o = w.a == pid ? w.b : w.b == pid ? w.a : -1;
            if (o < 0 || Tr(peaceBlock(s, pid, o))) continue;
            int len = s.turn - w.since;
            bool losing = armyStrength(s, pid) < 0.7 * armyStrength(s, o);
            bool stalled = len >= 15 && (target == null || target.owner != o);
            // a war on a realm this one thinks well of is ended sooner
            bool fond = len >= 8 && regard(s, m, o) > 20 && (target == null || target.owner != o);
            // (a realm weary of war wants it over)
            bool weary = s.players[pid].weariness >= WEARY_STEP * 2 && ruleOf(s, pid) != "restless";
            // a war being won is carried on, through more weariness and for longer, until the march is done
            if (pressing(s, m, pid, o))
            {
                if (len >= 60) return new Act { type = "peace", player = o };
                continue;
            }
            if ((len >= 8 && losing) || stalled || fond || (weary && len >= 10) || len >= 30) return new Act { type = "peace", player = o };
        }
        var inc = income(s, pid);
        // trade routes: the richest destination for each city that has none
        if (hasTech(s, pid, "trade") && routesOf(s, pid).Count < routeCapacity(s, pid))
        {
            Act? best = null; double bv = 0;
            foreach (var c in s.cities)
            {
                if (c.owner != pid || routeFrom(s, c.id) != null) continue;
                foreach (var t in routeTargets(s, pid, c))
                {
                    var y = routeYield(s, new Route { owner = pid, from = c.id, to = t.id, toOwner = t.owner, until = 0 });
                    // food and production for a young city at home are worth more than gold
                    double v = y.gold + 1.5 * y.lore + (y.food + y.production) * (t.size <= 4 ? 1.6 : 1.1) + (t.state != null ? 1.5 : 0);
                    if (v > bv) { bv = v; best = new Act { type = "route", from = c.id, to = t.id }; }
                }
            }
            if (best != null && !Tr(canDo(s, best))) return best;
        }
        // trade: buy a resource the army needs and lacks, sell from a full store
        if (hasTech(s, pid, "trade"))
        {
            var si = stockIncome(s, pid);
            var others = new List<Player>();
            foreach (var o in s.players) if (o.id != pid && o.alive) others.Add(o);
            bool rested(int o) => s.players[o].ai || s.turn - (p.dealt != null && p.dealt.TryGetValue(o, out var dt) ? dt : -99) >= 10;
            foreach (string r in STRATEGICS)
            {
                if (!aiDealsIn(r)) continue;
                var lot = new Bundle { kind = r, n = TRADE_LOT };
                // crystal is wanted by a realm that knows, or is studying, a spell that draws on it
                bool wanted = r == "crystal" && (p.spells.Any((id) => SPELL_BY_ID[id].crystal > 0) || (p.study != null && SPELL_BY_ID[p.study].crystal > 0));
                if (r != "crystal") foreach (string t in UNITS.Keys)
                {
                    var d = unitDefFor(p.race, t);
                    if ((d.needs != null ? d.needs.Get(r, 0) : 0) > 0 && (!Tr(d.tech) || p.techs.Contains(d.tech!)) && raceCanTrain(p.race, t)) { wanted = true; break; }
                }
                // buy what the army lacks, and above all what it has run out of
                if ((wanted && p.stock[r] < TRADE_LOT && si[r] == 0) || p.@short.Contains(r))
                {
                    foreach (var o in others)
                    {
                        if (!rested(o.id) || o.stock[r] < 2 * TRADE_LOT || regard(s, m, o.id) < TRADE_OPINION) continue;
                        // tradeQuote(...)! : a null quote counts as 0 in the TypeScript's comparison
                        double price = o.ai ? (tradeQuote(s, pid, o.id, "buy", r) ?? 0) : Js.Round(GOOD_VALUE[r] * TRADE_LOT * 1.25);
                        if (price > p.gold - 60)
                        {
                            // short of gold at hand but with an income: pay for it over ten turns instead (the deal table's gold each turn)
                            if (!o.ai || inc.gold < 4) continue;
                            var terms = new DealTerms { turns = DEAL_TURNS[0] };
                            terms.get.goods[r] = TRADE_LOT;
                            terms.give.perTurn = Math.Ceiling(price / (DEAL_TURNS[0] * PER_TURN_WORTH));
                            if (terms.give.perTurn > inc.gold - 2 || (s.payments ?? new()).Any((x) => x.from == pid)) continue;
                            var pa = new Act { type = "propose", player = o.id, terms = terms };
                            if (!Tr(canDo(s, pa))) return pa;
                            continue;
                        }
                        var a = new Act { type = "trade", player = o.id, give = new Bundle { kind = "gold", n = price }, get = lot };
                        if (!Tr(canDo(s, a))) return a;
                    }
                }
                if (p.stock[r] >= 15 && si[r] > 0 && !(r == "crystal" && wanted && p.stock[r] < 18))
                {
                    foreach (var o in others)
                    {
                        if (!rested(o.id) || o.stock[r] >= 2 * TRADE_LOT || regard(s, m, o.id) < TRADE_OPINION) continue;
                        double price = o.ai ? (tradeQuote(s, pid, o.id, "sell", r) ?? 0) : GOOD_VALUE[r] * TRADE_LOT;
                        if (price < GOOD_VALUE[r] * TRADE_LOT * 0.75) continue;
                        var a = new Act { type = "trade", player = o.id, give = lot, get = new Bundle { kind = "gold", n = price } };
                        if (!Tr(canDo(s, a))) return a;
                    }
                }
            }
        }
        // gifts: spare gold wins a city-state over
        if (inc.gold >= 3 && p.gold >= giftCost(age(s)) + 90)
        {
            City? best = null; double bv = -1;
            foreach (var c in cityStates(s))
            {
                if (Tr(giftBlock(s, pid, c)) || standing(s, c, pid) == "ally") continue;
                var infl = c.state!.influence;
                double top = 0;
                for (int k = 0; k < infl.Count; k++) if (k != pid && infl[k] > top) top = infl[k];
                double v = infl[pid] - top * 0.5;
                if (v > bv) { bv = v; best = c; }
            }
            if (best != null) return new Act { type = "gift", city = best.id };
        }
        // goodwill: gold to a stronger neighbour who is no friend, or to a realm a little short of a pact; and a pact where one can be had
        {
            double mineArmy = armyStrength(s, pid);
            bool warring = s.wars.Any((w) => w.a == pid || w.b == pid);
            var peers = s.players.Where((o) => o.id != pid && o.alive && !atWar(s, pid, o.id) && hasMet(s, pid, o.id)).ToList();
            foreach (var o in peers)
            {
                if (pactUntil(s, pid, o.id) != 0 || (target != null && target.owner == o.id) || regard(s, m, o.id) < 5) continue;
                // a pact with anyone we think well enough of; never with a leader we fear
                if (s.feared.Contains(o.id)) continue;
                var a = ok(new Act { type = "pact", player = o.id });
                if (a != null) return a;
            }
            // an alliance with a realm under pact that thinks well of us: military in war, research with one that knows more, else trade
            foreach (var o in peers)
            {
                if (pactUntil(s, pid, o.id) == 0 || allianceOf(s, pid, o.id) != null || regard(s, m, o.id) < 10 || s.feared.Contains(o.id)) continue;
                string kind = warring ? "military" : s.players[o.id].techs.Count > p.techs.Count ? "research" : "trade";
                var a = ok(new Act { type = "ally", player = o.id, job = kind });
                if (a != null) return a;
            }
            // an envoy to a realm met and not hostile, when gold is spare: it pleases them, and shows more of them
            if (inc.gold >= 2 && p.gold >= envoyCost(s) + AI_ENVOY_PURSE)
                foreach (var o in peers)
                {
                    if (target != null && target.owner == o.id) continue;
                    var a = ok(new Act { type = "envoy", player = o.id });
                    if (a != null) return a;
                }
            if (!m.gifted && inc.gold >= 3 && p.gold >= AI_GIFT_PURSE)
            {
                int best = -1; double bv = 0;
                foreach (var o in peers)
                {
                    if (pactUntil(s, pid, o.id) != 0 || (target != null && target.owner == o.id) || s.feared.Contains(o.id)) continue;
                    double their = opinion(s, o.id, pid);
                    if (their >= PACT_AT) continue;
                    if (giftStanding(s, o.id, pid) + giftOpinion(AI_GIFT) > OPINION_GIFT_CAP) continue;
                    double theirArmy = armyStrength(s, o.id);
                    bool strong = theirArmy > 1.2 * mineArmy;
                    if (their < -30 || (!strong && their < PACT_AT - 15)) continue;
                    double v = theirArmy / Math.Max(1, mineArmy) + (their >= PACT_AT - 15 ? 1 : 0);
                    if (v > bv) { bv = v; best = o.id; }
                }
                m.gifted = true;
                if (best >= 0) { var a = ok(new Act { type = "giftGold", player = best, gold = AI_GIFT }); if (a != null) return a; }
            }
        }
        m.realmed = true;
        return null;
    }
    /// Gold a computer player sends as a gift, and the purse it must hold before it sends any.
    const int AI_GIFT = 100;
    const double AI_GIFT_PURSE = 220;
    /// Gold a computer player keeps back after paying for an envoy.
    const double AI_ENVOY_PURSE = 80;
    static Act? spellPhase(State s, Memo m)
    {
        int pid = s.current; var p = s.players[pid];
        if (m.spelled || p.casts >= castsAllowed(s, pid)) return null;
        var known = new HashSet<string>(p.spells);
        if (known.Count == 0) { m.spelled = true; return null; }
        double reserve = p.race == "darkelves" ? 40 : 0;
        bool keepCrystal = p.spells.Any((id) => SPELL_BY_ID[id].tier == 4);
        Act? can(string spell, int x, int y, double spare = 0)
        {
            if (!known.Contains(spell) || p.mana - spellCost(s, pid, spell) < reserve + spare) return null;
            // crystal is kept back for the great spells: a tier 3 spell is cast only if 2 crystal would be left for a tier 4 one it knows
            if (keepCrystal && SPELL_BY_ID[spell].tier == 3 && p.stock["crystal"] - SPELL_BY_ID[spell].crystal < 2) return null;
            var a = new Act { type = "cast", spell = spell, x = x, y = y };
            return !Tr(canDo(s, a)) ? a : null;
        }
        var mine = citiesOf(s, pid);
        // dread: lift it when it is high or our own share of it is; add to it only while it is low and thralls are not drawn to us
        if (s.dark.dread >= 40 || p.taint >= 10) { var a = can("hallow", 0, 0); if (a != null) return a; }
        bool shadow = s.dark.fallen || (s.dark.dread < CAST_DREAD_HIGH && !(s.dark.city != null && mostTainted(s) == pid));
        foreach (var c in mine)
        {
            var foes = enemiesNear(s, pid, c.x, c.y, 5);
            foreach (var e in foes)
            {
                Act? a = Tr(e.roams) ? can("banish", e.x, e.y) : null;
                if (a == null && known.Contains("meteor"))
                {
                    var hit = meteorHits(s, pid, e.x, e.y);
                    if (hit.units.Sum((h) => Math.Min(h.damage, h.unit.hp)) >= 55) a = can("meteor", e.x, e.y);
                }
                a ??= e.hp <= 30 || Tr(e.roams) ? can("firebolt", e.x, e.y) : null;
                if (a != null) return a;
            }
            if (foes.Count == 0) continue;
            // thralls at the gates may be turned; a wall of flame goes where the nearest enemy would step next
            if (shadow && known.Contains("dominion") && dominionThralls(s, c.x, c.y).Count >= 2) { var a = can("dominion", c.x, c.y); if (a != null) return a; }
            int ci = idx(s, c.x, c.y);
            if (known.Contains("flamewall") && !neighbors(s, ci).Any((n) => burning(s, n, pid)))
            {
                var e = Js.Sorted(foes, (a, b) => { double d = dist(s, a.x, a.y, c.x, c.y) - dist(s, b.x, b.y, c.x, c.y); return d != 0 ? d : a.id - b.id; })[0];
                var steps = Js.Sorted(neighbors(s, ci).Where((n) => isOpenLand(s.tiles[n]) && !s.units.Any((u) => idx(s, u.x, u.y) == n)),
                    (a, b) => { double d = dist(s, a % s.w, a / s.w, e.x, e.y) - dist(s, b % s.w, b / s.w, e.x, e.y); return d != 0 ? d : a - b; });
                if (steps.Count > 0 && dist(s, e.x, e.y, c.x, c.y) >= 2) { var a = can("flamewall", steps[0] % s.w, steps[0] / s.w); if (a != null) return a; }
            }
            if (shadow && foes.Count >= 2 && known.Contains("raisethrall"))
            {
                foreach (int n in neighbors(s, ci)) { var a = can("raisethrall", n % s.w, n / s.w); if (a != null) return a; }
            }
        }
        foreach (var u in s.units) if (u.owner == pid && !isCivilian(u) && u.bound == null && u.hp <= 50) { var a = can("mend", u.x, u.y); if (a != null) return a; }
        // the newer spells: a blessing on a soldier in the thick of it, a curse or a drain on the foe beside it, fire where they gather,
        // the forge kindled where a wonder is raised, and blight purged
        foreach (var u in s.units)
        {
            if (u.owner != pid || isCivilian(u) || u.bound != null) continue;
            var near = enemiesNear(s, pid, u.x, u.y, 1);
            if (near.Count == 0) continue;
            var a = (u.hp <= 70 ? can("bless", u.x, u.y, 20) : null) ?? can("drain", near[0].x, near[0].y, 20) ?? can("curse", near[0].x, near[0].y, 20);
            if (a == null && near.Count >= 2) a = can("fireball", near[0].x, near[0].y, 20);
            if (a != null) return a;
        }
        foreach (var c in mine)
        {
            Act? a = c.queue.Count > 0 && c.queue[0].kind == "wonder" ? can("kindle", c.x, c.y, 30) : null;
            a ??= (c.blightedUntil ?? -1) >= s.turn ? can("purify", c.x, c.y, 20) : null;
            if (a != null) return a;
        }
        // a city whose loyalty is draining is given sanctuary
        if (known.Contains("sanctuary")) foreach (var c in mine) if (!c.capital && c.loyalty < 50 && loyaltyOf(s, m, c).total < 0) { var a = can("sanctuary", c.x, c.y); if (a != null) return a; }
        // the war: a call to arms as the army closes, and fire, blight and doubt on the city it marches on
        var target = pickTarget(s, m);
        if (target != null)
        {
            var closing = armyOf(s, pid).Where((u) => dist(s, u.x, u.y, target.x, target.y) <= 4).ToList();
            int close = closing.Count;
            if (target.owner != NEUTRAL && atWar(s, pid, target.owner))
            {
                if (close >= 3) { var a = can("warcall", 0, 0) ?? can("foresight", 0, 0, 40); if (a != null) return a; }
                {
                    var a = (target.hp > 60 && close >= 2 ? can("meteor", target.x, target.y) : null) ?? (target.loyalty < 60 && !target.capital ? can("sway", target.x, target.y) : null)
                        ?? (shadow ? can("blight", target.x, target.y, 30) : null);
                    if (a != null) return a;
                }
                if (close >= 3 && known.Contains("veil"))
                {
                    var lead = closing.Where((u) => (u.veiled ?? 0) < s.turn).OrderBy((u) => u.id).FirstOrDefault();
                    var v = lead != null ? can("veil", lead.x, lead.y, 30) : null;
                    if (v != null) return v;
                }
                if (close >= 2 && known.Contains("haste"))
                {
                    // the soldier furthest back is hurried up to the walls
                    var last = armyOf(s, pid).Where((u) => { int d = dist(s, u.x, u.y, target.x, target.y); return d >= 3 && d <= 6 && u.moves > 0 && !unitDef(s, u).hero; }).OrderBy((u) => u.id).FirstOrDefault();
                    var h = last != null ? can("haste", last.x, last.y, 40) : null;
                    if (h != null) return h;
                }
            }
            else if (target.dark && close >= 3)
            {
                var a = can("warcall", 0, 0) ?? (target.hp > 60 ? can("meteor", target.x, target.y) : null);
                if (a != null) return a;
            }
        }
        // spare mana: spoil an enemy's land, mend our own, bless a harvest, and look about (Scry shows a computer player nothing it can use, so it never casts it)
        if (p.mana >= reserve + 60)
        {
            if (shadow && known.Contains("wither") && s.wars.Any((w) => w.a == pid || w.b == pid)) foreach (var c in mine) foreach (int i in within(s, c.x, c.y, 4))
            {
                if (!Tr(s.tiles[i].improvement) || s.tiles[i].pillaged) continue;
                var a = can("wither", i % s.w, i / s.w, 40);
                if (a != null) return a;
            }
            // mend what was pillaged
            if (known.Contains("regrowth")) foreach (var c in mine) foreach (int i in within(s, c.x, c.y, 3))
            {
                var t = s.tiles[i];
                if (tileOwner(s, t) != pid) continue;
                if (!(Tr(t.improvement) && t.pillaged)) continue;
                var a = can("regrowth", i % s.w, i / s.w, 20);
                if (a != null) return a;
            }
            {
                var roomy = new List<City>();
                foreach (var x in mine) if (x.size < housing(s, x).total - 1) roomy.Add(x);
                Js.Sort(roomy, (a, b) => b.size - a.size);
                var c = roomy.Count > 0 ? roomy[0] : null;
                var act = c != null ? can("harvest", c.x, c.y) : null;
                if (act != null) return act;
            }
            if (known.Contains("farsight") && p.mana >= reserve + 100) foreach (var c in mine)
            {
                // unknown ground on the edge of reach is mapped
                int best = -1, bn = 5;
                foreach (int i in within(s, c.x, c.y, SPELL_RANGE))
                {
                    if (dist(s, c.x, c.y, i % s.w, i / s.w) != SPELL_RANGE) continue;
                    int n = 0;
                    foreach (int k in within(s, i % s.w, i / s.w, 4)) if (p.explored[k] == 0) n++;
                    if (n > bn) { bn = n; best = i; }
                }
                var a = best >= 0 ? can("farsight", best % s.w, best / s.w, 80) : null;
                if (a != null) return a;
            }
        }
        m.spelled = true;
        return null;
    }
    /// Where a unit exploring should head: of the known ground it can walk to, the place that would show the most unknown tiles
    /// for the time it takes to get there (a ruin counts extra), away from danger and from where the realm's other explorers are
    /// already going. The choice is the same each time it is asked while nothing changes, so an explorer keeps to its course
    /// from turn to turn instead of wandering. -1 when nothing new can be reached.
    static int exploreGoal(State s, Memo m, Unit u, City? leash, bool sea = false)
    {
        var e = s.players[u.owner].explored;
        var d = unitDef(s, u);
        int sight = unitSight(s, u), here = idx(s, u.x, u.y), N = s.tiles.Count;
        string walk = walkOf(s, u.owner);
        bool scout = d.cls == "scout", naval = d.cls == "naval";
        // known hostile soldiers and beasts' lairs are given room
        // (a tile it could step up to and strike is a long way round; the tile it stands on is no way at all)
        // (a city-state's guards and a lair's keepers stay put and are no danger to pass; nobody walks into another's city or through
        // another's soldiers, so those tiles are no way at all)
        var danger = new HashSet<int>(); var held = new HashSet<int>();
        foreach (var c in s.cities) if (c.owner != u.owner) held.Add(idx(s, c.x, c.y));
        foreach (var o in s.units)
        {
            if (o.owner == u.owner || isCivilian(o) || !canSeeUnit(s, u.owner, o)) continue;
            held.Add(idx(s, o.x, o.y));
            if (hostile(s, o.owner, u.owner) && !(o.owner == NEUTRAL && !Tr(o.roams))) foreach (int k in within(s, o.x, o.y, 2)) danger.Add(k);
        }
        // time to each known tile, in turns' worth of moves (a scout crosses hills and woods as fast as grass)
        double moves = Math.Max(1, d.move);
        var cost = new double[N]; Array.Fill(cost, -1); cost[here] = 0;
        var open = new PriorityQueue<int, double>(); open.Enqueue(here, 0);
        const double FAR = 150;
        while (open.TryDequeue(out int c, out double cc))
        {
            if (cc > cost[c] + 1e-9) continue;
            foreach (int n in neighbors(s, c))
            {
                var t = s.tiles[n];
                if (e[n] == 0) continue;
                // (a ship sails the water its owner can sail, and nothing else)
                bool ok = naval ? sailable(s, u.owner, t)
                    : d.flying || isOpenLand(t) || (walk == "dwarf" && t.terrain == "mountain") || (walk == "lizard" && t.terrain == "coast") || (walk == "giant" && t.terrain == "glacier")
                    || (sea && isWater(t) && t.terrain != "ocean" && t.terrain != "packice");
                if (!ok || held.Contains(n)) continue;
                double step = d.flying || naval ? 1 : t.terrain == "mountain" ? 3 : t.terrain == "glacier" ? 2 : t.road && s.tiles[c].road ? 0.5 : !scout && (t.hills || isWoods(t)) ? 2 : t.feature == "marsh" && walk != "lizard" ? 2 : 1;
                // (by boat: a turn's slow going to board, then a tile a move)
                if (sea && isWater(t) && !isWater(s.tiles[c])) step = moves;
                double nc = cc + step + (danger.Contains(n) ? 4 : 0);
                if (nc > FAR || (cost[n] >= 0 && cost[n] <= nc + 1e-9)) continue;
                cost[n] = nc; open.Enqueue(n, nc);
            }
        }
        if (!m.exploreGoals.TryGetValue(u.owner, out var claimed)) m.exploreGoals[u.owner] = claimed = new Dictionary<int, int>();
        int best = -1; double bv = 0;
        for (int i = 0; i < N; i++)
        {
            if (cost[i] < 0 || i == here) continue;
            int x = i % s.w, y = i / s.w;
            if (leash != null && dist(s, leash.x, leash.y, x, y) > 7) continue;
            var t = s.tiles[i];
            double gain = 0;
            foreach (int k in within(s, x, y, sight)) if (e[k] == 0) gain++;
            if (t.ruin) gain += 6;
            if (gain <= 0 || danger.Contains(i)) continue;
            // ground another explorer is already bound for is worth less
            foreach (var kv in claimed)
                if (kv.Key != u.id && dist(s, kv.Value % s.w, kv.Value / s.w, x, y) <= sight * 2) { gain *= 0.35; break; }
            double v = gain / (cost[i] / moves + 1);
            if (v > bv + 1e-9) { bv = v; best = i; }
        }
        if (best >= 0) claimed[u.id] = best; else claimed.Remove(u.id);
        return best;
    }
    static Act? explore(State s, Memo m, Unit u, Occupancy occ, City? leash = null)
    {
        int goal = exploreGoal(s, m, u, leash);
        var d = unitDef(s, u);
        // nothing left on this shore: once the realm can sail, the boats take it to unknown land across the water
        if (goal < 0 && leash == null && !d.flying && d.cls != "naval" && hasTech(s, u.owner, "sailing"))
        {
            goal = exploreGoal(s, m, u, null, true);
            return goal < 0 ? null : stepToward(s, m, u, goal, occ);
        }
        if (goal < 0) return null;
        // the way there: the reachable tile nearest the goal by walking (no boats), or for a ship by sailing, the one that already
        // shows most on a tie
        var e = s.players[u.owner].explored;
        bool naval = d.cls == "naval";
        short[]? f = d.flying ? null : naval ? seaField(s, goal, u.owner) : field(s, m, goal, walkOf(s, u.owner));
        int here = idx(s, u.x, u.y), gx = goal % s.w, gy = goal / s.w;
        int Far(int i) { int r = f != null ? f[i] : dist(s, i % s.w, i / s.w, gx, gy); return r < 0 ? 9999 : r; }
        // (ending a move where a foe can reach it costs as much as a long way round)
        int Threat(int x, int y) => enemiesNear(s, u.owner, x, y, 1).Count > 0 ? 6 : enemiesNear(s, u.owner, x, y, 2).Count > 0 ? 4 : 0;
        int best = here, bf = Far(here) + Threat(u.x, u.y); double bt = 0;
        foreach (var kv in reachable(s, u, occ))
        {
            int i = kv.Key;
            if (naval ? !isWater(s.tiles[i]) : !d.flying && isWater(s.tiles[i]) && !(walkOf(s, u.owner) == "lizard" && s.tiles[i].terrain == "coast")) continue;
            if (boards(s, occ, u, i)) continue;
            int fi = Far(i) + Threat(i % s.w, i / s.w);
            if (fi > bf) continue;
            double tie = kv.Value * 0.01;
            if (fi == bf) { foreach (int k in within(s, i % s.w, i / s.w, unitSight(s, u))) if (e[k] == 0) tie += 1; if (tie <= bt + 1e-9 || i == here) continue; }
            best = i; bf = fi; bt = tie;
        }
        return best == here ? null : new Act { type = "move", unit = u.id, x = best % s.w, y = best / s.w };
    }

    /// Steps by sea from every tile to `goal` over the water `pid` can sail; -1 where a ship cannot get there.
    static short[] seaField(State s, int goal, int pid)
    {
        var f = new short[s.w * s.h]; Array.Fill(f, (short)-1); f[goal] = 0;
        var q = new Queue<int>(); q.Enqueue(goal);
        while (q.Count > 0)
        {
            int c = q.Dequeue();
            foreach (int n in neighbors(s, c))
                if (f[n] < 0 && sailable(s, pid, s.tiles[n])) { f[n] = (short)(f[c] + 1); q.Enqueue(n); }
        }
        return f;
    }

    /// Where a unit exploring on its own is headed now, or -1.
    public static int exploreTarget(State s, Unit u) { var m = getMemo(s); int g = exploreGoal(s, m, u, null); return g >= 0 || !hasTech(s, u.owner, "sailing") ? g : exploreGoal(s, m, u, null, true); }

    /// The next move of a unit exploring on its own, or null when it finds nothing new to head for.
    public static Act? exploreStep(State s, Unit u) => explore(s, getMemo(s), u, occupancy(s));


    /// One legal action for the player whose turn it is; `endTurn` when there is nothing better to do.
    /// Corps and armies: two soldiers of a type standing together, both hale, join when the realm has three or more of that type.
    static Act? mergePhase(State s, int pid)
    {
        if (!hasTech(s, pid, "drill")) return null;
        var mine = s.units.Where((u) => u.owner == pid && !isCivilian(u) && u.carrier == null && !u.embarked && u.hp >= 70).ToList();
        foreach (var g in mine.GroupBy((u) => u.type))
        {
            if (s.units.Count((u) => u.owner == pid && u.type == g.Key) < 3) continue;
            foreach (var u in g.Where((x) => x.corps == 0 && x.moves > 0))
                foreach (var into in g.OrderByDescending((x) => x.corps).ThenByDescending((x) => x.xp))
                    if (into != u && mergeBlock(s, u, into) == null) return new Act { type = "merge", unit = u.id, target = into.id };
        }
        return null;
    }
    /// What a computer player does with a city it has just taken. A seat of power is always kept (it counts towards Conquest);
    /// a city founded by a friend is given back; a conqueror sacks small towns, and burns a lone village far from its own land.
    static string aiFate(State s, Memo m, City c)
    {
        int pid = s.current; var p = s.players[pid];
        if (c.seat != null) return "keep";
        int? back = returnTo(s, c, pid);
        if (back != null && !atWar(s, pid, back.Value) && regard(s, m, back.Value) >= 25) return "return";
        int near = 99;
        foreach (var o in s.cities) if (o.owner == pid && o != c) near = Math.Min(near, dist(s, o.x, o.y, c.x, c.y));
        if (conqueror(p) && c.size <= 1 && near > 7 && fateBlock(s, pid, c, "burn") == null) return "burn";
        if ((conqueror(p) && c.size <= 3) || (p.gold < 40 && c.size <= 2)) return "sack";
        return "keep";
    }
    public static Act aiNextAction(State s)
    {
        var m = getMemo(s);
        int pid = s.current; var p = s.players[pid];
        if (++m.guard > 4000) return new Act { type = "endTurn" };
        foreach (var c in s.cities) if (c.fateFor == pid) return new Act { type = "fate", city = c.id, fate = aiFate(s, m, c) };
        if (!Tr(p.research))
        {
            string? t = pickResearch(s, m);
            if (Tr(t)) return new Act { type = "research", tech = t };
        }
        if (p.study == null)
        {
            string? sp = pickStudy(s, m);
            if (Tr(sp)) { var a = new Act { type = "study", spell = sp }; if (!Tr(canDo(s, a))) return a; }
        }
        foreach (var u in s.units)
        {
            if (u.owner != pid || !promoOwed(u)) continue;
            var c = promoChoices(s, u);
            if (c.Count > 0) return new Act { type = "promote", unit = u.id, promo = c[p.difficulty == "easy" ? (int)Math.Floor(aiRand(m) * c.Count) : 0].id };
        }
        var ma = mergePhase(s, pid);
        if (ma != null) return ma;
        var ca = cityPhase(s, m);
        if (ca != null) return ca;
        var ra = realmPhase(s, m);
        if (ra != null) return ra;
        var sa = spellPhase(s, m);
        if (sa != null) return sa;
        var occ = occupancy(s);
        planFerries(s, m);
        // ships first, so that one can come alongside before those waiting for it move; then everyone else
        for (int pass = 0; pass < 2; pass++)
        foreach (var u in s.units)
        {
            if (u.owner != pid || m.done.Contains(u.id)) continue;
            bool ship = unitDef(s, u).cls == "naval";
            if (ship != (pass == 0)) continue;
            Act? a = null;
            if (u.carrier != null) a = cargoAction(s, m, u, occ);
            else if (u.type == "settler") a = settlerAction(s, m, u, occ);
            else if (u.type == "builder") a = builderAction(s, m, u, occ);
            else if (unitDef(s, u).cls == "naval") a = navalAction(s, m, u, occ);
            else a = soldierAction(s, m, u, occ);
            if (a != null && !Tr(canDo(s, a)))
            {
                if (a.type == "move") m.moved.Add(u.id);
                return a;
            }
            m.done.Add(u.id);
        }
        return new Act { type = "endTurn" };
    }
}
