// Rule checks for the systems that live only in the C# core: opinion and pacts, dread and taint, the spell tree,
// their notifications, what the computer players do with them, and the engine's promises (legal actions only,
// nothing half done, the same match from the same seed, and a saved match that loads to the same world).
//   dotnet run -c Release --project godot/Meridian.Parity -- check [filter]
using System.Text.RegularExpressions;
using Meridian.Core;
using static Meridian.Core.Engine;

public static partial class Checks
{
    sealed class Fail : Exception { public Fail(string m) : base(m) { } }
    static int passed, failed;
    static string? only;

    static void Test(string name, Action body)
    {
        if (only != null && !name.Contains(only, StringComparison.OrdinalIgnoreCase)) return;
        try { body(); passed++; Console.WriteLine("ok   " + name); }
        catch (Fail e) { failed++; Console.WriteLine($"FAIL {name}\n       {e.Message}"); }
        catch (Exception e) { failed++; Console.WriteLine($"FAIL {name}\n       threw {e.GetType().Name}: {e.Message}\n{e.StackTrace}"); }
    }
    static void Eq<V>(V got, V want, string what)
    {
        if (!EqualityComparer<V>.Default.Equals(got, want)) throw new Fail($"{what}: expected {Show(want)}, got {Show(got)}");
    }
    static string Show<V>(V v) => v == null ? "null" : v is double d ? Js.Str(d) : v.ToString() ?? "";
    static void True(bool ok, string what) { if (!ok) throw new Fail(what); }
    static void Refused(State s, Act a, string why)
    {
        if (a.type == "cast" && why != "No casts left this turn") s.players[s.current].casts = 0;
        string before = Json.Hash(Json.Canon(s));
        Eq(canDo(s, a), why, $"canDo({a.type})");
        bool threw = false;
        try { applyAction(s, a); } catch (GameError e) { threw = true; Eq(e.Message, why, "the error thrown"); }
        True(threw, $"applyAction({a.type}) should have thrown");
        Eq(Json.Hash(Json.Canon(s)), before, $"the state after a refused {a.type}");
    }

    // ---------- small worlds ----------
    /// A flat grassland world with no map generation, for exact rule tests. Everyone starts at war unless `peace`.
    static State World(string[]? races = null, int w = 30, int h = 24, bool peace = false)
    {
        races ??= new[] { "humans", "elves" };
        var s = new State { version = STATE_VERSION, seed = 1, rng = 1, size = "duel", w = w, h = h, maxTurns = 120, current = 0, turn = 1, nextId = 1 };
        for (int i = 0; i < w * h; i++) s.tiles.Add(new Tile { terrain = "grassland" });
        for (int id = 0; id < races.Length; id++)
            s.players.Add(new Player
            {
                id = id, race = races[id], ai = false, gold = 50, alive = true, explored = new List<int>(new int[w * h]),
                stock = new JsMap<double> { ["horses"] = 0, ["iron"] = 0, ["starmetal"] = 0, ["crystal"] = 0 }, owed = new JsMap<double> { ["horses"] = 0, ["iron"] = 0, ["starmetal"] = 0, ["crystal"] = 0 },
                mood = races.Select(_ => 0).ToList(),
            });
        if (!peace) for (int a = 0; a < races.Length; a++) for (int b = a + 1; b < races.Length; b++) s.wars.Add(new War { a = a, b = b, since = -99 });
        return s;
    }
    static Unit U(State s, int owner, string type, int x, int y) => makeUnit(s, owner, type, x, y);
    static City C(State s, int owner, int x, int y, int size = 3) { var c = foundCity(s, owner, x, y); c.size = size; return c; }
    static void Tech(State s, int pid, params string[] ids) { foreach (var t in ids) if (!s.players[pid].techs.Contains(t)) s.players[pid].techs.Add(t); }
    static Tile T(State s, int x, int y) => s.tiles[idx(s, x, y)];
    /// Realms at peace that have met, each with a city; player 0 to move.
    static State Met(params string[] races)
    {
        if (races.Length == 0) races = new[] { "humans", "elves", "orcs" };
        var s = World(races, 30, 24, true);
        C(s, 0, 5, 5); C(s, 1, 18, 15);
        if (races.Length > 2) C(s, 2, 24, 5);
        foreach (var p in s.players) for (int i = 0; i < p.explored.Count; i++) p.explored[i] = 1;
        return s;
    }
    static double? LineOf(List<Line> lines, string label) => lines.FirstOrDefault(l => l.label == label)?.n;
    static List<LogEntry> Logs(State s, int pid, string pattern) => s.log.Where(l => l.player == pid && Regex.IsMatch(l.text, pattern)).ToList();
    static LogEntry Log1(State s, int pid, string pattern)
    {
        var l = Logs(s, pid, pattern);
        if (l.Count != 1) throw new Fail($"expected one notice to player {pid} matching /{pattern}/, found {l.Count}. Their notices: {string.Join(" | ", s.log.Where(x => x.player == pid).Select(x => x.text))}");
        return l[0];
    }
    /// Gives a player everything needed to cast: the techs, the spells, mana and crystal.
    static void Mage(State s, int pid, params string[] spells)
    {
        Tech(s, pid, "rites", "enchanting", "arcana");
        var p = s.players[pid];
        foreach (var id in spells) if (!p.spells.Contains(id)) p.spells.Add(id);
        p.mana = 1000; p.stock["crystal"] = 10;
    }
    static void Cast(State s, string spell, int x = 0, int y = 0) { s.players[s.current].casts = 0; applyAction(s, new Act { type = "cast", spell = spell, x = x, y = y }); }
    static void Recall(State s, int holder, int of, string kind, double n) => s.memories.Add(new Memory { holder = holder, of = of, kind = kind, n = n, turn = s.turn });
    /// The actions a computer player takes this turn, applied as they come, up to (not including) the end of its turn.
    static List<Act> AiTurn(State s)
    {
        Ai.resetAiMemo();
        var acts = new List<Act>();
        for (int n = 0; n < 2000; n++)
        {
            var a = Ai.aiNextAction(s);
            if (a.type == "endTurn") return acts;
            applyAction(s, a);
            acts.Add(a);
        }
        throw new Fail("the computer player never ended its turn");
    }
    static string Hash(State s) => Json.Hash(Json.Canon(s));

    public static int Run(string[] args)
    {
        only = args.Length > 1 ? args[1] : null;
        Opinion(); Pacts(); Dread(); Study(); Spells(); Notices(); Views(); Computer(); Ships(); Gotos(); Biomes(); NewRaces(); Combat(); Realm(); Boosts(); Trade(); Units(); Diplomacy(); WonderTiles(); More(); Roster(); Specials(); NoticeKinds(); Promises(); Contact(); Relations(); Breakdowns(); WallBar(); Siege();
        Console.WriteLine(failed == 0 ? $"check: all {passed} checks pass (state version {STATE_VERSION})." : $"check: {failed} of {passed + failed} checks FAIL.");
        return failed == 0 ? 0 : 1;
    }

    // ================= opinion =================
    static void Opinion()
    {
        Test("opinion: a declaration of war is held against the one who made it (-40) and fades by 1 a turn", () =>
        {
            var s = Met();
            Eq(opinion(s, 1, 0), 0.0, "opinion before");
            applyAction(s, new Act { type = "declareWar", player = 1 });
            Eq(opinion(s, 1, 0), -40.0, "their opinion of the one who declared");
            Eq(LineOf(opinionLines(s, 1, 0), "Declared war"), -40.0, "the line");
            Eq(opinion(s, 0, 1), 0.0, "the declarer's opinion of them");
            s.turn += 15;
            Eq(opinion(s, 1, 0), -25.0, "after 15 turns");
            s.turn += 30; opinionRound(s);
            Eq(opinion(s, 1, 0), 0.0, "after 45 turns");
            Eq(s.memories.Count, 0, "faded memories are dropped");
        });
        Test("opinion: a city taken (-30), a city founded within 4 tiles of a border (-10, with a notice at the place), a city-state won away (-10)", () =>
        {
            var s = Met();
            var c = s.cities.First(x => x.owner == 1); C(s, 1, 26, 18);
            s.wars.Add(new War { a = 0, b = 1, since = 0 });
            var u = U(s, 0, "warrior", c.x + 1, c.y);
            captureCity(s, c, u);
            Eq(LineOf(opinionLines(s, 1, 0), "Took a city"), -30.0, "took a city");
            var set = U(s, 0, "settler", 20, 5);
            applyAction(s, new Act { type = "found", unit = set.id });
            Eq(LineOf(opinionLines(s, 2, 0), "Settled by the border"), -10.0, "settled by the border");
            var note = Log1(s, 2, "founded .* close to your border");
            Eq((note.x, note.y), ((int?)20, (int?)5), "where the notice points");
            var far = U(s, 0, "settler", 5, 16);
            applyAction(s, new Act { type = "found", unit = far.id });
            Eq(Logs(s, 2, "close to your border").Count, 1, "a city far from any border offends no one");
            var st = C(s, NEUTRAL, 12, 20); st.state = new CityState { kind = "trade", influence = new List<double> { 0, 70, 0 }, met = new List<int> { 0, 1 }, ally = 1 };
            addInfluence(s, st, 0, 90);
            Eq(st.state.ally, (int?)0, "the city-state's ally");
            Eq(LineOf(opinionLines(s, 1, 0), "Won over a city-state"), -10.0, "won over a city-state");
        });
        Test("opinion: trade warms by +5 up to +20, a gift of gold by +1 per 10 gold up to +25, a common enemy by +15", () =>
        {
            var s = Met(); Tech(s, 0, "trade"); s.players[1].ai = true;
            s.players[0].gold = 2000;  s.players[1].gold = 2000;
            for (int k = 1; k <= 6; k++)
            {
                s.players[0].dealt = null; s.players[1].dealt = null; s.players[0].stock["iron"] = 20; s.players[1].stock["iron"] = 0;
                applyAction(s, new Act { type = "trade", player = 1, give = new Bundle { kind = "iron", n = 5 }, get = new Bundle { kind = "gold", n = 20 } });
                Eq(opinion(s, 1, 0), Math.Min(20.0, 5 * k), $"their opinion after {k} trades");
                Eq(opinion(s, 0, 1), Math.Min(20.0, 5 * k), $"ours after {k} trades");
            }
            double g0 = s.players[0].gold, g1 = s.players[1].gold;
            applyAction(s, new Act { type = "giftGold", player = 1, gold = 100 });
            Eq(LineOf(opinionLines(s, 1, 0), "Gifts of gold"), 10.0, "100 gold");
            Eq((s.players[0].gold, s.players[1].gold), (g0 - 100, g1 + 100), "the gold moved");
            applyAction(s, new Act { type = "giftGold", player = 1, gold = 200 });
            Eq(LineOf(opinionLines(s, 1, 0), "Gifts of gold"), 25.0, "gifts are capped");
            Eq(opinion(s, 1, 0), 45.0, "trade and gifts together");
            Eq(opinion(s, 0, 1), 20.0, "a gift does not change the giver's own opinion");
            s.wars.Add(new War { a = 0, b = 2, since = 0 }); s.wars.Add(new War { a = 1, b = 2, since = 0 });
            Eq(LineOf(opinionLines(s, 1, 0), "At war with a common enemy"), 15.0, "a common enemy");
            Eq(opinion(s, 1, 0), 60.0, "all together");
        });
        Test("opinion: runs from -100 to 100", () =>
        {
            var s = Met();
            for (int k = 0; k < 4; k++) Recall(s, 1, 0, "war", -40);
            Eq(opinion(s, 1, 0), -100.0, "the floor");
            s.memories.Clear();
            for (int k = 0; k < 9; k++) { Recall(s, 1, 0, "gift", 25); Recall(s, 1, 0, "trade", 20); }
            Eq(opinion(s, 1, 0), 45.0, "gifts and trade cannot pass their caps however many are remembered");
        });
        Test("opinion: a leader with half again the Fame of the next is feared: -25 with everyone, told to all, and lifted when the lead is lost", () =>
        {
            var s = Met();
            s.players[0].bonusFame = 300;
            Eq(string.Join(",", fearedNow(s)), "0", "who is feared");
            opinionRound(s);
            Eq(LineOf(opinionLines(s, 1, 0), "Feared as the leader"), -25.0, "the line");
            Eq(opinion(s, 2, 0), -25.0, "everyone's opinion");
            True(Log1(s, 0, "^Your realm is feared as the leader").alert, "the leader is alerted");
            Log1(s, 1, "^The Ardeni are feared as the leader"); Log1(s, 2, "^The Ardeni are feared as the leader");
            s.players[0].bonusFame = 0; s.turn++;
            opinionRound(s);
            Eq(s.feared.Count, 0, "no one is feared now");
            Log1(s, 0, "no longer feared");
            // below 80 Fame no lead counts
            s.players[0].bonusFame = 40;
            True(fame(s, 0) < 80 && fame(s, 0) >= 1.5 * fame(s, 1), "the set-up: a big lead on little Fame");
            Eq(fearedNow(s).Count, 0, "a lead on little Fame frightens no one");
        });
        Test("opinion: a realm within a fifth of a victory is feared", () =>
        {
            var s = Met();
            var c = s.cities.First(x => x.owner == 1);
            int need = victoryProgress(s, 1)["lore"].need;
            // Ascendancy: the Circles count, then the land, then the Great Working; the other realm rises as far, so no lead on Fame
            s.players[0].circle = need - FEAR_LORE; s.players[1].circle = need - FEAR_LORE - 1;
            Eq(fearedNow(s).Contains(1), false, "a Circle short");
            s.players[1].circle = need - FEAR_LORE;
            Eq(fearedNow(s).Contains(1), true, "in the Fifth Circle, a step or two from the Great Working");
        });
        Test("opinion: a gift of gold is refused at war, in odd amounts, beyond the purse, to oneself, to the unmet and to no one", () =>
        {
            var s = Met(); s.players[0].gold = 50;
            Refused(s, new Act { type = "giftGold", player = 1, gold = 100 }, "Needs 100 gold");
            Refused(s, new Act { type = "giftGold", player = 1, gold = 15 }, "Gifts are 10 to 500 gold, in tens");
            Refused(s, new Act { type = "giftGold", player = 1, gold = 0 }, "Gifts are 10 to 500 gold, in tens");
            Refused(s, new Act { type = "giftGold", player = 1, gold = -50 }, "Gifts are 10 to 500 gold, in tens");
            Refused(s, new Act { type = "giftGold", player = 1, gold = 510 }, "Gifts are 10 to 500 gold, in tens");
            Refused(s, new Act { type = "giftGold", player = 0, gold = 10 }, "No such rival");
            Refused(s, new Act { type = "giftGold", player = NEUTRAL, gold = 10 }, "No such rival");
            Refused(s, new Act { type = "giftGold", player = 7, gold = 10 }, "No such rival");
            s.wars.Add(new War { a = 0, b = 1, since = 0 });
            Refused(s, new Act { type = "giftGold", player = 1, gold = 10 }, "You are at war with them");
            var u = World(new[] { "humans", "elves" }, 30, 24, true); C(u, 0, 5, 5); C(u, 1, 20, 15);
            Refused(u, new Act { type = "giftGold", player = 1, gold = 10 }, "You have not met them");
        });
        Test("opinion: computer players will not trade below -20, and say so", () =>
        {
            var s = Met(); Tech(s, 0, "trade"); s.players[1].ai = true; s.players[0].stock["iron"] = 20; s.players[1].gold = 500;
            var give = new Bundle { kind = "iron", n = 5 }; var get = new Bundle { kind = "gold", n = 20 };
            Eq(wouldTrade(s, 0, 1, give, get), true, "at 0 the terms are taken");
            Recall(s, 1, 0, "settled", -10); Recall(s, 1, 0, "sway", -10);
            Eq(opinion(s, 1, 0), -20.0, "the set-up");
            Eq(wouldTrade(s, 0, 1, give, get), true, "at -20 they still trade");
            Recall(s, 1, 0, "ally", -1);
            Eq(wouldTrade(s, 0, 1, give, get), false, "below -20 they do not");
            Refused(s, new Act { type = "trade", player = 1, give = give, get = get }, "They will not trade: they think too little of you");
        });
        Test("opinion: computer players take peace sooner from a realm they think well of (above +20)", () =>
        {
            var s = Met(); s.wars.Add(new War { a = 0, b = 1, since = s.turn - 12 });
            U(s, 1, "warrior", 18, 14); U(s, 1, "warrior", 17, 15); U(s, 1, "warrior", 19, 15); U(s, 0, "warrior", 5, 4);
            True(armyStrength(s, 1) >= 2 * armyStrength(s, 0), "the set-up: they are far the stronger");
            Eq(wouldAccept(s, 0, 1), false, "12 turns in and winning, a realm that feels nothing fights on");
            Recall(s, 1, 0, "gift", 25);
            Eq(wouldAccept(s, 0, 1), true, "the same realm at +25 comes to terms");
        });
    }

