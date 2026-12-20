// Port of src/engine/economy.ts
namespace Meridian.Core;

/// The TypeScript [string, number] pair used in breakdown lists: [0] is label, [1] is n.
public class Line
{
    public string label = "";
    public double n;
    public Line() { }
    public Line(string label, double n) { this.label = label; this.n = n; }
}
public class Housing { public int total; public List<Line> lines = new(); }
/// What a route yields: gold and lore to its origin; food and production to its destination (a route at home feeds a city).
public class RouteYield { public double gold; public double lore; public double food; public double production; public bool raided; public bool domestic; }
public class Content { public int need; public double supply; public double balance; public List<Line> lines = new(); }
public class CityYields
{
    public JsMap<double> total = null!;
    /// Keys: food, production, gold, lore, culture, mana.
    public JsMap<List<Line>> lines = new();
    public List<int> worked = new();
    /// Percentage change applied to every yield (contentment, restlessness, difficulty).
    public double percent;
    public List<Line> percentLines = new();
    public Content content = new();
    public bool unrest;
    /// Loyalty below 30: a quarter of every yield is lost.
    public bool restless;
    /// A changed government: no culture or lore.
    public bool turmoil;
}
/// What an improvement gains from what stands around it: [yield, amount, why].
public class ImprovementBonus { public string yield = ""; public double n; public string why = ""; }
/// What a quarter would give on a tile. key is a yield, or "strength" for a Garrison.
public class QuarterPreview { public string key = ""; public double n; }
public class Upkeep { public double gold; public double mana; }
public class Income { public double gold; public double lore; public double mana; public double culture; }
public class FameBreakdown
{
    public double population, techs, quarters, buildings, conquest, awards, wonders, allies, policies, shadow;
}

public static partial class Engine
{
    /// What a worked tile gives its city.
    public static JsMap<double> tileYield(State s, int owner, Tile t)
    {
        var y = zeroYields();
        var rule = ruleOf(s, owner);
        switch (t.terrain)
        {
            case "grassland": y["food"] = 2; break;
            case "plains": y["food"] = 1; y["production"] = 1; break;
            case "tundra": y["food"] = 1; if (rule == "giants") { y["food"] += 1; y["production"] += 1; } break;
            case "coast": y["food"] = 1; y["gold"] = 1; if (rule == "tidal" && tidalHarbour(s, t)) y["production"] += 1; break;
            case "ocean": y["food"] = 1; if (rule == "tidal" && tidalHarbour(s, t)) y["production"] += 1; break;
            case "desert": if (rule == "caravan") { y["food"] = 1; y["gold"] += 1; } break;
            case "glacier": if (rule == "giants") { y["food"] = 1; y["production"] = 2; } break;
            case "mountain":
                if (t.volcano) y["production"] = rule == "mountains" ? 4 : 3;
                else if (rule == "mountains") y["production"] = 2;
                break;
            default: break; // desert, glacier and pack ice give nothing
        }
        switch (t.feature)
        {
            case "forest": y["food"] = 1; y["production"] = 1; break;
            case "marsh": y["food"] = 1; y["production"] = 0; if (rule == "amphibious") { y["food"] += 1; y["production"] += 1; } break;
            case "jungle": y["food"] = 2; y["production"] = rule == "amphibious" ? 1 : 0; break;
            case "oasis": y["food"] = 3; y["production"] = 0; y["gold"] += 1; break; // (the Ashari already took +1 gold for the desert)
            case "ashfield": y["food"] = 0; y["production"] = 2; break;
            case "reef": y["production"] += 1; if (rule == "amphibious") y["food"] += 1; break;
            default: break;
        }
        if (t.hills) y["production"] += 1;
        if (t.river) y["gold"] += 1;
        // the Barrowed work their misty moorland, marsh and tundra, the better
        if (rule == "undying" && (t.feature == "marsh" || t.terrain == "tundra")) y["production"] += BARROW_MOOR_PRODUCTION;
        if ((t.regrown ?? 0) >= s.turn) y["food"] += 1;
        // the Sylvaren trade the wood they never clear
        if (rule == "forest" && t.improvement == "lumbercamp" && !t.pillaged) y["gold"] += SYLVAN_CAMP_GOLD;
        if (!string.IsNullOrEmpty(t.improvement) && !t.pillaged)
        {
            var imp = IMPROVEMENTS[t.improvement].yields;
            foreach (var kv in imp) y[kv.Key] += kv.Value;
            if (t.improvement == "farm" && t.resource == "grain") y["food"] += 1;
            if (t.improvement == "mine" && t.resource == "gems") y["gold"] += 1;
            if (t.improvement == "boats" && t.resource == "pearls") y["gold"] += 2;
        }
        return y;
    }

    /// A mountain that touches at least two other mountains is part of a range.
    public static bool isRange(State s, int i) => s.tiles[i].terrain == "mountain" && neighbors(s, i).Count((n) => s.tiles[n].terrain == "mountain") >= 2;
    /// A forest or jungle that touches at least two other such tiles is deep wood.
    public static bool isDeepWood(State s, int i) => isWoods(s.tiles[i]) && neighbors(s, i).Count((n) => isWoods(s.tiles[n])) >= 2;

