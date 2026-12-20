// Biomes that act: volcanoes erupt and jungle fevers; and blight falls on cities as dread deepens.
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

    /// A blight falls on a city: half its food is lost for BLIGHT_TURNS turns. The Barrowed are never blighted. Returns false when
    /// the city could not be (already blighted, a Barrowed city, the Citadel, a city-state's).
    public static bool blightCity(State s, City c, string why)
    {
        if (c.owner == NEUTRAL || c.dark || ruleOf(s, c.owner) == "undying" || (c.blightedUntil ?? -1) >= s.turn) return false;
        c.blightedUntil = s.turn + BLIGHT_TURNS;
        pushLog(s, $"{c.name} is blighted {why}: half its food is lost for {BLIGHT_TURNS} turns", c.x, c.y, c.owner, true, "dread");
        return true;
    }
    /// The city a dread blight takes in a realm: its largest city that can be blighted, the capital first on a tie.
    static City? blightTarget(State s, int pid) =>
        s.cities.Where((c) => c.owner == pid && !c.dark && (c.blightedUntil ?? -1) < s.turn).OrderByDescending((c) => c.size).ThenByDescending((c) => c.capital).ThenBy((c) => c.id).FirstOrDefault();

    /// What the land itself does to a unit as its owner's turn begins: jungle fever. Never kills.
    public static double groundHarm(State s, Unit u)
    {
        if (u.owner == NEUTRAL || isCivilian(u)) return 0;
        var t = s.tiles[idx(s, u.x, u.y)];
        double harm = 0;
        var rule = ruleOf(s, u.owner);
        // Orcs shrug it off, and Elves and Lizardfolk are at home in jungle
        if (rule == "restless") return 0;
        if (t.feature == "jungle" && tileOwner(s, t) != u.owner && rule != "forest" && rule != "amphibious") harm += JUNGLE_FEVER;
        return Math.Min(harm, u.hp - 1);
    }

    /// The biomes' share of the world's round, run after the neutral round.
    public static void biomeRound(State s)
    {
        erupt(s);
        // each dread threshold reached blights a city of the most tainted realm (or, with no taint anywhere, of the realm with
        // the most Fame): the dark finds the proud and the reckless first
        int band = s.dark.band;
        int seen = s.dark.blighted ?? 0;
        if (band > seen && !s.dark.fallen)
            for (int b = seen; b < band; b++)
            {
                var alive = s.players.Where((p) => p.alive && ruleOf(s, p.id) != "undying").ToList();
                if (alive.Count == 0) break;
                var worst = alive.OrderByDescending((p) => p.taint).ThenByDescending((p) => fame(s, p.id)).ThenBy((p) => p.id).First();
                var c = blightTarget(s, worst.id);
                if (c != null) blightCity(s, c, "as dread deepens");
            }
        s.dark.blighted = Math.Max(seen, band);
        // the most tainted realm rots from within
        if (!s.dark.fallen && s.turn % TAINT_BLIGHT_EVERY == 0)
        {
            int worst = NEUTRAL; double most = TAINT_BLIGHT_MIN;
            foreach (var p in s.players) if (p.alive && p.taint >= most && ruleOf(s, p.id) != "undying") { most = p.taint; worst = p.id; }
            if (worst != NEUTRAL && blightTarget(s, worst) is City c) blightCity(s, c, "by your own taint");
        }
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