    // ================= pacts =================
    static State Fond(bool ai = true)
    {
        var s = Met(); s.players[1].ai = ai;
        Recall(s, 1, 0, "gift", 25); Recall(s, 1, 0, "trade", 10);
        return s;
    }
    static void Pacts()
    {
        Test("pact: needs their opinion at +30, and says how far off it is", () =>
        {
            var s = Met();
            Refused(s, new Act { type = "pact", player = 1 }, "They do not think well enough of you: a pact needs +30 (now 0)");
            Recall(s, 1, 0, "gift", 25); Recall(s, 1, 0, "trade", 4);
            Refused(s, new Act { type = "pact", player = 1 }, "They do not think well enough of you: a pact needs +30 (now 29)");
            Recall(s, 1, 0, "trade", 1);
            Eq(canDo(s, new Act { type = "pact", player = 1 }), null, "at +30");
            s.wars.Add(new War { a = 0, b = 1, since = 0 });
            Refused(s, new Act { type = "pact", player = 1 }, "You are at war with them");
            Refused(s, new Act { type = "pact", player = NEUTRAL }, "No such rival");
            Refused(s, new Act { type = "pact", player = 0 }, "No such rival");
        });
        Test("pact: a computer player signs at once; it holds 30 turns and both are told", () =>
        {
            var s = Fond();
            applyAction(s, new Act { type = "pact", player = 1 });
            Eq(pactUntil(s, 0, 1), s.turn + 30, "holds until"); Eq(pactUntil(s, 1, 0), s.turn + 30, "either way round");
            Log1(s, 0, "^A pact is signed with the Sylvaren: 30 turns without war$");
            True(Log1(s, 1, "^A pact is signed with the Ardeni: 30 turns without war$").alert, "the other side is alerted");
            Refused(s, new Act { type = "pact", player = 1 }, $"A pact holds until turn {s.turn + 30}");
        });
        Test("pact: a person finds the offer waiting, and may sign or refuse", () =>
        {
            var s = Fond(false);
            applyAction(s, new Act { type = "pact", player = 1 });
            Eq(s.pacts.Count, 0, "not signed yet"); Eq(s.pactOffers.Count, 1, "the offer waits");
            True(Log1(s, 1, "^The Ardeni offer a pact, 30 turns without war: answer in Realm$").alert, "the offer is an alert");
            Refused(s, new Act { type = "pact", player = 1 }, "They have your offer already");
            Refused(s, new Act { type = "pactAnswer", player = 1, accept = true }, "No offer from them");
            var r = Js.Clone(s);
            s.current = 1;
            applyAction(s, new Act { type = "pactAnswer", player = 0, accept = true });
            Eq(pactUntil(s, 0, 1), s.turn + 30, "signed"); Eq(s.pactOffers.Count, 0, "the offer is gone");
            Log1(s, 0, "^A pact is signed with the Sylvaren"); Log1(s, 1, "^A pact is signed with the Ardeni");
            r.current = 1;
            applyAction(r, new Act { type = "pactAnswer", player = 0, accept = false });
            Eq(r.pacts.Count, 0, "refused");
            Log1(r, 0, "^The Sylvaren refuse your offer of a pact$");
            r.current = 0;
            Refused(r, new Act { type = "pact", player = 1 }, "They refused: ask again in a few turns");
            r.turn += 9; opinionRound(r); Recall(r, 1, 0, "trade", 20);
            Eq(canDo(r, new Act { type = "pact", player = 1 }), null, "the refusal is forgotten after 8 turns");
        });
        Test("pact: two offers each way are a pact", () =>
        {
            var s = Fond(false); s.players[0].ai = false;
            Recall(s, 0, 1, "gift", 25); Recall(s, 0, 1, "trade", 10);
            applyAction(s, new Act { type = "pact", player = 1 });
            s.current = 1;
            applyAction(s, new Act { type = "pact", player = 0 });
            Eq(pactUntil(s, 0, 1), s.turn + 30, "signed");
        });
        Test("pact: runs out after 30 turns with one notice to each side, several ending together in one", () =>
        {
            var s = Fond();
            Recall(s, 2, 0, "gift", 25); Recall(s, 2, 0, "trade", 10); s.players[2].ai = true;
            applyAction(s, new Act { type = "pact", player = 1 }); applyAction(s, new Act { type = "pact", player = 2 });
            Log1(s, 0, "^A pact is signed with the Sylvaren and the Gorrakh: 30 turns without war$");
            s.turn += 29; opinionRound(s);
            Eq(s.pacts.Count, 2, "still in force on its 29th turn");
            s.turn += 1; opinionRound(s);
            Eq(s.pacts.Count, 0, "ended"); Eq(pactUntil(s, 0, 1), 0, "no pact");
            Log1(s, 0, "^Your pacts with the Sylvaren and the Gorrakh have ended$");
            Log1(s, 1, "^Your pact with the Ardeni has ended$");
        });
        Test("pact: war on a pact partner breaks it: -60 and -40 with them, -20 with every realm that knows the breaker, and all are told", () =>
        {
            var s = Fond();
            applyAction(s, new Act { type = "pact", player = 1 });
            double before = opinion(s, 1, 0);
            applyAction(s, new Act { type = "declareWar", player = 1 });
            Eq(s.pacts.Count, 0, "the pact is gone");
            Eq(LineOf(opinionLines(s, 1, 0), "Broke a pact"), -60.0, "broke a pact");
            Eq(LineOf(opinionLines(s, 1, 0), "Declared war"), -40.0, "declared war");
            Eq(opinion(s, 1, 0), before - 100, "their opinion");
            Eq(LineOf(opinionLines(s, 2, 0), "Known to break pacts"), -20.0, "a witness");
            Log1(s, 0, "^You broke your pact with the Sylvaren and declared war");
            True(Log1(s, 1, "^The Ardeni have broken their pact with you and declared war$").alert, "the wronged are alerted");
            Log1(s, 2, "^The Ardeni have broken a pact and gone to war");
            // a war on a realm with no pact breaks nothing: a witness thinks less only of the surprise
            var p = Met();
            applyAction(p, new Act { type = "declareWar", player = 1 });
            // (the Gorrakh are martial: they respect a realm at war, which takes back some of the surprise)
            Eq(opinion(p, 2, 0), OPINION_SURPRISE + TEMPER_N, "no pact: only the surprise");
            Eq(Logs(p, 1, "have declared war on you").Count, 1, "the plain notice of war");
        });
    }

