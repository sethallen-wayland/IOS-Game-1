// The spell tree, opinion between realms and the dread meter, as the screens see them: plain records, and the ONE place that fills them.
//
// The screens (DeepPanels.cs, RealmPanel.cs, Panels.cs, MatchScreen.cs) read only the records below and never the core's members
// for these systems: the members of DeepModels are the whole of what they know. Each fills its record from the core's own view
// (Engine.spellTree, opinionView / rivalView, dreadView) and sends orders through the screen's act().
// For pictures and tests there are also made-up states (`Sample`, set by --deep= and the test step deep:); they never reach the match.
using System;
using System.Collections.Generic;
using System.Linq;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Game;

// ---------- the spell tree (Engine.spellTree → SpellTreeView / SchoolView / SpellView) ----------

/// One spell of the tree. `State`: studied | studying | available | locked; `Why`: why it is locked. `Turns`: to finish studying it at the
/// present rate; `Progress`: 0..1 of the one being studied. `Target` is the spell's target kind ("realm": cast without choosing a tile).
public sealed record SpellCard(string Id, string Name, string Desc, string School, int Tier, bool Mastery, double StudyCost, double Mana, int Crystal,
    double Dread, int Cooldown, string State, string? Why, int Turns, double Progress, bool Castable, string? CastWhy, int ReadyTurn, string Target);

/// A school: its five spells in the order they are studied. `Affinity`: the player's race studies it for less.
public sealed record SchoolColumn(string Id, string Name, string Desc, bool Affinity, IReadOnlyList<SpellCard> Spells, int Studied, bool Mastered);

/// The whole tree for one player. `Idle`: nothing is being studied though something could be (the "Choose what to study" prompt).
/// `TierOpen`: the highest tier that can be studied (0..4); `NextTier`: the name of the research that opens the next.
/// `StudySpell(id)` asks the rules to study a spell; true when they took it (the screen then draws itself again).
public sealed record SpellTreeModel(bool Open, string? ClosedWhy, IReadOnlyList<SchoolColumn> Schools, string? Study, string? StudyName, double StudyPts,
    double StudyCost, int TurnsLeft, double Rate, bool Idle, int TierOpen, string? NextTier, double ManaStock, double Crystal, int Casts, int CastsAllowed,
    string RaceName, int AffinityCut, IReadOnlyList<double> TierCosts, Func<string, bool> StudySpell)
{
    public SpellCard? Find(string? id) => id == null ? null : Schools.SelectMany((c) => c.Spells).FirstOrDefault((c) => c.Id == id);
}

// ---------- casting (the list the Spells panel offers) ----------

/// A spell that can be chosen to cast. `Why`: why not just now (no casts left, too little mana or crystal, cooling down).
public sealed record CastEntry(string Id, string Name, string Desc, string School, string Target, double Mana, int Crystal, double Dread, string? Why)
{
    /// Cast on the whole realm: there is no tile to choose, so the panel casts it directly.
    public bool Direct => Target == "realm";
}
/// `Cast(spell, x, y)` casts on a tile (0, 0 for a spell on the whole realm); true when the rules took it.
public sealed record CastModel(double Mana, double Crystal, double Left, double Allowed, IReadOnlyList<CastEntry> Spells, Func<string, int, int, bool> Cast)
{
    public CastEntry? Find(string? id) => id == null ? null : Spells.FirstOrDefault((c) => c.Id == id);
}

// ---------- opinion (Engine.opinionView → RivalView) ----------

/// One thing that makes up an opinion. `TurnsLeft`: until it has faded away; null when it lasts as long as its cause, or is not known.
public sealed record OpinionLine(string Label, double N, int? TurnsLeft = null);

