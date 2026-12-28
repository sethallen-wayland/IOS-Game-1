// Port of src/engine/city.ts
namespace Meridian.Core;

public static partial class Engine
{
    public static string itemKey(QueueItem item) => $"{item.kind}:{item.id}";
    public static string itemName(State s, City c, QueueItem item)
    {
        var race = raceOf(s, c.owner);
        if (item.kind == "unit") return unitDefFor(race, item.id).name;
        if (item.kind == "building") return buildingDefFor(race, item.id).name;
        if (item.kind == "quarter") return $"{QUARTERS[item.id].name} quarter";
        if (item.kind == "wonder") return WONDER_BY_ID[item.id].name;
        return $"Repair {QUARTERS[item.id].name}";
    }
    /// Percent off a soldier's cost from government and cards (negative costs more).
    public static double soldierCut(State s, int pid)
    {
        if (pid == NEUTRAL) return 0;
        double n = hasGov(s, pid, "warhost") ? 15 : hasGov(s, pid, "empire") ? 10 : hasGov(s, pid, "republic") || hasGov(s, pid, "commonwealth") ? -REPUBLIC_SOLDIER_COST : 0;
        if (hasPolicy(s, pid, "levy")) n += 20;
        if (hasPolicy(s, pid, "legacy-warhost")) n += 10;
        if (hasStateBonus(s, pid, "smiths")) n += 10;
        return n;
    }
    public static double itemCost(State s, City c, QueueItem item)
    {
        var race = raceOf(s, c.owner);
        double cut(double n, double pct) => Math.Max(1, Js.Round((n * (100 - pct)) / 100));
        double masons = hasPolicy(s, c.owner, "masons") ? 15 : 0;
        double stone = item.kind == "wonder" && hasStateBonus(s, c.owner, "stonecutters") ? 10 : 0;
        if (item.kind == "unit")
        {
            var d = unitDefFor(race, item.id);
            if (item.id == "settler") return cut(d.cost, (hasPolicy(s, c.owner, "frontier") ? 30 : 0));
            bool soldier = d.cls != "civilian" && !d.hero;
            return cut(d.cost, soldier ? soldierCut(s, c.owner) : 0);
        }
        if (item.kind == "building") return cut(buildingDefFor(race, item.id).cost, masons);
        if (item.kind == "wonder") return cut(WONDER_BY_ID[item.id].cost, masons + stone);
        if (item.kind == "quarter") return QUARTERS[item.id].cost;
        return Js.Round(QUARTERS[item.id].cost / 4.0);
    }

    public static Unit makeUnit(State s, int owner, string type, int x, int y)
    {
        var d = unitDefFor(raceOf(s, owner), type);
        var u = new Unit
        {
            id = s.nextId++, owner = owner, type = type, x = x, y = y, hp = 100, moves = d.move, attacksLeft = d.attacks ?? 1,
            moved = false, attacked = false, embarked = false, xp = 0, promos = new List<string>(), fortified = 0,
        };
        if (type == "builder") u.charges = (int)BUILDER_CHARGES + (owner != NEUTRAL && hasWonder(s, owner, "sunpyramid") ? 1 : 0);
        u.embarked = embarksOn(s, u, d, s.tiles[idx(s, x, y)]);
        s.units.Add(u);
        if (owner != NEUTRAL) markExplored(s, owner, x, y, d.sight);
        return u;
    }

    /// Creates a city and gives it the free tiles around it.
    public static City foundCity(State s, int owner, int x, int y)
    {
        int i = idx(s, x, y);
        var t = s.tiles[i];
        bool first = owner != NEUTRAL && !s.cities.Any((c0) => c0.owner == owner);
        int neutralCount = s.cities.Count((c0) => c0.founder == NEUTRAL);
        var c = new City
        {
            id = s.nextId++, owner = owner, founder = owner,
            name = owner == NEUTRAL ? FREE_TOWN_NAMES[neutralCount % FREE_TOWN_NAMES.Count] : cityName(s, owner),
            x = i % s.w, y = i / s.w, size = owner == NEUTRAL ? 3 : 1, food = 0, culture = 0, claimed = 0, focus = "balanced",
            queue = new List<QueueItem>(), progress = new JsMap<double>(), buildings = new List<string>(), quarters = new List<CityQuarter>(),
            capital = first, hp = 200, hitTurn = -1, struck = false, bestRanged = 0, loyalty = LOYALTY_MAX,
        };
        if (!(isWoods(t) && ruleOf(s, owner) == "forest")) t.feature = null;
        t.improvement = null; t.pillaged = false; t.quarter = null; t.wonder = null; t.ruin = false; t.lair = false;
        t.city = c.id;
        foreach (int n in neighbors(s, i)) if (s.tiles[n].city == null) s.tiles[n].city = c.id;
        if (owner != NEUTRAL && s.players[owner].citiesFounded == 1) c.seat = owner;
        s.cities.Add(c);
        if (owner != NEUTRAL) markExplored(s, owner, c.x, c.y, 3);
        return c;
    }

