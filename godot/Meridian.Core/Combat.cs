// Port of src/engine/combat.ts
namespace Meridian.Core;

public static partial class Engine
{
    static readonly System.Text.RegularExpressions.Regex PROMOTION_NOTICE = new("earned a promotion$|have earned promotions$");
    static readonly System.Text.RegularExpressions.Regex FLAME_LOST_NOTICE = new("lost to a wall of flame$|lost to walls of flame$");
    static readonly System.Text.RegularExpressions.Regex FLAME_BURN_NOTICE = new("burned by a wall of flame$|burned by walls of flame$");
    public static void gainXp(State s, Unit u, double n)
    {
        if (u.owner == NEUTRAL) return;
        int before = levelEarned(u);
        if (hasPolicy(s, u.owner, "veterans")) n *= 1.5;
        u.xp += u.drilled ? Math.Ceiling(n * 1.25) : Math.Ceiling(n);
        if (levelEarned(u) > before && PROMOS.ContainsKey(unitDef(s, u).cls))
            pushCounted(s, u.owner, PROMOTION_NOTICE, $"{unitDef(s, u).name} has earned a promotion", (k) => $"{k} units have earned promotions", u.x, u.y);
    }
    public static void fought(State s, params int[] owners)
    {
        foreach (int o in owners) if (o != NEUTRAL) s.players[o].foughtTurn = s.turn;
    }
    static void spendAttack(Unit u, UnitDef d)
    {
        u.attacked = true; u.fortified = 0; u.asleep = false; u.guard = false;
        u.attacksLeft--;
        // a rider schooled in hit and run may go on after a blow; anyone else's turn of moving ends with it
        if (d.ranged == 0 && promoSpecial(u, "moveAfter")) { u.moves = Math.Max(0, u.moves - 1); return; }
        if (u.attacksLeft <= 0 || d.ranged == 0) u.moves = u.attacksLeft > 0 ? Math.Max(0, u.moves - 1) : 0;
    }
    /// Puts a unit on a tile: sight, capture of enemy civilians there, and whatever the tile holds.
    public static void enter(State s, Unit u, int i)
    {
        u.x = i % s.w; u.y = i / s.w;
        u.embarked = embarksOn(s, u, unitDef(s, u), s.tiles[i]);
        if (u.owner != NEUTRAL) markExplored(s, u.owner, u.x, u.y, unitSight(s, u));
        // a ship carries its cargo along
        if (unitDef(s, u).capacity > 0) carryCargo(s, u);
        // a Flame wall burns enemy soldiers who step onto it
        if (!isCivilian(u))
        {
            var f = s.fires.FirstOrDefault((k) => k.until >= s.turn && k.tiles.Contains(i) && hostile(s, k.owner, u.owner));
            if (f != null)
            {
                u.hp -= FLAMEWALL_DAMAGE;
                fought(s, f.owner, u.owner);
                if (u.hp <= 0)
                {
                    removeUnit(s, u); unitSlain(s, u, f.owner);
                    pushCounted(s, u.owner, FLAME_LOST_NOTICE, $"{unitDef(s, u).name} was lost to a wall of flame", (k) => $"{k} units were lost to walls of flame", u.x, u.y);
                    checkEliminated(s, u.owner);
                    return;
                }
                pushCounted(s, u.owner, FLAME_BURN_NOTICE, $"{unitDef(s, u).name} was burned by a wall of flame", (k) => $"{k} units were burned by walls of flame", u.x, u.y);
            }
        }
        foreach (var o in s.units.ToList())
        {
            if (o != u && o.x == u.x && o.y == u.y && o.carrier == null && hostile(s, o.owner, u.owner) && isCivilian(o) && !isCivilian(u))
            {
                int old = o.owner;
                if (u.owner == NEUTRAL) { removeUnit(s, o); pushLog(s, $"{unitDef(s, o).name} lost to raiders", u.x, u.y, old); }
                else { o.owner = u.owner; o.moves = 0; o.dest = null; pushLog(s, $"{unitDef(s, o).name} captured", o.x, o.y, u.owner); }
                checkEliminated(s, old);
            }
        }
        arrive(s, u, i);
    }
    /// One unit attacks another. The caller has checked that the attack is legal.
    public static void fightUnit(State s, Unit u, Unit t)
    {
        var ud = unitDef(s, u);
        var pv = previewAttack(s, u, t);
        int ti = idx(s, t.x, t.y);
        fought(s, u.owner, t.owner);
        spendAttack(u, ud);
        t.hp -= pv.toDefender;
        // what the blow leaves behind: a web, a withering, fire on the ground, and a blast on those beside
        if (t.hp > 0 && ud.webs) t.webbed = true;
        if (t.hp > 0 && ud.withers) t.witheredUntil = s.turn + 1;
        if (ud.burns && isOpenLand(s.tiles[ti]) && cityAtI(s, ti) == null) s.fires.Add(new Fire { owner = u.owner, tiles = new List<int> { ti }, until = s.turn + 1 });
        if ((ud.splash ?? 0) > 0)
            foreach (var o in s.units.Where((o) => o != t && hostile(s, u.owner, o.owner) && !isCivilian(o) && o.carrier == null && dist(s, o.x, o.y, t.x, t.y) == 1).ToList())
            {
                o.hp -= ud.splash!.Value;
                if (o.hp <= 0) { removeUnit(s, o); unitSlain(s, o, u.owner); u.kills++; checkEliminated(s, o.owner); }
            }
        if (t.hp <= 0)
        {
            removeUnit(s, t);
            u.kills++;
            gainXp(s, u, 10);
            unitSlain(s, t, u.owner);
            if ((ud.killHeal ?? 0) != 0) u.hp = Math.Min(100, u.hp + ud.killHeal!.Value);
            if (!pv.ranged) { u.moved = true; enter(s, u, ti); }
            checkEliminated(s, t.owner);
        }
        else
        {
            gainXp(s, u, 5); gainXp(s, t, 3);
            u.hp -= pv.toAttacker;
            if (u.hp <= 0) { removeUnit(s, u); unitSlain(s, u, t.owner); gainXp(s, t, 5); }
        }
    }
    /// A unit attacks a city. The caller has checked that the attack is legal.
    public static void fightCity(State s, Unit u, City c)
    {
        var ud = unitDef(s, u);
        var pv = previewCityAttack(s, u, c);
        fought(s, u.owner, c.owner);
        spendAttack(u, ud);
        cityAttacked(s, c, u.owner);
        c.hitTurn = s.turn;
        c.hp = Math.Max(0, c.hp - pv.toDefender);
        c.walls = Math.Max(0, c.walls - pv.toWalls);
        gainXp(s, u, 5);
        u.hp -= pv.toAttacker;
        if (u.hp <= 0) { removeUnit(s, u); unitSlain(s, u, c.owner); return; }
        if (pv.ranged || c.hp > 0) return;
        u.moved = true;
        gainXp(s, u, 10);
        if (u.owner == NEUTRAL)
        {
            // thralls sack a city rather than hold it
            c.size = Math.Max(1, c.size - 1); c.food = 0; c.hp = 100;
            removeUnit(s, u);
            pushLog(s, $"{c.name} was sacked by thralls", c.x, c.y, c.owner, true);
        }
        else if (c.dark) citadelFalls(s, c, u);
        else captureCity(s, c, u);
    }
}