/// What one rival thinks of the player (`Opinion`, -100..100, and its `Lines`), and what can be done about it.
/// `Mood`: hostile | wary | neutral | warm | friendly, with `MoodText` to show. `Mine`/`MyLines`: the player's realm's opinion of them.
/// `PactUntil`: the turn a pact holds until (0: none), `PactTurnsLeft` with it. `PactOffered`: they have offered one and wait for an answer.
/// `GiftUseful`: the most gold worth sending now; `GiftGain(gold)`: the opinion that much would buy. Gifts go in steps of `GiftStep` up to `GiftMax`.
/// `Intel`: what Scry and Foresight show of this realm just now, as lines to list (empty when neither is in force).
/// `Gift(gold)`, `OfferPact()`, `AnswerPact(accept)`: true when the rules took it.
public sealed record OpinionModel(int Id, string Race, string Name, double Opinion, IReadOnlyList<OpinionLine> Lines, string Mood, string MoodText,
    double Mine, IReadOnlyList<OpinionLine> MyLines, bool AtWar, bool Feared, int PactUntil, int PactTurnsLeft, bool PactOffered,
    bool CanGift, string? GiftWhy, int GiftUseful, int GiftStep, int GiftMax, Func<int, double> GiftGain,
    bool CanPact, string? PactWhy, int PactAt, int PactTurns, bool WarBreaksPact, string? WarWarning, bool Scried, IReadOnlyList<string> Intel,
    Func<int, bool> Gift, Func<bool> OfferPact, Func<bool, bool> AnswerPact);

// ---------- dread (Engine.dreadView → DreadView) ----------

/// A threshold of the meter. `Reached`: dread is at or past it; `InForce`: what it brings holds now (some hold a while after dread falls back).
public sealed record DreadStep(double At, string Name, string Effect, bool InForce, bool Reached);
public sealed record DreadLine(string Label, double N);
/// The world's dread and the player's own share of it. `Next`: the next threshold ahead (0: none). `Every`: dread rises by 1 every so many turns.
public sealed record DreadModel(double Value, double Max, IReadOnlyList<DreadStep> Steps, int Next, string Summary, double Taint, double WorstTaint,
    bool MostTainted, bool LeastTainted, string TaintText, bool Citadel, int? CitadelX, int? CitadelY, bool Fallen, int Every, IReadOnlyList<DreadLine> Causes);

/// The adapter. Everything the screens know of spells, opinion and dread comes through here.
public static class DeepModels
{
    // ================= made-up states, for pictures and tests only =================
    /// Which made-up state to show in place of the match's own: null (none: the real thing), "closed", "early", "mid" or "late".
    /// Set by `--deep=` and the test step `deep:`. Presses in a made-up state change only the made-up state.
    public static string? Sample { get => sample; set { sample = value is "closed" or "early" or "mid" or "late" ? value : null; picked = null; gifts.Clear(); pacts.Clear(); answered.Clear(); } }
    static string? sample;
    /// What has been pressed in the sample, so that the screens can be seen to answer: nothing here touches the match.
    static string? picked;
    static readonly Dictionary<int, int> gifts = new();
    static readonly HashSet<int> pacts = new(), answered = new();
    static int Stage => sample switch { "early" => 1, "mid" => 2, "late" => 3, _ => 0 };

