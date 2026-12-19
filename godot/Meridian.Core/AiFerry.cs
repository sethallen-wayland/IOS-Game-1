// The computer players' ferrying: ships carry settlers and soldiers to land across the sea.
//
// Each turn, once: the units that want a crossing (a settler whose site lies over the sea, a soldier whose target does) are
// matched to the realm's ships with room, nearest first, and each is given a shore tile to wait on (`m.riders`, `m.pickup`).
// An empty ship sails alongside the nearest of its riders and waits there; a rider boards when the ship is within its reach.
// A laden ship waits only for riders that can board it this turn, then sails for the water off its first passenger's goal,
// where the passengers land. Ships act before everyone else, so a ship can come alongside before its riders move.
// Nothing here is kept between turns except, as with `noSite`, the turn a realm last wanted a ship it did not have.
using static Meridian.Core.Engine;

namespace Meridian.Core;

public static partial class Ai
{
    /// Per player (siteKey): the last turn a unit waited for a ship the realm did not have, or could not spare.
    static readonly Dictionary<string, int> wantFerry = new();
    static bool ferryWanted(State s, int pid) => wantFerry.TryGetValue(siteKey(s, pid), out var t) && t >= s.turn - 1;

    static bool isTransport(State s, Unit u) => u.carrier == null && unitDef(s, u).capacity > 0;
    static bool hasTransport(State s, int pid)
    {
        foreach (var u in s.units) if (u.owner == pid && isTransport(s, u)) return true;
        return false;
    }
    /// True if moving there would take the unit aboard one of its ships (which only a ferry rider means to do).
    static bool boards(State s, Occupancy occ, Unit u, int i) => u.carrier == null && occ.mil.TryGetValue(i, out var m) && m != u && canBoard(s, u, m);
    static bool sailable(State s, int pid, Tile t) => isWater(t) && (t.terrain != "ocean" || hasTech(s, pid, "cartography"))
        && (t.terrain != "packice" || hasTech(s, pid, "admiralty") || ruleOf(s, pid) == "tidal");

    /// Steps over water the player's ships can sail, from every tile to the nearest of `sources`; -1 where they cannot.
    static short[] sailFrom(State s, int pid, List<int> sources)
    {
        var f = new short[s.w * s.h];
        Array.Fill(f, (short)-1);
        foreach (int i in sources) f[i] = 0;
        var frontier = new List<int>(sources);
        while (frontier.Count > 0)
        {
            var next = new List<int>();
            foreach (int c in frontier) foreach (int n in neighbors(s, c))
            {
                if (f[n] >= 0 || !sailable(s, pid, s.tiles[n])) continue;
                f[n] = unchecked((short)(f[c] + 1)); next.Add(n);
            }
            frontier = next;
        }
        return f;
    }
    /// Steps for the current player's ships from every tile to `target`.
    static short[] shipField(State s, Memo m, int target)
    {
        if (m.shipFields.TryGetValue(target, out var f)) return f;
        f = sailFrom(s, s.current, new List<int> { target });
        if (m.shipFields.Count > 40) m.shipFields.Clear();
        m.shipFields[target] = f;
        return f;
    }
    /// Water the realm's ships can reach: from its ships, and from the water beside its cities on the sea. Null when none.
    static bool[]? seaReach(State s, Memo m)
    {
        if (m.reachSet) return m.reach;
        m.reachSet = true;
        int pid = s.current;
        var src = new List<int>();
        foreach (var u in s.units) if (u.owner == pid && isTransport(s, u)) src.Add(idx(s, u.x, u.y));
        foreach (var c in s.cities)
        {
            if (c.owner != pid || !(activeQuarter(c, "harbour") || seaCity(s, c))) continue;
            foreach (int n in neighbors(s, idx(s, c.x, c.y))) if (sailable(s, pid, s.tiles[n]) && !src.Contains(n)) src.Add(n);
        }
        if (src.Count == 0) return null;
        var f = sailFrom(s, pid, src);
        var r = new bool[f.Length];
        for (int i = 0; i < f.Length; i++) r[i] = f[i] >= 0 && isWater(s.tiles[i]);
        m.reach = r;
        return r;
    }
    /// True if the realm's ships could put a unit ashore within two tiles of this one.
    static bool byShip(State s, Memo m, int i)
    {
        var r = seaReach(s, m);
        if (r == null) return false;
        foreach (int k in within(s, i % s.w, i / s.w, 2)) if (r[k]) return true;
        return false;
    }
    /// True if one of the current player's ships could reach the water off the shore of a goal's land.
    static bool shipCanLand(State s, Memo m, int goal)
    {
        var df = dropField(s, m, goal);
        if (df == null) return false;
        foreach (var u in s.units) if (u.owner == s.current && isTransport(s, u) && df[idx(s, u.x, u.y)] >= 0) return true;
        return false;
    }
    /// True if a unit can get to a goal on foot, or by embarking along the coast.
    static bool overLand(State s, Memo m, Unit u, int goal)
    {
        if (unitDef(s, u).flying) return true;
        int here = idx(s, u.x, u.y);
        string walk = walkOf(s, u.owner);
        if (field(s, m, goal, walk)[here] >= 0) return true;
        return hasTech(s, u.owner, "sailing") && field(s, m, goal, walk, true)[here] >= 0;
    }

