// Why a race wins or loses: what each race has at the end of computer-only matches.
//   dotnet run -c Release --project godot/Meridian.Parity -- racestats N size from step
using System.Globalization;
using Meridian.Core;

public static class RaceStats
{
    public static int Run(string[] args)
    {
        int n = int.Parse(args[1]); string size = args[2]; int from = int.Parse(args[3]), step = int.Parse(args[4]);
        for (int k = from; k < n; k += step)
        {
            var races = Balance.RacesFor(size, k);
            var s = Balance.Play(1000 + k * 13, size, races);
            foreach (var p in s.players)
            {
                var mine = s.cities.Where(c => c.owner == p.id).ToList();
                var b = Engine.fameBreakdown(s, p.id);
                var inc = Engine.income(s, p.id);
                string win = s.winner == p.id ? (s.victory ?? "?") : "-";
                Console.WriteLine(string.Join("\t", p.race, win, p.alive ? 1 : 0, mine.Count, mine.Sum(c => c.size), mine.Sum(c => c.quarters.Count), mine.Sum(c => c.buildings.Count), p.techs.Count, p.traditions.Count,
                    Engine.fame(s, p.id).ToString("F0", CultureInfo.InvariantCulture), b.population.ToString("F0"), b.techs.ToString("F0"), b.quarters.ToString("F0"), b.buildings.ToString("F0"), b.conquest.ToString("F0"), b.wonders.ToString("F0"), b.allies.ToString("F0"),
                    s.units.Count(u => u.owner == p.id && Engine.isMilitary(Engine.unitDef(s, u))), mine.Count(c => c.founder != p.id), s.turn,
                    inc.lore.ToString("F0"), inc.gold.ToString("F0"), inc.culture.ToString("F0"), mine.Sum(c => Engine.cityYields(s, c).total["production"]).ToString("F0"),
                    s.wars.Count(w => w.a == p.id || w.b == p.id), p.government ?? "chiefdom", mine.Count(c => c.founder == p.id)));
            }
            Console.Out.Flush();
        }
        return 0;
    }
}
