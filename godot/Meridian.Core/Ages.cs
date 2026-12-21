// Ages the player shapes: momentum gathered in each age decides whether the next is golden (every yield, loyalty and
// contentment rise, and a dedication of the realm's choosing; hard to earn, and harder twice running) or lean (loyalty falls, but momentum counts half again next time).
namespace Meridian.Core;

public static partial class Engine
{
    /// Momentum a realm needs in an age (0 to 4) for the next to be golden, and below which it is lean.
    public static double goldenAt(int age) => GOLDEN_AT[Math.Clamp(age, 0, GOLDEN_AT.Length - 1)];
    /// What this realm needs in an age for the next to be golden: more if it is in a golden age already.
    public static double goldenNeed(State s, int pid, int age) => golden(s, pid) ? Math.Ceiling(goldenAt(age) * GOLDEN_AGAIN) : goldenAt(age);
    public static double leanBelow(int age) => LEAN_BELOW[Math.Clamp(age, 0, LEAN_BELOW.Length - 1)];
    /// Adds momentum for a milestone (half again in the age after a lean one).
    public static void addMomentum(State s, int pid, double n)
    {
        if (pid == NEUTRAL || pid < 0 || pid >= s.players.Count) return;
        var p = s.players[pid];
        p.momentum += p.era == "lean" ? n * LEAN_MOMENTUM : n;
    }
    public static bool golden(State s, int pid) => pid != NEUTRAL && s.players[pid].era == "golden";
    public static bool lean(State s, int pid) => pid != NEUTRAL && s.players[pid].era == "lean";
    public static bool dedicated(State s, int pid, string id) => golden(s, pid) && s.players[pid].dedication == id;
    /// As a new age begins: each realm's momentum in the one ending decides the one beginning.
    public static void eraRound(State s, int ending)
    {
        foreach (var p in s.players)
        {
            if (!p.alive) continue;
            string next = p.momentum >= goldenNeed(s, p.id, ending) ? "golden" : p.momentum < leanBelow(ending) ? "lean" : "normal";
            p.era = next; p.dedication = null; p.momentum = 0;
            pushLog(s, next == "golden" ? $"A golden age begins: +{GOLDEN_YIELD}% to every yield, +{GOLDEN_LOYALTY} loyalty and +{GOLDEN_CONTENT} contentment in every city. Choose a dedication in Realm"
                : next == "lean" ? "A lean age begins: loyalty falls in every city, but what you achieve counts half again toward the next age"
                : "A new age begins: neither golden nor lean", null, null, p.id, next != "normal");
        }
    }
    public static string? dedicateBlock(State s, int pid, string id)
    {
        if (!DEDICATIONS.ContainsKey(id ?? "")) return "No such dedication";
        if (!golden(s, pid)) return "Only in a golden age";
        return s.players[pid].dedication != null ? "This age is dedicated already" : null;
    }
}
