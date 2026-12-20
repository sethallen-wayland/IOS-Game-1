// The game's sound: effects (this class), music and ambience (SoundScape.cs). Every sound is a file under res://audio/, made by
// the scripts in godot/tools/audio/ (original work, no third-party samples; see audio/CREDITS.md).
//
// Three buses under Master carry them, so each has its own volume: Effects, Music and Ambience (Ambience follows the music
// slider's sibling "ambience" setting). Sound is optional: with no audio device, a file missing, or anything at all going
// wrong, the calls do nothing.
using System;
using System.Collections.Generic;
using Godot;

namespace Meridian.Game;

public partial class Sfx : Node
{
    public const string EffectsBus = "Effects", MusicBus = "Music", AmbienceBus = "Ambience";
    static Sfx? instance;
    static bool enabled = true;
    static float master = 0.8f, music = 0.6f, effects = 0.8f, ambience = 0.6f;
    readonly Dictionary<string, AudioStream[]> streams = new();
    readonly Dictionary<string, double> lastPlayed = new();
    readonly Dictionary<string, int> lastVariant = new();
    readonly List<AudioStreamPlayer> pool = new();
    readonly Random rng = new();
    int next;
    bool broken;
    /// How many effects have been asked for and how many failed: for tests.
    public static int Calls { get; private set; }
    public static int Failures { get; private set; }
    /// Effects actually started, by name: for tests.
    public static readonly Dictionary<string, int> Played = new();
    public static string Describe => instance == null ? "no sound node" : $"{instance.Variants} effects loaded ({instance.streams.Count} kinds), {instance.pool.Count} players, driver {SafeDriver()}, {Calls} calls, {Failures} failures, {(enabled ? "on" : "off")}, volumes master {Pct(master)} music {Pct(music)} effects {Pct(effects)} ambience {Pct(ambience)}";
    static string Pct(float v) => $"{Mathf.RoundToInt(v * 100)}%";
    static string SafeDriver() { try { return AudioServer.GetDriverName(); } catch { return "unknown"; } }
    int Variants { get { int n = 0; foreach (var v in streams.Values) n += v.Length; return n; } }

    /// Each effect and how many takes of it there are (audio/sfx/{name}_{k}.wav), and whether its pitch may wander a little.
    static readonly (string name, int count, bool vary)[] EFFECTS =
    {
        ("ui_click", 3, true), ("ui_deny", 1, false), ("ui_open", 1, true),
        ("move_foot", 3, true), ("move_horse", 3, true), ("move_ship", 2, true), ("move_wheels", 2, true), ("move_wings", 2, true),
        ("attack_melee", 3, true), ("attack_ranged", 3, true), ("attack_siege", 2, true), ("attack_magic", 2, true),
        ("death", 3, true), ("city_found", 1, false), ("city_captured", 1, false), ("build_done", 2, false), ("work", 2, true),
        ("turn_end", 1, false), ("turn_start", 1, false), ("learn", 1, false), ("magic", 1, false), ("notify", 1, false),
        ("win", 1, false), ("lose", 1, false),
    };
    static readonly HashSet<string> Varies = new();

    public static void SetSound(bool on) { enabled = on; ApplyVolumes(); }
    /// Volumes from 0 to 1 (the settings keep them as whole percentages).
    public static void SetVolumes(double masterV, double musicV, double effectsV, double ambienceV)
    {
        master = (float)Math.Clamp(masterV, 0, 1); music = (float)Math.Clamp(musicV, 0, 1);
        effects = (float)Math.Clamp(effectsV, 0, 1); ambience = (float)Math.Clamp(ambienceV, 0, 1);
        ApplyVolumes();
    }

    public override void _Ready()
    {
        instance = this;
        try
        {
            EnsureBuses();
            foreach (var (name, count, vary) in EFFECTS)
            {
                var list = new List<AudioStream>();
                for (int k = 1; k <= count; k++)
                {
                    var st = ResourceLoader.Exists($"res://audio/sfx/{name}_{k}.wav") ? GD.Load<AudioStream>($"res://audio/sfx/{name}_{k}.wav") : null;
                    if (st != null) list.Add(st);
                }
                if (list.Count > 0) streams[name] = list.ToArray();
                if (vary) Varies.Add(name);
            }
            for (int k = 0; k < 12; k++) { var p = new AudioStreamPlayer { Name = $"voice{k}", Bus = EffectsBus }; AddChild(p); pool.Add(p); }
            ApplyVolumes();
        }
        catch (Exception e) { broken = true; GD.Print($"Meridian: sound is off ({e.Message})"); }
    }
    public override void _ExitTree() { if (instance == this) instance = null; }

