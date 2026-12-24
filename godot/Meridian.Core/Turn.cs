// Port of src/engine/turn.ts
//
// unitHealing returns the tuple (double amount, string where); where is garrison | city | home | field.
namespace Meridian.Core;

public static partial class Engine
{
    /// Unresearched techs needed to reach `goal`, in a valid order, ending with it.
    public static List<string> techPath(State s, int pid, string goal)
    {
        var known = s.players[pid].techs;
        var @out = new List<string>();
        void visit(string id)
        {
            if (known.Contains(id) || @out.Contains(id)) return;
            foreach (var r in TECHS[id].requires) visit(r);
            @out.Add(id);
        }
        visit(goal);
        return @out;
    }
    public static double techCost(string id) => TECH_COST[TECHS[id].tier];
    public static List<string> availableTechs(State s, int pid) =>
        TECHS.Values.Where((t) => !s.players[pid].techs.Contains(t.id) && t.requires.All((r) => s.players[pid].techs.Contains(r))).Select((t) => t.id).ToList();

    static void research(State s, int pid)
    {
        var p = s.players[pid];
        for (int guard = 0; guard < 3; guard++)
        {
            if (string.IsNullOrEmpty(p.research))
            {
                if (p.path.Count > 0) { p.research = p.path[0]; p.path.RemoveAt(0); } else return;
            }
            if (p.techs.Contains(p.research)) { p.research = null; continue; }
            double cost = techCostFor(s, pid, p.research);
            if (p.lore < cost) return;
            p.lore -= cost;
            p.techs.Add(p.research);
            pushLog(s, $"Researched {TECHS[p.research].name}", null, null, pid);
            foreach (var (res, tech) in RESOURCE_REVEAL) if (tech == p.research) pushLog(s, $"{RESOURCE_NAME[res]} revealed: you can now see it on the map", null, null, pid, false, "discovery");
            if (p.path.Count > 0) { p.research = p.path[0]; p.path.RemoveAt(0); } else p.research = null;
        }
    }