    // ---- sample numbers, from src/engine/data.ts ----
    static readonly (string id, string name, string desc)[] SCHOOLS =
    {
        ("life", "Life", "Healing, harvest and the keeping of what is yours"),
        ("flame", "Flame", "Fire and speed for the field of battle"),
        ("sight", "Sight", "Seeing far, going unseen, and turning minds"),
        ("shadow", "Shadow", "Ruin and thralls, paid for in dread"),
    };
    sealed record Def(string id, string name, string school, int tier, double mana, string target, string desc, bool mastery = false, double dread = 0, int cooldown = 0);
    static readonly Def[] SPELLS =
    {
        new("mend", "Mend", "life", 1, 15, "ownUnit", "Heal one of your units by 40"),
        new("harvest", "Harvest blessing", "life", 2, 30, "ownCity", "+50% food in a city for 8 turns"),
        new("regrowth", "Regrowth", "life", 3, 35, "ownTile", "Mend a pillaged improvement on your land, or raise a forest on bare ground; +1 food there for 10 turns"),
        new("sanctuary", "Sanctuary", "life", 4, 50, "ownCity", "For 8 turns a city cannot lose loyalty and heals your units in and beside it by 20 a turn"),
        new("hallow", "Hallow", "life", 4, 60, "realm", "Dread falls by 10 and your taint by 15", true, 0, 20),
        new("firebolt", "Firebolt", "flame", 1, 25, "enemyUnit", "30 damage to an enemy unit outside a city"),
        new("haste", "Haste", "flame", 2, 20, "ownUnit", "+2 moves for one of your units this turn"),
        new("flamewall", "Flame wall", "flame", 3, 35, "tile", "A line of 3 tiles burns for 5 turns: enemy soldiers who step onto it take 20"),
        new("meteor", "Meteor", "flame", 4, 60, "tile", "40 damage to enemy units on a tile and 15 to those beside it; an enemy city there loses as much from its defences"),
        new("warcall", "Warcall", "flame", 4, 70, "realm", "All your units fight at +5 strength for 3 turns", true, 0, 10),
        new("farsight", "Farsight", "sight", 1, 10, "tile", "Map everything within 4 tiles of a spot"),
        new("veil", "Veil", "sight", 2, 20, "tile", "Your units within 2 tiles of a spot go unseen for 3 turns, except from the next tile"),
        new("scry", "Scry", "sight", 3, 30, "rivalSeen", "Choose a rival city you have found: for 10 turns you see that realm’s stocks, study and opinions"),
        new("sway", "Sway", "sight", 4, 50, "rivalCity", "A rival city in reach loses 15 loyalty", false, 0, 5),
        new("foresight", "Foresight", "sight", 4, 60, "realm", "For 10 turns you see what every rival is building and studying and every hidden unit, and your units defend at +3", true, 0, 10),
        new("wither", "Wither", "shadow", 1, 15, "enemyTile", "Ruin an improvement on an enemy’s land", false, 1),
        new("banish", "Banish", "shadow", 2, 35, "roamer", "Destroy a raider or thrall outright"),
        new("raisethrall", "Raise thrall", "shadow", 3, 40, "tile", "A thrall rises on open ground and fights for you for 10 turns", false, 3),
        new("blight", "Blight", "shadow", 4, 50, "rivalCity", "A rival city in reach loses half its food for 6 turns", false, 5),
        new("dominion", "Dominion", "shadow", 4, 80, "tile", "Up to 3 thralls within 3 tiles of a spot fight for you for 5 turns, then crumble", true, 8, 15),
    };
    static readonly double[] STUDY_COST = { 0, 20, 50, 110, 200 };
    static readonly string[] TIER_TECH = { "", "Rites", "Rites", "Enchanting", "Arcana" };
    const int SAMPLE_CUT = 25, SAMPLE_PACT_AT = 30, SAMPLE_PACT_TURNS = 30, GIFT_STEP = 10, GIFT_MAX = 500, GIFT_CAP = 25;

