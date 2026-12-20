// Race rules that act when something happens, rather than on a yield or a move: so far the Barrowed's, when a unit dies.
namespace Meridian.Core;

public static partial class Engine
{
    /// Unit `t` (already removed) has died. The Barrowed take back a third of a fallen soldier's cost as production in their
    /// nearest city; every Barrowed realm with a soldier beside the dead enemy draws a tenth of its cost as mana; and a
    /// Bonecaller beside it raises a Risen on a free tile next to where it fell (once a turn, never on the tile itself,
    /// which a victorious attacker may be about to take).
    public static void undyingDeath(State s, Unit t)
    {
        if (isCivilian(t)) return;
        var td = unitDefFor(raceOf(s, t.owner), t.type);
        // a fallen Barrowed soldier returns to the grave, and the grave gives back
        if (t.owner != NEUTRAL && ruleOf(s, t.owner) == "undying")
        {
            var home = s.cities.Where((c) => c.owner == t.owner && c.queue.Count > 0)
                .OrderBy((c) => dist(s, c.x, c.y, t.x, t.y)).ThenBy((c) => c.id).FirstOrDefault();
            if (home != null)
            {
                var item = home.queue[0]; string key = itemKey(item);
                home.progress[key] = Math.Min(itemCost(s, home, item), home.progress.Get(key, 0) + Math.Floor(td.cost * UNDYING_REFUND));
            }
        }
        int at = idx(s, t.x, t.y);
        foreach (var p in s.players)
        {
            if (!p.alive || p.id == t.owner || ruleOf(s, p.id) != "undying") continue;
            var near = s.units.Where((u) => u.owner == p.id && !isCivilian(u) && dist(s, u.x, u.y, t.x, t.y) == 1).ToList();
            if (near.Count == 0) continue;
            p.mana += Math.Floor(td.cost * UNDYING_MANA);
            var caller = near.FirstOrDefault((u) => unitDef(s, u).raises && (u.raised ?? -1) != s.turn);
            if (caller == null) continue;
            int spot = -1;
            foreach (int n in neighbors(s, at))
                if (isOpenLand(s.tiles[n]) && cityAtI(s, n) == null && !s.units.Any((u) => idx(s, u.x, u.y) == n)) { spot = n; break; }
            if (spot < 0) continue;
            caller.raised = s.turn;
            var risen = makeUnit(s, p.id, "warrior", spot % s.w, spot / s.w);
            risen.moves = 0; risen.attacksLeft = 0; risen.moved = true;
            pushLog(s, $"A {td.name} has fallen and risen again as a {unitDef(s, risen).name}", spot % s.w, spot / s.w, p.id);
        }
        // a Necromancer of any other realm beside the fallen raises it too
        foreach (var p in s.players)
        {
            if (!p.alive || p.id == t.owner || ruleOf(s, p.id) == "undying") continue;
            var caller = s.units.FirstOrDefault((u) => u.owner == p.id && dist(s, u.x, u.y, t.x, t.y) == 1 && unitDef(s, u).raises && (u.raised ?? -1) != s.turn);
            if (caller == null) continue;
            int spot = neighbors(s, at).FirstOrDefault((n) => isOpenLand(s.tiles[n]) && cityAtI(s, n) == null && !s.units.Any((u) => idx(s, u.x, u.y) == n), -1);
            if (spot < 0) continue;
            caller.raised = s.turn;
            var risen = makeUnit(s, p.id, "warrior", spot % s.w, spot / s.w);
            risen.moves = 0; risen.attacksLeft = 0; risen.moved = true;
            pushLog(s, $"A {td.name} has fallen and risen again for you", spot % s.w, spot / s.w, p.id);
        }
    }
}
