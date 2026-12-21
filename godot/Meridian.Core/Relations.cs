// Relations between realms beyond war and peace (state version 23): denouncing a rival, envoys kept at other courts and how much
// each realm can see of another (access tiers), each people's temperament and hidden trait, gossip of what rivals do to each other,
// gold paid each turn under a deal, the deal table's terms and how a realm weighs them, and what a war would cost before it is declared.
namespace Meridian.Core;

public static partial class Engine
{
    // ---------- denouncing ----------
    /// A denouncement stands this many turns, and gives cause for war on the denounced from this many turns after it was made.
    public const int DENOUNCE_TURNS = 30, DENOUNCE_CAUSE = 5;
    /// What the denounced think of the one who denounced them (fading as every memory does).
    public const double OPINION_DENOUNCED = -20;
    /// A war declared with the cause a denouncement gives: half what a surprise war costs in every realm's eyes, and no weariness.
    public const double OPINION_FORMAL = OPINION_SURPRISE / 2;

    /// The denouncement `by` has made of `of` that still stands, or null.
    public static Denouncement? denouncementOf(State s, int by, int of) => (s.denounces ?? new()).FirstOrDefault((d) => d.by == by && d.of == of && d.until > s.turn);
    /// Turns until a denouncement by `by` of `of` gives cause for war: 0 once it does, -1 when there is none.
    public static int denounceCauseIn(State s, int by, int of)
    {
        var d = denouncementOf(s, by, of);
        return d == null ? -1 : Math.Max(0, d.turn + DENOUNCE_CAUSE - s.turn);
    }
    /// Why `a` cannot denounce `b` now, or null. Denouncing is barred while a pact holds between them: a pact must run out (or be broken) first.
    public static string? denounceBlock(State s, int a, int b)
    {
        var why = rival(s, a, b); if (!string.IsNullOrEmpty(why)) return why;
        if (atWar(s, a, b)) return "You are at war with them";
        if (pactUntil(s, a, b) != 0) return $"A pact holds until turn {pactUntil(s, a, b)}: you cannot denounce them while it does";
        if (denouncementOf(s, a, b) is Denouncement d) return $"You denounced them on turn {d.turn}: it stands until turn {d.until}";
        return null;
    }
    /// `a` denounces `b` before the world: `b` thinks less of `a`, every realm that knows both (or sees into either) hears of it,
    /// and in DENOUNCE_CAUSE turns `a` has cause for war on `b`.
    public static void denounce(State s, int a, int b)
    {
        (s.denounces ??= new()).RemoveAll((d) => d.by == a && d.of == b);
        s.denounces.Add(new Denouncement { by = a, of = b, turn = s.turn, until = s.turn + DENOUNCE_TURNS });
        s.pactOffers = s.pactOffers.Where((o) => !((o.from == a && o.to == b) || (o.from == b && o.to == a))).ToList();
        remember(s, b, a, "denounced", OPINION_DENOUNCED);
        realmNews(s, a, b, $"You denounced the {raceName(s, b)} before the world: in {DENOUNCE_CAUSE} turns you will have cause for war on them", false);
        realmNews(s, b, a, $"The {raceName(s, a)} have denounced you before the world", true);
        foreach (var o in s.players)
        {
            if (o.id == a || o.id == b || !o.alive) continue;
            bool knows = (hasMet(s, o.id, a) && hasMet(s, o.id, b)) || accessTier(s, o.id, a) >= 2 || accessTier(s, o.id, b) >= 2;
            if (knows) realmNews(s, o.id, a, $"Gossip: the {raceName(s, a)} have denounced the {raceName(s, b)}", false, "gossip");
        }
    }