    // ================= the spell tree =================
    /// Engine.spellTree(s, me), field for field; a press on a card sends the action "study".
    public static SpellTreeModel Spells(State s, int me, Func<Act, bool> act)
    {
        if (sample != null) return SampleSpells(s, me);
        var v = spellTree(s, me);
        var schools = v.schools.Select((sc) => new SchoolColumn(sc.id, sc.name, sc.desc, sc.affinity, sc.spells.Select((x) =>
            new SpellCard(x.id, x.name, x.desc, x.school, x.tier, x.mastery, x.studyCost, x.mana, x.crystal, x.dread, x.cooldown, x.state, x.why, x.turns,
                x.studyCost > 0 ? Math.Clamp(x.progress / x.studyCost, 0, 1) : 0, x.castable, x.castWhy, x.readyTurn, x.def.target)).ToList(), sc.studied, sc.mastered)).ToList();
        return new SpellTreeModel(v.open, v.closedWhy, schools, v.study, v.studyName, v.studyPts, v.studyCost, v.turnsLeft, v.rate, v.idle, v.tierOpen, v.nextTier,
            v.manaStock, v.crystal, v.casts, v.castsAllowed, RACES[s.players[me].race].name, (int)AFFINITY_CUT, Engine.STUDY_COST.Values.ToList(),
            (id) => act(new Act { type = "study", spell = id }));
    }
    /// Whether the player should be asked to choose a spell to study. Asked every time the bars are drawn.
    /// True when a policy slot stands empty and an open card would fill it.
    public static bool CardsIdle(State s, int me) => POLICIES.Any((x) => !s.players[me].policies.Contains(x.id) && slotBlock(s, me, x.id) == null);
    public static bool StudyIdle(State s, int me)
    {
        if (sample != null) return SampleSpells(s, me).Idle;
        var p = s.players[me];
        return p.study == null && hasTech(s, me, "rites") && openStudies(s, me).Count > 0;
    }
    static SpellTreeModel SampleSpells(State s, int me)
    {
        int stage = Stage;
        var p = s.players[me];
        string lean = Engine.AFFINITY.Get(p.race, "");
        // how far along each school is, what is being studied and how much of it is done
        var done = stage switch { 2 => new[] { 2, 1, 2, 0 }, 3 => new[] { 5, 4, 3, 2 }, _ => new[] { 0, 0, 0, 0 } };
        string? study = stage switch { 2 => "regrowth", 3 => "warcall", _ => null };
        double pts = stage switch { 2 => 64, 3 => 150, _ => 0 }, rate = stage switch { 1 => 4, 2 => 9, 3 => 16, _ => 0 }, crystal = stage switch { 2 => 1, 3 => 1, _ => 0 };
        int tierOpen = stage switch { 1 => 2, 2 => 3, 3 => 4, _ => 0 };
        double cost(Def d) => d.school == lean ? Math.Round(STUDY_COST[d.tier] * (100 - SAMPLE_CUT) / 100) : STUDY_COST[d.tier];
        string? why(Def d, int k, int have) => tierOpen == 0 ? "Needs Rites" : d.tier > tierOpen ? $"Tier {d.tier} needs {TIER_TECH[d.tier]}" : k > have ? $"Needs {SPELLS.Where((x) => x.school == d.school).ElementAt(k - 1).name} first" : null;
        if (picked != null)
        {
            // a press in the sample: that spell is the one being studied, from nothing, if it could be
            var d = SPELLS.First((x) => x.id == picked); int si = Array.FindIndex(SCHOOLS, (x) => x.id == d.school), k = SPELLS.Where((x) => x.school == d.school).ToList().IndexOf(d);
            if (k >= done[si] && why(d, k, done[si]) == null) { if (study != picked) pts = 0; study = picked; }
        }
        var schools = new List<SchoolColumn>();
        for (int si = 0; si < SCHOOLS.Length; si++)
        {
            var sc = SCHOOLS[si]; var list = SPELLS.Where((d) => d.school == sc.id).ToList(); var cards = new List<SpellCard>();
            for (int k = 0; k < list.Count; k++)
            {
                var d = list[k]; double c = cost(d);
                bool studied = k < done[si], studying = !studied && study == d.id;
                string? lockWhy = studied ? null : why(d, k, done[si]);
                string state = studied ? "studied" : studying ? "studying" : lockWhy == null ? "available" : "locked";
                int turns = studied ? 0 : (int)Math.Max(1, Math.Ceiling((c - (studying ? pts : 0)) / Math.Max(1, rate)));
                string? castWhy = !studied ? "Not studied" : d.crystal() > crystal ? $"Needs {d.crystal()} crystal" : null;
                cards.Add(new SpellCard(d.id, d.name, d.desc, d.school, d.tier, d.mastery, c, d.mana, d.crystal(), d.dread, d.cooldown, state, lockWhy, turns,
                    studying ? Math.Clamp(pts / c, 0, 1) : studied ? 1 : 0, studied && castWhy == null, castWhy, 0, d.target));
            }
            schools.Add(new SchoolColumn(sc.id, sc.name, sc.desc, sc.id == lean, cards, done[si], done[si] >= list.Count));
        }
        var cur = schools.SelectMany((c) => c.Spells).FirstOrDefault((c) => c.Id == study);
        bool open = tierOpen > 0;
        return new SpellTreeModel(open, open ? null : "Research Rites to open the study of magic", schools, cur?.Id, cur?.Name, cur != null ? pts : 0, cur?.StudyCost ?? 0, cur?.Turns ?? 0, rate,
            open && cur == null && schools.Any((c) => c.Spells.Any((x) => x.State == "available")), tierOpen, tierOpen == 0 ? "Rites opens tiers 1 and 2" : tierOpen == 2 ? "Enchanting opens tier 3" : tierOpen == 3 ? "Arcana opens tier 4 and the masteries" : null,
            p.mana, crystal, 0, 1, RACES[p.race].name, SAMPLE_CUT, STUDY_COST.Skip(1).ToList(),
            (id) => { picked = id; return true; });
    }
    static int crystal(this Def d) => d.tier == 3 ? 1 : d.tier == 4 ? 2 : 0;