    /// What an improvement gains from what stands around it: [yield, amount, why], or null.
    public static ImprovementBonus? improvementBonus(State s, int owner, int i)
    {
        var t = s.tiles[i];
        if (string.IsNullOrEmpty(t.improvement) || t.pillaged) return null;
        bool beside(string q) => neighbors(s, i).Any((n) => s.tiles[n].quarter == q && !s.tiles[n].pillaged);
        switch (t.improvement)
        {
            case "farm":
                return hasTech(s, owner, "irrigation") && neighbors(s, i).Count((n) => s.tiles[n].improvement == "farm" && !s.tiles[n].pillaged) >= 2 ? new ImprovementBonus { yield = "food", n = 1, why = "Farms side by side" } : null;
            case "mine": case "quarry": return beside("forge") ? new ImprovementBonus { yield = "production", n = 1, why = "Beside a Forge" } : null;
            case "lumbercamp":
                return hasTech(s, owner, "engineering") && (t.river || neighbors(s, i).Any((n) => s.tiles[n].river)) ? new ImprovementBonus { yield = "production", n = 1, why = "Timber by river" } : null;
            case "pasture": return beside("garrison") ? new ImprovementBonus { yield = "production", n = 1, why = "Beside a Garrison" } : null;
            default: return null;
        }
    }
    /// What the tile at i gives the city that works it: its own yield and what its improvement gains from its neighbours.
    public static JsMap<double> tileYieldAt(State s, int owner, int i)
    {
        var y = tileYield(s, owner, s.tiles[i]);
        var b = improvementBonus(s, owner, i);
        if (b != null) y[b.yield] += b.n;
        return y;
    }

    /// The Nerethi work the sea for +1 production once they know Shipbuilding.
    static bool tidalHarbour(State s, Tile t) => t.city != null && cityById(s, t.city.Value) is City c && c.owner != NEUTRAL && hasTech(s, c.owner, "shipbuilding");

    public static int quarterLimit(State s, City c)
    {
        int per = ruleOf(s, c.owner) == "quarters" ? 2 : 3;
        return 1 + (int)Math.Floor((c.size - 1) / (double)per);
    }

    /// Adjacency bonus a quarter of this type would earn on tile i for city c (already rounded down).
    public static int adjacency(State s, City c, string type, int i)
    {
        double n = 0;
        int centre = idx(s, c.x, c.y);
        foreach (int ni in neighbors(s, i))
        {
            var t = s.tiles[ni];
            string? q = !string.IsNullOrEmpty(t.quarter) && cityQuarterAt(s, ni) ? t.quarter : null;
            bool hasQ = !string.IsNullOrEmpty(q);
            switch (type)
            {
                case "academy":
                    if (t.terrain == "mountain" || t.terrain == "glacier") n += 1 + (isRange(s, ni) ? RANGE_BONUS : 0);
                    else if (isWoods(t)) n += 0.5 + (isDeepWood(s, ni) ? DEEP_WOOD_BONUS : 0);
                    break;
                case "market": if (t.river || t.feature == "oasis") n += 1; if (q == "harbour") n += 1; else if (hasQ) n += 0.5; break;
                case "forge":
                    if (t.volcano) n += 2;
                    else if (t.improvement == "mine" || t.improvement == "quarry" || t.feature == "ashfield") n += 1;
                    else if (t.hills) n += 0.5;
                    if (isRange(s, ni)) n += RANGE_BONUS;
                    break;
                case "sanctum":
                    if (t.feature == "marsh" || t.feature == "jungle" || t.resource == "crystal") n += 1;
                    else if (t.feature == "forest") n += 0.5 + (isDeepWood(s, ni) ? DEEP_WOOD_BONUS : 0);
                    break;
                case "plaza":
                    {
                        // quarters and city centres beside it, and each wonder on a tile beside it
                        var o = ni == centre ? c : s.cities.FirstOrDefault((k) => idx(s, k.x, k.y) == ni);
                        if (hasQ || o != null) n += 1;
                        if (!string.IsNullOrEmpty(t.wonder)) n += 1;
                        break;
                    }
                case "harbour":
                    if (t.resource == "fish" || t.resource == "pearls" || t.feature == "reef" || ni == centre) n += 1;
                    if (t.feature == "reef" && ruleOf(s, c.owner) == "tidal") n += 1;
                    break;
                default: break;
            }
        }
        return (int)Math.Floor(n);
    }
    /// City strength a Garrison quarter on tile i would add: +2 for each adjacent hills or mountain tile.
    public static double garrisonAdjacency(State s, int i)
    {
        double n = 0;
        foreach (int ni in neighbors(s, i)) if (s.tiles[ni].hills || s.tiles[ni].terrain == "mountain") n += 2;
        return n;
    }
    /// City strength from the city's Garrison quarter and the ground around it.
    public static double garrisonStrength(State s, City c)
    {
        var q = c.quarters.FirstOrDefault((x) => x.type == "garrison" && !x.pillaged);
        return q != null ? garrisonAdjacency(s, idx(s, q.x, q.y)) : 0;
    }
    /// What a quarter of this type would give on tile i: its base yield and its surroundings there.
    public static QuarterPreview quarterPreview(State s, City c, string type, int i)
    {
        if (type == "garrison") return new QuarterPreview { key = "strength", n = garrisonAdjacency(s, i) };
        var d = QUARTERS[type];
        string key = d.yieldKey!;
        return new QuarterPreview { key = key, n = d.@base.Get(key, 0) + adjacency(s, c, type, i) };
    }
    static bool cityQuarterAt(State s, int i)
    {
        var t = s.tiles[i];
        return t.quarter != null && t.city != null;
    }

    public static bool hasFreshWater(State s, City c)
    {
        int i = idx(s, c.x, c.y);
        return s.tiles[i].river || neighbors(s, i).Any((n) => s.tiles[n].river || s.tiles[n].feature == "oasis");
    }
    /// True when a volcano stands within 2 tiles of this city.
    public static bool nearVolcano(State s, City c) => within(s, c.x, c.y, 2).Any((i) => s.tiles[i].volcano);
    /// True when an oasis lies in this city's borders.
    public static bool hasOasis(State s, City c) => cityTiles(s, c).Any((i) => s.tiles[i].feature == "oasis");
    public static bool isCoastal(State s, City c) => neighbors(s, idx(s, c.x, c.y)).Any((n) => isWater(s.tiles[n]));

    /// Tiles this city owns (within 3 of it).
    public static List<int> cityTiles(State s, City c)
    {
        return within(s, c.x, c.y, 3).Where((i) => s.tiles[i].city == c.id).ToList();
    }

