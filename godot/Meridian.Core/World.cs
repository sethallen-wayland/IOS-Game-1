// Port of src/engine/world.ts
// The living world: ruins, raider lairs, the dark Citadel, heroes and spells.
// The module-private `strike` of world.ts is `strikeWorld` here (realm.ts has a private `strike` too).
namespace Meridian.Core;

public static partial class Engine
{
    static readonly string[] RAIDER_BY_AGE = { "warrior", "spearman", "swordsman", "pikeman", "champion" };
    static readonly string[] THRALL_BY_AGE = { "spearman", "swordsman", "swordsman", "knight", "champion" };
    public const string CITADEL_NAME = "The Ashen Citadel";
    const int LAIR_EVERY = 10;
    const int THRALL_EVERY = 6;
    static void everyone(State s, string text, int? x = null, int? y = null) { foreach (var p in s.players) if (p.alive) pushLog(s, text, x, y, p.id); }
    static (int x, int y) xy(State s, int i) => (i % s.w, i / s.w);

    // ---------- sites ----------
    /// Scatters ruins and raider lairs over land that no one starts on.
    public static void scatterSites(State s, List<int> starts, List<int> towns)
    {
        var cfg = MAP_SIZES[s.size];
        bool far(int i, List<int> list, int d) => list.All((o) => { var (ax, ay) = xy(s, i); var (bx, by) = xy(s, o); return dist(s, ax, ay, bx, by) >= d; });
        void place(int n, int startGap, int gap, Action<int> mark, List<int> taken)
        {
            for (int tries = 0, made = 0; made < n && tries < 4000; tries++)
            {
                int i = randInt(s, s.tiles.Count);
                if (!isOpenLand(s.tiles[i]) || s.tiles[i].city != null) continue;
                if (!far(i, starts, startGap) || !far(i, towns, 3) || !far(i, taken, gap)) continue;
                mark(i); taken.Add(i); made++;
            }
        }
        var taken = new List<int>();
        place(cfg.towns * 2, 3, 3, (i) => { s.tiles[i].ruin = true; }, taken);
        place(cfg.towns, 6, 5, (i) =>
        {
            s.tiles[i].lair = true;
            var (x, y) = xy(s, i);
            var g = makeUnit(s, NEUTRAL, "warrior", x, y);
            g.fortified = 2;
        }, taken);
    }

    static bool giveItem(State s, Unit u)
    {
        var left = ARTIFACTS.Where((a) => !s.found.Contains(a.id)).ToList();
        if (left.Count == 0 || (u.items?.Count ?? 0) >= MAX_ITEMS) return false;
        var a = left[randInt(s, left.Count)];
        (u.items ??= new List<string>()).Add(a.id);
        s.found.Add(a.id);
        pushLog(s, $"{unitDef(s, u).name} found the {a.name}: {a.desc.ToLowerInvariant()}", u.x, u.y, u.owner);
        return true;
    }
    static void ruinReward(State s, Unit u)
    {
        var p = s.players[u.owner];
        var d = unitDef(s, u);
        int a = age(s);
        double roll = rand(s);
        if (d.hero && roll < 0.4 && giveItem(s, u)) return;
        if (roll < 0.45 || (roll >= 0.7 && roll < 0.85 && isCivilian(u)))
        {
            int g = 40 + 20 * a + randInt(s, 21);
            p.gold += g; pushLog(s, $"Ruin: {Js.Str(g)} gold in an old vault", u.x, u.y, u.owner);
        }
        else if (roll < 0.7)
        {
            int l = 25 + 20 * a;
            p.lore += l; pushLog(s, $"Ruin: writings worth {Js.Str(l)} lore", u.x, u.y, u.owner);
        }
        else if (roll < 0.85)
        {
            u.xp += 20; pushLog(s, $"Ruin: {d.name} learned from the dead (+20 experience)", u.x, u.y, u.owner);
        }
        else
        {
            markExplored(s, u.owner, u.x, u.y, 6); pushLog(s, "Ruin: an old map of the lands around", u.x, u.y, u.owner);
        }
    }
    /// What a tile holds for a unit that has just stepped onto it.
    public static void arrive(State s, Unit u, int i)
    {
        if (u.owner == NEUTRAL) return;
        meetStates(s, u);
        var t = s.tiles[i];
        if (t.ruin)
        {
            t.ruin = false;
            ruinReward(s, u);
            if (unitDef(s, u).delver) ruinReward(s, u);
        }
        if (t.lair && !isCivilian(u))
        {
            t.lair = false;
            int g = 40 + 15 * age(s);
            var p = s.players[u.owner];
            p.gold += g; p.bonusFame += 3; u.xp += 10;
            pushLog(s, $"Raider lair destroyed: {Js.Str(g)} gold, +3 Fame", u.x, u.y, u.owner);
            lairCleared(s, u.owner, u.x, u.y);
            if (unitDef(s, u).hero) giveItem(s, u);
        }
    }

