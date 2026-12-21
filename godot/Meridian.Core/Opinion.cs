// Opinion: what each realm remembers of the others, fear of the leader, gifts of gold and pacts.
namespace Meridian.Core;

public static partial class Engine
{
    /// "the Elves", "the Elves and the Orcs", "the Elves, the Orcs and the Humans".
    public static string nameList(State s, IReadOnlyList<int> ids)
    {
        var names = ids.Select((id) => $"the {raceName(s, id)}").ToList();
        return names.Count <= 1 ? string.Join("", names) : $"{string.Join(", ", names.Take(names.Count - 1))} and {names[^1]}";
    }
    static string capFirst(string t) => t.Length == 0 ? t : char.ToUpperInvariant(t[0]) + t.Substring(1);
    /// Where on the map a notice about realm `of` can point for `viewer`: its capital (or first city), once the viewer has found it.
    static City? seatSeen(State s, int viewer, int of)
    {
        if (viewer == NEUTRAL || of == NEUTRAL) return null;
        var c = s.cities.FirstOrDefault((k) => k.owner == of && k.capital) ?? s.cities.FirstOrDefault((k) => k.owner == of);
        return c != null && s.players[viewer].explored[idx(s, c.x, c.y)] != 0 ? c : null;
    }
    /// A notice to `to` about realm `about`, pointing at that realm's seat when it has been found.
    static void realmNews(State s, int to, int about, string text, bool alert = false, string? kind = null)
    {
        var c = seatSeen(s, to, about);
        pushLog(s, text, c?.x, c?.y, to, alert, kind);
    }

    /// A notice to `to` about one or several realms: `before` + "the Elves" (or "the Elves and the Orcs") + `after`, with a capital at the start.
    /// When the same notice comes again in the same turn about another realm, the names are joined into the one notice. Points at the first realm's seat when found.
    public static void pushNamed(State s, int to, string before, string after, int about, bool alert = false)
    {
        if (to == NEUTRAL) return;
        foreach (var e in s.log)
        {
            if (e.turn != s.turn || e.player != to || e.text.Length < before.Length + after.Length) continue;
            if (!e.text.StartsWith(capFirst(before), StringComparison.Ordinal) && !e.text.StartsWith(before, StringComparison.Ordinal)) continue;
            if (!e.text.EndsWith(after, StringComparison.Ordinal)) continue;
            string mid = e.text.Substring(before.Length, e.text.Length - before.Length - after.Length);
            var ids = new List<int>();
            bool ok = true;
            foreach (string part in mid.Replace(" and ", ", ").Split(", "))
            {
                var who = s.players.FirstOrDefault((p) => string.Equals($"the {raceName(s, p.id)}", part, StringComparison.OrdinalIgnoreCase) && !ids.Contains(p.id));
                if (who == null) { ok = false; break; }
                ids.Add(who.id);
            }
            if (!ok) continue;
            if (!ids.Contains(about)) ids.Add(about);
            e.text = capFirst(before + nameList(s, ids) + after);
            if (alert) e.alert = true;
            return;
        }
        var c = seatSeen(s, to, about);
        pushLog(s, capFirst(before + nameList(s, new[] { about }) + after), c?.x, c?.y, to, alert);
    }

