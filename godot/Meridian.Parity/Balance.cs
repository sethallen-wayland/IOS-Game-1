// Computer-only matches for balance: the same seeds and seat rotation as the old web run
// (seed 1000 + 13k, small map, races rotated by k through RACE_LIST).
//   dotnet run -c Release --project godot/Meridian.Parity -- balance [N=120] [size=small] [--jobs J] [--verbose]
using System.Diagnostics;
using System.Globalization;
using Meridian.Core;

public static class Balance
{
    public class Result
    {
        public int k; public int turn; public string winner = "none"; public string victory = "?"; public List<string> races = new();
        public int dread100 = -1; public int citadel = -1; public int peak; public long ms; public Dictionary<int, int> owners = new(); public HashSet<int> sieged = new(); public Dictionary<string, int> war = new(); public Dictionary<string, int> since = new(); public int actions; public string hash = ""; public string extra = "";
    }

    public static List<string> RacesFor(string size, int shift)
    {
        int n = Engine.MAP_SIZES[size]!.players;
        return Enumerable.Range(0, n).Select(k => Engine.RACE_LIST[(k + shift) % Engine.RACE_LIST.Count]).ToList();
    }

    /// Plays one computer-only match to its end. `watch` is called after every action.
    public static State Play(long seed, string size, List<string> races, Action<State, Act>? watch = null, int untilTurn = int.MaxValue, string difficulty = "normal")
    {
        Ai.resetAiMemo();
        var s = Engine.createGame(new GameConfig { seed = seed, size = size, map = Environment.GetEnvironmentVariable("WORLD") ?? "continent", players = races.Select(r => new PlayerConfig { race = r, ai = true, difficulty = difficulty }).ToList() });
        int actions = 0;
        while (!s.over && s.turn <= untilTurn)
        {
            var a = Ai.aiNextAction(s);
            Engine.applyAction(s, a);
            watch?.Invoke(s, a);
            if (++actions > 3_000_000) throw new InvalidOperationException("runaway match");
        }
        return s;
    }

    public static Result One(int k, string size)
    {
        var sw = Stopwatch.StartNew();
        var r = new Result { k = k, races = RacesFor(size, k) };
        var tally = new Dictionary<string, int>();
        var s = Play(1000 + k * 13, size, r.races, (st, a) =>
        {
            r.actions++;
            tally[a.type] = tally.GetValueOrDefault(a.type) + 1;
            if (a.type == "fate") tally["fate:" + a.fate] = tally.GetValueOrDefault("fate:" + a.fate) + 1;
            if (a.type == "cast") tally["cast:" + a.spell] = tally.GetValueOrDefault("cast:" + a.spell) + 1;
            if (a.type == "trade" && (a.give!.kind == "crystal" || a.get!.kind == "crystal")) tally["crystalTrade"] = tally.GetValueOrDefault("crystalTrade") + 1;
            if (a.type == "attackCity") { var c = Engine.cityById(st, a.city); string k = c == null ? "hitGone" : c.seat == c.owner && c.owner != Engine.NEUTRAL ? "hitSeat" : c.owner == Engine.NEUTRAL ? "hitNeutral" : "hitCity"; tally[k] = tally.GetValueOrDefault(k) + 1; }
            Probe.Watch(st, r);
        });
        r.turn = s.turn; r.winner = s.winner != null ? s.players[s.winner.Value].race : "none"; r.victory = s.victory ?? "?"; r.ms = sw.ElapsedMilliseconds;
        r.hash = Json.Hash(Json.Canon(s));
        foreach (var kv in Probe.Extra(s, r)) tally[kv.Key] = kv.Value;
        r.extra = string.Join(" ", tally.Where(t => !(t.Key is "move" or "queue" or "work" or "focus" or "promote" or "research" or "rush" or "attack" or "strike" or "attackCity" or "endTurn" or "found" or "upgrade" or "buyTile" or "route" or "pillage" or "slot" or "unslot" or "tradition" or "govern" or "buy" or "unqueue" or "sleep" or "wake" or "rest" or "explore" or "disband" or "unroute" or "reorder" or "answer" or "deal"))
            .OrderBy(t => t.Key, StringComparer.Ordinal).Select(t => t.Key + "=" + t.Value));
        return r;
    }

