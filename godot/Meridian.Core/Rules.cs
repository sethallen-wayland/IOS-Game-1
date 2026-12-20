// Port of src/engine/rules.ts
//
// Types chosen here:
//   Occupancy  class { Dictionary<int, Unit> mil, civ; Dictionary<int, City> city }
//   StepCost   class { double cost; bool stop } — stepCost returns it, or null where the TypeScript returns null
//   Lines      List<(string, double)>  (the TypeScript's [string, number][])
//   Preview    class with the TypeScript's fields
//   reachable  Dictionary<int, double> in the TypeScript Map's insertion order
//   visibleTiles  byte[] (Uint8Array): 1 for a visible tile
namespace Meridian.Core;

public class Occupancy
{
    public Dictionary<int, Unit> mil = new();
    public Dictionary<int, Unit> civ = new();
    public Dictionary<int, City> city = new();
}

/// The result of stepCost. `Value` and `HasValue` let callers written against a nullable tuple read it too.
public class StepCost
{
    public double cost;
    public bool stop;
    public StepCost(double cost, bool stop) { this.cost = cost; this.stop = stop; }
    public StepCost Value => this;
    public bool HasValue => true;
    public void Deconstruct(out double cost, out bool stop) { cost = this.cost; stop = this.stop; }
}

public class Preview
{
    public double toDefender;
    /// Against a walled city: the damage its walls take instead (the city itself takes none while they stand).
    public double toWalls;
    public double toAttacker;
    public double attStr;
    public double defStr;
    public List<(string, double)> attLines = new();
    public List<(string, double)> defLines = new();
    public bool ranged;
    public bool kills;
    public bool dies;
}

public static partial class Engine
{
    // ---------- occupancy ----------
    public static Occupancy occupancy(State s)
    {
        var o = new Occupancy();
        // units aboard a ship take no room of their own
        foreach (var u in s.units) if (u.carrier == null) (isCivilian(u) ? o.civ : o.mil)[idx(s, u.x, u.y)] = u;
        foreach (var c in s.cities) o.city[idx(s, c.x, c.y)] = c;
        return o;
    }

    // ---------- movement ----------
    /// True when a land unit standing on this tile is carried by boats.
    public static bool embarksOn(State s, Unit u, UnitDef d, Tile t)
    {
        if (d.cls == "naval" || d.flying || !isWater(t)) return false;
        return !(ruleOf(s, u.owner) == "amphibious" && t.terrain == "coast");
    }
    static bool exertsZoc(UnitDef d) => d.cls == "melee" || d.cls == "anticav" || d.cls == "cavalry";
    /// True when a hostile fighter (melee, spear or cavalry, not afloat) stands beside tile i: entering such a tile ends a move
    /// (zone of control), and leaving one costs DISENGAGE_COST more.
    public static bool engagedAt(State s, Occupancy occ, int owner, int i)
    {
        foreach (int z in neighbors(s, i))
            if (occ.mil.TryGetValue(z, out Unit? o) && hostile(s, o.owner, owner) && !o.embarked && exertsZoc(unitDef(s, o))) return true;
        return false;
    }
    /// The extra cost of stepping out of tile i: a land unit next to enemy fighters must break away from them. Fliers, ships and
    /// units afloat are free of it.
    public static double disengageCost(State s, Occupancy occ, Unit u, UnitDef d, int i)
        => d.flying || d.cls == "naval" || isWater(s.tiles[i]) || !engagedAt(s, occ, u.owner, i) ? 0 : DISENGAGE_COST;
    static bool ignoresZoc(UnitDef d) => d.cls == "cavalry" || d.cls == "scout" || d.cls == "naval" || d.flying;

