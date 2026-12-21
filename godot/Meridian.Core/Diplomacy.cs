// Reasons for war, alliances, emergencies and what each city-state gives its ally.
namespace Meridian.Core;

public static partial class Engine
{
    // ---------- casus belli ----------
    /// Memories that give a realm cause to go to war on the one who did it, and how each is told.
    static readonly (string kind, string text)[] CAUSES = { ("broke", "they broke a pact with you"), ("took", "they took a city of yours or of your ally"), ("blight", "they blighted your land"), ("war", "they made war on you"), ("sway", "they swayed a city of yours") };
    /// Why `a` may go to war on `b` without it being a surprise, or null: a wrong still remembered, or an emergency called on `b`.
    public static string? casusBelli(State s, int a, int b)
    {
        if (a == NEUTRAL || b == NEUTRAL) return null;
        if (s.emergencies.Any((e) => e.target == b && e.until >= s.turn)) return "an emergency has been called on them";
        foreach (var (kind, text) in CAUSES)
            if (s.memories.Any((m) => m.holder == a && m.of == b && m.kind == kind && memoryNow(s, m.n, m.turn) != 0)) return text;
        // a denouncement made long enough ago (Relations.cs)
        if (denouncementOf(s, a, b) is Denouncement d && s.turn - d.turn >= DENOUNCE_CAUSE) return $"you denounced them {s.turn - d.turn} turns ago";
        return null;
    }
    /// A war with the cause a denouncement gives: every realm that knows the one who declares it thinks a little less of it, and no
    /// weariness comes of it at once.
    static void formalWar(State s, int a, int b)
    {
        foreach (var o in s.players)
        {
            if (o.id == a || o.id == b || !o.alive || !hasMet(s, o.id, a)) continue;
            remember(s, o.id, a, "formal", OPINION_FORMAL);
        }
    }
    /// A war without cause: every realm that knows the one who declares it thinks less of it, and its own people grow weary.
    static void surpriseWar(State s, int a, int b)
    {
        foreach (var o in s.players)
        {
            if (o.id == a || o.id == b || !o.alive || !hasMet(s, o.id, a)) continue;
            remember(s, o.id, a, "surprise", OPINION_SURPRISE);
        }
        s.players[a].weariness += WEARY_SURPRISE;
    }

    // ---------- alliances ----------
    public static Alliance? allianceOf(State s, int a, int b) => s.alliances.FirstOrDefault((x) => (x.a == a && x.b == b) || (x.a == b && x.b == a));
    /// An alliance grows closer with time: level 1, 2 after ALLIANCE_STEP turns, 3 after twice that.
    public static int allianceLevel(State s, Alliance x) => Math.Min(3, 1 + (s.turn - x.since) / ALLIANCE_STEP);
    /// Realms allied to `pid` in this kind, with the level of each.
    public static IEnumerable<(int other, int level)> alliesOf(State s, int pid, string kind) =>
        s.alliances.Where((x) => x.kind == kind && (x.a == pid || x.b == pid)).Select((x) => (x.a == pid ? x.b : x.a, allianceLevel(s, x)));
    public static Offer? allianceOfferFrom(State s, int from, int to) => s.pactOffers.FirstOrDefault((o) => o.from == from && o.to == to && !o.refused && o.kind != null);
    /// Why `a` cannot offer `b` an alliance of this kind: a pact must hold, and the other must think well of the one who asks.
    public static string? allianceBlock(State s, int a, int b, string kind)
    {
        var why = rival(s, a, b); if (!string.IsNullOrEmpty(why)) return why;
        if (!ALLIANCE_KINDS.ContainsKey(kind ?? "")) return "No such alliance";
        if (allianceOf(s, a, b) != null) return "You are allies already";
        if (pactUntil(s, a, b) == 0) return "An alliance needs a pact first";
        if (allianceOfferFrom(s, b, a) is Offer o && o.kind == kind) return null;
        var mine = s.pactOffers.FirstOrDefault((o) => o.from == a && o.to == b && o.kind != null);
        if (mine != null) return mine.refused ? "They refused: ask again in a few turns" : "They have your offer already";
        double n = opinion(s, b, a);
        return n < ALLIANCE_AT ? $"They do not think well enough of you: an alliance needs +{Js.Str(ALLIANCE_AT)} (now {Js.Str(n)})" : null;
    }
    public static void formAlliance(State s, int a, int b, string kind)
    {
        s.alliances.Add(new Alliance { a = a, b = b, kind = kind, since = s.turn });
        // allies keep their pact while the alliance stands
        var pact = pactOf(s, a, b); if (pact != null) pact.until = int.MaxValue / 2;
        s.pactOffers = s.pactOffers.Where((o) => !((o.from == a && o.to == b) || (o.from == b && o.to == a))).ToList();
        string name = ALLIANCE_KINDS[kind].name;
        pushNamed(s, a, $"A {name.ToLowerInvariant()} is made with ", "", b);
        pushNamed(s, b, $"A {name.ToLowerInvariant()} is made with ", "", a, true);
        gossip(s, a, b, $"the {raceName(s, a)} and the {raceName(s, b)} have made a {name.ToLowerInvariant()}");
    }
    /// `a` offers `b` an alliance: a computer player answers at once; a person finds it waiting with their pact offers.
    public static void offerAlliance(State s, int a, int b, string kind)
    {
        if (allianceOfferFrom(s, b, a) is Offer o && o.kind == kind) { formAlliance(s, a, b, kind); return; }
        if (s.players[b].ai) { formAlliance(s, a, b, kind); return; }
        s.pactOffers.Add(new Offer { from = a, to = b, turn = s.turn, kind = kind });
        pushNamed(s, b, "", $" offer a {ALLIANCE_KINDS[kind].name.ToLowerInvariant()}: answer in Realm", a, true);
    }
    /// War between allies ends their alliance (and breaks their pact).
    static void endAlliance(State s, int a, int b)
    {
        var x = allianceOf(s, a, b);
        if (x != null) s.alliances.Remove(x);
    }

