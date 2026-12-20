// Magic: the spell tree and its study, and the casting of spells.
namespace Meridian.Core;

public static partial class Engine
{
    public const int HARVEST_TURNS = 8;
    public const int REGROWTH_TURNS = 10;
    public const int SANCTUARY_TURNS = 8;
    public const double SANCTUARY_HEAL = 20;
    public const double HALLOW_DREAD = 10;
    public const double HALLOW_TAINT = 15;
    public const int FLAMEWALL_TURNS = 5;
    public const double FLAMEWALL_DAMAGE = 20;
    public const double METEOR_DAMAGE = 40;
    public const double METEOR_SPLASH = 15;
    public const int WARCALL_TURNS = 3;
    public const double WARCALL_STRENGTH = 5;
    public const int VEIL_TURNS = 3;
    public const int SCRY_TURNS = 10;
    public const double SWAY_LOYALTY = 15;
    public const int FORESIGHT_TURNS = 10;
    public const double FORESIGHT_DEFENCE = 3;
    public const int THRALL_TURNS = 10;
    public const int BLIGHT_TURNS = 6;
    public const int DOMINION_TURNS = 5;
    public const int DOMINION_THRALLS = 3;

    // ---------- study ----------
    public static List<SpellDef> schoolSpells(string school) => SPELLS.Where((d) => d.school == school).ToList();
    /// The spell that must be studied before this one: the one before it in its school. Null for the first.
    public static SpellDef? spellBefore(string id)
    {
        var list = schoolSpells(SPELL_BY_ID[id].school);
        int k = list.FindIndex((d) => d.id == id);
        return k > 0 ? list[k - 1] : null;
    }
    public static List<SpellDef> knownSpells(State s, int pid) => SPELLS.Where((d) => s.players[pid].spells.Contains(d.id)).ToList();
    public static bool hasAffinity(State s, int pid, string id) => AFFINITY.Get(s.players[pid].race, "") == SPELL_BY_ID[id].school;
    /// Study a spell takes: by tier, a quarter less in the school the race leans to.
    public static double studyCost(State s, int pid, string id)
    {
        double b = STUDY_COST[SPELL_BY_ID[id].tier];
        return hasAffinity(s, pid, id) ? Js.Round(b * (100 - AFFINITY_CUT) / 100) : b;
    }
    /// Why this player cannot study the spell now, or null.
    public static string? studyBlock(State s, int pid, string id)
    {
        if (id == null || !SPELL_BY_ID.TryGetValue(id, out var d) || d == null) return "No such spell";
        var p = s.players[pid];
        if (p.spells.Contains(id)) return "Already studied";
        if (!hasTech(s, pid, "rites")) return $"Needs {TECHS["rites"].name}";
        string tech = TIER_TECH[d.tier];
        if (!hasTech(s, pid, tech)) return $"Tier {d.tier} needs {TECHS[tech].name}";
        var prev = spellBefore(id);
        if (prev != null && !p.spells.Contains(prev.id)) return $"Needs {prev.name} first";
        return null;
    }
    /// True when the realm has studied a spell of this tier or higher, in any school: what opens its casters.
    public static bool knowsSpellTier(State s, int pid, int tier, string? school = null) => pid != NEUTRAL && s.players[pid].spells.Any((id) => SPELL_BY_ID.TryGetValue(id, out var d) && d != null && d.tier >= tier && (school == null || d.school == school));
    /// Spells this player could start studying now.
    public static List<SpellDef> openStudies(State s, int pid) => SPELLS.Where((d) => studyBlock(s, pid, d.id) == null).ToList();
    /// Mana that comes in each turn before upkeep is paid: what counts toward study.
    public static double manaGross(State s, int pid) => income(s, pid).mana + upkeep(s, pid).mana;
    /// Study gained each turn: the realm's mana income, and never less than 1.
    public static double studyRate(double gross) => Math.Max(1, gross);
    /// Turns until this spell is learned at the present rate, counting the study already saved if it is the one being studied.
    public static int studyTurns(State s, int pid, string id)
    {
        var p = s.players[pid];
        double have = p.study == id ? p.studyPts : 0;
        return Math.Max(1, Js.CeilI((studyCost(s, pid, id) - have) / studyRate(manaGross(s, pid))));
    }
    /// Why a spell this player knows cannot be cast at all this turn (whatever the target), or null: casts, cooldown, mana, crystal.
    public static string? castReady(State s, int pid, string spell)
    {
        if (spell == null || !SPELL_BY_ID.TryGetValue(spell, out var d) || d == null) return "No such spell";
        var p = s.players[pid];
        if (!p.spells.Contains(spell)) return "Not studied yet";
        if (p.casts >= castsAllowed(s, pid)) return "No casts left this turn";
        if (p.cooldown.Get(spell, 0) > s.turn) return $"Ready again on turn {p.cooldown[spell]}";
        double cost = spellCost(s, pid, spell);
        if (p.mana < cost) return $"Needs {Js.Str(cost)} mana";
        if (p.stock["crystal"] < d.crystal) return $"Needs {d.crystal} crystal";
        return null;
    }
    static void learn(State s, int pid, string id)
    {
        var p = s.players[pid]; var d = SPELL_BY_ID[id];
        p.spells.Add(id);
        double have = p.stock["crystal"];
        string ready = d.crystal > have ? $"it needs {d.crystal} crystal to cast and you hold {(have > 0 ? Js.Str(have) : "none")}" : "it can now be cast";
        if (d.mastery)
        {
            addMomentum(s, pid, MOMENTUM_MASTERY);
            string school = SCHOOL_BY_ID[d.school].name;
            pushLog(s, $"You have mastered the school of {school}: {d.name} is yours, and {ready}", null, null, pid, true);
            foreach (var o in s.players) if (o.alive && o.id != pid && hasMet(s, o.id, pid)) pushNamed(s, o.id, "", $" have mastered the school of {school}", pid);
        }
        else pushLog(s, $"Studied {d.name}: {ready}", null, null, pid);
    }
    /// As a player's turn begins: mana income counts toward the spell being studied.
    public static void studyRound(State s, int pid, double gross)
    {
        var p = s.players[pid];
        if (!hasTech(s, pid, "rites")) return;
        if (p.study != null && (p.spells.Contains(p.study) || !SPELL_BY_ID.ContainsKey(p.study))) p.study = null;
        if (p.study != null)
        {
            p.studyPts += studyRate(gross);
            double cost = studyCost(s, pid, p.study);
            if (p.studyPts >= cost) { p.studyPts -= cost; learn(s, pid, p.study); p.study = null; }
        }
        if (p.study == null && gross > 0 && openStudies(s, pid).Count > 0) pushLog(s, "Choose a spell to study", null, null, pid);
    }
    /// Tells a player which spells a change in their crystal has closed or opened. `before` is the stock before the change.
    public static void crystalNews(State s, int pid, double before)
    {
        double now = s.players[pid].stock["crystal"];
        if (now == before || !s.players[pid].alive) return;
        var known = knownSpells(s, pid).Where((d) => d.crystal > 0).ToList();
        string names(List<SpellDef> l) => string.Join(", ", l.Select((d) => d.name));
        // one notice of each kind a turn: a later change in the same turn rewrites it to say how things now stand
        LogEntry? told(string start) => s.log.FirstOrDefault((l) => l.turn == s.turn && l.player == pid && l.text.StartsWith(start, StringComparison.Ordinal));
        void say(string start, string text) { var e = told(start); if (e != null) e.text = text; else pushLog(s, text, null, null, pid); }
        const string LOST = "Too little crystal for ", BACK = "Crystal in store: ";
        if (now < before)
        {
            if (!known.Any((d) => d.crystal <= before && d.crystal > now)) return;
            var lacking = known.Where((d) => d.crystal > now).ToList();
            say(LOST, $"{LOST}{names(lacking)}: {(lacking.Count == 1 ? "it" : "they")} cannot be cast until more comes in (you hold {(now > 0 ? Js.Str(now) : "none")})");
        }
        else
        {
            if (!known.Any((d) => d.crystal > before && d.crystal <= now)) return;
            var back = known.Where((d) => d.crystal <= now).ToList();
            say(BACK, $"{BACK}{names(back)} can be cast again");
            // what was said to be out of reach earlier this turn is put right
            var lacking = known.Where((d) => d.crystal > now).ToList();
            var old = told(LOST);
            if (old != null) { if (lacking.Count == 0) s.log.Remove(old); else old.text = $"{LOST}{names(lacking)}: {(lacking.Count == 1 ? "it" : "they")} cannot be cast until more comes in (you hold {Js.Str(now)})"; }
        }
    }

