// Port of src/engine/realm.ts
// The realm among others: war and peace, city-states, governments and policies, trade routes.
namespace Meridian.Core;

public static partial class Engine
{
    static string raceName(State s, int pid) => RACES[s.players[pid].race].name;
    /// A realm as the viewer knows it, for a notice that begins a sentence: "The Sylvaren have", or "An unknown realm has"
    /// when the viewer has not met them (a notice must not name a people not yet met).
    public static string knownAs(State s, int viewer, int of, string verbPlural, string verbSingular) =>
        hasMet(s, viewer, of) ? $"The {raceName(s, of)} {verbPlural}" : $"An unknown realm {verbSingular}";
    /// A realm as the viewer knows it, inside a sentence: "the Sylvaren", or "an unknown realm" when not yet met.
    public static string knownName(State s, int viewer, int of) => hasMet(s, viewer, of) ? $"the {raceName(s, of)}" : "an unknown realm";

    // ---------- war and peace ----------
    /// Two players have met once contact was made (see contactRound: a unit, land or a city of theirs in sight, either way),
    /// once either has found a city of the other's, or while they are at war.
    public static bool hasMet(State s, int a, int b)
    {
        if (a == b) return true;
        if (a < 0 || b < 0 || a >= s.players.Count || b >= s.players.Count) return false;
        if ((s.players[a].metRealms?.Contains(b) ?? false) || (s.players[b].metRealms?.Contains(a) ?? false)) return true;
        return seenCityMet(s, a, b);
    }
    /// Either has found a city of the other's, or they are at war (all that meeting was before version 22).
    static bool seenCityMet(State s, int a, int b)
    {
        if (a == b || atWar(s, a, b)) return true;
        bool seen(int x, int y) => s.cities.Any((c) => c.owner == y && s.players[x].explored[idx(s, c.x, c.y)] != 0);
        return seen(a, b) || seen(b, a);
    }
    public static War? warOf(State s, int a, int b) => s.wars.FirstOrDefault((w) => (w.a == a && w.b == b) || (w.a == b && w.b == a));
    public static int truceUntil(State s, int a, int b)
    {
        var t = s.truces.FirstOrDefault((x) => (x.a == a && x.b == b) || (x.a == b && x.b == a));
        return t != null && t.until > s.turn ? t.until : 0;
    }
    static string? rival(State s, int a, int b) =>
        b < 0 || b >= s.players.Count || s.players[b] == null || b == a ? "No such rival" : !s.players[b].alive ? "They have fallen" : !hasMet(s, a, b) ? "You have not met them" : null;
    public static string? declareBlock(State s, int a, int b)
    {
        var why = rival(s, a, b); if (!string.IsNullOrEmpty(why)) return why;
        if (atWar(s, a, b)) return "You are already at war";
        int t = truceUntil(s, a, b);
        return t != 0 ? $"A truce holds until turn {Js.Str(t)}" : null;
    }
    public static void declareWar(State s, int a, int b)
    {
        // a war without cause is a surprise: everyone who knows you thinks less of you, and your people weary of it sooner
        string? cause = casusBelli(s, a, b);
        string? kind = causeKind(s, a, b);
        endAlliance(s, a, b);
        // war on a realm you have a pact with breaks it: they will not forget, and everyone who knows you thinks less of you
        bool broke = breakPact(s, a, b);
        // a cause from a denouncement costs half a surprise's regard and brings no weariness at once; any other cause costs nothing
        if (cause == null) surpriseWar(s, a, b);
        else if (kind == "denounce") formalWar(s, a, b);
        warSeversTies(s, a, b);
        remember(s, b, a, "war", OPINION_WAR);
        s.wars.Add(new War { a = a, b = b, since = s.turn });
        s.offers = s.offers.Where((o) => !((o.from == a && o.to == b) || (o.from == b && o.to == a))).ToList();
        if (s.deals != null) s.deals = s.deals.Where((d) => !((d.from == a && d.to == b) || (d.from == b && d.to == a))).ToList();
        pruneRoutes(s);
        if (broke)
        {
            pushNamed(s, a, "You broke your pact with ", " and declared war: every realm that knows you thinks less of you", b);
            pushNamed(s, b, "", " have broken their pact with you and declared war", a, true);
        }
        else
        {
            realmNews(s, a, b, cause != null ? $"You declared war on the {raceName(s, b)}, with cause: {cause}" : $"You declared war on the {raceName(s, b)} without cause: a surprise war that every realm that knows you holds against you");
            realmNews(s, b, a, $"The {raceName(s, a)} have declared war on you", true);
        }
        gossip(s, a, b, $"the {raceName(s, a)} have declared war on the {raceName(s, b)}{(cause == null ? ", without cause" : "")}");
    }
    public static string? peaceBlock(State s, int a, int b)
    {
        var why = rival(s, a, b); if (!string.IsNullOrEmpty(why)) return why;
        var w = warOf(s, a, b);
        if (w == null) return "You are not at war";
        if (s.turn - w.since < PEACE_AFTER) return $"Too soon: the war must run {Js.Str(PEACE_AFTER)} turns";
        var mine = s.offers.FirstOrDefault((o) => o.from == a && o.to == b);
        if (mine != null) return mine.refused ? "They refused: ask again in a few turns" : "They have your offer already";
        return null;
    }
    /// Whether a computer player takes peace from this rival: once the war has run a while and it is not clearly winning.
    public static bool wouldAccept(State s, int from, int to)
    {
        var w = warOf(s, from, to);
        if (w == null) return false;
        int len = s.turn - w.since;
        // a computer player that is not losing a war refuses terms until it has run long, or its own people tire of it
        if (s.players[to].ai && len < 40 && armyStrength(s, to) >= 1.0 * armyStrength(s, from) && s.players[to].weariness < WEARY_STEP * 3.5) return false;
        if (len >= 20) return true;
        // a realm that thinks well of the one who asks comes to terms sooner
        if (opinion(s, to, from) > 20) return len >= 12 || armyStrength(s, to) < 1.5 * armyStrength(s, from);
        return len >= 8 && armyStrength(s, to) < 1.25 * armyStrength(s, from);
    }
    public static void makePeace(State s, int a, int b)
    {
        s.wars = s.wars.Where((w) => !((w.a == a && w.b == b) || (w.a == b && w.b == a))).ToList();
        s.truces = s.truces.Where((t) => !((t.a == a && t.b == b) || (t.a == b && t.b == a))).ToList();
        s.truces.Add(new Truce { a = a, b = b, until = s.turn + TRUCE_TURNS });
        s.offers = s.offers.Where((o) => !((o.from == a && o.to == b) || (o.from == b && o.to == a))).ToList();
        pushLog(s, $"Peace with the {raceName(s, b)}: a truce holds for {Js.Str(TRUCE_TURNS)} turns", null, null, a);
        pushLog(s, $"Peace with the {raceName(s, a)}: a truce holds for {Js.Str(TRUCE_TURNS)} turns", null, null, b, true);
        gossip(s, a, b, $"the {raceName(s, a)} and the {raceName(s, b)} have made peace");
    }
    /// Player `a` asks `b` for peace. A computer player answers at once; a human finds the offer waiting.
    public static void offerPeace(State s, int a, int b)
    {
        if (s.offers.Any((o) => o.from == b && o.to == a && !o.refused)) { makePeace(s, a, b); return; }
        if (s.players[b].ai)
        {
            if (wouldAccept(s, a, b)) makePeace(s, a, b);
            else { s.offers.Add(new Offer { from = a, to = b, turn = s.turn, refused = true }); pushLog(s, $"The {raceName(s, b)} refuse your offer of peace", null, null, a); }
            return;
        }
        s.offers.Add(new Offer { from = a, to = b, turn = s.turn });
        pushLog(s, $"The {raceName(s, a)} offer peace: answer in Realm", null, null, b, true);
    }
    public static Offer? offerFrom(State s, int from, int to) => s.offers.FirstOrDefault((o) => o.from == from && o.to == to && !o.refused);