    public static Housing housing(State s, City c)
    {
        var lines = new List<Line> { new Line("Base", 2) };
        bool fresh = hasFreshWater(s, c);
        if (fresh) lines.Add(new Line("Fresh water", 3));
        else if (isCoastal(s, c)) lines.Add(new Line("Coast", 1));
        double farms = 0;
        foreach (int i in cityTiles(s, c))
        {
            var t = s.tiles[i];
            if (!string.IsNullOrEmpty(t.improvement) && !t.pillaged && (IMPROVEMENTS[t.improvement].housing ?? 0) != 0) farms += IMPROVEMENTS[t.improvement].housing!.Value;
        }
        if (farms != 0) lines.Add(new Line("Farms, pastures and boats", farms));
        var race = raceOf(s, c.owner);
        foreach (var id in c.buildings)
        {
            var d = buildingDefFor(race, id);
            double h = d.housing ?? 0;
            if (id == "aqueduct" && !fresh) h = 4;
            if (!string.IsNullOrEmpty(d.quarter) && !activeQuarter(c, d.quarter)) h = 0;
            if (h != 0) lines.Add(new Line(d.name, h));
        }
        foreach (var id in c.wonders ?? new List<string>()) if ((WONDER_BY_ID[id].housing ?? 0) != 0) lines.Add(new Line(WONDER_BY_ID[id].name, WONDER_BY_ID[id].housing!.Value));
        // the Ardeni live packed around their quarters
        if (c.owner != NEUTRAL && ruleOf(s, c.owner) == "quarters" && c.quarters.Count > 0) lines.Add(new Line("Quarters", c.quarters.Count * ARDENI_QUARTER_HOUSING));
        return new Housing { total = (int)Math.Floor(lines.Aggregate(0.0, (n, l) => n + l.n)), lines = lines };
    }
    /// How a city-state regards a player: an ally has the most influence of anyone, and at least 60. Returns ally | friend | none.
    public static string standing(State s, City c, int pid)
    {
        if (c.state == null || c.owner != NEUTRAL || pid == NEUTRAL) return "none";
        double mine = pid >= 0 && pid < c.state.influence.Count ? c.state.influence[pid] : 0;
        if (mine < FRIEND_AT) return "none";
        if (mine >= ALLY_AT && c.state.influence.Select((v, k) => k == pid || v < mine || (v == mine && c.state!.ally == pid)).All((x) => x)) return "ally";
        return "friend";
    }
    static readonly Dictionary<string, (string k, double f, double al)> STATE_GIFT = new()
    {
        { "trade", ("gold", 2, 5) }, { "lore", ("lore", 2, 4) }, { "arms", ("production", 1, 2) }, { "arcane", ("mana", 2, 4) },
    };
    /// True when a raider, a thrall or a soldier of a realm at war with the route's owner stands on its path or beside it, or
    /// within 2 tiles of either end.
    public static bool routeRaided(State s, Route r, City from, City to)
    {
        foreach (var u in s.units)
        {
            bool hostile = !string.IsNullOrEmpty(u.roams) || (u.owner != NEUTRAL && u.owner != r.owner && !isCivilian(u) && atWar(s, u.owner, r.owner));
            if (!hostile) continue;
            if (dist(s, u.x, u.y, from.x, from.y) <= 2 || dist(s, u.x, u.y, to.x, to.y) <= 2) return true;
            foreach (int i in r.path) if (dist(s, u.x, u.y, i % s.w, i / s.w) <= 1) return true;
        }
        return false;
    }
    /// What a trade route yields each turn. At home it feeds its destination: food and production, more with a Harbour or a Forge
    /// there, and a little gold to its origin. Abroad it earns its origin gold by the destination's Markets and Harbour, and lore
    /// from a realm that knows more. Raiders on the way stop it.
    public static RouteYield routeYield(State s, Route r)
    {
        City? from = cityById(s, r.from), to = cityById(s, r.to);
        if (from == null || to == null) return new RouteYield();
        bool domestic = to.owner == r.owner;
        if (routeRaided(s, r, from, to)) return new RouteYield { raided = true, domestic = domestic };
        double extra = (hasPolicy(s, r.owner, "caravans") ? 1 : 0) + (hasGov(s, r.owner, "commonwealth") ? 2 : 0) + (hasOasis(s, from) || hasOasis(s, to) ? 1 : 0);
        var y = new RouteYield { domestic = domestic };
        if (domestic)
        {
            y.gold = 1 + extra;
            y.food = ROUTE_HOME_FOOD + (activeQuarter(to, "harbour") ? 1 : 0);
            y.production = ROUTE_HOME_PRODUCTION + (activeQuarter(to, "forge") ? 1 : 0);
        }
        else
        {
            y.gold = (to.owner != NEUTRAL && allianceOf(s, r.owner, to.owner)?.kind == "trade" ? 2 : 0) + 2 + Math.Floor(dist(s, from.x, from.y, to.x, to.y) / 4.0) + 2 * to.quarters.Count((q) => q.type == "market" && !q.pillaged) + (activeQuarter(to, "harbour") ? 1 : 0) + extra;
            y.lore = to.owner != NEUTRAL && s.players[to.owner].techs.Count > s.players[r.owner].techs.Count ? 1 : 0;
            if (to.owner == NEUTRAL && to.state?.kind == "lore") y.lore = 1;
        }
        if (ruleOf(s, r.owner) == "caravan") y.gold = Math.Floor(y.gold * CARAVAN_ROUTE_GOLD);
        return y;
    }
    public static bool activeQuarter(City c, string type) => c.quarters.Any((q) => q.type == type && !q.pillaged);

