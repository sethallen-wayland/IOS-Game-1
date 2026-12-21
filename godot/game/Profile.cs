// Port of src/profile.ts and src/platform/storage.ts: the player's profile and the match in progress, kept as JSON files
// in the user folder in the same shape the web version keeps them in localStorage (so a web save can be dropped in).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Serialization;
using System.Threading;
using Meridian.Core;
using Engine = Meridian.Core.Engine;

namespace Meridian.Game;

#pragma warning disable CS8981, IDE1006 // members keep the TypeScript names: they are the JSON keys

// ---------- storage (platform/storage.ts) ----------

public interface IKeyValue
{
    string? Get(string key);
    /// Stores a value. With `later`, the write may happen on another thread a moment afterwards (Flush waits for it).
    void Set(string key, string value, bool later = false);
    void Remove(string key);
    void Flush();
}

/// Values held in memory only: for test runs that must leave nothing behind, and what the file store falls back to.
public sealed class MemoryStorage : IKeyValue
{
    readonly Dictionary<string, string> mem = new();
    public string? Get(string key) => mem.TryGetValue(key, out var v) ? v : null;
    public void Set(string key, string value, bool later = false) => mem[key] = value;
    public void Remove(string key) => mem.Remove(key);
    public void Flush() { }
}

/// One file per key in a folder. If the folder cannot be written (missing, read-only, full), values are kept in memory
/// so the game keeps running, as the web version does when localStorage is blocked. Nothing here throws.
/// Files are written to a temporary name and renamed, so a crash or power cut mid-write leaves the old file whole.
public sealed class FileStorage : IKeyValue
{
    readonly string dir;
    readonly Dictionary<string, string> mem = new();
    readonly object gate = new();
    readonly Dictionary<string, string> pending = new();
    Thread? writer;
    /// How many writes have failed: for tests and logs.
    public int Failures { get; private set; }
    public string Dir => dir;

    public FileStorage(string dir)
    {
        this.dir = dir;
        try { Directory.CreateDirectory(dir); } catch { Failures++; }
    }
    public string PathOf(string key) => Path.Combine(dir, key + ".json");

    public string? Get(string key)
    {
        lock (gate)
        {
            if (pending.TryGetValue(key, out var p)) return p;
            if (mem.TryGetValue(key, out var m)) return m;
        }
        try { string path = PathOf(key); return File.Exists(path) ? File.ReadAllText(path) : null; } catch { return null; }
    }
    public void Set(string key, string value, bool later = false)
    {
        if (!later) { lock (gate) pending.Remove(key); Write(key, value); return; }
        lock (gate)
        {
            pending[key] = value;
            if (writer != null) return;
            writer = new Thread(Drain) { IsBackground = true, Name = "Meridian save" };
            writer.Start();
        }
    }
    public void Remove(string key)
    {
        lock (gate) { pending.Remove(key); mem.Remove(key); }
        try { File.Delete(PathOf(key)); } catch { /* nothing to remove */ }
    }
    /// Waits until everything set `later` is on disk.
    public void Flush()
    {
        Thread? t;
        lock (gate) t = writer;
        t?.Join(5000);
        // anything the writer did not get to (it had already finished its last pass)
        while (true)
        {
            string key, value;
            lock (gate) { if (pending.Count == 0) return; key = pending.Keys.First(); value = pending[key]; pending.Remove(key); }
            Write(key, value);
        }
    }
    void Drain()
    {
        while (true)
        {
            string key, value;
            lock (gate)
            {
                if (pending.Count == 0) { writer = null; return; }
                key = pending.Keys.First(); value = pending[key];
            }
            Write(key, value);
            // only forget it if nothing newer arrived (or it was removed) while it was being written
            lock (gate) { if (pending.TryGetValue(key, out var now) && ReferenceEquals(now, value)) pending.Remove(key); }
        }
    }
    void Write(string key, string value)
    {
        try
        {
            string path = PathOf(key), tmp = path + ".tmp" + Environment.CurrentManagedThreadId;
            File.WriteAllText(tmp, value);
            File.Move(tmp, path, true);
            lock (gate) mem.Remove(key);
        }
        catch { lock (gate) { Failures++; mem[key] = value; } }
    }
}

// ---------- the profile (profile.ts) ----------

