// The settings (volumes, the minimap, the hover card) and the key help, both reached from the main menu and the pause menu
// (the key help also with ?). The settings are kept beside the save, in fjell-settings.json.
using System.Text.Json;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Fjell;

public sealed class Prefs
{
    public float master { get; set; } = 0.8f;
    public float effects { get; set; } = 1f;
    public float ambience { get; set; } = 0.6f;
    public bool minimap { get; set; } = true;
    public bool hoverCard { get; set; } = true;
    public bool fullscreen { get; set; } = false;
    public bool effects3d { get; set; } = true;     // combat numbers, flashes and bursts
    public bool banner { get; set; } = true;        // the turn banner
    public bool tips { get; set; } = true;          // a hint the first time something comes up
    public List<string>? tipsSeen { get; set; }
    public bool firstSteps { get; set; } = true;    // the First steps list of goals for a new player
    public string race { get; set; } = "";          // the last match's people, world and computer realms, offered again
    public string size { get; set; } = "small";
    public string level { get; set; } = "normal";
}

public sealed partial class Game
{
    Prefs prefs = new();
    bool settingsOpen, keysOpen;
    static string PrefsPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Meridian", "fjell-settings.json");

    void LoadPrefs()
    {
        try { if (File.Exists(PrefsPath)) prefs = JsonSerializer.Deserialize<Prefs>(File.ReadAllText(PrefsPath)) ?? new(); } catch (Exception) { prefs = new(); }
        ApplyPrefs();
        if (prefs.fullscreen) Eng.Fullscreen(true);
    }
    void SavePrefs()
    {
        ApplyPrefs();
        try { Directory.CreateDirectory(Path.GetDirectoryName(PrefsPath)!); File.WriteAllText(PrefsPath, JsonSerializer.Serialize(prefs)); } catch (Exception) { }
    }
    void ApplyPrefs() { Sfx.Master = prefs.master; Sfx.Effects = prefs.effects; Sfx.AmbienceVol = prefs.ambience; MinimapShown = prefs.minimap; }

    /// The ambience: what land the screen shows, as shares of each sound (the Godot game's mix, a few times a second).
    double ambAt;
    void AmbienceFrame(double dt)
    {
        var mix = new Dictionary<string, float>();
        if (time >= ambAt && s.w > 0)
        {
            ambAt = time + 0.25;
            var (cx, cy) = Hex3.At(look.X, look.Z);
            var count = new Dictionary<string, float>();
            int seen = 0, all = 0;
            for (int dy = -4; dy <= 4; dy++) for (int dx = -6; dx <= 6; dx++)
            {
                int y = cy + dy; if (y < 0 || y >= s.h) continue;
                all++;
                int i = idx(s, cx + dx, y);
                if (!sight.Known(i)) continue;
                seen++;
                foreach (var (layer, w) in LandSound(s.tiles[i])) count[layer] = count.GetValueOrDefault(layer) + w;
            }
            float known = (float)seen / Math.Max(1, all);
            foreach (var (k, n) in count) mix[k] = MathF.Pow(n / Math.Max(1, seen), 0.6f) * (0.35f + 0.65f * known) * MathF.Min(1, 0.6f + 0.4f / zoom);
            lastMix = mix;
        }
        Sfx.Ambience(lastMix, (float)dt);
    }
    Dictionary<string, float> lastMix = new();
    static IEnumerable<(string, float)> LandSound(Tile t)
    {
        switch (t.terrain)
        {
            case "ocean": case "coast": yield return ("sea", 1); yield break;
            case "packice": case "glacier": case "snow": case "mountain": yield return ("highwind", 1); yield break;
            case "tundra": yield return ("highwind", 0.6f); yield return ("wind", 0.4f); break;
            case "desert": yield return ("wind", 1); break;
        }
        switch (t.feature)
        {
            case "forest": yield return ("forest", 1); yield break;
            case "jungle": yield return ("jungle", 1); yield break;
            case "marsh": yield return ("marsh", 1); yield break;
        }
        if (t.terrain is "grassland" or "plains") { if (t.hills) { yield return ("fields", 0.6f); yield return ("wind", 0.4f); } else yield return ("fields", 1); }
    }

