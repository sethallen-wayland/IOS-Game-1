// Rule checks for wonders on tiles of their own, one to a city.
using Meridian.Core;
using static Meridian.Core.Engine;

public static partial class Checks
{
    static void WonderTiles()
    {
        Test("wonders: raised on an open tile of the city's own, never its centre, and that tile is no longer worked", () =>
        {
            var s = World(); var c = C(s, 0, 10, 10); Tech(s, 0, "irrigation", "farming");
            Eq(itemBlock(s, c, new QueueItem { kind = "wonder", id = "gardens", x = 10, y = 10 }), "Needs an open tile of the city's, not its centre or a quarter", "not the centre");
            T(s, 11, 10).quarter = "academy";
            Eq(itemBlock(s, c, new QueueItem { kind = "wonder", id = "gardens", x = 11, y = 10 }), "Needs an open tile of the city's, not its centre or a quarter", "not a quarter");
            T(s, 10, 11).improvement = "farm";
            applyAction(s, new Act { type = "queue", city = c.id, item = new QueueItem { kind = "wonder", id = "gardens", x = 10, y = 11 } });
            Eq((c.queue[0].x, c.queue[0].y), ((int?)10, (int?)11), "the tile chosen");
            True(!quarterSpotOk(s, c, "academy", idx(s, 10, 11)), "a quarter may not take the wonder's tile");
            c.progress[itemKey(c.queue[0])] = 9999; produce(s, c, 0);
            Eq((T(s, 10, 11).wonder, T(s, 10, 11).improvement), ("gardens", (string?)null), "the wonder stands on its tile, its farm cleared");
            True(c.wonders!.Contains("gardens"), "and counts for the city");
            True(!cityYields(s, c).worked.Contains(idx(s, 10, 11)), "the tile is not worked");
        });
        Test("wonders: a city may hold only one, built or queued", () =>
        {
            var s = World(); var c = C(s, 0, 10, 10); Tech(s, 0, "irrigation", "farming", "scholarship", "runes");
            applyAction(s, new Act { type = "queue", city = c.id, item = new QueueItem { kind = "wonder", id = "gardens" } });
            True(c.queue[0].x != null, "queued without a tile, it takes one");
            Eq(itemBlock(s, c, new QueueItem { kind = "wonder", id = "records" }), "Another wonder is in the queue: a city may hold only one", "one in the queue");
            c.queue.Clear(); c.wonders = new List<string> { "gardens" };
            Eq(itemBlock(s, c, new QueueItem { kind = "wonder", id = "records" }), $"{c.name} already holds a wonder: a city may hold only one", "one built");
            Tech(s, 0, TECH_LIST.Select((t) => t.id).ToArray());
            Eq(itemBlock(s, c, new QueueItem { kind = "wonder", id = GREAT_WORK.id }), null, "the Great Work is not held to it");
            var d = C(s, 0, 20, 10);
            Eq(itemBlock(s, d, new QueueItem { kind = "wonder", id = "records" }), null, "another city may");
        });
        Test("wonders: a coastal wonder stands beside the water; a version 17 save gives raised wonders their tiles", () =>
        {
            var s = World(); var c = C(s, 0, 10, 10); Tech(s, 0, "cartography", "shipbuilding", "sailing");
            T(s, 10, 11).terrain = "coast"; T(s, 10, 12).terrain = "coast"; T(s, 11, 12).city = c.id;
            Eq(itemBlock(s, c, new QueueItem { kind = "wonder", id = "beacon", x = 10, y = 8 }), "Needs an open tile of the city's beside the water", "not inland");
            Eq(itemBlock(s, c, new QueueItem { kind = "wonder", id = "beacon", x = 11, y = 12 }), null, "beside the coast");
            s.version = 17; c.wonders = new List<string> { "records" };
            True(migrate(s) && s.tiles.Count((t) => t.wonder == "records") == 1, "given a tile");
        });
    }
}