public class DailyRecord { public string? lastPlayed; public int streak; public string? bestDate; public double best; }
public class ProfileSettings
{
    public bool sound = true;
    public bool fast;
    /// Volumes in percent (desktop only): everything, music, effects, and the sounds of the land.
    public int volMaster = 80, volMusic = 60, volEffects = 80, volAmbience = 60;
    // the desktop version's own settings (not in the web profile; absent keys take these defaults)
    public bool map3d = true;
    public bool fullscreen;
    public bool vsync = true;
    /// Window size when not full screen: "1280x720" | "1600x900" | "1920x1080".
    public string window = "1600x900";
    /// Graphics quality: "auto" | "low" | "medium" | "high".
    public string gfx = "auto";
    /// What "auto" came to on this machine: guessed from the graphics adapter at the first run, lowered a step if the frame rate
    /// stayed poor (and never raised again by itself). Empty until guessed.
    public string gfxAuto = "";
    /// Frames a second at most: 0 (no cap), 60 or 120.
    public int fpsCap;
    /// The diagnostics overlay (F3).
    public bool showFps;
    /// The look of the 3D world: "bright" | "grim" | "dusk" | "blighted" (Mood.cs).
    public string mood = Mood.Default;
    /// The texture set and the textured models, in whichever mood (Mood.TexturesOn); off: the old flat-coloured models.
    public bool textures = true;

    // ---- access: the size of the interface and its letters, tooltips, colours, keys and interruptions (Access.cs) ----
    /// The interface's size in percent: 80, 90, 100, 115, 130 or 150 (the window's content scale; the 3D world is not enlarged).
    public int uiScale = 100;
    /// The size of letters on top of that: "normal" | "large" | "larger".
    public string textSize = "normal";
    /// How soon a tooltip shows: "short" | "normal" | "long".
    public string tipDelay = "normal";
    /// How soon the tile hover card shows, in milliseconds.
    public int hoverDelay = 400;
    /// The map's lens follows the selected unit (a settler shows where cities may stand, and so on).
    public bool lensAuto = true;
    /// "standard" | "safe": player colours, borders and meaningful colours chosen to read under every kind of colour blindness.
    public string colours = "standard";
    /// Big moments (first contact, news that has to be seen): "full" (a sheet) | "brief" (a message) | "off" (only the notification).
    public string moments = "full";
    /// Selecting the next unit by itself (after an order) moves the camera to it.
    public bool followUnit = true;
    /// Kinds of notification that skip the stack (they stay in the history): war, cities, research, diplomacy, magic, other.
    public List<string> muted = new();
    /// Keys chosen by the person, by action (Keys.cs); actions not listed keep their default keys.
    public Dictionary<string, List<string>> keys = new();
}
public class Profile
{
    public int version = 1;
    public List<string> owned = new();
    /// For each race, which difficulties have been won: [easy, normal, hard].
    public Dictionary<string, List<bool>> mastery = new();
    public int matches;
    /// A locked race opened for one match (the web version's rewarded ad; kept so profiles stay interchangeable).
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)] public string? trial;
    public DailyRecord daily = new();
    public ProfileSettings settings = new();
    public int tutorial;
    /// Map pins (ui-map), per match: the key is MatchScreen.PinKey (the match's seed, size, kind of world and the person's race).
    public Dictionary<string, List<MapPin>> pins = new();
}

public static class Profiles
{
    public const string PROFILE_KEY = "meridian2.profile", MATCH_KEY = "meridian2.match";
    public const int TUTORIAL_DONE = 99;
    static readonly string[] DIFFS = { "easy", "normal", "hard" };

    /// A private build with everything open (the web's VITE_UNLOCK_ALL=1): the project setting `meridian/unlock_all` or `--unlocked`.
    public static bool UNLOCK_ALL;

    public static Profile defaultProfile() => new();

    public static Profile loadProfile(IKeyValue kv)
    {
        try
        {
            string? raw = kv.Get(PROFILE_KEY);
            if (string.IsNullOrWhiteSpace(raw)) return defaultProfile();
            var p = Json.Parse<Profile>(raw);
            if (p.version != 1 || p.owned == null) return defaultProfile();
            p.owned.RemoveAll((o) => o == null);
            p.mastery ??= new();
            foreach (string k in p.mastery.Keys.ToList()) { var row = p.mastery[k] ?? new List<bool>(); while (row.Count < 3) row.Add(false); p.mastery[k] = row; }
            p.daily ??= new();
            p.settings ??= new();
            p.pins ??= new(); // ui-map
            p.settings.window ??= "1600x900";
            p.settings.gfx ??= "auto"; p.settings.gfxAuto ??= "";
            if (Mood.Find(p.settings.mood) == null) p.settings.mood = Mood.Default;
            // access (Access.cs): missing or odd values take their defaults
            p.settings.textSize ??= "normal"; p.settings.tipDelay ??= "normal"; p.settings.colours ??= "standard"; p.settings.moments ??= "full";
            p.settings.muted ??= new(); p.settings.keys ??= new();
            if (!Access.SCALES.Contains(p.settings.uiScale)) p.settings.uiScale = 100;
            if (p.trial != null && !Engine.RACES.ContainsKey(p.trial)) p.trial = null;
            return p;
        }
        catch { return defaultProfile(); }
    }
    public static void saveProfile(IKeyValue kv, Profile p) { try { kv.Set(PROFILE_KEY, Json.Text(p)); } catch { /* the game goes on without it */ } }