    /// Cost for a unit to step between two neighbouring tiles, or null if it cannot. `stop` ends the move there.
    public static StepCost? stepCost(State s, Unit u, UnitDef d, int fromI, int toI)
    {
        Tile t = s.tiles[toI], f = s.tiles[fromI];
        if (d.flying) return t.terrain == "ocean" && s.map == "islands" ? null : new StepCost(1, false);
        if (d.cls == "naval")
        {
            if (!isWater(t)) return null;
            if (t.terrain == "ocean" && !hasTech(s, u.owner, "cartography")) return null;
            if (t.terrain == "packice" && !hasTech(s, u.owner, "admiralty") && ruleOf(s, u.owner) != "tidal") return null;
            return new StepCost(1, reefStops(s, u, t));
        }
        var rule = ruleOf(s, u.owner);
        bool wasAfloat = embarksOn(s, u, d, f);
        bool tidal = rule == "tidal";
        if (isWater(t))
        {
            if (!embarksOn(s, u, d, t)) return new StepCost(1, wasAfloat && !tidal);
            // the ocean is crossed only aboard a ship
            if (t.terrain == "ocean" || t.terrain == "packice") return null;
            if (!hasTech(s, u.owner, "sailing")) return null;
            // the Nerethi step aboard without stopping
            return new StepCost(1, (!wasAfloat && !tidal) || reefStops(s, u, t));
        }
        if (t.terrain == "mountain") return rule == "mountains" ? new StepCost(3, wasAfloat && !tidal) : null;
        // only the Rimeborn walk on glacier (but anyone may march into a city the Rimeborn raised on the ice)
        if (t.terrain == "glacier") return rule == "giants" || cityAtI(s, toI) != null ? new StepCost(2, wasAfloat && !tidal) : null;
        double cost = 1;
        bool scout = d.cls == "scout" || d.nimble;
        if (isWoods(t) && !scout) cost = 2;
        if (t.hills && !scout) cost = 2;
        if (t.feature == "marsh" && rule != "amphibious") cost = 2;
        if (t.feature == "blightmoor") cost = 2;
        if (t.road && f.road) cost = 0.5;
        bool river = t.river && !f.river && !t.road;
        return new StepCost(cost, (wasAfloat && !tidal) || river);
    }

    /// A reef ends the move of a boat that enters it, until its owner knows Navigation.
    static bool reefStops(State s, Unit u, Tile t) => t.feature == "reef" && !hasTech(s, u.owner, "navigation") && ruleOf(s, u.owner) != "tidal";

    /// Tiles a unit can end its move on this turn, with the move points it would have left.
    public static Dictionary<int, double> reachable(State s, Unit u, Occupancy? occ = null)
    {
        occ ??= occupancy(s);
        var d = unitDef(s, u);
        var @out = new Dictionary<int, double>();
        if (u.moves <= 0) return @out;
        bool civ = isCivilian(u);
        int start = idx(s, u.x, u.y);
        if (u.carrier != null) return landings(s, u, d, start, occ);
        // a tile where one of the player's ships with room stands: moving there goes aboard, for one move
        var boards = new Dictionary<int, double>();
        var best = new Dictionary<int, double> { [start] = u.moves };
        var open = new List<int> { start };
        while (open.Count > 0)
        {
            int bi = 0;
            for (int k = 1; k < open.Count; k++) if (best[open[k]] > best[open[bi]]) bi = k;
            int cur = open[bi];
            open.RemoveAt(bi);
            double left = best[cur];
            if (left <= 0) continue;
            double breakAway = disengageCost(s, occ, u, d, cur);
            foreach (int n in neighbors(s, cur))
            {
                var step = stepCost(s, u, d, cur, n);
                occ.mil.TryGetValue(n, out Unit? em);
                if (em != null && em.owner == u.owner && canBoard(s, u, em))
                {
                    double aboardLeft = Math.Max(0, left - 1);
                    if (aboardLeft > (boards.TryGetValue(n, out double bb) ? bb : -1)) boards[n] = aboardLeft;
                }
                if (step == null) continue;
                occ.civ.TryGetValue(n, out Unit? ec);
                occ.city.TryGetValue(n, out City? city);
                if (city != null && city.owner != u.owner) continue;
                if (em != null && em.owner != u.owner) continue;
                bool stop = step.stop;
                bool canStop = (civ ? ec == null : em == null) && !boards.ContainsKey(n);
                if (ec != null && ec.owner != u.owner)
                {
                    if (civ || embarksOn(s, u, d, s.tiles[n]) || !hostile(s, u.owner, ec.owner)) continue;
                    stop = true; // capturing a civilian ends the move
                }
                if (!stop && !ignoresZoc(d) && engagedAt(s, occ, u.owner, n)) stop = true;
                double after = stop ? 0 : Math.Max(0, left - step.cost - breakAway);
                if (after > (best.TryGetValue(n, out double bn) ? bn : -1))
                {
                    bool fresh = !best.ContainsKey(n);
                    best[n] = after;
                    if (canStop) @out[n] = after;
                    if (after > 0 && (fresh || !open.Contains(n))) open.Add(n);
                }
            }
        }
        foreach (var kv in boards) if (kv.Key != start) @out[kv.Key] = kv.Value;
        // out.delete(start): copied without it, so the result still iterates in insertion order
        if (!@out.ContainsKey(start)) return @out;
        var res = new Dictionary<int, double>();
        foreach (var kv in @out) if (kv.Key != start) res[kv.Key] = kv.Value;
        return res;
    }