    // ---------- envoys and access ----------
    /// An envoy's cost in gold, by the age.
    public static double envoyCost(State s) => ENVOY_GOLD + ENVOY_AGE * age(s);
    public const double ENVOY_GOLD = 40, ENVOY_AGE = 15;
    /// What a realm thinks of one that sent it an envoy.
    public const double OPINION_ENVOY = 5;
    public static bool hasEmbassy(State s, int from, int at) => (s.embassies ?? new()).Any((e) => e.from == from && e.at == at);
    /// Why `a` cannot send an envoy to `b`, or null: they must not be at war, nor hostile to `a`, and it costs gold.
    public static string? envoyBlock(State s, int a, int b)
    {
        var why = rival(s, a, b); if (!string.IsNullOrEmpty(why)) return why;
        if (hasEmbassy(s, a, b)) return "Your envoy is at their court already";
        if (atWar(s, a, b)) return "You are at war with them";
        if (moodOf(opinion(s, b, a)) < 0) return "They are hostile to you and will not receive an envoy";
        double cost = envoyCost(s);
        return s.players[a].gold < cost ? $"Needs {Js.Str(cost)} gold" : null;
    }
    public static void sendEnvoy(State s, int a, int b)
    {
        s.players[a].gold -= envoyCost(s);
        (s.embassies ??= new()).Add(new Embassy { from = a, at = b, turn = s.turn });
        remember(s, b, a, "envoy", OPINION_ENVOY);
        realmNews(s, a, b, $"Your envoy is received at the court of the {raceName(s, b)}: you see more of their realm now");
        realmNews(s, b, a, $"The {raceName(s, a)} have sent an envoy to your court");
    }
    /// How much `a` can see of `b`: 0 not met; 1 met (who they are, war or peace, pacts, armies compared, their temperament, and
    /// their mood toward you with its total); 2 with an envoy at their court, a trade route between you or a pact (what makes up
    /// their opinion, their stocks, their capital's yields, gossip about them); 3 allied (their cities and yields, their hidden trait).
    public static int accessTier(State s, int a, int b)
    {
        if (a == b) return 3;
        if (a == NEUTRAL || b == NEUTRAL || !hasMet(s, a, b)) return 0;
        if (allianceOf(s, a, b) != null) return 3;
        if (hasEmbassy(s, a, b) || tradeLinked(s, a, b) || pactUntil(s, a, b) != 0) return 2;
        return 1;
    }
    /// War sends envoys home, both ways, and ends gold paid each turn between the two.
    static void warSeversTies(State s, int a, int b)
    {
        foreach (var e in (s.embassies ?? new()).Where((e) => (e.from == a && e.at == b) || (e.from == b && e.at == a)))
            realmNews(s, e.from, e.at, $"War: your envoy has been sent home from the court of the {raceName(s, e.at)}");
        s.embassies = (s.embassies ?? new()).Where((e) => !((e.from == a && e.at == b) || (e.from == b && e.at == a))).ToList();
        int before = (s.payments ?? new()).Count;
        s.payments = (s.payments ?? new()).Where((p) => !((p.from == a && p.to == b) || (p.from == b && p.to == a))).ToList();
        if (s.payments.Count < before) { realmNews(s, a, b, $"War ends the gold paid each turn between you and the {raceName(s, b)}"); realmNews(s, b, a, $"War ends the gold paid each turn between you and the {raceName(s, a)}"); }
    }

    // ---------- gossip ----------
    /// Rival-to-rival news: told to every other living realm that sees into either (access tier 2 or more), as gossip.
    static void gossip(State s, int a, int b, string text)
    {
        if (a == NEUTRAL || b == NEUTRAL) return;
        foreach (var o in s.players)
        {
            if (o.id == a || o.id == b || !o.alive) continue;
            if (accessTier(s, o.id, a) >= 2 || accessTier(s, o.id, b) >= 2) realmNews(s, o.id, a, "Gossip: " + text, false, "gossip");
        }
    }