    /// Why a settler cannot found a city on this tile, or null.
    public static string? foundBlock(State s, int owner, int x, int y)
    {
        var t = s.tiles[idx(s, x, y)];
        // the Rimeborn build on the ice itself
        bool ice = t.terrain == "glacier" && owner != NEUTRAL && ruleOf(s, owner) == "giants";
        if (!isOpenLand(t) && !ice) return t.terrain == "glacier" ? "Only the Rimeborn can settle on a glacier" : "Cities need open land";
        if (t.city != null && cityById(s, t.city.Value)?.owner != owner) return "Inside another realm";
        if (!string.IsNullOrEmpty(t.quarter)) return "A quarter stands here";
        if (!string.IsNullOrEmpty(t.wonder)) return "A wonder stands here";
        foreach (var c in s.cities) if (dist(s, c.x, c.y, x, y) < 4) return $"Too close to {c.name}";
        return null;
    }

    // ---------- the build queue ----------
    /// True when a mountain stands within 2 tiles of the city.
    public static bool nearMountain(State s, City c) => within(s, c.x, c.y, 2).Any((i) => s.tiles[i].terrain == "mountain");
    public static int drakeLimit(State s, int pid)
    {
        int n = 0;
        foreach (var c in s.cities)
        {
            if (c.owner != pid) continue;
            if (within(s, c.x, c.y, 2).Any((i) => s.tiles[i].terrain == "mountain")) n++;
            if (c.buildings.Contains("barracks") && activeQuarter(c, "garrison")) n++;
        }
        return n;
    }
    public static int drakeCount(State s, int pid)
    {
        int n = s.units.Count((u) => u.owner == pid && u.type == "drakerider");
        foreach (var c in s.cities) if (c.owner == pid) n += c.queue.Count((q) => q.kind == "unit" && q.id == "drakerider");
        return n;
    }