    // ---------- city-states ----------
    static readonly string[] KINDS = { "trade", "lore", "arms", "arcane" };
    /// Turns every free town into a city-state with something to offer.
    public static void initStates(State s)
    {
        int start = randInt(s, KINDS.Length);
        int n = 0;
        foreach (var c in s.cities) if (c.owner == NEUTRAL && !c.dark) { c.state = new CityState { kind = KINDS[(start + n++) % KINDS.Length], influence = s.players.Select((_) => 0.0).ToList(), met = new List<int>() }; c.state.bonus = stateBonus(c); }
    }
    public static List<City> cityStates(State s) => s.cities.Where((c) => c.state != null && c.owner == NEUTRAL).ToList();
    /// Keeps the incumbent ally through a tie; with no incumbent among those tied, the first seat takes it.
    public static void settleAlly(City c)
    {
        var st = c.state;
        if (st == null) return;
        double top = 0;
        foreach (var v in st.influence) top = Math.Max(top, v);
        if (top < ALLY_AT) { st.ally = null; return; }
        var tied = new List<int>();
        for (int k = 0; k < st.influence.Count; k++) if (st.influence[k] == top) tied.Add(k);
        if (st.ally == null || !tied.Contains(st.ally.Value)) st.ally = tied[0];
    }
    public static void addInfluence(State s, City c, int pid, double n)
    {
        if (c.state == null || pid == NEUTRAL) return;
        string before = standing(s, c, pid);
        int? was = c.state.ally;
        c.state.influence[pid] = Math.Max(0, Math.Min(120, c.state.influence[pid] + n));
        settleAlly(c);
        if (was != null && was != pid && c.state.ally != was && s.players[was.Value].alive)
        {
            pushLog(s, $"{c.name} no longer counts you as its ally", c.x, c.y, was);
            // the realm that was its ally resents whoever won it away
            if (c.state.ally == pid) remember(s, was.Value, pid, "ally", OPINION_ALLY);
        }
        string after = standing(s, c, pid);
        if (after != before && after != "none") pushLog(s, $"{c.name} now counts you as {(after == "ally" ? "its ally" : "a friend")}: {(after == "ally" ? STATE_KINDS[c.state.kind].ally : STATE_KINDS[c.state.kind].friend)}", c.x, c.y, pid);
    }
    /// A unit that comes within 2 tiles of a city-state meets it. The first to do so is remembered well.
    public static void meetStates(State s, Unit u)
    {
        foreach (var c in s.cities)
        {
            if (c.state == null || c.owner != NEUTRAL || c.state.met.Contains(u.owner) || dist(s, c.x, c.y, u.x, u.y) > 2) continue;
            bool first = c.state.met.Count == 0;
            c.state.met.Add(u.owner);
            pushLog(s, $"You have met {c.name}, a {STATE_KINDS[c.state.kind].name.ToLowerInvariant()} city-state", c.x, c.y, u.owner);
            addInfluence(s, c, u.owner, first ? 20 : 10);
        }
    }
    public static void lairCleared(State s, int pid, int x, int y)
    {
        foreach (var c in cityStates(s)) if (dist(s, c.x, c.y, x, y) <= 6) addInfluence(s, c, pid, 20);
    }
    public static void roamerSlain(State s, int pid, int x, int y)
    {
        if (pid == NEUTRAL) return;
        foreach (var c in cityStates(s)) if (dist(s, c.x, c.y, x, y) <= 4) addInfluence(s, c, pid, 8);
    }
    /// An attack on a city-state throws away the attacker's standing there and sours the others.
    public static void cityAttacked(State s, City c, int by)
    {
        if (c.state == null || by == NEUTRAL || c.owner != NEUTRAL) return;
        c.state.influence[by] = 0;
        // the others take offence once per assault, not once per blow
        if (c.state.struck != null && c.state.struck.TryGetValue(by, out var last) && s.turn - last < 10) { c.state.struck[by] = s.turn; settleAlly(c); return; }
        (c.state.struck ??= new SortedDictionary<int, int>())[by] = s.turn;
        foreach (var o in cityStates(s)) if (o != c) { o.state!.influence[by] = Math.Max(0, o.state!.influence[by] - 10); settleAlly(o); }
        settleAlly(c);
    }
    public static string? giftBlock(State s, int pid, City? c)
    {
        if (c == null || c.state == null || c.owner != NEUTRAL) return "Not a city-state";
        if (!c.state.met.Contains(pid)) return "You have not met them";
        double cost = giftCost(age(s));
        return s.players[pid].gold < cost ? $"Needs {Js.Str(cost)} gold" : null;
    }
    public static double giftInfluence(State s, int pid) => Js.Round(GIFT_INFLUENCE * (hasPolicy(s, pid, "patronage") ? 1.5 : 1));
    public static void gift(State s, int pid, City c)
    {
        s.players[pid].gold -= giftCost(age(s));
        addInfluence(s, c, pid, giftInfluence(s, pid));
    }

