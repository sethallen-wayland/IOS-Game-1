// What the screens need to show the spell tree, what rivals think, and dread: the rules' own answers, gathered in one place
// so that no screen has to work them out again. Everything here only reads the state.
namespace Meridian.Core;

/// One spell as the spell tree shows it to a player.
public class SpellView
{
    public SpellDef def = new();
    public string id = "";
    public string name = "";
    public string desc = "";
    public string school = "";
    /// 1 to 4; a mastery is tier 4.
    public int tier;
    public bool mastery;
    /// Study it takes for this player (their affinity counted) and what a cast costs them now.
    public double studyCost;
    public double mana;
    public int crystal;
    public double dread;
    public int cooldown;
    /// studied | studying | available | locked.
    public string state = "";
    /// Why it cannot be studied now, when locked. Null otherwise.
    public string? why;
    /// Turns to learn it at the present rate (for the spell being studied, counting the study saved). 0 once studied.
    public int turns;
    /// Study saved toward it (only for the one being studied).
    public double progress;
    /// For a studied spell: whether it could be cast this turn (casts, cooldown, mana, crystal), and why not.
    public bool castable;
    public string? castWhy;
    /// The first turn it may be cast again, while cooling down. 0 otherwise.
    public int readyTurn;
}
public class SchoolView
{
    public string id = "";
    public string name = "";
    public string desc = "";
    /// True for the school this player's race studies at a quarter less.
    public bool affinity;
    /// The five spells in the order they are studied.
    public List<SpellView> spells = new();
    public int studied;
    public bool mastered;
}
public class SpellTreeView
{
    /// False until the realm knows Rites: nothing can be studied.
    public bool open;
    /// What to tell the player while the tree is closed. Null once open.
    public string? closedWhy;
    public List<SchoolView> schools = new();
    /// The spell being studied, its study saved and needed, and turns left. Null / 0 when idle.
    public string? study;
    public string? studyName;
    public double studyPts;
    public double studyCost;
    public int turnsLeft;
    /// Study gained each turn (mana income before upkeep, never less than 1).
    public double rate;
    /// True when nothing is being studied though something could be.
    public bool idle;
    /// The highest tier this realm may study now (0 to 4), and what opens the next one.
    public int tierOpen;
    public string? nextTier;
    public double manaStock;
    public double crystal;
    public int casts;
    public int castsAllowed;
}

/// What one rival thinks of a player, and what can be done about it.
public class RivalView
{
    public int id;
    public string race = "";
    public string name = "";
    public bool met;
    /// Their opinion of the viewer, -100 to 100, and what makes it up. Empty until they have met.
    public double opinion;
    public List<Line> lines = new();
    /// hostile | wary | neutral | warm | friendly, and the words for it.
    public string mood = "";
    public string moodText = "";
    /// The viewer's own regard for them is not kept for people: this is only filled for computer-run viewers, or when asked for.
    public double mine;
    public List<Line> myLines = new();
    public bool atWar;
    public bool feared;
    /// The turn a truce or a pact with them holds until; 0 for none.
    public int truceUntil;
    public int pactUntil;
    /// True when they have offered the viewer a pact that waits for an answer.
    public bool pactOffered;
    public bool canGift;
    public string? giftWhy;
    /// The most gold worth sending now: more would buy no further opinion. 0 when gifts can do no more.
    public int giftUseful;
    /// What gifts already count for with them, and the most they can.
    public double giftStanding;
    public bool canPact;
    public string? pactWhy;
    /// True when declaring war now would break a pact, with what that costs.
    public bool warBreaksPact;
    public string? warWarning;
    /// True while the viewer's Scry shows this realm's stocks, study and opinions.
    public bool scried;
    /// How much the viewer can see of them (accessTier: 1 met, 2 envoy, trade route or pact, 3 allied). Below 2 `lines` is empty: only
    /// the total and the mood are known.
    public int access;
    /// Their public temperament (what pleases and angers them), and their hidden trait: null until allied, or while scried.
    public string temper = "";
    public string? trait;
    /// From access 2 (or while scried): their stocks and gold, and their capital's yields (food, production, gold, lore, culture, mana).
    public JsMap<double>? stocks;
    public double? gold;
    public string? capital;
    public JsMap<double>? capitalYields;
    /// From access 3: each of their cities with its size, and the yields of the whole realm.
    public List<(string name, int size)>? cities;
    public JsMap<double>? realmYields;
    /// A denouncement each way: turns until yours gives cause for war (0: it does now; -1: none), and whether they have denounced you.
    public int denounceCauseIn = -1;
    public bool denouncedBy;
    public bool envoy;
    public string? envoyWhy;
    public string? denounceWhy;
}