    // ================= dread =================
    static void Dread()
    {
        Test("dread: rises by 1 on its own every few turns, by map size", () =>
        {
            var s = World();
            int every = MAP_SIZES[s.size].dreadEvery;
            True(every >= 1, "the map size names a pace");
            s.turn = every * 4; neutralRound(s);
            Eq(s.dark.dread, 1.0, "on the turn");
            if (every > 1) { s.turn++; neutralRound(s); Eq(s.dark.dread, 1.0, "not between"); }
            foreach (var size in MAP_SIZES.Values) True(size.dreadEvery >= 1 && size.ruinDread >= 0, "every size has its pace");
        });
        Test("dread: a city captured adds 3, laid on the captor as taint, with a notice at the place", () =>
        {
            var s = World(); C(s, 0, 5, 5); var c = C(s, 1, 12, 12);
            var u = U(s, 0, "warrior", 11, 12);
            captureCity(s, c, u);
            Eq(s.dark.dread, 3.0, "dread"); Eq(s.players[0].taint, 3.0, "the captor's taint"); Eq(s.players[1].taint, 0.0, "the loser's taint");
            var n = Log1(s, 0, "^Your deeds feed the dread: your taint is now 3");
            Eq((n.x, n.y), ((int?)12, (int?)12), "where it points");
        });
        Test("dread: a ruin plundered adds to it, a raider lair cleared takes 4 away, a thrall slain 1", () =>
        {
            var s = World(); C(s, 0, 5, 5);
            var u = U(s, 0, "warrior", 8, 8);
            T(s, 9, 8).ruin = true;
            applyAction(s, new Act { type = "move", unit = u.id, x = 9, y = 8 });
            double ruin = MAP_SIZES[s.size].ruinDread;
            Eq(s.dark.dread, ruin, "after the ruin"); Eq(s.players[0].taint, ruin, "taint after the ruin");
            s.dark.dread = 10; s.players[0].taint = 10; u.moves = 2;
            T(s, 10, 8).lair = true;
            applyAction(s, new Act { type = "move", unit = u.id, x = 10, y = 8 });
            Eq(s.dark.dread, 6.0, "after the lair"); Eq(s.players[0].taint, 6.0, "taint after the lair");
            var thrall = U(s, NEUTRAL, "warrior", 11, 8); thrall.roams = "thrall"; thrall.hp = 1;
            u.moves = 2; u.attacksLeft = 1;
            applyAction(s, new Act { type = "attack", unit = u.id, target = thrall.id });
            Eq(s.dark.dread, 5.0, "after the thrall"); Eq(s.players[0].taint, 5.0, "taint after the thrall");
            var raider = U(s, NEUTRAL, "warrior", 15, 15); raider.roams = "raider";
            unitSlain(s, raider, 0);
            Eq(s.dark.dread, 5.0, "a raider slain changes nothing");
            s.dark.dread = 2; s.players[0].taint = 0; addDread(s, -5, 0);
            Eq((s.dark.dread, s.players[0].taint), (0.0, 0.0), "neither falls below 0");
            addDread(s, 500);
            Eq(s.dark.dread, 100.0, "nor rises above 100");
        });
        Test("dread: every third soldier lost in a war between realms adds 1, laid on whoever struck; civilians and the wild do not count", () =>
        {
            var s = World(); C(s, 0, 5, 5); C(s, 1, 20, 15);
            var a = U(s, 0, "warrior", 10, 10);
            for (int k = 0; k < 3; k++)
            {
                Eq(s.dark.dread, 0.0, $"before loss {k + 1}");
                var t = U(s, 1, "warrior", 11, 10); t.hp = 1; a.hp = 100; a.x = 10; a.y = 10; a.moves = 2; a.attacksLeft = 1;
                applyAction(s, new Act { type = "attack", unit = a.id, target = t.id });
            }
            Eq(s.dark.dread, 1.0, "after three"); Eq(s.players[0].taint, 1.0, "the slayer's taint"); Eq(s.dark.losses, 0, "the count starts again");
            var civ = U(s, 1, "builder", 3, 3); for (int k = 0; k < 3; k++) unitSlain(s, civ, 0);
            var wild = U(s, NEUTRAL, "warrior", 3, 4); for (int k = 0; k < 3; k++) unitSlain(s, wild, 0);
            var mine = U(s, 0, "warrior", 3, 5); for (int k = 0; k < 3; k++) unitSlain(s, mine, NEUTRAL);
            Eq(s.dark.dread, 1.0, "builders, the wild and losses to the wild feed nothing");
        });
        Test("dread 25: omens. Raiders fight at +5; every realm is alerted with what it does; the omens fade below 25", () =>
        {
            var s = World(); C(s, 0, 5, 5); C(s, 1, 20, 15);
            var r = U(s, NEUTRAL, "warrior", 10, 10); r.roams = "raider";
            var t = U(s, 0, "warrior", 11, 10);
            bool omen() => previewAttack(s, r, t).attLines.Any(l => l.Item1 == "Dark omens" && l.Item2 == 5) && previewAttack(s, t, r).defLines.Any(l => l.Item1 == "Dark omens" && l.Item2 == 5);
            addDread(s, 24); Eq(omen(), false, "at 24"); Eq(s.log.Count, 0, "no notice yet");
            addDread(s, 1); Eq(omen(), true, "at 25"); Eq(omens(s), true, "omens");
            foreach (int pid in new[] { 0, 1 }) True(Log1(s, pid, "^Dread has reached 25: omens darken the wild, and raiders fight at \\+5 strength$").alert, "an alert to each realm");
            var th = U(s, NEUTRAL, "warrior", 12, 12); th.roams = "thrall";
            Eq(previewAttack(s, th, t).attLines.Any(l => l.Item1 == "Dark omens"), false, "thralls gain nothing from omens");
            addDread(s, -1); Eq(omen(), true, "it holds until the round turns");
            settleDread(s); Eq(omen(), false, "under 25 as the round turns");
            foreach (int pid in new[] { 0, 1 }) Eq(Log1(s, pid, "^Dread has fallen below 25").alert, false, "a plain notice of the fall");
        });
        Test("dread 50: the Citadel rises as the round turns, not on a fixed turn, and stays if dread falls back", () =>
        {
            var s = World(); C(s, 0, 5, 5); C(s, 1, 20, 15);
            s.turn = 100; neutralRound(s);
            Eq(s.dark.city, null, "no Citadel at any turn while dread is low");
            s.dark.dread = 49; addDread(s, 1);
            True(Log1(s, 0, "^Dread has reached 50: the Ashen Citadel will rise").alert, "the alert");
            Eq(s.dark.city, null, "not before the round turns");
            s.turn++; neutralRound(s);
            True(s.dark.city != null, "the Citadel stands"); Eq(s.dark.rose, (int?)s.turn, "when it rose");
            var c = cityById(s, s.dark.city!.Value)!;
            True(c.dark && c.owner == NEUTRAL, "it is the dark city");
            var n = Log1(s, 1, "has risen");
            Eq((n.x, n.y), ((int?)c.x, (int?)c.y), "the notice points at it");
            s.dark.dread = 10; s.turn++; neutralRound(s);
            True(s.dark.city != null, "it stands though dread has fallen"); Eq(s.dark.band, 0, "but the thresholds let go");
            Log1(s, 0, "^Dread has fallen below 50");
            s.dark.dread = 49; addDread(s, 1);
            Log1(s, 0, "^Dread has reached 50 once more: the Ashen Citadel stands");
        });
        Test("dread 75: thralls march twice as often and two more may roam", () =>
        {
            int thralls(double dread)
            {
                var s = World();
                s.dark.dread = 50; s.dark.band = 2; s.turn = 10; neutralRound(s);
                True(s.dark.city != null, "the Citadel rose");
                for (int k = 0; k < 12; k++) { s.dark.dread = dread; s.dark.band = dread >= 75 ? 3 : 2; s.turn++; neutralRound(s); }
                return s.units.Count(u => u.roams == "thrall");
            }
            var w = World(); Eq(thrallLimit(w), 1, "the limit in the first age"); w.dark.band = 3; Eq(thrallLimit(w), 3, "the limit at 75");
            Eq(thralls(60), 1, "thralls in the field below 75"); Eq(thralls(80), 3, "thralls in the field above 75");
            var s = World(); C(s, 0, 5, 5); s.dark.dread = 74; addDread(s, 1);
            True(Log1(s, 0, "^Dread has reached 75: thralls march from the Citadel twice as often$").alert, "the alert");
        });
        Test("dread 100: every thrall fights at +10 until dread falls below 90", () =>
        {
            var s = World(); C(s, 0, 5, 5);
            var th = U(s, NEUTRAL, "warrior", 10, 10); th.roams = "thrall"; var t = U(s, 0, "warrior", 11, 10);
            bool fury() => previewAttack(s, th, t).attLines.Any(l => l.Item1 == "Fury of dread" && l.Item2 == 10);
            s.dark.dread = 99; s.dark.band = 3; Eq(fury(), false, "at 99");
            addDread(s, 1); Eq(fury(), true, "at 100");
            True(Log1(s, 0, "^Dread has reached 100: every thrall fights at \\+10 strength until dread falls below 90$").alert, "the alert");
            s.dark.dread = 90; settleDread(s); Eq(fury(), true, "at 90 the fury holds");
            s.dark.dread = 89; settleDread(s); Eq(fury(), false, "below 90 it ends"); Eq(s.dark.band, 3, "the tide still runs");
            Log1(s, 0, "^Dread has fallen below 90: the thralls lose their fury$");
            var r = U(s, NEUTRAL, "warrior", 14, 14); r.roams = "raider"; s.dark.band = 4;
            Eq(previewAttack(s, r, t).attLines.Any(l => l.Item1 == "Fury of dread"), false, "raiders have no fury");
        });
        Test("taint: thralls march on the most tainted realm; the least tainted is calmer once the Citadel stands", () =>
        {
            int march(double taint0)
            {
                var s = World(new[] { "humans", "elves" }, 40, 24); C(s, 0, 7, 10); C(s, 1, 25, 10);
                s.players[0].taint = taint0; s.dark.fallen = true;
                var th = U(s, NEUTRAL, "warrior", 18, 10); th.roams = "thrall";
                neutralRound(s);
                return th.x;
            }
            True(march(0) > 18, "untainted, the thrall makes for the nearer city");
            True(march(10) < 18, "tainted, the farther city draws it");
            var w = World(); var c0 = C(w, 0, 5, 5); var c1 = C(w, 1, 20, 15);
            w.players[1].taint = 5;
            Eq(mostTainted(w), 1, "the most tainted"); Eq(leastTainted(w, 0), true, "the least"); Eq(leastTainted(w, 1), false, "not the most tainted");
            Eq(LineOf(contentment(w, 0)[c0.id].lines, "Untainted by dread"), null, "nothing before the Citadel stands");
            w.dark.city = 999;
            Eq(LineOf(contentment(w, 0)[c0.id].lines, "Untainted by dread"), 1.0, "+1 once it stands");
            Eq(LineOf(contentment(w, 1)[c1.id].lines, "Untainted by dread"), null, "not for the tainted");
            w.players[0].taint = 5;
            Eq(LineOf(contentment(w, 0)[c0.id].lines, "Untainted by dread"), null, "nor when all are alike");
            Eq(mostTainted(World()), NEUTRAL, "no one is most tainted when no one has any");
        });
        Test("taint: one notice a turn, kept up to date", () =>
        {
            var s = World(); C(s, 0, 5, 5);
            addDread(s, 3, 0); addDread(s, 2, 0);
            True(Log1(s, 0, "^Your deeds feed the dread").text.Contains("your taint is now 5"), "the one notice says 5");
            addDread(s, -1, 0);
            Eq(Logs(s, 0, "^Your deeds feed the dread").Count, 1, "a fall brings no notice");
            s.turn++; addDread(s, 1, 0);
            Eq(Logs(s, 0, "^Your deeds feed the dread").Count, 2, "a new turn, a new notice");
        });
        Test("dread: throwing down the Citadel ends the dark power and sets dread to 0 for good", () =>
        {
            var s = World(); C(s, 0, 5, 5);
            s.dark.dread = 80; s.dark.band = 2; s.turn = 10; neutralRound(s);
            var c = cityById(s, s.dark.city!.Value)!;
            s.dark.dread = 100; s.dark.band = 4;
            var u = U(s, 0, "warrior", c.x + 1, c.y);
            citadelFalls(s, c, u);
            Eq((s.dark.dread, s.dark.band, s.dark.fallen, s.dark.city), (0.0, 0, true, (int?)null), "the dark power is gone");
            addDread(s, 30, 0); s.turn = 40; neutralRound(s);
            Eq((s.dark.dread, s.players[0].taint), (0.0, 0.0), "nothing feeds it again");
        });
        Test("dread: a Magocracy's spells add half again as much", () =>
        {
            var s = World(); C(s, 0, 5, 5);
            Eq((spellDread(s, 0, "wither"), spellDread(s, 0, "raisethrall"), spellDread(s, 0, "blight"), spellDread(s, 0, "dominion"), spellDread(s, 0, "mend")), (1.0, 3.0, 5.0, 8.0, 0.0), "as written");
            s.players[0].government = "magocracy";
            Eq((spellDread(s, 0, "wither"), spellDread(s, 0, "raisethrall"), spellDread(s, 0, "blight"), spellDread(s, 0, "dominion"), spellDread(s, 0, "mend")), (2.0, 5.0, 8.0, 12.0, 0.0), "under a Magocracy");
            Mage(s, 0, "raisethrall");
            Cast(s, "raisethrall", 6, 5);
            Eq((s.dark.dread, s.players[0].taint), (5.0, 5.0), "a cast under a Magocracy");
            True(GOVERNMENT_BY_ID["magocracy"].cost.Contains("half again as much dread"), "the government says so");
        });
    }