    // ---------- heroes ----------
    public static int heroLimit(State s) => Math.Min(HERO_TYPES.Count(), 1 + age(s));
    /// Heroes a player has in the field, fallen, or being called.
    public static int heroCount(State s, int pid)
    {
        int n = s.players[pid].fallen.Count;
        foreach (var u in s.units) if (u.owner == pid && UNITS[u.type].hero) n++;
        foreach (var c in s.cities) if (c.owner == pid) foreach (var q in c.queue) if (q.kind == "unit" && UNITS[q.id].hero) n++;
        return n;
    }
    public static bool hasHero(State s, int pid, string type, bool queued = true)
    {
        return s.players[pid].fallen.Any((f) => f.type == type) || s.units.Any((u) => u.owner == pid && u.type == type)
            || (queued && s.cities.Any((c) => c.owner == pid && c.queue.Any((q) => q.kind == "unit" && q.id == type)));
    }
    public static int freeTileNear(State s, int x, int y)
    {
        int? pid = cityAtI(s, idx(s, x, y))?.owner;
        var taken = new HashSet<int>(s.units.Where((u) => !isCivilian(u) || u.owner != pid).Select((u) => idx(s, u.x, u.y)));
        for (int r = 0; r <= 8; r++) foreach (int i in within(s, x, y, r)) if (!taken.Contains(i) && isOpenLand(s.tiles[i]) && !s.tiles[i].lair && (r == 0 || cityAtI(s, i) == null)) return i;
        return idx(s, x, y);
    }
    /// Fallen heroes whose time has come walk out of the capital again.
    public static void returnHeroes(State s, int pid)
    {
        var p = s.players[pid];
        var home = s.cities.FirstOrDefault((c) => c.owner == pid && c.capital) ?? s.cities.FirstOrDefault((c) => c.owner == pid);
        if (home == null) return;
        foreach (var f in p.fallen.ToList())
        {
            if (f.back > s.turn) continue;
            Js.Splice(p.fallen, p.fallen.IndexOf(f), 1);
            var (hx, hy) = xy(s, freeTileNear(s, home.x, home.y));
            var u = makeUnit(s, pid, f.type, hx, hy);
            u.xp = f.xp; u.promos = f.promos; u.hp = 60;
            if (f.items.Count != 0) u.items = f.items;
            pushLog(s, $"{unitDef(s, u).name} has returned to {home.name}", u.x, u.y, pid);
            arrive(s, u, idx(s, u.x, u.y));
        }
    }
    /// Called when a unit is destroyed: a hero is carried home instead of lost.
    public static void heroFalls(State s, Unit u)
    {
        if (u.owner == NEUTRAL || !UNITS[u.type].hero || !s.players[u.owner].alive) return;
        double wait = hasWonder(s, u.owner, "heroeshall") ? HERO_RETURN_TURNS / 2.0 : HERO_RETURN_TURNS;
        s.players[u.owner].fallen.Add(new FallenHero { type = u.type, xp = u.xp, promos = u.promos.ToList(), items = (u.items ?? new List<string>()).ToList(), back = (int)(s.turn + wait) });
        pushLog(s, $"{unitDef(s, u).name} has fallen and will return in {Js.Str(wait)} turns", u.x, u.y, u.owner);
    }