public class DreadStepView { public int at; public string name = ""; public string effect = ""; public bool inForce; public bool reached; }
public class DreadView
{
    public double value;
    public double max;
    public List<DreadStepView> steps = new();
    /// The next threshold above the present value, or 0 at the top.
    public int next;
    /// One line on where things stand.
    public string summary = "";
    /// The viewer's own taint, the most any realm carries, and where the viewer stands.
    public double taint;
    public double worstTaint;
    public bool mostTainted;
    public bool leastTainted;
    public string taintText = "";
    public bool citadel;
    public int? citadelX;
    public int? citadelY;
    public bool fallen;
    /// Every `every` turns dread rises by 1 on its own.
    public int every;
    /// What feeds and what lowers dread, as lines to list.
    public List<Line> causes = new();
}

public static partial class Engine
{
    // ---------- the spell tree ----------
    public static SpellView spellView(State s, int pid, string id)
    {
        var p = s.players[pid]; var d = SPELL_BY_ID[id];
        bool studied = p.spells.Contains(id);
        string? why = studied ? null : studyBlock(s, pid, id);
        var v = new SpellView
        {
            def = d, id = d.id, name = d.name, desc = d.desc, school = d.school, tier = d.tier, mastery = d.mastery, studyCost = studyCost(s, pid, id), mana = spellCost(s, pid, id),
            crystal = d.crystal, dread = spellDread(s, pid, id), cooldown = d.cooldown,
            state = studied ? "studied" : p.study == id ? "studying" : why == null ? "available" : "locked",
            why = why, turns = studied ? 0 : studyTurns(s, pid, id), progress = p.study == id ? p.studyPts : 0,
        };
        if (studied)
        {
            v.castWhy = castReady(s, pid, id);
            v.castable = v.castWhy == null;
            int ready = p.cooldown.Get(id, 0);
            v.readyTurn = ready > s.turn ? ready : 0;
        }
        return v;
    }
    /// Everything the spell tree screen shows a player.
    public static SpellTreeView spellTree(State s, int pid)
    {
        var p = s.players[pid];
        bool open = hasTech(s, pid, "rites");
        int tier = !open ? 0 : hasTech(s, pid, "arcana") ? 4 : hasTech(s, pid, "enchanting") ? 3 : 2;
        var v = new SpellTreeView
        {
            open = open, closedWhy = open ? null : $"Spell study opens with {circleOf("rites")}",
            study = p.study, studyName = p.study != null ? SPELL_BY_ID[p.study].name : null, studyPts = p.studyPts,
            studyCost = p.study != null ? studyCost(s, pid, p.study) : 0, turnsLeft = p.study != null ? studyTurns(s, pid, p.study) : 0,
            rate = studyRate(manaGross(s, pid)), tierOpen = tier,
            nextTier = tier == 0 ? $"The First Circle opens tiers 1 and 2" : tier == 2 ? $"The {circleName(TECHS["enchanting"].tier)} opens tier 3" : tier == 3 ? $"The {circleName(TECHS["arcana"].tier)} opens tier 4 and the masteries" : null,
            manaStock = p.mana, crystal = p.stock["crystal"], casts = p.casts, castsAllowed = castsAllowed(s, pid),
        };
        foreach (var sc in SCHOOLS)
        {
            var spells = schoolSpells(sc.id).Select((d) => spellView(s, pid, d.id)).ToList();
            v.schools.Add(new SchoolView
            {
                id = sc.id, name = sc.name, desc = sc.desc, affinity = AFFINITY.Get(p.race, "") == sc.id, spells = spells,
                studied = spells.Count((x) => x.state == "studied"), mastered = spells.Any((x) => x.mastery && x.state == "studied"),
            });
        }
        v.idle = open && p.study == null && v.schools.Any((sc) => sc.spells.Any((x) => x.state == "available"));
        return v;
    }