    static string Line(Result r) => string.Join("\t", r.k, r.turn, r.winner, r.victory, r.dread100, r.citadel, r.ms, r.actions, r.hash, string.Join(",", r.races), r.extra, r.peak);
    static Result Unline(string l)
    {
        var f = l.Split('\t');
        return new Result { k = int.Parse(f[0]), turn = int.Parse(f[1]), winner = f[2], victory = f[3], dread100 = int.Parse(f[4]), citadel = int.Parse(f[5]), ms = long.Parse(f[6]), actions = int.Parse(f[7]), hash = f[8], races = f[9].Split(',').ToList(), extra = f[10], peak = int.Parse(f[11]) };
    }

    public static int Run(string[] args)
    {
        int n = 120, jobs = Math.Max(1, Environment.ProcessorCount); string size = "small"; bool verbose = false; int from = -1, step = 1;
        var plain = new List<string>();
        for (int i = 1; i < args.Length; i++)
        {
            if (args[i] == "--jobs") jobs = int.Parse(args[++i]);
            else if (args[i] == "--verbose") verbose = true;
            else if (args[i] == "--shard") { from = int.Parse(args[++i]); step = int.Parse(args[++i]); }
            else plain.Add(args[i]);
        }
        if (plain.Count > 0) n = int.Parse(plain[0]);
        if (plain.Count > 1) size = plain[1];
        if (from >= 0)
        {
            for (int k = from; k < n; k += step) { Console.WriteLine("R\t" + Line(One(k, size))); Console.Out.Flush(); }
            return 0;
        }
        var results = new List<Result>();
        if (jobs <= 1) for (int k = 0; k < n; k++) results.Add(One(k, size));
        else
        {
            string exe = Environment.ProcessPath!;
            string dll = System.Reflection.Assembly.GetExecutingAssembly().Location;
            bool host = Path.GetFileNameWithoutExtension(exe).Equals("dotnet", StringComparison.OrdinalIgnoreCase);
            var procs = new List<Process>();
            var gate = new object();
            for (int j = 0; j < Math.Min(jobs, n); j++)
            {
                var psi = new ProcessStartInfo(exe) { RedirectStandardOutput = true, UseShellExecute = false };
                if (host) psi.ArgumentList.Add(dll);
                foreach (var a in new[] { "balance", n.ToString(CultureInfo.InvariantCulture), size, "--shard", j.ToString(CultureInfo.InvariantCulture), Math.Min(jobs, n).ToString(CultureInfo.InvariantCulture) }) psi.ArgumentList.Add(a);
                var p = Process.Start(psi)!;
                p.OutputDataReceived += (_, e) => { if (e.Data != null && e.Data.StartsWith("R\t", StringComparison.Ordinal)) lock (gate) results.Add(Unline(e.Data.Substring(2))); };
                p.BeginOutputReadLine();
                procs.Add(p);
            }
            foreach (var p in procs) { p.WaitForExit(); if (p.ExitCode != 0) { Console.WriteLine("A balance worker failed with exit code " + p.ExitCode); return 2; } }
        }
        results.Sort((a, b) => a.k.CompareTo(b.k));
        return Report(results, n, size, verbose);
    }