    // ================= casting =================
    /// The studied spells, each with why it cannot be cast this turn (castReady: casts, cooldown, mana, crystal; and for a spell on the
    /// whole realm castBlock, as it has no tile to refuse). `Cast` sends the action "cast".
    public static CastModel Casting(State s, int me, Func<Act, bool> act)
    {
        var p = s.players[me];
        double allowed = castsAllowed(s, me);
        var list = knownSpells(s, me).Select((d) => new CastEntry(d.id, d.name, d.desc, d.school, d.target, spellCost(s, me, d.id), d.crystal, spellDread(s, me, d.id),
            d.target == "realm" ? castBlock(s, me, d.id, 0, 0) : castReady(s, me, d.id))).ToList();
        return new CastModel(p.mana, p.stock.Get("crystal", 0), Math.Max(0, allowed - p.casts), allowed, list, (id, x, y) => act(new Act { type = "cast", spell = id, x = x, y = y }));
    }
    /// The tiles a spell can be cast on now (what the map lights for the player to choose from): Engine.spellTiles.
    public static IReadOnlyCollection<int> CastTiles(State s, int me, string spell) => SPELL_BY_ID.ContainsKey(spell) ? spellTiles(s, me, spell) : new List<int>();

    // ================= opinion =================
    /// The rivals who have offered a pact and wait for an answer (for the bell).
    public static IReadOnlyList<int> PactOffers(State s, int me)
    {
        if (sample != null) return s.players.Where((r) => r.id != me && r.alive && hasMet(s, me, r.id) && SampleOpinion(s, me, r.id) is { PactOffered: true }).Select((r) => r.id).ToList();
        return s.players.Where((r) => r.id != me && r.alive && pactOfferFrom(s, r.id, me) != null).Select((r) => r.id).ToList();
    }
    /// Engine.rivalView(s, me, rival) (an entry of opinionView), field for field. The turns each line has left are worked out here from the
    /// memories behind it (each fades by 1 a turn; a line of several lasts as long as its longest). Orders: "giftGold", "pact", "pactAnswer".
    /// Null for a rival not yet met.
    public static OpinionModel? Opinion(State s, int me, int rival, Func<Act, bool> act)
    {
        if (sample != null) return SampleOpinion(s, me, rival);
        var v = rivalView(s, me, rival);
        if (!v.met) return null;
        var lasts = new Dictionary<string, int>();
        foreach (var m in s.memories)
            if (m.holder == rival && m.of == me && MEMORY_LABEL.TryGetValue(m.kind, out var label))
                lasts[label] = Math.Max(lasts.GetValueOrDefault(label), (int)Math.Abs(memoryNow(s, m.n, m.turn)));
        List<OpinionLine> lines(List<Line> l, bool timed) => l.Select((x) => new OpinionLine(x.label, x.n, timed && lasts.TryGetValue(x.label, out int t) && t > 0 ? t : null)).ToList();
        double room = Math.Max(0, OPINION_GIFT_CAP - v.giftStanding);
        // what Scry and Foresight show of them
        var o = s.players[rival]; var intel = new List<string>();
        if (v.scried)
        {
            var held = STRATEGICS.Where((k) => o.stock.Get(k, 0) != 0).Select((k) => $"{RESOURCE_NAME[k].ToLowerInvariant()} {Js.Str(o.stock.Get(k, 0))}").ToList();
            intel.Add(T.deep.scryStocks(Js.Str(Math.Floor(o.gold)), Js.Str(Math.Floor(o.mana)), held));
            intel.Add(o.study != null ? T.deep.scryStudy(SPELL_BY_ID[o.study].name, studyTurns(s, rival, o.study)) : T.deep.scryNoStudy);
            foreach (var x in s.players)
                if (x.id != rival && x.id != me && x.alive && hasMet(s, me, x.id))
                { double n = opinion(s, rival, x.id); intel.Add(T.deep.scryOpinion(RACES[x.race].name, T.signed(n), moodText(n))); }
        }
        if (foresees(s, me))
        {
            foreach (var c in s.cities)
                if (c.owner == rival) intel.Add(T.deep.foreBuilds(p_explored(s, me, c) ? c.name : "?", c.queue.Count > 0 ? itemName(s, c, c.queue[0]) : T.deep.foreNothing));
            if (!v.scried) intel.Add(o.study != null ? T.deep.scryStudy(SPELL_BY_ID[o.study].name, studyTurns(s, rival, o.study)) : T.deep.scryNoStudy);
        }
        return new OpinionModel(v.id, v.race, v.name, v.opinion, lines(v.lines, true), v.mood, v.moodText, v.mine, lines(v.myLines, false), v.atWar, v.feared,
            v.pactUntil, v.pactUntil != 0 ? v.pactUntil - s.turn : 0, v.pactOffered, v.canGift, v.giftWhy, v.giftUseful, GIFT_GOLD_PER, GIFT_GOLD_MAX,
            (gold) => Math.Min(giftOpinion(gold), room), v.canPact, v.pactWhy, (int)PACT_AT, PACT_TURNS, v.warBreaksPact, v.warWarning, v.scried, intel,
            (gold) => act(new Act { type = "giftGold", player = rival, gold = gold }),
            () => act(new Act { type = "pact", player = rival }),
            (yes) => act(new Act { type = "pactAnswer", player = rival, accept = yes }));
    }
    static bool p_explored(State s, int me, City c) => s.players[me].explored[idx(s, c.x, c.y)] != 0;

