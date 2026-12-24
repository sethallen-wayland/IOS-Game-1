// Port of src/engine/loyalty.ts
// Loyalty: how firmly each city holds to its realm, what moves it each turn, and what happens when it runs out.
namespace Meridian.Core;

public class Loyalty
{
    /// What the city's loyalty moves by each turn.
    public double total;
    public List<Line> lines = new();
    /// Loyalty lost each turn to each rival player's cities, by player id.
    public SortedDictionary<int, double> pressure = new();
}
/// Work shared between the cities looked at in one pass, so nothing is counted twice.
public class LoyaltyCache
{
    public Dictionary<int, Dictionary<int, Content>> content = new();
    public Dictionary<int, double> culture = new();
}

public static partial class Engine
{
    public static LoyaltyCache loyaltyCache() => new LoyaltyCache();

    static double cultureOf(State s, City c, LoyaltyCache cache)
    {
        if (!cache.culture.TryGetValue(c.id, out double v))
        {
            if (!cache.content.TryGetValue(c.owner, out var cm)) { cm = contentment(s, c.owner); cache.content[c.owner] = cm; }
            v = cityYields(s, c, cm).total["culture"];
            cache.culture[c.id] = v;
        }
        return v;
    }
    /// The city a player rules from.
    public static City? capitalOf(State s, int pid) => s.cities.FirstOrDefault((c) => c.owner == pid && c.capital);
    /// Loyalty a city loses each turn for lying far from the capital: 1 for every 5 tiles, or part of 5, beyond 8.
    public static double distanceLoss(double d) => d > LOYAL_REACH ? Math.Ceiling((d - LOYAL_REACH) / LOYAL_STEP) : 0;

    /// Everything that moves a city's loyalty this turn. Free towns and the Citadel have none.
    public static Loyalty loyaltyLines(State s, City c, LoyaltyCache? cache = null)
    {
        cache ??= loyaltyCache();
        var lines = new List<Line>();
        var pressure = new SortedDictionary<int, double>();
        if (c.owner == NEUTRAL) return new Loyalty { total = 0, lines = lines, pressure = pressure };
        int pid = c.owner;
        void add(string label, double n) { if (n != 0) lines.Add(new Line(label, n)); }
        if (ruleOf(s, pid) == "restless")
        {
            // orc cities ignore contentment: they are kept loyal by war
            if (isRestless(s, pid)) add($"No battle in {RESTLESS_AFTER} turns", -ORC_IDLE); else add("Fresh from battle", ORC_LOYALTY);
        }
        else
        {
            if (!cache.content.TryGetValue(pid, out var cm)) { cm = contentment(s, pid); cache.content[pid] = cm; }
            double bal = cm.TryGetValue(c.id, out var e) ? e.balance : 0;
            add(bal < 0 ? "Discontent" : "Contentment", Math.Max(-4, Math.Min(3, bal)));
        }
        if (s.units.Any((u) => u.owner == pid && u.x == c.x && u.y == c.y && !isCivilian(u) && u.carrier == null)) add("Garrison", 1);
        if (c.capital) add("Capital", 1);
        if (activeQuarter(c, "plaza")) add("Plaza", 1);
        var cap = capitalOf(s, pid);
        int far = cap != null ? dist(s, cap.x, cap.y, c.x, c.y) : 0;
        if (!hasGov(s, pid, "empire")) add("Far from the capital", -distanceLoss(far));
        if (hasPolicy(s, pid, "commonlaw")) add("Common law", 2);
        if (hasPolicy(s, pid, "legacy-empire")) add("Imperial legacy", 1);
        if (far > LOYAL_REACH && hasGov(s, pid, "monarchy")) add("Monarchy: far from the throne", -1);
        double mine = cultureOf(s, c, cache);
        foreach (var o in s.cities)
        {
            if (o.owner == pid || o.owner == NEUTRAL || dist(s, o.x, o.y, c.x, c.y) > PRESSURE_RANGE) continue;
            double theirs = cultureOf(s, o, cache);
            if (theirs <= mine) continue;
            double n = theirs >= 2 * mine ? 2 : 1;
            add($"Culture of {o.name}", -n);
            pressure[o.owner] = (pressure.TryGetValue(o.owner, out double had) ? had : 0) + n;
        }
        if (inTurmoil(s, pid)) add("Turmoil", -TURMOIL_LOYALTY);
        // a Sanctuary lets nothing wear loyalty down
        { double total = lines.Aggregate(0.0, (n, l) => n + l.n); if (total < 0 && (c.sanctuaryUntil ?? 0) >= s.turn) add("Sanctuary", -total); }
        return new Loyalty { total = lines.Aggregate(0.0, (n, l) => n + l.n), lines = lines, pressure = pressure };
    }

    /// Changes a city's loyalty, keeping it between 0 and 100. Spells that sway a city call this.
    public static void addLoyalty(State _s, City c, double n)
    {
        if (n < 0 && (c.sanctuaryUntil ?? 0) >= _s.turn) return;
        c.loyalty = Math.Max(0, Math.Min(LOYALTY_MAX, c.loyalty + n));
    }