    /// Makes the Effects, Music and Ambience buses (under Master) if the project has none.
    static void EnsureBuses()
    {
        foreach (var name in new[] { EffectsBus, MusicBus, AmbienceBus })
        {
            if (AudioServer.GetBusIndex(name) >= 0) continue;
            AudioServer.AddBus();
            int i = AudioServer.BusCount - 1;
            AudioServer.SetBusName(i, name);
            AudioServer.SetBusSend(i, "Master");
        }
    }
    /// A slider's 0..1 as decibels: squared, so the lower half of the slider is not all near silence.
    static float Db(float v) => v <= 0.001f ? -80f : Mathf.LinearToDb(v * v);
    static void ApplyVolumes()
    {
        try
        {
            if (AudioServer.GetBusIndex(MusicBus) < 0) return;
            AudioServer.SetBusVolumeDb(0, Db(master));
            AudioServer.SetBusMute(0, !enabled || master <= 0.001f);
            void set(string bus, float v) { int i = AudioServer.GetBusIndex(bus); AudioServer.SetBusVolumeDb(i, Db(v)); AudioServer.SetBusMute(i, v <= 0.001f); }
            set(EffectsBus, effects); set(MusicBus, music); set(AmbienceBus, ambience);
        }
        catch (Exception e) { GD.Print($"Meridian: volumes not set ({e.Message})"); }
    }

    /// Plays one take of an effect (not the same take twice running), a little higher or lower each time where that suits it.
    /// The same effect asked for again within `gapMs` is let go, so a burst of events does not pile up into a roar.
    static void Play(string name, float volumeDb = 0, double gapMs = 70)
    {
        Calls++;
        var me = instance;
        if (!enabled || me == null || me.broken) return;
        try
        {
            if (!IsInstanceValid(me) || !me.IsInsideTree() || !me.streams.TryGetValue(name, out var takes) || me.pool.Count == 0) return;
            double now = Time.GetTicksMsec();
            if (me.lastPlayed.TryGetValue(name, out double at) && now - at < gapMs) return;
            me.lastPlayed[name] = now;
            int k = takes.Length == 1 ? 0 : me.rng.Next(takes.Length);
            if (takes.Length > 1 && me.lastVariant.TryGetValue(name, out int prev) && prev == k) k = (k + 1) % takes.Length;
            me.lastVariant[name] = k;
            // the first free player, else the one that started longest ago
            AudioStreamPlayer? p = null;
            for (int i = 0; i < me.pool.Count; i++) { var q = me.pool[(me.next + i) % me.pool.Count]; if (!q.Playing) { p = q; break; } }
            p ??= me.pool[me.next % me.pool.Count];
            me.next++;
            p.Stream = takes[k];
            p.VolumeDb = volumeDb;
            p.PitchScale = Varies.Contains(name) ? (float)(0.95 + me.rng.NextDouble() * 0.1) : 1f;
            p.Play();
            Played[name] = Played.GetValueOrDefault(name) + 1;
        }
        catch (Exception e) { Failures++; me.broken = true; GD.Print($"Meridian: sound is off ({e.Message})"); }
    }

    // ---------- the events ----------
    public static void tap() => Play("ui_click", -2, 40);
    public static void deny() => Play("ui_deny", 0, 250);
    public static void open() => Play("ui_open", -4, 120);
    /// A unit moves: the sound of its kind (feet, hooves, a ship, wheels, wings).
    public static void move(string kind = "foot") => Play(kind switch { "horse" => "move_horse", "ship" => "move_ship", "wheels" => "move_wheels", "wings" => "move_wings", _ => "move_foot" }, 0, 150);
    /// A blow struck: steel, arrows, stones or spells.
    public static void attack(string kind = "melee") => Play(kind switch { "ranged" => "attack_ranged", "siege" => "attack_siege", "magic" => "attack_magic", _ => "attack_melee" }, 0, 90);
    public static void death() => Play("death", -1, 150);
    public static void found() => Play("city_found");
    public static void captured() => Play("city_captured", 0, 1000);
    public static void built() => Play("build_done", -1, 400);
    public static void build() => Play("work", -1);
    public static void turn() => Play("turn_end");
    public static void turnStart() => Play("turn_start", -3, 1000);
    public static void learn() => Play("learn", -1, 400);
    public static void magic() => Play("magic");
    public static void notify() => Play("notify", -2, 600);
    public static void win() => Play("win");
    public static void lose() => Play("lose");

    /// The sound family of a unit: how it moves and how it fights.
    public static (string move, string attack) KindOf(Meridian.Core.UnitDef d)
    {
        string mv = d.flying ? "wings" : d.cls switch { "naval" => "ship", "cavalry" => "horse", "siege" => "wheels", _ => "foot" };
        string at = d.cls switch
        {
            "arcane" => "magic",
            "siege" => "siege",
            "naval" => d.ranged > 0 ? "siege" : "melee",
            _ => d.ranged > d.strength * 0.8 && d.range > 0 ? "ranged" : "melee",
        };
        if (d.flying && d.ranged > 0) at = "magic";
        return (mv, at);
    }
}
