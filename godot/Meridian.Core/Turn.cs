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
            double cost = techCost(p.research);
            if (p.lore < cost) return;
            p.lore -= cost;
            p.techs.Add(p.research);
            pushLog(s, $"Researched {TECHS[p.research].name}", null, null, pid);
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
        if ((d.wetHeal ?? 0) != 0 && (t.feature == "marsh" || t.terrain == "coast")) amount += d.wetHeal!.Value;
        return (amount, where);
    }
    /// What a city repairs each turn it is not under attack: more behind Walls and with soldiers inside.
    public static double cityRepair(State s, City c)
    {
        bool manned = c.owner != NEUTRAL && s.units.Any((u) => u.owner == c.owner && u.x == c.x && u.y == c.y && !isCivilian(u));
        return 20 + (c.buildings.Contains("walls") ? 10 : 0) + (manned ? 10 : 0);
    }
    /// True while a city was attacked too recently to repair.
    public static bool underAttack(State s, City c) => c.hitTurn >= s.turn - 1;
    public static void startTurn(State s, int pid)
    {
        var p = s.players[pid];
        // units rest, then get their moves back
        foreach (var u in s.units)
        {
            if (u.owner != pid) continue;
            var d = unitDef(s, u);
            var t = s.tiles[idx(s, u.x, u.y)];
            if (!u.moved && !u.attacked)
            {
                double before = u.hp;
                u.hp = Math.Min(100, u.hp + unitHealing(s, u).amount);
                if (u.hp > before) u.healed = u.hp - before; else u.healed = null;
                if (!isCivilian(u)) u.fortified = Math.Min(2, u.fortified + 1);
            }
            else { u.fortified = 0; u.healed = null; }
            if (u.resting && u.hp >= 100) { u.resting = false; u.asleep = false; u.guard = false; }
            u.moved = false; u.attacked = false;
            if (u.asleep && u.guard && s.units.Any((e) => hostile(s, e.owner, pid) && !isCivilian(e) && dist(s, u.x, u.y, e.x, e.y) <= 2)) { u.asleep = false; u.guard = false; u.resting = false; }
            u.attacksLeft = d.attacks ?? 1;
            u.moves = u.embarked ? EMBARKED_MOVE : d.move + promoSum(u, "move");
            markExplored(s, pid, u.x, u.y, unitSight(s, u));
        }
        // cities
        var cm = contentment(s, pid);
        double gold = 0, lore = 0, mana = 0, culture = 0;
        foreach (var c in s.cities.ToList())
        {
            if (c.owner != pid) continue;
            var y = cityYields(s, c, cm);
            gold += y.total["gold"]; lore += y.total["lore"]; mana += y.total["mana"];
            { double before = c.hp; if (!underAttack(s, c)) c.hp = Math.Min(cityMaxHp(c), c.hp + cityRepair(s, c)); if (c.hp > before) c.repaired = c.hp - before; else c.repaired = null; }
            c.struck = false;
            if (!y.unrest)
            {
                double cap = housing(s, c).total;
                double surplus = y.total["food"] - 2 * c.size;
                if (surplus > 0)
                {
                    if (c.size >= cap) surplus = 0;
                    else if (c.size >= cap - 1) surplus = Math.Floor(surplus / 2);
                }
                c.food = Math.Max(0, c.food + surplus);
                if (c.size < cap && c.food >= growthNeeded(c))
                {
                    c.food -= growthNeeded(c); c.size++;
                }
                produce(s, c, y.total["production"]);
            }
            else pushLog(s, $"{c.name} is in unrest: nothing grows or is built", c.x, c.y, pid);
            c.culture += y.total["culture"]; culture += y.total["culture"];
            for (int guard = 0; guard < 3 && c.culture >= cultureNeeded(c); guard++)
            {
                int i = nextClaim(s, c);
                if (i < 0) break;
                c.culture -= cultureNeeded(c);
                s.tiles[i].city = c.id; c.claimed++;
            }
            if (c.queue.Count == 0) pushLog(s, $"{c.name} needs a build order", c.x, c.y, pid);
        }
        var up = upkeep(s, pid);
        foreach (var u in s.units) if (u.owner == pid) mana += unitDef(s, u).manaGift ?? 0;
        p.gold += gold - up.gold; p.lore += lore; p.mana += mana - up.mana;
        p.casts = 0;
        p.culture += culture;
        if (p.policies.Count < POLICIES.Count && p.culture >= policyCost(p.policies.Count)) pushLog(s, "Your people are ready for a new policy", null, null, pid);
        returnHeroes(s, pid);
        var inc = stockIncome(s, pid);
        foreach (var k in STRATEGICS) p.stock[k] = Math.Min(STOCK_CAP, p.stock[k] + inc[k]);
        // unpaid upkeep: units desert until the books balance
        foreach (var key in new[] { "gold", "mana" })
        {
            if ((key == "gold" ? p.gold : p.mana) >= 0) continue;
            if (key == "gold") p.gold = 0; else p.mana = 0;
            double net = (key == "gold" ? gold : mana) - (key == "gold" ? up.gold : up.mana);
            Func<Unit, double> share = (u) =>
            {
                var d = unitDef(s, u);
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
        research(s, pid);
        if (string.IsNullOrEmpty(p.research) && p.techs.Count < TECHS.Count) pushLog(s, "Choose what to research", null, null, pid);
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
        realmRound(s);
        foreach (var c in s.cities) if (c.owner == NEUTRAL) { if (c.hitTurn < s.turn - 1) c.hp = Math.Min(cityMaxHp(c), c.hp + 20); }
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