    /// For a settler: the best site within 14 tiles on other land the realm's ships reach (none it could walk or coast to), and its worth.
    static (int goal, double v) overseasSite(State s, Memo m, Unit u)
    {
        if (seaReach(s, m) == null) return (-1, double.NegativeInfinity);
        int pid = u.owner, here = idx(s, u.x, u.y);
        string walk = walkOf(s, pid);
        var fw = field(s, m, here, walk);
        var fs = hasTech(s, pid, "sailing") ? field(s, m, here, walk, true) : null;
        int goal = -1; double bv = double.NegativeInfinity;
        foreach (int i in within(s, u.x, u.y, 14))
        {
            if (isWater(s.tiles[i]) || fw[i] >= 0 || (fs != null && fs[i] >= 0)) continue;
            if (!byShip(s, m, i)) continue;
            double v = siteScore(s, pid, i);
            if (double.IsNegativeInfinity(v)) continue;
            if (enemiesNear(s, pid, i % s.w, i / s.w, 2).Count > 0) continue;
            v -= dist(s, u.x, u.y, i % s.w, i / s.w) * 0.8 + 3;
            if (v > bv) { bv = v; goal = i; }
        }
        return (goal, bv);
    }
    /// A settler aboard a ship: the best site within 12 tiles of the ship that the realm's ships can reach.
    static int aboardSite(State s, Memo m, Unit u)
    {
        int pid = u.owner;
        int goal = -1; double bv = double.NegativeInfinity;
        foreach (int i in within(s, u.x, u.y, 12))
        {
            if (isWater(s.tiles[i]) || !byShip(s, m, i)) continue;
            double v = siteScore(s, pid, i);
            if (double.IsNegativeInfinity(v)) continue;
            if (enemiesNear(s, pid, i % s.w, i / s.w, 2).Count > 0) continue;
            v -= dist(s, u.x, u.y, i % s.w, i / s.w) * 0.8;
            if (v > bv) { bv = v; goal = i; }
        }
        return goal;
    }