    // ---------- casting ----------
    public static int castsAllowed(State s, int pid)
    {
        int n = 1;
        foreach (var c in s.cities) if (c.owner == pid && activeQuarter(c, "sanctum")) n++;
        if (hasGov(s, pid, "magocracy") || hasGov(s, pid, "arcanum")) n++;
        if (hasWonder(s, pid, "moonwell")) n++;
        if (hasWonder(s, pid, "arcanenexus")) n++;
        if (hasStateBonus(s, pid, "seers")) n++;
        return Math.Min(4, n);
    }
    public static double spellCost(State s, int pid, string spell)
    {
        bool cheap = s.units.Any((u) => u.owner == pid && UNITS[u.type].cheapSpells);
        double k = (cheap ? 0.75 : 1) * (hasWonder(s, pid, "moonwell") ? 1 - MOONWELL_CHEAPER : 1) * (hasWonder(s, pid, "arcanenexus") ? 1 - NEXUS_CHEAPER : 1);
        return k < 1 ? Math.Ceiling(SPELL_BY_ID[spell].cost * k) : SPELL_BY_ID[spell].cost;
    }
    /// Dread a cast of this spell adds: half again as much under a Magocracy.
    public static double spellDread(State s, int pid, string spell)
    {
        double n = SPELL_BY_ID[spell].dread;
        return hasGov(s, pid, "magocracy") || hasGov(s, pid, "arcanum") ? Math.Ceiling(n * MAGOCRACY_DREAD) : n;
    }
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
    /// The tiles a player may choose for a spell: those in reach, or for Scry every rival city found. Spells cast on the realm have none: cast them at 0, 0.
    public static List<int> spellTiles(State s, int pid, string spell)
    {
        var d = SPELL_BY_ID[spell];
        if (d.target == "realm") return new List<int>();
        IEnumerable<int> from = d.target == "rivalSeen" ? s.cities.Where((c) => c.owner != pid && c.owner != NEUTRAL).Select((c) => idx(s, c.x, c.y)) : reachTiles(s, pid).OrderBy((i) => i);
        return from.Where((i) => castBlock(s, pid, spell, i % s.w, i / s.w) == null).ToList();
    }
    /// The unit a spell would fall on at this tile, if any.
    public static Unit? spellUnit(State s, int pid, string spell, int x, int y)
    {
        var d = SPELL_BY_ID[spell];
        var here = s.units.Where((u) => u.x == x && u.y == y && u.carrier == null).ToList();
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
    static City? rivalCity(State s, int pid, int i) { var c = cityAtI(s, i); return c != null && c.owner != pid && c.owner != NEUTRAL ? c : null; }
    /// What a Fireball on this tile would hit: enemy soldiers outside cities on it (25) and beside it (10).
    public static List<(Unit unit, double damage)> fireballHits(State s, int pid, int x, int y) =>
        s.units.Where((u) => hostile(s, u.owner, pid) && !isCivilian(u) && u.carrier == null && cityAtI(s, idx(s, u.x, u.y)) == null && dist(s, u.x, u.y, x, y) <= 1 && canSeeUnit(s, pid, u))
            .Select((u) => (u, dist(s, u.x, u.y, x, y) == 0 ? 25.0 : 10.0)).ToList();
    /// What a Meteor on this tile would hit: enemy soldiers outside cities, and enemy cities, on the tile (40) and beside it (15).
    public static (List<(Unit unit, double damage)> units, List<(City city, double damage)> cities) meteorHits(State s, int pid, int x, int y)
    {
        var units = new List<(Unit, double)>(); var cities = new List<(City, double)>();
        int centre = idx(s, x, y);
        var spots = new List<int> { centre }; spots.AddRange(neighbors(s, centre));
        foreach (int i in spots)
        {
            double dmg = i == centre ? METEOR_DAMAGE : METEOR_SPLASH;
            var c = cityAtI(s, i);
            if (c != null) { if (c.owner != pid && c.hp > 0 && (c.dark || (c.owner != NEUTRAL && atWar(s, pid, c.owner)))) cities.Add((c, dmg)); continue; }
            foreach (var u in s.units) if (idx(s, u.x, u.y) == i && u.carrier == null && hostile(s, u.owner, pid) && !isCivilian(u)) units.Add((u, dmg));
        }
        return (units, cities);
    }
    /// The roaming thralls a Dominion cast on this tile would take: the nearest three within 3 tiles.
    public static List<Unit> dominionThralls(State s, int x, int y)
    {
        var l = s.units.Where((u) => u.roams == "thrall" && dist(s, u.x, u.y, x, y) <= 3).ToList();
        Js.Sort(l, (a, b) => { double c = dist(s, a.x, a.y, x, y) - dist(s, b.x, b.y, x, y); return c != 0 ? c : a.id - b.id; });
        return l.Take(DOMINION_THRALLS).ToList();
    }
    /// The three tiles of a Flame wall centred on a tile: it and its neighbours east and west, where the ground is open.
    public static List<int> flameTiles(State s, int x, int y) =>
        new[] { idx(s, x, y), idx(s, x + 1, y), idx(s, x - 1, y) }.Distinct().Where((i) => isOpenLand(s.tiles[i]) && cityAtI(s, i) == null).ToList();
    /// True while a Flame wall (of this player, when one is named) burns on the tile.
    public static bool burning(State s, int i, int? pid = null) => s.fires.Any((f) => f.until >= s.turn && (pid == null || f.owner == pid) && f.tiles.Contains(i));

    /// Why this player cannot cast the spell on this tile now, or null. Spells cast on the realm ignore the tile.
    public static string? castBlock(State s, int pid, string spell, int x, int y)
    {
        var ready = castReady(s, pid, spell);
        if (ready != null) return ready;
        var d = SPELL_BY_ID[spell];
        var p = s.players[pid];
        if (d.target == "realm")
        {
            if (spell == "hallow") return s.dark.fallen ? "The dark power is gone" : s.dark.dread <= 0 && p.taint <= 0 ? "There is no dread to lift" : null;
            if (spell == "warcall") return (p.warcallUntil ?? 0) >= s.turn ? "Your units already answer the call" : null;
            return (p.foresightUntil ?? 0) >= s.turn ? "Already in force" : null;
        }
        int i = idx(s, x, y);
        var t = s.tiles[i];
        if (d.target == "rivalSeen")
        {
            var c = rivalCity(s, pid, i);
            if (c == null || p.explored[i] == 0) return "Choose a rival city you have found";
            return (p.scry != null && p.scry.TryGetValue(c.owner, out int until) ? until : 0) >= s.turn ? "Already watched" : null;
        }
        if (!inReach(s, pid, x, y)) return $"Out of reach: within {SPELL_RANGE} tiles of your city, Sanctum or hero";
        switch (d.target)
        {
            case "tile":
                if (spell == "flamewall") return !isOpenLand(t) || cityAtI(s, i) != null ? "Flame walls need open ground" : burning(s, i, pid) ? "Already burning" : null;
                if (spell == "meteor") { var hit = meteorHits(s, pid, x, y); return hit.units.Count > 0 || hit.cities.Count > 0 ? null : "Nothing of an enemy there"; }
                if (spell == "veil") return s.units.Any((u) => u.owner == pid && dist(s, u.x, u.y, x, y) <= 2 && (u.veiled ?? 0) < s.turn + VEIL_TURNS - 1) ? null : "None of your units there to veil";
                if (spell == "raisethrall") return isOpenLand(t) && cityAtI(s, i) == null && !t.lair && !t.ruin && !s.units.Any((u) => idx(s, u.x, u.y) == i) ? null : "Needs open ground with no one on it";
                if (spell == "dominion") return dominionThralls(s, x, y).Count > 0 ? null : "No thralls near that spot";
                if (spell == "fireball") return fireballHits(s, pid, x, y).Count > 0 ? null : "No enemy there";
                return null;
            case "ownCity":
            {
                var c = cityAtI(s, i);
                if (c == null || c.owner != pid) return "Choose one of your cities";
                if (spell == "sanctuary") return (c.sanctuaryUntil ?? 0) >= s.turn ? "Already a sanctuary" : null;
                if (spell == "kindle") return (c.kindledUntil ?? 0) >= s.turn ? "Its forge already burns" : null;
                if (spell == "purify") return (c.blightedUntil ?? 0) >= s.turn || cityTiles(s, c).Any((k) => s.tiles[k].feature == "blightmoor") ? null : "Nothing to purify there";
                return (c.blessedUntil ?? 0) >= s.turn ? "Already blessed" : null;
            }
            case "rivalCity":
            {
                var c = rivalCity(s, pid, i);
                if (c == null) return "Choose a rival’s city";
                if (spell == "sway") return (c.sanctuaryUntil ?? 0) >= s.turn ? "A sanctuary shields that city" : c.loyalty <= 0 ? "It has no loyalty left to lose" : null;
                return (c.blightedUntil ?? 0) >= s.turn ? "Already blighted" : null;
            }
            case "ownTile":
            {
                if (spell == "mirage") return tileOwner(s, t) == pid && isOpenLand(t) && cityAtI(s, i) == null && !s.units.Any((u) => idx(s, u.x, u.y) == i) ? null : "Choose open, empty land inside your borders";
                if (tileOwner(s, t) != pid || cityAtI(s, i) != null || !string.IsNullOrEmpty(t.quarter) || !string.IsNullOrEmpty(t.wonder) || !isOpenLand(t)) return "Choose open land inside your borders";
                if ((t.regrown ?? 0) >= s.turn) return "Already regrown";
                return t.feature == "blightmoor" || (!string.IsNullOrEmpty(t.improvement) && t.pillaged) || (string.IsNullOrEmpty(t.improvement) && string.IsNullOrEmpty(t.feature)) ? null : "Nothing to mend, heal or regrow here";
            }
            case "enemyTile":
            {
                int? o = tileOwner(s, t);
                if (o == null || o == NEUTRAL || o == pid || !atWar(s, pid, o.Value)) return "Choose land of a realm you are at war with";
                return !string.IsNullOrEmpty(t.improvement) && !t.pillaged ? null : "No improvement to ruin there";
            }
            default:
            {
                var u = spellUnit(s, pid, spell, x, y);
                if (u == null) return d.target == "ownUnit" ? "Choose one of your units" : d.target == "roamer" ? "Choose a raider or thrall you can see" : "Choose an enemy unit you can see, outside a city";
                if (spell == "mend" && u.hp >= 100) return "Already at full health";
                if (spell == "bless") return (u.blessedUntil ?? -1) >= s.turn ? "Already blessed" : isCivilian(u) ? "Choose a soldier" : null;
                if (spell == "curse") return (u.cursedUntil ?? -1) >= s.turn ? "Already cursed" : null;
                return null;
            }
        }
    }
    /// Casts a spell. The caller has checked castBlock.
    public static void castSpell(State s, int pid, string spell, int x, int y)
    {
        var p = s.players[pid]; var d = SPELL_BY_ID[spell];
        double crystal = p.stock["crystal"];
        p.mana -= spellCost(s, pid, spell); p.casts++;
        p.stock["crystal"] -= d.crystal;
        if (d.cooldown > 0) p.cooldown[spell] = s.turn + d.cooldown;
        if (d.target == "realm") { x = 0; y = 0; }
        int i = idx(s, x, y);
        x = i % s.w; y = i / s.w;
        var u = spellUnit(s, pid, spell, x, y);
        string me = RACES[p.race].name;
        void kill(Unit t) { removeUnit(s, t); unitSlain(s, t, pid); checkEliminated(s, t.owner); }
        switch (spell)
        {
            case "mend": u!.hp = Math.Min(100, u!.hp + 40); break;
            case "haste": u!.moves += 2; break;
            case "farsight": markExplored(s, pid, x, y, 4); break;
            case "harvest": cityAtI(s, i)!.blessedUntil = s.turn + HARVEST_TURNS; break;
            case "firebolt":
            {
                var t = u!;
                fought(s, pid, t.owner);
                t.hp -= 30;
                if (t.hp <= 0) kill(t);
                break;
            }
            case "banish": kill(u!); break;
            case "bless": u!.blessedUntil = s.turn + BLESS_TURNS - 1; u!.hp = Math.Min(100, u!.hp + 15); break;
            case "curse": fought(s, pid, u!.owner); u!.cursedUntil = s.turn + CURSE_TURNS; break;
            case "drain":
            {
                var t = u!;
                fought(s, pid, t.owner);
                t.hp -= 20;
                var mine = s.units.Where((o) => o.owner == pid && o.carrier == null && dist(s, o.x, o.y, t.x, t.y) <= 1 && o.hp < 100).OrderBy((o) => o.hp).FirstOrDefault();
                if (mine != null) mine.hp = Math.Min(100, mine.hp + 20);
                if (t.hp <= 0) kill(t);
                break;
            }
            case "kindle": cityAtI(s, i)!.kindledUntil = s.turn + KINDLE_TURNS - 1; break;
            case "purify":
            {
                var c = cityAtI(s, i)!;
                c.blightedUntil = null;
                foreach (int k in cityTiles(s, c)) if (s.tiles[k].feature == "blightmoor") s.tiles[k].feature = null;
                break;
            }
            case "fireball":
                foreach (var (t, dmg) in fireballHits(s, pid, x, y))
                {
                    fought(s, pid, t.owner);
                    t.hp -= dmg;
                    if (t.hp <= 0) kill(t);
                }
                break;
            case "reveal": p.revealAt = i; p.revealUntil = s.turn + REVEAL_TURNS - 1; break;
            case "mirage": { var m = makeUnit(s, pid, "mirage", x, y); m.bound = s.turn + MIRAGE_TURNS; m.moves = 0; break; }
            case "regrowth":
            {
                var t = s.tiles[i];
                if (t.feature == "blightmoor") { unblight(s, i); if (!string.IsNullOrEmpty(t.improvement)) t.pillaged = false; else t.feature = "forest"; }
                else if (!string.IsNullOrEmpty(t.improvement) && t.pillaged) t.pillaged = false; else t.feature = "forest";
                t.regrown = s.turn + REGROWTH_TURNS;
                break;
            }
            case "sanctuary": cityAtI(s, i)!.sanctuaryUntil = s.turn + SANCTUARY_TURNS; break;
            case "hallow":
            {
                addDread(s, -HALLOW_DREAD);
                p.taint = Math.Max(0, p.taint - HALLOW_TAINT);
                foreach (var o in s.players) if (o.alive && o.id != pid && hasMet(s, o.id, pid)) pushNamed(s, o.id, "", $" have hallowed the land: dread falls by {Js.Str(HALLOW_DREAD)}", pid);
                break;
            }
            case "flamewall": s.fires.Add(new Fire { owner = pid, tiles = flameTiles(s, x, y), until = s.turn + FLAMEWALL_TURNS - 1 }); break;
            case "meteor":
            {
                var hit = meteorHits(s, pid, x, y);
                foreach (var (c, dmg) in hit.cities)
                {
                    fought(s, pid, c.owner);
                    c.hp = Math.Max(0, c.hp - dmg); c.hitTurn = s.turn;
                    if (c.owner != NEUTRAL) pushLog(s, $"A meteor called by the {me} has struck {c.name}", c.x, c.y, c.owner);
                }
                foreach (var (t, dmg) in hit.units)
                {
                    fought(s, pid, t.owner);
                    t.hp -= dmg;
                    if (t.hp <= 0) kill(t);
                }
                break;
            }
            case "warcall": p.warcallUntil = s.turn + WARCALL_TURNS - 1; break;
            case "veil": foreach (var o in s.units) if (o.owner == pid && dist(s, o.x, o.y, x, y) <= 2) o.veiled = s.turn + VEIL_TURNS - 1; break;
            case "scry": (p.scry ??= new SortedDictionary<int, int>())[cityAtI(s, i)!.owner] = s.turn + SCRY_TURNS - 1; break;
            case "sway":
            {
                var c = cityAtI(s, i)!;
                double before = c.loyalty;
                addLoyalty(s, c, -SWAY_LOYALTY);
                remember(s, c.owner, pid, "sway", OPINION_SWAY);
                bool restless = before >= RESTLESS_AT && c.loyalty < RESTLESS_AT;
                pushLog(s, $"The {me} have swayed {c.name}: its loyalty falls by {Js.Str(before - c.loyalty)}{(restless ? ", and it is now restless" : "")}", c.x, c.y, c.owner, restless);
                break;
            }
            case "foresight":
            {
                p.foresightUntil = s.turn + FORESIGHT_TURNS - 1;
                foreach (var c in s.cities) if (c.owner != pid && c.owner != NEUTRAL) markExplored(s, pid, c.x, c.y, 2);
                break;
            }
            case "wither":
            {
                var t = s.tiles[i]; int o = tileOwner(s, t)!.Value;
                t.pillaged = true;
                blight(s, i);
                fought(s, pid, o);
                pushLog(s, $"A spell of the {me} has withered your {IMPROVEMENTS[t.improvement!].name.ToLowerInvariant()}", x, y, o);
                break;
            }
            case "raisethrall":
            {
                var t = makeUnit(s, pid, THRALL_BY_AGE[age(s)], x, y);
                t.bound = s.turn + THRALL_TURNS - 1;
                break;
            }
            case "blight":
            {
                var c = cityAtI(s, i)!;
                c.blightedUntil = s.turn + BLIGHT_TURNS;
                {
                    // the curse takes root in one of the city's best tiles
                    var land = cityTiles(s, c).Where((k) => k != i && isOpenLand(s.tiles[k]) && s.tiles[k].feature != "blightmoor" && string.IsNullOrEmpty(s.tiles[k].quarter)).ToList();
                    int built(int k) => string.IsNullOrEmpty(s.tiles[k].improvement) ? 0 : 1;
                    land = Js.Sorted(land, (a, b) => built(b) != built(a) ? built(b) - built(a) : a - b);
                    if (land.Count > 0) blight(s, land[0]);
                }
                remember(s, c.owner, pid, "blight", OPINION_BLIGHT);
                pushLog(s, $"{c.name} is blighted by the {me}: half its food is lost for {BLIGHT_TURNS} turns", c.x, c.y, c.owner);
                break;
            }
            case "dominion":
                foreach (var t in dominionThralls(s, x, y))
                {
                    t.owner = pid; t.roams = null;
                    t.bound = s.turn + DOMINION_TURNS - 1;
                    t.moves = unitDef(s, t).move; t.attacksLeft = 1; t.moved = false; t.attacked = false; t.fortified = 0;
                    markExplored(s, pid, t.x, t.y, unitDef(s, t).sight);
                }
                break;
        }
        double dread = spellDread(s, pid, spell);
        if (dread != 0) addDread(s, dread, pid, d.target == "realm" ? null : x, d.target == "realm" ? null : y);
        crystalNews(s, pid, crystal);
    }
}