    // ---------- emergencies ----------
    /// A capital taken calls an emergency on the realm that took it: for EMERGENCY_TURNS every other realm has cause for war on
    /// it, and those who join (by going to war on it) fight its units at +EMERGENCY_STRENGTH and share Fame if it loses a city.
    static void callEmergency(State s, int target, int victim)
    {
        if (target == NEUTRAL || s.emergencies.Any((e) => e.target == target && e.until >= s.turn)) return;
        s.emergencies.Add(new Emergency { target = target, victim = victim, until = s.turn + EMERGENCY_TURNS, cities = s.cities.Count((c) => c.owner == target) });
        foreach (var o in s.players)
        {
            if (o.id == target || !o.alive || !hasMet(s, o.id, target)) continue;
            remember(s, o.id, target, "emergency", OPINION_EMERGENCY);
            pushNamed(s, o.id, "Emergency: ", $" took a capital. Go to war on them within {EMERGENCY_TURNS} turns and share {Js.Str(EMERGENCY_FAME)} Fame if they lose a city", target, true);
        }
    }
    /// True when `pid` has joined an emergency on `target` (is at war with it while one stands).
    public static bool inEmergencyOn(State s, int pid, int target) => pid != NEUTRAL && target != NEUTRAL && s.emergencies.Any((e) => e.target == target && e.until >= s.turn) && atWar(s, pid, target);
    /// As the round turns: emergencies run out, and those who fought one through are rewarded if the realm lost a city.
    public static void emergencyRound(State s)
    {
        foreach (var e in s.emergencies.Where((e) => e.until < s.turn).ToList())
        {
            s.emergencies.Remove(e);
            bool lost = s.cities.Count((c) => c.owner == e.target) < e.cities || !s.players[e.target].alive;
            foreach (var o in s.players)
            {
                if (o.id == e.target || !o.alive || !hasMet(s, o.id, e.target)) continue;
                bool fought = atWar(s, o.id, e.target) || o.id == e.victim;
                if (fought && lost) { o.bonusFame += EMERGENCY_FAME; pushNamed(s, o.id, "The emergency on ", $" is over: they lost ground, and you gain {Js.Str(EMERGENCY_FAME)} Fame", e.target); }
                else pushNamed(s, o.id, "The emergency on ", " is over", e.target);
            }
        }
    }

    // ---------- city-state bonuses ----------
    /// The bonus a city-state gives its ally, by its id.
    public static string stateBonus(City c) => STATE_BONUS_LIST[c.id % STATE_BONUS_LIST.Count].id;
    /// True when `pid` is the ally of a city-state with this bonus.
    public static bool hasStateBonus(State s, int pid, string bonus) =>
        pid != NEUTRAL && s.cities.Any((c) => c.state != null && c.owner == NEUTRAL && c.state.ally == pid && c.state.bonus == bonus);
}
