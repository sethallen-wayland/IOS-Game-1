// Biomes that act: volcanoes erupt, jungle fevers, and blightmoor spreads with dread and heals as it falls.
namespace Meridian.Core;

public static partial class Engine
{
    /// Ash falls on open land: it keeps its hills and any ore, and loses the rest.
    public static void makeAsh(Tile t)
    {
        if (!isOpenLand(t)) return;
        t.feature = "ashfield";
        if (!string.IsNullOrEmpty(t.resource) && t.resource != "iron" && t.resource != "starmetal") t.resource = null;
    }

    /// True for open land that blight can take: not a city centre, not already blighted.
    static bool blightable(State s, int i)
    {
        var t = s.tiles[i];
        return isOpenLand(t) && t.feature != "blightmoor" && cityAtI(s, i) == null;
    }
    /// Turns tile i to blightmoor, if it can be.
    public static bool blight(State s, int i)
    {
        if (!blightable(s, i)) return false;
        s.tiles[i].feature = "blightmoor";
        return true;
    }
    /// Heals blightmoor at tile i, leaving bare ground.
    public static bool unblight(State s, int i)
    {
        if (s.tiles[i].feature != "blightmoor") return false;
        s.tiles[i].feature = null;
        return true;
    }
    public static void blightAround(State s, int x, int y, int r) { foreach (int i in within(s, x, y, r)) blight(s, i); }
    public static void clearBlightAround(State s, int x, int y, int r) { foreach (int i in within(s, x, y, r)) unblight(s, i); }

    /// Spreads blightmoor by n tiles, each beside existing blightmoor or a raider lair.
    static List<int> spreadBlight(State s, int n)
    {
        var @out = new List<int>();
        for (int k = 0; k < n; k++)
        {
            var edge = new List<int>();
            for (int i = 0; i < s.tiles.Count; i++)
            {
                var t = s.tiles[i];
                if (t.feature != "blightmoor" && !t.lair) continue;
                foreach (int nb in neighbors(s, i)) if (blightable(s, nb) && !edge.Contains(nb)) edge.Add(nb);
            }
            if (edge.Count == 0) break;
            int at = edge[randInt(s, edge.Count)];
            blight(s, at); @out.Add(at);
        }
        return @out;
    }

    /// What the land itself does to a unit as its owner's turn begins: jungle fever, the touch of blightmoor. Never kills.
    public static double groundHarm(State s, Unit u)
    {
        if (u.owner == NEUTRAL || isCivilian(u)) return 0;
        var t = s.tiles[idx(s, u.x, u.y)];
        double harm = 0;
        var rule = ruleOf(s, u.owner);
        // Orcs shrug off both, the Barrowed are at home on blightmoor, and Elves and Lizardfolk in jungle
        if (rule == "restless" || rule == "undying" && t.feature == "blightmoor") return 0;
        if (t.feature == "jungle" && tileOwner(s, t) != u.owner && rule != "forest" && rule != "amphibious") harm += JUNGLE_FEVER;
        if (t.feature == "blightmoor") harm += BLIGHT_HARM;
        return Math.Min(harm, u.hp - 1);
    }

    /// The biomes' share of the world's round, run after the neutral round.
    public static void biomeRound(State s)
    {
        erupt(s);
        // thralls take strength from blightmoor
        foreach (var u in s.units) if (u.roams == "thrall" && s.tiles[idx(s, u.x, u.y)].feature == "blightmoor") u.hp = Math.Min(100, u.hp + BLIGHT_THRALL_HEAL);
        // each dread threshold reached sours two more tiles
        int band = s.dark.band;
        int seen = s.dark.blighted ?? 0;
        if (band > seen)
            for (int b = seen; b < band; b++)
            {
                var at = spreadBlight(s, 2);
                foreach (var p in s.players)
                    if (p.alive && at.Any((i) => tileOwner(s, s.tiles[i]) == p.id))
                        pushLog(s, "Blightmoor spreads into your land as dread deepens", at[0] % s.w, at[0] / s.w, p.id, true);
            }
        s.dark.blighted = band;
        // the most tainted realm rots from within
        if (!s.dark.fallen && s.turn % TAINT_BLIGHT_EVERY == 0)
        {
            int worst = NEUTRAL; double most = 0;
            foreach (var p in s.players) if (p.alive && p.taint > most) { most = p.taint; worst = p.id; }
            if (worst != NEUTRAL)
            {
                var own = new List<int>();
                for (int i = 0; i < s.tiles.Count; i++) if (tileOwner(s, s.tiles[i]) == worst && blightable(s, i)) own.Add(i);
                if (own.Count > 0)
                {
                    int i = own[randInt(s, own.Count)];
                    blight(s, i);
                    pushLog(s, "Your taint has turned your own land to blightmoor", i % s.w, i / s.w, worst, true);
                }
            }
        }
        // as dread ebbs, the land mends
        if (s.dark.fallen || s.dark.dread < BLIGHT_HEALS_BELOW)
            for (int i = 0; i < s.tiles.Count; i++) if (s.tiles[i].feature == "blightmoor") { unblight(s, i); break; }
    }

    /// Each volcano may erupt: units beside it are hurt, improvements wrecked, and the land around turns to ash.
    static void erupt(State s)
    {
        for (int i = 0; i < s.tiles.Count; i++)
        {
            if (!s.tiles[i].volcano) continue;
            if (rand(s) * ERUPTION_ODDS >= 1) continue;
            int x = i % s.w, y = i / s.w;
            var told = new List<int>();
            foreach (int n in neighbors(s, i))
            {
                var t = s.tiles[n];
                int? owner = tileOwner(s, t);
                var c = t.city == null ? null : cityById(s, t.city.Value);
                if (c?.wonders != null && c.wonders.Contains("emberthrone")) continue;
                foreach (var u in s.units)
                    // (drakes ride above the ash)
                    if (idx(s, u.x, u.y) == n && !unitDef(s, u).flying)
                    {
                        u.hp = Math.Max(1, u.hp - ERUPTION_DAMAGE);
                        if (u.owner != NEUTRAL && !told.Contains(u.owner)) told.Add(u.owner);
                    }
                if (cityAtI(s, n) != null) continue;
                if (!string.IsNullOrEmpty(t.improvement)) t.pillaged = true;
                makeAsh(t);
                if (owner != null && owner != NEUTRAL && !told.Contains(owner.Value)) told.Add(owner.Value);
            }
            foreach (int p in told) pushLog(s, "A volcano has erupted: ash and fire fall on the land around it", x, y, p, true);
        }
    }
}
