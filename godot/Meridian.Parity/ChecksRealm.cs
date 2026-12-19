// Rule checks for the second phase: traditions studied with culture, governments as slots, and policy cards that fill them.
using Meridian.Core;
using static Meridian.Core.Engine;

public static partial class Checks
{
    static void Realm()
    {
        Test("realm: a new realm is a Chiefdom with a Martial and an Economic slot, and culture completes traditions", () =>
        {
            var s = createGame(new GameConfig { seed = 5, size = "duel", players = new List<PlayerConfig> { new() { race = "humans", ai = true }, new() { race = "elves", ai = true } } });
            var p = s.players[0];
            Eq(p.government, "chiefdom", "the government");
            var sl = slotsOf(s, 0);
            Eq((sl["martial"], sl["economic"], sl["civic"], sl["wild"]), (1, 1, 0, 0), "the slots");
            True(canDo(s, new Act { type = "tradition", tradition = "statecraft" }) == null, "a later tradition can be aimed at");
            applyAction(s, new Act { type = "tradition", tradition = "statecraft" });
            Eq(p.tradition, "codeoflaws", "the way there starts at the root");
            p.culture = TRADITION_COST[1] - 1; traditionRound(s, 0);
            Eq(p.traditions.Count, 0, "a culture short is not enough");
            p.culture = 3 * TRADITION_COST[1] + TRADITION_COST[2]; traditionRound(s, 0);
            Eq(string.Join(",", p.traditions), "codeoflaws,craftsmanship,oraltradition", "three a turn at most, in order");
            Eq(p.swapTurn, s.turn, "cards may be changed freely this turn");
            traditionRound(s, 0);
            True(p.traditions.Contains("statecraft") && p.tradition == null, "and the goal on the next");
        });
        Test("realm: cards need their tradition and a free slot of their kind, and Wild takes anything", () =>
        {
            var s = World(); var p = s.players[0]; p.government = "chiefdom";
            True(canDo(s, new Act { type = "slot", policy = "discipline" }) != null, "closed before Code of Laws");
            p.traditions.AddRange(new[] { "codeoflaws", "militarytraining", "oraltradition" });
            applyAction(s, new Act { type = "slot", policy = "discipline" });
            Eq(canDo(s, new Act { type = "slot", policy = "levy" }), "No free slot for it", "one Martial slot");
            True(canDo(s, new Act { type = "slot", policy = "tradition" }) != null, "a Chiefdom has no Civic slot");
            applyAction(s, new Act { type = "slot", policy = "frontier" });
            p.traditions.Add("statecraft"); s.turn = 30;
            applyAction(s, new Act { type = "govern", government = "republic" });
            True(p.turmoilUntil == null, "leaving the Chiefdom brings no turmoil");
            Eq(string.Join(",", p.policies), "discipline,frontier", "a Republic has no Martial slot: Discipline sits in its Wild slot");
            Eq(canDo(s, new Act { type = "slot", policy = "levy" }), "No free slot for it", "and the Wild slot is full");
            applyAction(s, new Act { type = "slot", policy = "tradition" });
            True(p.policies.Contains("tradition"), "the Civic slot takes Tradition");
            p.traditions.Add("mysticism"); s.turn = 60;
            applyAction(s, new Act { type = "govern", government = "warhost" });
            Eq(string.Join(",", p.policies), "discipline,frontier", "a Warhost has no Civic slot: Tradition was put away");
        });
        Test("realm: taking a card out costs gold, except on the turn a tradition is completed or the government changes", () =>
        {
            var s = World(); var p = s.players[0]; p.government = "chiefdom"; p.traditions.Add("codeoflaws");
            s.turn = 10; p.swapTurn = 3; p.gold = 10;
            applyAction(s, new Act { type = "slot", policy = "discipline" });
            Eq(unslotCost(s, 0), CARD_CHANGE_GOLD, "the cost in the first age");
            True(canDo(s, new Act { type = "unslot", policy = "discipline" }) != null, "10 gold is not enough");
            p.swapTurn = 10;
            applyAction(s, new Act { type = "unslot", policy = "discipline" });
            Eq((p.gold, p.policies.Count), (10.0, 0), "free on a free turn");
        });
        Test("realm: governments need their tradition; a later change brings turmoil, and one held 20 turns leaves a legacy", () =>
        {
            var s = World(); var p = s.players[0]; p.government = "chiefdom";
            Eq(canDo(s, new Act { type = "govern", government = "monarchy" }), "Needs Statecraft", "closed");
            p.traditions.AddRange(new[] { "codeoflaws", "militarytraining", "statecraft" });
            s.turn = 5; applyAction(s, new Act { type = "govern", government = "monarchy" });
            s.turn = 15; True(canDo(s, new Act { type = "govern", government = "warhost" })!.Contains("turn 25"), "a change must wait 20 turns");
            s.turn = 25; applyAction(s, new Act { type = "govern", government = "warhost" });
            Eq(p.turmoilUntil, 25 + TURMOIL_TURNS, "turmoil");
            True(p.legacies.Contains("legacy-monarchy"), "the Monarchy's legacy");
            Eq(canDo(s, new Act { type = "govern", government = "chiefdom" }), "A realm cannot go back to a Chiefdom", "no way back");
            var sl = slotsOf(s, 0);
            Eq(sl["wild"], 0, "a Warhost has no Wild slot");
            p.traditions.Add("bureaucracy");
            Eq(slotsOf(s, 0)["wild"], 1, "Bureaucracy adds one to every government");
            True(canDo(s, new Act { type = "slot", policy = "legacy-monarchy" }) == null, "and the legacy fits it");
            True(canDo(s, new Act { type = "slot", policy = "legacy-republic" }) != null, "a legacy not earned does not");
        });
        Test("realm: the cards do what they say", () =>
        {
            var s = World(); var p = s.players[0]; p.government = "chiefdom";
            var c = C(s, 0, 5, 5, 3); c.capital = true; var far = C(s, 0, 25, 5, 3);
            var q = new QueueItem { kind = "unit", id = "warrior" };
            double plain = itemCost(s, c, q);
            p.policies.Add("levy"); Eq(itemCost(s, c, q), Math.Max(1, Js.Round(plain * 0.8)), "Levy: soldiers 20% cheaper");
            double str = cityStrength(s, c).Sum((l) => l.Item2);
            p.policies.Add("garrison"); Eq(cityStrength(s, c).Sum((l) => l.Item2), str + 6, "Garrison duty: +6 for a city");
            double sup = contentment(s, 0)[c.id].supply;
            p.policies.Add("festivals"); Eq(contentment(s, 0)[c.id].supply, sup + 1, "Festivals: +1 contentment");
            True(loyaltyLines(s, far).lines.Any((l) => l.label == "Far from the capital"), "a far city loses loyalty");
            p.government = "empire";
            True(!loyaltyLines(s, far).lines.Any((l) => l.label == "Far from the capital"), "but not in an Empire");
            double lore = cityYields(s, c).total["lore"];
            p.policies.Add("scholars"); Eq(cityYields(s, c).total["lore"], lore + 1, "Scholars: +1 lore");
            p.weariness = 0; double rate = wearyRate(s, 0); p.policies.Add("ironwill"); Eq(wearyRate(s, 0), rate / 2, "Iron will halves weariness");
        });
        Test("realm: a version 11 save keeps its government and cards, with the traditions behind them", () =>
        {
            var s = World(); s.version = 11; var p = s.players[0];
            p.government = "monarchy"; p.policies.AddRange(new[] { "tradition", "commerce", "discipline", "learning" });
            s.players[1].government = null;
            True(migrate(s) && s.version == STATE_VERSION, "migrated");
            foreach (var t in new[] { "statecraft", "oraltradition", "commercecharter", "foreigntrade", "codeoflaws", "recordedhistory", "craftsmanship" }) True(p.traditions.Contains(t), $"{t} granted");
            Eq(string.Join(",", p.policies), "tradition,commerce,discipline", "the cards that fit a Monarchy (Learning finds no second Civic slot)");
            Eq(s.players[1].government, "chiefdom", "no government becomes a Chiefdom");
        });
    }
}