    // ---------- temperaments ----------
    public class TemperDef { public string kind = ""; public string text = ""; public string trait = ""; }
    /// martial: they respect a realm at war (+TEMPER_N) and tire of a long peace (it counts for at most TEMPER_N with them).
    /// mercantile: a trade route between you warms them (+TEMPER_N).
    /// aloof: an envoy counts double with them, and a city settled by their border half again as much against you.
    public const double TEMPER_N = 5;
    public const string TEMPER_WAR_LABEL = "At war, which they respect", TEMPER_TRADE_LABEL = "Trade routes between you";
    public static readonly JsMap<TemperDef> TEMPERS = new()
    {
        ["humans"] = new() { kind = "mercantile", text = "The Ardeni prize trade: a trade route between you warms them (+5)", trait = "Will never start a war on a realm they think better than +40 of, unless it is about to win" },
        ["elves"] = new() { kind = "aloof", text = "The Sylvaren keep to themselves: an envoy counts double with them, and a city settled by their border half again as much against you", trait = "Lean toward a Monarchy; slow to anger, long to remember" },
        ["dwarves"] = new() { kind = "aloof", text = "The Durn keep to themselves: an envoy counts double with them, and a city settled by their border half again as much against you", trait = "Lean toward a Monarchy; join an emergency on a realm they dislike whenever their army can" },
        ["orcs"] = new() { kind = "martial", text = "The Gorrakh respect a realm at war (+5) and grow sullen at a long peace (it counts for at most +5 with them)", trait = "Restless: after 10 turns without a fight they go looking for one, with a smaller army than others would" },
        ["darkelves"] = new() { kind = "aloof", text = "The Nyxari keep to themselves: an envoy counts double with them, and a city settled by their border half again as much against you", trait = "Lean toward a Magocracy, and always keep 40 mana back for a spell in need" },
        ["lizardfolk"] = new() { kind = "aloof", text = "The Sszathi keep to themselves: an envoy counts double with them, and a city settled by their border half again as much against you", trait = "Will never start a war on a realm they think better than +40 of, unless it is about to win" },
        ["halflings"] = new() { kind = "mercantile", text = "The Hollin prize trade: a trade route between you warms them (+5)", trait = "Will league with others against a feared leader they dislike" },
        ["drakkull"] = new() { kind = "martial", text = "The Drakkull respect a realm at war (+5) and grow sullen at a long peace (it counts for at most +5 with them)", trait = "Lean toward a Warhost; dedicate a golden age at war to Glory" },
        ["seaelves"] = new() { kind = "mercantile", text = "The Nerethi prize trade: a trade route between you warms them (+5)", trait = "Lean toward a Monarchy; cross the sea to strike a rival about to win" },
        ["ashari"] = new() { kind = "mercantile", text = "The Ashari prize trade: a trade route between you warms them (+5)", trait = "Lean toward a Republic; their caravans reach further than anyone's" },
        ["rimeborn"] = new() { kind = "martial", text = "The Rimeborn respect a realm at war (+5) and grow sullen at a long peace (it counts for at most +5 with them)", trait = "Lean toward a Monarchy; join an emergency on a realm they dislike whenever their army can" },
        ["barrowed"] = new() { kind = "aloof", text = "The Barrowed keep to themselves: an envoy counts double with them, and a city settled by their border half again as much against you", trait = "Lean toward a Magocracy; the dead do not tire of war as the living do" },
    };
    public static string temperOf(State s, int pid) => pid == NEUTRAL ? "" : TEMPERS.TryGetValue(s.players[pid].race, out var t) ? t.kind : "";
    /// A memory as a holder of this temperament takes it: an aloof realm counts an envoy double and a settled border half again.
    static double tempered(State s, int holder, string kind, double n)
    {
        if (temperOf(s, holder) != "aloof") return n;
        return kind == "envoy" ? n * 2 : kind == "settled" ? n * 1.5 : n;
    }
    /// The opinion lines a holder's temperament adds about `of`.
    static void temperLines(State s, int holder, int of, List<Line> lines)
    {
        string t = temperOf(s, holder);
        if (t == "martial" && s.players.Any((x) => x.alive && x.id != holder && x.id != of && atWar(s, of, x.id))) lines.Add(new Line(TEMPER_WAR_LABEL, TEMPER_N));
        if (t == "mercantile" && tradeLinked(s, holder, of)) lines.Add(new Line(TEMPER_TRADE_LABEL, TEMPER_N));
    }