    /// Distinct luxuries a player has improved and can see.
    public static List<string> luxuries(State s, int pid)
    {
        var seen = new HashSet<string>();
        var list = new List<string>();
        foreach (var c in s.cities)
        {
            if (c.owner != pid) continue;
            foreach (int i in cityTiles(s, c))
            {
                var t = s.tiles[i];
                if (!string.IsNullOrEmpty(t.resource) && RESOURCE_KIND[t.resource] == "luxury" && !string.IsNullOrEmpty(t.improvement) && !t.pillaged) { if (seen.Add(t.resource)) list.Add(t.resource); }
            }
        }
        Js.SortStrings(list);
        return list;
    }

    /// True for the turns after a change of government.
    public static bool inTurmoil(State s, int pid) => pid != NEUTRAL && (s.players[pid].turmoilUntil ?? 0) >= s.turn;
    /// True while a city's loyalty is low enough to cost it yields.
    public static bool cityRestless(City c) => c.owner != NEUTRAL && c.loyalty < RESTLESS_AT;
    /// Contentment for each of a player's cities. Each luxury serves the four neediest cities.
    public static Dictionary<int, Content> contentment(State s, int pid)
    {
        var res = new Dictionary<int, Content>();
        var cities = s.cities.Where((c) => c.owner == pid).ToList();
        var race = raceOf(s, pid);
        // once the Citadel stands, the least tainted realm is the calmer for it
        bool untainted = s.dark.city != null && leastTainted(s, pid);
        foreach (var c in cities)
        {
            int need = (int)Math.Floor(Math.Max(0, c.size - 2) / 2.0);
            var lines = new List<Line>();
            foreach (var id in c.buildings)
            {
                var d = buildingDefFor(race, id);
                if ((d.contentment ?? 0) != 0 && (string.IsNullOrEmpty(d.quarter) || activeQuarter(c, d.quarter))) lines.Add(new Line(d.name, d.contentment!.Value));
            }
            if (inTurmoil(s, pid)) lines.Add(new Line("Turmoil", -TURMOIL_CONTENT));
            if (hasPolicy(s, pid, "festivals")) lines.Add(new Line("Festivals", 1));
            if (golden(s, pid)) lines.Add(new Line("Golden age", 1));
            if (untainted) lines.Add(new Line("Untainted by dread", 1));
            double supply = lines.Aggregate(0.0, (n, l) => n + l.n);
            res[c.id] = new Content { need = need, supply = supply, balance = supply - need, lines = lines };
        }
        foreach (var lux in luxuries(s, pid))
        {
            var order = Js.Slice(Js.Sorted(cities, (a, b) => { double d = res[a.id].balance - res[b.id].balance; return d != 0 ? d : a.id - b.id; }), 0, 4);
            foreach (var c in order)
            {
                var e = res[c.id];
                e.supply++; e.balance++;
                var line = e.lines.FirstOrDefault((l) => l.label == "Luxuries");
                if (line != null) line.n++; else e.lines.Add(new Line("Luxuries", 1));
            }
        }
        return res;
    }
    public const int RESTLESS_AFTER = 25;
    public static bool isRestless(State s, int pid) => ruleOf(s, pid) == "restless" && s.turn - s.players[pid].foughtTurn >= RESTLESS_AFTER;

    static JsMap<double> yieldsOf(double food, double production, double gold, double lore, double culture, double mana)
    {
        var y = zeroYields();
        y["food"] = food; y["production"] = production; y["gold"] = gold; y["lore"] = lore; y["culture"] = culture; y["mana"] = mana;
        return y;
    }
    static readonly Dictionary<string, JsMap<double>> WEIGHTS = new()
    {
        { "balanced", yieldsOf(1.1, 1, 0.6, 1, 0.6, 0.6) },
        { "food", yieldsOf(3, 1, 0.5, 1, 0.5, 0.5) },
        { "production", yieldsOf(1, 3, 0.5, 1, 0.5, 0.5) },
        { "gold", yieldsOf(1, 1, 3, 1, 0.5, 0.5) },
    };
    static readonly string[] YIELD_KEYS = { "food", "production", "gold", "lore", "culture", "mana" };

    class Cand { public int i; public JsMap<double> y = null!; public double v; }

