// Dread: the world's fear, what feeds it, what it brings at each threshold, and each player's taint.
namespace Meridian.Core;

public static partial class Engine
{
    /// True while raiders fight under dark omens.
    public static bool omens(State s) => s.dark.band >= 1;
    /// True while thralls come twice as often.
    public static bool thrallTide(State s) => s.dark.band >= 3;
    /// True while every thrall fights in fury.
    public static bool thrallFury(State s) => s.dark.band >= 4;

    /// The living player with the most taint, or NEUTRAL when no one has any. Ties go to the earlier seat.
    public static int mostTainted(State s)
    {
        int best = NEUTRAL; double bv = 0;
        foreach (var p in s.players) if (p.alive && p.taint > bv) { bv = p.taint; best = p.id; }
        return best;
    }
    /// True for the living players with the least taint, so long as someone has more.
    public static bool leastTainted(State s, int pid)
    {
        if (pid == NEUTRAL || !s.players[pid].alive) return false;
        double min = double.PositiveInfinity, max = double.NegativeInfinity;
        foreach (var p in s.players) if (p.alive) { min = Math.Min(min, p.taint); max = Math.Max(max, p.taint); }
        return max > min && s.players[pid].taint == min;
    }

    /// Where the dark power can be pointed at on the map: its Citadel while it stands.
    static City? citadel(State s) => s.dark.city == null ? null : cityById(s, s.dark.city.Value);
    static void dreadNews(State s, string text, bool alert)
    {
        var c = citadel(s);
        foreach (var p in s.players) if (p.alive) pushLog(s, text, c?.x, c?.y, p.id, alert);
    }
    const string TAINT_NOTICE = "Your deeds feed the dread";
    /// Tells a player their taint has grown: one notice a turn, kept up to date.
    static void taintNews(State s, int pid, int? x, int? y)
    {
        var p = s.players[pid];
        string text = $"{TAINT_NOTICE}: your taint is now {Js.Str(p.taint)}. Thralls seek out the most tainted realm";
        var e = s.log.FirstOrDefault((l) => l.turn == s.turn && l.player == pid && l.text.StartsWith(TAINT_NOTICE, StringComparison.Ordinal));
        if (e != null) e.text = text; else pushLog(s, text, x, y, pid);
    }

    /// Changes the world's dread. `by` is the player whose deed it was: a rise adds as much to their taint, a fall takes as much from it.
    /// A threshold reached is announced at once; one that dread has fallen back under is announced as the round turns.
    /// Once the Citadel has been thrown down, dread stays at 0. `x`, `y`: where the deed was done, for the notice of taint.
    public static void addDread(State s, double n, int by = NEUTRAL, int? x = null, int? y = null)
    {
        if (s.dark.fallen || n == 0) return;
        if (by != NEUTRAL)
        {
            var p = s.players[by];
            double before = p.taint;
            p.taint = Math.Max(0, p.taint + n);
            if (p.taint > before && p.alive) taintNews(s, by, x, y);
        }
        s.dark.dread = Math.Max(0, Math.Min(DREAD_MAX, s.dark.dread + n));
        while (s.dark.band < DREAD_AT.Length && s.dark.dread >= DREAD_AT[s.dark.band])
        {
            var step = DREAD_STEPS[s.dark.band];
            dreadNews(s, s.dark.band == 1 && s.dark.city != null ? "Dread has reached 50 once more: the Ashen Citadel stands, and its shadow holds" : step.rises, true);
            s.dark.band++;
        }
    }
    /// As the round turns: thresholds that dread has fallen back under lose their hold. The fury of the thralls lasts until dread is under 90.
    public static void settleDread(State s)
    {
        while (s.dark.band > 0)
        {
            int k = s.dark.band - 1;
            if (s.dark.dread >= (k == 3 ? DREAD_FURY_ENDS : DREAD_AT[k])) break;
            dreadNews(s, DREAD_STEPS[k].falls, false);
            s.dark.band--;
        }
    }
    /// A soldier lost in a war between players: every third adds a point of dread, laid on whoever struck the blow.
    public static void warLoss(State s, int by, int? x = null, int? y = null)
    {
        if (s.dark.fallen) return;
        s.dark.losses++;
        if (s.dark.losses >= DREAD_LOSSES) { s.dark.losses -= DREAD_LOSSES; addDread(s, 1, by, x, y); }
    }
    /// Called when unit `t` has been destroyed by player `by` (or by NEUTRAL): city-states take note of a slain roamer,
    /// a slain thrall lowers dread, and a soldier lost between players feeds it.
    public static void unitSlain(State s, Unit t, int by)
    {
        undyingDeath(s, t);
        // the Gorrakh's spoils of battle: every foe they cut down, raiders and thralls too, teaches them and is sung of
        if (by != NEUTRAL && by != t.owner && !isCivilian(t) && ruleOf(s, by) == "restless")
        {
            double worth = Math.Max(SPOILS_MIN, Math.Round(unitDef(s, t).cost * SPOILS_SHARE));
            s.players[by].lore += worth; s.players[by].culture += worth;
        }
        if (!string.IsNullOrEmpty(t.roams))
        {
            roamerSlain(s, by, t.x, t.y);
            if (t.roams == "thrall" && by != NEUTRAL) addDread(s, -DREAD_THRALL, by);
        }
        else if (t.owner != NEUTRAL && by != NEUTRAL && by != t.owner && !isCivilian(t))
        {
            pushLog(s, $"Your {unitDef(s, t).name} was slain by {knownName(s, t.owner, by)}", t.x, t.y, t.owner, false, "combat");
            warLoss(s, by, t.x, t.y);
            s.players[t.owner].weariness += WEARY_LOSS * wearyRate(s, t.owner);
        }
    }
}
