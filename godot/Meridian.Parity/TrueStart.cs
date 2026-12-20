// What the True Start world comes out like on each map size, drawn as text with every people's start marked.
//   dotnet run -c Release --project godot/Meridian.Parity -- truestart [size] [seed]
using Meridian.Core;

public static class TrueStart
{
    public static int Run(string[] args)
    {
        string size = args.Length > 1 ? args[1] : "small";
        long seed = args.Length > 2 ? long.Parse(args[2]) : 7;
        var races = Engine.RACE_LIST.ToList();
        // every homeland at once (more peoples than a match takes), straight from the map maker
        var cfg = Engine.MAP_SIZES[size]!;
        var s = new State { seed = seed, rng = seed, size = size, map = "truestart", w = cfg.w, h = cfg.h };
        var made = Engine.generateMap(s, races);
        var mark = new Dictionary<int, char>();
        for (int k = 0; k < made.starts.Count; k++) mark[made.starts[k]] = (char)('A' + k);
        foreach (var i in made.towns) mark[i] = '*';
        for (int y = 0; y < s.h; y++)
        {
            var line = new System.Text.StringBuilder(y % 2 == 1 ? " " : "");
            for (int x = 0; x < s.w; x++)
            {
                int i = y * s.w + x; var t = s.tiles[i];
                char ch = mark.TryGetValue(i, out var m) ? m : t.terrain switch
                {
                    "ocean" => ' ', "coast" => '~', "packice" => '#', "glacier" => 'S', "mountain" => t.volcano ? 'V' : '^', "desert" => 'd', "tundra" => t.feature == "forest" ? 'F' : 't',
                    "plains" => t.feature == "forest" ? 'f' : 'p', _ => t.feature switch { "forest" => 'f', "jungle" => 'j', "marsh" => 'w', _ => 'g' },
                };
                if (ch is 'g' or 'p' or 'd' or 't' && t.hills) ch = char.ToUpper(ch);
                line.Append(ch).Append(' ');
            }
            Console.WriteLine(line.ToString().TrimEnd());
        }
        for (int k = 0; k < races.Count; k++) Console.WriteLine($"{(char)('A' + k)} {races[k]} at {made.starts[k] % s.w},{made.starts[k] / s.w}{(made.towns.Contains(made.starts[k]) ? " (a city-state on it!)" : "")}");
        Console.WriteLine($"map {s.map} {s.w}x{s.h}; city-states {made.towns.Count}; land {100.0 * s.tiles.Count(t => !Engine.isWater(t)) / s.tiles.Count:F0}%");
        return 0;
    }
}
