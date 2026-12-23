// Music and ambience. The music follows where the person is: a theme on the menus, and in a match the pieces of the world mood
// in use, with a quiet spell between pieces. The ambience is a set of looping layers (sea, forest, jungle, marsh, fields, wind,
// cold wind, and a bed for the mood), each as loud as its kind of land is common around the middle of the map view; the match
// screen tells it the mix (SetMix) a few times a second and the layers glide toward it.
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Meridian.Game;

public partial class SoundScape : Node
{
    static SoundScape? instance;
    /// Music is off for now (Seth, 20 December 2026): the pieces stay in audio/music and this code stays, so turning this back on
    /// (and the Music slider in Shell.settings) is all it takes. `--music=on` plays it anyway, for listening tests.
    public static bool MusicOn = false;
    /// Where the music should be: "menu" or a mood id. Asked once a second.
    public Func<string>? Context;

    static readonly Dictionary<string, string[]> PIECES = new()
    {
        ["menu"] = new[] { "menu" },
        ["bright"] = new[] { "bright_1", "bright_2" },
        ["grim"] = new[] { "grim_1", "grim_2" },
        ["dusk"] = new[] { "dusk_1", "dusk_2" },
        ["blighted"] = new[] { "blighted_1", "blighted_2" },
    };
    public static readonly string[] LAYERS = { "sea", "forest", "jungle", "marsh", "fields", "wind", "highwind", "grim", "dusk", "blighted" };

    AudioStreamPlayer musicA = null!, musicB = null!;
    AudioStreamPlayer? current;
    string context = "";
    string? playing;
    readonly Dictionary<string, int> turn = new();
    double restUntil, checkAt;
    bool broken;
    readonly Random rng = new();
    readonly Dictionary<string, AudioStreamPlayer> layers = new();
    readonly Dictionary<string, float> target = new(), level = new();

    /// For tests: what is playing.
    public static string Describe => instance == null ? "no soundscape" :
        $"music {(MusicOn ? "" : "(off) ")}{instance.context}: {instance.playing ?? "resting"}{(instance.current != null && instance.playing != null ? $" at {instance.current.GetPlaybackPosition():0}s" : "")}; ambience {string.Join(" ", instance.level.Where((kv) => kv.Value > 0.01f).OrderByDescending((kv) => kv.Value).Select((kv) => $"{kv.Key} {kv.Value:0.00}"))}";
    public static string? NowPlaying => instance?.playing;
    public static IReadOnlyDictionary<string, float> Levels => instance?.level ?? new Dictionary<string, float>();

    public override void _Ready()
    {
        instance = this;
        try
        {
            musicA = new AudioStreamPlayer { Name = "musicA", Bus = Sfx.MusicBus, VolumeDb = -80 };
            musicB = new AudioStreamPlayer { Name = "musicB", Bus = Sfx.MusicBus, VolumeDb = -80 };
            AddChild(musicA); AddChild(musicB);
            foreach (var name in LAYERS)
            {
                var st = Load($"res://audio/ambient/{name}.ogg", true);
                if (st == null) continue;
                var p = new AudioStreamPlayer { Name = $"amb-{name}", Bus = Sfx.AmbienceBus, Stream = st, VolumeDb = -80 };
                AddChild(p);
                layers[name] = p; target[name] = 0; level[name] = 0;
            }
        }
        catch (Exception e) { broken = true; GD.Print($"Meridian: music is off ({e.Message})"); }
    }
    public override void _ExitTree() { if (instance == this) instance = null; }

    static AudioStream? Load(string path, bool loop)
    {
        if (!ResourceLoader.Exists(path)) return null;
        var st = GD.Load<AudioStream>(path);
        if (st is AudioStreamOggVorbis ogg) ogg.Loop = loop;
        return st;
    }

    /// The ambience wanted: layer name to 0..1 (layers not named fall silent).
    public static void SetMix(IDictionary<string, float> mix)
    {
        var me = instance;
        if (me == null) return;
        foreach (var k in me.layers.Keys) me.target[k] = mix.TryGetValue(k, out float v) ? Math.Clamp(v, 0, 1) : 0;
    }
    public static void Silence() => SetMix(new Dictionary<string, float>());

    public override void _Process(double delta)
    {
        if (broken) return;
        try
        {
            double now = Time.GetTicksMsec() / 1000.0;
            if (now >= checkAt)
            {
                checkAt = now + 1;
                var want = Context?.Invoke() ?? "menu";
                if (!PIECES.ContainsKey(want)) want = "bright";
                if (want != context) { context = want; FadeOutMusic(); restUntil = now + (context == "menu" ? 0.5 : 2.5); }
                else if (current != null && !current.Playing && playing != null) { playing = null; restUntil = now + 25 + rng.NextDouble() * 35; }
                if (playing == null && now >= restUntil && MusicOn) StartNext();
            }
            // music: the current player rises to full, any other fades away
            foreach (var p in new[] { musicA, musicB })
            {
                float goal = p == current ? 0 : -80;
                float rate = p == current ? 12f : 20f; // dB a second
                p.VolumeDb = Mathf.MoveToward(p.VolumeDb, goal, (float)(rate * delta));
                if (p != current && p.Playing && p.VolumeDb <= -79) p.Stop();
            }
            // ambience: each layer glides toward its share
            foreach (var (name, p) in layers)
            {
                float lv = Mathf.MoveToward(level[name], target[name], (float)(delta * 0.35));
                level[name] = lv;
                if (lv <= 0.002f) { if (p.Playing) p.Stop(); continue; }
                if (!p.Playing && p.Stream != null) p.Play((float)(rng.NextDouble() * Math.Max(0, p.Stream.GetLength() - 1)));
                p.VolumeDb = Mathf.LinearToDb(lv);
            }
        }
        catch (Exception e) { broken = true; GD.Print($"Meridian: music is off ({e.Message})"); }
    }

    void FadeOutMusic() { current = null; playing = null; }

    void StartNext()
    {
        var list = PIECES[context];
        int k = turn.GetValueOrDefault(context, rng.Next(list.Length));
        turn[context] = k + 1;
        var name = list[k % list.Length];
        var st = Load($"res://audio/music/{name}.ogg", false);
        if (st == null) { restUntil = Time.GetTicksMsec() / 1000.0 + 60; return; }
        var p = current == musicA ? musicB : musicA;
        if (p.Playing) p.Stop();
        p.Stream = st;
        p.VolumeDb = -30;
        p.Play();
        current = p;
        playing = name;
    }
}