    // ---------- traditions, governments and policy cards ----------
    public static GovernmentDef govOf(State s, int pid) => GOVERNMENT_BY_ID.TryGetValue(s.players[pid].government ?? "chiefdom", out var g) && g != null ? g : GOVERNMENT_BY_ID["chiefdom"];
    /// The card slots a player's government gives, with those that traditions add: martial, economic, civic, wild.
    public static JsMap<int> slotsOf(State s, int pid)
    {
        var g = govOf(s, pid); var p = s.players[pid];
        var m = new JsMap<int> { ["martial"] = g.martial, ["economic"] = g.economic, ["civic"] = g.civic, ["wild"] = g.wild };
        foreach (var (t, k) in TRADITION_SLOTS) if (p.traditions.Contains(t)) m[k]++;
        if (hasWonder(s, pid, "skyspire")) m["wild"]++;
        return m;
    }
    /// True when these cards fit the slots: each in a slot of its kind, the rest (and every legacy) in wild slots.
    public static bool cardsFit(JsMap<int> slots, IEnumerable<string> cards)
    {
        int over = 0;
        foreach (var k in new[] { "martial", "economic", "civic" })
            over += Math.Max(0, cards.Count((c) => POLICY_BY_ID[c].slot == k) - slots[k]);
        over += cards.Count((c) => POLICY_BY_ID[c].slot == "wild");
        return over <= slots["wild"];
    }
    /// True when a card is open to a player: its tradition completed, or for a legacy, earned.
    public static bool cardOpen(State s, int pid, string id)
    {
        var d = POLICY_BY_ID[id]; var p = s.players[pid];
        return d.legacyOf != null ? p.legacies.Contains(id) : d.tradition != null && p.traditions.Contains(d.tradition);
    }
    public static bool freeSwap(State s, int pid) => s.players[pid].swapTurn == s.turn;
    /// Gold to take a card out of its slot now: nothing on the turn a tradition is completed or the government changes.
    public static double unslotCost(State s, int pid) => freeSwap(s, pid) ? 0 : CARD_CHANGE_GOLD + CARD_CHANGE_AGE * age(s);
    public static string? slotBlock(State s, int pid, string id)
    {
        var p = s.players[pid];
        if (id == null || !POLICY_BY_ID.ContainsKey(id)) return "No such policy";
        if (p.policies.Contains(id)) return "Already in a slot";
        if (!cardOpen(s, pid, id)) return POLICY_BY_ID[id].tradition is string t ? $"Needs {TRADITIONS[t].name}" : "Not earned";
        if (!cardsFit(slotsOf(s, pid), p.policies.Append(id))) return "No free slot for it";
        return null;
    }
    public static string? unslotBlock(State s, int pid, string id)
    {
        var p = s.players[pid];
        if (id == null || !p.policies.Contains(id)) return "Not in a slot";
        double cost = unslotCost(s, pid);
        return p.gold < cost ? $"Needs {Js.Str(cost)} gold" : null;
    }
    public static void unslot(State s, int pid, string id)
    {
        var p = s.players[pid];
        p.gold -= unslotCost(s, pid);
        p.policies.Remove(id);
    }
    public static double traditionCost(string id) => TRADITION_COST[TRADITIONS[id].tier];
    public static List<string> traditionPath(State s, int pid, string goal)
    {
        var known = s.players[pid].traditions;
        var @out = new List<string>();
        void visit(string id)
        {
            if (known.Contains(id) || @out.Contains(id)) return;
            foreach (var r in TRADITIONS[id].requires) visit(r);
            @out.Add(id);
        }
        visit(goal);
        return @out;
    }
    public static List<string> availableTraditions(State s, int pid) =>
        TRADITION_LIST.Where((t) => !s.players[pid].traditions.Contains(t.id) && t.requires.All((r) => s.players[pid].traditions.Contains(r))).Select((t) => t.id).ToList();
    public static string? traditionBlock(State s, int pid, string id)
    {
        if (id == null || !TRADITIONS.ContainsKey(id)) return "No such tradition";
        return s.players[pid].traditions.Contains(id) ? "Already completed" : null;
    }
    public static void chooseTradition(State s, int pid, string id)
    {
        var p = s.players[pid];
        var path = traditionPath(s, pid, id);
        p.tradition = path.Count > 0 ? path[0] : null; p.tradPath = Js.Slice(path, 1);
    }
    /// Culture goes to the tradition being followed; each one completed opens its cards and governments, and lets cards be
    /// changed freely this turn.
    public static void traditionRound(State s, int pid)
    {
        var p = s.players[pid];
        for (int guard = 0; guard < 3; guard++)
        {
            if (string.IsNullOrEmpty(p.tradition))
            {
                if (p.tradPath.Count > 0) { p.tradition = p.tradPath[0]; p.tradPath.RemoveAt(0); } else return;
            }
            if (p.traditions.Contains(p.tradition)) { p.tradition = null; continue; }
            double cost = traditionCostFor(s, pid, p.tradition);
            if (p.culture < cost) return;
            p.culture -= cost;
            p.traditions.Add(p.tradition);
            p.swapTurn = s.turn;
            pushLog(s, $"Tradition completed: {TRADITIONS[p.tradition].name}. Unlocks {TRADITIONS[p.tradition].unlocks}", null, null, pid);
            if (p.tradition == "enlightenment") p.bonusFame += ENLIGHTENMENT_FAME;
            if (p.tradPath.Count > 0) { p.tradition = p.tradPath[0]; p.tradPath.RemoveAt(0); } else p.tradition = null;
        }
    }
    public static string? governBlock(State s, int pid, string id)
    {
        var p = s.players[pid];
        if (id == null || !GOVERNMENT_BY_ID.ContainsKey(id)) return "No such government";
        if ((p.government ?? "chiefdom") == id) return "Already your government";
        var g = GOVERNMENT_BY_ID[id];
        if (g.tradition == null) return "A realm cannot go back to a Chiefdom";
        if (!p.traditions.Contains(g.tradition)) return $"Needs {TRADITIONS[g.tradition].name}";
        if (bringsTurmoil(s, pid, id) && s.turn - p.govTurn < GOVERNMENT_COOLDOWN) return $"Your government can change again on turn {Js.Str(p.govTurn + GOVERNMENT_COOLDOWN)}";
        return null;
    }
    /// True when taking this government now would be a change from an earlier one (not the Chiefdom), and so bring turmoil.
    public static bool bringsTurmoil(State s, int pid, string id) => !string.IsNullOrEmpty(s.players[pid].government) && s.players[pid].government != "chiefdom" && s.players[pid].government != id;
    /// Sets a player's government. A change from an earlier one brings turmoil; one held long enough leaves its legacy card.
    /// Cards that no longer fit the new slots are taken out, the latest first, and cards may be changed freely this turn.
    public static void setGovernment(State s, int pid, string id)
    {
        var p = s.players[pid];
        bool changed = bringsTurmoil(s, pid, id);
        var old = p.government;
        if (changed && old != null && s.turn - p.govTurn >= LEGACY_TURNS && POLICY_BY_ID.ContainsKey("legacy-" + old) && !p.legacies.Contains("legacy-" + old))
        {
            p.legacies.Add("legacy-" + old);
            pushLog(s, $"The {GOVERNMENT_BY_ID[old].name} leaves its mark: {POLICY_BY_ID["legacy-" + old].name} can now fill a Wild slot", null, null, pid);
        }
        p.government = id; p.govTurn = s.turn; p.swapTurn = s.turn;
        pushLog(s, $"Your realm is now a {GOVERNMENT_BY_ID[id].name}", null, null, pid);
        if (changed) { p.turmoilUntil = s.turn + TURMOIL_TURNS; pushLog(s, $"The old order falls: {TURMOIL_TURNS} turns of turmoil", null, null, pid); }
        var slots = slotsOf(s, pid);
        while (p.policies.Count > 0 && !cardsFit(slots, p.policies)) p.policies.RemoveAt(p.policies.Count - 1);
    }