    public static CityYields cityYields(State s, City c, Dictionary<int, Content>? contentMap = null)
    {
        var lines = new JsMap<List<Line>>();
        foreach (var k in YIELD_KEYS) lines[k] = new List<Line>();
        void add(string k, string label, double n)
        {
            if (n == 0 || double.IsNaN(n)) return;
            var l = lines[k].FirstOrDefault((x) => x.label == label);
            if (l != null) l.n += n; else lines[k].Add(new Line(label, n));
        }
        bool neutral = c.owner == NEUTRAL;
        var race = raceOf(s, c.owner);
        var rule = ruleOf(s, c.owner);
        int centreI = idx(s, c.x, c.y);
        var cy = tileYield(s, c.owner, s.tiles[centreI]);
        add("food", "City centre", Math.Max(3, cy["food"]));
        add("production", "City centre", Math.Max(2, cy["production"]));
        add("gold", "City centre", Math.Max(1, cy["gold"]));
        add("lore", "City centre", 2);
        add("lore", "Population", Math.Floor(c.size / 2.0));
        add("culture", "City centre", 1);
        if (c.capital)
        {
            add("production", "Capital", 1); add("gold", "Capital", 2); add("lore", "Capital", 1); add("culture", "Capital", 1);
            if (rule == "manaUpkeep") { add("mana", "Capital", 3); add("culture", "Dark court", 2); }
            if (rule == "flight") { add("production", "High eyrie", 1); add("lore", "High eyrie", 2); }
            if (rule == "giants") add("gold", "Fur trade", RIME_FUR_GOLD);
        }
        if (rule == "hidden") { add("food", "Kitchen gardens", 1); add("gold", "Kitchen gardens", 1); }
        if (rule == "flight" && within(s, c.x, c.y, 2).Any((i) => s.tiles[i].terrain == "mountain")) add("production", "Mountain roost", 1);
        if (rule == "flight" && neighbors(s, idx(s, c.x, c.y)).Any((i) => s.tiles[i].terrain == "mountain")) add("gold", "Dragon hoard", DRAGON_HOARD_GOLD);
        if (rule == "tidal" && !isCoastal(s, c)) add("food", "Far from the sea", -1);
        // worked tiles
        var w = WEIGHTS[c.focus];
        var cand = new List<Cand>();
        bool lighthouse = c.buildings.Contains("lighthouse") && activeQuarter(c, "harbour");
        int mines = 0;
        if (!neutral)
            foreach (int i in cityTiles(s, c))
            {
                var t = s.tiles[i];
                if (t.improvement == "mine" && !t.pillaged) mines++;
                if (i == centreI || !string.IsNullOrEmpty(t.quarter) || !string.IsNullOrEmpty(t.wonder)) continue;
                var y = tileYieldAt(s, c.owner, i);
                if (lighthouse && t.terrain == "coast") y["food"] += 1;
                double v = y["food"] * w["food"] + y["production"] * w["production"] + y["gold"] * w["gold"] + y["mana"] * w["mana"];
                if (v <= 0) continue;
                bool enemy = s.units.Any((u) => idx(s, u.x, u.y) == i && u.owner != NEUTRAL && hostile(s, u.owner, c.owner) && isMilitary(unitDef(s, u)));
                if (!enemy) cand.Add(new Cand { i = i, y = y, v = v });
            }
        Js.Sort(cand, (a, b) => { double d = b.v - a.v; return d != 0 ? d : a.i - b.i; });
        var worked = new List<int>();
        foreach (var t in Js.Slice(cand, 0, c.size))
        {
            worked.Add(t.i);
            foreach (var k in new[] { "food", "production", "gold", "mana" }) add(k, "Worked tiles", t.y[k]);
        }
        // quarters and their buildings
        foreach (var q in c.quarters)
        {
            if (q.pillaged) continue;
            var d = QUARTERS[q.type];
            int qi = idx(s, q.x, q.y);
            foreach (var kv in d.@base) add(kv.Key, d.name, kv.Value);
            if (!string.IsNullOrEmpty(d.yieldKey)) add(d.yieldKey, $"{d.name} surroundings", adjacency(s, c, q.type, qi));
            if (rule == "forest" && isWoods(s.tiles[qi])) { add("food", "Forest quarters", 1); add("production", "Forest quarters", 1); }
        }
        foreach (var id in c.buildings)
        {
            var d = buildingDefFor(race, id);
            if (!string.IsNullOrEmpty(d.quarter) && !activeQuarter(c, d.quarter)) continue;
            // a Foundry short of iron gives half
            bool half = id == "foundry" && !neutral && s.players[c.owner].@short.Contains("iron");
            if (d.yields != null) foreach (var kv in d.yields) add(kv.Key, d.name, half ? Math.Floor(kv.Value / 2) : kv.Value);
            if (id == "shrine" && rule == "forest")
            {
                var q = c.quarters.FirstOrDefault((x) => x.type == "sanctum")!;
                add("food", d.name, neighbors(s, idx(s, q.x, q.y)).Where((n) => isWoods(s.tiles[n])).Count());
            }
            if (id == "foundry" && rule == "mountains") add("production", d.name, half ? Math.Floor(mines / 2.0) : mines);
            if (id == "mint" && activeQuarter(c, "market")) add("gold", d.name, 2);
            if (id == "observatory")
            {
                var aq = c.quarters.First((x) => x.type == "academy");
                add("lore", d.name, neighbors(s, idx(s, aq.x, aq.y)).Count((n) => s.tiles[n].terrain == "mountain"));
            }
        }
        if (!neutral)
        {
            // government, policies, wonders
            if (hasGov(s, c.owner, "monarchy") && c.capital) { foreach (var k in new[] { "food", "production", "gold", "culture" }) add(k, "Monarchy", 3); }
            if (hasGov(s, c.owner, "republic")) { add("gold", "Republic", 1); add("lore", "Republic", 1); }
            if (hasGov(s, c.owner, "magocracy")) { add("mana", "Magocracy", 1); add("lore", "Magocracy", 1); add("gold", "Magocracy", -1); }
            if (hasGov(s, c.owner, "warhost")) { add("food", "Warhost", 1); add("production", "Warhost", 1); add("lore", "Warhost", -1); }
            if (c.capital && hasPolicy(s, c.owner, "tradition")) { add("food", "Tradition", 2); add("culture", "Tradition", 2); }
            if (hasPolicy(s, c.owner, "commerce") && activeQuarter(c, "market")) add("gold", "Commerce", 2);
            if (hasPolicy(s, c.owner, "learning") && activeQuarter(c, "academy")) add("lore", "Learning", 2);
            if (c.capital) foreach (var (_, lv) in alliesOf(s, c.owner, "research")) add("lore", "Research alliance", 2 * lv);
            if (c.capital) foreach (var (_, lv) in alliesOf(s, c.owner, "trade")) add("gold", "Trade alliance", 2 * lv);
            if (hasStateBonus(s, c.owner, "sages") && activeQuarter(c, "academy")) add("lore", "Sages", 1);
            if (c.capital && hasStateBonus(s, c.owner, "herders")) add("food", "Herders", 2);
            if (dedicated(s, c.owner, "exodus")) add("food", "Exodus", 1);
            if (c.capital && hasStateBonus(s, c.owner, "pilgrims")) add("culture", "Pilgrims", 2);
            if (hasTech(s, c.owner, "academies") && c.buildings.Contains("college") && activeQuarter(c, "academy")) add("lore", "Academies", 2);
            if (hasTech(s, c.owner, "starmetal") && activeQuarter(c, "forge")) add("production", "Starmetal", 1);
            if (hasGov(s, c.owner, "empire")) add("gold", "Empire", -1);
            if (hasGov(s, c.owner, "arcanum")) { add("mana", "Arcanum", 2); add("lore", "Arcanum", 1); add("production", "Arcanum", -1); }
            if (hasPolicy(s, c.owner, "granaries") && c.size <= 4) add("food", "Granaries", 1);
            if (hasPolicy(s, c.owner, "harbourdues") && activeQuarter(c, "harbour")) { add("food", "Harbour dues", 1); add("gold", "Harbour dues", 2); }
            if (hasPolicy(s, c.owner, "guilds") && activeQuarter(c, "forge")) add("production", "Guild charters", 2);
            if (hasPolicy(s, c.owner, "manasprings") && activeQuarter(c, "sanctum")) add("mana", "Mana springs", 2);
            if (hasPolicy(s, c.owner, "scholars")) add("lore", "Scholars", 1);
            if (hasPolicy(s, c.owner, "pageantry") && activeQuarter(c, "plaza")) add("culture", "Pageantry", 2);
            if (hasPolicy(s, c.owner, "legacy-monarchy") && c.capital) { add("food", "Monarchic legacy", 2); add("production", "Monarchic legacy", 2); }
            if (hasPolicy(s, c.owner, "legacy-republic")) add("gold", "Republican legacy", 1);
            if (hasPolicy(s, c.owner, "legacy-magocracy")) add("mana", "Magocratic legacy", 1);
            if (hasPolicy(s, c.owner, "legacy-arcanum")) { add("mana", "Arcane legacy", 1); add("lore", "Arcane legacy", 1); }
            foreach (var id in c.wonders ?? new List<string>()) { var wd = WONDER_BY_ID[id]; foreach (var kv in wd.yields) add(kv.Key, wd.name, kv.Value); }
            if (c.wonders != null && c.wonders.Contains("cloudforge") && nearVolcano(s, c)) add("production", "Cloud Forge by a volcano", 2);
            if (c.wonders != null && c.wonders.Contains("beacon")) add("gold", "Sea Beacon reefs", 2 * Math.Min(3, cityTiles(s, c).Count((i) => s.tiles[i].feature == "reef")));
            // the wonders' abilities that reach every city of the realm
            if (c.owner != NEUTRAL)
            {
                if (hasWonder(s, c.owner, "standingstones")) add("culture", "Standing Stones", 1);
                if (hasWonder(s, c.owner, "mirror")) add("gold", "Mirror of the Sands", worked.Count((i) => s.tiles[i].terrain == "desert"));
                if (hasWonder(s, c.owner, "anvil") && activeQuarter(c, "forge")) add("production", "Anvil of Ages", 2);
                if (hasWonder(s, c.owner, "cloudforge") && nearMountain(s, c)) add("production", "Cloud Forge", 1);
                if (hasWonder(s, c.owner, "emberthrone")) add("production", "Ember Throne", worked.Count((i) => s.tiles[i].feature == "ashfield"));
                if (hasWonder(s, c.owner, "grandbazaar") && activeQuarter(c, "market")) add("gold", "Grand Bazaar", 2);
            }
            // city-states favour the capital
            if (c.capital) foreach (var o in s.cities)
            {
                if (o.state == null || o.owner != NEUTRAL) continue;
                var st = standing(s, o, c.owner);
                if (st == "none") continue;
                var (k, f, al) = STATE_GIFT[o.state.kind];
                add(k, "City-states", st == "ally" ? al : f);
            }
            // trade
            foreach (var r in s.routes)
            {
                if (r.from == c.id) { var ry = routeYield(s, r); add("gold", "Trade route", ry.gold); add("lore", "Trade route", ry.lore); }
                if (r.to == c.id)
                {
                    var ry = routeYield(s, r);
                    if (ry.raided) continue;
                    if (r.owner == c.owner) { add("food", "Trade route", ry.food); add("production", "Trade route", ry.production); }
                    else add("gold", "Foreign traders", 1);
                }
            }
        }
        // percentage changes
        var percentLines = new List<Line>();
        Content? cm = null;
        if (!neutral) (contentMap ?? contentment(s, c.owner)).TryGetValue(c.id, out cm);
        Content content = cm ?? new Content { need = 0, supply = 0, balance = 0, lines = new List<Line>() };
        bool unrest = false;
        if (!neutral)
        {
            // war weariness wears on every realm's yields, the Gorrakh's too (it is not a matter of contentment)
            double weary = Math.Min(WEARY_MAX, Math.Floor(s.players[c.owner].weariness / WEARY_STEP));
            if (weary > 0) percentLines.Add(new Line("War weariness", -WEARY_PERCENT * weary));
            if (rule == "restless") { if (isRestless(s, c.owner)) percentLines.Add(new Line($"Idle: no battle in {RESTLESS_AFTER} turns", -10)); }
            else if (content.balance < 0)
            {
                percentLines.Add(new Line($"Discontent ({Js.Str(content.balance)})", -15 * Math.Min(4, -content.balance)));
                unrest = content.balance <= -3;
            }
            if (cityRestless(c)) percentLines.Add(new Line($"Restless (loyalty {Js.Str(Math.Floor(c.loyalty))})", -RESTLESS_PENALTY));
            var p = s.players[c.owner];
            if (p.ai && p.difficulty == "hard") percentLines.Add(new Line("Hard difficulty", 25));
        }
        bool turmoil = inTurmoil(s, c.owner);
        double percent = percentLines.Aggregate(0.0, (n, l) => n + l.n);
        var total = zeroYields();
        foreach (var k in YIELD_KEYS)
        {
            double v = lines[k].Aggregate(0.0, (n, l) => n + l.n);
            if (k == "food" && (c.blessedUntil ?? 0) >= s.turn) { double extra = Math.Floor(v * 0.5); add("food", "Harvest blessing", extra); v += extra; }
            if (k == "food" && (c.blightedUntil ?? 0) >= s.turn) { double lost = Math.Floor(v * 0.5); add("food", "Blight", -lost); v -= lost; }
            if (k == "lore" && hasTech(s, c.owner, "loreofages")) { double extra = Math.Floor(v * 0.1); add("lore", "Lore of Ages", extra); v += extra; }
            if (k == "production" && (c.kindledUntil ?? -1) >= s.turn) { double extra = Math.Floor(v * KINDLE_SHARE); add("production", "Kindled forge", extra); v += extra; }
            if (k == "lore" && dedicated(s, c.owner, "inquiry")) { double extra = Math.Floor(v * 0.15); add("lore", "Free Inquiry", extra); v += extra; }
            if (k == "gold" && dedicated(s, c.owner, "prosperity")) { double extra = Math.Floor(v * 0.15); add("gold", "Prosperity", extra); v += extra; }
            if (turmoil && (k == "lore" || k == "culture")) { add(k, "Turmoil", -v); v = 0; }
            total[k] = Math.Max(0, Math.Floor((v * (100 + percent)) / 100));
        }
        return new CityYields { total = total, lines = lines, worked = worked, percent = percent, percentLines = percentLines, content = content, unrest = unrest, restless = cityRestless(c), turmoil = turmoil };
    }