    /// Why a unit cannot move to a tile this turn, or null if it can.
    public static string? moveBlock(State s, Unit u, int i)
    {
        if (reachable(s, u).ContainsKey(i)) return null;
        if (u.moves <= 0) return "No moves left";
        var d = unitDef(s, u);
        var t = s.tiles[i];
        int at = idx(s, u.x, u.y);
        var ship = s.units.FirstOrDefault((o) => idx(s, o.x, o.y) == i && o.carrier == null && o.owner == u.owner && unitDef(s, o).capacity > 0);
        if (ship != null && d.cls != "naval" && !d.flying && cargoCount(s, ship) >= capacityOf(s, ship)) return "That ship is full";
        if (u.carrier != null && distI(s, at, i) > 1) return "Land on a tile beside the ship";
        if (d.cls == "naval")
        {
            if (!isWater(t) && !(cityAtI(s, i)?.owner == u.owner)) return "Ships keep to the water";
            if (t.terrain == "ocean" && !hasTech(s, u.owner, "cartography")) return "Needs Cartography to sail the ocean";
            if (t.terrain == "packice" && !hasTech(s, u.owner, "admiralty")) return "Needs Admiralty to break through pack ice";
        }
        else if (!d.flying && embarksOn(s, u, d, t))
        {
            if (t.terrain == "ocean") return "Only a ship can carry a unit across the ocean";
            if (t.terrain == "packice") return "Pack ice: no boat can carry a unit there";
            if (!hasTech(s, u.owner, "sailing")) return "Needs Sailing to embark";
        }
        if (t.terrain == "glacier" && !d.flying) return "No one can cross a glacier on foot";
        return "Cannot move there";
    }

    /// Where a unit aboard a ship can go: off onto a tile beside the ship that it could enter (landing ends its move),
    /// or aboard another of the player's ships there with room.
    static Dictionary<int, double> landings(State s, Unit u, UnitDef d, int at, Occupancy occ)
    {
        var @out = new Dictionary<int, double>();
        bool civ = isCivilian(u);
        foreach (int n in neighbors(s, at))
        {
            occ.mil.TryGetValue(n, out Unit? em);
            occ.civ.TryGetValue(n, out Unit? ec);
            occ.city.TryGetValue(n, out City? city);
            if (em != null && em.owner == u.owner && em.id != u.carrier && canBoard(s, u, em)) { @out[n] = 0; continue; }
            if (stepCost(s, u, d, at, n) == null) continue;
            if (city != null && city.owner != u.owner) continue;
            if (em != null) continue;
            if (ec != null && ec.owner != u.owner)
            {
                if (civ || embarksOn(s, u, d, s.tiles[n]) || !hostile(s, u.owner, ec.owner)) continue;
            }
            else if (civ && ec != null) continue;
            @out[n] = 0;
        }
        return @out;
    }