    // ================= the spell tree: study =================
    static void Study()
    {
        Test("spell tree: four schools of seven, each ending in a mastery; tiers cost 20, 50, 110, 200 to study; tier 3 takes 1 crystal to cast, tier 4 and masteries 2", () =>
        {
            Eq(string.Join(",", SCHOOLS.Select(x => x.id)), "life,flame,sight,shadow", "the schools");
            Eq(SPELLS.Count, 28, "spells");
            var s = World(new[] { "orcs", "elves" });
            foreach (var sc in SCHOOLS)
            {
                var l = schoolSpells(sc.id);
                Eq(string.Join(",", l.Select(d => d.tier)), "1,2,2,3,3,4,4", $"{sc.name}: tiers");
                Eq(string.Join(",", l.Select(d => d.mastery)), "False,False,False,False,False,False,True", $"{sc.name}: the seventh is the mastery");
                Eq(string.Join(",", l.Select(d => d.crystal)), "0,0,0,1,1,2,2", $"{sc.name}: crystal");
                if (sc.id != "flame") Eq(string.Join(",", l.Select(d => studyCost(s, 0, d.id))), "20,50,50,110,110,200,200", $"{sc.name}: study");
                for (int k = 1; k < l.Count; k++) Eq(spellBefore(l[k].id)?.id, l[k - 1].id, $"{l[k].name} needs the one before it");
                Eq(spellBefore(l[0].id), null, "the first needs nothing");
                foreach (var d in l) True(d.name.Length > 0 && d.desc.Length > 0 && d.cost > 0 && TECHS.ContainsKey(d.tech), $"{d.id} is fully described");
            }
            Eq(string.Join(",", schoolSpells("life").Select(d => d.id)), "mend,harvest,bless,purify,regrowth,sanctuary,hallow", "Life");
            Eq(string.Join(",", schoolSpells("flame").Select(d => d.id)), "firebolt,haste,kindle,fireball,flamewall,meteor,warcall", "Flame");
            Eq(string.Join(",", schoolSpells("sight").Select(d => d.id)), "farsight,veil,reveal,mirage,scry,sway,foresight", "Sight");
            Eq(string.Join(",", schoolSpells("shadow").Select(d => d.id)), "wither,banish,curse,drain,raisethrall,blight,dominion", "Shadow");
            foreach (var id in new[] { "mend", "farsight", "firebolt", "harvest", "haste", "banish" }) True(SPELL_BY_ID.ContainsKey(id), $"{id} keeps its place");
            Eq(SPELLS.Select(d => d.name).Distinct().Count(), 28, "no two spells share a name");
        });
        Test("spell tree: each race studies one school at a quarter less", () =>
        {
            var want = new Dictionary<string, string> { ["elves"] = "life", ["lizardfolk"] = "life", ["drakkull"] = "flame", ["dwarves"] = "flame", ["orcs"] = "flame", ["humans"] = "sight", ["halflings"] = "sight", ["darkelves"] = "shadow",
                ["seaelves"] = "sight", ["ashari"] = "shadow", ["rimeborn"] = "life", ["barrowed"] = "shadow" };
            foreach (var race in RACE_LIST)
            {
                Eq(AFFINITY[race], want[race], $"{race} lean to");
                var s = World(new[] { race, "humans" });
                foreach (var sc in SCHOOLS)
                    Eq(string.Join(",", schoolSpells(sc.id).Select(d => studyCost(s, 0, d.id))), sc.id == want[race] ? "15,38,38,83,83,150,150" : "20,50,50,110,110,200,200", $"{race} studying {sc.name}");
            }
        });
        Test("study: Rites opens tiers 1 and 2, Enchanting tier 3, Arcana tier 4; each spell needs the one before it", () =>
        {
            var s = World(); C(s, 0, 5, 5);
            Refused(s, new Act { type = "study", spell = "mend" }, "Needs the First Circle");
            Refused(s, new Act { type = "study", spell = "nosuch" }, "No such spell");
            Refused(s, new Act { type = "study" }, "No such spell");
            Tech(s, 0, "rites"); s.players[0].school = "life"; s.players[0].school2 = "flame";
            Eq(string.Join(",", openStudies(s, 0).Select(d => d.id)), "mend,firebolt", "open with Rites, on the realm's two paths");
            Refused(s, new Act { type = "study", spell = "harvest" }, "Needs Mend first");
            s.players[0].spells.AddRange(new[] { "mend", "harvest", "bless", "purify" });
            Refused(s, new Act { type = "study", spell = "mend" }, "Already studied");
            Refused(s, new Act { type = "study", spell = "regrowth" }, "Tier 3 needs the Third Circle");
            Tech(s, 0, "enchanting");
            Eq(canDo(s, new Act { type = "study", spell = "regrowth" }), null, "tier 3 with Enchanting");
            s.players[0].spells.Add("regrowth");
            Refused(s, new Act { type = "study", spell = "sanctuary" }, "Tier 4 needs the Fifth Circle");
            Tech(s, 0, "arcana");
            Refused(s, new Act { type = "study", spell = "hallow" }, "Needs Sanctuary first");
            applyAction(s, new Act { type = "study", spell = "sanctuary" });
            Eq(s.players[0].study, "sanctuary", "the study chosen");
            Refused(s, new Act { type = "study", spell = "sanctuary" }, "Already being studied");
        });
        Test("study: mana income counts toward the spell each turn (never less than 1); the stock is not spent; study saved carries over", () =>
        {
            var s = World(); C(s, 0, 5, 5); Tech(s, 0, "rites");
            var p = s.players[0]; p.mana = 77; p.school = "flame"; p.school2 = "life";
            applyAction(s, new Act { type = "study", spell = "mend" });
            studyRound(s, 0, 8); Eq((p.studyPts, p.spells.Count, p.mana), (8.0, 0, 77.0), "after one turn of 8 mana");
            studyRound(s, 0, 8); Eq(p.studyPts, 16.0, "after two");
            studyRound(s, 0, 8);
            Eq((p.spells.Contains("mend"), p.study, p.studyPts), (true, (string?)null, 4.0), "learned on the third turn, with 4 over");
            Log1(s, 0, "^Studied Mend: it can now be cast$");
            applyAction(s, new Act { type = "study", spell = "firebolt" });
            applyAction(s, new Act { type = "study", spell = "harvest" });
            Eq(p.studyPts, 4.0, "changing one's mind loses nothing");
            studyRound(s, 0, 0); Eq(p.studyPts, 5.0, "with no mana income, 1 a turn");
            Eq(studyRate(0), 1.0, "the least"); Eq(studyRate(12), 12.0, "the income");
            var u = World(); C(u, 0, 5, 5); Tech(u, 0, "rites"); u.players[0].study = "mend"; u.players[0].studyPts = 19;
            startTurn(u, 0);
            True(u.players[0].spells.Contains("mend"), "a turn beginning carries study forward");
            Eq(studyTurns(u, 0, "harvest"), 50, "turns shown: 50 study at 1 a turn");
        });
        Test("study: 'Choose a spell to study' comes when idle with mana income, and only then", () =>
        {
            var s = World(); C(s, 0, 5, 5);
            studyRound(s, 0, 5); Eq(s.log.Count, 0, "not before Rites");
            Tech(s, 0, "rites");
            studyRound(s, 0, 0); Eq(Logs(s, 0, "^Choose a spell to study$").Count, 0, "not without mana income");
            studyRound(s, 0, 3); Log1(s, 0, "^Choose a spell to study$");
            s.log.Clear(); s.players[0].study = "mend";
            studyRound(s, 0, 3); Eq(Logs(s, 0, "^Choose a spell to study$").Count, 0, "not while studying");
            s.log.Clear(); s.players[0].study = null; s.players[0].spells = SPELLS.Where(d => d.tier <= 2).Select(d => d.id).ToList();
            studyRound(s, 0, 3); Eq(Logs(s, 0, "^Choose a spell to study$").Count, 0, "not when nothing is open");
        });
        Test("study: a finished spell says whether it can be cast; a mastery is an alert, and rivals who know the realm are told", () =>
        {
            var s = Met(); Tech(s, 0, "rites", "enchanting", "arcana");
            var p = s.players[0]; p.spells.AddRange(new[] { "mend", "harvest" }); p.study = "regrowth"; p.studyPts = 109;
            studyRound(s, 0, 1);
            Log1(s, 0, "^Studied Regrowth: it needs 1 crystal to cast and you hold none$");
            p.stock["crystal"] = 1; p.study = "sanctuary"; p.studyPts = 199; s.turn++;
            studyRound(s, 0, 1);
            Log1(s, 0, "^Studied Sanctuary: it needs 2 crystal to cast and you hold 1$");
            p.stock["crystal"] = 5; p.study = "hallow"; p.studyPts = 199; s.turn++;
            studyRound(s, 0, 1);
            True(Log1(s, 0, "^You have mastered the school of Life: Hallow is yours, and it can now be cast$").alert, "the mastery is an alert");
            Log1(s, 1, "^The Ardeni have mastered the school of Life$"); Log1(s, 2, "^The Ardeni have mastered the school of Life$");
            var u = World(new[] { "humans", "elves" }, 30, 24, true); C(u, 0, 5, 5); C(u, 1, 20, 15); Tech(u, 0, "rites", "enchanting", "arcana");
            u.players[0].spells.AddRange(new[] { "mend", "harvest", "regrowth", "sanctuary" }); u.players[0].study = "hallow"; u.players[0].studyPts = 199;
            studyRound(u, 0, 1);
            Eq(u.log.Count(l => l.player == 1), 0, "a realm never met hears nothing");
        });
    }