    public static bool isUnlocked(Profile p, string race) =>
        UNLOCK_ALL || Engine.RACES[race].free || p.owned.Contains(Catalogue.BUNDLE_ID) || p.owned.Contains(Catalogue.raceProductId(race));
    public static bool canPlay(Profile p, string race) => isUnlocked(p, race) || p.trial == race;
    public static int stars(Profile p, string race) => p.mastery.TryGetValue(race, out var row) ? row.Count((b) => b) : 0;
    public static int totalStars(Profile p) => Engine.RACE_LIST.Sum((c) => stars(p, c));

    public static string localDate(DateTime? d = null) { var t = d ?? DateTime.Now; return $"{t.Year}-{t.Month:00}-{t.Day:00}"; }
    static int dayNumber(string date)
    {
        var q = date.Split('-').Select((x) => int.TryParse(x, out int n) ? n : 1).ToArray();
        if (q.Length != 3) return 0;
        try { return (int)Math.Round((new DateTime(q[0], q[1], q[2], 0, 0, 0, DateTimeKind.Utc) - DateTime.UnixEpoch).TotalDays); } catch { return 0; }
    }
    public static (long seed, string race, string tag) dailyChallenge(string date) =>
        (Engine.hashSeed($"meridian2-daily-{date}"), Engine.RACE_LIST[dayNumber(date) % Engine.RACE_LIST.Count], $"daily:{date}");
    /// The streak as it stands today: it lapses if neither today nor yesterday was played.
    public static int currentStreak(Profile p, string today)
    {
        if (p.daily.lastPlayed == null) return 0;
        return dayNumber(today) - dayNumber(p.daily.lastPlayed) <= 1 ? p.daily.streak : 0;
    }

    /// Updates the profile for a finished match and returns how many new stars it earned.
    public static int recordResult(Profile p, string race, string difficulty, bool won, double fame, string? tag)
    {
        p.matches++;
        int gained = 0;
        if (won)
        {
            var row = p.mastery.TryGetValue(race, out var r) ? r : new List<bool> { false, false, false };
            int i = Array.IndexOf(DIFFS, difficulty);
            if (i >= 0 && !row[i]) { row[i] = true; gained = 1; }
            p.mastery[race] = row;
        }
        if (tag != null && tag.StartsWith("daily:"))
        {
            string date = tag[6..];
            if (p.daily.lastPlayed != date)
            {
                int gap = p.daily.lastPlayed != null ? dayNumber(date) - dayNumber(p.daily.lastPlayed) : 99;
                p.daily.streak = gap == 1 ? p.daily.streak + 1 : 1;
                p.daily.lastPlayed = date;
            }
            if (p.daily.bestDate != date || fame > p.daily.best) { p.daily.bestDate = date; p.daily.best = fame; }
        }
        return gained;
    }

    // ---------- the match in progress ----------
    /// `later`: the file is written on another thread (the text is made here, while nothing else can change the match).
    public static void saveMatch(IKeyValue kv, State s, bool later = false) { try { kv.Set(MATCH_KEY, Json.Text(s), later); } catch { /* the game goes on without it */ } }
    public static void clearMatch(IKeyValue kv) => kv.Remove(MATCH_KEY);

    /// The match in progress, or null. Anything unreadable or from another format is thrown away.
    public static State? loadMatch(IKeyValue kv)
    {
        string? raw = kv.Get(MATCH_KEY);
        if (string.IsNullOrEmpty(raw)) return null;
        try
        {
            var s = Json.Parse<State>(raw);
            // a match saved by an older version is brought up to this one where it can be
            bool ok = Engine.migrate(s) && s.version == Engine.STATE_VERSION && s.w > 0 && s.h > 0 && s.tiles != null && s.tiles.Count == s.w * s.h
                && s.players != null && s.players.Count > 0 && s.units != null && s.cities != null
                && s.current >= 0 && s.current < s.players.Count && !s.over
                && s.tiles.All((t) => t != null) && s.units.All((u) => u != null) && s.cities.All((c) => c != null)
                && s.players.All((p) => p != null && Engine.RACES.ContainsKey(p.race)) && s.log != null && s.dark != null;
            if (ok) return s;
        }
        catch { /* fall through */ }
        kv.Remove(MATCH_KEY);
        return null;
    }
}