    static int Report(List<Result> results, int n, string size, bool verbose)
    {
        var wins = new Dictionary<string, int>(); var seats = new Dictionary<string, int>(); var how = new SortedDictionary<string, int>(StringComparer.Ordinal);
        int cap = Engine.MAP_SIZES[size]!.turns, capped = 0;
        foreach (var r in results)
        {
            foreach (var race in r.races) seats[race] = seats.GetValueOrDefault(race) + 1;
            wins[r.winner] = wins.GetValueOrDefault(r.winner) + 1;
            how[r.victory] = how.GetValueOrDefault(r.victory) + 1;
            if (r.turn > cap) capped++;
            if (verbose) Console.WriteLine($"match {r.k}: turn {r.turn} {r.winner} by {r.victory}, dread 100 on turn {(r.dread100 < 0 ? "never" : r.dread100.ToString(CultureInfo.InvariantCulture))}, citadel {(r.citadel < 0 ? "never" : r.citadel.ToString(CultureInfo.InvariantCulture))}, {r.ms} ms, hash {r.hash} {r.extra}");
        }
        Console.WriteLine($"balance: {results.Count} matches, {size} map, state version {Engine.STATE_VERSION}");
        Console.WriteLine("victories " + string.Join(", ", how.Select(h => h.Key + " " + h.Value)));
        Console.WriteLine($"matches reaching the turn cap ({cap}): {capped} of {results.Count}");
        Console.WriteLine("end turns " + string.Join(" ", results.Select(r => r.turn)));
        var d = results.Where(r => r.dread100 >= 0).Select(r => r.dread100).OrderBy(x => x).ToList();
        var c = results.Where(r => r.citadel >= 0).Select(r => r.citadel).OrderBy(x => x).ToList();
        Console.WriteLine(c.Count == 0 ? "the Citadel never rose" : $"the Citadel rose in {c.Count} of {results.Count} matches; median turn {c[c.Count / 2]} (earliest {c[0]}, latest {c[^1]})");
        Console.WriteLine(d.Count == 0 ? "dread never reached 100" : $"dread reached 100 in {d.Count} of {results.Count} matches; median turn {d[d.Count / 2]} (earliest {d[0]}, latest {d[^1]})");
        // what the new systems did, summed over every match
        var sum = new SortedDictionary<string, long>(StringComparer.Ordinal);
        foreach (var r in results) foreach (var part in r.extra.Split(' ', StringSplitOptions.RemoveEmptyEntries)) { var kv = part.Split('='); sum[kv[0]] = sum.GetValueOrDefault(kv[0]) + long.Parse(kv[1], CultureInfo.InvariantCulture); }
        if (sum.Count > 0) Console.WriteLine("totals " + string.Join(", ", sum.Select(kv => kv.Key + " " + kv.Value)));
        var peak = results.Select(r => r.peak).OrderBy(x => x).ToList();
        if (peak.Count > 0) Console.WriteLine($"highest dread in a match: median {peak[peak.Count / 2]} (lowest {peak[0]}, highest {peak[^1]}); reached 25 in {results.Count(r => r.peak >= 25)}, 50 in {results.Count(r => r.peak >= 50)}, 75 in {results.Count(r => r.peak >= 75)}, 100 in {results.Count(r => r.peak >= 100)}");
        Console.WriteLine("wins " + string.Join(", ", Engine.RACE_LIST.Select(r => $"{r} {wins.GetValueOrDefault(r)}/{seats.GetValueOrDefault(r)}")) + (wins.ContainsKey("none") ? $", none {wins["none"]}" : ""));
        bool full = n == 120 && size == "small";
        var bad = Engine.RACE_LIST.Where(r => wins.GetValueOrDefault(r) < 8 || wins.GetValueOrDefault(r) > 30).ToList();
        if (!full) { Console.WriteLine("(the bar of 8 to 30 wins of 60 seats applies to the full run: 120 small)"); return 0; }
        Console.WriteLine(bad.Count == 0 ? "BAR MET: every race has between 8 and 30 wins of 60." : "BAR MISSED: " + string.Join(", ", bad.Select(r => $"{r} {wins.GetValueOrDefault(r)}")));
        return bad.Count == 0 ? 0 : 1;
    }
}