    public static bool quarterSpotOk(State s, City c, string type, int i)
    {
        var t = s.tiles[i];
        if (t.city != c.id || i == idx(s, c.x, c.y) || !string.IsNullOrEmpty(t.quarter) || !string.IsNullOrEmpty(t.improvement)) return false;
        if (dist(s, c.x, c.y, i % s.w, i / s.w) > 3) return false;
        if (!string.IsNullOrEmpty(t.resource) && resourceVisible(s, c.owner, t)) return false;
        if (!string.IsNullOrEmpty(t.wonder) || c.queue.Any((q) => q.kind == "wonder" && q.x != null && q.y != null && idx(s, q.x.Value, q.y.Value) == i)) return false;
        // a queued quarter without a tile gives NaN in the TypeScript, which equals nothing
        if (c.queue.Any((q) => q.kind == "quarter" && q.x != null && q.y != null && idx(s, q.x.Value, q.y.Value) == i && q.id != type)) return false;
        return type == "harbour" ? t.terrain == "coast" && openWater(s, i) : isOpenLand(t);
    }
    /// True when this city can build ships: its centre is beside the open sea (not only a lake), or it has a Harbour.
    /// No Harbour is needed on the coast; a Harbour still speeds ships with its Shipyard and puts them out at its tile.
    public static bool shipCity(State s, City c) =>
        activeQuarter(c, "harbour") || neighbors(s, idx(s, c.x, c.y)).Any((n) => isWater(s.tiles[n]) && openWater(s, n));
    /// True when this water tile belongs to the open sea, not an inland lake: its water reaches the ocean or spreads over more than
    /// LAKE_MAX tiles.
    public static bool openWater(State s, int i)
    {
        var seen = new HashSet<int> { i }; var todo = new Queue<int>(); todo.Enqueue(i);
        while (todo.Count > 0)
        {
            int k = todo.Dequeue();
            if (s.tiles[k].terrain == "ocean" || seen.Count > LAKE_MAX) return true;
            foreach (int n in neighbors(s, k)) if (isWater(s.tiles[n]) && seen.Add(n)) todo.Enqueue(n);
        }
        return false;
    }
    /// The most tiles an inland lake has (a larger enclosed water is a sea).
    public const int LAKE_MAX = 12;
    /// True when a wonder may be raised on tile `i`: the city's own open land within 3 tiles, not its centre, a quarter or another
    /// wonder, with no resource showing; beside the city's quarter that anchors it (or, for the Gardens, beside a river or a farm);
    /// and for a coastal wonder beside the water. An improvement there is cleared for it.
    public static bool wonderSpotOk(State s, City c, string id, int i)
    {
        var t = s.tiles[i];
        if (t.city != c.id || i == idx(s, c.x, c.y) || !string.IsNullOrEmpty(t.quarter) || !string.IsNullOrEmpty(t.wonder)) return false;
        if (!isOpenLand(t) || dist(s, c.x, c.y, i % s.w, i / s.w) > 3) return false;
        if (!string.IsNullOrEmpty(t.resource) && resourceVisible(s, c.owner, t)) return false;
        if (c.queue.Any((q) => q.x != null && q.y != null && idx(s, q.x.Value, q.y.Value) == i && !(q.kind == "wonder" && q.id == id))) return false;
        if (!WONDER_BY_ID.TryGetValue(id, out var d) || d == null) return false;
        if (d.coastal && !neighbors(s, i).Any((n) => isWater(s.tiles[n]))) return false;
        if (d.quarter != null && !neighbors(s, i).Any((n) => s.tiles[n].quarter == d.quarter && s.tiles[n].city == c.id && !s.tiles[n].pillaged)) return false;
        if (d.fields && !(t.river || neighbors(s, i).Any((n) => s.tiles[n].river || (s.tiles[n].improvement == "farm" && !s.tiles[n].pillaged)))) return false;
        return true;
    }
    public static List<int> wonderSpots(State s, City c, string id) => within(s, c.x, c.y, 3).Where((i) => wonderSpotOk(s, c, id, i)).ToList();
    /// The tile a wonder takes when none was chosen: the one that would give the least if worked, nearest the city on a tie.
    public static int? bestWonderSpot(State s, City c, string id)
    {
        int? best = null; double bv = double.MaxValue;
        foreach (int i in wonderSpots(s, c, id))
        {
            var y = tileYieldAt(s, c.owner, i);
            double v = y["food"] + y["production"] + y["gold"] + y["mana"] + (string.IsNullOrEmpty(s.tiles[i].improvement) ? 0 : 2) + 0.01 * dist(s, c.x, c.y, i % s.w, i / s.w);
            if (v < bv) { bv = v; best = i; }
        }
        return best;
    }
    public static List<int> quarterSpots(State s, City c, string type) => within(s, c.x, c.y, 3).Where((i) => quarterSpotOk(s, c, type, i)).ToList();

    static string? needTech(State s, City c, string? tech) => (!string.IsNullOrEmpty(tech) && !hasTech(s, c.owner, tech) ? $"Needs {circleOf(tech)}" : null);