    // ---------- trade routes ----------
    public static int routeCapacity(State s, int pid)
    {
        int n = 1 + Math.Min(ROUTE_QUARTERS, s.cities.Count((c) => c.owner == pid && activeQuarter(c, "market"))) + (s.cities.Any((c) => c.owner == pid && activeQuarter(c, "harbour")) ? 1 : 0);
        if (hasPolicy(s, pid, "caravans")) n++;
        if (hasPolicy(s, pid, "legacy-commonwealth")) n++;
        if (hasStateBonus(s, pid, "harbourmasters")) n++;
        if (hasGov(s, pid, "commonwealth")) n += 2;
        if (hasWonder(s, pid, "grandbazaar")) n++;
        return n;
    }
    public static List<Route> routesOf(State s, int pid) => s.routes.Where((r) => r.owner == pid).ToList();
    public static Route? routeFrom(State s, int cityId) => s.routes.FirstOrDefault((r) => r.from == cityId);
    public static string? routeBlock(State s, int pid, City? from, City? to)
    {
        if (from == null || from.owner != pid) return "Not your city";
        if (to == null || to == from || to.dark) return "No such destination";
        if (!hasTech(s, pid, "trade")) return "Needs Trade";
        if (routeFrom(s, from.id) != null) return $"{from.name} already runs a route";
        if (routesOf(s, pid).Count >= routeCapacity(s, pid)) return "No free trade route: build Markets for more";
        if (s.players[pid].explored[idx(s, to.x, to.y)] == 0) return "You have not found that city";
        if (to.owner != pid && to.owner != NEUTRAL && atWar(s, pid, to.owner)) return "You are at war with them";
        int reach = ROUTE_RANGE + (ruleOf(s, pid) == "caravan" ? CARAVAN_ROUTE_REACH : 0);
        if (routeDist(s, pid, from, to) > reach) return $"Too far: routes reach {Js.Str(reach)} tiles, from the city or a trading post";
        return null;
    }
    public static List<City> routeTargets(State s, int pid, City from) => s.cities.Where((c) => string.IsNullOrEmpty(routeBlock(s, pid, from, c))).ToList();
    /// How far a route must reach: from the city, or from a trading post of this realm within reach of it.
    public static int routeDist(State s, int pid, City from, City to)
    {
        int reach = ROUTE_RANGE + (ruleOf(s, pid) == "caravan" ? CARAVAN_ROUTE_REACH : 0);
        int d = dist(s, from.x, from.y, to.x, to.y);
        foreach (var c in s.cities) if (c.posts.Contains(pid) && c != to && dist(s, from.x, from.y, c.x, c.y) <= reach) d = Math.Min(d, dist(s, c.x, c.y, to.x, to.y));
        return d;
    }
    /// The way a route's caravans go: the cheapest run of tiles from one city to the other, over land and coastal water alike
    /// (mountains and deep ocean cost more).
    public static List<int> routePath(State s, City from, City to)
    {
        int n = s.w * s.h, start = idx(s, from.x, from.y), goal = idx(s, to.x, to.y);
        var best = new double[n]; Array.Fill(best, double.MaxValue); var prev = new int[n]; Array.Fill(prev, -1);
        var open = new PriorityQueue<int, (double, int)>();
        best[start] = 0; open.Enqueue(start, (0, start));
        while (open.TryDequeue(out int i, out var pr))
        {
            if (pr.Item1 > best[i]) continue;
            if (i == goal) break;
            foreach (int k in neighbors(s, i))
            {
                var t = s.tiles[k];
                double step = t.terrain == "mountain" || t.terrain == "glacier" ? 4 : t.terrain == "ocean" ? 2 : t.road ? 0.6 : 1;
                double nd = best[i] + step;
                if (nd < best[k]) { best[k] = nd; prev[k] = i; open.Enqueue(k, (nd, k)); }
            }
        }
        var path = new List<int>();
        for (int at = goal; at != -1; at = prev[at]) path.Add(at);
        path.Reverse();
        return path.Count > 0 && path[0] == start ? path : new List<int> { start, goal };
    }
    public static void openRoute(State s, int pid, City from, City to)
    {
        s.routes.Add(new Route { owner = pid, from = from.id, to = to.id, toOwner = to.owner, until = s.turn + ROUTE_TURNS, path = routePath(s, from, to) });
    }
    /// As a realm's turn begins its caravans lay road: each route paves the next unpaved land tile on its way (city centres
    /// excepted, which join any road beside them) that no realm at war with it holds, so the road grows unbroken from the origin.
    public static void routeRoads(State s, int pid)
    {
        foreach (var r in s.routes)
        {
            if (r.owner != pid) continue;
            foreach (int i in r.path)
            {
                var t = s.tiles[i];
                if (t.road || !isOpenLand(t) || cityAtI(s, i) != null) continue;
                var o = tileOwner(s, t);
                if (o != null && o != pid && atWar(s, pid, o.Value)) continue;
                t.road = true;
                break;
            }
        }
    }
    /// Drops routes whose ends are gone, changed hands, or now lie across a war.
    public static void pruneRoutes(State s, bool expire = false)
    {
        var kept = new List<Route>();
        foreach (var r in s.routes.ToList())
        {
            City? from = cityById(s, r.from), to = cityById(s, r.to);
            string why = "";
            if (from == null || to == null || from.owner != r.owner || to.owner != r.toOwner) why = "lost";
            else if (to.owner != NEUTRAL && to.owner != r.owner && atWar(s, r.owner, to.owner)) why = "cut by war";
            else if (expire && r.until <= s.turn) why = "run its course";
            if (why == "") { kept.Add(r); continue; }
            // a route that ran its course leaves a trading post behind
            if (why == "run its course" && to != null && !to.posts.Contains(r.owner)) to.posts.Add(r.owner);
            if (s.players[r.owner].alive && from != null && to != null) pushLog(s, $"The trade route from {from.name} to {to.name} has {(why == "lost" ? "been lost" : why == "cut by war" ? "been cut by war" : why)}", from.x, from.y, r.owner);
        }
        s.routes = kept;
    }

