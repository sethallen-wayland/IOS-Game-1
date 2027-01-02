// The main menu (over a match of computer realms drifting by), the pause menu on Esc, and saving: the match is saved as
// each of the player's turns begins and when they leave, and Continue picks it up again.
using System.Numerics;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Fjell;

public sealed partial class Game
{
    bool menuOpen, pauseOpen, quitAsked, playing;
    int raceAt; string sizeChoice = "small", levelChoice = "normal"; bool menuChoicesRead;
    string savedNote = ""; double savedUntil;

    static string SaveDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Meridian");
    static string SavePath => Path.Combine(SaveDir, "fjell-save.json");
    static string FamePath => Path.Combine(SaveDir, "fjell-save-fame.txt");

    void OpenMenu()
    {
        menuOpen = true; pauseOpen = false; playing = false;
        // the backdrop: two computer realms some turns into a match, all of it in view
        var rnd = new Random();
        var pair = RACE_LIST.OrderBy(_ => rnd.Next()).Take(2).ToList();   // a different pair of peoples each time, so the backdrop shows their own towns
        var st = createGame(new GameConfig { seed = rnd.Next(1, 1_000_000), size = "duel", players = new() { new() { race = pair[0], ai = true }, new() { race = pair[1], ai = true } } });
        Ai.resetAiMemo();
        while (!st.over && st.turn < 30) applyAction(st, Ai.aiNextAction(st));
        Begin(st, 0, true, true);
        zoom = 0.8f;
    }
    void MenuDrift(double dt) { look.X = (look.X + (float)dt * 0.6f) % land.WorldW; }

