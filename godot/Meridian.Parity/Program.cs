// Checks on the rules in Meridian.Core, which is now the only place the rules live.
//   dotnet run -c Release --project godot/Meridian.Parity -- check [filter]      rule checks, determinism, save and load
//   ... -- balance [N=120] [size=small] [--jobs J] [--verbose]                    computer-only matches: wins by race, victories, dread
//   ... -- record <folder> [matches=4]                                            record computer-only matches at this state version
//   ... -- replay   rules: apply the recorded actions, compare the world after each
//   ... -- ai       computer players: must pick the recorded actions
//   ... -- dump <name> <from> <to>                                                write whole states of a recorded match
//   ... -- bench                                                                  time the computer players
// Traces are read from godot/traces, or from the folder named by TRACES=<folder> or --traces <folder>.
// A trace made for another state version (those recorded from the old web game are version 7 and carry no version of their own)
// cannot be replayed against these rules: replay and ai say so and pass over it, rather than call it a failure.
using System.Diagnostics;
using System.Text.Json;
using Meridian.Core;

// The traces folder: TRACES=<folder> in the environment, or --traces <folder> anywhere on the command line; otherwise godot/traces.
string? tracesArg = null;
{
    var rest = new List<string>();
    for (int k = 0; k < args.Length; k++)
    {
        if (args[k] == "--traces" && k + 1 < args.Length) tracesArg = args[++k];
        else if (args[k].StartsWith("--traces=", StringComparison.Ordinal)) tracesArg = args[k].Substring("--traces=".Length);
        else rest.Add(args[k]);
    }
    args = rest.ToArray();
}
if (args.Length > 0 && args[0] == "balance") return Balance.Run(args);
if (args.Length > 0 && args[0] == "check") return Checks.Run(args);
if (args.Length > 0 && args[0] == "explore") return Explore.Run(args);
if (args.Length > 0 && args[0] == "navy") return Navy.Run(args);
if (args.Length > 0 && args[0] == "islands") return Islands.Run(args);
if (args.Length > 0 && args[0] == "truestart") return TrueStart.Run(args);
if (args.Length > 0 && args[0] == "racestats") return RaceStats.Run(args);
if (args.Length > 0 && args[0] == "record") return Record(args.Length > 1 ? args[1] : tracesArg ?? "traces", args.Length > 2 ? int.Parse(args[2]) : 4);
string? tracesEnv = Environment.GetEnvironmentVariable("TRACES");
string dir = !string.IsNullOrEmpty(tracesArg) ? tracesArg : !string.IsNullOrEmpty(tracesEnv) ? tracesEnv : FindTraces();
if (!Directory.Exists(dir)) { Console.WriteLine("No such traces folder: " + dir); return 2; }
string mode = args.Length > 0 ? args[0] : "replay";
var names = Directory.GetFiles(dir, "*.json").Select(f => Path.GetFileNameWithoutExtension(f)!).OrderBy(n => n, StringComparer.Ordinal).ToList();
if (names.Count == 0) { Console.WriteLine("No traces in " + dir + ". Record some with: record <folder>"); return 2; }
int failed = 0, stale = 0, checkedCount = 0;

if (mode == "dump")
{
    var t = Load(args[1]);
    int from = int.Parse(args[2]), to = int.Parse(args[3]);
    Dump(t, from, to);
    return 0;
}
foreach (var name in names)
{
    if (args.Length > 1 && args[1] != name) continue;
    var t = Load(name);
    if (t.version != Engine.STATE_VERSION && mode != "bench")
    {
        stale++;
        Console.WriteLine($"old  {mode} {name}: recorded for state version {t.version}; the rules are now version {Engine.STATE_VERSION}, so it cannot be replayed (not a failure)");
        continue;
    }
    checkedCount++;
    var sw = Stopwatch.StartNew();
    try
    {
        bool ok = mode switch { "replay" => Replay(t), "ai" => AiRun(t), "bench" => Bench(t), _ => throw new ArgumentException("Unknown mode " + mode) };
        if (!ok) failed++;
        Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {mode} {name}: {t.actions.Count} actions, {sw.ElapsedMilliseconds} ms");
    }
    catch (Exception e)
    {
        failed++;
        Console.WriteLine($"FAIL {mode} {name}: {e.GetType().Name}: {e.Message}\n{e.StackTrace}");
    }
}
if (stale > 0) Console.WriteLine($"{stale} of {stale + checkedCount} traces are for an older state version and were not replayed. Record new ones with: record <folder>");
Console.WriteLine(failed > 0 ? $"{failed} matches differ." : checkedCount == 0 ? $"No trace for state version {Engine.STATE_VERSION} to check: nothing was compared." : $"All {checkedCount} matches agree.");
return failed == 0 ? 0 : 1;

