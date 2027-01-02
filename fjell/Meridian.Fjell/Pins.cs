// Map pins (after the Godot game's Pins.cs): the player's own marks on the map, each a coloured head and a short label,
// shown on the map and the minimap and listed in the pins panel (jump to, rename, recolour, delete). P drops a pin on the
// tile under the pointer. They are kept beside the settings, per match (its seed, size, world and the player's race),
// never in the match itself.
using System.Numerics;
using System.Text;
using System.Text.Json;
using Meridian.Core;
using static Meridian.Core.Engine;

namespace Meridian.Fjell;

public sealed class MapPin { public int x { get; set; } public int y { get; set; } public int colour { get; set; } public string label { get; set; } = ""; }

public sealed partial class Game
{
    static readonly (string name, Rgba c)[] PinColours = { ("Gold", new(0.95f, 0.78f, 0.36f)), ("Red", new(0.9f, 0.32f, 0.28f)), ("Green", new(0.42f, 0.8f, 0.4f)), ("Blue", new(0.38f, 0.62f, 0.95f)), ("White", new(0.95f, 0.94f, 0.9f)) };
    const int PinMaxLabel = 24;
    static string PinsPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Meridian", "fjell-pins.json");
    Dictionary<string, List<MapPin>>? pinStore;
    bool pinsOpen; int renamingPin = -1; string pinEdit = ""; float pinsScroll;
    string PinKey => $"{s.seed}|{s.size}|{s.map}|{s.players[sight.player].race}";

    List<MapPin> Pins
    {
        get
        {
            if (pinStore == null)
            {
                try { pinStore = File.Exists(PinsPath) ? JsonSerializer.Deserialize<Dictionary<string, List<MapPin>>>(File.ReadAllText(PinsPath)) : null; } catch (Exception) { }
                pinStore ??= new();
            }
            if (!pinStore.TryGetValue(PinKey, out var l)) pinStore[PinKey] = l = new();
            return l;
        }
    }
    void SavePins()
    {
        if (pinStore == null) return;
        foreach (var k in pinStore.Where(kv => kv.Value.Count == 0).Select(kv => kv.Key).ToList()) pinStore.Remove(k);
        try { Directory.CreateDirectory(Path.GetDirectoryName(PinsPath)!); File.WriteAllText(PinsPath, JsonSerializer.Serialize(pinStore)); } catch (Exception) { }
    }

    MapPin AddPin(int x, int y)
    {
        var p = new MapPin { x = x, y = y, colour = Pins.Count % PinColours.Length, label = $"Pin {Pins.Count + 1}" };
        Pins.Add(p); SavePins();
        return p;
    }

    static unsafe string Typed(in MerInput input)
    {
        fixed (byte* t = input.text) { int n = 0; while (n < 64 && t[n] != 0) n++; return Encoding.UTF8.GetString(t, n); }
    }

    /// While a pin's name is being typed, the keys write into it (and do nothing else). Called before the keys are used.
    void PinTyping(in MerInput input)
    {
        if (renamingPin < 0) return;
        if (renamingPin >= Pins.Count || !pinsOpen) { renamingPin = -1; return; }
        foreach (char ch in Typed(input)) if (!char.IsControl(ch) && pinEdit.Length < PinMaxLabel) pinEdit += ch;
        if (keysNow.Contains(8) && pinEdit.Length > 0) pinEdit = pinEdit[..^1];
        if (keysNow.Contains(13)) { Pins[renamingPin].label = pinEdit.Trim() == "" ? "Pin" : pinEdit.Trim(); renamingPin = -1; SavePins(); }
        else if (keysNow.Contains(27)) renamingPin = -1;
        keysNow.Clear();
    }

    void PinKeys()
    {
        if (!Human || !keysNow.Contains('p')) return;
        keysNow.Remove('p');
        if (!OverUi(mx, my) && TileAt(mx, my) is (int x, int y)) { AddPin(x, y); pinsOpen = true; Sfx.Tap(); toast = "Pin placed (P opens the list)"; toastUntil = time + 2; }
        else { pinsOpen = !pinsOpen; Sfx.Tap(); }
    }

    /// The pins standing on the map: a stem, a round coloured head and the label on a plate below.
    void DrawPinsOnMap()
    {
        if (!Human) return;
        foreach (var p in Pins)
        {
            int i = idx(s, p.x, p.y);
            var at = land.Nearest(Hex3.Centre(p.x, p.y), look); at.Y = Hex3.TopY(s.tiles[i]) + 0.1f;
            if (Project(at) is not Vector2 sp || sp.X < -40 || sp.Y < 60 || sp.X > scrW + 40 || sp.Y > scrH + 40) continue;
            var c = PinColours[Math.Clamp(p.colour, 0, PinColours.Length - 1)].c;
            Eng.Line(sp.X, sp.Y, sp.X, sp.Y - 18, 2, new Rgba(0.06f, 0.08f, 0.09f, 0.95f));
            Eng.Box(sp.X - 9, sp.Y - 36, 18, 18, 9, new Rgba(0.06f, 0.08f, 0.09f, 0.95f));
            Eng.Box(sp.X - 7, sp.Y - 34, 14, 14, 7, c);
            Eng.Diamond(sp.X, sp.Y - 27, 3, new Rgba(0.2f, 0.14f, 0.08f, 0.9f));
            if (p.label == "") continue;
            float w = Eng.Width(p.label, fontSmall) + 14;
            Eng.Box(sp.X - w / 2, sp.Y + 3, w, 18, 8, new Rgba(0.06f, 0.08f, 0.09f, 0.86f));
            Eng.Text(sp.X - w / 2 + 7, sp.Y + 16, p.label, fontSmall, new Rgba(0.96f, 0.93f, 0.82f));
        }
    }