    /// The rival pressing hardest on a city, or NEUTRAL when none is. Ties go to the earlier seat.
    public static int hardestPresser(State s, SortedDictionary<int, double> pressure)
    {
        int best = NEUTRAL; double bv = 0;
        foreach (var p in s.players) if (p.alive && (pressure.TryGetValue(p.id, out double v) ? v : 0) > bv) { bv = pressure[p.id]; best = p.id; }
        return best;
    }

    static readonly string[] KINDS_Loyalty = { "trade", "lore", "arms", "arcane" };
    /// A city leaves its realm: it joins `to`, or stands alone as a city-state when `to` is NEUTRAL. Its units are put outside.
    public static void breakAway(State s, City c, int to)
    {
        int old = c.owner;
        int here = idx(s, c.x, c.y);
        putOutside(s, c);
        c.capital = false; c.queue = new List<QueueItem>(); c.progress = new JsMap<double>(); c.food = 0;
        if (to == NEUTRAL)
        {
            c.owner = NEUTRAL; c.loyalty = LOYALTY_MAX;
            c.state = new CityState { kind = KINDS_Loyalty[c.id % KINDS_Loyalty.Length], influence = s.players.Select((p) => 0.0).ToList(), met = s.players.Where((p) => p.alive && p.explored[here] != 0).Select((p) => p.id).ToList() };
            c.state.bonus = stateBonus(c);
            makeUnit(s, NEUTRAL, "warrior", c.x, c.y).fortified = 2;
            pushLog(s, $"{c.name} has broken away and stands alone as a city-state", c.x, c.y, old, true);
        }
        else
        {
            c.owner = to; c.loyalty = LOYALTY_JOINED;
            markExplored(s, to, c.x, c.y, 3);
            pushLog(s, $"{c.name} has broken away and joined {knownName(s, old, to)}", c.x, c.y, old, true);
            pushLog(s, $"{c.name} has left {knownName(s, to, old)} and joined your realm", c.x, c.y, to, true);
        }
        pruneRoutes(s);
    }
    /// Puts every unit standing in a city outside it, on the nearest free tile (a ship on the water beside it, with what it carries).
    static void putOutside(State s, City c)
    {
        int here = idx(s, c.x, c.y);
        foreach (var u in s.units.Where((x) => x.x == c.x && x.y == c.y && x.carrier == null).ToList())
        {
            bool civ = isCivilian(u);
            // a ship is put out on the water beside the city, with what it carries
            bool ship = unitDef(s, u).cls == "naval";
            int spot = -1;
            for (int r = 1; r <= 4 && spot < 0; r++) foreach (int i in within(s, c.x, c.y, r))
            {
                var t = s.tiles[i];
                if (i == here || (ship ? !isWater(t) : !isOpenLand(t)) || t.ruin || t.lair || cityAtI(s, i) != null) continue;
                if (s.units.Any((o) => idx(s, o.x, o.y) == i && o.carrier == null && (o.owner != u.owner || isCivilian(o) == civ))) continue;
                spot = i; break;
            }
            if (spot < 0) { removeUnit(s, u); continue; }
            u.x = spot % s.w; u.y = (int)Math.Floor(spot / (double)s.w); u.embarked = !ship && embarksOn(s, u, unitDef(s, u), s.tiles[spot]); u.fortified = 0;
            if (ship) carryCargo(s, u);
        }
    }

    /// As a player's turn begins: every city's loyalty moves, and a city with none left breaks away.
    public static void loyaltyRound(State s, int pid)
    {
        var cache = loyaltyCache();
        var due = new List<(City, int)>();
        List<City> restless = new(), calm = new(), brink = new();
        foreach (var c in s.cities)
        {
            if (c.owner != pid) continue;
            var l = loyaltyLines(s, c, cache);
            double before = c.loyalty;
            addLoyalty(s, c, l.total);
            if (c.loyalty <= 0 && !c.capital) { due.Add((c, hardestPresser(s, l.pressure))); continue; }
            if (!c.capital && before >= LOYALTY_BRINK && c.loyalty < LOYALTY_BRINK) brink.Add(c);
            else if (before >= RESTLESS_AT && c.loyalty < RESTLESS_AT) restless.Add(c);
            else if (before < RESTLESS_AT && c.loyalty >= RESTLESS_AT) calm.Add(c);
        }
        pushGroup(s, pid, brink, (n) => $"{n} is about to break away: its loyalty is almost gone", (n, list) => $"{n} cities are about to break away: {list}", true);
        pushGroup(s, pid, restless, (n) => $"{n} is restless: a quarter of its yields are lost", (n, list) => $"{n} cities are restless and lose a quarter of their yields: {list}", true);
        pushGroup(s, pid, calm, (n) => $"{n} is loyal again", (n, list) => $"{n} cities are loyal again: {list}");
        foreach (var (c, to) in due) breakAway(s, c, to);
    }
}