    // ---------- sight ----------
    public static int unitSight(State s, Unit u)
    {
        return (int)(unitDef(s, u).sight + promoSum(u, "sight"));
    }
    /// 1 for every tile the player can see right now.
    public static byte[] visibleTiles(State s, int pid)
    {
        var v = new byte[s.w * s.h];
        foreach (var u in s.units) if (u.owner == pid) foreach (int i in within(s, u.x, u.y, unitSight(s, u))) v[i] = 1;
        foreach (var c in s.cities) if (c.owner == pid) foreach (int i in within(s, c.x, c.y, citySight(c))) v[i] = 1;
        for (int i = 0; i < s.tiles.Count; i++)
        {
            var t = s.tiles[i];
            if (t.city != null && v[i] == 0 && tileOwner(s, t) == pid) v[i] = 1;
        }
        return v;
    }
    public static bool tileVisibleTo(State s, int pid, int i)
    {
        if (tileOwner(s, s.tiles[i]) == pid) return true;
        int x = i % s.w, y = i / s.w;
        foreach (var u in s.units) if (u.owner == pid && dist(s, u.x, u.y, x, y) <= unitSight(s, u)) return true;
        foreach (var c in s.cities) if (c.owner == pid && dist(s, c.x, c.y, x, y) <= citySight(c)) return true;
        return false;
    }
    /// How far a city sees: 3 tiles, 5 with the Mirror of the Sands.
    public static int citySight(City c) => c.wonders != null && c.wonders.Contains("mirror") ? 5 : 3;
    /// True if any of the player's units or cities is within r of the tile.
    public static bool presenceNear(State s, int pid, int i, int r)
    {
        int x = i % s.w, y = i / s.w;
        foreach (var u in s.units) if (u.owner == pid && dist(s, u.x, u.y, x, y) <= r) return true;
        foreach (var c in s.cities) if (c.owner == pid && dist(s, c.x, c.y, x, y) <= r) return true;
        return false;
    }
    public static bool canSeeUnit(State s, int pid, Unit u)
    {
        if (u.owner == pid) return true;
        int i = idx(s, u.x, u.y);
        if (!tileVisibleTo(s, pid, i)) return false;
        // Foresight sees through every veil and hiding place
        if (pid != NEUTRAL && (s.players[pid].foresightUntil ?? 0) >= s.turn) return true;
        var d = unitDef(s, u);
        if ((u.veiled ?? 0) >= s.turn || d.hidden == "always" || (d.hidden == "forest" && isWoods(s.tiles[i])) || (d.hidden == "rough" && (isWoods(s.tiles[i]) || s.tiles[i].hills)) || (d.hidden == "desert" && (s.tiles[i].terrain == "desert" || s.tiles[i].feature == "oasis")))
        {
            // a Seer's eyes, and a Reveal cast near, find what hides
            if (pid != NEUTRAL && (s.players[pid].revealUntil ?? -1) >= s.turn && s.players[pid].revealAt is int ra && dist(s, ra % s.w, ra / s.w, u.x, u.y) <= REVEAL_RADIUS) return true;
            if (s.units.Any((o) => o.owner == pid && unitDef(s, o).seesHidden is int r && dist(s, o.x, o.y, u.x, u.y) <= r)) return true;
            return presenceNear(s, pid, i, 1);
        }
        return true;
    }
    /// Halfling cities, quarters and improvements are seen only from within 2 tiles.
    public static bool detailHidden(State s, int pid, int i)
    {
        int? o = tileOwner(s, s.tiles[i]);
        if (o == null || o == pid || o == NEUTRAL) return false;
        return ruleOf(s, o.Value) == "hidden" && !presenceNear(s, pid, i, 2);
    }
    /// Moves the realm's wonders add to each of its ships: the Sea Beacon and the Grand Admiralty, one each.
    public static int shipMoveBonus(State s, int pid) => pid == NEUTRAL ? 0 : (hasWonder(s, pid, "beacon") ? 1 : 0) + (hasWonder(s, pid, "admiralty") ? 1 : 0);
    public static void markExplored(State s, int pid, int x, int y, int r)
    {
        var e = s.players[pid].explored;
        foreach (int i in within(s, x, y, r)) e[i] = 1;
    }

    // ---------- combat ----------
    public static double damage(double diff) => Math.Max(1, Js.Round(30 * Math.Pow(1.04, diff)));
    static double sum(List<(string, double)> l)
    {
        double n = 0;
        foreach (var x in l) n = n + x.Item2;
        return n;
    }
    static double wounded(double hp) => -Math.Floor((100 - hp) / 10);

    public static int unitRange(State s, Unit u) { var d = unitDef(s, u); return d.ranged > 0 ? (int)(d.range + promoSum(u, "range")) : 1; }
    public static bool isRangedAttacker(UnitDef d) => d.ranged > 0;

