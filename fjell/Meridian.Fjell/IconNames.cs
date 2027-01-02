// The picture names the shared encyclopedia pages ask for (the Godot game draws them; Fjell shows no pictures there yet).
namespace Meridian.Game;

public static class Icons
{
    public static string ForItem(string kind, string id) => kind == "repair" ? "repair" : id;
    public static readonly Dictionary<string, string> TECH_ICON = new(), TRADITION_ICON = new();
    public static string ForSpell(string? id, string? school = null) => id ?? "spells";
}