    /// Where a unit not yet aboard wants a ship to take it, or -1 if it has no crossing to make.
    static int ferryGoal(State s, Memo m, Unit u)
    {
        int pid = u.owner;
        if (u.type == "settler")
        {
            if (!s.cities.Any((c) => c.owner == pid)) return -1;
            int g = settlerGoal(s, m, u);
            return g >= 0 && m.overseas.Contains(u.id) ? g : -1;
        }
        if (isCivilian(u)) return -1;
        var d = unitDef(s, u);
        if (d.cls == "scout" || d.cls == "naval" || d.flying || u.hp < 60) return -1;
        if (assignGarrisons(s, m).ContainsKey(u.id)) return -1;
        var target = pickTarget(s, m);
        if (target == null) return -1;
        int ti = idx(s, target.x, target.y);
        return overLand(s, m, u, ti) ? -1 : ti;
    }
    /// True if a settler founding here would want a guard: hostile soldiers or beasts near it, or a hostile city.
    static bool dangerous(State s, int pid, int i)
    {
        int x = i % s.w, y = i / s.w;
        if (enemiesNear(s, pid, x, y, 5).Count > 0) return true;
        foreach (var c in s.cities) if (hostile(s, c.owner, pid) && c.owner != NEUTRAL && dist(s, c.x, c.y, x, y) <= 6) return true;
        return false;
    }
    /// A tile on the unit's own shore (or the tile it stands on) beside water the ship reaches, the nearest on foot; or -1.
    static int pickupFor(State s, Memo m, Unit u, short[] sf)
    {
        int pid = u.owner, here = idx(s, u.x, u.y);
        string walk = walkOf(s, pid);
        var fw = field(s, m, here, walk);
        int best = -1; double bv = double.PositiveInfinity;
        foreach (int i in within(s, u.x, u.y, 10))
        {
            if (i != here && (fw[i] < 0 || (isWater(s.tiles[i]) && !(walk == "lizard" && s.tiles[i].terrain == "coast")))) continue;
            int sw = -1;
            foreach (int n in neighbors(s, i)) if (sf[n] >= 0 && sailable(s, pid, s.tiles[n]) && (sw < 0 || sf[n] < sw)) sw = sf[n];
            if (sw < 0) continue;
            double v = (i == here ? 0 : fw[i]) + sw * 0.25;
            if (v < bv) { bv = v; best = i; }
        }
        return best;
    }
    /// Once a turn: who waits for which ship, and where.
    static void planFerries(State s, Memo m)
    {
        if (m.riders != null) return;
        m.riders = new Dictionary<int, int>();
        int pid = s.current;
        var want = new List<(Unit u, int goal)>();
        foreach (var u in s.units)
        {
            if (u.owner != pid || u.carrier != null) continue;
            var d = unitDef(s, u);
            if (d.flying || d.cls == "naval") continue;
            int g = ferryGoal(s, m, u);
            if (g >= 0) want.Add((u, g));
        }
        // a settler bound over the sea where there is danger takes a soldier with it
        foreach (var (su, sg) in want.ToList())
        {
            if (su.type != "settler" || !dangerous(s, pid, sg)) continue;
            Unit? guard = null; int gd = 99;
            foreach (var v in s.units)
            {
                if (v.owner != pid || v.carrier != null || isCivilian(v) || v.hp < 60) continue;
                var vd = unitDef(s, v);
                if (vd.cls == "scout" || vd.cls == "naval" || vd.flying || want.Any((w) => w.u == v)) continue;
                if (assignGarrisons(s, m).ContainsKey(v.id)) continue;
                int dd = dist(s, v.x, v.y, su.x, su.y);
                if (dd <= 6 && dd < gd) { gd = dd; guard = v; }
            }
            if (guard == null) continue;
            want.Add((guard, sg));
            m.escorts[guard.id] = sg;
        }
        if (want.Count == 0) return;
        int placed = 0;
        foreach (var ship in s.units)
        {
            if (ship.owner != pid || !isTransport(s, ship)) continue;
            int load = cargoCount(s, ship), room = capacityOf(s, ship) - load;
            if (room <= 0) continue;
            var sf = shipField(s, m, idx(s, ship.x, ship.y));
            var cands = new List<(int dd, Unit u, int pk)>();
            foreach (var (u, _) in want)
            {
                if (m.riders.ContainsKey(u.id)) continue;
                int dd = dist(s, ship.x, ship.y, u.x, u.y);
                if (dd > (load > 0 ? 3 : 16)) continue;
                int pk = pickupFor(s, m, u, sf);
                if (pk >= 0) cands.Add((dd, u, pk));
            }
            cands.Sort((a, b) => a.dd != b.dd ? a.dd - b.dd : a.u.id - b.u.id);
            for (int k = 0; k < cands.Count && k < room; k++) { m.riders[cands[k].u.id] = ship.id; m.pickup[cands[k].u.id] = cands[k].pk; placed++; }
        }
        if (placed < want.Count) wantFerry[siteKey(s, pid)] = s.turn;
    }

