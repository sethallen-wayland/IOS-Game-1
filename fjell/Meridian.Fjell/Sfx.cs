// The game's sound effects: the generated sounds of the Godot game (godot/game/audio/sfx, see godot/game/Sfx.cs), each kind
// with a few takes played at random, and a kind never played again within a short while so a burst does not stack up.
namespace Meridian.Fjell;

public static class Sfx
{
    static readonly Dictionary<string, List<int>> takes = new();
    static readonly Dictionary<string, double> last = new();
    static readonly Random rnd = new(3);
    public static bool On = true;

    public static void Load()
    {
        string dir = Path.Combine(Host.Resources, "art", "sfx");
        if (!Directory.Exists(dir)) return;
        foreach (var f in Directory.GetFiles(dir, "*.wav").OrderBy(x => x))
        {
            string name = Path.GetFileNameWithoutExtension(f);
            int cut = name.LastIndexOf('_');
            string kind = cut > 0 && int.TryParse(name[(cut + 1)..], out _) ? name[..cut] : name;
            int id = Eng.Sound(f);
            if (id < 0) continue;
            if (!takes.TryGetValue(kind, out var l)) takes[kind] = l = new();
            l.Add(id);
        }
        Eng.Log($"Meridian.Fjell: {takes.Sum(k => k.Value.Count)} sounds in {takes.Count} kinds");
    }

    static void Play(string kind, float db = 0, int gapMs = 80)
    {
        if (!On || !takes.TryGetValue(kind, out var l) || l.Count == 0) return;
        double now = Environment.TickCount64;
        if (last.TryGetValue(kind, out var t) && now - t < gapMs) return;
        last[kind] = now;
        Eng.Play(l[rnd.Next(l.Count)], MathF.Pow(10, db / 20));
    }

    /// The sound family of a unit: how it moves and how it fights (as the Godot game chose).
    public static (string move, string attack) KindOf(Meridian.Core.UnitDef d)
    {
        string mv = d.flying ? "wings" : d.cls switch { "naval" => "ship", "cavalry" => "horse", "siege" => "wheels", _ => "foot" };
        string at = d.cls switch { "arcane" => "magic", "siege" => "siege", "naval" => d.ranged > 0 ? "siege" : "melee", _ => d.ranged > d.strength * 0.8 && d.range > 0 ? "ranged" : "melee" };
        if (d.flying && d.ranged > 0) at = "magic";
        return (mv, at);
    }

    public static void Tap() => Play("ui_click", -2, 40);
    public static void Deny() => Play("ui_deny", 0, 250);
    public static void Open() => Play("ui_open", -4, 120);
    public static void Move(string kind) => Play(kind switch { "horse" => "move_horse", "ship" => "move_ship", "wheels" => "move_wheels", "wings" => "move_wings", _ => "move_foot" }, -3, 120);
    public static void Attack(string kind) => Play(kind switch { "ranged" => "attack_ranged", "siege" => "attack_siege", "magic" => "attack_magic", _ => "attack_melee" });
    public static void Death() => Play("death", -1, 150);
    public static void Found() => Play("city_found");
    public static void Captured() => Play("city_captured", 0, 1000);
    public static void Built() => Play("build_done", -1, 400);
    public static void Work() => Play("work", -1);
    public static void TurnEnd() => Play("turn_end");
    public static void TurnStart() => Play("turn_start", -3, 1000);
    public static void Learn() => Play("learn", -1, 400);
    public static void Magic() => Play("magic");
    public static void Notify() => Play("notify", -2, 600);
    public static void Win() => Play("win");
    public static void Lose() => Play("lose");
}