// Plays computer-only matches and writes them in the trace format, with the state version, a hash every 25 actions and at the end.
int Record(string folder, int matches)
{
    Directory.CreateDirectory(folder);
    var sizes = new[] { "duel", "small", "duel", "small", "standard" };
    for (int k = 0; k < matches; k++)
    {
        string size = sizes[k % sizes.Length]; long seed = 9000 + k * 17;
        var config = new GameConfig { seed = seed, size = size, players = Balance.RacesFor(size, k).Select(r => new PlayerConfig { race = r, ai = true }).ToList() };
        Ai.resetAiMemo();
        var s = Engine.createGame(config);
        var acts = new List<string>(); var hashes = new SortedDictionary<int, string> { [0] = Json.Hash(Json.Canon(s)) };
        while (!s.over)
        {
            var a = Ai.aiNextAction(s);
            Engine.applyAction(s, a);
            acts.Add(Json.Text(a));
            if (acts.Count % 25 == 0 || s.over) hashes[acts.Count] = Json.Hash(Json.Canon(s));
        }
        string name = $"{size}-v{Engine.STATE_VERSION}-{k}";
        File.WriteAllText(Path.Combine(folder, name + ".json"),
            $"{{\"name\":\"{name}\",\"version\":{Engine.STATE_VERSION},\"config\":{Json.Text(config)},\"actions\":[{string.Join(",", acts)}],\"hashes\":{{{string.Join(",", hashes.Select(h => $"\"{h.Key}\":\"{h.Value}\""))}}},\"turn\":{s.turn},\"victory\":\"{s.victory}\"}}");
        Console.WriteLine($"recorded {name}: {acts.Count} actions, ended on turn {s.turn} by {s.victory}");
    }
    return 0;
}

Trace Load(string name)
{
    using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, name + ".json")));
    var r = doc.RootElement;
    var t = new Trace { name = name, version = r.TryGetProperty("version", out var ver) ? ver.GetInt32() : 7, config = Json.Parse<GameConfig>(r.GetProperty("config").GetRawText()) };
    foreach (var a in r.GetProperty("actions").EnumerateArray()) { t.actions.Add(Json.Parse<Act>(a.GetRawText())); t.raw.Add(a.Clone()); }
    foreach (var h in r.GetProperty("hashes").EnumerateObject()) t.hashes[int.Parse(h.Name)] = h.Value.GetString()!;
    if (r.TryGetProperty("probes", out var probes))
        foreach (var pr in probes.EnumerateObject())
            t.probes[int.Parse(pr.Name)] = pr.Value.EnumerateArray().Select(x => (Json.Parse<Act>(x.GetProperty("a").GetRawText()), x.GetProperty("why").GetString(), x.GetProperty("a").GetRawText())).ToList();
    t.person = t.config.players.Any(p => !p.ai);
    return t;
}