    // ---------- gold paid each turn ----------
    public static int paymentTurnsLeft(State s, Payment p) => Math.Max(0, p.until - s.turn);
    /// As the round turns: each payment is made, or ends: run its course, or broken because the payer cannot pay.
    static void paymentRound(State s)
    {
        foreach (var p in (s.payments ?? new()).ToList())
        {
            bool live = s.players[p.from].alive && s.players[p.to].alive && !atWar(s, p.from, p.to);
            if (!live) { s.payments.Remove(p); continue; }
            if (s.turn >= p.until)
            {
                s.payments.Remove(p);
                realmNews(s, p.from, p.to, $"Your deal with the {raceName(s, p.to)} has run its course: no more gold is paid them each turn");
                realmNews(s, p.to, p.from, $"Your deal with the {raceName(s, p.from)} has run its course: they pay no more gold each turn");
                continue;
            }
            if (s.players[p.from].gold < p.gold)
            {
                s.payments.Remove(p);
                realmNews(s, p.from, p.to, $"You could not pay the {raceName(s, p.to)} their {Js.Str(p.gold)} gold this turn: the deal is broken", true);
                realmNews(s, p.to, p.from, $"The {raceName(s, p.from)} could not pay their {Js.Str(p.gold)} gold this turn: the deal is broken", true);
                remember(s, p.to, p.from, "faith", OPINION_FAITH / 2);
                continue;
            }
            s.players[p.from].gold -= p.gold; s.players[p.to].gold += p.gold;
            if (p.until - s.turn == 1)
            {
                realmNews(s, p.from, p.to, $"One turn is left of the gold you pay the {raceName(s, p.to)} each turn");
                realmNews(s, p.to, p.from, $"One turn is left of the gold the {raceName(s, p.from)} pay you each turn");
            }
        }
    }
    /// As the round turns: denouncements run out, and pacts with one turn left are told of.
    static void ledgerRound(State s)
    {
        foreach (var d in (s.denounces ?? new()).ToList())
        {
            if (!s.players[d.by].alive || !s.players[d.of].alive) { s.denounces.Remove(d); continue; }
            if (d.until <= s.turn) { s.denounces.Remove(d); realmNews(s, d.by, d.of, $"Your denouncement of the {raceName(s, d.of)} has lapsed"); realmNews(s, d.of, d.by, $"The {raceName(s, d.by)}'s denouncement of you has lapsed"); }
            else if (d.until - s.turn == 1) realmNews(s, d.by, d.of, $"One turn is left of your denouncement of the {raceName(s, d.of)}");
        }
        foreach (var x in s.pacts)
            if (x.until - s.turn == 1 && s.players[x.a].alive && s.players[x.b].alive)
            {
                realmNews(s, x.a, x.b, $"One turn is left of your pact with the {raceName(s, x.b)}");
                realmNews(s, x.b, x.a, $"One turn is left of your pact with the {raceName(s, x.a)}");
            }
        s.embassies = (s.embassies ?? new()).Where((e) => s.players[e.from].alive && s.players[e.at].alive).ToList();
    }