    /// A unit that wants a crossing: board its ship if it can reach it, else walk to its shore tile and wait there.
    static Act? ferryRide(State s, Memo m, Unit u, Occupancy occ, int goal)
    {
        planFerries(s, m);
        if (!m.riders!.TryGetValue(u.id, out int sid)) return null;
        var ship = unitById(s, sid);
        if (ship == null || ship.carrier != null) return null;
        int st = idx(s, ship.x, ship.y), here = idx(s, u.x, u.y);
        if (u.moves > 0 && canBoard(s, u, ship) && reachable(s, u, occ).ContainsKey(st)) return new Act { type = "move", unit = u.id, x = ship.x, y = ship.y };
        if (m.moved.Contains(u.id) || !m.pickup.TryGetValue(u.id, out int pk) || pk == here) return null;
        return stepToward(s, m, u, pk, occ);
    }

    /// The water off a goal's shore, nearest the goal: steps there for the current player's ships; null if there is none.
    static short[]? dropField(State s, Memo m, int goal)
    {
        if (m.drops.TryGetValue(goal, out var f)) return f.Length == 0 ? null : f;
        int pid = s.current;
        var fg = field(s, m, goal, walkOf(s, pid));
        int least = int.MaxValue;
        for (int i = 0; i < fg.Length; i++)
            if (fg[i] >= 0 && neighbors(s, i).Any((n) => sailable(s, pid, s.tiles[n]))) least = Math.Min(least, fg[i]);
        var src = new List<int>();
        if (least != int.MaxValue)
            for (int i = 0; i < fg.Length; i++)
            {
                if (fg[i] < 0 || fg[i] > least + 3) continue;
                foreach (int n in neighbors(s, i)) if (sailable(s, pid, s.tiles[n]) && !src.Contains(n)) src.Add(n);
            }
        f = src.Count == 0 ? Array.Empty<short>() : sailFrom(s, pid, src);
        m.drops[goal] = f;
        return f.Length == 0 ? null : f;
    }
    /// Where a unit aboard is bound: a settler to a site near the ship; a soldier to the army's target, else home.
    static int cargoGoal(State s, Memo m, Unit u)
    {
        if (m.goals.TryGetValue(u.id, out int g)) return g;
        if (u.type == "settler")
        {
            // the site it set out for, if still free; else the best near the ship
            g = seaSites.TryGetValue(siteKey(s, u.owner) + ":" + u.id.ToString(System.Globalization.CultureInfo.InvariantCulture), out var k)
                && !double.IsNegativeInfinity(siteScore(s, u.owner, k)) && byShip(s, m, k) ? k : aboardSite(s, m, u);
        }
        else if (carrierOf(s, u) is Unit sh && cargoOf(s, sh).FirstOrDefault((x) => x.type == "settler") is Unit st)
            g = cargoGoal(s, m, st); // an escort lands where its settler does
        else
        {
            var target = pickTarget(s, m);
            if (target != null) g = idx(s, target.x, target.y);
            else { var home = nearestCity(s, citiesOf(s, u.owner), u); g = home != null ? idx(s, home.x, home.y) : -1; }
        }
        if (g < 0) { var home = nearestCity(s, citiesOf(s, u.owner), u); g = home != null ? idx(s, home.x, home.y) : -1; }
        m.goals[u.id] = g;
        return g;
    }
    /// A unit aboard: land when the ship lies off its goal's shore (or cannot get there), on the tile nearest the goal.
    static Act? cargoAction(State s, Memo m, Unit u, Occupancy occ)
    {
        if (u.moves <= 0) return null;
        var ship = carrierOf(s, u);
        if (ship == null) return null;
        int st = idx(s, ship.x, ship.y);
        int goal = cargoGoal(s, m, u);
        var df = goal >= 0 ? dropField(s, m, goal) : null;
        bool there = df != null && df[st] == 0, stuck = df == null || df[st] < 0;
        if (!there && !stuck) return null;
        string walk = walkOf(s, u.owner);
        var fg = goal >= 0 ? field(s, m, goal, walk) : null;
        int best = -1; double bv = double.PositiveInfinity;
        foreach (var kv in reachable(s, u, occ))
        {
            int i = kv.Key; var t = s.tiles[i];
            if (isWater(t) && !(walk == "lizard" && t.terrain == "coast")) continue;
            if (occ.mil.TryGetValue(i, out var other) && other.owner == u.owner && unitDef(s, other).capacity > 0) continue;
            double v = fg != null && fg[i] >= 0 ? fg[i] : stuck ? 50 : double.PositiveInfinity;
            if (double.IsPositiveInfinity(v)) continue;
            if (enemiesNear(s, u.owner, i % s.w, i / s.w, 1).Count > 0) v += 3;
            if (v < bv) { bv = v; best = i; }
        }
        return best < 0 ? null : new Act { type = "move", unit = u.id, x = best % s.w, y = best / s.w };
    }

