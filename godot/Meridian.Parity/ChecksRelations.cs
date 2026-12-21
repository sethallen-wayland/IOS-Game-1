// Rule checks for relations (state version 23): denouncing and the cause for war it gives, what a war costs with and without
// cause, envoys and how much each realm sees of another, gossip, gold paid each turn, the deal table's reckoning, the ledger,
// temperaments, older saves, and computer players using all of it in a played match.
using Meridian.Core;
using static Meridian.Core.Engine;

public static partial class Checks
{
    static void Relations()
    {
        Test("denounce: public, the denounced think less of you, barred under a pact, and cause for war after exactly 5 turns", () =>
        {
            var s = Met(); // Ardeni 0, Sylvaren 1, Gorrakh 2, all met
            s.pacts.Add(new Pact { a = 0, b = 2, until = s.turn + 10 });
            True(canDo(s, new Act { type = "denounce", player = 2 })!.StartsWith("A pact holds"), "not while a pact holds");
            s.pacts.Clear();
            int t0 = s.turn;
            applyAction(s, new Act { type = "denounce", player = 2 });
            Eq(LineOf(opinionLines(s, 2, 0), "Denounced them"), OPINION_DENOUNCED, "the denounced remember it");
            True(Log1(s, 2, "^The Ardeni have denounced you").alert, "and are alerted");
            Eq(Log1(s, 1, "^Gossip: the Ardeni have denounced the Gorrakh$").kind, "gossip", "a realm that knows both hears it");
            Eq(canDo(s, new Act { type = "denounce", player = 2 }), $"You denounced them on turn {t0}: it stands until turn {t0 + DENOUNCE_TURNS}", "once at a time");
            for (int k = 1; k < DENOUNCE_CAUSE; k++)
            {
                s.turn = t0 + k;
                True(casusBelli(s, 0, 2) == null && causeKind(s, 0, 2) == null && denounceCauseIn(s, 0, 2) == DENOUNCE_CAUSE - k, $"no cause yet on its turn {k}");
            }
            s.turn = t0 + DENOUNCE_CAUSE;
            Eq((causeKind(s, 0, 2), casusBelli(s, 0, 2)), ("denounce", (string?)"you denounced them 5 turns ago"), "cause on the fifth turn");
            Eq(causeKind(s, 2, 0), (string?)null, "one-sided: the denounced gain no cause");
            s.turn = t0 + DENOUNCE_TURNS - 1; realmRound(s);
            Log1(s, 0, "^One turn is left of your denouncement of the Gorrakh$");
            s.turn = t0 + DENOUNCE_TURNS; realmRound(s);
            True(denouncementOf(s, 0, 2) == null && causeKind(s, 0, 2) == null, "it lapses after 30 turns");
            Log1(s, 0, "^Your denouncement of the Gorrakh has lapsed$");
        });
        Test("war: a surprise costs the full penalty and weariness, a wrong remembered nothing, a denouncement half and no weariness; the forecast says so", () =>
        {
            // the Sylvaren (aloof: no feeling about war itself) watch the Ardeni go to war on the Gorrakh, three ways
            (double seen, double weary, WarForecast f) go(Action<State> set)
            {
                var s = Met(); set(s);
                var f = warForecast(s, 0, 2);
                double before = s.players[0].weariness;
                applyAction(s, new Act { type = "declareWar", player = 2 });
                double seen = opinionLines(s, 1, 0).Where((l) => l.label != OPINION_PEACE_LABEL).Sum((l) => l.n);
                var line = f.opinion.First((x) => x.realm == 1);
                Eq(line.n, seen, "the forecast foretold the witness");
                Eq(f.opinion.First((x) => x.realm == 2).n, LineOf(opinionLines(s, 2, 0), "Declared war") ?? 0, "and the target");
                return (seen, s.players[0].weariness - before, f);
            }
            var surprise = go((s) => { });
            Eq((surprise.seen, surprise.weary, surprise.f.causeKind), (OPINION_SURPRISE, WEARY_SURPRISE, (string?)null), "a surprise war");
            var wrong = go((s) => Recall(s, 0, 2, "took", OPINION_TOOK));
            Eq((wrong.seen, wrong.weary, wrong.f.causeKind), (0.0, 0.0, (string?)"wrong"), "with cause: a wrong remembered");
            var formal = go((s) => { applyAction(s, new Act { type = "denounce", player = 2 }); s.turn += DENOUNCE_CAUSE; });
            Eq((formal.seen, formal.weary, formal.f.causeKind), (OPINION_SURPRISE / 2, 0.0, (string?)"denounce"), "after denouncing: half, and no weariness");
            True(Math.Abs(OPINION_FORMAL) < Math.Abs(OPINION_SURPRISE) && OPINION_FORMAL < 0, "less than a surprise, more than a wrong");
        });
        Test("war forecast: pacts broken, alliances ended, the target's allies, their city-states, routes and envoys", () =>
        {
            var s = Met("humans", "elves", "orcs", "dwarves"); C(s, 3, 10, 18);
            foreach (var p in s.players) for (int i = 0; i < p.explored.Count; i++) p.explored[i] = 1;
            s.pacts.Add(new Pact { a = 0, b = 1, until = s.turn + 10 });
            s.alliances.Add(new Alliance { a = 1, b = 3, kind = "military", since = s.turn });
            s.embassies.Add(new Embassy { from = 0, at = 1, turn = s.turn });
            var f = warForecast(s, 0, 1);
            True(f.breaksPact && f.allianceEnds == null, "a pact broken");
            True(f.theirAllies.Count == 1 && f.theirAllies[0] == (3, "military"), "the Durn stand with them");
            True(f.embassyCloses, "your envoy comes home");
            Eq(f.opinion.First((x) => x.realm == 1).n, OPINION_WAR + OPINION_BROKE, "the target: war and a broken pact");
            applyAction(s, new Act { type = "declareWar", player = 1 });
            True(!hasEmbassy(s, 0, 1), "war sends the envoy home");
            Eq(accessTier(s, 0, 1), 1, "and only meeting is left");
        });
        Test("access: met 1; an envoy, a trade route or a pact 2; an alliance 3; and the view shows only what the tier allows", () =>
        {
            var s = Met(); s.players[0].gold = 500;
            var u = World(new[] { "humans", "elves" }, 30, 24, true); C(u, 0, 5, 5); C(u, 1, 20, 15);
            Eq(accessTier(u, 0, 1), 0, "not met");
            Eq(accessTier(s, 0, 1), 1, "met");
            Recall(s, 1, 0, "trade", 5);
            var v = rivalView(s, 0, 1);
            Eq((v.lines.Count, v.opinion, v.mood, v.stocks == null, v.trait == null, v.temper.Contains("Sylvaren")), (0, 5.0, "warm", true, true, true), "tier 1: total, mood and temperament only");
            double gold = s.players[0].gold;
            applyAction(s, new Act { type = "envoy", player = 1 });
            Eq(s.players[0].gold, gold - envoyCost(s), "an envoy costs gold");
            Eq(accessTier(s, 0, 1), 2, "an envoy at their court");
            Eq(accessTier(s, 1, 0), 1, "one way only");
            Eq(LineOf(opinionLines(s, 1, 0), "Sent an envoy"), OPINION_ENVOY * 2, "the aloof Sylvaren count it double");
            v = rivalView(s, 0, 1);
            True(v.lines.Count > 0 && v.stocks != null && v.capitalYields != null && v.cities == null && v.trait == null, "tier 2: lines, stocks, the capital");
            Eq(canDo(s, new Act { type = "envoy", player = 1 }), "Your envoy is at their court already", "one envoy");
            Recall(s, 2, 0, "war", -40);
            Eq(canDo(s, new Act { type = "envoy", player = 2 }), "They are hostile to you and will not receive an envoy", "not to the hostile");
            s.pacts.Add(new Pact { a = 0, b = 2, until = s.turn + 10 });
            Eq(accessTier(s, 0, 2), 2, "a pact");
            s.alliances.Add(new Alliance { a = 0, b = 1, kind = "trade", since = s.turn });
            v = rivalView(s, 0, 1);
            True(accessTier(s, 0, 1) == 3 && v.cities != null && v.realmYields != null && v.trait != null, "tier 3: cities, yields and the hidden trait");
            var t = Met(); var a = cityById(t, t.cities.First((c) => c.owner == 0).id)!; var b = t.cities.First((c) => c.owner == 2);
            openRoute(t, 0, a, b);
            Eq(accessTier(t, 0, 2), 2, "a trade route");
            Eq(accessTier(t, 2, 0), 2, "either way");
        });
        Test("gossip: what rivals do to each other reaches only realms that see into one of them", () =>
        {
            var s = Met("humans", "elves", "orcs", "dwarves"); C(s, 3, 10, 18);
            foreach (var p in s.players) for (int i = 0; i < p.explored.Count; i++) p.explored[i] = 1;
            s.embassies.Add(new Embassy { from = 2, at = 1, turn = s.turn });
            applyAction(s, new Act { type = "declareWar", player = 1 });
            Eq(Log1(s, 2, "^Gossip: the Ardeni have declared war on the Sylvaren, without cause$").kind, "gossip", "the Gorrakh have an envoy with the Sylvaren");
            Eq(Logs(s, 3, "^Gossip").Count, 0, "the Durn, who have met all but see into none, hear nothing");
            s.turn += PEACE_AFTER; s.players[1].ai = true; s.offers.Clear();
            makePeace(s, 0, 1);
            Log1(s, 2, "^Gossip: the Ardeni and the Sylvaren have made peace$");
            Eq(Logs(s, 3, "^Gossip").Count, 0, "still nothing for the Durn");
        });
        Test("gold each turn: a deal pays exactly its turns, warns with one left, ends with a notice, breaks on war or an empty purse", () =>
        {
            var s = Met(); s.players[1].ai = true; s.players[0].gold = 300; s.players[1].gold = 100;
            Recall(s, 1, 0, "trade", 10);
            var t = new DealTerms { turns = 10 }; t.give.perTurn = 5; t.get.gold = 20;
            True(dealEval(s, 0, 1, t).ok, "worth it to them");
            applyAction(s, new Act { type = "propose", player = 1, terms = t });
            Eq(s.payments.Count, 1, "a payment is running");
            Eq((s.players[0].gold, s.players[1].gold), (300.0 - 5 + 20, 100.0 + 5 - 20), "the lump and the first payment change hands at once");
            var led = ledger(s, 0).First((x) => x.kind == "pays");
            Eq((led.other, led.turnsLeft, led.gold), (1, (int?)10, 5.0), "in the ledger, with its turns left");
            int paid = 1;
            for (int k = 0; k < 12; k++) { double g = s.players[1].gold; s.turn++; realmRound(s); if (s.players[1].gold == g + 5) paid++; }
            Eq(paid, 10, "ten payments in all");
            Log1(s, 0, "^One turn is left of the gold you pay the Sylvaren each turn$");
            Log1(s, 1, "^Your deal with the Ardeni has run its course");
            Eq(s.payments.Count, 0, "and it is gone");
            // war ends it
            var w = Met(); w.players[1].ai = true; w.players[0].gold = 300; Recall(w, 1, 0, "trade", 10);
            var t2 = new DealTerms { turns = 20 }; t2.give.perTurn = 3;
            applyAction(w, new Act { type = "propose", player = 1, terms = t2 });
            applyAction(w, new Act { type = "declareWar", player = 1 });
            Eq(w.payments.Count, 0, "war ends gold paid each turn");
            // a purse that cannot pay breaks it
            var e = Met(); e.players[1].ai = true; e.players[0].gold = 300; Recall(e, 1, 0, "trade", 10);
            applyAction(e, new Act { type = "propose", player = 1, terms = t2 });
            e.players[0].gold = 1; e.turn++; realmRound(e);
            Eq(e.payments.Count, 0, "broken");
            True(Log1(e, 1, "could not pay their 3 gold this turn: the deal is broken$").alert, "and the one owed is told");
        });
        Test("deal table: the meter and the computer's answer are one reckoning, single trades included; asking balances the table", () =>
        {
            var s = Met(); Tech(s, 0, "trade"); Tech(s, 1, "trade"); s.players[1].ai = true;
            s.players[0].gold = 400; s.players[1].gold = 400; s.players[0].stock["iron"] = 20; s.players[1].stock["horses"] = 20; s.players[1].stock["crystal"] = 8;
            var rng = new Random(7); int yes = 0, no = 0;
            for (int k = 0; k < 300; k++)
            {
                var t = new DealTerms { turns = DEAL_TURNS[rng.Next(3)] };
                if (rng.Next(2) == 0) t.give.gold = 5 * rng.Next(0, 30);
                if (rng.Next(3) == 0) t.give.perTurn = rng.Next(0, 8);
                if (rng.Next(3) == 0) t.give.goods["iron"] = 5 * rng.Next(0, 3);
                if (rng.Next(2) == 0) t.get.goods["horses"] = 5 * rng.Next(0, 3);
                if (rng.Next(3) == 0) t.get.gold = 5 * rng.Next(0, 20);
                if (rng.Next(6) == 0) t.give.pact = true;
                var copy = Json.Parse<State>(Json.Text(s)); copy.players[0].dealt = null;
                var v = dealEval(copy, 0, 1, t);
                string? why = canDo(copy, new Act { type = "propose", player = 1, terms = t });
                if (dealTermsBlock(copy, 0, 1, t) != null) continue;
                Eq(why == null, v.ok, $"the meter and the answer agree ({dealSideText(t.give, t.turns)} for {dealSideText(t.get, t.turns)}: margin {v.margin})");
                if (v.ok) yes++; else no++;
                var asked = dealAsk(copy, 0, 1, t);
                if (asked != null) { True(dealEval(copy, 0, 1, asked).ok, "what they ask for, they take"); True(dealEval(copy, 0, 1, asked).margin < 10 + (v.ok ? v.margin : 0), "and it is near even"); }
            }
            True(yes > 10 && no > 10, $"both answers were seen ({yes} yes, {no} no)");
            // a single trade of a lot for gold is weighed the same way
            foreach (string r in new[] { "horses", "crystal" })
            {
                double q = tradeQuote(s, 0, 1, "buy", r)!.Value;
                var give = new Bundle { kind = "gold", n = q }; var get = new Bundle { kind = r, n = TRADE_LOT };
                Eq(wouldTrade(s, 0, 1, give, get), dealEval(s, 0, 1, termsOf(give, get)).ok, $"{r} at the quote");
                True(wouldTrade(s, 0, 1, give, get) && !wouldTrade(s, 0, 1, new Bundle { kind = "gold", n = q - 1 }, get), $"{r}: the quote is the least they take");
            }
            // a pact bought with gold from a realm short of the opinion a pact needs
            var p = new DealTerms(); p.give.pact = true;
            var pv = dealEval(s, 0, 1, p);
            True(!pv.ok && pv.pactPrice == Math.Ceiling((PACT_AT - opinion(s, 1, 0)) * PACT_PRICE), "a pact has its price");
            var bought = dealAsk(s, 0, 1, p)!;
            True(bought.give.gold >= pv.pactPrice, "asking adds the gold");
            applyAction(s, new Act { type = "propose", player = 1, terms = bought });
            True(pactUntil(s, 0, 1) != 0, "and the pact is signed");
        });
        Test("deal table: a whole deal waits for a person, and is struck as proposed", () =>
        {
            var s = Met(); Tech(s, 0, "trade"); Tech(s, 1, "trade"); s.players[0].gold = 300; s.players[0].stock["iron"] = 10;
            var t = new DealTerms { turns = 10 }; t.give.goods["iron"] = 5; t.get.perTurn = 2; t.get.gold = 10;
            s.players[1].gold = 100;
            applyAction(s, new Act { type = "propose", player = 1, terms = t });
            var d = dealFrom(s, 0, 1)!;
            True(d.terms != null && d.give.kind == "iron" && d.get.kind == "gold", "waiting, with its terms");
            Log1(s, 1, "^The Ardeni offer 5 iron for 10 gold and 2 gold a turn for 10 turns: answer in Realm$");
            s.current = 1;
            applyAction(s, new Act { type = "deal", player = 0, accept = true });
            Eq((s.players[1].stock["iron"], s.players[0].gold, s.payments.Count), (5.0, 300.0 + 10 + 2, 1), "struck: iron, gold and gold each turn");
        });
        Test("temperament: the martial respect war and tire of peace; the mercantile warm to trade; the aloof feel envoys and borders more", () =>
        {
            var s = Met("humans", "elves", "orcs", "ashari"); C(s, 3, 10, 18);
            foreach (var p in s.players) for (int i = 0; i < p.explored.Count; i++) p.explored[i] = 1;
            s.turn = 120;
            Eq(LineOf(opinionLines(s, 2, 0), OPINION_PEACE_LABEL), TEMPER_N, "a long peace counts for at most 5 with the Gorrakh");
            Eq(LineOf(opinionLines(s, 1, 0), OPINION_PEACE_LABEL), OPINION_PEACE_CAP, "and 15 with others");
            s.wars.Add(new War { a = 0, b = 3, since = s.turn });
            Eq(LineOf(opinionLines(s, 2, 0), TEMPER_WAR_LABEL), TEMPER_N, "the Gorrakh respect a realm at war");
            Eq(LineOf(opinionLines(s, 1, 0), TEMPER_WAR_LABEL), (double?)null, "the Sylvaren do not");
            s.wars.Clear();
            var a = s.cities.First((c) => c.owner == 3); var b = s.cities.First((c) => c.owner == 0);
            openRoute(s, 3, a, b);
            Eq(LineOf(opinionLines(s, 3, 0), TEMPER_TRADE_LABEL), TEMPER_N, "the Ashari warm to a trade route");
            remember(s, 1, 0, "settled", OPINION_SETTLED);
            Eq(LineOf(opinionLines(s, 1, 0), "Settled by the border"), OPINION_SETTLED * 1.5, "the aloof Sylvaren feel a border settled half again");
            foreach (var r in RACES.Keys) True(TEMPERS.ContainsKey(r) && TEMPERS[r].text.Length > 0 && TEMPERS[r].trait.Length > 0, $"{r} has a temperament and a hidden trait");
        });
        Test("ledger: pacts, alliances, denouncements, envoys and gold each turn, each with its turns left; a pact's last turn is told", () =>
        {
            var s = Met(); s.players[0].gold = 500;
            s.pacts.Add(new Pact { a = 0, b = 1, until = s.turn + 2 });
            applyAction(s, new Act { type = "denounce", player = 2 });
            applyAction(s, new Act { type = "envoy", player = 1 });
            s.payments.Add(new Payment { from = 2, to = 0, gold = 4, since = s.turn, until = s.turn + 7 });
            var l = ledger(s, 0);
            Eq(string.Join("|", l.Select((x) => $"{x.kind}:{x.other}:{x.turnsLeft}")), "pact:1:2|denounced:2:30|envoy:1:|paid:2:7", "everything standing");
            True(l.First((x) => x.kind == "denounced").text.EndsWith("cause for war in 5 turns"), "with the countdown to cause");
            s.turn++; realmRound(s);
            Log1(s, 0, "^One turn is left of your pact with the Sylvaren$");
            s.turn++; realmRound(s);
            Log1(s, 0, "^Your pact with the Sylvaren has ended$");
        });
        Test("save: a version 22 save loads, with no denouncements, envoys, payments or whole deals", () =>
        {
            var s = Met(); s.version = 22;
            s.deals = new List<Deal> { new Deal { from = 1, to = 0, give = new Bundle { kind = "gold", n = 10 }, get = new Bundle { kind = "iron", n = 5 }, turn = 1 } };
            string text = Json.Text(s);
            foreach (var key in new[] { ",\"denounces\":[]", ",\"embassies\":[]", ",\"payments\":[]", ",\"terms\":null" }) text = text.Replace(key, "");
            True(!text.Contains("denounces") && !text.Contains("embassies") && !text.Contains("\"terms\""), "the old save has none of the new fields");
            var back = Json.Parse<State>(text);
            True(migrate(back) && back.version == STATE_VERSION, "brought up to date");
            True(back.denounces != null && back.embassies != null && back.payments != null && back.denounces.Count + back.embassies.Count + back.payments.Count == 0, "with empty lists");
            True(back.deals![0].terms == null, "an old waiting deal keeps its single trade");
            Tech(back, 0, "trade"); back.players[0].gold = 50; back.players[1].stock["iron"] = 0; back.players[0].stock["iron"] = 10;
            back.current = 0;
            True(dealBlock(back, 1, 0, true) == "They can no longer keep their side" || dealBlock(back, 1, 0, true) == null, "and is answered as before");
            applyAction(back, new Act { type = "endTurn" });
        });
        Test("computer: in played matches, computer realms denounce, declare war, send envoys and make deals, without fault", () =>
        {
            var counts = new Dictionary<string, int>();
            var ends = new List<string>();
            foreach (long seed in new long[] { 31, 77 })
            {
                var races = Balance.RacesFor("small", 4);
                var end = Balance.Play(seed, "small", races, (st, a) => counts[a.type] = counts.GetValueOrDefault(a.type) + 1, 150);
                True(end.turn >= 150 || (end.over && end.turn >= 80), $"seed {seed} ran on (to turn {end.turn}, {(end.over ? $"won by {end.victory}" : "still going")})");
                ends.Add($"seed {seed} to turn {end.turn}{(end.over ? $" ({end.victory} victory)" : "")}");
            }
            string seen = string.Join(", ", counts.Where((kv) => kv.Key is "denounce" or "declareWar" or "envoy" or "propose" or "trade" or "pact").Select((kv) => $"{kv.Key} {kv.Value}"));
            Console.WriteLine($"       ({string.Join(", ", ends)}: {seen})");
            foreach (var k in new[] { "denounce", "declareWar", "envoy" }) True(counts.GetValueOrDefault(k) > 0, $"some {k} ({seen})");
            True(counts.GetValueOrDefault("propose") + counts.GetValueOrDefault("trade") > 0, $"some deals ({seen})");
        });
    }
}