    /// The pins on the minimap, as small coloured dots with a dark edge.
    void DrawPinsOnMinimap(float x, float y, float tw, float th)
    {
        foreach (var p in Pins)
        {
            float px = x + p.x * tw + ((p.y & 1) != 0 ? tw / 2 : 0) + tw / 2, py = y + p.y * th + th / 2;
            Eng.Diamond(px, py, 5, new Rgba(0.05f, 0.05f, 0.06f, 0.95f));
            Eng.Diamond(px, py, 3.5f, PinColours[Math.Clamp(p.colour, 0, PinColours.Length - 1)].c);
        }
    }

    /// The pins panel, at the left: each pin with its colour (click to change), its name (click Rename to type a new one),
    /// where it is, Go to and Delete. P over the map drops a new pin; P elsewhere, or ×, closes the list.
    void PinsPanel()
    {
        float w = 340, x = 16, y = 70, rowH = 34;
        float h = Math.Min(scrH - y - 190, 92 + Math.Max(1, Pins.Count) * rowH);
        Panel(x, y, w, h);
        Eng.Text(x + 18, y + 32, "MAP PINS", fontHead, Gold);
        if (Button(x + w - 44, y + 12, 28, 26, "×", true, 0)) { pinsOpen = false; renamingPin = -1; return; }
        Eng.Text(x + 18, y + 58, "Press P with the pointer on the map to drop a pin.", fontSmall, Ink2);
        float top = y + 72, bottom = y + h - 10;
        if (Pins.Count == 0) { Eng.Text(x + 18, top + 22, "No pins yet.", fontSmall, Ink2); return; }
        if (mx >= x && mx < x + w && my >= top && my < bottom && wheelNow != 0) pinsScroll = MathF.Max(0, MathF.Min(pinsScroll - wheelNow * 30, Pins.Count * rowH - (bottom - top)));
        Eng.Clip(x, top, w, bottom - top);
        int remove = -1;
        for (int k = 0; k < Pins.Count; k++)
        {
            var p = Pins[k];
            float ry = top + k * rowH - pinsScroll;
            if (ry + rowH < top || ry > bottom) continue;
            var c = PinColours[Math.Clamp(p.colour, 0, PinColours.Length - 1)].c;
            bool hovDot = mx >= x + 14 && mx < x + 36 && my >= ry + 6 && my < ry + 28;
            Eng.Box(x + 17, ry + 9, 16, 16, 8, c);
            if (hovDot) Eng.Ring(x + 15, ry + 7, 20, 20, 10, 1.5f, Gold);
            if (hovDot && leftClick && !clickUsed) { clickUsed = true; p.colour = (p.colour + 1) % PinColours.Length; SavePins(); Sfx.Tap(); }
            if (renamingPin == k)
            {
                Eng.Box(x + 42, ry + 5, 150, 24, 5, new Rgba(0, 0, 0, 0.35f));
                Eng.Ring(x + 42, ry + 5, 150, 24, 5, 1, Gold);
                bool blink = ((int)(time * 2) & 1) == 0;
                Eng.Text(x + 48, ry + 22, pinEdit + (blink ? "|" : ""), fontSmall, Ink);
            }
            else
            {
                string name = p.label;
                while (name.Length > 3 && Eng.Width(name, fontSmall) > 104) name = name[..^2];
                if (name != p.label) name += "…";
                Eng.Text(x + 44, ry + 16, name, fontSmall, Ink);
                Eng.Text(x + 44, ry + 29, $"at {p.x}, {p.y}", fontSmall, Ink2);
            }
            if (Button(x + 160, ry + 4, 58, 26, renamingPin == k ? "Done" : "Rename", true, 0, renamingPin == k))
            {
                if (renamingPin == k) { p.label = pinEdit.Trim() == "" ? "Pin" : pinEdit.Trim(); renamingPin = -1; SavePins(); }
                else { renamingPin = k; pinEdit = p.label; }
            }
            if (Button(x + 222, ry + 4, 46, 26, "Go", true, 0)) { look = land.Nearest(Hex3.Centre(p.x, p.y), look) with { Y = 0 }; Sfx.Tap(); }
            if (Button(x + 272, ry + 4, 52, 26, "Delete", true, 0)) remove = k;
        }
        Eng.Unclip();
        if (remove >= 0) { Pins.RemoveAt(remove); if (renamingPin == remove) renamingPin = -1; else if (renamingPin > remove) renamingPin--; SavePins(); Sfx.Tap(); }
    }
}
