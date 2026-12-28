// Port of src/engine/actions.ts
namespace Meridian.Core;

public static partial class Engine
{
    // ---------- builders ----------
    /// Why a builder of this player cannot do this job on the tile, or null.
    public static string? jobBlock(State s, int pid, int i, string job)
    {
        var t = s.tiles[i];
        if (tileOwner(s, t) != pid) return "Outside your borders";
        if (cityAtI(s, i) != null) return "This is the city centre";
        if (!string.IsNullOrEmpty(t.quarter)) return "A quarter stands here";
        if (!string.IsNullOrEmpty(t.wonder)) return "A wonder stands here";
        bool elf = ruleOf(s, pid) == "forest";
        if (job == "repair") return !string.IsNullOrEmpty(t.improvement) && t.pillaged ? null : "Nothing to repair";
        if (job == "road")
        {
            if (!hasTech(s, pid, "wheel")) return "Needs The Wheel";
            if (!isOpenLand(t)) return "Roads need open land";
            return t.road ? "Already a road" : null;
        }
        if (job == "clear")
        {
            if (string.IsNullOrEmpty(t.feature)) return "Nothing to clear";
            if (t.feature != "forest" && t.feature != "jungle" && t.feature != "marsh") return $"{(t.feature == "oasis" ? "An oasis" : t.feature == "reef" ? "A reef" : "Ash")} cannot be cleared";
            if (!hasTech(s, pid, "woodcraft")) return "Needs Woodcraft";
            if (isWoods(t) && elf) return $"The Sylvaren never clear {(t.feature == "jungle" ? "jungle" : "forest")}";
            return null;
        }
        // IMPROVEMENTS[job]: a missing (or absent) job finds nothing
        if (job == null || !IMPROVEMENTS.TryGetValue(job, out var d) || d == null) return "Unknown improvement";
        if (t.feature == "oasis") return "An oasis cannot be built on";
        if (!hasTech(s, pid, d.tech)) return $"Needs {circleOf(d.tech)}";
        string? res = !string.IsNullOrEmpty(t.resource) && resourceVisible(s, pid, t) ? t.resource : null;
        // RESOURCE_IMPROVEMENT[res], or null where the TypeScript has undefined
        string? resImp = null;
        if (res != null) RESOURCE_IMPROVEMENT.TryGetValue(res, out resImp);
        if (!string.IsNullOrEmpty(t.improvement) && !(res != null && resImp == job && t.improvement != job)) return t.improvement == job ? "Already built" : "Already improved";
        // ash is ground to build on, not a thing to clear
        bool clearGround = string.IsNullOrEmpty(t.feature) || t.feature == "ashfield" || (elf && isWoods(t));
        if (res != null)
        {
            if (resImp == job) return job == "camp" || clearGround || isWater(t) ? null : "Clear the ground first";
            if (!(job == "lumbercamp" && isWoods(t))) return $"This tile needs a {IMPROVEMENTS[resImp!].name.ToLowerInvariant()}";
        }
        switch (job)
        {
            case "farm":
                if (t.terrain != "grassland" && t.terrain != "plains") return "Farms need grassland or plains";
                if (t.hills) return "Too steep to farm";
                return clearGround ? null : "Clear the ground first";
            case "mine":
                if (t.terrain == "mountain") return ruleOf(s, pid) == "mountains" ? null : "Only the Durn mine mountains";
                if (!t.hills) return "Mines need hills";
                return clearGround ? null : "Clear the ground first";
            case "lumbercamp": return isWoods(t) ? null : "Needs forest or jungle";
            default: return $"Needs {string.Join(" or ", RESOURCE_IMPROVEMENT.Where((kv) => kv.Value == job).Select((kv) => kv.Key))}";
        }
    }
    public static readonly string[] BUILDER_JOBS = { "farm", "mine", "lumbercamp", "pasture", "camp", "quarry", "plantation", "boats", "well", "road", "clear", "repair" };
    public static List<string> jobsHere(State s, Unit u) => BUILDER_JOBS.Where((j) => jobBlock(s, u.owner, idx(s, u.x, u.y), j) == null).ToList();