    /// Why an item cannot be in this city's queue, or null. `others` is the rest of the queue (null: the city's own queue).
    /// With `lasting` only reasons that will not fix themselves are reported (not a short stockpile).
    public static string? itemBlock(State s, City c, QueueItem item, List<QueueItem>? others = null, bool lasting = false)
    {
        others ??= c.queue;
        var race = raceOf(s, c.owner);
        if (string.IsNullOrEmpty(race)) return "Free towns build nothing";
        var p = s.players[c.owner];
        if (item.kind == "unit")
        {
            var d = unitDefFor(race, item.id);
            if (!raceCanTrain(race, item.id)) return UNITS.TryGetValue(item.id, out var ud) && ud.onlyRace != null && RACES.ContainsKey(ud.onlyRace) ? $"Only the {RACES[ud.onlyRace].name}" : item.id == "drakerider" ? "Only the Drakkull ride drakes" : "Not trained";
            var t = needTech(s, c, d.tech); if (!string.IsNullOrEmpty(t)) return t;
            if (d.spellTier is int st && !knowsSpellTier(s, c.owner, st, d.spellSchool)) return d.spellSchool != null ? $"Study a tier {st} {SCHOOL_BY_ID[d.spellSchool].name} spell first" : $"Study a tier {st} spell first";
            if (d.special)
            {
                int have = s.units.Count((u) => u.owner == c.owner && u.type == item.id) + s.cities.Where((k) => k.owner == c.owner).Sum((k) => (ReferenceEquals(k, c) ? others : k.queue).Count((q) => q.kind == "unit" && q.id == item.id));
                if (have >= SPECIAL_LIMIT) return $"At most {SPECIAL_LIMIT} {d.name}s at a time";
            }
            if (d.cls == "naval" && !shipCity(s, c)) return "Needs a coastal city";
            if (d.hero)
            {
                int here = ReferenceEquals(others, c.queue) ? 0 : 1;
                if (!c.capital) return "Heroes are called at the capital";
                if (hasHero(s, c.owner, item.id, here == 0) || (here != 0 && c.queue.Count((q) => q.kind == "unit" && q.id == item.id) > 1)) return $"You already have a {d.name}";
                if (heroCount(s, c.owner) - here >= heroLimit(s)) return heroLimit(s) >= 3 ? "All three heroes are yours" : "One more hero may be called each age";
            }
            if (item.id == "drakerider")
            {
                int here = ReferenceEquals(others, c.queue) ? 0 : 1;
                if (drakeCount(s, c.owner) - here >= drakeLimit(s, c.owner)) return "Drake rider limit reached: one per city near a mountain";
            }
            if (!lasting && d.needs != null) foreach (var kv in d.needs)
            {
                string k = kv.Key;
                double n = kv.Value;
                // a missing stock entry is undefined in the TypeScript, and undefined < n is false
                if (n > 0 && p.stock.TryGetValue(k, out double have) && have < n) return $"Needs {Js.Str(n)} {RESOURCE_NAME[k].ToLowerInvariant()} (have {Js.Str(have)})";
            }
            return null;
        }
        if (item.kind == "wonder")
        {
            if (!WONDER_BY_ID.TryGetValue(item.id, out var d) || d == null) return "Unknown wonder";
            var t = needTech(s, c, d.tech); if (!string.IsNullOrEmpty(t)) return t;
            if (item.id == GREAT_WORK.id && p.circle < CIRCLE_MAX) return $"Needs the {circleName(CIRCLE_MAX)}";
            if (item.id == GREAT_WORK.id && shapedCount(s, c.owner) < ASCEND_LAND) return $"Needs {ASCEND_LAND} shaped tiles ({shapedCount(s, c.owner)} so far)";
            var at = wonderCity(s, item.id);
            if (at != null) return at.owner == c.owner ? $"Already stands in {at.name}" : "Already built elsewhere in the world";
            if (d.coastal && !isCoastal(s, c)) return "Needs a coastal city";
            if (d.mountain && !nearMountain(s, c)) return "Needs a mountain within 2 tiles";
        if (d.oasis && !hasOasis(s, c)) return "Needs an oasis in the city’s borders";
        if (d.volcano && !nearVolcano(s, c)) return "Needs a volcano within 2 tiles";
            if (others.Any((q) => q.kind == "wonder" && q.id == item.id)) return "Already in the queue";
            var other = s.cities.FirstOrDefault((o) => o != c && o.owner == c.owner && o.queue.Any((q) => q.kind == "wonder" && q.id == item.id));
            if (other != null) return $"Already being built in {other.name}";
            // as in Civilization, a city may raise any number of wonders, each on a tile of its own that meets the wonder's
            // placement rule (beside its quarter, by the water, by a river or farm...)
            if (d.quarter != null && !c.quarters.Any((q) => q.type == d.quarter)) return $"Needs a {QUARTERS[d.quarter].name} quarter to stand beside";
            if (d.quarter != null && !activeQuarter(c, d.quarter)) return $"Repair the {QUARTERS[d.quarter].name} first";
            string where = d.quarter != null ? $"Needs an open tile beside the {QUARTERS[d.quarter].name}" : d.fields ? "Needs an open tile beside a river or a farm" : d.coastal ? "Needs an open tile of the city's beside the water" : "Needs an open tile of the city's, not its centre or a quarter";
            if (item.x == null || item.y == null) return wonderSpots(s, c, item.id).Count > 0 ? null : where;
            if (!wonderSpotOk(s, c, item.id, idx(s, item.x.Value, item.y.Value))) return where;
            return null;
        }
        if (item.kind == "building")
        {
            // buildingDefFor gives undefined for an unknown id in the TypeScript; here the check comes first
            if (!BUILDINGS.ContainsKey(item.id)) return "Unknown building";
            var d = buildingDefFor(race, item.id);
            if (c.buildings.Contains(item.id)) return "Already built";
            if (others.Any((q) => q.kind == "building" && q.id == item.id)) return "Already in the queue";
            var t = needTech(s, c, d.tech); if (!string.IsNullOrEmpty(t)) return t;
            if (!string.IsNullOrEmpty(d.quarter) && !c.quarters.Any((q) => q.type == d.quarter)) return $"Needs a {QUARTERS[d.quarter].name} quarter";
            if (!string.IsNullOrEmpty(d.quarter) && !activeQuarter(c, d.quarter)) return $"Repair the {QUARTERS[d.quarter].name} first";
            if (!string.IsNullOrEmpty(d.after) && !c.buildings.Contains(d.after)) return $"Needs a {buildingDefFor(race, d.after).name}";
            if (d.needsRiver && !hasFreshWater(s, c)) return "Needs a river";
            if (d.needsMountain && !nearMountain(s, c)) return "Needs a mountain within 2 tiles";
            return null;
        }
        if (item.kind == "quarter")
        {
            if (!QUARTERS.TryGetValue(item.id, out var d) || d == null) return "Unknown quarter";
            if (c.quarters.Any((q) => q.type == item.id)) return "Already built";
            if (others.Any((q) => q.kind == "quarter" && q.id == item.id)) return "Already in the queue";
            var t = needTech(s, c, d.tech); if (!string.IsNullOrEmpty(t)) return t;
            int planned = c.quarters.Count + others.Count((q) => q.kind == "quarter");
            if (planned >= quarterLimit(s, c))
            {
                int per = ruleOf(s, c.owner) == "quarters" ? 2 : 3;
                return $"Needs population {Js.Str(planned * per + 1)} for another quarter";
            }
            if (!quarterSpotOk(s, c, item.id, idx(s, item.x!.Value, item.y!.Value))) return item.id == "harbour" ? "Needs an owned coast tile" : "Needs an owned, open, unimproved tile";
            return null;
        }
        var rq = c.quarters.FirstOrDefault((x) => x.type == item.id);
        if (rq == null || !rq.pillaged) return "Nothing to repair";
        if (others.Any((o) => o.kind == "repair" && o.id == item.id)) return "Already in the queue";
        return null;
    }

