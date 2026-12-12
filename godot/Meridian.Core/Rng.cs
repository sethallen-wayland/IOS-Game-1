// Port of src/engine/rng.ts
namespace Meridian.Core;

public static partial class Engine
{
    /// Seeded generator (mulberry32). The cursor lives in the state, so runs replay exactly.
    public static double rand(State state)
    {
        int r = unchecked((int)(state.rng + 0x6d2b79f5L));
        state.rng = r;
        int t = r;
        t = unchecked((t ^ (int)((uint)t >> 15)) * (t | 1));
        t ^= unchecked(t + (t ^ (int)((uint)t >> 7)) * (t | 61));
        return (uint)(t ^ (int)((uint)t >> 14)) / 4294967296.0;
    }
    public static int randInt(State state, double n) => (int)Math.Floor(rand(state) * n);
    public static long hashSeed(string text)
    {
        uint h = 2166136261;
        foreach (char c in text) { h ^= c; h = unchecked(h * 16777619); }
        return h;
    }
}