    /// Everything that happens to a player's realm as their turn begins.
    /// What a unit regains each turn it neither moves nor attacks, and why.
    public static (double amount, string where) unitHealing(State s, Unit u)
    {
        var d = unitDef(s, u);
        var t = s.tiles[idx(s, u.x, u.y)];
        var c = s.cities.FirstOrDefault((x) => x.owner == u.owner && x.x == u.x && x.y == u.y);
        bool drilled = c != null && c.quarters.Any((q) => q.type == "garrison" && !q.pillaged);
        string where = drilled ? "garrison" : c != null ? "city" : tileOwner(s, t) == u.owner ? "home" : "field";
        double amount = where == "garrison" ? 30 : where == "city" ? 20 : where == "home" ? 15 : 10;
        amount += promoSum(u, "heal");
        // a Paladin (or any healer) beside it, and an Apothecary in or beside the city
        double near = 0;
        foreach (var o in s.units) if (o.owner == u.owner && o.carrier == null && dist(s, o.x, o.y, u.x, u.y) <= 1) near = Math.Max(near, unitDef(s, o).healsNear ?? 0);
        amount += near;
        amount += d.regen ?? 0;
        if ((d.coldBonus ?? 0) != 0 && coldGround(t)) amount += 10;
        if ((d.wetHeal ?? 0) != 0 && d.cls == "naval" && isWater(t) && t.terrain != "coast") amount += d.wetHeal!.Value;
        if (s.cities.Any((k) => k.owner == u.owner && k.buildings.Contains("apothecary") && dist(s, k.x, k.y, u.x, u.y) <= 1)) amount += APOTHECARY_HEAL;
        if ((d.wetHeal ?? 0) != 0 && (t.feature == "marsh" || t.terrain == "coast")) amount += d.wetHeal!.Value;
        // the Barrowed mend only at home, on their moorland (marsh or tundra) or beside a Mage
        if (ruleOf(s, u.owner) == "undying" && where == "field" && t.feature != "marsh" && t.terrain != "tundra"
            && !s.units.Any((o) => o.owner == u.owner && o != u && unitDef(s, o).cls == "arcane" && dist(s, o.x, o.y, u.x, u.y) <= 1)) amount = 0;
        // an ill-supplied unit does not heal
        if (illSupplied(s, u)) amount = 0;
        // a Warlock's wound does not close
        if ((u.witheredUntil ?? -1) >= s.turn) amount = 0;
        return (amount, where);
    }
    /// True when a unit stands beside a city whose owner it is at war with and that has a Rimeborn Frostwall.
    public static bool frostbound(State s, Unit u)
    {
        if (u.owner == NEUTRAL) return false;
        foreach (var c in s.cities)
        {
            if (c.owner == u.owner || c.owner == NEUTRAL || ruleOf(s, c.owner) != "giants" || !c.buildings.Contains("walls")) continue;
            if (dist(s, c.x, c.y, u.x, u.y) == 1 && hostile(s, u.owner, c.owner)) return true;
        }
        return false;
    }
    /// What a city repairs each turn it is not under attack: more behind Walls and with soldiers inside.
    public static double cityRepair(State s, City c)
    {
        bool manned = c.owner != NEUTRAL && s.units.Any((u) => u.owner == c.owner && u.x == c.x && u.y == c.y && !isCivilian(u) && u.carrier == null);
        return 20 + (c.buildings.Contains("walls") ? 10 : 0) + (manned ? 10 : 0);
    }
    /// True while a city was attacked too recently to repair.
    public static bool underAttack(State s, City c) => c.hitTurn >= s.turn - 1;
    /// A stock with fewer turns than this left before it runs dry is worth a warning.
    public const int LOW_STOCK_TURNS = 5;
    /// Tells each rival whose city could have claimed tile i that city c has taken it. One notice a rival.
    public static void landTaken(State s, City c, List<int> tiles)
    {
        var told = new HashSet<int>();
        foreach (int i in tiles) foreach (var o in s.cities)
        {
            if (o.owner == c.owner || o.owner == NEUTRAL || told.Contains(o.owner)) continue;
            int x = i % s.w, y = (int)Math.Floor(i / (double)s.w);
            if (dist(s, o.x, o.y, x, y) > 3 || !neighbors(s, i).Any((n) => s.tiles[n].city == o.id)) continue;
            told.Add(o.owner);
            pushLog(s, $"The borders of {c.name} have taken land beside {o.name}", x, y, o.owner);
        }
    }
    static readonly System.Text.RegularExpressions.Regex CRUMBLE_NOTICE = new("^A thrall bound to you has crumbled$|thralls bound to you have crumbled$");
    public static void startTurn(State s, int pid)
    {
        var p = s.players[pid];
        if (p.turmoilUntil != null && s.turn > p.turmoilUntil) { p.turmoilUntil = null; pushLog(s, "The turmoil has passed: your government stands", null, null, pid); }
        // thralls bound by a spell crumble when their time is up
        foreach (var u in s.units.Where((k) => k.owner == pid && k.bound != null && s.turn > k.bound).ToList())
        {
            removeUnit(s, u, true);
            pushCounted(s, pid, CRUMBLE_NOTICE, "A thrall bound to you has crumbled", (k) => $"{k} thralls bound to you have crumbled", u.x, u.y);
        }
        var havens = s.cities.Where((c) => c.owner == pid && (c.sanctuaryUntil ?? 0) >= s.turn).ToList();
        // units rest, then get their moves back
        foreach (var u in s.units)
        {
            if (u.owner != pid) continue;
            if (u.veiled != null && u.veiled < s.turn) u.veiled = null;
            var d = unitDef(s, u);
            var t = s.tiles[idx(s, u.x, u.y)];
            // units aboard a ship heal as if they had moved
            if (!u.moved && !u.attacked && u.carrier == null)
            {
                double before = u.hp;
                u.hp = Math.Min(100, u.hp + unitHealing(s, u).amount);
                if (u.hp > before) u.healed = u.hp - before; else u.healed = null;
                if (!isCivilian(u)) u.fortified = Math.Min(2, u.fortified + 1);
            }
            else { u.fortified = 0; u.healed = null; }
            // a Sanctuary heals the units in and beside it, whatever they did
            if (u.hp < 100 && havens.Any((c) => dist(s, c.x, c.y, u.x, u.y) <= 1)) { double before = u.hp; u.hp = Math.Min(100, u.hp + SANCTUARY_HEAL); u.healed = (u.healed ?? 0) + u.hp - before; }
            // jungle fever
            double harm = groundHarm(s, u);
            if (harm > 0) { u.hp -= harm; u.healed = null; }
            if (u.resting && u.hp >= 100) { u.resting = false; u.asleep = false; u.guard = false; pushLog(s, $"{unitDef(s, u).name} has been healed", u.x, u.y, pid, false, "unit"); }
            // a Treant that rested last turn on open land at home plants a forest there
            if (d.plantsForest && !u.moved && !u.attacked)
            {
                var gt = s.tiles[idx(s, u.x, u.y)];
                if ((gt.terrain == "grassland" || gt.terrain == "plains") && gt.feature == null && gt.improvement == null && gt.quarter == null && gt.wonder == null && cityAtI(s, idx(s, u.x, u.y)) == null && tileOwner(s, gt) == pid)
                { gt.feature = "forest"; pushLog(s, $"Your {d.name} has planted a forest", u.x, u.y, pid); }
            }
            u.moved = false; u.attacked = false;
            if (u.asleep && u.guard && s.units.Any((e) => hostile(s, e.owner, pid) && !isCivilian(e) && dist(s, u.x, u.y, e.x, e.y) <= 2)) { u.asleep = false; u.guard = false; u.resting = false; }
            u.attacksLeft = d.attacks ?? 1;
            u.moves = u.embarked ? EMBARKED_MOVE + (ruleOf(s, pid) == "tidal" ? TIDAL_SEA_MOVE : 0) : d.move + promoSum(u, "move") + (d.cls == "naval" ? shipMoveBonus(s, pid) : 0);
            // Logistics: a land unit that begins its turn in its own land has a move more
            if (!u.embarked && d.cls != "naval" && !d.flying && hasTech(s, pid, "logistics") && tileOwner(s, s.tiles[idx(s, u.x, u.y)]) == pid) u.moves++;
            // a web holds it this turn
            if (u.webbed) { u.moves = 0; u.webbed = false; }
            // a Frostwall chills the enemies at its foot
            if (frostbound(s, u)) u.moves = Math.Max(0, u.moves - 1);
            markExplored(s, pid, u.x, u.y, unitSight(s, u));
        }
        // cities: loyalty first, since a city that breaks away takes no further part in this turn
        wearyRound(s, pid);
        loyaltyRound(s, pid);
        siegeRound(s, pid);
        var cm = contentment(s, pid);
        double gold = 0, lore = 0, mana = 0, culture = 0;
        List<City> starving = new(), full = new();
        foreach (var c in s.cities.ToList())
        {
            if (c.owner != pid) continue;
            var y = cityYields(s, c, cm);
            gold += y.total["gold"]; lore += y.total["lore"]; mana += y.total["mana"];
            // a besieged city cannot mend, grow or build at full speed
            bool ringed = besieged(s, c);
            { double before = c.hp; if (!underAttack(s, c) && !ringed) { c.hp = Math.Min(cityMaxHp(c), c.hp + cityRepair(s, c)); c.walls = Math.Min(wallMaxHp(s, c), c.walls + WALL_REPAIR); } if (c.hp > before) c.repaired = c.hp - before; else c.repaired = null; }
            c.struck = false;
            if (!y.unrest)
            {
                double cap = housing(s, c).total;
                double surplus = y.total["food"] - 2 * c.size;
                if (ringed) surplus = Math.Min(0, surplus);
                if (surplus > 0)
                {
                    if (c.size >= cap) surplus = 0;
                    else if (c.size >= cap - 1) surplus = Math.Floor(surplus / 2);
                }
                if (surplus < 0 && c.food > 0 && c.food + surplus <= 0) starving.Add(c);
                c.food = Math.Max(0, c.food + surplus);
                if (c.size < cap && c.food >= growthNeeded(s, c))
                {
                    c.food -= growthNeeded(s, c); c.size++;
                    pushLog(s, $"{c.name} has grown to size {c.size}", c.x, c.y, pid, false, "growth");
                    if (c.size >= cap) full.Add(c);
                }
                produce(s, c, ringed ? Math.Floor(y.total["production"] / 2) : y.total["production"]);
            }
            else pushLog(s, $"{c.name} is in unrest: nothing grows or is built", c.x, c.y, pid);
            c.culture += y.total["culture"]; culture += y.total["culture"];
            var claimed = new List<int>();
            for (int guard = 0; guard < 3 && c.culture >= cultureNeeded(c); guard++)
            {
                int i = nextClaim(s, c);
                if (i < 0) break;
                c.culture -= cultureNeeded(c);
                s.tiles[i].city = c.id; c.claimed++; claimed.Add(i);
            }
            if (claimed.Count > 0) landTaken(s, c, claimed);
            if (c.queue.Count == 0) pushLog(s, $"{c.name} needs a build order", c.x, c.y, pid);
        }
        pushGroup(s, pid, starving, (n) => $"{n} has eaten its stores: it works too little food to feed itself", (n, list) => $"{n} cities have eaten their stores and cannot feed themselves: {list}");
        pushGroup(s, pid, full, (n) => $"{n} has no room left to grow: it needs more housing", (n, list) => $"{n} cities have no room left to grow: {list}");
        var up = upkeep(s, pid);
        foreach (var u in s.units) if (u.owner == pid) mana += unitDef(s, u).manaGift ?? 0;
        p.gold += gold - up.gold; p.lore += lore; p.mana += mana - up.mana;
        p.casts = 0;
        p.culture += culture;
        traditionRound(s, pid);
        if (string.IsNullOrEmpty(p.tradition) && p.traditions.Count < TRADITION_LIST.Count) pushLog(s, "Choose a tradition to follow", null, null, pid);
        returnHeroes(s, pid);
        // stocks: income comes in, and everything that needs a resource draws 1 of it every 5 turns
        JsMap<double> inc = stockIncome(s, pid), draw = stockDraw(s, pid);
        double crystal = p.stock["crystal"];
        foreach (var k in STRATEGICS)
        {
            bool low(double n) => n > 0 && stockTurnsLeft(n, inc[k], draw[k]) < LOW_STOCK_TURNS;
            double before = p.stock[k];
            p.owed[k] += draw[k];
            double take = Math.Floor(p.owed[k] / SUPPLY_EVERY);
            p.owed[k] -= take * SUPPLY_EVERY;
            p.stock[k] = Math.Max(0, Math.Min(STOCK_CAP, p.stock[k] + inc[k] - take));
            if (low(p.stock[k]) && !low(before)) pushLog(s, $"{RESOURCE_NAME[k]} is running out: {Js.Str(p.stock[k])} left, and more is drawn than comes in", null, null, pid);
        }
        refreshSupply(s, pid);
        crystalNews(s, pid, crystal);
        // unpaid upkeep: units desert until the books balance
        foreach (var key in new[] { "gold", "mana" })
        {
            if ((key == "gold" ? p.gold : p.mana) >= 0) continue;
            if (key == "gold") p.gold = 0; else p.mana = 0;
            double net = (key == "gold" ? gold : mana) - (key == "gold" ? up.gold : up.mana);
            Func<Unit, double> share = (u) =>
            {
                var d = unitDef(s, u);
                if (u.bound != null) return 0;
                if (key == "gold") return p.race == "darkelves" ? 0 : d.upkeep;
                return (d.manaUpkeep ?? 0) + (p.race == "darkelves" ? d.upkeep / 2 : 0);
            };
            var mine = s.cities.Where((c) => c.owner == pid).ToList();
            Func<Unit, double> far = (u) => (mine.Count > 0 ? mine.Min((c) => dist(s, c.x, c.y, u.x, u.y)) : 0);
            var pool = s.units.Where((u) => u.owner == pid && share(u) > 0 && !unitDef(s, u).hero).ToList();
            Js.Sort(pool, (a, b) =>
            {
                double c1 = share(b) - share(a);
                if (c1 != 0) return c1;
                double c2 = far(b) - far(a);
                if (c2 != 0) return c2;
                return a.id - b.id;
            });
            while (net < 0 && pool.Count > 0)
            {
                var u = pool[0];
                pool.RemoveAt(0);
                net += share(u);
                removeUnit(s, u, true);
                pushLog(s, $"{unitDef(s, u).name} disbanded: no {key} left to pay its upkeep", u.x, u.y, pid, true);
            }
        }
        routeRoads(s, pid);
        noticeRound(s, pid);
        boostRound(s, pid);
        research(s, pid);
        if (string.IsNullOrEmpty(p.research) && p.techs.Count < TECHS.Count) pushLog(s, "Choose what to research", null, null, pid);
        // study: the mana that came in this turn, before upkeep, also counts toward the spell being studied
        studyRound(s, pid, mana);
    }

