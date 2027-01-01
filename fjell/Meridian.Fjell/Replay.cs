// `--replay=FOLDER`: replays matches recorded by Meridian.Parity (record) inside the engine, and checks the world after
// the recorded actions hashes the same, and that the computer players choose the same actions. It proves the rules
// behave the same when .NET runs inside Fjell as when it runs by itself.
using System.Text.Json;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Fjell;

public static class Replay
{
    public static int Run(string folder)
    {
        int bad = 0, n = 0;
        foreach (var file in Directory.GetFiles(folder, "*.json").OrderBy(f => f, StringComparer.Ordinal))
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(file));
            var r = doc.RootElement;
            int version = r.TryGetProperty("version", out var v) ? v.GetInt32() : 7;
            if (version != STATE_VERSION) { Eng.Log($"old  {Path.GetFileName(file)}: state version {version}, rules {STATE_VERSION}"); continue; }
            var config = Json.Parse<GameConfig>(r.GetProperty("config").GetRawText());
            var acts = r.GetProperty("actions").EnumerateArray().Select(a => Json.Parse<Act>(a.GetRawText())).ToList();
            var hashes = r.GetProperty("hashes").EnumerateObject().ToDictionary(h => int.Parse(h.Name), h => h.Value.GetString()!);
            Ai.resetAiMemo();
            var s = createGame(config); bool ok = true; n++;
            for (int k = 0; k <= acts.Count && ok; k++)
            {
                if (hashes.TryGetValue(k, out var want) && Json.Hash(Json.Canon(s)) != want) { Eng.Log($"FAIL {Path.GetFileName(file)}: the world differs after action {k}"); ok = false; break; }
                if (k == acts.Count) break;
                var chosen = Ai.aiNextAction(s);
                if (Json.Canon(chosen) != Json.Canon(acts[k])) { Eng.Log($"FAIL {Path.GetFileName(file)}: action {k + 1} recorded {Json.Text(acts[k])}, chosen {Json.Text(chosen)}"); ok = false; break; }
                applyAction(s, acts[k]);
            }
            if (!ok) bad++; else Eng.Log($"ok   {Path.GetFileName(file)}: {acts.Count} actions, turn {s.turn}, {s.victory}");
        }
        Eng.Log(bad == 0 ? $"All {n} matches agree inside Fjell." : $"{bad} of {n} matches differ.");
        return bad;
    }
}
