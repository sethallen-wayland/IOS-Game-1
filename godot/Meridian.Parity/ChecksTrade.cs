// Rule checks for the fourth phase: trade routes at home feed cities, abroad they earn by the destination's quarters; they lay
// road, leave trading posts, and are stopped by raiders anywhere on their way.
using Meridian.Core;
using static Meridian.Core.Engine;

public static partial class Checks
{
    static void Trade()
    {
        State Traders()
        {
            var s = World(peace: true, w: 50); Tech(s, 0, "trade"); Tech(s, 1, "trade");
            foreach (var p in s.players) for (int i = 0; i < p.explored.Count; i++) p.explored[i] = 1;
            return s;
        }
        Test("trade: a route at home feeds its destination, more with a Harbour or a Forge there", () =>
        {
            var s = Traders(); var a = C(s, 0, 4, 10); var b = C(s, 0, 12, 10);
            applyAction(s, new Act { type = "route", from = a.id, to = b.id });
            var r = s.routes[0]; var y = routeYield(s, r);
            Eq((y.domestic, y.food, y.production, y.gold), (true, ROUTE_HOME_FOOD, ROUTE_HOME_PRODUCTION, 1.0), "the yield");
            True(cityYields(s, b).lines["food"].Any((l) => l.label == "Trade route" && l.n == ROUTE_HOME_FOOD), "the destination gets the food");
            b.quarters.Add(new CityQuarter { type = "forge", x = 13, y = 10 });
            Eq(routeYield(s, r).production, ROUTE_HOME_PRODUCTION + 1, "a Forge there adds production");
        });
        Test("trade: a route abroad earns by the destination's Markets and Harbour, and lore from a realm that knows more", () =>
        {
            var s = Traders(); var a = C(s, 0, 4, 10); var b = C(s, 1, 12, 10);
            openRoute(s, 0, a, b);
            double plain = routeYield(s, s.routes[0]).gold;
            b.quarters.Add(new CityQuarter { type = "market", x = 13, y = 10 });
            Eq(routeYield(s, s.routes[0]).gold, plain + 2, "a Market there: +2");
            Eq(routeYield(s, s.routes[0]).lore, 0.0, "no lore from a realm that knows no more");
            Tech(s, 1, "farming", "mining");
            Eq(routeYield(s, s.routes[0]).lore, 1.0, "lore from one that does");
        });
        Test("trade: caravans lay road along their way, one tile a turn", () =>
        {
            var s = Traders(); var a = C(s, 0, 4, 10); var b = C(s, 0, 12, 10);
            openRoute(s, 0, a, b);
            var path = s.routes[0].path;
            Eq((path[0], path[^1]), (idx(s, 4, 10), idx(s, 12, 10)), "the path runs city to city");
            Eq(path.Count, 9, "along the shortest way");
            routeRoads(s, 0); routeRoads(s, 0);
            Eq(path.Count((i) => s.tiles[i].road), 2, "two turns, two tiles");
        });
        Test("trade: a raider or an enemy soldier anywhere on the way stops the route", () =>
        {
            var s = Traders(); var a = C(s, 0, 4, 10); var b = C(s, 0, 14, 10);
            openRoute(s, 0, a, b);
            True(!routeYield(s, s.routes[0]).raided, "clear");
            var e = U(s, 1, "warrior", 9, 11);
            True(!routeYield(s, s.routes[0]).raided, "a soldier of a realm at peace does not");
            s.wars.Add(new War { a = 1, b = 0, since = 1 });
            True(routeYield(s, s.routes[0]).raided, "one at war beside the middle of the way does");
            e.x = 9; e.y = 14;
            True(!routeYield(s, s.routes[0]).raided, "three tiles off the way it does not");
        });
        Test("trade: a route that runs its course leaves a trading post, which extends reach from there", () =>
        {
            var s = Traders(); var a = C(s, 0, 2, 10); var b = C(s, 0, 13, 10); var far = C(s, 1, 25, 10);
            Eq(routeBlock(s, 0, a, far), "Too far: routes reach 12 tiles, from the city or a trading post", "23 tiles is too far");
            openRoute(s, 0, a, b); s.routes[0].until = s.turn;
            pruneRoutes(s, true);
            True(b.posts.Contains(0) && s.routes.Count == 0, "the route ended and left a post");
            Eq(routeBlock(s, 0, a, far), null, "from the post the far city is in reach");
        });
        Test("trade: each Market adds a route (up to three), and the first Harbour one more", () =>
        {
            var s = Traders(); var a = C(s, 0, 4, 10);
            Eq(routeCapacity(s, 0), 1, "one to begin with");
            a.quarters.Add(new CityQuarter { type = "market", x = 5, y = 10 }); a.quarters.Add(new CityQuarter { type = "harbour", x = 3, y = 10 });
            Eq(routeCapacity(s, 0), 3, "a Market and a Harbour");
            var b = C(s, 0, 20, 10); b.quarters.Add(new CityQuarter { type = "harbour", x = 21, y = 10 });
            Eq(routeCapacity(s, 0), 3, "a second Harbour adds none");
        });
    }
}