    // ---------- other queries ----------
    public static double? upgradeCost(State s, Unit u)
    {
        var to = unitDef(s, u).upgradesTo;
        return !string.IsNullOrEmpty(to) ? Math.Ceiling(unitDefFor(raceOf(s, u.owner), to).cost / 2.0) : null;
    }
    public static string? upgradeBlock(State s, Unit u)
    {
        var d = unitDef(s, u);
        if (string.IsNullOrEmpty(d.upgradesTo)) return "No upgrade for this unit";
        var p = s.players[u.owner];
        var nd = unitDefFor(p.race, d.upgradesTo);
        if (!string.IsNullOrEmpty(nd.tech) && !p.techs.Contains(nd.tech)) return $"Needs {circleOf(nd.tech)}";
        if (tileOwner(s, s.tiles[idx(s, u.x, u.y)]) != u.owner) return "Only inside your borders";
        if (u.moves <= 0) return "No moves left";
        if (u.carrier != null) return "Not while aboard a ship";
        if (u.embarked) return "Not while embarked";
        if (p.gold < upgradeCost(s, u)!.Value) return $"Needs {Js.Str(upgradeCost(s, u)!.Value)} gold";
        if (nd.needs != null)
            foreach (var kv in nd.needs)
                // a stock entry that is missing compares false, as undefined < n does
                if (p.stock.TryGetValue(kv.Key, out var have) && have < kv.Value) return $"Needs {Js.Str(kv.Value)} {kv.Key}";
        return null;
    }
    public static string? pillageBlock(State s, Unit u)
    {
        var d = unitDef(s, u);
        if (isCivilian(u)) return "Civilians cannot pillage";
        if (u.carrier != null) return "Not while aboard a ship";
        if (d.cls == "scout" && !d.canPillage) return "Scouts cannot pillage";
        if (u.moves <= 0) return "No moves left";
        int i = idx(s, u.x, u.y);
        var t = s.tiles[i];
        int? o = tileOwner(s, t);
        if (o == null || o == u.owner) return "Nothing of an enemy here";
        if (!hostile(s, u.owner, o.Value)) return "You are at peace: declare war first";
        if (cityAtI(s, i) != null) return "Nothing to pillage";
        if ((string.IsNullOrEmpty(t.improvement) && string.IsNullOrEmpty(t.quarter)) || t.pillaged) return "Nothing to pillage";
        return null;
    }
    /// Why this city cannot claim the tile for gold, leaving the price aside; or null.
    public static string? claimBlock(State s, City c, int x, int y)
    {
        // Number.isInteger(x) && Number.isInteger(y): always so for an int
        int i = idx(s, x, y);
        if (s.tiles[i].city != null) return "Already owned";
        if (dist(s, c.x, c.y, x, y) > 3) return "Too far from the city";
        return neighbors(s, i).Any((n) => s.tiles[n].city == c.id) ? null : "Must touch the city’s land";
    }
    /// Gold to buy a unit or building outright: three times its production, less work already done on the same building.
    public static double buyCost(State s, City c, QueueItem item)
    {
        double done = item.kind == "building" && c.queue.Any((q) => q.kind == "building" && q.id == item.id) ? c.progress.Get(itemKey(item), 0) : 0;
        return Math.Max(1, itemCost(s, c, item) - done) * 3;
    }
    public static double? rushCost(State s, City c)
    {
        var item = c.queue.Count > 0 ? c.queue[0] : null;
        // as in Civilization, wonders are raised by work alone: no gold buys them
        if (item == null || (item.kind == "unit" && item.id == "settler") || item.kind == "wonder") return null;
        double left = itemCost(s, c, item) - c.progress.Get(itemKey(item), 0);
        return Math.Max(1, left) * (item.kind == "quarter" ? 4 : 3);
    }

    /// Moves a unit to a tile its reach holds, as the move action does: aboard its own ship there, off a ship (which ends the move),
    /// or onto the tile.
    static void moveUnit(State s, Unit u, int i)
    {
        var occ = occupancy(s);
        var left = reachable(s, u, occ)[i];
        occ.mil.TryGetValue(i, out Unit? ship);
        bool landing = u.carrier != null;
        u.moves = left; u.moved = true; u.fortified = 0; u.asleep = false; u.resting = false; u.guard = false;
        if (canBoard(s, u, ship))
        {
            // aboard: the unit keeps the ship's tile as its own and takes no room there
            u.carrier = ship!.id; u.exploring = false;
            u.x = ship.x; u.y = ship.y; u.embarked = false;
            markExplored(s, u.owner, u.x, u.y, unitSight(s, u));
            return;
        }
        // landing ends the move
        if (landing) { u.carrier = null; u.moves = 0; }
        enter(s, u, i);
    }

