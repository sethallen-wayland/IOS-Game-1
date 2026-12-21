// The colours that carry meaning on the map and in the interface (whose a border, a flag, a banner or a unit is; which yield a
// number counts; what kind a notification is), in one place, so that a colour-blind-safe set can stand in for the usual one.
// The safe set is built on the Okabe-Ito and Tol palettes, which stay apart under deuteranopia, protanopia and tritanopia; with
// twelve peoples no set of hues alone can keep every pair apart, so each realm's border also gets a pattern of its own (Pattern).
using System;
using System.Collections.Generic;
using Godot;
using Meridian.Core;
using Engine = Meridian.Core.Engine;

namespace Meridian.Game;

public static class Palette
{
    /// The colour-blind-safe colours are in use (the setting "Colours").
    public static bool Safe;

    /// The safe colour and the ink that reads on it, for each people.
    static readonly Dictionary<string, (string color, string ink)> SAFE = new()
    {
        ["humans"] = ("#d55e00", "#111111"),     // vermilion
        ["elves"] = ("#009e73", "#111111"),      // bluish green
        ["dwarves"] = ("#f0e442", "#1a1a1a"),    // yellow
        ["orcs"] = ("#999933", "#1a1a1a"),       // olive
        ["darkelves"] = ("#332288", "#ffffff"),  // indigo
        ["lizardfolk"] = ("#56b4e9", "#1a1a1a"), // sky blue
        ["halflings"] = ("#e69f00", "#1a1a1a"),  // orange
        ["drakkull"] = ("#882255", "#ffffff"),   // wine
        ["seaelves"] = ("#0072b2", "#ffffff"),   // blue
        ["ashari"] = ("#cc79a7", "#1a1a1a"),     // reddish purple
        ["rimeborn"] = ("#e8e8e8", "#1a1a1a"),   // white
        ["barrowed"] = ("#1f1f1f", "#e8e8e8"),   // black
    };
    /// The border pattern of each people in the safe set: 0 an unbroken band, 1 long dashes, 2 short dashes, 3 dots.
    /// Peoples whose safe colours could be confused under some kind of colour blindness are given different patterns.
    static readonly Dictionary<string, int> PATTERN = new()
    {
        ["humans"] = 0, ["elves"] = 1, ["dwarves"] = 2, ["orcs"] = 3, ["darkelves"] = 0, ["lizardfolk"] = 2,
        ["halflings"] = 1, ["drakkull"] = 3, ["seaelves"] = 1, ["ashari"] = 2, ["rimeborn"] = 3, ["barrowed"] = 2,
    };

    /// A people's colour as shown (CSS hex), for borders, flags, banners, tokens, the minimap and the ribbon.
    public static string Player(string raceId) =>
        Safe && SAFE.TryGetValue(raceId, out var c) ? c.color : Engine.RACES.TryGetValue(raceId, out var r) ? r.color : MapRender.NEUTRAL_COLOR;
    /// The ink that reads on a people's colour.
    public static string Ink(string raceId) =>
        Safe && SAFE.TryGetValue(raceId, out var c) ? c.ink : Engine.RACES.TryGetValue(raceId, out var r) ? r.ink : "#ffffff";
    /// A seat's colour as shown (the free towns' colour for NEUTRAL).
    public static string Seat(State s, int owner) => owner >= 0 && owner < s.players.Count ? Player(s.players[owner].race) : MapRender.NEUTRAL_COLOR;
    public static Color PlayerColor(string raceId) => Ui.C(Player(raceId));
    public static Color InkColor(string raceId) => Ui.C(Ink(raceId));
    /// The border pattern of a people (0: unbroken) — only in the safe set; the usual look keeps unbroken bands.
    public static int Pattern(string raceId) => Safe && PATTERN.TryGetValue(raceId, out int p) ? p : 0;
    public static int SeatPattern(State s, int owner) => owner >= 0 && owner < s.players.Count ? Pattern(s.players[owner].race) : 0;
    /// Whether a stretch of a border side, from `a` to `b` of the way along it (0..1), is drawn in a pattern.
    public static bool PatternOn(int pattern, double a, double b)
    {
        if (pattern <= 0) return true;
        double mid = (a + b) / 2;
        return pattern switch
        {
            1 => mid < 0.38 || mid > 0.62,                      // long dashes with a gap in the middle of each side
            2 => (int)Math.Floor(mid * 4) % 2 == 0,             // short dashes
            _ => (int)Math.Floor(mid * 8) % 2 == 0,             // dots
        };
    }

    /// The contrast of each people's ink on its colour, in both sets (for `--screen=icons`): the lowest must stay at 4.5 or more.
    public static string ContrastReport()
    {
        bool was = Safe; var parts = new List<string>(); var lows = new List<string>();
        foreach (bool safe in new[] { false, true })
        {
            Safe = safe; double worst = 99; string where = "";
            foreach (string race in Engine.RACE_LIST)
            {
                double c = UiTheme.Contrast(PlayerColor(race), InkColor(race));
                parts.Add($"{race}{(safe ? "/safe" : "")} {c:F1}");
                if (c < worst) { worst = c; where = race; }
            }
            lows.Add($"{(safe ? "colour-blind safe" : "standard")} {worst:F1} ({where})");
        }
        Safe = was;
        return $"player colours, ink on colour: {string.Join(", ", parts)}\nlowest contrast of a people's ink on its colour: {string.Join("; ", lows)}";
    }

    /// Yields and other icons that carry their meaning in their colour: the safe set's colour for them, or the icon's own.
    static readonly Dictionary<string, string> SAFE_ICON = new()
    {
        ["food"] = "#009e73", ["production"] = "#e69f00", ["gold"] = "#f0e442", ["lore"] = "#56b4e9", ["culture"] = "#cc79a7", ["mana"] = "#9b7be0",
    };
    public static string Icon(string kind, string usual) => Safe && SAFE_ICON.TryGetValue(kind, out var c) ? c : usual;

    /// Notification kinds whose colour says something (war against growth, threats against good news), in the safe set.
    static readonly Dictionary<string, string> SAFE_NOTICE = new()
    {
        ["war"] = "#d55e00", ["combat"] = "#d55e00", ["threat"] = "#e69f00", ["emergency"] = "#d55e00", ["dread"] = "#882255",
        ["growth"] = "#009e73", ["production"] = "#e69f00", ["research"] = "#56b4e9", ["diplomacy"] = "#0072b2", ["contact"] = "#56b4e9",
        ["wonder"] = "#f0e442", ["era"] = "#f0e442", ["spell"] = "#cc79a7", ["magic"] = "#cc79a7", ["tradition"] = "#cc79a7",
    };
    public static string Notice(string kind, string usual) => Safe && SAFE_NOTICE.TryGetValue(kind, out var c) ? c : usual;
}