    // ---------- the deal table ----------
    /// Gold paid over turns is worth this much of the same gold paid at once (it may never all come).
    public const double PER_TURN_WORTH = 0.8;
    /// How long gold each turn may run, and the most a turn.
    public static readonly int[] DEAL_TURNS = { 10, 20, 30 };
    public const double PER_TURN_MAX = 50;
    /// Gold a realm wants for each point its opinion falls short of a pact, to sign one all the same (none below 0).
    public const double PACT_PRICE = 4;
    /// What a deal looks like to the realm that would answer it. `value` is what it takes in less what it gives up (marked up without
    /// a trade route), `margin` that less any pact's price: it accepts when `ok`. `why` says why not.
    public class DealView { public bool ok; public double value; public double margin; public double gets; public double gives; public double pactPrice; public string? why; }
    static bool emptySide(DealSide d) => d.gold <= 0 && d.perTurn <= 0 && !d.goods.Values.Any((n) => n > 0) && !d.pact;
    public static bool dealEmpty(DealTerms t) => emptySide(t.give) && emptySide(t.get);
    static double sideWorth(State s, int judge, DealSide d, int turns, bool receiving)
    {
        double n = d.gold + d.perTurn * turns * PER_TURN_WORTH;
        foreach (var kv in d.goods) if (kv.Value > 0) n += goodWorth(s, judge, new Bundle { kind = kv.Key, n = kv.Value }, receiving);
        return n;
    }
    /// How computer realm `b` weighs terms `a` puts to it: the same reckoning for its answer, for the deal table's meter, and for the
    /// single trades of a lot for gold (wouldTrade), so that what the screen says it would accept is what it accepts.
    public static DealView dealEval(State s, int a, int b, DealTerms t)
    {
        var v = new DealView();
        double op = opinion(s, b, a);
        double mark = tradeLinked(s, a, b) ? 1 : NO_ROUTE_MARKUP;
        v.gets = sideWorth(s, b, t.give, t.turns, true);
        v.gives = sideWorth(s, b, t.get, t.turns, false);
        v.value = v.gets - v.gives * mark;
        bool pact = t.give.pact || t.get.pact;
        if (pact && pactUntil(s, a, b) == 0) v.pactPrice = op >= PACT_AT ? 0 : Math.Ceiling((PACT_AT - op) * PACT_PRICE);
        v.margin = v.value - v.pactPrice;
        if (dealEmpty(t)) v.why = "Nothing is on the table";
        else if (op < TRADE_OPINION) v.why = "They will not trade: they think too little of you";
        else if (pact && op < 0) v.why = "They will not sign a pact with a realm they think ill of";
        else if (v.margin < 0) v.why = "They decline those terms";
        v.ok = v.why == null;
        return v;
    }
    /// Whether the terms can change hands at all, whatever the other side thinks of them.
    public static string? dealTermsBlock(State s, int a, int b, DealTerms? t, bool answering = false)
    {
        if (t == null) return "Not a deal";
        var o = b >= 0 && b < s.players.Count ? s.players[b] : null;
        if (o == null || a == b || !o.alive) return "No such realm";
        if (!hasMet(s, a, b)) return "You have not met them";
        if (atWar(s, a, b)) return "You are at war with them";
        if (dealEmpty(t)) return "Nothing is on the table";
        if (!DEAL_TURNS.Contains(t.turns)) return "Gold each turn runs 10, 20 or 30 turns";
        foreach (var side in new[] { t.give, t.get })
        {
            if (side.gold < 0 || side.perTurn < 0 || side.gold != Math.Floor(side.gold) || side.perTurn != Math.Floor(side.perTurn) || side.gold > 5000 || side.perTurn > PER_TURN_MAX) return "Not a deal";
            foreach (var kv in side.goods) if (!STRATEGICS.Contains(kv.Key) || kv.Value < 0 || kv.Value != Math.Floor(kv.Value) || kv.Value > 200) return "Not a deal";
        }
        bool goods = t.give.goods.Values.Any((n) => n > 0) || t.get.goods.Values.Any((n) => n > 0);
        if (!answering && goods && !hasTech(s, a, "trade")) return "Needs Trade";
        if (!answering && s.players[a].dealt != null && s.players[a].dealt!.TryGetValue(b, out var dealtTurn) && dealtTurn == s.turn) return "One deal a turn with each realm";
        if ((t.give.pact || t.get.pact) && pactUntil(s, a, b) != 0) return $"A pact holds until turn {pactUntil(s, a, b)}";
        var pa = s.players[a];
        if (pa.gold < t.give.gold) return "Not enough gold";
        if (o.gold < t.get.gold) return "They have too little gold";
        foreach (var kv in t.give.goods) if (kv.Value > 0)
        {
            if (pa.stock[kv.Key] < kv.Value) return $"Not enough {RESOURCE_NAME[kv.Key].ToLowerInvariant()}";
            if (o.stock[kv.Key] + kv.Value > STOCK_CAP) return $"They have no room for more {RESOURCE_NAME[kv.Key].ToLowerInvariant()}";
        }
        foreach (var kv in t.get.goods) if (kv.Value > 0)
        {
            if (o.stock[kv.Key] < kv.Value) return $"They have too little {RESOURCE_NAME[kv.Key].ToLowerInvariant()}";
            if (pa.stock[kv.Key] + kv.Value > STOCK_CAP) return $"No room for more {RESOURCE_NAME[kv.Key].ToLowerInvariant()}";
        }
        return null;
    }
    public static string? proposeBlock(State s, int a, int b, DealTerms? t)
    {
        var why = dealTermsBlock(s, a, b, t); if (why != null) return why;
        if (!s.players[b].ai) return (s.deals ?? new List<Deal>()).Any((d) => d.from == a && d.to == b) ? "They have your offer already" : null;
        return dealEval(s, a, b, t!).why;
    }
    /// The terms balanced as the other side would have them: when they want more, gold is added to what `a` gives (at once, as far
    /// as `a` has it, then each turn); when `a` offers more than it asks, they add the gold they would give back. Null when no gold
    /// would make it a deal (they will not trade with `a`, or the table is empty).
    public static DealTerms? dealAsk(State s, int a, int b, DealTerms t)
    {
        if (dealEmpty(t) || opinion(s, b, a) < TRADE_OPINION) return null;
        var o = copyTerms(t);
        var v = dealEval(s, a, b, o);
        if (v.why == "They will not sign a pact with a realm they think ill of") return null;
        double mark = tradeLinked(s, a, b) ? 1 : NO_ROUTE_MARKUP;
        if (v.margin < 0)
        {
            double need = -v.margin;
            // their own gold coming back to them is taken off first
            double back = Math.Min(o.get.gold, Math.Ceiling(need / mark));
            o.get.gold -= back; need -= back * mark;
            double lump = Math.Min(Math.Floor(s.players[a].gold) - o.give.gold, Math.Ceiling(need / 5) * 5);
            if (lump > 0) { o.give.gold += lump; need -= lump; }
            if (need > 0)
            {
                double each = Math.Ceiling(need / (o.turns * PER_TURN_WORTH));
                if (o.give.perTurn + each > PER_TURN_MAX) return null;
                o.give.perTurn += each;
            }
        }
        else if (v.margin > 0 && v.why == null)
        {
            double spare = Math.Floor(v.margin / mark / 5) * 5;
            double can = Math.Max(0, Math.Floor(s.players[b].gold) - o.get.gold);
            o.get.gold += Math.Min(spare, Math.Floor(can / 5) * 5);
        }
        return dealEval(s, a, b, o).ok ? o : null;
    }
    public static DealTerms copyTerms(DealTerms t) => new()
    {
        turns = t.turns,
        give = new DealSide { gold = t.give.gold, perTurn = t.give.perTurn, pact = t.give.pact, goods = copyGoods(t.give.goods) },
        get = new DealSide { gold = t.get.gold, perTurn = t.get.perTurn, pact = t.get.pact, goods = copyGoods(t.get.goods) },
    };
    static JsMap<double> copyGoods(JsMap<double> g) { var m = new JsMap<double>(); foreach (var kv in g) if (kv.Value > 0) m[kv.Key] = kv.Value; return m; }
    /// One side of a deal in words: "50 gold, 5 gold a turn for 10 turns, 5 iron and a pact".
    public static string dealSideText(DealSide d, int turns)
    {
        var parts = new List<string>();
        if (d.gold > 0) parts.Add($"{Js.Str(d.gold)} gold");
        if (d.perTurn > 0) parts.Add($"{Js.Str(d.perTurn)} gold a turn for {turns} turns");
        foreach (var kv in d.goods) if (kv.Value > 0) parts.Add($"{Js.Str(kv.Value)} {RESOURCE_NAME[kv.Key].ToLowerInvariant()}");
        if (d.pact) parts.Add("a pact");
        return parts.Count == 0 ? "nothing" : parts.Count == 1 ? parts[0] : $"{string.Join(", ", parts.Take(parts.Count - 1))} and {parts[^1]}";
    }
    /// The terms of a single trade of one bundle for another.
    public static DealTerms termsOf(Bundle give, Bundle get)
    {
        var t = new DealTerms();
        void put(DealSide d, Bundle b) { if (b.kind == "gold") d.gold += b.n; else d.goods[b.kind] = d.goods.Get(b.kind, 0) + b.n; }
        put(t.give, give); put(t.get, get);
        return t;
    }
    /// Carries out a deal: gold and goods change hands, gold each turn begins (its first payment now), a pact is signed.
    static void strikeTerms(State s, int a, int b, DealTerms t)
    {
        var pa = s.players[a]; var pb = s.players[b];
        double ca = pa.stock["crystal"], cb = pb.stock["crystal"];
        pa.gold -= t.give.gold; pb.gold += t.give.gold; pb.gold -= t.get.gold; pa.gold += t.get.gold;
        foreach (var kv in t.give.goods) if (kv.Value > 0) { pa.stock[kv.Key] -= kv.Value; pb.stock[kv.Key] += kv.Value; }
        foreach (var kv in t.get.goods) if (kv.Value > 0) { pb.stock[kv.Key] -= kv.Value; pa.stock[kv.Key] += kv.Value; }
        refreshSupply(s, a); refreshSupply(s, b);
        crystalNews(s, a, ca); crystalNews(s, b, cb);
        void pay(int from, int to, double each)
        {
            if (each <= 0) return;
            (s.payments ??= new()).Add(new Payment { from = from, to = to, gold = each, since = s.turn, until = s.turn + t.turns });
            s.players[from].gold -= each; s.players[to].gold += each;
        }
        pay(a, b, t.give.perTurn); pay(b, a, t.get.perTurn);
        remember(s, a, b, "trade", OPINION_TRADE); remember(s, b, a, "trade", OPINION_TRADE);
        pushLog(s, $"Deal with the {raceName(s, b)}: gave {dealSideText(t.give, t.turns)}, received {dealSideText(t.get, t.turns)}", null, null, a);
        pushLog(s, $"Deal with the {raceName(s, a)}: gave {dealSideText(t.get, t.turns)}, received {dealSideText(t.give, t.turns)}", null, null, b);
        if ((t.give.pact || t.get.pact) && pactUntil(s, a, b) == 0) signPact(s, a, b);
    }
    /// Player `a` puts the deal table's terms to `b`. A computer player answers at once; a person finds the deal waiting.
    public static void proposeDeal(State s, int a, int b, DealTerms t)
    {
        markDealt(s, a, b);
        t = copyTerms(t);
        if (s.players[b].ai) { strikeTerms(s, a, b, t); return; }
        Bundle first(DealSide d) => d.gold > 0 ? new Bundle { kind = "gold", n = d.gold } : d.goods.Where((kv) => kv.Value > 0).Select((kv) => new Bundle { kind = kv.Key, n = kv.Value }).FirstOrDefault() ?? new Bundle { kind = "gold", n = 0 };
        (s.deals ??= new List<Deal>()).Add(new Deal { from = a, to = b, give = first(t.give), get = first(t.get), turn = s.turn, terms = t });
        pushLog(s, $"The {raceName(s, a)} offer {dealSideText(t.give, t.turns)} for {dealSideText(t.get, t.turns)}: answer in Realm", null, null, b, true);
    }