    public static int growthNeeded(City c) => 8 + 4 * c.size;
    /// How fast this realm grows weary of war: a Republic half again as fast, a Warhost half as fast.
    public static double wearyRate(State s, int pid) => (hasGov(s, pid, "republic") ? 1.5 : hasGov(s, pid, "warhost") ? 0.5 : 1) * (hasPolicy(s, pid, "ironwill") ? 0.5 : 1);
    /// War weariness as a realm's turn begins: more for each war it is in, less in peace.
    public static void wearyRound(State s, int pid)
    {
        var p = s.players[pid];
        double grow = 0;
        foreach (var w in s.wars)
        {
            int o = w.a == pid ? w.b : w.b == pid ? w.a : -1;
            if (o < 0 || o == NEUTRAL || !s.players[o].alive) continue;
            grow += w.a == pid ? WEARY_DECLARED : WEARY_WAR;
        }
        p.weariness = grow > 0 ? p.weariness + grow * wearyRate(s, pid) : Math.Max(0, p.weariness - WEARY_PEACE);
    }
    /// Food a city needs to grow, for its owner: the Barrowed need a quarter less.
    public static int growthNeeded(State s, City c)
    {
        double need = ruleOf(s, c.owner) == "undying" ? Math.Ceiling(growthNeeded(c) * UNDYING_GROWTH) : growthNeeded(c);
        // the Terraced Gardens: every city of the realm grows on less
        if (c.owner != NEUTRAL && hasWonder(s, c.owner, "gardens")) need = Math.Ceiling(need * (1 - GARDENS_GROWTH));
        return (int)need;
    }
    public static int cultureNeeded(City c) => 10 + 6 * c.claimed;
    public static int tilePrice(State s, City c, int i) => 30 + 10 * dist(s, c.x, c.y, i % s.w, (int)Math.Floor(i / (double)s.w));