    // ================= the spell tree: casting =================
    static State Field()
    {
        // player 0 at (8,8), player 1 at (20,8), at war; player 0 to move
        var s = World(new[] { "humans", "elves", "orcs" }, 32, 24); C(s, 0, 8, 8); C(s, 1, 20, 8); C(s, 2, 8, 20);
        foreach (var p in s.players) for (int i = 0; i < p.explored.Count; i++) p.explored[i] = 1;
        return s;
    }
    static void Spells()
    {
        Test("cast: only what has been studied; tier 3 spends 1 crystal and tier 4 spends 2, and neither can be cast without", () =>
        {
            var s = Field(); Tech(s, 0, "rites", "enchanting", "arcana"); var p = s.players[0]; p.mana = 500; p.stock["crystal"] = 3;
            var hurt = U(s, 0, "warrior", 9, 8); hurt.hp = 20;
            Refused(s, new Act { type = "cast", spell = "mend", x = 9, y = 8 }, "Not studied yet");
            Refused(s, new Act { type = "cast", spell = "nosuch", x = 9, y = 8 }, "No such spell");
            Refused(s, new Act { type = "cast", x = 9, y = 8 }, "No such spell");
            p.spells.AddRange(new[] { "mend", "regrowth", "sanctuary" });
            Cast(s, "mend", 9, 8);
            Eq((hurt.hp, p.mana, p.stock["crystal"]), (60.0, 485.0, 3.0), "Mend: 15 mana, no crystal");
            Cast(s, "regrowth", 8, 9);
            Eq(p.stock["crystal"], 2.0, "tier 3 takes 1");
            Cast(s, "sanctuary", 8, 8);
            Eq(p.stock["crystal"], 0.0, "tier 4 takes 2");
            p.casts = 0;
            Refused(s, new Act { type = "cast", spell = "regrowth", x = 7, y = 8 }, "Needs 1 crystal");
            p.stock["crystal"] = 1;
            Refused(s, new Act { type = "cast", spell = "sanctuary", x = 8, y = 8 }, "Needs 2 crystal");
            p.casts = 9;
            Refused(s, new Act { type = "cast", spell = "mend", x = 9, y = 8 }, "No casts left this turn");
            p.casts = 0; p.mana = 3;
            Refused(s, new Act { type = "cast", spell = "mend", x = 9, y = 8 }, "Needs 15 mana");
        });
        Test("crystal: one notice when a spell falls out of reach for want of it, and one when it can be cast again", () =>
        {
            var s = Field(); Mage(s, 0, "regrowth", "sanctuary", "meteor"); var p = s.players[0]; p.stock["crystal"] = 3;
            Cast(s, "sanctuary", 8, 8);
            Log1(s, 0, "^Too little crystal for Sanctuary, Meteor: they cannot be cast until more comes in \\(you hold 1\\)$");
            Cast(s, "regrowth", 8, 9);
            Log1(s, 0, "^Too little crystal for Regrowth, Sanctuary, Meteor: they cannot be cast until more comes in \\(you hold none\\)$");
            s.turn++;
            p.stock["crystal"] = 1; crystalNews(s, 0, 0);
            Log1(s, 0, "^Crystal in store: Regrowth can be cast again$");
            p.stock["crystal"] = 2; crystalNews(s, 0, 1);
            Log1(s, 0, "^Crystal in store: Regrowth, Sanctuary, Meteor can be cast again$");
            Eq(Logs(s, 0, "^Crystal in store").Count, 1, "one notice for the turn");
            // crystal coming in with the turn is told the same way
            var u = Field(); Mage(u, 0, "regrowth"); u.players[0].stock["crystal"] = 0;
            T(u, 9, 8).resource = "crystal"; T(u, 9, 8).improvement = "well";
            True(stockIncome(u, 0)["crystal"] > 0, "the set-up: a crystal well brings crystal in");
            startTurn(u, 0);
            Log1(u, 0, "^Crystal in store: Regrowth can be cast again$");
        });
        Test("Regrowth (Life 3): mends a pillaged improvement or raises a forest on bare ground inside your borders; +1 food there for 10 turns", () =>
        {
            var s = Field(); Mage(s, 0, "regrowth");
            var farm = T(s, 9, 8); farm.improvement = "farm"; farm.pillaged = true;
            double bare = tileYield(s, 0, T(s, 7, 8))["food"];
            Cast(s, "regrowth", 9, 8);
            Eq((farm.pillaged, farm.regrown), (false, (int?)(s.turn + 10)), "the farm is mended");
            Cast(s, "regrowth", 7, 8);
            Eq(T(s, 7, 8).feature, "forest", "a forest rises");
            var plain = new Tile { terrain = "grassland", feature = "forest" };
            Eq(tileYield(s, 0, T(s, 7, 8))["food"], tileYield(s, 0, plain)["food"] + 1, "+1 food over a plain forest");
            True(bare >= 0, "set-up");
            s.turn += 10; Eq(tileYield(s, 0, T(s, 7, 8))["food"], tileYield(s, 0, plain)["food"] + 1, "through its tenth turn");
            s.turn += 1; Eq(tileYield(s, 0, T(s, 7, 8))["food"], tileYield(s, 0, plain)["food"], "then no more");
            s.turn -= 11;
            Refused(s, new Act { type = "cast", spell = "regrowth", x = 7, y = 8 }, "Already regrown");
            Refused(s, new Act { type = "cast", spell = "regrowth", x = 11, y = 8 }, "Choose open land inside your borders");
            T(s, 8, 7).improvement = "farm"; s.players[0].casts = 0;
            Refused(s, new Act { type = "cast", spell = "regrowth", x = 8, y = 7 }, "Nothing to mend, heal or regrow here");
        });
        Test("Sanctuary (Life 4): for 8 turns the city cannot lose loyalty and heals your units in and beside it by 20", () =>
        {
            var s = Field(); Mage(s, 0, "sanctuary");
            var far = C(s, 0, 8, 12); far.loyalty = 50;
            s.players[0].turmoilUntil = s.turn + 30;
            True(loyaltyLines(s, far).total < 0, "the set-up: its loyalty is draining");
            Cast(s, "sanctuary", 8, 12);
            Eq(far.sanctuaryUntil, (int?)(s.turn + 8), "until");
            var l = loyaltyLines(s, far);
            Eq(l.total, 0.0, "nothing wears it down"); True(LineOf(l.lines, "Sanctuary") > 0, "the line that says why");
            addLoyalty(s, far, -15); Eq(far.loyalty, 50.0, "nor can it be pushed down");
            addLoyalty(s, far, 5); Eq(far.loyalty, 55.0, "though it may rise");
            var u = U(s, 0, "warrior", 9, 12); u.hp = 50; u.moved = true;
            var away = U(s, 0, "warrior", 12, 12); away.hp = 50; away.moved = true;
            startTurn(s, 0);
            Eq((u.hp, away.hp), (70.0, 50.0), "healed beside it, not away from it");
            Refused(s, new Act { type = "cast", spell = "sanctuary", x = 8, y = 12 }, "Already a sanctuary");
            s.turn += 9;
            True(loyaltyLines(s, far).total < 0, "after 8 turns it is over");
        });
        Test("Hallow (Life mastery): dread falls by 10 and your taint by 15; rivals who know you are told; 20 turns before it can be cast again", () =>
        {
            var s = Field(); Mage(s, 0, "hallow"); s.dark.dread = 40; s.dark.band = 1; s.players[0].taint = 20; s.players[1].taint = 7;
            Cast(s, "hallow");
            Eq((s.dark.dread, s.players[0].taint, s.players[1].taint), (30.0, 5.0, 7.0), "dread and taint");
            Log1(s, 1, "^The Ardeni have hallowed the land: dread falls by 10$");
            s.players[0].casts = 0;
            Refused(s, new Act { type = "cast", spell = "hallow" }, $"Ready again on turn {s.turn + 20}");
            s.turn += 20; s.players[0].casts = 0;
            Eq(canDo(s, new Act { type = "cast", spell = "hallow" }), null, "after the cooldown");
            s.dark.dread = 0; s.players[0].taint = 0;
            Refused(s, new Act { type = "cast", spell = "hallow" }, "There is no dread to lift");
            s.dark.fallen = true;
            Refused(s, new Act { type = "cast", spell = "hallow" }, "The dark power is gone");
        });
        Test("Flame wall (Flame 3): a line of 3 tiles burns for 5 turns; enemy soldiers who step onto it take 20", () =>
        {
            var s = Field(); Mage(s, 0, "flamewall");
            Cast(s, "flamewall", 11, 8);
            Eq(string.Join(",", s.fires[0].tiles.OrderBy(i => i)), string.Join(",", new[] { idx(s, 10, 8), idx(s, 11, 8), idx(s, 12, 8) }), "the three tiles");
            var foe = U(s, 1, "warrior", 13, 8);
            enter(s, foe, idx(s, 12, 8));
            Eq(foe.hp, 80.0, "an enemy soldier is burned");
            Log1(s, 1, "was burned by a wall of flame$");
            var mine = U(s, 0, "warrior", 10, 9); enter(s, mine, idx(s, 10, 8)); Eq(mine.hp, 100.0, "your own are not");
            var civ = U(s, 1, "builder", 13, 9); enter(s, civ, idx(s, 11, 8)); Eq(civ.hp, 100.0, "nor civilians");
            var weak = U(s, 1, "warrior", 13, 7); weak.hp = 15; enter(s, weak, idx(s, 12, 8));
            True(!s.units.Contains(weak), "a soldier with 15 left dies in it");
            Log1(s, 1, "was lost to a wall of flame$");
            var raider = U(s, NEUTRAL, "warrior", 11, 9); raider.roams = "raider"; enter(s, raider, idx(s, 11, 8)); Eq(raider.hp, 80.0, "the wild burns too");
            Refused(s, new Act { type = "cast", spell = "flamewall", x = 11, y = 8 }, "No casts left this turn");
            s.players[0].casts = 0;
            Refused(s, new Act { type = "cast", spell = "flamewall", x = 11, y = 8 }, "Already burning");
            s.turn += 4; True(burning(s, idx(s, 11, 8)), "still burning on its fifth turn");
            s.turn += 1; True(!burning(s, idx(s, 11, 8)), "out on the sixth");
            neutralRound(s); Eq(s.fires.Count, 0, "and cleared away");
        });
        Test("Meteor (Flame 4): 40 to enemy soldiers on a tile and 15 to those beside it; an enemy city loses as much from its defences", () =>
        {
            var s = Field(); Mage(s, 0, "meteor");
            var a = U(s, 1, "warrior", 11, 8); var b = U(s, 1, "warrior", 12, 8); var c = U(s, 1, "warrior", 11, 10); var mine = U(s, 0, "warrior", 10, 8);
            var civ = U(s, 1, "builder", 12, 8);
            Cast(s, "meteor", 11, 8);
            Eq((a.hp, b.hp, c.hp, mine.hp, civ.hp), (60.0, 85.0, 100.0, 100.0, 100.0), "the blast");
            var hero = U(s, 0, "warlord", 17, 8);
            var city = s.cities.First(x => x.owner == 1); double hp = city.hp;
            Cast(s, "meteor", 20, 8);
            Eq(city.hp, hp - 40, "the city's defences");
            Log1(s, 1, "^A meteor called by the Ardeni has struck");
            s.players[0].casts = 0;
            Refused(s, new Act { type = "cast", spell = "meteor", x = 8, y = 10 }, "Nothing of an enemy there");
            s.wars.Clear(); s.players[0].casts = 0;
            Refused(s, new Act { type = "cast", spell = "meteor", x = 20, y = 8 }, "Nothing of an enemy there");
            True(s.units.Contains(hero), "set-up");
        });
        Test("Warcall (Flame mastery): all your units fight at +5 for 3 turns", () =>
        {
            var s = Field(); Mage(s, 0, "warcall");
            var u = U(s, 0, "warrior", 10, 8); var t = U(s, 1, "warrior", 11, 8);
            bool call() => previewAttack(s, u, t).attLines.Any(l => l.Item1 == "Warcall" && l.Item2 == 5) && previewAttack(s, t, u).defLines.Any(l => l.Item1 == "Warcall" && l.Item2 == 5);
            Eq(call(), false, "before");
            Cast(s, "warcall");
            Eq(call(), true, "the turn it is cast"); s.turn += 2; Eq(call(), true, "its third turn"); s.turn += 1; Eq(call(), false, "then over");
            Eq(previewAttack(s, t, u).attLines.Any(l => l.Item1 == "Warcall"), false, "the enemy gains nothing");
            s.turn -= 3; s.players[0].casts = 0; s.players[0].cooldown.Remove("warcall");
            Refused(s, new Act { type = "cast", spell = "warcall" }, "Your units already answer the call");
        });
        Test("Veil (Sight 2): your units within 2 tiles go unseen for 3 turns, except from the next tile", () =>
        {
            var s = Field(); Mage(s, 0, "veil");
            var u = U(s, 0, "warrior", 12, 8); var farOff = U(s, 0, "warrior", 9, 12);
            var watcher = U(s, 1, "warrior", 14, 8);
            Eq(canSeeUnit(s, 1, u), true, "seen before");
            Cast(s, "veil", 12, 8);
            Eq((u.veiled, farOff.veiled), ((int?)(s.turn + 2), (int?)null), "who is veiled");
            Eq(canSeeUnit(s, 1, u), false, "unseen from 2 tiles");
            Eq(attackBlock(s, watcher, u), "Target is not visible", "and so cannot be attacked from afar");
            watcher.x = 13; Eq(canSeeUnit(s, 1, u), true, "seen from the next tile");
            watcher.x = 14; Eq(canSeeUnit(s, 0, u), true, "its owner always sees it");
            s.turn += 2; Eq(canSeeUnit(s, 1, u), false, "its third turn"); s.turn += 1; Eq(canSeeUnit(s, 1, u), true, "then seen again");
            startTurn(s, 0); Eq(u.veiled, null, "the mark is cleared");
            Refused(s, new Act { type = "cast", spell = "veil", x = 8, y = 5 }, "None of your units there to veil");
        });
        Test("Scry (Sight 3): a rival city you have found opens that realm's stocks, study and opinions to you for 10 turns", () =>
        {
            var s = Field(); Mage(s, 0, "scry");
            Eq(scries(s, 0, 1), false, "before");
            Eq(string.Join(",", spellTiles(s, 0, "scry").OrderBy(i => i)), string.Join(",", new[] { idx(s, 20, 8), idx(s, 8, 20) }.OrderBy(i => i)), "any rival city found, however far");
            Cast(s, "scry", 20, 8);
            Eq((scries(s, 0, 1), scries(s, 0, 2), scries(s, 1, 0)), (true, false, false), "who is watched");
            True(rivalView(s, 0, 1).scried, "the opinion view says so");
            s.players[0].casts = 0;
            Refused(s, new Act { type = "cast", spell = "scry", x = 20, y = 8 }, "Already watched");
            Refused(s, new Act { type = "cast", spell = "scry", x = 21, y = 8 }, "Choose a rival city you have found");
            s.turn += 9; Eq(scries(s, 0, 1), true, "its tenth turn"); s.turn += 1; Eq(scries(s, 0, 1), false, "then over");
            s.players[0].explored[idx(s, 8, 20)] = 0; s.players[0].casts = 0;
            Refused(s, new Act { type = "cast", spell = "scry", x = 8, y = 20 }, "Choose a rival city you have found");
        });
        Test("Sway (Sight 4): a rival city in reach loses 15 loyalty; they are told where, and remember it (-10)", () =>
        {
            var s = Field(); Mage(s, 0, "sway");
            var c = C(s, 1, 12, 8); c.loyalty = 40;
            Cast(s, "sway", 12, 8);
            Eq(c.loyalty, 25.0, "loyalty");
            var n = Log1(s, 1, "^The Ardeni have swayed .*: its loyalty falls by 15, and it is now restless$");
            Eq((n.x, n.y, n.alert), ((int?)12, (int?)8, true), "an alert at the city, since it turned restless");
            Eq(LineOf(opinionLines(s, 1, 0), "Swayed a city"), -10.0, "remembered");
            s.players[0].casts = 0;
            Refused(s, new Act { type = "cast", spell = "sway", x = 12, y = 8 }, $"Ready again on turn {s.turn + 5}");
            s.players[0].cooldown.Remove("sway");
            Refused(s, new Act { type = "cast", spell = "sway", x = 20, y = 8 }, "Out of reach: within 4 tiles of your city, Sanctum or hero");
            Refused(s, new Act { type = "cast", spell = "sway", x = 8, y = 8 }, "Choose a rival’s city");
            c.sanctuaryUntil = s.turn + 3;
            Refused(s, new Act { type = "cast", spell = "sway", x = 12, y = 8 }, "A sanctuary shields that city");
        });
        Test("Foresight (Sight mastery): for 10 turns your units defend at +3 and nothing hides from you", () =>
        {
            var s = Field(); Mage(s, 0, "foresight");
            var mine = U(s, 0, "warrior", 10, 8); var foe = U(s, 1, "warrior", 12, 8); foe.veiled = s.turn + 5;
            Eq(canSeeUnit(s, 0, foe), false, "a veiled enemy 2 tiles off is unseen");
            Cast(s, "foresight");
            Eq(foresees(s, 0), true, "in force");
            Eq(canSeeUnit(s, 0, foe), true, "now seen");
            True(previewAttack(s, foe, mine).defLines.Any(l => l.Item1 == "Foresight" && l.Item2 == 3), "+3 in defence");
            Eq(previewAttack(s, mine, foe).attLines.Any(l => l.Item1 == "Foresight"), false, "nothing in attack");
            s.turn += 9; Eq(foresees(s, 0), true, "its tenth turn"); s.turn += 1; Eq(foresees(s, 0), false, "then over");
        });
        Test("Wither (Shadow 1): ruins an improvement on the land of a realm you are at war with; +1 dread", () =>
        {
            var s = Field(); Mage(s, 0, "wither");
            var c = C(s, 1, 12, 8); var t = T(s, 11, 8); t.improvement = "farm";
            Cast(s, "wither", 11, 8);
            Eq((t.pillaged, s.dark.dread, s.players[0].taint), (true, 1.0, 1.0), "the farm, and the price");
            var n = Log1(s, 1, "^A spell of the Ardeni has withered your farm$"); Eq((n.x, n.y), ((int?)11, (int?)8), "where");
            Refused(s, new Act { type = "cast", spell = "wither", x = 11, y = 8 }, "No improvement to ruin there");
            t.pillaged = false; s.wars.Clear();
            Refused(s, new Act { type = "cast", spell = "wither", x = 11, y = 8 }, "Choose land of a realm you are at war with");
            True(c.owner == 1, "set-up");
        });
        Test("Raise thrall (Shadow 3): a thrall fights for you for 10 turns at no upkeep, then crumbles; +3 dread", () =>
        {
            var s = Field(); Mage(s, 0, "raisethrall"); s.players[0].techs.Add("bronze");
            double before = upkeep(s, 0).gold;
            Cast(s, "raisethrall", 9, 8);
            var th = s.units.Single(u => u.owner == 0 && u.bound != null);
            Eq((th.x, th.y, th.bound, s.dark.dread, s.players[0].taint), (9, 8, (int?)(s.turn + 9), 3.0, 3.0), "the thrall, and the price");
            Eq(upkeep(s, 0).gold, before, "it costs no upkeep");
            Eq(stockDraw(s, 0).Values.Sum(), 0.0, "and draws no stock");
            s.players[0].casts = 0;
            Refused(s, new Act { type = "cast", spell = "raisethrall", x = 9, y = 8 }, "Needs open ground with no one on it");
            s.turn += 9; startTurn(s, 0); True(s.units.Contains(th), "it serves through its tenth turn");
            s.turn += 1; startTurn(s, 0); True(!s.units.Contains(th), "then it is gone");
            var n = Log1(s, 0, "^A thrall bound to you has crumbled$"); Eq((n.x, n.y), ((int?)9, (int?)8), "where it stood");
        });
        Test("Blight (Shadow 4): a rival city in reach loses half its food for 6 turns; they remember it (-15); +5 dread", () =>
        {
            var s = Field(); Mage(s, 0, "blight"); s.wars.Clear();
            var c = C(s, 1, 12, 8);
            double food = cityYields(s, c).total["food"];
            True(food >= 2, "the set-up: the city grows food");
            Cast(s, "blight", 12, 8);
            var y = cityYields(s, c);
            True(LineOf(y.lines["food"], "Blight") < 0, "the line that says why");
            True(y.total["food"] <= Math.Ceiling(food / 2) && y.total["food"] < food, $"about half the food is lost ({food} before, {y.total["food"]} after)");
            Eq((s.dark.dread, s.players[0].taint), (5.0, 5.0), "the price");
            Eq(LineOf(opinionLines(s, 1, 0), "Blighted a city"), -15.0, "remembered");
            var n = Log1(s, 1, "is blighted by the Ardeni: half its food is lost for 6 turns$"); Eq((n.x, n.y), ((int?)12, (int?)8), "where");
            s.players[0].casts = 0;
            Refused(s, new Act { type = "cast", spell = "blight", x = 12, y = 8 }, "Already blighted");
            s.turn += 7; Eq(cityYields(s, c).total["food"], food, "after 6 turns the blight lifts");
        });
        Test("Dominion (Shadow mastery): up to 3 roaming thralls within 3 tiles fight for you for 5 turns, then crumble; +8 dread", () =>
        {
            var s = Field(); Mage(s, 0, "dominion");
            var ths = new List<Unit>();
            foreach (var (x, y) in new[] { (10, 8), (11, 8), (10, 9), (11, 9), (5, 14) }) { var th = U(s, NEUTRAL, "warrior", x, y); th.roams = "thrall"; ths.Add(th); }
            var raider = U(s, NEUTRAL, "warrior", 9, 9); raider.roams = "raider";
            Cast(s, "dominion", 10, 8);
            Eq(ths.Count(t => t.owner == 0), 3, "three are taken");
            True(ths.Where(t => t.owner == 0).All(t => t.bound == s.turn + 4 && t.roams == null), "bound for 5 turns, no longer roaming");
            Eq((raider.owner, ths[4].owner), (NEUTRAL, NEUTRAL), "raiders and far thralls are untouched");
            Eq((s.dark.dread, s.players[0].taint), (8.0, 8.0), "the price");
            s.players[0].casts = 0;
            Refused(s, new Act { type = "cast", spell = "dominion", x = 10, y = 8 }, $"Ready again on turn {s.turn + 15}");
            s.turn += 5; startTurn(s, 0);
            Eq(s.units.Count(u => u.owner == 0 && u.bound != null), 0, "they crumble");
            Log1(s, 0, "^3 thralls bound to you have crumbled$");
            var e = Field(); Mage(e, 0, "dominion");
            Refused(e, new Act { type = "cast", spell = "dominion", x = 10, y = 8 }, "No thralls near that spot");
        });
        Test("the first six spells still do what they did, from their places in the tree", () =>
        {
            var s = Field(); Mage(s, 0, "mend", "harvest", "firebolt", "haste", "farsight", "banish");
            var u = U(s, 0, "warrior", 9, 8); u.hp = 30; double moves = u.moves;
            Cast(s, "mend", 9, 8); Eq(u.hp, 70.0, "Mend heals 40");
            Cast(s, "haste", 9, 8); Eq(u.moves, moves + 2, "Haste gives 2 moves");
            Cast(s, "harvest", 8, 8); Eq(s.cities[0].blessedUntil, (int?)(s.turn + 8), "Harvest blessing lasts 8 turns");
            var foe = U(s, 1, "warrior", 11, 8); Cast(s, "firebolt", 11, 8); Eq(foe.hp, 70.0, "Firebolt does 30");
            var r = U(s, NEUTRAL, "warrior", 10, 10); r.roams = "raider"; Cast(s, "banish", 10, 10); True(!s.units.Contains(r), "Banish destroys a raider");
            s.dark.dread = 10; var th = U(s, NEUTRAL, "warrior", 10, 10); th.roams = "thrall"; Cast(s, "banish", 10, 10); Eq(s.dark.dread, 9.0, "a thrall banished lowers dread by 1");
            for (int i = 0; i < s.players[0].explored.Count; i++) s.players[0].explored[i] = 0;
            Cast(s, "farsight", 12, 8); True(s.players[0].explored[idx(s, 16, 8)] != 0 && s.players[0].explored[idx(s, 18, 8)] == 0, "Farsight maps 4 tiles around");
            Eq((SPELL_BY_ID["mend"].school, SPELL_BY_ID["harvest"].school, SPELL_BY_ID["firebolt"].school, SPELL_BY_ID["haste"].school, SPELL_BY_ID["farsight"].school, SPELL_BY_ID["banish"].school),
                ("life", "life", "flame", "flame", "sight", "shadow"), "their schools");
        });
    }