    // ---------- what a war would cost ----------
    public class WarCostLine { public int realm; public double n; public string why = ""; }
    /// What declaring war on `b` would bring `a`, told before it is declared: the cause (or none: a surprise), how each realm that
    /// knows `a` would think of it, the weariness, the pact and alliance it breaks, the target's allies, city-states and trade cut.
    public class WarForecast
    {
        public string? cause;
        /// wrong | emergency | denounce, or null for a surprise war.
        public string? causeKind;
        public List<WarCostLine> opinion = new();
        public double weariness;
        public double wearyPerTurn;
        public bool breaksPact;
        public string? allianceEnds;
        public List<(int realm, string kind)> theirAllies = new();
        public List<int> theirCityStates = new();
        public int routesCut;
        public int paymentsEnd;
        public bool embassyCloses;
        public double armyMine, armyTheirs;
    }
    /// Which kind of cause `a` has for war on `b`: an emergency, a wrong still remembered, a denouncement old enough, or none.
    public static string? causeKind(State s, int a, int b)
    {
        if (a == NEUTRAL || b == NEUTRAL) return null;
        if (s.emergencies.Any((e) => e.target == b && e.until >= s.turn)) return "emergency";
        foreach (var (kind, _) in CAUSES)
            if (s.memories.Any((m) => m.holder == a && m.of == b && m.kind == kind && memoryNow(s, m.n, m.turn) != 0)) return "wrong";
        return denounceCauseIn(s, a, b) == 0 ? "denounce" : null;
    }
    public static WarForecast warForecast(State s, int a, int b)
    {
        var f = new WarForecast { cause = casusBelli(s, a, b), causeKind = causeKind(s, a, b) };
        bool broke = pactUntil(s, a, b) != 0;
        f.breaksPact = broke;
        f.allianceEnds = allianceOf(s, a, b)?.kind;
        foreach (var o in s.players)
        {
            if (o.id == a || !o.alive || !hasMet(s, o.id, a)) continue;
            double n = 0; var why = new List<string>();
            if (o.id == b) { n += OPINION_WAR; why.Add("war on them"); if (broke) { n += OPINION_BROKE; why.Add("a broken pact"); } }
            else
            {
                if (f.causeKind == null) { n += OPINION_SURPRISE; why.Add("a surprise war"); }
                else if (f.causeKind == "denounce") { n += OPINION_FORMAL; why.Add("a war after denouncing"); }
                if (broke) { n += OPINION_FAITH; why.Add("a broken pact"); }
                if (temperOf(s, o.id) == "martial" && !s.players.Any((x) => x.alive && x.id != o.id && x.id != a && atWar(s, a, x.id))) { n += TEMPER_N; why.Add("they respect a realm at war"); }
            }
            f.opinion.Add(new WarCostLine { realm = o.id, n = n, why = why.Count == 0 ? "no change" : string.Join(", ", why) });
        }
        f.weariness = f.causeKind == null ? WEARY_SURPRISE : 0;
        f.wearyPerTurn = WEARY_DECLARED;
        foreach (var x in s.alliances) if ((x.a == b || x.b == b) && x.a != a && x.b != a) f.theirAllies.Add((x.a == b ? x.b : x.a, x.kind));
        f.theirCityStates = cityStates(s).Where((c) => c.state!.ally == b && c.state.met.Contains(a)).Select((c) => c.id).ToList();
        f.routesCut = s.routes.Count((r) => (r.owner == a && r.toOwner == b) || (r.owner == b && r.toOwner == a));
        f.paymentsEnd = (s.payments ?? new()).Count((p) => (p.from == a && p.to == b) || (p.from == b && p.to == a));
        f.embassyCloses = hasEmbassy(s, a, b) || hasEmbassy(s, b, a);
        f.armyMine = armyStrength(s, a); f.armyTheirs = armyStrength(s, b);
        return f;
    }

