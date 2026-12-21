// The key table: every action a key can do in a match, its default key or keys, what it is called and where it is listed.
// The match screen's key handler looks a pressed key up here and runs the handler registered for its action (Keys.On); a
// feature that is not built yet simply has no handler, and its key does nothing. The person can choose other keys on the Keys
// page of the settings (Shell's keys page); their choices are kept in the profile (ProfileSettings.keys).
using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Meridian.Game;

/// One action a key can do.
public sealed class KeyAction
{
    public string Id = "", Label = "", Group = "";
    /// The keys it has unless the person chose others ("Enter", "Shift+Enter", "Ctrl+F", "Comma", "1").
    public string[] Defaults = Array.Empty<string>();
    /// Works while a panel is open (others are left to the panel).
    public bool AnyTime;
    /// Cannot be given another key (Esc: it also cancels choosing a key).
    public bool Fixed;
}

public static class Keys
{
    /// The groups, in the order the Keys page and the key overlay list them.
    public static readonly string[] GROUPS = { "turn", "units", "cities", "panels", "map" };

    static KeyAction A(string id, string group, string label, params string[] keys) => new() { Id = id, Group = group, Label = label, Defaults = keys };
    /// Every action, in the order they are listed.
    public static readonly List<KeyAction> TABLE = new()
    {
        A("end-turn", "turn", T.keys.endTurn, "Enter", "KpEnter"),
        A("end-anyway", "turn", T.keys.endAnyway, "Shift+Enter"),
        new KeyAction { Id = "back", Group = "turn", Label = T.keys.back, Defaults = new[] { "Escape" }, AnyTime = true, Fixed = true },
        A("next-unit", "units", T.keys.nextUnit, "N"),
        A("skip-unit", "units", T.keys.skipUnit, "Space"),
        A("fortify", "units", T.keys.fortify, "F"),
        A("centre", "units", T.keys.centre, "C"),
        A("next-city", "cities", T.keys.nextCity, "Tab", "Period"),
        A("prev-city", "cities", T.keys.prevCity, "Comma"),
        A("research", "panels", T.keys.research, "R"),
        A("traditions", "panels", T.keys.traditions, "T"),
        A("realm", "panels", T.keys.realm, "G"),
        A("diplomacy", "panels", T.keys.diplomacy, "D"),
        A("notes", "panels", T.keys.notes, "H"),
        new KeyAction { Id = "search", Group = "panels", Label = T.keys.search, Defaults = new[] { "Ctrl+F" }, AnyTime = true },
        new KeyAction { Id = "pedia", Group = "panels", Label = T.keys.pedia, Defaults = new[] { "F1" }, AnyTime = true },
        A("reports", "panels", T.keys.reports, "O"),
        new KeyAction { Id = "key-overlay", Group = "panels", Label = T.keys.overlay, Defaults = new[] { "F2" }, AnyTime = true },
        A("minimap", "map", T.keys.minimap, "M"),
        A("pin", "map", T.keys.pin, "P"),
        A("lens-1", "map", T.keys.lens(1), "1"), A("lens-2", "map", T.keys.lens(2), "2"), A("lens-3", "map", T.keys.lens(3), "3"),
        A("lens-4", "map", T.keys.lens(4), "4"), A("lens-5", "map", T.keys.lens(5), "5"), A("lens-6", "map", T.keys.lens(6), "6"),
        A("lens-7", "map", T.keys.lens(7), "7"),
    };
    public static KeyAction? Find(string id) => TABLE.FirstOrDefault((a) => a.Id == id);

    // ---- the keys in force ----
    static Dictionary<string, List<string>> chosen = new();
    /// Takes the person's choices (from the profile; the dictionary is kept and changed in place by Bind and Reset).
    public static void Use(Dictionary<string, List<string>> choices) => chosen = choices;
    /// The keys an action has now.
    public static IReadOnlyList<string> Of(string id) =>
        chosen.TryGetValue(id, out var k) && k.Count > 0 ? k : (IReadOnlyList<string>?)Find(id)?.Defaults ?? Array.Empty<string>();
    /// The action a key does now, or null.
    public static string? ActionFor(string chord)
    {
        chord = Norm(chord);
        foreach (var a in TABLE) if (Of(a.Id).Any((k) => Norm(k) == chord)) return a.Id;
        return null;
    }
    /// Gives an action one key. If another action had that key, the two swap: the other gets the keys this one had.
    /// Returns the action that was swapped with, or null.
    public static string? Bind(string id, string chord)
    {
        var act = Find(id);
        if (act == null || act.Fixed) return null;
        chord = Norm(chord);
        var mine = Of(id).ToList();
        string? other = TABLE.FirstOrDefault((a) => a.Id != id && Of(a.Id).Any((k) => Norm(k) == chord))?.Id;
        if (other != null)
        {
            if (Find(other)!.Fixed) return null;
            var theirs = Of(other).Where((k) => Norm(k) != chord).ToList();
            // the other action takes this one's keys (as many as are not already the chosen key)
            theirs.AddRange(mine.Where((k) => Norm(k) != chord));
            chosen[other] = theirs.Distinct().ToList();
        }
        chosen[id] = new List<string> { chord };
        return other;
    }
    /// Every action back to its default keys.
    public static void Reset() => chosen.Clear();