    static int? leader(State s, Func<int, double> score)
    {
        double best = double.NegativeInfinity;
        int? who = null;
        foreach (var p in s.players)
        {
            if (!p.alive) continue;
            double v = score(p.id);
            if (v > best) { best = v; who = p.id; } else if (v == best) who = null;
        }
        return best > 0 ? who : null;
    }
    public const double AGE_AWARD = 20;
    static void ageAwards(State s)
    {
        Func<string, Func<int, double>> perTurn = (key) => (pid) =>
        {
            var cm = contentment(s, pid);
            double n = 0;
            foreach (var c in s.cities.Where((c) => c.owner == pid).ToList()) n = n + cityYields(s, c, cm).total[key];
            return n;
        };
        var cats = new List<(string, Func<int, double>)>
        {
            ("population", (pid) => { double n = 0; foreach (var c in s.cities.Where((c) => c.owner == pid).ToList()) n = n + c.size; return n; }),
            ("lore", perTurn("lore")), ("culture", perTurn("culture")),
            ("army", (pid) => armyStrength(s, pid)), ("gold", (pid) => s.players[pid].gold),
        };
        foreach (var (name, f) in cats)
        {
            int? w = leader(s, f);
            if (w != null) { s.players[w.Value].bonusFame += AGE_AWARD; pushLog(s, $"Age award for {name}: +{Js.Str(AGE_AWARD)} Fame", null, null, w); }
        }
    }