    /// A hero's own level, and a Warlord standing beside a soldier.
    static void heroLines(State s, Unit u, UnitDef d, Action<string, double> push)
    {
        // dread: raiders under dark omens, thralls in fury; and a realm's Warcall
        if (u.roams == "raider" && omens(s)) push("Dark omens", OMEN_STRENGTH);
        if (u.roams == "thrall" && thrallFury(s)) push("Fury of dread", FURY_STRENGTH);
        if (u.roams == "thrall" && s.tiles[idx(s, u.x, u.y)].feature == "blightmoor") push("On blightmoor", BLIGHT_THRALL_STRENGTH);
        if (u.owner != NEUTRAL && (s.players[u.owner].warcallUntil ?? 0) >= s.turn) push("Warcall", WARCALL_STRENGTH);
        if (d.hero) push("Hero level", HERO_LEVEL_STRENGTH * levelEarned(u));
        if (d.cls == "naval" && u.owner != NEUTRAL && hasWonder(s, u.owner, "admiralty")) push("Grand Admiralty", ADMIRALTY_STRENGTH);
        double aura = 0;
        foreach (var o in s.units) if (o != u && o.owner == u.owner && o.carrier == null && dist(s, o.x, o.y, u.x, u.y) <= 1) aura = Math.Max(aura, unitDef(s, o).aura ?? 0);
        push("Warlord nearby", aura);
    }
    /// What a unit's own state adds, attacking or defending: a blessing, a curse, the cold for a Warbear, a Colossus's kills.
    static void unitStateLines(State s, Unit u, UnitDef d, Action<string, double> push)
    {
        if ((u.blessedUntil ?? -1) >= s.turn) push("Blessed", BLESS_STRENGTH);
        if ((u.cursedUntil ?? -1) >= s.turn) push("Cursed", -CURSE_STRENGTH);
        if ((d.coldBonus ?? 0) != 0 && coldGround(s.tiles[idx(s, u.x, u.y)])) push("In the cold", d.coldBonus!.Value);
        if (d.killGrowth) push("Its slain", Math.Min(10, 2 * u.kills));
    }
    public static bool coldGround(Tile t) => t.terrain == "snow" || t.terrain == "tundra" || t.terrain == "glacier";
    /// The TypeScript's `target` object is passed as its fields: i, unit, def, city.
    static List<(string, double)> attackLines(State s, Unit a, UnitDef ad, int targetI, Unit? targetUnit = null, UnitDef? targetDef = null, City? targetCity = null)
    {
        var l = new List<(string, double)> { (ad.name, ad.ranged > 0 ? ad.ranged : ad.strength) };
        Action<string, double> push = (label, n) => { if (n != 0 && !double.IsNaN(n)) l.Add((label, n)); };
        push("Wounded", wounded(a.hp));
        if (illSupplied(s, a)) push("Ill-supplied", -Js.Round((l[0].Item2 * ILL_SUPPLIED) / 100));
        heroLines(s, a, ad, push);
        if (hasPolicy(s, a.owner, "discipline") && tileOwner(s, s.tiles[idx(s, a.x, a.y)]) == a.owner) push("Discipline", 3);
        if (hasPolicy(s, a.owner, "legacy-empire") && tileOwner(s, s.tiles[idx(s, a.x, a.y)]) == a.owner) push("Imperial legacy", 2);
        if (ruleOf(s, a.owner) == "hidden") push("Hollish", -3);
        push(a.corps == 2 ? "Army" : "Corps", corpsStrength(a));
        if (targetUnit != null) push("Against units", ad.vsUnits ?? 0);
        if (targetDef != null && targetDef.flying && (ad.cls == "ranged" || (ad.vsUnits ?? 0) > 0)) push("Against fliers", VS_FLIERS);
        if (dedicated(s, a.owner, "glory")) push("Glory", 3);
        unitStateLines(s, a, ad, push);
        if (hasStateBonus(s, a.owner, "mercenaries") && tileOwner(s, s.tiles[idx(s, a.x, a.y)]) == a.owner) push("Mercenaries", 3);
        {
            int foe = targetUnit?.owner ?? targetCity?.owner ?? NEUTRAL;
            if (inEmergencyOn(s, a.owner, foe)) push("Coalition", EMERGENCY_STRENGTH);
            if (foe != NEUTRAL && a.owner != NEUTRAL) push("Military alliance", alliesOf(s, a.owner, "military").Where((x) => atWar(s, x.other, foe)).Select((x) => (double)x.level).DefaultIfEmpty(0).Max());
        }
        push("Promotions", promoSum(a, "attack") + (targetCity != null ? promoSum(a, "vsCity") : promoSum(a, "vsUnits"))
            + (targetUnit != null && targetUnit.hp < 100 ? promoSum(a, "vsWounded") : 0));
        if ((ad.forestBonus ?? 0) != 0 && isWoods(s.tiles[idx(s, a.x, a.y)])) push("In forest", ad.forestBonus!.Value);
        if (targetDef != null && ad.cls == "anticav" && targetDef.cls == "cavalry") push("Against cavalry", 10);
        if (targetUnit != null && ad.cls == "siege") push("Siege engine against a unit", -17);
        if (targetCity != null && ad.ranged > 0 && ad.cls != "siege") push("Ranged against a city", -17);
        if (targetCity != null && (ad.cityBonus ?? 0) != 0) push("Against a city", ad.cityBonus!.Value);
        double flank = 0;
        foreach (int n in neighbors(s, targetI))
            foreach (var o in s.units) if (o != a && o.owner == a.owner && !isCivilian(o) && o.carrier == null && idx(s, o.x, o.y) == n) flank += 2;
        push("Flanking", flank);
        return l;
    }
    /// The TypeScript's `a` object is passed as its fields: ranged, def, fromI.
    static List<(string, double)> defenceLines(State s, Unit d, UnitDef dd, bool aRanged, UnitDef? aDef = null, int? aFromI = null)
    {
        int i = idx(s, d.x, d.y);
        var t = s.tiles[i];
        if (d.embarked) return new List<(string, double)> { ("Embarked", EMBARKED_STRENGTH) };
        var l = new List<(string, double)> { (dd.name, dd.strength) };
        Action<string, double> push = (label, n) => { if (n != 0 && !double.IsNaN(n)) l.Add((label, n)); };
        push("Wounded", wounded(d.hp));
        if (illSupplied(s, d)) push("Ill-supplied", -Js.Round((dd.strength * ILL_SUPPLIED) / 100));
        heroLines(s, d, dd, push);
        if (hasPolicy(s, d.owner, "discipline") && tileOwner(s, t) == d.owner) push("Discipline", 3);
        if (hasPolicy(s, d.owner, "legacy-empire") && tileOwner(s, t) == d.owner) push("Imperial legacy", 2);
        if (ruleOf(s, d.owner) == "hidden") push("Hollish", -3);
        push(d.corps == 2 ? "Army" : "Corps", corpsStrength(d));
        if (dedicated(s, d.owner, "glory")) push("Glory", 3);
        unitStateLines(s, d, dd, push);
        if (hasStateBonus(s, d.owner, "mercenaries") && tileOwner(s, t) == d.owner) push("Mercenaries", 3);
        if (aFromI != null && s.units.FirstOrDefault((x) => idx(s, x.x, x.y) == aFromI.Value && !isCivilian(x)) is Unit att && inEmergencyOn(s, d.owner, att.owner)) push("Coalition", EMERGENCY_STRENGTH);
        if (aDef?.cls != "arcane" && isRough(t)) push("Rough ground", 3);
        if (!aRanged && aFromI != null && t.river && !s.tiles[aFromI.Value].river) push("Behind a river", 5);
        push("Fortified", d.fortified * 3);
        if (d.owner != NEUTRAL && (s.players[d.owner].foresightUntil ?? 0) >= s.turn) push("Foresight", FORESIGHT_DEFENCE);
        push("Promotions", promoSum(d, "defend") + (aRanged ? promoSum(d, "vsRanged") : 0));
        if ((dd.defendBonus ?? 0) != 0) push(dd.name, dd.defendBonus!.Value);
        if ((dd.forestBonus ?? 0) != 0 && isWoods(t)) push("In forest", dd.forestBonus!.Value);
        // support: friends beside a defender hold the line with it (a city's garrison stands alone; its walls are its support)
        if (cityAtI(s, i) == null)
        {
            double support = 0;
            foreach (int n in neighbors(s, i))
                foreach (var o in s.units) if (o != d && o.owner == d.owner && !isCivilian(o) && o.carrier == null && !o.embarked && idx(s, o.x, o.y) == n) support += SUPPORT_BONUS;
            push("Support", promoSpecial(d, "phalanx") ? support * 2 : support);
            // soldiers of a military ally beside it hold the line too
            double allied = 0;
            if (d.owner != NEUTRAL)
                foreach (int n in neighbors(s, i))
                    foreach (var o in s.units) if (o.owner != d.owner && o.owner != NEUTRAL && !isCivilian(o) && o.carrier == null && !o.embarked && idx(s, o.x, o.y) == n && allianceOf(s, d.owner, o.owner)?.kind == "military") allied += ALLY_SUPPORT;
            push("Allied support", allied);
        }
        if (dd.cls == "naval" && t.feature == "reef") push("Behind the reef", REEF_DEFENCE);
        if ((dd.shoreDefence ?? 0) != 0 && (isWater(t) || neighbors(s, i).Any((n) => isWater(s.tiles[n])))) push("Holding the shore", dd.shoreDefence!.Value);
        if (dd.cls == "anticav" && aDef?.cls == "cavalry") push("Against cavalry", 10);
        return l;
    }