    // ================= notifications =================
    static void Notices()
    {
        Test("notice: opinion crossing into hostile (alert), into friendly, and back; several rivals in one notice", () =>
        {
            var s = Met();
            Recall(s, 1, 0, "war", -40); Recall(s, 2, 0, "war", -40);
            opinionRound(s);
            var n = Log1(s, 0, "^The Sylvaren and the Gorrakh have each turned hostile toward you: they will be quick to war and will not trade$");
            Eq(n.alert, true, "hostility is an alert");
            var seat = s.cities.First(c => c.owner == 1);
            Eq((n.x, n.y), ((int?)seat.x, (int?)seat.y), "it points at the first realm's seat");
            s.turn++; opinionRound(s);
            Eq(Logs(s, 0, "turned hostile").Count, 1, "told once, not every turn");
            s.turn += 9; opinionRound(s);
            Eq(Logs(s, 0, "turned hostile").Count, 1, "still hostile at -30");
            s.turn += 1; opinionRound(s);
            Log1(s, 0, "^The Sylvaren and the Gorrakh no longer feel strongly about you$");
            s.memories.Clear(); Recall(s, 1, 0, "gift", 25); Recall(s, 1, 0, "trade", 10); s.turn++;
            opinionRound(s);
            Eq(Log1(s, 0, "^The Sylvaren now think well of you: a pact can be offered$").alert, false, "good news is not an alert");
            Eq(s.log.Count(l => l.player == 1 || l.player == 2), 0, "the others hear nothing of it");
        });
        Test("notice: gifts of gold received in one turn are one notice", () =>
        {
            var s = Met(); s.players[0].gold = 500; s.players[2].gold = 500;
            applyAction(s, new Act { type = "giftGold", player = 1, gold = 50 });
            Log1(s, 1, "^The Ardeni have sent you a gift of 50 gold$");
            Log1(s, 0, "^You sent the Sylvaren a gift of 50 gold$");
            s.current = 2;
            applyAction(s, new Act { type = "giftGold", player = 1, gold = 70 });
            Log1(s, 1, "^2 gifts of gold have reached you this turn$");
            Eq(Logs(s, 1, "gift").Count, 1, "one notice");
        });
        Test("notice: pacts offered by several realms in one turn are one notice", () =>
        {
            var s = Met(); s.players[1].ai = false;
            Recall(s, 1, 0, "gift", 25); Recall(s, 1, 0, "trade", 10); Recall(s, 1, 2, "gift", 25); Recall(s, 1, 2, "trade", 10);
            applyAction(s, new Act { type = "pact", player = 1 });
            s.current = 2; applyAction(s, new Act { type = "pact", player = 1 });
            True(Log1(s, 1, "^The Ardeni and the Gorrakh offer a pact, 30 turns without war: answer in Realm$").alert, "one alert naming both");
        });
        Test("notice: every dread threshold alerts every living realm once, saying what it now does, and points at the Citadel while it stands", () =>
        {
            var s = Met(); s.players[2].alive = false;
            for (int k = 0; k < 4; k++)
            {
                addDread(s, 25);
                foreach (int pid in new[] { 0, 1 })
                {
                    var n = Log1(s, pid, $"^Dread has reached {DREAD_AT[k]}: ");
                    True(n.alert, "an alert"); True(n.text == DREAD_STEPS[k].rises && n.text.Length > 30, "it says what the threshold does");
                }
                Eq(Logs(s, 2, "Dread").Count, 0, "the fallen are told nothing");
                if (k == 1) { s.turn++; neutralRound(s); s.dark.dread = 50; }
                if (k == 2) { var c = cityById(s, s.dark.city!.Value)!; var n = Log1(s, 0, "^Dread has reached 75"); Eq((n.x, n.y), ((int?)c.x, (int?)c.y), "it points at the Citadel"); }
            }
            foreach (var d in DREAD_STEPS) True(d.effect.Length > 10 && d.falls.Length > 10 && d.name.Length > 0, "each threshold is described");
        });
    }

    // ================= the interface =================
    static void Views()
    {
        Test("view: the spell tree lists schools and spells with cost, tier, text and state, and the study in hand with turns left", () =>
        {
            var s = World(new[] { "elves", "humans" }); C(s, 0, 5, 5); s.players[0].school = "life"; s.players[0].school2 = "flame";
            var v = spellTree(s, 0);
            Eq((v.open, v.closedWhy, v.tierOpen, v.idle), (false, "Spell study opens with the First Circle", 0, false), "closed before Rites");
            Eq(v.schools.Count, 4, "schools"); True(v.schools.All(sc => sc.spells.Count == 7 && sc.name.Length > 0 && sc.desc.Length > 0), "seven spells each, described");
            Eq(v.schools[0].spells[0].why, "Needs the First Circle", "why locked");
            Tech(s, 0, "rites"); var p = s.players[0]; p.spells.Add("mend"); p.study = "harvest"; p.studyPts = 8; p.mana = 40;
            v = spellTree(s, 0);
            var life = v.schools[0];
            Eq((v.open, v.tierOpen, v.nextTier, v.study, v.studyName, v.studyPts, v.studyCost, v.rate, v.turnsLeft, v.idle), (true, 2, "The Third Circle opens tier 3", "harvest", "Harvest blessing", 8.0, 38.0, 1.0, 30, false), "the study in hand");
            Eq((life.affinity, life.studied, life.mastered, v.schools[1].affinity), (true, 1, false, false), "the school");
            Eq(string.Join(",", life.spells.Select(x => x.state)), "studied,studying,locked,locked,locked,locked,locked", "states in Life");
            Eq(string.Join("|", life.spells.Select(x => x.why)), "||Needs Harvest blessing first|Tier 3 needs the Third Circle|Tier 3 needs the Third Circle|Tier 4 needs the Fifth Circle|Tier 4 needs the Fifth Circle", "why each is locked");
            Eq(string.Join(",", v.schools[1].spells.Select(x => x.state)), "available,locked,locked,locked,locked,locked,locked", "states in Flame");
            Eq(v.schools[1].spells[1].why, "Needs Firebolt first", "the spell before");
            var mend = life.spells[0];
            Eq((mend.name, mend.tier, mend.studyCost, mend.mana, mend.crystal, mend.castable, mend.castWhy, mend.turns), ("Mend", 1, 15.0, 15.0, 0, true, (string?)null, 0), "a studied spell");
            Eq((life.spells[1].progress, life.spells[1].turns, life.spells[6].mastery, life.spells[6].crystal, life.spells[6].cooldown), (8.0, 30, true, 2, 20), "progress and turns");
            True(life.spells[3].turns > life.spells[2].turns && life.spells[2].turns > life.spells[1].turns, "each spell further down takes longer to reach");
            Eq((v.schools[3].spells[6].dread, v.schools[3].spells[6].def.id), (8.0, "dominion"), "dread shown on Shadow spells");
            p.mana = 5; Eq(spellView(s, 0, "mend").castWhy, "Needs 15 mana", "why a studied spell cannot be cast");
            p.study = null; Eq(spellTree(s, 0).idle, true, "idle when nothing is chosen and something could be");
        });
        Test("view: each rival's opinion with its lines, whether a gift or a pact is possible, and why not", () =>
        {
            var s = Met(); s.players[0].gold = 120;
            var all = opinionView(s, 0);
            Eq(string.Join(",", all.Select(r => r.id)), "1,2", "every other realm");
            var r = all[0];
            Eq((r.name, r.met, r.opinion, r.mood, r.canGift, r.giftUseful, r.canPact, r.pactWhy), ("Sylvaren", true, 0.0, "neutral", true, 120, false, "They do not think well enough of you: a pact needs +30 (now 0)"), "a stranger");
            applyAction(s, new Act { type = "giftGold", player = 1, gold = 120 }); Recall(s, 1, 0, "trade", 20); Recall(s, 1, 0, "settled", -10);
            r = rivalView(s, 0, 1);
            Eq((r.access, r.lines.Count), (1, 0), "met only: the total, not what makes it up");
            s.embassies.Add(new Embassy { from = 0, at = 1, turn = s.turn });
            r = rivalView(s, 0, 1);
            Eq((r.opinion, r.mood, r.canPact, r.giftStanding, r.canGift, r.giftWhy), (22.0, "warm", false, 12.0, false, "Needs 10 gold"), "after a gift");
            Eq(string.Join("|", r.lines.Select(l => $"{l.label} {l.n}")), "Settled by the border -10|Trade 20|Gifts of gold 12", "the lines, worst first");
            s.players[0].gold = 1000; r = rivalView(s, 0, 1);
            Eq((r.canGift, r.giftUseful), (true, 130), "gifts worth sending: up to the cap of +25");
            applyAction(s, new Act { type = "giftGold", player = 1, gold = 130 });
            r = rivalView(s, 0, 1);
            Eq((r.opinion, r.mood, r.canPact, r.pactWhy, r.canGift, r.giftWhy, r.giftUseful), (35.0, "friendly", true, (string?)null, false, "Gifts can do no more: they fade in time", 0), "at the cap");
            s.players[1].ai = true; applyAction(s, new Act { type = "pact", player = 1 });
            r = rivalView(s, 0, 1);
            Eq((r.pactUntil, r.canPact, r.warBreaksPact), (s.turn + 30, false, true), "under a pact");
            True(r.warWarning!.Contains("100 worse") && r.warWarning.Contains("20 worse"), "the warning says what breaking it costs");
            s.wars.Add(new War { a = 0, b = 2, since = 0 });
            r = rivalView(s, 0, 2);
            Eq((r.atWar, r.canGift, r.giftWhy, r.canPact, r.pactWhy), (true, false, "You are at war with them", false, "You are at war with them"), "at war");
            var u = World(new[] { "humans", "elves" }, 30, 24, true); C(u, 0, 5, 5); C(u, 1, 20, 15);
            r = rivalView(u, 0, 1);
            Eq((r.met, r.canGift, r.giftWhy, r.lines.Count), (false, false, "You have not met them", 0), "unmet");
            s.players[1].ai = false; s.pacts.Clear(); s.current = 1; Recall(s, 0, 1, "gift", 25); Recall(s, 0, 1, "trade", 10);
            applyAction(s, new Act { type = "pact", player = 0 });
            Eq(rivalView(s, 0, 1).pactOffered, true, "an offer waiting is shown");
        });
        Test("view: the dread meter gives the value, each threshold with its effect, and the player's own taint", () =>
        {
            var s = Met();
            var v = dreadView(s, 0);
            Eq((v.value, v.max, v.next, v.taint, v.citadel, v.fallen, v.every), (0.0, 100.0, 25, 0.0, false, false, MAP_SIZES[s.size].dreadEvery), "at the start");
            Eq(string.Join(",", v.steps.Select(x => x.at)), "25,50,75,100", "the thresholds");
            True(v.steps.All(x => x.name.Length > 0 && x.effect.Length > 10 && !x.inForce && !x.reached), "each with its name and effect, none in force");
            True(v.causes.Count >= 7 && v.causes.Any(l => l.n < 0) && v.causes.Any(l => l.n > 0), "what feeds and what lowers it");
            addDread(s, 60, 1); s.turn++; neutralRound(s);
            v = dreadView(s, 0);
            True(v.value >= 60 && v.next == 75 && v.citadel && v.citadelX != null, "at 60 with the Citadel up");
            Eq(string.Join(",", v.steps.Select(x => x.inForce)), "True,True,False,False", "in force");
            Eq((v.taint, v.worstTaint, v.mostTainted, v.leastTainted), (0.0, 60.0, false, true), "taint");
            True(v.taintText.Contains("least tainted") && v.summary.Contains("at 75"), "the words");
            var w = dreadView(s, 1);
            Eq((w.taint, w.mostTainted, w.leastTainted), (60.0, true, false), "the tainted realm");
            True(w.taintText.Contains("thralls seek out your cities"), "its words");
            s.dark.fallen = true; s.dark.city = null; s.dark.dread = 0; s.dark.band = 0;
            True(dreadView(s, 0).summary.Contains("thrown down") && dreadView(s, 0).steps.All(x => !x.inForce), "after the Citadel falls");
        });
    }