    // ---------- trading gold and resources between realms ----------
    /// Resources change hands in lots of this many.
    public const int TRADE_LOT = 5;
    /// What one of each good is worth in gold before need is weighed.
    public static readonly JsMap<double> GOOD_VALUE = new() { ["gold"] = 1, ["horses"] = 8, ["iron"] = 8, ["starmetal"] = 14, ["crystal"] = 10 };
    /// The goods computer players buy and sell: all of them, now that the higher spells draw on crystal.
    public static bool aiDealsIn(string k) => true;
    /// Without a trade route between two realms, a computer player wants this much more for the trouble.
    public const double NO_ROUTE_MARKUP = 1.25;
    static string goodName(Bundle b) => b.kind == "gold" ? $"{Js.Str(b.n)} gold" : $"{Js.Str(b.n)} {RESOURCE_NAME[b.kind].ToLowerInvariant()}";
    static double holding(State s, int pid, string k) => k == "gold" ? s.players[pid].gold : s.players[pid].stock[k];
    /// True while either realm runs a trade route to a city of the other.
    public static bool tradeLinked(State s, int a, int b) =>
        s.routes.Any((r) => (r.owner == a && r.toOwner == b) || (r.owner == b && r.toOwner == a));
    /// What a bundle is worth to a player: scarce resources are dear, a full store is cheap.
    public static double goodWorth(State s, int pid, Bundle b, bool receiving)
    {
        if (b.kind == "gold") return b.n;
        double have = s.players[pid].stock[b.kind];
        double f = receiving ? (have < TRADE_LOT ? 1.5 : have >= 15 ? 0.5 : 1) : have - b.n < TRADE_LOT ? 2 : have >= 15 ? 0.7 : 1;
        return b.n * GOOD_VALUE[b.kind] * f;
    }
    /// Whether the goods can change hands at all, whatever the other side thinks of the price.
    public static string? goodsBlock(State s, int a, int b, Bundle give, Bundle get, bool answering = false)
    {
        var o = b >= 0 && b < s.players.Count ? s.players[b] : null;
        if (o == null || a == b || !o.alive) return "No such realm";
        if (!hasMet(s, a, b)) return "You have not met them";
        if (atWar(s, a, b)) return "You are at war with them";
        if (!answering && !hasTech(s, a, "trade")) return "Needs Trade";
        bool fine(Bundle x) => x != null && (x.kind == "gold" || STRATEGICS.Contains(x.kind)) && !double.IsInfinity(x.n) && x.n == Math.Floor(x.n) && x.n > 0 && x.n <= 2000;
        if (!fine(give) || !fine(get) || give.kind == get.kind) return "Not a trade";
        if (!answering && s.players[a].dealt != null && s.players[a].dealt!.TryGetValue(b, out var dealtTurn) && dealtTurn == s.turn) return "One deal a turn with each realm";
        if (holding(s, a, give.kind) < give.n) return $"Not enough {(give.kind == "gold" ? "gold" : RESOURCE_NAME[give.kind].ToLowerInvariant())}";
        if (holding(s, b, get.kind) < get.n) return $"They have too little {(get.kind == "gold" ? "gold" : RESOURCE_NAME[get.kind].ToLowerInvariant())}";
        if (get.kind != "gold" && s.players[a].stock[get.kind] + get.n > STOCK_CAP) return $"No room for more {RESOURCE_NAME[get.kind].ToLowerInvariant()}";
        if (give.kind != "gold" && o.stock[give.kind] + give.n > STOCK_CAP) return $"They have no room for more {RESOURCE_NAME[give.kind].ToLowerInvariant()}";
        return null;
    }
    /// Whether computer player `b` would take what `a` proposes.
    public static bool wouldTrade(State s, int a, int b, Bundle give, Bundle get)
    {
        if (!aiDealsIn(give.kind) || !aiDealsIn(get.kind)) return false;
        // the deal table's reckoning (Relations.cs), so a single trade and a deal are weighed alike
        return dealEval(s, a, b, termsOf(give, get)).ok;
    }
    public static string? tradeBlock(State s, int a, int b, Bundle give, Bundle get)
    {
        var why = goodsBlock(s, a, b, give, get);
        if (!string.IsNullOrEmpty(why)) return why;
        if (!s.players[b].ai) return (s.deals ?? new List<Deal>()).Any((d) => d.from == a && d.to == b) ? "They have your offer already" : null;
        if (opinion(s, b, a) < TRADE_OPINION) return "They will not trade: they think too little of you";
        return wouldTrade(s, a, b, give, get) ? null : "They decline those terms";
    }
    static void strike(State s, int a, int b, Bundle give, Bundle get)
    {
        void move(int from, int to, Bundle x)
        {
            if (x.kind == "gold") { s.players[from].gold -= x.n; s.players[to].gold += x.n; }
            else { s.players[from].stock[x.kind] -= x.n; s.players[to].stock[x.kind] += x.n; }
        }
        double ca = s.players[a].stock["crystal"], cb = s.players[b].stock["crystal"];
        move(a, b, give); move(b, a, get);
        refreshSupply(s, a); refreshSupply(s, b);
        crystalNews(s, a, ca); crystalNews(s, b, cb);
        remember(s, a, b, "trade", OPINION_TRADE); remember(s, b, a, "trade", OPINION_TRADE);
        pushLog(s, $"Trade with the {raceName(s, b)}: gave {goodName(give)}, received {goodName(get)}", null, null, a);
        pushLog(s, $"Trade with the {raceName(s, a)}: gave {goodName(get)}, received {goodName(give)}", null, null, b);
    }
    internal static void markDealt(State s, int a, int b)
    {
        (s.players[a].dealt ??= new SortedDictionary<int, int>())[b] = s.turn;
        (s.players[b].dealt ??= new SortedDictionary<int, int>())[a] = s.turn;
    }
    /// Player `a` puts a trade to `b`. A computer player answers at once; a person finds the deal waiting.
    public static void proposeTrade(State s, int a, int b, Bundle give, Bundle get)
    {
        markDealt(s, a, b);
        if (s.players[b].ai) { strike(s, a, b, give, get); return; }
        (s.deals ??= new List<Deal>()).Add(new Deal { from = a, to = b, give = new Bundle { kind = give.kind, n = give.n }, get = new Bundle { kind = get.kind, n = get.n }, turn = s.turn });
        pushLog(s, $"The {raceName(s, a)} offer {goodName(give)} for {goodName(get)}: answer in Realm", null, null, b, true);
    }
    public static Deal? dealFrom(State s, int from, int to) => (s.deals ?? new List<Deal>()).FirstOrDefault((d) => d.from == from && d.to == to);
    /// Why the waiting deal from `from` cannot be answered that way by `to`.
    public static string? dealBlock(State s, int from, int to, bool accept)
    {
        var d = dealFrom(s, from, to);
        if (d == null) return "No deal from them";
        if (!accept) return null;
        var why = d.terms != null ? dealTermsBlock(s, from, to, d.terms, true) : goodsBlock(s, from, to, d.give, d.get, true);
        if (why == null) return null;
        if (!why.StartsWith("They", StringComparison.Ordinal)) return "They can no longer keep their side";
        const string little = "They have too little", room = "They have no room for more";
        if (why.StartsWith(little, StringComparison.Ordinal)) return "You have too little" + why.Substring(little.Length);
        if (why.StartsWith(room, StringComparison.Ordinal)) return "You have no room for more" + why.Substring(room.Length);
        return why;
    }
    public static void answerDeal(State s, int from, int to, bool accept)
    {
        var d = dealFrom(s, from, to)!;
        s.deals = (s.deals ?? new List<Deal>()).Where((x) => x != d).ToList();
        if (accept && d.terms != null) strikeTerms(s, from, to, d.terms);
        else if (accept) strike(s, from, to, d.give, d.get);
    }
    /// The gold a computer player would pay for, or want for, one lot of a resource. Null if it will not deal in it.
    public static double? tradeQuote(State s, int me, int them, string dir, string res)
    {
        if (res == "gold" || !aiDealsIn(res)) return null;
        var lot = new Bundle { kind = res, n = TRADE_LOT };
        double mark = tradeLinked(s, me, them) ? 1 : NO_ROUTE_MARKUP;
        return dir == "buy" ? Math.Ceiling(goodWorth(s, them, lot, false) * mark) : Math.Floor(goodWorth(s, them, lot, true) / mark);
    }

