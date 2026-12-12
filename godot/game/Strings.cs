// Port of src/ui/strings.ts: every piece of interface text lives here so the game can be translated later.
// Only the entries the Godot screens use so far; keys match the TypeScript (T.match.making, ...).
namespace Meridian.Game;

#pragma warning disable CS8981 // keys keep the TypeScript names
public static class T
{
    public const string title = "Meridian";
    public static class match
    {
        public const string makingIdle = "Choose production";
        public static string making(string what, int? turns) => turns == null ? what : $"{what} · {turns} turn{(turns == 1 ? "" : "s")}";
    }
}
