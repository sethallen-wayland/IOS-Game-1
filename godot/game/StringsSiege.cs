// The text of sieges and the fate of a captured city (Fate.cs). Kept apart from Strings.cs only so that it merges cleanly;
// it is part of the same T table.
using Meridian.Core;

#pragma warning disable CS8981 // keys keep the lower-case style of Strings.cs
namespace Meridian.Game;

public static partial class T
{
    public static class siege
    {
        static string N(double n) => Js.Str(n);
        // ---- the fate of a captured city ----
        public const string title = "City taken", later = "Decide later", need = "Decide a city's fate";
        public static string heading(string city) => $"{city} is yours";
        public static string from(string realm, int size) => $"Taken from {realm} · size {size}";
        public const string fromRaiders = "Taken from raiders";
        public const string ask = "What becomes of it? If you end the turn without choosing, you keep it.";
        public const string keep = "Keep it", sack = "Sack it", burn = "Burn it";
        public static string giveBack(string realm) => $"Give it back to {realm}";
        public const string giveBackNone = "Give it back";
        public const string keepWhat = "It joins your realm, restless for a while.";
        public static string sackWhat(double gold, int size) => $"+{N(gold)} gold. It drops to size {size}, loses every building and stays restless.";
        public static string burnWhat(double gold) => $"+{N(gold)} gold. The city is gone for good, and every realm that knows you thinks worse of you.";
        public static string giveBackWhat(double fame) => $"Its founders get it back and think far better of you. +{N(fame)} Fame.";
        public static string note(string city) => $"Decide the fate of {city}";
        // ---- sieges ----
        public static string besieged(int turns) => $"Besieged · turn {turns}";
        public const string fatePlate = "Decide its fate";
        public static string noteBesieged(string city, int turns, int left) => left > 0
            ? $"{city} is under siege (turn {turns}): break the ring or it gives itself up in {left} turn{(left == 1 ? "" : "s")} once its walls fall"
            : $"{city} is under siege (turn {turns}): break the ring before it gives itself up";
        public static string panelBesieged(int turns, string realm) => $"Under siege by {realm} for {turns} turn{(turns == 1 ? "" : "s")}: it cannot mend or grow, builds at half speed, and starves.";
        public static string panelBesieging(int turns, int left) => left > 0
            ? $"Your soldiers have it under siege (turn {turns}). Hold the ring and it gives itself up in about {left} turn{(left == 1 ? "" : "s")} once its walls fall."
            : $"Your soldiers have it under siege (turn {turns}). It gives itself up as soon as its walls fall.";
    }
}
