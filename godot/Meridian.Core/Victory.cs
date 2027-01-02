// Port of src/engine/victory.ts
// The ways to win before the last turn.
namespace Meridian.Core;

public class Progress { public int have; public int need; public bool open; }

public static partial class Engine
{
    public static readonly string[] EARLY_VICTORIES = { "conquest", "league", "lore", "dominion" };
    /// How far a player is along each victory. `open` is false while that victory cannot be won at all.
    /// Keys, in order: conquest, league, lore. (Wonders are no way to win: they give their yields and Fame, as in Civilization.)
    public static JsMap<Progress> victoryProgress(State s, int pid)
    {
        var seats = s.cities.Where((c) => c.seat != null).ToList();
        bool everyoneSeated = s.players.All((p) => !p.alive || seats.Any((c) => c.seat == p.id));
        var states = s.cities.Where((c) => c.state != null && c.owner == NEUTRAL).ToList();
        int leagueNeed = Math.Max(3, (int)Math.Ceiling(states.Count * 0.6));
        var mine = s.cities.Where((c) => c.owner == pid).ToList();
        bool done = mine.Any((c) => c.wonders != null && c.wonders.Contains(GREAT_WORK.id));
        var r = new JsMap<Progress>();
        r["conquest"] = new Progress { have = seats.Where((c) => c.owner == pid).Count(), need = seats.Count, open = everyoneSeated && seats.Count >= 2 };
        r["league"] = new Progress { have = states.Where((c) => standing(s, c, pid) == "ally").Count(), need = leagueNeed, open = states.Count >= leagueNeed };
        // Ascendancy (kept under its old key, lore): the five Circles, the land shaped, then the Great Working
        r["lore"] = new Progress { have = Math.Min(CIRCLE_MAX, s.players[pid].circle) + (shapedCount(s, pid) >= ASCEND_LAND ? 1 : 0) + (done ? 1 : 0), need = CIRCLE_MAX + 2, open = true };
        // Dominion: hold shaped land over a share of the world's land
        r["dominion"] = new Progress { have = shapedCount(s, pid), need = dominionNeed(s), open = true };
        return r;
    }
    /// Share of the world's land a realm must hold shaped for a Dominion victory.
    public const double DOMINION_SHARE = 0.077;
    /// Shaped tiles a Dominion victory needs: a share of every land tile that could be shaped.
    public static int dominionNeed(State s) => Math.Max(ASCEND_LAND + 10, (int)Math.Ceiling(DOMINION_SHARE * s.tiles.Count((t) => !isWater(t) && t.terrain != "mountain" && t.terrain != "glacier")));
    /// One step from winning (for Dominion, a tenth of the land short). Holding only your own first city does not count towards Conquest.
    public static bool nearVictory(string kind, Progress p) => p.open && p.have >= p.need - (kind == "dominion" ? Math.Max(2, p.need / 10) : 1) && !(kind == "conquest" && p.have < 2);
    /// Ends the match if this player has met a victory, and warns the others when one is a step away.
    public static void checkVictory(State s, int pid)
    {
        if (s.over || pid == NEUTRAL || !s.players[pid].alive) return;
        var pr = victoryProgress(s, pid);
        foreach (var kind in EARLY_VICTORIES)
        {
            var p = pr[kind];
            if (!p.open) continue;
            if (p.have >= p.need) { s.over = true; s.winner = pid; s.victory = kind; return; }
            string key = $"{Js.Str(pid)}:{kind}";
            if (nearVictory(kind, p) && !s.warned.Contains(key))
            {
                s.warned.Add(key);
                string name = RACES[s.players[pid].race].name;
                foreach (var o in s.players) if (o.alive && o.id != pid) pushLog(s, $"The {name} are one step from a {VICTORY_NAME[kind]} victory: {NEAR_HINT[kind]}", null, null, o.id, true);
            }
        }
    }
    /// What a rival still has to do when it is one step from each victory.
    static readonly JsMap<string> NEAR_HINT = new()
    {
        { "conquest", "one more seat of power and they win" },
        { "league", "one more allied city-state and they win" }, { "lore", "they stand in the Fifth Circle on enough shaped land, and win when their Great Working is done" },
        { "dominion", "a few more shaped tiles and the land itself is theirs" },
    };
    public static readonly JsMap<string> VICTORY_NAME = new() { { "conquest", "Conquest" }, { "wonders", "Wonder" }, { "league", "League" }, { "lore", "Ascendancy" }, { "dominion", "Dominion" }, { "fame", "Fame" }, { "last", "Conquest" } };
}