    static void newRound(State s)
    {
        s.turn++;
        // free towns mend and stand guard
        neutralRound(s);
        biomeRound(s);
        realmRound(s);
        foreach (var c in s.cities) if (c.owner == NEUTRAL) { if (c.hitTurn < s.turn - 1) { c.hp = Math.Min(cityMaxHp(c), c.hp + 20); c.walls = Math.Min(wallMaxHp(s, c), c.walls + WALL_REPAIR); } }
        bool steel = s.turn > 2 * ageLength(s);
        foreach (var u in s.units) if (u.owner == NEUTRAL && string.IsNullOrEmpty(u.roams))
        {
            u.hp = Math.Min(100, u.hp + 10); u.fortified = 2; u.attacksLeft = 1;
            if (steel && u.type == "warrior") u.type = "spearman";
        }
        if ((s.turn - 1) % ageLength(s) == 0 && s.turn > 1 && s.turn - 1 <= 5 * ageLength(s)) ageAwards(s);
        if (s.turn > (s.endless ? TURN_CAP : s.maxTurns))
        {
            s.over = true; s.victory = "fame";
            double best = -1; s.winner = null;
            foreach (var p in s.players) if (p.alive) { double f = fame(s, p.id); if (f > best) { best = f; s.winner = p.id; } }
        }
    }

    public static void endTurn(State s)
    {
        int n = s.players.Count, from = s.current;
        keepUndecided(s, from);
        bool rounded = false;
        for (int k = 1; k <= n; k++)
        {
            int next = (from + k) % n;
            if (!s.players[next].alive) continue;
            s.current = next;
            if (next <= from && !rounded) { rounded = true; newRound(s); }
            if (s.over) return;
            // the world's own round may have finished this player off
            if (!s.players[next].alive) continue;
            startTurn(s, next);
            foreach (var p in s.players) checkEliminated(s, p.id);
            return;
        }
    }
}