    void Menu()
    {
        float W = scrW, H = scrH;
        uiRects.Add((0, 0, W, H));
        Eng.Fall(0, 0, W, H, new Rgba(0.03f, 0.03f, 0.04f, 0.35f), new Rgba(0.03f, 0.03f, 0.04f, 0.85f));
        string title = "MERIDIAN";
        Eng.Text((W - Eng.Width(title, fontBig)) / 2, H * 0.2f, title, fontBig, Gold);
        string tag = "Shape a land through magic";
        Eng.Text((W - Eng.Width(tag, fontBody)) / 2, H * 0.2f + 40, tag, fontBody, Ink);

        var races = RACES.Values.ToList();
        if (!menuChoicesRead)   // the last match's choices, once
        {
            menuChoicesRead = true;
            if (MAP_SIZES.ContainsKey(prefs.size)) sizeChoice = prefs.size;
            if (prefs.level is "easy" or "normal" or "hard") levelChoice = prefs.level;
            int ri = races.FindIndex(x => x.id == prefs.race); if (ri >= 0) raceAt = ri;
        }
        raceAt = ((raceAt % races.Count) + races.Count) % races.Count;
        var r = races[raceAt];
        float w = 560, x = (W - w) / 2, y = H * 0.2f + 80;
        var ownNames = r.units.Select(kv => kv.Value.name).Concat(UNITS.Values.Where(u => u.special && u.onlyRace == r.id).Select(u => u.name)).ToList();
        int textLines = Wrap(Who.GetValueOrDefault(r.id, ""), fontSmall, w - 48).Count() + Wrap(r.ruleText, fontSmall, w - 48).Count() + Wrap($"Their own: {string.Join(", ", ownNames)}; {r.building.name}", fontSmall, w - 48).Count();
        float h = 300 + textLines * 19;
        Panel(x, y, w, h);
        float cy = y + 22;
        Eng.Text(x + 24, cy + 14, "YOUR PEOPLE", fontSmall, Gold);
        if (Button(x + w - 110, cy - 4, 40, 28, "<")) raceAt--;
        if (Button(x + w - 64, cy - 4, 40, 28, ">")) raceAt++;
        // every people at a glance: a chip in each one's colour, click to choose
        for (int i = 0; i < races.Count; i++)
        {
            float chx = x + 152 + i * 24, chy = cy + 10;
            var col = Rgba.Hex(uint.Parse(races[i].color.TrimStart('#'), System.Globalization.NumberStyles.HexNumber));
            bool hov = MathF.Abs(mx - chx) < 11 && MathF.Abs(my - chy) < 11;
            if (i == raceAt || hov) Eng.Box(chx - 10, chy - 10, 20, 20, 10, i == raceAt ? Gold : new Rgba(1, 1, 1, 0.5f));
            Eng.Box(chx - 7, chy - 7, 14, 14, 7, col);
            if (hov && leftClick && !clickUsed) { clickUsed = true; raceAt = i; Sfx.Tap(); }
        }
        cy += 30;
        Eng.Box(x + 24, cy + 4, 12, 12, 6, Rgba.Hex(uint.Parse(r.color.TrimStart('#'), System.Globalization.NumberStyles.HexNumber)));
        Eng.Text(x + 44, cy + 16, r.name, fontHead, Ink);
        if (AFFINITY.TryGetValue(r.id, out var school))
        {
            string lean = $"drawn to {char.ToUpperInvariant(school[0])}{school[1..]} magic";
            Eng.Text(x + w - 24 - Eng.Width(lean, fontSmall), cy + 15, lean, fontSmall, Ink2);
        }
        cy += 26;
        foreach (var l in Wrap(Who.GetValueOrDefault(r.id, ""), fontSmall, w - 48)) { Eng.Text(x + 24, cy + 15, l, fontSmall, Ink); cy += 19; }
        cy += 4;
        foreach (var l in Wrap(r.ruleText, fontSmall, w - 48)) { Eng.Text(x + 24, cy + 15, l, fontSmall, Ink2); cy += 19; }
        var own = r.units.Select(kv => kv.Value.name).Concat(UNITS.Values.Where(u => u.special && u.onlyRace == r.id).Select(u => u.name)).ToList();
        string ownLine = $"Their own: {string.Join(", ", own)}; {r.building.name}";
        foreach (var l in Wrap(ownLine, fontSmall, w - 48)) { Eng.Text(x + 24, cy + 15, l, fontSmall, Ink2); cy += 19; }
        cy = MathF.Max(cy + 10, y + 150);

        Eng.Text(x + 24, cy + 14, "WORLD", fontSmall, Gold); cy += 24;
        float bx = x + 24;
        foreach (var (k, d) in MAP_SIZES)
        {
            string label = $"{d.name} ({d.players})";
            float bw = BtnW(label);
            if (Button(bx, cy, bw, 30, label, true, 0, sizeChoice == k)) sizeChoice = k;
            bx += bw + 8;
        }
        cy += 44;
        Eng.Text(x + 24, cy + 14, "COMPUTER REALMS", fontSmall, Gold); cy += 24;
        bx = x + 24;
        foreach (var (k, label) in new[] { ("easy", "Easy"), ("normal", "Normal"), ("hard", "Hard") })
        {
            float bw = BtnW(label) + 20;
            if (Button(bx, cy, bw, 30, label, true, 0, levelChoice == k)) levelChoice = k;
            bx += bw + 8;
        }
        cy += 56;

        bool canContinue = File.Exists(SavePath);
        float bw2 = (w - 48 - 24) / 4;
        if (Button(x + 24, cy, bw2, 40, "New game", true, 13, true)) { prefs.race = r.id; prefs.size = sizeChoice; prefs.level = levelChoice; SavePrefs(); NewGame(r.id); }
        if (Button(x + 24 + bw2 + 8, cy, bw2, 40, "Continue", canContinue)) Load();
        if (Button(x + 24 + (bw2 + 8) * 2, cy, bw2, 40, "Settings")) settingsOpen = true;
        if (Button(x + 24 + (bw2 + 8) * 3, cy, bw2, 40, "Quit")) quitAsked = true;
        if (time < toastUntil) Note(toast, y + h + 16, Bad);
    }