    // ================= the computer players =================
    /// A realm run by the computer in the age of Kingdoms, with a rival's city close by land and an army to take it.
    static State Front(int soldiers, string race = "humans")
    {
        var s = World(new[] { race, "elves", "orcs" }, 34, 24, true);
        s.turn = 40; s.players[0].ai = true;
        C(s, 0, 8, 8, 5); C(s, 1, 16, 8, 3); C(s, 2, 8, 20, 3);
        // turn 40 stood in the second age of the world; the age now follows the Circles
        foreach (var p in s.players) { for (int i = 0; i < p.explored.Count; i++) p.explored[i] = 1; p.circle = 2; }
        for (int k = 0; k < soldiers; k++) U(s, 0, "warrior", 9 + k % 3, 7 + k / 3);
        U(s, 1, "warrior", 16, 8); U(s, 2, "warrior", 8, 20);
        return s;
    }
    static void Computer()
    {
        Test("computer: studies as soon as it can, its own school first", () =>
        {
            foreach (var (race, first) in new[] { ("elves", "mend"), ("orcs", "firebolt"), ("humans", "farsight"), ("darkelves", "wither"), ("lizardfolk", "mend"), ("drakkull", "firebolt"), ("dwarves", "firebolt"), ("halflings", "farsight") })
            {
                var s = World(new[] { race, "humans" }, 30, 24, true); s.players[0].ai = true; C(s, 0, 5, 5); C(s, 1, 20, 15); Tech(s, 0, "rites");
                var acts = AiTurn(s);
                Eq(acts.FirstOrDefault(a => a.type == "study")?.spell, first, $"{race} begin with");
                Eq(s.players[0].study, first, $"{race} are studying");
            }
        });
        Test("computer: by situation: Life when dread is high, Flame at war, and not Shadow once the world is dark", () =>
        {
            // a realm on its race's path with a second path (the second decides what it can turn to)
            State bare(string race, Action<State>? set = null, string second = "life")
            {
                var s = World(new[] { race, "elves" }, 30, 24, true); s.players[0].ai = true; C(s, 0, 5, 5); C(s, 1, 20, 15); Tech(s, 0, "rites");
                s.players[0].school = AFFINITY[race]; s.players[0].school2 = second;
                // its own school is studied as far as it can be for now
                s.players[0].spells.AddRange(schoolSpells(AFFINITY[race]).Where(d => d.tier <= 2).Select(d => d.id));
                set?.Invoke(s);
                return s;
            }
            string? pick(State s) => AiTurn(s).FirstOrDefault(a => a.type == "study")?.spell;
            Eq(pick(bare("humans", s => { s.dark.dread = 55; })), "mend", "humans with dread at 55");
            Eq(pick(bare("humans", s => { s.wars.Add(new War { a = 0, b = 1, since = s.turn }); }, "flame")), "firebolt", "humans at war");
            var dark = World(new[] { "darkelves", "elves" }, 30, 24, true); dark.players[0].ai = true; C(dark, 0, 5, 5); C(dark, 1, 20, 15); Tech(dark, 0, "rites");
            dark.players[0].school = "shadow"; dark.players[0].school2 = "life";
            dark.dark.dread = 65;
            True(SPELL_BY_ID[pick(dark)!].school != "shadow", "dark elves leave Shadow alone at 65 dread");
        });
        Test("computer: casts what it has studied, lifts dread when it is high, and holds back Shadow when it is", () =>
        {
            var s = Front(2); Mage(s, 0, "mend", "hallow", "raisethrall", "wither");
            s.dark.dread = 45; s.units.First(u => u.owner == 0).hp = 30;
            var acts = AiTurn(s);
            True(acts.Any(a => a.type == "cast" && a.spell == "hallow"), "Hallow at 45 dread");
            Eq(s.dark.dread, 35.0, "dread is lifted");
            var m = Front(2); Mage(m, 0, "mend"); m.units.First(u => u.owner == 0).hp = 30;
            True(AiTurn(m).Any(a => a.type == "cast" && a.spell == "mend"), "Mend on a wounded soldier");
            State siege(double dread)
            {
                var w = Front(1); Mage(w, 0, "raisethrall"); w.dark.dread = dread; w.dark.band = dread >= 75 ? 3 : dread >= 50 ? 2 : dread >= 25 ? 1 : 0;
                w.wars.Add(new War { a = 0, b = 1, since = w.turn - 2 });
                U(w, 1, "warrior", 10, 9); U(w, 1, "warrior", 10, 10);
                return w;
            }
            True(AiTurn(siege(10)).Any(a => a.type == "cast" && a.spell == "raisethrall"), "with enemies at the gates and little dread, it raises a thrall");
            True(!AiTurn(siege(80)).Any(a => a.type == "cast" && a.spell == "raisethrall"), "at 80 dread it does not");
        });
        Test("computer: reacts to dread by keeping one soldier more", () =>
        {
            int soldiersWanted(double dread)
            {
                // the same realm, calm and under dread: it trains a soldier only when dread calls for one more
                var s = World(new[] { "humans", "elves" }, 30, 24, true); s.players[0].ai = true; s.turn = 10; s.players[0].gold = 400;
                var c = C(s, 0, 5, 5, 4); C(s, 1, 22, 16); s.dark.dread = dread;
                for (int i = 0; i < s.players[0].explored.Count; i++) s.players[0].explored[i] = 1;
                for (int k = 0; k < 2; k++) U(s, 0, "warrior", 5, 5 + k);
                U(s, 0, "scout", 7, 7); U(s, 0, "settler", 5, 5); U(s, 0, "builder", 5, 5);
                foreach (int i in within(s, 5, 5, 1)) s.tiles[i].river = true;
                AiTurn(s);
                if (Environment.GetEnvironmentVariable("DEBUG_AI") != null) Console.WriteLine($"       dread {dread}: queue {string.Join(",", c.queue.Select(q => q.kind + ":" + q.id))}; units {string.Join(",", s.units.Where(u => u.owner == 0).Select(u => u.type))}; income {income(s, 0).gold}");
                return c.queue.Count(q => q.kind == "unit" && isMilitary(unitDefFor("humans", q.id))) + s.units.Count(u => u.owner == 0 && !isCivilian(u));
            }
            True(soldiersWanted(45) > soldiersWanted(0), $"more soldiers under dread ({soldiersWanted(45)} against {soldiersWanted(0)})");
        });
        Test("computer: starts no war on a realm it thinks well of (above +40) or has a pact with, and breaks no pact", () =>
        {
            bool war(Action<State>? set = null)
            {
                var s = Front(8); set?.Invoke(s);
                // war, or its formal first step: denouncing them (Relations.cs)
                return AiTurn(s).Any(a => (a.type == "declareWar" || a.type == "denounce") && a.player == 1);
            }
            True(war(), "the set-up: with nothing between them it goes to war");
            True(!war(s => { Recall(s, 0, 1, "gift", 25); Recall(s, 0, 1, "trade", 20); }), "not at +45");
            True(war(s => { Recall(s, 0, 1, "gift", 25); Recall(s, 0, 1, "trade", 15 - (LineOf(opinionLines(s, 0, 1), OPINION_PEACE_LABEL) ?? 0)); }), "at +40 (with a long peace) it still may");
            True(!war(s => { s.pacts.Add(new Pact { a = 0, b = 1, until = s.turn + 10 }); }), "not under a pact");
        });
        Test("computer: goes to war sooner on a realm it dislikes, and may join a war on a feared leader without the usual army", () =>
        {
            bool war(int soldiers, Action<State>? set = null)
            {
                var s = Front(soldiers); set?.Invoke(s);
                // war, or its formal first step: denouncing them (Relations.cs)
                return AiTurn(s).Any(a => (a.type == "declareWar" || a.type == "denounce") && a.player == 1);
            }
            int least = Enumerable.Range(1, 12).First(n => war(n));
            True(least >= 4, $"the set-up: an army is needed before war ({least})");
            True(!war(least - 1), "one soldier short, no war");
            True(war(least - 1, s => { Recall(s, 0, 1, "war", -30); }), "one soldier short is enough against a realm disliked");
            True(!war(3), "three soldiers are too few");
            True(war(3, s => { s.feared.Add(1); s.wars.Add(new War { a = 2, b = 1, since = s.turn - 3 }); }), "but enough to join another realm's war on a feared leader: fear alone makes it disliked");
            True(!war(3, s => { s.feared.Add(1); }), "it does not start that war itself");
            True(!war(3, s => { s.wars.Add(new War { a = 2, b = 1, since = s.turn - 3 }); }), "nor join a war on a realm no one fears");
            True(!war(3, s => { s.feared.Add(1); s.wars.Add(new War { a = 2, b = 1, since = s.turn - 3 }); Recall(s, 0, 1, "gift", 25); Recall(s, 0, 1, "trade", 5); }), "a feared leader it still thinks well of is left alone");
        });
        Test("computer: sends gold to a stronger neighbour it is not friends with, and offers a pact where one can be had", () =>
        {
            var s = Front(1); s.players[0].gold = 600; s.players[1].ai = true;
            T(s, 9, 8).river = true; T(s, 7, 8).river = true; T(s, 8, 7).river = true; T(s, 8, 9).river = true;
            for (int k = 0; k < 5; k++) U(s, 1, "warrior", 15 + k % 2, 9 + k / 2);
            True(income(s, 0).gold >= 3, $"the set-up: it has gold coming in ({income(s, 0).gold})");
            var acts = AiTurn(s);
            var g = acts.FirstOrDefault(a => a.type == "giftGold");
            True(g != null && g.player == 1 && g.gold == 100, "100 gold to the stronger neighbour");
            Eq(acts.Count(a => a.type == "giftGold"), 1, "one gift a turn");
            Eq(LineOf(opinionLines(s, 1, 0), "Gifts of gold"), 10.0, "and it is remembered");
            var p = Front(1); p.players[1].ai = true; Recall(p, 1, 0, "gift", 25); Recall(p, 1, 0, "trade", 10);
            for (int k = 0; k < 3; k++) U(p, 1, "warrior", 15 + k % 2, 9 + k / 2);
            True(AiTurn(p).Any(a => a.type == "pact" && a.player == 1), "a pact offered to a realm that thinks well of it");
            Eq(pactUntil(p, 0, 1), p.turn + 30, "and signed");
            var f = Front(1); f.players[1].ai = true; Recall(f, 1, 0, "gift", 25); Recall(f, 1, 0, "trade", 10); f.feared.Add(1);
            for (int k = 0; k < 3; k++) U(f, 1, "warrior", 15 + k % 2, 9 + k / 2);
            True(!AiTurn(f).Any(a => a.type == "pact"), "no pact with a leader it fears");
        });
        Test("computer: buys crystal when its spells need it and it has none coming in", () =>
        {
            var s = Front(1); Tech(s, 0, "trade", "rites", "enchanting"); Tech(s, 1, "trade"); s.players[1].ai = true;
            s.players[0].gold = 500; s.players[0].spells.AddRange(new[] { "mend", "harvest", "regrowth" }); s.players[1].stock["crystal"] = 15;
            var acts = AiTurn(s);
            var t = acts.FirstOrDefault(a => a.type == "trade");
            True(t != null && t.get!.kind == "crystal" && t.give!.kind == "gold", "it buys crystal for gold");
            Eq(s.players[0].stock["crystal"], 5.0, "five crystal in store");
            Eq(aiDealsIn("crystal"), true, "computer players deal in crystal");
            var n = Front(1); Tech(n, 0, "trade", "rites"); Tech(n, 1, "trade"); n.players[1].ai = true; n.players[0].gold = 500; n.players[0].spells.Add("mend"); n.players[1].stock["crystal"] = 15;
            True(!AiTurn(n).Any(a => a.type == "trade"), "but not when nothing it knows draws on it");
        });
    }