    // ---------- the dark power ----------
    static void raiseCitadel(State s)
    {
        var owned = s.cities.Where((c) => c.owner != NEUTRAL).ToList();
        var towns = s.cities.Where((c) => c.owner == NEUTRAL).ToList();
        int best = -1; double bv = 0;
        for (int i = 0; i < s.tiles.Count; i++)
        {
            var t = s.tiles[i];
            if (!isOpenLand(t) || t.city != null || t.lair) continue;
            var (tx, ty) = xy(s, i);
            if (towns.Any((c) => dist(s, c.x, c.y, tx, ty) < 4) || s.units.Any((u) => u.x == tx && u.y == ty)) continue;
            int near = 99;
            foreach (var c in owned) near = Math.Min(near, dist(s, c.x, c.y, tx, ty));
            double v = Math.Min(near, 14) + rand(s) * 0.5;
            if (near >= 5 && v > bv) { bv = v; best = i; }
        }
        if (best < 0) { s.dark.fallen = true; everyone(s, "The shadow found no ground to stand on and has dispersed."); return; }
        var (x, y) = xy(s, best);
        s.tiles[best].ruin = false; s.tiles[best].feature = null; s.tiles[best].hills = false;
        {
            var c = foundCity(s, NEUTRAL, x, y);
            c.name = CITADEL_NAME; c.dark = true; c.size = 6; c.buildings = new List<string> { "walls" }; c.hp = cityMaxHp(c);
            s.dark.city = c.id;
        }
        var g = makeUnit(s, NEUTRAL, THRALL_BY_AGE[age(s)], x, y);
        g.fortified = 2;
        foreach (var p in s.players) if (p.alive) markExplored(s, p.id, x, y, 1);
        everyone(s, $"{CITADEL_NAME} has risen. While it stands, all Fame is cut by a tenth.", x, y);
    }
    /// A player storms the Citadel: it is thrown down, not held.
    public static void citadelFalls(State s, City c, Unit by)
    {
        foreach (var u in s.units.Where((x) => (x.x == c.x && x.y == c.y && x != by) || x.roams == "thrall").ToList()) removeUnit(s, u);
        foreach (var t in s.tiles) if (t.city == c.id) { t.city = null; t.quarter = null; }
        Js.Splice(s.cities, s.cities.IndexOf(c), 1);
        s.dark.fallen = true; s.dark.city = null;
        var p = s.players[by.owner];
        p.bonusFame += CITADEL_FAME; p.gold += 150;
        by.x = c.x; by.y = c.y; by.embarked = false;
        if (unitDef(s, by).hero) giveItem(s, by);
        everyone(s, $"{CITADEL_NAME} has been thrown down by the {RACES[s.players[by.owner].race].name}: +{Js.Str(CITADEL_FAME)} Fame", c.x, c.y);
    }