    void NewGame(string race)
    {
        var def = MAP_SIZES[sizeChoice];
        var others = RACES.Keys.Where(k => k != race).OrderBy(_ => Random.Shared.Next()).Take(def.players - 1);
        var players = new List<PlayerConfig> { new() { race = race, ai = false } };
        players.AddRange(others.Select(o => new PlayerConfig { race = o, ai = true, difficulty = levelChoice }));
        var st = createGame(new GameConfig { seed = Random.Shared.Next(1, 1_000_000_000), size = sizeChoice, players = players });
        Ai.resetAiMemo();
        menuOpen = false; playing = true;
        Begin(st, 0, false, false);
        Save();
    }

    /// Writes the match; `quiet` (the autosave at the start of each of the player's turns) shows no note.
    void Save(bool quiet = false)
    {
        if (!playing || s.over) return;
        try
        {
            Directory.CreateDirectory(SaveDir);
            File.WriteAllText(SavePath, sight.player + "\n" + Json.Text(s));
            // the Fame chart's history rides along beside the save: "turn:f0,f1,..." a line each
            if (ReferenceEquals(fameOf, s))
                File.WriteAllLines(FamePath, new[] { "seed:" + s.seed }.Concat(fameByTurn.Select(kv => kv.Key + ":" + string.Join(",", kv.Value.Select(v => v.ToString("0", System.Globalization.CultureInfo.InvariantCulture))))));
            if (!quiet) { savedNote = "Saved"; savedUntil = time + 2; }
        }
        catch (Exception e) { Toast("Could not save: " + e.Message); }
    }

    void Load()
    {
        try
        {
            string text = File.ReadAllText(SavePath);
            int nl = text.IndexOf('\n');
            int me = int.Parse(text[..nl]);
            var st = Json.Parse<State>(text[(nl + 1)..]);
            Ai.resetAiMemo();
            menuOpen = false; playing = true;
            // the Fame chart's history, read before the match opens (opening it saves over the file)
            var history = new SortedDictionary<int, double[]>();
            try
            {
                var lines = File.Exists(FamePath) ? File.ReadAllLines(FamePath) : Array.Empty<string>();
                if (lines.Length > 0 && lines[0] == "seed:" + st.seed)   // the same match's history, not an older one's
                    foreach (var l in lines.Skip(1))
                    {
                        int c = l.IndexOf(':'); if (c < 0) continue;
                        int t = int.Parse(l[..c]);
                        var v = l[(c + 1)..].Split(',').Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                        if (t <= st.turn && v.Length == st.players.Count) history[t] = v;
                    }
            }
            catch { history.Clear(); }
            fameByTurn.Clear(); fameOf = st;
            foreach (var kv in history) fameByTurn[kv.Key] = kv.Value;
            Begin(st, me, false, false);
            NoteFame(st);
        }
        catch (Exception e) { Toast("Could not load the saved match: " + e.Message); }
    }

    void Pause()
    {
        float W = scrW, H = scrH, w = 320, h = 338, x = (W - w) / 2, y = (H - h) / 2;
        uiRects.Add((0, 0, W, H));
        Eng.Box(0, 0, W, H, 0, new Rgba(0, 0, 0, 0.45f));
        Panel(x, y, w, h);
        Eng.Text(x + 24, y + 38, "PAUSED", fontHead, Gold);
        float by = y + 60;
        if (Button(x + 24, by, w - 48, 36, "Resume", true, 0, true)) pauseOpen = false;
        if (Button(x + 24, by + 44, w - 48, 36, "Save", playing)) Save();
        if (Button(x + 24, by + 88, w - 48, 36, "Settings")) settingsOpen = true;
        if (Button(x + 24, by + 132, w - 48, 36, "Keys")) keysOpen = true;
        if (Button(x + 24, by + 176, w - 48, 36, "Main menu")) { Save(); OpenMenu(); }
        if (Button(x + 24, by + 220, w - 48, 36, "Quit")) { Save(); quitAsked = true; }
        if (time < savedUntil) Note(savedNote, y + h + 12, Ink2);
    }
}