    /// The unowned tile a city's culture would claim next, or -1.
    public static int nextClaim(State s, City c)
    {
        int best = -1; double bv = -1;
        foreach (int i in within(s, c.x, c.y, 3))
        {
            var t = s.tiles[i];
            if (t.city != null) continue;
            if (!neighbors(s, i).Any((n) => s.tiles[n].city == c.id)) continue;
            var y = tileYield(s, c.owner, t);
            double v = y["food"] + y["production"] + y["gold"] + (!string.IsNullOrEmpty(t.resource) && resourceVisible(s, c.owner, t) ? 3 : 0) + (t.river ? 0.5 : 0)
              - 0.3 * dist(s, c.x, c.y, i % s.w, (int)Math.Floor(i / (double)s.w));
            if (v > bv) { bv = v; best = i; }
        }
        return best;
    }

    public static Upkeep upkeep(State s, int pid)
    {
        double gold = 0, mana = 0;
        foreach (var u in s.units) if (u.owner == pid && u.bound == null) { var d = unitDef(s, u); gold += d.upkeep * (1 + u.corps); mana += (d.manaUpkeep ?? 0) * (1 + u.corps); }
        var race = raceOf(s, pid);
        foreach (var c in s.cities) if (c.owner == pid) foreach (var id in c.buildings) gold += buildingDefFor(race, id).upkeep;
        if (ruleOf(s, pid) == "manaUpkeep") { mana += Math.Ceiling(gold * NYXARI_UPKEEP); gold = 0; }
        return new Upkeep { gold = gold, mana = mana };
    }

    public static Income income(State s, int pid)
    {
        var cm = contentment(s, pid);
        var res = new Income { gold = 0, lore = 0, mana = 0, culture = 0 };
        foreach (var c in s.cities)
        {
            if (c.owner != pid) continue;
            var y = cityYields(s, c, cm).total;
            res.gold += y["gold"]; res.lore += y["lore"]; res.mana += y["mana"]; res.culture += y["culture"];
        }
        foreach (var u in s.units) if (u.owner == pid) res.mana += unitDef(s, u).manaGift ?? 0;
        var up = upkeep(s, pid);
        res.gold -= up.gold; res.mana -= up.mana;
        return res;
    }

    /// Strategic resources gained each turn. Keys, in order: horses, iron, starmetal, crystal.
    public static JsMap<double> stockIncome(State s, int pid)
    {
        var res = new JsMap<double> { { "horses", 0 }, { "iron", 0 }, { "starmetal", 0 }, { "crystal", 0 } };
        foreach (var c in s.cities)
        {
            if (c.owner != pid) continue;
            foreach (int i in cityTiles(s, c))
            {
                var t = s.tiles[i];
                if (!string.IsNullOrEmpty(t.resource) && !t.pillaged && STRATEGICS.Contains(t.resource) && t.improvement == RESOURCE_IMPROVEMENT[t.resource] && resourceVisible(s, pid, t)) res[t.resource]++;
            }
            if (c.buildings.Contains("armoury") && activeQuarter(c, "garrison"))
                foreach (var r in STRATEGICS) if (resourceVisible(s, pid, new Tile { terrain = "plains", resource = r })) res[r]++;
        }
        return res;
    }