    public static Preview previewAttack(State s, Unit a, Unit d)
    {
        UnitDef ad = unitDef(s, a), dd = unitDef(s, d);
        bool ranged = isRangedAttacker(ad);
        var attLines = attackLines(s, a, ad, idx(s, d.x, d.y), targetUnit: d, targetDef: dd);
        var defLines = defenceLines(s, d, dd, ranged, aDef: ad, aFromI: idx(s, a.x, a.y));
        double attStr = sum(attLines), defStr = sum(defLines);
        double toDefender = damage(attStr - defStr);
        double toAttacker = ranged ? 0 : damage(defStr - attStr);
        bool kills = toDefender >= d.hp;
        return new Preview { toDefender = toDefender, toAttacker = toAttacker, attStr = attStr, defStr = defStr, attLines = attLines, defLines = defLines, ranged = ranged, kills = kills, dies = !kills && toAttacker >= a.hp };
    }

    public static List<(string, double)> cityStrength(State s, City c)
    {
        var l = new List<(string, double)>();
        var g = s.units.FirstOrDefault((u) => u.x == c.x && u.y == c.y && !isCivilian(u) && u.owner == c.owner && u.carrier == null);
        double own = 10 + 2 * c.size;
        double quarter = garrisonStrength(s, c);
        List<(string, double)> more() { if (quarter != 0) l.Add(("Garrison quarter on high ground", quarter)); if (c.dark) l.Add(("Dark stone", 15)); return l; }
        if (g != null)
        {
            double @base = unitDef(s, g).strength;
            double gs = @base + wounded(g.hp) - (illSupplied(s, g) ? Js.Round((@base * ILL_SUPPLIED) / 100) : 0);
            if (gs > own) { l.Add(($"Garrison: {unitDef(s, g).name}", gs)); if (hasPolicy(s, c.owner, "garrison")) l.Add(("Garrison duty", 6)); return more(); }
        }
        l.Add(($"{c.name} (size {Js.Str(c.size)})", own));
        if (hasPolicy(s, c.owner, "garrison")) l.Add(("Garrison duty", 6));
        return more();
    }
    public static Preview previewCityAttack(State s, Unit a, City c)
    {
        var ad = unitDef(s, a);
        bool ranged = isRangedAttacker(ad);
        var attLines = attackLines(s, a, ad, idx(s, c.x, c.y), targetCity: c);
        var defLines = cityStrength(s, c);
        double attStr = sum(attLines), defStr = sum(defLines);
        double toAttacker = ranged ? 0 : damage(defStr - attStr);
        bool dies = toAttacker >= a.hp;
        // melee soldiers beside a siege tower of theirs go over the walls
        bool overWalls = !ranged && ad.cls != "siege" && s.units.Any((o) => o.owner == a.owner && unitDef(s, o).siegeTower && dist(s, o.x, o.y, a.x, a.y) <= 1);
        if (c.walls > 0 && !overWalls)
        {
            // standing walls take the blow: siege engines batter them at full strength, missiles at half, blades hardly at all
            double share = ad.cls == "siege" ? 1 : ranged ? WALL_SHARE_RANGED : WALL_SHARE_MELEE;
            if (hasPolicy(s, a.owner, "sappers")) share *= 1.5;
            if (promoSpecial(a, "breach")) share *= 2;
            double toWalls = Math.Min(c.walls, Math.Max(1, Js.Round(damage(attStr - defStr) * share)));
            return new Preview { toDefender = 0, toWalls = toWalls, toAttacker = toAttacker, attStr = attStr, defStr = defStr, attLines = attLines, defLines = defLines, ranged = ranged, kills = false, dies = dies };
        }
        double toDefender = Math.Min(c.hp, damage(attStr - defStr));
        // a flier may batter a city but never take it: it leaves it at 1
        if (ad.noCapture) toDefender = Math.Min(toDefender, Math.Max(0, c.hp - 1));
        return new Preview { toDefender = toDefender, toAttacker = toAttacker, attStr = attStr, defStr = defStr, attLines = attLines, defLines = defLines, ranged = ranged, kills = !ranged && !dies && toDefender >= c.hp, dies = dies };
    }
    public static double strikeStrength(State s, City c) => Math.Max(15, c.bestRanged) + (hasTech(s, c.owner, "ballistics") ? 10 : 0);
    /// How far a city strikes: 2 tiles, 3 with Bastions.
    public static int strikeRange(State s, City c) => c.owner != NEUTRAL && hasTech(s, c.owner, "bastions") ? 3 : 2;
    public static bool canStrike(City c) => c.buildings.Contains("walls") && !c.struck;
    public static Preview previewStrike(State s, City c, Unit d)
    {
        var dd = unitDef(s, d);
        var attLines = new List<(string, double)> { ($"{c.name} walls", strikeStrength(s, c)) };
        var defLines = defenceLines(s, d, dd, true);
        double attStr = sum(attLines), defStr = sum(defLines);
        double toDefender = damage(attStr - defStr);
        return new Preview { toDefender = toDefender, toAttacker = 0, attStr = attStr, defStr = defStr, attLines = attLines, defLines = defLines, ranged = true, kills = toDefender >= d.hp, dies = false };
    }