    // ================= the engine's promises =================
    static void Promises()
    {
        Test($"state: version {STATE_VERSION}, with every new field written and read back", () =>
        {
            Eq(STATE_VERSION, 26, "the state version");
            var s = createGame(new GameConfig { seed = 5, size = "duel", players = new List<PlayerConfig> { new() { race = "humans", ai = true }, new() { race = "elves", ai = true } } });
            Eq(s.version, 26, "a new game");
            Eq((s.dark.dread, s.dark.band, s.dark.losses, s.dark.rose, s.dark.city, s.dark.fallen), (0.0, 0, 0, (int?)null, (int?)null, false), "dread starts at nothing");
            var p = s.players[0];
            p.spells.Add("mend"); p.study = "harvest"; p.studyPts = 7; p.cooldown["hallow"] = 33; p.taint = 4; p.mood[1] = -1; p.warcallUntil = 9; p.foresightUntil = 8; p.scry = new SortedDictionary<int, int> { [1] = 12 };
            s.memories.Add(new Memory { holder = 1, of = 0, kind = "war", n = -40, turn = 1 }); s.pacts.Add(new Pact { a = 0, b = 1, until = 31 }); s.pactOffers.Add(new Offer { from = 0, to = 1, turn = 1 });
            s.fires.Add(new Fire { owner = 0, tiles = new List<int> { 1, 2, 3 }, until = 5 }); s.feared.Add(1); s.dark.dread = 51; s.dark.band = 2; s.dark.losses = 2; s.dark.rose = 3;
            s.tiles[0].regrown = 11; s.tiles[1].volcano = true; s.tiles[2].feature = "marsh"; s.dark.blighted = 2; s.units[0].bound = 4; s.units[0].veiled = 6; s.units[1].carrier = 77; s.cities.Add(new City { id = 999, owner = 0, sanctuaryUntil = 3, blightedUntil = 4, fateFor = 0, takenFrom = 1, siege = 2, siegeBy = 1 });
            s.denounces.Add(new Denouncement { by = 0, of = 1, turn = 2, until = 32 }); s.embassies.Add(new Embassy { from = 1, at = 0, turn = 3 }); s.payments.Add(new Payment { from = 0, to = 1, gold = 4, since = 2, until = 12 });
            s.deals = new List<Deal> { new Deal { from = 1, to = 0, turn = 3, terms = new DealTerms { turns = 20, give = new DealSide { perTurn = 3, pact = true }, get = new DealSide { gold = 5 } } } };
            s.deals[0].terms!.get.goods["iron"] = 5;
            string text = Json.Text(s);
            foreach (var key in new[] { "\"denounces\"", "\"embassies\"", "\"payments\"", "\"terms\"", "\"perTurn\"", "\"spells\"", "\"study\"", "\"studyPts\"", "\"cooldown\"", "\"taint\"", "\"mood\"", "\"warcallUntil\"", "\"foresightUntil\"", "\"scry\"", "\"memories\"", "\"pacts\"", "\"pactOffers\"", "\"fires\"", "\"feared\"", "\"dread\"", "\"band\"", "\"losses\"", "\"rose\"", "\"regrown\"", "\"bound\"", "\"veiled\"", "\"sanctuaryUntil\"", "\"blightedUntil\"", "\"carrier\"", "\"volcano\"", "\"marsh\"", "\"blighted\"", "\"traditions\"", "\"tradPath\"", "\"legacies\"", "\"swapTurn\"", "\"boosts\"", "\"metRealms\"", "\"greeted\"", "\"fateFor\"", "\"takenFrom\"", "\"siege\"", "\"siegeBy\"" })
                True(text.Contains(key), $"{key} is saved");
            True(!text.Contains("\"arrives\""), "the old arrival turn is gone from the save");
            var back = Json.Parse<State>(text);
            Eq(Json.Canon(back), Json.Canon(s), "the world read back");
            Eq(Json.Text(back), text, "and written again, the same text");
        });
        Test("actions: a refused study, gift, pact, answer or cast throws and leaves the state untouched", () =>
        {
            var s = Met(); s.players[0].gold = 5;
            foreach (var a in new[]
            {
                new Act { type = "study", spell = "mend" }, new Act { type = "study", spell = "" }, new Act { type = "giftGold", player = 1, gold = 100 }, new Act { type = "giftGold", player = -1, gold = 10 },
                new Act { type = "giftGold", player = 99, gold = 10 }, new Act { type = "pact", player = 1 }, new Act { type = "pact", player = -1 }, new Act { type = "pact", player = 99 },
                new Act { type = "pactAnswer", player = 1, accept = true }, new Act { type = "pactAnswer", player = -1, accept = true }, new Act { type = "pactAnswer", player = 99 }, new Act { type = "pactAnswer", player = 0, accept = true },
                new Act { type = "cast", spell = "hallow" }, new Act { type = "cast", spell = "meteor", x = -5, y = 999 }, new Act { type = "nosuch" },
            })
            {
                string before = Hash(s);
                True(canDo(s, a) != null, $"{a.type} to {a.player} should be refused");
                bool threw = false; try { applyAction(s, a); } catch (GameError) { threw = true; }
                True(threw, $"{a.type} should throw"); Eq(Hash(s), before, $"the state after a refused {a.type}");
            }
        });
        Test("actions: canDo never changes the state, whatever is asked", () =>
        {
            var s = Field(); Mage(s, 0, SPELLS.Select(d => d.id).ToArray());
            U(s, 0, "warrior", 9, 8); U(s, 1, "warrior", 11, 8); var th = U(s, NEUTRAL, "warrior", 10, 10); th.roams = "thrall";
            string before = Hash(s);
            foreach (var d in SPELLS) for (int x = 6; x < 14; x++) for (int y = 6; y < 12; y++) canDo(s, new Act { type = "cast", spell = d.id, x = x, y = y });
            foreach (var d in SPELLS) { canDo(s, new Act { type = "study", spell = d.id }); spellTiles(s, 0, d.id); spellView(s, 0, d.id); }
            for (int pl = -2; pl < 5; pl++) { canDo(s, new Act { type = "pact", player = pl }); canDo(s, new Act { type = "giftGold", player = pl, gold = 10 }); canDo(s, new Act { type = "pactAnswer", player = pl }); }
            spellTree(s, 0); opinionView(s, 0); dreadView(s, 0); dreadView(s, NEUTRAL);
            Eq(Hash(s), before, "the state");
        });
        Test("determinism: the same seed played twice by the computer ends in the same world", () =>
        {
            foreach (var (seed, size) in new[] { (4242L, "duel"), (1013L, "small") })
            {
                var races = Balance.RacesFor(size, (int)(seed % 8));
                var a = Balance.Play(seed, size, races); var b = Balance.Play(seed, size, races);
                True(a.over && b.over, "both matches ended");
                Eq(Hash(b), Hash(a), $"the final world of seed {seed} on a {size} map");
                Eq(Json.Text(b), Json.Text(a), "and its saved text");
            }
        });
        Test("save and load: a match saved mid-way loads to the same world and plays on to the same end", () =>
        {
            var races = Balance.RacesFor("small", 3);
            string? saved = null; int at = 0; var actions = new List<Act>();
            var whole = Balance.Play(777, "small", races, (st, a) =>
            {
                if (saved == null && st.turn == 70 && st.current == 2) { saved = Json.Text(st); at = actions.Count + 1; }
                actions.Add(a);
            });
            True(saved != null, "a save was taken on turn 70");
            var loaded = Json.Parse<State>(saved!);
            Eq(loaded.version, STATE_VERSION, "the version saved");
            Eq(Json.Text(loaded), saved, "saved, loaded and saved again gives the same text");
            True(loaded.memories.Count + loaded.pacts.Count + loaded.players.Sum(p => p.spells.Count) > 0 && loaded.dark.dread > 0, "the save holds the new systems at work");
            // the rules: the loaded world given the same actions ends in the same world
            var replay = Json.Parse<State>(saved!);
            for (int k = at; k < actions.Count; k++) applyAction(replay, actions[k]);
            Eq(Hash(replay), Hash(whole), "the loaded match replayed to the end");
            // the computer players: carrying on from the load twice gives one answer
            State carryOn() { Ai.resetAiMemo(); var st = Json.Parse<State>(saved!); int n = 0; while (!st.over) { applyAction(st, Ai.aiNextAction(st)); if (++n > 3_000_000) throw new Fail("runaway"); } return st; }
            var x = carryOn(); var y = carryOn();
            Eq(Hash(y), Hash(x), "played on from the load, twice");
            Console.WriteLine($"       (played on from the load the match ends {(Hash(x) == Hash(whole) ? "exactly as the unbroken one did" : "legally, though not move for move as the unbroken one: the computer players keep a little working memory between turns that a save does not hold")})");
        });
        Test("a whole match: no wild index is ever used as a player, the numbers stay in bounds, and no kind of notice repeats in a turn", () =>
        {
            var kinds = new (string name, Regex re)[]
            {
                ("taint", new Regex("^Your deeds feed the dread")), ("choose study", new Regex("^Choose a spell to study$")), ("study done", new Regex("^Studied |^You have mastered")),
                ("gift received", new Regex("sent you a gift|gifts of gold have reached you")), ("gift sent", new Regex("^You sent .* a gift|gifts of gold sent")), ("pact signed", new Regex("^A pact is signed")),
                ("pact offered", new Regex("offer a pact")), ("pact ended", new Regex("^Your pacts? with .* ended")), ("pact broken", new Regex("broken their pact with you")), ("turned hostile", new Regex("turned hostile toward you")),
                ("think well", new Regex("now think well of you")), ("cooled", new Regex("no longer feel strongly")), ("crystal short", new Regex("^Too little crystal")), ("crystal back", new Regex("^Crystal in store")),
                ("rival mastery", new Regex("have mastered the school of (Life|Flame|Sight|Shadow)$")), ("thrall crumbled", new Regex("bound to you ha(s|ve) crumbled")),
                ("dread 25", new Regex("^Dread has reached 25")), ("dread 50", new Regex("^Dread has reached 50")), ("dread 75", new Regex("^Dread has reached 75")), ("dread 100", new Regex("^Dread has reached 100")),
            };
            var seen = new HashSet<string>(); var tally = new Dictionary<string, int>(); int lastLog = 0; LogEntry? lastEntry = null;
            foreach (var seed in new[] { 2024L, 31337L })
            {
                seen.Clear(); lastLog = 0; lastEntry = null;
                var s = Balance.Play(seed, "small", Balance.RacesFor("small", (int)(seed % 8)), (st, a) =>
                {
                    int n = st.players.Count;
                    tally[a.type] = tally.GetValueOrDefault(a.type) + 1;
                    if (a.type is "giftGold" or "pact" or "pactAnswer" or "declareWar" or "peace" or "trade") True(a.player >= 0 && a.player < n, $"{a.type} names a real player ({a.player})");
                    True(st.dark.dread >= 0 && st.dark.dread <= 100 && st.dark.band >= 0 && st.dark.band <= 4, $"dread in bounds ({st.dark.dread}, band {st.dark.band})");
                    True(st.memories.All(m => m.holder >= 0 && m.holder < n && m.of >= 0 && m.of < n && m.holder != m.of), "memories are between players");
                    True(st.pacts.All(x => x.a >= 0 && x.a < n && x.b >= 0 && x.b < n && x.a != x.b) && st.feared.All(f => f >= 0 && f < n) && st.fires.All(f => f.owner >= 0 && f.owner < n), "pacts, fear and fires name players");
                    True(st.pacts.All(x => !atWar(st, x.a, x.b)), "no pact stands across a war");
                    foreach (var p in st.players)
                    {
                        True(p.taint >= 0 && p.studyPts >= 0 && p.stock["crystal"] >= 0 && p.mana >= 0, $"player {p.id}: taint, study, crystal and mana never negative");
                        True(p.study == null || (SPELL_BY_ID.ContainsKey(p.study) && !p.spells.Contains(p.study)), "the study in hand is a spell not yet known");
                        True(p.spells.Distinct().Count() == p.spells.Count && p.spells.All(id => spellBefore(id) == null || p.spells.Contains(spellBefore(id)!.id)), "spells are learned once and in order");
                    }
                    if (a.type == "endTurn") foreach (var p in st.players) foreach (var o in st.players) if (p.id != o.id) { double v = opinion(st, p.id, o.id); True(v >= -100 && v <= 100, "opinion in bounds"); }
                    // notices: look at what this action added
                    int from = lastEntry != null ? st.log.IndexOf(lastEntry) + 1 : 0;
                    for (int k = from; k < st.log.Count; k++)
                    {
                        var e = st.log[k];
                        True(e.player == null || (e.player >= 0 && e.player < n), "a notice is for a player or for no one");
                        foreach (var (name, re) in kinds) if (re.IsMatch(e.text))
                        {
                            True(seen.Add($"{e.turn}:{e.player}:{name}"), $"turn {e.turn}, player {e.player}: a second '{name}' notice in one turn: {e.text}");
                            tally["notice: " + name] = tally.GetValueOrDefault("notice: " + name) + 1;
                        }
                    }
                    if (st.log.Count > 0) lastEntry = st.log[^1];
                    lastLog = st.log.Count;
                });
                True(s.over, "the match ended");
            }
            foreach (var need in new[] { "study", "cast", "notice: study done", "notice: choose study", "notice: taint", "notice: dread 25", "notice: dread 50" })
                True(tally.GetValueOrDefault(need) > 0, $"the matches should have shown '{need}'");
            Console.WriteLine("       (seen in two matches: " + string.Join(", ", tally.OrderBy(t => t.Key, StringComparer.Ordinal).Select(t => $"{t.Key} {t.Value}")) + ")");
        });
    }
}