    /// Where a new unit would appear, or -1 if every owned tile is taken.
    public static int spawnTile(State s, City c, string type)
    {
        var d = unitDefFor(raceOf(s, c.owner), type);
        bool civ = type == "settler" || type == "builder";
        var taken = new HashSet<int>();
        foreach (var u in s.units) if (u.carrier == null && (isCivilian(u) == civ || u.owner != c.owner)) taken.Add(idx(s, u.x, u.y));
        int centre = idx(s, c.x, c.y);
        bool naval = d.cls == "naval";
        if (!naval && !taken.Contains(centre)) return centre;
        int best = -1; double bd = double.PositiveInfinity;
        foreach (int i in within(s, c.x, c.y, 3))
        {
            var t = s.tiles[i];
            if (t.city != c.id || taken.Contains(i) || i == centre) continue;
            if (naval ? !isWater(t) : !(isOpenLand(t) || d.flying)) continue;
            double dd = dist(s, c.x, c.y, i % s.w, i / s.w);
            if (naval && t.quarter == "harbour") dd = 0;
            if (dd < bd) { bd = dd; best = i; }
        }
        return best;
    }

    /// Why the first item cannot finish right now even with the production paid (it waits), or null.
    public static string? waitBlock(State s, City c, QueueItem item)
    {
        if (item.kind != "unit") return null;
        var p = s.players[c.owner];
        var d = unitDefFor(p.race, item.id);
        if (item.id == "settler" && c.size < 2) return "Needs population 2";
        if (d.needs != null) foreach (var kv in d.needs)
        {
            string k = kv.Key;
            double n = kv.Value;
            if (n > 0 && p.stock.TryGetValue(k, out double have) && have < n) return $"Waiting for {Js.Str(n)} {RESOURCE_NAME[k].ToLowerInvariant()}";
        }
        double manaCost = d.manaCost ?? 0;
        if (manaCost != 0 && p.mana < manaCost) return $"Waiting for {Js.Str(manaCost)} mana";
        if (spawnTile(s, c, item.id) < 0) return "No free tile for the unit";
        return null;
    }

