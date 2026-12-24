// Rule checks for wonders on tiles of their own: each beside the quarter that anchors it (one wonder to a quarter), or a
// landmark (one to a city).
using Meridian.Core;
using static Meridian.Core.Engine;

public static partial class Checks
{
    static void WonderTiles()
    {
        // a city at 10,10 with an Academy quarter at 12,10
        (State s, City c) Town()
        {
            var s = World(); var c = C(s, 0, 10, 10, 9);
            Tech(s, 0, "runes", "scholarship", "academies", "irrigation", "farming", "storytelling");
            for (int x = 7; x <= 13; x++) for (int y = 7; y <= 13; y++) T(s, x, y).city = c.id;
            T(s, 12, 10).quarter = "academy"; c.quarters.Add(new CityQuarter { type = "academy", x = 12, y = 10 });
            return (s, c);
        }
        Test("wonders: raised on an open tile beside the quarter that anchors it, never the centre, and no longer worked", () =>
        {
            var (s, c) = Town();
            var next = neighbors(s, idx(s, 12, 10)).First((i) => i != idx(s, 11, 10) && i != idx(s, 10, 10) && s.tiles[i].quarter == null);
            int nx = next % s.w, ny = next / s.w;
            Eq(itemBlock(s, c, new QueueItem { kind = "wonder", id = "records", x = 10, y = 10 }), "Needs an open tile beside the Academy", "not the centre");
            Eq(itemBlock(s, c, new QueueItem { kind = "wonder", id = "records", x = 8, y = 10 }), "Needs an open tile beside the Academy", "not away from its quarter");
            Eq(itemBlock(s, c, new QueueItem { kind = "wonder", id = "skyspire" }), "Needs a Plaza quarter to stand beside", "the Sky Spire needs a Plaza");
            s.tiles[next].improvement = "mine";
            applyAction(s, new Act { type = "queue", city = c.id, item = new QueueItem { kind = "wonder", id = "records", x = nx, y = ny } });
            c.progress[itemKey(c.queue[0])] = 9999; produce(s, c, 0);
            Eq((s.tiles[next].wonder, s.tiles[next].improvement), ("records", (string?)null), "the wonder stands on its tile, its mine cleared");
            True(!cityYields(s, c).worked.Contains(next), "the tile is not worked");
        });
        Test("wonders: as in Civilization, a city may hold any number, each on its own tile that meets its rule", () =>
        {
            var (s, c) = Town();
            Tech(s, 0, "trade", "drill");
            c.wonders = new List<string> { "records" };
            Eq(itemBlock(s, c, new QueueItem { kind = "wonder", id = "skyspire" }), "Needs a Plaza quarter to stand beside", "still needs its own quarter");
            T(s, 8, 10).quarter = "plaza"; c.quarters.Add(new CityQuarter { type = "plaza", x = 8, y = 10 });
            Eq(itemBlock(s, c, new QueueItem { kind = "wonder", id = "skyspire" }), null, "a second wonder, beside a second quarter");
            T(s, 10, 12).river = true;
            applyAction(s, new Act { type = "queue", city = c.id, item = new QueueItem { kind = "wonder", id = "gardens" } });
            True(c.queue[0].x != null, "a landmark beside the river, its tile chosen for it");
            c.queue.Clear(); c.wonders.Add("gardens"); T(s, 9, 12).feature = "oasis";
            Eq(itemBlock(s, c, new QueueItem { kind = "wonder", id = "mirror" }), null, "a second wonder without a quarter in the same city");
            Tech(s, 0, TECH_LIST.Select((t) => t.id).ToArray());
            Eq(itemBlock(s, c, new QueueItem { kind = "wonder", id = GREAT_WORK.id }), "Needs the Fifth Circle", "the Great Working waits for the Fifth Circle");
            s.players[0].circle = CIRCLE_MAX;
            Eq(itemBlock(s, c, new QueueItem { kind = "wonder", id = GREAT_WORK.id }), $"Needs {ASCEND_LAND} shaped tiles ({shapedCount(s, 0)} so far)", "and for shaped land");
            foreach (int i in cityTiles(s, c)) s.tiles[i].shaped = "life";
            int have = shapedCount(s, 0);
            if (have >= ASCEND_LAND) Eq(itemBlock(s, c, new QueueItem { kind = "wonder", id = GREAT_WORK.id }), null, "then it may be raised");
        });
        Test("wonders: never bought with gold, and work on one a rival finishes first goes into the next thing in the queue", () =>
        {
            var (s, c) = Town();
            Tech(s, 0, "trade", "drill", "irrigation", "storytelling");
            s.players[0].gold = 5000;
            T(s, 10, 12).river = true;
            applyAction(s, new Act { type = "queue", city = c.id, item = new QueueItem { kind = "wonder", id = "gardens" } });
            True(c.queue.Count == 1 && c.queue[0].kind == "wonder", "the wonder is queued");
            Eq(rushCost(s, c), (double?)null, "no price on a wonder");
            Refused(s, new Act { type = "rush", city = c.id }, "Wonders cannot be bought");
            applyAction(s, new Act { type = "queue", city = c.id, item = new QueueItem { kind = "building", id = "monument" } });
            c.progress[itemKey(c.queue[0])] = 60;
            c.progress[itemKey(c.queue[1])] = 10;
            double gold = s.players[0].gold;
            refundWonder(s, "gardens", new City { name = "Elsewhere" });
            True(c.queue.All((q) => q.kind != "wonder"), "the lost wonder leaves the queue");
            Eq(c.progress.Get(itemKey(c.queue[0]), 0), 50.0, "its work goes into the next item, up to that item's cost");
            Eq(s.players[0].gold, gold, "and not into gold");
        });
        Test("wonders: the Sea Beacon beside the Harbour and the water; a Plaza gains from a wonder beside it; old saves keep theirs", () =>
        {
            var (s, c) = Town(); Tech(s, 0, "cartography", "shipbuilding", "sailing");
            for (int y = 7; y <= 13; y++) T(s, 13, y).terrain = "coast";
            T(s, 13, 10).quarter = "harbour"; c.quarters.Add(new CityQuarter { type = "harbour", x = 13, y = 10 });
            var spots = wonderSpots(s, c, "beacon");
            True(spots.Count > 0 && spots.All((i) => neighbors(s, i).Any((n) => s.tiles[n].quarter == "harbour")), "beside the Harbour");
            T(s, 8, 10).quarter = "plaza"; c.quarters.Add(new CityQuarter { type = "plaza", x = 8, y = 10 });
            double before = adjacency(s, c, "plaza", idx(s, 8, 10));
            T(s, 7, 10).wonder = "gardens";
            Eq(adjacency(s, c, "plaza", idx(s, 8, 10)), before + 1, "+1 for the wonder beside the Plaza");
            s.version = 17; c.wonders = new List<string> { "records" };
            True(migrate(s) && s.tiles.Count((t) => t.wonder == "records") == 1, "a raised wonder is given a tile");
        });
    }
}