/// What the balance run reads off the world as it goes.
public static class Probe
{
    public static void Watch(State s, Balance.Result r)
    {
        if (r.citadel < 0 && s.dark.city != null) r.citadel = s.turn;
        if (r.dread100 < 0 && s.dark.dread >= 100) r.dread100 = s.turn;
        if (s.dark.dread > r.peak) r.peak = (int)s.dark.dread;
        // the first turn any realm reaches each Circle, summed over matches (divide by the count for the mean)
        for (int k = 2; k <= Engine.CIRCLE_MAX; k++)
            if (!r.war.ContainsKey($"c{k}n") && s.players.Any(p => p.circle >= k)) { r.war[$"c{k}n"] = 1; r.war[$"c{k}turnSum"] = s.turn; }
        // every change of hands, by kind of city: a rival's seat of power, a rival's other city, a city-state, a raider camp
        foreach (var c in s.cities)
        {
            if (r.owners.TryGetValue(c.id, out int was) && was != c.owner)
            {
                string kind = was == Engine.NEUTRAL ? "takeNeutral" : c.seat == was ? "takeSeat" : "takeCity";
                if (c.owner == Engine.NEUTRAL) kind = c.seat != null ? "seatLostToNeutral" : "lostToNeutral";
                if (c.seat != null && c.owner == c.seat) kind = "seatRetaken";
                r.war[kind] = r.war.GetValueOrDefault(kind) + 1;
                if (c.fateFor != null && c.loyalty == Engine.LOYALTY_SURRENDERED) r.war["surrendered"] = r.war.GetValueOrDefault("surrendered") + 1;
            }
            r.owners[c.id] = c.owner;
            if (c.siege == 1 && !r.sieged.Contains(c.id)) { r.sieged.Add(c.id); r.war["siegeStart"] = r.war.GetValueOrDefault("siegeStart") + 1; }
            else if (c.siege == null) r.sieged.Remove(c.id);
        }
        // how long each war ran before peace
        var now = new HashSet<string>();
        foreach (var w in s.wars) { string key = Math.Min(w.a, w.b) + ":" + Math.Max(w.a, w.b); now.Add(key); r.since[key] = w.since; }
        foreach (var key in r.since.Keys.Where(k => !now.Contains(k)).ToList())
        {
            int len = s.turn - r.since[key];
            string b = len < 10 ? "war<10" : len < 20 ? "war10-19" : len < 30 ? "war20-29" : "war30+";
            r.war[b] = r.war.GetValueOrDefault(b) + 1; r.since.Remove(key);
        }
    }
    public static Dictionary<string, int> Extra(State s, Balance.Result r)
    {
        var d = new Dictionary<string, int>
        {
            ["spellsKnown"] = s.players.Sum(p => p.spells.Count), ["masteries"] = s.players.Sum(p => p.spells.Count(id => Engine.SPELL_BY_ID[id].mastery)),
            ["citadelThrownDown"] = s.dark.fallen ? 1 : 0, ["pactsStanding"] = s.pacts.Count, ["fearedAtEnd"] = s.feared.Count,
        };
        foreach (var kv in r.war) d[kv.Key] = kv.Value;
        d["seatsHeldByConqueror"] = s.cities.Count(c => c.seat != null && c.owner != c.seat && c.owner != Engine.NEUTRAL);
        d["fallen"] = s.players.Count(p => !p.alive);
        foreach (var p in s.players) { d[$"endCircle{p.circle}"] = d.GetValueOrDefault($"endCircle{p.circle}") + 1; d["shapedEnd"] = d.GetValueOrDefault("shapedEnd") + Engine.shapedCount(s, p.id); }
        // Dominion: the most shaped land any realm holds at the end, against what the victory needs
        d["maxShapedSum"] = s.players.Max(p => Engine.shapedCount(s, p.id)); d["dominionNeedSum"] = Engine.dominionNeed(s);
        int most = s.players.Max(p => s.cities.Count(c => c.seat != null && c.owner == p.id));
        d["mostSeats" + most] = 1;
        // why each realm feared at the end is feared
        var alive = s.players.Where(p => p.alive).ToList();
        foreach (int id in s.feared)
        {
            double mine = Engine.fame(s, id), next = alive.Where(p => p.id != id).Select(p => Engine.fame(s, p.id)).DefaultIfEmpty(0).Max();
            string why = mine >= Engine.FEAR_FAME && mine >= Engine.FEAR_LEAD * next ? "fame" : "";
            var pr = Engine.victoryProgress(s, id);
            foreach (var kind in Engine.EARLY_VICTORIES) { var v = pr[kind]; if (v.open && !(kind == "conquest" && v.have < 2) && v.need - v.have <= (kind == "lore" ? Engine.FEAR_LORE : Math.Max(1, v.need / 5))) why += (why == "" ? "" : "+") + kind; }
            d["feared:" + (why == "" ? "stale" : why)] = d.GetValueOrDefault("feared:" + (why == "" ? "stale" : why)) + 1;
        }
        return d;
    }
}