    const string NOT_YOURS = "Not yours to command";
    /// The TypeScript returns the unit or the reason; here the reason comes back in `why` (null when the unit is yours).
    static Unit? ownUnit(State s, int id, out string? why)
    {
        var u = unitById(s, id);
        why = u == null ? "No such unit" : u.owner != s.current ? NOT_YOURS : null;
        return why == null ? u : null;
    }
    static City? ownCity(State s, int id, out string? why)
    {
        var c = cityById(s, id);
        why = c == null ? "No such city" : c.owner != s.current ? NOT_YOURS : null;
        return why == null ? c : null;
    }

    static readonly string[] ITEM_KINDS = { "unit", "building", "quarter", "repair", "wonder" };
    static readonly string[] FOCUSES = { "balanced", "food", "production", "gold" };

    /// The reason an action is not legal right now, or null if it is.
    public static string? canDo(State s, Act a)
    {
        if (s.over) return "The match is over";
        var p = s.players[s.current];
        string? why;
        switch (a.type)
        {
            case "endTurn": return null;
            case "move":
            {
                var u = ownUnit(s, a.unit, out why); if (u == null) return why;
                return moveBlock(s, u, idx(s, a.x, a.y));
            }
            case "goto":
            {
                var u = ownUnit(s, a.unit, out why); if (u == null) return why;
                if (!a.on) return u.dest != null ? null : "No move order to stop";
                return gotoBlock(s, u, a.x, a.y);
            }
            case "attack":
            {
                var u = ownUnit(s, a.unit, out why); if (u == null) return why;
                var d = unitById(s, a.target); if (d == null) return "No such unit";
                return attackBlock(s, u, d);
            }
            case "attackCity":
            {
                var u = ownUnit(s, a.unit, out why); if (u == null) return why;
                var c = cityById(s, a.city); if (c == null) return "No such city";
                return cityAttackBlock(s, u, c);
            }
            case "strike":
            {
                var c = ownCity(s, a.city, out why); if (c == null) return why;
                var d = unitById(s, a.target); if (d == null) return "No such unit";
                return strikeBlock(s, c, d);
            }
            case "found":
            {
                var u = ownUnit(s, a.unit, out why); if (u == null) return why;
                if (u.type != "settler") return "Only settlers found cities";
                if (u.carrier != null) return "Land the settler first";
                if (u.moves <= 0) return "No moves left";
                return foundBlock(s, u.owner, u.x, u.y);
            }
            case "work":
            {
                var u = ownUnit(s, a.unit, out why); if (u == null) return why;
                if (u.type != "builder") return "Only builders can do that";
                if (u.carrier != null) return "Land the builder first";
                if (u.moves <= 0) return "No moves left";
                return jobBlock(s, u.owner, idx(s, u.x, u.y), a.job!);
            }
            case "pillage": { var u = ownUnit(s, a.unit, out why); return u == null ? why : pillageBlock(s, u); }
            case "upgrade": { var u = ownUnit(s, a.unit, out why); return u == null ? why : upgradeBlock(s, u); }
            case "promote":
            {
                var u = ownUnit(s, a.unit, out why); if (u == null) return why;
                if (!promoOwed(u)) return "No promotion earned";
                return promoChoices(s, u).Any((x) => x.id == a.promo) ? null : "Not offered";
            }
            case "disband": { var u = ownUnit(s, a.unit, out why); return u == null ? why : cargoCount(s, u) > 0 ? "Land what it carries first" : null; }
            case "explore": { var u = ownUnit(s, a.unit, out why); return u == null ? why : isCivilian(u) ? "Settlers and builders do not explore" : a.on && u.carrier != null ? "Not while aboard a ship" : null; }
            case "rest": { var u = ownUnit(s, a.unit, out why); return u == null ? why : u.carrier != null ? "Units aboard a ship cannot rest" : u.hp >= 100 ? "Already at full health" : null; }
            case "sleep": { var u = ownUnit(s, a.unit, out why); return u == null ? why : a.guard && isCivilian(u) ? "Only soldiers fortify" : a.guard && u.carrier != null ? "Units aboard a ship cannot fortify" : null; }
            case "wake": { var u = ownUnit(s, a.unit, out why); return u == null ? why : u.asleep ? null : "Already awake"; }
            case "queue":
            {
                var c = ownCity(s, a.city, out why); if (c == null) return why;
                if (c.queue.Count >= 5) return "The queue is full";
                if (a.item == null || !ITEM_KINDS.Contains(a.item.kind)) return "Unknown item";
                // !unitDefFor(null, id): with no race that is UNITS[id], undefined for an unknown type
                if (a.item.kind == "unit" && (a.item.id == null || !UNITS.ContainsKey(a.item.id))) return "Unknown unit";
                return itemBlock(s, c, a.item);
            }
            case "unqueue":
            {
                var c = ownCity(s, a.city, out why); if (c == null) return why;
                return a.index >= 0 && a.index < c.queue.Count ? null : "No such item";
            }
            case "reorder":
            {
                var c = ownCity(s, a.city, out why); if (c == null) return why;
                Func<int, bool> ok = (n) => n >= 0 && n < c.queue.Count;
                return ok(a.from) && ok(a.to) ? null : "No such item";
            }
            case "buy":
            {
                var c = ownCity(s, a.city, out why); if (c == null) return why;
                if (a.item == null || (a.item.kind != "unit" && a.item.kind != "building")) return "Only units and buildings can be bought";
                if (a.item.kind == "unit" && (a.item.id == null || !UNITS.ContainsKey(a.item.id))) return "Unknown unit";
                if (a.item.kind == "unit" && a.item.id == "settler") return "Settlers cannot be bought";
                var rest = a.item.kind == "building" ? c.queue.Where((q) => !(q.kind == "building" && q.id == a.item.id)).ToList() : c.queue;
                var no = itemBlock(s, c, a.item, rest) ?? waitBlock(s, c, a.item);
                if (no != null) return no;
                double cost = buyCost(s, c, a.item);
                return p.gold < cost ? $"Needs {Js.Str(cost)} gold" : null;
            }
            case "rush":
            {
                var c = ownCity(s, a.city, out why); if (c == null) return why;
                double? cost = rushCost(s, c);
                if (c.queue.Count == 0) return "Nothing to rush";
                if (cost == null) return c.queue[0].kind == "wonder" ? "Wonders cannot be bought" : "Settlers cannot be rushed";
                if (a.mana && p.race != "darkelves") return "Only the Nyxari rush with mana";
                var item = c.queue[0];
                double extra = a.mana && item.kind == "unit" ? unitDefFor(p.race, item.id).manaCost ?? 0 : 0;
                if ((a.mana ? p.mana : p.gold) < cost.Value + extra) return $"Needs {Js.Str(cost.Value + extra)} {(a.mana ? "mana" : "gold")}";
                return itemBlock(s, c, item, Js.Slice(c.queue, 1)) ?? waitBlock(s, c, item);
            }
            case "focus":
            {
                var c = ownCity(s, a.city, out why); if (c == null) return why;
                return FOCUSES.Contains(a.focus) ? null : "Unknown focus";
            }
            case "buyTile":
            {
                var c = ownCity(s, a.city, out why); if (c == null) return why;
                why = claimBlock(s, c, a.x, a.y); if (!string.IsNullOrEmpty(why)) return why;
                int i = idx(s, a.x, a.y);
                return p.gold < tilePrice(s, c, i) ? $"Needs {Js.Str(tilePrice(s, c, i))} gold" : null;
            }
            // an absent id is passed as "", which no table holds, so it is refused as undefined is
            case "cast": return castBlock(s, s.current, a.spell ?? "", a.x, a.y);
            case "research":
                if (a.tech == null || !TECHS.TryGetValue(a.tech, out var td) || td == null) return "No such tech";
                return p.techs.Contains(a.tech) ? "Already known" : null;
            case "trade": return tradeBlock(s, s.current, a.player, a.give!, a.get!);
            case "deal": return dealBlock(s, a.player, s.current, a.accept);
            case "declareWar": return declareBlock(s, s.current, a.player);
            case "peace": return peaceBlock(s, s.current, a.player);
            case "answer": return offerFrom(s, a.player, s.current) != null && a.player >= 0 && a.player < s.players.Count && s.players[a.player].alive && atWar(s, a.player, s.current) ? null : "No offer from them";
            case "gift": return giftBlock(s, s.current, cityById(s, a.city));
            case "study":
            {
                var no = studyBlock(s, s.current, a.spell ?? "");
                return no ?? (p.study == a.spell ? "Already being studied" : null);
            }
            case "giftGold": return giftGoldBlock(s, s.current, a.player, a.gold);
            case "pact": return pactBlock(s, s.current, a.player);
            case "pactAnswer": return pactAnswerBlock(s, a.player, s.current);
            case "slot": return slotBlock(s, s.current, a.policy ?? "");
            case "unslot": return unslotBlock(s, s.current, a.policy ?? "");
            case "tradition": return traditionBlock(s, s.current, a.tradition ?? "");
            case "ally": return allianceBlock(s, s.current, a.player, a.job ?? "");
            case "denounce": return denounceBlock(s, s.current, a.player);
            case "envoy": return envoyBlock(s, s.current, a.player);
            case "propose": return proposeBlock(s, s.current, a.player, a.terms);
            case "merge": { var u = ownUnit(s, a.unit, out why); if (u == null) return why; return mergeBlock(s, u, unitById(s, a.target)); }
            case "govern": return governBlock(s, s.current, a.government ?? "");
            case "route": return routeBlock(s, s.current, cityById(s, a.from), cityById(s, a.to));
            case "unroute": { var c = ownCity(s, a.from, out why); if (c == null) return why; return routeFrom(s, c.id) != null ? null : "No route to end"; }
            case "fate": return fateBlock(s, s.current, cityById(s, a.city), a.fate ?? "");
            default: return "Unknown action";
        }
    }