    // ---------- memory ----------
    /// What a memory is worth now: it fades by 1 a turn.
    public static double memoryNow(State s, double n, int turn) => n > 0 ? Math.Max(0, n - (s.turn - turn)) : Math.Min(0, n + (s.turn - turn));
    /// `holder` will remember that `of` did something worth `n` to its opinion.
    public static void remember(State s, int holder, int of, string kind, double n)
    {
        if (holder == NEUTRAL || of == NEUTRAL || holder == of || n == 0 || !s.players[holder].alive || !s.players[of].alive) return;
        n = tempered(s, holder, kind, n);
        s.memories.Add(new Memory { holder = holder, of = of, kind = kind, n = n, turn = s.turn });
    }
    /// True when both are at war with the same third realm.
    public static bool commonEnemy(State s, int a, int b) => s.players.Any((t) => t.alive && t.id != a && t.id != b && atWar(s, a, t.id) && atWar(s, b, t.id));
    /// Everything that makes up what `holder` thinks of `of`, as labelled amounts.
    public static List<Line> opinionLines(State s, int holder, int of)
    {
        var lines = new List<Line>();
        if (holder == of || holder == NEUTRAL || of == NEUTRAL) return lines;
        var sums = new Dictionary<string, double>();
        foreach (var m in s.memories) if (m.holder == holder && m.of == of) sums[m.kind] = (sums.TryGetValue(m.kind, out double had) ? had : 0) + memoryNow(s, m.n, m.turn);
        foreach (var kv in MEMORY_LABEL)
        {
            double n = sums.TryGetValue(kv.Key, out double v) ? v : 0;
            if (kv.Key == "trade") n = Math.Min(OPINION_TRADE_CAP, n);
            if (kv.Key == "gift") n = Math.Min(OPINION_GIFT_CAP, n);
            if (n != 0) lines.Add(new Line(kv.Value, n));
        }
        if (commonEnemy(s, holder, of)) lines.Add(new Line(OPINION_ENEMY_LABEL, OPINION_ENEMY));
        temperLines(s, holder, of, lines);
        // neighbours who have kept the peace, with no war between them still remembered, come to trust each other
        if (!atWar(s, holder, of) && !s.memories.Any((m) => ((m.holder == holder && m.of == of) || (m.holder == of && m.of == holder)) && (m.kind == "war" || m.kind == "broke" || m.kind == "surprise")))
        {
            // a martial people tires of a long peace: it counts for less with them
            double peace = Math.Min(temperOf(s, holder) == "martial" ? TEMPER_N : OPINION_PEACE_CAP, Math.Floor(s.turn / OPINION_PEACE_TURNS));
            if (peace > 0) lines.Add(new Line(OPINION_PEACE_LABEL, peace));
        }
        if (s.feared.Contains(of)) lines.Add(new Line(OPINION_FEAR_LABEL, OPINION_FEAR));
        return lines;
    }
    /// What `holder` thinks of `of`, from -100 to 100.
    public static double opinion(State s, int holder, int of) => Math.Max(-100, Math.Min(100, opinionLines(s, holder, of).Aggregate(0.0, (n, l) => n + l.n)));
    /// -1 hostile, 1 friendly, 0 neither.
    public static int moodOf(double n) => n >= MOOD_AT ? 1 : n <= -MOOD_AT ? -1 : 0;

    // ---------- fear of the leader ----------
    /// Techs short of the last one at which a realm is counted near a Lore victory.
    public const int FEAR_LORE = 3;
    /// Players feared right now: Fame half again the next highest, or within a fifth of a victory.
    public static List<int> fearedNow(State s)
    {
        var alive = s.players.Where((p) => p.alive).ToList();
        var o = new List<int>();
        if (alive.Count < 2) return o;
        var fames = alive.Select((p) => fame(s, p.id)).ToList();
        for (int k = 0; k < alive.Count; k++)
        {
            double next = double.NegativeInfinity;
            for (int j = 0; j < alive.Count; j++) if (j != k) next = Math.Max(next, fames[j]);
            bool feared = fames[k] >= FEAR_FAME && fames[k] >= FEAR_LEAD * next;
            if (!feared)
            {
                var pr = victoryProgress(s, alive[k].id);
                feared = EARLY_VICTORIES.Any((kind) =>
                {
                    var v = pr[kind];
                    if (!v.open || (kind == "conquest" && v.have < 2)) return false;
                    return v.need - v.have <= (kind == "lore" ? FEAR_LORE : Math.Max(1, v.need / 5));
                });
            }
            if (feared) o.Add(alive[k].id);
        }
        return o;
    }

    // ---------- gifts of gold ----------
    public static string? giftGoldBlock(State s, int a, int b, int gold)
    {
        var why = rival(s, a, b); if (!string.IsNullOrEmpty(why)) return why;
        if (atWar(s, a, b)) return "You are at war with them";
        if (gold < GIFT_GOLD_PER || gold > GIFT_GOLD_MAX || gold % GIFT_GOLD_PER != 0) return $"Gifts are {GIFT_GOLD_PER} to {GIFT_GOLD_MAX} gold, in tens";
        return s.players[a].gold < gold ? $"Needs {gold} gold" : null;
    }
    /// Opinion a gift of this much gold buys, before the cap on what gifts can do.
    public static double giftOpinion(int gold) => gold / GIFT_GOLD_PER;
    /// What gifts of gold from `from` are worth to `to` now, of the most they can be worth.
    public static double giftStanding(State s, int to, int from)
    {
        double n = 0;
        foreach (var m in s.memories) if (m.holder == to && m.of == from && m.kind == "gift") n += memoryNow(s, m.n, m.turn);
        return Math.Min(OPINION_GIFT_CAP, n);
    }
    static readonly System.Text.RegularExpressions.Regex GIFT_NOTICE = new("have sent you a gift of [0-9]+ gold$|gifts of gold have reached you this turn$");
    static readonly System.Text.RegularExpressions.Regex GIFT_SENT_NOTICE = new("^You sent .* a gift of [0-9]+ gold|gifts of gold sent this turn$");
    public static void giftGold(State s, int a, int b, int gold)
    {
        s.players[a].gold -= gold; s.players[b].gold += gold;
        remember(s, b, a, "gift", giftOpinion(gold));
        var there = seatSeen(s, a, b);
        pushCounted(s, a, GIFT_SENT_NOTICE, $"You sent the {raceName(s, b)} a gift of {gold} gold", (k) => $"{k} gifts of gold sent this turn", there?.x, there?.y);
        var seat = seatSeen(s, b, a);
        pushCounted(s, b, GIFT_NOTICE, $"The {raceName(s, a)} have sent you a gift of {gold} gold", (k) => $"{k} gifts of gold have reached you this turn", seat?.x, seat?.y);
    }

