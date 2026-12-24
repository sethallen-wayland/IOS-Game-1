// Sieges and the fate of a captured city (state version 24).
//
// A city taken by force is not simply kept: the realm that took it chooses, before its turn ends, to keep it, sack it for
// gold, burn it to the ground, or hand it back to the realm that founded it. A seat of power can never be burned, so the
// Conquest victory always has every seat to win.
//
// A city ringed by enemy soldiers is besieged: it cannot mend, grow or build at full speed, and the longer the ring holds
// the more it starves, until its walls crumble and it gives itself up without a last assault.
namespace Meridian.Core;

public static partial class Engine
{
    public static readonly string[] FATES = { "keep", "sack", "burn", "return" };
    /// Gold for sacking: this, plus SACK_PER_SIZE for each size and SACK_PER_BUILDING for each building, a quarter more each age.
    public const double SACK_BASE = 20, SACK_PER_SIZE = 15, SACK_PER_BUILDING = 10;
    /// A sacked city is left this loyal (restless, below RESTLESS_AT).
    public const double LOYALTY_SACKED = 20;
    /// What the realm a city was taken from thinks of a sack, on top of the taking itself.
    public const double OPINION_SACKED = -15;
    /// What the realm a city was burned from, and every other realm that knows the burner, think of it.
    public const double OPINION_BURNED = -25, OPINION_BURNED_OTHERS = -10;
    /// What a realm thinks of the one that gave it back a city it founded.
    public const double OPINION_FREED = 40;
    /// Fame for giving a city back to its founders.
    public const double FREED_FAME = 10;
    public const double DREAD_SACK = 1, DREAD_BURN = 3;
    /// A city given back is this loyal.
    public const double LOYALTY_FREED = 75;

    /// Soldiers of one realm on this many open tiles around a city (or on all of them, when it has fewer) besiege it.
    public const int SIEGE_RING = 3;
    /// Turns of siege after which a city with no walls left gives itself up (a capital holds out longer).
    public const int SIEGE_SURRENDER = 5, SIEGE_SURRENDER_CAPITAL = 7;
    /// From the second turn of a siege its walls lose this share of their full strength each turn, then the city this share of its health.
    public const double SIEGE_WALL_LOSS = 0.25, SIEGE_HP_LOSS = 0.12;
    /// A loyal city that gives itself up keeps more than one stormed: this loyalty, and every building but its walls.
    public const double LOYALTY_SURRENDERED = 50;