    /// A wonder now stands in `at`: anyone else's work on it is not lost, as in Civilization: it goes to the next thing in
    /// that city's queue (or comes back as gold when the queue is empty).
    public static void refundWonder(State s, string id, City at)
    {
        string key = $"wonder:{id}";
        foreach (var o in s.cities)
        {
            if (o == at) continue;
            int k = o.queue.FindIndex((q) => q.kind == "wonder" && q.id == id);
            double done = o.progress.Get(key, 0);
            if (k >= 0) o.queue.RemoveAt(k);
            o.progress.Remove(key);
            if (done <= 0 || o.owner == NEUTRAL) continue;
            if (k >= 0 && o.queue.Count > 0)
            {
                var next = o.queue[0]; string nk = itemKey(next);
                o.progress[nk] = Math.Min(itemCost(s, o, next), o.progress.Get(nk, 0) + done);
                pushLog(s, $"{WONDER_BY_ID[id].name} was completed elsewhere: {o.name} puts its {Js.Str(done)} production into {itemName(s, o, next)}", o.x, o.y, o.owner, false, "wonder");
            }
            else { s.players[o.owner].gold += done; pushLog(s, $"{WONDER_BY_ID[id].name} was completed elsewhere: {o.name} recovers {Js.Str(done)} gold", o.x, o.y, o.owner, false, "wonder"); }
        }
    }
    /// Finishes the first queue item. The caller has checked itemBlock and waitBlock.
    public static void completeItem(State s, City c)
    {
        var item = c.queue[0];
        c.queue.RemoveAt(0);
        c.progress.Remove(itemKey(item));
        var p = s.players[c.owner];
        string name = itemName(s, c, item);
        if (item.kind == "unit")
        {
            var d = unitDefFor(p.race, item.id);
            int i = spawnTile(s, c, item.id);
            if (d.needs != null) foreach (var kv in d.needs) p.stock[kv.Key] = p.stock[kv.Key] - kv.Value;
            double manaCost = d.manaCost ?? 0;
            if (manaCost != 0) p.mana -= manaCost;
            if (item.id == "settler") c.size -= 1;
            var u = makeUnit(s, c.owner, item.id, i % s.w, Js.FloorI(i / (double)s.w));
            arrive(s, u, i);
            if (d.cls != "civilian" && d.cls != "naval" && c.buildings.Contains("barracks") && activeQuarter(c, "garrison"))
            {
                if (p.race == "orcs") u.xp = 15;
                else if (p.race != "drakkull") u.drilled = true;
            }
            // the Hall of Heroes: soldiers raised in its city start a promotion along
            if (d.cls != "civilian" && !d.hero && c.wonders != null && c.wonders.Contains("heroeshall")) u.xp = Math.Max(u.xp, HEROES_HALL_XP);
            if (d.ranged > c.bestRanged) c.bestRanged = d.ranged;
        }
        else if (item.kind == "building")
        {
            c.buildings.Add(item.id);
            if (item.id == "walls") c.walls = WALL_HP;
        }
        else if (item.kind == "wonder")
        {
            (c.wonders ??= new List<string>()).Add(item.id);
            int? wi = item.x != null && item.y != null ? idx(s, item.x.Value, item.y.Value) : bestWonderSpot(s, c, item.id);
            if (wi != null)
            {
                var wt = s.tiles[wi.Value];
                wt.wonder = item.id; wt.improvement = null; wt.pillaged = false;
                if (!(isWoods(wt) && ruleOf(s, c.owner) == "forest")) wt.feature = null;
            }
            // the Starfall Observatory charts the whole world
            if (item.id == "starfall") for (int k = 0; k < s.tiles.Count; k++) p.explored[k] = 1;
            // rivals racing for it get their work back as gold
            refundWonder(s, item.id, c);
            foreach (var q in s.players) if (q.alive && q.id != c.owner) pushLog(s, $"{knownAs(s, q.id, c.owner, "have", "has")} raised {(name.StartsWith("The ", StringComparison.Ordinal) ? name : $"the {name}")}", null, null, q.id);
        }
        else if (item.kind == "quarter")
        {
            int i = idx(s, item.x!.Value, item.y!.Value);
            var t = s.tiles[i];
            if (!(isWoods(t) && ruleOf(s, c.owner) == "forest")) t.feature = null;
            t.quarter = item.id;
            // the first quarter of its kind in the world is a milestone
            c.quarters.Add(new CityQuarter { type = item.id, x = i % s.w, y = i / s.w, pillaged = false });
        }
        else
        {
            var q = c.quarters.First((x) => x.type == item.id);
            q.pillaged = false;
            s.tiles[idx(s, q.x, q.y)].pillaged = false;
        }
        pushLog(s, $"{c.name} completed {name}", c.x, c.y, c.owner);
    }

