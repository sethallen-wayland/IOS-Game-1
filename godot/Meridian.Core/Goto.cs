// Move orders that last more than one turn: a unit told to go to a tile moves as far as it can now, then on at the start of
// each of its owner's turns, finding its way again each time, until it arrives, finds no way, or meets an enemy.
// Not in the TypeScript game. The order is Unit.dest (state version 9); the action is goto { unit, x, y, on }.
namespace Meridian.Core;

/// The way a unit would take to a tile, as routeTo finds it.
public class RoutePlan
{
    /// The tiles from the unit's own to the destination, both included. Empty when there is no way.
    public List<int> tiles = new();
    /// Positions in `tiles` where the unit ends a turn on the way and waits for its moves to come back.
    public List<int> stops = new();
    /// How many turns end before it gets there: 0 when it arrives this turn.
    public int turns;
    /// Why it cannot be sent there, or null.
    public string? why;
}

public static partial class Engine
{
    public const string ROUTE_OCEAN = "Only a ship can carry a unit across the ocean";
    public const string ROUTE_ABOARD = "Units aboard a ship cannot be given a route";
    public const string ROUTE_NONE = "No way there";
    public const string ROUTE_SAILING = "Needs Sailing to embark", ROUTE_CARTOGRAPHY = "Needs Cartography to sail the ocean";
    /// True for a refusal about the water (the ocean, Sailing, Cartography): worth telling the player who pointed there.
    public static bool routeWaterWhy(string? why) => why == ROUTE_OCEAN || why == ROUTE_SAILING || why == ROUTE_CARTOGRAPHY;
    /// No route is looked for further than this many turns ahead.
    public const int ROUTE_MAX_TURNS = 50;

    /// The moves a unit has at the start of a turn on a tile.
    static double movesOn(State s, Unit u, UnitDef d, int i) => embarksOn(s, u, d, s.tiles[i]) ? EMBARKED_MOVE : d.move + promoSum(u, "move");

    /// True when a soldier of an enemy (a realm at war, or roaming raiders and thralls) stands beside the unit where its owner sees it.
    /// The guards of city-states and lairs stay where they are and are not counted.
    public static bool enemyBeside(State s, Unit u)
    {
        int at = idx(s, u.x, u.y);
        foreach (var e in s.units)
        {
            if (e.carrier != null || isCivilian(e) || !hostile(s, e.owner, u.owner)) continue;
            if (e.owner == NEUTRAL && string.IsNullOrEmpty(e.roams)) continue;
            if (distI(s, at, idx(s, e.x, e.y)) <= 1 && canSeeUnit(s, u.owner, e)) return true;
        }
        return false;
    }

    /// The way a unit would go to (x, y) over the ground its owner has explored, under the rules a move follows (ocean, embarking,
    /// zones of control, units and cities of others in the way), as few turns as it can and then with as many moves left as it can.
    /// Deterministic: the same state gives the same route.
    public static RoutePlan routeTo(State s, Unit u, int x, int y)
    {
        var r = new RoutePlan();
        int to = idx(s, x, y), from = idx(s, u.x, u.y);
        r.why = u.owner == NEUTRAL ? NOT_YOURS : u.carrier != null ? ROUTE_ABOARD : to == from ? "Already there"
            : s.players[u.owner].explored[to] == 0 ? "That land is unexplored" : null;
        if (r.why != null) return r;
        var d = unitDef(s, u);
        var occ = occupancy(s);
        r.why = destBlock(s, u, d, occ, to);
        if (r.why != null) return r;
        var found = findRoute(s, u, d, occ, from, to, 0);
        if (found == null)
        {
            // a way that only the want of Sailing, or the ocean, stands in: say so
            if (d.cls != "naval" && !d.flying && !hasTech(s, u.owner, "sailing") && findRoute(s, u, d, occ, from, to, 1) != null) r.why = ROUTE_SAILING;
            else if (findRoute(s, u, d, occ, from, to, 2) != null) r.why = d.cls == "naval" ? ROUTE_CARTOGRAPHY : ROUTE_OCEAN;
            else r.why = ROUTE_NONE;
            return r;
        }
        (r.tiles, r.stops, r.turns) = found.Value;
        return r;
    }

    /// Why a unit could not end its way on this tile, or null.
    static string? destBlock(State s, Unit u, UnitDef d, Occupancy occ, int to)
    {
        if (occ.city.TryGetValue(to, out var c) && c.owner != u.owner) return "A city of another realm stands there";
        occ.mil.TryGetValue(to, out var em); occ.civ.TryGetValue(to, out var ec);
        if ((em != null && em.owner != u.owner) || (ec != null && ec.owner != u.owner)) return "Another realm's unit stands there";
        if (!canStopAt(s, u, occ, to)) return "One of your units is already there";
        return null;
    }

    /// True if the unit may end a turn on the tile: no other unit of its own of its kind there, and no ship of its own it would go aboard.
    static bool canStopAt(State s, Unit u, Occupancy occ, int i)
    {
        occ.mil.TryGetValue(i, out var em); occ.civ.TryGetValue(i, out var ec);
        if (em != null && em != u && em.owner == u.owner && canBoard(s, u, em)) return false;
        return isCivilian(u) ? ec == null || ec == u : em == null || em == u;
    }