    /// The settings sheet. True while it is open.
    bool SettingsPanel()
    {
        if (!settingsOpen) return false;
        float W = scrW, H = scrH, w = 460, h = 492, x = (W - w) / 2, y = (H - h) / 2;
        uiRects.Add((0, 0, W, H));
        Eng.Box(0, 0, W, H, 0, new Rgba(0, 0, 0, 0.45f));
        Panel(x, y, w, h);
        Eng.Text(x + 24, y + 38, "SETTINGS", fontHead, Gold);
        float cy = y + 64;
        bool changed = false;
        void Volume(string label, Func<float> get, Action<float> set)
        {
            Eng.Text(x + 24, cy + 20, label, fontSmall, Ink);
            float bx = x + 180, bw = 130;
            Eng.Box(bx, cy + 11, bw, 8, 4, new Rgba(1, 1, 1, 0.08f));
            Eng.Box(bx, cy + 11, bw * get(), 8, 4, Gold);
            string pct = $"{get() * 100:0}%";
            Eng.Text(bx + bw + 10, cy + 20, pct, fontSmall, Ink2);
            if (Button(x + w - 86, cy + 2, 28, 26, "-")) { set(MathF.Max(0, MathF.Round(get() * 10 - 1) / 10)); changed = true; }
            if (Button(x + w - 52, cy + 2, 28, 26, "+")) { set(MathF.Min(1, MathF.Round(get() * 10 + 1) / 10)); changed = true; }
            // a click on the bar sets it there
            if (leftClick && !clickUsed && mx >= bx && mx < bx + bw && my >= cy + 4 && my < cy + 28) { set(MathF.Round((mx - bx) / bw * 20) / 20); clickUsed = true; changed = true; }
            cy += 38;
        }
        void Toggle(string label, Func<bool> get, Action<bool> set)
        {
            Eng.Text(x + 24, cy + 20, label, fontSmall, Ink);
            if (Button(x + w - 110, cy + 2, 86, 26, get() ? "On" : "Off", true, 0, get())) { set(!get()); changed = true; }
            cy += 38;
        }
        Volume("All sound", () => prefs.master, v => prefs.master = v);
        Volume("Effects", () => prefs.effects, v => prefs.effects = v);
        Volume("Ambience", () => prefs.ambience, v => prefs.ambience = v);
        Toggle("Minimap", () => prefs.minimap, v => prefs.minimap = v);
        Toggle("Tile card on hover", () => prefs.hoverCard, v => prefs.hoverCard = v);
        Toggle("Combat numbers and effects", () => prefs.effects3d, v => prefs.effects3d = v);
        Toggle("Tips", () => prefs.tips, v => { prefs.tips = v; if (v) { prefs.tipsSeen?.Clear(); prefs.firstSteps = true; } });   // turning tips back on shows them all again
        Toggle("Turn banner", () => prefs.banner, v => prefs.banner = v);
        Toggle("Full screen", () => prefs.fullscreen, v => { prefs.fullscreen = v; Eng.Fullscreen(v); });
        if (changed) { SavePrefs(); Sfx.Tap(); }
        if (Button(x + 24, y + h - 52, 140, 34, "Keys (?)")) { settingsOpen = false; keysOpen = true; }
        if (Button(x + w - 164, y + h - 52, 140, 34, "Done", true, 27, true)) settingsOpen = false;
        return true;
    }

    static readonly (string keys, string what)[] KeyHelp =
    {
        ("Left click", "Choose a unit, a city or a tile"), ("Right click", "Move or attack with the chosen unit"),
        ("Drag, or arrows / WASD", "Move the camera"), ("Wheel, two-finger scroll or pinch", "Zoom in and out"),
        ("Return", "End the turn (or answer the open sheet)"), ("Tab or N", "Next unit or city that waits"),
        ("F / Z / X / H", "Fortify, sleep, explore, heal the chosen unit"), ("B", "Found a city with a settler"),
        ("M", "Magic: paths, study and spells"), ("V", "Realms: ways to win and diplomacy"), ("O", "Reports: every city and unit"),
        ("4 / 5 / 6 / 7", "Lenses: settler, builder, threat, dread"), ("P", "Drop a map pin under the pointer, or open the pins"), ("Esc", "Close a panel, or pause"), ("F1", "The encyclopedia"), ("?", "This list of keys"),
    };

    /// The key help. True while it is open.
    bool KeysPanel()
    {
        if (!keysOpen) return false;
        float W = scrW, H = scrH, w = 560, h = 80 + KeyHelp.Length * 28 + 50, x = (W - w) / 2, y = (H - h) / 2;
        uiRects.Add((0, 0, W, H));
        Eng.Box(0, 0, W, H, 0, new Rgba(0, 0, 0, 0.45f));
        Panel(x, y, w, h);
        Eng.Text(x + 24, y + 38, "KEYS", fontHead, Gold);
        float cy = y + 72;
        foreach (var (k, what) in KeyHelp) { Eng.Text(x + 24, cy, k, fontSmall, Gold); Eng.Text(x + 250, cy, what, fontSmall, Ink); cy += 28; }
        if (Button(x + w - 164, y + h - 52, 140, 34, "Done", true, 27, true)) keysOpen = false;
        return true;
    }
}