    /// How many draws each stock answers to: one for every unit that needed it to train, and one for every Foundry (iron). Each takes 1 every 5 turns.
    public static JsMap<double> stockDraw(State s, int pid)
    {
        var res = new JsMap<double> { { "horses", 0 }, { "iron", 0 }, { "starmetal", 0 }, { "crystal", 0 } };
        if (pid == NEUTRAL) return res;
        foreach (var u in s.units)
        {
            if (u.owner != pid || u.bound != null) continue;
            var needs = unitDef(s, u).needs;
            if (needs != null) foreach (var kv in needs) if (kv.Value > 0) res[kv.Key]++;
        }
        foreach (var c in s.cities) if (c.owner == pid && c.buildings.Contains("foundry") && activeQuarter(c, "forge")) res["iron"]++;
        return res;
    }
    /// Marks the stocks that are empty while income does not cover the draw. Called as a turn begins and when stocks change hands.
    public static void refreshSupply(State s, int pid)
    {
        var p = s.players[pid];
        JsMap<double> inc = stockIncome(s, pid), draw = stockDraw(s, pid);
        var was = p.@short;
        p.@short = STRATEGICS.Where((k) => draw[k] > 0 && p.stock[k] <= 0 && inc[k] * SUPPLY_EVERY < draw[k]).ToList();
        // news, once for each resource as it runs out or comes back
        foreach (var k in STRATEGICS)
        {
            bool now = p.@short.Contains(k);
            if (now == was.Contains(k)) continue;
            string name = RESOURCE_NAME[k];
            var units = s.units.Where((u) => u.owner == pid && u.bound == null && (unitDef(s, u).needs?.Get(k, 0) ?? 0) > 0).ToList();
            var works = k == "iron" ? s.cities.Where((c) => c.owner == pid && c.buildings.Contains("foundry") && activeQuarter(c, "forge")).ToList() : new List<City>();
            string fname = buildingDefFor(p.race, "foundry").name;
            if (now)
            {
                if (units.Count > 0) pushLog(s, $"No {name.ToLowerInvariant()} left: {(units.Count == 1 ? $"your {unitDef(s, units[0]).name} is" : $"{units.Count} units are")} ill-supplied, a quarter weaker and unable to heal", units[0].x, units[0].y, pid, true);
                pushGroup(s, pid, works, (c) => $"The {fname} in {c} works at half for lack of iron", (n, list) => $"{n} cities' {fname} works at half for lack of iron: {list}");
            }
            else
            {
                if (units.Count > 0) pushLog(s, $"{name} is flowing again: {(units.Count == 1 ? $"your {unitDef(s, units[0]).name} is" : $"{units.Count} units are")} supplied", units[0].x, units[0].y, pid);
                pushGroup(s, pid, works, (c) => $"The {fname} in {c} is back at full work", (n, list) => $"{n} cities' {fname} is back at full work: {list}");
            }
        }
    }
    /// Turns until a stock runs dry at the present income and draw, or Infinity when it is holding or growing.
    public static double stockTurnsLeft(double stock, double inc, double draw)
    {
        double loss = draw - inc * SUPPLY_EVERY;
        return loss > 0 ? (stock * SUPPLY_EVERY) / loss : double.PositiveInfinity;
    }
    /// The resources a unit needs that its realm has run out of. Such a unit fights at three quarters strength and does not heal.
    public static List<string> unitShort(State s, int owner, string type)
    {
        if (owner == NEUTRAL) return new List<string>();
        var sh = s.players[owner].@short;
        if (sh.Count == 0) return new List<string>();
        var needs = unitDefFor(s.players[owner].race, type).needs;
        return needs != null ? sh.Where((k) => needs.Get(k, 0) > 0).ToList() : new List<string>();
    }
    public static List<string> unitShort(State s, Unit u) => u.bound != null ? new List<string>() : unitShort(s, u.owner, u.type);
    public static bool illSupplied(State s, Unit u) => unitShort(s, u).Count > 0;

    public static double armyStrength(State s, int pid)
    {
        double n = 0;
        foreach (var u in s.units) if (u.owner == pid) { var d = unitDef(s, u); n += Math.Max(d.strength, d.ranged); }
        return n;
    }

    public static FameBreakdown fameBreakdown(State s, int pid)
    {
        var p = s.players[pid];
        var cities = s.cities.Where((c) => c.owner == pid).ToList();
        var b = new FameBreakdown
        {
            population = 2 * cities.Aggregate(0, (n, c) => n + c.size),
            techs = 5 * p.techs.Count,
            quarters = 4 * cities.Aggregate(0, (n, c) => n + c.quarters.Count),
            buildings = 2 * cities.Aggregate(0, (n, c) => n + c.buildings.Count),
            conquest = 30 * cities.Where((c) => c.founder != pid && c.founder != NEUTRAL).Count(),
            awards = p.bonusFame,
            wonders = WONDER_FAME * cities.Aggregate(0, (n, c) => n + (c.wonders ?? new List<string>()).Where((id) => id != "greatwork").Count()),
            allies = ALLY_FAME * s.cities.Where((c) => standing(s, c, pid) == "ally").Count(),
            policies = TRADITION_FAME * p.traditions.Count,
            shadow = 0,
        };
        double sum = b.population + b.techs + b.quarters + b.buildings + b.conquest + b.awards + b.wonders + b.allies + b.policies;
        if (s.dark.city != null) b.shadow = -Math.Ceiling(sum * CITADEL_TAX);
        return b;
    }
    public static double fame(State s, int pid)
    {
        var b = fameBreakdown(s, pid);
        double sum = b.population + b.techs + b.quarters + b.buildings + b.conquest + b.awards + b.wonders + b.allies + b.policies + b.shadow;
        return hasWonder(s, pid, "eternalforum") ? Js.Round(sum * (1 + FORUM_FAME)) : sum;
    }
}