    static bool pillageHere(State s, Unit u)
    {
        int i = idx(s, u.x, u.y);
        var t = s.tiles[i];
        int? owner = tileOwner(s, t);
        if (owner == null || owner == NEUTRAL || t.pillaged || !(!string.IsNullOrEmpty(t.improvement) || !string.IsNullOrEmpty(t.quarter)) || cityAtI(s, i) != null) return false;
        t.pillaged = true;
        if (!string.IsNullOrEmpty(t.quarter)) { var q = s.cities.FirstOrDefault((c) => c.id == t.city)?.quarters.FirstOrDefault((k) => idx(s, k.x, k.y) == i); if (q != null) q.pillaged = true; }
        u.moves = 0;
        pushLog(s, u.roams == "thrall" ? "Thralls laid waste to your land" : "Raiders pillaged your land", u.x, u.y, owner);
        return true;
    }
    /// world.ts `strike`.
    static bool strikeWorld(State s, Unit u)
    {
        Unit? foe = null; double bv = 0;
        foreach (var e in s.units)
        {
            if (e.owner == NEUTRAL || dist(s, u.x, u.y, e.x, e.y) > 1 || !string.IsNullOrEmpty(attackBlock(s, u, e))) continue;
            var pv = previewAttack(s, u, e);
            if (pv.dies) continue;
            double v = pv.toDefender - pv.toAttacker + (pv.kills ? 40 : 0);
            if (v > bv) { bv = v; foe = e; }
        }
        if (foe != null) { fightUnit(s, u, foe); return true; }
        if (u.roams == "thrall") foreach (var c in s.cities)
        {
            if (c.owner == NEUTRAL || dist(s, u.x, u.y, c.x, c.y) > 1 || !string.IsNullOrEmpty(cityAttackBlock(s, u, c))) continue;
            if (previewCityAttack(s, u, c).dies) continue;
            fightCity(s, u, c);
            return true;
        }
        return false;
    }
    static void roam(State s, Unit u)
    {
        var d = unitDef(s, u);
        u.moves = d.move; u.attacksLeft = 1; u.moved = false; u.fortified = 0;
        if (strikeWorld(s, u) || pillageHere(s, u)) return;
        // where to: thralls march on cities, raiders look for land to spoil
        int goal = -1, gd = 99;
        if (u.roams == "thrall")
        {
            foreach (var c in s.cities) { if (c.owner == NEUTRAL) continue; int dd = dist(s, u.x, u.y, c.x, c.y); if (dd < gd) { gd = dd; goal = idx(s, c.x, c.y); } }
        }
        else
        {
            foreach (int i in within(s, u.x, u.y, 8))
            {
                var t = s.tiles[i];
                int? o = tileOwner(s, t);
                if (o == null || o == NEUTRAL || t.pillaged || !(!string.IsNullOrEmpty(t.improvement) || !string.IsNullOrEmpty(t.quarter))) continue;
                var (ix, iy) = xy(s, i);
                int dd = dist(s, u.x, u.y, ix, iy);
                if (dd < gd) { gd = dd; goal = i; }
            }
        }
        if (goal < 0) return;
        var (gx, gy) = xy(s, goal);
        int best = -1; double bv = gd, left = 0;
        foreach (var (i, l) in reachable(s, u))
        {
            if (isWater(s.tiles[i]) || cityAtI(s, i) != null) continue;
            var (ix, iy) = xy(s, i);
            double dd = dist(s, ix, iy, gx, gy) - l * 0.01;
            if (dd < bv) { bv = dd; best = i; left = l; }
        }
        if (best < 0) return;
        u.moves = left; u.moved = true;
        enter(s, u, best);
        if (s.units.Contains(u) && !strikeWorld(s, u)) pillageHere(s, u);
    }
    static void spawnNear(State s, int x, int y, string type, string roams)
    {
        var taken = new HashSet<int>(s.units.Select((u) => idx(s, u.x, u.y)));
        foreach (int i in neighbors(s, idx(s, x, y)))
        {
            if (taken.Contains(i) || !isOpenLand(s.tiles[i]) || cityAtI(s, i) != null) continue;
            var (ix, iy) = xy(s, i);
            makeUnit(s, NEUTRAL, type, ix, iy).roams = roams;
            return;
        }
    }
    /// Everything the world does on its own at the start of a round.
    public static void neutralRound(State s)
    {
        int a = age(s);
        for (int i = 0; i < s.tiles.Count; i++)
        {
            if (!s.tiles[i].lair) continue;
            var (x, y) = xy(s, i);
            var on = s.units.Where((u) => u.x == x && u.y == y).ToList();
            if (on.Count == 0)
            {
                if ((s.turn + i) % 4 == 0) makeUnit(s, NEUTRAL, RAIDER_BY_AGE[a], x, y).fortified = 2;
            }
            else if (on.Any((u) => u.owner == NEUTRAL && string.IsNullOrEmpty(u.roams)) && s.turn >= 15 && (s.turn + i) % LAIR_EVERY == 0
                && s.units.Count((u) => u.roams == "raider" && dist(s, u.x, u.y, x, y) <= 6) < 1) spawnNear(s, x, y, RAIDER_BY_AGE[a], "raider");
        }
        if (!s.dark.fallen)
        {
            if (s.turn == s.dark.arrives - 8) everyone(s, "A shadow gathers in the wild lands. In 8 turns its Citadel will rise.");
            if (s.turn >= s.dark.arrives && s.dark.city == null) raiseCitadel(s);
            var c = s.dark.city == null ? null : s.cities.FirstOrDefault((k) => k.id == s.dark.city);
            if (c != null)
            {
                if (!s.units.Any((u) => u.x == c.x && u.y == c.y)) makeUnit(s, NEUTRAL, THRALL_BY_AGE[a], c.x, c.y).fortified = 2;
                if ((s.turn - s.dark.arrives) % THRALL_EVERY == 0 && s.units.Count((u) => u.roams == "thrall") < Math.Min(4, 1 + a))
                    spawnNear(s, c.x, c.y, THRALL_BY_AGE[a], "thrall");
            }
        }
        foreach (var u in Js.Sorted(s.units.Where((k) => !string.IsNullOrEmpty(k.roams)), (p, q) => p.id - q.id)) if (s.units.Contains(u)) roam(s, u);
    }