    /// Puts a turn's production into the queue, finishing at most one item.
    public static void produce(State s, City c, double amount)
    {
        double carry = amount;
        bool finished = false;
        for (int guard = 0; guard < 6 && c.queue.Count != 0; guard++)
        {
            var item = c.queue[0];
            if (!string.IsNullOrEmpty(itemBlock(s, c, item, Js.Slice(c.queue, 1), true)))
            {
                c.queue.RemoveAt(0);
                pushLog(s, $"{c.name} can no longer build {itemName(s, c, item)}", c.x, c.y, c.owner);
                continue;
            }
            string key = itemKey(item); double cost = itemCost(s, c, item);
            double add = carry;
            if (item.kind == "unit" && unitDefFor(raceOf(s, c.owner), item.id).cls == "naval" && c.buildings.Contains("shipyard")) add = Math.Floor(add * 1.25);
            double have = c.progress.Get(key, 0) + add;
            carry = 0;
            if (have < cost || finished) { c.progress[key] = Math.Min(have, cost); return; }
            if (!string.IsNullOrEmpty(waitBlock(s, c, item))) { c.progress[key] = cost; return; }
            completeItem(s, c);
            finished = true;
            carry = have - cost;
            if (carry <= 0) return;
        }
    }

    // ---------- losing units and cities ----------
    /// Takes a unit off the map. A hero is carried home to return later, unless it is dismissed `forGood`.
    public static void removeUnit(State s, Unit u, bool forGood = false)
    {
        int k = s.units.IndexOf(u);
        if (k < 0) return;
        s.units.RemoveAt(k);
        // what a ship carries goes down with it
        if (unitDef(s, u).capacity > 0)
        {
            var lost = cargoOf(s, u);
            foreach (var c in lost) removeUnit(s, c, forGood);
            if (lost.Count > 0 && u.owner != NEUTRAL && !forGood)
                pushLog(s, lost.Count == 1 ? $"{unitDef(s, lost[0]).name} went down with the {unitDef(s, u).name}" : $"{lost.Count} units went down with the {unitDef(s, u).name}", u.x, u.y, u.owner, true);
        }
        if (!forGood) heroFalls(s, u);
        else if (u.items != null) s.found = s.found.Where((id) => !u.items.Contains(id)).ToList();
    }
    public static void ensureCapital(State s, int pid)
    {
        var mine = s.cities.Where((c) => c.owner == pid).ToList();
        if (mine.Count == 0 || mine.Any((c) => c.capital)) return;
        Js.Sort(mine, (a, b) => b.size - a.size != 0 ? b.size - a.size : a.id - b.id);
        mine[0].capital = true;
    }
    /// A player with no city and no settler is out of the match.
    public static void checkEliminated(State s, int pid)
    {
        if (pid == NEUTRAL) return;
        var p = s.players[pid];
        if (!p.alive) return;
        if (s.cities.Any((c) => c.owner == pid) || s.units.Any((u) => u.owner == pid && u.type == "settler")) return;
        p.alive = false;
        foreach (var o in s.cities) if (o.state != null) { o.state.influence[pid] = 0; settleAlly(o); }
        s.offers = s.offers.Where((o) => o.from != pid && o.to != pid).ToList();
        var lost = s.units.Where((u) => u.owner == pid).SelectMany((u) => u.items ?? new List<string>()).Concat(p.fallen.SelectMany((f) => f.items)).ToList();
        s.found = s.found.Where((id) => !lost.Contains(id)).ToList();
        p.fallen = new List<FallenHero>();
        s.units = s.units.Where((u) => u.owner != pid).ToList();
        pushLog(s, $"The {raceLabel(p.race)} have fallen", null, null, pid);
        var alive = s.players.Where((x) => x.alive).ToList();
        if (alive.Count <= 1) { s.over = true; s.winner = alive.Count != 0 ? alive[0].id : null; s.victory = "last"; }
    }
    static string raceLabel(string r) => RACES.TryGetValue(r, out var d) ? d.name : r;

