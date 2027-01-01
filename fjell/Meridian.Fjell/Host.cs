// Where the host (fjell/host) enters the game: Start once, then Frame every frame.
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Meridian.Fjell;

public static unsafe class Host
{
    public static string Resources = "";
    public static string[] Args = Array.Empty<string>();
    public static Game? Game;
    public static Showcase? Showcase;
    public static int Replayed;

    [UnmanagedCallersOnly]
    public static int Start(MerApi* api, byte* args)
    {
        try
        {
            Eng.A = api;
            if (api->version != 2) { Console.Error.WriteLine("Meridian.Fjell: the host speaks API " + api->version + ", the game 2"); return 1; }
            var all = (Marshal.PtrToStringUTF8((IntPtr)args) ?? "").Split('\n');
            Resources = all[0]; Args = all.Skip(1).ToArray();
            string replay = Arg("replay");
            if (replay != "") { Replayed = Replay.Run(replay); Eng.Quit(); return 0; }
            string model = Arg("model");
            if (model != "")
            {
                string fonts = Path.Combine(Resources, "art", "fonts");
                int title = Eng.Face(Path.Combine(fonts, "Cinzel-700.ttf"), 22), body = Eng.Face(Path.Combine(fonts, "AlegreyaSans-500.ttf"), 17);
                Eng.Build(); Eng.Quality(4, 30);
                Showcase = new Showcase(model, title, body);
                return 0;
            }
            Game = new Game();
            Game.Start();
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine("Meridian.Fjell: " + e); return 1; }
    }

    [UnmanagedCallersOnly]
    public static int Frame(double dt, MerInput* input)
    {
        try { return Showcase != null ? (Showcase.Frame(dt, in *input) ? 1 : 0) : Game != null && Game.Frame(dt, in *input) ? 1 : 0; }
        catch (Exception e) { Console.Error.WriteLine("Meridian.Fjell: " + e); return 0; }
    }

    public static string Arg(string name, string fallback = "")
    {
        foreach (var a in Args) if (a.StartsWith("--" + name + "=", StringComparison.Ordinal)) return a.Substring(name.Length + 3);
        return fallback;
    }
    public static bool Flag(string name) => Args.Contains("--" + name);
}