    // ---------- pacts ----------
    public static Pact? pactOf(State s, int a, int b) => s.pacts.FirstOrDefault((x) => (x.a == a && x.b == b) || (x.a == b && x.b == a));
    /// The turn a pact between the two holds until, or 0.
    public static int pactUntil(State s, int a, int b) { var x = pactOf(s, a, b); return x != null && x.until > s.turn ? x.until : 0; }
    public static Offer? pactOfferFrom(State s, int from, int to) => s.pactOffers.FirstOrDefault((o) => o.from == from && o.to == to && !o.refused && o.kind == null);
    /// Why `a` cannot offer `b` a pact now, or null. The other realm must think well enough of the one who asks.
    public static string? pactBlock(State s, int a, int b)
    {
        var why = rival(s, a, b); if (!string.IsNullOrEmpty(why)) return why;
        if (atWar(s, a, b)) return "You are at war with them";
        if (pactUntil(s, a, b) != 0) return $"A pact holds until turn {pactUntil(s, a, b)}";
        if (pactOfferFrom(s, b, a) != null) return null;
        var mine = s.pactOffers.FirstOrDefault((o) => o.from == a && o.to == b && o.kind == null);
        if (mine != null) return mine.refused ? "They refused: ask again in a few turns" : "They have your offer already";
        double n = opinion(s, b, a);
        return n < PACT_AT ? $"They do not think well enough of you: a pact needs +{Js.Str(PACT_AT)} (now {Js.Str(n)})" : null;
    }
    /// Why the pact `from` has offered cannot be answered by `to`, or null.
    public static string? pactAnswerBlock(State s, int from, int to) =>
        from >= 0 && from < s.players.Count && from != to && s.players[from].alive && (pactOfferFrom(s, from, to) != null || allianceOfferFrom(s, from, to) != null) && !atWar(s, from, to) ? null : "No offer from them";
    public static void signPact(State s, int a, int b)
    {
        var old = pactOf(s, a, b);
        if (old != null) s.pacts.Remove(old);
        s.pacts.Add(new Pact { a = a, b = b, until = s.turn + PACT_TURNS });
        s.pactOffers = s.pactOffers.Where((o) => !((o.from == a && o.to == b) || (o.from == b && o.to == a))).ToList();
        pushNamed(s, a, "A pact is signed with ", $": {PACT_TURNS} turns without war", b);
        pushNamed(s, b, "A pact is signed with ", $": {PACT_TURNS} turns without war", a, true);
    }
    /// Player `a` offers `b` a pact. A computer player signs at once; a person finds the offer waiting.
    public static void offerPact(State s, int a, int b)
    {
        if (pactOfferFrom(s, b, a) != null || s.players[b].ai) { signPact(s, a, b); return; }
        s.pactOffers.Add(new Offer { from = a, to = b, turn = s.turn });
        pushNamed(s, b, "", $" offer a pact, {PACT_TURNS} turns without war: answer in Realm", a, true);
    }
    public static void answerPact(State s, int from, int to, bool accept)
    {
        var al = pactOfferFrom(s, from, to) == null ? allianceOfferFrom(s, from, to) : null;
        if (al != null)
        {
            if (accept) { formAlliance(s, to, from, al.kind!); return; }
            al.refused = true;
            pushNamed(s, from, "", " refuse your offer of an alliance", to);
            return;
        }
        if (accept) { signPact(s, to, from); return; }
        foreach (var o in s.pactOffers) if (o.from == from && o.to == to) o.refused = true;
        pushNamed(s, from, "", " refuse your offer of a pact", to);
    }
    /// Called as `a` declares war on `b`: a pact in force is broken, and remembered by `b` and by everyone who knows `a`. True when one was broken.
    static bool breakPact(State s, int a, int b)
    {
        var pact = pactOf(s, a, b);
        bool broke = pact != null && pact.until > s.turn;
        if (pact != null) s.pacts.Remove(pact);
        s.pactOffers = s.pactOffers.Where((o) => !((o.from == a && o.to == b) || (o.from == b && o.to == a))).ToList();
        if (!broke) return false;
        foreach (var o in s.players)
        {
            if (o.id == a || o.id == b || !o.alive || !hasMet(s, o.id, a)) continue;
            remember(s, o.id, a, "faith", OPINION_FAITH);
            pushNamed(s, o.id, "", " have broken a pact and gone to war: they are known now as pact-breakers", a);
        }
        remember(s, b, a, "broke", OPINION_BROKE);
        return true;
    }

