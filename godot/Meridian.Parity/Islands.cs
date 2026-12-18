// What island worlds come out like: how often a seed gives one, the players' home islands, land share, city-states.
//   dotnet run -c Release --project godot/Meridian.Parity -- islands [N=30]
using System.Diagnostics;
using Meridian.Core;

public static class Islands
{
    public static int Run(string[] args)
    {
        int n = args.Length > 1 ? int.Parse(args[1]) : 30;
        foreach (string size in new[] { "duel", "small", "standard", "large" })
        {
            int made = 0; var homeSizes = new List<int>(); var land = new List<double>(); var towns = new List<int>(); var sw = Stopwatch.StartNew();
            for (int k = 0; k < n; k++)
            {
                var races = Balance.RacesFor(size, k);
                var s = Engine.createGame(new GameConfig { seed = 1000 + k * 13, size = size, map = "islands", players = races.Select(r => new PlayerConfig { race = r, ai = true }).ToList() });
                if (s.map != "islands") continue;
                made++;
                land.Add(100.0 * s.tiles.Count(t => !Engine.isWater(t)) / s.tiles.Count);
                towns.Add(s.cities.Count(c => c.owner == Engine.NEUTRAL));
                foreach (var p in s.players)
                {
                    var u = s.units.First(e => e.owner == p.id);
                    var seen = new HashSet<int> { Engine.idx(s, u.x, u.y) }; var q = new Queue<int>(seen);
                    while (q.Count > 0) { int c = q.Dequeue(); foreach (int nb in Engine.neighbors(s, c)) if (Engine.isOpenLand(s.tiles[nb]) && seen.Add(nb)) q.Enqueue(nb); }
                    homeSizes.Add(seen.Count);
                }
            }
            homeSizes.Sort();
            Console.WriteLine("fails (few spots, far start, small home, shared home, joined by water, unequal): " + string.Join(",", Engine.islandFails)); Array.Clear(Engine.islandFails); Console.WriteLine($"{size}: islands made for {made} of {n} seeds; land {(land.Count > 0 ? land.Average() : 0):F0}% of tiles; home island open land min {homeSizes.FirstOrDefault()}, median {(homeSizes.Count > 0 ? homeSizes[homeSizes.Count / 2] : 0)}, max {homeSizes.LastOrDefault()}; city-states {(towns.Count > 0 ? towns.Min() : 0)}–{(towns.Count > 0 ? towns.Max() : 0)} (wanted {Engine.MAP_SIZES[size]!.towns}); {sw.ElapsedMilliseconds / Math.Max(1, n)} ms a map");
        }
        return 0;
    }
}
