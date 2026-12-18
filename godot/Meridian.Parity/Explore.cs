// How well units explore: a lone scout told to explore on its own (the person's order), and computer players' knowledge of the map.
//   dotnet run -c Release --project godot/Meridian.Parity -- explore [N=12] [size=small]
using System.Diagnostics;
using Meridian.Core;

public static class Explore
{
    static double Known(State s, int pid) { var e = s.players[pid].explored; int n = 0; foreach (var x in e) if (x != 0) n++; return 100.0 * n / e.Count; }

    public static int Run(string[] args)
    {
        int n = args.Length > 1 ? int.Parse(args[1]) : 12; string size = args.Length > 2 ? args[2] : "small";
        int[] marks = Environment.GetEnvironmentVariable("LONG") != null ? new[] { 120, 200, 300 } : new[] { 10, 20, 30, 60, 120 };
        var scout = new double[marks.Length]; int idle = 0, steps = 0, back = 0; var sw = Stopwatch.StartNew();
        for (int k = 0; k < n; k++)
        {
            Ai.resetAiMemo();
            var races = Balance.RacesFor(size, k);
            var s = Engine.createGame(new GameConfig { seed = 1000 + k * 13, size = size, players = races.Select(r => new PlayerConfig { race = r, ai = true }).ToList() });
            var first = s.units.First(e => e.owner == 0);
            var u = Engine.makeUnit(s, 0, "scout", first.x, first.y);
            if (Environment.GetEnvironmentVariable("SAIL") != null) { s.players[0].techs.Add("sailing"); if (Environment.GetEnvironmentVariable("SAIL") == "2") s.players[0].techs.Add("cartography"); }
            var d = Engine.unitDef(s, u); var been = new HashSet<int> { Engine.idx(s, u.x, u.y) };
            if (Environment.GetEnvironmentVariable("CAP") != null)
            {
                var seen = new HashSet<int> { Engine.idx(s, u.x, u.y) }; var q2 = new Queue<int>(seen); var vis = new HashSet<int>();
                while (q2.Count > 0) { int c = q2.Dequeue(); foreach (int k2 in Engine.within(s, c % s.w, c / s.w, Engine.unitSight(s, u))) vis.Add(k2); foreach (int nb in Engine.neighbors(s, c)) { if (seen.Contains(nb) || !Engine.isOpenLand(s.tiles[nb])) continue; seen.Add(nb); q2.Enqueue(nb); } }
                Console.WriteLine($"map {k}: most a scout on foot could see {100.0 * vis.Count / s.tiles.Count:F1}%");
            }
            for (int t = 1; t <= marks[^1]; t++)
            {
                u.moves = d.move; s.turn++;
                for (int q = 0; q < 6 && u.moves > 0; q++)
                {
                    var a = Ai.exploreStep(s, u);
                    if (a == null || Engine.canDo(s, a) != null) { if (q == 0) { idle++; if (Environment.GetEnvironmentVariable("WHY") != null) { int g = Ai.exploreTarget(s, u); int unk = 0, mind = 999; { var seen = new HashSet<int> { Engine.idx(s, u.x, u.y) }; var q2 = new Queue<int>(seen); while (q2.Count > 0) { int c = q2.Dequeue(); foreach (int nb in Engine.neighbors(s, c)) { if (seen.Contains(nb) || !Engine.isOpenLand(s.tiles[nb])) continue; seen.Add(nb); q2.Enqueue(nb); if (s.players[0].explored[nb] == 0) { unk++; mind = Math.Min(mind, Engine.dist(s, u.x, u.y, nb % s.w, nb / s.w)); } } } } Console.WriteLine($"unknown land reachable {unk}, nearest {mind}; hostiles seen near: {string.Join(" ", s.units.Where(o => o.owner != 0 && Engine.hostile(s, o.owner, 0) && Engine.dist(s, o.x, o.y, u.x, u.y) < 15).Select(o => $"{o.type}@{o.x},{o.y}"))}"); Console.WriteLine($"map {k} turn {t}: at {u.x},{u.y} goal {(g < 0 ? "none" : $"{g % s.w},{g / s.w}")} moves {u.moves} act {(a == null ? "null" : Engine.canDo(s, a))}"); } } break; }
                    Engine.applyAction(s, a); steps++; if (!been.Add(Engine.idx(s, u.x, u.y))) back++;
                }
                int mi = Array.IndexOf(marks, t); if (mi >= 0) scout[mi] += Known(s, 0) / n;
            }
        }
        Console.WriteLine($"lone scout ({size}, {n} maps): map known at turn " + string.Join(", ", marks.Select((m, i) => $"{m}: {scout[i]:F1}%")) + $"; turns with no move {idle}; moves {steps}, {back} of them back onto ground it had stood on; {sw.ElapsedMilliseconds} ms");
        int[] am = { 20, 40, 60 };
        var ai = new double[am.Length]; sw.Restart();
        for (int k = 0; k < n; k++)
        {
            var races = Balance.RacesFor(size, k); int seen = 0;
            var rec = new double[am.Length];
            Balance.Play(1000 + k * 13, size, races, (st, a) =>
            {
                if (seen < am.Length && st.turn > am[seen]) { var alive = st.players.Where(p => p.alive).ToList(); rec[seen] = alive.Average(p => Known(st, p.id)); seen++; }
            }, am[^1]);
            for (int i = 0; i < am.Length; i++) ai[i] += rec[i] / n;
        }
        Console.WriteLine($"computer players ({size}, {n} matches): average map known at turn " + string.Join(", ", am.Select((m, i) => $"{m}: {ai[i]:F1}%")) + $"; {sw.ElapsedMilliseconds} ms");
        return 0;
    }
}
