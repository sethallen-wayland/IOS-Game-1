// The spell tree, opinion between realms and the dread meter, as the screens see them: plain records, and the ONE place that fills them.
//
// PROVISIONAL. The rules for these three systems are not in this tree's Meridian.Core yet. Until they are, this file hands the
// screens made-up sample data (modelled on src/engine/magic.ts, opinion.ts, dread.ts and data.ts) when a sample stage is chosen,
// and nothing at all otherwise, so a real match is unchanged. The screens (DeepPanels.cs, RealmPanel.cs, Panels.cs, MatchScreen.cs)
// read only the records below and never the core's members for these systems: when the core arrives, only the bodies of the
// members of DeepModels marked WIRE change. Each says which core call it expects to stand on.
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
/// `Gift(gold)`, `OfferPact()`, `AnswerPact(accept)`: true when the rules took it.
public sealed record OpinionModel(int Id, string Race, string Name, double Opinion, IReadOnlyList<OpinionLine> Lines, string Mood, string MoodText,
    double Mine, IReadOnlyList<OpinionLine> MyLines, bool AtWar, bool Feared, int PactUntil, int PactTurnsLeft, bool PactOffered,
    bool CanGift, string? GiftWhy, int GiftUseful, int GiftStep, int GiftMax, Func<int, double> GiftGain,
    bool CanPact, string? PactWhy, int PactAt, int PactTurns, bool WarBreaksPact, string? WarWarning, bool Scried,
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
    // ================= PROVISIONAL: sample data =================
    /// Which made-up state to show: null (none: the screens show nothing of the three systems), "closed", "early", "mid" or "late".
    /// Set by `--deep=` and the test step `deep:`. Goes away when the core is wired in.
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
    static readonly Dictionary<string, string> AFFINITY = new()
    {
        ["elves"] = "life", ["lizardfolk"] = "life", ["drakkull"] = "flame", ["dwarves"] = "flame", ["orcs"] = "flame", ["humans"] = "sight", ["halflings"] = "sight", ["darkelves"] = "shadow",
    };
    const int AFFINITY_CUT = 25, PACT_AT = 30, PACT_TURNS = 30, GIFT_STEP = 10, GIFT_MAX = 500, GIFT_CAP = 25;
    /// The school a spell belongs to, for its picture, where only the id is known (the spells of today's core carry no school).
    static string SchoolOf(string id) => SPELLS.FirstOrDefault((d) => d.id == id)?.school ?? "";

    // ================= the spell tree =================
    /// WIRE: Engine.spellTree(s, me), field for field; StudySpell = (id) => act(new Act { type = "study", spell = id });
    /// RaceName from RACES, AffinityCut and TierCosts from the core's constants (AFFINITY_CUT, STUDY_COST).
    /// Null: there is no spell tree to show (today: unless a sample stage is chosen).
    public static SpellTreeModel? Spells(State s, int me, Func<Act, bool> act)
    {
        if (sample == null) return null;
        int stage = Stage;
        var p = s.players[me];
        string lean = AFFINITY.GetValueOrDefault(p.race, "");
        // how far along each school is, what is being studied and how much of it is done
        var done = stage switch { 2 => new[] { 2, 1, 2, 0 }, 3 => new[] { 5, 4, 3, 2 }, _ => new[] { 0, 0, 0, 0 } };
        string? study = stage switch { 2 => "regrowth", 3 => "warcall", _ => null };
        double pts = stage switch { 2 => 64, 3 => 150, _ => 0 }, rate = stage switch { 1 => 4, 2 => 9, 3 => 16, _ => 0 }, crystal = stage switch { 2 => 1, 3 => 1, _ => 0 };
        int tierOpen = stage switch { 1 => 2, 2 => 3, 3 => 4, _ => 0 };
        double cost(Def d) => d.school == lean ? Math.Round(STUDY_COST[d.tier] * (100 - AFFINITY_CUT) / 100) : STUDY_COST[d.tier];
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
            open && cur == null && schools.Any((c) => c.Spells.Any((x) => x.State == "available")), tierOpen, tierOpen is > 0 and < 4 ? TIER_TECH[Math.Max(3, tierOpen + 1)] : null,
            p.mana, crystal, 0, 1, RACES[p.race].name, AFFINITY_CUT, STUDY_COST.Skip(1).ToList(),
            (id) => { picked = id; return true; }); // sample: nothing reaches the match
    }
    static int crystal(this Def d) => d.tier == 3 ? 1 : d.tier == 4 ? 2 : 0;

    /// WIRE: Engine.spellTree(s, me).idle (or a cheaper core call). Asked every time the bars are drawn.
    public static bool StudyIdle(State s, int me) => sample != null && Spells(s, me, (_) => false) is { Idle: true };

    // ================= casting =================
    /// The spells that can be chosen to cast, and the casts left this turn. Today this stands on the core as it is (spells come with
    /// research: knownSpells, spellCost, castsAllowed); in a sample stage the sample's studied spells are listed too, and casting those does nothing.
    /// WIRE: from Engine.spellTree(s, me): the studied spells, with Why = castWhy ?? castReady(s, me, id), Target from the spell's definition,
    /// Left = castsAllowed - casts; Cast = (id, x, y) => act(new Act { type = "cast", spell = id, x = x, y = y }).
    public static CastModel Casting(State s, int me, Func<Act, bool> act)
    {
        var p = s.players[me];
        double allowed = castsAllowed(s, me), left = Math.Max(0, allowed - p.casts);
        var list = new List<CastEntry>();
        foreach (var d in knownSpells(s, me))
        {
            double cost = spellCost(s, me, d.id);
            list.Add(new CastEntry(d.id, d.name, d.desc, SchoolOf(d.id), d.target, cost, 0, 0, left <= 0 ? T.match.noCasts : p.mana < cost ? T.match.needMana(cost) : null));
        }
        double crystal = 0;
        if (Spells(s, me, act) is { } tree)
        {
            crystal = tree.Crystal;
            foreach (var c in tree.Schools.SelectMany((x) => x.Spells))
                if (c.State == "studied" && list.All((e) => e.Id != c.Id))
                    list.Add(new CastEntry(c.Id, c.Name, c.Desc, c.School, c.Target, c.Mana, c.Crystal, c.Dread, c.CastWhy ?? (p.mana < c.Mana ? T.match.needMana(c.Mana) : null)));
        }
        return new CastModel(p.mana, crystal, left, allowed, list,
            (id, x, y) => SPELL_BY_ID.ContainsKey(id) && act(new Act { type = "cast", spell = id, x = x, y = y })); // a sample-only spell: nothing happens
    }
    /// The tiles a spell can be cast on now (what the map lights for the player to choose from).
    /// WIRE: Engine.spellTiles(s, me, spell) (scry reaches any found rival city, so not reachTiles).
    public static IReadOnlyCollection<int> CastTiles(State s, int me, string spell)
    {
        var o = new List<int>();
        if (!SPELL_BY_ID.ContainsKey(spell)) return o; // a sample-only spell
        foreach (int i in reachTiles(s, me)) if (string.IsNullOrEmpty(castBlock(s, me, spell, i % s.w, i / s.w))) o.Add(i);
        return o;
    }

    // ================= opinion =================
    /// The rivals who have offered a pact and wait for an answer (for the bell). WIRE: opinionView(s, me) where pactOffered.
    public static IReadOnlyList<int> PactOffers(State s, int me)
    {
        var o = new List<int>();
        if (sample == null) return o;
        foreach (var r in s.players) if (r.id != me && r.alive && hasMet(s, me, r.id) && Opinion(s, me, r.id, (_) => false) is { PactOffered: true }) o.Add(r.id);
        return o;
    }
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
    /// WIRE: the entry of Engine.opinionView(s, me) with this id, field for field (lines → Lines with TurnsLeft null unless the core
    /// comes to give it); PactTurnsLeft = pactUntil - s.turn; GiftStep 10, GiftMax 500, PactAt 30, PactTurns 30 from the core's constants;
    /// GiftGain(gold) from the core's gift arithmetic (1 for every 10 gold up to its cap: giftStanding is taken to be what giftUseful buys);
    /// Gift = (gold) => act(new Act { type = "giftGold", player = rival, gold = gold }); OfferPact = () => act(new Act { type = "pact", player = rival });
    /// AnswerPact = (yes) => act(new Act { type = "pactAnswer", player = rival, accept = yes }).
    /// Null: nothing to show for this rival (today: unless a sample stage is chosen).
    public static OpinionModel? Opinion(State s, int me, int rival, Func<Act, bool> act)
    {
        if (Stage == 0) return null;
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
        int until = signed ? s.turn + (pacts.Contains(rival) ? PACT_TURNS : 18) : 0;
        bool offered = kind == 5 && !war && !signed && !answered.Contains(rival);
        string? giftWhy = war ? "You are at war with them" : p.gold < GIFT_STEP ? $"Needs {GIFT_STEP} gold" : null;
        int useful = (int)Math.Min(Math.Min(GIFT_MAX, Math.Floor(p.gold / GIFT_STEP) * GIFT_STEP), room * GIFT_STEP);
        string? pactWhy = war ? "You are at war with them" : signed ? $"A pact holds until turn {until}" : offered ? null
            : n < PACT_AT ? $"They do not think well enough of you: a pact needs +{PACT_AT} (now {Js.Str(n)})" : null;
        return new OpinionModel(rival, o.race, RACES[o.race].name, n, lines, mood, moodText, 0, Array.Empty<OpinionLine>(), war, lines.Any((l) => l.Label == "Feared as the leader"),
            until, signed ? until - s.turn : 0, offered, giftWhy == null, giftWhy, useful, GIFT_STEP, GIFT_MAX, (gold) => Math.Min(Math.Floor((double)gold / GIFT_STEP), room),
            pactWhy == null, pactWhy, PACT_AT, PACT_TURNS, signed, signed ? $"This breaks your pact: every realm that has met you will think {20} worse of you, and they {60} worse" : null, false,
            (gold) => { gifts[rival] = sent + (int)Math.Min(Math.Floor((double)gold / GIFT_STEP), room); return true; }, // sample: no gold moves
            () => { pacts.Add(rival); return true; },
            (yes) => { answered.Add(rival); if (yes) pacts.Add(rival); return true; });
    }

    // ================= dread =================
    /// WIRE: Engine.dreadView(s, me), field for field (steps → Steps, causes → Causes).
    /// Null: there is no dread meter to show (today: unless a sample stage is chosen).
    public static DreadModel? Dread(State s, int me)
    {
        int stage = Stage;
        if (stage == 0) return null;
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