    // ---- what the actions do ----
    static readonly Dictionary<string, Func<bool>> handlers = new();
    /// Registers what an action does (a later registration replaces an earlier one). Features register their own actions.
    public static void On(string action, Action handler) => handlers[action] = () => { handler(); return true; };
    /// As On, for a handler that may decline (returns false when it did nothing, so the key is left to others).
    public static void On(string action, Func<bool> handler) => handlers[action] = handler;
    public static bool Has(string action) => handlers.ContainsKey(action);
    /// Runs an action's handler; false if it has none or it declined.
    public static bool Run(string action) => handlers.TryGetValue(action, out var h) && h();

    // ---- keys as text ----
    /// A pressed key as a chord: "Ctrl+Shift+F", "Enter", "Comma".
    public static string Chord(Key key, bool shift = false, bool ctrl = false, bool alt = false) =>
        (ctrl ? "Ctrl+" : "") + (alt ? "Alt+" : "") + (shift ? "Shift+" : "") + KeyName(key);
    public static string Chord(InputEventKey k) => Chord(k.Keycode, k.ShiftPressed, k.CtrlPressed || k.MetaPressed, k.AltPressed);
    static string KeyName(Key key) => key switch
    {
        >= Key.Key0 and <= Key.Key9 => ((int)(key - Key.Key0)).ToString(),
        _ => key.ToString(),
    };
    /// A chord as written in a profile or a test step, put into the form Chord makes ("ctrl+f" → "Ctrl+F", "1" → "1", "." → "Period").
    public static string Norm(string chord)
    {
        var parts = chord.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        if (chord.EndsWith("++")) parts.Add("+");
        if (parts.Count == 0) return "";
        bool ctrl = false, alt = false, shift = false;
        foreach (var p in parts.Take(parts.Count - 1))
        {
            string q = p.ToLowerInvariant();
            if (q is "ctrl" or "cmd" or "meta") ctrl = true; else if (q == "alt") alt = true; else if (q == "shift") shift = true;
        }
        return Chord(Parse(parts[^1]), shift, ctrl, alt);
    }
    /// A key's name to the key ("Enter", "Esc", "1", ",", "comma", "F1").
    public static Key Parse(string name)
    {
        switch (name.ToLowerInvariant())
        {
            case "esc": case "escape": return Key.Escape;
            case ",": case "comma": return Key.Comma;
            case ".": case "period": case "fullstop": return Key.Period;
            case "space": case " ": return Key.Space;
            case "enter": case "return": return Key.Enter;
        }
        if (name.Length == 1 && char.IsDigit(name[0])) return Key.Key0 + (name[0] - '0');
        return Enum.TryParse<Key>(name, true, out var k) ? k : Key.None;
    }
    /// A chord as the person reads it: "Ctrl+F", "Shift+Enter", ",", "Num Enter".
    public static string Show(string chord)
    {
        var parts = Norm(chord).Split('+');
        string last = parts[^1] switch
        {
            "Comma" => T.keys.comma, "Period" => T.keys.period, "Escape" => "Esc", "KpEnter" => T.keys.numEnter, "Space" => T.keys.space, "Tab" => "Tab",
            var x => x,
        };
        parts[^1] = last;
        return string.Join("+", parts);
    }
    /// All of an action's keys as the person reads them ("Tab or .").
    public static string ShowAll(string id) { var k = Of(id); return k.Count == 0 ? T.keys.none : string.Join(T.keys.or, k.Select(Show)); }

    /// The short line of the most used keys, for the in-match menu.
    public static string Summary() =>
        T.keys.summary(new[] { "end-turn", "end-anyway", "next-unit", "fortify", "research", "back" }.Select((id) => (ShowAll(id), Find(id)!.Label)), ShowAll("key-overlay"));
}
