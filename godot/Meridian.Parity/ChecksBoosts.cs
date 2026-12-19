// Rule checks for the third phase: boosts on both trees, and the lore tree's new order.
using Meridian.Core;
using static Meridian.Core.Engine;

public static partial class Checks
{
    static void Boosts()
    {
        Test("boosts: every tech and tradition has a deed, and every race a tech of its own", () =>
        {
            foreach (var t in TECH_LIST) True(BOOST_BY_ID.ContainsKey(t.id), $"{t.id} has a boost");
            foreach (var t in TRADITION_LIST) True(BOOST_BY_ID.ContainsKey(t.id), $"{t.id} has a boost");
            Eq(BOOSTS.Count, TECH_LIST.Count + TRADITION_LIST.Count, "no boost for anything else");
            foreach (var r in RACE_LIST) True(RACE_BOOST.ContainsKey(r) && TECHS.ContainsKey(RACE_BOOST[r]), $"{r} has its own");
            var s = createGame(new GameConfig { seed = 5, size = "duel", players = new List<PlayerConfig> { new() { race = "seaelves", ai = true }, new() { race = "dwarves", ai = true } } });
            True(boosted(s, 0, "shipbuilding") && boosted(s, 1, "masonry"), "given at the start");
        });
        Test("boosts: a deed done takes 40% off, once, and is told", () =>
        {
            var s = World(); var p = s.players[0];
            Eq(techCostFor(s, 0, "masonry"), TECH_COST[2], "full price");
            var c = C(s, 0, 10, 10); T(s, 11, 10).improvement = "quarry";
            boostRound(s, 0);
            True(boosted(s, 0, "masonry"), "a quarry boosts Masonry");
            Eq(techCostFor(s, 0, "masonry"), Js.Round(TECH_COST[2] * 0.6), "40% off");
            True(s.log.Any((l) => l.player == 0 && l.text.StartsWith("Insight:") && l.text.Contains("Masonry")), "told");
            int n = s.log.Count; boostRound(s, 0);
            Eq(s.log.Count, n, "not told twice");
            p.techs.Add("bronze"); p.lore = Js.Round(TECH_COST[2] * 0.6); p.research = "masonry";
            s.turn = 2; startTurn(s, 0);
            True(p.techs.Contains("masonry"), "researched at the boosted price");
            p.traditions.Add("codeoflaws"); C(s, 0, 20, 10);
            boostRound(s, 0);
            True(!boosted(s, 0, "codeoflaws"), "a tradition already known is not boosted");
            True(boosted(s, 0, "herding"), "two cities boost Herding");
            Eq(traditionCostFor(s, 0, "statecraft"), TRADITION_COST[2], "a tradition at full price before its deed (4 cities)");
        });
        Test("lore tree: roads come with The Wheel, the Library with Runes, the College with Scholarship", () =>
        {
            var s = World(); var c = C(s, 0, 10, 10);
            var b = U(s, 0, "builder", 11, 10);
            True(canDo(s, new Act { type = "work", unit = b.id, job = "road" })?.Contains("Wheel") == true, "no roads without it");
            Tech(s, 0, "wheel");
            Eq(canDo(s, new Act { type = "work", unit = b.id, job = "road" }), null, "roads with it");
            Eq(BUILDINGS["library"].tech, "runes", "Library");
            Eq(BUILDINGS["college"].tech, "scholarship", "College");
        });
        Test("boosts: a version 12 save gains the race's boost, and roads stay open to a realm that had Engineering", () =>
        {
            var s = World(); s.version = 12; s.players[0].techs.Add("engineering"); s.players[0].boosts = null!;
            True(migrate(s) && s.version == STATE_VERSION, "migrated");
            True(s.players[0].techs.Contains("wheel"), "The Wheel granted");
            True(boosted(s, 0, "trade") && boosted(s, 1, "archery"), "race boosts");
        });
    }
}