    // ---------- what rivals think ----------
    public static string moodName(double n) => n <= -MOOD_AT ? "hostile" : n < 0 ? "wary" : n >= MOOD_AT ? "friendly" : n > 0 ? "warm" : "neutral";
    public static string moodText(double n) => n <= -MOOD_AT ? "Hostile: quick to war, will not trade" : n < TRADE_OPINION ? "Wary: will not trade" : n < 0 ? "Wary" : n >= MOOD_AT ? "Friendly: a pact can be offered" : n > 20 ? "Warm: comes to terms sooner" : n > 0 ? "Warm" : "Neutral";
    /// The most gold worth sending `to` now: more would buy no further opinion. 0 when gifts can do no more or none can be sent.
    public static int giftUseful(State s, int from, int to)
    {
        double room = OPINION_GIFT_CAP - giftStanding(s, to, from);
        int gold = (int)Math.Min(Math.Min(GIFT_GOLD_MAX, Math.Floor(s.players[from].gold / GIFT_GOLD_PER) * GIFT_GOLD_PER), Math.Max(0, room) * GIFT_GOLD_PER);
        return gold >= GIFT_GOLD_PER ? gold : 0;
    }
    /// True while `viewer`'s Scry shows realm `of`.
    public static bool scries(State s, int viewer, int of) => viewer != NEUTRAL && s.players[viewer].scry != null && s.players[viewer].scry!.TryGetValue(of, out int until) && until >= s.turn;
    /// True while `viewer`'s Foresight shows what every rival builds and studies.
    public static bool foresees(State s, int viewer) => viewer != NEUTRAL && (s.players[viewer].foresightUntil ?? 0) >= s.turn;
    /// What one rival thinks of `viewer`, and whether a gift or a pact is possible. Works on whoever's turn it is.
    public static RivalView rivalView(State s, int viewer, int of)
    {
        var o = s.players[of];
        bool met = hasMet(s, viewer, of);
        var v = new RivalView { id = of, race = o.race, name = RACES[o.race].name, met = met, atWar = atWar(s, viewer, of), feared = s.feared.Contains(of) };
        if (!o.alive) { v.mood = "neutral"; v.moodText = "Fallen"; v.giftWhy = v.pactWhy = "They have fallen"; return v; }
        if (!met) { v.mood = "neutral"; v.moodText = "Not yet met"; v.giftWhy = v.pactWhy = "You have not met them"; return v; }
        v.lines = opinionLines(s, of, viewer);
        v.opinion = opinion(s, of, viewer);
        v.mood = moodName(v.opinion); v.moodText = moodText(v.opinion);
        v.myLines = opinionLines(s, viewer, of); v.mine = opinion(s, viewer, of);
        v.truceUntil = truceUntil(s, viewer, of); v.pactUntil = pactUntil(s, viewer, of);
        v.pactOffered = pactOfferFrom(s, of, viewer) != null;
        v.giftStanding = giftStanding(s, of, viewer);
        v.giftUseful = giftUseful(s, viewer, of);
        v.giftWhy = giftGoldBlock(s, viewer, of, GIFT_GOLD_PER) ?? (v.giftUseful == 0 ? "Gifts can do no more: they fade in time" : null);
        v.canGift = v.giftWhy == null;
        v.pactWhy = pactBlock(s, viewer, of);
        v.canPact = v.pactWhy == null;
        v.warBreaksPact = v.pactUntil != 0;
        v.warWarning = v.warBreaksPact ? $"War now breaks your pact: the {v.name} think {Js.Str(-OPINION_BROKE - OPINION_WAR)} worse of you, and every realm that knows you {Js.Str(-OPINION_FAITH)} worse" : null;
        v.scried = scries(s, viewer, of);
        // how much the viewer sees of them
        v.access = accessTier(s, viewer, of);
        v.temper = TEMPERS.TryGetValue(o.race, out var tm) ? tm.text : "";
        if (v.access >= 3 || v.scried) v.trait = tm?.trait;
        if (v.access < 2) v.lines = new();
        if (v.access >= 2 || v.scried)
        {
            v.stocks = new JsMap<double>(); foreach (var k in STRATEGICS) v.stocks[k] = o.stock.Get(k, 0);
            v.gold = Math.Floor(o.gold);
            var cap = s.cities.FirstOrDefault((c) => c.owner == of && c.capital);
            if (cap != null) { v.capital = cap.name; v.capitalYields = yieldsOf(s, new[] { cap }); }
        }
        if (v.access >= 3)
        {
            var mine = s.cities.Where((c) => c.owner == of).ToList();
            v.cities = mine.Select((c) => (c.name, c.size)).ToList();
            v.realmYields = yieldsOf(s, mine);
        }
        v.denounceCauseIn = denounceCauseIn(s, viewer, of);
        v.denouncedBy = denouncementOf(s, of, viewer) != null;
        v.envoy = hasEmbassy(s, viewer, of);
        v.envoyWhy = envoyBlock(s, viewer, of);
        v.denounceWhy = denounceBlock(s, viewer, of);
        return v;
    }
    static JsMap<double> yieldsOf(State s, IEnumerable<City> cities)
    {
        var m = new JsMap<double>();
        foreach (var k in new[] { "food", "production", "gold", "lore", "culture", "mana" }) m[k] = 0;
        foreach (var c in cities)
        {
            var y = cityYields(s, c, contentment(s, c.owner)).total;
            foreach (var k in m.Keys) m[k] += Math.Floor(y.Get(k, 0));
        }
        return m;
    }
    /// Every other realm as `viewer` sees it, in seat order.
    public static List<RivalView> opinionView(State s, int viewer) => s.players.Where((o) => o.id != viewer).Select((o) => rivalView(s, viewer, o.id)).ToList();

