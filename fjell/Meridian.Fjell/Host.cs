// Where the host (fjell/host) enters the game: Start once, then Frame every frame.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Meridian.Fjell;

public static unsafe class Host
{
    public static string Resources = "";
    public static string[] Args = Array.Empty<string>();
    public static Game? Game;
    public static int Replayed;

    [UnmanagedCallersOnly]
    public static int Start(MerApi* api, byte* args)
    {
        try
        {
            Eng.A = api;
            if (api->version != 1) { Console.Error.WriteLine("Meridian.Fjell: the host speaks API " + api->version + ", the game 1"); return 1; }
            var all = (Marshal.PtrToStringUTF8((IntPtr)args) ?? "").Split('\n');
            Resources = all[0]; Args = all.Skip(1).ToArray();
            string replay = Arg("replay");
            if (replay != "") { Replayed = Replay.Run(replay); Eng.Quit(); return 0; }
            Game = new Game();
            Game.Start();
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine("Meridian.Fjell: " + e); return 1; }
    }

    [UnmanagedCallersOnly]
    public static int Frame(double dt, MerInput* input)
    {
        try { return Game != null && Game.Frame(dt, in *input) ? 1 : 0; }
        catch (Exception e) { Console.Error.WriteLine("Meridian.Fjell: " + e); return 0; }
    }

    public static string Arg(string name, string fallback = "")
    {
        foreach (var a in Args) if (a.StartsWith("--" + name + "=", StringComparison.Ordinal)) return a.Substring(name.Length + 3);
        return fallback;
    }
    public static bool Flag(string name) => Args.Contains("--" + name);
}