bool Replay(Trace t)
{
    var s = Engine.createGame(t.config);
    int good = -1;
    for (int n = 0; ; n++)
    {
        if (t.hashes.TryGetValue(n, out var want))
        {
            if (Json.Hash(Json.Canon(s)) != want)
            {
                Console.WriteLine($"  {t.name}: the world differs after action {n} (last agreed at {good}){(n > 0 ? ": " + t.raw[n - 1].GetRawText() : " (new game)")}");
                Dump(t, Math.Max(0, good), n);
                Console.WriteLine($"  compare with: TRACE=1 DUMP={t.name}:{Math.Max(0, good)}:{n} npx vitest run tests/trace.test.ts && python3 godot/diff.py {t.name}");
                return false;
            }
            good = n;
        }
        if (t.probes.TryGetValue(n, out var tried))
            foreach (var (a, why, raw) in tried)
            {
                string? got;
                try { got = Engine.canDo(s, a); } catch (Exception e) { got = "THREW " + e.Message; }
                t.probed++;
                if (got != why) { Console.WriteLine($"  {t.name}: before action {n + 1}, {raw} should give \"{why ?? "allowed"}\" but C# gives \"{got ?? "allowed"}\""); return false; }
            }
        if (n == t.actions.Count) { if (t.probed > 0) Console.WriteLine($"  {t.name}: {t.probed} attempted actions gave the same answer"); return true; }
        try { Engine.applyAction(s, t.actions[n]); }
        catch (Exception e)
        {
            Console.WriteLine($"  {t.name}: action {n + 1} threw {e.GetType().Name}: {e.Message} for {t.raw[n].GetRawText()} (last agreed at {good})\n{e.StackTrace}");
            return false;
        }
    }
}

bool AiRun(Trace t)
{
    if (t.person) return true; // these recordings mix in a person's actions; the computer players are checked on the others
    Ai.resetAiMemo();
    var s = Engine.createGame(t.config);
    for (int n = 0; n < t.actions.Count; n++)
    {
        var a = Ai.aiNextAction(s);
        using var mine = JsonSerializer.SerializeToDocument(a, Json.Options);
        foreach (var p in t.raw[n].EnumerateObject())
        {
            string want = Json.Canon(p.Value);
            string got = mine.RootElement.TryGetProperty(p.Name, out var v) ? Json.Canon(v) : "missing";
            if (want != got)
            {
                Console.WriteLine($"  {t.name}: action {n + 1} (turn {s.turn}, player {s.current}): recorded {t.raw[n].GetRawText()} but C# chose {Json.Text(a)}");
                return false;
            }
        }
        Engine.applyAction(s, t.actions[n]);
    }
    return true;
}

bool Bench(Trace t)
{
    if (t.person) return true;
    Ai.resetAiMemo();
    var s = Engine.createGame(t.config);
    var sw = Stopwatch.StartNew();
    double worst = 0, last = 0;
    for (int n = 0; n < t.actions.Count; n++)
    {
        var a = Ai.aiNextAction(s);
        Engine.applyAction(s, a);
        if (a.type == "endTurn") { double now = sw.Elapsed.TotalMilliseconds; worst = Math.Max(worst, now - last); last = now; }
    }
    Console.WriteLine($"  {t.name}: total {sw.ElapsedMilliseconds} ms, slowest player turn {worst:F1} ms");
    return true;
}

void Dump(Trace t, int from, int to)
{
    var s = Engine.createGame(t.config);
    using var w = new StreamWriter(Path.Combine(dir, t.name + ".cs-dump.txt"));
    if (from == 0) w.Write("0\t" + Json.Canon(s) + "\n");
    for (int n = 1; n <= to && n <= t.actions.Count; n++)
    {
        try { Engine.applyAction(s, t.actions[n - 1]); } catch (Exception e) { w.Write($"{n}\tTHREW {e.Message}\n"); break; }
        if (n >= from) w.Write(n + "\t" + Json.Canon(s) + "\n");
    }
}

static string FindTraces()
{
    var d = new DirectoryInfo(AppContext.BaseDirectory);
    while (d != null) { var p = Path.Combine(d.FullName, "traces"); if (Directory.Exists(p) && d.Name == "godot") return p; d = d.Parent; }
    return Path.Combine(Directory.GetCurrentDirectory(), "godot", "traces");
}

class Trace
{
    public string name = "";
    /// The state version the match was recorded at. Traces from the web game carry none: they are version 7.
    public int version = 7;
    public GameConfig config = new();
    public List<Act> actions = new();
    public List<JsonElement> raw = new();
    public Dictionary<int, string> hashes = new();
    public Dictionary<int, List<(Act a, string? why, string raw)>> probes = new();
    public bool person;
    public int probed;
}
