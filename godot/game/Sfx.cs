// Port of src/ui/sound.ts: the same synthesised effects for the same events. The web version starts oscillators on demand;
// here each effect is rendered once at start-up into a short AudioStreamWav (same waveforms, frequencies, lengths, gains and
// the same exponential fade), and played through a small pool of players. Sound is optional: with no audio device, or if
// anything at all goes wrong, the calls do nothing.
using System;
using System.Collections.Generic;
using Godot;

namespace Meridian.Game;

public partial class Sfx : Node
{
    const int RATE = 44100;
    static Sfx? instance;
    static bool enabled = true;
    readonly Dictionary<string, AudioStreamWav> streams = new();
    readonly List<AudioStreamPlayer> pool = new();
    int next;
    bool broken;
    /// How many effects have been asked for and how many failed: for tests.
    public static int Calls { get; private set; }
    public static int Failures { get; private set; }
    public static string Describe => instance == null ? "no sound node" : $"{instance.streams.Count} effects rendered, {instance.pool.Count} players, driver {SafeDriver()}, {Calls} calls, {Failures} failures, {(enabled ? "on" : "off")}";
    static string SafeDriver() { try { return AudioServer.GetDriverName(); } catch { return "unknown"; } }

    public static void SetSound(bool on) => enabled = on;

    record struct Tone(double freq, double dur, string type = "triangle", double gain = 0.06, double when = 0);

    public override void _Ready()
    {
        instance = this;
        try
        {
            Add("tap", new Tone(520, 0.05, "sine", 0.04));
            Add("move", new Tone(330, 0.08));
            Add("attack", new Tone(140, 0.12, "sawtooth", 0.07), new Tone(90, 0.18, "square", 0.04, 0.04));
            Add("build", new Tone(392, 0.09), new Tone(523, 0.12, "triangle", 0.06, 0.08));
            Add("turn", new Tone(262, 0.15, "sine", 0.05));
            Add("learn", new Tone(523, 0.1), new Tone(659, 0.1, "triangle", 0.06, 0.09), new Tone(784, 0.16, "triangle", 0.06, 0.18));
            Add("win", new Tone(523, 0.22, "triangle", 0.07, 0), new Tone(659, 0.22, "triangle", 0.07, 0.13), new Tone(784, 0.22, "triangle", 0.07, 0.26), new Tone(1047, 0.22, "triangle", 0.07, 0.39));
            Add("lose", new Tone(330, 0.3, "sine", 0.07, 0), new Tone(262, 0.3, "sine", 0.07, 0.18), new Tone(196, 0.3, "sine", 0.07, 0.36));
            for (int k = 0; k < 6; k++) { var p = new AudioStreamPlayer { Name = $"voice{k}" }; AddChild(p); pool.Add(p); }
        }
        catch (Exception e) { broken = true; GD.Print($"Meridian: sound is off ({e.Message})"); }
    }
    public override void _ExitTree() { if (instance == this) instance = null; }

    /// Renders tones as the Web Audio graph would: an oscillator at full scale through a gain that falls exponentially to 0.0001.
    void Add(string name, params Tone[] tones)
    {
        double length = 0;
        foreach (var t in tones) length = Math.Max(length, t.when + t.dur);
        int n = (int)Math.Ceiling(length * RATE) + 64;
        var mix = new double[n];
        foreach (var t in tones)
        {
            int from = (int)Math.Round(t.when * RATE), count = (int)Math.Round(t.dur * RATE);
            double fall = Math.Log(0.0001 / t.gain);
            for (int i = 0; i < count && from + i < n; i++)
            {
                double at = i / (double)RATE, ph = at * t.freq % 1.0;
                double wave = t.type switch
                {
                    "sine" => Math.Sin(ph * Math.PI * 2),
                    "square" => ph < 0.5 ? 1 : -1,
                    "sawtooth" => 2 * ph - 1,
                    _ => ph < 0.25 ? ph * 4 : ph < 0.75 ? 2 - ph * 4 : ph * 4 - 4, // triangle
                };
                // a millisecond to open, so the start does not click
                double open = Math.Min(1, i / (RATE * 0.001));
                mix[from + i] += wave * t.gain * Math.Exp(fall * at / t.dur) * open;
            }
        }
        var data = new byte[n * 2];
        for (int i = 0; i < n; i++)
        {
            short v = (short)Math.Round(Math.Clamp(mix[i], -1, 1) * 32767);
            data[i * 2] = (byte)(v & 0xff); data[i * 2 + 1] = (byte)((v >> 8) & 0xff);
        }
        streams[name] = new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = RATE, Stereo = false, Data = data };
    }

    static void Play(string name)
    {
        Calls++;
        var me = instance;
        if (!enabled || me == null || me.broken) return;
        try
        {
            if (!IsInstanceValid(me) || !me.IsInsideTree() || !me.streams.TryGetValue(name, out var stream) || me.pool.Count == 0) return;
            var p = me.pool[me.next++ % me.pool.Count];
            p.Stream = stream;
            p.Play();
        }
        catch (Exception e) { Failures++; me.broken = true; GD.Print($"Meridian: sound is off ({e.Message})"); }
    }

    // the events of sound.ts (its haptic buzzes have no desktop counterpart)
    public static void tap() => Play("tap");
    public static void move() => Play("move");
    public static void attack() => Play("attack");
    public static void build() => Play("build");
    public static void turn() => Play("turn");
    public static void learn() => Play("learn");
    public static void win() => Play("win");
    public static void lose() => Play("lose");
}