    /// A city falls to `by`: stormed, or `surrendered` after a siege (then it keeps its people, its buildings and more loyalty).
    /// A realm that takes it decides its fate before its turn ends (Siege.cs).
    public static void captureCity(State s, City c, Unit by, bool surrendered = false)
    {
        int old = c.owner;
        bool wasCapital = c.capital;
        foreach (var u in s.units.Where((x) => x.x == c.x && x.y == c.y).ToList()) { removeUnit(s, u); unitSlain(s, u, by.owner); }
        if (c.state != null)
        {
            // its ally will not forget who took it
            if (c.state.ally is int was && by.owner != NEUTRAL && was != by.owner) remember(s, was, by.owner, "took", OPINION_TOOK);
            c.state = null;
            foreach (var o in s.cities) if (o.state != null)
            {
                // when raiders (owner -1) take the town the TypeScript writes NaN to influence[-1], which is not an element of the array
                if (by.owner >= 0) o.state.influence[by.owner] = Math.Max(0, o.state.influence[by.owner] - 15);
                settleAlly(o);
            }
        }
        c.owner = by.owner;
        c.capital = false;
        c.loyalty = surrendered ? LOYALTY_SURRENDERED : LOYALTY_CAPTURED;
        if (!surrendered) c.size = Math.Max(1, Js.FloorI(c.size * 0.75));
        var kept = new List<string>();
        foreach (var b in c.buildings) if (b != "walls" && (surrendered || rand(s) < 0.5)) kept.Add(b);
        // a building cannot stand without the one before it
        c.buildings = kept.Where((b) => string.IsNullOrEmpty(BUILDINGS[b].after) || kept.Contains(BUILDINGS[b].after!)).ToList();
        foreach (var q in c.quarters) { q.pillaged = true; s.tiles[idx(s, q.x, q.y)].pillaged = true; }
        c.queue = new List<QueueItem>(); c.progress = new JsMap<double>(); c.food = 0; c.struck = true; c.hitTurn = s.turn;
        if (c.wonders != null) foreach (var id in c.wonders) refundWonder(s, id, c);
        c.hp = Js.Round(cityMaxHp(c) / 2.0);
        by.x = c.x; by.y = c.y; by.embarked = false;
        // a ship that takes a coastal city sails into its harbour, with whatever it carries
        if (unitDef(s, by).cls == "naval") carryCargo(s, by);
        markExplored(s, by.owner, c.x, c.y, 3);
        ensureCapital(s, by.owner);
        pushLog(s, $"{c.name} was captured", c.x, c.y, by.owner);
        if (old != NEUTRAL && by.owner != old) pushLog(s, $"{c.name} has fallen to {(by.owner == NEUTRAL ? "raiders" : knownName(s, old, by.owner))}", c.x, c.y, old, true);
        pruneRoutes(s);
        // a city taken by force feeds the dread, and its old owner will not forget
        addDread(s, DREAD_CAPTURE, by.owner, c.x, c.y);
        if (old != NEUTRAL && by.owner != old && by.owner != NEUTRAL) { remember(s, old, by.owner, "took", OPINION_TOOK); gossip(s, by.owner, old, $"the {RACES[s.players[by.owner].race].name} have taken {c.name} from the {RACES[s.players[old].race].name}"); }
        if (wasCapital && old != NEUTRAL && by.owner != NEUTRAL && by.owner != old) callEmergency(s, by.owner, old);
        c.sanctuaryUntil = null; c.blightedUntil = null;
        c.siege = null; c.siegeBy = null;
        // the taker chooses what becomes of it: keep, sack, burn or give back
        if (by.owner != NEUTRAL) { c.fateFor = by.owner; c.takenFrom = old; }
        if (old != NEUTRAL) { ensureCapital(s, old); checkEliminated(s, old); }
    }
}