    // ---------- the ledger ----------
    /// One standing agreement or grievance of `pid`'s: kind pact | alliance | denounced | denouncedBy | envoy | envoyHere | pays | paid,
    /// with the other realm, how many turns it has left (null: as long as it stands), and a line to show.
    public class LedgerEntry { public string kind = ""; public int other; public int? turnsLeft; public string text = ""; public double gold; }
    public static List<LedgerEntry> ledger(State s, int pid)
    {
        var o = new List<LedgerEntry>();
        string nm(int id) => raceName(s, id);
        foreach (var x in s.pacts) if ((x.a == pid || x.b == pid) && x.until > s.turn)
        {
            int other = x.a == pid ? x.b : x.a; bool allied = allianceOf(s, pid, other) != null;
            if (!allied) o.Add(new LedgerEntry { kind = "pact", other = other, turnsLeft = x.until - s.turn, text = $"Pact with the {nm(other)}" });
        }
        foreach (var x in s.alliances) if (x.a == pid || x.b == pid)
        {
            int other = x.a == pid ? x.b : x.a;
            o.Add(new LedgerEntry { kind = "alliance", other = other, text = $"{ALLIANCE_KINDS[x.kind].name} with the {nm(other)}, level {allianceLevel(s, x)}" });
        }
        foreach (var d in s.denounces ?? new()) if (d.until > s.turn)
        {
            if (d.by == pid) o.Add(new LedgerEntry { kind = "denounced", other = d.of, turnsLeft = d.until - s.turn, text = $"You denounced the {nm(d.of)}" + (denounceCauseIn(s, pid, d.of) > 0 ? $": cause for war in {denounceCauseIn(s, pid, d.of)} turns" : ": you have cause for war") });
            else if (d.of == pid) o.Add(new LedgerEntry { kind = "denouncedBy", other = d.by, turnsLeft = d.until - s.turn, text = $"The {nm(d.by)} denounced you" });
        }
        foreach (var e in s.embassies ?? new())
        {
            if (e.from == pid) o.Add(new LedgerEntry { kind = "envoy", other = e.at, text = $"Your envoy at the court of the {nm(e.at)}" });
            else if (e.at == pid) o.Add(new LedgerEntry { kind = "envoyHere", other = e.from, text = $"An envoy of the {nm(e.from)} at your court" });
        }
        foreach (var p in s.payments ?? new())
        {
            if (p.from == pid) o.Add(new LedgerEntry { kind = "pays", other = p.to, turnsLeft = paymentTurnsLeft(s, p), gold = p.gold, text = $"You pay the {nm(p.to)} {Js.Str(p.gold)} gold a turn" });
            else if (p.to == pid) o.Add(new LedgerEntry { kind = "paid", other = p.from, turnsLeft = paymentTurnsLeft(s, p), gold = p.gold, text = $"The {nm(p.from)} pay you {Js.Str(p.gold)} gold a turn" });
        }
        return o;
    }
}