    // ---------- spells ----------
    public static int castsAllowed(State s, int pid)
    {
        int n = 1;
        foreach (var c in s.cities) if (c.owner == pid && activeQuarter(c, "sanctum")) n++;
        if (hasGov(s, pid, "magocracy")) n++;
        if (hasWonder(s, pid, "moonwell")) n++;
        return Math.Min(4, n);
    }
    public static double spellCost(State s, int pid, string spell)
    {
        bool cheap = s.units.Any((u) => u.owner == pid && UNITS[u.type].cheapSpells);
        return cheap ? Math.Ceiling(SPELL_BY_ID[spell].cost * 0.75) : SPELL_BY_ID[spell].cost;
    }
    public static List<SpellDef> knownSpells(State s, int pid) => SPELL_BY_ID.Values.Where((d) => hasTech(s, pid, d.tech)).ToList();
    static bool inReach(State s, int pid, int x, int y)
    {
        foreach (var c in s.cities)
        {
            if (c.owner != pid) continue;
            if (dist(s, c.x, c.y, x, y) <= SPELL_RANGE) return true;
            foreach (var q in c.quarters) if (q.type == "sanctum" && !q.pillaged && dist(s, q.x, q.y, x, y) <= SPELL_RANGE) return true;
        }
        return s.units.Any((u) => u.owner == pid && UNITS[u.type].hero && dist(s, u.x, u.y, x, y) <= SPELL_RANGE);
    }
    /// Every tile this player's spells can reach.
    public static HashSet<int> reachTiles(State s, int pid)
    {
        var o = new HashSet<int>();
        void add(int x, int y) { foreach (int i in within(s, x, y, SPELL_RANGE)) o.Add(i); }
        foreach (var c in s.cities)
        {
            if (c.owner != pid) continue;
            add(c.x, c.y);
            foreach (var q in c.quarters) if (q.type == "sanctum" && !q.pillaged) add(q.x, q.y);
        }
        foreach (var u in s.units) if (u.owner == pid && UNITS[u.type].hero) add(u.x, u.y);
        return o;
    }
    /// The unit a spell would fall on at this tile, if any.
    public static Unit? spellUnit(State s, int pid, string spell, int x, int y)
    {
        var d = SPELL_BY_ID[spell];
        var here = s.units.Where((u) => u.x == x && u.y == y).ToList();
        if (d.target == "ownUnit")
        {
            var mine = here.Where((u) => u.owner == pid).ToList();
            if (spell == "mend") return Js.Sorted(mine.Where((u) => u.hp < 100), (a, b) => a.hp - b.hp).FirstOrDefault() ?? mine.FirstOrDefault();
            return mine.FirstOrDefault((u) => !isCivilian(u)) ?? mine.FirstOrDefault();
        }
        if (d.target == "enemyUnit") return cityAtI(s, idx(s, x, y)) != null ? null : here.FirstOrDefault((u) => hostile(s, u.owner, pid) && !isCivilian(u) && canSeeUnit(s, pid, u));
        if (d.target == "roamer") return here.FirstOrDefault((u) => !string.IsNullOrEmpty(u.roams) && canSeeUnit(s, pid, u));
        return null;
    }
    /// Why this player cannot cast the spell on this tile now, or null.
    public static string? castBlock(State s, int pid, string spell, int x, int y)
    {
        if (spell == null || !SPELL_BY_ID.TryGetValue(spell, out var d) || d == null) return "No such spell";
        // Number.isInteger(x), Number.isInteger(y): always true for int.
        var p = s.players[pid];
        if (!hasTech(s, pid, d.tech)) return $"Needs {TECHS[d.tech].name}";
        if (p.casts >= castsAllowed(s, pid)) return "No casts left this turn";
        double cost = spellCost(s, pid, spell);
        if (p.mana < cost) return $"Needs {Js.Str(cost)} mana";
        if (!inReach(s, pid, x, y)) return $"Out of reach: within {Js.Str(SPELL_RANGE)} tiles of your city, Sanctum or hero";
        int i = idx(s, x, y);
        if (d.target == "tile") return null;
        if (d.target == "ownCity")
        {
            var c = cityAtI(s, i);
            if (c == null || c.owner != pid) return "Choose one of your cities";
            return (c.blessedUntil ?? 0) >= s.turn ? "Already blessed" : null;
        }
        var u = spellUnit(s, pid, spell, x, y);
        if (u == null) return d.target == "ownUnit" ? "Choose one of your units" : d.target == "roamer" ? "Choose a raider or thrall you can see" : "Choose an enemy unit you can see, outside a city";
        if (spell == "mend" && u.hp >= 100) return "Already at full health";
        return null;
    }
    /// Casts a spell. The caller has checked castBlock.
    public static void castSpell(State s, int pid, string spell, int x, int y)
    {
        var p = s.players[pid];
        p.mana -= spellCost(s, pid, spell); p.casts++;
        var u = spellUnit(s, pid, spell, x, y);
        switch (spell)
        {
            case "mend": u!.hp = Math.Min(100, u!.hp + 40); break;
            case "haste": u!.moves += 2; break;
            case "farsight": markExplored(s, pid, x, y, 4); break;
            case "harvest": cityAtI(s, idx(s, x, y))!.blessedUntil = s.turn + 8; break;
            case "firebolt":
                {
                    var t = u!;
                    fought(s, pid, t.owner);
                    t.hp -= 30;
                    if (t.hp <= 0) { removeUnit(s, t); if (!string.IsNullOrEmpty(t.roams)) roamerSlain(s, pid, t.x, t.y); checkEliminated(s, t.owner); }
                    break;
                }
            case "banish": removeUnit(s, u!); roamerSlain(s, pid, u!.x, u!.y); break;
        }
    }
}