    // ---------- the fate of a captured city ----------
    /// Gold a sack of this city would bring now.
    public static double sackGold(State s, City c) => Js.Round((SACK_BASE + SACK_PER_SIZE * c.size + SACK_PER_BUILDING * c.buildings.Count) * (1 + 0.25 * age(s)));
    /// Gold from burning it: half a sack, from what can be carried off before the fire.
    public static double burnGold(State s, City c) => Js.Round(sackGold(s, c) / 2);
    /// The realm a captured city could be handed back to: its founder, while alive, when it is not the realm it was taken from.
    public static int? returnTo(State s, City c, int pid)
    {
        int f = c.founder;
        if (f == NEUTRAL || f == pid || f < 0 || f >= s.players.Count || !s.players[f].alive || f == c.takenFrom) return null;
        return f;
    }
    /// Why a player cannot give this fate to a city now, or null.
    public static string? fateBlock(State s, int pid, City? c, string fate)
    {
        if (c == null || c.owner != pid || c.fateFor != pid) return "No captured city waits for your decision";
        switch (fate)
        {
            case "keep": case "sack": return null;
            case "burn":
                if (c.seat != null) return "A seat of power cannot be burned";
                if (!s.cities.Any((o) => o.owner == pid && o != c)) return "Your only city cannot be burned";
                return null;
            case "return":
                if (returnTo(s, c, pid) == null) return c.founder == c.takenFrom && c.founder != NEUTRAL ? "Its founders are the realm you took it from" : "Its founders are gone";
                return null;
        }
        return "No such choice";
    }
    /// Carries out the fate a player chose for a city it captured.
    public static void decideFate(State s, int pid, City c, string fate)
    {
        c.fateFor = null;
        int from = c.takenFrom ?? NEUTRAL;
        var p = s.players[pid];
        switch (fate)
        {
            case "sack":
            {
                double gold = sackGold(s, c);
                p.gold += gold;
                c.size = Math.Max(1, c.size / 2);
                c.buildings = new List<string>();
                c.walls = 0;
                c.loyalty = Math.Min(c.loyalty, LOYALTY_SACKED);
                c.food = 0;
                pushLog(s, $"{c.name} was sacked: +{Js.Str(gold)} gold", c.x, c.y, pid);
                if (from != NEUTRAL) { pushLog(s, $"{c.name} was sacked by {knownName(s, from, pid)}", c.x, c.y, from, true); remember(s, from, pid, "sacked", OPINION_SACKED); }
                addDread(s, DREAD_SACK, pid, c.x, c.y);
                break;
            }
            case "burn":
            {
                double gold = burnGold(s, c);
                p.gold += gold;
                razeCity(s, c);
                pushLog(s, $"{c.name} was burned to the ground: +{Js.Str(gold)} gold", c.x, c.y, pid);
                if (from != NEUTRAL) { pushLog(s, $"{c.name} was burned to the ground by {knownName(s, from, pid)}", c.x, c.y, from, true); remember(s, from, pid, "burned", OPINION_BURNED); }
                foreach (var o in s.players)
                    if (o.alive && o.id != pid && o.id != from && hasMet(s, o.id, pid))
                    {
                        remember(s, o.id, pid, "burned", OPINION_BURNED_OTHERS);
                        if (o.explored[idx(s, c.x, c.y)] != 0) pushLog(s, $"{c.name} was burned to the ground by {knownName(s, o.id, pid)}", c.x, c.y, o.id);
                    }
                addDread(s, DREAD_BURN, pid, c.x, c.y);
                break;
            }
            case "return":
            {
                int to = returnTo(s, c, pid)!.Value;
                putOutside(s, c);
                c.owner = to; c.loyalty = LOYALTY_FREED; c.queue = new List<QueueItem>(); c.progress = new JsMap<double>();
                // a seat of power goes back to being its people's capital
                if (c.seat == to) { foreach (var o in s.cities) if (o.owner == to) o.capital = false; c.capital = true; }
                else ensureCapital(s, to);
                markExplored(s, to, c.x, c.y, 3);
                p.bonusFame += FREED_FAME;
                remember(s, to, pid, "freed", OPINION_FREED);
                pushLog(s, $"{c.name} was given back to {knownName(s, pid, to)}: +{Js.Str(FREED_FAME)} Fame", c.x, c.y, pid);
                pushLog(s, $"{knownNameCap(s, to, pid)} have given {c.name} back to your realm", c.x, c.y, to, true);
                pruneRoutes(s);
                break;
            }
            default: break;
        }
        c.takenFrom = null;
    }
    static string knownNameCap(State s, int viewer, int of) { string n = knownName(s, viewer, of); return char.ToUpperInvariant(n[0]) + n.Substring(1); }
    /// Takes a city off the map: its land is freed, its quarters and wonder sites cleared.
    static void razeCity(State s, City c)
    {
        foreach (var t in s.tiles) if (t.city == c.id) { t.city = null; t.quarter = null; t.wonder = null; t.pillaged = false; }
        Js.Splice(s.cities, s.cities.IndexOf(c), 1);
        pruneRoutes(s);
    }
    /// Cities left undecided when their taker's turn ends are kept.
    static void keepUndecided(State s, int pid)
    {
        foreach (var c in s.cities) if (c.fateFor == pid) { c.fateFor = null; c.takenFrom = null; }
    }