    // ---------- each round ----------
    static readonly string[] FREE_SOLDIER = { "champion", "swordsman", "spearman", "warrior" };
    public static void realmRound(State s)
    {
        s.wars = s.wars.Where((w) => s.players[w.a].alive && s.players[w.b].alive).ToList();
        // an unanswered offer counts as refused; a refusal is remembered for 8 turns
        foreach (var o in s.offers) if (o.turn < s.turn - 1) o.refused = true;
        s.offers = s.offers.Where((o) => o.turn >= s.turn - 8 && s.players[o.from].alive && s.players[o.to].alive).ToList();
        if (s.deals != null) s.deals = s.deals.Where((d) => d.turn >= s.turn - 1 && s.players[d.from].alive && s.players[d.to].alive && !atWar(s, d.from, d.to)).ToList();
        pruneRoutes(s, true);
        paymentRound(s);
        ledgerRound(s);
        emergencyRound(s);
        opinionRound(s);
        foreach (var c in cityStates(s))
        {
            var st = c.state!;
            foreach (var p in s.players)
            {
                if (!p.alive) { st.influence[p.id] = 0; continue; }
                // routes carry goodwill; without them it fades
                bool trading = s.routes.Any((r) => r.owner == p.id && r.to == c.id);
                if (trading) addInfluence(s, c, p.id, 1);
                else if (st.influence[p.id] > 0 && !hasPolicy(s, p.id, "patronage") && s.turn % 2 == 0) st.influence[p.id]--;
            }
            settleAlly(c);
            if (st.kind == "arms" && (s.turn + c.id) % 15 == 0)
            {
                var ally = s.players.FirstOrDefault((p) => p.alive && standing(s, c, p.id) == "ally");
                var home = ally == null ? null : (s.cities.FirstOrDefault((k) => k.owner == ally.id && k.capital) ?? s.cities.FirstOrDefault((k) => k.owner == ally.id));
                if (ally != null && home != null)
                {
                    string type = FREE_SOLDIER.First((t) => t == "warrior" || (t == "champion" ? hasTech(s, ally.id, "plate") : t == "swordsman" ? hasTech(s, ally.id, "ironworking") : hasTech(s, ally.id, "bronze")));
                    int i = freeTileNear(s, home.x, home.y);
                    if (tileOwner(s, s.tiles[i]) == ally.id || i == idx(s, home.x, home.y))
                    {
                        var u = makeUnit(s, ally.id, type, i % s.w, i / s.w);
                        pushLog(s, $"{c.name} sends you soldiers", u.x, u.y, ally.id);
                    }
                }
            }
        }
    }
}