    /// The reachable tile that brings a ship nearest `want` steps of a field (0: onto the field's sources), or null to stay.
    static Act? sail(State s, Unit ship, short[] f, Occupancy occ, int want = 0)
    {
        int here = idx(s, ship.x, ship.y);
        double score(int i) => f[i] < 0 ? 9999 : Math.Abs(f[i] - want);
        int best = here; double bv = score(here);
        foreach (var kv in reachable(s, ship, occ))
        {
            double v = score(kv.Key) - kv.Value * 0.01;
            if (v < bv - 1e-9) { bv = v; best = kv.Key; }
        }
        return best == here ? null : new Act { type = "move", unit = ship.id, x = best % s.w, y = best / s.w };
    }
    /// A ship's part in ferrying. False when it has none this turn; else `act` is its move, or null to wait where it is.
    static bool ferryDuty(State s, Memo m, Unit ship, Occupancy occ, out Act? act)
    {
        act = null;
        if (!isTransport(s, ship)) return false;
        planFerries(s, m);
        var cargo = cargoOf(s, ship);
        int st = idx(s, ship.x, ship.y);
        var waiting = new List<Unit>();
        foreach (var kv in m.riders!)
        {
            if (kv.Value != ship.id) continue;
            var r = unitById(s, kv.Key);
            if (r != null && r.carrier == null) waiting.Add(r);
        }
        waiting.Sort((a, b) => { int d = dist(s, a.x, a.y, ship.x, ship.y) - dist(s, b.x, b.y, ship.x, ship.y); return d != 0 ? d : a.id - b.id; });
        if (cargo.Count == 0 && waiting.Count == 0) return false;
        bool idle = ship.moves <= 0 || m.moved.Contains(ship.id);
        if (cargo.Count > 0)
        {
            // wait only for riders that can come aboard this turn
            foreach (var r in waiting) if (r.moves > 0 && reachable(s, r, occ).ContainsKey(st)) return true;
            int goal = cargoGoal(s, m, cargo[0]);
            var df = goal >= 0 ? dropField(s, m, goal) : null;
            if (df != null && df[st] == 0) return true; // off the shore: the passengers land
            if (idle) return true;
            if (df != null && df[st] > 0) { act = sail(s, ship, df, occ); return true; }
            // no way there by sea: back to the nearest city, where the passengers land
            var home = nearestCity(s, citiesOf(s, ship.owner), ship);
            if (home == null) return true;
            act = sail(s, ship, shipField(s, m, idx(s, home.x, home.y)), occ, 1);
            return true;
        }
        var first = waiting[0];
        // alongside the rider: it boards on its own move (out of a city's tile both share, the ship moves off first)
        if (dist(s, first.x, first.y, ship.x, ship.y) == 1) return true;
        if (idle || !m.pickup.TryGetValue(first.id, out int pk)) return true;
        act = sail(s, ship, shipField(s, m, pk), occ, 1);
        return true;
    }
}