    // ---------- sieges ----------
    /// The soldiers of realms at war with a city's owner that stand on the open land around it.
    public static List<Unit> siegeRing(State s, City c)
    {
        var ring = new List<Unit>();
        if (c.owner == NEUTRAL || c.dark) return ring;
        foreach (int i in neighbors(s, idx(s, c.x, c.y)))
        {
            var u = s.units.FirstOrDefault((e) => idx(s, e.x, e.y) == i && e.owner != NEUTRAL && e.carrier == null && !e.embarked && !isCivilian(e) && atWar(s, e.owner, c.owner)
                && unitDef(s, e).cls != "naval" && !unitDef(s, e).flying);
            if (u != null) ring.Add(u);
        }
        return ring;
    }
    /// Open tiles around a city on which a besieger could stand.
    public static int siegeRoom(State s, City c) => neighbors(s, idx(s, c.x, c.y)).Count((i) => isOpenLand(s.tiles[i]));
    /// The realm whose soldiers ring this city closely enough to besiege it, or null.
    public static int? besieger(State s, City c)
    {
        var ring = siegeRing(s, c);
        if (ring.Count == 0) return null;
        int need = Math.Max(1, Math.Min(SIEGE_RING, siegeRoom(s, c)));
        // allies at war with the same realm count together; the siege is credited to whoever has most soldiers in the ring
        if (ring.Count < need) return null;
        return ring.GroupBy((u) => u.owner).OrderByDescending((g) => g.Count()).ThenBy((g) => g.Key).First().Key;
    }
    public static bool besieged(State s, City c) => (c.siege ?? 0) > 0;
    public static int surrenderAfter(City c) => c.capital ? SIEGE_SURRENDER_CAPITAL : SIEGE_SURRENDER;

    /// As a player's turn begins: each of its cities still ringed counts another turn of siege and starves; one whose walls
    /// are gone and whose siege has lasted long enough gives itself up.
    static void siegeRound(State s, int pid)
    {
        foreach (var c in s.cities.Where((k) => k.owner == pid).ToList())
        {
            int? by = besieger(s, c);
            if (by == null)
            {
                if (c.siege != null) pushLog(s, $"The siege of {c.name} has been lifted", c.x, c.y, pid);
                c.siege = null; c.siegeBy = null;
                continue;
            }
            c.siege = (c.siege ?? 0) + 1; c.siegeBy = by;
            if (c.siege == 1)
            {
                pushLog(s, $"{c.name} is under siege by {knownName(s, pid, by.Value)}: it cannot mend and grows hungry", c.x, c.y, pid, true);
                foreach (int o in siegeRing(s, c).Select((u) => u.owner).Distinct())
                    pushLog(s, $"{c.name} is under siege: hold the ring and it gives itself up once its walls fall ({surrenderAfter(c)} turns)", c.x, c.y, o);
                continue;
            }
            // starvation
            if (c.walls > 0) c.walls = Math.Max(0, c.walls - Math.Ceiling(wallMaxHp(s, c) * SIEGE_WALL_LOSS));
            else c.hp = Math.Max(1, c.hp - Math.Ceiling(cityMaxHp(c) * SIEGE_HP_LOSS));
            if (c.siege >= 3 && c.siege % 2 == 1 && c.size > 1) { c.size--; pushLog(s, $"{c.name} is starving under siege: it has shrunk to size {c.size}", c.x, c.y, pid, true); }
            // surrender: never a realm's last city, which holds out to the end
            if (c.siege >= surrenderAfter(c) && c.walls <= 0 && s.cities.Any((o) => o.owner == pid && o != c))
            {
                var taker = siegeRing(s, c).Where((u) => u.owner == by && canTakeCity(s, u)).OrderByDescending((u) => u.hp).ThenBy((u) => u.id).FirstOrDefault();
                if (taker == null) continue;
                pushLog(s, $"Starved, {c.name} has given itself up to {knownName(s, pid, by.Value)}", c.x, c.y, pid, true);
                pushLog(s, $"Starved, {c.name} has given itself up to you", c.x, c.y, by.Value, true);
                captureCity(s, c, taker, true);
            }
        }
    }
    /// True when this unit could march into a city and hold it.
    public static bool canTakeCity(State s, Unit u)
    {
        var d = unitDef(s, u);
        return !isCivilian(u) && !d.noCapture && !d.flying && d.ranged == 0 && d.cls != "siege" && d.cls != "naval";
    }
}