    /// Dijkstra over (tile, moves left), ordered by turns ended, then most moves left, then tile, so it is exact and deterministic.
    /// `lax` is only for telling why there is no way: 1 lets land units embark on the coast without Sailing, 2 also lets them onto the
    /// ocean and ships onto it without Cartography.
    static (List<int> tiles, List<int> stops, int turns)? findRoute(State s, Unit u, UnitDef d, Occupancy occ, int from, int to, int lax)
    {
        var explored = s.players[u.owner].explored;
        bool zocFree = ignoresZoc(d);
        // moves are counted in halves (roads cost a half); a key is tile * 64 + halves
        static int halves(double m) => Math.Min(63, Math.Max(0, (int)Math.Round(m * 2)));
        var best = new Dictionary<long, int>();
        var prev = new Dictionary<long, long>();
        var queue = new PriorityQueue<long, (int t, int left, int tile)>();
        long start = (long)from * 64 + halves(u.moves);
        best[start] = 0; queue.Enqueue(start, (0, -halves(u.moves), from));
        var zoc = new Dictionary<int, bool>();
        bool inZoc(int n)
        {
            if (zoc.TryGetValue(n, out bool z)) return z;
            z = false;
            foreach (int k in neighbors(s, n))
                if (occ.mil.TryGetValue(k, out var o) && hostile(s, o.owner, u.owner) && !o.embarked && exertsZoc(unitDef(s, o))) { z = true; break; }
            return zoc[n] = z;
        }
        StepCost? step(int a, int b)
        {
            var sc = stepCost(s, u, d, a, b);
            if (sc != null || lax == 0 || d.flying || !isWater(s.tiles[b]) || (lax == 1 && s.tiles[b].terrain == "ocean")) return sc;
            if (d.cls == "naval") return lax == 2 ? new StepCost(1, false) : null;
            return new StepCost(1, !embarksOn(s, u, d, s.tiles[a]));
        }
        void reach(long key, int t, int left, int tile, long back)
        {
            if (best.TryGetValue(key, out int bt) && bt <= t) return;
            best[key] = t; prev[key] = back; queue.Enqueue(key, (t, -left, tile));
        }
        long end = -1;
        while (queue.TryDequeue(out long key, out var pr))
        {
            int tile = (int)(key / 64), left = (int)(key % 64), t = pr.t;
            if (best[key] != t) continue; // a later, worse entry for a state already settled
            if (tile == to) { end = key; break; }
            // wait here for the next turn
            if (t < ROUTE_MAX_TURNS && canStopAt(s, u, occ, tile))
            {
                int full = halves(movesOn(s, u, d, tile));
                if (full > 0) reach((long)tile * 64 + full, t + 1, full, tile, key);
            }
            if (left <= 0) continue;
            foreach (int n in neighbors(s, tile))
            {
                if (explored[n] == 0) continue;
                var sc = step(tile, n);
                if (sc == null) continue;
                if (occ.city.TryGetValue(n, out var c) && c.owner != u.owner) continue;
                if (occ.mil.TryGetValue(n, out var em) && em.owner != u.owner) continue;
                if (occ.civ.TryGetValue(n, out var ec) && ec.owner != u.owner) continue;
                bool stop = sc.stop || (!zocFree && inZoc(n));
                int after = stop ? 0 : Math.Max(0, left - halves(sc.cost));
                // out of moves where it may not stay: no way on from here
                if (after == 0 && n != to && !canStopAt(s, u, occ, n)) continue;
                reach((long)n * 64 + after, t, after, n, key);
            }
        }
        if (end < 0) return null;
        var chain = new List<long>();
        for (long k = end; ; k = prev[k]) { chain.Add(k); if (k == start) break; }
        chain.Reverse();
        var tiles = new List<int>(); var stops = new List<int>();
        int turns = best[end];
        for (int k = 0; k < chain.Count; k++)
        {
            int tile = (int)(chain[k] / 64);
            if (tiles.Count > 0 && tiles[^1] == tile) { stops.Add(tiles.Count - 1); continue; }
            tiles.Add(tile);
        }
        return (tiles, stops, turns);
    }

    public const string ROUTE_ENEMY = "An enemy stands beside it";
    /// Why a unit headed for tile `to` must stop there and then: an enemy beside it, or no way any more. Null to go on.
    /// The screen asks before a turn's moves and again when an order ended short of its tile, to say why.
    public static string? gotoHalt(State s, Unit u, int to)
    {
        if (enemyBeside(s, u)) return ROUTE_ENEMY;
        return routeTo(s, u, to % s.w, to / s.w).why;
    }

    /// Why a unit cannot be given (or keep) an order to go to (x, y), or null.
    public static string? gotoBlock(State s, Unit u, int x, int y) => routeTo(s, u, x, y).why;

    /// Moves a unit with a move order along its way as far as its moves take it this turn, one tile at a time, finding the way again
    /// at each step. It arrives (the order is done), or stops for good when there is no way any more or, at the start of any step but
    /// the first of a fresh order, an enemy stands beside it. It never attacks and never goes aboard a ship.
    static void followRoute(State s, Unit u, int to, bool fresh)
    {
        for (int n = 0; n < 64; n++)
        {
            if (!s.units.Contains(u)) return;
            if (idx(s, u.x, u.y) == to) { u.dest = null; return; }
            if (u.moves <= 0) return;
            if ((n > 0 || !fresh) && enemyBeside(s, u)) { u.dest = null; return; }
            var plan = routeTo(s, u, to % s.w, to / s.w);
            if (plan.why != null) { u.dest = null; return; }
            var occ = occupancy(s);
            var here = reachable(s, u, occ);
            int next = -1;
            // the first tile along the way that this turn's moves reach and the unit may stop on
            for (int k = 1; k < plan.tiles.Count && next < 0; k++)
            {
                int i = plan.tiles[k];
                if (here.ContainsKey(i) && canStopAt(s, u, occ, i)) next = i;
                if (plan.stops.Contains(k)) break;
            }
            if (next < 0) return;
            moveUnit(s, u, next);
        }
    }
}
