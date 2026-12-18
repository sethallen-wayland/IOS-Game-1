// Why computer players build few ships: how far they get along shipbuilding -> a coastal city's Harbour -> ships.
//   dotnet run -c Release --project godot/Meridian.Parity -- navy [N=12] [size=small]
using Meridian.Core;

public static class Navy
{
    public static int Run(string[] args)
    {
        int n = args.Length > 1 ? int.Parse(args[1]) : 12; string size = args.Length > 2 ? args[2] : "small";
        int[] at = { 40, 80, 120, 160 };
        var tech = new double[at.Length]; var coastal = new double[at.Length]; var harb = new double[at.Length]; var ships = new double[at.Length]; var seats = new double[at.Length];
        int built = 0;
        for (int k = 0; k < n; k++)
        {
            var races = Balance.RacesFor(size, k); int seen = 0; var known = new HashSet<int>();
            Balance.Play(1000 + k * 13, size, races, (s, a) =>
            {
                foreach (var u in s.units) if (u.owner >= 0 && Engine.unitDef(s, u).cls == "naval" && known.Add(u.id)) built++;
                if (seen < at.Length && s.turn > at[seen])
                {
                    foreach (var p in s.players.Where(p => p.alive))
                    {
                        seats[seen]++;
                        if (p.techs.Contains("shipbuilding")) tech[seen]++;
                        var mine = s.cities.Where(c => c.owner == p.id).ToList();
                        if (mine.Any(c => Engine.neighbors(s, Engine.idx(s, c.x, c.y)).Any(i => Engine.isWater(s.tiles[i])))) coastal[seen]++;
                        if (mine.Any(c => Engine.activeQuarter(c, "harbour"))) harb[seen]++;
                        ships[seen] += s.units.Count(u => u.owner == p.id && Engine.unitDef(s, u).cls == "naval");
                    }
                    seen++;
                }
            });
        }
        Console.WriteLine($"{n} matches, {size} map. Share of living players at each turn:");
        for (int i = 0; i < at.Length; i++)
            Console.WriteLine($"  turn {at[i]}: with a coastal city {100 * coastal[i] / seats[i]:F0}%, know Shipbuilding {100 * tech[i] / seats[i]:F0}%, have a Harbour {100 * harb[i] / seats[i]:F0}%, ships afloat per player {ships[i] / seats[i]:F2}");
        Console.WriteLine($"  ships built in all: {built} ({(double)built / n:F1} a match)");
        return 0;
    }
}
