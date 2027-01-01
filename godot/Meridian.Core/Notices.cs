// Notifications: every notice in the log has a kind (Civilization VI's notification types, and this game's own: dread, magic,
// traditions and the rest), which the screen draws with its own picture and colour and opens the right place for.
// A call may name the kind; otherwise it is read from the notice's words by the catalogue below, first match first.
using System.Text.RegularExpressions;
namespace Meridian.Core;

public static partial class Engine
{
    static Regex rx(string p) => new(p, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    /// The catalogue: a notice's words → its kind. Kinds: research, boost, tradition, government, spell, magic, dread, production,
    /// growth, city, loyalty, wonder, war, combat, threat, diplomacy, trade, citystate, era, discovery, victory, supply, disaster,
    /// unit, emergency, contact, gossip (what rivals do to each other, told to realms that see into them).
    public static readonly (string kind, Regex rx)[] NOTICE_KINDS =
    {
        ("gossip", rx("^gossip:")),
        ("victory", rx("one step from a|victory")),
        ("emergency", rx("^emergency|emergency on|emergency has been")),
        ("boost", rx("^insight:|^inspiration:")),
        ("research", rx("^researched |choose what to research|research")),
        ("tradition", rx("^tradition completed|choose a tradition")),
        ("government", rx("realm is now a|turmoil|leaves its mark|policy|government")),
        ("era", rx("new age begins|age award")),
        ("dread", rx("dread|citadel|taint|thrall|blight|omens")),
        ("spell", rx("^studied |choose a spell|mastered the school|study")),
        ("magic", rx("shaped its land|shaped their land|shaped land of|meteor|withered|swayed|blighted by|hallowed|spell|mana|can be cast again|cannot be cast")),
        ("disaster", rx("volcano|erupt|ash and fire")),
        ("wonder", rx("have raised|has raised|stands elsewhere|wonder")),
        ("emergency", rx("emergency")),
        ("research", rx("risen to the|great working|path of|new age dawns")),
        ("war", rx("declared war|declare war|surprise war|broken their pact|broke your pact|gone to war|pact-breakers")),
        ("contact", rx("^first contact")),
        ("diplomacy", rx("denounc|envoy|one turn is left|lapsed|gold a turn|gold each turn|gold paid each turn|run its course|deal is broken|offer|pact|alliance|peace|truce|refuse|have met|feared|turned hostile|turned friendly|feel strongly|think well|gift of|gifts of gold")),
        ("trade", rx("trade route|^trade with|^deal with|caravan")),
        ("citystate", rx("counts you|city-state|sends you soldiers|no longer counts")),
        ("threat", rx("enemies near|was attacked|under attack|raiders near|spotted|pillaged")),
        ("combat", rx("siege|given itself up|given back|burned to the ground|has fallen|was slain|lost to|captured|sacked|disbanded|risen again|lair destroyed|has been destroyed|were lost|was burned|burned by")),
        ("loyalty", rx("broken away|loyalty|loyal again|restless|about to break|joined your realm|has left the|has left an")),
        ("growth", rx("has grown|cannot feed|eaten its stores|no room left to grow|starv")),
        ("supply", rx("running out|is flowing again|ill-supplied|no [a-z]+ left")),
        ("production", rx("completed |needs a build order|can no longer build")),
        ("city", rx("borders of|founded|unrest|planted a forest")),
        ("discovery", rx("^ruin:|found the|revealed|discovered|have met")),
        ("unit", rx("promotion|corps|army|returned to|healed|worn out|has been healed")),
    };
    /// The kind of a notice, read from its words.
    public static string noticeKind(string text)
    {
        foreach (var (kind, r) in NOTICE_KINDS) if (r.IsMatch(text)) return kind;
        return "news";
    }

    /// First contact. Two realms meet as soon as either can see a unit of the other's (on land or at sea), a tile of its land
    /// or one of its cities, or has found one of its cities, or they are at war. Both are told at once, each once, wherever
    /// it happens: it runs after every action (moves, ships, borders growing, spells) and as each turn begins.
    public static void contactRound(State s)
    {
        int n = s.players.Count;
        var pairs = new List<(int a, int b)>();
        for (int a = 0; a < n; a++)
        {
            s.players[a].metRealms ??= new(); s.players[a].metOn ??= new();
            if (!s.players[a].alive) continue;
            for (int b = a + 1; b < n; b++)
                if (s.players[b].alive && !(s.players[a].metRealms.Contains(b) && s.players[b].metRealms.Contains(a))) pairs.Add((a, b));
        }
        if (pairs.Count == 0) return;
        // who holds each tile, and what each player in an unmet pair can see right now
        var owner = new int[s.tiles.Count];
        var cityOwner = new Dictionary<int, int>();
        foreach (var c in s.cities) cityOwner[c.id] = c.owner;
        for (int i = 0; i < s.tiles.Count; i++) owner[i] = s.tiles[i].city is int cid && cityOwner.TryGetValue(cid, out var o) ? o : NEUTRAL;
        var vis = new Dictionary<int, byte[]>();
        byte[] sight(int pid) => vis.TryGetValue(pid, out var v) ? v : vis[pid] = visibleTiles(s, pid);
        // where a sees b: a unit of b's in sight, a tile of b's land in sight, or a city of b's a has found; -1 if nowhere
        int seenAt(int a, int b)
        {
            var v = sight(a);
            foreach (var u in s.units) if (u.owner == b && u.carrier == null && v[idx(s, u.x, u.y)] != 0 && canSeeUnit(s, a, u)) return idx(s, u.x, u.y);
            var ex = s.players[a].explored;
            foreach (var c in s.cities) if (c.owner == b && ex[idx(s, c.x, c.y)] != 0) return idx(s, c.x, c.y);
            for (int i = 0; i < owner.Length; i++) if (owner[i] == b && v[i] != 0) return i;
            return -1;
        }
        foreach (var (a, b) in pairs)
        {
            int ab = seenAt(a, b), ba = ab >= 0 ? -1 : seenAt(b, a);
            if (ab < 0 && ba < 0 && !atWar(s, a, b)) continue;
            meet(s, a, b, ab >= 0 ? ab : ba);
            meet(s, b, a, ba >= 0 ? ba : ab);
        }
    }
    /// Records that pid has met o (once) and tells pid: at o's capital if pid can see it, otherwise where they met.
    static void meet(State s, int pid, int o, int at)
    {
        var p = s.players[pid];
        if (p.metRealms.Contains(o)) return;
        p.metRealms.Add(o);
        p.metOn[Js.Str(o)] = s.turn;
        var cap = s.cities.FirstOrDefault((c) => c.owner == o && c.capital);
        int? x = null, y = null;
        if (cap != null && p.explored[idx(s, cap.x, cap.y)] != 0) { x = cap.x; y = cap.y; }
        else if (at >= 0 && p.explored[at] != 0) { x = at % s.w; y = at / s.w; }
        pushLog(s, $"First contact: you have met the {RACES[s.players[o].race].name}", x, y, pid, false, "contact");
    }

    /// As a realm's turn begins, the Civilization notices this game had no word for: realms newly met, enemies at the gates,
    /// alliances drawing closer. (A city's growth, a unit fully healed, a builder worn out and resources revealed are told where they happen.)
    static void noticeRound(State s, int pid)
    {
        contactRound(s);
        var threatened = s.cities.Where((c) => c.owner == pid && s.units.Any((u) => hostile(s, u.owner, pid) && !isCivilian(u) && u.carrier == null && canSeeUnit(s, pid, u) && dist(s, u.x, u.y, c.x, c.y) <= 2)).ToList();
        pushGroup(s, pid, threatened, (n) => $"Enemies near {n}", (k, list) => $"Enemies near {k} of your cities: {list}");
        foreach (var a in s.alliances)
        {
            if ((a.a != pid && a.b != pid) || s.turn == a.since || (s.turn - a.since) % ALLIANCE_STEP != 0 || allianceLevel(s, a) > 3 || (s.turn - a.since) / ALLIANCE_STEP > 2) continue;
            pushNamed(s, pid, $"Your {ALLIANCE_KINDS[a.kind].name.ToLowerInvariant()} with ", $" has grown to level {allianceLevel(s, a)}", a.a == pid ? a.b : a.a);
        }
    }
}