    /// Why this unit cannot attack that unit, or null.
    public static string? attackBlock(State s, Unit a, Unit d)
    {
        var ad = unitDef(s, a);
        if (ad.siegeTower || ad.decoy) return ad.decoy ? "A mirage cannot fight" : "A siege tower does not fight";
        if (a.owner == d.owner) return "That is your own unit";
        if (!hostile(s, a.owner, d.owner)) return "You are at peace: declare war first";
        if (isCivilian(a)) return "Civilians cannot attack";
        if (isCivilian(d)) return "Move onto a civilian to capture it";
        if (a.carrier != null) return "Units aboard a ship cannot attack";
        if (d.carrier != null) return "That unit is aboard a ship: attack the ship";
        if (a.embarked) return "Embarked units cannot attack";
        if (a.attacksLeft <= 0) return "Already attacked this turn";
        int ai = idx(s, a.x, a.y), di = idx(s, d.x, d.y);
        if (cityAtI(s, di) != null) return "Attack the city instead";
        if (!canSeeUnit(s, a.owner, d)) return "Target is not visible";
        int range = distI(s, ai, di);
        if (isRangedAttacker(ad))
        {
            if (range > unitRange(s, a)) return "Out of range";
            if (ad.cls == "siege" && !ad.moveAndFire && a.moved) return "Siege engines cannot move and fire";
            return null;
        }
        if (a.moves <= 0) return "No moves left";
        if (range != 1) return "Not adjacent";
        if (stepCost(s, a, ad, ai, di) == null) return "Cannot reach that ground";
        if (embarksOn(s, a, ad, s.tiles[di])) return "Cannot attack onto water";
        return null;
    }
    public static string? cityAttackBlock(State s, Unit a, City c)
    {
        var ad = unitDef(s, a);
        if (ad.siegeTower || ad.decoy) return ad.decoy ? "A mirage cannot fight" : "A siege tower does not fight";
        if (a.owner == c.owner) return "That is your own city";
        if (!hostile(s, a.owner, c.owner)) return "You are at peace: declare war first";
        if (isCivilian(a)) return "Civilians cannot attack";
        if (a.carrier != null) return "Units aboard a ship cannot attack";
        if (a.embarked) return "Embarked units cannot attack";
        if (a.attacksLeft <= 0) return "Already attacked this turn";
        int range = dist(s, a.x, a.y, c.x, c.y);
        if (isRangedAttacker(ad))
        {
            if (range > unitRange(s, a)) return "Out of range";
            if (ad.cls == "siege" && !ad.moveAndFire && a.moved) return "Siege engines cannot move and fire";
            if (c.hp <= 0) return "The city has no defences left: take it with a melee unit";
            return null;
        }
        if (a.moves <= 0) return "No moves left";
        if (range != 1) return "Not adjacent";
        if (ad.cls == "naval") return "Ships cannot storm a city";
        return null;
    }
    public static string? strikeBlock(State s, City c, Unit d)
    {
        if (!c.buildings.Contains("walls")) return "The city has no walls";
        if (c.struck) return "The city has already struck this turn";
        if (d.owner == c.owner) return "That is your own unit";
        if (!hostile(s, c.owner, d.owner)) return "You are at peace: declare war first";
        if (isCivilian(d)) return "Not a military unit";
        if (d.carrier != null) return "That unit is aboard a ship";
        if (dist(s, c.x, c.y, d.x, d.y) > strikeRange(s, c)) return "Out of range";
        if (cityAtI(s, idx(s, d.x, d.y)) != null) return "Cannot strike a unit inside a city";
        if (!canSeeUnit(s, c.owner, d)) return "Target is not visible";
        return null;
    }
}