    // sample opinions: lines of (label, amount, turns left)
    static readonly (string, double, int?)[][] OPINIONS =
    {
        /* 0 no feelings */ Array.Empty<(string, double, int?)>(),
        /* 1 wary       */ new (string, double, int?)[] { ("Settled by the border", -10, 10), ("Blighted a city", -9, 9), ("Trade", 5, 5) },
        /* 2 friendly   */ new (string, double, int?)[] { ("Trade", 15, 15), ("Gifts of gold", 12, 12), ("At war with a common enemy", 15, null) },
        /* 3 hostile    */ new (string, double, int?)[] { ("Took a city", -28, 28), ("Settled by the border", -6, 6), ("Feared as the leader", -25, null), ("Trade", 5, 5) },
        /* 4 warm, pact */ new (string, double, int?)[] { ("Trade", 20, 20), ("Gifts of gold", 14, 14), ("Won over a city-state", -10, 10) },
        /* 5 they offer */ new (string, double, int?)[] { ("Trade", 10, 10), ("Gifts of gold", 8, 8), ("At war with a common enemy", 15, null) },
        /* 6 broke pact */ new (string, double, int?)[] { ("Broke a pact", -52, 52), ("Known to break pacts", -17, 17), ("Declared war", -34, 34), ("Razed a city", -9, 9) },
    };
    static readonly int[][] DEALT = { new[] { 0 }, new[] { 0, 1, 0 }, new[] { 2, 3, 4, 5, 1 }, new[] { 6, 5, 4, 2, 3 } };
    static OpinionModel? SampleOpinion(State s, int me, int rival)
    {
        if (Stage == 0 || !hasMet(s, me, rival)) return null;
        var o = s.players[rival]; var p = s.players[me];
        var met = s.players.Where((x) => x.id != me && x.alive && hasMet(s, me, x.id)).Select((x) => x.id).ToList();
        var deal = DEALT[Stage]; int kind = deal[Math.Max(0, met.IndexOf(rival)) % deal.Length];
        bool war = atWar(s, me, rival);
        var lines = OPINIONS[kind].Select((l) => new OpinionLine(l.Item1, l.Item2, l.Item3)).ToList();
        if (war && lines.All((l) => l.Label != "Declared war")) lines.Insert(0, new OpinionLine("Declared war", -40, 40));
        // gifts sent in the sample
        int sent = gifts.GetValueOrDefault(rival);
        double had = lines.Where((l) => l.Label == "Gifts of gold").Sum((l) => l.N), room = Math.Max(0, GIFT_CAP - had - sent);
        if (sent > 0)
        {
            lines.RemoveAll((l) => l.Label == "Gifts of gold");
            lines.Add(new OpinionLine("Gifts of gold", had + sent, (int)(had + sent)));
        }
        double n = Math.Clamp(lines.Sum((l) => l.N), -100, 100);
        string mood = n <= -30 ? "hostile" : n <= -10 ? "wary" : n < 10 ? "neutral" : n < 30 ? "warm" : "friendly";
        string moodText = mood switch { "hostile" => "Hostile", "wary" => "Wary", "warm" => "Warm", "friendly" => "Friendly", _ => "Neutral" };
        bool signed = (kind == 4 && !war) || pacts.Contains(rival);
        int until = signed ? s.turn + (pacts.Contains(rival) ? SAMPLE_PACT_TURNS : 18) : 0;
        bool offered = kind == 5 && !war && !signed && !answered.Contains(rival);
        string? giftWhy = war ? "You are at war with them" : p.gold < GIFT_STEP ? $"Needs {GIFT_STEP} gold" : null;
        int useful = (int)Math.Min(Math.Min(GIFT_MAX, Math.Floor(p.gold / GIFT_STEP) * GIFT_STEP), room * GIFT_STEP);
        string? pactWhy = war ? "You are at war with them" : signed ? $"A pact holds until turn {until}" : offered ? null
            : n < SAMPLE_PACT_AT ? $"They do not think well enough of you: a pact needs +{SAMPLE_PACT_AT} (now {Js.Str(n)})" : null;
        return new OpinionModel(rival, o.race, RACES[o.race].name, n, lines, mood, moodText, 0, Array.Empty<OpinionLine>(), war, lines.Any((l) => l.Label == "Feared as the leader"),
            until, signed ? until - s.turn : 0, offered, giftWhy == null, giftWhy, useful, GIFT_STEP, GIFT_MAX, (gold) => Math.Min(Math.Floor((double)gold / GIFT_STEP), room),
            pactWhy == null, pactWhy, SAMPLE_PACT_AT, SAMPLE_PACT_TURNS, signed, signed ? $"War now breaks your pact: the {RACES[o.race].name} think 100 worse of you, and every realm that knows you 20 worse" : null, kind == 2,
            kind == 2 ? new[] { "Scry: 212 gold, 64 mana; iron 4, horses 2", "Scry: studying Flame wall, 5 turns", "Scry: they think -22 of the Gorrakh (Wary: will not trade)" } : Array.Empty<string>(),
            (gold) => { gifts[rival] = sent + (int)Math.Min(Math.Floor((double)gold / GIFT_STEP), room); return true; },
            () => { pacts.Add(rival); return true; },
            (yes) => { answered.Add(rival); if (yes) pacts.Add(rival); return true; });
    }