    // ---------- dread ----------
    public static DreadView dreadView(State s, int pid)
    {
        var size = MAP_SIZES[s.size];
        var v = new DreadView { value = s.dark.dread, max = DREAD_MAX, citadel = s.dark.city != null, fallen = s.dark.fallen, every = size.dreadEvery };
        for (int k = 0; k < DREAD_STEPS.Count; k++)
        {
            var d = DREAD_STEPS[k];
            v.steps.Add(new DreadStepView { at = d.at, name = d.name, effect = d.effect, inForce = !s.dark.fallen && (s.dark.band > k || (k == 1 && s.dark.city != null)), reached = s.dark.dread >= d.at });
            if (v.next == 0 && s.dark.dread < d.at) v.next = d.at;
        }
        var c = citadel(s);
        if (c != null) { v.citadelX = c.x; v.citadelY = c.y; }
        v.summary = s.dark.fallen ? "The Citadel has been thrown down: the dark power is gone, and dread with it"
            : v.next == 0 ? "Dread is at its height" : $"Dread {Js.Str(s.dark.dread)} of {Js.Str(DREAD_MAX)}: at {v.next}, {DREAD_STEPS.First((d) => d.at == v.next).effect.ToLowerInvariant()}";
        if (pid != NEUTRAL)
        {
            v.taint = s.players[pid].taint;
            foreach (var o in s.players) if (o.alive) v.worstTaint = Math.Max(v.worstTaint, o.taint);
            v.mostTainted = !s.dark.fallen && mostTainted(s) == pid;
            v.leastTainted = !s.dark.fallen && leastTainted(s, pid);
            v.taintText = s.dark.fallen ? "Taint no longer matters"
                : v.mostTainted ? "Yours is the most tainted realm: thralls seek out your cities"
                : v.leastTainted ? (s.dark.city != null ? "Yours is the least tainted realm: +1 contentment in every city while the Citadel stands" : "Yours is the least tainted realm: +1 contentment in every city once the Citadel stands")
                : "Thralls seek out the most tainted realm; the least tainted is calmer once the Citadel stands";
        }
        v.causes = new List<Line>
        {
            new($"Every {size.dreadEvery} turns", 1), new("A city captured", DREAD_CAPTURE), new($"Every {DREAD_LOSSES} soldiers lost in wars between realms", 1), new("A ruin plundered", size.ruinDread),
            new("Shadow spells (half again under a Magocracy)", SPELLS.Where((d) => d.dread > 0).Max((d) => d.dread)),
            new("A thrall slain", -DREAD_THRALL), new("A raider lair cleared", -DREAD_LAIR), new("Hallow", -HALLOW_DREAD),
        };
        return v;
    }
}