    /// Applies a legal action to the state and returns it. Throws, changing nothing, if the action is not legal.
    public static State applyAction(State s, Act a)
    {
        var why = canDo(s, a);
        if (!string.IsNullOrEmpty(why)) throw new GameError(why);
        var p = s.players[s.current];
        int me = s.current;
        switch (a.type)
        {
            case "endTurn": endTurn(s); break;
            case "fate": decideFate(s, me, cityById(s, a.city)!, a.fate!); break;
            case "move":
            {
                var u = unitById(s, a.unit)!;
                u.dest = null;
                moveUnit(s, u, idx(s, a.x, a.y));
                break;
            }
            case "goto":
            {
                var u = unitById(s, a.unit)!;
                if (!a.on) { u.dest = null; break; }
                int to = idx(s, a.x, a.y);
                bool fresh = u.dest != to;
                u.dest = to; u.exploring = false; u.asleep = false; u.resting = false; u.guard = false;
                followRoute(s, u, to, fresh);
                break;
            }
            case "attack": unitById(s, a.unit)!.dest = null; fightUnit(s, unitById(s, a.unit)!, unitById(s, a.target)!); break;
            case "attackCity": unitById(s, a.unit)!.dest = null; fightCity(s, unitById(s, a.unit)!, cityById(s, a.city)!); break;
            case "strike":
            {
                City c = cityById(s, a.city)!; Unit t = unitById(s, a.target)!;
                var pv = previewStrike(s, c, t);
                c.struck = true;
                fought(s, c.owner, t.owner);
                t.hp -= pv.toDefender;
                if (t.hp <= 0) { removeUnit(s, t); unitSlain(s, t, c.owner); checkEliminated(s, t.owner); } else gainXp(s, t, 2);
                break;
            }
            case "found":
            {
                var u = unitById(s, a.unit)!;
                removeUnit(s, u);
                var c = foundCity(s, u.owner, u.x, u.y);
                pushLog(s, $"{c.name} founded", c.x, c.y, u.owner);
                // a city raised within 4 tiles of another realm's land is not forgotten
                var near = new SortedSet<int>();
                foreach (int i in within(s, c.x, c.y, SETTLE_RANGE)) { int? o = tileOwner(s, s.tiles[i]); if (o != null && o != NEUTRAL && o != u.owner) near.Add(o.Value); }
                if (near.Count > 0) contactRound(s); // a city on their border is seen: they meet before they are told of it
                foreach (int o in near)
                {
                    if (!s.players[o].alive) continue;
                    remember(s, o, u.owner, "settled", OPINION_SETTLED);
                    pushLog(s, $"{knownAs(s, o, u.owner, "have", "has")} founded {c.name} close to your border", c.x, c.y, o);
                }
                break;
            }
            case "work":
            {
                var u = unitById(s, a.unit)!;
                int i = idx(s, u.x, u.y);
                Tile t = s.tiles[i];
                u.moves = 0; u.moved = true; u.dest = null;
                if (a.job == "repair") { t.pillaged = false; break; }
                if (a.job == "road") t.road = true;
                else if (a.job == "clear")
                {
                    if (isWoods(t))
                    {
                        var sorted = Js.Sorted(s.cities.Where((c) => c.owner == u.owner), (x, y) =>
                        {
                            double byDist = dist(s, x.x, x.y, u.x, u.y) - dist(s, y.x, y.y, u.x, u.y);
                            return byDist != 0 ? byDist : x.id - y.id;
                        });
                        var near = sorted.Count > 0 ? sorted[0] : null;
                        if (near != null && near.queue.Count > 0)
                        {
                            var key = itemKey(near.queue[0]);
                            near.progress[key] = Math.Min(itemCost(s, near, near.queue[0]), near.progress.Get(key, 0) + (t.feature == "jungle" ? 30 : 20));
                        }
                    }
                    t.feature = null;
                    if (t.improvement == "lumbercamp") { t.improvement = null; t.pillaged = false; }
                }
                else t.improvement = a.job;
                u.charges = (u.charges ?? 1) - 1;
                if (u.charges <= 0) { removeUnit(s, u); pushLog(s, $"Your {unitDef(s, u).name} is worn out and goes home", u.x, u.y, s.current, false, "unit"); }
                break;
            }
            case "pillage":
            {
                var u = unitById(s, a.unit)!;
                var d = unitDef(s, u);
                int i = idx(s, u.x, u.y);
                var t = s.tiles[i];
                t.pillaged = true; u.dest = null;
                if (!string.IsNullOrEmpty(t.quarter))
                {
                    var c = cityById(s, t.city!.Value)!;
                    var q = c.quarters.FirstOrDefault((x) => idx(s, x.x, x.y) == i);
                    if (q != null) q.pillaged = true;
                }
                u.hp = Math.Min(100, u.hp + 25);
                fought(s, u.owner, tileOwner(s, t)!.Value);
                // the spoils: gold for what was burned (and the Gorrakh Raider's own 50 on top)
                p.gold += (!string.IsNullOrEmpty(t.quarter) ? PILLAGE_QUARTER_GOLD : PILLAGE_GOLD) * (hasPolicy(s, s.current, "raiders") ? 2 : 1);
                if (d.freePillage) p.gold += 50; else { u.moves = 0; u.moved = true; }
                break;
            }
            case "upgrade":
            {
                var u = unitById(s, a.unit)!;
                var nd = unitDefFor(p.race, unitDef(s, u).upgradesTo!);
                p.gold -= upgradeCost(s, u)!.Value;
                if (nd.needs != null) foreach (var kv in nd.needs) p.stock[kv.Key] -= kv.Value;
                u.type = nd.type; u.moves = 0; u.moved = true; u.dest = null;
                break;
            }
            case "promote":
            {
                var u = unitById(s, a.unit)!;
                u.promos.Add(a.promo!);
                u.hp = Math.Min(100, u.hp + 50);
                break;
            }
            case "disband": { removeUnit(s, unitById(s, a.unit)!, true); checkEliminated(s, s.current); break; }
            case "sleep": { var u = unitById(s, a.unit)!; u.dest = null; u.asleep = true; u.exploring = false; u.resting = false; if (a.guard) u.guard = true; else u.guard = false; break; }
            case "wake": { var u = unitById(s, a.unit)!; u.dest = null; u.asleep = false; u.resting = false; u.guard = false; break; }
            case "rest": { var u = unitById(s, a.unit)!; u.dest = null; u.asleep = true; u.resting = true; u.guard = true; u.exploring = false; break; }
            case "explore": { var u = unitById(s, a.unit)!; if (a.on) { u.dest = null; u.exploring = true; u.asleep = false; u.resting = false; u.guard = false; } else u.exploring = false; break; }
            case "cast":
                castSpell(s, s.current, a.spell!, a.x, a.y);
                // the list of players never changes length; an index loop sees what a for...of would
                for (int k = 0; k < s.players.Count; k++) checkEliminated(s, s.players[k].id);
                break;
            case "queue":
            {
                var c = cityById(s, a.city)!;
                var src = a.item!;
                var item = src.kind == "quarter"
                    ? new QueueItem { kind = src.kind, id = src.id, x = idx(s, src.x ?? 0, src.y ?? 0) % s.w, y = (int)Math.Floor(idx(s, src.x ?? 0, src.y ?? 0) / (double)s.w) }
                    : new QueueItem { kind = src.kind, id = src.id, x = src.x, y = src.y };
                // a wonder queued without a tile takes the city's least useful open one
                if (item.kind == "wonder" && (item.x == null || item.y == null) && bestWonderSpot(s, c, item.id) is int wi) { item.x = wi % s.w; item.y = wi / s.w; }
                if (a.front) c.queue.Insert(0, item); else c.queue.Add(item);
                // the Great Working cannot be begun in secret: every realm hears of it, once
                if (item.kind == "wonder" && item.id == GREAT_WORK.id) greatWorkingBegun(s, c);
                break;
            }
            case "unqueue": Js.Splice(cityById(s, a.city)!.queue, a.index, 1); break;
            case "reorder":
            {
                var c = cityById(s, a.city)!;
                var item = Js.Splice(c.queue, a.from, 1)[0];
                c.queue.Insert(Math.Min(a.to, c.queue.Count), item);
                break;
            }
            case "buy":
            {
                // bought outright: paid in gold and finished now, without touching the queue (work already done on the same
                // building in the queue counts toward the price, and that queued building is taken off)
                var c = cityById(s, a.city)!;
                var item = new QueueItem { kind = a.item!.kind, id = a.item.id };
                p.gold -= buyCost(s, c, item);
                string key = itemKey(item); double had = c.progress.Get(key, 0);
                if (item.kind == "building") { c.queue.RemoveAll((q) => q.kind == "building" && q.id == item.id); had = 0; }
                c.queue.Insert(0, item);
                completeItem(s, c);
                if (had > 0) c.progress[key] = had;
                break;
            }
            case "rush":
            {
                var c = cityById(s, a.city)!;
                double cost = rushCost(s, c)!.Value;
                if (a.mana) p.mana -= cost; else p.gold -= cost;
                completeItem(s, c);
                break;
            }
            case "focus": cityById(s, a.city)!.focus = a.focus!; break;
            case "buyTile":
            {
                var c = cityById(s, a.city)!;
                int i = idx(s, a.x, a.y);
                p.gold -= tilePrice(s, c, i);
                s.tiles[i].city = c.id;
                landTaken(s, c, new List<int> { i });
                break;
            }
            case "trade": proposeTrade(s, s.current, a.player, a.give!, a.get!); break;
            case "deal": answerDeal(s, a.player, s.current, a.accept); break;
            case "declareWar": declareWar(s, s.current, a.player); break;
            case "peace": offerPeace(s, s.current, a.player); break;
            case "answer":
                if (a.accept) makePeace(s, s.current, a.player);
                else
                {
                    foreach (var o in s.offers) if (o.from == a.player && o.to == s.current) o.refused = true;
                    pushLog(s, "Your offer of peace was refused", null, null, a.player);
                }
                break;
            case "gift": gift(s, s.current, cityById(s, a.city)!); break;
            // study saved toward one spell carries over to the next
            case "study": p.study = a.spell; break;
            case "giftGold": giftGold(s, s.current, a.player, a.gold); break;
            case "pact": offerPact(s, s.current, a.player); break;
            case "pactAnswer": answerPact(s, a.player, s.current, a.accept); break;
            case "slot": p.policies.Add(a.policy!); break;
            case "unslot": unslot(s, s.current, a.policy!); break;
            case "tradition": chooseTradition(s, s.current, a.tradition!); break;
            case "ally": offerAlliance(s, s.current, a.player, a.job!); break;
            case "denounce": denounce(s, s.current, a.player); break;
            case "envoy": sendEnvoy(s, s.current, a.player); break;
            case "propose": proposeDeal(s, s.current, a.player, a.terms!); break;
            case "merge": merge(s, unitById(s, a.unit)!, unitById(s, a.target)!); break;
            case "govern": setGovernment(s, s.current, a.government!); break;
            case "route": openRoute(s, s.current, cityById(s, a.from)!, cityById(s, a.to)!); break;
            case "unroute": s.routes = s.routes.Where((r) => r.from != a.from).ToList(); break;
            case "research":
            {
                var path = techPath(s, s.current, a.tech!);
                p.research = path.Count > 0 ? path[0] : null; p.path = Js.Slice(path, 1);
                break;
            }
        }
        // first contact, wherever this action brought two realms within sight of each other
        contactRound(s);
        // anyone may have been handed a victory by this action; the actor is checked first, then the rest in turn order
        for (int k = 0; k < s.players.Count && !s.over; k++) checkVictory(s, (me + k) % s.players.Count);
        return s;
    }
}