    // ================= dread =================
    /// Engine.dreadView(s, me), field for field.
    public static DreadModel Dread(State s, int me)
    {
        if (sample != null) return SampleDread(s, me);
        var v = dreadView(s, me);
        return new DreadModel(v.value, v.max, v.steps.Select((x) => new DreadStep(x.at, x.name, x.effect, x.inForce, x.reached)).ToList(), v.next, v.summary, v.taint, v.worstTaint,
            v.mostTainted, v.leastTainted, v.taintText, v.citadel, v.citadelX, v.citadelY, v.fallen, v.every, v.causes.Select((x) => new DreadLine(x.label, x.n)).ToList());
    }
    static DreadModel SampleDread(State s, int me)
    {
        int stage = Math.Max(1, Stage);
        double v = stage switch { 1 => 12, 2 => 58, _ => 93 };
        bool fury = stage == 3; // it has been to 100 and has not yet fallen below 90
        var steps = new List<DreadStep>
        {
            new(25, "Omens", "Raiders fight at +5 strength", v >= 25, v >= 25),
            new(50, "The Citadel rises", "The Ashen Citadel stands in the wild lands and sends out thralls", v >= 50, v >= 50),
            new(75, "The thrall tide", "Thralls march from the Citadel twice as often", v >= 75, v >= 75),
            new(100, "Fury", "Every thrall fights at +10 strength until dread falls below 90", fury, v >= 100),
        };
        var next = steps.FirstOrDefault((x) => !x.Reached);
        double taint = stage switch { 1 => 0, 2 => 9, _ => 31 }, worst = stage switch { 1 => 3, 2 => 14, _ => 31 };
        bool most = stage == 3, least = stage == 1;
        string taintText = most ? "Yours is the most tainted realm: thralls seek out your lands first"
            : least ? "Yours is the least tainted realm: once the Citadel stands, every city of yours gains +1 contentment"
            : "Thralls seek out the most tainted realm; the least tainted gains +1 contentment in every city once the Citadel stands";
        var causes = stage switch
        {
            1 => new List<DreadLine> { new("The passing of years", 9), new("Ruins plundered", 4), new("Thralls and lairs destroyed", -1) },
            2 => new List<DreadLine> { new("The passing of years", 21), new("Cities captured", 9), new("Soldiers lost in war", 14), new("Ruins plundered", 8), new("Shadow spells", 12), new("Thralls slain", -2), new("Lairs cleared", -4) },
            _ => new List<DreadLine> { new("The passing of years", 38), new("Cities captured", 15), new("Cities razed", 12), new("Soldiers lost in war", 27), new("Ruins plundered", 10), new("Shadow spells", 24), new("Thralls slain", -13), new("Lairs cleared", -8), new("Hallow", -10) },
        };
        var cit = s.dark.city == null ? null : s.cities.FirstOrDefault((c) => c.id == s.dark.city);
        string summary = next != null ? $"Dread {Js.Str(v)} of 100 · at {Js.Str(next.At)}: {next.Name.ToLowerInvariant()}" : $"Dread {Js.Str(v)} of 100";
        if (fury) summary = $"Dread {Js.Str(v)} of 100 · the thralls’ fury lasts until dread falls below 90";
        return new DreadModel(v, 100, steps, next != null ? (int)next.At : 0, summary, taint, worst, most, least, taintText, v >= 50, cit?.x, cit?.y, false, 4, causes);
    }
}
