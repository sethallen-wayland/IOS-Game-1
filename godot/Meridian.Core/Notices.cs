// Notifications: every notice in the log has a kind (Civilization VI's notification types, and this game's own: dread, magic,
// traditions, momentum and the rest), which the screen draws with its own picture and colour and opens the right place for.
// A call may name the kind; otherwise it is read from the notice's words by the catalogue below, first match first.
using System.Text.RegularExpressions;
namespace Meridian.Core;

public static partial class Engine
{
    static Regex rx(string p) => new(p, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    /// The catalogue: a notice's words → its kind. Kinds: research, boost, tradition, government, spell, magic, dread, production,
    /// growth, city, loyalty, wonder, war, combat, threat, diplomacy, trade, citystate, era, discovery, victory, supply, disaster,
    /// unit, emergency.
    public static readonly (string kind, Regex rx)[] NOTICE_KINDS =
    {
        ("victory", rx("one step from a|victory")),
        ("emergency", rx("^emergency|emergency on|emergency has been")),
        ("boost", rx("^insight:|^inspiration:")),
        ("research", rx("^researched |choose what to research|research")),
        ("tradition", rx("^tradition completed|choose a tradition")),
        ("government", rx("realm is now a|turmoil|leaves its mark|policy|government|dedicated to")),
        ("era", rx("golden age|lean age|new age begins|age award|momentum")),
        ("dread", rx("dread|citadel|taint|thrall|blight|omens")),
        ("spell", rx("^studied |choose a spell|mastered the school|study")),
        ("magic", rx("meteor|withered|swayed|blighted by|hallowed|spell|mana")),
        ("disaster", rx("volcano|erupt|ash and fire")),
        ("wonder", rx("have raised|stands elsewhere|wonder")),
        ("emergency", rx("emergency")),
        ("war", rx("declared war|declare war|surprise war|broken their pact|broke your pact|gone to war|pact-breakers")),
        ("contact", rx("^first contact")),
        ("diplomacy", rx("offer|pact|alliance|peace|truce|refuse|have met|feared|turned hostile|turned friendly|feel strongly|think well|gift of|gifts of gold")),
        ("trade", rx("trade route|^trade with|caravan")),
        ("citystate", rx("counts you|city-state|sends you soldiers|no longer counts")),
        ("threat", rx("enemies near|was attacked|under attack|raiders near|spotted|pillaged")),
        ("combat", rx("has fallen|was slain|lost to|captured|sacked|disbanded|risen again|lair destroyed|has been destroyed|were lost|was burned|burned by")),
        ("loyalty", rx("broken away|loyalty|loyal again|restless|about to break|joined your realm|has left the")),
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

    /// As a realm's turn begins, the Civilization notices this game had no word for: realms newly met, enemies at the gates,
    /// alliances drawing closer. (A city's growth, a unit fully healed, a builder worn out and resources revealed are told where they happen.)
    static void noticeRound(State s, int pid)
    {
        var p = s.players[pid];
        p.metRealms ??= new();
        foreach (var o in s.players)
        {
            if (o.id == pid || !o.alive || p.metRealms.Contains(o.id) || !hasMet(s, pid, o.id)) continue;
            p.metRealms.Add(o.id);
            p.metOn[Js.Str(o.id)] = s.turn;
            // first contact: told on its own, at their capital if it can be seen
            var cap = s.cities.FirstOrDefault((c) => c.owner == o.id && c.capital);
            bool seen = cap != null && s.players[pid].explored[idx(s, cap.x, cap.y)] == 1;
            pushLog(s, $"First contact: you have met the {RACES[o.race].name}", seen ? cap!.x : null, seen ? cap!.y : null, pid, false, "contact");
        }
        var threatened = s.cities.Where((c) => c.owner == pid && s.units.Any((u) => hostile(s, u.owner, pid) && !isCivilian(u) && u.carrier == null && canSeeUnit(s, pid, u) && dist(s, u.x, u.y, c.x, c.y) <= 2)).ToList();
        pushGroup(s, pid, threatened, (n) => $"Enemies near {n}", (k, list) => $"Enemies near {k} of your cities: {list}");
        foreach (var a in s.alliances)
        {
            if ((a.a != pid && a.b != pid) || s.turn == a.since || (s.turn - a.since) % ALLIANCE_STEP != 0 || allianceLevel(s, a) > 3 || (s.turn - a.since) / ALLIANCE_STEP > 2) continue;
            pushNamed(s, pid, $"Your {ALLIANCE_KINDS[a.kind].name.ToLowerInvariant()} with ", $" has grown to level {allianceLevel(s, a)}", a.a == pid ? a.b : a.a);
        }
    }
}
