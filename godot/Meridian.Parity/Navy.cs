// Why computer players build few ships: how far they get along shipbuilding -> a coastal city (a Harbour is optional) -> ships.
//   dotnet run -c Release --project godot/Meridian.Parity -- navy [N=12] [size=small]
using Meridian.Core;

public static class Navy
{
    public static int Run(string[] args)
    {
        int n = args.Length > 1 ? int.Parse(args[1]) : 12; string size = args.Length > 2 ? args[2] : "small";
        int[] at = { 40, 80, 120, 160 };
        var tech = new double[at.Length]; var coastal = new double[at.Length]; var harb = new double[at.Length]; var ships = new double[at.Length]; var seats = new double[at.Length];
        var citiesAt = new double[at.Length]; var settlersAt = new double[at.Length]; var freeSites = new double[at.Length];
        int settlersBuilt = 0, settlersAboard = 0, founded = 0, abroad = 0, abroadShip = 0;
        int[] Land(State s, int from)
        {
            var seen = new HashSet<int> { from }; var q = new Queue<int>(seen);
            while (q.Count > 0) { int c = q.Dequeue(); foreach (int nb in Engine.neighbors(s, c)) if (!Engine.isWater(s.tiles[nb]) && seen.Add(nb)) q.Enqueue(nb); }
            return seen.ToArray();
        }
        int built = 0, loads = 0, landings = 0, overseas = 0, ferryMatches = 0;
        for (int k = 0; k < n; k++)
        {
            var races = Balance.RacesFor(size, k); int seen = 0; var known = new HashSet<int>();
            var aboard = new HashSet<int>(); var settlerSeen = new HashSet<int>(); var sailed = new HashSet<int>(); int loadsBefore = loads;
            Balance.Play(1000 + k * 13, size, races, (s, a) =>
            {
                // transports: a move that put a unit aboard, a move that took one ashore, and cities founded by settlers that sailed
                if (a.type == "move" && Engine.unitById(s, a.unit) is Unit mu)
                {
                    if (mu.carrier != null && aboard.Add(mu.id)) { loads++; sailed.Add(mu.id); }
                    else if (mu.carrier == null && aboard.Remove(mu.id)) landings++;
                }
                if (a.type == "found" && sailed.Contains(a.unit)) overseas++;
                if (a.type == "found" && s.cities.Count > 0)
                {
                    founded++;
                    var nc = s.cities.MaxBy(c => c.id)!;
                    var first = s.cities.Where(c => c.owner == nc.owner).MinBy(c => c.id)!;
                    if (first != nc && !Land(s, Engine.idx(s, first.x, first.y)).Contains(Engine.idx(s, nc.x, nc.y))) { abroad++; if (sailed.Contains(a.unit)) abroadShip++; }
                }
                foreach (var u in s.units) if (u.type == "settler" && u.carrier != null && settlerSeen.Add(-u.id)) settlersAboard++;
                foreach (var u in s.units) if (u.type == "settler" && settlerSeen.Add(u.id)) settlersBuilt++;
                foreach (var u in s.units) if (u.owner >= 0 && Engine.unitDef(s, u).cls == "naval" && known.Add(u.id)) built++;
                if (seen < at.Length && s.turn > at[seen])
                {
                    int free = 0;
                    for (int i = 0; i < s.tiles.Count; i++) if (string.IsNullOrEmpty(Engine.foundBlock(s, 0, i % s.w, i / s.w))) free++;
                    foreach (var p in s.players.Where(p => p.alive))
                    {
                        seats[seen]++; freeSites[seen] += free;
                        citiesAt[seen] += s.cities.Count(c => c.owner == p.id);
                        settlersAt[seen] += s.units.Count(u => u.owner == p.id && u.type == "settler");
                        if (p.techs.Contains("shipbuilding")) tech[seen]++;
                        var mine = s.cities.Where(c => c.owner == p.id).ToList();
                        if (mine.Any(c => Engine.neighbors(s, Engine.idx(s, c.x, c.y)).Any(i => Engine.isWater(s.tiles[i])))) coastal[seen]++;
                        if (mine.Any(c => Engine.activeQuarter(c, "harbour"))) harb[seen]++;
                        ships[seen] += s.units.Count(u => u.owner == p.id && Engine.unitDef(s, u).cls == "naval");
                    }
                    seen++;
                }
            });
            if (loads > loadsBefore) ferryMatches++;
        }
        Console.WriteLine($"{n} matches, {size} map. Share of living players at each turn:");
        for (int i = 0; i < at.Length; i++)
            Console.WriteLine($"  turn {at[i]}: with a coastal city {100 * coastal[i] / seats[i]:F0}%, know Shipbuilding {100 * tech[i] / seats[i]:F0}%, have a Harbour {100 * harb[i] / seats[i]:F0}%, ships afloat per player {ships[i] / seats[i]:F2}");
        for (int i = 0; i < at.Length; i++)
            Console.WriteLine($"  turn {at[i]}: cities per player {citiesAt[i] / seats[i]:F2}, settlers afield per player {settlersAt[i] / seats[i]:F2}, open tiles on the map where a city could be founded {freeSites[i] / seats[i]:F0}");
        Console.WriteLine($"  settlers: {settlersBuilt} built, {settlersAboard} went aboard; {founded} cities founded in all, {abroad} off the founder's first island ({abroadShip} of them by ship)");
        Console.WriteLine($"  ships built in all: {built} ({(double)built / n:F1} a match)");
        Console.WriteLine($"  transports: {loads} units went aboard, {landings} landed, {overseas} cities founded by settlers that crossed by ship; ships carried units in {ferryMatches} of {n} matches");
        return 0;
    }
}