    // ---------- each round ----------
    /// As the round turns: pacts run out, faded memories are dropped, the feared are named, and each realm is told whose regard for it has changed.
    public static void opinionRound(State s)
    {
        // pacts: one notice to each realm for all of its pacts that end this round
        var ended = new SortedDictionary<int, List<int>>();
        foreach (var x in s.pacts.ToList())
        {
            bool live = s.players[x.a].alive && s.players[x.b].alive;
            if (live && x.until > s.turn) continue;
            s.pacts.Remove(x);
            if (!live) continue;
            if (!ended.ContainsKey(x.a)) ended[x.a] = new List<int>();
            if (!ended.ContainsKey(x.b)) ended[x.b] = new List<int>();
            ended[x.a].Add(x.b); ended[x.b].Add(x.a);
        }
        foreach (var kv in ended) realmNews(s, kv.Key, kv.Value[0], kv.Value.Count == 1 ? $"Your pact with {nameList(s, kv.Value)} has ended" : $"Your pacts with {nameList(s, kv.Value)} have ended");
        foreach (var o in s.pactOffers) if (o.turn < s.turn - 1) o.refused = true;
        s.pactOffers = s.pactOffers.Where((o) => o.turn >= s.turn - 8 && s.players[o.from].alive && s.players[o.to].alive).ToList();
        s.memories = s.memories.Where((m) => memoryNow(s, m.n, m.turn) != 0 && s.players[m.holder].alive && s.players[m.of].alive).ToList();
        // fear of the leader
        List<int> now = fearedNow(s), was = s.feared;
        s.feared = now;
        foreach (int id in now) if (!was.Contains(id))
        {
            pushLog(s, $"Your realm is feared as the leader: every realm thinks {Js.Str(-OPINION_FEAR)} worse of you, and those who dislike you may league against you", null, null, id, true);
            foreach (var o in s.players) if (o.alive && o.id != id && hasMet(s, o.id, id)) pushNamed(s, o.id, "", " are feared as the leader: realms that dislike them may join a war on them", id);
        }
        foreach (int id in was) if (!now.Contains(id) && s.players[id].alive) pushLog(s, "Your realm is no longer feared as the leader", null, null, id);
        // regard: one notice for each way it has turned
        foreach (var p in s.players)
        {
            if (!p.alive) continue;
            while (p.mood.Count < s.players.Count) p.mood.Add(0);
            List<int> hostile = new(), friendly = new(), cooled = new();
            foreach (var o in s.players)
            {
                if (o.id == p.id || !o.alive || !hasMet(s, p.id, o.id)) continue;
                int mood = moodOf(opinion(s, o.id, p.id)), before = p.mood[o.id];
                if (mood == before) continue;
                p.mood[o.id] = mood;
                (mood < 0 ? hostile : mood > 0 ? friendly : cooled).Add(o.id);
            }
            if (hostile.Count > 0) realmNews(s, p.id, hostile[0], $"{capFirst(nameList(s, hostile))} {(hostile.Count == 1 ? "have" : "have each")} turned hostile toward you: they will be quick to war and will not trade", true);
            if (friendly.Count > 0) realmNews(s, p.id, friendly[0], $"{capFirst(nameList(s, friendly))} now think well of you: a pact can be offered");
            if (cooled.Count > 0) realmNews(s, p.id, cooled[0], $"{capFirst(nameList(s, cooled))} no longer feel strongly about you");
        }
    }
}
